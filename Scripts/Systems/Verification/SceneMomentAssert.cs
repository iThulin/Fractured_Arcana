using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

// ============================================================
// SceneMomentAssert.cs
//
// Purpose:        Assertions for docs/scene_moment_v1.md: the record of
//                 a web of objects comes back whole (shared objects,
//                 cycles, callbacks, every container, the dice), what
//                 cannot be recorded is refused, and a moment file is
//                 only used when it is whole and belongs to the save.
// Layer:          Verification
// Collaborators:  StateGraph.cs, SceneMoment.cs, SaveFiles.cs,
//                 SaveFileAssert.cs (runs it)
// See:            docs/scene_moment_v1.md section 9
// ============================================================

public static class SceneMomentAssert
{
    private const string Path = "user://moment_assert.json";

    private enum Mood { Calm, Angry }

    private struct Pair
    {
        public int Number;
        public Thing Thing;
    }

    private class Thing
    {
        public string Name = "";
        public Thing Next;
        public Vector2I At;
        private int _hidden;
        public void Hide(int value) => _hidden = value;
        public int Shown => _hidden;
    }

    private sealed class LoudThing : Thing
    {
        public int Volume;
    }

    private sealed class Place
    {
        public string Name = "";
    }

    private sealed class World
    {
        public static int Rounds;

        public readonly List<Thing> Things = new();
        public Dictionary<Thing, int> Scores = new();
        public HashSet<Vector2I> Tiles = new();
        public Queue<string> Waiting = new();
        public Stack<int> Pile = new();
        public Thing[] Row;
        public (int A, string B) Both;
        public Pair Pair;
        public int? Maybe, Never;
        public Mood Mood;
        public float Exact;
        public Place Here;
        public Action<int> Told;
        public Func<int> Asked;
        public System.Random Dice = new(1);
        [NotSaved] public string Drawn = "";
        public int Heard;
        public void Hear(int value) => Heard += value;
    }

    /// <summary>One place stands for everything that has an identity outside the record.</summary>
    private sealed class Names : IStateNames
    {
        private readonly Place _place;
        public Names(Place place) => _place = place;
        public string NameOf(object value) => ReferenceEquals(value, _place) ? "place" : null;
        public object Named(string name) => name == "place" ? _place : throw new StateGraphException($"nothing is called {name}");
        public bool IsWired(Type type) => false;
    }

    private sealed class Unsaveable
    {
        public System.IO.MemoryStream Stream = new();
    }

    public static bool AssertAll()
    {
        var sb = new StringBuilder();
        sb.AppendLine("=== SCENE MOMENT ASSERTIONS ===");
        bool ok = AssertGraph(sb);
        ok &= AssertRefusals(sb);
        ok &= AssertFile(sb);
        ok &= AssertSetPiece(sb);
        sb.AppendLine(ok ? "RESULT: ALL PASSED." : "RESULT: FAILURES ABOVE.");
        GD.Print(sb.ToString());
        if (!ok)
        {
            GD.PushError("[SceneMomentAssert] Assertion FAILED. See Output panel.");
        }
        return ok;
    }

    private static bool Check(StringBuilder sb, string what, bool pass)
    {
        sb.AppendLine($"  [{(pass ? "PASS" : "FAIL")}] {what}");
        return pass;
    }

    private static readonly StaticRoot[] Statics = { new(typeof(World), nameof(World.Rounds)) };

