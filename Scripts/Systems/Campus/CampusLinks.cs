using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

// ============================================================
// CampusLinks.cs
//
// Purpose:        Six pairs of campus places that can be connected, each
//                 for one small service a moon. A connection is bought
//                 once and kept from timeline to timeline. Two can be
//                 active at a time, and one that was used stays active
//                 until the next new moon, so they cannot be swapped
//                 through in one moon.
//
//                 Standing close together saves the fee for a pair that
//                 stands apart, and nothing else, so no layout is wrong.
// Layer:          System (campus)
// Collaborators:  CampusDevelopment.cs (Links, RemoteLinks, RefineMark),
//                 CycleState.cs (ActiveLinks, LinkMoons, GlassMoon,
//                 TreatedMartial), YearTurn.cs (clears the moons),
//                 CardCommissionService.cs, CardUpgradeScreen.cs,
//                 ScribesTower.cs, CampusLandmarkServices.cs,
//                 LeadService.cs, CampusLinkSection.cs (the buttons)
// See:            docs/eternal_academy_v1.md section 16
// ============================================================

/// <summary>Connections between campus places (see the file header). Stateless.</summary>
public static class CampusLinks
{
    public const string Folios = "folios";
    public const string Glass = "glass";
    public const string Trade = "trade";
    public const string Ward = "ward";
    public const string Lenses = "lenses";
    public const string Pattern = "pattern";

    public const int CostGold = 40;
    public const int CostMaterials = 25;
    public const int ApartGold = 30;
    public const int MostActive = 2;
    private const int NeedTier = 2;

    public const int UpgradeOff = 5;
    public const int GlassPercentOff = 25;
    public const int TradeGold = 60;
    public const int TradeMaterials = 35;
    private const string LeadSource = "campus_lenses";
    private const string Waiting = "wait|";
    private const string Ready = "ready|";

    /// <summary>A pair: the two places, a building or a landmark each, and what the connection does.</summary>
    public sealed record Def(string Id, string A, string B, string Effect);

    public static readonly Def[] All =
    {
        new(Folios, "arcane_library", "scriptorum", $"Choose a commission. When it arrives, that card's first upgrade costs {UpgradeOff} fewer splinters. It counts for one card. Choosing another replaces it."),
        new(Glass, "scribes_tower", "enchanters_workshop", $"If you own an item with an enchant that acts in fights, the next spellglass you seal this moon costs {GlassPercentOff}% less gold."),
        new(Trade, "embassy", "courier_station", $"If you have a contact at a friendly court, trade {TradeGold} gold for {TradeMaterials} materials. The gold must be gold that can pay for construction. The materials can pay for it too."),
        new(Ward, "training_grounds", CampusLandmarkServices.Infirmary, "In a moon when the Infirmary has treated a fighter or a ranger, another injured companion recovers 1 moon sooner."),
        new(Lenses, "scrying_chambers", CampusLandmarkServices.Observatory, "Name a faction you have beaten an enemy of. The nearest undiscovered fight in its realm is marked on your map with a ring."),
        new(Pattern, CampusLandmarkServices.Gatehouse, "teleport_sigil", "Choose a court. It forgets 1 part of the Teleport Sigil's pattern. This does not stop an attack that is already waiting."),
    };

    public static Def Get(string id) => Array.Find(All, d => d.Id == id);

    public static string NameOf(string end)
        => CampusLandmarkRegistry.Get(end)?.DisplayName ?? BuildingDatabase.GetTemplate(end)?.Name ?? end;

    public static string PairName(Def d) => $"{NameOf(d.A)} and {NameOf(d.B)}";

    private static int Moon(GuildSaveData save) => save.Cycle.Calendar?.CurrentLunation ?? 1;

    // ── The two ends ─────────────────────────────────────────────────────

    /// <summary>The ground an end stands on, its anchor first. Empty for a building that stands nowhere.</summary>
    public static List<Vector2I> Ground(GuildSaveData save, string end)
    {
        if (CampusLandmarkRegistry.Get(end) is { } lm)
        {
            return new List<Vector2I> { new(lm.Q, lm.R) };
        }
        var b = CampusBuildings.Find(save, end);
        if (b == null || !b.IsPlaced)
        {
            return new List<Vector2I>();
        }
        var anchor = new Vector2I(b.Q, b.R);
        var hexes = CampusGridManager.GetFootprintHexes(BuildingDatabase.GetTemplate(end), anchor, b.Rotation);
        hexes.Remove(anchor);
        hexes.Insert(0, anchor);
        return hexes;
    }

