using Godot;

// ============================================================
// OverworldPartyToken.cs
//
// Purpose:        The party's position on the expedition window. Runs the
//                 timed step between hex centres and fires the Moved and
//                 Arrived signals. It draws nothing: ExpeditionWindow3D
//                 draws the pawn.
// Layer:          UI
// Collaborators:  OverworldHexGrid.cs (host grid),
//                 FogOfWarManager.cs (visibility updates on move),
//                 OverworldRunManager.cs (consumes signals,
//                 spends steps)
// See:            (none)
// ============================================================

/// <summary>The party's position. Owns its current coord, times moves between hex centres, and emits signals on move start and arrival.</summary>
public partial class OverworldPartyToken : Node2D
{
    public Vector2I CurrentCoord { get; private set; }

    /// <summary>True while the pawn is animating between tiles. Stride Orders
    /// (§3.4) waits on this so a step is issued only after the previous one lands.</summary>
    public bool IsMoving => _isMoving;

    private float _moveSpeed = 300f; // pixels per second

    /// <summary>Scales the walk animation. 1 is the normal pace. The Resolve from
    /// Camp A/B switch (2026-11-03) raises it while a field party marches, so the
    /// march walks briskly. Only the animation changes: the move, its cost and its
    /// signals are the same, and they fire in the same order.</summary>
    public float SpeedScale { get; set; } = 1f;

    private bool _isMoving = false;
    private Vector2 _moveTarget;
    private float _edgeLength;
    public System.Action<float> TravelProgress;
    private static readonly bool _traceTravel = OS.GetEnvironment("ASHFELD_TRAVEL_TRACE") == "1";

    public static void TraceTravel(string message)
    {
        if (_traceTravel)
            GD.Print($"TRAVEL {Engine.GetProcessFrames()} {message}");
    }

    // References (set by RunManager during setup)
    private OverworldHexGrid _grid;
    private FogOfWarManager _fog;

    // ── Step 4 (convergence spec): injected queries ──────────────────────
    // Movement legality reads DATA through this, not render nodes.
    // ExpeditionManager wires it to WorldData/window seams; when null
    // (isolation) the old node reads apply, same fallback discipline as
    // FogOfWarManager.EffectiveFog.

    /// <summary>True when the party cannot enter a coord (unloaded or water).</summary>
    public System.Func<Vector2I, bool> IsBlocked;

    [Signal] public delegate void PartyMovedEventHandler(Vector2I newCoord, Vector2I oldCoord);
    [Signal] public delegate void PartyArrivedEventHandler(Vector2I coord);

    /// <summary>
    /// Call once during run setup to place the token on the entry hex.
    /// </summary>
    public void Initialize(OverworldHexGrid grid, FogOfWarManager fog, Vector2I startCoord)
    {
        _grid = grid;
        _fog = fog;
        CurrentCoord = startCoord;
        Position = _grid.AxialToWorld(startCoord);

        // Initial fog reveal. The distant lures (RevealLandmarks) are the caller's, on setting out only:
        // drawn here, every fight's return opened two or three more of them.
        _fog.UpdateVision(CurrentCoord);
    }

    public override void _Process(double delta)
    {
        if (_isMoving)
        {
            // Smooth movement toward target hex
            var direction = (_moveTarget - Position).Normalized();
            float distance = Position.DistanceTo(_moveTarget);
            float step = _moveSpeed * SpeedScale * (float)delta;
            // Streaming can take a whole brisk step. Keep intermediate poses visible
            // on slow frames without adding a second clock or another charge.
            if (TravelProgress != null)
                step = Mathf.Min(step, _edgeLength * 0.25f);

            if (step >= distance)
            {
                // Arrived
                Position = _moveTarget;
                _isMoving = false;
                TravelProgress?.Invoke(1f);
                TraceTravel($"arrival {CurrentCoord}");
                EmitSignal(SignalName.PartyArrived, CurrentCoord);
            }
            else
            {
                Position += direction * step;
                TravelProgress?.Invoke(1f - Position.DistanceTo(_moveTarget) / _edgeLength);
            }
        }
    }

    /// <summary>
    /// Attempt to move the party to the target hex.
    /// Returns true if movement was valid and initiated.
    /// </summary>
    public bool TryMoveTo(Vector2I targetCoord)
    {
        TraceTravel($"request {targetCoord}");
        if (_isMoving)
            return false;

        // Must be an adjacent hex
        var neighbors = _grid.GetNeighbors(CurrentCoord);
        if (!neighbors.Contains(targetCoord))
            return false;

        // Can't walk into water (impassable). Step 4: the rule reads data when
        // wired; the node check remains as the isolation fallback.
        if (IsBlocked != null)
        {
            if (IsBlocked(targetCoord))
                return false;
        }
        else if (_grid.Hexes.TryGetValue(targetCoord, out var targetHex))
        {
            if (targetHex.IsWater)
                return false;
        }

        // Move
        var oldCoord = CurrentCoord;
        CurrentCoord = targetCoord;
        _moveTarget = _grid.AxialToWorld(targetCoord);
        _edgeLength = Position.DistanceTo(_moveTarget);
        _isMoving = true;
        TraceTravel($"accepted {CurrentCoord}");

        // Update fog immediately (feels better than waiting for arrival)
        _fog.UpdateVision(CurrentCoord);

        TraceTravel($"vision {CurrentCoord}");
        EmitSignal(SignalName.PartyMoved, CurrentCoord, oldCoord);
        return true;
    }
}
