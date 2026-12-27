using Godot;
using System.Collections.Generic;

// ============================================================
// OverworldSpellManager.cs  (S1+S2, 2026-07-15)
//
// Purpose:        The overworld casting engine for one expedition:
//                 castable-list resolution (school innates +
//                 prepared spells), the casting state machine
//                 (Idle → Targeting → resolve), Essence accounting
//                 with the corrupted-ground surcharge, once-per-
//                 expedition caps, and the EffectKey dispatcher:
//                 bespoke key per spell, the enemy-archetype
//                 dispatcher shape. World mutation lives in
//                 ExpeditionManager's Spell* façade; timed effect
//                 windows live in OverworldSpellEffects; this node
//                 owns the decisions, not the world.
//
//                 Attunements: applied as passive fog effects
//                 after each party move (ApplyAttunement).
//                 Silhouettes they create become Charted through
//                 the standard WriteVisibleToWorld pass: an
//                 attunement charts terrain along the route, per
//                 G2 (terrain shape, never contents).
//
//                 S4 (2026-07-16): Identify lands through the
//                 ScoutReportPanel seam (the last authored-but-
//                 unbuilt key; the registry's 36 are now all
//                 live); scroll casting (Essence-free, consumed
//                 on SUCCESSFUL resolve only; G5: an aborted
//                 targeting session spends nothing); Speak with
//                 the Fallen occasionally teaches a working
//                 (SpellAcquisition).
//                 S5 (2026-07-16): the witness stub is REAL now.
//                 Overt/Grand casts in kingdom territory emit §6a
//                 deeds (SpellcraftAid/Transgression via the
//                 ExpeditionManager façade), and casting from
//                 tier-3 corrupted ground applies the R15
//                 deterministic exposure (warned pre-cast).
//                 Unknown EffectKeys still render greyed out,
//                 so data may lead implementation safely.
// Layer:          System
// Collaborators:  ExpeditionManager.cs (façade + lifecycle),
//                 OverworldSpellRegistry.cs (definitions),
//                 OverworldSpellEffects.cs (timed windows),
//                 GrimoireState (save data), GrimoirePanel.cs (UI)
// See:            overworld_spell_system_v1_1.docx §4–§7, §12–§13
// ============================================================

/// <summary>Casting engine for overworld spells. One per expedition scene,
/// child of ExpeditionManager. See header for scope.</summary>
public partial class OverworldSpellManager : Node2D
{
    /// <summary>Base per-expedition Essence pool (§5 Group D starting value).</summary>
    public const int BaseEssencePool = 10;

    private enum CastState { Idle, Targeting, PathTargeting }

    private ExpeditionManager _expedition;
    private OverworldHexGrid _grid;

    // ── Step 4b (convergence spec): injected queries + fog write seam ────
    // Spell rules read DATA through these (wired by ExpeditionManager at
    // creation); null falls back to node reads. FogWrite is load-bearing, not
    // hygiene: the attunement senses used to write hex.Fog directly, which
    // after Step 1 bypassed the fog MODEL; the next UpdateVision pass would
    // stomp a sense's silhouette back to Hidden. Routing writes through the
    // seam (model + mirror) fixes that regression.

    /// <summary>World tile at a grid-local coord, or null off-world.</summary>
    public System.Func<Vector2I, WorldTile?> TileQuery;

    /// <summary>Fog at a grid-local coord (the ExpeditionFogModel).</summary>
    public System.Func<Vector2I, OverworldHex.FogState> FogQuery;

    /// <summary>Effective overlay at a grid-local coord (the WindowOverlayModel).</summary>
    public System.Func<Vector2I, TileOverlay> OverlayQuery;

    /// <summary>Write fog through FogOfWarManager.SetFog (model first, mirror second).</summary>
    public System.Action<Vector2I, OverworldHex.FogState> FogWrite;
    private GrimoireState _grimoire;
    private string _school = "";

    private CastState _state = CastState.Idle;
    private OverworldSpellDefinition _targetingSpell;
    private readonly List<Vector2I> _validTargets = new();
    private readonly List<OverworldHex> _highlighted = new();

    /// <summary>Raised whenever the targetable set changes: the tiles in local
    /// coords, or an empty list when targeting ends. The 2D grid paints its own
    /// hex children; the 3D view has no hex nodes to paint, so it subscribes to
    /// this instead.
    ///
    /// <para>Added 2026-09-21. Targeting highlights were 2D-only, which meant a
    /// player using the 3D view could arm a tile-targeted spell and see no range
    /// at all. Another injected hook rather than a second painter, matching
    /// TileQuery / FogQuery / StrideLockQuery above.</para></summary>
    public System.Action<List<Vector2I>, List<Vector2I>> TargetTilesChanged;

    // ── S3: path targeting (Bone Scout, Beast Envoy) ─────────────────────
    private readonly List<Vector2I> _path = new();
    private int _pathMax;

    /// <summary>S3 (Emulate): cost override consumed at the next resolve.</summary>
    private int? _costOverride = null;

    /// <summary>S4 (scrolls): the spell id being cast FROM A SCROLL right
    /// now, or null. While set for a definition, its Essence gates vanish
    /// (scrolls bypass the pool entirely, §8a, surcharge included: the
    /// surcharge is an Essence cost and there is no Essence cost). The
    /// scroll is consumed only on a successful resolve; every cancel or
    /// refuse path clears the flag and spends nothing (G5).</summary>
    private string _scrollSpellId = null;

    private bool IsScrollCast(OverworldSpellDefinition def)
        => _scrollSpellId != null && def != null && _scrollSpellId == def.Id;

    /// <summary>S3 (Minor Working): the option picked from the popup.</summary>
    private int _minorChoice = 0;
    private PopupMenu _minorMenu;

    /// <summary>EffectKeys the S2 dispatcher implements. A definition outside
    /// this set is authored-but-not-yet-built: shown greyed out.</summary>
    private static readonly HashSet<string> ImplementedKeys = new()
    {
        // S2
        "force_path", "tremorsense", "scrying_lens", "verdant_passage",
        "ember_ward", "ley_tap",
        "mending_cant", "purifying_rite", "wayfarers_beacon", "campward",
        // S3
        "retrace", "auspice", "stasis_snare",
        "veil", "parley_compulsion", "beguile",
        "thornwall", "fulminant_charge", "deploy_waystation", "clockwork_skimmer",
        "speak_fallen", "bone_scout", "beast_envoy", "pallid_bargain",
        "minor_working", "emulate", "attuned_recall",
        // S4: the ScoutReportPanel seam exists now; the G5 gap is closed.
        "identify",
    };

    /// <summary>Attunement keys applied. All eight schools as of S3.</summary>
    private static readonly HashSet<string> ImplementedAttunements = new()
    {
        "elemental_sense", "wildsense", "deathsight",     // fog effects
        "foreboding", "true_names",                        // token-vision flags
        "surveyors_eye", "arcane_literacy",                // tooltip extras
        "versatility",                                     // tax waiver (+slot, S4 UI)
    };
    private bool _warnedUnbuiltAttunement = false;

    private bool IsAdept => _school == "Adept";

    public bool IsTargeting => _state == CastState.Targeting;

    // ════════════════════════════════════════════════════════════════════
    // Lifecycle
    // ════════════════════════════════════════════════════════════════════

