using Godot;
using System.Collections.Generic;
using System.Linq;

// ============================================================
// CombatManager.SchoolSeats.cs  (partial of CombatManager)
//
// Purpose:        What the school seats do while a fight is played: the
//                 Tinker's first constructs, the Enchanter's Weave and
//                 chosen enemy, the Druid's planted Sapling, and the
//                 Necromancer's first spirits and chosen spirit. The
//                 seat button on the action bar is here too. The
//                 Crucible's share is in SchoolSeats.cs.
// Layer:          Combat
// Collaborators:  SeatState.cs, SchoolSeats.cs, CombatManager.cs,
//                 CombatManager.Actions.cs, CombatManager.Constructs.cs,
//                 GlyphManager.cs, GrowthManager.cs, NecromancerEffects.cs
// See:            docs/eternal_academy_v1.md section 15
// ============================================================

public partial class CombatManager
{
    private const int SeatHp = 2;
    private const int SeatDamage = 1;
    private const int VigilShield = 2;

    // ── Tinker: the Grand Manufactory ───────────────────────────────────

    private Unit SeatedTinker(int teamId) => playerUnits.FirstOrDefault(u => IsValidActor(u) && u.TeamId == teamId
        && u.Seat?.Is(SchoolSeats.ManufactoryId) == true);

    /// <summary>A construct stands: the first of the fight, and the first after a loss, get the bonus chosen
    /// at home. Calibration waits for one that attacks.</summary>
    private void SeatConstructDeployed(Unit construct, int teamId)
    {
        if (SeatedTinker(teamId) is { } tinker)
        {
            SeatState seat = tinker.Seat;
            bool calibrated = seat.Choice == SchoolSeats.Calibration;
            if (!calibrated || construct.AttackDamage > 0)
            {
                bool first = seat.Spend("first");
                if (first || (seat.PartsOwed && seat.Spend("parts")))
                {
                    seat.PartsOwed = false;
                    GiveConstruct(construct, calibrated ? 0 : SeatHp, calibrated ? SeatDamage : 0);
                    combatUI?.AppendActionLog($"The Grand Manufactory: {construct.Name} has {(calibrated ? $"+{SeatDamage} damage" : $"+{SeatHp} HP")}.");
                }
            }
        }
        RefreshPrecision(teamId, built: construct);
    }

    /// <summary>From RegisterConstructLoss, before the ledger counts the loss.</summary>
    private void SeatConstructLost(Unit construct)
    {
        if (SeatedTinker(construct.SummonerTeamId) is not { } tinker)
        {
            return;
        }
        SeatState seat = tinker.Seat;
        if (seat.Marked == construct)
        {
            seat.Marked = null;
        }
        if (seat.Tier >= 2 && seat.Left("parts") > 0)
        {
            seat.PartsOwed = true;
        }
        if (seat.Has(SchoolSeats.AssemblyLine) && tinker.Attunement is TinkerAttunement ledger && seat.Spend("assembly", 2))
        {
            combatUI?.AppendActionLog($"Assembly Line: +{ledger.Gain(1)} Schematics, now {ledger.Tier}.");
        }
        RefreshPrecision(construct.SummonerTeamId, lost: construct);
    }

    private static void GiveConstruct(Unit construct, int hp, int damage)
    {
        construct.Stats.MaxHealth += hp;
        construct.Stats.Health += hp;
        construct.AttackDamage += damage;
        construct.RefreshHealthBar();
    }

    /// <summary>Precision Engine: the marked construct has its bonus exactly while it is the only one.
    /// Losing the bonus lowers its HP to the new limit, and getting it back heals nothing.</summary>
    private void RefreshPrecision(int teamId, Unit lost = null, Unit built = null)
    {
        if (SeatedTinker(teamId) is not { } tinker || !tinker.Seat.Has(SchoolSeats.PrecisionEngine))
        {
            return;
        }
        var standing = playerUnits.Where(u => u != null && IsInstanceValid(u) && u != lost && u.IsConstruct
            && u.SummonerTeamId == teamId && u.Stats.IsAlive).ToList();
        if (built != null && !standing.Contains(built))
        {
            standing.Add(built);   // it joins the list once its summons is done
        }
        foreach (Unit construct in standing)
        {
            bool due = construct == tinker.Seat.Marked && standing.Count == 1;
            if (due == construct.PrecisionBonus)
            {
                continue;
            }
            construct.PrecisionBonus = due;
            int sign = due ? 1 : -1;
            construct.Stats.MaxHealth += sign * SeatHp;
            construct.Stats.Health = Mathf.Min(construct.Stats.Health, construct.Stats.MaxHealth);
            if (construct.AttackDamage > 0)
            {
                construct.AttackDamage += sign * SeatDamage;
            }
            construct.RefreshHealthBar();
        }
    }

