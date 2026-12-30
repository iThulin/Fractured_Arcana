using Godot;

// ============================================================
// StrategicView.CampusProjects.cs  (partial of StrategicView)
//
// Purpose:        The city view's half of the campus projects. The relief
//                 drill: take its return on the way in, and say how it
//                 went at the first quiet moment. A failed drill offers
//                 another go at once.
// Layer:          UI + orchestration (strategic)
// Collaborators:  ReliefDrill.cs, StrategicView.cs (_Ready,
//                 PollChronicle), HomeBuildingPanelHost.cs (the card the
//                 drill was started from)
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
}
