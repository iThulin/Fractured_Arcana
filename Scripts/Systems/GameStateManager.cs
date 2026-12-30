using Godot;
using System;
using System.Collections.Generic;

// ============================================================
// GameStateManager.cs
//
// Purpose:        The central GameState class plus its
//                 companions: EventBus, GameStack,
//                 Resolver. The full combat
//                 state machine and stack-based card resolution
//                 lives here. Every effect, predicate, and
//                 targeter receives a GameState reference.
// Layer:          Runtime
// Collaborators:  RulesManager.cs (the top-level driver),
//                 Unit.cs, HexGridManager.cs, every IEffect /
//                 IPredicate / ITargetSelector implementation
// See:            README §3, Architecture (combat stack model)
// ============================================================

/// <summary>Top-level mutable combat state. Owns the hex grid, the unit list, the active caster reference, the event bus / stack / priority manager / resolver, and persistent effects. Every card-scripting interface receives this so effects can read and mutate the world.</summary>
public sealed class GameState
{
    public EventBus Bus = new();
    public GameStack Stack = new();
    public Resolver Resolver;

    public List<PersistentEffect> ActiveEffects = new();

    /// <summary>A spell ended the field's own weather: its events stop for this fight.</summary>
    public bool FieldWeatherEnded;
    public MemorialManager Memorials;
    public GlyphManager Glyphs;
    public GrowthManager Growth;

    /// <summary>The most recently resolved StackItem. Set by Resolver.ResolveTop; read by replicate/echo/mana-refund effects.</summary>
    public StackItem LastResolvedItem;

    /// <summary>One spell cast from a card this turn, for effects that copy an earlier spell.</summary>
    public sealed record CastRecord(Unit Caster, CardHalf Half, Card Card, int BonusDamage);

    /// <summary>Spells cast from cards this turn, oldest first. Cleared as the player's turn starts.</summary>
    public readonly List<CastRecord> CastsThisTurn = new();

    /// <summary>Schools the party has played a card from this turn, the card being cast included:
    /// Breadth (AdeptEffects.cs). Cleared as the player's turn starts.</summary>
    public readonly HashSet<CardSchool> SchoolsPlayedThisTurn = new();

    /// <summary>The card resolving now. It is still in the hand, so an effect that reads or
    /// moves the hand leaves it out. Null between resolutions.</summary>
    public Card ResolvingCard;

    /// <summary>Cards that return to the hand after their next cast instead of being discarded.
    /// Consumed by CombatManager's discard step.</summary>
    public readonly HashSet<Guid> ReturnAfterCast = new();

    /// <summary>Halves that are Reflex speed for the rest of the fight (Magnum Opus).</summary>
    public readonly HashSet<CardHalf> ReflexHalves = new();

    /// <summary>Casts a half for free, aimed automatically: at the given unit when it is a legal
    /// target, otherwise at the nearest enemy or the most wounded ally. The last value scales
    /// the damage. False when nothing could be aimed at. Set by CombatManager.</summary>
    public Func<Unit, CardHalf, Unit, float, bool> FreeCast;

    /// <summary>True when this unit may cast the ability as a response.</summary>
    public bool IsReflex(Ability a, Unit caster) =>
        a != null && (a.Speed == PlaySpeed.Reflex
            || (a is CardHalf half && (ReflexHalves.Contains(half)
                || (caster?.ReflexFromCost is int from && half.ManaCost >= from))));

    /// <summary>Mana off this caster's next spell from cards and items that say "your next
    /// spell costs less". Read by ManaCost.EffectiveAmount.</summary>
    public int NextSpellDiscount(Unit caster, CardHalf half = null)
    {
        int off = 0;
        if (ActiveEffects != null && caster != null)
            foreach (var e in ActiveEffects)
                if (!e.IsExpired)
                    off += e.CostReduction(caster, half);
        return off;
    }
    public int SpellsCastThisTurn = 0;
    /// <summary>The cast just accepted cost mana or Foresight (Rules.TryCastWithTargets).</summary>
    public bool LastCastPaid;

    /// <summary>Once-per-fight halves already cast this fight (CardHalf.OncePerFight),
    /// keyed by card and half so every copy of the card shares the lock.</summary>
    public HashSet<string> OncePerFightSpent = new();

    public static string OncePerFightKey(CardHalf h)
    {
        var card = h?.OwnerCard;
        string id = !string.IsNullOrEmpty(card?.BlueprintId) ? card.BlueprintId : card?.CardName ?? h?.Name ?? "";
        string side = card != null && ReferenceEquals(card.BottomHalf, h) ? "bottom" : "top";
        return id + ":" + side;
    }

