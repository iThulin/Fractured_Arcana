using Godot;
using System.Collections.Generic;
using System.Linq;

// ============================================================
// CompanionRoster.cs
//
// Purpose:        Bridges companion templates (loaded from JSON)
//                 with the per-save runtime state. Backfills
//                 missing entries on save load, migrates fields
//                 added since the save was created, and exposes
//                 recruit/party/recruitable queries against the
//                 active save.
// Layer:          System
// Collaborators:  CompanionLoader.cs (templates),
//                 CompanionDefinition.cs (Companion model),
//                 SaveManager.cs (ActiveSave + Save trigger),
//                 GuildSaveData.cs (state container)
// See:            README §4.5 (Adding a Companion),
//                 README §6 (Save System)
// ============================================================

/// <summary>Bridges companion JSON templates with the per-save runtime state. <see cref="EnsureRoster"/> backfills missing entries and migrates new template fields onto existing saves. The recruit/party query helpers all operate on <c>SaveManager.ActiveSave</c>.</summary>
public static class CompanionRoster
{
    /// <summary>
    /// Ensure every companion template has a corresponding entry in the save.
    /// Adds missing ones with default state. Call after loading a save.
    /// </summary>
    public static void EnsureRoster(GuildSaveData save)
    {
        if (save == null) return;
        CompanionLoader.ClearCache();
        var templates = CompanionLoader.LoadAll();

        foreach (var template in templates)
        {
            var existing = save.Companions.Find(c => c.Id == template.Id);

            if (existing == null)
            {
                // New companion: add with all fields from template
                save.Companions.Add(new Companion
                {
                    Id = template.Id,
                    Name = template.Name,
                    School = template.School,
                    PersonalityTrait = template.PersonalityTrait,
                    Backstory = template.Backstory,
                    ContributedCardIds = new List<string>(template.ContributedCardIds),
                    RecruitmentCost = template.RecruitmentCost,
                    UnlockCondition = template.UnlockCondition,
                    IsRecruited = false,
                    IsAvailable = template.IsAvailable,
                    IsPermadead = false,
                    Loyalty = 50,
                    ArcStage = 0,
                    // ── New fields ──────────────────────────
                    UnitClass = template.UnitClass,
                    BaseHP = template.BaseHP,
                    BaseSpeed = template.BaseSpeed,
                    BaseArmor = template.BaseArmor,
                    BaseAttackDamage = template.BaseAttackDamage,
                    BaseAttackRange = template.BaseAttackRange,
                    BaseMana = template.BaseMana,
                    SignatureStanceId = template.SignatureStanceId, // K4
                    Vocation = template.Vocation,                   // 2026-09-25
                    StartingWeaponId = template.StartingWeaponId,   // D5 (2026-09-28)
                    TrainedStanceIds = StartingStances(template),
                });
            }
            else
            {
                // Existing companion: migrate any missing fields from template
                // This handles saves created before new fields were added
                if (string.IsNullOrEmpty(existing.UnitClass) || existing.UnitClass == "None")
                    existing.UnitClass = template.UnitClass;
                if (existing.BaseHP <= 0)
                    existing.BaseHP = template.BaseHP;
                if (existing.BaseSpeed <= 0)
                    existing.BaseSpeed = template.BaseSpeed;
                if (existing.BaseAttackDamage <= 0)
                    existing.BaseAttackDamage = template.BaseAttackDamage;
                if (existing.BaseAttackRange <= 0)
                    existing.BaseAttackRange = template.BaseAttackRange;
                if (existing.BaseMana == 0 && template.BaseMana > 0)
                    existing.BaseMana = template.BaseMana;
                if (existing.BaseArmor == 0 && template.BaseArmor > 0)
                    existing.BaseArmor = template.BaseArmor;
                // K4: backfill the signature override on saves that predate it.
                if (string.IsNullOrEmpty(existing.SignatureStanceId) &&
                    !string.IsNullOrEmpty(template.SignatureStanceId))
                    existing.SignatureStanceId = template.SignatureStanceId;
                // 2026-09-25: vocations on saves that predate them.
                Vocations.Backfill(existing, template);
                // D5 (2026-09-28): starting weapons on saves that predate them.
                if (string.IsNullOrEmpty(existing.StartingWeaponId) &&
                    !string.IsNullOrEmpty(template.StartingWeaponId))
                    existing.StartingWeaponId = template.StartingWeaponId;
                // Rosters seeded before the authored stances were copied across have none.
                // Only an empty list is filled, so stances the player bought are never touched.
                if (existing.TrainedStanceIds == null || existing.TrainedStanceIds.Count == 0)
                    existing.TrainedStanceIds = StartingStances(template);
            }
        }
    }