    /// <summary>Wire references and (on a FRESH deploy only) reset the
    /// expedition-scoped spell state. Combat/negotiation returns keep the
    /// pool, cast counts, and beacons; they ride the save.</summary>
    public void Initialize(ExpeditionManager expedition, OverworldHexGrid grid,
                           GrimoireState grimoire, bool freshDeploy)
    {
        _expedition = expedition;
        _grid = grid;
        _grimoire = grimoire;
        _school = SaveManager.ActiveSave?.Cycle?.SelectedSchool ?? "";

        GrimoireState.AssertRoundTripOnce();
        OverworldSpellRegistry.EnsureLoaded();

        if (freshDeploy)
        {
            _grimoire.BeginExpedition(BaseEssencePool);
            OverworldSpellEffects.Clear();
        }

        // Redraw persisted beacons (survive combat round-trips + saves).
        foreach (var mark in _grimoire.ActiveBeacons)
        {
            var parts = mark.Split(',');
            if (parts.Length == 2 &&
                int.TryParse(parts[0], out int col) && int.TryParse(parts[1], out int row))
                _expedition.SpellDrawBeaconMarker(_expedition.WindowRef.LocalOf(col, row));
        }

        // S3: redraw waystations, and remnants when someone can use them.
        foreach (var mark in _grimoire.ActiveWaystations)
        {
            var parts = mark.Split(',');
            if (parts.Length == 2 &&
                int.TryParse(parts[0], out int col) && int.TryParse(parts[1], out int row))
                _expedition.SpellDrawWaystationMarker(
                    _expedition.WindowRef.LocalOf(col, row), col, row);
        }
        if (HasNecromancerAccess())
            foreach (var mark in _grimoire.ActiveRemnants)
            {
                var parts = mark.Split(',');
                if (parts.Length == 2 &&
                    int.TryParse(parts[0], out int col) && int.TryParse(parts[1], out int row))
                    _expedition.SpellDrawRemnantMarker(_expedition.WindowRef.LocalOf(col, row));
            }

        // S3: attunement vision flags, set once per scene build (Clear() on a
        // fresh deploy has already run above, so these survive it).
        var att = OverworldSpellRegistry.AttunementFor(_school);
        OverworldSpellEffects.ForebodingVision = att?.EffectKey == "foreboding";
        OverworldSpellEffects.TrueNamesVision = att?.EffectKey == "true_names";

        GD.Print($"[Grimoire] School={_school}, Essence {_grimoire.EssenceCurrent}/{_grimoire.EssenceMax}, " +
                 $"known={_grimoire.KnownSpellIds.Count}, prepared={_grimoire.PreparedSpellIds.Count}" +
                 $"{(freshDeploy ? " (fresh pool)" : " (restored)")}.");
    }

    // ════════════════════════════════════════════════════════════════════
    // Castable list + gating
    // ════════════════════════════════════════════════════════════════════

    /// <summary>The spells this expedition can cast right now: the school's
    /// innates (always prepared, no slots) + the prepared loadout. DebugMode
    /// additionally exposes every implemented spell in the registry: the S1
    /// "debug-cast from console" path, panel edition.</summary>
    public List<OverworldSpellDefinition> CastableSpells()
    {
        var result = new List<OverworldSpellDefinition>();
        var seen = new HashSet<string>();

        void Add(OverworldSpellDefinition d)
        {
            if (d != null && !d.IsAttunement && seen.Add(d.Id))
                result.Add(d);
        }

        foreach (var innate in OverworldSpellRegistry.InnatesFor(_school))
            Add(innate);
        foreach (var id in _grimoire.PreparedSpellIds)
            Add(OverworldSpellRegistry.Get(id));

        // S3 (§4a): active-party companions of another school grant that
        // school's innates at +1 Essence (off-caster tax; waived for the
        // Adept). They occupy no slots and leave when the companion leaves.
        // Losing your only Enchanter mid-expedition removes Veil. Intended.
        foreach (string school in ActiveCompanionSchools())
            if (school != _school)
                foreach (var innate in OverworldSpellRegistry.InnatesFor(school))
                    Add(innate);

        if (PlayerSession.DebugMode)
            foreach (var d in OverworldSpellRegistry.All.Values)
                if (ImplementedKeys.Contains(d.EffectKey))
                    Add(d);

        return result;
    }

    /// <summary>Full Essence cost right now: base + off-caster tax (+1 for a
    /// non-General spell outside the wizard's school, companion-granted or
    /// debug; waived for the Adept, §7h) + corrupted-ground surcharge
    /// (casting FROM a tile of corruption tier T costs +T, §5), less held
    /// ground's discount (casting from a province held for its benefits costs
    /// 1 less, never below 1: provinces 7i, PR46).</summary>
    public int CastCostOf(OverworldSpellDefinition def)
    {
        int full = def.EssenceCost + OffCasterTax(def) + CorruptionSurcharge() + ReachSurcharge(def);
        return full - HeldGroundDiscount(full);
    }

    /// <summary>SP2 (ruled 2026-11-10): the castle is the focal point spells are cast from. A
    /// field party beyond the castle's reach pays 1 more Essence for any spell that costs
    /// Essence at all. 0 within reach, on a castle run, and for a free spell.</summary>
    public int ReachSurcharge(OverworldSpellDefinition def)
        => def != null && def.EssenceCost > 0 && _expedition != null
           && _expedition.SpellBeyondCastleReach() ? 1 : 0;

    /// <summary>Provinces 7i (PR46): the Essence off a cast of the given full cost made
    /// from a tile of a province held for its benefits, the mirror of corrupted ground's
    /// surcharge: ProvinceBenefits.HeldCastDiscount, never taking the cost below 1. 0
    /// anywhere else. The Grimoire's rows and card show it beside the surcharge.</summary>
    public int HeldGroundDiscount(int fullCost)
    {
        if (fullCost <= 1 || _expedition?.WindowRef == null
            || !_expedition.WindowRef.TryLocalToWorld(_expedition.PartyLocal, out int col, out int row)
            || !ProvinceBenefits.HeldForBenefitsAt(SaveManager.ActiveSave?.Cycle, col, row))
            return 0;
        return Mathf.Min(ProvinceBenefits.HeldCastDiscount, fullCost - 1);
    }

    /// <summary>S3: the off-caster tax for one spell (0 or 1).</summary>
    public int OffCasterTax(OverworldSpellDefinition def)
        => (def.School != "General" && def.School != _school && !IsAdept) ? 1 : 0;

    public int CorruptionSurcharge() => _expedition?.SpellCorruptionTierAtParty() ?? 0;

    /// <summary>S5 (R15, G5): the pre-cast warning the detail card shows
    /// when the party stands on tier-3 corrupted ground: every cast from
    /// here sears the party. Null when it doesn't apply.</summary>
    public string ExposureWarning()
        => CorruptionSurcharge() >= 3
            ? $"tier-3 ground: every cast here sears the party (−{_expedition?.Tier3CastExposureHP ?? 4} HP)"
            : null;

    /// <summary>Schools of usable active-party companions.</summary>
    private List<string> ActiveCompanionSchools()
    {
        var result = new List<string>();
        var save = SaveManager.ActiveSave;
        if (save == null)
            return result;
        foreach (var id in CompanionRoster.RunRosterIds(save))
        {
            var c = save.Companions.Find(x => x.Id == id && x.IsRecruited &&
                                              !x.IsPermadead && !x.IsInjured);
            if (c != null && !string.IsNullOrEmpty(c.School) && !result.Contains(c.School))
                result.Add(c.School);
        }
        return result;
    }

    /// <summary>Necromancer spells need Remnants; markers draw when anyone
    /// aboard can cast from them.</summary>
    private bool HasNecromancerAccess()
        => _school == "Necromancer" ||
           ActiveCompanionSchools().Contains("Necromancer") ||
           PlayerSession.DebugMode;