    public bool IsOncePerFightSpent(CardHalf h) =>
        h != null && h.OncePerFight && OncePerFightSpent.Contains(OncePerFightKey(h));

    /// <summary>True while the enemy phase is executing. Reaction costs may be
    /// paid from banked Foresight (Time Bank, 2026-07-10) only in this context.
    /// Set in RunEnemyTurn; cleared in StartPlayerTurn.</summary>
    public bool EnemyPhaseContext = false;

    /// <summary>Enemies that died since the start of the player's turn. Incremented in HandleUnitDeath; reset in StartPlayerTurn. Read by mana_per_kill (Aftershock).</summary>
    public int EnemiesKilledThisTurn = 0;

    /// <summary>Enemy actions negated since the start of the player's turn (Counterspell). Incremented at cast; reset in StartPlayerTurn. Read by actions_negated_this_turn (Spell Drain).</summary>
    public int ActionsNegatedThisTurn = 0;

    /// <summary>Arcane marks on enemy units that paid out this fight (DealDamageEffect's mark
    /// bonus, never in a preview). Read by a checklist's mark step (CombatManager.Tutorial.cs).</summary>
    public int MarksSpentOnEnemies = 0;
    public int LastDamageDealt = 0;   // set by DealDamageEffect after each hit
    public int LastGriefSpent = 0;    // set by GriefDischargeDamageEffect

    /// <summary>Combined StrengthValue of memorials consumed by the most recent consume_memorials_for_champion step. Read by summon_spirit_scaled.</summary>
    public int LastMemorialStrengthConsumed = 0;

    /// <summary>The spirit or structure this cast raised last, null when the summon failed. An aura step binds to it.</summary>
    public Unit LastSpirit;

    /// <summary>Tiles where friendly spirits have fallen this combat. Appended by HandleUnitDeath; read by summon_spirit_from_all_memorials_and_death_sites.</summary>
    public List<Vector2I> SpiritDeathTiles = new();

    /// <summary>A unit that fell, kept as plain values because its node is freed soon after.</summary>
    public sealed record FallenRecord(string DefinitionId, string Name, int TeamId, int MaxHealth, TileData Tile)
    {
        /// <summary>It has already come back, so nothing can raise it again. It still died.</summary>
        public bool Rose { get; set; }
    }

    /// <summary>Units that fell since the current side's turn began, dismissed spirits left out.
    /// Appended by CombatManager.LeaveMemorials; cleared as each side's turn starts.</summary>
    public readonly List<FallenRecord> FallenThisTurn = new();

    /// <summary>Spirits dismissed this fight. With MemorialManager.SpentCount it is what
    /// NecroEffectUtil.PayCardLoss compares to learn that a card cost a loss.</summary>
    public int SpiritsDismissed;

    /// <summary>The card resolving now has paid the Grief its own text names, so its losses
    /// pay nothing on top. Reset by Resolver.ResolveTop.</summary>
    public bool CardPaidGrief;

    // ── Chronomancer systems ─────────────────────────────────────────────────

    /// <summary>
    /// Scheduled-spell queue. Entries tick in StartPlayerTurn.
    /// </summary>
    public List<AlmanacEntry> Almanac = new();

    /// <summary>Name of the card half the resolver is resolving right now (null between
    /// resolutions). Lets effects that outlive the cast, such as a scheduled spell,
    /// name themselves after the card that made them.</summary>
    public string ResolvingAbilityName;

    /// <summary>
    /// Extra cost applied to enemy spells this round (Ritardando). Enemies pay no
    /// mana (the only "spell" they cast is the ranged_charge Channel→Release), so
    /// this is charged in the currency they DO spend: the channel is held for N extra
    /// activations before the blast lands. Read at ExecuteChannelStart into
    /// Unit.ChannelDelayRemaining.
    ///
    /// (2026-07-28, U3e) Was a DEAD FIELD: written by CostModifyEffect, reset in
    /// StartEnemyTurn, and read by nothing at all, so Ritardando's "+1 cost" clause
    /// did nothing for its entire life. Worse, the reset sat at the HEAD of
    /// StartEnemyTurn, which wiped the value the player had just paid 3 mana to set,
    /// before a single enemy acted. The reset now lives in StartPlayerTurn so the
    /// tax spans exactly the enemy phase it was bought for.
    /// </summary>
    public int EnemySpellCostIncrease = 0;

