using Godot;
using System;
using System.Linq;

// ============================================================
// TinkerPersistentEffects.cs
//
// Purpose:        Assembly Line deploys a free Drone at the start of
//                 each player turn for a few turns. A leaf effect
//                 adds the PersistentEffect to GameState.ActiveEffects,
//                 which the combat loop ticks at the start of the
//                 player's turn and culls when it runs out.
// Layer:          Effects
// Collaborators:  PersistentEffect.cs (base), GameState.cs
//                 (ActiveEffects, OnSummonRequested, Grid),
//                 CombatManager.cs (tick driver
//                 + the summon handler that enforces the cap)
// Notes:          Tinker constructs deploy through the standard
//                 summon path, so Assembly Line drones respect the
//                 live construct cap automatically.
// ============================================================

// ── Assembly Line (persistent) ──────────────────────────────────────
/// <summary>
/// At the start of each player turn, deploys a free Drone on an empty tile adjacent
/// to the owner. Spawns through GameState.OnSummonRequested, so it obeys the
/// construct cap and benefits from the current Schematics deploy bonus.
/// </summary>
public sealed class AssemblyLinePersistentEffect : PersistentEffect
{
    public Unit OwnerUnit;

    public AssemblyLinePersistentEffect(int turns, Entity owner, Unit ownerUnit)
    {
        TurnsRemaining = turns;
        Owner = owner;
        OwnerUnit = ownerUnit;
    }

    public override void Tick(GameState s)
    {
        TurnsRemaining--;

        if (s?.OnSummonRequested == null || s.Grid == null)
            return;
        if (OwnerUnit == null || !OwnerUnit.Stats.IsAlive || OwnerUnit.CurrentTile == null)
            return;

        foreach (var n in s.Grid.GetNeighbors(OwnerUnit.CurrentTile.Axial))
        {
            var td = s.Grid.GetTile(n);
            if (td != null && td.IsWalkable && !td.IsBlocked && td.Occupant == null)
            {
                var spawned = s.OnSummonRequested("drone", td, OwnerUnit.TeamId);
                if (spawned != null)
                    s.Log("[AssemblyLine] A drone rolls off the line.");
                else
                    s.Log("[AssemblyLine] Line idle: construct cap reached.");
                return;
            }
        }

        s.Log("[AssemblyLine] No open tile to deploy a drone this turn.");
    }
}

// ── Leaf creators ───────────────────────────────────────────────────

/// <summary>Leaf effect: brings an Assembly Line online for a number of turns.</summary>
public sealed class AssemblyLineEffect : EffectBase
{
    private readonly int _turns;
    public AssemblyLineEffect(int turns) { _turns = Math.Max(1, turns); }

    public override void Resolve(GameState s, Entity caster, TargetSet targets, EffectSnapshot snap)
    {
        if (s?.ActiveEffects == null)
        {
            s?.Log("[AssemblyLine] No active-effects list. Cannot start line.");
            return;
        }
        s.ActiveEffects.Add(new AssemblyLinePersistentEffect(_turns, caster, s.ActiveCasterUnit));
        s.Log($"[AssemblyLine] Online for {_turns} turn(s).");
    }
}
