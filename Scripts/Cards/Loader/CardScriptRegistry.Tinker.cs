using System;
using System.Text.Json;

// ============================================================
// CardScriptRegistry.Tinker.cs
//
// Purpose:        Tinker school effect registrations. Maps the
//                 school's JSON `type` keys to effect factories.
//                 Called from CardScriptRegistry.RegisterBuiltins().
// Layer:          Loader
// Collaborators:  TinkerEffects.cs (the effect classes),
//                 JsonCardLoader.cs (registry infrastructure)
// ============================================================

public static partial class CardScriptRegistry
{
    /// <summary>Registers all Tinker-school effect factories.</summary>
    private static void RegisterTinkerEffects()
    {
        // ═══════════════════════════════════════════════════════════
        // TINKER EFFECTS
        // ═══════════════════════════════════════════════════════════

        // Overclock: { "type": "overclock", "heat": 2 }
        RegisterEffect("overclock", n =>
            new OverclockEffect(n.TryGetProperty("heat", out var h) ? h.GetInt32() : 1).WithTag("Construct"));

        // Salvage: { "type": "salvage_construct", "draw": 1 }
        RegisterEffect("salvage_construct", n =>
            new SalvageConstructEffect(n.TryGetProperty("draw", out var d) ? d.GetInt32() : 1).WithTag("Construct"));

        // Emergency Scuttle: { "type": "scuttle_constructs", "blast": 5 }
        RegisterEffect("scuttle_constructs", n =>
            new ScuttleConstructsEffect(n.TryGetProperty("blast", out var b) ? b.GetInt32() : 4).WithTag("Construct"));

        // Repair Pulse: { "type": "repair_constructs", "amount": 6, "armor": 3 }
        RegisterEffect("repair_constructs", n =>
            new RepairConstructsEffect(n.TryGetProperty("amount", out var a) ? a.GetInt32() : 4,
                n.TryGetProperty("armor", out var ar) ? ar.GetInt32() : 0)
            { ImmobileOnly = Flag(n, "immobile_only"), LinkedOnly = Flag(n, "linked_only") }.WithTag("Construct"));

        // Capacity: { "type": "set_construct_cap", "cap": 8 }
        RegisterEffect("set_construct_cap", n =>
            new SetConstructCapEffect(n.TryGetProperty("cap", out var c) ? c.GetInt32() : 8).WithTag("Construct"));

        // Master Schematic: { "type": "master_schematic", "charges": 2, "amount": 2 }
        RegisterEffect("master_schematic", n =>
            new MasterSchematicEffect(
                n.TryGetProperty("charges", out var ch) ? ch.GetInt32() : 2,
                n.TryGetProperty("amount", out var am) ? am.GetInt32() : 2).WithTag("Construct"));

        // Assembly Line: { "type": "assembly_line", "turns": 3 }
        RegisterEffect("assembly_line", n =>
            new AssemblyLineEffect(n.TryGetProperty("turns", out var t) ? t.GetInt32() : 3).WithTag("Construct"));

        // Conduit Link: { "type": "create_link", "mode": "split"|"mirror", "line_damage": 0 }
        RegisterEffect("create_link", n =>
        {
            var modeStr = n.TryGetProperty("mode", out var m) ? m.GetString() : "split";
            var mode = string.Equals(modeStr, "mirror", StringComparison.OrdinalIgnoreCase)
                ? LinkMode.Mirror : LinkMode.Split;
            int line = n.TryGetProperty("line_damage", out var ld) ? ld.GetInt32() : 0;
            return new CreateConduitLinkEffect(mode, line) { Relay = Flag(n, "relay") }.WithTag("Link");
        });

        // Arc Bolt: { "type": "arc_damage", "amount": 5, "arc": 2 }
        RegisterEffect("arc_damage", n =>
            new ArcDamageEffect(
                n.TryGetProperty("amount", out var aa) ? aa.GetInt32() : 4,
                n.TryGetProperty("arc", out var ar) ? ar.GetInt32() : 2) { EnemiesOnly = Flag(n, "enemies_only") }.WithTag("Link"));

        // Conduit Singularity: { "type": "conduit_singularity", "per_link": 4 }
        RegisterEffect("conduit_singularity", n =>
            new ConduitSingularityEffect(
                n.TryGetProperty("per_link", out var pl) ? pl.GetInt32() : 4).WithTag("Link"));

        // Redirector Field: { "type": "redirector_field" }
        RegisterEffect("redirector_field", _ => new RedirectorFieldEffect().WithTag("Construct"));

        // place_trap retired 2026-10-02 (class_identity_tinker_v1 §2b): traps are
        // Enchanter's verb, and no card used it.

        // Full Salvo: { "type": "construct_volley" }
        RegisterEffect("construct_volley", _ => new ConstructVolleyEffect().WithTag("Construct"));

        // Conduit Feedback: { "type": "damage_per_construct", "amount_per": 2, "max": 10 }
        RegisterEffect("damage_per_construct", n =>
            new DamagePerConstructEffect(
                n.TryGetProperty("amount_per", out var pp) ? pp.GetInt32() : 2,
                n.TryGetProperty("max", out var mx) ? mx.GetInt32() : 0).WithTag("Damage"));

        // Etched Masterwork: { "type": "enhance_construct", "hp": 3, "damage": 2, "range": 1 }
        RegisterEffect("enhance_construct", n =>
            new EnhanceConstructEffect(
                n.TryGetProperty("hp", out var eh) ? eh.GetInt32() : 0,
                n.TryGetProperty("damage", out var ed) ? ed.GetInt32() : 0,
                n.TryGetProperty("range", out var er) ? er.GetInt32() : 0).WithTag("Construct"));

        // ── The 2026-12-28 redesign (class_identity_tinker_v1). Each class states its JSON. ──
        RegisterEffect("attach_part", n => new AttachPartEffect(new ConstructPart
        {
            Name = n.GetProperty("part").GetString(), Abbrev = n.GetProperty("abbrev").GetString(),
            Damage = Int(n, "damage", 0), Hp = Int(n, "hp", 0), Armor = Int(n, "armor", 0),
            Heat = Int(n, "heat", 0), Pull = Int(n, "pull", 0), DrawsWithin = Int(n, "draws_within", 0),
        }).WithTag("Construct"));
        RegisterEffect("move_part", n => new MovePartEffect(Int(n, "repair", 0)).WithTag("Construct"));
        RegisterEffect("gain_schematics", n => new GainSchematicsEffect(Int(n, "amount", 1)).WithTag("Construct"));
        RegisterEffect("write_it_down", _ => new WriteItDownEffect().WithTag("Construct"));
        RegisterEffect("deploy_copy", n => new DeployCopyEffect(Int(n, "hp_bonus", 0)).WithTag("Construct"));
        RegisterEffect("turrets_fire", n => new TurretsFireEffect(Int(n, "bonus", 1)).WithTag("Damage"));
        RegisterEffect("reduce_setup", n => new ReduceSetupEffect(Int(n, "turns", 1)).WithTag("Construct"));
        RegisterEffect("repair_construct", n =>
            new RepairConstructEffect(Int(n, "amount", 0), Int(n, "heat", 0), Int(n, "armor", 0)).WithTag("Construct"));
        RegisterEffect("ram", n => new RamEffect(Int(n, "damage", 8), Int(n, "recoil", 4)).WithTag("Damage"));
        RegisterEffect("vent_heat", n => new VentHeatEffect(Int(n, "bonus", 0)).WithTag("Damage"));
        RegisterEffect("redline", n => new RedlineEffect(Int(n, "heat", 2), Int(n, "repair", 0)).WithTag("Construct"));
        RegisterEffect("detonate_construct", n => new DetonateConstructEffect(Int(n, "per_heat", 2)).WithTag("Damage"));
        RegisterEffect("controlled_demolition", n => new ControlledDemolitionEffect(Int(n, "amount", 2)).WithTag("Construct"));
        RegisterEffect("rebuild_from_hand", _ => new RebuildFromHandEffect().WithTag("Construct"));
        RegisterEffect("ground_fault", n =>
            new GroundFaultEffect(Int(n, "amount", 3), Int(n, "per_link", 1), Int(n, "max", 4)).WithTag("Link"));
        RegisterEffect("break_link", n => new BreakLinkEffect(Int(n, "shield", 4)).WithTag("Link"));
        RegisterEffect("discharge_capacitor", n => new DischargeCapacitorEffect(Int(n, "per_volt", 2)).WithTag("Link"));
    }
}
