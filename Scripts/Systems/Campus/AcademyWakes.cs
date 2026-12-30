using System.Collections.Generic;
using System.Linq;

// ============================================================
// AcademyWakes.cs
//
// Purpose:        What restoring all six landmarks gives: one page of
//                 celebration, three chairs to name, and three saved
//                 doctrine layouts. A layout is a plan first: what
//                 changes, what is missing, whether there is room and
//                 what it costs. It is then applied whole or not at all.
// Layer:          Systems (campus)
// Collaborators:  CampusDevelopment.cs (what is saved), Charters.cs
//                 (every doctrine rule), AcademyWakesSection.cs (the
//                 Grand Hall's card), CampusCourtyard.cs (the table),
//                 StrategicView.CampusServices.cs (the page)
// See:            docs/eternal_academy_v1.md section 14
// ============================================================

/// <summary>The restored academy's honors (see the file header).</summary>
public static class AcademyWakes
{
    public const int ChairCount = 3;
    public const int LayoutCount = 3;
    public const int ChairNameLength = 24;

    /// <summary>All six landmarks are restored. Read from their flags, so it needs no quest to have been
    /// checked first.</summary>
    public static bool Awake(GuildSaveData save)
        => save?.Ledger != null && CampusLandmarkServices.Six.All(id => CampusLandmarkServices.Open(save, id));

    public static bool CelebrationDue(GuildSaveData save) => Awake(save) && save.Ledger.Campus?.CelebrationSeen == false;

    /// <summary>The one celebration. Its first choice opens the Grand Hall for the chairs.</summary>
    public static NarrativeEncounterData Celebration()
    {
        var page = new NarrativeEncounterData
        {
            Id = "campus_academy_wakes",
            Title = "The Academy Wakes",
            Body = "The bell finishes its note. Bread comes out of the ovens. Somebody has carried the long table into the courtyard and laid "
                   + "twenty-seven places, as the hall was laid on the last morning, and twenty-four of them fill. Beyond the walls the Long Second "
                   + "still holds the world. Here, for one evening, it is late, and people are talking over each other.\n\n"
                   + "All six landmarks are restored. In the Grand Hall you can now name the three empty chairs and save up to three doctrine layouts.",
        };
        page.Choices.Add(new EncounterChoice { Label = "Go to the Grand Hall and name the chairs." });
        page.Choices.Add(new EncounterChoice { Label = "Leave the chairs open. You can name them later in the Grand Hall." });
        return page;
    }

    // ── The chairs ───────────────────────────────────────────────────────

    /// <summary>The name on a chair, "" when it is left open.</summary>
    public static string Chair(GuildSaveData save, int index)
        => save?.Ledger?.Campus?.Chairs is { } chairs && index >= 0 && index < chairs.Count ? chairs[index] ?? "" : "";

    public static void NameChair(GuildSaveData save, int index, string name)
    {
        if (!Awake(save) || index < 0 || index >= ChairCount)
        {
            return;
        }
        save.Ledger.Campus.Chairs ??= new List<string>();
        var chairs = save.Ledger.Campus.Chairs;
        while (chairs.Count < ChairCount)
        {
            chairs.Add("");
        }
        name = (name ?? "").Trim();
        chairs[index] = name.Length > ChairNameLength ? name[..ChairNameLength] : name;
        SaveManager.MarkDirty();
    }

    // ── Doctrine layouts ─────────────────────────────────────────────────

    public static Dictionary<string, string> Layout(GuildSaveData save, int slot)
        => save?.Ledger?.Campus?.DoctrineLayouts is { } all && slot >= 0 && slot < all.Count ? all[slot] ?? new() : new();

