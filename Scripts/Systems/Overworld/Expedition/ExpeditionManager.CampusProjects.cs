using Godot;
using System;
using System.Collections.Generic;

// ============================================================
// ExpeditionManager.CampusProjects.cs  (partial of ExpeditionManager)
//
// Purpose:        A campus project in the field. As a party sets out, the
//                 pinned project gets one marked site within its reach,
//                 so there is never an expedition that cannot help it.
//                 The site stands on a place that was already there and
//                 leaves it as it was. Also the scholar in a settlement
//                 who can sell the same access, and the Refectory's meal.
//
//                 What the party takes is a claim (CampusProjects). It is
//                 settled in BankResources with everything else, so it
//                 comes home with the spoils or is lost with them.
// Layer:          Systems (expedition)
// Collaborators:  CampusProjects.cs (rules and claims), CampusMeals.cs,
//                 CycleState.ProjectLeads (where the site is),
//                 ExpeditionManager.cs (_Ready, OnPartyArrived,
//                 RestoreFromCombat, BankResources, the objective line)
// See:            docs/eternal_academy_v1.md section 5
// ============================================================

public partial class ExpeditionManager
{
    /// <summary>A site is put at least this far out where there is a choice, so it is a trip and not a
    /// tile beside the start.</summary>
    private const int ProjectSiteMinSteps = 3;

    /// <summary>The site whose page was just answered: the party standing on it now gets the place that
    /// was already there.</summary>
    private Vector2I? _projectPageDone;

    private Dictionary<string, string> ProjectLeads => SaveManager.ActiveSave?.Cycle?.ProjectLeads;

    // ── Setting out ──────────────────────────────────────────────────────

    /// <summary>From _Ready on a fresh deploy, once the party stands on the window: pack the meal, and
    /// mark a site for the pinned project.</summary>
    private void PrepareCampusProject()
    {
        var save = SaveManager.ActiveSave;
        if (save?.Cycle == null || string.IsNullOrEmpty(_fieldPartyId))
        {
            return;
        }
        save.Cycle.ProjectLeads ??= new Dictionary<string, string>();
        save.Cycle.ProjectLeads.Remove(_fieldPartyId);
        CampusProjects.ForgetClaims(save.Cycle, _fieldPartyId);
        if (Interval.Walking(save.Cycle))
        {
            return;   // the opening errand is the only thing in the field
        }
        CampusMeals.Pack(save, _fieldPartyId);

        var def = CampusProjects.Pinned(save);
        if (def == null || CampusProjects.IsQualified(save, def)
            || !def.IsLandmark && !def.Routes.Exists(r => r.Pattern == CampusProjects.PatternRecovery))
        {
            return;
        }
        if (FindProjectSite() is not { } at || !_window.TryLocalToWorld(at, out int x, out int y))
        {
            GD.PushWarning($"[CampusProjects] No tile the party can reach for {def.Id}.");
            return;
        }
        save.Cycle.ProjectLeads[_fieldPartyId] = $"{def.Id}|{x}|{y}";
        SaveManager.MarkDirty();
        LogRun("project_lead", $"{def.Id} at ({x},{y})", at: at);
        StampProjectSite();
        _toasts?.Push($"{def.Name}: {def.Site.Name} is marked, {StepsText(at)}.", QuestToastKind.Progress);
    }

    /// <summary>The nearest quiet place the party can walk to, or failing one a bare tile. Null only
    /// when the party cannot take a step.</summary>
    private Vector2I? FindProjectSite()
    {
        Vector2I start = _party.CurrentCoord;
        var steps = new Dictionary<Vector2I, int> { [start] = 0 };
        var queue = new Queue<Vector2I>();
        queue.Enqueue(start);
        Vector2I? nearPlace = null;
        Vector2I? bare = null;
        while (queue.Count > 0)
        {
            Vector2I at = queue.Dequeue();
            int d = steps[at];
            if (d > 0 && _window.TryLocalToWorld(at, out int x, out int y))
            {
                if (QuietPlace(at, x, y))
                {
                    if (d >= ProjectSiteMinSteps)
                    {
                        return at;
                    }
                    nearPlace ??= at;
                }
                else if (_overlay.OverlayAt(at).Poi == OverworldHex.POIType.None && _world.PoiAt(x, y) == null
                         && _world.ShardZoneAt(x, y) == null && (bare == null || steps[bare.Value] < ProjectSiteMinSteps))
                {
                    bare = at;
                }
            }
            foreach (var next in _grid.GetNeighbors(at))
            {
                if (!steps.ContainsKey(next) && _grid.Hexes.ContainsKey(next)
                    && TryTileAt(next, out var tile) && !tile.IsWater && !IsGuardTile(next) && !GuardBlocks(next, next))
                {
                    steps[next] = d + 1;
                    queue.Enqueue(next);
                }
            }
        }
        return nearPlace ?? bare;
    }

