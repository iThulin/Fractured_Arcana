using Godot;
using System.Collections.Generic;

// ============================================================
// ExpeditionManager.Sortie.cs
//
// Purpose:        Keeping the outing in the save while it is played,
//                 so closing the game never loses it and never gets the
//                 party out of anything. The slot (SortieState) is
//                 written with every save while the map is open, before
//                 every fight and table, and read back when a load
//                 finds it open.
//
//                 A fight or a table is not saved half way. Closing the
//                 game during one goes back to its start, with what the
//                 party had as it began: a site is stood on again, and
//                 what found the party (a patrol, a broken table) finds
//                 it again.
// Layer:          Overworld / expedition
// Collaborators:  ExpeditionManager.cs (_Ready, CaptureSortie,
//                   RestoreSortie, RestoreFromCombat),
//                 SortieResume.cs (routing and the fight's result),
//                 FieldExpeditionState.cs (SortieDetail),
//                 PauseMenu.cs (leaving), GameExit.cs (quitting)
// See:            docs/save_and_session_v1.md
// ============================================================

public partial class ExpeditionManager
{
    // SortieDetail.PendingKind values.
    private const string PendingAmbush = "ambush";
    private const string PendingEscalation = "escalation";
    private const string PendingTable = "table";

    /// <summary>A fight or a table is being entered. The slot holds the run as it was at that moment, and
    /// nothing written while the scene changes may replace it.</summary>
    private bool _leftForEncounter;

    /// <summary>Drop what an outing keeps in statics (SessionReset).</summary>
    public static void ForgetSession()
    {
        _wardedSites.Clear();
        _identifiedEncounters.Clear();
        _pinnedNegotiations.Clear();
        _lures.Clear();
        _auspiceTiles.Clear();
    }

    private static List<int> FlattenTiles(IEnumerable<Vector2I> tiles)
    {
        var flat = new List<int>();
        foreach (Vector2I tile in tiles)
        {
            flat.Add(tile.X);
            flat.Add(tile.Y);
        }
        return flat;
    }

    private static void FillTiles(HashSet<Vector2I> into, List<int> flat)
    {
        for (int i = 0; flat != null && i + 1 < flat.Count; i += 2)
        {
            into.Add(new Vector2I(flat[i], flat[i + 1]));
        }
    }

    /// <summary>The last act of _Ready: from here every save carries the run. A run reopened from disk then
    /// goes back into whatever it was closed on.</summary>
    private void BeginKeepingSortie(bool reopened, SortieState slot)
    {
        if (ExpeditionComplete || _leftForEncounter)
        {
            return;
        }
        SortieDetail was = slot?.Detail;
        bool owed = reopened && !_tableSwitch && !string.IsNullOrEmpty(was?.PendingKind);
        if (owed)
        {
            // Until it is entered the slot must keep saying so: no save may write over it.
            _ambushPending = true;
        }
        else
        {
            SaveManager.Saving += CaptureSortie;
            SaveManager.MarkDirty();
            SaveManager.SaveIfDirty();
        }
        if (reopened && !_tableSwitch)
        {
            WhenCurtainLifts(() => ReenterPending(was));
        }
    }

    /// <summary>A scene change asked for while the last one is still fading is dropped, so a run that goes
    /// straight on to a fight waits for the curtain first.</summary>
    private async void WhenCurtainLifts(System.Action then)
    {
        SceneTree tree = GetTree();
        do
        {
            await ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            if (!IsInstanceValid(this) || !IsInsideTree())
            {
                return;
            }
        }
        while (SceneTransition.IsTransitioning);
        then();
    }