    /// <summary>Party stands on or beside a Remnant (world-coord marks).</summary>
    private bool NearRemnant()
    {
        if (_grimoire.ActiveRemnants.Count == 0)
            return false;
        if (!_expedition.WindowRef.TryLocalToWorld(_expedition.PartyLocal, out int pc, out int pr))
            return false;
        foreach (var mark in _grimoire.ActiveRemnants)
        {
            var parts = mark.Split(',');
            if (parts.Length == 2 &&
                int.TryParse(parts[0], out int c) && int.TryParse(parts[1], out int r) &&
                _expedition.WorldRef.HexDistance(pc, pr, c, r) <= 1)
                return true;
        }
        return false;
    }

    private bool OnRuins()
    {
        if (TileQuery != null)
        {
            var t = TileQuery(_expedition.PartyLocal);
            return t.HasValue && t.Value.Terrain == OverworldHex.TerrainType.Ruins;
        }
        return _grid.Hexes.TryGetValue(_expedition.PartyLocal, out var h) &&
               h.Terrain == OverworldHex.TerrainType.Ruins;
    }

    // ── Step 4b: data-first tile predicates (node fallback) ──────────────

    /// <summary>Terrain at a grid-local coord: world when wired, node otherwise,
    /// Grassland if neither knows it.</summary>
    private OverworldHex.TerrainType TerrainOf(Vector2I coord, OverworldHex node)
    {
        if (TileQuery != null)
        {
            var t = TileQuery(coord);
            return t.HasValue ? t.Value.Terrain : OverworldHex.TerrainType.Grassland;
        }
        return node?.Terrain ?? OverworldHex.TerrainType.Grassland;
    }

    /// <summary>Force Path target test: adjacent impassable ground (water/mountain).</summary>
    private bool ImpassableAt(Vector2I coord, OverworldHex node)
    {
        if (TileQuery != null)
        {
            var t = TileQuery(coord);
            return t.HasValue &&
                   (t.Value.IsWater || t.Value.Terrain == OverworldHex.TerrainType.Mountain);
        }
        return node != null &&
               (node.IsWater || node.Terrain == OverworldHex.TerrainType.Mountain);
    }

    /// <summary>Thornwall target test: walkable land.</summary>
    private bool LandAt(Vector2I coord, OverworldHex node)
    {
        if (TileQuery != null)
        {
            var t = TileQuery(coord);
            return t.HasValue && t.Value.IsLand;
        }
        return node != null && node.IsLand;
    }

    /// <summary>Fog at a grid-local coord: model when wired, node mirror otherwise.</summary>
    private OverworldHex.FogState FogOf(Vector2I coord, OverworldHex node)
        => FogQuery != null ? FogQuery(coord)
         : node != null ? node.Fog
         : OverworldHex.FogState.Hidden;

    /// <summary>Effective POI at a grid-local coord: overlay model when wired,
    /// node mirror otherwise.</summary>
    private TileOverlay OverlayOf(Vector2I coord, OverworldHex node)
        => OverlayQuery != null ? OverlayQuery(coord)
         : node != null ? new TileOverlay { Poi = node.POI, Consumed = node.POIConsumed }
         : TileOverlay.None;

    /// <summary>Write fog through the model seam when wired (so it survives the next
    /// UpdateVision), else straight to the node mirror as isolation fallback.</summary>
    private void SetFogAt(Vector2I coord, OverworldHex node, OverworldHex.FogState state)
    {
        if (FogWrite != null)
        {
            FogWrite(coord, state);
        }
        else if (node != null)
        {
            node.Fog = state;
            node.RefreshVisuals();
        }
    }

    /// <summary>Null when castable; otherwise the human-readable reason the
    /// Grimoire panel shows (and disables the button with).</summary>
    /// <summary>Mobile Fortress §3.4: set by ExpeditionManager to report that the
    /// castle is mid-stride. While it returns true the Grimoire seals: no overworld
    /// casting until the castle halts (the wizard's hands are on the helm). Armed/
    /// passive charges already active are unaffected; only NEW casts lock.</summary>
    public System.Func<bool> StrideLockQuery;

    public string CastBlockReason(OverworldSpellDefinition def)
        => CastBlockReason(def, ignoreEssence: IsScrollCast(def));

    /// <summary>S4: the ignoreEssence form serves scrolls: contextual gates
    /// and once-per-expedition caps still bind (a Retrace scroll cannot
    /// break the G1 hard cap), but the pool is irrelevant.</summary>
    public string CastBlockReason(OverworldSpellDefinition def, bool ignoreEssence)
    {
        // §3.4: the Grimoire seals while the castle strides (only casting locks;
        // armed charges persist). Checked first so every spell greys uniformly.
        if (StrideLockQuery != null && StrideLockQuery())
            return "the castle must halt to channel";
        if (!ImplementedKeys.Contains(def.EffectKey))
            return "not yet implemented";
        if (def.OncePerExpedition &&
            _grimoire.PerExpeditionCastCounts.TryGetValue(def.Id, out int n) && n > 0)
            return "already cast this expedition";
        if (!ignoreEssence && CastCostOf(def) > _grimoire.EssenceCurrent)
            return "not enough Essence";

        // S3: contextual requirements, surfaced before the button is pressed (G5).
        switch (def.EffectKey)
        {
            case "retrace" when !_expedition.CanRetrace:
                return "no step to retrace";
            case "ember_ward" when _expedition.SpellFieldRules && OverworldSpellEffects.ClearSkiesArmed:
                return "already armed";
            case "bone_scout" when _expedition.SpellFieldRules && OverworldSpellEffects.NextFightMult < 1f:
                return "the fallen are already raised";
            case "bone_scout" when !NearRemnant():
                return "no Remnant within reach";
            case "speak_fallen" when !NearRemnant() && !OnRuins():
                return "no Remnant or ruin here";
            case "parley_compulsion" when _grimoire.ParleyArmed:
                return "already armed";
            case "beguile" when _grimoire.BeguileArmed:
                return "already armed";
            case "campward" when OverworldSpellEffects.CampwardArmed:
                return "already armed";
            case "pallid_bargain" when _expedition.CurrentHP <= (int)def.Param("hp", 4):
                return "not enough blood to bargain";
            case "emulate" when EmulateTarget() == null:
                return "nothing to emulate";
        }
        return null;
    }

    /// <summary>S3 (Emulate): the recastable last spell, or null.</summary>
    private OverworldSpellDefinition EmulateTarget()
    {
        var last = OverworldSpellRegistry.Get(_grimoire.LastCastSpellId);
        if (last == null || last.EffectKey == "emulate" ||
            !ImplementedKeys.Contains(last.EffectKey))
            return null;
        return last;
    }

    // ════════════════════════════════════════════════════════════════════
    // Casting state machine
    // ════════════════════════════════════════════════════════════════════

    /// <summary>Panel entry point: begin targeting (Tile spells) or resolve
    /// immediately (None spells).</summary>
    public void RequestCast(string spellId)
    {
        if (_expedition == null || _expedition.ExpeditionComplete)
            return;
        var def = OverworldSpellRegistry.Get(spellId);
        if (def == null)
            return;

        _scrollSpellId = null; // a normal cast supersedes any stale scroll flag

        string block = CastBlockReason(def);
        if (block != null)
        {
            _expedition.SpellInfo($"{def.Name}: {block}.");
            return;
        }

        CancelTargeting(null); // one targeting session at a time

        // S3 (Emulate): recast the last spell at its cost +1. It inherits the
        // original's flow (targeting and all), Magnitude, and echo profile.
        // Once-per-expedition caps still bind the recast (Retrace stays hard).
        if (def.EffectKey == "emulate")
        {
            var target = EmulateTarget();
            if (target == null)
            { _expedition.SpellInfo("Emulate: nothing to emulate."); return; }
            string tBlock = CastBlockReason(target);
            if (tBlock != null && tBlock != "not enough Essence")
            { _expedition.SpellInfo($"Emulate → {target.Name}: {tBlock}."); return; }
            int full = target.EssenceCost + 1 + CorruptionSurcharge();
            int cost = full - HeldGroundDiscount(full);   // provinces 7i (PR46)
            if (cost > _grimoire.EssenceCurrent)
            { _expedition.SpellInfo("Emulate: not enough Essence."); return; }
            _costOverride = cost;
            RouteCast(target);
            return;
        }

        // S3 (Minor Working): a popup picks the working before anything casts.
        if (def.EffectKey == "minor_working")
        {
            ShowMinorWorkingMenu(def);
            return;
        }

        RouteCast(def);
    }