    /// <summary>
    /// U3e (tithe_aura): extra mana every PLAYER spell costs while a tithe carrier
    /// lives. The sibling of EnemySpellCostIncrease in name only: this one is
    /// actually consumed, in ManaCost.CanPay and ManaCost.Pay, so affordability is
    /// tested at the TAXED price rather than at the printed one.
    ///
    /// A STATE, not an event: recomputed wholesale by CombatManager.ApplyEnemyAuras
    /// at every player-turn start, at the head of the enemy phase, and on any death,
    /// so killing the warden drops the tax on the same frame. Never written by hand.
    ///
    /// Ruling (spec §9 open decision 1, 2026-07-28): the tax is CLAMPED so a taxed
    /// cost can never exceed the caster's MaxMana. tithe_aura prices your curve; it
    /// does not delete cards from your hand. See ManaCost.EffectiveAmount.
    /// </summary>
    public int PlayerSpellCostIncrease = 0;

    /// <summary>Edge M6 (spec v1 §11c): set for the duration of an item-bound cast
    /// (wand, spellglass). ManaCost reads it and charges nothing: the item is the
    /// cost, and a 0-mana martial must be able to fire a wand. Never left set.</summary>
    public bool ItemCastFree = false;

    /// <summary>Phase-tile network registered by CreatePhaseTilesEffect.</summary>
    public List<Vector2I> PhaseTiles = new();

    /// <summary>Turns remaining before PhaseTiles clear.</summary>
    public int PhaseTileTurnsRemaining = 0;

    /// <summary>The unit that made the Phase tiles: it alone may Phase Step.</summary>
    public Unit PhaseTileOwner;

    /// <summary>Foresight granted per Phase Step (Phase Anchor tier 4).</summary>
    public int PhaseStepForesight;

    /// <summary>The Fixed Hour was cast: every enemy plan (and its next beat) is revealed
    /// for the rest of the fight, new arrivals included.</summary>
    public bool FixedHourActive;

    // ── General combat state ─────────────────────────────────────────────────

    public string Step = "Main";
    public HexGridManager Grid;
    public Unit PlayerUnit;
    public Unit EnemyUnit;
    public List<Unit> UnitsInPlay = new();
    public Func<string, TileData, int, Unit> OnSummonRequested;

    /// <summary>A card makes a unit strike with its weapon: attacker, target, the damage the card
    /// prints. Set by CombatManager.Druid.cs.</summary>
    public Action<Unit, Unit, int> WeaponStrike;
    /// <summary>Raises a fallen enemy for the player: its record, its HP (0 is half its own) and
    /// its turns (0 is the rest of the fight). Null when it cannot rise.</summary>
    public Func<FallenRecord, int, int, Unit> RaiseFallen;
    /// <summary>A card raised a spirit for this team. Structures that count as spirits are not told.</summary>
    public Action<Unit, int> SpiritRaised;
    /// <summary>One attack by a construct at this enemy, with bonus damage. False when it cannot
    /// attack or cannot reach. Set by CombatManager.</summary>
    public Func<Unit, Unit, int, bool> ConstructFire;
    /// <summary>The nearest enemy this construct could attack from where it stands, or null.</summary>
    public Func<Unit, Unit> ConstructTarget;
    /// <summary>A construct takes its end of turn action now, Burnout included.</summary>
    public Action<Unit> ConstructActNow;
    /// <summary>Destroys a construct in a blast that deals this much to every unit next to it. True
    /// spares its own side.</summary>
    public Action<Unit, int, bool> ConstructBurnout;
    /// <summary>The last construct lost this fight, for Write It Down.</summary>
    public LostConstruct LastLostConstruct;
    /// <summary>Maze of Mirrors: copies of this unit were just summoned. CombatManager
    /// re-plans the intents of enemies that had chosen it.</summary>
    public Action<Unit> OnIllusionsSummoned;
    /// <summary>Not Me (slice 13a): this enemy plans its intent again.</summary>
    public Action<Unit> OnReplanIntent;
    /// <summary>Rapid Notation's bottom (Arcanist): the unit's leaf recites its oldest page now.</summary>
    public Action<Unit> OnReciteOldest;
    /// <summary>Arcanist casting circle drawn (true) or spent (false) on a tile.</summary>
    public Action<Vector2I, bool> OnCastingCircleChanged;
    public Action<Unit> OnDrawCards;

    /// <summary>Post-cast player choice (2026-07-28). An effect that cannot finish
    /// without asking the player something leaves its request HERE and returns;
    /// Resolver.ResolveTop publishes it to <see cref="OnCardChoiceRequested"/> once the
    /// resolution has unwound, and SequenceEffect chains its remaining steps onto it
    /// first so ordering survives. Exactly one request is in flight at a time; a second
    /// effect finding this slot occupied means two choices in one resolution, which the
    /// seam queues rather than dropping.</summary>
    public CardChoiceRequest PendingChoice;

