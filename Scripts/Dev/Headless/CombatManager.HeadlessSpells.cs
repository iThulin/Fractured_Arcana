#if DEBUG
using Godot;
using System;
using System.Linq;
using System.Collections.Generic;

// ============================================================
// CombatManager.HeadlessSpells.cs
//
// Purpose:        Score supported halves in the selected unit's own hand.
// Layer:          Debug tools
// Collaborators:  CombatManager.Headless.cs
// See:            docs/headless_combat_v1.md
// ============================================================

public partial class CombatManager
{
    private bool PlayDirectSpell(string name) => name is "Spell Weave" or "Arcane Missile" or "Surge Bolt" or "Cascade Bolt" or "Arcane Lash" or "Charge Siphon" or "Disrupt" or "Paradox Bolt" or "Split Second" or "Stolen Moment" or "Conduit Bolt" or "Arc Bolt" or "Magnetic Clamp" or "Creeping Thorn" or "Lash Out" or "Sink"
        or "Magic Missile" or "Focused Strike" or "Jolt" or "Counter"
        or "Geas" or "Mana Tithe" or "Sap" or "Hex Mark" or "Glyph Bolt"
        or "Grief Strike" or "Elegy";
    private bool PlayCanFireAt(Unit u, Card c, Vector2I a, List<Unit> enemies)
    {
        foreach (var h in new[] { c.TopHalf, c.BottomHalf })
        {
            if (h == null || h.ManaCost > u.Stats.Mana)
                continue;
            if (u.School == CardSchool.Elementalist ? h != c.TopHalf : !PlayDirectSpell(h.Name))
                continue;
            if (enemies.Any(v => PlayCanSpell(h, a, v)))
                return true;
        }
        return false;
    }

    // Route every cast through the same hand handler as a player drop.
    // The temporary control is never attached to the scene.
    private bool PlayHalf(Unit actor, Card card, bool top, Unit target, Vector2I tile, string action,
        TileData second = null)
    {
        int health = PlayHealth(target);
        int casts = State.SpellsCastThisTurn;
        string key = CardPlayKey(card, top);
        string previous = OpenPlay(actor, key);
        bool played = false;
        var ui = new CardUi();
        try
        {
            ui.SetCard(card);
            OnCardDroppedOnTile(ui, top, grid.GetTileView(tile));
            if (TwoStepPending && second != null && _twoStepLegalTiles.Contains(second.Axial))
            {
                _twoStepChoice = second;   // as TryHandleTwoStepClick does with the second click
                ClearTwoStepHighlight();
                OnCardDroppedOnTile(ui, top, grid.GetTileView(tile));
            }
            ClearTwoStep();
            played = !actor.DeckData.Hand.Contains(card) || (action != "reflex" && State.SpellsCastThisTurn > casts);
        }
        finally
        {
            ui.Free();
            ClosePlay(actor, key, previous, played);
        }
        if (!played)
            return false;

        CardHalf half = top ? card.TopHalf : card.BottomHalf;
        PlayEvent(action, actor, target, health - PlayHealth(target), half.Name);
        return true;
    }

