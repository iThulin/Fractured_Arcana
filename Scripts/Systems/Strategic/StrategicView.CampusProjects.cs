using Godot;

// ============================================================
// StrategicView.CampusProjects.cs  (partial of StrategicView)
//
// Purpose:        The city view's half of the campus projects. The relief
//                 drill: take its return on the way in, and say how it
//                 went at the first quiet moment. A failed drill offers
//                 another go at once. The Refectory: the meal picker.
// Layer:          UI + orchestration (strategic)
// Collaborators:  ReliefDrill.cs, StrategicView.cs (_Ready,
//                 PollChronicle), HomeBuildingPanelHost.cs (the card the
//                 drill was started from), CampusMeals.cs
// See:            docs/eternal_academy_v1.md section 7
// ============================================================

public partial class StrategicView
{
    private ReliefDrill.Outcome? _drillOutcome;

    private void ConsumeDrillReturn() => _drillOutcome = ReliefDrill.ConsumeReturn();

    /// <summary>True when an outcome was shown, so the chronicle waits for the next quiet moment.</summary>
    private bool ShowPendingDrillOutcome()
    {
        if (_drillOutcome is not { } outcome)
        {
            return false;
        }
        _drillOutcome = null;
        if (outcome.Passed)
        {
            EnsureCityExploreToasts();
            _cityExploreToasts?.Push(outcome.Text, QuestToastKind.Complete);
            return true;
        }
        var again = new ConfirmationDialog
        {
            Title = "The Relief Drill",
            DialogText = outcome.Text,
            OkButtonText = "Run it again",
            CancelButtonText = "Not now",
        };
        again.Confirmed += () => ReliefDrill.Launch(GetTree(), SaveManager.ActiveSave);
        DialogFit.PopupOnce(this, again);
        return true;
    }

    /// <summary>The restored Refectory's door: choose what every party takes with it.</summary>
    private void ShowMealPicker()
    {
        var save = SaveManager.ActiveSave;
        if (save?.Cycle == null)
        {
            return;
        }
        EnsureCityNarrativePanel();
        if (_atlas3D != null)
        {
            _atlas3D.AcceptInput = false;
        }
        var page = CampusMeals.Picker(save);
        _cityNarrativePanel.Visible = true;
        _cityNarrativePanel.ShowEncounter(page, save.HasFlag, save.Cycle.SelectedSchool, save.Gold, save.Cycle.Campaign);
        _cityNarrativePanel.OnCompleted = choice =>
        {
            _cityNarrativePanel.Visible = false;
            if (_atlas3D != null)
            {
                _atlas3D.AcceptInput = true;
            }
            save.Cycle.MealPlan = CampusMeals.PlanAt(page.Choices.IndexOf(choice));
            SaveManager.Save();
            EnsureCityExploreToasts();
            _cityExploreToasts?.Push(save.Cycle.MealPlan == ""
                ? "Your parties set out without a meal."
                : $"Every party now sets out with a {CampusMeals.NameOf(save.Cycle.MealPlan)}.", QuestToastKind.Progress);
        };
    }
}