    /// <summary>The UI end of the choice seam, the third of its kind, alongside
    /// OnSummonRequested and OnDrawCards. Null in headless contexts, which is why every
    /// request carries a usable default: an unanswered question must not wedge a fight.</summary>
    public Action<CardChoiceRequest> OnCardChoiceRequested;

    /// <summary>THE publish path for a choice request. Resolver.ResolveTop calls this
    /// for whatever an effect left in <see cref="PendingChoice"/>; an effect chaining a
    /// SECOND request behind a first calls it directly from the continuation, because
    /// by then the resolver has long since cleared the slot and stopped looking.
    /// One function, so the "nobody is listening" fallback cannot exist in two versions
    /// that disagree.</summary>
    public void DispatchCardChoice(CardChoiceRequest req)
    {
        if (req == null)
            return;
        if (OnCardChoiceRequested != null)
        {
            OnCardChoiceRequested(req);
            return;
        }
        Log($"[{req.Source}] no choice UI is listening; taking the default.");
        req.Complete(req.DefaultPick());
    }

    /// <summary>Publish-or-queue for effects that want a choice (2026-07-29). The slot
    /// holds ONE request; a second effect in the same resolution folds its request
    /// behind whatever is already there and dispatches DIRECTLY from the continuation:
    /// by then Resolver.ResolveTop has cleared the slot and stopped looking at it, so a
    /// second assignment would sit unread until some unrelated later resolution
    /// happened to publish it. Extracted from ScryEffect so the fourth and fifth
    /// choice effects cannot re-implement the queueing subtly differently.</summary>
    public void RequestCardChoice(CardChoiceRequest req)
    {
        if (req == null)
            return;
        if (PendingChoice != null)
            PendingChoice.Then(_ => DispatchCardChoice(req));
        else if (ResolutionDepth > 0)
            PendingChoice = req;          // Resolver.ResolveTop publishes it after unwind
        else
            // No resolver pass is coming: the effect is running inside a
            // continuation (Spell Storm's ordered casts), an Almanac tick, or some
            // other out-of-band resolve. Parking the request in the slot here would
            // strand it (and the cards it holds) until an unrelated cast happened to
            // publish it. Dispatch directly instead.
            DispatchCardChoice(req);
    }

    /// <summary>Depth counter for Resolver.ResolveTop's effect loop. Non-zero means a
    /// resolver pass is running and will publish whatever lands in
    /// <see cref="PendingChoice"/>; zero means effects are resolving out-of-band and
    /// <see cref="RequestCardChoice"/> must dispatch directly. See that method.</summary>
    public int ResolutionDepth = 0;

    // ── Per-card cost modifiers (2026-07-29) ─────────────────────────────────

    /// <summary>Per-card-INSTANCE mana discounts, keyed by Card.InstanceId. This is
    /// the field the scry doc-comment said "does not exist yet": "your next spell" discounts
    /// apply to whichever spell comes next, so they cannot express "THIS specific card costs 1
    /// less" (Precognition, Borrowed Future, Eternal Recall). Keyed by Guid rather
    /// than by Card because halves are SHARED between instances (CardDatabase's clone
    /// is shallow); a discount stored anywhere on the card object would discount
    /// every copy in every deck. Combat-scoped: GameState dies with the fight, so a
    /// discount can never leak into the next one. Consumed on cast in
    /// Rules.TryCastWithTargets, EXCEPT for Perfected cards, whose zero-cost is
    /// permanent for the fight.</summary>
    public Dictionary<Guid, int> CardCostDeltas = new();

    /// <summary>Magnum Opus (2026-07-29): cards Perfected this combat, mapping
    /// InstanceId → flat bonus damage. A Perfected card keeps its cost-0 delta when
    /// cast (see CardCostDeltas), gets its bonus pinned onto the caster for exactly
    /// its own resolution (Resolver.ResolveTop), and returns to hand instead of
    /// discarding (CombatManager's discard step).</summary>
    public Dictionary<Guid, int> PerfectedCards = new();

    /// <summary>Adds a mana discount to one specific card instance. Stacks.</summary>
    public void AddCardDiscount(Card card, int amount)
    {
        if (card == null || amount <= 0)
            return;
        CardCostDeltas.TryGetValue(card.InstanceId, out int cur);
        CardCostDeltas[card.InstanceId] = cur + amount;
    }

    /// <summary>Makes one specific card instance cost more until it is cast. It meets any discount on the same
    /// card, and the price stays within the caster's full mana (ManaCost.EffectiveAmount).</summary>
    public void AddCardSurcharge(Card card, int amount)
    {
        if (card != null && amount > 0)
            CardCostDeltas[card.InstanceId] = GetCardDiscount(card) - amount;
    }

