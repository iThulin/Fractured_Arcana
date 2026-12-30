using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

// ============================================================
// CampusLandmarkServices.cs
//
// Purpose:        What the restored landmarks do. Each is a door that
//                 opens one page: the Belfry reports on the Teleport
//                 Sigil's pattern, the Infirmary shortens one recovery a
//                 moon, the Observatory picks a faction to read, the
//                 Gatehouse shows its wards, and the Library Wing
//                 hurries one commission a timeline. The Refectory's
//                 page is CampusMeals.
//
//                 A door reads only the landmark's permanent flag, so a
//                 guild that restored one long ago has its service.
// Layer:          Systems (campus)
// Collaborators:  CampusLandmarkData.cs (the flags), CampusMeals.cs,
//                 TeleportSigil.cs, CardCommissionService.cs,
//                 MarginaliaService.cs (the factions on record),
//                 CombatManager.StudiedFaction.cs (the reading),
//                 StrategicView.CampusServices.cs (shows the pages)
// See:            docs/eternal_academy_v1.md section 14
// ============================================================

/// <summary>One restored landmark's page and what each choice does. An act returns the line to show,
/// or "" for none.</summary>
public sealed class LandmarkDoor
{
    public NarrativeEncounterData Page;
    public Dictionary<EncounterChoice, Func<string>> Acts = new();

    /// <summary>The choice that opens the Hall of Records, or null.</summary>
    public EncounterChoice Records;

    public EncounterChoice Add(string label, Func<string> act = null)
    {
        var choice = new EncounterChoice { Label = label };
        Page.Choices.Add(choice);
        if (act != null)
        {
            Acts[choice] = act;
        }
        return choice;
    }
}

/// <summary>The restored landmarks' services (see the file header).</summary>
public static class CampusLandmarkServices
{
    public const string Refectory = "refectory";
    public const string Belfry = "belfry";
    public const string Infirmary = "infirmary";
    public const string Observatory = "observatory";
    public const string Gatehouse = "gatehouse";
    public const string LibraryWing = "library_wing";
    public const int WardStrength = 10;
    private const string LibraryProject = "arcane_library_2";

    /// <summary>The six that are restored, in no order that matters.</summary>
    public static readonly string[] Six = { Refectory, Belfry, Infirmary, Observatory, Gatehouse, LibraryWing };

    public static bool Open(GuildSaveData save, string landmarkId)
        => CampusLandmarkRegistry.Get(landmarkId)?.RestoredFlag is { Length: > 0 } flag && save?.HasFlag(flag) == true;

    /// <summary>How many of the six the guild has visited: their first step done, or all of it.</summary>
    public static int Met(GuildSaveData save)
        => Six.Count(id => Open(save, id) || save?.HasFlag(CampusLandmarkRegistry.Get(id).Beats[0].CompletionFlag) == true);

    /// <summary>The page behind a restored landmark, or null when it is not restored or has none.</summary>
    public static LandmarkDoor Door(GuildSaveData save, string landmarkId)
    {
        if (save?.Cycle == null || !Open(save, landmarkId))
        {
            return null;
        }
        return landmarkId switch
        {
            Refectory => MealDoor(save),
            Belfry => BelfryDoor(save),
            Infirmary => InfirmaryDoor(save),
            Observatory => ObservatoryDoor(save),
            Gatehouse => GatehouseDoor(save),
            LibraryWing => LibraryDoor(save),
            _ => null,
        };
    }

    private static LandmarkDoor NewDoor(string landmarkId, string body) => new()
    {
        Page = new NarrativeEncounterData
        {
            Id = $"campus_service_{landmarkId}",
            Title = CampusLandmarkRegistry.Get(landmarkId).DisplayName,
            Body = body,
        },
    };

    private static int Moon(GuildSaveData save) => save.Cycle.Calendar?.CurrentLunation ?? 1;

    // ── Refectory ────────────────────────────────────────────────────────

    private static LandmarkDoor MealDoor(GuildSaveData save)
    {
        var door = new LandmarkDoor { Page = CampusMeals.Picker(save) };
        for (int i = 0; i < door.Page.Choices.Count; i++)
        {
            string plan = CampusMeals.PlanAt(i);
            door.Acts[door.Page.Choices[i]] = () =>
            {
                save.Cycle.MealPlan = plan;
                return plan == "" ? "Your parties set out without a meal."
                                  : $"Every party now sets out with a {CampusMeals.NameOf(plan)}.";
            };
        }
        return door;
    }

