using System.Collections.Generic;

// ============================================================
// QuestTracker.cs
//
// Purpose:        Evaluate quest status/progress as a live
//                 projection over existing save state, so the
//                 Quests tab needs no separate quest-state store.
//                 Permanent (cross-cycle) quests get a durable
//                 completion stamp in EternalLedger.CompletedQuestIds
//                 so their arcs stay done after a cycle reset; cycle
//                 quests derive completion live and reset naturally.
// Layer:          System (static, stateless)
// Collaborators:  QuestDefinition/QuestLoader, GuildSaveData,
//                 EternalLedger.CompletedQuestIds, SaveManager.
//
// Counter families (quest spec §8, step 4):
//   "deed:<type>"   → Ledger.DeedCounts[type]  (cross-cycle total)
//   "flags:<prefix>"→ count of flags matching prefix across
//                     WorldFlags + MetaNarrativeFlags
//   "mastery:<school>" → SchoolMastery points
//   "declare:<school>:<step>" → a step toward declaring the
//                     school (E5, the first goal): teacher,
//                     mastery, hall, practical, named
//   "tutorial:<step>" → a step of the first lunation (S5,
//                     FirstLunation): 1 once it is done
//   "interval:<step>" → a step of Standing Orders (O1b,
//                     StandingOrders): 1 once it is done
//   Plus the original named counters for backwards compat.
// ============================================================

public enum QuestStatus { Locked, Active, Complete }

/// <summary>Live evaluation of quests against save state.</summary>
public static class QuestTracker
{
    public static QuestStatus StatusOf(QuestDefinition q, GuildSaveData save)
    {
        if (q == null || save == null) return QuestStatus.Locked;
        if (!UnlockMet(q, save)) return QuestStatus.Locked;
        return IsComplete(q, save) ? QuestStatus.Complete : QuestStatus.Active;
    }

    public static bool IsComplete(QuestDefinition q, GuildSaveData save)
    {
        if (q.Permanent && (save.Ledger?.CompletedQuestIds?.Contains(q.Id) ?? false))
            return true;
        return AllObjectivesDone(q, save);
    }

    public static bool ObjectiveDone(QuestObjective o, GuildSaveData save)
    {
        if (!string.IsNullOrEmpty(o.Flag)) return FlagSet(save, o.Flag);
        if (!string.IsNullOrEmpty(o.Lore)) return LoreHas(save, o.Lore);
        if (!string.IsNullOrEmpty(o.Counter))
        {
            int need = TargetFor(o);
            // A non-positive target would make the objective trivially satisfied
            // (n >= 0 is always true), which is a silently-complete quest rather
            // than an authoring error you can see. Refuse it instead.
            return need > 0 && CountFor(o.Counter, save) >= need;
        }
        return false;
    }

    /// <summary>The effective target for a counter objective. An explicit
    /// non-zero CounterTarget in the JSON always wins. When the JSON omits it,
    /// the counter family supplies a target the CODE owns, so a threshold that
    /// already exists as a C# constant is defined in exactly one place instead
    /// of being copied into every quest that tracks it and drifting the next
    /// time it is retuned. Currently: "mastery:" defers to
    /// SchoolMasteryService.FluencyThreshold, and "declare:" to
    /// SchoolMasteryService.DeclarableThreshold for its mastery step and 1 for
    /// the rest; "tutorial:" and "interval:" to 1 (a step is done or it is not).</summary>
    public static int TargetFor(QuestObjective o)
    {
        if (o == null) return 0;
        if (o.CounterTarget > 0) return o.CounterTarget;
        if (!string.IsNullOrEmpty(o.Counter) && o.Counter.StartsWith("mastery:"))
            return SchoolMasteryService.FluencyThreshold;
        if (!string.IsNullOrEmpty(o.Counter) && o.Counter.StartsWith("declare:"))
            return o.Counter.EndsWith(":mastery") ? SchoolMasteryService.DeclarableThreshold : 1;
        if (!string.IsNullOrEmpty(o.Counter) && o.Counter.StartsWith(FirstLunation.CounterPrefix))
            return 1;
        if (!string.IsNullOrEmpty(o.Counter) && o.Counter.StartsWith(StandingOrders.CounterPrefix))
            return 1;
        return 0;
    }

