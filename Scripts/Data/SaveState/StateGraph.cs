using Godot;
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.Json;

// ============================================================
// StateGraph.cs
//
// Purpose:        Records a web of live objects as JSON and puts it
//                 back. A fight is about a thousand fields on forty
//                 classes, so nothing here lists them: every field of
//                 every object reached from the roots is written,
//                 private ones too, and a new field is saved without
//                 anyone remembering to. What must not be saved says so
//                 with [NotSaved].
//
//                 An object is written once and pointed at afterwards,
//                 so sharing and cycles survive. What has an identity
//                 of its own outside the graph (a unit, a tile, a card
//                 half, a definition) is written as a name, through
//                 IStateNames.
//
//                 Anything that cannot be recorded honestly throws
//                 StateGraphException. A half record is never made.
// Layer:          Data
// Collaborators:  CombatManager.Moment.cs, NegotiationManager.Moment.cs
//                 (names and roots),
//                 SceneMoment.cs (the file the JSON goes in),
//                 SceneMomentAssert.cs (the round trip)
// See:            docs/scene_moment_v1.md section 3
// ============================================================

/// <summary>This field only describes what is drawn, or is rebuilt when the scene opens. On a class: no
/// field of that type is saved.</summary>
[AttributeUsage(AttributeTargets.Field | AttributeTargets.Class)]
public sealed class NotSavedAttribute : Attribute { }

/// <summary>Something in the graph has no honest record, or a record names something this build lacks.</summary>
public sealed class StateGraphException : Exception
{
    public StateGraphException(string message, Exception inner = null) : base(message, inner) { }
}

/// <summary>Who has an identity outside the graph, and which objects a scene sets up for itself.</summary>
public interface IStateNames
{
    /// <summary>A name for an object the graph must point at and not copy, or null.</summary>
    string NameOf(object value);

    /// <summary>The object a name stands for. Throws when there is none.</summary>
    object Named(string name);

    /// <summary>The scene builds this object and connects its callbacks as it opens. It is filled in where it
    /// stands, and its callbacks are left as the scene connected them.</summary>
    bool IsWired(Type type);
}

/// <summary>A list of static fields recorded with a scene. Naming no field means every one that can be set.</summary>
public readonly struct StaticRoot
{
    public readonly Type Type;
    public readonly string[] Fields;

    public StaticRoot(Type type, params string[] fields)
    {
        Type = type;
        Fields = fields;
    }
}

public static class StateGraph
{
    private const BindingFlags Own = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
    private const BindingFlags OwnInstance = Own | BindingFlags.Instance;
    private const BindingFlags OwnStatic = Own | BindingFlags.Static;

    /// <summary>The compiled build. Compiler-made names (a stored lambda) only mean the same thing in the same one.</summary>
    public static readonly string Build = typeof(StateGraph).Module.ModuleVersionId.ToString("N");

    private static readonly Dictionary<Type, FieldInfo[]> _fields = new();
    private static readonly Dictionary<string, Type> _types = new();
    private static readonly Assembly Game = typeof(StateGraph).Assembly;

    // ═══════════════════════════════════════════════════════════════════
    // What is recorded
    // ═══════════════════════════════════════════════════════════════════

    /// <summary>The instance fields a record of this type holds, base class first.</summary>
    private static FieldInfo[] FieldsOf(Type type)
    {
        if (_fields.TryGetValue(type, out FieldInfo[] known))
        {
            return known;
        }
        var chain = new List<Type>();
        for (Type t = type; t != null && t != typeof(object) && t != typeof(ValueType); t = t.BaseType)
        {
            // Above the game's own classes a node's fields belong to the engine.
            if (typeof(GodotObject).IsAssignableFrom(type) && t.Assembly != Game)
            {
                break;
            }
            chain.Insert(0, t);
        }
        FieldInfo[] fields = chain.SelectMany(t => t.GetFields(OwnInstance)).Where(Saved).ToArray();
        _fields[type] = fields;
        return fields;
    }

    private static bool Saved(FieldInfo field) =>
        !field.IsLiteral
        && !field.IsDefined(typeof(NotSavedAttribute), false)
        && !field.FieldType.IsDefined(typeof(NotSavedAttribute), true)
        && (!IsScenery(field.FieldType) || IsCompilerMade(field.DeclaringType.Name))
        && !field.FieldType.IsPointer;

