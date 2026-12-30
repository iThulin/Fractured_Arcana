using System;

// ============================================================
// CardRuntime.cs
//
// Purpose:        Runtime card model used by combat: Card, CardHalf,
//                 Ability, and the PlaySpeed enum. This is the file
//                 combat code talks to. Also holds the shared enums
//                 CardSchool and CardRarity.
// Layer:          Runtime
// Collaborators:  JsonCardLoader.cs (builds these),
//                 DeckManager.cs (zones / lifecycle),
//                 ScriptingInterfaces.cs (ICost, ICondition, IEffect, ITargetSelector),
//                 GameState.cs, Entity.cs
// See:            README §3 (Architecture Overview),
//                 README §5 (Card Schema Reference)
// ============================================================

/// <summary>Wizard school. Must match the `school` field in card JSON exactly (case-insensitive on load). Adding a school requires updating JSON cards, the card schema enum, and any UI that lists schools. Schools: Druid, Tinker, Chronomancer, Necromancer, Enchanter, Elementalist, Arcanist.</summary>
public enum CardSchool { Adept, Elementalist, Druid, Necromancer, Tinker, Enchanter, Arcanist, Chronomancer }

/// <summary>Which Adept cards a card is: a school's own card, one of the fundamentals every
/// school may draft, or a card only an Adept guild is offered (class_identity_adept_v1 §2).</summary>
public enum CardPool { School, Fundamentals, Adept }

/// <summary>Card rarity tier. Drives loot tables, draft rates, and UI border colour.</summary>
public enum CardRarity { Common, Uncommon, Rare, Legendary }

/// <summary>
/// When an ability can be played (two-speed ruling, 2026-07-10).
/// <c>Studied</c> may only be cast on your own turn, main phase.
/// <c>Reflex</c> may be cast on your turn OR in any reaction window during the
/// enemy phase (reserve mana to respond; the Chronomancer's Time Bank persists).
/// Legacy JSON vocabulary (Sorcery/Instant/Reaction) is mapped by ParseSpeed.
/// </summary>
public enum PlaySpeed { Studied, Reflex }

/// <summary>
/// A physical card instance. Each Card has up to two halves (top / bottom) and a
/// per-instance <see cref="InstanceId"/> assigned at construction so multiple copies
/// of the same printed card can be tracked independently across zones.
/// </summary>
public sealed class Card
{
    /// <summary>Display name of the printed card. Used by UI, save data, and graveyard listings.</summary>
    public string CardName;

    /// <summary>
    /// Unique per-instance identifier. Distinct from <see cref="CardName"/>: two copies
    /// of the same card in a deck have the same CardName but different InstanceIds.
    /// </summary>
    public Guid InstanceId = Guid.NewGuid();

    /// <summary>
    /// The JSON id field this card was built from (e.g. "elementalist_static_field").
    /// Set by CardDatabase.Instantiate. Used by CastMasteryTracker.
    /// </summary>
    public string BlueprintId = "";

    /// <summary>Top half of the card. Always present.</summary>
    public CardHalf TopHalf;

    /// <summary>Bottom half of the card. Always present for split cards; may be null for single-effect designs.</summary>
    public CardHalf BottomHalf;

    /// <summary>Rarity tier. Drives draft odds and UI border color.</summary>
    public CardRarity Rarity;

    /// <summary>Who may draft it. JSON: "pool", on Adept cards only.</summary>
    public CardPool Pool;

    /// <summary>The upgrades each half was built with (CardUpgradeApplier). With the card's id they name a
    /// half, which is how a saved fight finds it again (SaveNames).</summary>
    public int TopTier;
    public int BottomTier;

    /// <summary>Martial Maneuvers & Edge spec v1 §11b (M7): a staff's bound card.
    /// Always in the opening hand (UnitDeckData.Initialize puts it on top of the
    /// shuffled pile), then it shuffles and discards like any other card. Set per
    /// instance by CombatManager.InitializeUnitDecks; never on a blueprint.</summary>
    public bool Innate = false;

    /// <summary>Lent by the Collegium for one expedition. Casting it earns no mastery.</summary>
    public bool OnLoan = false;
}

/// <summary>
/// Abstract base for anything castable. Concrete subclass is <see cref="CardHalf"/>;
/// future ability types (companion actions, building activations) may also derive
/// from this so they share the same cost / condition / targeting / effect pipeline.
/// </summary>
public abstract class Ability
{
    /// <summary>Display name for this ability.</summary>
    public string Name;

    /// <summary>Speed at which the ability may be played. See <see cref="PlaySpeed"/>.</summary>
    public PlaySpeed Speed = PlaySpeed.Studied;

    /// <summary>Costs that must be paid to cast (mana, life, exile-a-card, etc.). Empty array means free.</summary>
    public ICost[] Costs = Array.Empty<ICost>();

    /// <summary>Pre-cast validation checks (target on tile, caster has element nearby, etc.). Empty array means always legal.</summary>
    public ICondition[] Conditions = Array.Empty<ICondition>();

    /// <summary>Targeting selector for this ability. Null when the ability has no targets (e.g. self or global effects).</summary>
    public ITargetSelector Targeting;

    /// <summary>Ordered effects to resolve on cast. Effects within the array resolve top-to-bottom.</summary>
    public IEffect[] Effects = Array.Empty<IEffect>();

