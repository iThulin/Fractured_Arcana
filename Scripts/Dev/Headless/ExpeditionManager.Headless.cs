#if DEBUG
using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using Site = OverworldHex.POIType;

// ============================================================
// ExpeditionManager.Headless.cs
//
// Purpose:        Choose a reachable field site and issue normal tile orders.
// Layer:          Debug tools
// Collaborators:  HeadlessCampaign, StridePlanner, ScoutReportPanel
// See:            docs/headless_combat_v1.md
// ============================================================

public partial class ExpeditionManager
{
    internal bool TakeTestOrder(ExpeditionOptions options)
    {
        if (_party == null || _party.IsMoving || _ambushPending)
            return false;
        CombatSummaryPanel summary = GetNodeOrNull<CombatSummaryPanel>("CombatSummaryPanel");
        if (summary != null)
        {
            summary.ContinueTest();
            return true;
        }
        if (_cityServices != null)
        {
            _cityServices.VisitTestCity(options);
            return true;
        }
        if (_narrativePanel.Visible)
        {
            if (options.Quests == "off" && options.Recruitment == "off")
                _narrativePanel.ContinueTest();
            else if (!_narrativePanel.ChooseTestAnswer(atHome: false))
                throw new InvalidOperationException("No supported answer in the road encounter.");
            return true;
        }
        if (_pendingEncounter != null)
        {
            _scoutPanel.EngageTest();
            return true;
        }

        Companion ally = HeadlessCombat.Ally;
        bool wounded = ally.ExpeditionHP > 0 && ally.ExpeditionHP < ally.BaseHP ||
            PlayerSession.WizardExpeditionHP > 0 && PlayerSession.WizardExpeditionHP < PlayerSession.WizardExpeditionMaxHP;
        bool mend = wounded && options.Recovery != "never";
        bool seekFight = HeadlessCombat.FieldFights < options.Fights;
        bool seekSite = HeadlessCombat.FieldSites < options.Sites;
        string end = HeadlessCombat.HeroDown ? "casualty"
            : StepsRemaining <= 0 ? "rations"
            : HeadlessCombat.FieldSteps >= options.MaxSteps ? "step_limit"
            : !seekFight && !seekSite && !mend && !HeadlessCombat.Recruiting &&
                (options.Quests == "off" || HeadlessCombat.VisitedCity && HeadlessCombat.VisitedStory) ? "targets"
            : null;

        Vector2I? next = end == null ? NextTestStep(options, seekFight, seekSite, mend) : null;
        if (!next.HasValue && options.ReturnPolicy == "safe" && !CanLeaveFreely() &&
            !HeadlessCombat.HeroDown && StepsRemaining > 0 && HeadlessCombat.FieldSteps < options.MaxSteps)
        {
            List<Vector2I> home = TestPath(_window.PartyStartLocal);
            if (home?.Count > 0)
            {
                next = home[0];
                HeadlessCombat.RecordFieldEvent("retreat", "Moving toward the staging point.");
            }
        }
        if (next.HasValue)
        {
            Vector2I from = _party.CurrentCoord;
            HandleTileOrder(next.Value);
            if (_striding)
                EndStride(null);   // Reassess the next order after one hop.
            if (_party.CurrentCoord == from && _pendingEncounter == null && !SceneTransition.IsTransitioning)
                throw new InvalidOperationException($"Rejected field order from {from} to {next}.");
            return true;
        }
        HeadlessCombat.RecordFieldEvent("return", end ?? "no_route");
        if (CanLeaveFreely())
            OnExtractPressed();
        else
            EmergencyExtract("The party returned under pursuit.");
        return true;
    }

    private List<Vector2I> TestPath(Vector2I goal)
    {
        _strideGoal = goal;
        bool CanVisit(Vector2I tile)
        {
            if (!StrideOrderable(tile))
                return false;
            TileOverlay overlay = _overlay.OverlayAt(tile);
            return tile == goal || overlay.Consumed || overlay.Poi == Site.None;
        }
        return StridePlanner.Plan(_party.CurrentCoord, goal, p => _grid.GetNeighbors(p),
            CanVisit, StrideEdgeCost, p => _grid.Distance(p, goal));
    }

    private Vector2I? NextTestStep(ExpeditionOptions options, bool seekFight, bool seekSite, bool mend)
    {
        Vector2I start = _party.CurrentCoord;
        Vector2I? next = null;
        int best = int.MaxValue;
        // No incidental story, negotiation or unplanned guard fights on a path.
        foreach (Vector2I goal in _grid.Hexes.Keys.OrderBy(p => p.X).ThenBy(p => p.Y))
        {
            if (goal == start || _fog.FogAt(goal) == OverworldHex.FogState.Hidden)
                continue;
            TileOverlay site = _overlay.OverlayAt(goal);
            if (site.Consumed || site.Poi == Site.None)
                continue;
            bool fight = site.Poi == Site.Combat || IsGuardTile(goal);
            bool rest = site.Poi is Site.Rest or Site.Outpost;
            bool city = false;
            bool rescue = false;
            bool story = false;
            if (!fight && (HeadlessCombat.Recruiting || options.Quests != "off") &&
                _window.TryLocalToWorld(goal, out int col, out int row))
            {
                city = !HeadlessCombat.VisitedCity && site.Poi is Site.Settlement or Site.Seat &&
                    _world.SettlementAt(col, row) is { Tier: SettlementTier.City, IsGuildHome: false };
                if (site.Poi == Site.Narrative)
                {
                    bool companion = _world.PoiAt(col, row)?.Kind == PoiKind.Companion;
                    rescue = companion && HeadlessCombat.Recruiting;
                    story = !companion && options.Quests != "off" && !HeadlessCombat.VisitedStory;
                }
            }
            bool wanted = city || rescue || story || (fight ? seekFight
                : rest ? mend || seekSite && options.Recovery == "always"
                : seekSite && site.Poi is Site.Stash or Site.Shrine);
            if (!wanted || GuardBlocks(goal, goal))
                continue;

            List<Vector2I> path = TestPath(goal);
            if (path == null || path.Count == 0)
                continue;
            int cost = StridePlanner.FuelEstimate(start, path, StrideEdgeCost, applyMomentum: false);
            if (rest && (mend || options.Recovery == "always"))
                cost -= 1000;
            else if (rescue || city && HeadlessCombat.Recruiting)
                cost -= 400;
            else if (story || city)
                cost -= 200;
            else if (fight && options.Travel == "battle" || !fight && options.Travel == "loot")
                cost -= 100;
            if (cost >= best)
                continue;
            // Crossing held ground requires a march toward the guard. At
            // low health the march halts before its first step.
            bool needsMarch = GuardBlocks(path[0], path[0]) && !IsGuardTile(path[0]);
            if (needsMarch && LowHealthStopsStride)
                continue;
            best = cost;
            next = needsMarch ? goal : path[0];
        }
        return next;
    }
}

public partial class ScoutReportPanel
{
    internal void EngageTest() => OnEngagePressed();
}

public sealed partial class CombatSummaryPanel
{
    internal void ContinueTest() => Close();
}

public partial class NarrativeEncounterPanel
{
    internal void ContinueTest()
    {
        if (_continueButton.Visible)
        {
            OnContinuePressed();
            return;
        }
        Button leave = _choiceContainer.GetChildren().OfType<Button>().Last(b => !b.Disabled);
        leave.EmitSignal(Button.SignalName.Pressed);
    }
}
#endif