    // ── Decay and unravelling ───────────────────────────────────────────

    /// <summary>A turn starts and the counter would fall by 1. True when the seat holds it.</summary>
    private bool SeatHoldsDecay(Unit unit)
    {
        if (unit.Seat is not { Tier: >= 2 } seat)
        {
            return false;
        }
        bool owed = unit.Attunement switch
        {
            WildingAttunement { Charges: > 0 } when seat.Is(SchoolSeats.GroveId)
                => grid.Tiles.Values.Any(t => GrowthManager.IsOwnLiving(t, unit)),
            GriefAttunement { Charges: > 0 } when seat.Is(SchoolSeats.CommunionId) => SpiritsOf(unit).Any(),
            _ => false,
        };
        if (!owed || !seat.Spend("decay"))
        {
            return false;
        }
        combatUI?.AppendActionLog($"{unit.Name} loses no {(unit.Attunement is GriefAttunement ? "Grief" : "Wilding")} this turn. That is used up for this fight.");
        return true;
    }

    /// <summary>The Weave would come undone at the end of this turn. True when the seat holds it.</summary>
    private bool SeatHoldsWeave(Unit unit, WeaveAttunement weave)
    {
        if (weave.Weave <= 0 || unit.Seat is not { Tier: >= 2 } seat || !seat.Is(SchoolSeats.ResonanceId) || !seat.Spend("weave"))
        {
            return false;
        }
        combatUI?.AppendActionLog($"The Resonance House holds {unit.Name}'s Weave at {weave.Weave}. That is used up for this fight.");
        return true;
    }

    // ── Enchanter and Necromancer: whom they marked ─────────────────────

    /// <summary>Chosen Name: whom the Seventh Layer names, or null for the nearest.</summary>
    private Unit SeatChosenName(Unit enchanter)
    {
        if (enchanter.Seat is not { } seat || !seat.Has(SchoolSeats.ChosenName) || !IsValidActor(seat.Marked))
        {
            return null;
        }
        Unit chosen = seat.Marked;
        if (!seat.Spend("name"))
        {
            return null;
        }
        seat.Marked = null;
        return chosen;
    }

    private IEnumerable<Unit> SpiritsOf(Unit necromancer) => State.UnitsInPlay.Where(u => u != null && IsInstanceValid(u)
        && u.IsSpirit && u.Stats.IsAlive && u.SummonerTeamId == necromancer.TeamId);

    /// <summary>Vigil for One: after the Flood has refreshed every spirit.</summary>
    private void SeatVigil(Unit necromancer)
    {
        if (necromancer.Seat is not { } seat || !seat.Has(SchoolSeats.VigilForOne) || seat.Left("vigil") <= 0)
        {
            return;
        }
        Unit one = SpiritsOf(necromancer).Contains(seat.Marked) ? seat.Marked
            : SpiritsOf(necromancer).OrderByDescending(u => u.Stats.MaxHealth - u.Stats.Health)
                .ThenBy(u => u.Name.ToString(), System.StringComparer.Ordinal).FirstOrDefault();
        if (one == null)
        {
            return;
        }
        seat.Spend("vigil");
        seat.Marked = null;
        one.Stats.Health = one.Stats.MaxHealth;
        one.Stats.Shield += VigilShield;
        one.RefreshHealthBar();
        combatUI?.AppendActionLog($"Vigil for One: {one.Name} heals to full and gains {VigilShield} shield.");
    }

