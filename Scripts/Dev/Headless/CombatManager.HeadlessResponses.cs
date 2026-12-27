#if DEBUG
using Godot;
using System;
using System.Linq;
using System.Collections.Generic;

// ============================================================
// CombatManager.HeadlessResponses.cs
//
// Purpose:        Use legal weapon techniques and Reflex responses.
// Layer:          Debug tools
// Collaborators:  CombatManager.Headless.cs
// See:            docs/headless_combat_v1.md
// ============================================================

public partial class CombatManager
{
    // Share the tray's affordability, targeting envelope and payment path.
    private bool PlayTechnique(Unit actor)
    {
        List<Unit> nearby = PlayFoes().Where(e => !e.IsMapObject).OrderByDescending(e => PlayRate(actor, e)).ToList();
        IEnumerable<ManeuverDefinition> moves = TrainingGrounds.ManeuversFor(SaveManager.ActiveSave, actor.WeaponClass)
            .Concat(StanceFinishersFor(actor))
            .Where(m => ManeuverBlockReason(actor, m) == null)
            .OrderByDescending(m => m.IsFinisher).ThenBy(m => m.IsReaction);
        foreach (ManeuverDefinition move in moves)
        {
            Unit target = null;
            if (move.IsReaction)
            {
                if (!nearby.Any(e => PlayDistance(actor, e) > 1 && PlayDistance(actor, e) <= 6))
                    continue;
            }
            else if (move.ShapeValue != ManeuverShape.Self)
            {
                BuildManeuverLegalTiles(actor, move);
                target = nearby.FirstOrDefault(e => _maneuverLegalTiles.Contains(PlayPosition(e)) &&
                    (!move.HasEffect("root") || !e.HasStatus("rooted")) &&
                    (!move.HasEffect("stagger") || !e.HasStatus("stagger")));
                _maneuverLegalTiles.Clear();
                if (target == null)
                    continue;
                if (move.ShapeValue == ManeuverShape.Line && move.HitsAllies)
                {
                    int reach = ManeuverReach(actor, move);
                    int axis = HexDirection.SnapToAxis(PlayPosition(actor), PlayPosition(target), reach);
                    if (axis < 0 || LineTiles(PlayPosition(actor), axis, reach).Any(a => grid.GetTile(a)?.Occupant?.TeamId == actor.TeamId))
                        continue;
                }
            }
            int ap = actor.CurrentActionPoints;
            int edge = actor.Edge;
            string key = "technique|" + move.Id;
            string previous = OpenPlay(actor, key);
            OnTechniquePressed(move.Id);
            if (_armedManeuver == move && target != null)
                TryHandleManeuverClick(target, null);
            if (_armedManeuver != null)
                DisarmManeuver();
            bool used = actor.CurrentActionPoints != ap || actor.Edge != edge || actor.ArmedReaction == move;
            ClosePlay(actor, key, previous, used);
            if (used)
            {
                PlayEvent(move.IsReaction ? "arm" : "maneuver", actor, target, edge - actor.Edge, move.Id);
                return true;
            }
        }
        return false;
    }

    private bool PlayReflex()
    {
        Unit responder = FindReactionResponder();
        if (responder == null)
            return false;
        OnPriorityRespondPressed();
        if (selectedUnit != responder)
            return false;
        foreach (Card card in responder.DeckData.Hand.ToArray())
        foreach (bool top in new[] { true, false })
        {
            CardHalf half = top ? card.TopHalf : card.BottomHalf;
            if (half == null || !State.IsReflex(half, responder) || State.IsOncePerFightSpent(half) ||
                !UnitCanPlay(half, responder) || FindChooseOne(half.Effects) != null)
                continue;
            Unit target = half.Name switch
            {
                "Frost Shard" or "Lava Flow" => PlayFoes().Where(e => PlayCanSpell(half, PlayPosition(responder), e))
                    .OrderByDescending(e => PlayRate(responder, e)).FirstOrDefault(),
                "Stone Skin" or "Ward of Hours" or "Temporal Shield" or "Kinetic Plate"
                    or "Fabricate Armor" or "Ward" or "Brace" or "Fortify" => responder,
                _ => null
            };
            if (target == null)
                continue;
            if (PlayHalf(responder, card, top, target, PlayPosition(target), "reflex"))
                return true;
        }
        return false;
    }
}
#endif
