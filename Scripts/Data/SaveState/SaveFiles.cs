using Godot;
using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Nodes;

// ============================================================
// SaveFiles.cs
//
// Purpose:        The file work under SaveManager: which files a slot
//                 owns, how the pair of tier files is written so a
//                 crash can never leave a slot without a readable
//                 pair, and how the newest matching pair is found again.
//
//                 A save is TWO files that only make sense together.
//                 Both carry the same SaveSerial, which goes up by one
//                 with every write. Writing puts both new files down
//                 beside the old ones and checks them before either old
//                 file moves, so at every instant some matching pair is
//                 complete. Reading takes the main pair when its serials
//                 match, and otherwise the matching pair with the
//                 highest serial among the main, new and backup files.
//
//                 A file that is there but cannot be read is DAMAGED,
//                 and a file from another version is INCOMPATIBLE.
//                 Neither is ever reported as an empty slot: an empty
//                 slot is one a new guild may be founded over.
// Layer:          System
// Collaborators:  SaveManager.cs (the only caller in the game),
//                 SaveMigrations.cs (older versions brought forward),
//                 SaveFileAssert.cs (the crash and damage cases)
// See:            docs/save_and_session_v1.md
// ============================================================

/// <summary>What a slot holds, as far as its files can tell.</summary>
public enum SlotCondition
{
    /// <summary>No save files at all. The only condition a new guild may be founded over.</summary>
    Empty = 0,
    Ok = 1,
    /// <summary>There are save files, and no readable pair among them.</summary>
    Damaged = 2,
    /// <summary>Written by a version of the game this one cannot read.</summary>
    Incompatible = 3,
}

/// <summary>What <see cref="SaveFiles.Read"/> found in a slot.</summary>
public sealed class SaveReadResult
{
    public SlotCondition Condition = SlotCondition.Empty;
    public EternalLedger Ledger;
    /// <summary>Null when the slot has a ledger and never had a cycle file (between timelines).</summary>
    public CycleState Cycle;
    /// <summary>True when the main pair could not be used and a backup or half-swapped pair was.</summary>
    public bool Recovered;
    /// <summary>Plain text for the log: which files were used, or why none could be.</summary>
    public string Detail = "";
}

/// <summary>The paths one slot owns. A folder of its own lets the assertions run away from real saves.</summary>
public sealed class SaveSlotFiles
{
    public readonly string Ledger;
    public readonly string Cycle;
    public readonly string Info;
    /// <summary>Where the player stands inside a fight or a negotiation (SceneMoment).</summary>
    public readonly string Moment;
    /// <summary>A set piece as it stood when its last gate opened (SceneMoments.Gate).</summary>
    public readonly string Gate;
    private readonly string _legacy;

    public SaveSlotFiles(string folder, int slot)
    {
        Ledger = $"{folder}slot_{slot}_ledger.json";
        Cycle = $"{folder}slot_{slot}_cycle.json";
        Info = $"{folder}slot_{slot}_info.json";
        Moment = $"{folder}slot_{slot}_moment.json";
        Gate = $"{folder}slot_{slot}_gate.json";
        _legacy = $"{folder}slot_{slot}.json";
    }

    public IEnumerable<string> All()
    {
        foreach (string suffix in new[] { "", SaveFiles.NewSuffix, SaveFiles.BackupSuffix,
                                          SaveFiles.MoonSuffix, SaveFiles.DamagedSuffix })
        {
            yield return Ledger + suffix;
            yield return Cycle + suffix;
        }
        foreach (string suffix in new[] { "", SaveFiles.NewSuffix, SaveFiles.BackupSuffix })
        {
            yield return Moment + suffix;
            yield return Gate + suffix;
        }
        yield return Info;
        yield return _legacy;
    }
}

/// <summary>Reading and writing a slot's pair of files. Stateless.</summary>
public static class SaveFiles
{
    public const string NewSuffix = ".tmp";
    internal const string FieldSuffix = ".travel";

