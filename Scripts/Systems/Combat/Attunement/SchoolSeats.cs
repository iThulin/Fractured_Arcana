using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

// ============================================================
// SchoolSeats.cs
//
// Purpose:        The combat side of the school seats (campus_building_
//                 upgrades_design_v1 §8d). One entry point at combat
//                 start, one at victory, so CombatManager carries two
//                 calls rather than a seat's worth of rules. Seats land
//                 here one school at a time; the first is the Crucible
//                 of Storms (Elementalist, ruled 2026-09-29).
//
//                 Crucible of Storms:
//                   T1 Fronts           every Elementalist opens a fight
//                                       with 1 attunement in the timeline's
//                                       chosen element (CycleState.CrucibleFront)
//                   T2 Standing Weather attunement carries between fights of
//                                       one expedition at half, rounded down
//                   T3 Monoelement      bursts at 3; only one element holds
//                      or Confluence    the third different element cast in a
//                                       turn bursts for free
// Layer:          System (combat)
// Collaborators:  ElementalAttunement.cs (BurstAt, Monoelement, Confluence,
//                 GainCharge), Charters.cs (doctrine gate), CombatManager
//                 (the two calls), ExpeditionManager (clears the carry at
//                 a fresh expedition and when the sortie ends),
//                 CampusSeatPanel (sets the front).
// Notes:          The weather carry is runtime state, like the rest of an
//                 expedition's combat round-trip: quitting mid-expedition
//                 drops it, which costs one fight's head start at most.
// ============================================================

/// <summary>School seats in combat. Stateless apart from the weather carry.</summary>
public static class SchoolSeats
{
    public const string CrucibleId = "crucible_of_storms";
    public const string Monoelement = "monoelement";
    public const string Confluence = "confluence";

    public const string ManufactoryId = "grand_manufactory";
    public const string Casing = "casing";
    public const string Calibration = "calibration";
    public const string AssemblyLine = "assembly_line";
    public const string PrecisionEngine = "precision_engine";

    public const string ResonanceId = "resonance_house";
    public const string LongThread = "long_thread";
    public const string ChosenName = "chosen_name";

    public const string GroveId = "sacred_grove";
    public const string Husbandry = "husbandry";
    public const string WildHunt = "wild_hunt";

    public const string CommunionId = "house_of_communion";
    public const string Procession = "procession";
    public const string VigilForOne = "vigil_for_one";

    public const string HoursId = "hall_of_hours";
    public const string Vigil = "vigil";
    public const string Sequence = "sequence";
    public const string Watchfire = "watchfire";
    public const string PhaseEcho = "phase_echo";

    public const string TheoremId = "theorem_hall";
    public const string Precedent = "precedent";
    public const string Corollary = "corollary";

    public const string CollegiumId = "collegium";
    public const string VisitingFaculty = "visiting_faculty";
    public const string Practicum = "practicum";

    /// <summary>The seat a wizard of this school draws on in a fight, or "". The Crucible works on the
    /// attunement itself and the Collegium on the deck, so neither keeps a SeatState.</summary>
    public static string SeatOf(CardSchool school) => school switch
    {
        CardSchool.Tinker => ManufactoryId,
        CardSchool.Enchanter => ResonanceId,
        CardSchool.Druid => GroveId,
        CardSchool.Necromancer => CommunionId,
        CardSchool.Chronomancer => HoursId,
        CardSchool.Arcanist => TheoremId,
        _ => "",
    };

    private static readonly List<(string id, string label)> _tinkerChoices = new()
    {
        (Casing, "Casing: +2 HP"), (Calibration, "Calibration: +1 damage"),
    };
    private static readonly List<(string id, string label)> _hoursChoices = new()
    {
        (Vigil, "Vigil: a spell on the enemy's turn"), (Sequence, "Sequence: your second spell in a turn"),
    };

    /// <summary>What is chosen at a seat at home: the key each choice is kept under, and its label.</summary>
    public static List<(string key, string label)> PickersAt(GuildSaveData save, string seatId) => seatId switch
    {
        ManufactoryId or HoursId => new() { (seatId, "This timeline:") },
        TheoremId => new() { (seatId, "Marked card:") },
        CollegiumId => Charters.IsActive(save, CollegiumId, Practicum)
            ? new()
            {
                (Collegium.CardOut, "Leave at home:"), (Collegium.CardIn, "Take instead:"),
                (Collegium.StanceOut, "Practicum, set aside:"), (Collegium.StanceIn, "Practicum, use instead:"),
            }
            : new() { (Collegium.CardOut, "Leave at home:"), (Collegium.CardIn, "Take instead:") },
        _ => new(),
    };

