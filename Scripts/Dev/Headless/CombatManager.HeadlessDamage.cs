#if DEBUG
using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

// ============================================================
// CombatManager.HeadlessDamage.cs
//
// Purpose:        Ledger every resolved hit by play, hero and enemy for
//                 the headless combat report.
// Layer:          Debug tools
// Collaborators:  CombatManager.Headless.cs, Unit.DamageResolved
// See:            docs/headless_combat_addendum_v1_1_damage_and_pools.md
// ============================================================

public partial class CombatManager
{
    private sealed class PlaySource
    {
        public string Key, Side, Actor;
        public int Plays, Hits, Damage, Mitigated, Kills;
    }

    private sealed class PlayFoeLine
    {
        public string Type, Name;
        public int FirstRound, Dealt, Taken;
        public bool Killed;
    }

    private readonly Dictionary<string, PlaySource> _playSources = new();
    private readonly Dictionary<Unit, PlayFoeLine> _playFoeLedger = new();
    private readonly List<PlayFoeLine> _playFoeOrder = new();
    private readonly Dictionary<Unit, string> _playOpen = new();
    private readonly HashSet<Unit> _playFallen = new();
    private Unit _playCasting;

    private void StartPlayLedger() => Unit.DamageResolved += OnPlayDamage;

    private void StopPlayLedger() => Unit.DamageResolved -= OnPlayDamage;

    // Called at the start of each round and at the end of the fight. Closes
    // every open play and enters any enemy that arrived since the last call.
    private void PlayLedgerRound()
    {
        _playOpen.Clear();
        foreach (Unit foe in PlayFoes())
            PlayNoteFoe(foe);
    }

    // Opens a play for the actor before the policy acts. Returns the play it
    // replaced so a rejected attempt can restore it.
    private string OpenPlay(Unit actor, string key)
    {
        _playOpen.TryGetValue(actor, out string previous);
        _playOpen[actor] = key;
        _playCasting = actor;
        return previous;
    }

    private void ClosePlay(Unit actor, string key, string previous, bool played)
    {
        _playCasting = null;
        if (played)
        {
            PlaySourceFor(key, "party", actor.CompanionId).Plays++;
            return;
        }
        if (previous == null)
            _playOpen.Remove(actor);
        else
            _playOpen[actor] = previous;
    }

    private static string CardPlayKey(Card card, bool top)
    {
        CardHalf half = top ? card.TopHalf : card.BottomHalf;
        return $"card|{card.BlueprintId}|{(top ? "top" : "bottom")}|{half?.Name}";
    }

    private string PlaySide(Unit unit)
    {
        if (unit == null)
            return "none";
        if (_playFoeLedger.ContainsKey(unit) || enemyUnits.Contains(unit))
            return "foe";
        if (playerUnits.Contains(unit) && !unit.IsStructure && !string.IsNullOrEmpty(unit.CompanionId))
            return "party";
        return "ally";
    }

    private PlaySource PlaySourceFor(string key, string side, string actor)
    {
        string id = actor + "#" + key;
        if (!_playSources.TryGetValue(id, out PlaySource entry))
        {
            entry = new PlaySource { Key = key, Side = side, Actor = actor };
            _playSources[id] = entry;
        }
        return entry;
    }

    private PlayFoeLine PlayNoteFoe(Unit unit)
    {
        if (unit == null)
            return null;
        if (_playFoeLedger.TryGetValue(unit, out PlayFoeLine line))
            return line;
        if (unit.IsStructure || !enemyUnits.Contains(unit))
            return null;
        line = new PlayFoeLine { Type = unit.DefinitionId, Name = unit.Name.ToString(), FirstRound = _playedRound };
        _playFoeLedger[unit] = line;
        _playFoeOrder.Add(line);
        return line;
    }

    private void OnPlayDamage(Unit victim, Unit source, int health, int mitigated)
    {
        if (!IsInstanceValid(this))
        {
            StopPlayLedger();
            return;
        }
        if (victim == null || health + mitigated <= 0)
            return;
        // A cast that names no source still resolves inside the policy's call.
        if (source == null && _playCasting != null)
            source = _playCasting;
        string side = PlaySide(source);
        string actor = side switch
        {
            "party" => source.CompanionId,
            "none" => "",
            _ => source.DefinitionId,
        };
        string key = side switch
        {
            "party" => _playOpen.TryGetValue(source, out string open) ? open : $"other|{actor}",
            "ally" => $"ally|{actor}",
            "foe" => $"foe|{actor}",
            _ => $"none|{PlaySide(victim)}",
        };
        PlaySource entry = PlaySourceFor(key, side, actor);
        entry.Hits++;
        entry.Damage += health;
        entry.Mitigated += mitigated;

        bool kill = victim.Stats.Health <= 0 && _playFallen.Add(victim);
        if (kill)
            entry.Kills++;
        PlayFoeLine struck = PlayNoteFoe(victim);
        if (struck != null)
        {
            struck.Taken += health;
            struck.Killed |= kill;
        }
        if (side == "foe" && PlaySide(victim) == "party")
        {
            PlayFoeLine attacker = PlayNoteFoe(source);
            if (attacker != null)
                attacker.Dealt += health;
        }
    }

    private object[] PlaySourceRows() => _playSources.Values
        .OrderBy(s => s.Side).ThenBy(s => s.Actor, StringComparer.Ordinal).ThenBy(s => s.Key, StringComparer.Ordinal)
        .Select(s => (object)new
        {
            key = s.Key, side = s.Side, actor = s.Actor, plays = s.Plays, hits = s.Hits,
            damage = s.Damage, mitigated = s.Mitigated, kills = s.Kills
        })
        .ToArray();

    private object[] PlayFoeRows() => _playFoeOrder
        .Select(f => (object)new
        {
            type = f.Type, name = f.Name, firstRound = f.FirstRound, dealt = f.Dealt, taken = f.Taken, killed = f.Killed
        })
        .ToArray();
}
#endif
