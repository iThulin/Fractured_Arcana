using Godot;
using System;
using System.Collections.Generic;

// ============================================================
// DeckManager.cs
//
// Purpose:        Scene-graph orchestrator that ties one
//                 UnitDeckData (the active unit's deck) to the
//                 DeckUI / HandUI nodes. Delegates all deck
//                 operations to UnitDeckData; owns the UI
//                 refresh + overflow-flagging logic.
// Layer:          System
// Collaborators:  UnitDeckData.cs (the active deck),
//                 DeckUiManager.cs (UI refresh),
//                 CardUi.cs (per-card UI), CardDatabase.cs
//                 (deck generation), PlayerDeckService.cs
//                 (persistent deck hydration)
// See:            README §6, Per-Unit Deck Management
// ============================================================

/// <summary>
/// Combat-side scene-graph orchestrator for one unit's deck at a time.
/// Wires the active <see cref="UnitDeckData"/> to the on-screen
/// DeckUI/HandUI nodes, delegates deck ops, and recomputes
/// hand-overflow discard flags after every change.
/// </summary>
public partial class DeckManager : Node2D
{
    /// <summary>Maximum hand size for the active deck. Hand entries beyond this index get the discard-flag overlay.</summary>
    [Export] public int MaxHandSize = 5;

    private DeckUiManager uiManager;
    private Control handUIContainer;
    public Control HandContainer => handUIContainer;

    private UnitDeckData _activeDeck;

    // ── Public accessors ────────────────────────────────────────────────
    public List<Card> DrawPile  => _activeDeck?.DrawPile  ?? new();
    public List<Card> Hand      => _activeDeck?.Hand      ?? new();
    public List<Card> DiscardPile => _activeDeck?.DiscardPile ?? new();
    /// <summary>The Register's leaf: open pages, oldest first (Arcanist).</summary>
    public List<Card> Pages => _activeDeck?.Pages ?? new();
    public Card Memorized => _activeDeck?.Memorized;
    public bool IsLeafCard(Card c) => _activeDeck != null && _activeDeck.IsLeafCard(c);

    public override void _Ready()
    {
        uiManager = GetNodeOrNull<DeckUiManager>("../../DeckUI/DeckUIManager");
        GD.Print(uiManager == null ? "DeckUIManager is NULL" : "DeckUIManager found");

        handUIContainer = GetNodeOrNull<Control>("../../DeckUI/HandUI");
        GD.Print(handUIContainer == null ? "HandUI is NULL" : "HandUI found");
    }

    // ── Active deck switching ────────────────────────────────────────────

    /// <summary>Sets the deck currently being displayed and refreshes the UI. Call when the selected player unit changes.</summary>
    public void SetActiveDeck(UnitDeckData deck)
    {
        _activeDeck = deck;
        uiManager?.SafeRefreshUI();
        CallDeferred(nameof(DeferredRefreshDiscardFlags));
    }

    /// <summary>Currently displayed deck. May be null before <see cref="SetActiveDeck"/> is called.</summary>
    public UnitDeckData GetActiveDeck() => _activeDeck;

    // ── Deck operations (delegated to active deck) ───────────────────────

    /// <summary>Draws <paramref name="count"/> cards into the active hand and refreshes the UI.</summary>
    public void DrawCards(int count)
    {
        if (_activeDeck == null) return;

        var drawn = _activeDeck.Draw(count);
        foreach (var card in drawn)
            GD.Print($"Drew: {card.TopHalf?.Name ?? card.CardName} / {card.BottomHalf?.Name ?? ""}");

        uiManager?.SafeRefreshUI();
        CallDeferred(nameof(DeferredRefreshDiscardFlags));
    }

    private void DeferredRefreshDiscardFlags()
    {
        RefreshDiscardFlags();
    }

    /// <summary>Shuffles the discard pile back into the draw pile.</summary>
    public void Reshuffle()
    {
        _activeDeck?.Reshuffle();
        uiManager?.SafeRefreshUI();
    }

    /// <summary>Moves a card from hand to discard, refreshes the UI, and recomputes overflow flags.</summary>
    public void DiscardCard(Card card)
    {
        if (_activeDeck == null) return;
        _activeDeck.Discard(card);
        uiManager?.SafeRefreshUI();
        CallDeferred(nameof(DeferredRefreshDiscardFlags));
    }

    /// <summary>Diagnostic: prints the active deck's pile counts to the Godot console.</summary>
    public void PrintDeckState()
    {
        if (_activeDeck == null) { GD.Print("No active deck."); return; }
        GD.Print($"DeckManager state. Draw: {_activeDeck.DrawPile.Count}, " +
                 $"Hand: {_activeDeck.Hand.Count}, " +
                 $"Discard: {_activeDeck.DiscardPile.Count}");
    }

    /// <summary>
    /// Updates the visual "this card will be discarded at end of turn" flag
    /// on each CardUi in the hand container. Cards beyond
    /// <see cref="MaxHandSize"/> get the flag.
    /// </summary>
    public void RefreshDiscardFlags()
    {
        if (_activeDeck == null || handUIContainer == null) return;

        int overflowCount = _activeDeck.Hand.Count - _activeDeck.MaxHandSize;

        var cardUis = new List<CardUi>();
        foreach (Node child in handUIContainer.GetChildren())
            if (child is CardUi cui && !_activeDeck.IsLeafCard(cui.CardInstance)) cardUis.Add(cui);

        // The leaf's oldest page glows while the leaf is full: it babbles at end of turn.
        bool full = _activeDeck.Pages.Count >= UnitDeckData.MaxPages;
        foreach (Node child in handUIContainer.GetChildren())
            if (child is CardUi pc && _activeDeck.Pages.Contains(pc.CardInstance))
                pc.SetDiscardFlagged(full && pc.CardInstance == _activeDeck.Pages[0]);

        for (int i = 0; i < cardUis.Count; i++)
        {
            bool shouldFlag = overflowCount > 0 && i < overflowCount;
            cardUis[i].SetDiscardFlagged(shouldFlag);
        }
    }
}
