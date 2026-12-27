using Godot;
using System;
using System.Collections.Generic;
using System.Text.Json;

// ============================================================
// JsonCardLoader.cs
//
// Purpose:        Parses card JSON from Data/Cards/ into runtime
//                 Card / CardHalf instances, and hosts the registry
//                 that maps JSON "type" strings to IEffect /
//                 IPredicate / ITargetSelector factories.
// Layer:          Loader
// Collaborators:  CardRuntime.cs (Card, CardHalf, PlaySpeed),
//                 ScriptingInterfaces.cs (IEffect, IPredicate, ITargetSelector),
//                 CardDatabase.cs (consumer of LoadAll),
//                 Schemas/card.schema.json (the JSON contract)
// See:            README §5 (Card Schema Reference),
//                 README §7 (the "Effect Types Must Be Registered" gotcha),
//                 README §4.1 (Adding a Card)
// ============================================================
//
// Status gate (Phase 3): every card JSON declares a `status` field.
//   "ready" → always loaded into the CardDatabase
//   "wip"   → loaded only when devMode = true (passed to LoadAll)
//   "stub"  → never loaded
// Missing status is treated as "stub" with a printed warning, so old
// placeholder cards cannot sneak into a release build.

/// <summary>
/// Process-wide registry mapping JSON `type` keys to factory delegates that
/// construct the corresponding <see cref="IEffect"/>, <see cref="IPredicate"/>, or
/// <see cref="ITargetSelector"/>. Populate via <see cref="RegisterBuiltins"/> once
/// at startup; cards loaded by <see cref="JsonCardLoader"/> resolve their type strings
/// through these tables. Adding a new effect/predicate/targeter requires a
/// corresponding <c>Register*</c> call here (see README §7).
/// </summary>
public static partial class CardScriptRegistry
{
    private static readonly Dictionary<string, Func<JsonElement, IEffect>> _effects = new();
    private static readonly Dictionary<string, Func<JsonElement, IPredicate>> _predicates = new();
    private static readonly Dictionary<string, Func<JsonElement, ITargetSelector>> _targeters = new();

    /// <summary>Registers a factory that builds an <see cref="IEffect"/> from a JSON node. Keys are normalized to lowercase so JSON casing does not matter.</summary>
    public static void RegisterEffect(string key, Func<JsonElement, IEffect> factory)
        => _effects[key.ToLowerInvariant()] = factory;

    /// <summary>Registers a factory that builds an <see cref="IPredicate"/> from a JSON node. Keys are normalized to lowercase.</summary>
    public static void RegisterPredicate(string key, Func<JsonElement, IPredicate> factory)
        => _predicates[key.ToLowerInvariant()] = factory;

    /// <summary>Registers a factory that builds an <see cref="ITargetSelector"/> from a JSON node. Keys are normalized to lowercase.</summary>
    public static void RegisterTargeter(string key, Func<JsonElement, ITargetSelector> factory)
        => _targeters[key.ToLowerInvariant()] = factory;

    /// <summary>
    /// Resolves a JSON effect node to a concrete <see cref="IEffect"/>. Unknown or
    /// missing `type` values fall back to <see cref="EmptyEffect"/> with an error
    /// logged to the Godot console. Cards never crash the loader, they just no-op.
    /// </summary>
    public static IEffect BuildEffect(JsonElement node)
    {
        if (node.ValueKind == JsonValueKind.Null)
            return new EmptyEffect();
        var type = node.GetProperty("type").GetString()?.ToLowerInvariant();
        if (type == null || !_effects.TryGetValue(type, out var factory))
        {
            GD.PrintErr($"[CardLoader] Unknown effect type '{type}'. Using EmptyEffect.");
            return new EmptyEffect();
        }
        return factory(node);
    }

    /// <summary>
    /// Resolves a JSON predicate node to a concrete <see cref="IPredicate"/>. Unknown
    /// or missing `type` values fall back to <see cref="AlwaysTrue"/> with an error
    /// logged. A missing predicate is safer than a hard failure.
    /// </summary>
    public static IPredicate BuildPredicate(JsonElement node)
    {
        if (node.ValueKind == JsonValueKind.Null)
            return new AlwaysTrue();
        var type = node.GetProperty("type").GetString()?.ToLowerInvariant();
        if (type == null || !_predicates.TryGetValue(type, out var factory))
        {
            GD.PrintErr($"[CardLoader] Unknown predicate type '{type}'. Defaulting to AlwaysTrue.");
            return new AlwaysTrue();
        }
        return factory(node);
    }

    /// <summary>A true/false key that is off when the card leaves it out.</summary>
    private static bool Flag(JsonElement n, string key)
        => n.TryGetProperty(key, out var v) && v.ValueKind == JsonValueKind.True;

    /// <summary>
    /// Shared builder for prepare_glyph / prepare_glyph_area / cascade_glyph.
    /// </summary>
    private static PrepareGlyphEffect BuildPrepareGlyph(JsonElement n, bool area, int cascade)
    {
        int Geti(string k, int d = 0) => n.TryGetProperty(k, out var v) ? v.GetInt32() : d;
        bool Getb(string k) => n.TryGetProperty(k, out var v) && v.GetBoolean();
        string Gets(string k) => n.TryGetProperty(k, out var v) ? v.GetString() : null;

        int dmg = Geti("damage");
        bool hasAlly = n.TryGetProperty("ally_armor", out _) || n.TryGetProperty("ally_shield", out _)
                    || n.TryGetProperty("ally_damage", out _) || n.TryGetProperty("ally_mana", out _);

        GlyphTrigger trigger = Gets("trigger") switch
        {
            "start_of_turn" => GlyphTrigger.StartOfTurn,
            "ally_enter" => GlyphTrigger.AllyEnter,
            "spell_cast_near" => GlyphTrigger.SpellCastNear,
            "self_stand" => GlyphTrigger.SelfStand,
            "manual" => GlyphTrigger.Manual,
            "enter" => GlyphTrigger.Enter,
            _ => (hasAlly && dmg == 0) ? GlyphTrigger.AllyEnter : GlyphTrigger.Enter
        };

        return new PrepareGlyphEffect
        {
            Trigger = trigger,
            Damage = dmg,
            Status = Gets("status"),
            StatusDuration = Geti("status_duration", 1),
            Duration = Geti("duration", -1),
            Reusable = Getb("reusable"),
            Invisible = Getb("invisible"),
            Radius = Geti("radius"),
            Count = Geti("count", 1),
            CascadeSpread = cascade,
            EmptyOnly = Getb("empty_only"),
            AtOrigin = Getb("at_origin"),
            Area = area,
            AllyArmor = Geti("ally_armor"),
            AllyShield = Geti("ally_shield"),
            AllyDamage = Geti("ally_damage"),
            AllyMana = Geti("ally_mana"),
            OwnerDraw = Geti("on_trigger_draw"),
            OwnerMana = Geti("on_trigger_mana"),
            OwnerWeave = Geti("on_trigger_weave"),
            OwnerHeal = Geti("heal_caster"),
            // Slice 12a
            InstantCopies = Getb("instant_copies"),
            HaltsMovement = Getb("halt_movement"),
            NameOnTrigger = n.TryGetProperty("name_on_trigger", out var nt)
                ? (nt.ValueKind == JsonValueKind.True ? dmg : nt.ValueKind == JsonValueKind.Number ? nt.GetInt32() : 0)
                : 0,
            CasterCostReduction = Geti("caster_cost_reduction"),
            CasterDamage = Geti("caster_damage"),
            CasterWeavePerTurn = Geti("caster_weave_per_turn"),
            AllyHealPerTurn = Geti("ally_heal_per_turn"),
            Layers = n.TryGetProperty("layers", out var ly) ? ly.GetInt32() : 0,
            Pair = n.TryGetProperty("pair", out var pr) && pr.ValueKind == JsonValueKind.True,
            SpawnGlyphDamage = n.TryGetProperty("on_trigger_spawn_glyph", out var sg)
                ? (sg.ValueKind == JsonValueKind.True ? 3 : sg.ValueKind == JsonValueKind.Number ? sg.GetInt32() : 0)
                : 0,
        };
    }