    /// <summary>S4 (§8a): cast from a scroll: any school, no Essence, the
    /// scroll consumed on a successful resolve. Contextual gates and
    /// once-per-expedition caps still bind; Magnitude and (S5) echoes are
    /// the spell's own; an Overt scroll cast is still witnessed.</summary>
    public void RequestScrollCast(string spellId)
    {
        if (_expedition == null || _expedition.ExpeditionComplete)
            return;
        var def = OverworldSpellRegistry.Get(spellId);
        if (def == null)
            return;
        if (!_grimoire.ScrollInventory.TryGetValue(spellId, out int held) || held <= 0)
            return;

        CancelTargeting(null); // one targeting session at a time
        _scrollSpellId = spellId;

        string block = CastBlockReason(def, ignoreEssence: true);
        if (block != null)
        {
            _scrollSpellId = null;
            _expedition.SpellInfo($"{def.Name} (scroll): {block}.");
            return;
        }

        // Emulate-from-scroll is nonsense (a scroll of "recast the last
        // spell" would dodge the +1 price); Minor Working keeps its menu.
        if (def.EffectKey == "emulate")
        {
            _scrollSpellId = null;
            _expedition.SpellInfo("Emulate cannot be scribed. The scroll would have nothing to remember.");
            return;
        }
        if (def.EffectKey == "minor_working")
        {
            ShowMinorWorkingMenu(def); // the scroll flag rides into the menu's resolve
            return;
        }

        RouteCast(def);
    }

    /// <summary>Send a validated cast down its targeting flow.</summary>
    private void RouteCast(OverworldSpellDefinition def)
    {
        if (def.TargetingType == "Tile")
            BeginTargeting(def);
        else if (def.TargetingType == "Path")
            BeginPathTargeting(def);
        else
            ResolveCast(def, _expedition.PartyLocal);
    }

    /// <summary>S3 (Minor Working, Adept): heal · chart · ward. Never the
    /// best tool, always a tool. The chart option enters tile targeting.</summary>
    private void ShowMinorWorkingMenu(OverworldSpellDefinition def)
    {
        if (_minorMenu == null)
        {
            _minorMenu = new PopupMenu { Name = "MinorWorkingMenu" };
            _minorMenu.AddItem("Mend: heal 3 party HP", 0);
            _minorMenu.AddItem("Glimpse: see what one site within 4 tiles is", 1);
            _minorMenu.AddItem("Ward: no terrain drain for 3 steps", 2);
            AddChild(_minorMenu);
            _minorMenu.IdPressed += id =>
            {
                var mw = OverworldSpellRegistry.Get("minor_working");
                if (mw == null || CastBlockReason(mw) != null)
                    return;
                _minorChoice = (int)id;
                if (_minorChoice == 1)
                    BeginTargeting(mw);      // adjacent Unseen hex
                else
                    ResolveCast(mw, _expedition.PartyLocal);
            };
        }
        _minorMenu.PopupCentered();
    }

    private void BeginTargeting(OverworldSpellDefinition def)
    {
        _validTargets.Clear();
        CollectValidTargets(def, _validTargets);
        if (_validTargets.Count == 0)
        {
            _costOverride = null;  // an Emulate that found no target charges nothing
            _scrollSpellId = null; // a scroll with no target stays in the satchel
            _expedition.SpellInfo($"{def.Name}: no valid target in range.");
            return;
        }

        _targetingSpell = def;
        _state = CastState.Targeting;

        foreach (var coord in _validTargets)
        {
            if (!_grid.Hexes.TryGetValue(coord, out var hex))
                continue;
            var highlight = new Polygon2D
            {
                Polygon = OverworldHex.MakeHexPoints(OverworldHex.GetHexSize()),
                Color = UITheme.SpellTargetHighlight,
                ZIndex = 4,
                Name = "SpellTargetHighlight",
            };
            hex.AddChild(highlight);
            _highlighted.Add(hex);
        }

        TargetTilesChanged?.Invoke(new List<Vector2I>(_validTargets), new List<Vector2I>());

        _expedition.SpellInfo($"{def.Name}: choose a target (right-click or Esc to cancel).");
    }

    /// <summary>Per-EffectKey target validity. Targets are LOADED hexes only,
    /// and every S2 range (≤6) sits far inside the loaded window (R=12).</summary>
    private void CollectValidTargets(OverworldSpellDefinition def, List<Vector2I> into)
    {
        var party = _expedition.PartyLocal;
        var world = _expedition.WorldRef;
        var window = _expedition.WindowRef;

        foreach (var kvp in _grid.Hexes)
        {
            var coord = kvp.Key;
            int dist = _grid.Distance(party, coord);
            if (def.Range > 0 && dist > def.Range)
                continue;

            // SP3: in the field these spells aim at sites, guards and ground.
            if (_expedition.SpellFieldRules && FieldTarget(def, coord, dist, kvp.Value, into))
                continue;

            switch (def.EffectKey)
            {
                case "force_path":
                    // Adjacent impassable ground (rockfall/water), never the
                    // party's own tile.
                    if (dist == 1 && ImpassableAt(coord, kvp.Value))
                        into.Add(coord);
                    break;

                case "scrying_lens":
                    // Any already-Charted (or Explored) tile within range,
                    // the leapfrog anchor (G2: charts, never explores).
                    if (window.TryLocalToWorld(coord, out int c, out int r) &&
                        world.GetTile(c, r).Discovery != TileDiscovery.Unseen)
                        into.Add(coord);
                    break;

                case "clockwork_skimmer":
                    // Fire-and-forget: any loaded tile in range, no anchor
                    // requirement. It pays for the freedom in reach.
                    into.Add(coord);
                    break;

                case "thornwall":
                    // Adjacent land the wall can take root in.
                    if (dist == 1 && LandAt(coord, kvp.Value))
                        into.Add(coord);
                    break;

                case "stasis_snare":
                    // A visible patrol's tile.
                    if (_expedition.VisiblePatrolCoords().Contains(coord))
                        into.Add(coord);
                    break;

                case "minor_working":
                    // Glimpse: an adjacent world-Unseen hex.
                    if (dist == 1 &&
                        window.TryLocalToWorld(coord, out int mc, out int mr) &&
                        world.GetTile(mc, mr).Discovery == TileDiscovery.Unseen)
                        into.Add(coord);
                    break;

                case "identify":
                    // S4 (§7b): a VISIBLE, unconsumed combat site (Prison
                    // gaols route through the same scout report). Revealed
                    // only: a silhouette shows terrain, never its POI (G2).
                    // Step 4b: fog + POI from the models.
                    var idFog = FogQuery != null ? FogQuery(coord) : kvp.Value.Fog;
                    var idPoi = OverlayQuery != null
                        ? OverlayQuery(coord)
                        : new TileOverlay { Poi = kvp.Value.POI, Consumed = kvp.Value.POIConsumed };
                    if (idFog == OverworldHex.FogState.Revealed &&
                        !idPoi.Consumed && _expedition.SpellSiteKnown(coord) &&
                        (idPoi.Poi == OverworldHex.POIType.Combat ||
                         idPoi.Poi == OverworldHex.POIType.Prison))
                        into.Add(coord);
                    break;
            }
        }
    }