    /// <summary>From GameState.SpiritRaised: a Necromancer's own spirit has risen.</summary>
    private void SeatSpiritRaised(Unit spirit, int teamId)
    {
        Unit caster = State.ActiveCasterUnit?.Seat?.Is(SchoolSeats.CommunionId) == true ? State.ActiveCasterUnit
            : playerUnits.FirstOrDefault(u => IsValidActor(u) && u.TeamId == teamId && u.Seat?.Is(SchoolSeats.CommunionId) == true);
        if (caster == null || caster.TeamId != teamId)
        {
            return;
        }
        if (caster.Seat.Spend("spirit"))
        {
            spirit.Stats.MaxHealth += 1;
            spirit.Stats.Health += 1;
            spirit.RefreshHealthBar();
        }
        if (caster.Seat.Has(SchoolSeats.Procession) && caster.Seat.Spend("procession", 2))
        {
            spirit.CurrentActionPoints += spirit.MaxActionPoints;
            combatUI?.AppendActionLog($"Procession: {spirit.Name} can act twice this turn.");
        }
    }

    // ── Chronomancer: the Hall of Hours ─────────────────────────────────

    /// <summary>A new enemy turn. True when the free Reflex nobody used last time is kept for this one.</summary>
    private bool SeatKeepsReflex(Unit unit, FateAttunement fate)
    {
        if (!fate.WentUnused || unit.Seat is not { Tier: >= 2 } seat || !seat.Is(SchoolSeats.HoursId)
            || !seat.Spend("reflex", seat.Has(SchoolSeats.Watchfire) ? 2 : 1))
        {
            return false;
        }
        combatUI?.AppendActionLog($"The Hall of Hours: {unit.Name} did not use the free Reflex, so it is kept for this enemy turn.");
        return true;
    }

    private static void SeatTurnStart(Unit unit)
    {
        if (unit.Seat is { } seat)
        {
            seat.Paid.Clear();
            seat.TurnStart = unit.CurrentTile;
        }
    }

    /// <summary>The player's turn ends, after the bank has been filled.</summary>
    private void SeatTurnEnd(Unit unit)
    {
        if (unit.Seat is not { } seat)
        {
            return;
        }
        SeatReturnCharge(unit);
        if (!seat.Ready || !seat.Has(SchoolSeats.PhaseEcho) || !unit.Stats.IsAlive
            || unit.Attunement is not FateAttunement { Charges: >= FateAttunement.MaxCharges } || seat.TurnStart == unit.CurrentTile)
        {
            return;
        }
        if (seat.TurnStart is not { } back || back.IsOccupied || !back.CanEnter(unit) || !unit.CanMoveByCard)
        {
            combatUI?.AppendActionLog($"Phase Echo: {unit.Name} cannot go back, so it is not used up.");
            return;
        }
        if (seat.Spend("echo"))
        {
            seat.Ready = false;
            unit.PlaceOnTile(back, MovementKind.Teleport);
            combatUI?.AppendActionLog($"Phase Echo: {unit.Name} is back where the turn began.");
        }
    }

    // ── Arcanist: the Theorem Hall ──────────────────────────────────────

    /// <summary>The Charge kept from an overflow comes back once some has been paid.</summary>
    private void SeatReturnCharge(Unit unit)
    {
        if (unit.Seat is { ReserveDue: true } seat && unit.Attunement is ArcaneAttunement { Charge: < ArcaneAttunement.MaxCharge } arcane
            && arcane.Add(seat.Reserve) > 0)
        {
            seat.Reserve = 0;
            seat.ReserveDue = false;
            combatUI?.AppendActionLog($"The Theorem Hall gives {unit.Name} back 1 Charge.");
        }
    }

    /// <summary>Precedent: the turn's first spell goes to an open page of the leaf. True when it did, so
    /// it is not discarded.</summary>
    private bool SeatPrecedent(Unit unit, Card card)
    {
        if (unit?.Seat is not { Ready: true } seat || !seat.Has(SchoolSeats.Precedent)
            || unit.Attunement is not ArcaneAttunement { SpellsCastThisTurn: 1 } || State.EnemyPhaseContext
            || unit.DeckData is not { } deck || deck.Pages.Count >= UnitDeckData.MaxPages
            || (!deck.DiscardPile.Remove(card) && !deck.Hand.Remove(card)))   // resolving has discarded it by now
        {
            return false;
        }
        deck.Pages.Add(card);
        seat.Spend("precedent");
        seat.Ready = false;
        combatUI?.AppendActionLog($"Precedent: {card.CardName} goes to your leaf instead of the discard pile.");
        return true;
    }