    public static (int have, int need) CounterProgress(QuestObjective o, GuildSaveData save)
        => (CountFor(o.Counter, save), TargetFor(o));

    // ── internals ────────────────────────────────────────────────────────
    private static bool AllObjectivesDone(QuestDefinition q, GuildSaveData save)
    {
        if (q.Objectives == null || q.Objectives.Count == 0) return false;
        foreach (var o in q.Objectives)
            if (!ObjectiveDone(o, save)) return false;
        return true;
    }

    private static bool UnlockMet(QuestDefinition q, GuildSaveData save)
    {
        if (!string.IsNullOrEmpty(q.RequiredLore) && !LoreHas(save, q.RequiredLore)) return false;
        if (!string.IsNullOrEmpty(q.RequiredFlag) && !FlagSet(save, q.RequiredFlag)) return false;
        if (!string.IsNullOrEmpty(q.RequiredQuest) &&
            !(save.Ledger?.CompletedQuestIds?.Contains(q.RequiredQuest) ?? false)) return false;
        if (!string.IsNullOrEmpty(q.RequiredCounter) &&
            CountFor(q.RequiredCounter, save) < q.RequiredCounterTarget) return false;
        return true;
    }

    private static bool FlagSet(GuildSaveData save, string flag)
        => save.HasFlag(flag)
           || (save.Ledger?.MetaNarrativeFlags?.Contains(flag) ?? false)
           || (save.CompletedEvents?.Contains(flag) ?? false);

    private static bool LoreHas(GuildSaveData save, string lore)
        => save.UnlockedLoreEntries?.Contains(lore) ?? false;

    private static int CountFor(string counter, GuildSaveData save)
    {
        if (string.IsNullOrEmpty(counter)) return 0;

        // ── Generic family: deed:<type> ─────────────────────────────────
        // Reads the cross-cycle deed tally from EternalLedger.DeedCounts.
        // Quest JSON example:  { "counter": "deed:combat_won", "counterTarget": 5 }
        if (counter.StartsWith("deed:"))
        {
            string deedType = counter.Substring(5);
            if (string.IsNullOrEmpty(deedType)) return 0;
            var deeds = save.Ledger?.DeedCounts;
            if (deeds != null && deeds.TryGetValue(deedType, out int val))
                return val;
            return 0;
        }

        // ── Generic family: flags:<prefix> ──────────────────────────────
        // Counts flags matching the prefix across BOTH flag stores
        // (timeline WorldFlags + eternal MetaNarrativeFlags), de-duped.
        // Quest JSON example:  { "counter": "flags:dossier_hint_", "counterTarget": 3 }
        if (counter.StartsWith("flags:"))
        {
            string prefix = counter.Substring(6);
            if (string.IsNullOrEmpty(prefix)) return 0;
            var found = new HashSet<string>();
            var wf = save.Cycle?.WorldFlags;
            if (wf != null)
                foreach (var f in wf)
                    if (f.StartsWith(prefix)) found.Add(f);
            var mf = save.Ledger?.MetaNarrativeFlags;
            if (mf != null)
                foreach (var f in mf)
                    if (f.StartsWith(prefix)) found.Add(f);
            return found.Count;
        }

        // ── Generic family: mastery:<school> ────────────────────────────
        // Cross-cycle SchoolMastery points, the progression spine the Fluency
        // quests track. Reads through SchoolMasteryService so school-name
        // normalisation stays in one place. NOTE: this is SchoolMastery, not
        // CastMastery (see the naming warning in SchoolMasteryService.cs).
        // Quest JSON example: { "counter": "mastery:Necromancer", "counterTarget": 60 }
        if (counter.StartsWith("mastery:"))
        {
            string school = counter.Substring(8);
            return string.IsNullOrEmpty(school) ? 0 : SchoolMasteryService.Points(save, school);
        }

        // ── Generic family: declare:<school>:<step> ─────────────────────
        // A step toward declaring a discipline (R7e; E5, the first goal),
        // read live from the gate itself. See DeclareStep.
        // Quest JSON example: { "counter": "declare:Elementalist:practical" }
        if (counter.StartsWith("declare:"))
            return DeclareStep(counter.Substring(8), save);

        // ── Generic family: tutorial:<step> ─────────────────────────────
        // A step of the first lunation (S5), read live by FirstLunation:
        // its tick on the save, or the save's own state where it says so.
        // Quest JSON example: { "counter": "tutorial:sortie" }
        if (counter.StartsWith(FirstLunation.CounterPrefix))
            return FirstLunation.Count(counter.Substring(FirstLunation.CounterPrefix.Length), save);

        // ── Generic family: interval:<step> ─────────────────────────────
        // A step of Standing Orders (O1b), read live by StandingOrders:
        // its tick on the save, or the save's own state where it says so.
        // Quest JSON example: { "counter": "interval:store" }
        if (counter.StartsWith(StandingOrders.CounterPrefix))
            return StandingOrders.Count(counter.Substring(StandingOrders.CounterPrefix.Length), save);

        // ── Named counters (original, backwards-compatible) ─────────────
        switch (counter)
        {
            case "outposts_secured":
            {
                int n = 0;
                var sps = save.Cycle?.World?.StagingPoints;
                if (sps != null) foreach (var sp in sps) if (sp.Source == "Secured") n++;
                return n;
            }
            case "fragments_collected":
            {
                int f = 0;
                var mf = save.Ledger?.MetaNarrativeFlags;
                if (mf != null) foreach (var s in mf)
                    if (s.StartsWith("fragment_") && s.EndsWith("_collected")) f++;
                return f;
            }
            case "lore_count":
                return save.UnlockedLoreEntries?.Count ?? 0;
            case "companions_recruited":
            {
                int c = 0;
                var comps = save.Cycle?.Companions;
                if (comps != null) foreach (var cm in comps) if (cm.IsRecruited) c++;
                return c;
            }
            default:
                return 0;
        }
    }