    /// <summary>The stances a named companion arrives knowing: the authored list, first
    /// ones first, cut to the slots every martial has with no Training Grounds.</summary>
    private static List<string> StartingStances(Companion template)
        => (template.TrainedStanceIds ?? new List<string>())
            .Take(GuildSaveData.BaseStanceSlots)
            .ToList();

    /// <summary>D5: every recruited companion with a StartingWeaponId that has not
    /// been granted yet receives that weapon in the armory, equipped, provided no
    /// weapon is equipped already. Idempotent through StartingWeaponGranted. Run at
    /// save seeding and after each recruitment. Returns how many were granted.</summary>
    public static int EnsureStartingWeapons(GuildSaveData save)
    {
        if (save?.Armory == null) return 0;
        ItemDatabase.LoadAll();
        int granted = 0;
        foreach (var c in save.Companions)
        {
            if (c == null || !c.IsRecruited || c.IsPermadead || c.StartingWeaponGranted)
                continue;
            if (string.IsNullOrEmpty(c.StartingWeaponId))
                continue;
            var def = ItemDatabase.Get(c.StartingWeaponId);
            if (def == null)
            {
                GD.PushWarning($"[Roster] {c.Name} names starting weapon '{c.StartingWeaponId}', which is not in Data/Items.");
                c.StartingWeaponGranted = true;   // do not warn every load
                continue;
            }
            var loadout = save.Armory.GetLoadout(c.Id);
            if (!string.IsNullOrEmpty(loadout.WeaponInstanceId))
            {
                c.StartingWeaponGranted = true;   // the player already chose; keep it
                continue;
            }
            var inst = ItemInstance.FromDefinition(def);
            save.Armory.AddItem(inst);
            save.Armory.Equip(c.Id, inst.InstanceId);
            c.StartingWeaponGranted = true;
            granted++;
            GD.Print($"[Roster] {c.Name} arrives with {def.Name} ({def.WeaponClass}).");
        }
        if (granted > 0)
            SaveManager.MarkDirty();
        return granted;
    }

    /// <summary>
    /// Get all recruited companions from the active save.
    /// </summary>
    public static List<Companion> GetRecruited()
    {
        var save = SaveManager.ActiveSave;
        if (save == null) return new List<Companion>();
        return save.Companions
            .Where(c => c.IsRecruited && !c.IsPermadead)
            .ToList();
    }

    /// <summary>
    /// Get companions currently in the active party (chosen for next run).
    /// </summary>
    /// <summary>Debug-only party override set by CombatDebugLauncher. When non-null,
    /// GetActiveParty returns this synthetic list so a standalone fight can field
    /// arbitrary companions. Cleared on return to campus.</summary>
    public static List<Companion> DebugPartyOverride = null;

    /// <summary>The ids of whoever is ACTUALLY out on the current run.
    ///
    /// <para>Before the force split there was one answer and
    /// ActivePartyCompanionIds was it. Now a run can be a FIELD PARTY dive, and
    /// five separate systems resolve "who was on the expedition" for casualty
    /// rolls, loyalty, perks, combat spawns and negotiation tokens. Every one of
    /// them read the castle roster, so a field party that got wiped would have
    /// injured the crew instead, and a fight during a dive would have spawned
    /// the people who stayed home. One accessor, so the next system to ask the
    /// question cannot get a different answer.</para>
    ///
    /// <para>Gated on PlayerSession.ExpeditionRunKind, which is Field ONLY inside
    /// the expedition scene: StrategicView._Ready puts it back to Castle, so the
    /// campus and the strategic map always see the ordinary party. Deliberately
    /// NOT gated on IsOnExpedition as well, because the extraction sequence
    /// clears that flag before the casualty rolls run.</para></summary>
    public static List<string> RunRosterIds(GuildSaveData save)
    {
        if (save == null)
        {
            return new List<string>();
        }

        // The finale (docs/convergence_finale_v3_siege.md, section 3): whoever is posted
        // where the fight in progress is fought. Null outside a finale fight, and for a
        // place the posting screen never wrote.
        List<string> posted = save.Cycle?.Convergence?.PostedNow();
        if (posted != null)
        {
            return posted;
        }

        if (PlayerSession.ExpeditionRunKind == ExpeditionRunKind.Field
            && save.Cycle?.FieldParties != null)
        {
            string wanted = string.IsNullOrEmpty(PlayerSession.ExpeditionFieldPartyId)
                ? ExpeditionAnchors.PrimaryFieldPartyId
                : PlayerSession.ExpeditionFieldPartyId;
            foreach (var p in save.Cycle.FieldParties)
            {
                if (p != null && p.Id == wanted && p.MemberCompanionIds != null)
                {
                    return p.MemberCompanionIds;
                }
            }
        }

        return save.ActivePartyCompanionIds ?? new List<string>();
    }

