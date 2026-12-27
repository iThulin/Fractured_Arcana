using Godot;
using System;

// ============================================================
// GameExit.cs
//
// Purpose:        The one way out of the game and back to the title:
//                 save what the scene allows, say so when the save
//                 fails, then go. The Menu's Quit, the title's, the
//                 campus's and the window's own close button all come
//                 here, so closing the window costs no more than
//                 pressing Quit.
//
//                 A fight, a table, a card reward and an open choice are
//                 not saved half way. The last save, made as they began,
//                 stands, and a load goes back to it.
// Layer:          System
// Collaborators:  SaveManager.cs, PauseManager.cs (what the scene is),
//                 ExpeditionManager.Sortie.cs (SafeToSave),
//                 GameBootstrap.cs (the window's close request),
//                 PauseMenu.cs, TitleScreen.cs, CampusScreen.cs
// See:            docs/save_and_session_v1.md
// ============================================================

public static class GameExit
{
    private static CanvasLayer _asking;

    /// <summary>Save and close the game.</summary>
    public static void Quit(SceneTree tree) =>
        Leave(tree, "Quit anyway", () => tree.Quit());

    /// <summary>Save, then do it. When the save fails the player is told first, and chooses.</summary>
    public static void Leave(SceneTree tree, string goAnyway, Action then)
    {
        if (SaveScene(tree.CurrentScene))
        {
            then();
            return;
        }
        if (_asking != null && GodotObject.IsInstanceValid(_asking))
        {
            return;   // already asking
        }

        // Over the Menu (layer 100) and alive while the tree is paused.
        _asking = new CanvasLayer { Layer = 110, ProcessMode = Node.ProcessModeEnum.Always };
        tree.Root.AddChild(_asking);
        var dialog = new ConfirmationDialog
        {
            Title = "Your game could not be saved",
            DialogText = "The save file could not be written. The disk may be full, or the save folder may be read-only.\n\n"
                       + "If you leave now, you lose everything since your last save.",
            OkButtonText = goAnyway,
            CancelButtonText = "Stay",
        };
        CanvasLayer layer = _asking;
        dialog.Confirmed += () =>
        {
            layer.QueueFree();
            then();
        };
        dialog.Canceled += () => layer.QueueFree();
        layer.AddChild(dialog);
        dialog.PopupCentered();
    }

    /// <summary>Write the guild in play if the scene can be saved as it stands. False only when a write was
    /// tried and failed.</summary>
    private static bool SaveScene(Node scene)
    {
        if (SaveManager.ActiveSave == null)
        {
            return true;
        }
        if (scene is ExpeditionManager field)
        {
            return !field.SafeToSave || SaveManager.Save();
        }
        switch (PauseManager.ContextOf(scene))
        {
            case PauseManager.PauseContext.InCombat:
            case PauseManager.PauseContext.Negotiation:
            case PauseManager.PauseContext.CardReward:
                return true;   // it starts again from the save made as it began
            case PauseManager.PauseContext.Hub:
                return SaveManager.Save();
            default:
                return !SaveManager.IsDirty || SaveManager.Save();
        }
    }
}