    /// <summary>Engine objects that no rule reads back: controls, meshes, materials, timers.</summary>
    private static bool IsScenery(Type type)
    {
        if (type.IsArray)
        {
            return IsScenery(type.GetElementType());
        }
        if (type.IsGenericType && !typeof(Delegate).IsAssignableFrom(type))
        {
            return Array.Exists(type.GetGenericArguments(), IsScenery);
        }
        return type == typeof(NodePath)
            || typeof(GodotObject).IsAssignableFrom(type) && type != typeof(RandomNumberGenerator) && !IsNameable(type);
    }

    /// <summary>The game nodes that carry rules. Every other node is a picture of them.</summary>
    private static bool IsNameable(Type type) =>
        type == typeof(Unit) || type == typeof(HexTile) || type == typeof(HexGridManager)
        || type == typeof(CombatManager) || type == typeof(DeckManager) || type == typeof(NegotiationManager)
        || type == typeof(EncounterRouter);

    private static FieldInfo[] FieldsOf(StaticRoot root)
    {
        if (root.Fields.Length == 0)
        {
            return root.Type.GetFields(OwnStatic).Where(f => Saved(f) && !f.IsInitOnly
                && !typeof(Delegate).IsAssignableFrom(f.FieldType)).ToArray();
        }
        return Array.ConvertAll(root.Fields, name => root.Type.GetField(name, OwnStatic)
            ?? root.Type.GetField($"<{name}>k__BackingField", OwnStatic)
            ?? throw new StateGraphException($"{root.Type.Name} has no static field {name}"));
    }

    // ═══════════════════════════════════════════════════════════════════
    // Containers
    // ═══════════════════════════════════════════════════════════════════

    private enum Shape { Object, List, Set, Map, Queue, Stack, Array, Dice }

    private static Shape ShapeOf(Type type)
    {
        if (type.IsArray)
        {
            return Shape.Array;
        }
        if (type == typeof(System.Random))
        {
            return Shape.Dice;
        }
        if (!type.IsGenericType)
        {
            return Shape.Object;
        }
        Type open = type.GetGenericTypeDefinition();
        return open == typeof(List<>) ? Shape.List
            : open == typeof(HashSet<>) ? Shape.Set
            : open == typeof(Dictionary<,>) ? Shape.Map
            : open == typeof(Queue<>) ? Shape.Queue
            : open == typeof(Stack<>) ? Shape.Stack
            : Shape.Object;
    }

    private static bool IsEngineData(Type type) =>
        type == typeof(Godot.Collections.Dictionary) || type == typeof(Godot.Collections.Array);

    private static bool IsPlain(Type type) =>
        type.IsPrimitive || type.IsEnum || type == typeof(string) || type == typeof(decimal)
        || type == typeof(Guid) || type == typeof(DateTime) || type == typeof(StringName);

    /// <summary>Library classes other than the containers above hold state nothing here understands.</summary>
    private static void RefuseForeign(Type type, string path)
    {
        bool tuple = type.FullName != null && (type.FullName.StartsWith("System.Tuple`", StringComparison.Ordinal)
            || type.FullName.StartsWith("System.ValueTuple", StringComparison.Ordinal)
            || type.FullName.StartsWith("System.Collections.Generic.KeyValuePair`", StringComparison.Ordinal)
            || type.FullName.StartsWith("System.Collections.Generic.GenericEqualityComparer`", StringComparison.Ordinal));
        bool engineValue = type.IsValueType && type.Assembly == typeof(Vector2I).Assembly;
        if (type.Assembly != Game && !tuple && !engineValue)
        {
            throw new StateGraphException($"{path} is a {type.FullName}, which cannot be recorded");
        }
    }

    // ═══════════════════════════════════════════════════════════════════
    // Dice
    // ═══════════════════════════════════════════════════════════════════

