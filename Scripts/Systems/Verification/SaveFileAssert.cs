using Godot;
using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

// ============================================================
// SaveFileAssert.cs
//
// Purpose:        Assertions for the save files themselves and for what
//                 docs/save_and_session_v1.md added to the save: damage
//                 told apart from an empty slot, a crash at each step of
//                 a write, the moon backup, migration, an open outing
//                 (SortieDetail, SortieReturn), corruption's progress
//                 across a save, and nothing carried from one guild to
//                 the next. Files go to a folder of their own, never
//                 the player's saves.
//
//                 RunEverySaveAssert also runs every other save
//                 assertion, for the headless --verify-saves.
// Layer:          Verification
// Collaborators:  SaveFiles.cs, SaveMigrations.cs, SessionReset.cs,
//                 SortieResume.cs, GameBootstrap.cs (--verify-saves),
//                 DebugToolsPanel.cs ("Assert Round-Trips")
// ============================================================

public static class SaveFileAssert
{
    private const string Folder = "user://save_assert/";

    /// <summary>Every save assertion in the game. True only if all passed.</summary>
    public static bool RunEverySaveAssert()
    {
        var all = new (string Name, Func<bool> Run)[]
        {
            ("save files", AssertAll),
            ("scene moments", SceneMomentAssert.AssertAll),
            ("fight launch", FightLaunchAssert.AssertAll),
            ("council", CouncilSaveAssert.AssertAll),
            ("progression", ProgressionSaveAssert.AssertAll),
            ("armory", ArmorySaveAssert.AssertAll),
            ("charters", CharterSaveAssert.AssertAll),
            ("campus projects", CampusProjectAssert.AssertAll),
            ("campus services", CampusServicesAssert.AssertAll),
            ("school seats", SchoolSeatAssert.AssertAll),
            ("campus life", CampusLifeAssert.AssertAll),
            ("campus ready", CampusReadyAssert.AssertAll),
            ("leads", LeadsSaveAssert.AssertAll),
            ("interval", IntervalSaveAssert.AssertAll),
            ("provinces", ProvinceSaveAssert.AssertAll),
            ("field parties", FieldExpeditionSaveAssert.AssertAll),
        };
        var failed = new List<string>();
        foreach (var (name, run) in all)
        {
            try
            {
                if (!run())
                {
                    failed.Add(name);
                }
            }
            catch (Exception e)
            {
                GD.PrintErr($"[SaveFileAssert] {name} threw: {e}");
                failed.Add(name);
            }
        }
        GD.Print(failed.Count == 0
            ? $"[SaveFileAssert] All {all.Length} save assertion groups passed."
            : $"[SaveFileAssert] FAILED: {string.Join(", ", failed)}.");
        return failed.Count == 0;
    }

    public static bool AssertAll()
    {
        var sb = new StringBuilder();
        sb.AppendLine("=== SAVE FILE ASSERTIONS ===");
        DirAccess.MakeDirRecursiveAbsolute(ProjectSettings.GlobalizePath(Folder));
        bool ok = true;
        try
        {
            ok &= AssertPairs(sb);
            ok &= AssertMoonBackup(sb);
            ok &= AssertMigration(sb);
            ok &= AssertOpenOuting(sb);
            ok &= AssertCarriedText(sb);
            ok &= AssertCorruption(sb);
            ok &= AssertSessionReset(sb);
        }
        finally
        {
            Wipe();
            DirAccess.RemoveAbsolute(ProjectSettings.GlobalizePath(Folder));
        }
        sb.AppendLine(ok ? "RESULT: ALL PASSED." : "RESULT: FAILURES ABOVE.");
        GD.Print(sb.ToString());
        if (!ok)
        {
            GD.PushError("[SaveFileAssert] Assertion FAILED. See Output panel.");
        }
        return ok;
    }

    private static bool Check(StringBuilder sb, string what, bool pass)
    {
        sb.AppendLine($"  [{(pass ? "PASS" : "FAIL")}] {what}");
        return pass;
    }

    private static readonly SaveSlotFiles Slot = new(Folder, 0);

    private static void Wipe()
    {
        foreach (string path in Slot.All())
        {
            SaveFiles.Delete(path);
        }
    }

    private static void Put(string path, string text)
    {
        using var file = FileAccess.Open(path, FileAccess.ModeFlags.Write);
        file.StoreString(text);
    }

