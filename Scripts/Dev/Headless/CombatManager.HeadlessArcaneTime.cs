#if DEBUG
using Godot;
using System;
using System.Linq;
using System.Threading.Tasks;
using System.Collections.Generic;

// ============================================================
// CombatManager.HeadlessArcaneTime.cs
//
// Purpose:        Cast Repulsor Ring (as an Arcanist) or Undertow (as
//                 a Chronomancer) on a staged board in a real fight,
//                 at every tier, and check what each half did. A case
//                 asks for it with "drill": "arcanist" or
//                 "chronomancer".
// Layer:          Debug tools
// Collaborators:  CombatManager.Headless.cs,
//                 CombatManager.HeadlessNecromancer.cs (DrillCheck),
//                 tools/combat_playtest (suite "arcane_time")
// See:            docs/class_identity_arcanist_v1.md §4,
//                 docs/class_identity_chronomancer_v1.md §4
// ============================================================

public partial class CombatManager
{
    private async Task RunArcaneTimeDrill()
    {
        Unit hero = PlayParty().Single(u => u.CompanionId == "wizard");
        SelectUnit(hero);
        var dummies = new List<Unit>();

        // The bystanders of the real fight stay out of every count: only tiles clear of them are used.
        List<TileData> At(int range) => grid.Tiles.Values
            .Where(t => t != null && t.CanEnter(hero) && grid.Distance(t.Axial, hero.CurrentTile.Axial) == range)
            .OrderBy(t => t.Axial.X).ThenBy(t => t.Axial.Y).ToList();

        async Task Settle()
        {
            for (int i = 0; i < 4; i++)
                await PlayFrame();
            await WaitForPlayStack();
        }

        async Task<Unit> Dummy(TileData tile)
        {
            Unit body = SpawnRegistryUnit("generic_soldier", tile, 1);
            body.Stats.MaxHealth = body.Stats.Health = 90;
            body.Stats.Armor = body.Stats.Shield = 0;
            body.CurrentIntent = EnemyIntent.AtTile(IntentKind.Attack, hero, hero.CurrentTile.Axial, 1);
            body.AttackTiming = IntentTiming.Normal;
            dummies.Add(body);
            await Settle();
            return body;
        }

        async Task Reset()
        {
            foreach (Unit body in dummies.Where(b => IsInstanceValid(b)))
                NecroEffectUtil.Dismiss(State, body);
            dummies.Clear();
            await Settle();
            State.Almanac?.Clear();
            State.ActiveEffects.Clear();
            State.OncePerFightSpent.Clear();
            hero.Stats.Shield = 0;
            hero.Attunement.OnCombatStart();
            hero.DeckData.Hand.Clear();
        }

        async Task Cast(string id, bool top, TileData at = null, int tier = 0)
        {
            Card card = tier == 0 ? CardDatabase.Instantiate(CardDatabase.GetByName(id))
                : CardUpgradeApplier.Apply(id, top ? tier : 1, top ? 1 : tier);
            hero.DeckData.Hand.Add(card);
            hero.Stats.MaxMana = Math.Max(hero.Stats.MaxMana, 20);
            hero.Stats.Mana = 20;
            at ??= hero.CurrentTile;
            int casts = State.SpellsCastThisTurn;
            PlayHalf(hero, card, top, at.Occupant ?? hero, at.Axial, "cast");
            await Settle();
            DrillCheck($"{(top ? card.TopHalf : card.BottomHalf).Name} tier {tier} casts", State.SpellsCastThisTurn > casts, $"{State.SpellsCastThisTurn - casts}");
        }

        if (hero.Attunement is ArcaneAttunement arcane)
        {
            // Enemies at 1, 2, 2 and 3 tiles.
            (int shield, int charge)[] expected = { (3, 2), (4, 2), (5, 3), (6, 3), (7, 4) };
            for (int tier = 0; tier <= 4; tier++)
            {
                await Reset();
                Unit near = await Dummy(At(1)[0]);
                Unit left = await Dummy(At(2)[0]);
                Unit right = await Dummy(At(2)[^1]);
                Unit far = await Dummy(At(3)[0]);
                int crowd = PlayFoes().Count(f => !dummies.Contains(f) && grid.Distance(f.CurrentTile.Axial, hero.CurrentTile.Axial) <= 3);
                DrillEqual("Only the dummies stand near", 0, crowd);
                int hand = hero.DeckData.Hand.Count;
                await Cast("arcanist_repulsor_ring", false, null, tier);
                DrillEqual($"Inward Pulse tier {tier} shield", expected[tier].shield, hero.Stats.Shield);
                DrillEqual($"Inward Pulse tier {tier} Charge", expected[tier].charge, arcane.Charge);
                DrillEqual($"Inward Pulse tier {tier} draws", tier >= 3 ? 1 : 0, hero.DeckData.Hand.Count - hand);
                await Cast("arcanist_repulsor_ring", true, hero.CurrentTile, tier);
                DrillCheck($"Repulsor Ring tier {tier} hits only its ring", near.Stats.Health == 90
                    && (left.Stats.Health < 90 && right.Stats.Health < 90) == tier < 2
                    && far.Stats.Health < 90 == tier >= 2, $"{near.Stats.Health} {left.Stats.Health} {right.Stats.Health} {far.Stats.Health}");
            }
        }
        else
        {
            for (int tier = 0; tier <= 4; tier++)
            {
                int radius = new[] { 0, 1, 1, 2, 2 }[tier];
                foreach (bool top in new[] { true, false })
                {
                    await Reset();
                    TileData aim = At(2)[0];
                    Unit foe = await Dummy(aim);
                    Unit near = await Dummy(At(1).Concat(At(2)).Concat(At(3)).First(t => t.CanEnter(hero) && grid.Distance(t.Axial, aim.Axial) == 1));
                    Unit next = await Dummy(At(1).Concat(At(2)).Concat(At(3)).Concat(At(4)).First(t => t.CanEnter(hero) && grid.Distance(t.Axial, aim.Axial) == 2));
                    if (!top && tier == 0)
                    {
                        await Cast("chronomancer_undertow", false, aim);
                        DrillCheck("Riptide with nothing scheduled does nothing", foe.AttackTiming == IntentTiming.Normal, $"{foe.AttackTiming}");
                    }
                    await Cast("chronomancer_slow_fuse", true, aim);
                    AlmanacEntry fuse = Schedules.Mine(State, State.Almanac[^1].Caster).Single();
                    // A decoy's expiry timer is in the same list, sooner than the spell.
                    var timer = new AlmanacEntry { Hidden = true, TurnsRemaining = 1, Caster = fuse.Caster, Label = "timer" };
                    State.Almanac.Insert(0, timer);
                    await Cast("chronomancer_undertow", top, aim, tier);
                    int wide = top ? radius : new[] { 0, 0, 1, 1, 99 }[tier];
                    DrillEqual($"{(top ? "Undertow" : "Riptide")} tier {tier} Defers", 1 + (wide >= 1 ? 1 : 0) + (wide >= 2 ? 1 : 0),
                        new[] { foe, near, next }.Count(u => u.AttackTiming == IntentTiming.Deferred));
                    if (top)
                    {
                        int bonus = tier >= 2 ? 4 : 2;
                        DrillEqual($"Undertow tier {tier} maturity", bonus, fuse.MaturityBonus);
                        int before = foe.Stats.Health;
                        State.Almanac.Remove(fuse);
                        fuse.Tick();
                        fuse.Fire(State);
                        await Settle();
                        DrillEqual($"Undertow tier {tier} matured hit", 6 + bonus, before - foe.Stats.Health);
                    }
                    else
                    {
                        DrillCheck($"Riptide tier {tier} lands the spell now", !State.Almanac.Contains(fuse) && foe.Stats.Health < 90, $"{foe.Stats.Health}");
                        if (tier < 4)
                            DrillEqual($"Riptide tier {tier} leaves the timer", 1, timer.TurnsRemaining);
                    }
                }
            }
        }
        await Reset();
        foreach (Unit unit in PlayFoes())
            unit.Stats.Health = Math.Min(unit.Stats.Health, 20);

        GD.Print($"[Drill] {_drillChecks} checks, {_drillFailures.Count} failed");
        if (_drillFailures.Count > 0)
            throw new InvalidOperationException("Arcane and time drill: " + string.Join("; ", _drillFailures));
    }
}
#endif