    /// <summary>Keep the doctrines chosen now in a slot, over what was there.</summary>
    public static bool SaveLayout(GuildSaveData save, int slot)
    {
        if (!Awake(save) || slot < 0 || slot >= LayoutCount || !(save.Cycle?.Charters?.Count > 0))
        {
            return false;
        }
        save.Ledger.Campus.DoctrineLayouts ??= new List<Dictionary<string, string>>();
        var all = save.Ledger.Campus.DoctrineLayouts;
        while (all.Count < LayoutCount)
        {
            all.Add(new Dictionary<string, string>());
        }
        all[slot] = save.Cycle.Charters.Where(c => c != null).ToDictionary(c => c.BuildingId, c => c.DoctrineId);
        SaveManager.MarkDirty();
        return true;
    }

    /// <summary>What using a layout would do. <see cref="Refusal"/> is null when it can be used.</summary>
    public sealed class Plan
    {
        public List<string> TurnOff = new();
        public List<(string building, string doctrine)> TurnOn = new();
        public List<string> Missing = new();
        public int Cost;
        public int Used;
        public int Slots;
        public string Refusal;
    }

    /// <summary>Work out a layout without changing anything.</summary>
    public static Plan Preview(GuildSaveData save, int slot)
    {
        var plan = new Plan { Slots = Charters.Slots(save) };
        var layout = Layout(save, slot);
        if (save?.Cycle == null || layout.Count == 0)
        {
            plan.Refusal = "Nothing is saved here yet.";
            return plan;
        }
        var wanted = new Dictionary<string, string>();
        foreach (var (building, doctrine) in layout)
        {
            if (!Charters.CanHoldDoctrine(save, building) || Charters.Doctrine(building, doctrine) is not { IsBlocked: false })
            {
                plan.Missing.Add(building);
                continue;
            }
            wanted[building] = doctrine;
        }

        // The same prices as choosing each by hand: a change is a refit, and a new one is free
        // while the timeline's free choices last.
        int fills = save.Cycle.CharterFillsUsed;
        foreach (var held in save.Cycle.Charters ?? new List<CharterEntry>())
        {
            if (held != null && !wanted.ContainsKey(held.BuildingId))
            {
                plan.TurnOff.Add(held.BuildingId);
            }
        }
        foreach (var (building, doctrine) in wanted)
        {
            bool free = Charters.IsFreeSeat(save, building);
            plan.Used += free ? 0 : 1;
            var held = Charters.EntryFor(save, building);
            if (held?.DoctrineId == doctrine)
            {
                continue;
            }
            plan.TurnOn.Add((building, doctrine));
            if (held != null || !free && fills >= plan.Slots)
            {
                plan.Cost += Charters.RefitMaterials;
            }
            if (held == null && !free)
            {
                fills++;
            }
        }

        if (wanted.Count == 0)
        {
            plan.Refusal = "None of its halls can hold a doctrine now.";
        }
        else if (plan.TurnOn.Count == 0 && plan.TurnOff.Count == 0)
        {
            plan.Refusal = "It is in use now.";
        }
        else if (plan.Used > plan.Slots)
        {
            plan.Refusal = $"It needs {plan.Used} active doctrines. Your Grand Hall allows {plan.Slots}.";
        }
        else if (save.BuildMaterials < plan.Cost)
        {
            plan.Refusal = $"It costs {plan.Cost} materials. You have {save.BuildMaterials}.";
        }
        return plan;
    }

    /// <summary>Use a layout: every change, or none when it is refused. Returns the plan that was
    /// carried out, or null.</summary>
    public static Plan Apply(GuildSaveData save, int slot)
    {
        var plan = Preview(save, slot);
        if (!Awake(save) || plan.Refusal != null)
        {
            return null;
        }
        foreach (string building in plan.TurnOff)
        {
            Charters.Unseat(save, building);
        }
        foreach (var (building, doctrine) in plan.TurnOn)
        {
            if (Charters.TryCharter(save, building, doctrine) == null)
            {
                Godot.GD.PushError($"[AcademyWakes] Layout {slot + 1}: {building} refused {doctrine} after the plan allowed it.");
            }
        }
        SaveManager.Save();
        return plan;
    }
}