    /// <summary>
    /// Returns true when the caster currently satisfies every condition AND can pay every cost.
    /// Conditions are checked first by convention, since they're cheaper than cost-payment validation.
    /// </summary>
    /// <param name="s">Active game state.</param>
    /// <param name="caster">The entity attempting to play this ability.</param>
    public virtual bool CanPlay(GameState s, Entity caster)
    {
        // NOTE: Conditions first, costs second. Cheaper checks gate the more expensive ones.
        foreach (var cond in Conditions)
            if (!cond.IsSatisfied(s, caster)) return false;

        foreach (var cost in Costs)
            if (!cost.CanPay(s, caster)) return false;

        return true;
    }
}

/// <summary>
/// One playable half of a <see cref="Card"/> (top or bottom). Holds rules text, school,
/// element tags, an optional channeled variant, and the snapshot function used to freeze
/// the effect's parameters at cast time so subsequent state changes don't mutate the
/// in-flight resolution.
/// </summary>
public sealed class CardHalf : Ability
{
    /// <summary>A fight-long effect ("for the rest of the fight"): once it has been cast,
    /// this half (every copy of this card's half) cannot be cast again this fight,
    /// because a second cast would buy nothing. JSON: "once_per_fight": true on the half
    /// (or set by an upgrade rung). Tracked on GameState.OncePerFightSpent.</summary>
    public bool OncePerFight;

    /// <summary>Back-pointer to the Card this half belongs to. Used for zone-transition bookkeeping.</summary>
    public Card OwnerCard;

    /// <summary>
    /// The JSON blueprint id this half was compiled from (e.g. "enchanter_snare_glyph"),
    /// stamped by <c>JsonCardLoader.BuildCard</c>. Distinct from <see cref="Name"/>, which
    /// is a display string and is localisable. Anything that must survive a rename or a
    /// translation keys off this. The glyph cipher seeds from it.
    /// </summary>
    public string SourceCardId = "";

    /// <summary>Which half of the card this is: <c>"top"</c> or <c>"bottom"</c>. Stamped alongside <see cref="SourceCardId"/>.</summary>
    public string SourceHalf = "";

    /// <summary>When true, resolving this half sends the owning Card to the graveyard. False for cards that bounce back to hand or stick around as persistent effects.</summary>
    public bool ConsumesCardOnResolve = true;

    /// <summary>
    /// Snapshot factory invoked at cast time. Captures any data the effect needs from
    /// the current game state (target position, attunement counts, etc.) so the resolution
    /// is deterministic even if the world changes between cast and resolve.
    /// </summary>
    public Func<GameState, Entity, EffectSnapshot> MakeSnapshot = (s, c) => new EffectSnapshot();

    /// <summary>
    /// When true, this half can be channeled: the player spends 1 extra mana
    /// to cast the next upgrade stage of this half instead of the base version.
    /// </summary>
    public bool CanChannel = true;

    /// <summary>Human-readable rules text shown on the card face. Authoritative source is the JSON's `rules_text` field.</summary>
    public string RulesText = "";

    /// <summary>Tile-tooltip text for a glyph this half prepares: what the glyph does when it
    /// goes off, never how it is cast. Tokens such as {damage} are filled from the live glyph,
    /// so a number-only upgrade needs no new text. Authored as `glyph_text`.</summary>
    public string GlyphText = "";

    /// <summary>Optional override for the tooltip's trigger line (`glyph_trigger`), for glyphs
    /// the engine models with a Manual or otherwise unreadable trigger.</summary>
    public string GlyphTriggerText = "";

    /// <summary>School this half belongs to. May differ from the parent Card's primary school for multi-school cards.</summary>
    public CardSchool School;

    /// <summary>Pre-cast requirement keys (`"fire_tile"`, `"ally_adjacent"`, etc.) consulted by the UI to grey out illegal plays before <see cref="Ability.CanPlay"/> runs.</summary>
    public string[] Requirements;

    /// <summary>
    /// Element tags for this half (e.g. <c>"fire"</c>, <c>"ice"</c>, <c>"storm"</c>, <c>"stone"</c>).
    /// Read at cast time by the attunement system, by buff systems, and by element-aware
    /// targeting selectors. Empty array is valid (see schema documentation).
    /// </summary>
    public string[] Tags = Array.Empty<string>();

    /// <summary>Optional visual override from the JSON "vfx" block (spell_vfx_pipeline_v1
    /// §4): <c>archetype</c> forces the travel visual ("bolt"|"arc"|"burst"|"impact"|"none")
    /// regardless of Delivery; <c>style</c> names a palette in VfxLibrary ("fire", "void",
    /// "holy", …) and/or an authored scene key. Null = derive from Delivery, element tags
    /// and school. Upgrade patches can target "vfx.style" like any other field.</summary>
    public string VfxArchetype;
    public string VfxStyle;

    /// <summary>
    /// Convenience accessor for the mana component of <see cref="Ability.Costs"/>.
    /// Returns 0 if no <see cref="ManaCost"/> is present in the cost array.
    /// </summary>
    public int ManaCost
    {
        get
        {
            foreach (var c in Costs)
                if (c is ManaCost m) return m.Amount;
            return 0;
        }
    }
}
