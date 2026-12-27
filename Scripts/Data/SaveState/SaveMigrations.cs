using System;
using System.Collections.Generic;
using System.Text.Json.Nodes;

// ============================================================
// SaveMigrations.cs
//
// Purpose:        Brings a save from an older schema version forward to
//                 SaveManager.CURRENT_VERSION, one version at a time, on
//                 the JSON and before anything is deserialized.
//
//                 A new field with a safe default needs nothing here and
//                 no version change: that is how every field since 102
//                 has been added. Raise CURRENT_VERSION only when old
//                 data has to be rewritten (a renamed or moved field, a
//                 changed meaning), and add the step from the old number
//                 in the same change.
// Layer:          System
// Collaborators:  SaveFiles.cs (calls Upgrade while reading a slot),
//                 SaveManager.cs (CURRENT_VERSION),
//                 SaveFileAssert.cs (runs a made-up chain of steps)
// See:            docs/save_and_session_v1.md
// ============================================================

/// <summary>Rewrites one version's JSON as the next version's. The cycle is null between timelines.</summary>
public delegate void SaveMigrationStep(JsonObject ledger, JsonObject cycle);

public static class SaveMigrations
{
    /// <summary>Versions before this one were given up on purpose (ruling 2026-08-06) and stay unreadable.</summary>
    public const int OldestReadable = 102;

    /// <summary>Keyed by the version a step reads; it writes the version after. Empty while 102 is current.</summary>
    private static readonly IReadOnlyDictionary<int, SaveMigrationStep> Steps = new Dictionary<int, SaveMigrationStep>();

    public static bool CanRead(int version) => version >= OldestReadable && version <= SaveManager.CURRENT_VERSION;

    /// <summary>Bring both halves to the current version in place.</summary>
    public static void Upgrade(JsonObject ledger, JsonObject cycle) =>
        Upgrade(ledger, cycle, SaveManager.CURRENT_VERSION, Steps);

    /// <summary>The same with a given target and steps, so the assertions can run a chain.</summary>
    public static void Upgrade(JsonObject ledger, JsonObject cycle, int target,
                               IReadOnlyDictionary<int, SaveMigrationStep> steps)
    {
        int version = (int)ledger["saveVersion"];
        if (cycle != null && (int)cycle["saveVersion"] != version)
        {
            throw new InvalidOperationException(
                $"the ledger is version {version} and the cycle is version {(int)cycle["saveVersion"]}");
        }
        for (; version < target; version++)
        {
            if (!steps.TryGetValue(version, out SaveMigrationStep step))
            {
                throw new InvalidOperationException($"no step brings version {version} forward");
            }
            step(ledger, cycle);
        }
        ledger["saveVersion"] = target;
        if (cycle != null)
        {
            cycle["saveVersion"] = target;
        }
    }
}