    /// <summary>What the slot cannot say in numbers. Called by CaptureSortie.</summary>
    private SortieDetail FreezeDetail()
    {
        var detail = new SortieDetail
        {
            WizardHP = PlayerSession.WizardExpeditionHP,
            WizardMaxHP = PlayerSession.WizardExpeditionMaxHP,
            PortentSpent = PlayerSession.ScryingPortentSpentThisSortie,
            CaravanMet = _roamerSpent,
            PushingOnDry = _pushingOnDry,
            WardedSites = new List<string>(_wardedSites),
            PinnedNegotiations = new Dictionary<string, string>(_pinnedNegotiations),
            LureTiles = FlattenTiles(_lures),
            AuspiceTiles = FlattenTiles(_auspiceTiles),
            Weather = WeatherSystem.Freeze(),
            SpellEffects = OverworldSpellEffects.Freeze(),
            WeatherAttunement = SchoolSeats.FreezeWeatherCarry(),
        };
        if (_factionManager != null)
        {
            foreach (Vector2I tile in _factionManager.GetPatrolPositions())
            {
                detail.PatrolTiles.Add(tile.X);
                detail.PatrolTiles.Add(tile.Y);
            }
            detail.PatrolCooldowns = _factionManager.GetPatrolCooldowns();
        }
        return detail;
    }

    /// <summary>Put it back, before the parts of _Ready that read it. The patrols wait in the router, where
    /// a fight's return finds them too; RestoreSortie takes them from there.</summary>
    private void ThawDetail(SortieState slot)
    {
        SortieDetail detail = slot.Detail ??= new SortieDetail();
        slot.Return ??= new SortieReturn();
        PlayerSession.WizardExpeditionHP = detail.WizardHP;
        PlayerSession.WizardExpeditionMaxHP = detail.WizardMaxHP;
        PlayerSession.ScryingPortentSpentThisSortie = detail.PortentSpent;
        _roamerSpent = detail.CaravanMet;
        _pushingOnDry = detail.PushingOnDry;
        ForgetSession();
        _wardedSites.UnionWith(detail.WardedSites);
        foreach (var pin in detail.PinnedNegotiations)
        {
            _pinnedNegotiations[pin.Key] = pin.Value;
        }
        FillTiles(_lures, detail.LureTiles);
        FillTiles(_auspiceTiles, detail.AuspiceTiles);
        WeatherSystem.Thaw(detail.Weather);
        OverworldSpellEffects.Thaw(detail.SpellEffects);
        SchoolSeats.ThawWeatherCarry(detail.WeatherAttunement);

        var router = EncounterRouter.Instance;
        if (router == null)
        {
            return;
        }
        router.SavedPatrolPositions = new List<Vector2I>();
        for (int i = 0; i + 1 < detail.PatrolTiles.Count; i += 2)
        {
            router.SavedPatrolPositions.Add(new Vector2I(detail.PatrolTiles[i], detail.PatrolTiles[i + 1]));
        }
        router.SavedPatrolCooldowns = new List<int>(detail.PatrolCooldowns);
    }

    /// <summary>The patrols of a run resumed on the map itself, where they stood.</summary>
    private void RestoreResumedPatrols()
    {
        var router = EncounterRouter.Instance;
        if (router == null || _factionManager == null)
        {
            return;
        }
        _factionManager.RestorePatrolPositions(router.SavedPatrolPositions);
        _factionManager.RestorePatrolCooldowns(router.SavedPatrolCooldowns);
        router.SavedPatrolPositions.Clear();
        router.SavedPatrolCooldowns.Clear();
    }

    /// <summary>The one way out to a fight or a table: freeze the run into the router for the way back, and
    /// into the save for a game closed before then.</summary>
    private void LeaveForEncounter(EncounterRouter router, Vector2I coord, string pendingKind, string pendingId)
    {
        router.SavedStepsRemaining = StepsRemaining;
        router.SavedCurrentHP = CurrentHP;
        router.SavedGoldEarned = GoldEarned;
        router.SavedSplinterEarned = SplinterEarned;
        router.SavedMaterialEarned = MaterialEarned;
        router.SavedSuppliesEarned = SuppliesEarned;
        router.SavedEncountersWon = EncountersWon;
        router.SavedPartyCoord = _party.CurrentCoord;
        router.SavedCombatHexCoord = coord;
        if (_factionManager != null)
        {
            router.SavedPatrolPositions = _factionManager.GetPatrolPositions();
            router.SavedPatrolCooldowns = _factionManager.GetPatrolCooldowns();
        }

        CaptureSortie();
        _leftForEncounter = true;
        var slot = ActiveSortieSlot();
        if (slot != null)
        {
            slot.Detail.PendingKind = pendingKind;
            slot.Detail.PendingId = pendingId;
            slot.Detail.PendingX = coord.X;
            slot.Detail.PendingY = coord.Y;
            if (pendingKind == PendingTable)
            {
                slot.Detail.PendingKingdomId = NegotiationContext.OriginKingdomId;
                slot.Detail.PendingCompelled = NegotiationContext.FromCompulsion;
                slot.Detail.PendingTension = NegotiationContext.TensionShift;
            }
        }
        SaveManager.MarkDirty();
        SaveManager.SaveIfDirty();
    }