    /// <summary>A card half has been cast and has resolved.</summary>
    private void SeatAfterCast(Unit unit, CardHalf half, Card card, bool paid)
    {
        if (unit?.Seat is not { } seat || !unit.Stats.IsAlive)
        {
            return;
        }
        SeatReturnCharge(unit);
        if (!paid)
        {
            return;
        }
        bool enemyTurn = State.EnemyPhaseContext;
        if (!enemyTurn)
        {
            seat.Paid.Add(half.Name);
        }
        if (unit.Attunement is FateAttunement fate
            && (seat.Choice == SchoolSeats.Vigil ? enemyTurn : !enemyTurn && seat.Paid.Count == 2) && seat.Spend("foresight"))
        {
            fate.GainCharges(1);
            combatUI?.AppendActionLog($"The Hall of Hours: {unit.Name} gains 1 Foresight.");
        }
        if (unit.Attunement is ArcaneAttunement arcane)
        {
            if ((seat.Choice == "" || seat.Choice == card?.BlueprintId) && seat.Spend("marked"))
            {
                GiveCharge(unit, arcane, 1, "The Theorem Hall");
            }
            if (!enemyTurn && seat.Has(SchoolSeats.Corollary) && seat.Paid.Distinct().Count() >= 3 && seat.Spend("corollary"))
            {
                GiveCharge(unit, arcane, 2, "Corollary");
            }
        }
    }

    /// <summary>Charge from the seat stops at the limit: it never overflows into cards.</summary>
    private void GiveCharge(Unit unit, ArcaneAttunement arcane, int amount, string from)
    {
        int given = arcane.Add(Mathf.Min(amount, ArcaneAttunement.MaxCharge - arcane.Charge));
        combatUI?.AppendActionLog($"{from}: {unit.Name} gains {given} Charge.");
    }

    // ── The button ──────────────────────────────────────────────────────

    private bool CanPlant(Unit druid, TileData tile) => tile != null && druid?.CurrentTile != null
        && grid.Distance(tile.Axial, druid.CurrentTile.Axial) == 1 && !tile.IsOccupied && !tile.IsBlocked && tile.IsWalkable
        && State.Growth?.IsOpenFertile(tile) == true;

    /// <summary>The seat's button for this wizard, or null when there is nothing to choose.</summary>
    private UnitActionDef SeatAction(Unit unit, bool myTurn)
    {
        if (unit.Seat is not { } seat)
        {
            return null;
        }
        string marked = IsValidActor(seat.Marked) ? $" Now: {seat.Marked.Name}." : "";
        if (seat.Is(SchoolSeats.GroveId) && roundNumber <= 1 && seat.Left("plant") > 0)
        {
            bool open = grid.GetNeighbors(unit.CurrentTile.Axial).Any(n => CanPlant(unit, grid.GetTile(n)));
            return SeatButton("Plant Sapling (free)", "The Sacred Grove: click open fertile ground next to you to plant a Sapling. Round 1 only, once a fight."
                + (open ? "" : " Not now: there is no open fertile ground next to you."), myTurn && open,
                open ? "" : "no open fertile ground next to you");
        }
        if (seat.Has(SchoolSeats.Husbandry) && seat.Left("harvest") > 0)
        {
            return SeatButton($"Husbandry: {(seat.Husbandry ? "on" : "off")}",
                "Your first harvest of 2 or more stages takes 1 stage less and leaves a Sapling. Press to turn this on or off.", myTurn);
        }
        if (seat.Has(SchoolSeats.PhaseEcho) && seat.Left("echo") > 0)
        {
            return SeatButton($"Phase Echo: {(seat.Ready ? "on" : "off")}",
                "While this is on, the next time you end a turn with 4 Foresight you go back to the hex where that turn began. Once a fight.", myTurn);
        }
        if (seat.Has(SchoolSeats.Precedent) && seat.Left("precedent") > 0)
        {
            return SeatButton($"Precedent: {(seat.Ready ? "on" : "off")}",
                "While this is on, the first spell you cast in a turn goes to an open page of your leaf instead of the discard pile. Once a fight.", myTurn);
        }
        if (seat.Has(SchoolSeats.PrecisionEngine))
        {
            return SeatButton("Nominate Construct (free)",
                $"Precision Engine: click one of your constructs. While it is your only one, it has +{SeatHp} HP and +{SeatDamage} damage.{marked}", myTurn);
        }
        if (seat.Has(SchoolSeats.ChosenName) && seat.Left("name") > 0)
        {
            return SeatButton("Choose a Name (free)",
                $"Chosen Name: click an enemy. Your first Seventh Layer names it instead of the nearest enemy.{marked}", myTurn);
        }
        if (seat.Has(SchoolSeats.VigilForOne) && seat.Left("vigil") > 0)
        {
            return SeatButton("Keep a Vigil (free)",
                $"Vigil for One: click one of your spirits. At your first Flood it also heals to full and gains {VigilShield} shield.{marked}", myTurn);
        }
        return null;
    }