    private static string LedgerJson(long serial, int version = SaveManager.CURRENT_VERSION) =>
        JsonSerializer.Serialize(new EternalLedger { GuildName = $"g{serial}", SaveSerial = serial, SaveVersion = version },
                                 SaveManager.JsonOptions);

    private static string CycleJson(long serial, int version = SaveManager.CURRENT_VERSION) =>
        JsonSerializer.Serialize(new CycleState { Gold = (int)serial, SaveSerial = serial, SaveVersion = version },
                                 SaveManager.JsonOptions);

    private static bool Reads(long serial)
    {
        SaveReadResult read = SaveFiles.Read(Slot);
        return read.Condition == SlotCondition.Ok && read.Ledger.SaveSerial == serial && read.Cycle?.Gold == (int)serial;
    }

    private static bool AssertPairs(StringBuilder sb)
    {
        Wipe();
        bool ok = Check(sb, "no files reads as empty", SaveFiles.Read(Slot).Condition == SlotCondition.Empty);

        ok &= Check(sb, "a written pair reads back",
            SaveFiles.Write(Slot, LedgerJson(1), CycleJson(1)) && Reads(1) && !SaveFiles.Read(Slot).Recovered);
        ok &= Check(sb, "a second write replaces it", SaveFiles.Write(Slot, LedgerJson(2), CycleJson(2)) && Reads(2));

        // The write, stopped at each step.
        Put(Slot.Ledger + SaveFiles.NewSuffix, LedgerJson(3));
        ok &= Check(sb, "stopped with one new file written: the old pair", Reads(2));
        Put(Slot.Cycle + SaveFiles.NewSuffix, CycleJson(3)[..40]);
        ok &= Check(sb, "stopped inside the second new file: the old pair", Reads(2));
        Put(Slot.Cycle + SaveFiles.NewSuffix, CycleJson(3));
        ok &= Check(sb, "stopped before the swap: the old pair", Reads(2));
        SaveFiles.Delete(Slot.Ledger);
        ok &= Check(sb, "stopped with the old ledger moved away: a whole pair", Reads(3));
        SaveFiles.Delete(Slot.Ledger + SaveFiles.NewSuffix);
        Put(Slot.Ledger, LedgerJson(3));
        ok &= Check(sb, "stopped between the two swaps: the new pair, not a mix", Reads(3) && SaveFiles.Read(Slot).Recovered);

        // Damage.
        Wipe();
        SaveFiles.Write(Slot, LedgerJson(4), CycleJson(4));
        SaveFiles.Write(Slot, LedgerJson(5), CycleJson(5));
        string whole = SaveFiles.ReadText(Slot.Cycle);
        Put(Slot.Cycle, whole[..(whole.Length / 2)]);
        ok &= Check(sb, "a cycle file cut in half: the pair before it", Reads(4));
        Put(Slot.Cycle + SaveFiles.BackupSuffix, "");
        ok &= Check(sb, "no readable cycle anywhere is damage, not a new timeline",
            SaveFiles.Read(Slot).Condition == SlotCondition.Damaged);
        Wipe();
        Put(Slot.Ledger, "not a save");
        ok &= Check(sb, "a ledger that is not a save is damage, not an empty slot",
            SaveFiles.Read(Slot).Condition == SlotCondition.Damaged);
        Wipe();
        Put(Slot.Ledger, LedgerJson(6));
        SaveReadResult between = SaveFiles.Read(Slot);
        ok &= Check(sb, "a ledger that never had a cycle file is between timelines",
            between.Condition == SlotCondition.Ok && between.Cycle == null);

        // Another version, with an older backup beside it that must not be opened over it.
        Wipe();
        SaveFiles.Write(Slot, LedgerJson(7), CycleJson(7));
        SaveFiles.Write(Slot, LedgerJson(8, SaveManager.CURRENT_VERSION + 1), CycleJson(8, SaveManager.CURRENT_VERSION + 1));
        ok &= Check(sb, "a newer version's save is incompatible", SaveFiles.Read(Slot).Condition == SlotCondition.Incompatible);
        Wipe();
        SaveFiles.Write(Slot, LedgerJson(9, SaveMigrations.OldestReadable - 1), CycleJson(9, SaveMigrations.OldestReadable - 1));
        ok &= Check(sb, "a save from before 102 is incompatible", SaveFiles.Read(Slot).Condition == SlotCondition.Incompatible);
        Wipe();
        return ok;
    }