    /// <summary>One step of the declaration gate for "&lt;school&gt;:&lt;step&gt;": teacher (someone
    /// this timeline can teach the school, 1 or 0), mastery (SchoolMastery points), hall (the
    /// Grand Hall stands), practical (the school's exam is passed) or named (the school is
    /// declared). A declared school counts every step done, so a school declared before the
    /// exams, or by the grandfather rule, reads complete. 0 for an unknown step.</summary>
    private static int DeclareStep(string schoolAndStep, GuildSaveData save)
    {
        int colon = schoolAndStep.LastIndexOf(':');
        if (colon <= 0 || colon == schoolAndStep.Length - 1) return 0;
        string school = schoolAndStep.Substring(0, colon);
        string step = schoolAndStep.Substring(colon + 1);
        bool named = DeclarationService.IsDeclared(save, school);
        switch (step)
        {
            case "teacher":
                return named || DeclarationService.FindFacultySource(save, school) != null ? 1 : 0;
            case "mastery":
                return named ? SchoolMasteryService.DeclarableThreshold : SchoolMasteryService.Points(save, school);
            case "hall":
                return named || DeclarationService.HasGrandHall(save) ? 1 : 0;
            case "practical":
                return named || DisciplineExam.HasPassed(save, school) ? 1 : 0;
            case "named":
                return named ? 1 : 0;
            default:
                return 0;
        }
    }

    /// <summary>Stamp newly-completed PERMANENT quests into the ledger and fire
    /// their one-time rewards. Call on campus load / whenever the tab refreshes.
    /// Cycle quests are never stamped, so a new timeline resets them.</summary>
    public static void SyncCompletions(GuildSaveData save)
    {
        if (save?.Ledger == null) return;
        bool dirty = false;
        foreach (var q in QuestLoader.LoadAll())
        {
            if (!q.Permanent) continue;
            if (save.Ledger.CompletedQuestIds.Contains(q.Id)) continue;
            if (!UnlockMet(q, save)) continue;
            if (!AllObjectivesDone(q, save)) continue;

            save.Ledger.CompletedQuestIds.Add(q.Id);
            if (!string.IsNullOrEmpty(q.RewardLore) && !LoreHas(save, q.RewardLore))
                save.UnlockedLoreEntries.Add(q.RewardLore);
            if (!string.IsNullOrEmpty(q.RewardFlag) &&
                !save.Ledger.MetaNarrativeFlags.Contains(q.RewardFlag))
                save.Ledger.MetaNarrativeFlags.Add(q.RewardFlag);
            dirty = true;
        }
        if (dirty) SaveManager.MarkDirty();
    }
}
