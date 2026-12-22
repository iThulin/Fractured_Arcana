#if DEBUG
using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

// ============================================================
// HeadlessGuild.cs
//
// Purpose:        Choose recruits and gear for the next expedition.
// Layer:          Debug tools
// Collaborators:  ForcesScreen, ArmoryData, HiringHallService
// See:            docs/headless_combat_v1.md
// ============================================================

internal static partial class HeadlessCombat
{
    private static readonly List<object> _decisions = new();
    private static readonly List<string> _recruits = new();
    private static readonly HashSet<string> _deployed = new();
    private static QuestSnapshot _quests;
    internal static bool VisitedCity { get; set; }
    internal static bool VisitedStory { get; set; }
    internal static bool Recruiting => Case.Expedition.Recruitment != "off" &&
        _recruits.Count < Case.Expedition.MaxRecruits;

    internal static void Decision(string kind, string target, string detail, int gold = 0, int materials = 0)
    {
        GuildSaveData save = SaveManager.ActiveSave;
        _decisions.Add(new
        {
            trip = _trip, day = save.Cycle.Calendar.AbsoluteDay, companion = Ally.Id,
            kind, target, detail, gold, materials, treasury = save.Gold, stock = save.BuildMaterials
        });
    }

    private static CampusScreen StartGuildDecisions(Node host, GuildSaveData save, ExpeditionOptions options)
    {
        if (options.Quests == "off" && options.Campus == "off")
            return null;
        var campus = new CampusScreen { ProcessMode = Node.ProcessModeEnum.Disabled, Visible = false };
        host.AddChild(campus);
        if (options.Quests != "off")
            _quests = QuestNotifier.Snapshot(save);
        return campus;
    }

    private static void PrepareDeparture(CampusScreen campus, GuildSaveData save, FieldParty party,
        ExpeditionOptions options)
    {
        VisitedCity = VisitedStory = false;
        if (Recruiting)
            Hire(save, null);
        if (Recruiting || options.Quests != "off")
            CityServicesHost.VisitKnownCity(save.Cycle, party, options);
        Companion next = _trip == 1 ? null : ChooseReplacement(save.Cycle, party, options);
        if (next != null)
        {
            string previous = Ally.Id;
            ForcesScreen.ChangeTestMember(save, party, Ally, next);
            Ally = next;
            Decision("change_party", next.Id, previous);
        }
        if (Ally.IsPermadead || Ally.IsInjured || !party.MemberCompanionIds.SequenceEqual(new[] { Ally.Id }))
            throw new InvalidOperationException("Selected companion unavailable at departure.");
        _deployed.Add(Ally.Id);
        campus?.PrepareTestVisit(save, options);
        if (options.Equipment != "off")
        {
            Equip(save.Armory, Ally, options.Equipment);
            Equip(save.Armory, null, options.Equipment);
        }
        TrackQuests(save);
        if (campus != null || options.Recruitment != "off" || options.Equipment != "off")
            SaveManager.Save();
    }

    private static void TrackQuests(GuildSaveData save)
    {
        if (_quests == null)
            return;
        QuestTracker.SyncCompletions(save);
        QuestSnapshot after = QuestNotifier.Snapshot(save);
        foreach (string entry in after.Events.Except(_quests.Events).OrderBy(e => e, StringComparer.Ordinal))
        {
            string[] parts = entry.Split(':', 2);
            Decision("quest_" + parts[0], parts[1], "");
        }
        _quests = after;
    }

    private static Companion ChooseReplacement(CycleState cycle, FieldParty party, ExpeditionOptions options)
    {
        bool casualty = Ally.IsPermadead || Ally.IsInjured;
        if (options.PartyPolicy == "fixed" || !casualty && options.PartyPolicy != "newest" ||
            _recruits.Count == 0 || !ForcesScreen.CanChangeTestMember(cycle, party))
            return null;
        List<Whereabout> roster = CompanionWhereabouts.Resolve(cycle);
        foreach (string id in _recruits.AsEnumerable().Reverse())
        {
            Whereabout who = roster.Find(w => w.Companion.Id == id);
            if (who != null && who.Station == Station.Campus && who.Able &&
                (casualty || !_deployed.Contains(id)))
                return who.Companion;
        }
        return null;
    }

    internal static void Hire(GuildSaveData save, WorldSettlement city)
    {
        CycleState cycle = save.Cycle;
        HiringHallState hall = city == null ? null : HiringHallService.GetOrRefresh(cycle, city);
        List<Companion> offers = hall?.Candidates ?? ForcesScreen.TestOffers(cycle);
        int Price(Companion c) => city == null ? c.RecruitmentCost : HiringHallService.HirePrice(cycle, city, c);
        bool diverse = Case.Expedition.Recruitment == "diverse";
        Companion pick = offers.Where(c => !c.IsPermadead && !c.IsRecruited &&
                Price(c) <= save.Gold - Case.Expedition.ReserveGold)
            .OrderBy(c => diverse && save.Companions.Any(a =>
                a.IsRecruited && !a.IsPermadead && a.UnitClass == c.UnitClass))
            .ThenBy(Price).ThenBy(c => c.Id, StringComparer.Ordinal).FirstOrDefault();
        if (pick == null)
        {
            if (city != null || offers.Count > 0)
                Decision("skip_hire", hall?.CityId ?? "offers", "No eligible hire within budget.");
            return;
        }
        int before = save.Gold;
        int price = Price(pick);
        bool hired = city == null ? CompanionRoster.TryRecruit(pick.Id)
            : HiringHallService.TryHire(cycle, city, hall, pick.Id) != null;
        if (!hired || before - save.Gold != price)
            throw new InvalidOperationException($"Hire failed or charged the wrong price for {pick.Id}.");
        NoteRecruit(pick.Id, hall?.CityId ?? "offers", -price);
    }