    /// <summary>The discount currently attached to a card instance (0 when none, below 0 for a surcharge).</summary>
    public int GetCardDiscount(Card card)
        => card != null && CardCostDeltas.TryGetValue(card.InstanceId, out int v) ? v : 0;

    /// <summary>The card whose costs are currently being evaluated, the per-card
    /// analogue of ActiveCasterUnit, read by ManaCost.EffectiveAmount. Pinned by
    /// Rules.TryCastWithTargets around affordability + payment, and by the UI's
    /// effective-cost provider around its read. Like the tithe, the discount lives in
    /// EffectiveAmount so affordability and payment cannot disagree: a card discounted
    /// to 1 is CASTABLE at 1 mana, which the pay-full-then-refund shape used for the
    /// global discounts structurally cannot express.</summary>
    public Card CostContextCard;

    /// <summary>The half being cast, pinned beside <see cref="CostContextCard"/> by the cast
    /// path, for per-half discounts (The Architecture's glyph discount).</summary>
    public CardHalf CostContextHalf;

    // ── Foretell (2026-07-29) ────────────────────────────────────────────────

    /// <summary>Cards set aside by ForetellEffect, waiting to enter their owner's
    /// hand. Ticked in CombatManager.StartPlayerTurn, AFTER the normal draw: a
    /// Foretold card arriving over MaxHandSize is kept, not burned; the player paid a
    /// card and a turn for it. The cards live in NO deck pile while here (same
    /// held-out convention as a scry's revealed cards), so deck counts exclude them
    /// by construction.</summary>
    public List<ForetoldEntry> Foretold = new();

    // ── Choose-one (2026-07-29) ──────────────────────────────────────────────

    /// <summary>Mode index for the next cast whose effect tree contains a
    /// ChooseOneEffect. Set by CombatManager after the cast-time mode picker;
    /// transferred onto EffectSnapshot.ChosenOption inside Rules.TryCastWithTargets /
    /// TryCast and reset to -1 there. It rides the SNAPSHOT and not this field so a
    /// Reaction cast between this spell going on the stack and resolving cannot
    /// clobber the choice. -1 = no choice made (AI, headless) → option 0 resolves.</summary>
    public int PendingChooseOneIndex = -1;
    public Unit ActiveCasterUnit;

    public Entity PlayerA = new() { Name = "A" };
    public Entity PlayerB = new() { Name = "B" };
    public TargetSet RetargetOrigin;
    /// <summary>Where <see cref="RetargetOrigin"/>'s first target stood when the cast began.
    /// Set and cleared with it by RetargetEffect.</summary>
    public Vector2I? RetargetOriginCoord;
    /// <summary>Units this cast's chain already picked. Set and cleared by RetargetEffect.</summary>
    public HashSet<Unit> RetargetStruck;

    public Dictionary<Entity, int> Mana = new();

    /// <summary>Copies a unit's mana into <see cref="Mana"/>. The unit's own pool is the real
    /// one; this copy only prices a cast that names no caster. No unit counts as 0.</summary>
    public void SyncMana(Entity side, Unit unit)
    {
        if (side != null && Mana.ContainsKey(side))
            Mana[side] = unit?.Stats.Mana ?? 0;
    }

    public List<Action> OnTurnEndCleanups = new();

    public GameState()
    {
        Resolver = new Resolver(Bus, Stack);
        Mana[PlayerA] = 5;
        Mana[PlayerB] = 5;
        Memorials = new MemorialManager(Grid);
        Glyphs = new GlyphManager(Grid);
        Glyphs.SetState(this);
    }

    public int StackCount() { int n = 0; foreach (var _ in Stack.Items) n++; return n; }

    public void MoveCardToGraveyard(Entity who, Card card)
    {
        // Cards live in UnitDeckData now; discard is handled by DeckManager
        Log($"Card → Graveyard: {card.CardName}");
    }

    // R22 sim gate: preview runs are silent; the resolver's log lines would
    // otherwise spam the console on every hover.
    public void Log(string msg) { if (!CombatSim.Active) GD.Print(msg); }

    public bool HasActiveEffect<T>(Entity owner) where T : PersistentEffect
    {
        return ActiveEffects?.Exists(e => e is T && e.Owner == owner && !e.IsExpired) ?? false;
    }

    public T GetActiveEffect<T>(Entity owner) where T : PersistentEffect
    {
        return ActiveEffects?.Find(e => e is T && e.Owner == owner && !e.IsExpired) as T;
    }
}