    /// <summary>
    /// Resolves a JSON targeting node to a concrete <see cref="ITargetSelector"/>.
    /// Returns null (no targeting) for missing or unknown types. The caller is
    /// expected to handle a null targeter as "global / no target".
    /// </summary>
    public static ITargetSelector BuildTargeter(JsonElement node)
    {
        if (node.ValueKind == JsonValueKind.Null)
            return null;
        var type = node.GetProperty("type").GetString()?.ToLowerInvariant();
        if (type == null || !_targeters.TryGetValue(type, out var factory))
        {
            GD.PrintErr($"[CardLoader] Unknown targeter type '{type}'. No targeting.");
            return null;
        }
        return factory(node);
    }

    /// <summary>
    /// Registers every built-in effect, predicate, and targeter factory. Call exactly
    /// once at startup before <see cref="JsonCardLoader.LoadAll"/> runs. When adding a
    /// new effect type, you must (a) implement the <see cref="IEffect"/> class,
    /// (b) add a <c>RegisterEffect</c> call here, and (c) add the type to
    /// <c>Schemas/card.schema.json</c>'s examples list. Skipping (b) is the most common
    /// "card silently no-ops" bug (see README §7).
    /// </summary>
    public static void RegisterBuiltins()
    {
        // ═══════════════════════════════════════════════════════════
        // COMPOSITE EFFECTS
        // ═══════════════════════════════════════════════════════════

        // Sequence:
        // { "type": "sequence", "steps": [ { ...effect... }, { ...effect... }, ... ] }
        RegisterEffect("sequence", n =>
        {
            var steps = new List<IEffect>();
            foreach (var step in n.GetProperty("steps").EnumerateArray())
                steps.Add(BuildEffect(step));
            return new SequenceEffect(steps.ToArray());
        });

        // Conditional:
        // { "type": "conditional", "if": { ...predicate... }, "then": { ...effect... }, "else": { ...effect... } }
        RegisterEffect("conditional", n =>
        {
            var pred = BuildPredicate(n.GetProperty("if"));
            var then = BuildEffect(n.GetProperty("then"));
            IEffect elseE = n.TryGetProperty("else", out var el) ? BuildEffect(el) : null;
            return new ConditionalEffect(pred, then, elseE);
        });

        // For each target in the current TargetSet, run the child effect with that single target
        // { "type": "for_each_target", "do": { ...effect... } }
        RegisterEffect("for_each_target", n =>
            new ForEachTargetEffect(BuildEffect(n.GetProperty("do"))));

        // Choose One: cast-time modal (2026-07-29). Exactly one option resolves,
        // picked by the player before the cast is paid (CombatManager mode picker).
        // { "type": "choose_one", "options": [
        //     { "label": "...", "description": "...", "effect": { ... } }, ... ] }
        RegisterEffect("choose_one", n =>
        {
            var effects = new List<IEffect>();
            var labels = new List<string>();
            var descriptions = new List<string>();
            foreach (var opt in n.GetProperty("options").EnumerateArray())
            {
                effects.Add(BuildEffect(opt.GetProperty("effect")));
                labels.Add(opt.TryGetProperty("label", out var l)
                    ? l.GetString() : $"Option {effects.Count}");
                descriptions.Add(opt.TryGetProperty("description", out var d)
                    ? d.GetString() : "");
            }
            return new ChooseOneEffect
            {
                Options = effects.ToArray(),
                Labels = labels.ToArray(),
                Descriptions = descriptions.ToArray(),
            };
        });

        // Seek: filtered tutor over the top of the deck (2026-07-29).
        // { "type": "seek", "look": n, "keep": n, "filter_tag": "construct",
        //   "charge_per_bottomed": n }
        RegisterEffect("seek", n =>
        {
            int look = n.TryGetProperty("look", out var l) ? l.GetInt32() : 5;
            int keep = n.TryGetProperty("keep", out var k) ? k.GetInt32() : 1;
            string tag = n.TryGetProperty("filter_tag", out var f) ? f.GetString() : null;
            int cpb = n.TryGetProperty("charge_per_bottomed", out var c) ? c.GetInt32() : 0;
            return new SeekEffect(look, keep, tag, cpb).WithTag("CardDraw");
        });

        // Foretell: delayed hand (2026-07-29). Set-aside cards arrive next turn
        // with a per-card discount. { "type": "foretell", "look": n, "set_aside": n,
        //   "discount": n }
        RegisterEffect("foretell", n =>
        {
            int look = n.TryGetProperty("look", out var l) ? l.GetInt32() : 3;
            int aside = n.TryGetProperty("set_aside", out var a) ? a.GetInt32() : 1;
            int discount = n.TryGetProperty("discount", out var d) ? d.GetInt32() : 0;
            return new ForetellEffect(look, aside, discount).WithTag("CardDraw");
        });

        // Remembrance: exile from discard, leave memorials (2026-07-29).
        // { "type": "exile_discard_for_memorial", "count": n, "strength": "solid" }
        RegisterEffect("exile_discard_for_memorial", n =>
        {
            int count = n.TryGetProperty("count", out var c) ? c.GetInt32() : 1;
            string strengthStr = n.TryGetProperty("strength", out var st) ? st.GetString() : "solid";
            var strength = strengthStr?.ToLowerInvariant() switch
            {
                "faint" => MemorialStrength.Faint,
                "strong" => MemorialStrength.Strong,
                _ => MemorialStrength.Solid,
            };
            return new ExileDiscardForMemorialEffect(count, strength)
            {
                Grief = Int(n, "grief", 1),
                DamagePerName = Int(n, "damage_per_name", 0),
                AtTarget = Flag(n, "at_target"),
                LeaveMemorial = !n.TryGetProperty("memorial", out var lm) || lm.GetBoolean(),
            }.WithTag("Memorial");
        });

        RegisterEffect("empty", _ => new EmptyEffect());

        // Retarget: run a new targeter mid-sequence, execute child effect
        // { "type": "retarget", "targeting": { ... }, "do": { ... }, "chains": n }
        // "chains" repeats the pick n times; nearest_to_target never picks the same unit twice.
        RegisterEffect("retarget", n =>
        {
            var targeter = BuildTargeter(n.GetProperty("targeting"));
            var child = BuildEffect(n.GetProperty("do"));
            return new RetargetEffect(targeter, child) { Chains = n.TryGetProperty("chains", out var ch) ? ch.GetInt32() : 1 };
        });

        // ═══════════════════════════════════════════════════════════
        // CORE LEAF EFFECTS
        // ═══════════════════════════════════════════════════════════

        // Damage: { "type": "damage", "amount": n }
        RegisterEffect("damage", n =>
            new DealDamageEffect(n.GetProperty("amount").GetInt32()).WithTag("Damage"));

        // Distance damage: { "type": "damage_by_distance", "min": n, "max": n, "per_tile": n }
        RegisterEffect("damage_by_distance", n =>
        {
            int min = n.TryGetProperty("min", out var mn) ? mn.GetInt32() : 1;
            int max = n.TryGetProperty("max", out var mx) ? mx.GetInt32() : 99;
            int perTile = n.TryGetProperty("per_tile", out var pt) ? pt.GetInt32() : 1;
            return new DistanceDamageEffect(min, max, perTile).WithTag("Damage");
        });

        // AoE all: { "type": "aoe_all", "radius": n, "damage": n }
        RegisterEffect("aoe_all", n =>
        {
            int radius = n.TryGetProperty("radius", out var r) ? r.GetInt32() : 3;
            int damage = n.TryGetProperty("damage", out var d) ? d.GetInt32() : 4;
            return new AoeAllEffect(radius, damage).WithTag("Damage");
        });

        // Move: { "type": "move", "tiles": n }
        RegisterEffect("move", n =>
            new DashEffect(n.GetProperty("tiles").GetInt32()).WithTag("Movement"));

        // Teleport: { "type": "teleport" }
        RegisterEffect("teleport", _ => new TeleportEffect().WithTag("Movement"));

        // Draw: { "type": "draw", "count": n }
        RegisterEffect("draw", n =>
            new DrawCardsEffect(n.GetProperty("count").GetInt32()).WithTag("CardDraw"));

        // Shield, armor and heal go to the caster unless "to_target" is true.
        // Shield: { "type": "shield", "amount": n, "to_target": bool }
        RegisterEffect("shield", n =>
            new GiveShieldEffect(n.GetProperty("amount").GetInt32()) { ToTarget = Flag(n, "to_target"), BecomesArmor = Flag(n, "persist_as_armor") }.WithTag("Defense"));

        // Armor: { "type": "armor", "amount": n }
        RegisterEffect("armor", n =>
            new GiveArmorEffect(n.GetProperty("amount").GetInt32()) { ToTarget = Flag(n, "to_target") }.WithTag("Defense"));

        // Grant armor to target: { "type": "grant_armor", "amount": n }
        RegisterEffect("grant_armor", n =>
            new GiveTargetArmorEffect(n.GetProperty("amount").GetInt32()).WithTag("Defense"));

        // Armor per target: { "type": "armor_per_target", "amount": n }
        RegisterEffect("armor_per_target", n =>
        {
            int amount = n.TryGetProperty("amount", out var a) ? a.GetInt32() : 2;
            return new ArmorPerTargetEffect(amount).WithTag("Defense");
        });

        // Summon: { "type": "summon", "unit": "kind", "count": n }
        RegisterEffect("summon", n =>
        {
            var kind = n.GetProperty("unit").GetString();
            var count = n.TryGetProperty("count", out var c) ? c.GetInt32() : 1;
            int hpB = n.TryGetProperty("hp_bonus", out var hb) ? hb.GetInt32() : 0;
            int dmgB = n.TryGetProperty("damage_bonus", out var db) ? db.GetInt32() : 0;
            return new SummonEffect(kind, count, hpB, dmgB).WithTag("Summon");
        });

        // Create rubble: { "type": "create_rubble" }
        RegisterEffect("create_rubble", _ => new CreateRubbleEffect().WithTag("Terrain"));

        // Raise terrain: { "type": "raise_terrain", "height": n }
        RegisterEffect("raise_terrain", n =>
        {
            int height = n.TryGetProperty("height", out var h) ? h.GetInt32() : 1;
            return new RaiseTerrainEffect(height).WithTag("Terrain");
        });

        // Mana gain: { "type": "mana_gain", "amount": n }
        RegisterEffect("mana_gain", n =>
            new ManaGainEffect(n.GetProperty("amount").GetInt32()).WithTag("Mana"));

        // Mana per nearby element: { "type": "mana_per_nearby_element", "radius": n }
        RegisterEffect("mana_per_nearby_element", n =>
        {
            int radius = n.TryGetProperty("radius", out var r) ? r.GetInt32() : 3;
            return new ManaPerNearbyElementEffect(radius).WithTag("Mana");
        });

        // Self damage: { "type": "self_damage", "amount": n }
        RegisterEffect("self_damage", n =>
            new SelfDamageEffect(n.GetProperty("amount").GetInt32()).WithTag("SelfDamage"));

        // Heal: { "type": "heal", "amount": n }
        RegisterEffect("heal", n =>
            new HealEffect(n.GetProperty("amount").GetInt32()) { ToTarget = Flag(n, "to_target") }.WithTag("Heal"));

        // Imbue tile: { "type": "imbue_tile", "element": "fire", "bonus_damage": n }
        RegisterEffect("imbue_tile", n =>
        {
            var element = n.GetProperty("element").GetString();
            var bonus = n.TryGetProperty("bonus_damage", out var bd) ? bd.GetInt32() : 0;
            return new ImbueTileEffect(element, bonus)
            {
                EntryDamage = n.TryGetProperty("entry_damage", out var ed) ? ed.GetInt32() : 0,
                SlowOnEntry = Flag(n, "slow_on_entry"),
                LandingOnly = Flag(n, "landing_only"),
            }.WithTag("Terrain");
        });

        // Imbue area: { "type": "imbue_area", "element": "fire", "radius": n }
        RegisterEffect("imbue_area", n =>
        {
            var element = n.GetProperty("element").GetString();
            int radius = n.TryGetProperty("radius", out var r) ? r.GetInt32() : 2;
            return new ImbueAreaEffect(element, radius).WithTag("Terrain");
        });

        // Imbue all tiles opposed: { "type": "imbue_all_tiles_opposed" }
        // (deterministic Ragnarok, 2026-10-02). The old random key stays as an alias.
        RegisterEffect("imbue_all_tiles_opposed", _ =>
            new ImbueAllTilesOpposedEffect().WithTag("Terrain"));
        RegisterEffect("imbue_all_tiles_random", _ =>
            new ImbueAllTilesOpposedEffect().WithTag("Terrain"));

        // Place glyph: { "type": "place_glyph", "damage": n, "status": "slowed", "duration": n }
        RegisterEffect("place_glyph", n =>
        {
            int damage = n.TryGetProperty("damage", out var d) ? d.GetInt32() : 3;
            string status = n.TryGetProperty("status", out var sv) ? sv.GetString() : null;
            int duration = n.TryGetProperty("duration", out var dur) ? dur.GetInt32() : 1;
            return new PlaceGlyphEffect(damage, status, duration).WithTag("Terrain");
        });

        // Apply status: { "type": "apply_status", "status": "frozen", "duration": n }
        RegisterEffect("apply_status", n =>
        {
            var status = n.GetProperty("status").GetString();
            var duration = n.TryGetProperty("duration", out var d) ? d.GetInt32() : 1;
            int amount = n.TryGetProperty("amount", out var am) ? am.GetInt32() : 0;
            return new ApplyStatusEffect(status, duration) { Amount = amount }.WithTag("Status");
        });

        // Cleanse debuffs: { "type": "cleanse_debuffs" }
        RegisterEffect("cleanse_debuffs", _ =>
            new CleanseDebuffsEffect().WithTag("Utility"));

        // Push: { "type": "push", "tiles": n, "collision_damage": m }
        RegisterEffect("push", n =>
        {
            int tiles = n.GetProperty("tiles").GetInt32();
            int collisionDmg = n.TryGetProperty("collision_damage", out var cd) ? cd.GetInt32() : 0;
            return new PushEffect(tiles, collisionDmg).WithTag("Movement");
        });

        // Push + damage: { "type": "push_damage", "tiles": n, "damage_per_tile": m,
        //                  "aimed": bool }  (aimed pairs with a unit_then_direction targeter)
        RegisterEffect("push_damage", n =>
        {
            int tiles = n.TryGetProperty("tiles", out var t) ? t.GetInt32() : 1;
            int dmgPerTile = n.TryGetProperty("damage_per_tile", out var d) ? d.GetInt32() : 0;
            bool aimed = n.TryGetProperty("aimed", out var am) && am.GetBoolean();
            return new PushDamageEffect(tiles, dmgPerTile, aimed).WithTag("Movement");
        });

        // Pull: { "type": "pull", "tiles": n }
        // Aimed displacement (2026-07-28). Pair with a unit_then_* targeter.
        // { "type": "push_aimed", "tiles": n, "collision_damage": n, "damage": n }
        RegisterEffect("push_aimed", n =>
        {
            int tiles = n.TryGetProperty("tiles", out var t) ? t.GetInt32() : 2;
            int cd = n.TryGetProperty("collision_damage", out var c) ? c.GetInt32() : 0;
            int dmg = n.TryGetProperty("damage", out var dm) ? dm.GetInt32() : 0;
            return new PushAimedEffect(tiles, cd, dmg).WithTag("Displace");
        });

        // { "type": "move_to_tile", "ends_turn": bool }
        RegisterEffect("move_to_tile", n =>
        {
            bool endsTurn = n.TryGetProperty("ends_turn", out var e) && e.GetBoolean();
            return new MoveToTileEffect(endsTurn).WithTag("Displace");
        });

        RegisterEffect("pull", n =>
        {
            int tiles = n.TryGetProperty("tiles", out var t) ? t.GetInt32() : 2;
            return new PullEffect(tiles).WithTag("Movement");
        });

        // Pull + damage: { "type": "pull_damage", "tiles": n, "damage_per_tile": m }
        RegisterEffect("pull_damage", n =>
        {
            int tiles = n.TryGetProperty("tiles", out var t) ? t.GetInt32() : 2;
            int dmgPerTile = n.TryGetProperty("damage_per_tile", out var d) ? d.GetInt32() : 0;
            return new PullDamageEffect(tiles, dmgPerTile).WithTag("Movement");
        });

        // Imbue + move: { "type": "imbue_path", "element": "ice", "move": n, "armor_per_tile": m }
        RegisterEffect("imbue_path", n =>
        {
            var element = n.GetProperty("element").GetString();
            int moveTiles = n.TryGetProperty("move", out var m) ? m.GetInt32() : 0;
            int armorPerTile = n.TryGetProperty("armor_per_tile", out var a) ? a.GetInt32() : 0;
            return new ImbuePathEffect(element, moveTiles, armorPerTile)
            {
                SlowOnEntry = Flag(n, "slow_on_entry"),
                Adjacent = Flag(n, "adjacent"),
            };
        });

        // Remove armor: { "type": "remove_armor", "amount": n }
        RegisterEffect("remove_armor", n =>
        {
            int amount = n.TryGetProperty("amount", out var a) ? a.GetInt32() : 0;
            return new RemoveArmorEffect(amount).WithTag("Debuff");
        });

        // Remove status: { "type": "remove_status" } or { "type": "remove_status", "status": "frozen" }
        RegisterEffect("remove_status", n =>
        {
            string status = n.TryGetProperty("status", out var sv) ? sv.GetString() : null;
            return new RemoveStatusEffect(status).WithTag("Utility");
        });

        // Consume element tile: { "type": "consume_element_tile", "element": "fire", "radius": n, "damage": m }
        RegisterEffect("consume_element_tile", n =>
        {
            var element = n.GetProperty("element").GetString();
            int radius = n.TryGetProperty("radius", out var r) ? r.GetInt32() : 2;
            int damage = n.TryGetProperty("damage", out var d) ? d.GetInt32() : 7;
            return new ConsumeElementTileEffect(element, radius, damage).WithTag("Terrain");
        });

        // Damage by hand size: { "type": "damage_by_hand_size", "multiplier": n }
        RegisterEffect("damage_by_hand_size", n =>
        {
            int mult = n.TryGetProperty("multiplier", out var m) ? m.GetInt32() : 2;
            return new DamageByHandSizeEffect(mult).WithTag("Damage");
        });

        // Aftershock: { "type": "mana_per_kill", "amount_per": 1 }
        RegisterEffect("mana_per_kill", n =>
            new ManaPerKillEffect(
                n.TryGetProperty("amount_per", out var mk) ? mk.GetInt32() : 1).WithTag("Mana"));

        // Counterspell: { "type": "negate_action" }
        RegisterEffect("negate_action", _ => new NegateActionEffect().WithTag("Control"));

        // Riposte: { "type": "retaliate", "damage": 4 }
        RegisterEffect("retaliate", n =>
            new RetaliateEffect(
                n.TryGetProperty("damage", out var rt) ? rt.GetInt32() : 4).WithTag("Defense"));

        // ═══════════════════════════════════════════════════════════
        // SCHOOL EFFECT REGISTRATIONS: one partial file per school
        // (CardScriptRegistry.<School>.cs). Add new school effects there.
        // ═══════════════════════════════════════════════════════════

        RegisterElementalistEffects();
        RegisterNecromancerEffects();
        RegisterArcanistEffects();
        RegisterEnchanterEffects();
        RegisterChronomancerEffects();
        RegisterTinkerEffects();
        RegisterDruidEffects();


        // ═══════════════════════════════════════════════════════════
        // PREDICATES
        // ═══════════════════════════════════════════════════════════

        // Always true (for effects that don't require a condition): { "type": "always_true" }
        RegisterPredicate("always_true", _ => new AlwaysTrue());

        // Last effect was lethal: { "type": "was_lethal" }
        RegisterPredicate("was_lethal", _ => new LastEffectWasLethal());

        // Target on tile: { "type": "target_on_tile", "tile": "ice" }
        RegisterPredicate("target_on_tile", n =>
        {
            var tile = n.GetProperty("tile").GetString();
            return new TargetOnTile(tile);
        });

        // Target adjacent to tile: { "type": "target_adjacent_to_tile", "tile": "fire" }
        RegisterPredicate("target_adjacent_to_tile", n =>
        {
            var tile = n.GetProperty("tile").GetString();
            return new TargetAdjacentToTile(tile);
        });

        // Target adjacent to caster: { "type": "target_adjacent_to_caster" }
        RegisterPredicate("target_adjacent_to_caster", _ => new TargetAdjacentToCaster());

        // Caster standing on terrain: { "type": "caster_on_terrain", "terrain": "stone" }
        RegisterPredicate("caster_on_terrain", n =>
        {
            var terrain = n.GetProperty("terrain").GetString();
            return new CasterOnTerrain(terrain);
        });

        // Caster has elements nearby: { "type": "has_elements_near_caster", "elements": ["fire","ice"], "range": n }
        RegisterPredicate("has_elements_near_caster", n =>
        {
            var elements = new List<string>();
            if (n.TryGetProperty("elements", out var arr))
                foreach (var e in arr.EnumerateArray())
                    elements.Add(e.GetString());
            int range = n.TryGetProperty("range", out var r) ? r.GetInt32() : 2;
            return new HasElementsNearCaster(elements.ToArray(), range);
        });

        // Charge at least: { "type": "charge_at_least", "value": n }
        RegisterPredicate("charge_at_least", n =>
            new ChargeAtLeastPredicate(n.TryGetProperty("value", out var v) ? v.GetInt32() : 1));

        // Has cast a spell this turn: { "type": "has_cast_spell_this_turn" }
        RegisterPredicate("has_cast_spell_this_turn", _ => new HasCastSpellThisTurnPredicate());

        // Board has at least N tiles of a type: { "type": "count_of_tile_at_least", "tile": "memorial", "at_least": 2 }
        RegisterPredicate("count_of_tile_at_least", n =>
            new CountOfTileAtLeast(
                n.TryGetProperty("tile", out var ct) ? ct.GetString() : "",
                n.TryGetProperty("at_least", out var al) ? al.GetInt32() : 1));

        // Current cast is the channeled variant: { "type": "is_channeled" }
        RegisterPredicate("is_channeled", _ => new IsChanneled());

        // Enemy actions negated this turn: { "type": "actions_negated_this_turn", "min": 1 }
        RegisterPredicate("actions_negated_this_turn", n =>
            new ActionsNegatedThisTurnPredicate(
                n.TryGetProperty("min", out var an) ? an.GetInt32() : 1));

        // Logical combinators: { "type": "and"|"or", "predicates": [ ... ] } / { "type": "not", "predicate": { ... } }
        RegisterPredicate("and", n =>
        {
            var parts = new List<IPredicate>();
            if (n.TryGetProperty("predicates", out var arr))
                foreach (var p in arr.EnumerateArray())
                    parts.Add(BuildPredicate(p));
            return new AndPredicate(parts.ToArray());
        });
        RegisterPredicate("or", n =>
        {
            var parts = new List<IPredicate>();
            if (n.TryGetProperty("predicates", out var arr))
                foreach (var p in arr.EnumerateArray())
                    parts.Add(BuildPredicate(p));
            return new OrPredicate(parts.ToArray());
        });
        RegisterPredicate("not", n =>
            new NotPredicate(n.TryGetProperty("predicate", out var inner)
                ? BuildPredicate(inner) : new AlwaysTrue()));

        // Caster controls at least one construct: { "type": "has_construct" }
        RegisterPredicate("has_construct", _ => new HasConstructPredicate());

        // Caster controls at least `min` constructs: { "type": "construct_count", "min": 2 }
        RegisterPredicate("construct_count", n =>
            new ConstructCountPredicate(n.TryGetProperty("min", out var mn) ? mn.GetInt32() : 1));

        // Primary target stands within 1 tile of a friendly construct: { "type": "target_adjacent_to_construct" }
        RegisterPredicate("target_adjacent_to_construct", _ => new TargetAdjacentToConstructPredicate());

        // Weave at least: { "type": "weave_at_least", "value": n }
        RegisterPredicate("weave_at_least", n =>
            new WeaveAtLeastPredicate(n.TryGetProperty("value", out var v) ? v.GetInt32() : 1));

        // Glyph at least: { "type": "glyph_at_least", "value": n }
        RegisterPredicate("glyph_count_at_least", n =>
            new GlyphCountAtLeastPredicate(n.TryGetProperty("value", out var v) ? v.GetInt32() : 1));

        // Chronomancer: Time Bank holds at least N Foresight: { "type": "foresight_at_least", "value": n }
        RegisterPredicate("foresight_at_least", n =>
            new ForesightAtLeastPredicate(n.TryGetProperty("value", out var v) ? v.GetInt32() : 2));

        // Chronomancer: the Time Bank is below zero: { "type": "overdrawn" }
        RegisterPredicate("overdrawn", _ => new OverdrawnPredicate());

        // Spells cast this turn at least: { "type": "spells_cast_this_turn", "threshold": n }
        RegisterPredicate("spells_cast_this_turn", n =>
        {
            int threshold = n.TryGetProperty("threshold", out var t) ? t.GetInt32() : 2;
            return new SpellsCastThisTurnPredicate(threshold);
        });

        // ═══════════════════════════════════════════════════════════
        // TARGETERS
        // ═══════════════════════════════════════════════════════════

        RegisterTargeter("self", _ => new SelectSelfTarget());
        RegisterTargeter("none", n => new SelectGlobalTarget { EnemiesOnly = Flag(n, "enemies_only") });
        RegisterTargeter("global", n => new SelectGlobalTarget { EnemiesOnly = Flag(n, "enemies_only") }); // alias, since card JSON uses both spellings

        // Unit selector: { "type": "unit", "enemies_only": bool, "friendlies_only": bool,
        //                  "constructs_only": bool, "range": n, "los": bool,
        //                  "delivery": "arc" | "bolt" }
        // delivery defaults to arc (magic goes over low cover). A bolt flies straight:
        // it cannot target a unit whose facing side holds High cover, and Low cover
        // feeds the defender's cover armour. Bolt implies los.
        RegisterTargeter("unit", n =>
        {
            bool enemyOnly = n.TryGetProperty("enemies_only", out var eo) && eo.GetBoolean();
            int range = n.TryGetProperty("range", out var r) ? r.GetInt32() : 6;
            bool los = n.TryGetProperty("los", out var l) && l.GetBoolean();
            var delivery = Delivery.Arc;
            if (n.TryGetProperty("delivery", out var dv) && dv.ValueKind == JsonValueKind.String
                && string.Equals(dv.GetString(), "bolt", StringComparison.OrdinalIgnoreCase))
            {
                delivery = Delivery.Bolt;
                los = true;
            }
            return new SelectUnitTarget(enemyOnly, range, los, Flag(n, "friendlies_only"), delivery) { constructsOnly = Flag(n, "constructs_only"), spiritsOnly = Flag(n, "spirits_only") };
        });

        // Tile selector: { "type": "tile", "range": n }
        RegisterTargeter("tile", n =>
        {
            int range = n.TryGetProperty("range", out var r) ? r.GetInt32() : 4;
            return new SelectTileTarget(range);
        });

        // AoE selector: { "type": "aoe", "radius": n, "enemies_only": bool, "friendlies_only": bool,
        //                 "include_tiles": bool, "exclude_caster": bool, "aim_range": n }
        // As a half's main targeting it is centred on the caster, or, with aim_range, on a
        // tile the player picks within that range.
        RegisterTargeter("aoe", n =>
        {
            int radius = n.TryGetProperty("radius", out var r) ? r.GetInt32() : 1;
            bool enemiesOnly = n.TryGetProperty("enemies_only", out var eo) && eo.GetBoolean();
            bool includeTiles = n.TryGetProperty("include_tiles", out var it) && it.GetBoolean();
            return new SelectAreaTarget(radius, enemiesOnly, includeTiles) { FriendliesOnly = Flag(n, "friendlies_only"), ExcludeCaster = Flag(n, "exclude_caster"), AimRange = n.TryGetProperty("aim_range", out var ar) ? ar.GetInt32() : 0 };
        });

        // Cone selector: { "type": "cone", "range": n, "enemies_only": bool }
        RegisterTargeter("cone", n =>
        {
            int range = n.TryGetProperty("range", out var r) ? r.GetInt32() : 3;
            bool enemiesOnly = n.TryGetProperty("enemies_only", out var eo) && eo.GetBoolean();
            // include_tiles wired for tile-counting AoE (tile_interaction_spec §5.2 /
            // §8.4 Cinder Cone): the selector always supported it, the loader never
            // passed it, so a cone imbue step silently found no tiles.
            bool includeTiles = n.TryGetProperty("include_tiles", out var it) && it.GetBoolean();
            return new SelectConeTarget(range, enemiesOnly, includeTiles);
        });

        // Ring selector: { "type": "ring", "radius": n, "include_tiles": bool, "enemies_only": bool }
        RegisterTargeter("ring", n =>
        {
            int radius = n.TryGetProperty("radius", out var r) ? r.GetInt32() : 2;
            bool includeTiles = n.TryGetProperty("include_tiles", out var it) ? it.GetBoolean() : true;
            bool enemiesOnly = n.TryGetProperty("enemies_only", out var eo) && eo.GetBoolean();
            return new SelectRingTarget(radius, includeTiles, enemiesOnly);
        });

        // By tag selector: { "type": "by_tag", "tag": "fire", "enemies_only": bool }
        RegisterTargeter("by_tag", n =>
        {
            var tag = n.GetProperty("tag").GetString();
            bool enemyOnly = n.TryGetProperty("enemies_only", out var eo) && eo.GetBoolean();
            return new SelectByTagTarget(tag, enemyOnly);
        });

        // Nearest to target selector: { "type": "nearest_to_target", "range": n, "friendlies_only": bool }
        RegisterTargeter("nearest_to_target", n =>
        {
            int range = n.TryGetProperty("range", out var r) ? r.GetInt32() : 3;
            return new SelectNearestToTarget(range) { FriendliesOnly = Flag(n, "friendlies_only") };
        });

        // Line selector: { "type": "line", "length": n, "enemies_only": bool, "include_tiles": bool }
        RegisterTargeter("line", n =>
        {
            int length = n.TryGetProperty("length", out var l) ? l.GetInt32() : 2;
            bool enemiesOnly = n.TryGetProperty("enemies_only", out var eo) && eo.GetBoolean();
            bool includeTiles = n.TryGetProperty("include_tiles", out var it) && it.GetBoolean();
            return new SelectLineTarget(length, enemiesOnly, includeTiles);
        });

        // Adjacent to target selector: { "type": "adjacent_to_target", "include_tiles": bool }
        RegisterTargeter("adjacent_to_target", n =>
        {
            bool includeTiles = n.TryGetProperty("include_tiles", out var it) && it.GetBoolean();
            // enemies_only wired for conduction/AoE-around-target cards
            // (tile_interaction_spec §8.5f Conductor's Baton, §8.5h Avalanche Verdict):
            // without it the selector hit friendly adjacent units too.
            bool enemiesOnly = n.TryGetProperty("enemies_only", out var eo) && eo.GetBoolean();
            return new SelectAdjacentToTarget(includeTiles, enemiesOnly) { Count = n.TryGetProperty("count", out var ct) ? ct.GetInt32() : 99 };
        });

        // Element tile selector: { "type": "element_tile", "element": "fire", "range": n }
        RegisterTargeter("element_tile", n =>
        {
            var element = n.GetProperty("element").GetString();
            int range = n.TryGetProperty("range", out var r) ? r.GetInt32() : 6;
            return new SelectElementTileTarget(element, range);
        });

        // Empty tile in range: { "type": "empty_tile", "range": n }
        RegisterTargeter("empty_tile", n =>
        {
            int range = n.TryGetProperty("range", out var r) ? r.GetInt32() : 3;
            return new SelectEmptyTileTarget(range);
        });

        // ── Two-step interactive targeters (2026-07-28) ──────────────────
        // Both picks happen at CAST time; CombatManager drives the second click.
        // TargetSet is [victim, chosenTile]. See SelectTwoStepTarget.

        // { "type": "unit_then_tile", "range": n, "dest_range": n,
        //   "enemies_only": bool, "friendlies_only": bool, "constructs_only": bool }
        RegisterTargeter("unit_then_tile", n =>
        {
            bool enemyOnly = n.TryGetProperty("enemies_only", out var eo) && eo.GetBoolean();
            bool friendlyOnly = n.TryGetProperty("friendlies_only", out var fo) && fo.GetBoolean();
            bool constructsOnly = n.TryGetProperty("constructs_only", out var co) && co.GetBoolean();
            int range = n.TryGetProperty("range", out var r) ? r.GetInt32() : 4;
            int destRange = n.TryGetProperty("dest_range", out var d) ? d.GetInt32() : 2;
            bool anyTile = n.TryGetProperty("any_tile", out var at) && at.ValueKind == JsonValueKind.True;
            bool fromCaster = n.TryGetProperty("from_caster", out var fc) && fc.ValueKind == JsonValueKind.True;
            return new SelectUnitThenTileTarget(enemyOnly, range, destRange, friendlyOnly, constructsOnly) { anyTile = anyTile, fromCaster = fromCaster };
        });

        // { "type": "unit_then_direction", "range": n,
        //   "enemies_only": bool, "friendlies_only": bool, "constructs_only": bool }
        RegisterTargeter("unit_then_direction", n =>
        {
            bool enemyOnly = n.TryGetProperty("enemies_only", out var eo) && eo.GetBoolean();
            bool friendlyOnly = n.TryGetProperty("friendlies_only", out var fo) && fo.GetBoolean();
            bool constructsOnly = n.TryGetProperty("constructs_only", out var co) && co.GetBoolean();
            int range = n.TryGetProperty("range", out var r) ? r.GetInt32() : 4;
            return new SelectUnitThenDirectionTarget(enemyOnly, range, friendlyOnly, constructsOnly);
        });

        // { "type": "unit_then_unit", "range": n, "dest_range": n, "enemies_only": bool }
        RegisterTargeter("unit_then_unit", n =>
        {
            bool enemyOnly = n.TryGetProperty("enemies_only", out var eo) && eo.GetBoolean();
            bool friendlyOnly = n.TryGetProperty("friendlies_only", out var fo) && fo.GetBoolean();
            int range = n.TryGetProperty("range", out var r) ? r.GetInt32() : 4;
            int destRange = n.TryGetProperty("dest_range", out var d) ? d.GetInt32() : range;
            return new SelectUnitThenUnitTarget(enemyOnly, range, destRange) { friendlyOnly = friendlyOnly };
        });

        // { "type": "tile_then_tile", "range": n, "dest_range": n, "friendly_glyphs": bool }
        RegisterTargeter("tile_then_tile", n =>
        {
            int range = n.TryGetProperty("range", out var r) ? r.GetInt32() : 4;
            int destRange = n.TryGetProperty("dest_range", out var d) ? d.GetInt32() : 99;
            bool glyphs = !n.TryGetProperty("friendly_glyphs", out var fg) || fg.GetBoolean();
            return new SelectTileThenTileTarget(range, destRange, glyphs);
        });
    }
}