    public static List<Companion> GetActiveParty()
    {
        if (DebugPartyOverride != null) return DebugPartyOverride;
        var save = SaveManager.ActiveSave;
        if (save == null) return new List<Companion>();
        // K2 (§5b): injured companions are excluded from all three demands.
        // They cannot be fielded (this filter also covers negotiation tokens
        // and combat spawns, which all read the party through here).
        // K2.5: mid-expedition, a companion stabilized at 0 (downed in a won
        // fight) is out for the REST of the expedition.
        // Expedition v2: whoever is OUT, which on a field dive is the party and
        // not the crew. Combat spawns and negotiation tokens both read the party
        // through here, so getting this wrong would put the people who stayed at
        // the castle into a fight the field party started.
        var roster = RunRosterIds(save);
        return save.Companions
            .Where(c => roster.Contains(c.Id) && !c.IsPermadead && !c.IsInjured
                        && !(PlayerSession.IsOnExpedition && c.ExpeditionHP == 0))
            .ToList();
    }

    /// <summary>[Exploration reward] Make a companion available AND recruited
    /// for this timeline, free of the gold cost. They were *found*, not bought.
    /// No-op (returns null) if unknown, dead, or already recruited. Returns the
    /// recruited companion's name on success.</summary>
    public static string GrantFromEncounter(string companionId)
    {
        var save = SaveManager.ActiveSave;
        if (save == null || string.IsNullOrEmpty(companionId)) return null;

        var c = save.Companions.FirstOrDefault(x => x.Id == companionId);
        if (c == null || c.IsPermadead || c.IsRecruited || c.HasLeftGuild) return null;

        c.IsAvailable = true;
        c.IsRecruited = true;
        EnsureStartingWeapons(save);   // D5: found companions arrive armed too
        ChronicleScheduler.RaiseCompanionJoin(c.Id);   // C1: on_companion_join
        SaveManager.MarkDirty();
        GD.Print($"[Companion] {c.Name} recruited via exploration.");
        return c.Name;
    }

    /// <summary>The castle's helmsman: the one companion every timeline starts
    /// with. Stoic, so best-in-slot at the Helm (CrewStations), and the crew that
    /// holds the walls in a castle defence until the wizard arrives.</summary>
    public const string StartingDriverId = "brannoc_helm";
    private const string DriverSeededFlag = "starting_driver_seeded";

    /// <summary>Grant the starting driver once per cycle: recruited, free, and in
    /// the active party. Flag-gated on the cycle so benching him later sticks.
    /// Companions live on the CycleState, so this runs again for every new
    /// timeline. A driver who died in a past timeline is a new man in the next:
    /// the roster is rebuilt from templates when the cycle is unmade.</summary>
    public static void EnsureStartingDriver(GuildSaveData save)
    {
        if (save?.Cycle == null || save.Companions == null) return;
        if (save.HasFlag(DriverSeededFlag)) return;

        var c = save.Companions.FirstOrDefault(x => x.Id == StartingDriverId);
        if (c == null)
        {
            GD.PushWarning($"[Companion] Starting driver '{StartingDriverId}' is not in the roster; no template?");
            return;
        }

        c.IsAvailable = true;
        c.IsRecruited = true;
        if (!c.IsPermadead && !save.ActivePartyCompanionIds.Contains(c.Id)
            && save.ActivePartyCompanionIds.Count < save.MaxPartySize)
        {
            save.ActivePartyCompanionIds.Add(c.Id);
            c.Posting = CompanionPosting.Crew;
            c.FieldPartyId = "";
        }

        save.Cycle.SetFlag(DriverSeededFlag);
        SaveManager.MarkDirty();
        GD.Print($"[Companion] {c.Name} takes the Helm: starting driver seeded for cycle {save.Cycle.CycleNumber}.");
    }