    // ── Belfry ───────────────────────────────────────────────────────────

    /// <summary>The court closest to knowing the Sigil's pattern: the most known, then the fastest
    /// learner. Null when no court knows any of it or is learning it.</summary>
    public static (string kingdomId, int known, int gain)? HighestRisk(GuildSaveData save)
    {
        var cycle = save?.Cycle;
        if (cycle?.Kingdoms == null || TeleportSigil.SitedTier(save) < 1)
        {
            return null;
        }
        return cycle.Kingdoms.Keys
            .Select(id => (kingdomId: id, known: cycle.PortalKnowledge?.GetValueOrDefault(id) ?? 0,
                           gain: TeleportSigil.LearnPerMoon(cycle, save, id)))
            .Where(r => r.known + r.gain > 0)
            .OrderByDescending(r => r.known).ThenByDescending(r => r.gain).ThenBy(r => r.kingdomId, StringComparer.Ordinal)
            .Select(r => ((string, int, int)?)r).FirstOrDefault();
    }

    private static LandmarkDoor BelfryDoor(GuildSaveData save)
    {
        const int need = TeleportSigil.KnowledgeToStrike;
        string body;
        if (TeleportSigil.SitedTier(save) < 1)
        {
            body = "The bell listens for courts studying your Teleport Sigil. You have no Sigil, so no court can attack through one.";
        }
        else if (HighestRisk(save) is not { } risk)
        {
            body = "No court knows any part of the Teleport Sigil's pattern, and none is learning it.";
        }
        else
        {
            string name = save.Cycle.Kingdoms[risk.kingdomId].DisplayName;
            int left = Math.Max(0, need - risk.known);
            int moons = risk.gain > 0 ? (left + risk.gain - 1) / risk.gain : 0;
            body = $"The highest risk is {name}. They know {risk.known} of the {need} parts of the Teleport Sigil's pattern"
                   + (left == 0 ? "." : risk.gain == 0 ? $", and need {left} more. They are not learning now."
                      : $", and need {left} more. They learn {risk.gain} each moon, so they will know all of it in {moons} {(moons == 1 ? "moon" : "moons")}.")
                   + $"\n\nKnowing the pattern does not mean an attack is certain. A court that knows all of it has a "
                   + $"{TeleportSigil.StrikeChancePercent}% chance to attack at each new moon. A court stops learning when it is neither hostile nor unfriendly.";
        }
        var door = NewDoor(Belfry, body + "\n\nThe Belfry sends you one warning when a court is a moon away from knowing the whole pattern.");
        door.Add("Close");
        return door;
    }

    // ── Infirmary ────────────────────────────────────────────────────────

    public static bool InfirmaryReady(GuildSaveData save) => Open(save, Infirmary) && save.Cycle.InfirmaryMoon != Moon(save);

    public static List<Companion> Patients(GuildSaveData save)
        => (save?.Companions ?? new List<Companion>())
            .Where(c => c != null && c.IsRecruited && !c.IsPermadead && !c.HasLeftGuild && c.InjuredLunationsRemaining > 0).ToList();

    /// <summary>Bring one companion's recovery a moon closer. Null when it cannot be done.</summary>
    public static string Treat(GuildSaveData save, string companionId)
    {
        var patient = Patients(save).Find(c => c.Id == companionId);
        if (patient == null || !InfirmaryReady(save))
        {
            return null;
        }
        patient.InjuredLunationsRemaining--;
        save.Cycle.InfirmaryMoon = Moon(save);
        save.Cycle.TreatedMartial = patient.UnitClass is "Fighter" or "Ranger" ? patient.Id : "";   // CampusLinks.Ward
        SaveManager.MarkDirty();
        return patient.InjuredLunationsRemaining == 0
            ? $"{patient.Name} has recovered and can fight again."
            : $"{patient.Name} will recover in {Moons(patient.InjuredLunationsRemaining)}.";
    }

    private static string Moons(int n) => n == 1 ? "1 moon" : $"{n} moons";