    /// <summary>A reopened run goes back into the fight or the table it was closed on, or opens the site it
    /// stands on.</summary>
    private void ReenterPending(SortieDetail was)
    {
        if (_party == null || ExpeditionComplete || _leftForEncounter)
        {
            return;
        }
        if (was.PendingKind != "")
        {
            _ambushPending = false;
            SaveManager.Saving += CaptureSortie;
        }
        var coord = new Vector2I(was.PendingX, was.PendingY);
        switch (was.PendingKind)
        {
            case PendingAmbush:
                OnPatrolCapturedPlayer(coord, was.PendingId);
                break;
            case PendingEscalation:
                LaunchNegotiationEscalation(coord, was.PendingId);
                break;
            case PendingTable:
                NegotiationEncounterData table = NegotiationEncounterLoader.Load(was.PendingId);
                if (table != null)
                {
                    LaunchNegotiationAt(table, coord, was.PendingKingdomId, was.PendingCompelled, was.PendingTension);
                }
                break;
            default:
                if (OpensAgain(_party.CurrentCoord))
                {
                    OnPartyArrived(_party.CurrentCoord);
                }
                break;
        }
    }

    /// <summary>Does the tile hold something the party walked into and has not settled? Places that only
    /// pay, mend or trade are left alone: arriving again would do it again.</summary>
    private bool OpensAgain(Vector2I coord)
    {
        if (TryProjectLead(out _, out Vector2I site, out _, out _) && site == coord)
        {
            return true;
        }
        TileOverlay here = _overlay.OverlayAt(coord);
        if (!here.Consumed && (here.Poi == OverworldHex.POIType.Combat || here.Poi == OverworldHex.POIType.Prison
            || here.Poi == OverworldHex.POIType.Narrative || here.Poi == OverworldHex.POIType.Negotiation))
        {
            return true;
        }
        return _window.TryLocalToWorld(coord, out int col, out int row) && _world.ShardZoneAt(col, row) != null;
    }

    // ── Leaving, from the pause menu ─────────────────────────────────────

    /// <summary>True while a page is open whose choice is not made. Nothing is written then: the last save,
    /// made as the party arrived, still holds the site.</summary>
    public bool ChoiceOpen => !ExpeditionComplete && _narrativePanel != null && _narrativePanel.Visible;

    /// <summary>May a quit write the run as it stands? Not over an open choice, and not once a fight has
    /// begun to load: what that fight uses up is already spent in memory.</summary>
    public bool SafeToSave => !ChoiceOpen && !_leftForEncounter && !_ambushPending;

    /// <summary>The party has come to a stop, so a write of the run costs no stutter.</summary>
    public bool StandsStill => _party != null && !_party.IsMoving && !_striding;

    /// <summary>The outing has ended and only the way home is left.</summary>
    public bool RunOver => ExpeditionComplete;

    /// <summary>Why the party cannot leave this moment, in plain words, or "" when it can.</summary>
    public string LeaveBlockedReason()
    {
        if (ChoiceOpen)
        {
            return "Make your choice on the open page first.";
        }
        if (_leftForEncounter || _ambushPending)
        {
            return "A fight is starting.";
        }
        return "";
    }

    /// <summary>The pause menu's way home: the map's own Leave button, with the same rules and the same
    /// price, or straight home when the outing is already over.</summary>
    public void LeaveFromMenu()
    {
        if (ExpeditionComplete)
        {
            SceneTransition.Quiet(GetTree(), StrategicScenePath, 0.9f);
        }
        else if (LeaveBlockedReason() == "")
        {
            OnExtractPressed();
        }
    }
}