    /// <summary>A place nobody holds and nothing else is waiting on: an encounter, a stash, a shrine or
    /// a refuge still unspent.</summary>
    private bool QuietPlace(Vector2I local, int x, int y)
    {
        var ov = _overlay.OverlayAt(local);
        return !ov.Consumed
               && ov.Poi is OverworldHex.POIType.Narrative or OverworldHex.POIType.Stash
                   or OverworldHex.POIType.Shrine or OverworldHex.POIType.Rest
               && _world.PoiAt(x, y) is { Consumed: false, Guard: false }
               && Facets.BlightSiteAt(_world, SaveManager.ActiveSave, x, y) == null;
    }

    // ── The mark ─────────────────────────────────────────────────────────

    /// <summary>This party's marked site while its project still wants it, as project and window tile.</summary>
    private bool TryProjectLead(out CampusProjectDefinition def, out Vector2I local, out int x, out int y)
    {
        def = null;
        local = default;
        x = y = 0;
        if (_window == null || ProjectLeads == null || !ProjectLeads.TryGetValue(_fieldPartyId ?? "", out string text))
        {
            return false;
        }
        string[] f = (text ?? "").Split('|');
        var save = SaveManager.ActiveSave;
        def = CampusProjects.Get(f[0]);
        if (f.Length != 3 || !int.TryParse(f[1], out x) || !int.TryParse(f[2], out y)
            || !CampusProjects.IsOpen(save, def) || CampusProjects.IsQualified(save, def))
        {
            return false;
        }
        local = _window.LocalOf(x, y);
        return true;
    }

    /// <summary>What this party's marked site on a world tile is called, or "" for any other tile.</summary>
    private string ProjectSiteNameAt(int col, int row)
        => TryProjectLead(out var def, out _, out int x, out int y) && x == col && y == row ? def.Site.Name : "";

    /// <summary>Show the site as a landmark. Run whenever the window is rebuilt or moves. A site on bare
    /// ground, or on a place that has been spent since, is drawn as an encounter.</summary>
    private void StampProjectSite()
    {
        if (!TryProjectLead(out _, out Vector2I local, out _, out _) || !_grid.Hexes.ContainsKey(local))
        {
            return;
        }
        var ov = _overlay.OverlayAt(local);
        if (ov.Poi == OverworldHex.POIType.None || ov.Consumed)
        {
            ov.Poi = OverworldHex.POIType.Narrative;
            ov.Consumed = false;
        }
        ov.Landmark = true;
        SetOverlay(local, ov);
        _fog.RevealHex(local);
    }

    /// <summary>Take the mark away. The place under it, if there is one unspent, stays.</summary>
    private void DropProjectLead()
    {
        if (!TryProjectLead(out _, out Vector2I local, out int x, out int y))
        {
            ProjectLeads?.Remove(_fieldPartyId ?? "");
            return;
        }
        ProjectLeads.Remove(_fieldPartyId);
        SaveManager.MarkDirty();
        if (!PlaceStillThere(x, y))
        {
            ConsumeOverlayPoi(local);
        }
    }

    private bool PlaceStillThere(int x, int y) => _world.PoiAt(x, y) is { Consumed: false };

    private string StepsText(Vector2I local)
    {
        int d = _grid.Distance(_party.CurrentCoord, local);
        return d <= 0 ? "where you stand" : d == 1 ? "1 tile away" : $"{d} tiles away";
    }