    internal static void NoteRecruit(string id, string source, int gold = 0)
    {
        if (string.IsNullOrEmpty(id) || _recruits.Contains(id) ||
            !SaveManager.ActiveSave.Companions.Any(c => c.Id == id && c.IsRecruited))
            return;
        _recruits.Add(id);
        Decision("recruit", id, source, gold);
    }

    private static string[] Loadout(ArmoryData armory, string id)
    {
        if (!armory.Loadouts.ContainsKey(id))
            return Array.Empty<string>();
        return armory.GetEquipped(id).Select(pair => pair.item.DefinitionId)
            .Concat(armory.GetBelt(id).Select(item => item.DefinitionId)).ToArray();
    }

    private static int GearScore(ItemInstance item, bool martial)
    {
        ItemDefinition def = item == null ? null : ItemDatabase.Get(item.DefinitionId);
        if (def == null || item.IsBlighted)
            return -1;
        ItemStatModifiers s = def.Stats;
        int stats = s == null ? 0 : s.MaxHP + 3 * s.Armor + 5 * s.BaseSpeed +
            (martial ? 4 * s.AttackDamage + 3 * s.AttackRange : 4 * s.SpellDamage + 3 * s.MaxMana);
        return stats + (ItemDatabase.ParsePassive(def) == ItemPassiveTag.None ? 0 : 2) +
            (def.IsStaff && !martial ? 3 : 0) + (martial && def.WeaponClassValue != WeaponClass.None ? 2 : 0);
    }

    private static void Equip(ArmoryData armory, Companion unit, string policy)
    {
        string id = unit?.Id ?? "wizard";
        bool martial = unit?.UnitClass is "Fighter" or "Ranger";
        bool Fits(ItemInstance item) => !item.IsBlighted && ForcesScreen.TestClassFits(unit, item.UnitClass)
            && ItemDatabase.Get(item.DefinitionId) != null;
        foreach (EquipmentSlot slot in Enum.GetValues<EquipmentSlot>())
        {
            string current = armory.GetLoadout(id).GetSlot(slot);
            ItemInstance old = string.IsNullOrEmpty(current) ? null : armory.GetInstance(current);
            if (old != null && policy == "fill")
                continue;
            ItemInstance pick = armory.GetUnequipped().Where(i => i.Slot == slot.ToString() && Fits(i))
                .OrderByDescending(i => GearScore(i, martial)).ThenBy(i => i.DefinitionId, StringComparer.Ordinal)
                .FirstOrDefault();
            if (pick == null || GearScore(pick, martial) <= GearScore(old, martial))
                continue;
            if (!armory.Equip(id, pick.InstanceId) || armory.GetLoadout(id).GetSlot(slot) != pick.InstanceId)
                throw new InvalidOperationException($"Could not equip {pick.DefinitionId} on {id}.");
            FirstLunation.Tick(FirstLunation.Equip);
            Decision("equip", id, $"{slot}: {pick.DefinitionId} (previous {old?.DefinitionId ?? "empty"})");
        }
        foreach (ItemInstance item in armory.GetUnequipped().Where(Fits)
            .Where(i => ItemDatabase.Get(i.DefinitionId).IsBeltItem)
            .OrderBy(i => i.DefinitionId, StringComparer.Ordinal))
        {
            if (armory.GetBelt(id).Count >= UnitLoadout.BeltSlots)
                break;
            if (!armory.EquipBelt(id, item.InstanceId))
                throw new InvalidOperationException($"Could not belt {item.DefinitionId} on {id}.");
            Decision("belt", id, item.DefinitionId);
        }
    }
}

public partial class ForcesScreen
{
    internal static List<Companion> TestOffers(CycleState cycle) => Offers(cycle);

    internal static bool TestClassFits(Companion unit, string itemClass) =>
        unit == null ? itemClass is "Wizard" or "Any" : ClassFits(unit, itemClass);

    internal static bool CanChangeTestMember(CycleState cycle, FieldParty party) =>
        PartyState(cycle, party) == "free" && !FieldPostings.IsDetachment(party);

    internal static void ChangeTestMember(GuildSaveData save, FieldParty party, Companion prior, Companion next)
    {
        LeaveCurrent(save.Cycle, save, prior);
        next.Posting = CompanionPosting.Field;
        next.FieldPartyId = party.Id;
        ExpeditionAnchors.ReconcilePostings(save.Cycle);
    }
}
#endif