    private static bool AssertMoonBackup(StringBuilder sb)
    {
        Wipe();
        SaveFiles.Write(Slot, LedgerJson(1), CycleJson(1));
        SaveFiles.KeepMoonBackup(Slot);
        SaveFiles.Write(Slot, LedgerJson(2), CycleJson(2));
        foreach (string path in new[] { Slot.Ledger, Slot.Cycle })
        {
            Put(path, "{");
            Put(path + SaveFiles.BackupSuffix, "{");
        }
        bool ok = Check(sb, "both pairs broken is damage with a moon backup to offer",
            SaveFiles.Read(Slot).Condition == SlotCondition.Damaged && SaveFiles.HasMoonBackup(Slot));
        ok &= Check(sb, "the moon backup goes back and the damaged files are kept",
            SaveFiles.RestoreMoonBackup(Slot) && Reads(1) && FileAccess.FileExists(Slot.Cycle + SaveFiles.DamagedSuffix));
        Wipe();
        ok &= Check(sb, "wiping a slot leaves nothing behind", DirAccess.GetFilesAt(Folder).Length == 0);
        return ok;
    }

    private static bool AssertMigration(StringBuilder sb)
    {
        var ledger = new JsonObject { ["saveVersion"] = 1, ["old"] = 5 };
        var cycle = new JsonObject { ["saveVersion"] = 1 };
        var steps = new Dictionary<int, SaveMigrationStep>
        {
            [1] = (l, c) => { l["renamed"] = (int)l["old"]; l.Remove("old"); },
            [2] = (l, c) => c["added"] = (int)l["renamed"] * 2,
        };
        SaveMigrations.Upgrade(ledger, cycle, 3, steps);
        bool ok = Check(sb, "two steps run in order and both files end at the new version",
            (int)ledger["renamed"] == 5 && !ledger.ContainsKey("old") && (int)cycle["added"] == 10
            && (int)ledger["saveVersion"] == 3 && (int)cycle["saveVersion"] == 3);
        bool threw = false;
        try
        {
            SaveMigrations.Upgrade(ledger, cycle, 5, steps);
        }
        catch (InvalidOperationException)
        {
            threw = true;
        }
        ok &= Check(sb, "a missing step refuses rather than guessing", threw);
        bool every = true;
        for (int v = SaveMigrations.OldestReadable; v <= SaveManager.CURRENT_VERSION; v++)
        {
            try
            {
                SaveMigrations.Upgrade(new JsonObject { ["saveVersion"] = v }, new JsonObject { ["saveVersion"] = v });
            }
            catch (InvalidOperationException)
            {
                every = false;
            }
        }
        return ok & Check(sb, "every readable version has its steps", every);
    }

    /// <summary>The two structs a party's slot gained, every field set, and the route back in.</summary>
    private static bool AssertOpenOuting(StringBuilder sb)
    {
        var party = new FieldParty { Id = "p1" };
        party.Sortie.Detail = new SortieDetail
        {
            WizardHP = 7, WizardMaxHP = 31, PortentSpent = true, CaravanMet = true, PushingOnDry = true,
            PatrolTiles = new List<int> { 3, -4, 9, 2 }, PatrolCooldowns = new List<int> { 0, 5 },
            WardedSites = new List<string> { "4,5" }, PinnedNegotiations = new Dictionary<string, string> { ["1,2"] = "toll" },
            LureTiles = new List<int> { 40, 12 }, AuspiceTiles = new List<int> { 41, 13, 42, 13 },
            Weather = "w", SpellEffects = "s", WeatherAttunement = "a", PendingKind = "table", PendingId = "toll",
            PendingKingdomId = "vael", PendingX = -3, PendingY = 8, PendingTension = 2, PendingCompelled = true,
        };
        party.Sortie.Return = new SortieReturn
        {
            Present = true, Won = true, Withdrew = true, CardOwed = true, Gold = 11, Splinters = 12, Materials = 13,
            DamageTaken = 14, Tier = (int)EncounterTier.Boss, HexX = -5, HexY = 6, PatrolAmbush = true,
            PatrolArchmageId = "pa", ArchmageId = "aa", ResolutionArchmageId = "ra", GuardianKey = "gk", GuardApproach = "ga",
            FamilyKills = new Dictionary<string, int> { ["wolf"] = 3 },
        };
        string before = JsonSerializer.Serialize(party, SaveManager.JsonOptions);
        var back = JsonSerializer.Deserialize<FieldParty>(before, SaveManager.JsonOptions);
        bool ok = Check(sb, "SortieDetail and SortieReturn round-trip, every field",
            JsonSerializer.Serialize(back, SaveManager.JsonOptions) == before
            && NoDefaults(back.Sortie.Detail, new SortieDetail()) && NoDefaults(back.Sortie.Return, new SortieReturn()));

        var legacy = JsonSerializer.Deserialize<FieldParty>("{\"id\":\"old\",\"sortie\":{}}", SaveManager.JsonOptions);
        ok &= Check(sb, "a party saved before they existed reads with safe defaults",
            legacy.Sortie.Detail?.WizardHP == -1 && legacy.Sortie.Return?.Present == false);

        var cycle = new CycleState { PlayingPartyId = "p1" };
        cycle.FieldParties.Add(new FieldParty { Id = "p1" });
        ok &= Check(sb, "a party that has come home is not one to go back to", SortieResume.PlayingParty(cycle) == null);
        return ok;
    }

