using Godot;

// ============================================================
// StrategicView.CampusMoves.cs  (partial of StrategicView)
//
// Purpose:        Moving a hall in the city. "Move this hall" on its card
//                 opens a small card and arms the ground: each click shows
//                 the footprint there, whether it may stand there and what
//                 it does to its connections. Nothing changes until it is
//                 confirmed.
// Layer:          UI (strategic view)
// Collaborators:  CampusGrounds.cs (what may move), CampusLinks.cs (the
//                 connections), WorldAtlas3D.cs (preview and move),
//                 HomeBuildingPanelHost.cs (the button)
// See:            docs/eternal_academy_v1.md section 16
// ============================================================

public partial class StrategicView
{
    private const float MoveCardWidth = 420f;

    /// <summary>The hall being moved, "" for none, and where it would stand.</summary>
    private string _movingId = "";
    private Vector2I? _moveTo;
    private int _moveRotation;
    private CanvasLayer _moveCard;
    private VBoxContainer _moveBox;

    private void BeginMove(string buildingId)
    {
        if (CampusBuildings.Find(SaveManager.ActiveSave, buildingId) is not { } b || CampusGrounds.CannotMoveReason(SaveManager.ActiveSave, buildingId) != null)
        {
            return;
        }
        EndMove();
        _floatingPanel?.Close();
        if (_buildModeBtn != null)
        {
            _buildModeBtn.ButtonPressed = false;
        }
        if (_annexButton != null)
        {
            _annexButton.ButtonPressed = false;
        }
        _movingId = buildingId;
        _moveRotation = b.Rotation;

        _moveCard = new CanvasLayer { Name = "MoveCard", Layer = 50 };
        AddChild(_moveCard);
        var card = new PanelContainer { MouseFilter = Control.MouseFilterEnum.Stop };
        card.SetAnchorsPreset(Control.LayoutPreset.TopRight);
        card.OffsetLeft = -MoveCardWidth;
        card.OffsetTop = HudManager.BarHeight;
        card.AddThemeStyleboxOverride("panel", UITheme.MakePanelStyle(UITheme.BgBase, UITheme.Gold));
        _moveCard.AddChild(card);
        var margins = CampusUi.MakeMargins(16, 12);
        card.AddChild(margins);
        _moveBox = CampusUi.MakeVBox(8);
        margins.AddChild(_moveBox);
        ShowMove();
    }

    /// <summary>A click on the campus while a hall is being moved. True when it was one.</summary>
    private bool PickMoveGround(Vector2I coord)
    {
        if (_movingId == "")
        {
            return false;
        }
        _moveTo = coord;
        ShowMove();
        return true;
    }

    private void ShowMove()
    {
        foreach (var child in _moveBox.GetChildren())
        {
            child.QueueFree();
        }
        var save = SaveManager.ActiveSave;
        string name = BuildingDatabase.GetTemplate(_movingId).Name;
        CampusUi.AddLine(_moveBox, $"Move {name}", UITheme.Gold);
        CampusUi.AddLine(_moveBox, "Moving is free. The hall keeps its tiers, its damage and what is paid into its project.", UITheme.TextSecondary);

        string refusal = "Click the ground where it should stand.";
        if (_moveTo is { } at)
        {
            _atlas3D?.PreviewHomeFootprint(_movingId, at, _moveRotation);
            refusal = _atlas3D?.HomePlacementRefusal(_movingId, at, _moveRotation);
            if (refusal == null)
            {
                CampusUi.AddLine(_moveBox, "It fits there.", UITheme.TextPrimary);
                foreach (string line in CampusLinks.MoveLines(save, _movingId, at, _moveRotation))
                {
                    CampusUi.AddLine(_moveBox, line, UITheme.TextPrimary);
                }
                int fouled = CampusGrounds.WorstGround(save, _movingId, at, _moveRotation);
                if (fouled > 0)
                {
                    CampusUi.AddLine(_moveBox, $"That ground is {CampusBlight.LevelName(fouled).ToLowerInvariant()}. The hall will suffer from it until you cleanse it.", UITheme.Warning);
                }
            }
        }
        AddMoveButton($"Turn it ({_moveRotation * 60}°)", null, () =>
        {
            _moveRotation = (_moveRotation + 1) % 6;
            ShowMove();
        });
        AddMoveButton("Move it here", refusal, ConfirmMove);
        AddMoveButton("Cancel", null, EndMove);
    }

    private void AddMoveButton(string text, string why, System.Action onPressed)
    {
        var button = CampusUi.MakeButton(text, 0, 32, UITheme.CampusSmallFontSize, isPrimary: false);
        button.SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin;
        button.Pressed += onPressed;
        _moveBox.AddChild(ButtonReason.Wrap(button, why));
    }

    private void ConfirmMove()
    {
        if (_moveTo is not { } to)
        {
            return;
        }
        string id = _movingId;
        int rotation = _moveRotation;
        EndMove();
        EnsureCityExploreToasts();
        bool moved = _atlas3D?.TryMoveHomeBuilding(id, to, rotation) == true;
        _cityExploreToasts?.Push(moved ? $"{BuildingDatabase.GetTemplate(id).Name} has moved." : "It could not be moved there.",
                                 moved ? QuestToastKind.Complete : QuestToastKind.Progress);
    }

    /// <summary>Put the move card away. Nothing has changed.</summary>
    private void EndMove()
    {
        if (_movingId == "")
        {
            return;
        }
        _movingId = "";
        _moveTo = null;
        _atlas3D?.ClearHomeFootprintPreview();
        _moveCard?.QueueFree();
        _moveCard = null;
        _moveBox = null;
    }
}
