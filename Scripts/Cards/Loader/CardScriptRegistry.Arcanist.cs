using System;
using System.Text.Json;

// ============================================================
// CardScriptRegistry.Arcanist.cs
//
// Purpose:        Arcanist school effect registrations. Maps the
//                 school's JSON `type` keys to effect factories.
//                 Called from CardScriptRegistry.RegisterBuiltins().
// Layer:          Loader
// Collaborators:  ArcanistEffects.cs (the effect classes),
//                 JsonCardLoader.cs (registry infrastructure)
// ============================================================

public static partial class CardScriptRegistry
{
    /// <summary>Registers all Arcanist-school effect factories.</summary>
    private static void RegisterArcanistEffects()
    {
        // ═══════════════════════════════════════════════════════════
        // ARCANIST EFFECTS
        // ═══════════════════════════════════════════════════════════

        // Gain Arcane Charges
        // { "type": "gain_charge", "amount": n }

        // ── The Register's leaf (slice 14a) ────────────────────────────
        // { "type": "pen", "from": "hand"|"deck_top"|"reveal", "count": n, "up_to": bool,
        //   "free_top": bool, "reveal": n, "charge_per_bottomed": n }
        RegisterEffect("pen", n =>
        {
            int Geti(string k, int d) => n.TryGetProperty(k, out var v) ? v.GetInt32() : d;
            bool Getb(string k) => n.TryGetProperty(k, out var v) && v.ValueKind == System.Text.Json.JsonValueKind.True;
            string from = n.TryGetProperty("from", out var f) ? f.GetString() : "hand";
            return new PenEffect(from, Geti("count", 1), Getb("up_to"), Getb("free_top"),
                                 Geti("reveal", 4), Geti("charge_per_bottomed", 0)).WithTag("CardDraw");
        });
        // { "type": "free_leaf_cast", "count": n }
        RegisterEffect("free_leaf_cast", n =>
            new FreeLeafCastEffect(n.TryGetProperty("count", out var c) ? c.GetInt32() : 1).WithTag("Mana"));
        // { "type": "memorize" }
        RegisterEffect("memorize", _ => new MemorizeEffect().WithTag("CardDraw"));
        // { "type": "recite_oldest" }
        RegisterEffect("recite_oldest", _ => new ReciteOldestEffect().WithTag("CardDraw"));
        // { "type": "charge_lock", "turns": n }
        RegisterEffect("charge_lock", n =>
            new ChargeLockEffect(n.TryGetProperty("turns", out var t) ? t.GetInt32() : 2).WithTag("Mana"));
        // { "type": "spend_charge", "amount": n }
        // ── The Architect: structures (slice 14d) ──────────────────────
        RegisterEffect("raise_structure", n =>
        {
            int I(string k, int d) => n.TryGetProperty(k, out var v) ? v.GetInt32() : d;
            bool B(string k) => n.TryGetProperty(k, out var v) && v.ValueKind == System.Text.Json.JsonValueKind.True;
            string kind = n.TryGetProperty("kind", out var kd) ? kd.GetString() : "focus_stone";
            return new RaiseStructureEffect
            {
                Kind = kind, HP = I("hp", 8), Radius = I("radius", 2),
                ChargePerTurn = I("charge_per_turn", 0), CostReduction = I("cost_reduction", 0),
                EnemyDamagePerTurn = Math.Max(I("enemy_damage_per_turn", 0), I("pulse_damage", 0)),
                SplitRange = I("split_range", 2), SplitTargets = I("split_targets", 1), SplitAll = B("split_all"),
                ChargePerHit = I("charge_per_hit", 0), BonusDamage = I("bonus_damage", 0), BonusRange = I("bonus_range", 0),
            }.WithTag("Summon");
        });
        RegisterEffect("casting_circle", n =>
        {
            float F(string k, float d) => n.TryGetProperty(k, out var v) ? (float)v.GetDouble() : d;
            return new CastingCircleEffect
            {
                BonusPerCharge = n.TryGetProperty("bonus_per_charge", out var b) ? b.GetInt32() : 2,
                ConsumeFraction = F("consume_fraction", 1f), RefundFraction = F("refund_fraction", 0f),
            }.WithTag("Buff");
        });
        RegisterEffect("move_structures", n =>
            new MoveStructuresEffect { Tiles = n.TryGetProperty("tiles", out var t) ? t.GetInt32() : 2 }.WithTag("Movement"));
        RegisterPredicate("near_structure", n => new NearStructurePredicate
        {
            OrTarget = n.TryGetProperty("or_target", out var o) && o.ValueKind == System.Text.Json.JsonValueKind.True,
        });

        // ── The finale (slice 14e) ─────────────────────────────────────
        // { "type": "damage_per_spells_cast", "per": n }
        RegisterEffect("damage_per_spells_cast", n =>
            new DamagePerSpellsCastEffect(n.TryGetProperty("per", out var p) ? p.GetInt32() : 2).WithTag("Damage"));
        // { "type": "humane_clause", "charge": n }
        RegisterEffect("humane_clause", n =>
            new HumaneClauseEffect { Charge = n.TryGetProperty("charge", out var c) ? c.GetInt32() : 0 }.WithTag("Buff"));
        // { "type": "strip_buffs", "charge_per": n }
        RegisterEffect("strip_buffs", n =>
            new StripBuffsEffect(n.TryGetProperty("charge_per", out var c) ? c.GetInt32() : 1).WithTag("Debuff"));
        // { "type": "revised_edition", "radius": n, "bonus": n }
        RegisterEffect("revised_edition", n => new RevisedEditionEffect
        {
            Radius = n.TryGetProperty("radius", out var r) ? r.GetInt32() : 3,
            Bonus = n.TryGetProperty("bonus", out var b) ? b.GetInt32() : 0,
        }.WithTag("Buff"));

        // ── The Reviser: metamagic (slice 14c) ─────────────────────────
        // { "type": "metamagic", "widen": bool, "twin": bool, "bonus_damage": n,
        //   "bonus_per_buff": n, "ally": bool, "radius": n, "label": s }
        RegisterEffect("metamagic", n =>
        {
            bool B(string k) => n.TryGetProperty(k, out var v) && v.ValueKind == System.Text.Json.JsonValueKind.True;
            int I(string k, int d) => n.TryGetProperty(k, out var v) ? v.GetInt32() : d;
            return new MetamagicEffect
            {
                Widen = B("widen"), Twin = B("twin"), Ally = B("ally"),
                BonusDamage = I("bonus_damage", 0), BonusPerBuff = I("bonus_per_buff", 0), Radius = I("radius", 3),
                Label = n.TryGetProperty("label", out var l) ? l.GetString() : "Metamagic",
            }.WithTag("Buff");
        });
        // { "type": "ally_cast_payoff", "charge": n, "draw": n, "cap": n }
        RegisterEffect("ally_cast_payoff", n => new AllyCastPayoffEffect
        {
            Charge = n.TryGetProperty("charge", out var c) ? c.GetInt32() : 1,
            Draw = n.TryGetProperty("draw", out var d) ? d.GetInt32() : 1,
            Cap = n.TryGetProperty("cap", out var cp) ? cp.GetInt32() : 3,
        }.WithTag("CardDraw"));
        // { "type": "extend", "range": n }
        RegisterEffect("extend", n =>
            new ExtendEffect(n.TryGetProperty("range", out var r) ? r.GetInt32() : 3).WithTag("Buff"));

        // ── The Annotator (slice 14b) ──────────────────────────────────
        // { "type": "strike_clause" }
        RegisterEffect("strike_clause", _ => new StrikeClauseEffect().WithTag("Control"));
        // { "type": "red_ink", "amount": n }
        RegisterEffect("red_ink", n =>
            new RedInkEffect(n.TryGetProperty("amount", out var a) ? a.GetInt32() : 4).WithTag("Defense"));
        // { "type": "blot_next_spell", "amount": n }
        RegisterEffect("blot_next_spell", n =>
            new BlotNextSpellEffect(n.TryGetProperty("amount", out var a) ? a.GetInt32() : 3).WithTag("Control"));
        // { "type": "purloin", "bonus": n, "charge": n } with unit_then_tile + from_caster + any_tile
        RegisterEffect("purloin", n =>
            new PurloinEffect(n.TryGetProperty("bonus", out var b) ? b.GetInt32() : 0,
                              n.TryGetProperty("charge", out var c) ? c.GetInt32() : 0).WithTag("Damage"));
        // { "type": "target_has_buff" }
        RegisterPredicate("target_has_buff", _ => new TargetHasBuffPredicate());

        RegisterEffect("spend_charge", n =>
            new SpendChargeEffect(n.TryGetProperty("amount", out var a) ? a.GetInt32() : 1).WithTag("Mana"));

        RegisterEffect("gain_charge", n =>
            new GainChargeEffect(n.GetProperty("amount").GetInt32()).WithTag("Charge"));

        // Spend Arcane Charges to deal damage
        // { "type": "spend_charge_damage", "damage_per_charge": n, "min_spend": n, "max_spend": n, "self_damage_per_charge": n,
        //   "split": bool, "keep": n }
        RegisterEffect("spend_charge_damage", n =>
        {
            int per = n.TryGetProperty("damage_per_charge", out var d) ? d.GetInt32() : 5;
            int min = n.TryGetProperty("min_spend", out var mn) ? mn.GetInt32() : 1;
            int max = n.TryGetProperty("max_spend", out var mx) ? mx.GetInt32() : 0;
            int self = n.TryGetProperty("self_damage_per_charge", out var sd) ? sd.GetInt32() : 0;
            return new SpendChargeDamageEffect(per, min, max, self)
            {
                Split = Flag(n, "split"),
                Keep = n.TryGetProperty("keep", out var k) ? k.GetInt32() : 0,
            }.WithTag("Damage");
        });

        // Spend Arcane Charges to buff damage
        // { "type": "spend_charge_buff", "damage_per_charge": n, "min_spend": n, "max_spend": n }
        RegisterEffect("damage_per_spell_cast", n =>
        {
            int amt = n.TryGetProperty("amount", out var a) ? a.GetInt32() : 4;
            int min = n.TryGetProperty("min", out var m) ? m.GetInt32() : 0;
            return new DamagePerSpellCastEffect(amt, min).WithTag("Damage");
        });

        // Steal mana from target
        // { "type": "steal_mana", "amount": n }
        RegisterEffect("steal_mana", n =>
            new StealManaEffect(n.TryGetProperty("amount", out var a) ? a.GetInt32() : 1).WithTag("Mana"));

        // Replace with:
        RegisterEffect("scry", n =>
        {
            // Three param vocabularies exist in the authored cards and, until
            // 2026-07-28, this factory understood exactly one of them:
            //   look/keep/discount  Chronomancer. Read correctly.
            //   look/draw           Arcanist. `draw` was NEVER READ, so
            //                         {"look":4,"draw":2} silently became keep=1.
            //   count               Worldshaper. NEITHER key was read, so
            //                         {"count":2} silently became look=3, keep=1.
            // All three are honoured now. `draw` is a straight alias for `keep`.
            // `count` is the REORDER form: look at N, put 1 back on TOP, bottom the
            // rest. Nothing goes to hand.
            bool hasCount = n.TryGetProperty("count", out var cnt);
            int look = n.TryGetProperty("look", out var l) ? l.GetInt32()
                     : hasCount ? cnt.GetInt32() : 3;
            int keep = n.TryGetProperty("keep", out var k) ? k.GetInt32()
                     : n.TryGetProperty("draw", out var dr) ? dr.GetInt32()
                     : 1;
            int discount = n.TryGetProperty("discount", out var d) ? d.GetInt32() : 0;
            bool toHand = n.TryGetProperty("to_hand", out var th) ? th.GetBoolean() : !hasCount;
            return new ScryEffect(look, keep, discount, toHand).WithTag("CardDraw");
        });

        // Return cards from discard to hand, then optionally draw
        // { "type": "return_from_discard", "count": n, "draw": m, "to_deck": true for the top of the deck }
        RegisterEffect("return_from_discard", n =>
        {
            int count = n.TryGetProperty("count", out var c) ? c.GetInt32() : 1;
            int draw = n.TryGetProperty("draw", out var d) ? d.GetInt32() : 0;
            return new ReturnFromDiscardEffect(count, draw) { ToDeck = Flag(n, "to_deck") }.WithTag("CardDraw");
        });

        // Gain Charge equal to buffs on the target (min floor)
        // { "type": "gain_charge_per_buff", "min": n }
        RegisterEffect("gain_charge_per_buff", n =>
        {
            int min = n.TryGetProperty("min", out var m) ? m.GetInt32() : 1;
            return new GainChargePerBuffEffect(min).WithTag("Charge");
        });

        // Movement + armor/shield/charge per spell cast this turn (Arcane Drift)
        // { "type": "move_per_spell_cast", "max": n, "armor_per": n, "shield_per": n, "charge_per": n }
        RegisterEffect("move_per_spell_cast", n =>
        {
            int max = n.TryGetProperty("max", out var mx) ? mx.GetInt32() : 4;
            int armorPer = n.TryGetProperty("armor_per", out var a) ? a.GetInt32() : 0;
            int shieldPer = n.TryGetProperty("shield_per", out var sh) ? sh.GetInt32() : 0;
            int chargePer = n.TryGetProperty("charge_per", out var cp) ? cp.GetInt32() : 0;
            return new MovePerSpellCastEffect(max, armorPer, shieldPer, chargePer).WithTag("Movement");
        });

        // Spend charge, deal flat damage, exile on lethal
        // { "type": "disintegrate", "damage": n, "charge_cost": n, "exile_on_lethal": bool, "refund_on_lethal": bool }
        RegisterEffect("disintegrate", n =>
        {
            int damage = n.TryGetProperty("damage", out var d) ? d.GetInt32() : 14;
            int cost = n.TryGetProperty("charge_cost", out var c) ? c.GetInt32() : 3;
            bool exile = !n.TryGetProperty("exile_on_lethal", out var e) || e.GetBoolean();
            return new DisintegrateEffect(damage, cost, exile, Flag(n, "refund_on_lethal")).WithTag("Damage");
        });

        // Change the next N spells this turn. Keys: see QueueNextSpellModifierLeafEffect.
        RegisterEffect("queue_next_spell_modifier", n =>
        {
            int I(string k, int d) => n.TryGetProperty(k, out var v) ? v.GetInt32() : d;
            int echoes = Flag(n, "echo_all") ? 99 : Flag(n, "echo_nearest") ? I("echo_count", 1) : 0;
            return new QueueNextSpellModifierLeafEffect
            {
                AppliesTo = I("applies_to", 1),
                BonusDamage = I("bonus_damage", 0),
                CostReduction = I("cost_reduction", 0),
                ExtraDraw = I("extra_draw", 0),
                GrantStatus = n.TryGetProperty("grant_status", out var g) ? g.GetString() : null,
                StatusDuration = I("grant_status_duration", 1),
                EchoTargets = echoes,
                EchoRange = I("echo_range", 3),
                EchoFraction = n.TryGetProperty("echo_fraction", out var ef) ? (float)ef.GetDouble() : 0f,
                BothHalves = Flag(n, "both_halves"),
                OtherHalfOff = I("other_half_cost_reduction", 0),
                ReturnToHand = Flag(n, "return_to_hand"),
            }.WithTag("Charge");
        });

        // Charge costs are halved or free until your next turn starts
        // { "type": "charge_cost_modifier", "mode": "halved"|"zero" }
        RegisterEffect("charge_cost_modifier", n =>
            new ChargeCostModifierLeafEffect(
                n.TryGetProperty("mode", out var m) && m.GetString() == "zero" ? 0f : 0.5f).WithTag("Charge"));

        // Spells costing N or more become Reflex speed
        // { "type": "grant_reflex", "from_cost": n, "permanent": bool }
        RegisterEffect("grant_reflex", n => new GrantReflexEffect
        {
            FromCost = n.TryGetProperty("from_cost", out var fc) ? fc.GetInt32() : 0,
            Permanent = Flag(n, "permanent"),
        }.WithTag("Charge"));

        // Perfect chosen card(s): cost 0, +bonus on resolve, returns to hand on cast
        // (2026-07-29: real selection; previously a flat caster-wide damage buff that
        // read `bonus_damage`, a key no card ever authored: Magnum Opus writes
        // `bonus` and `count`, both of which were silently dropped.)
        // { "type": "perfect_card", "count": n, "bonus": n, "perfected_draws": bool, "perfected_reaction": bool }
        RegisterEffect("perfect_card", n =>
        {
            int bonus = n.TryGetProperty("bonus", out var b) ? b.GetInt32()
                      : n.TryGetProperty("bonus_damage", out var bd) ? bd.GetInt32() : 3;
            int count = n.TryGetProperty("count", out var c) ? c.GetInt32() : 1;
            return new PerfectCardEffect(bonus, count)
            {
                Draws = Flag(n, "perfected_draws"),
                Reflex = Flag(n, "perfected_reaction"),
            }.WithTag("Charge");
        });

        // All spells free for N turns; exile cards on expire
        // { "type": "omniscience", "turns": 1, "exile_on_expire": 3 }
        RegisterEffect("omniscience", n =>
        {
            int turns = n.TryGetProperty("turns", out var t) ? t.GetInt32() : 1;
            // The cards author exile_count; exile_on_expire is the old key (it was the
            // only one read, so every tier exiled 3).
            int exile = n.TryGetProperty("exile_count", out var ec) ? ec.GetInt32()
                      : n.TryGetProperty("exile_on_expire", out var e) ? e.GetInt32() : 3;
            return new OmniscienceLeafEffect(turns, exile).WithTag("Charge");
        });

        // For the rest of the fight. Keys: see ArcaneApotheosisLeafEffect.
        RegisterEffect("arcane_apotheosis", n => new ArcaneApotheosisLeafEffect
        {
            ChargePerSpell = n.TryGetProperty("charge_per_cast", out var c) ? c.GetInt32() : 1,
            ReplicateBothHalves = Flag(n, "replicate_both_halves"),
            FreeFirstSpell = Flag(n, "free_first_spell_each_turn"),
            ReflexFromCost = n.TryGetProperty("reaction_threshold", out var rt) ? rt.GetInt32() : null,
        }.WithTag("Charge"));

        // Exile a card from hand; it auto-casts at start of each turn
        // { "type": "bind_card", "turns": n }
        RegisterEffect("bind_card", n =>
        {
            int turns = n.TryGetProperty("turns", out var t) ? t.GetInt32() : 3;
            return new BindCardLeafEffect(turns).WithTag("Charge");
        });

        // Cast the last N spells of this turn again, for free
        // { "type": "replicate_last_spell", "count": n, "retain_buffs": bool, "both_halves": bool }
        RegisterEffect("replicate_last_spell", n => new ReplicateLastSpellLeafEffect
        {
            Count = n.TryGetProperty("count", out var c) ? Math.Max(1, c.GetInt32()) : 1,
            RetainBuffs = Flag(n, "retain_buffs"),
            BothHalves = Flag(n, "both_halves"),
        }.WithTag("Charge"));

        // Cast the top N cards for free, in a player-chosen order
        // { "type": "cast_deck_top", "count": n, "half": "top"|"both", "return_to_hand": bool }
        RegisterEffect("cast_deck_top", n =>
            new CastDeckTopEffect(n.TryGetProperty("count", out var c) ? c.GetInt32() : 1)
            {
                BothHalves = n.TryGetProperty("half", out var h) && h.GetString() == "both",
                ReturnToHand = Flag(n, "return_to_hand"),
            }.WithTag("CardDraw"));

        // Each spell this turn also casts the next card of the deck
        // { "type": "convergence", "half": "top"|"costlier"|"both", "charge_per_trigger": n, "chain_depth": n }
        RegisterEffect("convergence", n => new ConvergenceLeafEffect
        {
            Half = n.TryGetProperty("half", out var h) ? h.GetString() : "top",
            ChargePerTrigger = n.TryGetProperty("charge_per_trigger", out var c) ? c.GetInt32() : 0,
            ChainDepth = n.TryGetProperty("chain_depth", out var d) ? d.GetInt32() : 0,
        }.WithTag("CardDraw"));

        // Mana Vortex: a zone on the ground. Keys: see ManaVortexEffect.
        RegisterEffect("mana_vortex", n =>
        {
            int I(string k, int d) => n.TryGetProperty(k, out var v) ? v.GetInt32() : d;
            return new ManaVortexEffect
            {
                Radius = I("radius", 1), Turns = I("turns", 2), Permanent = Flag(n, "permanent"),
                EnemyDelay = I("enemy_delay", 0), AllyDamage = I("ally_damage", 0),
                ChargePerSpell = I("charge_per_spell", 0), EnemyDamagePerTurn = I("enemy_damage_per_turn", 0),
            }.WithTag("Buff");
        });

        // Summon a unit that embodies an exiled spell (auto-cast AI needs unit integration)
        // (2026-07-29: hp_per_mana / damage_per_mana are finally read; Living Spell
        // authored them and got flat 8HP/5DMG with no exile at all)
        // { "type": "summon_living_spell", "unit": "LivingSpell",
        //   "hp_per_mana": n, "damage_per_mana": n, "hp": n, "damage": n, "duration": n }
        RegisterEffect("summon_living_spell", n =>
        {
            string kind = n.TryGetProperty("unit", out var u) ? u.GetString() : "LivingSpell";
            int hp = n.TryGetProperty("hp", out var h) ? h.GetInt32() : 8;
            int dmg = n.TryGetProperty("damage", out var d) ? d.GetInt32() : 5;
            int dur = n.TryGetProperty("duration", out var du) ? du.GetInt32() : 3;
            int hpm = n.TryGetProperty("hp_per_mana", out var hm) ? hm.GetInt32() : 0;
            int dpm = n.TryGetProperty("damage_per_mana", out var dp) ? dp.GetInt32() : 0;
            return new SummonLivingSpellEffect(kind, hp, dmg, dur, hpm, dpm).WithTag("Summon");
        });
    }
}
