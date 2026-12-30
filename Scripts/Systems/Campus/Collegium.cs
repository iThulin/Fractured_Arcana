using System;
using System.Collections.Generic;
using System.Linq;

// ============================================================
// Collegium.cs
//
// Purpose:        The Adept's seat lends things for one expedition. One
//                 starter card is left at home and a card on offer goes
//                 in its place, in the deck of every Adept in the
//                 party. With the Practicum, one martial swaps a stance
//                 as well.
//                 A loan is only a note of ids. The deck is read
//                 through it when a fight is dealt, so nothing the
//                 guild owns ever changes, and there is no copy to
//                 upgrade, sell or keep.
// Layer:          Systems (campus)
// Collaborators:  SchoolSeats.cs (tier, doctrine and where the choices
//                 are kept), CycleState.SeatLoans (what each party left
//                 with), OffSchoolCards.cs (Visiting Faculty),
//                 ExpeditionManager.CampusProjects.cs (packs and
//                 returns), CombatManager.cs (deals the deck)
// See:            docs/eternal_academy_v1.md section 15
// ============================================================

/// <summary>What the Collegium offers and what a party took. Stateless.</summary>
public static class Collegium
{
    public const string CardOut = "collegium_out";
    public const string CardIn = "collegium_in";
    public const string StanceOut = "practicum_out";
    public const string StanceIn = "practicum_in";

    private static int Tier(GuildSaveData save) => SchoolSeats.Tier(save, SchoolSeats.CollegiumId);

    private static bool Practicum(GuildSaveData save)
        => Tier(save) >= 3 && Charters.IsActive(save, SchoolSeats.CollegiumId, SchoolSeats.Practicum);

    // ── What can be chosen ───────────────────────────────────────────────

    public static List<(string id, string label)> Options(GuildSaveData save, string key) => key switch
    {
        CardOut => Starters().Select(id => (id, NameOf(id))).ToList(),
        CardIn => Offer(save).Select(bp => (bp.Id, $"{SignatureService.Name(bp)} ({bp.Rarity}, {bp.School})")).ToList(),
        StanceOut => Practicum(save) ? StancesOut(save) : new(),
        StanceIn => Practicum(save) ? StancesIn(save) : new(),
        _ => new(),
    };

    private static List<string> Starters()
        => StarterDeckLoader.BuildStarterCards(CardSchool.Adept).Select(c => c.BlueprintId).Distinct().ToList();

    private static string NameOf(string blueprintId)
        => CardDatabase.Blueprints.Find(b => b.Id == blueprintId) is { } bp ? SignatureService.Name(bp) : blueprintId;

    /// <summary>The cards on offer until an expedition ends or the moon turns: two Commons, from tier 2
    /// an Uncommon too, and with Visiting Faculty a Common of an open school.</summary>
    public static List<CardBlueprint> Offer(GuildSaveData save)
    {
        int tier = Tier(save);
        if (tier <= 0)
        {
            return new List<CardBlueprint>();
        }
        var cycle = save.Cycle;
        var rng = new Random((int)GlyphCipher.Fnv1a32(
            $"collegium|{cycle.WorldSeed}|{cycle.CycleNumber}|{cycle.TotalRuns}|{cycle.Calendar?.CurrentLunation}"));
        var starters = Starters();
        var own = CardDatabase.DraftablePool(CardSchool.Adept, save).Where(bp => !starters.Contains(bp.Id))
            .OrderBy(bp => bp.Id, StringComparer.Ordinal).ToList();
        var offer = new List<CardBlueprint>();

        bool Draw(IEnumerable<CardBlueprint> from)
        {
            var left = from.Where(bp => offer.TrueForAll(o => o.Id != bp.Id)).ToList();
            if (left.Count == 0)
            {
                return false;
            }
            offer.Add(left[rng.Next(left.Count)]);
            return true;
        }

        var commons = own.Where(bp => bp.Rarity == CardRarity.Common).ToList();
        Draw(commons);
        Draw(commons);
        if (tier >= 2 && !Draw(own.Where(bp => bp.Rarity == CardRarity.Uncommon)))
        {
            Draw(commons);
        }
        if (tier >= 3 && Charters.IsActive(save, SchoolSeats.CollegiumId, SchoolSeats.VisitingFaculty))
        {
            var visiting = OffSchoolCards.OpenPools(save).SelectMany(pool => pool)
                .Where(bp => bp.Rarity == CardRarity.Common).Distinct().OrderBy(bp => bp.Id, StringComparer.Ordinal);
            if (!Draw(visiting))
            {
                Draw(commons);
            }
        }
        return offer;
    }

