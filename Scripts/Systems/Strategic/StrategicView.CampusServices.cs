using Godot;
using System.Collections.Generic;

// ============================================================
// StrategicView.CampusServices.cs  (partial of StrategicView)
//
// Purpose:        The city view's half of the restored landmarks: open a
//                 landmark's page over the city and carry out the choice,
//                 show the one celebration for all six, and say how a
//                 recovery or cleansing fight went.
// Layer:          UI + orchestration (strategic)
// Collaborators:  CampusLandmarkServices.cs, AcademyWakes.cs,
//                 CampusRecovery.cs, StrategicView.cs (_Ready,
//                 OnHomeLandmarkPicked, PollChronicle)
// See:            docs/eternal_academy_v1.md section 14
// ============================================================

public partial class StrategicView
{
    /// <summary>Open a restored landmark's page. False when it is not restored, or has none.</summary>
    private bool ShowLandmarkDoor(string landmarkId, Vector2I coord)
    {
        var door = CampusLandmarkServices.Door(SaveManager.ActiveSave, landmarkId);
        if (door == null)
        {
            return false;
        }
        ShowServicePage(door.Page, choice =>
        {
            if (choice == door.Records)
            {
                ShowFloatingPanel(CampusLocationRegistry.ForLandmark(landmarkId).Panel, buildingId: "",
                                  titleOverride: CampusLandmarkRegistry.Get(landmarkId).DisplayName);
                _atlas3D?.FocusHomeBuilding(coord);
                return;
            }
            string line = door.Acts.GetValueOrDefault(choice)?.Invoke() ?? "";
            SaveManager.SaveIfDirty();
            if (line != "")
            {
                EnsureCityExploreToasts();
                _cityExploreToasts?.Push(line, QuestToastKind.Progress);
            }
        });
        return true;
    }

    /// <summary>A page of choices over the city that applies nothing itself.</summary>
    private void ShowServicePage(NarrativeEncounterData page, System.Action<EncounterChoice> onChosen)
    {
        var save = SaveManager.ActiveSave;
        EnsureCityNarrativePanel();
        if (_atlas3D != null)
        {
            _atlas3D.AcceptInput = false;
        }
        _cityNarrativePanel.Visible = true;
        _cityNarrativePanel.ShowEncounter(page, save.HasFlag, save.Cycle.SelectedSchool, save.Gold, save.Cycle.Campaign);
        _cityNarrativePanel.OnCompleted = choice =>
        {
            _cityNarrativePanel.Visible = false;
            if (_atlas3D != null)
            {
                _atlas3D.AcceptInput = true;
            }
            onChosen(choice);
        };
    }

    /// <summary>The celebration for all six landmarks, once ever, in the home city, when no story page is
    /// waiting. True when it was shown.</summary>
    private bool ShowCelebration()
    {
        var save = SaveManager.ActiveSave;
        if (!AcademyWakes.CelebrationDue(save) || !InCityView || _atlas3D?.ActiveCityIsHome != true)
        {
            return false;
        }
        var page = AcademyWakes.Celebration();
        ShowServicePage(page, choice =>
        {
            save.Ledger.Campus.CelebrationSeen = true;
            SaveManager.Save();
            if (page.Choices.IndexOf(choice) == 0 && CampusBuildings.Find(save, Charters.GrandHallId) is { } hall)
            {
                OnHomeBuildingPicked(Charters.GrandHallId, new Vector2I(hall.Q, hall.R));
            }
        });
        return true;
    }

    /// <summary>From _Ready: a recovery or cleansing fight came back.</summary>
    private void ConsumeCampusRecovery()
    {
        if (CampusRecovery.ConsumeReturn(SaveManager.ActiveSave) is not { Length: > 0 } line)
        {
            return;
        }
        if (_returnToasts.Count == 0)
        {
            CallDeferred(nameof(PushReturnToasts));
        }
        _returnToasts.Add(new CampusFightReturn.Line(line, QuestToastKind.Progress));
    }
}
