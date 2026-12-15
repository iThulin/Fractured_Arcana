using System.Collections.Generic;

// ============================================================
// CombatObjectiveDef.cs
//
// Purpose:        Optional per-encounter objective + reinforcement
//                 wave data (O-track). An EncounterDefinition with
//                 no Objective and no Waves behaves exactly as it
//                 did before this file existed, bit for bit.
// Layer:          Data
// Collaborators:  EncounterDefinition.cs (host),
//                 EncounterPoolLoader.cs (JSON source),
//                 CombatManager.Objectives.cs (runtime),
//                 CombatUI.cs (banner line)
// See:            docs/combat_objectives_spec_v1.md 1-3
// ============================================================

/// <summary>
/// What a combat is FOR, when it is not simply "kill everything".
/// Capture and ritual deadlines are evaluated at round end before incoming
/// waves. Other timed objectives are evaluated on entry to the new round.
/// </summary>
public class CombatObjectiveDef
{
    public const string KindAnnihilate = "annihilate";
    public const string KindSurvive = "survive";
    public const string KindProtect = "protect";
    public const string KindHoldZone = "hold_zone";
    /// <summary>C1: kill the leader and the fight is won. The leader is the composition's
    /// one elite, or the toughest enemy promoted (CombatManager.Outcome.cs).</summary>
    public const string KindSlay = "slay";
    /// <summary>C2: get the leader and half the party onto the marked ground
    /// (CombatManager.Reach.cs). Uses ZoneAnchor and ZoneRadius.</summary>
    public const string KindReach = "reach";
    /// <summary>C11: break the enemy's Supply Stores (CombatManager.Missions.cs).</summary>
    public const string KindDestroy = "destroy";
    /// <summary>C11: pick up the enemy's Caches and carry them out by the exit
    /// (CombatManager.Missions.cs).</summary>
    public const string KindSeize = "seize";
    public const string KindCapture = "capture";
    public const string KindRitual = "ritual";

    /// <summary>One of the implemented objective kinds. Capture and ritual use Rounds as a deadline.</summary>
    public string Kind = KindAnnihilate;

    /// <summary>survive / hold_zone: victory at the END of this round (1-based).
    /// protect: optional, where 0 means "kill them all before they kill the ward".</summary>
    public int Rounds = 0;

    /// <summary>protect: UnitRegistry id spawned player-side as the ward. (O3)</summary>
    public string WardUnitId = "";

    /// <summary>hold_zone: enemy-occupied round-ends tolerated before defeat. (O4)</summary>
    public int BreachLimit = 2;

    /// <summary>hold_zone: when true, a round-end is a breach only if the enemies standing in
    /// the zone outnumber the player's units standing in it (structures do not count). When
    /// false, any one enemy in the zone is a breach. The finale's walls set it
    /// (docs/convergence_finale_v3_siege.md, ruled 2026-12-14).</summary>
    public bool Outnumber = false;

    /// <summary>hold_zone siting: "player_spawn" (default) | "ward" | "center" |
    /// "gate" (city sieges: the compiled recipe's SiegeSpec.GateGap tiles +
    /// ZoneRadius, falling back to player_spawn on a non-siege map). (O4)</summary>
    public string ZoneAnchor = "player_spawn";

    public int ZoneRadius = 2;

    /// <summary>Banner label. Empty means the runtime generates one.</summary>
    public string Description = "";

    public static bool IsKnownKind(string kind) =>
        kind == KindAnnihilate || kind == KindSurvive ||
        kind == KindProtect || kind == KindHoldZone || kind == KindSlay || kind == KindReach
        || kind == KindDestroy || kind == KindSeize || kind == KindCapture || kind == KindRitual;

    /// <summary>True for kinds whose runtime this build actually implements.
    /// Authoring a not-yet-built kind is a loud load-time error, not a fight
    /// that silently behaves as annihilate. hold_zone (O4) implemented
    /// 2026-08-11 with the city siege work; protect (O3) still pending.</summary>
    public static bool IsImplementedKind(string kind) =>
        kind == KindAnnihilate || kind == KindSurvive || kind == KindHoldZone
        || kind == KindProtect    // O3 (2026-08-13)
        || kind == KindSlay       // C1 (2026-11-23)
        || kind == KindReach      // C2 (2026-11-23)
        || kind == KindDestroy    // C11 (2026-11-28)
        || kind == KindSeize      // C11 (2026-11-28)
        || kind == KindCapture || kind == KindRitual;
}

/// <summary>
/// One reinforcement group. Spawns at the START of the named round (1-based),
/// i.e. at the boundary entering it. Round 1 is invalid, because that is the initial
/// roster's job, and the loader rejects it.
/// </summary>
public class ReinforcementWave
{
    public int Round = 3;
    public List<EnemySlot> Enemies = new();

    /// <summary>Log/banner line. Empty means a generic arrival line.</summary>
    public string Announce = "";
}