    /// <summary>Any of their hexes touch, or both stand in one unlocked district.</summary>
    public static bool Near(GuildSaveData save, Def d) => Near(save, Ground(save, d.A), Ground(save, d.B));

    private static bool Near(GuildSaveData save, List<Vector2I> a, List<Vector2I> b)
    {
        if (a.Count == 0 || b.Count == 0)
        {
            return false;
        }
        if (a.Exists(x => b.Exists(y => Apart(x, y) <= 1)))
        {
            return true;
        }
        foreach (var district in save?.Ledger?.CampusMap?.Districts ?? new List<CampusDistrict>())
        {
            if (district == null || !district.Unlocked)
            {
                continue;
            }
            var (cq, cr) = CampusMapSaveData.DistrictCentre(district.Q, district.R);
            var tiles = CampusMapSaveData.FlowerTiles(cq, cr);
            if (tiles.Contains((a[0].X, a[0].Y)) && tiles.Contains((b[0].X, b[0].Y)))
            {
                return true;
            }
        }
        return false;
    }

    private static int Apart(Vector2I a, Vector2I b)
    {
        int dq = a.X - b.X;
        int dr = a.Y - b.Y;
        return (Math.Abs(dq) + Math.Abs(dr) + Math.Abs(dq + dr)) / 2;
    }

    /// <summary>What a move would do to the pairs this building is in: which come into range and which leave it.</summary>
    public static List<string> MoveLines(GuildSaveData save, string buildingId, Vector2I anchor, int rotation)
    {
        var lines = new List<string>();
        var there = CampusGridManager.GetFootprintHexes(BuildingDatabase.GetTemplate(buildingId), anchor, rotation);
        there.Remove(anchor);
        there.Insert(0, anchor);
        foreach (var d in All)
        {
            if (d.A != buildingId && d.B != buildingId)
            {
                continue;
            }
            string other = d.A == buildingId ? d.B : d.A;
            var otherGround = Ground(save, other);
            if (otherGround.Count == 0)
            {
                continue;
            }
            bool before = Near(save, d);
            bool after = Near(save, there, otherGround);
            bool paid = save.Ledger.Campus.RemoteLinks?.Contains(d.Id) == true;
            string fee = paid ? " Its distance is already paid for." : $" Connecting them there costs {ApartGold} more gold, once.";
            lines.Add(after ? $"{NameOf(other)}: {(before ? "stays" : "comes")} in range."
                            : $"{NameOf(other)}: {(before ? "goes" : "stays")} out of range.{fee}");
        }
        return lines;
    }

    /// <summary>What one end still needs, or null.</summary>
    private static string EndMissing(GuildSaveData save, string end)
    {
        if (CampusLandmarkRegistry.Get(end) != null)
        {
            return CampusLandmarkServices.Open(save, end) ? null : $"{NameOf(end)} has to be restored.";
        }
        return CampusBuildings.WorkingTier(save, end) >= NeedTier ? null : $"{NameOf(end)} has to work at tier {NeedTier}.";
    }

    private static bool Fouled(GuildSaveData save, string end)
    {
        if (CampusLandmarkRegistry.Get(end) is { } lm)
        {
            return save.Ledger.CampusMap?.Tiles?.Exists(t => t.Q == lm.Q && t.R == lm.R && t.Corruption >= 2) == true;
        }
        return CampusBlight.IsBlighted(save, end);
    }

    // ── Building a connection ────────────────────────────────────────────

    public static bool IsBuilt(GuildSaveData save, string id) => save?.Ledger?.Campus?.Links?.Contains(id) == true;

    private static bool ApartPaid(GuildSaveData save, string id) => save.Ledger.Campus.RemoteLinks?.Contains(id) == true;

    /// <summary>What connecting the pair costs now. Zero gold and materials once it is built and in range.</summary>
    public static (int gold, int materials) Cost(GuildSaveData save, Def d)
    {
        int apart = Near(save, d) || ApartPaid(save, d.Id) ? 0 : ApartGold;
        return IsBuilt(save, d.Id) ? (apart, 0) : (CostGold + apart, CostMaterials);
    }

    /// <summary>Why the pair cannot be connected, or brought back into use across a distance, or null.</summary>
    public static string CannotBuildReason(GuildSaveData save, Def d)
    {
        if (save?.Cycle == null || d == null)
        {
            return "No save.";
        }
        if ((EndMissing(save, d.A) ?? EndMissing(save, d.B)) is { } missing)
        {
            return missing;
        }
        var (gold, materials) = Cost(save, d);
        return gold + materials == 0 ? "Already connected." : CampusFunds.CannotSpendReason(save, gold, materials);
    }