    /// <summary>SP3: field targeting. True when this spell's targets are decided here (the
    /// tile is added to <paramref name="into"/> when it is one), false to fall through to the
    /// older rules.</summary>
    private bool FieldTarget(OverworldSpellDefinition def, Vector2I coord, int dist,
                             OverworldHex node, List<Vector2I> into)
    {
        switch (def.EffectKey)
        {
            case "beast_envoy":
                if (dist > 0 && LandAt(coord, node))
                    into.Add(coord);
                return true;
            case "tremorsense":
                if (_expedition.SpellIsGuard(coord))
                    into.Add(coord);
                return true;
            case "clockwork_skimmer":
                if (_expedition.SpellIsSmallSite(coord, takeOnly: true))
                    into.Add(coord);
                return true;
            case "wayfarers_beacon":
                if (_expedition.SpellIsSmallSite(coord, takeOnly: false))
                    into.Add(coord);
                return true;
            case "minor_working":
                if (dist <= 4 && _expedition.SpellIsUnknownSite(coord))
                    into.Add(coord);
                return true;
            default:
                return false;
        }
    }

    /// <summary>SP3: the field's effects. <paramref name="handled"/> is false for a spell
    /// that still plays by the older rules.</summary>
    private string DispatchField(OverworldSpellDefinition def, Vector2I target, out bool handled)
    {
        handled = true;
        switch (def.EffectKey)
        {
            case "beast_envoy":
            {
                int steps = (int)def.Param("steps", 6);
                if (!_expedition.SpellLurePatrol(target, steps))
                { _expedition.SpellInfo("Beast Envoy: there is no patrol to lure."); return null; }
                return $"the beast runs, and the nearest patrol follows it for {steps} steps";
            }

            case "scrying_lens":
            {
                int n = _expedition.SpellKnowSites(_expedition.PartyLocal, (int)def.Param("radius", 8), fightsOnly: false);
                if (n == 0)
                { _expedition.SpellInfo("Scrying Lens: nothing unknown within reach."); return null; }
                return $"the lens opens: {n} site(s) known";
            }

            case "speak_fallen":
            {
                int n = _expedition.SpellKnowSites(_expedition.PartyLocal, (int)def.Param("radius", 8), fightsOnly: true);
                return n > 0
                    ? $"the dead name their own: {n} fight(s) known"
                    : "the dead know of no fight near here that you do not";
            }

            case "ley_tap":
            {
                _grid.Hexes.TryGetValue(_expedition.PartyLocal, out var ltHex);
                if (TerrainOf(_expedition.PartyLocal, ltHex) != OverworldHex.TerrainType.ArcaneGround)
                { _expedition.SpellInfo("Ley Tap: must stand on Arcane Ground."); return null; }
                if (_expedition.StepsRemaining < 2)
                { _expedition.SpellInfo("Ley Tap: not half a day left to spend."); return null; }
                _expedition.StepsRemaining -= 2;
                AddEssence(2, "Ley Tap");
                return "half a day drawn down into 2 Essence";
            }

            case "tremorsense":
                return _expedition.SpellShakeGuard(target)
                    ? "the ground heaves: the guard holds only its own tile now"
                    : null;

            case "ember_ward":
                OverworldSpellEffects.ClearSkiesArmed = true;
                return "your next fight will be fought under clear skies";

            case "bone_scout":
                OverworldSpellEffects.NextFightMult = def.Param("mult", 0.85f);
                return "the fallen rise to march with you: your next fight's enemies are weaker";

            case "clockwork_skimmer":
                return _expedition.SpellTakeSite(target);

            case "attuned_recall":
                if (!_expedition.SpellRecallToArrival())
                { _expedition.SpellInfo("Attuned Recall: you are already where you arrived."); return null; }
                return "the party steps back to where it arrived, and no time passes";

            case "wayfarers_beacon":
                return _expedition.SpellWardSite(target)
                    ? "the mark is set: patrols will leave this site alone"
                    : null;

            case "minor_working" when _minorChoice == 1:
                return _expedition.SpellKnowSiteAt(target)
                    ? "a glimpse: the site is known"
                    : null;

            default:
                handled = false;
                return null;
        }
    }

    // ── S3: path targeting (Bone Scout, Beast Envoy) ──────────────────────

    /// <summary>Begin drawing a scout path from the party's tile: click a
    /// hex adjacent to the path's end to extend, click the end again to send
    /// the scout, Esc/right-click to cancel. Live count in the info line.</summary>
    private void BeginPathTargeting(OverworldSpellDefinition def)
    {
        _targetingSpell = def;
        _pathMax = def.Range > 0 ? def.Range : 5;
        _path.Clear();
        _path.Add(_expedition.PartyLocal);
        _state = CastState.PathTargeting;
        RefreshPathHighlights();
        _expedition.SpellInfo($"{def.Name}: draw a path (0/{_pathMax}). Click the last hex to send, right-click to cancel.");
    }

    private void RefreshPathHighlights()
    {
        foreach (var hex in _highlighted)
        {
            hex.GetNodeOrNull("SpellTargetHighlight")?.QueueFree();
            hex.GetNodeOrNull("SpellPathHighlight")?.QueueFree();
        }
        _highlighted.Clear();

        // The drawn path (solid) …
        for (int i = 1; i < _path.Count; i++)
            if (_grid.Hexes.TryGetValue(_path[i], out var hex))
            {
                hex.AddChild(new Polygon2D
                {
                    Polygon = OverworldHex.MakeHexPoints(OverworldHex.GetHexSize()),
                    Color = new Color(UITheme.SpellTargetHighlight, 0.55f),
                    ZIndex = 4,
                    Name = "SpellPathHighlight",
                });
                _highlighted.Add(hex);
            }

        // … and, if it can still grow, the candidate next steps (faint).
        if (_path.Count - 1 < _pathMax)
            foreach (var n in _grid.GetNeighbors(_path[^1]))
            {
                if (_path.Contains(n) || !_grid.Hexes.TryGetValue(n, out var hex))
                    continue;
                hex.AddChild(new Polygon2D
                {
                    Polygon = OverworldHex.MakeHexPoints(OverworldHex.GetHexSize()),
                    Color = UITheme.SpellTargetHighlight,
                    ZIndex = 4,
                    Name = "SpellTargetHighlight",
                });
                _highlighted.Add(hex);
            }

        // The 3D view has no hex nodes to paint, so it is told the same two sets:
        // the candidate next steps as the range, and the drawn path itself.
        var candidates = new List<Vector2I>();
        if (_path.Count - 1 < _pathMax)
            foreach (var n in _grid.GetNeighbors(_path[^1]))
                if (!_path.Contains(n) && _grid.Hexes.ContainsKey(n))
                    candidates.Add(n);
        TargetTilesChanged?.Invoke(candidates, new List<Vector2I>(_path));
    }

    private bool HandlePathClick(Vector2I axial)
    {
        // Click the path's end again → send the scout.
        if (axial == _path[^1] && _path.Count > 1)
        {
            var def = _targetingSpell;
            var path = new List<Vector2I>(_path);
            CancelTargeting(null);
            ResolveCast(def, path[^1], path);
            return true;
        }

        // Extend: adjacent to the end, unvisited, loaded, within length.
        if (_path.Count - 1 < _pathMax &&
            !_path.Contains(axial) &&
            _grid.Hexes.ContainsKey(axial) &&
            _grid.GetNeighbors(_path[^1]).Contains(axial))
        {
            _path.Add(axial);
            RefreshPathHighlights();
            _expedition.SpellInfo($"{_targetingSpell.Name}: path {_path.Count - 1}/{_pathMax}. " +
                                  "Click the last hex to send, right-click to cancel.");
            return true;
        }

        _expedition.SpellInfo("The scout can't reach that. Extend from the path's end.");
        return true;
    }