    internal static bool PublishField(SaveSlotFiles files)
    {
        return Move(files.Ledger + FieldSuffix, files.Ledger + NewSuffix)
            && Move(files.Cycle + FieldSuffix, files.Cycle + NewSuffix)
            && Swap(files.Ledger) && Swap(files.Cycle);
    }
    public const string BackupSuffix = ".bak";
    /// <summary>The last save of the moon before this one, offered by hand when nothing else reads.</summary>
    public const string MoonSuffix = ".moon";
    /// <summary>Where a damaged file goes when a backup is put back over it.</summary>
    public const string DamagedSuffix = ".damaged";

    private static readonly string[] PairSuffixes = { "", NewSuffix, BackupSuffix };

    // ═══════════════════════════════════════════════════════════════════
    // Write
    // ═══════════════════════════════════════════════════════════════════

    /// <summary>Write both files, or leave the slot as it was. Returns false and logs why on any failure.</summary>
    public static bool Write(SaveSlotFiles files, string ledgerJson, string cycleJson)
    {
        if (!WriteNew(files.Ledger, ledgerJson, json => JsonSerializer.Deserialize<EternalLedger>(json, SaveManager.JsonOptions) != null)
            || !WriteNew(files.Cycle, cycleJson, json => JsonSerializer.Deserialize<CycleState>(json, SaveManager.JsonOptions) != null))
        {
            return false;
        }
        // From here every step leaves a matching pair behind it: old and old, new and new
        // still under its temporary name, or both new.
        return Swap(files.Ledger) && Swap(files.Cycle);
    }

    /// <summary>Write the new file beside the old one, then read it back and parse it.</summary>
    private static bool WriteNew(string path, string contents, Func<string, bool> parses)
    {
        string newPath = path + NewSuffix;
        try
        {
            using (var file = FileAccess.Open(newPath, FileAccess.ModeFlags.Write))
            {
                if (file == null)
                {
                    GD.PrintErr($"SaveFiles: Could not open {newPath} for writing: {FileAccess.GetOpenError()}.");
                    return false;
                }
                file.StoreString(contents);
                if (file.GetError() != Error.Ok)
                {
                    GD.PrintErr($"SaveFiles: Writing {newPath} failed: {file.GetError()}.");
                    return false;
                }
            }
            if (!parses(ReadText(newPath)))
            {
                GD.PrintErr($"SaveFiles: {newPath} did not read back. The existing save is untouched.");
                return false;
            }
            return true;
        }
        catch (Exception e)
        {
            GD.PrintErr($"SaveFiles: {newPath} did not read back ({e.Message}). The existing save is untouched.");
            return false;
        }
    }

    /// <summary>The old file becomes the backup, the new file takes its place.</summary>
    private static bool Swap(string path)
    {
        if (FileAccess.FileExists(path) && !Move(path, path + BackupSuffix))
        {
            return false;
        }
        return Move(path + NewSuffix, path);
    }

    private static bool Move(string from, string to)
    {
        Delete(to);
        Error err = DirAccess.RenameAbsolute(ProjectSettings.GlobalizePath(from), ProjectSettings.GlobalizePath(to));
        if (err == Error.Ok)
        {
            return true;
        }
        GD.PrintErr($"SaveFiles: Could not rename {from} to {to}: {err}.");
        return false;
    }

    public static void Delete(string path)
    {
        if (FileAccess.FileExists(path))
        {
            DirAccess.RemoveAbsolute(ProjectSettings.GlobalizePath(path));
        }
    }

    // ═══════════════════════════════════════════════════════════════════
    // Read
    // ═══════════════════════════════════════════════════════════════════