    /// <summary>Pay for the connection, or for the distance after a move. Returns what to say, or null.</summary>
    public static string Build(GuildSaveData save, string id)
    {
        var d = Get(id);
        if (CannotBuildReason(save, d) != null)
        {
            return null;
        }
        bool apart = !Near(save, d) && !ApartPaid(save, id);
        var (gold, materials) = Cost(save, d);
        if (!CampusFunds.SpendCapital(save, gold, materials))
        {
            return null;
        }
        var campus = save.Ledger.Campus;
        if (apart)
        {
            (campus.RemoteLinks ??= new List<string>()).Add(id);
        }
        if (!IsBuilt(save, id))
        {
            (campus.Links ??= new List<string>()).Add(id);
        }
        SaveManager.MarkDirty();
        return $"{PairName(d)} are connected.";
    }

    // ── Choosing two ─────────────────────────────────────────────────────

    public static bool IsActive(GuildSaveData save, string id) => IsBuilt(save, id) && save.Cycle?.ActiveLinks?.Contains(id) == true;

    /// <summary>Used since the last new moon.</summary>
    public static bool Used(GuildSaveData save, string id)
        => save.Cycle.LinkMoons != null && save.Cycle.LinkMoons.TryGetValue(id, out int moon) && moon == Moon(save);

    /// <summary>Why this connection does nothing now, or null: an end that does not work, fouled ground, or
    /// a distance not paid for.</summary>
    public static string AsleepReason(GuildSaveData save, Def d)
    {
        if ((EndMissing(save, d.A) ?? EndMissing(save, d.B)) is { } missing)
        {
            return missing;
        }
        foreach (string end in new[] { d.A, d.B })
        {
            if (Fouled(save, end))
            {
                return $"The ground under {NameOf(end)} is corrupted. Cleanse it first.";
            }
        }
        return Near(save, d) || ApartPaid(save, d.Id) ? null : $"They stand too far apart. Pay {ApartGold} gold once, or move them closer.";
    }

    /// <summary>Why the connection cannot be made active, or let go, or null.</summary>
    public static string CannotSwitchReason(GuildSaveData save, string id)
    {
        if (!IsBuilt(save, id))
        {
            return "It is not connected.";
        }
        if (IsActive(save, id))
        {
            return Used(save, id) ? "It was used this moon. It stays active until the next new moon." : null;
        }
        return All.Count(d => IsActive(save, d.Id)) >= MostActive ? $"{MostActive} connections are active already. Stop one first." : null;
    }

    public static bool Switch(GuildSaveData save, string id)
    {
        if (CannotSwitchReason(save, id) != null)
        {
            return false;
        }
        var active = save.Cycle.ActiveLinks ??= new List<string>();
        if (!active.Remove(id))
        {
            active.Add(id);
        }
        SaveManager.MarkDirty();
        return true;
    }

    // ── Using one ────────────────────────────────────────────────────────

    /// <summary>What a connection can be used on now, as (id, label). One entry with an empty id for those
    /// that need no choice.</summary>
    public static List<(string id, string label)> Choices(GuildSaveData save, string id)
    {
        var none = new List<(string, string)>();
        if (save?.Cycle == null)
        {
            return none;
        }
        return id switch
        {
            Folios => (save.Ledger.CardCommissions ?? new List<CardCommission>()).Where(c => c != null)
                .Select(c => (c.BlueprintId, CardName(c.BlueprintId))).ToList(),
            Ward => CampusLandmarkServices.Patients(save).Where(c => c.Id != save.Cycle.TreatedMartial)
                .Select(c => (c.Id, $"{c.Name} ({c.InjuredLunationsRemaining} left)")).ToList(),
            Lenses => CampusLandmarkServices.Recorded(save).Where(f => NearestFight(save, f) >= 0)
                .Select(f => (f, CampusLandmarkServices.FactionName(f))).ToList(),
            Pattern => (save.Cycle.PortalKnowledge ?? new Dictionary<string, int>())
                .Where(k => k.Value > 0 && k.Key != save.Cycle.PendingPortalStrikeKingdomId && save.Cycle.Kingdoms?.ContainsKey(k.Key) == true)
                .OrderByDescending(k => k.Value).ThenBy(k => k.Key, StringComparer.Ordinal)
                .Select(k => (k.Key, $"{save.Cycle.Kingdoms[k.Key].DisplayName} (knows {k.Value} of {TeleportSigil.KnowledgeToStrike})")).ToList(),
            _ => new List<(string, string)> { ("", "") },
        };
    }