    /// <summary>Every field of what was read differs from a fresh one, so a dropped field cannot pass.</summary>
    private static bool NoDefaults(object read, object fresh)
    {
        foreach (var field in read.GetType().GetFields())
        {
            if (JsonSerializer.Serialize(field.GetValue(read), SaveManager.JsonOptions)
                == JsonSerializer.Serialize(field.GetValue(fresh), SaveManager.JsonOptions))
            {
                GD.PrintErr($"[SaveFileAssert] {read.GetType().Name}.{field.Name} came back as its default.");
                return false;
            }
        }
        return true;
    }

    /// <summary>The spell effects and the weather write themselves as text: the same text comes back.</summary>
    private static bool AssertCarriedText(StringBuilder sb)
    {
        OverworldSpellEffects.Clear();
        string blankSpells = OverworldSpellEffects.Freeze();
        OverworldSpellEffects.ClearSkiesArmed = true;
        OverworldSpellEffects.NextFightMult = 0.5f;
        OverworldSpellEffects.VeilStepsLeft = 4;
        string spells = OverworldSpellEffects.Freeze();
        OverworldSpellEffects.Clear();
        OverworldSpellEffects.Thaw(spells);
        bool ok = Check(sb, "spell effects come back", spells != blankSpells && OverworldSpellEffects.Freeze() == spells);
        OverworldSpellEffects.Clear();

        const string fronts = "[{\"center\":{\"x\":3.5,\"y\":-2.25},\"radius\":4}]";
        WeatherSystem.Thaw(fronts);
        string once = WeatherSystem.Freeze();
        WeatherSystem.Thaw(once);
        ok &= Check(sb, "weather fronts come back where they stood",
            once.Contains("3.5") && once.Contains("-2.25") && WeatherSystem.Freeze() == once);
        WeatherSystem.Reset();
        return ok;
    }

    /// <summary>Half a tile's worth of corruption survives a save, and is not shared between guilds.</summary>
    private static bool AssertCorruption(StringBuilder sb)
    {
        var src = new CycleState();
        src.CorruptionPressure["vaelmoor"] = 1.625f;
        src.CorruptionDelays.Add("vaelmoor");
        src.CastleModules.Add("scrying");
        src.PendingWarfrontRun = 2;
        src.PlayingPartyId = "p1";
        var back = JsonSerializer.Deserialize<CycleState>(
            JsonSerializer.Serialize(src, SaveManager.JsonOptions), SaveManager.JsonOptions);
        return Check(sb, "corruption's fractions and delays, castle modules, the warfront run and the party in play round-trip",
            back.CorruptionPressure.TryGetValue("vaelmoor", out float p) && p == 1.625f
            && back.CorruptionDelays.Contains("vaelmoor") && back.CastleModules.Count == 1
            && back.PendingWarfrontRun == 2 && back.PlayingPartyId == "p1");
    }

    private static bool AssertSessionReset(StringBuilder sb)
    {
        PlayerSession.WizardExpeditionHP = 3;
        PlayerSession.IsOnExpedition = true;
        PlayerSession.AudienceEncounterId = "x";
        RunResultData.Set(true, 1, 1, 1);
        OverworldSpellEffects.VeilStepsLeft = 9;
        NegotiationContext.EncounterId = "x";
        SessionReset.Run();
        return Check(sb, "nothing of the last guild's outing is left after a load",
            PlayerSession.WizardExpeditionHP == -1 && !PlayerSession.IsOnExpedition && PlayerSession.AudienceEncounterId == ""
            && !RunResultData.HasResults && OverworldSpellEffects.VeilStepsLeft == 0
            && string.IsNullOrEmpty(NegotiationContext.EncounterId));
    }
}