// ── JsonCardLoader ───────────────────────────────────────────────────

/// <summary>
/// Scans a directory of card JSON files and returns the runtime
/// <see cref="Card"/> instances that pass the status gate. The loader is
/// crash-tolerant: malformed files log an error and are skipped, so a single
/// bad card never blocks the rest of the database from loading. Always call
/// <see cref="CardScriptRegistry.RegisterBuiltins"/> before invoking this.
/// </summary>
public static class JsonCardLoader
{
    /// <summary>The JSON text of every loaded card by id, so an upgrade can patch it without
    /// reading the files again.</summary>
    private static readonly Dictionary<string, string> _sources = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>The JSON a loaded card was built from, or null when no file made it.</summary>
    public static string SourceOf(string cardId)
        => cardId != null && _sources.TryGetValue(cardId, out string json) ? json : null;

    // ── Status constants ────────────────────────────────────────────
    private const string STATUS_READY = "ready";
    private const string STATUS_WIP = "wip";
    private const string STATUS_STUB = "stub";

    // ── LoadAll ─────────────────────────────────────────────────────

    /// <summary>
    /// Loads every <c>*.json</c> card from <paramref name="directory"/> that passes the
    /// status gate. "ready" cards always load; "wip" cards load only when
    /// <paramref name="devMode"/> is true; "stub" (or missing status) cards are skipped.
    /// Counts of skipped stubs and wip cards are written to the Godot console.
    /// </summary>
    /// <param name="directory">Godot resource-path style directory, e.g. "res://Data/Cards".</param>
    /// <param name="devMode">When true, "wip" cards are loaded alongside "ready" cards. Off in shipping builds.</param>
    /// <returns>The list of successfully built cards. Never null; may be empty if the directory is missing.</returns>
    public static List<Card> LoadAll(string directory, bool devMode = false)
    {
        var cards = new List<Card>();
        int skipped = 0;
        int stubs = 0;

        using var dir = DirAccess.Open(directory);
        if (dir == null)
        {
            GD.PrintErr($"[JsonCardLoader] Could not open directory: {directory}. " +
                        $"Error: {DirAccess.GetOpenError()}");
            return cards;
        }

        dir.ListDirBegin();
        string file;
        while ((file = dir.GetNext()) != "")
        {
            if (!file.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
                continue;

            string path = $"{directory}/{file}";
            string json = ReadGodotFile(path);
            if (json == null)
                continue;

            try
            {
                var root = JsonDocument.Parse(json).RootElement;
                var status = GetStatus(root, file);

                switch (status)
                {
                    case STATUS_STUB:
                        stubs++;
                        if (OS.IsStdOutVerbose())
                            GD.Print($"[JsonCardLoader] Skipping stub: {file}");
                        continue;

                    case STATUS_WIP:
                        if (!devMode)
                        {
                            skipped++;
                            if (OS.IsStdOutVerbose())
                                GD.Print($"[JsonCardLoader] Skipping wip (DevMode off): {file}");
                            continue;
                        }
                        if (OS.IsStdOutVerbose())
                            GD.Print($"[JsonCardLoader] Loading wip card (DevMode on): {file}");
                        break;

                    case STATUS_READY:
                        break;

                    default:
                        stubs++;
                        GD.PrintErr($"[JsonCardLoader] Unknown status '{status}' in {file}. " +
                                    $"Treating as stub. Valid values: ready, wip, stub.");
                        continue;
                }

                var card = BuildCard(root);
                if (card != null)
                {
                    cards.Add(card);
                    if (card.BlueprintId != null)
                        _sources[card.BlueprintId] = json;
                }
            }
            catch (Exception ex)
            {
                GD.PrintErr($"[JsonCardLoader] Error parsing {file}: {ex.Message}");
            }
        }
        dir.ListDirEnd();

        GD.Print($"[JsonCardLoader] Loaded {cards.Count} cards from {directory} " +
                 $"({stubs} stubs skipped, {skipped} wip skipped)");
        return cards;
    }

    // ── Status helper ───────────────────────────────────────────────
    private static string GetStatus(JsonElement root, string filename)
    {
        if (root.TryGetProperty("status", out var s))
            return s.GetString()?.ToLowerInvariant() ?? STATUS_STUB;

        GD.PrintErr($"[JsonCardLoader] '{filename}' has no 'status' field. " +
                    $"Treating as stub. Add \"status\": \"stub\" to silence this warning, " +
                    $"or \"status\": \"ready\" when the card is complete.");
        return STATUS_STUB;
    }

    // ── File reader ─────────────────────────────────────────────────
    private static string ReadGodotFile(string path)
    {
        using var f = FileAccess.Open(path, FileAccess.ModeFlags.Read);
        if (f == null)
        {
            GD.PrintErr($"[JsonCardLoader] Cannot open file: {path}. " +
                        $"Error: {FileAccess.GetOpenError()}");
            return null;
        }
        return f.GetAsText();
    }

    // ── BuildCard ───────────────────────────────────────────────────
    private static Card BuildCard(JsonElement root)
    {
        var card = new Card
        {
            CardName = root.GetProperty("name").GetString() ?? "Unnamed",
            BlueprintId = root.TryGetProperty("id", out var idEl)
                ? idEl.GetString() ?? ""
                : ""  // fallback to empty; RegisterPrebuiltCard will warn
        };

        if (root.TryGetProperty("rarity", out var r)
            && Enum.TryParse<CardRarity>(r.GetString(), true, out var rarity))
            card.Rarity = rarity;

        if (root.TryGetProperty("top", out var top))
            card.TopHalf = BuildHalf(top, card, root);

        if (root.TryGetProperty("bottom", out var bot))
            card.BottomHalf = BuildHalf(bot, card, root);

        // Stamp each half with where it came from. BuildHalf itself cannot do this,
        // because it is not told which half it is building, and the pair (id, half) is the
        // only stable identity a half has: display names are localisable and get
        // reworded during balance passes.
        if (card.TopHalf != null)
        {
            card.TopHalf.SourceCardId = card.BlueprintId;
            card.TopHalf.SourceHalf = "top";
            StampGlyphSource(card.TopHalf);
        }
        if (card.BottomHalf != null)
        {
            card.BottomHalf.SourceCardId = card.BlueprintId;
            card.BottomHalf.SourceHalf = "bottom";
            StampGlyphSource(card.BottomHalf);
        }

        return card;
    }

    /// <summary>
    /// Stamps every <see cref="PrepareGlyphEffect"/> in a half's effect tree with that
    /// half's identity, at LOAD time, so a placed glyph knows which spell made it and the
    /// tile can draw that spell's cipher sigil.
    ///
    /// This deliberately does NOT route through GameState. Casting is a two-phase
    /// operation: <c>Rules.TryCastWithTargets</c> pushes a StackItem and returns, and its
    /// <c>finally</c> clears the cast-context pins immediately, long before the stack
    /// resolves and the effect actually executes. Anything an effect reads off GameState
    /// inside <c>Resolve</c> has therefore already been cleared. An effect instance belongs
    /// to exactly one half of one blueprint, so its origin is a load-time constant and
    /// needs no runtime plumbing at all.
    /// </summary>
    private static void StampGlyphSource(CardHalf half)
    {
        if (half?.Effects == null) return;
        foreach (var e in half.Effects)
            StampGlyphSource(e, half, 0);
    }

    // The half is built from the upgrade-patched JSON, so its name and rules text are the
    // tier actually being cast, which is what the tile tooltip has to show.
    private static void StampGlyphSource(IEffect e, CardHalf half, int depth)
    {
        if (e == null || depth > 8) return;   // depth guard: card data is authored, not trusted
        if (e is PrepareGlyphEffect p)
        {
            p.SourceCardId = half.SourceCardId;
            p.SourceHalf = half.SourceHalf;
            p.SourceName = half.Name ?? "";
            p.SourceRulesText = half.RulesText ?? "";
        }
        foreach (var child in e.Children)
            StampGlyphSource(child, half, depth + 1);
    }

    // ── BuildHalf ───────────────────────────────────────────────────
    private static CardHalf BuildHalf(JsonElement halfNode, Card owner, JsonElement root)
    {
        var school = CardSchool.Tinker;
        if (root.TryGetProperty("school", out var s)
            && Enum.TryParse<CardSchool>(s.GetString(), true, out var parsed))
            school = parsed;

        var half = new CardHalf
        {
            OwnerCard = owner,
            Name = halfNode.TryGetProperty("name", out var n) ? n.GetString() : owner.CardName,
            RulesText = halfNode.TryGetProperty("rules_text", out var rt) ? rt.GetString() : "",
            GlyphText = halfNode.TryGetProperty("glyph_text", out var gt) ? gt.GetString() ?? "" : "",
            GlyphTriggerText = halfNode.TryGetProperty("glyph_trigger", out var gtr) ? gtr.GetString() ?? "" : "",
            School = school,
            Speed = ParseSpeed(halfNode),
            Costs = new ICost[] { new ManaCost(halfNode.GetProperty("mana").GetInt32()) },
            Targeting = halfNode.TryGetProperty("targeting", out var t)
                             ? CardScriptRegistry.BuildTargeter(t) : null,
            Effects = new[] { halfNode.TryGetProperty("effect", out var e)
                             ? CardScriptRegistry.BuildEffect(e) : new EmptyEffect() }
        };

        half.OncePerFight = halfNode.TryGetProperty("once_per_fight", out var opf)
                            && opf.ValueKind == JsonValueKind.True;

        if (halfNode.TryGetProperty("tags", out var tagsElement)
            && tagsElement.ValueKind == JsonValueKind.Array)
        {
            var tagList = new List<string>();
            foreach (var tagEl in tagsElement.EnumerateArray())
            {
                var tagStr = tagEl.GetString();
                if (!string.IsNullOrEmpty(tagStr))
                    tagList.Add(tagStr);
            }
            half.Tags = tagList.ToArray();
        }

        // Optional "vfx": { "archetype": "...", "style": "..." } (spell_vfx_pipeline_v1 §4).
        if (halfNode.TryGetProperty("vfx", out var vfxNode)
            && vfxNode.ValueKind == JsonValueKind.Object)
        {
            if (vfxNode.TryGetProperty("archetype", out var va) && va.ValueKind == JsonValueKind.String)
                half.VfxArchetype = va.GetString();
            if (vfxNode.TryGetProperty("style", out var vs) && vs.ValueKind == JsonValueKind.String)
                half.VfxStyle = vs.GetString();
        }

        if (halfNode.TryGetProperty("requires", out var reqElement)
            && reqElement.ValueKind == JsonValueKind.Array)
        {
            var reqList = new List<string>();
            foreach (var r2 in reqElement.EnumerateArray())
            {
                var rs = r2.GetString();
                if (!string.IsNullOrEmpty(rs))
                    reqList.Add(rs);
            }
            half.Requirements = reqList.ToArray();
        }

        if (halfNode.TryGetProperty("can_channel", out var cc))
            half.CanChannel = cc.GetBoolean();

        return half;
    }

    // ── ParseSpeed ──────────────────────────────────────────────────
    private static PlaySpeed ParseSpeed(JsonElement node)
    {
        return node.TryGetProperty("speed", out var value) && TryParseSpeed(value.GetString(), out PlaySpeed speed)
            ? speed : PlaySpeed.Studied;
    }

    internal static bool TryParseSpeed(string value, out PlaySpeed speed)
    {
        // Keep the verifier and loader on the same legacy vocabulary.
        string key = value?.Trim().ToLowerInvariant();
        speed = key is "reflex" or "instant" or "reaction" ? PlaySpeed.Reflex : PlaySpeed.Studied;
        return speed == PlaySpeed.Reflex || key is "studied" or "sorcery";
    }

    /// <summary>Public entry point for CardUpgradeApplier to recompile patched JSON.</summary>
    public static Card BuildCardPublic(JsonElement root) => BuildCard(root);
}