    private static bool AssertGraph(StringBuilder sb)
    {
        var place = new Place { Name = "here" };
        var a = new Thing { Name = "a \"quoted\"\nline", At = new Vector2I(3, -4) };
        var b = new LoudThing { Name = "b", Volume = 7, Next = a };
        a.Next = b;
        a.Hide(12);
        var src = new World
        {
            Row = new[] { b, null, a },
            Both = (4, "four"),
            Pair = new Pair { Number = 9, Thing = b },
            Maybe = 0,
            Mood = Mood.Angry,
            Exact = 0.1f + 0.2f,
            Here = place,
            Drawn = "old",
        };
        src.Things.AddRange(new[] { a, b, a });
        src.Scores[b] = 5;
        src.Tiles.Add(new Vector2I(1, 2));
        src.Waiting.Enqueue("first");
        src.Waiting.Enqueue("second");
        src.Pile.Push(1);
        src.Pile.Push(2);
        src.Told += src.Hear;
        int step = 3;
        src.Asked = () => step;
        World.Rounds = 6;

        StateGraph.Record record = StateGraph.Write(new Names(place), new object[] { src }, Statics);
        record.Reseed(77);
        int[] rolls = Enumerable.Range(0, 5).Select(_ => src.Dice.Next(1000)).ToArray();
        World.Rounds = 0;

        var back = new World { Drawn = "new" };
        StateGraph.Read(record.Json, new Names(place), new object[] { back }, 77);
        Thing one = back.Things.Count == 3 ? back.Things[0] : new Thing();

        bool ok = Check(sb, "one object pointed at from four places is still one object, and a ring of two still closes",
            back.Things.Count == 3 && ReferenceEquals(one, back.Things[2]) && ReferenceEquals(one, back.Row[2])
            && ReferenceEquals(one.Next.Next, one) && ReferenceEquals(back.Pair.Thing, one.Next));
        ok &= Check(sb, "text, private fields, derived classes and engine values come back",
            one.Name == a.Name && one.Shown == 12 && one.At == a.At && one.Next is LoudThing { Volume: 7 });
        ok &= Check(sb, "every container comes back in order",
            back.Scores.Count == 1 && back.Scores[one.Next] == 5 && back.Tiles.Contains(new Vector2I(1, 2))
            && back.Waiting.SequenceEqual(new[] { "first", "second" }) && back.Pile.SequenceEqual(new[] { 2, 1 })
            && back.Row.Length == 3 && back.Row[1] == null);
        ok &= Check(sb, "tuples, structs, optional values, enums and fractions come back exactly",
            back.Both == (4, "four") && back.Pair.Number == 9 && back.Maybe == 0 && back.Never == null
            && back.Mood == Mood.Angry && back.Exact == src.Exact);
        back.Told?.Invoke(5);
        ok &= Check(sb, "callbacks call the objects that came back", back.Heard == 5 && src.Heard == 0 && back.Asked?.Invoke() == 3);
        ok &= Check(sb, "a named object is the one already there, and a drawn field is left alone",
            ReferenceEquals(back.Here, place) && back.Drawn == "new");
        ok &= Check(sb, "statics come back", World.Rounds == 6);
        ok &= Check(sb, "the dice roll on as they would have",
            Enumerable.Range(0, 5).Select(_ => back.Dice.Next(1000)).SequenceEqual(rolls));

        var again = new World();
        StateGraph.Read(record.Json, new Names(place), new object[] { again }, 77);
        ok &= Check(sb, "a record made of what came back is the same record",
            StateGraph.Write(new Names(place), new object[] { again }, Statics).Json == record.Json);
        World.Rounds = 0;
        return ok;
    }

    private static bool AssertRefusals(StringBuilder sb)
    {
        bool refused = false;
        try
        {
            StateGraph.Write(new Names(null), new object[] { new Unsaveable() }, Array.Empty<StaticRoot>());
        }
        catch (StateGraphException)
        {
            refused = true;
        }
        bool ok = Check(sb, "a field that cannot be recorded is refused, not skipped", refused);

        string json = StateGraph.Write(new Names(null), new object[] { new Thing() }, Array.Empty<StaticRoot>()).Json;
        ok &= Check(sb, "a record of this build can be read", StateGraph.WhyUnreadable(json, StateGraph.Build) == "");
        ok &= Check(sb, "a record that names something this build lacks cannot",
            StateGraph.WhyUnreadable(json.Replace("_hidden", "_gone"), "another build") != "");
        return ok;
    }

    private static string Text(long serial, string state) =>
        new SceneMoment { SaveSerial = serial, Kind = SceneMoment.Fight, Scene = "res://x.tscn", Dice = ulong.MaxValue,
            UnitNames = { "Wizard" }, Launch = "{}", State = state }.ToText();

