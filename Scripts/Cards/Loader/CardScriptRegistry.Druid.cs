using System;
using System.Text.Json;

// ============================================================
// CardScriptRegistry.Druid.cs
//
// Purpose:        Druid school effect registrations. Maps the
//                 school's JSON `type` keys to effect factories.
//                 Called from CardScriptRegistry.RegisterBuiltins().
// Layer:          Loader
// Collaborators:  DruidEffects.cs, DruidYearEffects.cs, DruidPackEffects.cs,
//                 DruidWarbandEffects.cs (the effect classes),
//                 JsonCardLoader.cs (registry infrastructure)
// ============================================================

public static partial class CardScriptRegistry
{
    /// <summary>Registers all Druid-school effect factories.</summary>
    private static void RegisterDruidEffects()
    {
        // ═══════════════════════════════════════════════════════════
        // DRUID EFFECTS
        // ═══════════════════════════════════════════════════════════


        // Seed growth: { "type": "seed_growth", "stage": 1, "radius": 0, "wilding": 1 }
        RegisterEffect("seed_growth", n =>
        {
            int stage = n.TryGetProperty("stage", out var st) ? st.GetInt32() : 1;
            int radius = n.TryGetProperty("radius", out var r) ? r.GetInt32() : 0;
            int wilding = n.TryGetProperty("wilding", out var w) ? w.GetInt32() : 1;
            return new SeedGrowthEffect(stage, radius, wilding).WithTag("Growth");
        });

        // Advance growth: { "type": "advance_growth", "radius": 1 }
        RegisterEffect("advance_growth", n =>
            new AdvanceGrowthEffect(n.TryGetProperty("radius", out var r) ? r.GetInt32() : 1).WithTag("Growth"));

        // Spread growth: { "type": "spread_growth", "radius": 2 }
        RegisterEffect("spread_growth", n =>
            new SpreadGrowthEffect(n.TryGetProperty("radius", out var r) ? r.GetInt32() : 2).WithTag("Growth"));

        // Entangle: { "type": "entangle", "radius": 2, "duration": 1 }
        RegisterEffect("entangle", n =>
        {
            int radius = n.TryGetProperty("radius", out var r) ? r.GetInt32() : 2;
            int duration = n.TryGetProperty("duration", out var d) ? d.GetInt32() : 1;
            return new EntangleEffect(radius, duration, Int(n, "min_stage", 1)).WithTag("Debuff");
        });

        // Harvest growth: { "type": "harvest_growth", "radius": 2, "heal_per": 3, "draw_per": 0,
        //                   "mana_per": 0, "mana_cap": 99 }
        RegisterEffect("harvest_growth", n =>
        {
            int radius = n.TryGetProperty("radius", out var r) ? r.GetInt32() : 2;
            int healPer = n.TryGetProperty("heal_per", out var h) ? h.GetInt32() : 0;
            int drawPer = n.TryGetProperty("draw_per", out var d) ? d.GetInt32() : 0;
            int manaPer = n.TryGetProperty("mana_per", out var mp) ? mp.GetInt32() : 0;
            int manaCap = n.TryGetProperty("mana_cap", out var mc) ? mc.GetInt32() : 99;
            return new HarvestGrowthEffect(radius, healPer, drawPer, manaPer, manaCap).WithTag("Growth");
        });

        // Thornlash: { "type": "thornlash", "damage": 3, "per_stage": 2 }
        RegisterEffect("thornlash", n =>
        {
            int damage = n.TryGetProperty("damage", out var d) ? d.GetInt32() : 0;
            int perStage = n.TryGetProperty("per_stage", out var p) ? p.GetInt32() : 0;
            return new ThornlashEffect(damage, perStage).WithTag("Damage");
        });

        // Gain wilding: { "type": "gain_wilding", "amount": 1 }
        RegisterEffect("gain_wilding", n =>
            new GainWildingEffect(n.GetProperty("amount").GetInt32()).WithTag("Wilding"));

        // Summon wildlife: { "type": "summon_wildlife", "unit": "auto" }
        RegisterEffect("summon_wildlife", n =>
            new SummonWildlifeEffect(n.TryGetProperty("unit", out var u) ? u.GetString() : "auto").WithTag("Summon"));

        // ── The redesign (class_identity_druid_v1) ──────────────────
        // Each effect's JSON shape is on its class.

        // Grove-Tender and Turning Year (DruidYearEffects.cs)
        RegisterEffect("growth_tick", n => new GrowthTickEffect { Count = Int(n, "count", 1) }.WithTag("Growth"));
        RegisterEffect("heal_per_growth", n =>
            new HealPerGrowthEffect { Amount = Int(n, "amount", 2), Max = Int(n, "max", 6) }.WithTag("Heal"));
        RegisterEffect("heal_per_stage", n => new HealPerStageEffect { Amount = Int(n, "amount", 3) }.WithTag("Heal"));
        RegisterEffect("advance_under_allies", n =>
            new AdvanceUnderAlliesEffect { Radius = Int(n, "radius", 0), Heal = Int(n, "heal", 0) }.WithTag("Growth"));
        RegisterEffect("fell_growth", n => new FellGrowthEffect
        {
            Radius = Int(n, "radius", 2), Poison = Int(n, "poison", 2), Reach = Int(n, "reach", 0), Slow = Int(n, "slow", 0),
        }.WithTag("Growth"));
        RegisterEffect("riot", n =>
            new RiotEffect { OldGrowthFalls = Flag(n, "old_growth_falls"), Poison = Int(n, "poison", 0) }.WithTag("Wilding"));
        RegisterEffect("harvest_deadwood", n => new HarvestDeadwoodEffect
        {
            DrawPer = Int(n, "draw_per", 1), DrawCap = Int(n, "draw_cap", 3), HealPer = Int(n, "heal_per", 0),
            ManaPer = Int(n, "mana_per", 0), ManaCap = Int(n, "mana_cap", 99),
        }.WithTag("Growth"));
        RegisterEffect("seed_carcasses", n => new SeedCarcassesEffect { Stage = Int(n, "stage", 1) }.WithTag("Growth"));
        RegisterEffect("root_drag", n => new RootDragEffect
        {
            Radius = Int(n, "radius", 3), Tiles = Int(n, "tiles", 1), Duration = Int(n, "duration", 1),
        }.WithTag("Debuff"));
        RegisterEffect("imbolc", n => new StartImbolcEffect
        {
            Turns = Int(n, "turns", 3), Max = Int(n, "max", 4), Heal = Int(n, "heal", 0), Draw = Int(n, "draw", 0),
        }.WithTag("Wilding"));
        RegisterEffect("river", n => new StartRiverEffect { Steers = Int(n, "steers", 1) }.WithTag("Growth"));

        // The Pack (DruidPackEffects.cs)
        RegisterEffect("hunt", n => new HuntEffect
        {
            Duration = Int(n, "duration", 2), Bonus = Int(n, "bonus", 3), Heal = Int(n, "heal", 4), Radius = Int(n, "radius", 0),
        }.WithTag("Debuff"));
        RegisterEffect("summon_from_growth", n => new SummonFromGrowthEffect
        {
            Unit = Str(n, "unit", "auto"), Radius = Int(n, "radius", 3), MinStage = Int(n, "min_stage", 1),
            Count = Int(n, "count", 1), Armor = Int(n, "armor", 0),
        }.WithTag("Summon"));
        RegisterEffect("pack_tactics", n =>
            new PackTacticsEffect { Move = Int(n, "move", 2), Strikes = Int(n, "strikes", 1) }.WithTag("Utility"));
        RegisterEffect("tend_wildlife", n => new TendWildlifeEffect
        {
            Armor = Int(n, "armor", 0), Heal = Int(n, "heal", 0), Radius = Int(n, "radius", 2),
        }.WithTag("Defense"));
        RegisterEffect("make_alpha", n =>
            new MakeAlphaEffect { Radius = Int(n, "radius", 2), Armor = Int(n, "armor", 0) }.WithTag("Utility"));
        RegisterEffect("boar_charge", n =>
            new BoarChargeEffect { Bonus = Int(n, "bonus", 4), Slow = Int(n, "slow", 0), All = Flag(n, "all") }.WithTag("Damage"));

        // The Woad Warband (DruidWarbandEffects.cs)
        RegisterEffect("paint_woad", n => new PaintWoadEffect
        {
            Duration = Int(n, "duration", 3), Radius = Int(n, "radius", 0), Edge = Int(n, "edge", 0),
            Armor = Int(n, "armor", 0), Self = Flag(n, "self"),
        }.WithTag("Status"));
        RegisterEffect("tend_painted", n =>
            new TendPaintedEffect { Heal = Int(n, "heal", 3), Armor = Int(n, "armor", 0) }.WithTag("Heal"));
        RegisterEffect("druid_strike", n =>
            new DruidStrikeEffect { Damage = Int(n, "damage", 6), HealPerStage = Int(n, "heal_per_stage", 2) }.WithTag("Damage"));
        RegisterEffect("battle_fury", n => new BattleFuryEffect
        {
            Turns = Int(n, "turns", 2), Damage = Int(n, "damage", 7), Root = Int(n, "root", 1),
        }.WithTag("Status"));
    }
}