    public static bool TryRecruit(string companionId)
    {
        var save = SaveManager.ActiveSave;
        if (save == null) return false;

        var c = save.Companions.FirstOrDefault(x => x.Id == companionId);
        if (c == null || c.IsRecruited || !c.IsAvailable || c.IsPermadead || c.HasLeftGuild)
            return false;

        if (save.Gold < c.RecruitmentCost) return false;

        save.Gold -= c.RecruitmentCost;
        c.IsRecruited = true;
        EnsureStartingWeapons(save);   // D5: the weapon arrives with the person
        ChronicleScheduler.RaiseCompanionJoin(c.Id);   // C1: on_companion_join
        SaveManager.Save();
        GD.Print($"Recruited {c.Name} for {c.RecruitmentCost} gold.");
        return true;
    }

    /// <summary>Put someone on the castle crew. Refuses anyone standing with a field
    /// party or a detachment: Companion.Posting is the source of truth for where they
    /// are, so they have to be taken off that force first (the Forces screen does).</summary>
    public static bool TryAddToParty(string companionId)
    {
        var save = SaveManager.ActiveSave;
        if (save == null) return false;

        var c = save.Companions.FirstOrDefault(x => x.Id == companionId);
        if (c == null || !c.IsRecruited || c.IsPermadead) return false;
        if (c.Posting == CompanionPosting.Field) return false;

        // Envoys are afield, derived from CouncilState.ActiveMissions
        // (single-source; never a flag on Companion).
        if (CouncilQueries.IsOnMission(companionId)) return false;

        // Envoys imprisoned after a Scandal spiral are held until rescued,
        // derived from CouncilState.Imprisoned, same single-source discipline.
        if (CouncilQueries.IsImprisoned(companionId)) return false;

        // Cache overseers are posted afield, derived from
        // WorldPoi.OverseerCompanionId (SupplyCacheSystem), never a flag.
        if (SupplyCacheSystem.IsOverseer(companionId)) return false;

        if (save.ActivePartyCompanionIds.Contains(companionId)) return false;
        if (save.ActivePartyCompanionIds.Count >= save.MaxPartySize) return false;

        save.ActivePartyCompanionIds.Add(companionId);
        c.Posting = CompanionPosting.Crew;
        c.FieldPartyId = "";
        SaveManager.Save();
        return true;
    }

    /// <summary>A companion leaves the guild for the rest of this timeline: alive, off every
    /// force and errand, their equipment back in the stores, and not for hire again. Safe to
    /// call twice. The caller saves.</summary>
    public static void LeaveGuild(GuildSaveData save, string companionId)
    {
        var c = save?.Companions?.FirstOrDefault(x => x != null && x.Id == companionId);
        if (c == null || c.HasLeftGuild) return;

        c.HasLeftGuild = true;
        c.IsRecruited = false;
        c.IsAvailable = false;
        c.Posting = CompanionPosting.Campus;
        c.FieldPartyId = "";
        save.ActivePartyCompanionIds.Remove(c.Id);
        ExpeditionAnchors.ReconcilePostings(save.Cycle);
        save.Cycle.Council?.ActiveMissions?.RemoveAll(m => m.CompanionId == c.Id);
        foreach (var poi in save.Cycle.World?.Pois ?? new List<WorldPoi>())
        {
            if (poi != null && poi.OverseerCompanionId == c.Id)
            {
                poi.OverseerCompanionId = "";
            }
        }

        if (save.Armory != null)
        {
            foreach (EquipmentSlot slot in System.Enum.GetValues<EquipmentSlot>())
            {
                save.Armory.Unequip(c.Id, slot);
            }
            save.Armory.UnequipSecondWeapon(c.Id);
            foreach (var item in save.Armory.GetBelt(c.Id).ToList())
            {
                save.Armory.UnequipBelt(c.Id, item.InstanceId);
            }
        }
        SaveManager.MarkDirty();
        GD.Print($"[Companion] {c.Name} has left the guild.");
    }

    public static bool RemoveFromParty(string companionId)
    {
        var save = SaveManager.ActiveSave;
        if (save == null) return false;
        bool removed = save.ActivePartyCompanionIds.Remove(companionId);
        if (removed)
        {
            var c = save.Companions.FirstOrDefault(x => x.Id == companionId);
            if (c != null && c.Posting == CompanionPosting.Crew)
            {
                c.Posting = CompanionPosting.Campus;
            }
            SaveManager.Save();
        }
        return removed;
    }
}