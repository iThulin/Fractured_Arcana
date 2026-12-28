using System.Collections.Generic;
using System.Text.Json;

// ============================================================
// CardScriptRegistry.Adept.cs
//
// Purpose:        Adept effect registrations. Maps the JSON `type`
//                 keys of the Adept-only cards to effect factories.
//                 Called from CardScriptRegistry.RegisterBuiltins().
// Layer:          Loader
// Collaborators:  AdeptEffects.cs (the effect classes),
//                 JsonCardLoader.cs (registry infrastructure)
// See:            docs/class_identity_adept_v1.md §4
// ============================================================

public static partial class CardScriptRegistry
{
    /// <summary>Registers the Adept effect and predicate factories.</summary>
    private static void RegisterAdeptEffects()
    {
        // { "type": "breadth_at_least", "min": n }
        RegisterPredicate("breadth_at_least", n => new BreadthAtLeastPredicate(Int(n, "min", 3)));

        // { "type": "ally_by_target" }
        RegisterPredicate("ally_by_target", n => new AllyByTargetPredicate());

        // { "type": "damage_per_breadth", "base": n, "per": n, "min": n }
        RegisterEffect("damage_per_breadth", n => new DamagePerBreadthEffect
        {
            Base = Int(n, "base", 0),
            Per = Int(n, "per", 2),
            Min = Int(n, "min", 0),
        }.WithTag("Damage"));

        // { "type": "shield_ally_by_target", "amount": n }
        RegisterEffect("shield_ally_by_target", n => new ShieldAllyByTargetEffect(Int(n, "amount", 4)).WithTag("Shield"));

        // { "type": "shield_per_ally", "base": n, "per": n, "max": n, "range": n }
        RegisterEffect("shield_per_ally", n => new ShieldPerAllyEffect
        {
            Base = Int(n, "base", 3),
            Per = Int(n, "per", 2),
            Max = Int(n, "max", 99),
            Range = Int(n, "range", 2),
        }.WithTag("Shield"));

        // { "type": "share_with_allies", "to_target": bool, "with_caster": bool, "range": n,
        //   "draw": n, "mana": n, "shield": n, "heal": n, "no_deck_shield": n }
        RegisterEffect("share_with_allies", n => new ShareWithAlliesEffect
        {
            ToTarget = Flag(n, "to_target"),
            WithCaster = Flag(n, "with_caster"),
            Range = Int(n, "range", int.MaxValue),
            Draw = Int(n, "draw", 0),
            Mana = Int(n, "mana", 0),
            Shield = Int(n, "shield", 0),
            Heal = Int(n, "heal", 0),
            NoDeckShield = Int(n, "no_deck_shield", 0),
        });

        // { "type": "tutor_ally", "amount": n, "no_resource_shield": n }
        RegisterEffect("tutor_ally", n => new TutorAllyEffect
        {
            Amount = Int(n, "amount", 1),
            NoResourceShield = Int(n, "no_resource_shield", 0),
        });

        // { "type": "study_partner", "count": n, "discount": n, "match_discount": n, "draw_on_match": n }
        RegisterEffect("study_partner", n => new StudyPartnerEffect
        {
            Count = Int(n, "count", 1),
            Discount = Int(n, "discount", 1),
            MatchDiscount = Int(n, "match_discount", Int(n, "discount", 1)),
            DrawOnMatch = Int(n, "draw_on_match", 0),
        });

        // { "type": "keep_one_per_school", "look": n, "kept_discount": n }
        RegisterEffect("keep_one_per_school", n => new KeepOnePerSchoolEffect
        {
            Look = Int(n, "look", 5),
            KeptDiscount = Int(n, "kept_discount", 0),
        }.WithTag("CardDraw"));

        // { "type": "mana_per_hand_school", "max": n }
        RegisterEffect("mana_per_hand_school", n => new ManaPerHandSchoolEffect(Int(n, "max", 3)).WithTag("Mana"));

        // { "type": "redraw_hand", "extra": n }
        RegisterEffect("redraw_hand", n => new RedrawHandEffect(Int(n, "extra", 0)).WithTag("CardDraw"));

        // { "type": "recital_of_forms", "discount": n, "shield": n }
        RegisterEffect("recital_of_forms", n => new RecitalOfFormsEffect
        {
            Discount = Int(n, "discount", 1),
            Shield = Int(n, "shield", 0),
        });

        // { "type": "breadth_rewards", "rewards": [ { "at": n, "draw": n, "mana": n, "shield": n } ] }
        RegisterEffect("breadth_rewards", n =>
        {
            var rewards = new List<BreadthReward>();
            if (n.TryGetProperty("rewards", out var list) && list.ValueKind == JsonValueKind.Array)
                foreach (var r in list.EnumerateArray())
                    rewards.Add(new BreadthReward
                    {
                        At = Int(r, "at", 3),
                        Draw = Int(r, "draw", 0),
                        Mana = Int(r, "mana", 0),
                        Shield = Int(r, "shield", 0),
                    });
            return new BreadthRewardsEffect { Rewards = rewards };
        });
    }
}
