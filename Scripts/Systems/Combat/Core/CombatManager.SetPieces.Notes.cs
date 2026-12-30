using System;
using System.Collections.Generic;
using System.Linq;

// ============================================================
// CombatManager.SetPieces.Notes.cs  (partial of CombatManager)
//
// Purpose:        Aurel's own rule, the notes. From stage two three
//                 lenses each make the player's cards worse: a higher
//                 cost, less damage, a shorter range. A lens broken in
//                 stage two ends its note. In stage three Aurel keeps
//                 the notes that are left, and marks one card in the
//                 wizard's hand each turn.
// Layer:          Combat / runtime
// Collaborators:  CombatManager.SetPieces.cs (the lenses as tasks),
//                 CombatManager.Triggers.cs (the cost note joins
//                   tithe_aura in GameState.PlayerSpellCostIncrease),
//                 Unit.cs (CardDamageCut, read by ApplyDamage, so the
//                   damage preview shows it too),
//                 CombatManager.cs, CombatManager.CastPreview.cs
//                   (ReachBonus),
//                 RuntimeInterfaces.cs (the price of a marked card)
// See:            docs/archmage_set_pieces_v1.md section 3.3
// ============================================================

public partial class CombatManager
{
    /// <summary>The lenses, in the order of Data/SetPieces/aurel.json.</summary>
    private const int CostNote = 0;
    private const int DamageNote = 1;
    private const int RangeNote = 2;

    private const int NoteCost = 1;
    private const int NoteDamage = 2;
    private const int NoteRange = 1;

    private bool NoteHolds(int note) => Lenses && SetPieceStage > 1 && note < _setPiece.Tasks.Count && !_setPiece.Tasks[note].Done;

    /// <summary>The stage or a lens has changed: what the notes do to cards follows.</summary>
    private void ApplyNotes()
    {
        if (!Lenses)
        {
            return;
        }
        Unit.CardDamageCut = NoteHolds(DamageNote) ? NoteDamage : 0;
        ApplyEnemyAuras();
        deckUiManager?.SafeRefreshUI();
    }

    /// <summary>What a card's printed range changes by for the selected unit. A note never takes the last tile of
    /// range, and never touches a martial's technique.</summary>
    private int ReachBonus(int printed)
    {
        int bonus = ExtendRange;
        return NoteHolds(RangeNote) && selectedUnit?.IsMartial == false && printed > 1 ? bonus - NoteRange : bonus;
    }

    /// <summary>From StartPlayerTurn, once the hand is drawn. Aurel marks the dearest card in the wizard's hand whose
    /// price can still rise: a price never goes over the wizard's full mana.</summary>
    private void MarkDearestCard()
    {
        if (!Lenses || !SetPieceLastStage)
        {
            return;
        }
        _setPiece.Noted.RemoveAll(id => !State.CardCostDeltas.ContainsKey(id));   // cast since
        Unit wizard = playerUnits.Find(u => IsValidActor(u) && u.CompanionId == "wizard" && u.DeckData != null);
        if (wizard == null)
        {
            return;
        }
        int Dearest(Card card) => new[] { card.TopHalf, card.BottomHalf }.Where(h => h != null)
            .Select(h => PriceOf(card, h, wizard)).Where(p => p < wizard.Stats.MaxMana).DefaultIfEmpty(0).Max();
        Card marked = wizard.DeckData.Hand.Where(c => !_setPiece.Noted.Contains(c.InstanceId) && Dearest(c) > 0)
            .OrderByDescending(Dearest).FirstOrDefault();
        if (marked == null)
        {
            SetPieceNews("Aurel finds no card in your wizard's hand to mark this turn.");
            return;
        }
        State.AddCardSurcharge(marked, NoteCost);
        _setPiece.Noted.Add(marked.InstanceId);
        SetPieceNews($"Aurel marks {CardTitle(marked)} in your wizard's hand. It costs {NoteCost} more mana until you cast it.");
        deckUiManager?.SafeRefreshUI();
    }

    private int PriceOf(Card card, CardHalf half, Unit caster)
    {
        var (unit, wasCard, wasHalf) = (State.ActiveCasterUnit, State.CostContextCard, State.CostContextHalf);
        (State.ActiveCasterUnit, State.CostContextCard, State.CostContextHalf) = (caster, card, half);
        try
        {
            return ManaCost.EffectiveAmount(State, half.ManaCost);
        }
        finally
        {
            (State.ActiveCasterUnit, State.CostContextCard, State.CostContextHalf) = (unit, wasCard, wasHalf);
        }
    }

    private static string CardTitle(Card card) => string.IsNullOrEmpty(card.CardName) ? card.TopHalf?.Name : card.CardName;

    /// <summary>For the objective line: the marked cards in the wizard's hand.</summary>
    private string MarkedCardsLine()
    {
        List<string> held = playerUnits.Where(u => IsValidActor(u) && u.CompanionId == "wizard" && u.DeckData != null)
            .SelectMany(u => u.DeckData.Hand)
            .Where(c => _setPiece.Noted.Contains(c.InstanceId) && State.CardCostDeltas.ContainsKey(c.InstanceId))
            .Select(CardTitle).ToList();
        return held.Count == 0 ? "" : $" · Marked cards, {NoteCost} more mana each: {string.Join(", ", held)}";
    }
}