    /// <summary>The objective line for a party with a project, or "" for none.</summary>
    private string ProjectObjectiveText()
    {
        var lines = new List<string>();
        var cycle = SaveManager.ActiveSave?.Cycle;
        foreach (var claim in CampusProjects.Claims(cycle, _fieldPartyId ?? ""))
        {
            var def = CampusProjects.Get(claim.ProjectId);
            if (claim.State == CampusProjects.ClaimHeld && def?.Route(claim.RouteId) is { } route)
            {
                lines.Add($"{def.Name}: you carry {route.Carrying}. Bring it home. If the expedition fails, it is lost.");
            }
        }
        if (lines.Count == 0 && TryProjectLead(out var wanted, out Vector2I local, out _, out _))
        {
            lines.Add($"{wanted.Name}: {wanted.Site.Name}, {StepsText(local)}.");
        }
        var (plan, left) = CampusMeals.Carried(cycle, _fieldPartyId);
        if (left > 0)
        {
            lines.Add(left == 1 ? $"{CampusMeals.NameOf(plan)}: heals after the next fight won."
                                : $"{CampusMeals.NameOf(plan)}: heals after each of the next {left} fights won.");
        }
        return string.Join("\n", lines);
    }

    // ── At the site ──────────────────────────────────────────────────────

    /// <summary>From OnPartyArrived: open the project's page on its site. False lets the place that was
    /// already there open instead.</summary>
    private bool TryProjectSite(Vector2I coord)
    {
        bool answered = _projectPageDone == coord;
        _projectPageDone = null;
        if (!TryProjectLead(out var def, out Vector2I local, out int x, out int y) || local != coord)
        {
            return false;
        }
        if (answered)
        {
            // Left for later. The mark's own ground has nothing else to open.
            return !PlaceStillThere(x, y);
        }
        // Written before the page, so a game closed on it comes back to the site and opens it again.
        SaveManager.MarkDirty();
        SaveManager.SaveIfDirty();
        _hasMarch = false;
        LogRun("project_site", def.Id, at: coord);

        if (def.IsLandmark)
        {
            var encounter = NarrativeEncounterLoader.FindGenericById(def.EncounterId);
            if (encounter == null)
            {
                GD.PushError($"[CampusProjects] {def.Id}: encounter '{def.EncounterId}' is missing.");
                DropProjectLead();
                return false;
            }
            var terrain = TerrainAt(coord);
            ShowNarrative(encounter, coord, choice =>
            {
                DropProjectLead();
                OnNarrativeCompleted(encounter, choice, terrain);
                if (CampusProjects.IsQualified(SaveManager.ActiveSave, def))
                {
                    _toasts?.Push($"{def.Name}: you have {def.Need}. Visit {CampusProjects.LandmarkName(def)} to finish.", QuestToastKind.Complete);
                }
                AfterProjectPage(coord);
            });
            return true;
        }

        var save = SaveManager.ActiveSave;
        var acts = new Dictionary<EncounterChoice, Action>();
        var page = new NarrativeEncounterData { Id = $"project_site_{def.Id}", Title = def.Site.Title, Body = def.Site.Body };
        foreach (var route in def.Routes)
        {
            if (route.Pattern != CampusProjects.PatternRecovery)
            {
                continue;
            }
            string worth = CampusProjects.CreditText(CampusProjects.CreditFor(save, def, route));
            AddProjectChoice(page, acts, $"{route.Label}. Covers {worth} of the cost.", route.Result,
                             () => TakeProjectRoute(def, route, coord, x, y));
        }
        AddProjectChoice(page, acts, def.Site.Leave, def.Site.LeaveResult, () => AfterProjectPage(coord));
        ShowNarrative(page, coord, choice => acts.GetValueOrDefault(choice)?.Invoke());
        return true;
    }

    private static void AddProjectChoice(NarrativeEncounterData page, Dictionary<EncounterChoice, Action> acts,
                                         string label, string result, Action act)
    {
        var choice = new EncounterChoice { Label = label, ResultText = result };
        page.Choices.Add(choice);
        acts[choice] = act;
    }