    /// <summary>The seed of the n-th random stream of a scene seeded with <paramref name="dice"/>.</summary>
    public static ulong SeedFor(ulong dice, int stream)
    {
        // SplitMix64: neighbouring streams share nothing.
        ulong z = unchecked(dice + (ulong)(stream + 1) * 0x9E3779B97F4A7C15UL);
        z = unchecked((z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL);
        z = unchecked((z ^ (z >> 27)) * 0x94D049BB133111EBUL);
        return z ^ (z >> 31);
    }

    private static object NewDice(ulong seed) => new System.Random(unchecked((int)(seed & 0x7FFFFFFF)));

    // ═══════════════════════════════════════════════════════════════════
    // Write
    // ═══════════════════════════════════════════════════════════════════

    /// <summary>A node that has been freed, or will be before the next frame.</summary>
    private static bool IsGone(object value) => value is GodotObject thing
        && (!GodotObject.IsInstanceValid(thing) || thing is Node node && node.IsQueuedForDeletion());

    /// <summary>One finished record, and the random streams found in it.</summary>
    public sealed class Record
    {
        public string Json;
        private readonly List<(object Owner, FieldInfo Field)> _dice;

        internal Record(string json, List<(object, FieldInfo)> dice)
        {
            Json = json;
            _dice = dice;
        }

        /// <summary>Start every stream in the live objects from this seed, as a load of the record will.</summary>
        public void Reseed(ulong dice)
        {
            for (int i = 0; i < _dice.Count; i++)
            {
                var (owner, field) = _dice[i];
                field.SetValue(owner, NewDice(SeedFor(dice, i)));
            }
        }
    }

    /// <summary>Record these objects and statics, and everything reached from them.</summary>
    public static Record Write(IStateNames names, IReadOnlyList<object> roots, IReadOnlyList<StaticRoot> statics) =>
        new Writer(names).Run(roots, statics);

    private sealed class Writer
    {
        private readonly IStateNames _names;
        private readonly Dictionary<object, int> _ids = new(ReferenceEqualityComparer.Instance);
        private readonly List<object> _objects = new();
        private readonly List<string> _found = new();
        private readonly Dictionary<Type, int> _typeIds = new();
        private readonly List<Type> _typeList = new();
        private readonly List<(object, FieldInfo)> _dice = new();
        private Utf8JsonWriter _json;
        private bool _lambdas;
        private string _where = "";

        public Writer(IStateNames names) => _names = names;

        public Record Run(IReadOnlyList<object> roots, IReadOnlyList<StaticRoot> statics)
        {
            var buffer = new MemoryStream(1 << 18);
            using (_json = new Utf8JsonWriter(buffer))
            {
                _json.WriteStartObject();
                foreach (object root in roots)
                {
                    IdOf(root);
                }
                _json.WriteNumber("roots", roots.Count);

                _json.WriteStartArray("statics");
                foreach (StaticRoot root in statics)
                {
                    foreach (FieldInfo field in FieldsOf(root))
                    {
                        _json.WriteStartArray();
                        _json.WriteStringValue(root.Type.FullName);
                        _json.WriteStringValue(field.Name);
                        _where = $"{root.Type.Name}.{field.Name}";
                        Value(field.GetValue(null), field.FieldType, null, field);
                        _json.WriteEndArray();
                    }
                }
                _json.WriteEndArray();

                // Writing an object can find more of them, so the list grows as it is walked.
                _json.WriteStartArray("objects");
                for (int i = 0; i < _objects.Count; i++)
                {
                    _where = _found[i];
                    Body(_objects[i]);
                }
                _json.WriteEndArray();

                _json.WriteStartArray("types");
                foreach (Type type in _typeList)
                {
                    _json.WriteStartArray();
                    _json.WriteStringValue(NameOfType(type));
                    if (ShapeOf(type) == Shape.Object)
                    {
                        foreach (FieldInfo field in FieldsOf(type))
                        {
                            _json.WriteStringValue(field.Name);
                        }
                    }
                    _json.WriteEndArray();
                }
                _json.WriteEndArray();
                _json.WriteBoolean("lambdas", _lambdas);
                _json.WriteEndObject();
            }
            return new Record(System.Text.Encoding.UTF8.GetString(buffer.GetBuffer(), 0, (int)buffer.Length), _dice);
        }

        private int IdOf(object value)
        {
            if (!_ids.TryGetValue(value, out int id))
            {
                id = _objects.Count;
                _ids[value] = id;
                _objects.Add(value);
                _found.Add(_where);
            }
            return id;
        }

        private int TypeId(Type type)
        {
            if (!_typeIds.TryGetValue(type, out int id))
            {
                id = _typeList.Count;
                _typeIds[type] = id;
                _typeList.Add(type);
                _lambdas |= IsCompilerMade(type.Name);
            }
            return id;
        }

        /// <summary>One object: its type, then its fields or its contents.</summary>
        private void Body(object value)
        {
            Type type = value.GetType();
            _json.WriteStartArray();
            _json.WriteNumberValue(TypeId(type));
            Shape shape = ShapeOf(type);
            switch (shape)
            {
                case Shape.Object:
                    if (value is not GodotObject)
                    {
                        RefuseForeign(type, _where);
                    }
                    bool wired = _names.IsWired(type);
                    foreach (FieldInfo field in FieldsOf(type))
                    {
                        if (wired && typeof(Delegate).IsAssignableFrom(field.FieldType))
                        {
                            _json.WriteNullValue();
                            continue;
                        }
                        _where = $"{type.Name}.{field.Name}";
                        Value(field.GetValue(value), field.FieldType, value, field);
                    }
                    break;

                case Shape.Map:
                    Type[] pair = type.GetGenericArguments();
                    string at = _where;
                    foreach (DictionaryEntry entry in (IDictionary)value)
                    {
                        if (IsGone(entry.Key))
                        {
                            continue;   // no rule can look it up any more
                        }
                        _where = at + " (key)";
                        Value(entry.Key, pair[0], null, null);
                        _where = at + " (value)";
                        Value(entry.Value, pair[1], null, null);
                    }
                    break;

                default:
                    Type item = type.IsArray ? type.GetElementType() : type.GetGenericArguments()[0];
                    if (type.IsArray && type.GetArrayRank() != 1)
                    {
                        throw new StateGraphException($"{_where} is an array of more than one dimension");
                    }
                    foreach (object element in (IEnumerable)value)
                    {
                        if (shape == Shape.Set && IsGone(element))
                        {
                            continue;   // a set holds one null at most, so two would come back as one
                        }
                        Value(element, item, null, null);
                    }
                    break;
            }
            _json.WriteEndArray();
        }

        /// <summary>One value, as its declared type lets it be read back.</summary>
        private void Value(object value, Type declared, object owner, FieldInfo field)
        {
            if (value == null)
            {
                _json.WriteNullValue();
                return;
            }
            Type type = value.GetType();
            Type shown = Nullable.GetUnderlyingType(declared) ?? declared;
            if (IsGone(value))
            {
                _json.WriteNullValue();   // freed: the game already treats it as gone
                return;
            }
            if (value is RandomNumberGenerator stream)
            {
                _json.WriteStartArray();
                _json.WriteNumberValue(stream.Seed);
                _json.WriteNumberValue(stream.State);
                _json.WriteEndArray();
                return;
            }
            if (ShapeOf(type) == Shape.Dice)
            {
                if (field == null || field.IsStatic || field.FieldType != type)
                {
                    throw new StateGraphException($"{_where} holds a random stream that cannot be seeded again");
                }
                _json.WriteNumberValue(_dice.Count);
                _dice.Add((owner, field));
                return;
            }
            if (value is Delegate callback)
            {
                Callback(callback);
                return;
            }
            if (IsEngineData(type))
            {
                // Read from a data file and never changed, so a copy for each holder is as good as sharing.
                _json.WriteStartObject();
                _json.WriteString("var", GD.VarToStr(value is Godot.Collections.Array list ? list : (Godot.Collections.Dictionary)value));
                _json.WriteEndObject();
                return;
            }
            if (type.IsValueType || value is string || value is StringName)
            {
                if (shown == type)
                {
                    Plain(value, type);
                    return;
                }
                // A number or a tile in a field that could hold anything carries its own type.
                _json.WriteStartArray();
                _json.WriteNumberValue(TypeId(type));
                Plain(value, type);
                _json.WriteEndArray();
                return;
            }

            string name = _names.NameOf(value);
            if (name != null)
            {
                _json.WriteStringValue(name);
                return;
            }
            if (value is GodotObject && !IsNameable(type))
            {
                if (field == null || IsCompilerMade(field.DeclaringType.Name))
                {
                    throw new StateGraphException($"{_where} holds a {type.Name}, which is not state. Mark it [NotSaved]");
                }
                _json.WriteStringValue(Scenery);
                return;
            }
            if (value is GodotObject && !_ids.ContainsKey(value))
            {
                throw new StateGraphException($"{_where} points at a {type.Name} that is not in this scene");
            }
            _json.WriteNumberValue(IdOf(value));
        }

        private void Plain(object value, Type type)
        {
            if (type.IsEnum)
            {
                _json.WriteNumberValue(Convert.ToInt64(value));
                return;
            }
            switch (value)
            {
                case bool b: _json.WriteBooleanValue(b); break;
                case int i: _json.WriteNumberValue(i); break;
                case long l: _json.WriteNumberValue(l); break;
                case uint u: _json.WriteNumberValue(u); break;
                case ulong ul: _json.WriteNumberValue(ul); break;
                case short s: _json.WriteNumberValue(s); break;
                case ushort us: _json.WriteNumberValue(us); break;
                case byte by: _json.WriteNumberValue(by); break;
                case sbyte sb: _json.WriteNumberValue(sb); break;
                case char c: _json.WriteNumberValue((int)c); break;
                case float f when float.IsFinite(f): _json.WriteNumberValue(f); break;
                case double d when double.IsFinite(d): _json.WriteNumberValue(d); break;
                case float f: _json.WriteStringValue(f.ToString(System.Globalization.CultureInfo.InvariantCulture)); break;
                case double d: _json.WriteStringValue(d.ToString(System.Globalization.CultureInfo.InvariantCulture)); break;
                case decimal m: _json.WriteNumberValue(m); break;
                case string text: _json.WriteStringValue(text); break;
                case StringName text: _json.WriteStringValue(text.ToString()); break;
                case Guid g: _json.WriteStringValue(g); break;
                case DateTime t: _json.WriteStringValue(t.ToString("O")); break;
                default:
                    RefuseForeign(type, _where);
                    TypeId(type);
                    _json.WriteStartArray();
                    foreach (FieldInfo field in FieldsOf(type))
                    {
                        Value(field.GetValue(value), field.FieldType, null, null);
                    }
                    _json.WriteEndArray();
                    break;
            }
        }

        /// <summary>A stored callback: for each listener, its object, the class of its method and the name.
        /// A control's own listener is left out: the scene connects those as it opens.</summary>
        private void Callback(Delegate callback)
        {
            _json.WriteStartArray();
            foreach (Delegate one in callback.GetInvocationList())
            {
                object target = one.Target;
                if (target is GodotObject node && (!GodotObject.IsInstanceValid(node) || !IsNameable(node.GetType())))
                {
                    continue;
                }
                Type home = one.Method.DeclaringType;
                if (home == null || home.Assembly != Game || one.Method.IsGenericMethod)
                {
                    throw new StateGraphException($"{_where} calls {home?.FullName}.{one.Method.Name}, which has no name to save");
                }
                _json.WriteStartArray();
                Value(target, typeof(object), null, null);
                _json.WriteNumberValue(TypeId(home));
                _json.WriteStringValue(one.Method.Name);
                _json.WriteEndArray();
                _lambdas |= IsCompilerMade(one.Method.Name);
            }
            _json.WriteEndArray();
        }
    }

    private const string Scenery = "~";

    private static bool IsCompilerMade(string name) => name.Contains('<');

    // ═══════════════════════════════════════════════════════════════════
    // Type names
    // ═══════════════════════════════════════════════════════════════════

    private static string NameOfType(Type type)
    {
        if (type.IsArray)
        {
            return NameOfType(type.GetElementType()) + "[]";
        }
        if (type.IsGenericType && !type.IsGenericTypeDefinition)
        {
            return type.GetGenericTypeDefinition().FullName + "["
                 + string.Join("|", type.GetGenericArguments().Select(NameOfType)) + "]";
        }
        return type.FullName;
    }

    private static Type TypeNamed(string name)
    {
        if (_types.TryGetValue(name, out Type known))
        {
            return known;
        }
        Type found;
        int open = name.IndexOf('[');
        if (name.EndsWith("[]", StringComparison.Ordinal))
        {
            found = TypeNamed(name[..^2]).MakeArrayType();
        }
        else if (open > 0)
        {
            found = TypeNamed(name[..open]).MakeGenericType(SplitArguments(name[(open + 1)..^1]).ConvertAll(TypeNamed).ToArray());
        }
        else
        {
            found = Game.GetType(name) ?? typeof(Vector2I).Assembly.GetType(name) ?? typeof(object).Assembly.GetType(name)
                ?? typeof(HashSet<>).Assembly.GetType(name) ?? typeof(Stack<>).Assembly.GetType(name)
                ?? throw new StateGraphException($"this build has no type {name}");
        }
        _types[name] = found;
        return found;
    }

    private static List<string> SplitArguments(string text)
    {
        var parts = new List<string>();
        int depth = 0, start = 0;
        for (int i = 0; i < text.Length; i++)
        {
            if (text[i] == '[')
            {
                depth++;
            }
            else if (text[i] == ']')
            {
                depth--;
            }
            else if (text[i] == '|' && depth == 0)
            {
                parts.Add(text[start..i]);
                start = i + 1;
            }
        }
        parts.Add(text[start..]);
        return parts;
    }

    // ═══════════════════════════════════════════════════════════════════
    // Read
    // ═══════════════════════════════════════════════════════════════════

    /// <summary>Why this build cannot read the record, or "" when every type, field and callback in it is here.</summary>
    public static string WhyUnreadable(string json, string build)
    {
        try
        {
            using JsonDocument doc = JsonDocument.Parse(json, Deep);
            if (doc.RootElement.GetProperty("lambdas").GetBoolean() && build != Build)
            {
                return "it was written by another build and holds a callback only that build can name";
            }
            foreach (JsonElement entry in doc.RootElement.GetProperty("types").EnumerateArray())
            {
                Schema(entry);
            }
            foreach (JsonElement entry in doc.RootElement.GetProperty("statics").EnumerateArray())
            {
                StaticNamed(entry);
            }
            return "";
        }
        catch (Exception e) when (e is StateGraphException or JsonException or KeyNotFoundException or InvalidOperationException)
        {
            return e.Message;
        }
    }

    private static readonly JsonDocumentOptions Deep = new() { MaxDepth = 256 };

    private static (Type Type, FieldInfo[] Fields) Schema(JsonElement entry)
    {
        Type type = TypeNamed(entry[0].GetString());
        var fields = new FieldInfo[entry.GetArrayLength() - 1];
        for (int i = 0; i < fields.Length; i++)
        {
            string name = entry[i + 1].GetString();
            fields[i] = Array.Find(FieldsOf(type), f => f.Name == name)
                ?? throw new StateGraphException($"{type.Name} has no saved field {name} in this build");
        }
        return (type, fields);
    }

    private static FieldInfo StaticNamed(JsonElement entry)
    {
        Type type = TypeNamed(entry[0].GetString());
        string name = entry[1].GetString();
        return type.GetField(name, OwnStatic)
            ?? throw new StateGraphException($"{type.Name} has no static field {name} in this build");
    }

    /// <summary>Put a record back into these objects, which are the ones it was made from or a new scene's.</summary>
    public static void Read(string json, IStateNames names, IReadOnlyList<object> roots, ulong dice)
    {
        using JsonDocument doc = JsonDocument.Parse(json, Deep);
        new Reader(doc.RootElement, names, dice).Run(roots);
    }

    private sealed class Reader
    {
        private readonly IStateNames _names;
        private readonly ulong _dice;
        private readonly JsonElement _root;
        private readonly JsonElement[] _bodies;
        private readonly object[] _objects;
        private readonly (Type Type, FieldInfo[] Fields)[] _schemas;
        private readonly HashSet<object> _claimed = new(ReferenceEqualityComparer.Instance);
        private readonly Queue<int> _toFill = new();

        public Reader(JsonElement root, IStateNames names, ulong dice)
        {
            _root = root;
            _names = names;
            _dice = dice;
            _bodies = root.GetProperty("objects").EnumerateArray().ToArray();
            _objects = new object[_bodies.Length];
            _schemas = root.GetProperty("types").EnumerateArray().Select(Schema).ToArray();
        }

        public void Run(IReadOnlyList<object> roots)
        {
            if (roots.Count != _root.GetProperty("roots").GetInt32())
            {
                throw new StateGraphException($"the record has {_root.GetProperty("roots").GetInt32()} roots and the scene {roots.Count}");
            }
            for (int i = 0; i < roots.Count; i++)
            {
                Claim(i, roots[i]);
            }
            foreach (JsonElement entry in _root.GetProperty("statics").EnumerateArray())
            {
                FieldInfo field = StaticNamed(entry);
                object now = field.GetValue(null);
                if (entry[2].ValueKind == JsonValueKind.String && entry[2].ValueEquals(Scenery) && !IsPlain(field.FieldType))
                {
                    continue;
                }
                object then = Value(entry[2], field.FieldType, now);
                if (!field.IsInitOnly)
                {
                    field.SetValue(null, then);
                }
                else if (!ReferenceEquals(now, then))
                {
                    throw new StateGraphException($"{field.DeclaringType?.Name}.{field.Name} cannot be replaced");
                }
            }
            while (_toFill.TryDequeue(out int id))
            {
                Fill(id);
            }
        }

        private void Claim(int id, object value)
        {
            _objects[id] = value;
            _claimed.Add(value);
            _toFill.Enqueue(id);
        }

        private object Object(int id, object standing)
        {
            if (_objects[id] != null)
            {
                return _objects[id];
            }
            Type type = _schemas[_bodies[id][0].GetInt32()].Type;
            Shape shape = ShapeOf(type);
            // A container or a wired object already in place is filled where it stands, so what the scene
            // connected to it stays connected.
            bool reuse = standing != null && standing.GetType() == type && !_claimed.Contains(standing)
                && (shape != Shape.Object ? shape != Shape.Array : _names.IsWired(type));
            object value = reuse ? standing
                : shape == Shape.Array ? Array.CreateInstance(type.GetElementType(), _bodies[id].GetArrayLength() - 1)
                : shape == Shape.Object ? RuntimeHelpers.GetUninitializedObject(type)
                : Activator.CreateInstance(type);
            Claim(id, value);
            return value;
        }

        private void Fill(int id)
        {
            object value = _objects[id];
            JsonElement body = _bodies[id];
            var (type, fields) = _schemas[body[0].GetInt32()];
            Shape shape = ShapeOf(type);
            if (shape == Shape.Object)
            {
                Type actual = value.GetType();
                if (actual != type)
                {
                    throw new StateGraphException($"the scene has a {actual.Name} where the record has a {type.Name}");
                }
                bool wired = _names.IsWired(type);
                int at = 1;
                foreach (FieldInfo field in fields)
                {
                    JsonElement entry = body[at++];
                    if (wired && typeof(Delegate).IsAssignableFrom(field.FieldType))
                    {
                        continue;
                    }
                    if (entry.ValueKind == JsonValueKind.String && !IsPlain(field.FieldType) && entry.ValueEquals(Scenery))
                    {
                        continue;
                    }
                    field.SetValue(value, Value(entry, field.FieldType, field.GetValue(value)));
                }
                return;
            }

            JsonElement[] items = body.EnumerateArray().Skip(1).ToArray();
            if (shape == Shape.Map)
            {
                Type[] pair = type.GetGenericArguments();
                var map = (IDictionary)value;
                map.Clear();
                for (int i = 0; i < items.Length; i += 2)
                {
                    map.Add(Value(items[i], pair[0], null), Value(items[i + 1], pair[1], null));
                }
                return;
            }
            Type item = type.IsArray ? type.GetElementType() : type.GetGenericArguments()[0];
            object[] contents = Array.ConvertAll(items, e => Value(e, item, null));
            switch (shape)
            {
                case Shape.Array:
                    for (int i = 0; i < contents.Length; i++)
                    {
                        ((Array)value).SetValue(contents[i], i);
                    }
                    break;
                case Shape.List:
                    var list = (IList)value;
                    list.Clear();
                    foreach (object element in contents)
                    {
                        list.Add(element);
                    }
                    break;
                default:
                    if (shape == Shape.Stack)
                    {
                        Array.Reverse(contents);   // written from the top down
                    }
                    type.GetMethod("Clear").Invoke(value, null);
                    MethodInfo add = type.GetMethod(shape switch { Shape.Set => "Add", Shape.Queue => "Enqueue", _ => "Push" });
                    foreach (object element in contents)
                    {
                        add.Invoke(value, new[] { element });
                    }
                    break;
            }
        }

        private object Value(JsonElement entry, Type declared, object standing)
        {
            if (entry.ValueKind == JsonValueKind.Null)
            {
                return declared.IsValueType && Nullable.GetUnderlyingType(declared) == null
                    ? throw new StateGraphException($"a {declared.Name} is missing") : null;
            }
            Type type = Nullable.GetUnderlyingType(declared) ?? declared;
            if (type == typeof(RandomNumberGenerator))
            {
                return new RandomNumberGenerator { Seed = entry[0].GetUInt64(), State = entry[1].GetUInt64() };
            }
            if (ShapeOf(type) == Shape.Dice)
            {
                return NewDice(SeedFor(_dice, entry.GetInt32()));
            }
            if (typeof(Delegate).IsAssignableFrom(type))
            {
                return Callback(entry, type, (Delegate)standing);
            }
            if (type.IsValueType || type == typeof(string) || type == typeof(StringName))
            {
                return Plain(entry, type);
            }
            if (entry.ValueKind == JsonValueKind.Object)
            {
                Variant data = GD.StrToVar(entry.GetProperty("var").GetString());
                return data.VariantType == Variant.Type.Array ? data.AsGodotArray() : data.AsGodotDictionary();
            }
            return entry.ValueKind switch
            {
                JsonValueKind.String => _names.Named(entry.GetString()),
                JsonValueKind.Array => Plain(entry[1], _schemas[entry[0].GetInt32()].Type),
                _ => Object(entry.GetInt32(), standing),
            };
        }

        private object Plain(JsonElement entry, Type type)
        {
            if (type.IsEnum)
            {
                return Enum.ToObject(type, entry.GetInt64());
            }
            if (type == typeof(Guid))
            {
                return entry.GetGuid();
            }
            if (type == typeof(StringName))
            {
                return new StringName(entry.GetString());
            }
            if (type == typeof(DateTime))
            {
                return DateTime.Parse(entry.GetString(), null, System.Globalization.DateTimeStyles.RoundtripKind);
            }
            switch (Type.GetTypeCode(type))
            {
                case TypeCode.Boolean: return entry.GetBoolean();
                case TypeCode.Int32: return entry.GetInt32();
                case TypeCode.Int64: return entry.GetInt64();
                case TypeCode.UInt32: return entry.GetUInt32();
                case TypeCode.UInt64: return entry.GetUInt64();
                case TypeCode.Int16: return entry.GetInt16();
                case TypeCode.UInt16: return entry.GetUInt16();
                case TypeCode.Byte: return entry.GetByte();
                case TypeCode.SByte: return entry.GetSByte();
                case TypeCode.Char: return (char)entry.GetInt32();
                case TypeCode.Decimal: return entry.GetDecimal();
                case TypeCode.String: return entry.GetString();
                case TypeCode.Single:
                    return entry.ValueKind == JsonValueKind.String
                        ? float.Parse(entry.GetString(), System.Globalization.CultureInfo.InvariantCulture) : entry.GetSingle();
                case TypeCode.Double:
                    return entry.ValueKind == JsonValueKind.String
                        ? double.Parse(entry.GetString(), System.Globalization.CultureInfo.InvariantCulture) : entry.GetDouble();
            }
            object value = RuntimeHelpers.GetUninitializedObject(type);
            FieldInfo[] fields = Array.Find(_schemas, s => s.Type == type).Fields
                ?? throw new StateGraphException($"the record does not say what a {type.Name} holds");
            for (int i = 0; i < fields.Length; i++)
            {
                fields[i].SetValue(value, Value(entry[i], fields[i].FieldType, null));
            }
            return value;
        }

        private Delegate Callback(JsonElement entry, Type type, Delegate standing)
        {
            Delegate all = null;
            foreach (JsonElement one in entry.EnumerateArray())
            {
                object target = Value(one[0], typeof(object), null);
                Type home = _schemas[one[1].GetInt32()].Type;
                string name = one[2].GetString();
                Type[] takes = type.GetMethod("Invoke").GetParameters().Select(p => p.ParameterType).ToArray();
                MethodInfo method = home.GetMethod(name, OwnInstance | BindingFlags.Static, null, takes, null)
                    ?? home.GetMethod(name, OwnInstance | BindingFlags.Static)
                    ?? throw new StateGraphException($"{home.Name} has no method {name} in this build");
                all = Delegate.Combine(all, Delegate.CreateDelegate(type, method.IsStatic ? null : target, method));
            }
            // A control that listens is not in the record. It connected itself when the scene opened.
            foreach (Delegate one in standing?.GetInvocationList() ?? Array.Empty<Delegate>())
            {
                if (one.Target is GodotObject node && !IsNameable(node.GetType()))
                {
                    all = Delegate.Combine(all, one);
                }
            }
            return all;
        }
    }
}