    private bool PlaySchoolSpell(Unit u)
    {
        if (u.DeckData == null)
            return false;
        List<Unit> targets = PlayTargets(u);
        int mana = u.Stats.Mana;
        List<Vector2I> sites = PlayGoals(u).ToList();
        bool traveling = u.CurrentActionPoints > 0 && u.EffectiveMoveRange < 4 && sites.Any() && sites.Min(a => grid.Distance(PlayPosition(u), a)) > 3;
        List<Unit> viable = targets.Where(v => PlayDistance(u, v) <= 6 && grid.HasLineOfSight(PlayPosition(u), PlayPosition(v))).ToList();
        bool contact = viable.Any();
        var choices = new List<(int score, Card card, bool top, Unit target, Vector2I spot, string kind)>();
        foreach (Card card in u.DeckData.Hand)
            foreach (bool top in new[] { true, false })
            {
                CardHalf h = top ? card.TopHalf : card.BottomHalf;
                if (h == null || h.ManaCost > mana || FindChooseOne(h.Effects) != null)
                    continue;
                string name = h.Name;
                void Add(int value, Unit target, string kind, Vector2I? pos = null)
                {
                    if (value > 0)
                        choices.Add((value, card, top, target, pos ?? PlayPosition(target), kind));
                }
                if (PlayDirectSpell(name))
                {
                    foreach (var v in targets.Where(v => PlayCanSpell(h, PlayPosition(u), v)))
                    {
                        // Estimates rank options. The card effects decide actual damage.
                        int dmg = name switch
                        {
                            "Cascade Bolt" => 7,
                            "Spell Weave" or "Disrupt" or "Lash Out" or "Arc Bolt" => 5,
                            "Impact Calculus" => 8,
                            "Surge Bolt" => 3 * (1 + State.SpellsCastThisTurn),
                            "Creeping Thorn" or "Stolen Moment" or "Arcane Missile" => 3,
                            "Sink" => 2,
                            _ => 4
                        };
                        int bonus = name switch
                        {
                            "Spell Weave" when mana >= 3 => 16,
                            "Stolen Moment" => 8,
                            "Conduit Bolt" => 9,
                            "Split Second" or "Arcane Lash" => 6,
                            _ => 0
                        };
                        Add(PlayRate(u, v) + dmg * 2 + bonus + (dmg >= PlayHealth(v) ? 32 : 0), v, "cast");
                    }
                }
                else if (name is "Arcane Slide" or "Tinker Step" or "Between Moments" or "Field Step" or "Grave Road" or "Hollow Step" or "Sigil Slide")
                {
                    if (traveling && !contact)
                        Add(42, u, "step");
                }
                else if (name == "Haste" && u.CurrentActionPoints > 0)
                {
                    Unit ally = PlayParty().Where(m => m.IsMartial && m.CurrentActionPoints > 0 && PlayDistance(u, m) <= 6 && m.EffectiveMoveRange < 4).FirstOrDefault();
                    if (ally != null && PlayGoals(ally).Any() && PlayGoals(ally).Min(t => grid.Distance(t, PlayPosition(ally))) > 3)
                        Add(contact ? 22 : 46, ally, "support");
                }
                else if (name == "Mana Conduit" && mana <= 2 && contact)
                    Add(117, u, "support");
                else if (name == "Focus" && (!contact || u.DeckData.Hand.Count <= 2))
                    Add(9, u, "support");
                else if (name == "Delay Rune")
                {
                    foreach (var v in PlayFoes().Where(v => PlayCanSpell(h, PlayPosition(u), v)))
                        Add(32 + v.AttackRange * 2, v, "control");
                }
                else if (name == "Slow Fuse" && h.Targeting is SelectTileTarget delay)
                {
                    foreach (var v in viable.Where(v => !v.IsMapObject && PlayDistance(u, v) <= delay.range))
                        Add(25, v, "control");
                }
                else if (name is "Patience" or "Ward of Hours" or "Temporal Shield")
                {
                    if (contact || u.CurrentActionPoints == 0)
                        Add(name == "Patience" ? 8 : 6, u, "support");
                }
                else if (name is "Vent" or "Bolt-On Furnace" or "Bolt-On Grapple" or "Plating Kit" or "Workshop")
                {
                    foreach (var c in ConstructRegistry.All(State, 0).Where(c => PlayDistance(u, c) <= 4))
                        Add(name == "Vent" ? 6 * c.Heat : 15, c, "support");
                }
                else if (name is "Deploy Turret" or "Deploy Cannon" or "Deploy Sentinel" or "Deploy Mortar" or "Prototype")
                {
                    if (h.Targeting is not SelectEmptyTileTarget deploy)
                        continue;
                    bool guard = name == "Deploy Sentinel";
                    int reach = name switch { "Deploy Cannon" => 5, "Deploy Mortar" => 6, _ => 3 };
                    List<Unit> near = targets.Where(e => !e.IsMapObject && PlayDistance(u, e) <= reach + deploy.Range + 1).ToList();
                    if (!near.Any() && !(PlayDefending && _objectiveZone.Contains(PlayPosition(u))))
                        continue;
                    foreach (var t in grid.Tiles.Values)
                    {
                        Vector2I x = t.Axial;
                        if (!t.IsWalkable || t.IsBlocked || t.IsOccupied || t.IsHazardous || grid.Distance(x, PlayPosition(u)) > deploy.Range || grid.GetNeighbors(x).Count(a => grid.GetTile(a)?.IsWalkable == true) < 3)
                            continue;
                        if (ReachActive && _objectiveZone.Contains(x))
                            continue;
                        int shots = near.Count(v => grid.Distance(x, PlayPosition(v)) <= reach && grid.HasLineOfSight(x, PlayPosition(v)));
                        int d = near.Select(v => grid.Distance(x, PlayPosition(v))).DefaultIfEmpty(6).Min();
                        int score = guard ? 12 + (PlayDefending ? 25 : 0) - grid.Distance(x, PlayPosition(u)) : 36 + Math.Min(2, shots) * 12 - Math.Abs(d - 2) + (name == "Deploy Turret" ? 8 : 0);
                        Add(score, u, "deploy", x);
                    }
                }
                else if (name == "Recalibrate" && u.DeckData.Hand.Count <= 3)
                    Add(8, u, "support");
                else if (name is "Fabricate Armor" or "Kinetic Plate" or "Bed Down" or "Bramble Guard" or "Brace" or "Fortify" or "Ward")
                    Add(name == "Bramble Guard" || name == "Fabricate Armor" ? 14 : 9, u, "support");
                else if (name is "Shock Net" or "Wither Touch" or "Spores" or "Unfinished Business")
                {
                    foreach (var v in PlayFoes().Where(v => PlayCanSpell(h, PlayPosition(u), v)))
                        Add(name == "Spores" ? 34 + 7 * PlayFoes().Count(e => e != v && PlayDistance(v, e) <= 1) : 23, v, "control");
                }
                else if (name is "First Green" or "Take Root" or "Mire" or "Forage")
                {
                    if (h.Targeting is not SelectTileTarget plant)
                        continue;
                    foreach (var v in targets.Where(v => PlayDistance(u, v) <= plant.range))
                    {
                        int s = name == "First Green" || name == "Forage" ? 46 : 18;
                        Add(s + Math.Min(12, PlayRate(u, v) / 4), v, "growth");
                    }
                }
                else if (name == "Provision" || name == "Still Watch")
                    Add(u.DeckData.Hand.Count <= 3 ? 28 : 6, u, "support");
            }
        foreach (var choice in choices.OrderByDescending(x => x.score))
        {
            if (PlayHalf(u, choice.card, choice.top, choice.target, choice.spot, choice.kind))
                return true;
        }
        return false;
    }
}
#endif