    private static bool AssertFile(StringBuilder sb)
    {
        Wipe();
        bool ok = Check(sb, "no file is no moment", SaveFiles.ReadMoment(Path, 4) == null);
        SaveFiles.WriteMoment(Path, Text(4, "[1]"));
        SceneMoment back = SaveFiles.ReadMoment(Path, 4);
        ok &= Check(sb, "a moment round-trips", back != null && back.SaveSerial == 4 && back.Kind == SceneMoment.Fight
            && back.Scene == "res://x.tscn" && back.Dice == ulong.MaxValue && back.UnitNames.SequenceEqual(new[] { "Wizard" })
            && back.Launch == "{}" && back.State == "[1]");
        ok &= Check(sb, "a moment of another save is not used", SaveFiles.ReadMoment(Path, 5) == null);

        SaveFiles.WriteMoment(Path, Text(4, "[2]"));
        ok &= Check(sb, "the newer moment is used", SaveFiles.ReadMoment(Path, 4)?.State == "[2]");
        string cut = Text(4, "[3]");
        using (var file = FileAccess.Open(Path + SaveFiles.NewSuffix, FileAccess.ModeFlags.Write))
        {
            file.StoreString(cut[..(cut.Length - 6)]);
        }
        ok &= Check(sb, "power lost while writing one leaves the last whole one", SaveFiles.ReadMoment(Path, 4)?.State == "[2]");
        SaveFiles.Delete(Path);
        ok &= Check(sb, "power lost while swapping leaves the one before", SaveFiles.ReadMoment(Path, 4)?.State == "[1]");
        Wipe();
        return ok;
    }

    /// <summary>docs/archmage_set_pieces_v1.md: the state of a set piece, and the record it starts again from.</summary>
    private static bool AssertSetPiece(StringBuilder sb)
    {
        var src = new SetPieceState { Id = "conductor", StageRounds = 3, CheckpointDue = false, Marked = 1, NextTask = 2,
            Raised = 3, Voice = 5, VoicesDue = true, FellAt = new Vector2I(-3, 7),
            Ring = 4, Awake = true };
        src.Noted.Add(Guid.NewGuid());
        src.CardsCast.Add("spark");
        src.Storm.Add(new Vector2I(1, 2));
        src.Ground.AddRange(new[] { new Vector2I(3, 0), new Vector2I(-6, 3) });
        src.Names.AddRange(new[] { "Pell", "Vane" });
        src.Tasks.Add(new SetPieceTask { Name = "Tam", Site = new Vector2I(4, -2), Done = true });
        src.Tasks.Add(new SetPieceTask { Name = "Kate", Site = new Vector2I(5, 1) });
        string json = StateGraph.Write(new Names(null), new object[] { src }, Array.Empty<StaticRoot>()).Json;
        var back = new SetPieceState();
        StateGraph.Read(json, new Names(null), new object[] { back }, 1);
        bool ok = Check(sb, "a set piece's state comes back", back.Id == "conductor" && back.StageRounds == 3 && !back.CheckpointDue
            && back.Marked == 1 && back.NextTask == 2 && back.Names.SequenceEqual(src.Names) && back.Tasks.Count == 2
            && back.Tasks[0].Name == "Tam" && back.Tasks[0].Done && back.Tasks[0].Site == new Vector2I(4, -2)
            && back.Tasks[1].Name == "Kate" && !back.Tasks[1].Done && back.Tasks[1].Unit == null
            && back.Raised == 3 && back.Voice == 5 && back.VoicesDue && back.FellAt == new Vector2I(-3, 7)
            && back.Ring == 4 && back.Awake && back.Noted.SequenceEqual(src.Noted)
            && back.CardsCast.SequenceEqual(src.CardsCast) && back.Storm.SequenceEqual(src.Storm) && back.Ground.SequenceEqual(src.Ground)
            && StateGraph.Write(new Names(null), new object[] { back }, Array.Empty<StaticRoot>()).Json == json);

        Wipe();
        SaveFiles.WriteMoment(Path, new SceneMoment { Kind = SceneMoment.Fight, LaunchDice = 11, State = "[gate]" }.ToText());
        ok &= Check(sb, "a gate is used by the fight that made it", SaveFiles.ReadMoment(Path, m => m.LaunchDice == 11)?.State == "[gate]");
        ok &= Check(sb, "and by no other", SaveFiles.ReadMoment(Path, m => m.LaunchDice == 12) == null);
        Wipe();
        return ok;
    }

    private static void Wipe()
    {
        foreach (string suffix in new[] { "", SaveFiles.NewSuffix, SaveFiles.BackupSuffix })
        {
            SaveFiles.Delete(Path + suffix);
        }
    }
}