    private static LandmarkDoor InfirmaryDoor(GuildSaveData save)
    {
        var patients = Patients(save);
        bool ready = InfirmaryReady(save);
        string body = "Once each moon, the Infirmary makes one injured companion recover 1 moon sooner. ";
        body += patients.Count == 0 ? "Nobody is injured."
                : ready ? "Choose who to treat."
                : "You have already used it this moon. Come back after the next new moon.\n\n"
                  + string.Join("\n", patients.Select(c => $"{c.Name}: {Moons(c.InjuredLunationsRemaining)} left."));
        var door = NewDoor(Infirmary, body);
        if (ready)
        {
            foreach (var c in patients)
            {
                door.Add($"Treat {c.Name}: {Moons(c.InjuredLunationsRemaining)} left, down to {c.InjuredLunationsRemaining - 1}.", () => Treat(save, c.Id) ?? "");
            }
        }
        door.Add("Close");
        return door;
    }

    // ── Observatory ──────────────────────────────────────────────────────

    public static string FactionName(string factionId) => ArchmageRegistry.Get(factionId)?.FactionName ?? factionId;

    /// <summary>The factions the guild has beaten at least one enemy of.</summary>
    public static List<string> Recorded(GuildSaveData save)
        => MarginaliaService.FamilyIds.Where(id => MarginaliaService.KillCount(save, id) > 0).ToList();

    /// <summary>A party sets out: it carries the studied faction, if there is one.</summary>
    public static void PackStudy(GuildSaveData save, string partyId)
    {
        if (save?.Cycle == null || string.IsNullOrEmpty(partyId))
        {
            return;
        }
        save.Cycle.PartyStudies ??= new Dictionary<string, string>();
        save.Cycle.PartyStudies.Remove(partyId);
        if (Open(save, Observatory) && save.Cycle.StudiedFaction is { Length: > 0 } faction)
        {
            save.Cycle.PartyStudies[partyId] = faction;
        }
        SaveManager.MarkDirty();
    }

    private static LandmarkDoor ObservatoryDoor(GuildSaveData save)
    {
        var recorded = Recorded(save);
        string now = save.Cycle.StudiedFaction is { Length: > 0 } f ? FactionName(f) : "none";
        var door = NewDoor(Observatory,
            "Choose a faction to study. On each expedition, the first fight with that faction in it shows you what its enemies will do in round 1. "
            + "A party already in the field keeps what it left with.\n\n"
            + $"Studying now: {now}."
            + (recorded.Count == 0 ? " You can study a faction once you have beaten one of its enemies in a fight you won." : ""));
        door.Records = door.Add("Open the Hall of Records");
        foreach (string id in recorded)
        {
            door.Add($"Study {FactionName(id)}", () =>
            {
                save.Cycle.StudiedFaction = id;
                return $"Every party that sets out now studies {FactionName(id)}.";
            });
        }
        door.Add("Close");
        return door;
    }

    // ── Gatehouse ────────────────────────────────────────────────────────

    public static int WardLeft(GuildSaveData save) => Open(save, Gatehouse) && !save.Cycle.GatehouseSpent ? WardStrength : 0;

    /// <summary>A hit is about to land on a campus building: how much of it the wards stop. Any hit spends
    /// them for the timeline.</summary>
    public static int WardHit(GuildSaveData save, int amount)
    {
        int took = Math.Min(Math.Max(0, amount), WardLeft(save));
        if (took > 0)
        {
            save.Cycle.GatehouseSpent = true;
            SaveManager.MarkDirty();
        }
        return took;
    }

    /// <summary>The wards on the attack's own dialog, or "" while the Gatehouse is not restored.</summary>
    public static string WardLine(GuildSaveData save)
        => !Open(save, Gatehouse) ? ""
           : WardLeft(save) > 0 ? $"The Gatehouse's wards will stop up to {WardLeft(save)} damage from their first hit to a building.\n\n"
           : "The Gatehouse's wards are already spent for this timeline.\n\n";

    private static LandmarkDoor GatehouseDoor(GuildSaveData save)
    {
        var door = NewDoor(Gatehouse,
            $"The wards stop up to {WardStrength} damage from the first hit to a campus building each timeline. "
            + "They do not stop corruption, and they do not protect the Sigil when you break its circle yourself.\n\n"
            + (WardLeft(save) > 0 ? $"Protection left this timeline: {WardLeft(save)}." : "Protection left this timeline: none. The wards return in the next timeline."));
        door.Add("Close");
        return door;
    }