    private UnitActionDef SeatButton(string label, string tooltip, bool enabled, string why = "") => new()
    {
        Kind = UnitAction.SchoolSeat, Label = label, Tooltip = tooltip, Enabled = enabled, Why = why,
        Armed = _armedAction == UnitAction.SchoolSeat,
    };

    /// <summary>Husbandry, Phase Echo and Precedent are switches, not something to aim. True when the press was all there was to it.</summary>
    private bool SeatSwitch(Unit unit)
    {
        if (unit.Seat is { } wizard && (wizard.Has(SchoolSeats.PhaseEcho) || wizard.Has(SchoolSeats.Precedent)))
        {
            wizard.Ready = !wizard.Ready;
            return true;
        }
        if (unit.Seat is not { } seat || !seat.Has(SchoolSeats.Husbandry) || (roundNumber <= 1 && seat.Left("plant") > 0))
        {
            return false;
        }
        seat.Husbandry = !seat.Husbandry;
        return true;
    }

    /// <summary>A click with the seat's button armed. True when it did something.</summary>
    private bool TrySeatAction(Unit unit, Unit target, TileData tile)
    {
        if (unit?.Seat is not { } seat)
        {
            return false;
        }
        target ??= tile?.Occupant;
        if (seat.Is(SchoolSeats.GroveId))
        {
            if (roundNumber > 1 || !CanPlant(unit, tile) || !seat.Spend("plant"))
            {
                combatUI?.SetHintText("Plant Sapling: click open fertile ground next to you. Right-click or Esc to cancel.");
                return false;
            }
            State.Growth.Seed(tile, GrowthManager.StageSapling, unit);
            combatUI?.AppendActionLog($"{unit.Name} plants a Sapling.");
            return true;
        }
        bool fits = IsValidActor(target) && (seat.Doctrine switch
        {
            SchoolSeats.PrecisionEngine => target.IsConstruct && target.SummonerTeamId == unit.TeamId,
            SchoolSeats.ChosenName => target.TeamId != unit.TeamId && !target.IsStructure && !target.IsMapObject,
            SchoolSeats.VigilForOne => target.IsSpirit && target.SummonerTeamId == unit.TeamId,
            _ => false,
        });
        if (!fits)
        {
            combatUI?.SetHintText(seat.Doctrine switch
            {
                SchoolSeats.PrecisionEngine => "Click one of your constructs. Right-click or Esc to cancel.",
                SchoolSeats.ChosenName => "Click an enemy. Right-click or Esc to cancel.",
                _ => "Click one of your spirits. Right-click or Esc to cancel.",
            });
            return false;
        }
        seat.Marked = target;
        combatUI?.AppendActionLog($"{unit.Name} chooses {target.Name}.");
        RefreshPrecision(unit.TeamId);
        return true;
    }
}
