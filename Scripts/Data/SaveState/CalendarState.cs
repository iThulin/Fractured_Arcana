using System.Collections.Generic;

// ============================================================
// CalendarState.cs
//
// Purpose:        The astrological calendar for one cycle:
//                 the strategic turn clock. Tracks the current
//                 phase (turn), lunation, eclipse omens, and the
//                 Grand Conjunction countdown. Phase 0 ships the
//                 data model + advancement logic; Phase 1 wires
//                 it to the strategic map and corruption ticks.
// Layer:          Data
// Collaborators:  CycleState.cs (owner),
//                 CalendarManager (Phase 1, drives advancement),
//                 CampaignState.cs (corruption re-key, Phase 1),
//                 AssaultDirector (Phase 4, eclipse scheduling)
// See:            open_world_refactor_v1.docx §2 (The Calendar)
// ============================================================

/// <summary>
/// The cycle's clock. Time advances in phases; eight phases make a
/// lunation; the cycle ends when the Grand Conjunction completes at
/// the end of the final lunation (or when the player forces it).
/// </summary>
public class CalendarState
{
    // ── Constants ────────────────────────────────────────────────────────
    public const int PhasesPerLunation = 8;

    /// <summary>
    /// Canonical phase order. Index = phase index. Names are working
    /// titles pending the terminology pass; the phase→school mapping
    /// is locked design.
    /// </summary>
    public static readonly string[] PhaseNames =
    {
        "The Veiled",        // New Moon
        "The Quickening",    // Waxing Crescent
        "The Forgelight",    // First Quarter
        "The Gathering",     // Waxing Gibbous
        "The Naming",        // Full Moon
        "The Reflection",    // Waning Gibbous
        "The Turning",       // Last Quarter
        "The Last Thread",   // Waning Crescent
    };

    /// <summary>School affinity per phase index. Must parallel PhaseNames.</summary>
    public static readonly string[] PhaseSchools =
    {
        "Necromancer",
        "Druid",
        "Tinker",
        "Elementalist",
        "Adept",
        "Arcanist",
        "Chronomancer",
        "Enchanter",
    };

    // ── Serialized state ─────────────────────────────────────────────────
    /// <summary>Current phase index, 0–7. 0 = the new moon (The Veiled).</summary>
    public int CurrentPhase = 0;

    /// <summary>Current lunation, 1-based.</summary>
    public int CurrentLunation = 1;

    /// <summary>Days in a lunation. Ruled 2026-09-23 (Magos): the lunation is
    /// a month, not the unit of decision. Orders cost DAYS; the world still
    /// changes at the new moon. 28 because it divides cleanly by the party's
    /// four days a tile, and because a game-day is a game unit, not an
    /// ephemeris.</summary>
    public const int DaysPerLunation = 28;

    /// <summary>Day within the current lunation, 0-based (displayed +1). 0 is
    /// the new moon. Additive field: saves from before the day clock read 0,
    /// which is where whole-lunation deploys always left the calendar.</summary>
    public int DayOfLunation = 0;

    /// <summary>
    /// Lunations in this cycle before the Grand Conjunction. Default 12.
    /// The single most important pacing knob in the game.
    /// </summary>
    public int LunationsPerCycle = 12;

    /// <summary>True if the player forced the Conjunction early.</summary>
    public bool ConjunctionForced = false;

    // ── Computed (not serialized) ────────────────────────────────────────

    // Under whole-lunation deploys (StrategicView.Deploy → AdvanceLunation) the
    // calendar always rests on phase 0, so the eight named beats are carried by
    // the LUNATION instead of the intra-lunation phase: each successive lunation
    // IS the next named moon, in order, wrapping every PhasesPerLunation. This
    // resurrects the moon-name + school-affinity rotation the old 3-phase step
    // had scrambled. MoonIndex is the live "which moon is it" the world reads.

    /// <summary>Which of the eight named moons this lunation is (0–7),
    /// advancing one step per lunation and wrapping every PhasesPerLunation.
    /// Lunation 1 → 0 (The Veiled / New Moon).</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public int MoonIndex => (CurrentLunation - 1) % PhasesPerLunation;

    /// <summary>The current lunation's moon name (rotates in lunar order).</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public string CurrentMoonName => PhaseNames[MoonIndex];

    /// <summary>The school ascendant this lunation (drives affinity mechanics).</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public string CurrentMoonSchool => PhaseSchools[MoonIndex];

    /// <summary>Days since the cycle began. The one number every schedule is
    /// written against: a force is busy UNTIL an absolute day, work finishes
    /// ON an absolute day, so nothing has to be re-based when the moon turns.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public int AbsoluteDay => (CurrentLunation - 1) * DaysPerLunation + DayOfLunation;

    /// <summary>Days until the next new moon (1..DaysPerLunation).</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public int DaysToNewMoon => DaysPerLunation - DayOfLunation;

    /// <summary>True when the calendar has run out: the Conjunction is here.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public bool ConjunctionReached =>
        ConjunctionForced || CurrentLunation > LunationsPerCycle;

    /// <summary>Lunations remaining before the Conjunction (0 when reached).</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public int LunationsRemaining =>
        System.Math.Max(0, LunationsPerCycle - CurrentLunation + 1);

    // ── Advancement ──────────────────────────────────────────────────────

    /// <summary>
    /// Advance the calendar by one whole lunation, the cost of deploying one
    /// expedition. Snaps to the new moon (phase 0) of the next lunation.
    /// Returns true (a lunation boundary is always crossed), so callers can run
    /// the per-lunation world tick on the return value. Does nothing if the Conjunction is reached.
    /// </summary>
    public bool AdvanceLunation()
    {
        if (ConjunctionReached)
            return false;

        // Phases consumed to land on the next new moon: finish out the current
        // lunation (PhasesPerLunation - CurrentPhase). From a fresh new moon that
        // is a full 8; mid-lunation it's whatever remains.
        int phasesToNextNewMoon = PhasesPerLunation - CurrentPhase;

        CurrentPhase = 0;
        DayOfLunation = 0;   // a lunation jump lands on the new moon
        CurrentLunation++;

        return true;
    }

    /// <summary>Advance one day. Returns true when this day is a NEW MOON,
    /// which is the caller's signal to run the per-lunation world tick, the
    /// same contract as AdvanceLunation. Does nothing at the Conjunction.</summary>
    public bool AdvanceDay()
    {
        if (ConjunctionReached)
        {
            return false;
        }
        DayOfLunation++;
        if (DayOfLunation < DaysPerLunation)
        {
            // Keep the eight named phases roughly in step with the day, so a
            // future phase-keyed mechanic reads something sensible.
            CurrentPhase = DayOfLunation * PhasesPerLunation / DaysPerLunation;
            return false;
        }
        DayOfLunation = 0;
        CurrentPhase = 0;
        CurrentLunation++;
        return true;
    }

}
