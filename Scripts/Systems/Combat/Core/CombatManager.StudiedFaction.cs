using Godot;
using System.Collections.Generic;
using System.Linq;

// ============================================================
// CombatManager.StudiedFaction.cs  (partial of CombatManager)
//
// Purpose:        The restored Observatory's reading in a fight. The
//                 first fight of an expedition with the studied faction
//                 in it shows that faction's plans for round 1. The
//                 reading is used up as it is given, and a plan made
//                 again before round 2 is read again.
// Layer:          Combat (runtime)
// Collaborators:  CombatManager.EnemyIntents.cs (PlanAllEnemyIntents,
//                 RevealIntent), CampusLandmarkServices.cs (packs it),
//                 CycleState.PartyStudies (what each party carries)
// See:            docs/eternal_academy_v1.md section 14
// ============================================================

public partial class CombatManager
{
    /// <summary>The faction this fight reads in round 1, or "".</summary>
    private string _studiedFaction = "";

    /// <summary>After every enemy has a plan. Uses the party's reading the first time it finds one of that
    /// faction, and shows the plans that are not already shown.</summary>
    private void ReadStudiedFaction()
    {
        if (roundNumber > 1)
        {
            return;
        }
        var cycle = SaveManager.ActiveSave?.Cycle;
        string party = PlayerSession.ExpeditionFieldPartyId ?? "";
        if (_studiedFaction == "" && PlayerSession.IsOnExpedition && cycle?.PartyStudies != null
            && cycle.PartyStudies.TryGetValue(party, out string faction)
            && enemyUnits.Any(u => IsValidActor(u) && u.FactionId == faction))
        {
            _studiedFaction = faction;
            cycle.PartyStudies.Remove(party);
            SaveManager.MarkDirty();
            combatUI?.AppendActionLog($"The Observatory has studied {CampusLandmarkServices.FactionName(faction)}. You can see what they will do in round 1.");
        }
        if (_studiedFaction == "")
        {
            return;
        }
        foreach (var enemy in enemyUnits)
        {
            if (IsValidActor(enemy) && enemy.FactionId == _studiedFaction && enemy.CurrentIntent is { Revealed: false })
            {
                enemy.CurrentIntent.Revealed = true;
                UpdateIntentDisplay(enemy);
            }
        }
    }
}