    /// <summary>What a choice can be set to, the first being what it starts on.</summary>
    public static List<(string id, string label)> ChoicesAt(GuildSaveData save, string key)
    {
        switch (key)
        {
            case ManufactoryId:
                return _tinkerChoices;
            case HoursId:
                return _hoursChoices;
            case TheoremId:
                return DeckChoices(save);
            default:
                var lent = Collegium.Options(save, key);
                lent.Insert(0, ("", "Nothing"));
                return lent;
        }
    }

    /// <summary>Every different card in the wizard's active deck, by name.</summary>
    private static List<(string id, string label)> DeckChoices(GuildSaveData save)
    {
        var deck = save?.Cycle?.PlayerDeck;
        return (deck?.Cards ?? new List<OwnedCard>())
            .Where(c => deck.ActiveDeckInstanceIds.Count == 0 || deck.ActiveDeckInstanceIds.Contains(c.InstanceId))
            .Select(c => c.BlueprintId).Distinct()
            .Select(id => (id, SignatureService.Name(CardDatabase.Blueprints.Find(b => b.Id == id))))
            .OrderBy(c => c.Item2, StringComparer.Ordinal).ToList();
    }

    public static string Choice(GuildSaveData save, string key)
    {
        var options = ChoicesAt(save, key);
        string kept = save?.Cycle?.SeatChoices?.GetValueOrDefault(key) ?? "";
        return options.Count == 0 ? "" : options.Exists(o => o.id == kept) ? kept : options[0].id;
    }

    public static void SetChoice(GuildSaveData save, string key, string choice)
    {
        if (save?.Cycle == null || !ChoicesAt(save, key).Exists(o => o.id == choice))
        {
            return;
        }
        save.Cycle.SeatChoices ??= new Dictionary<string, string>();
        save.Cycle.SeatChoices[key] = choice;
        SaveManager.MarkDirty();
    }

    /// <summary>What a wizard of this school has from their seat for one fight, or null without one.</summary>
    public static SeatState StateFor(GuildSaveData save, CardSchool school, string companionId)
    {
        string id = SeatOf(school);
        int tier = id == "" ? 0 : Tier(save, id);
        if (tier <= 0)
        {
            return null;
        }
        string doctrine = Charters.EntryFor(save, id)?.DoctrineId ?? "";
        // The marked card is in the wizard's deck. A companion uses its first signature spell, or any.
        string choice = id == TheoremId && companionId != "wizard"
            ? SignatureService.Slotted(save, companionId).FirstOrDefault() ?? ""
            : id is ManufactoryId or HoursId or TheoremId ? Choice(save, id) : "";
        return new SeatState
        {
            BuildingId = id, Tier = tier, Choice = choice,
            Doctrine = Charters.IsActive(save, id, doctrine) ? doctrine : "",
        };
    }

    /// <summary>Loadout key ("wizard" or companion id) → element → charges the
    /// next fight of this expedition opens with (Standing Weather).</summary>
    private static readonly Dictionary<string, Dictionary<ElementTag, int>> _weatherCarry = new();

    // ── Reads ────────────────────────────────────────────────────────────

    /// <summary>A seat's tier, 0 when unbuilt or unsited.</summary>
    public static int Tier(GuildSaveData save, string buildingId)
        => CampusBuildings.WorkingTier(save, buildingId);

    /// <summary>The timeline's front as an element, or null for none.</summary>
    public static ElementTag? Front(GuildSaveData save)
    {
        string f = save?.Cycle?.CrucibleFront;
        if (string.IsNullOrEmpty(f))
        {
            return null;
        }
        return Enum.TryParse<ElementTag>(f, true, out var e) ? e : (ElementTag?)null;
    }

    /// <summary>A blighted Crucible (campus corruption, §11c) no longer takes
    /// orders: the storm picks its own front each moon, but hits twice as hard.</summary>
    public const int BlightedFrontCharges = 2;

    private static readonly ElementTag[] FrontElements =
        { ElementTag.Fire, ElementTag.Ice, ElementTag.Storm, ElementTag.Earth };

    public static bool IsWildStorm(GuildSaveData save) => CampusBlight.IsBlighted(save, CrucibleId);

