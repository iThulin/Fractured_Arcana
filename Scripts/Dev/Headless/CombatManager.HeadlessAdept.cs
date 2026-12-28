#if DEBUG
using Godot;
using System;
using System.Linq;
using System.Threading.Tasks;
using System.Collections.Generic;

// ============================================================
// CombatManager.HeadlessAdept.cs
//
// Purpose:        Cast every half of the Adept-only cards at every
//                 tier on a staged board in a real fight, check what
//                 each one did, then let the fight run on with the
//                 two fight-long effects in play. A case asks for it
//                 with "drill": "adept".
// Layer:          Debug tools
// Collaborators:  CombatManager.Headless.cs, AdeptEffects.cs,
//                 CombatManager.HeadlessNecromancer.cs (the checks),
//                 tools/combat_playtest (suite "adept")
// See:            docs/class_identity_adept_v1.md
// ============================================================

public partial class CombatManager
{
    private async Task RunAdeptDrill()
    {
        Unit hero = PlayParty().Single(u => u.CompanionId == "wizard");
        Unit friend = PlayParty().Single(u => u != hero);
        bool arcane = friend.DeckData != null;
        ISchoolAttunement friendResource = friend.Attunement;
        TileData heroHome = hero.CurrentTile, friendHome = friend.CurrentTile;
        SelectUnit(hero);

        List<TileData> Near(Unit unit, int range) => grid.Tiles.Values
            .Where(t => t != null && grid.Distance(t.Axial, unit.CurrentTile.Axial) <= range && t.IsWalkable && !t.IsBlocked && !t.IsOccupied && !t.IsHazardous)
            .OrderBy(t => grid.Distance(t.Axial, unit.CurrentTile.Axial)).ToList();
        Card NewCard(CardSchool school) => CardDatabase.Instantiate(CardDatabase.Blueprints.First(b => b.School == school && b.Pool != CardPool.Adept));
        List<Card> Pile(params CardSchool[] schools) => schools.Select(NewCard).ToList();
        async Task Settle()
        {
            for (int i = 0; i < 4; i++)
                await PlayFrame();
            await WaitForPlayStack();
        }
        void Place(Unit unit, TileData tile)
        {
            if (unit.CurrentTile == tile)
                return;
            unit.CurrentTile.ClearOccupant(unit);
            unit.PlaceOnTile(tile);
        }

        // Three dummies: the target in sight and in range, two more close behind it.
        foreach (Unit foe in PlayFoes())
            foe.Stats.MaxHealth = foe.Stats.Health = 90;
        TileData stand = Near(hero, 4).Last(t => grid.HasLineOfSight(hero.CurrentTile.Axial, t.Axial)
            && grid.Distance(t.Axial, hero.CurrentTile.Axial) >= 3
            && grid.Tiles.Values.Count(n => grid.Distance(n.Axial, t.Axial) == 1 && n.IsWalkable && !n.IsBlocked && !n.IsOccupied && !n.IsHazardous) >= 4);
        Unit foeA = SpawnRegistryUnit(DrillBody, stand, 1);
        await Settle();
        Unit foeB = SpawnRegistryUnit(DrillBody, Near(foeA, 1)[0], 1);
        Unit foeC = SpawnRegistryUnit(DrillBody, Near(foeA, 1)[0], 1);
        await Settle();
        TileData beside = Near(foeA, 1)[0];
        Unit[] dummies = { foeA, foeB, foeC };
        TileData close = Near(hero, 1).First(), far = Near(hero, 8).Last();

        async Task Reset(int breadth = 1, TileData friendAt = null)
        {
            Place(friend, friendAt ?? close);
            foreach (Unit foe in PlayFoes())
            {
                foe.Stats.Health = foe.Stats.MaxHealth = 90;
                foe.Stats.Armor = foe.Stats.Shield = 0;
                foe.Stats.StatusEffects.Clear();
                foe.NegateNextAction = false;
            }
            State.ActiveEffects.Clear();
            State.CardCostDeltas.Clear();
            State.OncePerFightSpent.Clear();
            State.CastsThisTurn.Clear();
            State.SchoolsPlayedThisTurn.Clear();
            foreach (CardSchool school in Enum.GetValues<CardSchool>().Skip(1).Take(breadth - 1))
                State.SchoolsPlayedThisTurn.Add(school);
            foreach (Unit unit in new[] { hero, friend })
            {
                unit.Stats.MaxHealth = 60;
                unit.Stats.Health = 30;
                unit.Stats.Shield = unit.Stats.Armor = 0;
                unit.Stats.BonusMoveRange = 0;
                if (unit.DeckData == null)
                    continue;
                unit.DeckData.Hand.Clear();
                unit.DeckData.DiscardPile.Clear();
                unit.DeckData.DrawPile.Clear();
                unit.DeckData.DrawPile.AddRange(Pile(Enumerable.Repeat(CardSchool.Adept, 12).ToArray()));
                unit.Stats.MaxMana = unit.Stats.Mana = 20;
            }
        }

        async Task<bool> CastCard(Unit actor, Card card, bool top, Unit target, bool wanted = true)
        {
            if (selectedUnit != actor)
                SelectUnit(actor);
            if (!actor.DeckData.Hand.Contains(card))
                actor.DeckData.Hand.Add(card);
            string name = (top ? card.TopHalf : card.BottomHalf).Name;
            bool cast = PlayHalf(actor, card, top, target, target.CurrentTile.Axial, "cast");
            for (int i = 0; i < 8; i++)
            {
                await PlayFrame();
                if (_activeChoice is not { } ask)
                    continue;
                _choiceSelected.Clear();
                _choiceSelected.AddRange(ask.Candidates.Take(ask.PickCount));
                OnChoiceConfirmed();
            }
            await Settle();
            if (cast != wanted)
                DrillCheck($"{name} {(wanted ? "casts" : "is refused")}", false, cast ? "cast" : "refused");
            return cast;
        }
        Task<bool> Cast(string id, bool top, Unit target = null, int tier = 0, bool wanted = true)
            => CastCard(hero, tier == 0 ? CardDatabase.Instantiate(CardDatabase.GetByName("adept_" + id))
                : CardUpgradeApplier.Apply("adept_" + id, top ? tier : 1, top ? 1 : tier), top, target ?? hero, wanted);
        int Hurt(Unit foe) => 90 - foe.Stats.Health;
        int HeroSpent() => 20 - hero.Stats.Mana;

        GD.Print($"[Drill] ally {friend.CompanionId}, deck {arcane}, target at {grid.Distance(foeA.CurrentTile.Axial, hero.CurrentTile.Axial)}");

        // ── Cross-Examination and Follow-Up Question ─────────────────────
        int[] baseDamage = { 0, 1, 1, 2, 2 }, per = { 2, 2, 2, 2, 3 }, least = { 4, 5, 5, 6, 8 };
        for (int tier = 0; tier <= 4; tier++)
            foreach (int breadth in new[] { 1, 3, 5 })
            {
                await Reset(breadth);
                await Cast("cross_examination", true, foeA, tier);
                DrillEqual($"Cross-Examination tier {tier} at Breadth {breadth}", Math.Max(least[tier], baseDamage[tier] + per[tier] * breadth), Hurt(foeA));
                DrillEqual($"Cross-Examination tier {tier} at Breadth {breadth} draws", tier >= 3 && breadth >= 3 ? 1 : 0, hero.DeckData.Hand.Count);
            }
        for (int tier = 0; tier <= 2; tier++)
        {
            await Reset(2);   // Adept (this card) and Elementalist have been played
            hero.DeckData.DrawPile = Pile(CardSchool.Adept, CardSchool.Elementalist, CardSchool.Adept, CardSchool.Druid, CardSchool.Tinker, CardSchool.Adept);
            await Cast("cross_examination", false, null, tier);
            DrillEqual($"Follow-Up Question tier {tier} keeps", 1, hero.DeckData.Hand.Count);
            DrillCheck($"Follow-Up Question tier {tier} school", Breadth.SchoolOf(hero.DeckData.Hand.FirstOrDefault()) == CardSchool.Druid, $"{Breadth.SchoolOf(hero.DeckData.Hand.FirstOrDefault())}");
            DrillEqual($"Follow-Up Question tier {tier} returns the rest", 5, hero.DeckData.DrawPile.Count);
            DrillEqual($"Follow-Up Question tier {tier} discount", tier == 2 ? 1 : 0, State.GetCardDiscount(hero.DeckData.Hand.FirstOrDefault()));
        }
        foreach (PersistentEffect effect in State.ActiveEffects.ToList())
        {
            effect.Tick(State);
            effect.OnExpired(State);
        }
        DrillEqual("The Right Question discount ends with the turn", 0, State.GetCardDiscount(hero.DeckData.Hand.FirstOrDefault()));
        await Reset();
        await Cast("cross_examination", false, null, 1);
        DrillEqual("Follow-Up Question with nothing new keeps", 0, hero.DeckData.Hand.Count);

        // ── Common Ground and Quorum ─────────────────────────────────────
        int[] apart = { 4, 5, 5, 6, 6 }, together = { 7, 8, 9, 10, 11 };
        for (int tier = 0; tier <= 4; tier++)
        {
            await Reset();
            await Cast("common_ground", true, foeA, tier);
            DrillEqual($"Common Ground tier {tier} alone", apart[tier], Hurt(foeA));
            await Reset(1, beside);
            await Cast("common_ground", true, foeA, tier);
            DrillEqual($"Common Ground tier {tier} with an ally", together[tier], Hurt(foeA));
            DrillEqual($"Common Ground tier {tier} ally shield", tier == 4 ? 4 : 0, friend.Stats.Shield);
        }
        for (int tier = 0; tier <= 2; tier++)
        {
            await Reset();
            await Cast("common_ground", false, null, tier);
            DrillEqual($"Quorum tier {tier} with an ally", tier == 0 ? 5 : 6, hero.Stats.Shield);
            await Reset(1, far);
            await Cast("common_ground", false, null, tier);
            DrillEqual($"Quorum tier {tier} alone", tier == 0 ? 3 : 4, hero.Stats.Shield);
        }

        // ── Private Tuition and House Call ───────────────────────────────
        void Give(ISchoolAttunement resource)
        {
            typeof(Unit).GetProperty(nameof(Unit.Attunement)).SetValue(friend, resource);   // only a unit's own setup may set it
            resource?.OnCombatStart();
        }
        int Resource() => friend.Attunement switch
        {
            ElementalAttunement e => e.Charges.Values.Sum(),
            ArcaneAttunement a => a.Charge,
            WeaveAttunement w => w.Weave,
            FateAttunement f => f.Charges,
            WildingAttunement w => w.Charges,
            TinkerAttunement t => t.Tier,
            GriefAttunement g => g.Charges,
            _ => 0
        };
        int[] taught = { 1, 1, 2, 2, 3 };
        for (int tier = 0; tier <= 4; tier++)
            foreach (var make in new Func<ISchoolAttunement>[] { () => new ElementalAttunement(), () => new ArcaneAttunement(), () => new WeaveAttunement(),
                () => new FateAttunement(), () => new WildingAttunement(), () => new TinkerAttunement(), () => new GriefAttunement(), () => null })
            {
                await Reset();
                Give(make());
                string who = friend.Attunement?.GetType().Name ?? "no resource";
                bool none = friend.Attunement is null or GriefAttunement;
                int before = Resource();
                await Cast("private_tuition", true, friend, tier);
                DrillEqual($"Private Tuition tier {tier}, {who}", none ? 0 : taught[tier], Resource() - before);
                DrillEqual($"Private Tuition tier {tier}, {who} shield", (none ? 4 : 0) + (tier >= 1 ? 2 : 0), friend.Stats.Shield);
                if (arcane)
                    DrillEqual($"Private Tuition tier {tier}, {who} draws", tier >= 3 ? 1 : 0, friend.DeckData.Hand.Count);
                DrillEqual($"Private Tuition tier {tier}, {who} discount", tier == 4 ? 1 : 0, State.NextSpellDiscount(friend, NewCard(CardSchool.Adept).TopHalf));
            }
        Give(friendResource);
        for (int tier = 0; tier <= 2; tier++)
        {
            await Reset();
            await Cast("private_tuition", false, null, tier);
            DrillEqual($"House Call tier {tier} shield", tier == 2 ? 5 : 3, friend.Stats.Shield);
            DrillEqual($"House Call tier {tier} move", tier == 0 ? 2 : 3, hero.Stats.BonusMoveRange);
            await Reset(1, far);
            await Cast("private_tuition", false, null, tier);
            DrillEqual($"House Call tier {tier} far ally", 0, friend.Stats.Shield);
        }
        await Reset();
        await Cast("private_tuition", true, hero, 0, wanted: false);

        // ── Study Partner and Buddy System ───────────────────────────────
        for (int tier = 0; tier <= 4; tier++)
        {
            await Reset();
            await Cast("study_partner", true, friend, tier, wanted: arcane);
            if (!arcane)
                continue;
            CardHalf same = NewCard(CardSchool.Adept).TopHalf, other = NewCard(CardSchool.Druid).TopHalf, held = NewCard(CardSchool.Tinker).TopHalf;
            hero.DeckData.Hand.Clear();
            hero.DeckData.Hand.Add(NewCard(CardSchool.Tinker));
            DrillEqual($"Study Partner tier {tier}, school played", 2, State.NextSpellDiscount(friend, same));
            DrillEqual($"Study Partner tier {tier}, school held", 2, State.NextSpellDiscount(friend, held));
            DrillEqual($"Study Partner tier {tier}, no match", tier == 4 ? 2 : 1, State.NextSpellDiscount(friend, other));
            DrillEqual($"Study Partner tier {tier}, not you", 0, State.NextSpellDiscount(hero, same));
            DrillEqual($"Study Partner tier {tier} shield", tier >= 1 ? 2 : 0, friend.Stats.Shield);
            int hand = hero.DeckData.Hand.Count;
            for (int n = 1; n <= 3; n++)
            {
                friend.Stats.Mana = 20;
                Card bolt = CardDatabase.Instantiate(CardDatabase.GetByName("adept_invigilation"));   // 2 mana
                await CastCard(friend, bolt, false, friend);
                Card two = CardDatabase.Instantiate(CardDatabase.GetByName("adept_lecture_circuit"));
                int left = tier >= 2 ? 2 : 1;
                DrillEqual($"Study Partner tier {tier}, after card {n}", n < left ? 2 : 0, State.NextSpellDiscount(friend, two.TopHalf));
                DrillEqual($"Study Partner tier {tier}, card {n} costs", n <= left ? 0 : 1, 20 - friend.Stats.Mana);
            }
            DrillEqual($"Study Partner tier {tier} draws on a match", tier == 3 ? 1 : 0, hero.DeckData.Hand.Count - hand);
            SelectUnit(hero);
        }
        await Reset();
        await Cast("study_partner", true, friend, 4, wanted: arcane);
        if (arcane)
            DrillEqual("Double Major draws", 1, hero.DeckData.Hand.Count);
        for (int tier = 0; tier <= 2; tier++)
        {
            await Reset();
            await Cast("study_partner", false, friend, tier);
            DrillCheck($"Buddy System tier {tier}", hero.Stats.Shield == 3 + tier && friend.Stats.Shield == 3 + tier, $"{hero.Stats.Shield} and {friend.Stats.Shield}");
        }

        // ── Pop Quiz and Read the Room ───────────────────────────────────
        for (int tier = 0; tier <= 4; tier++)
            foreach (int breadth in new[] { 1, 2, 3 })
            {
                await Reset(breadth);
                await Cast("pop_quiz", true, foeA, tier);
                bool negates = breadth >= (tier == 4 ? 2 : 3);
                DrillCheck($"Pop Quiz tier {tier} at Breadth {breadth}", foeA.NegateNextAction == negates && foeA.HasStatus("weakened") != negates,
                    $"negated {foeA.NegateNextAction}, weakened {foeA.Stats.StatusEffects.GetValueOrDefault("weakened")}");
                DrillEqual($"Pop Quiz tier {tier} damage", tier >= 3 ? 4 : 0, Hurt(foeA));
                DrillEqual($"Pop Quiz tier {tier} shield", tier >= 1 ? 2 : 0, hero.Stats.Shield);
            }
        for (int tier = 0; tier <= 2; tier++)
        {
            await Reset();
            await Cast("pop_quiz", false, null, tier);
            DrillCheck($"Read the Room tier {tier}", PlayFoes().All(f => f.CurrentIntent == null || f.CurrentIntent.Revealed), $"{PlayFoes().Count(f => f.CurrentIntent is { Revealed: false })} hidden");
            DrillEqual($"Read the Room tier {tier} draws", tier == 2 ? 2 : 1, hero.DeckData.Hand.Count);
        }

        // ── Syllabus and Course Credits ──────────────────────────────────
        int[] seen = { 5, 6, 7, 7, 8 };
        for (int tier = 0; tier <= 4; tier++)
        {
            await Reset();
            hero.DeckData.DrawPile = Pile(CardSchool.Adept, CardSchool.Adept, CardSchool.Druid, CardSchool.Druid, CardSchool.Tinker,
                CardSchool.Enchanter, CardSchool.Arcanist, CardSchool.Necromancer, CardSchool.Chronomancer);
            await Cast("syllabus", true, null, tier);
            DrillEqual($"Syllabus tier {tier} keeps", seen[tier] - 2, hero.DeckData.Hand.Count);
            DrillEqual($"Syllabus tier {tier} schools", seen[tier] - 2, hero.DeckData.Hand.Select(Breadth.SchoolOf).Distinct().Count());
            DrillEqual($"Syllabus tier {tier} loses no card", 9, hero.DeckData.Hand.Count + hero.DeckData.DrawPile.Count);
            DrillEqual($"Syllabus tier {tier} mana", tier >= 3 ? 1 : 2, HeroSpent());
            DrillEqual($"Syllabus tier {tier} discounts", tier == 4 ? seen[tier] - 2 : 0, hero.DeckData.Hand.Count(c => State.GetCardDiscount(c) == 1));
        }
        for (int tier = 0; tier <= 2; tier++)
        {
            await Reset();
            hero.DeckData.Hand.AddRange(Pile(CardSchool.Druid, CardSchool.Druid, CardSchool.Tinker));
            await Cast("syllabus", false, null, tier);
            DrillEqual($"Course Credits tier {tier} mana for 2 schools", 1 - 2, HeroSpent());
            DrillEqual($"Course Credits tier {tier} shield", tier >= 1 ? 2 : 0, hero.Stats.Shield);
            DrillEqual($"Course Credits tier {tier} hand", tier == 2 ? 4 : 3, hero.DeckData.Hand.Count);
        }

        // ── Group Study and Shared Notes ─────────────────────────────────
        for (int tier = 0; tier <= 4; tier++)
            foreach (bool away in new[] { false, true })
            {
                await Reset(1, away ? far : close);
                await Cast("group_study", true, null, tier);
                bool reached = !away || tier >= 2;
                int cards = tier == 4 ? 2 : 1, heal = tier >= 3 ? 2 : 0;
                string where = $"Group Study tier {tier}{(away ? " far" : "")}";
                DrillEqual(where + " you draw", cards, hero.DeckData.Hand.Count);
                if (arcane)
                    DrillEqual(where + " ally draws", reached ? cards : 0, friend.DeckData.Hand.Count);
                DrillEqual(where + " ally shield", arcane || !reached ? 0 : tier == 0 ? 3 : 4, friend.Stats.Shield);
                DrillEqual(where + " heals", 60 + heal * (reached ? 2 : 1), hero.Stats.Health + friend.Stats.Health);
            }
        for (int tier = 0; tier <= 2; tier++)
        {
            await Reset();
            await Cast("group_study", false, friend, tier);
            DrillEqual($"Shared Notes tier {tier} shield", (arcane ? 0 : 4) + (tier >= 1 ? 2 : 0), friend.Stats.Shield);
            if (!arcane)
                continue;
            DrillEqual($"Shared Notes tier {tier} mana", 22, friend.Stats.Mana);
            DrillEqual($"Shared Notes tier {tier} draws", tier == 2 ? 1 : 0, friend.DeckData.Hand.Count);
        }

        // ── Lecture Circuit and Travel Day ───────────────────────────────
        int[] first = { 5, 6, 6, 6, 8 }, then = { 4, 5, 5, 5, 6 };
        for (int tier = 0; tier <= 4; tier++)
            foreach (int breadth in new[] { 1, 2, 3 })
            {
                await Reset(breadth);
                await Cast("lecture_circuit", true, foeA, tier);
                int others = PlayFoes().Where(f => f != foeA).Count(f => Hurt(f) == then[tier]);
                DrillCheck($"Lecture Circuit tier {tier} at Breadth {breadth}", Hurt(foeA) == first[tier] && others == breadth - 1
                    && PlayFoes().Sum(Hurt) == first[tier] + others * then[tier], string.Join(",", PlayFoes().Select(Hurt)));
                DrillEqual($"Lecture Circuit tier {tier} at Breadth {breadth} slows", tier >= 3 ? breadth : 0, PlayFoes().Count(f => f.HasStatus("slowed")));
            }
        for (int tier = 0; tier <= 2; tier++)
        {
            await Reset();
            await Cast("lecture_circuit", false, null, tier);
            DrillEqual($"Travel Day tier {tier}", tier == 2 ? 4 : 3, hero.Stats.BonusMoveRange);
            DrillEqual($"Travel Day tier {tier} shield", tier >= 1 ? 2 : 0, hero.Stats.Shield);
        }

        // ── Recital of Forms and Encore ──────────────────────────────────
        for (int tier = 0; tier <= 4; tier++)
        {
            await Reset(2);
            await Cast("recital_of_forms", true, null, tier);
            DrillEqual($"Recital of Forms tier {tier} cost", tier >= 2 ? 2 : 3, HeroSpent());
            DrillEqual($"Recital of Forms tier {tier} shield now", tier >= 1 ? 3 : 0, hero.Stats.Shield);
            CardHalf druid = NewCard(CardSchool.Druid).TopHalf, adept = NewCard(CardSchool.Adept).TopHalf;
            DrillEqual($"Recital of Forms tier {tier}, its own school", 0, State.NextSpellDiscount(hero, adept));
            DrillEqual($"Recital of Forms tier {tier}, a new school", 1, State.NextSpellDiscount(hero, druid));
            foreach (PersistentEffect effect in State.ActiveEffects)
                effect.Tick(State);   // a new turn
            State.SchoolsPlayedThisTurn.Clear();
            State.SchoolsPlayedThisTurn.Add(CardSchool.Druid);
            State.SchoolsPlayedThisTurn.Add(CardSchool.Tinker);
            hero.Stats.Shield = 0;
            hero.Stats.Mana = 20;
            await Cast("invigilation", false);
            DrillEqual($"Recital of Forms tier {tier}, next turn's first card", tier == 4 ? -1 : 0, HeroSpent());
            DrillEqual($"Recital of Forms tier {tier}, first card shield", tier == 4 ? 2 : tier == 3 ? 1 : 0, hero.Stats.Shield);
            hero.Stats.Mana = 20;
            await Cast("invigilation", false);
            DrillEqual($"Recital of Forms tier {tier}, second card", 1, HeroSpent());
            await Cast("recital_of_forms", true, null, tier, wanted: false);
        }
        for (int tier = 0; tier <= 2; tier++)
        {
            await Reset();
            await Cast("recital_of_forms", false, null, tier);
            DrillEqual($"Encore tier {tier}", tier == 2 ? 4 : 3, hero.DeckData.Hand.Count);
        }

        // ── Undeclared and Change of Major ───────────────────────────────
        for (int tier = 0; tier <= 4; tier++)
        {
            await Reset();
            await Cast("undeclared", true, null, tier);
            DrillEqual($"Undeclared tier {tier} pays nothing for itself", 0, hero.Stats.Shield);
            int shield = 0, drawn = 0, mana = 0, played = 1;
            Unit actor = arcane ? friend : hero;   // an ally's card counts too
            foreach (CardSchool school in new[] { CardSchool.Druid, CardSchool.Tinker, CardSchool.Arcanist })
            {
                played++;
                hero.DeckData.Hand.Clear();
                hero.Stats.Mana = friend.Stats.Mana = 10;
                hero.Stats.Shield = 0;
                Card card = NewCard(school);
                card.TopHalf = new CardHalf { OwnerCard = card, Name = $"Drill {school}", School = school, Targeting = new SelectSelfTarget() };
                await CastCard(actor, card, true, actor);
                shield = played == 2 && tier >= 2 ? 2 : played == 3 ? tier == 0 ? 3 : 4 : 0;
                drawn = played == 3 ? 2 : played == 4 && tier == 4 ? 1 : 0;
                mana = played == 3 && tier >= 3 || played == 4 && tier == 4 ? 1 : 0;
                DrillCheck($"Undeclared tier {tier} at Breadth {played}", hero.Stats.Shield == shield && hero.DeckData.Hand.Count == drawn && hero.Stats.Mana == 10 + mana,
                    $"{hero.Stats.Shield} shield, {hero.DeckData.Hand.Count} drawn, {hero.Stats.Mana - 10} mana");
            }
            SelectUnit(hero);
        }
        for (int tier = 0; tier <= 2; tier++)
        {
            await Reset();
            hero.DeckData.Hand.AddRange(Pile(CardSchool.Druid, CardSchool.Tinker, CardSchool.Arcanist));
            await Cast("undeclared", false, null, tier);
            DrillEqual($"Change of Major tier {tier} draws", tier == 0 ? 4 : 5, hero.DeckData.Hand.Count);
            DrillEqual($"Change of Major tier {tier} cost", tier == 2 ? 1 : 2, HeroSpent());
            DrillEqual($"Change of Major tier {tier} loses no card", 15, hero.DeckData.Hand.Count + hero.DeckData.DrawPile.Count);
        }

        // ── The two ladders finished with them ───────────────────────────
        int[] looked = { 1, 1, 1, 2, 2 };
        for (int tier = 0; tier <= 4; tier++)
        {
            await Reset();
            await Cast("appraise", true, null, tier);
            DrillEqual($"Appraise tier {tier} keeps", looked[tier], hero.DeckData.Hand.Count);
            await Reset();
            await Cast("invigilation", true, foeA, tier);
            DrillEqual($"Invigilation tier {tier}", new[] { 3, 4, 5, 5, 8 }[tier], Hurt(foeA));
            DrillCheck($"Invigilation tier {tier} statuses", foeA.HasStatus("weakened") && foeA.HasStatus("slowed") == (tier == 4), string.Join(",", foeA.Stats.StatusEffects.Keys));
        }
        await Reset();
        await Cast("appraise", false, null, 2);
        DrillEqual("Third Look", 2, hero.Stats.Shield);
        await Reset();
        await Cast("invigilation", false, null, 2);
        DrillEqual("Extended Hours", 2, hero.DeckData.Hand.Count);

        // ── Cards from other schools: the draft filter and the construct limit ──
        var open = OffSchoolCards.OpenSchools(SaveManager.ActiveSave);
        DrillCheck("the companion's school is open", arcane ? open.Contains(friend.School) : open.Count == 0, string.Join(",", open));
        var offered = CardDatabase.Blueprints.Where(b => b.School != CardSchool.Adept && b.Rarity != CardRarity.Legendary
            && !OffSchoolCards.UsesSchoolResource(b.Id)).ToList();
        foreach (var school in offered.GroupBy(b => b.School))
            GD.Print($"[Drill] {school.Key}: {school.Count()} cards an Adept may be offered");
        DrillCheck("every school has cards to offer", offered.Select(b => b.School).Distinct().Count() == 7, "");
        DrillCheck("a card that gains Charge is left out", OffSchoolCards.UsesSchoolResource("arcanist_grand_apparatus"), "");
        DrillCheck("a card that needs memorials says so", OffSchoolCards.NeedsLine("necromancer_elegy") == "Bottom half needs memorials",
            OffSchoolCards.NeedsLine("necromancer_elegy"));
        await Reset(1, friendHome);
        for (int deployed = 1; deployed <= 3; deployed++)
        {
            Card turret = CardDatabase.Instantiate(CardDatabase.Blueprints.First(b => b.Id == "tinker_deploy_turret"));
            SelectUnit(hero);
            hero.DeckData.Hand.Add(turret);
            bool stands = PlayHalf(hero, turret, true, null, Near(hero, 2)[0].Axial, "cast");
            await Settle();
            DrillEqual($"Turret {deployed} deploys", deployed <= 2 ? 1 : 0, stands ? 1 : 0);
        }
        DrillEqual("constructs without a Tinker", 2, ConstructRegistry.Count(State, hero.TeamId));
        foreach (Unit construct in playerUnits.Where(u => u != null && u.IsConstruct).ToList())
            NecroEffectUtil.Dismiss(State, construct);
        await Settle();

        // A half that lasts the fight is refused the second time.
        await Reset();
        await Cast("recital_of_forms", true);
        await Cast("recital_of_forms", true, null, 0, wanted: false);

        // The fight goes on with both fight-long effects in play and an ordinary deck.
        await Reset(1, friendHome);
        await Cast("undeclared", true, null, 4);
        await Cast("recital_of_forms", true, null, 4);
        hero.DeckData.Hand.Clear();
        hero.DeckData.DiscardPile.Clear();
        hero.DeckData.DrawPile = CardDatabase.Blueprints.Where(b => b.Pool == CardPool.Adept).Select(CardDatabase.Instantiate).ToList();
        hero.DeckData.Draw(5);
        hero.Stats.MaxMana = hero.Stats.Mana = 4;
        Place(hero, heroHome);
        foreach (Unit unit in new[] { hero, friend })
            unit.Stats.Health = unit.Stats.MaxHealth;
        foreach (Unit foe in dummies)
            NecroEffectUtil.Dismiss(State, foe);
        foreach (Unit foe in PlayFoes())
            foe.Stats.Health = foe.Stats.MaxHealth = 20;
        await Settle();

        GD.Print($"[Drill] {_drillChecks} checks, {_drillFailures.Count} failed");
        if (_drillFailures.Count > 0)
            throw new InvalidOperationException("Adept drill: " + string.Join("; ", _drillFailures));
    }
}
#endif
