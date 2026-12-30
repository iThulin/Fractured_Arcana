using Godot;

// ============================================================
// GameBootstrap.cs
//
// Purpose:        Autoload that runs once at game startup to
//                 prime any process-wide registries (currently:
//                 the card database). Cheap to add new
//                 initialization steps here. This keeps that wiring
//                 out of individual scenes. Also hosts the dev
//                 entry points for CardVerifier (F9 in debug
//                 builds, or `--verify-cards` headless), saves on the
//                 window's close button, and saves what changed soon
//                 after each click (GameExit.KeepUp).
// Layer:          System
// Collaborators:  CardLoaderV2.cs (LoadCardsFromJson),
//                 CardVerifier.cs (dev verification pass)
// See:            README §3 (startup sequence)
// ============================================================

/// <summary>Singleton-style autoload that primes process-wide registries at game startup. Currently only loads the card database; add additional initialization steps here as the project grows.</summary>
public partial class GameBootstrap : Node
{
    public override void _Ready()
    {
        // Stock engine controls (text fields, sliders, dropdowns, scroll bars, dialogs)
        // take the ink and gold scheme before any scene builds its UI.
        ProjectThemeInstaller.Install();

        // The window's close button saves first, like Quit in the Menu (_Notification below). A headless
        // run has no window and must still stop when it is told to.
        if (DisplayServer.GetName() != "headless")
        {
            GetTree().AutoAcceptQuit = false;
        }

        // Ensure card database is loaded before any gameplay scenes that rely on it.
        CardLoaderV2.LoadCardsFromJson("res://Data/Cards");

        // Headless verification: `godot --headless -- --verify-cards`
        // Exit code 1 on any card error, so a script can gate on it.
        foreach (var arg in OS.GetCmdlineUserArgs())
        {
#if DEBUG
            if (arg == "--play-combat")
            {
                Callable.From(() => CombatDebugLauncher.StartHeadless(this)).CallDeferred();
                return;
            }
            // `godot --headless -- --verify-moments`: close and reopen the game inside a real outing.
            if (arg == "--verify-moments")
            {
                Callable.From(() => SceneMomentDrill.Start(this)).CallDeferred();
                return;
            }
            // `godot --headless -- --verify-campus-projects`: walk the campus projects through the real scenes.
            if (arg == "--verify-campus-projects")
            {
                Callable.From(() => SceneMomentDrill.Start(this, campus: true)).CallDeferred();
                return;
            }
            if (arg == "--verify-finale")
            {
                Callable.From(() => FinaleWalk.Run(this)).CallDeferred();
                return;
            }
            if (arg == "--verify-enemy-field")
            {
                Callable.From(() => GetTree().Quit(EnemyFieldVerifier.Run() ? 0 : 1)).CallDeferred();
                return;
            }
#endif
            if (arg == "--verify-maps")
            {
                Callable.From(() => GetTree().Quit(CombatMapVerifier.Run(this) ? 0 : 1)).CallDeferred();
                return;
            }

            // `godot --headless -- --verify-saves`: every save round trip and the save files themselves.
            if (arg == "--verify-saves")
            {
                Callable.From(() => GetTree().Quit(SaveFileAssert.RunEverySaveAssert() ? 0 : 1)).CallDeferred();
                return;
            }

            // `godot --headless -- --verify-card-fit`: no rules text runs off the card, at any tier.
            if (arg == "--verify-card-fit")
            {
                Callable.From(() => CardFitVerifier.Run(this)).CallDeferred();
                return;
            }

            if (arg == "--verify-cards")
            {
                bool ok = CardVerifier.RunAndReport();
                GetTree().Quit(ok ? 0 : 1);
                return;
            }

            // `godot --headless -- --verify-cipher`
            // Glyph cipher goldens + invariants. Runs after the card database is
            // loaded so it can check the live Enchanter corpus, not just the
            // baked-in goldens.
            if (arg == "--verify-cipher")
            {
                bool ok = GlyphCipherSelfTest.RunAndReport();
                GetTree().Quit(ok ? 0 : 1);
                return;
            }
        }
    }

    // ── Keeping the save up with the player ──────────────────────────────

    /// <summary>Seconds without a click or a key before what changed is written.</summary>
    private const double AutosaveAfterSeconds = 0.5;

    private bool _autosaveDue;
    private double _sinceInput;

    public override void _Input(InputEvent e)
    {
        if (e is InputEventMouseButton or InputEventKey { Echo: false } or InputEventJoypadButton)
        {
            _autosaveDue = true;
            _sinceInput = 0;
        }
    }

    public override void _Process(double delta)
    {
        if (!_autosaveDue || (_sinceInput += delta) < AutosaveAfterSeconds || SceneTransition.IsTransitioning)
        {
            return;
        }
        _autosaveDue = !GameExit.KeepUp(GetTree().CurrentScene);
    }

    public override void _Notification(int what)
    {
        if (what == NotificationWMCloseRequest && !GetTree().AutoAcceptQuit)
        {
            GameExit.Quit(GetTree());
        }
    }

    public override void _UnhandledKeyInput(InputEvent e)
    {
        // F9 in a debug build: run the card verification pass on demand.
        if (OS.IsDebugBuild()
            && e is InputEventKey k && k.Pressed && !k.Echo && k.Keycode == Key.F9)
        {
            CardVerifier.RunAndReport();
        }

        // F10: the glyph cipher's equivalent pass.
        if (OS.IsDebugBuild()
            && e is InputEventKey k2 && k2.Pressed && !k2.Echo && k2.Keycode == Key.F10)
        {
            GlyphCipherSelfTest.RunAndReport();
        }

        // F11: the glyph gallery. Every Enchanter half drawn through the shipping
        // renderer, for comparison against docs/glyph_cipher_sheet.png.
        if (OS.IsDebugBuild()
            && e is InputEventKey k3 && k3.Pressed && !k3.Echo && k3.Keycode == Key.F11)
        {
            GlyphCipherGallery.Toggle(GetTree().Root);
        }
    }
}
