#if DEBUG
using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

// ============================================================
// EnemyFieldVerifier.cs
//
// Purpose:        Check field defenses, timed attacks and scaling.
// Layer:          Dev
// Collaborators:  GameBootstrap.cs, CombatSim.cs, Unit.cs,
//                 CombatManager.Triggers.cs
// See:            docs/enemy_field_actions_v1.md
// ============================================================

internal static class EnemyFieldVerifier
{
    internal static bool Run()
    {
        var units = new List<Unit>();
        Unit Place(string id, int x, int side = 1)
        {
            UnitDefinition def = UnitRegistry.Get(id);
            var unit = new Unit
            {
                Name = id,
                TeamId = side,
                DefinitionId = id,
                FieldProfile = id,
                AttackDamage = def.AttackDamage,
                Abilities = def.Abilities,
                Stats = new Stats { Health = def.MaxHealth, MaxHealth = def.MaxHealth }
            };
            units.Add(unit);
            unit.RecacheSelfAuras();
            unit.PlaceOnTile(new TileData { Axial = new Vector2I(x, 0) });
            return unit;
        }

        try
        {
            Unit source = Place("generic_ranger", 0, 0);
            Unit hunter = Place("mirage_hunter", 3);
            Unit guard = Place("clockwork_bulwark", 5);
            Unit ward = Place("generic_ranger", 6);
            guard.InterceptReady = true;
            ward.InterceptedBy = guard;

            for (int pass = 0; pass < 2; pass++)
            {
                CombatSim.Begin(null);
                try
                {
                    hunter.ApplyDamage(1, source);
                    hunter.ApplyDamage(6, source);
                    Require(CombatSim.HitsTo(hunter).SequenceEqual(new[] { 6 }), "Veil preview");
                    ward.ApplyDamage(4, source, Delivery.Bolt);
                    ward.ApplyDamage(7, source, Delivery.Bolt);
                    Require(CombatSim.HitsTo(guard).SequenceEqual(new[] { 4 }) &&
                        CombatSim.HitsTo(ward).SequenceEqual(new[] { 7 }), "Interception preview");
                }
                finally
                {
                    CombatSim.End();
                }
                Require(hunter.OpenVeilPhases == 0 && guard.InterceptReady &&
                    hunter.Stats.Health == hunter.Stats.MaxHealth, "Preview changed combat state");
            }
            hunter.ApplyDamage(1, source);
            hunter.ApplyDamage(6, source);
            Require(hunter.Stats.Health == hunter.Stats.MaxHealth - 6 && hunter.OpenVeilPhases == 2,
                "Veil resolution");
            Require(guard.ComputeMitigation(2).hpLoss == 0 && guard.ComputeMitigation(6).hpLoss == 4,
                "Closed Chitin");
            guard.OpenPlate = true;
            ward.ApplyDamage(4, source, Delivery.Bolt);
            ward.ApplyDamage(7, source, Delivery.Bolt);
            Require(guard.Stats.Health == guard.Stats.MaxHealth - 4 &&
                ward.Stats.Health == ward.Stats.MaxHealth - 7, "Open Chitin or interception");

            Unit lurker = Place("mire_lurker", 8);
            int threshold = lurker.Abilities.Single(a => a.Key == "regrowth").GetIntParam("threshold", 0);
            var heal = new RegrowthEffect(lurker, threshold, null);
            foreach ((int loss, int spent) in new[] { (4, 3), (5, 3), (1, 6), (1, 6) })
            {
                lurker.DamageTakenThisRound = 0;
                lurker.ApplyDamage(loss);
                heal.Resolve(null, null, null, null);
                Require(lurker.RecoverySpent == spent, $"Healing after {loss} damage");
            }
            Require(lurker.Stats.Health == lurker.Stats.MaxHealth - 5, "Healing cap");
            Unit hound = Place("carrion_hound", 10);
            int damage = hound.AttackDamage;
            var requiem = new RequiemEffect(hound, 1, null);
            for (int i = 0; i < 4; i++)
                requiem.Resolve(null, null, null, null);
            Require(hound.AttackDamage == damage + 3, "Requiem cap");
            Unit layer = Place("namer_seventh_layer", 12);
            int baseAttack = layer.AttackDamage;
            layer.InterceptReady = true;
            layer.BraceArmor = layer.Stats.Armor = 3;
            var unbind = new RequiemEffect(layer, 2, null);
            for (int i = 0; i < 3; i++)
                unbind.Resolve(null, null, null, null);
            Require(layer.AttackDamage == baseAttack + 4 && layer.BraceSuppressed &&
                !layer.InterceptReady && layer.Stats.Armor == 0, "Seventh Layer suppression");
            Unit charger = Place("cinder_charger", 14);
            charger.FieldDamageScale = 1.6f;
            Require(charger.FieldDamage(5) == 8 && charger.FieldDamage(3) == 5, "Field scaling");
            var plan = new EnemyIntent { Kind = IntentKind.Work, FieldMove = FieldAction.FireRun };
            Require(plan.HasFieldStrike, "Charge timing");
            plan.FieldMove = FieldAction.SplitFire;
            Require(plan.HasFieldStrike, "Split fire timing");
            plan.FieldMove = FieldAction.LiveBeam;
            Require(!plan.HasFieldStrike, "Reactive beam timing");
            plan.FieldMove = FieldAction.Relieve;
            Require(!plan.HasFieldStrike, "Guard swap timing");
            Unit plate = Place("korro_frost_plate", 16);
            Require(plate.ActiveChitin == 3 && plate.ComputeMitigation(4).hpLoss == 1, "Exam plate");
            Unit coil = Place("korro_proving_coil", 18);
            int limit = coil.Abilities.Single(a => a.Key == "regrowth").GetIntParam("threshold", 0);
            var mend = new RegrowthEffect(coil, limit, null);
            foreach (int loss in new[] { 19, 20 })
            {
                coil.DamageTakenThisRound = 0;
                coil.ApplyDamage(loss);
                mend.Resolve(null, null, null, null);
                Require(coil.Stats.Health == coil.Stats.MaxHealth - (loss == 20 ? loss : 0),
                    $"Exam healing after {loss} damage");
            }
            Unit rack = Place("korro_dummy_rack", 20);
            CombatManager.TrackPracticeGuard(rack, units);
            Unit dummy = Place("korro_practice_dummy", 21);
            CombatManager.TrackPracticeGuard(dummy, units);
            rack.ApplyDamage(1, source);
            rack.ApplyDamage(1, source);
            Require(dummy.Stats.Health == dummy.Stats.MaxHealth - 2 &&
                rack.Stats.Health == rack.Stats.MaxHealth, "Repeated adjacent guard");
            dummy.PlaceOnTile(new TileData { Axial = new Vector2I(22, 0) }, MovementKind.Forced);
            CombatSim.Begin(null);
            try
            {
                rack.ApplyDamage(1, source);
                Require(CombatSim.HitsTo(rack).SequenceEqual(new[] { 1 }), "Separated rack preview");
            }
            finally
            {
                CombatSim.End();
            }
            rack.ApplyDamage(1, source);
            Require(rack.Stats.Health == rack.Stats.MaxHealth - 1, "Separated rack hit");
            rack.PlaceOnTile(new TileData { Axial = new Vector2I(21, 0) }, MovementKind.Forced);
            Require(rack.BodyguardedBy == dummy, "Guard restored on rack movement");
            Unit foregone = Place("astrologer_foregone", 24);
            var prediction = new EnemyIntent
            {
                Kind = IntentKind.Channel,
                ThreatTiles = { new Vector2I(23, 0), new Vector2I(22, 0) }
            };
            Require(prediction.HasTwoPredictions(foregone) && !prediction.HasTwoPredictions(charger),
                "Only the Foregone Conclusion hides the final aim");
            prediction.ThreatTiles.RemoveAt(1);
            Require(!prediction.HasTwoPredictions(foregone), "Single prediction keeps its aim");
            Require(IntentMarkerText.Translate("ONDEATH:SPAWN2", showSpawn: false).Count == 0 &&
                IntentMarkerText.Translate("ONDEATH:SPAWN2").Count == 1, "Only one spawn description");
            GD.Print("[EnemyField] Defense, timing, scaling and intent checks passed.");
            return true;
        }
        catch (Exception error)
        {
            GD.PrintErr($"[EnemyField] {error}");
            return false;
        }
        finally
        {
            foreach (Unit unit in units)
                unit.Free();
        }
    }

    private static void Require(bool ok, string message)
    {
        if (!ok)
            throw new InvalidOperationException(message);
    }
}
#endif