    /// <summary>Grid click while targeting. Returns true when the click was
    /// consumed (valid or not) so ExpeditionManager doesn't route it to
    /// movement; false when Idle.</summary>
    public bool HandleHexClicked(Vector2I axial)
    {
        if (_state == CastState.PathTargeting)
            return HandlePathClick(axial);
        if (_state != CastState.Targeting)
            return false;

        if (_validTargets.Contains(axial))
        {
            var def = _targetingSpell;
            CancelTargeting(null);
            ResolveCast(def, axial);
        }
        else
        {
            _expedition.SpellInfo("Not a valid target. Right-click or Esc to cancel.");
        }
        return true;
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (_state == CastState.Idle)
            return;
        bool cancel = e is InputEventKey { Pressed: true, Keycode: Key.Escape } ||
                      e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Right };
        if (cancel)
        {
            CancelTargeting("Cast cancelled.");
            GetViewport().SetInputAsHandled();
        }
    }

    private void CancelTargeting(string message)
    {
        foreach (var hex in _highlighted)
        {
            hex.GetNodeOrNull("SpellTargetHighlight")?.QueueFree();
            hex.GetNodeOrNull("SpellPathHighlight")?.QueueFree();
        }
        _highlighted.Clear();
        _validTargets.Clear();
        _path.Clear();
        _targetingSpell = null;
        _state = CastState.Idle;
        TargetTilesChanged?.Invoke(new List<Vector2I>(), new List<Vector2I>());
        if (message != null)
        {
            _costOverride = null;  // an aborted Emulate charges nothing
            _scrollSpellId = null; // an aborted scroll cast consumes nothing (G5)
            _expedition.SpellInfo(message);
        }
    }

    // ════════════════════════════════════════════════════════════════════
    // Resolution + dispatch
    // ════════════════════════════════════════════════════════════════════

    private void ResolveCast(OverworldSpellDefinition def, Vector2I target,
                             List<Vector2I> path = null)
    {
        bool scroll = IsScrollCast(def);

        // Re-validate at resolve, because the surcharge can differ from panel time.
        // (Emulate carries a cost override; its Essence gate was checked at
        // request time against that override, so skip the base-cost gate.
        // Scroll casts have no Essence gate at all, and CastBlockReason already
        // skips it while the scroll flag is set.)
        string block = CastBlockReason(def);
        if (block != null && !(block == "not enough Essence" && _costOverride.HasValue))
        {
            _costOverride = null;
            _scrollSpellId = null; // refused before dispatch, so scroll kept (G5)
            _expedition.SpellInfo($"{def.Name}: {block}.");
            return;
        }

        int cost = scroll ? 0 : (_costOverride ?? CastCostOf(def));
        _costOverride = null;
        if (cost > _grimoire.EssenceCurrent)
        {
            _scrollSpellId = null;
            _expedition.SpellInfo($"{def.Name}: not enough Essence.");
            return;
        }

        string result = Dispatch(def, target, path);
        if (result == null)
        {
            // Effect refused (validation raced): no Essence spent, no
            // scroll consumed (G5: legible costs; you never pay for nothing).
            _scrollSpellId = null;
            _expedition.SpellRefreshHud();
            return;
        }

        int scrollsLeft = 0;
        if (scroll)
        {
            // S4: the scroll is spent HERE, after a successful dispatch,
            // never on a cancel/refuse path.
            _scrollSpellId = null;
            if (_grimoire.ScrollInventory.TryGetValue(def.Id, out int held))
            {
                scrollsLeft = Mathf.Max(0, held - 1);
                if (scrollsLeft > 0)
                    _grimoire.ScrollInventory[def.Id] = scrollsLeft;
                else
                    _grimoire.ScrollInventory.Remove(def.Id);
            }
        }

        _grimoire.EssenceCurrent -= cost;
        Ascension.NoteCast(SaveManager.ActiveSave?.Cycle);   // shardfall H6d (axiom)
        _grimoire.PerExpeditionCastCounts[def.Id] =
            _grimoire.PerExpeditionCastCounts.TryGetValue(def.Id, out int n) ? n + 1 : 1;
        _grimoire.LastCastSpellId = def.Id; // S3: Emulate's memory (scrolls count, "by anyone")
        SaveManager.MarkDirty();

        // S5 (R15): casting FROM tier-3 corrupted ground exposes the party.
        // Deterministic, warned pre-cast in the detail card (G5). Applies to
        // scroll casts too: exposure is standing in the corruption while
        // channeling, not an Essence cost. Can end the expedition.
        string exposure = _expedition.SpellTier3Exposure();
        if (_expedition.ExpeditionComplete)
            return;

        // S5 (§6a): Overt/Grand casts in kingdom territory emit REAL deeds
        // now, and the stub is gone. Only the §6a rows echo (necromantic −,
        // warding-near-settlement +); the toast rides the same info beat.
        string echoToast = null;
        if (def.Magnitude != "Subtle")
        {
            string kid = _expedition.SpellKingdomAtParty();
            if (!string.IsNullOrEmpty(kid))
                echoToast = _expedition.SpellEmitWitnessEcho(def, kid);
        }
        string tail = (exposure != null ? $" {exposure}." : "") +
                      (echoToast != null ? $" {echoToast}" : "");

        if (scroll)
        {
            _expedition.SpellInfo($"{def.Name}: {result} (the scroll crumbles" +
                                  $"{(scrollsLeft > 0 ? $", {scrollsLeft} left" : "")}; no Essence spent.)" + tail);
        }
        else
        {
            int surcharge = cost - def.EssenceCost;
            _expedition.SpellInfo($"{def.Name}: {result} (−{cost} Essence" +
                                  $"{(surcharge > 0 ? $", {surcharge} beyond base" : "")}.)" + tail);
        }

        _expedition.SpellRefreshHud();
    }

    /// <summary>The dispatcher, with a bespoke key per spell. Returns a short result
    /// string for the info line, or null if the effect refused (no charge).</summary>
    private string Dispatch(OverworldSpellDefinition def, Vector2I target,
                            List<Vector2I> path = null)
    {
        var world = _expedition.WorldRef;
        var window = _expedition.WindowRef;

        // SP3: in the field, the rewritten spells resolve here.
        if (_expedition.SpellFieldRules)
        {
            string field = DispatchField(def, target, out bool handled);
            if (handled)
                return field;
        }

        switch (def.EffectKey)
        {
            // ── S3 ────────────────────────────────────────────────────────
            case "retrace":
                return _expedition.SpellRetrace()
                    ? "the last step unhappens: ground and cost restored"
                    : null;

            case "auspice":
            {
                int flagged = _expedition.SpellAuspicePreview();
                return flagged > 0
                    ? $"the next moon shows itself: {flagged} tile(s) marked for the creep"
                    : "the next moon shows itself: the corruption rests near you";
            }

            case "stasis_snare":
                return _expedition.SpellStunPatrolAt(target, (int)def.Param("steps", 6))
                    ? $"the patrol hangs in stilled time for {(int)def.Param("steps", 6)} steps"
                    : null;

            case "veil":
                OverworldSpellEffects.VeilStepsLeft =
                    Mathf.Max(OverworldSpellEffects.VeilStepsLeft, (int)def.Param("steps", 5));
                return $"the party fades from notice for {(int)def.Param("steps", 5)} steps";

            case "parley_compulsion":
                _grimoire.ParleyArmed = true;
                return "the next patrol to find you will talk instead";

            case "beguile":
                _grimoire.BeguileArmed = true;
                return "the next table opens a band more favorable";

            case "thornwall":
                OverworldSpellEffects.AddPatrolBlock(target, (int)def.Param("steps", 8));
                return $"thorns take the ground for {(int)def.Param("steps", 8)} steps";

            case "fulminant_charge":
                OverworldSpellEffects.AddTrap(_expedition.PartyLocal, (int)def.Param("stun", 4));
                return "the charge is set, and the first patrol to walk here will regret it";

            case "deploy_waystation":
                return _expedition.SpellDeployWaystation()
                    ? "the waystation unfolds: one rest, and an anchor while it stands"
                    : null;

            case "clockwork_skimmer":
            {
                if (!window.TryLocalToWorld(target, out int kc, out int kr))
                    return null;
                int charted = _expedition.SpellChartHexRadius(kc, kr, (int)def.Param("radius", 2));
                return $"the skimmer lands: {charted} tile(s) charted";
            }

            case "speak_fallen":
            {
                int exposed = _expedition.SpellChartPatrolPositions();
                string bearing = _expedition.SpellNearestUndiscoveredPoiBearing();

                // S4 (§7c "occasionally yields lore"): sometimes the dead
                // teach. Terrain-flavored roll at the party's tile, so at a
                // ruin that means the Communion-adjacent pool leads.
                string taught = "";
                // Standing Orders O3b (D205): while the interval walks the dead teach nothing. The cast
                // repeats with every dive, and any roll could keep a working for good.
                if (!Interval.Walking(SaveManager.ActiveSave?.Cycle)
                    && GD.Randf() < SpellAcquisition.SpeakFallenDropChance)
                {
                    // Step 4b: terrain from the world (Ruins fallback preserved).
                    var terr = TileQuery != null && TileQuery(_expedition.PartyLocal) is { } sfTile
                        ? sfTile.Terrain
                        : (_grid.Hexes.TryGetValue(_expedition.PartyLocal, out var sfHex)
                            ? sfHex.Terrain : OverworldHex.TerrainType.Ruins);
                    string learned = SpellAcquisition.RollUnknownLearnable(_grimoire, terr);
                    if (learned != "" && SpellAcquisition.Learn(_grimoire, learned))
                        taught = $"; the dead also yield the working of " +
                                 $"{OverworldSpellRegistry.Get(learned)?.Name}. You can prepare it when you next take the field";
                }

                return $"the dead speak: {exposed} patrol(s) betrayed" +
                       (bearing == "" ? "" : $"; {bearing}") + taught;
            }

            case "bone_scout":
            case "beast_envoy":
            {
                if (path == null || path.Count < 2)
                    return null;
                int charted = 0;
                for (int i = 1; i < path.Count; i++)
                    if (window.TryLocalToWorld(path[i], out int sc, out int sr))
                        charted += _expedition.SpellChartHexRadius(sc, sr,
                            (int)def.Param("chartRadius", 0));
                string who = def.EffectKey == "bone_scout" ? "the bones walk" : "the beast runs";
                return $"{who}: {charted} tile(s) charted along the path";
            }

            case "pallid_bargain":
            {
                int hp = (int)def.Param("hp", 4);
                _expedition.CurrentHP -= hp;
                AddEssence((int)def.Param("essence", 3), "Pallid Bargain");
                _expedition.SpellRefreshHud();
                return $"{hp} HP given up for {(int)def.Param("essence", 3)} Essence";
            }

            case "minor_working":
                switch (_minorChoice)
                {
                    case 0:
                        _expedition.SpellHealParty((int)def.Param("heal", 3));
                        return $"the party mends {(int)def.Param("heal", 3)} HP";
                    case 1:
                    {
                        if (!window.TryLocalToWorld(target, out int ac, out int ar))
                            return null;
                        _expedition.SpellChartHexRadius(ac, ar, 0);
                        return "a glimpse past the veil: 1 hex charted";
                    }
                    default:
                        OverworldSpellEffects.AddDrainSuppression("Minor Working",
                            null, (int)def.Param("steps", 3));
                        return $"the ground's bite is dulled for {(int)def.Param("steps", 3)} steps";
                }

            case "attuned_recall":
                return _expedition.SpellRecallBearings() is string b && b != ""
                    ? b : null;

            case "identify":
                // S4 (§7b): reveal a visible combat site's full composition
                // before engaging. The rolled encounter is PINNED, so the
                // scout report on arrival shows the same forces (G5: what
                // the spell showed is what you fight).
                return _expedition.SpellIdentify(target);

            case "force_path":
                return _expedition.SpellForcePath(target)
                    ? "the way is open: rough going, but passable"
                    : null;

            case "tremorsense":
            {
                // W-track re-rule: "the window" → radius 12 of the party
                // (stable under the sliding window).
                var party = _expedition.PartyLocal;
                if (!window.TryLocalToWorld(party, out int pc, out int pr))
                    return null;
                int charted = _expedition.SpellChartHexRadius(pc, pr,
                    (int)def.Param("radius", 12),
                    new List<OverworldHex.TerrainType>
                    { OverworldHex.TerrainType.Mountain, OverworldHex.TerrainType.Hills });
                return $"the earth speaks: {charted} highland tile(s) charted";
            }

            case "scrying_lens":
            {
                if (!window.TryLocalToWorld(target, out int tc, out int tr))
                    return null;
                int charted = _expedition.SpellChartHexRadius(tc, tr, (int)def.Param("radius", 3));
                return $"{charted} tile(s) charted";
            }

            case "verdant_passage":
                OverworldSpellEffects.AddTerrainCostCap("Verdant Passage",
                    new List<OverworldHex.TerrainType>
                    { OverworldHex.TerrainType.Forest, OverworldHex.TerrainType.Swamp },
                    costCap: 1, steps: (int)def.Param("steps", 5));
                return $"the green parts for {(int)def.Param("steps", 5)} steps";

            case "ember_ward":
                OverworldSpellEffects.AddDrainSuppression("Ember Ward",
                    new List<OverworldHex.TerrainType> { OverworldHex.TerrainType.Volcanic },
                    steps: (int)def.Param("steps", 8));
                return $"volcanic ground holds no heat for {(int)def.Param("steps", 8)} steps";

            case "ley_tap":
            {
                // §5 sanctioned conversion: 1 step → 2 Essence, on Arcane
                // Ground only. The inverse is forbidden (G1).
                // Step 4b: party-tile terrain from the world.
                _grid.Hexes.TryGetValue(_expedition.PartyLocal, out var ltHex);
                if (TerrainOf(_expedition.PartyLocal, ltHex)
                    != OverworldHex.TerrainType.ArcaneGround)
                { _expedition.SpellInfo("Ley Tap: must stand on Arcane Ground."); return null; }
                if (_expedition.StepsRemaining < 1)
                { _expedition.SpellInfo("Ley Tap: no steps left to tap."); return null; }
                _expedition.StepsRemaining -= 1;
                AddEssence(2, "Ley Tap");
                return "1 step drawn down into 2 Essence";
            }

            case "mending_cant":
                _expedition.SpellHealParty((int)def.Param("heal", 5));
                return $"the party mends {(int)def.Param("heal", 5)} HP";

            case "purifying_rite":
                OverworldSpellEffects.AddCorruptionSuppression("Purifying Rite",
                    (int)def.Param("steps", 10));
                return $"corruption held at bay for {(int)def.Param("steps", 10)} steps";

            case "wayfarers_beacon":
            {
                var party = _expedition.PartyLocal;
                if (!window.TryLocalToWorld(party, out int bc, out int br))
                    return null;
                _grimoire.ActiveBeacons.Add($"{bc},{br}");
                _expedition.SpellDrawBeaconMarker(party);
                return "the mark is set";
            }

            case "campward":
                OverworldSpellEffects.CampwardArmed = true;
                return "the next camp will be a good one";
        }
        return null;
    }

    // ════════════════════════════════════════════════════════════════════
    // Attunement (passive)
    // ════════════════════════════════════════════════════════════════════

    /// <summary>Apply the school Attunement around the party. Called on deploy
    /// and after every move, before WriteVisibleToWorld (so attunement
    /// silhouettes chart through the standard pass).</summary>
    public void ApplyAttunement(Vector2I partyLocal)
    {
        var att = OverworldSpellRegistry.AttunementFor(_school);
        if (att == null)
            return;
        // SP3: in the field no attunement thins fog. Each is read where it acts: sight and
        // sites in ExpeditionManager, patrols in the intent line. Elemental Sense wards here.
        if (_expedition.SpellFieldRules)
        {
            OverworldSpellEffects.ElementalWard = att.EffectKey == "elemental_sense";
            return;
        }
        if (!ImplementedAttunements.Contains(att.EffectKey))
        {
            if (!_warnedUnbuiltAttunement)
            {
                _warnedUnbuiltAttunement = true;
                GD.Print($"[Grimoire] Attunement '{att.Id}' not built yet (S3), so it is inert.");
            }
            return;
        }

        switch (att.EffectKey)
        {
            case "elemental_sense":
            {
                // Volcanic / Arcane Ground / water / frozen terrain silhouettes
                // within 3. "Ice" has no overworld terrain yet, so Snow stands in.
                int radius = (int)att.Param("radius", 3);
                foreach (var kvp in _grid.Hexes)
                {
                    // Step 4b: fog + terrain from the models; writes via FogWrite
                    // (model first) so UpdateVision can't stomp the silhouette.
                    if (FogOf(kvp.Key, kvp.Value) != OverworldHex.FogState.Hidden)
                        continue;
                    if (_grid.Distance(partyLocal, kvp.Key) > radius)
                        continue;
                    var t = TerrainOf(kvp.Key, kvp.Value);
                    bool sensed = t == OverworldHex.TerrainType.Volcanic ||
                                  t == OverworldHex.TerrainType.ArcaneGround ||
                                  t == OverworldHex.TerrainType.Snow ||
                                  TerrainClass.IsWater(t);
                    if (!sensed)
                        continue;
                    SetFogAt(kvp.Key, kvp.Value, OverworldHex.FogState.Silhouette);
                }
                break;
            }

            case "wildsense":
            {
                // Forest/Swamp silhouette at extended range; Rest sites within
                // 4 are revealed outright (the animals know where water is).
                int silRadius = (int)att.Param("radius", 3);
                int restRadius = (int)att.Param("restRadius", 4);
                foreach (var kvp in _grid.Hexes)
                {
                    // Step 4b: reads via the models, writes via FogWrite.
                    int d = _grid.Distance(partyLocal, kvp.Key);
                    var t = TerrainOf(kvp.Key, kvp.Value);
                    var fog = FogOf(kvp.Key, kvp.Value);
                    if (fog == OverworldHex.FogState.Hidden && d <= silRadius &&
                        (t == OverworldHex.TerrainType.Forest ||
                         t == OverworldHex.TerrainType.Swamp ||
                         t == OverworldHex.TerrainType.Marsh))
                    {
                        SetFogAt(kvp.Key, kvp.Value, OverworldHex.FogState.Silhouette);
                    }
                    var ov = OverlayOf(kvp.Key, kvp.Value);
                    if (d <= restRadius && ov.Poi == OverworldHex.POIType.Rest &&
                        !ov.Consumed &&
                        fog != OverworldHex.FogState.Revealed)
                    {
                        SetFogAt(kvp.Key, kvp.Value, OverworldHex.FogState.Revealed);
                    }
                }
                break;
            }

            case "deathsight":
            {
                // Ruins silhouette through fog within 3. (Grave-marked POIs
                // don't exist yet; consumed-combat sites are usually already
                // revealed, and the Remnant markers carry that half.)
                int radius = (int)att.Param("radius", 3);
                foreach (var kvp in _grid.Hexes)
                {
                    // Step 4b: reads via the models, writes via FogWrite.
                    if (FogOf(kvp.Key, kvp.Value) != OverworldHex.FogState.Hidden)
                        continue;
                    if (_grid.Distance(partyLocal, kvp.Key) > radius)
                        continue;
                    if (TerrainOf(kvp.Key, kvp.Value) != OverworldHex.TerrainType.Ruins)
                        continue;
                    SetFogAt(kvp.Key, kvp.Value, OverworldHex.FogState.Silhouette);
                }
                break;
            }
        }
    }

    // ════════════════════════════════════════════════════════════════════
    // S3: tooltip extras (Surveyor's Eye · Arcane Literacy)
    // ════════════════════════════════════════════════════════════════════

    /// <summary>Does the wizard's own school attunement carry this key?</summary>
    public bool HasAttunement(string effectKey)
        => OverworldSpellRegistry.AttunementFor(_school)?.EffectKey == effectKey;

    /// <summary>Surveyor's Eye (Tinker): silhouetted hexes show their step
    /// cost and hazard flag before entry.</summary>
    public string TooltipSilhouetteExtra(Vector2I local, OverworldHex node)
    {
        if (!HasAttunement("surveyors_eye"))
            return "";
        var terrain = TerrainOf(local, node);   // Step 4b: world read
        bool hazardous = terrain is OverworldHex.TerrainType.Swamp
            or OverworldHex.TerrainType.Marsh
            or OverworldHex.TerrainType.Snow
            or OverworldHex.TerrainType.Volcanic;
        return $"  ·  {OverworldMovementCost.TerrainStep(terrain)} step(s)" +
               (hazardous ? "  ·  hazardous" : "");
    }

    /// <summary>Arcane Literacy (Arcanist): revealed POIs show their reward
    /// category. This is the sole sanctioned peek past G2's contents line,
    /// and only once the POI is already revealed.</summary>
    public string TooltipPoiExtra(Vector2I local, OverworldHex node)
    {
        if (!HasAttunement("arcane_literacy"))
            return "";
        string category = OverlayOf(local, node).Poi switch   // Step 4b: overlay read
        {
            OverworldHex.POIType.Combat => "cards · gold",
            OverworldHex.POIType.Rest => "respite",
            OverworldHex.POIType.Narrative => "lore",
            OverworldHex.POIType.Negotiation => "reputation · goods",
            OverworldHex.POIType.Outpost => "staging",
            OverworldHex.POIType.Prison => "a captive",
            OverworldHex.POIType.Settlement => "trade · staging",   // S4.2
            OverworldHex.POIType.Seat => "a seat of power",         // S4.2
            OverworldHex.POIType.SupplyCache => "provisions",       // supply_cache v1.1
            _ => "",
        };
        return category == "" ? "" : $" ({category})";
    }

    // ════════════════════════════════════════════════════════════════════
    // Essence
    // ════════════════════════════════════════════════════════════════════

    /// <summary>Add Essence, clamped to the pool max. Regen sources: Rest (+3),
    /// Outpost (full), Arcane Ground (+1/step), Ley Tap.</summary>
    public void AddEssence(int amount, string source)
    {
        if (_grimoire == null || amount <= 0)
            return;
        int before = _grimoire.EssenceCurrent;
        _grimoire.EssenceCurrent = Mathf.Min(_grimoire.EssenceCurrent + amount, _grimoire.EssenceMax);
        if (_grimoire.EssenceCurrent != before)
        {
            SaveManager.MarkDirty();
            GD.Print($"[Grimoire] +{_grimoire.EssenceCurrent - before} Essence ({source}) → " +
                     $"{_grimoire.EssenceCurrent}/{_grimoire.EssenceMax}.");
        }
    }

    /// <summary>Full restore (Outpost checkpoint).</summary>
    public void RestoreEssenceFull()
    {
        if (_grimoire == null)
            return;
        _grimoire.EssenceCurrent = _grimoire.EssenceMax;
        SaveManager.MarkDirty();
    }
}