    public static bool AnyFile(SaveSlotFiles files)
    {
        foreach (string suffix in PairSuffixes)
        {
            if (FileAccess.FileExists(files.Ledger + suffix) || FileAccess.FileExists(files.Cycle + suffix))
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>Find and read the slot's newest usable pair.</summary>
    public static SaveReadResult Read(SaveSlotFiles files)
    {
        if (!AnyFile(files))
        {
            return new SaveReadResult { Condition = SlotCondition.Empty, Detail = "no save files" };
        }

        var mainLedger = new Candidate(files.Ledger, "");
        var mainCycle = new Candidate(files.Cycle, "");

        // A main file from another version stops the read. Falling back past it to an older
        // backup would open the guild as it was and then save over the newer one.
        foreach (Candidate main in new[] { mainLedger, mainCycle })
        {
            if (main.Stamp.HasValue && !SaveMigrations.CanRead(main.Stamp.Value.Version))
            {
                return new SaveReadResult
                {
                    Condition = SlotCondition.Incompatible,
                    Detail = $"{main.Path} is version {main.Stamp.Value.Version}; this build reads "
                           + $"{SaveMigrations.OldestReadable} to {SaveManager.CURRENT_VERSION}",
                };
            }
        }

        // Nearly every load ends here, having read two files and not six.
        if (mainLedger.Usable && mainCycle.Usable && mainLedger.Stamp.Value.Serial == mainCycle.Stamp.Value.Serial
            && TryParse(mainLedger, mainCycle, out EternalLedger bestLedger, out CycleState bestCycle))
        {
            return new SaveReadResult { Condition = SlotCondition.Ok, Ledger = bestLedger, Cycle = bestCycle };
        }

        var ledgers = Candidates(files.Ledger, mainLedger);
        var cycles = Candidates(files.Cycle, mainCycle);
        bool noCycleFiles = !cycles.Exists(c => c.Exists);
        foreach (var (ledger, cycle) in Pairs(ledgers, cycles, noCycleFiles))
        {
            if (!TryParse(ledger, cycle, out EternalLedger readLedger, out CycleState readCycle))
            {
                continue;
            }
            bool main = ledger.Suffix == "" && (cycle == null || cycle.Suffix == "");
            return new SaveReadResult
            {
                Condition = SlotCondition.Ok,
                Ledger = readLedger,
                Cycle = readCycle,
                Recovered = !main,
                Detail = $"{ledger.Path} (save {ledger.Stamp?.Serial}) with "
                       + (cycle == null ? "no cycle file" : $"{cycle.Path} (save {cycle.Stamp?.Serial})"),
            };
        }
        return new SaveReadResult { Condition = SlotCondition.Damaged, Detail = "no readable pair of files" };
    }

    /// <summary>The pairs worth trying, best first: the main pair, then every pair written together
    /// from newest to oldest, then (so a guild is not lost to one bad file) any two that read.</summary>
    private static List<(Candidate Ledger, Candidate Cycle)> Pairs(List<Candidate> ledgers, List<Candidate> cycles,
                                                                  bool noCycleFiles)
    {
        var together = new List<(Candidate Ledger, Candidate Cycle)>();
        var apart = new List<(Candidate Ledger, Candidate Cycle)>();
        foreach (Candidate ledger in ledgers)
        {
            if (!ledger.Usable)
            {
                continue;
            }
            if (noCycleFiles)
            {
                together.Add((ledger, null));
                continue;
            }
            foreach (Candidate cycle in cycles)
            {
                if (!cycle.Usable)
                {
                    continue;
                }
                bool match = cycle.Stamp.Value.Serial == ledger.Stamp.Value.Serial;
                (match ? together : apart).Add((ledger, cycle));
            }
        }
        // Stable order: a main pair first when its files match, then by how new the pair is.
        together.Sort((a, b) =>
        {
            int main = IsMain(b).CompareTo(IsMain(a));
            return main != 0 ? main : b.Ledger.Stamp.Value.Serial.CompareTo(a.Ledger.Stamp.Value.Serial);
        });
        apart.Sort((a, b) =>
        {
            int cycle = b.Cycle.Stamp.Value.Serial.CompareTo(a.Cycle.Stamp.Value.Serial);
            return cycle != 0 ? cycle : b.Ledger.Stamp.Value.Serial.CompareTo(a.Ledger.Stamp.Value.Serial);
        });
        together.AddRange(apart);
        return together;
    }

    private static bool IsMain((Candidate Ledger, Candidate Cycle) pair) =>
        pair.Ledger.Suffix == "" && (pair.Cycle == null || pair.Cycle.Suffix == "");

    private static bool TryParse(Candidate ledger, Candidate cycle, out EternalLedger readLedger, out CycleState readCycle)
    {
        readLedger = null;
        readCycle = null;
        try
        {
            int version = ledger.Stamp.Value.Version;
            if (version == SaveManager.CURRENT_VERSION && (cycle == null || cycle.Stamp.Value.Version == version))
            {
                readLedger = JsonSerializer.Deserialize<EternalLedger>(ledger.Text, SaveManager.JsonOptions);
                readCycle = cycle == null ? null : JsonSerializer.Deserialize<CycleState>(cycle.Text, SaveManager.JsonOptions);
            }
            else
            {
                JsonObject ledgerJson = JsonNode.Parse(ledger.Text).AsObject();
                JsonObject cycleJson = cycle == null ? null : JsonNode.Parse(cycle.Text).AsObject();
                SaveMigrations.Upgrade(ledgerJson, cycleJson);
                readLedger = ledgerJson.Deserialize<EternalLedger>(SaveManager.JsonOptions);
                readCycle = cycleJson?.Deserialize<CycleState>(SaveManager.JsonOptions);
            }
            return readLedger != null && (cycle == null || readCycle != null);
        }
        catch (Exception e)
        {
            GD.PrintErr($"SaveFiles: {ledger.Path} with {cycle?.Path ?? "no cycle file"} did not read: {e.Message}");
            return false;
        }
    }

    // ═══════════════════════════════════════════════════════════════════
    // The moment inside a scene
    // ═══════════════════════════════════════════════════════════════════

    /// <summary>Write a moment beside the last one, then swap them. It is written after every action, so it
    /// is not parsed again here: its last line shows whether it is whole.</summary>
    public static bool WriteMoment(string path, string contents)
    {
        using (var file = FileAccess.Open(path + NewSuffix, FileAccess.ModeFlags.Write))
        {
            file?.StoreString(contents);
            if (file == null || file.GetError() != Error.Ok)
            {
                return false;
            }
        }
        return Swap(path);
    }

    /// <summary>The newest whole moment that belongs to this save, or null.</summary>
    public static SceneMoment ReadMoment(string path, long serial) => ReadMoment(path, m => m.SaveSerial == serial);

    /// <summary>The newest whole moment that <paramref name="fits"/>, or null.</summary>
    public static SceneMoment ReadMoment(string path, Predicate<SceneMoment> fits)
    {
        foreach (string suffix in new[] { NewSuffix, "", BackupSuffix })
        {
            SceneMoment moment = FileAccess.FileExists(path + suffix) ? SceneMoment.FromText(ReadText(path + suffix)) : null;
            if (moment != null && fits(moment))
            {
                return moment;
            }
        }
        return null;
    }

    // ═══════════════════════════════════════════════════════════════════
    // The moon backup
    // ═══════════════════════════════════════════════════════════════════

    /// <summary>Keep the slot's current pair as the moon backup. Called before the first write of a new
    /// moon, so the backup is the last save of the moon before.</summary>
    public static void KeepMoonBackup(SaveSlotFiles files)
    {
        if (!FileAccess.FileExists(files.Ledger) || !FileAccess.FileExists(files.Cycle))
        {
            return;
        }
        foreach (string path in new[] { files.Ledger, files.Cycle })
        {
            Error err = Copy(path, path + MoonSuffix);
            if (err != Error.Ok)
            {
                GD.PrintErr($"SaveFiles: Could not copy {path} to its moon backup: {err}.");
            }
        }
    }

    /// <summary>True when the moon backup is a pair written together that this build reads.</summary>
    public static bool HasMoonBackup(SaveSlotFiles files) => ReadMoonBackup(files) != null;

    private static CycleState ReadMoonBackup(SaveSlotFiles files)
    {
        var ledger = new Candidate(files.Ledger, MoonSuffix);
        var cycle = new Candidate(files.Cycle, MoonSuffix);
        return ledger.Usable && cycle.Usable && ledger.Stamp.Value.Serial == cycle.Stamp.Value.Serial
               && TryParse(ledger, cycle, out _, out CycleState readCycle)
            ? readCycle : null;
    }

    /// <summary>Put the moon backup back as the slot's save. The files it replaces are kept under
    /// <see cref="DamagedSuffix"/>.</summary>
    public static bool RestoreMoonBackup(SaveSlotFiles files)
    {
        if (!HasMoonBackup(files))
        {
            return false;
        }
        foreach (string path in new[] { files.Ledger, files.Cycle })
        {
            if (FileAccess.FileExists(path) && !Move(path, path + DamagedSuffix))
            {
                return false;
            }
            Delete(path + NewSuffix);
            Delete(path + BackupSuffix);
            if (Copy(path + MoonSuffix, path) != Error.Ok)
            {
                GD.PrintErr($"SaveFiles: Could not put {path + MoonSuffix} back.");
                return false;
            }
        }
        Delete(files.Info);
        return true;
    }

    private static Error Copy(string from, string to) =>
        DirAccess.CopyAbsolute(ProjectSettings.GlobalizePath(from), ProjectSettings.GlobalizePath(to));

    // ═══════════════════════════════════════════════════════════════════
    // One file
    // ═══════════════════════════════════════════════════════════════════

    public static string ReadText(string path)
    {
        using var file = FileAccess.Open(path, FileAccess.ModeFlags.Read);
        return file?.GetAsText();
    }

    public static long Size(string path)
    {
        using var file = FileAccess.FileExists(path) ? FileAccess.Open(path, FileAccess.ModeFlags.Read) : null;
        return file == null ? -1 : (long)file.GetLength();
    }

    private static List<Candidate> Candidates(string path, Candidate main) =>
        new() { main, new Candidate(path, NewSuffix), new Candidate(path, BackupSuffix) };

    /// <summary>One file that might be half of the save: its text, and the version and serial at its top.</summary>
    private sealed class Candidate
    {
        public readonly string Path;
        public readonly string Suffix;
        public readonly bool Exists;
        public readonly string Text;
        /// <summary>Null when the file is missing or is not a save at all.</summary>
        public readonly (int Version, long Serial)? Stamp;

        public bool Usable => Stamp.HasValue && SaveMigrations.CanRead(Stamp.Value.Version);

        public Candidate(string path, string suffix)
        {
            Path = path + suffix;
            Suffix = suffix;
            Exists = FileAccess.FileExists(Path);
            Text = Exists ? ReadText(Path) : null;
            Stamp = string.IsNullOrEmpty(Text) ? null : ReadStamp(Text);
        }

        /// <summary>The version and serial, read without building the save. A save from before serials
        /// reads as serial 0, so two such files still match.</summary>
        private static (int Version, long Serial)? ReadStamp(string text)
        {
            try
            {
                var reader = new Utf8JsonReader(System.Text.Encoding.UTF8.GetBytes(text));
                int version = -1;
                long serial = -1;
                if (!reader.Read() || reader.TokenType != JsonTokenType.StartObject)
                {
                    return null;
                }
                while (reader.Read() && reader.TokenType == JsonTokenType.PropertyName && (version < 0 || serial < 0))
                {
                    if (reader.ValueTextEquals("saveVersion"))
                    {
                        reader.Read();
                        version = reader.GetInt32();
                    }
                    else if (reader.ValueTextEquals("saveSerial"))
                    {
                        reader.Read();
                        serial = reader.GetInt64();
                    }
                    else
                    {
                        reader.Skip();
                    }
                }
                return version < 0 ? null : (version, Math.Max(0, serial));
            }
            catch (Exception)
            {
                return null;   // cut short or not JSON: the caller treats it as damaged
            }
        }
    }
}