    /// <summary>This moon's wild front: seeded by the world and the moon, so it
    /// holds for the whole moon and a reload cannot reroll it.</summary>
    public static ElementTag WildFront(GuildSaveData save)
    {
        int lunation = save?.Cycle?.Calendar?.CurrentLunation ?? 1;
        int seed = unchecked((save?.Cycle?.WorldSeed ?? 0) * 397 ^ lunation * 7919);
        return FrontElements[(int)((uint)seed % (uint)FrontElements.Length)];
    }

    /// <summary>Set (or clear, with null) the timeline's front.</summary>
    public static void SetFront(GuildSaveData save, ElementTag? front)
    {
        if (save?.Cycle == null)
        {
            return;
        }
        save.Cycle.CrucibleFront = front.HasValue ? front.Value.ToString() : "";
        SaveManager.MarkDirty();
    }

    // ── Combat hooks ─────────────────────────────────────────────────────

    /// <summary>Combat start, after every unit's attunement is initialised.
    /// <paramref name="keyFor"/> maps a unit to its loadout key.</summary>
    public static void ApplyCombatStart(IEnumerable<Unit> units, Func<Unit, string> keyFor)
    {
        var save = SaveManager.ActiveSave;
        foreach (var u in units ?? Array.Empty<Unit>())
        {
            if (u != null)
            {
                u.Seat = u.Attunement == null ? null : StateFor(save, u.School, u.CompanionId);
            }
        }
        int crucible = Tier(save, CrucibleId);
        if (units == null || crucible <= 0)
        {
            return;
        }
        bool mono = Charters.IsActive(save, CrucibleId, Monoelement);
        bool confluence = Charters.IsActive(save, CrucibleId, Confluence);
        var front = Front(save);
        int frontCharges = 1;
        if (IsWildStorm(save))
        {
            front = WildFront(save);
            frontCharges = BlightedFrontCharges;
        }

        foreach (var u in units)
        {
            if (u?.Attunement is not ElementalAttunement att)
            {
                continue;
            }
            att.Monoelement = mono;
            att.BurstAt = mono ? 3 : ElementalAttunement.BurstThreshold;
            att.Confluence = confluence;

            if (front.HasValue)
            {
                att.GainCharge(front.Value, frontCharges);
            }

            if (crucible >= 2 && _weatherCarry.TryGetValue(keyFor(u), out var carry))
            {
                foreach (var kv in carry)
                {
                    if (kv.Value > 0)
                    {
                        att.GainCharge(kv.Key, kv.Value);
                    }
                }
            }
            GD.Print($"[Crucible] {u.Name}: front {(front.HasValue ? front.Value.ToString() : "none")}, "
                     + $"mono {mono}, confluence {confluence}.");
        }
        // The carry is spent by the fight that opens with it; only a win
        // (RecordVictory) writes the next one. A loss or a retreat carries nothing.
        _weatherCarry.Clear();
    }

    /// <summary>Victory: record what each Elementalist's weather carries into the
    /// next fight of this expedition (Standing Weather, T2).</summary>
    public static void RecordVictory(IEnumerable<Unit> units, Func<Unit, string> keyFor)
    {
        var save = SaveManager.ActiveSave;
        _weatherCarry.Clear();
        if (units == null || Tier(save, CrucibleId) < 2)
        {
            return;
        }
        foreach (var u in units)
        {
            if (u?.Attunement is not ElementalAttunement att || !u.Stats.IsAlive)
            {
                continue;
            }
            var carry = new Dictionary<ElementTag, int>();
            foreach (var kv in att.Charges)
            {
                if (kv.Value / 2 > 0)
                {
                    carry[kv.Key] = kv.Value / 2;
                }
            }
            if (carry.Count > 0)
            {
                _weatherCarry[keyFor(u)] = carry;
            }
        }
    }

    /// <summary>The expedition's weather ends: a fresh start, or the sortie over.</summary>
    public static void ClearWeatherCarry() => _weatherCarry.Clear();

    /// <summary>The carried attunement as text for SortieDetail.WeatherAttunement, "" when none is carried.</summary>
    public static string FreezeWeatherCarry() =>
        _weatherCarry.Count == 0 ? "" : System.Text.Json.JsonSerializer.Serialize(_weatherCarry, SaveManager.JsonOptions);

    public static void ThawWeatherCarry(string text)
    {
        _weatherCarry.Clear();
        if (string.IsNullOrEmpty(text))
            return;
        foreach (var kv in System.Text.Json.JsonSerializer
                     .Deserialize<Dictionary<string, Dictionary<ElementTag, int>>>(text, SaveManager.JsonOptions))
            _weatherCarry[kv.Key] = kv.Value;
    }
}
