using Godot;

// ============================================================
// PauseManager.cs
//
// Purpose:        Autoload singleton that listens for ESC, opens
//                 the pause overlay on a high-layer CanvasLayer,
//                 and works out the right context from the current
//                 scene (ContextOf) so the menu shows the right buttons.
// Layer:          System
// Collaborators:  PauseMenu.cs (the overlay scene),
//                 PauseButton.cs (alternate entry point)
// See:            (none)
// ============================================================

/// <summary>Process-wide autoload that owns the pause overlay lifecycle. ESC toggles open/close, scene changes auto-update <see cref="CurrentContext"/>, and the overlay is hosted on a CanvasLayer at depth 100 so it renders over any 2D camera-driven scene.</summary>
public partial class PauseManager : Node
{
    public static PauseManager Instance { get; private set; }

    [Export] public string PauseMenuScenePath = "res://Scenes/UI/PauseMenu.tscn";

    /// <summary>What kind of scene is up. <see cref="PauseMenu"/> picks its buttons by it and <see cref="GameExit"/> decides by it whether quitting saves.</summary>
    public enum PauseContext
    {
        /// <summary>The title, founding, the deck screens, the ending: anything not named below.</summary>
        MainMenu,
        /// <summary>The strategic map and the campus.</summary>
        Hub,
        /// <summary>The field map.</summary>
        Expedition,
        InCombat,
        Negotiation,
        CardReward,
        Prologue,
    }

    public PauseContext CurrentContext { get; private set; } = PauseContext.MainMenu;

    private CanvasLayer _layer;       // The CanvasLayer that hosts the pause menu.
    private PauseMenu _activeMenu;
    private PackedScene _pauseMenuScene;

    public bool IsPaused => _activeMenu != null && IsInstanceValid(_activeMenu);

    public override void _Ready()
    {
        Instance = this;
        ProcessMode = ProcessModeEnum.Always;

        _pauseMenuScene = GD.Load<PackedScene>(PauseMenuScenePath);
        if (_pauseMenuScene == null)
            GD.PrintErr($"[PauseManager] Could not load pause menu scene at: {PauseMenuScenePath}");

        // Refresh context whenever scenes change.
        GetTree().NodeAdded += OnNodeAdded;
        // A scene change closes the menu (2026-11-05). The developer tools in Settings can
        // change scenes while the game is paused, and the menu lives outside the scene, so it
        // would stay up over the new scene with the tree still paused.
        GetTree().SceneChanged += OnSceneChanged;
    }

    private void OnSceneChanged()
    {
        if (IsPaused)
            ClosePauseMenu();
    }

    private void OnNodeAdded(Node n)
    {
        // Nodes added and freed in the same frame (label markers, tweens) can
        // reach here already invalid; a node added during a scene swap can have
        // no tree yet on our side.
        if (n == null || !IsInstanceValid(n))
            return;
        var tree = GetTree();
        if (tree == null)
            return;
        if (n.GetParent() == tree.Root && n != this)
            CallDeferred(nameof(InferContextFromCurrentScene));
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event is InputEventKey k && k.Pressed && !k.Echo
            && k.Keycode == Key.Escape)
        {
            if (IsPaused) ClosePauseMenu();
            else          OpenPauseMenu();

            GetViewport().SetInputAsHandled();
        }
    }

    // ════════════════════════════════════════════════════════════════════════
    //  Public API
    // ════════════════════════════════════════════════════════════════════════

    public void OpenPauseMenu()
    {
        if (IsPaused) return;
        if (_pauseMenuScene == null) return;

        InferContextFromCurrentScene();

        // CanvasLayer guarantees the pause menu renders above any 2D scene
        // (including ones with Camera2Ds, like the overworld). Layer 100 is
        // well above default UI layers.
        _layer = new CanvasLayer
        {
            Layer = 100,
            ProcessMode = ProcessModeEnum.Always,
        };
        GetTree().Root.AddChild(_layer);

        _activeMenu = _pauseMenuScene.Instantiate<PauseMenu>();
        _layer.AddChild(_activeMenu);
        _activeMenu.Configure(CurrentContext);

        GetTree().Paused = true;
    }

    public void ClosePauseMenu()
    {
        if (_activeMenu != null && IsInstanceValid(_activeMenu))
        {
            _activeMenu.QueueFree();
            _activeMenu = null;
        }
        if (_layer != null && IsInstanceValid(_layer))
        {
            _layer.QueueFree();
            _layer = null;
        }
        GetTree().Paused = false;
    }

    public void SetContext(PauseContext ctx) => CurrentContext = ctx;

    private void InferContextFromCurrentScene()
    {
        var current = GetTree().CurrentScene;
        if (current == null) return;
        CurrentContext = ContextOf(current);
    }

    /// <summary>By the scene's own class where it has one. The strategic map and the field map share a
    /// folder, so telling them apart by path offered "forfeit run" on the map.</summary>
    public static PauseContext ContextOf(Node scene)
    {
        switch (scene)
        {
            case null:
                return PauseContext.MainMenu;
            case StrategicView:
            case CampusScreen:
                return PauseContext.Hub;
            case ExpeditionManager:
                return PauseContext.Expedition;
            case CardRewardScreen:
                return PauseContext.CardReward;
            case PrologueScreen:
                return PauseContext.Prologue;
        }
        string path = (scene.SceneFilePath ?? "").ToLowerInvariant();
        if (path.Contains("/combat/"))
            return PauseContext.InCombat;
        return path.Contains("/negotiation/") ? PauseContext.Negotiation : PauseContext.MainMenu;
    }
}