    private static List<(string id, string label)> StancesOut(GuildSaveData save)
        => (from c in save.Companions
            where c.IsRecruited && !c.IsPermadead && !c.HasLeftGuild && c.UnitClass is "Fighter" or "Ranger"
            from stance in Fielded(save, c)
            select ($"{c.Id}|{stance.Id}", $"{c.Name}: {stance.DisplayName}")).ToList();

    private static List<(string id, string label)> StancesIn(GuildSaveData save)
    {
        string[] from = SchoolSeats.Choice(save, StanceOut).Split('|');
        var c = from.Length == 2 ? save.Companions.Find(m => m.Id == from[0]) : null;
        if (c == null)
        {
            return new();
        }
        return StanceRegistry.All.Values
            .Where(s => s.FitsClass(ClassOf(c)) && !s.IsSignature && !c.TrainedStanceIds.Contains(s.Id))
            .OrderBy(s => s.DisplayName, StringComparer.Ordinal).Select(s => (s.Id, s.DisplayName)).ToList();
    }

    private static MartialClass ClassOf(Companion c)
        => c.UnitClass == "Fighter" ? MartialClass.Fighter : MartialClass.Ranger;

    private static IEnumerable<StanceDefinition> Fielded(GuildSaveData save, Companion c)
        => c.TrainedStanceIds.Select(StanceRegistry.Get).Where(s => s != null).Distinct().Take(save.MartialStanceSlots);

    // ── What a party took ────────────────────────────────────────────────

    /// <summary>A party sets out: it takes what is chosen now.</summary>
    public static void Pack(GuildSaveData save, string partyId)
    {
        save.Cycle.SeatLoans ??= new Dictionary<string, string>();
        save.Cycle.SeatLoans.Remove(partyId);
        string cardOut = SchoolSeats.Choice(save, CardOut), cardIn = SchoolSeats.Choice(save, CardIn);
        string stanceOut = SchoolSeats.Choice(save, StanceOut), stanceIn = SchoolSeats.Choice(save, StanceIn);
        bool card = cardOut != "" && cardIn != "", stance = stanceOut != "" && stanceIn != "";
        if (card || stance)
        {
            save.Cycle.SeatLoans[partyId] = (card ? $"{cardOut}|{cardIn}" : "|") + "|" + (stance ? $"{stanceOut}|{stanceIn}" : "||");
        }
    }

    /// <summary>The loan of the party that is fighting: card out, card in, companion, stance out, stance
    /// in. Null when it has none.</summary>
    private static string[] Current(GuildSaveData save)
    {
        if (!PlayerSession.IsOnExpedition || save?.Cycle?.SeatLoans == null)
        {
            return null;
        }
        string party = string.IsNullOrEmpty(PlayerSession.ExpeditionFieldPartyId)
            ? ExpeditionAnchors.PrimaryFieldPartyId : PlayerSession.ExpeditionFieldPartyId;
        string[] loan = save.Cycle.SeatLoans.GetValueOrDefault(party)?.Split('|');
        return loan?.Length == 5 ? loan : null;
    }

    /// <summary>Put the lent card in place of the one left at home. A deck without that starter keeps
    /// what it has.</summary>
    public static void Lend(GuildSaveData save, CardSchool school, List<Card> deck)
    {
        if (school != CardSchool.Adept || Current(save) is not { } loan || loan[1] == "")
        {
            return;
        }
        int at = deck.FindIndex(c => c.BlueprintId == loan[0]);
        var bp = CardDatabase.Blueprints.Find(b => b.Id == loan[1]);
        if (at < 0 || bp == null)
        {
            return;
        }
        deck[at] = CardDatabase.Instantiate(bp);
        deck[at].OnLoan = true;
    }

    /// <summary>The stances a martial fields, with the Practicum's in place of the one it left.</summary>
    public static List<string> Stances(GuildSaveData save, Companion companion)
    {
        var stances = new List<string>(companion.TrainedStanceIds);
        if (Current(save) is { } loan && loan[2] == companion.Id && loan[4] != "" && stances.IndexOf(loan[3]) is >= 0 and var at)
        {
            stances[at] = loan[4];
        }
        return stances;
    }
}