    private void TakeProjectRoute(CampusProjectDefinition def, CampusProjectRoute route, Vector2I coord, int x, int y)
    {
        var cycle = SaveManager.ActiveSave.Cycle;
        if (route.Guarded)
        {
            // The mark stays until the fight is won, so a withdrawal can come back to it.
            string terrain = TerrainAt(coord).ToString();
            var foes = EncounterPoolLoader.Pick(StagingTemplateRegion(), EncounterTier.Skirmish, terrain, DifficultyMultAt(coord));
            if (foes != null && foes.Enemies.Count > 0 && EncounterRouter.Instance != null)
            {
                CampusProjects.StakeClaim(cycle, _fieldPartyId, def.Id, route.Id, x, y);
                CommitCombat(coord, foes, terrain);
                return;
            }
            GD.PushWarning($"[CampusProjects] No fight could be made for {def.Id}. The party takes it unopposed.");
        }
        CampusProjects.HoldClaim(cycle, _fieldPartyId, def.Id, route.Id);
        DropProjectLead();
        LogRun("project_claim", $"{def.Id}: {route.Id}", at: coord);
        _toasts?.Push($"You carry {route.Carrying}. Bring it home to finish this part of {def.Name}.", QuestToastKind.Progress);
        AfterProjectPage(coord);
    }

    /// <summary>The page is closed: open the place the site stood on, as if the party had just come.</summary>
    private void AfterProjectPage(Vector2I coord)
    {
        SaveManager.MarkDirty();
        UpdateUI();
        if (ExpeditionComplete || !_window.TryLocalToWorld(coord, out int x, out int y) || !PlaceStillThere(x, y))
        {
            return;
        }
        _projectPageDone = coord;
        Callable.From(() => OnPartyArrived(coord)).CallDeferred();
    }

    // ── In a settlement ──────────────────────────────────────────────────

    /// <summary>From a settlement that is not the guild's own: a contact who can grant the pinned
    /// project's access. True when their page opened. <paramref name="then"/> runs once the party has
    /// turned them down or paid them.</summary>
    private bool OfferProjectAccord(Vector2I coord, Action then)
    {
        var save = SaveManager.ActiveSave;
        var def = CampusProjects.Pinned(save);
        var route = def?.Routes.Find(r => r.Pattern == CampusProjects.PatternAccord);
        if (route == null || CampusProjects.IsQualified(save, def)
            || CampusProjects.Claims(save.Cycle, _fieldPartyId).Exists(c => c.ProjectId == def.Id)
            || !_window.TryLocalToWorld(coord, out int x, out int y)
            || _world.SettlementAt(x, y) is not { IsGuildHome: false })
        {
            return false;
        }

        int purse = GoldEarned + save.Gold;
        var acts = new Dictionary<EncounterChoice, Action>();
        var page = new NarrativeEncounterData
        {
            Id = $"project_accord_{def.Id}",
            Title = def.Accord.Title,
            Body = def.Accord.Body + (purse < route.Fee
                ? $"\n\nYou could also pay {route.Fee} gold for this, but you have {purse}." : ""),
        };
        var table = NegotiationEncounterLoader.Load(route.Negotiation);
        if (table != null)
        {
            string worth = CampusProjects.CreditText(CampusProjects.CreditFor(save, def, route));
            AddProjectChoice(page, acts, $"{route.Label}. A deal covers {worth} of the cost. No deal gives nothing.", "", () =>
            {
                CampusProjects.StakeClaim(save.Cycle, _fieldPartyId, def.Id, route.Id, x, y);
                LaunchNegotiationAt(table, coord, KingdomIdAt(coord));
            });
        }
        if (purse >= route.Fee)
        {
            AddProjectChoice(page, acts, $"{route.FeeLabel}. Covers none of the cost.", route.Result, () =>
            {
                int carried = Math.Min(GoldEarned, route.Fee);
                GoldEarned -= carried;
                save.Gold -= route.Fee - carried;
                LogRun("project_fee", $"{def.Id}: {route.Id}", goldDelta: -carried, at: coord);
                FinishAccord(def, route, paidFor: true);
                then?.Invoke();
            });
        }
        AddProjectChoice(page, acts, def.Accord.Leave, "", then);
        ShowNarrative(page, coord, choice => acts.GetValueOrDefault(choice)?.Invoke());
        return true;
    }

    /// <summary>An agreement holds the moment it is made: there is nothing to carry home.</summary>
    private void FinishAccord(CampusProjectDefinition def, CampusProjectRoute route, bool paidFor)
    {
        CampusProjects.ForgetClaims(SaveManager.ActiveSave.Cycle, _fieldPartyId, def.Id);
        DropProjectLead();
        string line = CampusProjects.SettleRoute(SaveManager.ActiveSave, def.Id, route.Id, $"{_fieldPartyId}:{route.Event}", paidFor);
        if (line != null)
        {
            _toasts?.Push(line, QuestToastKind.Complete);
        }
        SaveManager.MarkDirty();
        UpdateUI();
    }