    /// <summary>Why the connection cannot be used now, or null. Says what is missing, so a use is never
    /// spent on nothing.</summary>
    public static string CannotUseReason(GuildSaveData save, string id)
    {
        var d = Get(id);
        if (d == null || save?.Cycle == null || !IsBuilt(save, id))
        {
            return "It is not connected.";
        }
        if (!IsActive(save, id))
        {
            return "It is not active.";
        }
        if (AsleepReason(save, d) is { } asleep)
        {
            return asleep;
        }
        if (Used(save, id))
        {
            return "Already used this moon.";
        }
        bool any = Choices(save, id).Count > 0;
        return id switch
        {
            Folios when save.Ledger.Campus.RefineMark?.StartsWith(Waiting, StringComparison.Ordinal) == true => $"{CardName(MarkedCard(save))} is already chosen. Wait for it to arrive.",
            Folios when !any => "You have no commission in progress.",
            Glass when !OwnsScriptedItem(save) => "You own no item with an enchant that acts in fights.",
            Trade when !FriendlyContact(save) => "You have no contact at a friendly court.",
            Trade => CampusFunds.CannotSpendReason(save, TradeGold, 0),
            Ward when save.Cycle.TreatedMartial == "" || save.Cycle.InfirmaryMoon != Moon(save) => "The Infirmary has not treated a fighter or a ranger this moon.",
            Ward when !any => "Nobody else is injured.",
            Lenses when !any => "There is no undiscovered fight left in the realm of any faction on record.",
            Pattern when !any => "No court knows any part of the pattern, apart from one whose attack is already waiting.",
            _ => null,
        };
    }

    /// <summary>Use the connection, once a moon. Returns what to say, or null with nothing spent.</summary>
    public static string Use(GuildSaveData save, string id, string choice)
    {
        if (CannotUseReason(save, id) != null || !Choices(save, id).Exists(c => c.id == choice))
        {
            return null;
        }
        string line = id switch
        {
            Folios => MarkCommission(save, choice),
            Glass => MarkGlass(save),
            Trade => TradeNow(save),
            Ward => Hasten(save, choice),
            Lenses => MarkFight(save, choice),
            Pattern => Forget(save, choice),
            _ => null,
        };
        if (line != null)
        {
            (save.Cycle.LinkMoons ??= new Dictionary<string, int>())[id] = Moon(save);
            SaveManager.MarkDirty();
        }
        return line;
    }

    // ── Library and Scriptorum ───────────────────────────────────────────

    private static string CardName(string blueprintId)
        => CardDatabase.Blueprints.Find(b => b.Id == blueprintId)?.Prebuilt?.CardName ?? blueprintId;

    private static string MarkedCard(GuildSaveData save)
    {
        string mark = save?.Ledger?.Campus?.RefineMark ?? "";
        return mark.Contains('|') ? mark[(mark.IndexOf('|') + 1)..] : "";
    }

    private static string MarkCommission(GuildSaveData save, string blueprintId)
    {
        save.Ledger.Campus.RefineMark = Waiting + blueprintId;
        return $"When {CardName(blueprintId)} arrives, its first upgrade will cost {UpgradeOff} fewer splinters.";
    }

    /// <summary>A commission arrived. A blighted Library may have brought another card: the mark is on
    /// what came (CardCommissionService.Settle).</summary>
    public static void CommissionArrived(GuildSaveData save, string asked, string got)
    {
        if (save?.Ledger?.Campus is { } campus && campus.RefineMark == Waiting + asked)
        {
            campus.RefineMark = Ready + got;
        }
    }

    /// <summary>Splinters off this card's first upgrade now.</summary>
    public static int UpgradeDiscount(GuildSaveData save, string blueprintId)
        => !string.IsNullOrEmpty(blueprintId) && save?.Ledger?.Campus?.RefineMark == Ready + blueprintId ? UpgradeOff : 0;

    /// <summary>The first upgrade of this card was bought.</summary>
    public static void UpgradeBought(GuildSaveData save, string blueprintId)
    {
        if (UpgradeDiscount(save, blueprintId) > 0)
        {
            save.Ledger.Campus.RefineMark = "";
        }
    }

    // ── Scribe's Tower and Workshop ──────────────────────────────────────

