#if DEBUG
using Godot;
using System;
using System.Linq;
using System.Threading.Tasks;
using System.Collections.Generic;

// ============================================================
// CombatManager.HeadlessSeats.cs
//
// Purpose:        Play what a school seat does in a staged fight: that
//                 each effect starts, that it is used up when it says
//                 so, and that nothing happens without the seat. One
//                 case for each school. A case asks for it with
//                 "drill": "seats". Tiers, doctrines, blight and saves
//                 are SchoolSeatAssert's.
// Layer:          Debug tools
// Collaborators:  CombatManager.SchoolSeats.cs, SeatState.cs,
//                 CombatManager.HeadlessNecromancer.cs (DrillCheck,
//                 DrillEqual), tools/combat_playtest (suite "seats")
// See:            docs/eternal_academy_v1.md section 15
// ============================================================

public partial class CombatManager
{
    private async Task RunSeatDrill()
    {
        Unit hero = PlayParty().Single(u => u.CompanionId == "wizard");
        SelectUnit(hero);
        Dictionary<Unit, int> usual = PlayParty().Concat(PlayFoes()).ToDictionary(u => u, u => u.Stats.MaxHealth);
        foreach (Unit unit in usual.Keys)
        {
            unit.Stats.MaxHealth = unit.Stats.Health = 200;
        }
        DrillCheck("No seat was built, so none is in force", hero.Seat == null, $"{hero.Seat?.BuildingId}");

        List<TileData> Open(int min, int max) => grid.Tiles.Values
            .Where(t => t != null && t.CanEnter(hero) && !t.IsOccupied && !t.IsBlocked && t.IsWalkable
                && grid.Distance(t.Axial, hero.CurrentTile.Axial) >= min && grid.Distance(t.Axial, hero.CurrentTile.Axial) <= max)
            .OrderBy(t => grid.Distance(t.Axial, hero.CurrentTile.Axial)).ThenBy(t => t.Axial.X).ThenBy(t => t.Axial.Y).ToList();

        SeatState Sit(int tier, string doctrine = "", string choice = "")
            => hero.Seat = new SeatState { BuildingId = SchoolSeats.SeatOf(hero.School), Tier = tier, Doctrine = doctrine, Choice = choice };

        async Task Settle()
        {
            for (int i = 0; i < 4; i++)
            {
                await PlayFrame();
            }
            await WaitForPlayStack();
        }

        async Task<Card> Cast(string id, bool top, TileData at = null, bool free = false)
        {
            Card card = CardDatabase.Instantiate(CardDatabase.GetByName(id));
            hero.DeckData.Hand.Add(card);
            hero.Stats.MaxMana = 20;
            hero.Stats.Mana = 20;
            if (free)
            {
                State.CardCostDeltas[card.InstanceId] = 20;
            }
            at ??= hero.CurrentTile;
            bool cast = PlayHalf(hero, card, top, at.Occupant ?? hero, at.Axial, "cast");
            await Settle();
            DrillCheck($"{(top ? card.TopHalf : card.BottomHalf).Name} casts", cast, $"{cast}");
            return card;
        }

        switch (hero.School)
        {
            case CardSchool.Tinker:
                await TinkerSeat();
                break;
            case CardSchool.Enchanter:
                await EnchanterSeat();
                break;
            case CardSchool.Druid:
                await DruidSeat();
                break;
            case CardSchool.Necromancer:
                await NecromancerSeat();
                break;
            case CardSchool.Chronomancer:
                await ChronomancerSeat();
                break;
            case CardSchool.Arcanist:
                await ArcanistSeat();
                break;
        }
        // The fight that follows is an ordinary one, at ordinary health.
        hero.Seat = null;
        foreach (var (unit, health) in usual)
        {
            if (unit.Stats.IsAlive)
            {
                unit.Stats.MaxHealth = unit.Stats.Health = health;
            }
        }

        async Task TinkerSeat()
        {
            var ledger = (TinkerAttunement)hero.Attunement;
            Unit Build() => State.OnSummonRequested("turret", Open(1, 2)[0], 0);
            async Task Lose(Unit unit)
            {
                unit.KillFromEffect();
                await Settle();
            }
            Unit plain = Build();
            int hp = plain.Stats.MaxHealth, damage = plain.AttackDamage;
            await Lose(plain);
            ledger.OnCombatStart();

            Sit(1, choice: SchoolSeats.Casing);
            Unit first = Build(), second = Build();
            DrillEqual("Casing on the first construct", hp + 2, first.Stats.Health);
            DrillEqual("and not on the second", hp, second.Stats.Health);
            await Lose(first);
            ledger.OnCombatStart();
            DrillEqual("Tier 1 gives nothing back for a loss", hp, Build().Stats.MaxHealth);
            foreach (Unit unit in ConstructRegistry.All(State, 0).ToList())
            {
                await Lose(unit);
            }

            ledger.OnCombatStart();
            Sit(2, choice: SchoolSeats.Calibration);
            first = Build();
            DrillEqual("Calibration on the first construct", damage + 1, first.AttackDamage);
            await Lose(first);
            ledger.OnCombatStart();
            second = Build();
            DrillEqual("The next after a loss has it too", damage + 1, second.AttackDamage);
            await Lose(second);
            ledger.OnCombatStart();
            Unit third = Build();
            DrillEqual("Once", damage, third.AttackDamage);

            await Lose(third);
            SeatState seat = Sit(3, SchoolSeats.PrecisionEngine, SchoolSeats.Casing);
            seat.Spend("first");
            ledger.OnCombatStart();
            Unit only = Build();
            DrillCheck("The button is there", SeatAction(hero, true) is { Enabled: true }, SeatAction(hero, true)?.Label);
            DrillCheck("An enemy cannot be nominated", !TrySeatAction(hero, PlayFoes()[0], null), "refused");
            DrillCheck("A construct can", TrySeatAction(hero, only, null), "marked");
            DrillCheck("Precision Engine", only.Stats.Health == hp && only.Stats.MaxHealth == hp + 2 && only.AttackDamage == damage + 1,
                $"{only.Stats.Health}/{only.Stats.MaxHealth} {only.AttackDamage}");
            Unit other = Build();
            DrillCheck("A second construct ends it", only.Stats.MaxHealth == hp && only.AttackDamage == damage, $"{only.Stats.MaxHealth} {only.AttackDamage}");
            await Lose(other);
            DrillCheck("Losing that one brings it back", only.Stats.MaxHealth == hp + 2 && only.AttackDamage == damage + 1, $"{only.Stats.MaxHealth} {only.AttackDamage}");

            await Lose(only);
            Sit(3, SchoolSeats.AssemblyLine, SchoolSeats.Casing);
            ledger.OnCombatStart();
            int[] gains = new int[3];
            for (int i = 0; i < 3; i++)
            {
                ledger.OnCombatStart();
                await Lose(Build());
                gains[i] = ledger.Tier;
            }
            DrillCheck("Assembly Line gives 1 more for two losses", gains[0] == gains[2] + 1 && gains[1] == gains[0], string.Join(",", gains));
        }

        async Task EnchanterSeat()
        {
            var weave = (WeaveAttunement)hero.Attunement;
            int Last(int turns)
            {
                TileData tile = Open(1, 4).First(t => t.Glyph == null);
                return State.Glyphs.Prepare(tile, hero, g => g.DurationTurns = turns).DurationTurns;
            }
            DrillEqual("No seat, no extra round", 2, Last(2));
            Sit(1);
            DrillEqual("A glyph with no time limit is left alone", 0, Last(0));
            DrillEqual("The first timed glyph", 3, Last(2));
            DrillEqual("The second", 2, Last(2));
            Sit(3, SchoolSeats.LongThread);
            DrillCheck("Long Thread", (Last(2), Last(2), Last(2), Last(2)) == (3, 3, 3, 2), "three, then none");

            foreach (TileData tile in grid.Tiles.Values.Where(t => t?.Glyph != null).ToList())
            {
                State.Glyphs.Remove(tile);
            }
            foreach (Unit foe in PlayFoes())
            {
                foe.RemoveStatus("named");
            }
            weave.OnCombatStart();
            weave.Add(2);
            Sit(2);
            await PlayEndTurn();
            DrillEqual("The Weave holds once", 2, weave.Weave);
            await PlayEndTurn();
            DrillEqual("and then comes undone", 0, weave.Weave);

            SelectUnit(hero);
            Sit(3, SchoolSeats.ChosenName);
            Unit far = PlayFoes().OrderByDescending(f => grid.Distance(f.CurrentTile.Axial, hero.CurrentTile.Axial)).First();
            DrillCheck("Yourself cannot be chosen", !TrySeatAction(hero, hero, null), "refused");
            DrillCheck("An enemy can", TrySeatAction(hero, far, null), far.Name);
            weave.Add(4);
            DrillCheck("Chosen Name", far.HasStatus("named"), $"{far.HasStatus("named")}");
            DrillCheck("It is used up", SeatAction(hero, true) == null, "no button");
        }

        async Task DruidSeat()
        {
            var wilding = (WildingAttunement)hero.Attunement;
            GrowthManager growth = State.Growth;
            TileData stage = grid.Tiles.Values.Where(t => t != null && (!t.IsOccupied || t.Occupant == hero) && t.CanEnter(hero))
                .OrderByDescending(t => grid.GetNeighbors(t.Axial).Count(n => CanPlantAt(n))).ThenBy(t => t.Axial.X).ThenBy(t => t.Axial.Y).First();
            bool CanPlantAt(Vector2I at) => grid.GetTile(at) is { IsOccupied: false, IsBlocked: false, IsWalkable: true } n && growth.IsOpenFertile(n);
            hero.PlaceOnTile(stage);
            List<TileData> Beds() => grid.GetNeighbors(stage.Axial).Select(grid.GetTile).Where(t => CanPlant(hero, t)).ToList();
            wilding.Spend();

            Sit(1);
            TileData bed = Beds()[0];
            DrillCheck("Far ground is refused", !TrySeatAction(hero, null, Open(3, 6)[0]), "refused");
            DrillCheck("Round 1 plants", TrySeatAction(hero, null, bed) && bed.GrowthStage == 1, $"stage {bed.GrowthStage}");
            DrillEqual("It gives no Wilding", 0, wilding.Charges);
            DrillCheck("Once", !TrySeatAction(hero, null, Beds()[0]) && SeatAction(hero, true) == null, "used up");

            Sit(2);
            wilding.GainCharges(2);
            DrillCheck("Decay is held with living ground", SeatHoldsDecay(hero), "held");
            DrillCheck("Once a fight", !SeatHoldsDecay(hero), "not held");
            growth.Harvest(bed);
            foreach (TileData tile in grid.Tiles.Values.Where(t => t is { GrowthStage: > 0 }).ToList())
            {
                growth.Harvest(tile);
            }
            Sit(2);
            DrillCheck("Without living ground it is not", !SeatHoldsDecay(hero) && hero.Seat.Left("decay") == 1, "not held, not used");
            growth.Seed(bed, 3, hero);
            wilding.Spend();
            wilding.GainCharges(2);
            await PlayEndTurn();
            DrillCheck("A real turn start holds it", hero.Seat.Left("decay") == 0 && wilding.Charges >= 2, $"{wilding.Charges}");

            SeatState seat = Sit(3, SchoolSeats.Husbandry);
            seat.Spend("plant");
            TileData old = grid.Tiles.Values.First(t => t != null && growth.IsOpenFertile(t) && !t.IsOccupied);
            growth.Seed(old, 2, hero);
            SeatSwitch(hero);
            DrillEqual("Switched off, a harvest is whole", 2, growth.Harvest(old));
            SeatSwitch(hero);
            old = grid.Tiles.Values.First(t => t != null && growth.IsOpenFertile(t) && !t.IsOccupied);
            growth.Seed(old, 2, hero);
            DrillEqual("Husbandry takes 1 stage less", 1, growth.Harvest(old));
            DrillEqual("and leaves a Sapling", 1, old.GrowthStage);

            int Riot(string doctrine)
            {
                foreach (Unit beast in playerUnits.Where(u => IsValidActor(u) && u.IsWildlife).ToList())
                {
                    NecroEffectUtil.Dismiss(State, beast);
                }
                Sit(3, doctrine);
                foreach (TileData tile in grid.Tiles.Values.Where(t => t != null && growth.IsOpenFertile(t) && !t.IsOccupied).Take(12))
                {
                    growth.Seed(tile, 3, hero);
                }
                int before = playerUnits.Count(u => IsValidActor(u) && u.IsWildlife);
                growth.ApplyRiot(hero);
                return playerUnits.Count(u => IsValidActor(u) && u.IsWildlife) - before;
            }
            int usual = Riot("");
            await Settle();
            DrillEqual("Wild Hunt calls 1 more beast", usual + 1, Riot(SchoolSeats.WildHunt));
        }

        async Task NecromancerSeat()
        {
            var grief = (GriefAttunement)hero.Attunement;
            Unit Raise(int hp = 5) => NecroEffectUtil.SpawnSpirit(State, "spirit", Open(1, 3)[0], 0, hp, 2, 3);
            void ClearSpirits()
            {
                foreach (Unit spirit in SpiritsOf(hero).ToList())
                {
                    NecroEffectUtil.Dismiss(State, spirit);
                }
            }
            grief.OnCombatStart();
            Unit plain = Raise();
            int hp = plain.Stats.Health, ap = plain.CurrentActionPoints;
            Sit(1);
            DrillEqual("The first spirit has 1 more HP", hp + 1, Raise().Stats.Health);
            DrillEqual("The second does not", hp, Raise().Stats.Health);

            Sit(2);
            grief.OnCombatStart();
            grief.GainCharges(2);
            await PlayEndTurn();
            DrillCheck("Grief holds with a spirit", hero.Seat.Left("decay") == 0 && grief.Charges >= 2, $"{grief.Charges}");
            ClearSpirits();
            await Settle();
            Sit(2);
            grief.SetChargesDirectly(2);
            DrillCheck("Without one it does not", !SeatHoldsDecay(hero), "not held");

            Sit(3, SchoolSeats.Procession);
            int[] points = { Raise().CurrentActionPoints, Raise().CurrentActionPoints, Raise().CurrentActionPoints };
            DrillCheck("Procession: the first two act twice", points[0] == ap * 2 && points[1] == ap * 2 && points[2] == ap, $"{ap}: {string.Join(",", points)}");

            ClearSpirits();
            await Settle();
            Sit(3, SchoolSeats.VigilForOne);
            Unit a = Raise(10), b = Raise(10);
            a.Stats.Health = 1;
            b.Stats.Health = 5;
            DrillCheck("A spirit can be chosen", TrySeatAction(hero, b, null), b.Name);
            grief.ForceFlood();
            DrillCheck("Vigil for One heals the chosen spirit", b.Stats.Health == b.Stats.MaxHealth && b.Stats.Shield == 2, $"{b.Stats.Health} {b.Stats.Shield}");
            DrillEqual("and not the other", 1, a.Stats.Health);
            grief.ForceFlood();
            DrillEqual("Once", 1, a.Stats.Health);
            Sit(3, SchoolSeats.VigilForOne);
            grief.ForceFlood();
            DrillEqual("Unchosen, the most wounded", a.Stats.MaxHealth, a.Stats.Health);
        }

        async Task ChronomancerSeat()
        {
            var fate = (FateAttunement)hero.Attunement;
            const string self = "chronomancer_slow_fuse";
            TileData Aim() => Open(2, 2)[0];
            Sit(1, choice: SchoolSeats.Sequence);
            SeatTurnStart(hero);
            fate.OnCombatStart();
            await Cast(self, true, Aim(), free: true);
            DrillEqual("A free spell is not a paid one", 0, hero.Seat.Paid.Count);
            await Cast(self, true, Aim());
            int one = fate.Charges;
            DrillEqual("One paid spell gives nothing", 1, hero.Seat.Left("foresight"));
            await Cast(self, true, Aim());
            DrillCheck("The second gives 1 Foresight", hero.Seat.Left("foresight") == 0 && fate.Charges > one, $"{one} then {fate.Charges}");

            Sit(1, choice: SchoolSeats.Vigil);
            await Cast(self, true, Aim());
            DrillEqual("Vigil does nothing on your turn", 1, hero.Seat.Left("foresight"));
            fate.OnCombatStart();
            State.EnemyPhaseContext = true;
            SeatAfterCast(hero, CardDatabase.GetByName(self).Prebuilt.TopHalf, null, true);
            State.EnemyPhaseContext = false;
            DrillEqual("and gives 1 Foresight on the enemy's", 1, fate.Charges);

            int Kept(int tier, string doctrine)
            {
                Sit(tier, doctrine, SchoolSeats.Vigil);
                fate.OnCombatStart();
                fate.OnEnemyTurnStart();
                int kept = 0;
                for (int i = 0; i < 4; i++)
                {
                    fate.SetChargesDirectly(FateAttunement.MaxCharges);
                    fate.OnEnemyTurnStart();          // a full bank, and nobody answers
                    fate.SetChargesDirectly(0);
                    fate.OnEnemyTurnStart(SeatKeepsReflex(hero, fate));
                    kept += fate.HasFreeReaction ? 1 : 0;
                }
                return kept;
            }
            DrillCheck("Kept: not at tier 1, once at tier 2, twice with Watchfire",
                (Kept(1, ""), Kept(2, ""), Kept(3, SchoolSeats.Watchfire)) == (0, 1, 2), $"{Kept(1, "")} {Kept(2, "")} {Kept(3, SchoolSeats.Watchfire)}");
            Sit(2);
            fate.SetChargesDirectly(4);
            fate.OnEnemyTurnStart();
            fate.ConsumeFreeReaction();
            DrillCheck("A used Reflex is not kept", !SeatKeepsReflex(hero, fate), "not kept");

            Sit(3, SchoolSeats.PhaseEcho);
            SeatTurnStart(hero);
            TileData start = hero.CurrentTile, away = Open(1, 2)[0];
            hero.PlaceOnTile(away);
            fate.SetChargesDirectly(4);
            SeatTurnEnd(hero);
            DrillCheck("Phase Echo switched off stays put", hero.CurrentTile == away, $"{hero.CurrentTile.Axial}");
            SeatSwitch(hero);
            fate.SetChargesDirectly(3);
            SeatTurnEnd(hero);
            DrillCheck("With 3 Foresight it waits", hero.CurrentTile == away && hero.Seat.Left("echo") == 1, $"{hero.CurrentTile.Axial}");
            fate.SetChargesDirectly(4);
            hero.ApplyStatus("rooted", 1);
            SeatTurnEnd(hero);
            DrillCheck("Rooted, it waits", hero.CurrentTile == away && hero.Seat.Left("echo") == 1, $"{hero.CurrentTile.Axial}");
            hero.RemoveStatus("rooted");
            SeatTurnEnd(hero);
            DrillCheck("Phase Echo goes back", hero.CurrentTile == start && hero.Seat.Left("echo") == 0, $"{hero.CurrentTile.Axial}");
        }

        async Task ArcanistSeat()
        {
            var arcane = (ArcaneAttunement)hero.Attunement;
            const string pulse = "arcanist_repulsor_ring";
            Sit(1, choice: "arcanist_other");
            await Cast(pulse, false);
            DrillEqual("Another card is not the marked one", 1, hero.Seat.Left("marked"));
            Sit(1, choice: pulse);
            arcane.OnCombatStart();
            await Cast(pulse, false, free: true);
            int plain = arcane.Charge;
            DrillEqual("A free cast does not count", 1, hero.Seat.Left("marked"));
            arcane.OnCombatStart();
            await Cast(pulse, false);
            DrillEqual("The marked card gives 1 Charge", plain + 1, arcane.Charge);
            arcane.OnCombatStart();
            await Cast(pulse, false);
            DrillEqual("Once", plain, arcane.Charge);

            Sit(2, choice: "arcanist_other");
            arcane.SetChargesDirectly(6);
            hero.DeckData.Hand.Clear();
            arcane.Add(2);
            DrillCheck("An overflow still draws, and 1 is kept", hero.DeckData.Hand.Count == 2 && hero.Seat.Reserve == 1, $"{hero.DeckData.Hand.Count} {hero.Seat.Reserve}");
            SeatReturnCharge(hero);
            DrillEqual("It waits for a payment", 1, hero.Seat.Reserve);
            arcane.Spend(3);
            SeatTurnEnd(hero);
            DrillEqual("and then comes back", 4, arcane.Charge);
            arcane.SetChargesDirectly(6);
            arcane.Add(1);
            DrillEqual("Once", 0, hero.Seat.Reserve);

            Sit(3, SchoolSeats.Precedent, "arcanist_other");
            hero.DeckData.Pages.Clear();
            arcane.OnTurnStart();
            SeatSwitch(hero);
            Card kept = await Cast(pulse, false);
            DrillCheck("Precedent writes the first spell on the leaf", hero.DeckData.Pages.Contains(kept) && !hero.DeckData.DiscardPile.Contains(kept)
                && !hero.DeckData.Hand.Contains(kept), $"{hero.DeckData.Pages.Count} pages");
            Card next = await Cast(pulse, false);
            DrillCheck("and not the second", !hero.DeckData.Pages.Contains(next), "discarded");

            Sit(3, SchoolSeats.Corollary, "arcanist_other");
            arcane.OnCombatStart();
            CardHalf[] halves = CardDatabase.Blueprints.Where(b => b.School == CardSchool.Arcanist).Take(3).Select(b => b.Prebuilt.TopHalf).ToArray();
            foreach (CardHalf half in new[] { halves[0], halves[0], halves[1], halves[1] })
            {
                SeatAfterCast(hero, half, null, true);
            }
            DrillEqual("Two different spells are not three", 0, arcane.Charge);
            SeatAfterCast(hero, halves[2], null, true);
            DrillEqual("Corollary", 2, arcane.Charge);
        }
    }
}
#endif