    // ── Coming back from a fight or a table ──────────────────────────────

    /// <summary>What the party staked on this fight or table is now in hand, or gone. Returns true when
    /// a fight for a project's cargo was won, so the place under it is not spent by it.</summary>
    private bool ResolveProjectStake(Vector2I resultHex, bool won, List<(string, Color)> spoils)
    {
        var cycle = SaveManager.ActiveSave?.Cycle;
        if (!_window.TryLocalToWorld(resultHex, out int x, out int y)
            || CampusProjects.ResolveStake(cycle, _fieldPartyId, x, y, won) is not { } claim)
        {
            return false;
        }
        var def = CampusProjects.Get(claim.ProjectId);
        var route = def.Route(claim.RouteId);
        if (route.Pattern == CampusProjects.PatternAccord)
        {
            FinishAccord(def, route, paidFor: false);
            return false;
        }
        DropProjectLead();
        LogRun("project_claim", $"{def.Id}: {route.Id}", at: resultHex);
        spoils.Add(($"You carry {route.Carrying}. Bring it home to finish this part of {def.Name}.", UITheme.Gold));
        return true;
    }

    /// <summary>A won fight's card is closed. A patrol can catch the party on the very tile it was walking
    /// to, so the site there opens now: there is no other way to open it without stepping away. After the
    /// site's own fight, the place it stood on opens instead.</summary>
    private void OpenProjectGround(bool projectFight)
    {
        if (ExpeditionComplete || _party == null)
        {
            return;
        }
        Vector2I here = _party.CurrentCoord;
        if (projectFight)
        {
            AfterProjectPage(here);
        }
        else if (TryProjectLead(out _, out Vector2I site, out _, out _) && site == here)
        {
            OnPartyArrived(here);
        }
    }

    /// <summary>A fight was won: serve the meal, if the party still has one.</summary>
    private void ServeCampusMeal(List<(string, Color)> spoils)
    {
        var save = SaveManager.ActiveSave;
        string plan = CampusMeals.Carried(save?.Cycle, _fieldPartyId).plan;
        int percent = CampusMeals.Serve(save?.Cycle, _fieldPartyId);
        if (percent <= 0)
        {
            return;
        }
        int healed = 0;
        foreach (string id in ActiveRunCompanionIds())
        {
            var c = save.Companions.Find(m => m != null && m.Id == id);
            if (c == null)
            {
                continue;
            }
            int after = CampusMeals.Healed(c.ExpeditionHP, c.BaseHP, percent);
            healed += after - c.ExpeditionHP;
            c.ExpeditionHP = after;
        }
        if (WizardWithThisForce)
        {
            int after = CampusMeals.Healed(PlayerSession.WizardExpeditionHP, PlayerSession.WizardExpeditionMaxHP, percent);
            healed += after - PlayerSession.WizardExpeditionHP;
            PlayerSession.WizardExpeditionHP = after;
        }
        spoils.Add(($"{CampusMeals.NameOf(plan)}: {(healed > 0 ? $"your party heals {healed} health in all." : "nobody was hurt.")}", UITheme.TextPrimary));
    }

    // ── Home ─────────────────────────────────────────────────────────────

    /// <summary>From BankResources, before its save: what the party carried for a project is settled in
    /// the same write as the spoils.</summary>
    private void SettleCampusProjects(GuildSaveData save, bool extracted)
    {
        if (save.Cycle == null || string.IsNullOrEmpty(_fieldPartyId))
        {
            return;
        }
        var lines = CampusProjects.SettleClaims(save, _fieldPartyId, extracted, out int extraDays);
        foreach (string line in lines)
        {
            _toasts?.Push(line, extracted ? QuestToastKind.Complete : QuestToastKind.Progress);
        }
        if (extraDays > 0 && save.Cycle.FieldParties?.Find(p => p != null && p.Id == _fieldPartyId) is { } party)
        {
            party.BusyUntilDay += extraDays;
        }
        save.Cycle.ProjectLeads?.Remove(_fieldPartyId);
        save.Cycle.PartyMeals?.Remove(_fieldPartyId);
    }
}