    private static bool OwnsScriptedItem(GuildSaveData save)
        => save.Armory?.OwnedItems?.Exists(i => i != null && !string.IsNullOrEmpty(i.EnchantKey) && !WorkshopEnchants.IsStatEnchant(i) && !i.IsBlighted) == true;

    private static string MarkGlass(GuildSaveData save)
    {
        save.Cycle.GlassMoon = Moon(save);
        return $"The next spellglass you seal this moon costs {GlassPercentOff}% less gold.";
    }

    /// <summary>A spellglass's price after the connection, at least 1.</summary>
    public static int GlassPrice(GuildSaveData save, int gold)
        => save?.Cycle != null && save.Cycle.GlassMoon > 0 && save.Cycle.GlassMoon == Moon(save)
            ? Math.Max(1, gold * (100 - GlassPercentOff) / 100) : gold;

    /// <summary>A spellglass was sealed: the lower price is used up.</summary>
    public static void GlassSealed(GuildSaveData save) => save.Cycle.GlassMoon = 0;

    // ── Embassy and Courier Station ──────────────────────────────────────

    private static bool FriendlyContact(GuildSaveData save)
        => save.Cycle.Council?.Courts?.Any(c => c.Value is { HasContact: true }
            && CouncilQueries.StanceFor(save.Cycle, c.Key) is KingdomStance.Friendly or KingdomStance.Allied) == true;

    private static string TradeNow(GuildSaveData save)
    {
        if (!CampusFunds.SpendCapital(save, TradeGold, 0))
        {
            return null;
        }
        save.BuildMaterials += TradeMaterials;
        return $"You traded {TradeGold} gold for {TradeMaterials} materials.";
    }

    // ── Training Grounds and Infirmary ───────────────────────────────────

    private static string Hasten(GuildSaveData save, string companionId)
    {
        var c = CampusLandmarkServices.Patients(save).Find(p => p.Id == companionId);
        c.InjuredLunationsRemaining--;
        return c.InjuredLunationsRemaining == 0 ? $"{c.Name} has recovered and can fight again."
             : $"{c.Name} will recover in {c.InjuredLunationsRemaining} {(c.InjuredLunationsRemaining == 1 ? "moon" : "moons")}.";
    }

    // ── Scrying Chambers and Observatory ─────────────────────────────────

    /// <summary>The nearest fight to the guild's home that is not discovered, stands in the faction's realm
    /// and has no ring yet. -1 when there is none.</summary>
    private static int NearestFight(GuildSaveData save, string faction)
    {
        var cycle = save.Cycle;
        var world = cycle.World;
        if (world?.Pois == null)
        {
            return -1;
        }
        int best = -1;
        int bestAway = int.MaxValue;
        for (int i = 0; i < world.Pois.Count; i++)
        {
            var p = world.Pois[i];
            if (p == null || p.Kind != PoiKind.Combat || p.Discovered || p.Consumed || !CampSight.WildPlace(world, p)
                || cycle.Leads?.Exists(l => l != null && !l.IsFalse && l.PoiIndex == i) == true
                || cycle.Kingdoms?.GetValueOrDefault(world.GetTile(p.X, p.Y).KingdomId ?? "") is not { } realm
                || cycle.Campaign?.GetArchmageForRegion(realm.TemplateRegionId ?? "") != faction)
            {
                continue;
            }
            int away = world.HexDistance(world.HomeX, world.HomeY, p.X, p.Y);
            if (away < bestAway)
            {
                bestAway = away;
                best = i;
            }
        }
        return best;
    }

    private static string MarkFight(GuildSaveData save, string faction)
    {
        string name = CampusLandmarkServices.FactionName(faction);
        var lead = LeadService.AddScripted(save.Cycle, NearestFight(save, faction), LeadSource,
            $"The Observatory and the Scrying Chambers found an enemy camp in the realm of {name}.", LeadService.CityRadius);
        return lead == null ? null : $"A fight in the realm of {name} is marked on your map. It is somewhere inside the ring.";
    }

    // ── Gatehouse and Teleport Sigil ─────────────────────────────────────

    private static string Forget(GuildSaveData save, string kingdomId)
    {
        int left = Math.Max(0, save.Cycle.PortalKnowledge[kingdomId] - 1);
        save.Cycle.PortalKnowledge[kingdomId] = left;
        return $"{save.Cycle.Kingdoms[kingdomId].DisplayName} now knows {left} of the {TeleportSigil.KnowledgeToStrike} parts of the pattern.";
    }
}