    // ── Library Wing ─────────────────────────────────────────────────────

    /// <summary>One undiscovered card research could find, the same one all timeline: of the wizard's
    /// school when there is one. Null when everything is known.</summary>
    public static CardBlueprint Preview(GuildSaveData save)
    {
        var all = CardDatabase.Blueprints.Where(b => CardCommissionService.IsCommissionable(save, b))
            .OrderBy(b => b.Id, StringComparer.Ordinal).ToList();
        var own = all.Where(b => string.Equals(b.School.ToString(), save.Cycle.SelectedSchool, StringComparison.OrdinalIgnoreCase)).ToList();
        var pool = own.Count > 0 ? own : all;
        return pool.Count == 0 ? null : pool[Math.Abs(save.Cycle.WorldSeed % pool.Count)];
    }

    private static string CardText(CardBlueprint b)
    {
        static string Half(CardHalf h) => h == null ? "" : $"\n{h.Name}: {h.RulesText}";
        return $"{b.Prebuilt.CardName} ({b.Rarity}, {b.School}){Half(b.Prebuilt.TopHalf)}{Half(b.Prebuilt.BottomHalf)}";
    }

    private static string CardName(string blueprintId)
        => CardDatabase.Blueprints.Find(b => string.Equals(b.Id, blueprintId, StringComparison.OrdinalIgnoreCase))?.Prebuilt?.CardName ?? blueprintId;

    /// <summary>Bring one commission a moon closer. Null when it cannot be done.</summary>
    public static string Hurry(GuildSaveData save, CardCommission c)
    {
        if (!Open(save, LibraryWing) || save.Cycle.LibraryWingSpent || !CardCommissionService.ArchivesAvailable(save)
            || c == null || save.Ledger.CardCommissions?.Contains(c) != true)
        {
            return null;
        }
        save.Cycle.LibraryWingSpent = true;
        SaveManager.MarkDirty();
        return CardCommissionService.Hurry(save, c)
            ? $"The research is done. {CardName(c.BlueprintId)} can now be found and copied."   // read after: a blighted Library returns another
            : $"{CardName(c.BlueprintId)} arrives in {Moons(c.LunationsRemaining)}.";
    }

    private static LandmarkDoor LibraryDoor(GuildSaveData save)
    {
        string body = "Once each timeline, the wing brings one commission at the Arcane Library 1 moon closer. ";
        bool open = CardCommissionService.ArchivesAvailable(save);
        var list = save.Ledger.CardCommissions?.Where(c => c != null).ToList() ?? new List<CardCommission>();
        LandmarkDoor door;
        if (!open)
        {
            body += CardCommissionService.Paused(save)
                ? "Your commissions are paused until the Arcane Library works at tier 2 again."
                : "You can commission cards once the Arcane Library reaches tier 2.";
            if (Preview(save) is { } card)
            {
                body += $"\n\nA card you could commission there:\n{CardText(card)}";
            }
            door = NewDoor(LibraryWing, body);
            var project = CampusProjects.Get(LibraryProject);
            if (CampusProjects.IsOpen(save, project) && CampusProjects.Pinned(save)?.Id != LibraryProject)
            {
                door.Add($"Pin {project.Name}, the Library's tier 2. It replaces the project you have pinned now, if any.",
                         () => CampusProjects.Pin(save, LibraryProject) ? $"{project.Name} is pinned." : "");
            }
        }
        else
        {
            body += save.Cycle.LibraryWingSpent ? "You have already used it this timeline."
                    : list.Count == 0 ? "You have no commission in progress."
                    : "Choose one.";
            door = NewDoor(LibraryWing, body);
            if (!save.Cycle.LibraryWingSpent)
            {
                foreach (var c in list)
                {
                    door.Add($"Hurry {CardName(c.BlueprintId)}: {Moons(c.LunationsRemaining)} left, "
                             + (c.LunationsRemaining <= 1 ? "so it arrives now." : $"down to {c.LunationsRemaining - 1}."),
                             () => Hurry(save, c) ?? "");
                }
            }
        }
        door.Add("Close");
        return door;
    }
}
