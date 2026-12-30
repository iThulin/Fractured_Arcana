using Godot;

// ============================================================
// StrategicView.CampusWelcome.cs
//
// Purpose:        The hub's half of the campus introduction: show the
//                 page at the first quiet moment after a guild's first
//                 expedition, and go where its answer leads.
// Layer:          UI (strategic view)
// Collaborators:  CampusWelcome.cs (the page and when it is due),
//                 StrategicView.cs (PollChronicle, the Build button),
//                 StrategicView.CampusServices.cs (ShowServicePage),
//                 StrategicView.Tutorial.cs (EnterHomeCity)
// See:            docs/eternal_academy_v1.md section 18
// ============================================================

public partial class StrategicView
{
    /// <summary>True when the page was shown. It is marked as seen when it is answered, so a game closed on
    /// it shows it again.</summary>
    private bool ShowCampusWelcome()
    {
        var save = SaveManager.ActiveSave;
        if (!CampusWelcome.Due(save))
        {
            return false;
        }
        var page = CampusWelcome.Build(save);
        ShowServicePage(page.Story, choice =>
        {
            save.Ledger.Campus.WelcomeSeen = true;
            SaveManager.Save();
            // The page's way out when nothing can be pressed is not one of its own choices.
            if (choice != null && page.Goals.TryGetValue(choice, out var to) && to.goal != CampusWelcome.Goal.Nothing && EnterHomeCity())
            {
                GoToCampusGoal(to.goal, to.id);
            }
        });
        return true;
    }

    private void GoToCampusGoal(CampusWelcome.Goal goal, string id)
    {
        switch (goal)
        {
            case CampusWelcome.Goal.Build:
                _buildModeBtn.ButtonPressed = true;
                if (CampusWelcome.BuildHint(id) is { } hint)
                {
                    _cityExploreToasts?.Push(hint, QuestToastKind.Progress);   // under the one Build itself shows
                }
                break;
            case CampusWelcome.Goal.Hall when CampusBuildings.Find(SaveManager.ActiveSave, id) is { } hall:
                OnHomeBuildingPicked(id, new Vector2I(hall.Q, hall.R));
                break;
            case CampusWelcome.Goal.Landmark when CampusLandmarkRegistry.Get(id) is { } landmark:
                OnHomeLandmarkPicked(id, new Vector2I(landmark.Q, landmark.R));
                break;
        }
    }
}
