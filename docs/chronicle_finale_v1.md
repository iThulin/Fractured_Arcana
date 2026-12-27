# The Convergence: the finale (chronicle v1)

**Status:** Ruled 2026-10-22 (F-1 to F-17, as recommended); drafted the same day. W6, task 12: the finale copy, outline sections 7 and 8, as engine data for the Convergence director (C6, convergence spec I2 to I6). Checked against `main` at `ac7ad6d`, the prologue, Part I v1.0.4, all seven seat arcs, W4 v1.0.1, Part II and Part III v1.0.1, and simulated with them. Those three point releases ship with this package: each drops a pronoun the copy had guessed for the traitor. Re-rendered 2026-10-22 for the rulings and re-checked with W7's point releases (W4 v1.0.2, Aurel's arc v1.0.1 and Cael's arc v1.0.1); the data is unchanged.

**Package:** `chronicle_finale_v1.zip`: two data files and one patch (the C3 finale lines, stacked on the prologue's archmagi patch). This doc and the JSON are rendered from one source, so the text below is exactly what ships.

**Reads with:** `docs/convergence_finale_spec_v1.md` (the five phases, the prep ledger, the invocations), `docs/narrative_frame_intro_finale_v1.md` section 6 (mirror staging, the entrance line, the three conferrals), `docs/canon_sheet_v1.md` (4.5, 5, 6, 8.1), `docs/archmage_arcs_v1.md` (T9-3, the mirror beat) and `docs/story_wiring_v1.md` (C1, and C6, new here).

## Summary

**The Gathering.** The hall is full again: the frozen afternoon, and moving through it everyone you brought through the edge. Each seat shows by its disposition: the allied stand behind their own frozen selves, the bought stand where the terms put them, the emptied and the lost leave only the afternoon's self in the chair. Wenna, if she came, stands along the wall with the class in the gap where you stood. You stand at the lectern beside the Provost, in front of the one unfinished letter in the hall: the thing he is coming to finish. Then the council, the three answers, and the Examiner's nod finishing at last.

**The Fracture.** You open: the edge goes out of you all the way round, and through the east doors is the same hall as the running world kept it, roofless, in the rain. Everything in here that is his starts to move. The spell that has hung an arm's length from where you stood for a year finishes its flight: annotated by Aurel, it misses; otherwise it strikes the letter, which holds. The traitor stands at the sphere and holds the glass, or comes up the aisle with the Keepers and breaks it again.

**The Threshold,** by path: the Rebinding, the Breach, or Between, where something on the other side writes on the Register's clean page and asks three questions.

**The Reckoning.** He comes in by the east doors out of the rain: ordinary, wet, ink on one finger. He looks at his empty chair, then at the ceiling, and says the line the frame wrote for him. He looks for the Erratum and does not find him. He sees you for the first time. When it is over he goes up to his chair and sits down, and the Second takes him, still. The Register writes: "Not as read." (385 words of Kassian in all.)

**The Aftermath and the Conferral.** Each path's world, with its cost said aloud; who stood with you; on Restoration, the seventh light. Then the line that stopped at Commencement finishes, in Wenna's hand if she came: "...names {wizard_name} into the discipline of {guild_name}." The Examiner says what she thinks. The Register finishes its first sentence since the afternoon.

**The strongest case against this:** This writes ahead of the engine. The director is six to ten sessions of C6 that nobody has started, and about a third of this copy narrates mechanics it does not have yet: three fronts, a spell that wounds the Anchor unless Aurel annotated it, a gate that turns back the second wave, the land holding one enemy, an anchor chosen by loyalty. If C6 lands differently, the finale will describe a fight the player did not have. And the climax is talk-heavy: five panels before the first blow, and the antagonist's end is a man sitting down in a chair.

**The answer:**

1. Every mechanical claim sits in one place: a flag-keyed paragraph, a director line or a single panel, each named in a ruling below (F-3, F-4, F-13, F-15). Overrule one and one line goes, nothing else. The spec already fixes the shape (five phases, the ledger, the fronts, the invocations, the anchor); this copy follows its v1 cut, not a guess.
2. The Gathering's panels are short. One of them holds the choice that matters most in the game, the answer; the other choice, who stands where, is the director's fronts screen, and the ledger is the director's too. Nothing talks during a fight except the banners the spec already allows, and Synthesis's one mid-beat.
3. The chair is the point: two chairs were empty at the naming. Hess fills hers if she came back. His fills last, in the one room he could not read, and the Second holds him the way it holds everything. He is not killed and not forgiven, and his last words concede nothing the Register would have to confirm. That keeps Liberation arguable to the end (R21).

**Confidence:** high on canon fit and voice, and on the wiring shape (the reference scheduler plays every step for every path, traitor and disposition); moderate on the staging calls the canon left open (F-2, F-3, F-8, F-12) and on the mechanics the copy assumes until C6 exists.

**Cost:** about 12,024 words: 27 panels (3,877), 496 lines (7,902; the director's among them) and the C3 lines (245). Filling the traitor and companion lines in for each person adds 5,619 words that were written once.

**Needs:** C1 with one new beat field (`flagArgs`) and a `Line` call for director lines; C6 to raise `on_convergence` once per step with its arguments (Appendix D) and to compose four lists; the C3 patch, after the prologue's. Install with every other story package.

## Rulings

**Ruled 2026-10-22:** all seventeen, as recommended. They were accepted with the go-ahead for W7, with no overrules.

**F-1. The finale is data on one hook**

The director (C6) raises `on_convergence` once per step and shows the panel that comes back; every beat is immediate and none has a once flag, so a reload that re-raises a step shows it again. The lists it builds itself (the council, the fronts, the fates, the recap) come from director lines it reads with `ChronicleScheduler.Line`. C1 gains one beat field, `flagArgs`: an argument that is true when a flag is set, for line lookups only.

*Recommended:* yes. *Confidence:* high.

**F-2. The door is the east doors**

Opening the Anchorhold opens its edge all the way round at once. Through the hall's east doors, where the Keepers came in that afternoon, is the running world's hall, roofless, in the rain; the rain stops at the threshold and hangs. Everything in here that is his moves again (the Keepers stopped mid-step, the spell); everything that is yours holds (the naming, the people). You stand at the lectern beside the Provost, in front of the letter of ink in the air above it: the Anchor the Fracture protects.

*Recommended:* yes. *Confidence:* moderate.

**F-3. Aurel's annotation is a revision**

At the Fracture the spell finishes its flight down the line it was drafted on. It was addressed to the next word, not to you. With `aurel_annotation` the Register falls open at his annotations and the spell goes where the margin says: it misses by a hand's breadth. Without it, it strikes the letter, which holds. Mechanics, for C6: without the annotation the Anchor starts the Fracture wounded.

*Recommended:* yes. *Confidence:* moderate.

**F-4. Cael's seventh layer turns back the second wave**

With `namer_seventh_layer` the gate fires once: the Fracture's second wave stands in the rain outside the gatehouse and cannot come in (C6: wave 2 does not spawn). Afterward Cael says, "Now you may thank me."

*Recommended:* yes. *Confidence:* moderate.

**F-5. The mirror beat follows the verb**

T9-3, ruled: united, the traitor stands at the sphere beside their frozen self and lays a hand on the glass to hold it, and speaks `finaleRedemptionLine`. Coerced, they come up the aisle with the Keepers and break the glass again, speaking `finaleSecondBetrayalLine`. Corrupted, they come with him and speak the same line in his words. Overthrown, there is no hall scene and no panel. The two lines ship for the pool of five in a patch stacked on the prologue's.

*Recommended:* yes. *Confidence:* high.

**F-6. The council is authored per companion**

Each of the 21 companions has a lean (8 Restoration, 6 Dominion, 7 Synthesis), argued in their own voice when their arc is finished and by a template otherwise. Anyone else leans by school, then by personality trait. This replaces the spec's school table for the 21, which leaves thirteen of them (no school) without a vote.

*Recommended:* yes. *Confidence:* moderate.

**F-7. The nod finishes at the Gathering**

After you answer him and before the door: her chin comes down the last hair of its travel, the first thing in the hall to finish. Four openings, by how many reports you gave. It sets `examiner_nod_complete`.

*Recommended:* yes. *Confidence:* high.

**F-8. The stopped line finishes with the guild**

The conferral finishes the line that stopped, on the line itself: "...the Aldric Academy names {wizard_name} into the discipline of {guild_name}." The guild is the discipline no faculty could supply, so the name is {wizard_name}, of {guild_name} (R13).

*Recommended:* yes. *Confidence:* moderate.

**F-9. Who speaks it**

Wenna, allied or coerced, on every path (R17, ruled): she steps out of the class's line, stands beside herself at the lectern, and finishes her sentence a year late. Otherwise: on Restoration the archmagi who came, together (one alone if only one came, the Register itself if none did); on Dominion the guild, in new words, striking her line; on Synthesis everyone who came through the edge, and the other side reads it back. The Register notes whose sentence it was. A traitor who broke the glass again is not among the archmagi who came.

*Recommended:* yes. *Confidence:* moderate.

**F-10. The Examiner's opinion**

R12: after the name she says the school you hold the most mastery points in (ties in CardSchool order), one line per school, and adds a line when it matches your stated intention.

*Recommended:* yes. *Confidence:* moderate.

**F-11. Kassian's entrance**

Out of the rain by the east doors, ordinary, with ink on one finger; his empty chair; the ceiling; the frame's line, verbatim; he looks for the Erratum, says he is not here, and does not say what he would have said. He sees you for the first time. Variants: Hess back in her chair, the study heard, the Deal refused or accepted, and a second finale ("I find I cannot keep you").

*Recommended:* yes. *Confidence:* high.

**F-12. His end is a chair**

Beaten, he says his last words (one per path), goes up to his empty chair, sits, and the Second takes him, still. Held, not killed. The Register writes "Not as read." His words concede nothing the Register must confirm: Restoration, he hopes you are right and does not expect it; Dominion, you agree with him about everything but whose hand; Synthesis, he did not read it, and finds not knowing restful.

*Recommended:* yes. *Confidence:* moderate.

**F-13. The seventh light**

Restoration: the glass needs someone to stay in it, the way the Druids gave themselves at the forging. A companion qualifies when they are present, their arc is finished, they are at Trusted or above and they are not dissenting; the one with the highest loyalty steps up (ties in roster order), with a last line of their own. If nobody qualifies, you do, for the rest of the reading, and C6 offers Let It Rest only. The two specs differ here ("sufficient loyalty" against "highest-loyalty completed-arc"); this takes both.

*Recommended:* yes. *Confidence:* moderate.

**F-14. Each world names its cost**

Restoration: a child who lit a candle last winter tries again and cannot, and nobody will know if that was a mercy. Dominion: the leaks become wells and the seep is now yours to read, and the Register does not recognize a letter in your hand. Synthesis: magic comes back by measures, some spells change, and nobody can read where any of it goes.

*Recommended:* yes. *Confidence:* high.

**F-15. The three fronts**

The spec's names, sited in the Anchorhold: the Observatory Approach (the path to the dome), the Long Stair (up from the gatehouse) and the Provost's Door (behind the dais). News for each, held or lost, with or without someone posted.

*Recommended:* yes. *Confidence:* moderate to high.

**F-16. Defeat keeps the spec's words**

The reel-back from the spec, word for word as `main` shows it today, after one line for the phase you fell in.

*Recommended:* yes. *Confidence:* high.

**F-17. Synthesis keeps on what you learned**

Three questions after the Threshold fight: what the wall was for, what it cost, what you are. An answer that needs something you learned (Aurel's pages or his confession; Ondria's fault, Maren's reading or the stone by the road; the counter-lens, the fifth angle or the Erratum's message; or your school) sets `synthesis_kept_<n>`. Anyone can give the other answers; C6 adds 0.1 to the Reckoning's difficulty for each, as the spec has it.

*Recommended:* yes. *Confidence:* moderate.

## How it plays

The director raises `on_convergence` with each step in this order and shows what comes back. A step with nothing to show is skipped.

1. **The Conjunction** (live code): Open the Anchorhold. The director starts.
2. **gathering:** The Gathering. Sets `chronicle_convergence_entered`.
3. **council:** The Council, with the votes the director composes from `council_lean` and `council_vote`, one per companion present. `council_split` counts them: unanimous, majority (one answer has more than half), split, or empty.
4. **commit:** Answer Him. The card sets `convergence_path_<path>`; the director writes `Convergence.Path` from it.
5. **dissent:** Not Everyone, only when somebody dissents.
6. **nod:** The Nod. Sets `examiner_nod_complete`.
7. **ledger:** What You Carry In (the director composes it from the ledger and invocation lines).
8. **The fronts** (the director's screen, from `front_name` and `front_desc`).
9. **fracture, mirror:** The East Doors, then the traitor's panel (none if overthrown). Then the Fracture fight, with the `fracture_wave`, `objective` and `warden_banner` lines.
10. **fracture_won:** The Hall Holds, with the news the director composes from `front_news`.
11. **threshold:** the path's panel, then its fight (Restoration announces `activation`; Dominion shows `weapon` when an invocation is spent). On Synthesis, **question_1** to **question_3** after the fight.
12. **reckoning:** The Reckoning, then the fight, with the `reckoning_shift` banner. On Synthesis, **reckoning_mid** (The Next Line) between its two stages.
13. **reckoning_won:** Not As Read.
14. **aftermath, anchor, fates:** the path's world; on Restoration, The Seventh Light; then Who Stood With You (the director composes the fates, leaving the anchor out).
15. **conferral, minutes:** The Conferral Completes (sets `chronicle_convergence_won`), then The Minutes (the director composes the recap). Then the live routing: Perfect the Timeline (with the `era_banner` line) or Let It Rest.
16. **defeat:** in any phase, The Anchor Takes You Back, in place of the placeholder panel.

## What changed from the outline and the spec

- **The council** ships as 21 authored votes, three templates and a lean table, not 63 lines by school and arc state (F-6).
- **The conferral finishes the stopped line** with the guild, which reconciles R13 with the prologue's clause (F-8).
- **Kassian's end** (he sits in his chair) and **"Not as read."** are new; the spec had a boss defeat and nothing after it (F-12).
- **The Erratum's absence** is noted twice: by Kassian at the Reckoning and by the Register at the conferral.
- **Kassian's announcement lines:** the spec's one, and a second wave line that reads the seventh layer (F-4).
- **The mid-fight line per path** is the shift banner; Synthesis also gets its mid-beat panel.
- **Companion fates:** 21 unique lines and four templates, plus 21 last lines for the anchor.
- **The recap and the era banners** ship as director lines, ready for the text recap the spec calls v1.
- **Defeat** keeps the spec's copy and adds the phase line (F-16).
- **The seal anchor comes before the fates** (the spec lists it after): the glass asks for someone as it sets, and the morning's count can then leave their line empty.
- **The mirror beat redeems only the united traitor** (T9-3, ruled): the spec redeemed anyone resolved, coerced and overthrown included.
- **Lines about the traitor and the companions are filled in per person,** so the pronouns follow them: Aurel, Joren and Bram he, Ondria she, Cael they, and each companion as their arc writes them. Hirelings keep the they line.

## The script

Each panel as it ships. Choices follow the panel; the italic line after a choice lists what it does. `{tokens}` are filled before the panel shows (Appendix B); the line groups under a panel are the text its tokens can take.

### Phase 1. The Gathering

#### The Gathering

`chronicle_fin_gathering`

**When:** step `gathering`. Sets `chronicle_convergence_entered` and `chronicle_all_seats_once` (Eternal), grants `the_convergence`.

> The hall is full again.
>
> The families sit in their rows in their good clothes, as they have sat since the afternoon of Commencement, every one of them caught between one breath and the next. The graduating class stands along the wall in borrowed robes: twenty-six of them, and a gap. The Keepers stand in the east doors in sealed-sky blue, stopped mid-step. The spell hangs where it has always hung, a line of white fire an arm's length from the place where you stood. {sphere_state}
>
> In among all of it, moving, are the people you brought through the edge: everyone who would come, and everyone who had to. They stand in the aisles between the families the way you stand in someone else's house, and they keep their voices down.
>
> {dais_wenna}
>
> {dais_aurel}
>
> {dais_hess}
>
> {dais_joren}
>
> {dais_namer}
>
> {dais_conductor}
>
> {dais_engineer}
>
> {dais_traitor}
>
> The Astrologer's chair is empty. It was empty at the naming, and it is empty now, and everyone in the hall who is alive keeps not looking at it.
>
> You go up to the lectern, where the Provost stands with her mouth open on the next word, and take your place beside her. Above the place where the Register lay, the ink of the next letter still stands in the air, unfinished. It is the one thing in the hall that is yours. It is what he is coming to finish.
>
> {remembrance}
>
> 'Be it recorded,' says the Register, 'that the hall is full.' It sounds, for once, as if it would like to stop there.

**1. Look at them.**

You look at them, every one, the living and the held, and the Register writes down who came, each in their own hand. It takes a while. Nobody hurries you. Tonight, for the first time in a year, there is nowhere else to be.

**The sphere (`{sphere_state}`)**

- *fragments_home=0:* Above the dais the sphere is caught in the act of breaking, six shards a finger's width apart, and none of them is warm.
- *fragments_home=1:* Above the dais the sphere is caught in the act of breaking, six shards a finger's width apart, and one of them is warm: the piece you brought home.
- *fragments_home=2:* Above the dais the sphere is caught in the act of breaking, six shards a finger's width apart, and two of them are warm: the pieces you brought home.
- *fragments_home=3:* Above the dais the sphere is caught in the act of breaking, six shards a finger's width apart, and three of them are warm: the pieces you brought home.
- *fragments_home=4:* Above the dais the sphere is caught in the act of breaking, six shards a finger's width apart, and four of them are warm: the pieces you brought home.
- *fragments_home=5:* Above the dais the sphere is caught in the act of breaking, six shards a finger's width apart, and five of them are warm: the pieces you brought home.
- *fragments_home=6:* Above the dais the sphere is caught in the act of breaking, six shards a finger's width apart, and every one of them is warm. From the doors it very nearly looks whole.

**Wenna (`{dais_wenna}`)**

- *disp_wenna=allied:* Wenna Aldric stands along the wall with the graduating class, in the gap where you stood, in a borrowed robe buttoned to the throat. She has her spectacles folded in one hand. She does not look at the lectern, where she is also standing.
- *disp_wenna=coerced:* Wenna Aldric stands along the wall with the graduating class, in the gap where you stood. She came because the accession list left her no proper alternative, and she has told you so, in complete sentences. She has never left a sentence unfinished in her life. She does not mean to start tonight.
- *disp_wenna=overthrown:* Only one Wenna Aldric is in the hall: the one at the lectern, with her mouth open on the next word. The other lost her seat to you, and is somewhere out in the running world, keeping a list.
- *fallback:* Only one Wenna Aldric is in the hall: the one at the lectern, with her mouth open on the next word. The other is his now. The Severed Curriculum teaches everything her Academy taught, except how to stop.

**Aurel (`{dais_aurel}`)**

- *traitor=aurel:* (empty)
- *disp_aurel=allied:* Aurel Pendry stands behind his own chair, where the Aurel Pendry of that afternoon sits with a pen behind his ear. He has his shorthand open, and he is annotating the room.
- *disp_aurel=coerced:* Aurel Pendry stands behind his own chair, where your terms require him to stand. He corrected the terms twice before he signed them, both times in your favor. You still have not worked out why.
- *disp_aurel=overthrown:* In the Reviser's chair the Aurel Pendry of that afternoon sits alone, a pen behind his ear. The other lost his seat to you, and his margins are empty.
- *fallback:* In the Reviser's chair the Aurel Pendry of that afternoon sits alone. The other is his now, revising everything toward the Astrologer's preferred conclusion.

**Hess (`{dais_hess}`)**

- *disp_hess=allied:* Hess is in her chair. It was empty at the naming; she left it before the wards broke. Tonight she came in by the side door and sat down in it without a word, and the crow on her shoulder is facing the east doors.
- *disp_hess=coerced:* Hess is in her chair. Nobody can say what brought her. The land does not bargain, and neither, as far as anyone knows, does she.
- *disp_hess=overthrown:* Hess's chair is empty, as it was at the naming. Her seat was taken from her, and the land did not intervene.
- *fallback:* Hess's chair is empty, as it was at the naming. The Severed Root does not come indoors.

**Joren (`{dais_joren}`)**

- *traitor=joren:* (empty)
- *disp_joren=allied:* Joren Kall stands behind his own chair, where the Joren Kall of that afternoon sits with the weather in his face. In here the argument in him has stopped. He looks like a man listening to one voice, and it is his.
- *disp_joren=coerced:* Joren Kall stands behind his own chair. He came on terms, and he keeps his eyes on the east doors, where the weather will come in.
- *disp_joren=overthrown:* In the Vessel's chair the Joren Kall of that afternoon sits alone with the weather in his face. The other lost his seat to you, and the Covenant answers to the guild.
- *fallback:* In the Vessel's chair the Joren Kall of that afternoon sits alone. The other is out in the Scoured, where one side of the argument won.

**Cael (`{dais_namer}`)**

- *traitor=namer:* (empty)
- *disp_namer=allied:* Cael Morn stands behind their own chair, every layer of them turned toward the east doors. They have not sat down. They have not said they are not finished, either, which you have learned is a layer of its own.
- *disp_namer=coerced:* Cael Morn stands behind their own chair. The paper they put in your pocket is still there. They have not asked for it back.
- *disp_namer=overthrown:* In the Namer's chair the Cael Morn of that afternoon sits alone. The other lost their seat to you, layer by layer.
- *fallback:* In the Namer's chair the Cael Morn of that afternoon sits alone. The other is with the Unwritten now, unmaking what they used to build.

**Ondria (`{dais_conductor}`)**

- *traitor=conductor:* (empty)
- *disp_conductor=allied:* Ondria Vell stands behind her own chair with a bottle she cannot open in here and has brought anyway. Now and then she looks along the line of the class to the third from the end, and then at the man in the back row, half risen from his seat.
- *disp_conductor=coerced:* Ondria Vell stands behind her own chair. She came on your terms. She has added them to the tab.
- *disp_conductor=overthrown:* In the Conductor's chair the Ondria Vell of that afternoon sits alone. The other lost her seat to you, and nobody is pouring.
- *fallback:* In the Conductor's chair the Ondria Vell of that afternoon sits alone. The other has closed the bar. The Silent Table serves no one.

**Bram (`{dais_engineer}`)**

- *traitor=engineer:* (empty)
- *disp_engineer=allied:* Bram Korro stands behind his own chair with both hands in his pockets, because it is the only way he can keep them there. His notebook is open on the seat beside the Bram Korro of that afternoon, and he is writing down everything that has not happened yet.
- *disp_engineer=coerced:* Bram Korro stands behind his own chair, on terms he read twice and signed once. He has marked seventeen places where tonight could go wrong. He considers that optimistic.
- *disp_engineer=overthrown:* In the Engineer's chair the Bram Korro of that afternoon sits alone, his hands folded so they will stay still. The other lost his workshop to you.
- *fallback:* In the Engineer's chair the Bram Korro of that afternoon sits alone. The other builds without safety constraints now, in the Unshackled Forge.

**The traitor, at the sphere (`{dais_traitor}`)**

- *traitor_disp=allied:* At the sphere, beside {traitor_short} as they were that afternoon, frozen mid-stride with one palm flat on the glass as it breaks, stands {traitor_full} as they are now. They keep both hands at their sides, and they do not look away.
- *traitor_disp=coerced:* At the sphere {traitor_short} stands as they were that afternoon, frozen mid-stride with one palm flat on the glass. The place beside them is empty. The one who pledged to you is late.
- *traitor_disp=overthrown:* At the sphere {traitor_short} stands as they were that afternoon, frozen mid-stride with one palm flat on the glass, and nobody stands beside them. You took that seat by force. There is no one left to bring in.
- *traitor_disp=corrupted:* At the sphere {traitor_short} stands as they were that afternoon, frozen mid-stride with one palm flat on the glass. The place beside them is empty. The one from the running world belongs to the Astrologer now, and is somewhere on the far side of the east doors.
- *fallback:* (empty)
- *Also filled in for each traitor, so the pronouns follow them: Aurel, Joren and Bram he, Ondria she, Cael they. The they version is shown.*

**A second finale (`{remembrance}`)**

- *remembered=true:* Under your arm the Register murmurs that it has this on file: the full hall, the empty chair, the letter in the air. Another reading, the same hall. It turns to a clean page anyway.
- *fallback:* (empty)

### The Council and the answer

#### The Council

`chronicle_fin_council`

**When:** step `council`. `{council_votes}` is the director's: one `council_vote` line per companion present.

> Before you open the door, you ask them what to do with it. It is the last thing you will be able to ask anyone.
>
> {council_votes}
>
> {council_tally}
>
> 'The answer,' says the Register, 'is the candidate's. The Register has looked for a precedent. There is none.'

**Choice:** Answer him.

#### Answer Him

`chronicle_fin_commit`

**When:** step `commit`. The card's flag tells the director the path.

> There are three ways to answer him. Tonight only one of them can be yours.
>
> The Register lays them out on a clean page, in your hand, the way it took down your stated intention on the morning of the Trial: three lines, and a margin.
>
> Whatever you answer, the hall will hold you to it. Once the door is open there is no taking it back.

**1. Restoration: put the Seal back.**

You say it, and the Register writes it in your hand and underlines it once: Restoration. He was wrong, you will tell him, or the price was too high; either way you are putting it back. It will need every piece you brought home. It will need someone to stay in it.

*sets `convergence_path_restoration`.*

**2. Dominion: take what he opened.**

You say it, and the Register writes it in your hand and underlines it once: Dominion. He was right, you will tell him, and what he opened is yours now. Somewhere in the hall someone lets out a breath, and somewhere else someone holds one.

*sets `convergence_path_harness`.*

**3. Synthesis: make the Seal breathe.**

You say it, and the Register writes it in your hand and underlines it once: Synthesis. Half of what he read was true, you will tell him, and so was half of what he broke. You mean to make the Seal something the world can breathe through. The Register reads the line back to itself twice, as if to be sure it says what it says.

*sets `convergence_path_synthesis`.*

#### Not Everyone

`chronicle_fin_dissent`

**When:** step `dissent`, only with `dissent=true`.

> Not everyone in the hall agrees with you.
>
> The Register writes down who: {dissenter_names}. Each name goes down in the hand it belongs to.
>
> Everyone on that line came through the edge on your word, and tonight will stand where you put them. When it is over, everyone on that line will go. Nobody says so. Nobody has to.

**1. Thank them anyway.**

You thank them. You get a nod for it, and no more. It is not agreement. It is something you will remember longer.

**How the hall voted (`{council_tally}`)**

- *council_split=unanimous:* When the last of them has spoken the hall is very quiet. Every answer in it is the same answer, each in its own words.
- *council_split=majority:* When the last of them has spoken, more than half the hall has given one answer, and the rest have not. The Register writes every word in the hand that said it, and does not count.
- *council_split=split:* When the last of them has spoken, no answer has more than half the hall. The Register writes them all down and leaves the last line for your hand.
- *fallback:* There is nobody to ask. The Register writes the question down anyway, in your hand, and leaves the answer to you.

### The Nod

#### The Nod

`chronicle_fin_nod`

**When:** step `nod`. Sets `examiner_nod_complete` (Eternal).

> Before you open the door you go down to the foot of the dais, where the Examiner has stood since the morning of your Trial, caught in the middle of a nod. You take your place on the examination floor, at the distance she likes.
>
> {nod_progress}
>
> You report, one last time: that you have answered him, and that you are going to open the door.
>
> The nod finishes.
>
> It is a small thing. Her chin comes down the last hair of its travel, and stops there, and stays. Of everything in the hall, it is the first thing to finish. She still has not said what she thinks. She is keeping it, you understand, until the board has had its say.
>
> 'Be it recorded,' says the Register, very quietly, 'that the Examiner has nodded.' It underlines it twice.

**Choice:** Go to the doors.

**By reports given (`{nod_progress}`)**

- *reports=3:* You have reported to her three times. The nod is so nearly finished that the whole hall seems to lean toward it.
- *reports=2:* You have reported to her twice. The nod has come a long way since that morning. It has a little way still to go.
- *reports=1:* You reported to her once, after the first piece came home. The nod has moved since then. You are almost sure of it.
- *reports=0:* You have never reported to her. You meant to. The nod has waited for you anyway, exactly where it was.

### Phase 2. The Fracture

#### The East Doors

`chronicle_fin_east_doors`

**When:** step `fracture`, before the fight. Reads `aurel_annotation` and `warden_communion_earned`; grants `the_east_doors`.

> You walk down the hall between the families and the frozen Keepers, to the east doors, and stand in them. You are the door. You have been told so often enough.
>
> You open.
>
> The edge goes out of you like a held breath let go, all the way around the Anchorhold at once, and through the east doors, where the courtyard has always been, there is a hall.
>
> It is this hall, as the running world kept it. It has no roof. Grass grows between the stones of the examination floor, and rain is coming down on the empty dais and the empty cradle, and at the far end, where the stair goes up behind the dais, a lamp is lit in a high window. Where the two floors meet the rain comes in through the doors, and stops in the air above the dry stones of the afternoon, and hangs there, the way everything in here hangs.
>
> Then, in here, everything that is his begins to move.
>
> The Keepers in the doorway finish their step, and take another.
>
> {spell_fate}
>
> {warden_watch}
>
> You go back up the hall to the lectern, to your place, and stand in front of the letter of ink in the air. Behind you the Keepers come on, unhurried. Beyond the rain someone is reading toward the door, line by line, the way he reads everything. The door is open. He can see it now.
>
> 'Be it recorded,' says the Register, 'that the door is open.' And then, because it cannot help itself: 'Once.'

**Choice:** Hold the hall.

**The spell (`{spell_fate}`)**

- *annotated=true:* The spell moves. After a year an arm's length from the place where you stood, it finishes its flight down the line it was drafted on, past that place, toward the lectern. Under your arm the Register falls open at Aurel Pendry's annotations, copied in his hand, and the spell, as if it had been reading over your shoulder, goes where the margin says. It misses. It passes the lectern by a hand's breadth and goes out against the stone behind the dais, and leaves a mark there no wider than a pen stroke. 'Received,' says the Register.
- *fallback:* The spell moves. After a year an arm's length from the place where you stood, it finishes its flight down the line it was drafted on, past that place, toward the lectern, and strikes the letter of ink standing in the air above it. The letter shudders, and holds. It was never addressed to you. It was addressed to the next word, and the next word has not been said.

**The Warden's Watch (`{warden_watch}`)**

- *warden=true:* Far below, at the ring of stones under the fallen seat, the land takes hold. Out in the rain one of the Keepers stops, and cannot start again. At the end, the land will hold. It has begun early.
- *fallback:* (empty)

### The mirror beat

#### The Other Hand

`chronicle_fin_mirror_stand`

**When:** step `mirror` with the traitor allied.

> At the sphere, {traitor_full} watches the Keepers come up the aisle.
>
> {hold_glass}
>
> '{traitor_redemption}'
>
> {penance_kept}
>
> The Keepers see who is standing at the sphere, and how. You watch them see it. For the first time all night, they hesitate.

**Choice:** Stand at the sphere.

#### A Second Time

`chronicle_fin_mirror_second`

**When:** step `mirror` with the traitor coerced.

> The one who pledged to you comes in with the Keepers.
>
> {walk_in}
>
> {seen_coming}
>
> {at_sphere}
>
> '{traitor_second}'
>
> {treachery_kept}
>
> The glass, which has been breaking for a year, begins to break again.

**Choice:** Go to the sphere.

#### With Him

`chronicle_fin_mirror_his`

**When:** step `mirror` with the traitor corrupted.

> Up the aisle in the middle of the Keepers comes {traitor_full}, walking the way the Keepers walk: as if every step had been read in advance.
>
> {lost_to_him}
>
> '{traitor_second}'
>
> {voice_words}

**Choice:** Go to the sphere.

**United: the other hand (`{hold_glass}`)**

- *fallback:* Beside them {traitor_short} stands as they were that afternoon, frozen mid-stride, one palm flat on the glass as it breaks. The one from the running world looks at that hand for a long moment. Then they lay their own beside it, flat on the glass, and press, the way you hold a cracked bowl together.
- *Also filled in for each traitor, so the pronouns follow them: Aurel, Joren and Bram he, Ondria she, Cael they. The they version is shown.*

**United, after the hall question (`{penance_kept}`)**

- *answered=true:* They answered you once in this hall, in front of their own hand. They are keeping the answer.
- *fallback:* (empty)
- *Also filled in for each traitor, so the pronouns follow them: Aurel, Joren and Bram he, Ondria she, Cael they. The they version is shown.*

**Coerced: up the aisle (`{walk_in}`)**

- *fallback:* Up the aisle among the Keepers, unhurried, the way they walked to the sphere that afternoon, comes {traitor_full}, and nobody in sealed-sky blue looks at them twice. You do.
- *Also filled in for each traitor, so the pronouns follow them: Aurel, Joren and Bram he, Ondria she, Cael they. The they version is shown.*

**Coerced: how you know the walk (`{seen_coming}`)**

- *glass=true:* This time you see it coming. You have watched it from inside the glass, the rushed hand from behind the palm, and you know the walk.
- *fallback:* This time you see it coming. You know the walk. You were standing in front of it the first time.

**Coerced: at the sphere (`{at_sphere}`)**

- *fallback:* At the sphere they stop beside {traitor_short} as they were that afternoon, and lay their palm on the glass beside the frozen one.
- *Also filled in for each traitor, so the pronouns follow them: Aurel, Joren and Bram he, Ondria she, Cael they. The they version is shown.*

**Coerced, after the hall question (`{treachery_kept}`)**

- *answered=true:* They answered you once, in this hall: what the Astrologer showed them, and why. You coerced them. You never refuted them. They have not stopped knowing the difference.
- *fallback:* (empty)
- *Also filled in for each traitor, so the pronouns follow them: Aurel, Joren and Bram he, Ondria she, Cael they. The they version is shown.*

**Corrupted: at the sphere (`{lost_to_him}`)**

- *fallback:* They were never yours to lose. The reading took them before you could answer them. At the sphere they stop beside {traitor_short} as they were that afternoon, and lay a palm on the glass beside the frozen one, the way you would lay a hand on a page you wrote a long time ago.
- *Also filled in for each traitor, so the pronouns follow them: Aurel, Joren and Bram he, Ondria she, Cael they. The they version is shown.*

**Corrupted: whose words (`{voice_words}`)**

- *fallback:* The voice is theirs. The words are the Astrologer's. The glass, which has been breaking for a year, begins to break again.
- *Also filled in for each traitor, so the pronouns follow them: Aurel, Joren and Bram he, Ondria she, Cael they. The they version is shown.*

### After the Fracture

#### The Hall Holds

`chronicle_fin_hall_holds`

**When:** step `fracture_won`. `{front_news}` is the director's.

> The last Keeper in the hall goes down on the examination floor, and after that there is only the rain at the doors, hanging.
>
> {front_news}
>
> {seventh_layer}
>
> Above the lectern the letter of ink still stands in the air. It held.
>
> 'Be it recorded,' says the Register, 'that the hall held.' A pause. 'Again.'

**Choice:** Go to the glass.

**Cael's seventh layer (`{seventh_layer}`)**

- *layer=true:* At the gatehouse the seventh layer fired, once, when it mattered. The second wave is still standing out in the rain on the far side of the arch, not one of them able to say why they cannot come in. Cael Morn has not moved from where they stood all night. 'Now,' they say, 'you may thank me.'
- *fallback:* (empty)

### Phase 3. The Threshold

#### The Rebinding

`chronicle_fin_threshold_restoration`

**When:** step `threshold` on Restoration, before the fight.

> The wound in the sphere is right there.
>
> Inside the Second it is still the instant it happened: six shards a finger's width apart, and between them, where the Seal was, a breach no wider than a hand, fresh, still opening. Through it, very faintly, comes the sound of something enormous turning over in its sleep.
>
> {rebinding_pieces}
>
> {rebinding_begin}

**Choice:** Hold the breach.

#### The Breach

`chronicle_fin_threshold_harness`

**When:** step `threshold` on Dominion, before the fight.

> The wound in the sphere is right there.
>
> Inside the Second it is still the instant it happened: six shards a finger's width apart, and between them, where the Seal was, a breach no wider than a hand, fresh, still opening. Through it, very faintly, comes the sound of something enormous turning over in its sleep.
>
> You do not close it. You put your hand into it.
>
> It is like putting your hand into a river at night: cold, then not cold, then nothing at all but the pull. Everything he opened is on the other side of it, moving, belonging to nobody.
>
> The pieces you brought home turn in the glass to face the breach, the way a hall turns to face a door. They are not keys tonight.
>
> The breach widens to let you through.

**Choice:** Go through.

#### Between

`chronicle_fin_threshold_synthesis`

**When:** step `threshold` on Synthesis, before the fight.

> The wound in the sphere is right there.
>
> Inside the Second it is still the instant it happened: six shards a finger's width apart, and between them, where the Seal was, a breach no wider than a hand, fresh, still opening. Through it, very faintly, comes the sound of something enormous turning over in its sleep.
>
> You do not close it, and you do not go through it. You stand in it: in the place between the glass and whatever is on the other side, where nobody has ever stood, and you listen.
>
> Something on the other side is listening back.
>
> It is not a voice. Under your arm the Register opens by itself to a clean page, and something begins to write on it in a hand the Register has never held: letters like weather, like frost growing on a window, like nothing at all.
>
> 'Be it recorded,' the Register whispers, 'that it can read.'

**Choice:** Read back.

**Restoration, by pieces home (`{rebinding_pieces}`)**

- *fragments_home=6:* Every piece is home. Six refusals lie warm in the glass, waiting to be set back the way they were set the first time.
- *fragments_home=0:* None of the pieces is home. The glass has nothing to give back but its own cold shards, and the breach knows it.
- *fallback:* Not every piece is home. Where the missing ones should be the glass is dark, and the breach is wider there, and it will take longer to close.

**Restoration: the work (`{rebinding_begin}`)**

- *fragments_home=0:* You put both hands on the glass where {traitor_short}'s palm broke it, and begin anyway. The Fast has a word for what you are doing, and the word is refusal. With nothing to give back, you refuse on the world's behalf with your own hands, and hold the breach while the glass remembers how to close. Every round of it, something comes up through the breach to stop you.
- *fallback:* You put both hands on the glass where {traitor_short}'s palm broke it, and begin. The Fast has a word for what you are doing, and the word is refusal. You give the glass back what it held, one piece at a time, and refuse on the world's behalf what each piece's maker refused. Each time, something comes up through the breach to stop you.

### Synthesis: the three questions

#### The First Question

`chronicle_fin_question_1`

**When:** step `question_1` on Synthesis, after the Threshold fight. A gated answer sets `synthesis_kept_1`.

> When the fighting stops, the hand that is not a hand writes again on the clean page, slowly, as if it were learning letters by watching yours.
>
> The Register reads it out, because somebody has to. 'It asks,' says the Register, 'what the wall was for.'

**1. 'Both. It kept you out, and it kept magic in.'**

The hand on the page goes still for a long time. Then it writes one mark under your answer. The Register cannot read it, and copies it anyway. It looks like agreement. It looks like a door left on the latch.

*shown only with `chronicle_aurel_pages_heard`; sets `synthesis_kept_1`.*

**2. 'Both. A man wrote me sixty pages to say so, and it did not help him.'**

The hand on the page goes still. Then it writes one mark under your answer, the way a reader marks a line worth coming back to.

*shown only with `chronicle_aurel_shadow_pages_heard`; sets `synthesis_kept_1`.*

**3. 'A rule with two clauses. Everyone only ever read one of them.'**

The hand writes the rule out under yours, both clauses, in letters like frost. It has been reading the other clause for a very long time.

*shown only to a Arcanist; sets `synthesis_kept_1`.*

**4. 'To keep you out.'**

The hand writes nothing. After a while the Register turns the page for it, as if to spare everyone.

**5. 'To starve the world. He was right about that.'**

The hand writes nothing. The Register, very primly, writes your answer down in your hand and does not underline it.

#### The Second Question

`chronicle_fin_question_2`

**When:** step `question_2` on Synthesis. A gated answer sets `synthesis_kept_2`.

> The hand writes again, faster now, as if it had found its way into the language.
>
> 'It asks,' says the Register, 'what it cost. The opening. It wants to know what it cost.'

**1. 'People. They count themselves, every one.'**

The hand writes your answer under its question, and then a long row of small marks after it, one for each, as if it had been told to count.

*shown only with `chronicle_conductor_fault_heard`; sets `synthesis_kept_2`.*

**2. 'People. A woman who opened a gate for her dead told me their names.'**

The hand writes your answer under its question, and then a long row of small marks after it, one for each. It does not stop until the line runs off the page.

*shown only with `chronicle_conductor_shadow_fault_heard`; sets `synthesis_kept_2`.*

**3. 'Names. Someone in my guild reads them aloud once a year.'**

The hand writes nothing for a moment. Then, slowly, it begins to copy names off the facing page of the Register, where the honored dead are kept, as if it wanted to learn them.

*shown only with `remember_maren_arc_complete`; sets `synthesis_kept_2`.*

**4. 'A stone by a road, with my name first on it.'**

The hand writes your name. It is the first thing it has written that the Register can read, and the Register goes very quiet.

*shown only with `fallen_seat_walked`; sets `synthesis_kept_2`.*

**5. 'The dead. Ask them. They keep better accounts than he does.'**

Something on the other side of the breach asks them. You feel it go past you, the way you feel a draft. When it comes back, the hand writes your answer again, underlined.

*shown only to a Necromancer; sets `synthesis_kept_2`.*

**6. 'A price. He paid it once.'**

The hand writes your answer back to you, word for word, and leaves it there, the way a teacher leaves a wrong sum on the board.

**7. 'Whatever it cost, it's paid.'**

The hand writes nothing. On the other side of the breach something waits to see whether you will try again.

#### The Third Question

`chronicle_fin_question_3`

**When:** step `question_3` on Synthesis. A gated answer sets `synthesis_kept_3`.

> The last line the hand writes is short. It underlines it, which you did not know it could do.
>
> 'It asks,' says the Register, and for once its voice is not steady, 'what you are.'

**1. 'The blank in his margin.'**

The hand writes a word under your answer, and then, carefully, crosses it out, the way he has crossed out every line around you for a year. Then it writes it again, and leaves it.

*shown only with `chronicle_counter_reading`; sets `synthesis_kept_3`.*

**2. 'A sentence somebody started, and left blank on purpose.'**

The hand draws a line from your answer to the edge of the page and off it, into the margin, as if pointing at someone who is not there.

*shown only with `angle_5_seen`; sets `synthesis_kept_3`.*

**3. 'The one he apologized to.'**

The hand stops. It seems to understand apology. It writes something small under your answer that the Register will not read aloud.

*shown only with `erratum_second_heard`; sets `synthesis_kept_3`.*

**4. 'A second somebody spent, so I could stand in it.'**

The hand writes the second out, all of it, in one stroke that does not end, and the Register lets it run off the page.

*shown only to a Chronomancer; sets `synthesis_kept_3`.*

**5. 'A wizard.'**

The hand waits, as if for the rest of the sentence. There is no rest of the sentence. That, it seems, is the trouble.

**6. 'None of your business.'**

The hand writes nothing. On the other side of the breach something that has been refused a great deal, but never to its face, considers the experience.

### Phase 4. The Reckoning

#### The Reckoning

`chronicle_fin_reckoning`

**When:** step `reckoning`, before the fight. Remembers by, and sets, `chronicle_reckoning_seen`.

> He comes in by the east doors, out of the rain.
>
> He is ordinary. You knew that from the glass, and it is still a surprise: a man of middle years in a traveling coat, wet to the shoulders from the running world's weather, with ink on the side of one finger. He does not hurry. He walks up the aisle between the families the way a man walks into a library he has heard about all his life, reading the spines.
>
> At the foot of the dais he stops, and looks for a while at his own chair, which is empty. Then he looks up at the ceiling.
>
> 'So this is where the sentence hides,' says Kassian Vor-Aleth. 'Do you know, I have read every sky but this ceiling. Let us finish the passage together, and see which of us was the author.'
>
> {hess_watch}
>
> He looks around the hall once more, slowly, the way you look for one face in a crowd. 'He is not here. The one who wrote this. I thought he might be.' He does not say what he would have said to him. You have the strong impression he has been composing it for a year.
>
> Then he looks at you.
>
> {first_sight}
>
> {study_line}
>
> {deal_line}
>
> {path_read}

**Choice:** Finish the passage.

**Hess (`{hess_watch}`)**

- *disp_hess=allied:* On the dais Hess sits in her chair and watches him come the way she has watched eight endings: without moving. He looks at her a moment. 'You left,' he says. 'I came back,' says Hess. That is all either of them says.
- *fallback:* (empty)

**His first look (`{first_sight}`)**

- *remembered=true:* He has seen you before, in another reading, and you can tell from his face that he does not remember it. He looks at you the way you would look at a word in a language you never learned: closely, courteously, with no idea at all what it says. 'I have stood in this room before,' he says. 'I remember the ceiling. I do not remember you.' He frowns, very slightly. 'I find I cannot keep you.'
- *fallback:* It is the first time he has seen you, and you can tell. He looks at you the way you would look at a word in a language you never learned: closely, courteously, with no idea at all what it says.

**The study (`{study_line}`)**

- *study=true:* 'I spoke to you once,' he says. 'In my reading room, to a place by the table where the passage bent. I did not know whether anyone was there.' He considers you. 'You were.'
- *fallback:* (empty)

**The Deal (`{deal_line}`)**

- *refused=true:* 'You refused my ending,' he says, mildly, as if remarking on the weather. 'As read. It is the only answer of yours I have ever read, and I read it off a messenger's face.'
- *accepted=true:* 'You accepted my ending,' he says. 'I sent it back. I could not read it, and I do not sign what I cannot read.' For a moment he looks almost rueful. 'I have wondered since what you meant by it.'
- *fallback:* (empty)

**What he reads of your answer (`{path_read}`)**

- *path=restoration:* He looks past you at the glass, where the pieces are back in their places and the breach between them is closing. 'You mean to put it back,' he says. 'I have read that passage. It ends in a cold room.' He takes off his coat and folds it over the back of his empty chair. 'Very well. We will see who is standing in the room at the end of it.'
- *path=harness:* He looks at your hand, and at what is on it from the other side of the breach, and for the first time all night he seems unsettled. 'You went through,' he says. 'You mean to keep it.' A pause. 'Then you agree with me. You only disagree about whose hand.'
- *path=synthesis:* He looks at the clean page under your arm, where a hand that is not a hand has been writing, and reads it, or tries to. 'I cannot read that,' he says, very quietly. It is, you suspect, the first sentence he has spoken in years without knowing how it ends.

### Synthesis: the mid-beat

#### The Next Line

`chronicle_fin_next_line`

**When:** step `reckoning_mid` on Synthesis, between the two stages.

> Halfway through, he stops.
>
> Not because he is beaten. He stands in the middle of the examination floor with his hands open, and looks at the hall the way a man looks at a page that has gone blank under his eyes.
>
> 'I cannot read anything,' he says. 'Not you. Not the room. Not the next line.' He turns his hands over and looks at them. 'I have not been without the next line since I was nine years old.'
>
> On the clean page under your arm the hand that is not a hand writes something, and the Register reads it out, very carefully: 'It says it has been reading him for a long time.'
>
> He laughs once, without much in it. 'Of course it has,' he says. 'Everything reads. I only thought I would be the one who finished.'
>
> Then he lifts his hands again.

**Choice:** Go on.

### His end

#### Not As Read

`chronicle_fin_not_as_read`

**When:** step `reckoning_won`. Grants `not_as_read`.

> {his_last}
>
> He goes up the steps of the dais slowly, the way a man goes up to bed, and sits down in his chair.
>
> The Second takes him the way it took the afternoon. Between one breath and the next he is still: a man with ink on one finger, looking at the lectern. The Astrologer's chair is not empty anymore.
>
> 'Be it recorded,' says the Register, and stops, and for a long moment does not go on. Then, in its own hand, very small: 'Not as read.'

**Choice:** Leave him there.

**His last words, by path (`{his_last}`)**

- *path=restoration:* The titan goes out of him like weather leaving a field, and he is a man again, on one knee on the examination floor in front of the lectern, in the place where you stood that afternoon. 'You have put it back,' he says. He sounds tired, and not at all surprised. 'I hope you are right. I have read the room at the end of this passage. There is a lamp in it, and no one to hand it to.' He looks up at the glass, at the light in it. 'Perhaps you will be the one who proves me wrong. I would like that. I do not expect it.'
- *path=harness:* The breach goes out of him the way it came in, through the hands, and he is a man again, on one knee on the examination floor, in the place where you stood that afternoon. He looks at your hand for a long time. 'Then I was right,' he says, and he does not sound pleased. 'You agree with me. You only wanted it in your own hand.' He gets up, carefully. 'Be careful with it. Reading it and holding it are not the same. I have done the one. You are about to learn the other.'
- *path=synthesis:* He sits back on his heels on the examination floor, in the place where you stood that afternoon, and looks at the clean page under your arm, where the other hand is still writing. 'Half,' he says. 'You are telling me half of it was true.' He almost smiles. 'I did not read that. I did not read anything at all in here.' He listens a moment to the quiet. 'It is very restful, not knowing. I can see why you like it.'

### Phase 5. The Aftermath

#### Restoration

`chronicle_fin_aftermath_restoration`

**When:** step `aftermath` on Restoration. Grants `the_rebinding`.

> The breach closes.
>
> It does not slam. It closes the way a wound closes, from the edges in, and the last sound from the other side goes with it.
>
> {rebound_pieces}
>
> Out in the running world the wounds stop leaking. Over the next new moon the blight around them dies back, and the things that came up through the seep go quiet, or go home. In a farm village a child who lit a candle last winter, with nobody to teach her, tries again and cannot. Nobody will ever know whether that was a mercy.
>
> The Fast will ring its bells for the dead and say that the fast has been kept. Wenna Aldric's entrance examination will go on getting easier. Somewhere at the end of a passage there is a room with a lamp in it. You have bet the world that someone will be there to take it.
>
> {warden_held}

**Choice:** It is done.

#### Dominion

`chronicle_fin_aftermath_harness`

**When:** step `aftermath` on Dominion. Grants `the_harnessing`.

> When it is over the breach does not close. It stays open the width of a hand, and it is yours.
>
> You can feel it the way you feel your own hand: everything he opened, all of it on the other side, moving, and none of it belonging to anyone but you. When you want it to come, it comes. When you want it to stop, it stops. Mostly.
>
> Out in the running world the leaks become wells. In farm villages children light candles nobody taught them to light, and the schools fill, and the Fast rings its bells for the dead and does not stop ringing them. Things still come up through the seep. Nobody has read where it stops. Now it is your hand that has to.
>
> The Register writes it all down in your hand, as it always has, and once, halfway down the page, it stops and looks for a long moment at a letter it has just written, as if it did not recognize it.
>
> {warden_held}

**Choice:** It is done.

#### Synthesis

`chronicle_fin_aftermath_synthesis`

**When:** step `aftermath` on Synthesis. Grants `the_membrane`.

> You do not close the breach, and you do not keep it. You change it.
>
> It takes the rest of the night. Piece by piece, with the other hand writing beside yours on the clean page, you set the Seal back into the glass, not as a wall but as a weave: six refusals with room between them, a membrane the world can breathe through that will still hold back the flood. When it is done the glass is whole, and not quite clear, like a window with weather on it.
>
> Out in the running world magic comes back slowly, as much as the world can hold and no more. Some spells stop working the way they used to and start working some other way. The seep still comes in, by measures, and something on the far side of it is paying attention. Nobody can read where any of it goes. Not him. Not you.
>
> The sky over the Anchorhold has not moved since the naming. Tonight, for the first time, you have the feeling that it is reading you back.
>
> {warden_held}

**Choice:** It is done.

**Restoration, by pieces home (`{rebound_pieces}`)**

- *fragments_home=6:* In the glass the six lights that pulled apart at Commencement lean together again, until there is no gap between them a hand could go through. Every piece is in its place. The Seal is whole for the first time since the afternoon it broke.
- *fragments_home=0:* No light comes back into the glass. It closes dark, all six places of it, and something will have to hold every one of them. Something always does.
- *fallback:* In the glass the lights that came home lean together, until there is no gap between them a hand could go through. Where pieces are missing the glass is dark, and something will have to hold those places. Something always does.

**The ring of stones (`{warden_held}`)**

- *warden=true:* Below the fallen seat, at the ring of stones, the crows have come down onto every stone. At the end, the land held.
- *fallback:* (empty)

### The seventh light (Restoration)

#### The Seventh Light

`chronicle_fin_seventh_light`

**When:** step `anchor` on Restoration (anchor is a companion or `wizard`). Grants `the_seventh_light`.

> The glass takes the pieces and holds, and asks for one thing more.
>
> You knew it would. Everyone in the hall knew. The Seal was never only six refusals: when it was forged, a seventh school gave itself to keep it, and the land counted seven. Tonight the glass needs someone to stay in it, and hold the places that would otherwise come apart.
>
> {anchor_volunteer}
>
> {anchor_after}

**Choice:** Let the glass hold.

**Who stays (`{anchor_volunteer}`)**

- *anchor=wizard:* Nobody steps up. Nobody in the hall has finished becoming who they would need to be for this, and you will not ask anyone who has not. So it is you. You lay both hands on the glass where {traitor_short}'s palm broke it, and the light comes up through your fingers, and you understand what it will cost: the rest of this reading. You will stay in the glass until the reading closes. Behind you someone says your name. It is the first time anyone has said it tonight.
- *fallback:* Before you can ask anyone, {anchor_name} steps up. {anchor_last} They lay both hands flat on the glass where {traitor_short}'s palm broke it, and the light comes up through their fingers and takes them in, the way still water takes a stone, and closes over them, and holds.
- *Also filled in for each of the 21 companions, so the pronouns follow them. The they version is shown.*

**Their last line (`{anchor_last}`)**

- *anchor=bram_thistlewade:* 'I stayed to see whether a grove could refuse,' says Bram. 'I can stay for this.'
- *anchor=brannoc_helm:* 'I held a course for years without asking where it went,' says Brannoc. 'I know where this one goes. Let me hold it.'
- *anchor=corvin_ashdown:* 'Here,' says Corvin. It is the whole of the sentence, and it is finished.
- *anchor=dagny_thornhelm:* 'Every place worth keeping has a route, and somebody who walks it,' says Dagny. 'Put me on this one.'
- *anchor=elara_stormcaller:* 'Nothing the fire can't give back,' says Elara. 'Hold me to it.'
- *anchor=fenna_boltwright:* 'Somebody has to maintain it,' says Fenna. 'I'll keep the log.'
- *anchor=harl_denner:* 'A door worth a warden,' says Harl, and puts his hat under his arm.
- *anchor=isolde_marrec:* 'Nobody reads ahead in there,' says Isolde. 'I'll take it.'
- *anchor=kael_ashblade:* 'Round four,' says Kael, and grins. 'I always said I'd go the distance.'
- *anchor=maren_gravesong:* 'Write me down,' says Maren. 'Properly.'
- *anchor=miro_fletch:* 'I dreamed this one too,' says Miro. 'I always woke up before I saw who stayed. Now I know.'
- *anchor=odile_vantrec:* 'Marshal requests permission to hold this one for the duration,' says Odile.
- *anchor=ondrej_vael:* 'Transferred,' says Ondrej. 'Freely. Permanent.'
- *anchor=petra_quillane:* 'Somebody should keep the post,' says Petra. 'I'll write.'
- *anchor=ruslan_vane:* 'I've found somewhere to send it,' says Ruslan.
- *anchor=sable_voss:* 'I'll see it coming,' says Sable. 'All seventeen ways.'
- *anchor=seraphine_duskwell:* 'My terms,' says Seraphine. 'I stay, as a party, not a clause.' She almost smiles. 'No counter-offer. I'll know if you're being soft.'
- *anchor=tamsin_greywood:* 'Chapter last,' says Tamsin. 'Don't spoil it.'
- *anchor=torrin_ironward:* 'Harvest's in a lunation,' says Torrin. 'Somebody bring a scythe.'
- *anchor=wren_holloway:* 'Fourth specialization,' says Wren. 'Keeping a moment alive. Somebody write it down.'
- *anchor=yara_ellswood:* 'We look,' says Yara. 'Always.'
- *fallback:* 'I'll stay,' they say, and that is all.

**After (`{anchor_after}`)**

- *anchor=wizard, fragments_home=6:* 'Be it recorded,' says the Register, and its voice is not steady, 'that there are seven lights in the glass, and that the seventh is the candidate's.'
- *anchor=wizard:* 'Be it recorded,' says the Register, and its voice is not steady, 'that the glass holds, and that the candidate holds it.'
- *fragments_home=6:* In the glass there is a seventh light now, faint and steady, where there were six. 'Be it recorded,' says the Register, and its voice is not steady, 'that there are seven lights in the glass.'
- *fallback:* In the glass there is one more light now, faint and steady, and it reaches into the dark places too, where the missing pieces should be. 'Be it recorded,' says the Register, and its voice is not steady, 'that the glass holds, and who holds it.'

### Who stood with you

#### Who Stood With You

`chronicle_fin_fates`

**When:** step `fates`. `{companion_fates}` is the director's: one `fate` line per companion present, the anchor left out.

> {fates_open}
>
> {companion_fates}
>
> {honored_spirits}
>
> The Register writes every one of them down in their own hands. When it reaches the end of the list it leaves one line empty, the way you leave a chair.

**1. Count them again.**

{fates_again}

**Who counts (`{fates_open}`)**

- *anchor=wizard:* In the morning, if the Second has mornings, someone counts who is still standing, and reads the count to you through the glass.
- *fallback:* In the morning, if the Second has mornings, you count who is still standing.

**The honored dead, by path (`{honored_spirits}`)**

- *honored=true, path=restoration:* The guild's honored dead were here too. You felt them when the glass took the pieces: a pressure at your back, the way a crowd presses forward when it wants to see. Their names are in the Register. They held the Seal while it set.
- *honored=true, path=harness:* The guild's honored dead were in the breach with you. You saw them on the far side, at the edges of the dark, keeping pace. They did not follow you back. They did not seem to want to.
- *honored=true, path=synthesis:* The guild's honored dead stood between you and the thing that was reading you, the way the dead stand between the living and the dark. It read them first. It was gentler after that.
- *fallback:* (empty)

**Counting again (`{fates_again}`)**

- *anchor=wizard:* They count again for you, out loud, at the glass. It comes out the same. You are glad.
- *fallback:* You count them again. It comes out the same. You are glad.

### The Conferral Completes

#### The Conferral Completes

`chronicle_fin_conferral`

**When:** step `conferral`. Sets `chronicle_convergence_won` (Eternal), grants `the_conferral_completed`.

> {conferral_setting}
>
> {conferral_place}
>
> {conferral_speaker}
>
> {conferral_words}
>
> {conferral_hand}
>
> The name, at last, is {wizard_name}, of {guild_name}. Not a school. Any faculty in the world could have named you into a school, and some of them did. The other half was never theirs to give.
>
> At the foot of the dais the Examiner speaks. Her nod finished hours ago. Now the board has had its say, and she keeps her word, and tells you what she thinks. {examiner_opinion} {examiner_margin}
>
> The Register writes it in her hand. It is a complete sentence. So is the next one.
>
> {erratum_margin}
>
> 'Be it recorded,' says the Register, 'that the candidate was named.' Then it stops, because the sentence is finished. It is the first sentence it has finished since Commencement, and it reads it over to itself, twice, before it turns the page.

**Choice:** Be written.

**The hall, by path (`{conferral_setting}`)**

- *path=restoration:* There is one thing left in the hall that has not finished. Above the lectern the ink of the next letter still stands in the air. Behind it the glass is whole and lit, with every light it has.
- *path=harness:* There is one thing left in the hall that has not finished. Above the lectern the ink of the next letter still stands in the air. Behind it the breach stands open the width of a hand, and the dark in it moves when you move.
- *path=synthesis:* There is one thing left in the hall that has not finished. Above the lectern the ink of the next letter still stands in the air. Behind it the glass is whole and not quite clear, like a window with weather on it, and beyond the windows the sky is reading back.

**Where you are (`{conferral_place}`)**

- *anchor=wizard:* You cannot take the Register from under your arm; you are in the glass. Someone takes it for you and lays it open on the lectern, at the line that stopped, under the Provost's hand. From inside the light you can see the place where you stood that afternoon, and your folio hanging in the air there at knee height, pages fanned. Someone takes that too, and holds it up where you can see it, because candidates carry the folio they sat.
- *fallback:* You take the Register from under your arm and lay it open on the lectern, at the line that stopped, under the Provost's hand. Then you go down the steps to the place where you stood that afternoon. Your folio is there in the air at knee height, pages fanned, where it has hung all along. You take it, because candidates carry the folio they sat.

**Who speaks (`{conferral_speaker}`)**

- *disp_wenna=allied:* Wenna Aldric comes out of the line along the wall, from the gap where you stood, and goes up to the lectern, and stands beside herself. She looks at the Wenna Aldric of that afternoon for exactly as long as it takes to read a line. Then she puts on her spectacles and finishes her sentence, a year late, in the same voice, because she has never left a sentence unfinished in her life.
- *disp_wenna=coerced:* Wenna Aldric comes out of the line along the wall and goes up to the lectern, and stands beside herself. She did not come here willingly, and she has told you so, in complete sentences. She finishes it anyway. She has never left a sentence unfinished in her life, and she will not begin with this one.
- *path=restoration, seats_present=0:* The Provost is not here to finish it, and none of the archmagi came. The Register waits. Then it finishes the sentence itself, in its own voice, the way it has wanted to since the afternoon it stopped.
- *path=restoration, seats_present=1:* The Provost is not here to finish it. One of the archmagi came, and one is enough. They go up to the lectern alone and stand beside the Wenna Aldric of that afternoon, and speak her sentence for her, in her words.
- *path=restoration:* The Provost is not here to finish it. The archmagi who came go up to the lectern together, the way the board was always meant to, and stand around the Wenna Aldric of that afternoon, and speak her sentence for her, in her words.
- *path=harness:* The Provost is not here to finish it, and nobody left in the hall has the standing she had. So the guild does it. Everyone who came through the edge with you goes up to the lectern, and they do not use her words. They make new ones, there and then, over the open breach.
- *fallback:* The Provost is not here to finish it. So everyone who came through the edge with you finishes it together, with the twenty-six along the wall standing witness. They speak her sentence in her words, and when they finish it something on the far side of the glass reads it back, the way a hall gives back a voice.

**The words (`{conferral_words}`)**

- *disp_wenna=allied:* '...and by the hand of this Register, the Aldric Academy names {wizard_name} into the discipline of {guild_name}.'
- *disp_wenna=coerced:* '...and by the hand of this Register, the Aldric Academy names {wizard_name} into the discipline of {guild_name}.'
- *path=harness:* 'Be it recorded that {guild_name} names {wizard_name} its own.'
- *fallback:* '...and by the hand of this Register, the Aldric Academy names {wizard_name} into the discipline of {guild_name}.'

**The Register (`{conferral_hand}`)**

- *disp_wenna=allied:* The Register writes it as she speaks it, in her careful script, on the line that stopped. Not under it: on it. The ink of the next letter comes down out of the air onto the page where it was always going, and the rest of the sentence follows it, and the line that stopped at Commencement finishes.
- *disp_wenna=coerced:* The Register writes it as she speaks it, in her careful script, on the line that stopped. Not under it: on it. The ink of the next letter comes down out of the air onto the page where it was always going, and the rest of the sentence follows it, and the line that stopped at Commencement finishes.
- *path=restoration, seats_present=0:* The Register writes it in its own hand, on the line that stopped, and notes beside it whose sentence it was: the Provost's, Wenna Aldric's, finished for her. The ink of the next letter comes down out of the air onto the page where it was always going, and the rest of the sentence follows it, and the line that stopped at Commencement finishes.
- *path=restoration, seats_present=1:* The Register writes it as they speak it, in their hand, on the line that stopped, and notes beside it whose sentence it was: the Provost's, Wenna Aldric's, finished for her. The ink of the next letter comes down out of the air onto the page where it was always going, and the rest of the sentence follows it, and the line that stopped at Commencement finishes.
- *path=restoration:* The Register writes it as they speak it, in every one of their hands at once, on the line that stopped, and notes beside it whose sentence it was: the Provost's, Wenna Aldric's, finished for her. The ink of the next letter comes down out of the air onto the page where it was always going, and the rest of the sentence follows it, and the line that stopped at Commencement finishes.
- *path=harness:* The Register does not write it on the line that stopped. It strikes that line through, once, neatly, and writes the new one under it in all of their hands at once, and notes in the margin whose sentence the old one was: the Provost's, Wenna Aldric's, struck by the guild. The ink of the next letter comes down out of the air and falls on the page as a blot, and stays there.
- *fallback:* The Register writes it as they speak it, in every one of their hands at once, on the line that stopped, and notes beside it whose sentence it was: the Provost's, Wenna Aldric's, finished for her by everyone. The ink of the next letter comes down out of the air onto the page where it was always going, and the rest of the sentence follows it, and the line that stopped at Commencement finishes.

**The Examiner, by school (`{examiner_opinion}`)**

- *highest=adept:* 'Adept,' she says. 'The school nobody stays in. You stayed. I would have argued for it, and the board would have laughed, and I would have won.'
- *highest=arcanist:* 'Arcanist,' she says. 'You would not stop at the answer. I would have argued for Arcanist, and I would have won.'
- *highest=chronomancer:* 'Chronomancer,' she says. 'Patient, and lonely, and you never once read ahead. I would have argued for it, and I would have won.'
- *highest=druid:* 'Druid,' she says. 'You asked the land politely, and it answered. I would have argued for Druid, and I would have won.'
- *highest=elementalist:* 'Elementalist,' she says. 'Loud work, and you kept your own voice in it. I would have argued for Elementalist, and I would have won.'
- *highest=enchanter:* 'Enchanter,' she says. 'Four layers would have carried you. You used more. I would have argued for it, and I would have won.'
- *highest=necromancer:* 'Necromancer,' she says. 'You kept a list. I would have argued for Necromancer, and I would have won.'
- *highest=tinker:* 'Tinker,' she says. 'Half of what you built did not work. The other half is why we are standing here. I would have argued for it, and I would have won.'

**When it matches the margin (`{examiner_margin}`)**

- *intention_match=true:* 'You said so that morning,' she adds. 'It is in the margin, in your hand. The board ignored it, as is traditional. I did not.'
- *fallback:* (empty)

**The Erratum's absence (`{erratum_margin}`)**

- *heard=true:* In the margin beside the finished line, where your stated intention sits in your own hand, there is room for one more line. You wait, and the Register waits, and nobody writes in it. The voice that apologized for this second spent the last of itself telling you about a room for one more. He is not here. The Register leaves the margin open anyway.
- *fallback:* In the margin beside the finished line, where your stated intention sits in your own hand, there is room for one more line. You wait, and the Register waits, and nobody writes in it. The voice that apologized to you in the first moment of the Second does not speak again. The Register leaves the margin open anyway.

### The minutes, and defeat

#### The Minutes

`chronicle_fin_minutes`

**When:** step `minutes`. `{reading_recap}` is the director's: one `recap` line per closed reading, then this one.

> Afterward, the Register reads you the minutes from the beginning. It is a long time since anyone asked it to.
>
> {reading_recap}
>
> 'The minutes are complete,' it says at last, and closes, and for once it does not begin another sentence.

**Choice:** Close the Register.

#### The Anchor Takes You Back

`chronicle_fin_defeat`

**When:** step `defeat`, on a lost finale fight, with `lost_phase`.

> {defeat_where}
>
> The anchor takes you back before the blow lands. The timeline closes over the Convergence like water. He does not gloat; he schedules. Somewhere behind your eyes, the Long Second holds, and everything carried inside it holds with you.
>
> 'Be it recorded,' the Register says, much later, on the campus side of the edge, 'that the door was opened. Once.' It does not say anything else for a long time.

**Choice:** Return to the campus.

**Where you fell (`{defeat_where}`)**

- *lost_phase=fracture:* The letter above the lectern goes out like a lamp in a draft.
- *lost_phase=threshold:* The breach opens a hand's width wider, and then a door's.
- *lost_phase=reckoning:* He finishes the passage.
- *fallback:* (empty)

## Director lines

The director reads these itself, with `ChronicleScheduler.Line(file, key, args)`: the first line whose conditions all match, its `{tokens}` filled from the arguments it passes. Appendix E lists each key's arguments.

### The council

**Leans (a table: the text is the path)** (`council_lean`)

- *companion=bram_thistlewade:* restoration
- *companion=brannoc_helm:* restoration
- *companion=corvin_ashdown:* restoration
- *companion=dagny_thornhelm:* harness
- *companion=elara_stormcaller:* harness
- *companion=fenna_boltwright:* synthesis
- *companion=harl_denner:* restoration
- *companion=isolde_marrec:* synthesis
- *companion=kael_ashblade:* harness
- *companion=maren_gravesong:* restoration
- *companion=miro_fletch:* synthesis
- *companion=odile_vantrec:* restoration
- *companion=ondrej_vael:* restoration
- *companion=petra_quillane:* synthesis
- *companion=ruslan_vane:* harness
- *companion=sable_voss:* harness
- *companion=seraphine_duskwell:* synthesis
- *companion=tamsin_greywood:* harness
- *companion=torrin_ironward:* restoration
- *companion=wren_holloway:* synthesis
- *companion=yara_ellswood:* synthesis
- *school=adept:* synthesis
- *school=arcanist:* restoration
- *school=chronomancer:* synthesis
- *school=druid:* restoration
- *school=elementalist:* harness
- *school=enchanter:* restoration
- *school=necromancer:* harness
- *school=tinker:* synthesis
- *trait=Stoic:* restoration
- *trait=Loyal:* restoration
- *trait=Reckless:* harness
- *trait=Cunning:* harness
- *trait=Curious:* synthesis
- *otherwise:* restoration

**Votes** (`council_vote`)

- *companion=bram_thistlewade, arc=complete:* Bram Thistlewade has the second grove's dirt under his nails. 'A grove held against the blight because something held it,' he says. 'Hold the world the same way. Restoration.'
- *companion=brannoc_helm, arc=complete:* Brannoc Helm turns his cap over in his hands. 'I set one heading of my own,' he says. 'I know what it costs to give one up. Put it back on its course. Restoration.'
- *companion=corvin_ashdown, arc=complete:* Corvin Ashdown says one word, and then, because of what night it is, ten more. 'Restoration. I wore his colors. They keep it broken on purpose.'
- *companion=dagny_thornhelm, arc=complete:* Dagny Thornhelm squares her shoulders. 'Twelve years I walked somebody else's route, and they sold it out from under me,' she says. 'Nobody sells this one. Take it. Dominion.'
- *companion=elara_stormcaller, arc=complete:* Elara Stormcaller holds up her charter, one clause long. 'Take it,' she says. 'Dominion. But nothing the fire can't give back. Hold me to that, and I'll hold you.'
- *companion=fenna_boltwright, arc=complete:* Fenna Boltwright has a diagram, of course. 'You don't learn a machine by locking it up or by taking it over,' she says. 'You tend it. Build it so it breathes. Synthesis.'
- *companion=harl_denner, arc=complete:* Harl Denner stands, hat under his arm. 'Thirty years I guarded a sealed thing without knowing what it was,' he says. 'Now I know. Seal it. Restoration.'
- *companion=isolde_marrec, arc=complete:* Isolde Marrec does not look at the east doors. 'He reads ahead,' she says. 'Nobody should be able to read the world ahead. Not him, and not us either. Make it something nobody can finish reading. Synthesis.'
- *companion=kael_ashblade, arc=complete:* Kael Ashblade is counting something under his breath. 'Round four,' he says. 'You don't win a round by putting the wall back. You win it by going through. Dominion.'
- *companion=maren_gravesong, arc=complete:* Maren Gravesong has both ledgers open. 'Every reading I write down the names of the people the seep takes,' she says. 'Close it. Restoration.'
- *companion=miro_fletch, arc=complete:* Miro Fletch has his notebook out. 'I've dreamed about you every year on the same night,' he says. 'In none of the dreams did it go back the way it was. Make something new. Synthesis.'
- *companion=odile_vantrec, arc=complete:* Odile Vantrec stands at parade rest. 'I held one gate until the last wagon was through,' she says. 'Hold this one. Restoration.'
- *companion=ondrej_vael, arc=complete:* Ondrej Vael has done the arithmetic twice. 'Every account he opened is still open,' he says. 'Close them. Restoration.'
- *companion=petra_quillane, arc=complete:* Petra Quillane holds a letter in her own handwriting that she did not write. 'Correspondence goes both ways,' she says. 'So should this. Synthesis.'
- *companion=ruslan_vane, arc=complete:* Ruslan Vane taps the wage pouch at his belt. 'My village is under his weather,' he says. 'I don't want it put back. I want it pointed at the roofs. Dominion.'
- *companion=sable_voss, arc=complete:* Sable Voss speaks from the shadow by the east doors, where nobody saw her standing. 'Whoever owns the seeing owns the hunt,' she says. 'Own it. Dominion.'
- *companion=seraphine_duskwell, arc=complete:* Seraphine Duskwell squares her ledger to the grain of the lectern. 'There is something on the other side,' she says. 'Negotiate with it, as a party, not a clause. Synthesis.'
- *companion=tamsin_greywood, arc=complete:* Tamsin Greywood has her manuscript under her arm. 'Every saga worth telling ends with somebody taking the thing nobody was supposed to have,' she says. 'Dominion. I'll write it down kindly.'
- *companion=torrin_ironward, arc=complete:* Torrin Ironward has a little of the barley's dust on his sleeve. 'Put the wall back,' he says, 'and let me get to the harvest. Restoration.'
- *companion=wren_holloway, arc=complete:* Wren Holloway washed out of three specializations and declared a fourth. 'The Academy never had a course in this,' she says. 'Good. Make one. Synthesis.'
- *companion=yara_ellswood, arc=complete:* Yara Ellswood taps the muster board, out of habit. 'We look,' she says. 'At whatever's actually there. Don't wall it off and don't take it. Look at it. Synthesis.'
- *lean=restoration:* {companion_name} would put it back. 'The way it was,' they say, 'or as near as we can get. Restoration.'
- *lean=harness:* {companion_name} would take it. 'He opened it,' they say. 'Now it's ours. Dominion.'
- *lean=synthesis:* {companion_name} would change it. 'Neither,' they say. 'Something the world can breathe through. Synthesis.'
- *Also filled in for each of the 21 companions, so the pronouns follow them. The they version is shown.*

### The ledger

**Title** (`ledger_title`)

- *otherwise:* What You Carry In

**First line** (`ledger_intro`)

- *otherwise:* 'Be it recorded,' says the Register, 'what the candidate carries through the door.' It lists everything, with where it came from. It has always liked a ledger.

**Rows** (`ledger_row`)

- *kind=fragment:* {source}: {power_name}, a power you can use {uses} in the whole finale. {power}
- *kind=warden:* The ring of stones: {power_name}. {power}
- *kind=allied:* {seat_name}, allied. At the start of each of your turns, where you post them: {power}
- *kind=coerced:* {seat_name}, coerced. At the start of every second turn, from round 2, where you post them: {power}
- *kind=overthrown:* {seat_name}, overthrown. A power you can use once in the whole finale: {power}
- *kind=corrupted:* {seat_name}, lost. If you lose the front its forces attack, its elite joins Kassian in the last fight. At most 2 elites join him.
- *kind=annotation:* Aurel's note in the margin: the Anchor starts the Fracture at full health.
- *kind=layer:* Cael's seventh layer: if you lose the Long Stair, the enemies who came through it do not reach the Fracture.
- *kind=none:* You carry no powers into this. You have your deck, your companions and your health.
- *kind=wall:* He does not grow stronger for your waiting, and he does not grow weaker for your hurry. Everything else on this page is yours.

**Invocations** (`invocation_name`)

- *piece=primal:* The First Argument
- *piece=axiom:* The Corrected Text
- *piece=moment:* The Long Second
- *piece=binding:* The Connective Piece
- *piece=schema:* The Governed Engine
- *piece=deathless:* The Long Table
- *piece=warden:* The Warden's Watch

**What each does** (`invocation_desc`)

- *piece=primal:* Imbues every free tile with fire, frost, lightning or earth, and deals 10 damage to every enemy. This ground affects your units too.
- *piece=axiom:* Turns off every enemy's abilities until your next turn. Kassian still changes form at half health.
- *piece=moment:* The next time you or a companion would fall in this fight, they stay up at half health instead.
- *piece=binding:* No use of its own. Each of your other shards can be used twice.
- *piece=schema:* A Grand Turret joins you at the centre of the battlefield for the rest of the fight. It has range 5.
- *piece=deathless:* 2 honored dead fight for you for the rest of the fight. They act by themselves after your turn, this turn included.
- *piece=warden:* In every fight of the finale, the enemy with the most health that is not a boss cannot move for the first 2 rounds.

### The fronts

**Names** (`front_name`)

- *front=observatory:* The Observatory Approach
- *front=stair:* The Long Stair
- *front=door:* The Provost's Door

**At assignment** (`front_desc`)

- *front=observatory:* The path up the hill to the observatory, where the counter-lens points at the sky he reads. Lose it and they watch the hall from above.
- *front=stair:* The stair up from the gatehouse to the halls, the way every student came in. Lose it and they come in behind you.
- *front=door:* The narrow door behind the dais, into the Provost's lodging: the one way into the hall nobody watches. Lose it and they come out at the lectern.

**After the Fracture** (`front_news`)

- *front=observatory, result=held, holder=named:* The Observatory Approach held. {holder_name} was still on the path under the dome at the end, and would not come down until somebody went up and said so.
- *front=observatory, result=held, holder=none:* The Observatory Approach held, with nobody on it. The Keepers who went up the hill came down again looking puzzled, as if they had read something that was not there.
- *front=observatory, result=lost, holder=named:* The Observatory Approach fell. {holder_name} is hurt, and furious about it, and alive.
- *front=observatory, result=lost, holder=none:* The Observatory Approach fell, with nobody to hold it. For an hour the Keepers watched the hall from the dome, and it did them no good at all.
- *front=stair, result=held, holder=named:* The Long Stair held. {holder_name} sat down on the top step afterward and did not get up for some time.
- *front=stair, result=held, holder=none:* The Long Stair held, with nobody on it. The Keepers who came up it stopped halfway, as if the stair were longer than they had read.
- *front=stair, result=lost, holder=named:* The Long Stair fell. The Keepers came up it, and {holder_name} came up after, more slowly, bleeding, and still in time.
- *front=stair, result=lost, holder=none:* The Long Stair fell, with nobody to hold it, and the Keepers came up behind you. You know. You were there.
- *front=door, result=held, holder=named:* The Provost's Door held. {holder_name} stood in it, back to the lodging, and let nobody through, and will not say how.
- *front=door, result=held, holder=none:* The Provost's Door held, with nobody in it. Nobody watches that door. It turns out nobody needed to.
- *front=door, result=lost, holder=named:* The Provost's Door fell. {holder_name} is hurt, and sorry, and alive, and you would rather have that than the door.
- *front=door, result=lost, holder=none:* The Provost's Door fell, with nobody to hold it, and the Keepers came out at the lectern, at your back. It was close.

### In the fights

**Objective banners** (`objective`)

- *phase=fracture:* Hold the hall. Keep the letter in the air.
- *phase=threshold, path=restoration:* Survive 6 rounds. One shard goes home each round, and more enemies arrive with it.
- *phase=threshold, path=harness:* Take the breach at the far end of the hall within 8 rounds.
- *phase=threshold, path=synthesis:* Hold the marked ground for 5 rounds. Do not be outnumbered on it.
- *phase=reckoning:* Kill Kassian. The others flee when he falls.
- *phase=reckoning_2:* Kill Kassian. This is his last form.

**The Fracture's waves** (`fracture_wave`)

- *wave=1:* He does not hurry. He was always going to arrive now.
- *wave=2, layer=true:* At the gatehouse the seventh layer fires, once. The second wave stands in the rain on the far side of the arch and cannot say why it does not come in.
- *otherwise:* More of them come in out of the rain. They know where to stand.

**The Warden's Watch** (`warden_banner`)

- *phase=fracture:* At the ring of stones the land takes hold. One of them cannot move.
- *phase=threshold:* The land holds one of them, as it held the last.
- *phase=reckoning:* At the end, the land will hold.

**Restoration: each piece set back** (`activation`)

- *piece=primal:* The Primal Shard goes home into the glass. Up through the breach comes the storm that never wanted to be kept.
- *piece=axiom:* The Axiom Stone goes home into the glass. Up through the breach come things with no rules at all, to see if it will hold them.
- *piece=moment:* The Moment Eternal goes home into the glass, and the Second steadies under your feet. Up through the breach comes everything that hurries.
- *piece=binding:* The Binding Thread goes home into the glass, and the other pieces lean toward it. Up through the breach come things that were never bound to anything.
- *piece=schema:* The Schema Core goes home into the glass, and the glass remembers how it was made. Up through the breach come things nobody made.
- *piece=deathless:* The Deathless Covenant goes home into the glass. Up through the breach come the dead who never agreed to anything.

**Dominion: a piece spent** (`weapon`)

- *piece=primal:* The Primal Shard comes to your hand as weather.
- *piece=axiom:* The Axiom Stone comes to your hand as a correction, and the field reads it.
- *piece=moment:* The Moment Eternal comes to your hand as a second nobody else can spend.
- *piece=binding:* The Binding Thread comes to your hand, and every other piece comes with it.
- *piece=schema:* The Schema Core comes to your hand as a working drawing of everything in front of you.
- *piece=deathless:* The Deathless Covenant comes to your hand, and the dead come with it.

**His shift** (`reckoning_shift`)

- *path=restoration:* He stops directing the titan, and puts it on.
- *path=harness:* The breach answers through him.
- *path=synthesis:* He stops reading. He goes on anyway.

### Afterward

**Fates** (`fate`)

- *companion=bram_thistlewade, fate=unique:* Bram Thistlewade goes to the second grove and checks the soil, out of habit, and finds it perfect, out of gratitude.
- *companion=brannoc_helm, fate=unique:* Brannoc Helm takes the bastion out at first light on a heading of his own, one point off your line, and has it back by dusk.
- *companion=corvin_ashdown, fate=unique:* Corvin Ashdown stands on the campus wall at dusk, where he finished his sentence, and says nothing at all, in his own voice.
- *companion=dagny_thornhelm, fate=unique:* Dagny Thornhelm walks the Thornhelm Round at dusk, in all weathers, as reliable as the bell.
- *companion=elara_stormcaller, fate=unique:* Elara Stormcaller sits up all night with her charter and, at dawn, adds nothing to it. It is still one clause long.
- *companion=fenna_boltwright, fate=unique:* Fenna Boltwright writes the night into the anchor's instrument log in her tidiest hand, and then, for the first time in her life, sleeps through a sound she does not understand.
- *companion=harl_denner, fate=unique:* Harl Denner walks his dawn lap of the Anchorhold, door by door, and finds every seal where he left it.
- *companion=isolde_marrec, fate=unique:* Isolde Marrec writes a letter, the first in nine years that nobody answered before she sent it.
- *companion=kael_ashblade, fate=unique:* Kael Ashblade rings the bell himself, for everyone, and stands under it grinning, a man whose count has come out even.
- *companion=maren_gravesong, fate=unique:* Maren Gravesong adds the night's names to the ledger, every one, and reads them aloud, and the hall hears who it cost.
- *companion=miro_fletch, fate=unique:* Miro Fletch writes the night into his notebook, every detail, and that night, for the first time in years, he does not dream about you, because you are there.
- *companion=odile_vantrec, fate=unique:* Odile Vantrec sews a replacement banner before she sleeps, because you always sew the replacement.
- *companion=ondrej_vael, fate=unique:* Ondrej Vael closes the night's accounts to the last line and signs them: reconciled.
- *companion=petra_quillane, fate=unique:* Petra Quillane finds a reply in the margin of the Register, in her own hand, dated in a reading nobody remembers. It says: well done.
- *companion=ruslan_vane, fate=unique:* Ruslan Vane counts out his wage at dawn and sends every coin of it to the address he found.
- *companion=sable_voss, fate=unique:* Sable Voss walks the grounds at dusk, the seventeen ways run backward, and nothing in the world comes near unannounced.
- *companion=seraphine_duskwell, fate=unique:* Seraphine Duskwell audits the night line by line and finds that the terms were honored. She is visibly disappointed, and then, privately, not.
- *companion=tamsin_greywood, fate=unique:* Tamsin Greywood writes the last chapter in one sitting, in the held light of the library wing, and does not skip anything.
- *companion=torrin_ironward, fate=unique:* Torrin Ironward goes out to the barley at first light, and leaves the spear in its bracket by the door.
- *companion=wren_holloway, fate=unique:* Wren Holloway writes her fourth specialization into the Register under her own name, and the Register, which never had a course in it either, takes it down.
- *companion=yara_ellswood, fate=unique:* Yara Ellswood checks the muster board at dawn, the way other people check the weather. Three words, still there.
- *fate=distant:* {companion_name} came through the night, and is gone before anyone can thank them. You will hear of them again, from far off, and it will be good news.
- *fate=unfinished:* {companion_name} came through the night, and stays. Whatever they were going to become, they have not become it yet. For the first time in a long while, there is time.
- *fate=leaves:* {companion_name} fought where you put them, and fought well. In the morning they are gone. They left a line in the Register in their own hand: they did not agree. It does not say they are sorry, and they are not.
- *fate=unique:* {companion_name} came through the night, and stands at the window for a long time, looking at nothing in particular, and is all right.
- *otherwise:* {companion_name} came through the night, and sleeps until noon in the refectory, under the steam.
- *Also filled in for each of the 21 companions, so the pronouns follow them. The they version is shown.*

**The minutes** (`recap`)

- *outcome=Abandoned:* The {reading_ordinal} reading, let go at the Conjunction.
- *outcome=CorruptionLoss:* The {reading_ordinal} reading, closed over before you could cross it.
- *outcome=ConvergenceDefeat:* The {reading_ordinal} reading, where the door was opened and the anchor took you back.
- *outcome=WizardFallen:* The {reading_ordinal} reading, where you fell, and there was no anchor left to take you back.
- *outcome=Victory:* The {reading_ordinal} reading, where you were named, and let it rest.
- *outcome=current:* This one, the {reading_ordinal}, where the door was opened and the sentence finished.

**Era banners** (`era_banner`)

- *path=restoration:* Year {year}. The Seal holds. Somewhere, someone will always want it open.
- *path=harness:* Year {year}. The breach answers to you. So far.
- *path=synthesis:* Year {year}. The sky reads back.

## C3: the two finale lines

Added to the five archmagi who can be the traitor, after `introBetrayalLine`, by `patches/archmagi_finale_lines.patch`. Apply it after the prologue's `archmagi_story_fields.patch`; it does not apply without it.

**Aurel Pendry**

- *Redemption (united):* I checked it again tonight. There is still no error in the ending. I am standing here anyway. Check me when it is over.
- *Second betrayal (coerced or corrupted):* I told you once I was only revising where I stood when it arrived. It has arrived. This is where I stand.

**Joren Kall**

- *Redemption (united):* The storm still agrees with him. It told me so on the way in, in his words. I told it no in mine. It is the first argument I have won in thirty years.
- *Second betrayal (coerced or corrupted):* The storm asked me to open the door again. It used his words again. I am too tired to find new reasons. Quiet, all of you.

**Cael Morn**

- *Redemption (united):* I drew this once to break. I can draw it to hold. Sit, if you like. I'm nearly finished.
- *Second betrayal (coerced or corrupted):* Sit. You were always going to be sitting there. I told you it was not personal. It is still architectural.

**Ondria Vell**

- *Redemption (united):* I opened a gate once so my table wouldn't go quiet. Tonight I'm holding one shut for twenty-six who never got to sit at it. Don't look at me like that, love. It's on the house.
- *Second betrayal (coerced or corrupted):* Last orders, love. I told you where I'd stand before the last of them left. I'm only standing there again.

**Bram Korro**

- *Redemption (united):* I wanted to see one run. I've seen it. That wasn't supposed to do that. Write it down, and then let me hold this.
- *Second betrayal (coerced or corrupted):* I ran the numbers again. Same curve. Same governor. It's doing exactly what it's supposed to. Write that down.

## Canon added

1. **The door at the Convergence** is the hall's east doors: opening the Anchorhold opens its edge all the way round, and through the east doors is the running world's roofless hall in the rain. The rain stops at the threshold. His half of the instant moves; yours holds (F-2).
2. **The Anchor** is the letter of ink above the lectern, the next letter of the stopped line; you stand beside the Provost in front of it (F-2).
3. **The spell** was addressed to the next word. At the Fracture it finishes: annotated by Aurel, it misses by a hand's breadth and marks the stone behind the dais; otherwise it strikes the letter, which holds (F-3).
4. **The seventh layer** turns back the Fracture's second wave at the gatehouse (F-4).
5. **The mirror beat:** united, the traitor holds the glass beside their frozen hand; coerced or corrupted, they lay their palm on it again and break it (F-5).
6. **Wenna at the finale,** if she came, stands with the class in the gap where you stood, and at the conferral steps out to finish her own sentence beside herself (F-9).
7. **The Examiner's nod** finishes at the Gathering, the first thing in the hall to finish; at the conferral she speaks, and the Register writes it in her hand (F-7, F-10).
8. **Kassian at the Reckoning:** ordinary, out of the rain, ink on one finger; he looks for the Erratum and does not find him; he sees you for the first time; he cannot keep you in memory across readings (F-11).
9. **His end:** he sits in his empty chair and the Second holds him, still. The Astrologer's chair is not empty anymore. The Register: "Not as read." (F-12).
10. **The seventh light:** on Restoration someone stays in the glass, the way the Druids gave themselves; with every piece home there are then seven lights (F-13).
11. **The conferral** finishes the stopped line on the line itself: "...into the discipline of {guild_name}." The name is {wizard_name}, of {guild_name}. On Dominion without Wenna the guild strikes her line and writes its own (F-8, F-9).
12. **The Register** finishes its first sentence since Commencement: "that the candidate was named."
13. **The companions' leans** (F-6) and their fates and last lines are canon for the finale.

Canon sheet v1.9 records these as ruled.

## Appendix A: Beats

In evaluation order. Lines are file-local, so these beats read only `chronicle_finale.json`'s lines. No other file listens on `on_convergence`, so load order does not matter here; the groups keep each step to one panel.

| Beat | Hook | When | Shows | Layer, once | Notes |
|---|---|---|---|---|---|
| `fin_gathering` | `on_convergence` | step=gathering | `chronicle_fin_gathering` | Timeline, every time | group gathering; immediate; also Eternal `chronicle_convergence_entered`, `chronicle_all_seats_once`; remembers by `chronicle_convergence_entered`; lore `the_convergence` |
| `fin_council` | `on_convergence` | step=council | `chronicle_fin_council` | Timeline, every time | group council; immediate |
| `fin_commit` | `on_convergence` | step=commit | `chronicle_fin_commit` | Timeline, every time | group commit; immediate |
| `fin_dissent` | `on_convergence` | step=dissent, dissent=true | `chronicle_fin_dissent` | Timeline, every time | group dissent; immediate |
| `fin_nod` | `on_convergence` | step=nod | `chronicle_fin_nod` | Timeline, every time | group nod; immediate; also Eternal `examiner_nod_complete` |
| `fin_fracture` | `on_convergence` | step=fracture | `chronicle_fin_east_doors` | Timeline, every time | group fracture; immediate; reads `aurel_annotation` as annotated, `warden_communion_earned` as warden; lore `the_east_doors` |
| `fin_mirror_stand` | `on_convergence` | step=mirror, traitor_disp=allied | `chronicle_fin_mirror_stand` | Timeline, every time | group mirror; immediate; reads `shadow_{traitor}_penance` as answered |
| `fin_mirror_second` | `on_convergence` | step=mirror, traitor_disp=coerced | `chronicle_fin_mirror_second` | Timeline, every time | group mirror; immediate; reads `angle_6_seen` as glass, `shadow_{traitor}_treachery` as answered |
| `fin_mirror_his` | `on_convergence` | step=mirror, traitor_disp=corrupted | `chronicle_fin_mirror_his` | Timeline, every time | group mirror; immediate |
| `fin_fracture_won` | `on_convergence` | step=fracture_won | `chronicle_fin_hall_holds` | Timeline, every time | group fracture_won; immediate; reads `namer_seventh_layer` as layer |
| `fin_threshold_restoration` | `on_convergence` | step=threshold, path=restoration | `chronicle_fin_threshold_restoration` | Timeline, every time | group threshold; immediate |
| `fin_threshold_harness` | `on_convergence` | step=threshold, path=harness | `chronicle_fin_threshold_harness` | Timeline, every time | group threshold; immediate |
| `fin_threshold_synthesis` | `on_convergence` | step=threshold, path=synthesis | `chronicle_fin_threshold_synthesis` | Timeline, every time | group threshold; immediate |
| `fin_question_1` | `on_convergence` | step=question_1, path=synthesis | `chronicle_fin_question_1` | Timeline, every time | group question_1; immediate |
| `fin_question_2` | `on_convergence` | step=question_2, path=synthesis | `chronicle_fin_question_2` | Timeline, every time | group question_2; immediate |
| `fin_question_3` | `on_convergence` | step=question_3, path=synthesis | `chronicle_fin_question_3` | Timeline, every time | group question_3; immediate |
| `fin_reckoning` | `on_convergence` | step=reckoning | `chronicle_fin_reckoning` | Timeline, every time | group reckoning; immediate; also Eternal `chronicle_reckoning_seen`; remembers by `chronicle_reckoning_seen`; reads `kassian_study_heard` as study, `deal_refused` as refused, `deal_accepted` as accepted |
| `fin_reckoning_mid` | `on_convergence` | step=reckoning_mid, path=synthesis | `chronicle_fin_next_line` | Timeline, every time | group reckoning_mid; immediate |
| `fin_reckoning_won` | `on_convergence` | step=reckoning_won | `chronicle_fin_not_as_read` | Timeline, every time | group reckoning_won; immediate; lore `not_as_read` |
| `fin_aftermath_restoration` | `on_convergence` | step=aftermath, path=restoration | `chronicle_fin_aftermath_restoration` | Timeline, every time | group aftermath; immediate; reads `warden_communion_earned` as warden; lore `the_rebinding` |
| `fin_aftermath_harness` | `on_convergence` | step=aftermath, path=harness | `chronicle_fin_aftermath_harness` | Timeline, every time | group aftermath; immediate; reads `warden_communion_earned` as warden; lore `the_harnessing` |
| `fin_aftermath_synthesis` | `on_convergence` | step=aftermath, path=synthesis | `chronicle_fin_aftermath_synthesis` | Timeline, every time | group aftermath; immediate; reads `warden_communion_earned` as warden; lore `the_membrane` |
| `fin_anchor` | `on_convergence` | step=anchor, path=restoration, anchor=wizard or bram_thistlewade or brannoc_helm or corvin_ashdown or dagny_thornhelm or elara_stormcaller or fenna_boltwright or harl_denner or isolde_marrec or kael_ashblade or maren_gravesong or miro_fletch or odile_vantrec or ondrej_vael or petra_quillane or ruslan_vane or sable_voss or seraphine_duskwell or tamsin_greywood or torrin_ironward or wren_holloway or yara_ellswood | `chronicle_fin_seventh_light` | Timeline, every time | group anchor; immediate; lore `the_seventh_light` |
| `fin_fates` | `on_convergence` | step=fates | `chronicle_fin_fates` | Timeline, every time | group fates; immediate |
| `fin_conferral` | `on_convergence` | step=conferral | `chronicle_fin_conferral` | Timeline, every time | group conferral; immediate; also Eternal `chronicle_convergence_won`; reads `erratum_second_heard` as heard; lore `the_conferral_completed` |
| `fin_minutes` | `on_convergence` | step=minutes | `chronicle_fin_minutes` | Timeline, every time | group minutes; immediate |
| `fin_defeat` | `on_convergence` | step=defeat | `chronicle_fin_defeat` | Timeline, every time | group defeat; immediate |

## Appendix B: Tokens

| Token | Kind | Source | Fallback |
|---|---|---|---|
| `{wizard_name}` | global | GuildSaveData.WizardName | the candidate |
| `{guild_name}` | global | EternalLedger.GuildName | the guild |
| `{traitor_full}` | global | fullName of the pinned co-conspirator (C3) | one of the archmagi |
| `{traitor_short}` | global | callName of the pinned co-conspirator (C3) | the traitor |
| `{traitor_redemption}` | derived | finaleRedemptionLine of the pinned co-conspirator (C3, this package's patch) | I know where I am standing this time. I chose it. |
| `{traitor_second}` | derived | finaleSecondBetrayalLine of the pinned co-conspirator (C3, this package's patch) | He showed me the ending again. I am only choosing where to stand when it arrives. |
| `{anchor_name}` | derived | the anchor companion's Name (the anchor argument) | one of the guild |
| `{council_votes}` | arg | the director: one council_vote line per companion present, in roster order, one paragraph each | (empty) |
| `{dissenter_names}` | arg | the director: the dissenters' names, as a list (A, B and C) | (empty) |
| `{front_news}` | arg | the director: one front_news line per front, in front order, one paragraph each | (empty) |
| `{companion_fates}` | arg | the director: one fate line per companion present, in roster order, one paragraph each; the anchor is left out | (empty) |
| `{reading_recap}` | arg | the director: one recap line per closed reading in LoopHistory, then one for this reading, one paragraph each | (empty) |
| `{sphere_state}` | line | lines key `sphere_state`, matched on fragments_home | the key's fallback line, if it has one |
| `{remembrance}` | line | lines key `remembrance`, matched on remembered | the key's fallback line, if it has one |
| `{dais_wenna}` | line | lines key `dais_wenna`, matched on disp_wenna | the key's fallback line, if it has one |
| `{dais_aurel}` | line | lines key `dais_aurel`, matched on traitor, disp_aurel | the key's fallback line, if it has one |
| `{dais_hess}` | line | lines key `dais_hess`, matched on disp_hess | the key's fallback line, if it has one |
| `{dais_joren}` | line | lines key `dais_joren`, matched on traitor, disp_joren | the key's fallback line, if it has one |
| `{dais_namer}` | line | lines key `dais_namer`, matched on traitor, disp_namer | the key's fallback line, if it has one |
| `{dais_conductor}` | line | lines key `dais_conductor`, matched on traitor, disp_conductor | the key's fallback line, if it has one |
| `{dais_engineer}` | line | lines key `dais_engineer`, matched on traitor, disp_engineer | the key's fallback line, if it has one |
| `{dais_traitor}` | line | lines key `dais_traitor`, matched on traitor_disp, traitor | the key's fallback line, if it has one |
| `{council_tally}` | line | lines key `council_tally`, matched on council_split | the key's fallback line, if it has one |
| `{nod_progress}` | line | lines key `nod_progress`, matched on reports | the key's fallback line, if it has one |
| `{spell_fate}` | line | lines key `spell_fate`, matched on annotated (flagArgs: aurel_annotation) | the key's fallback line, if it has one |
| `{warden_watch}` | line | lines key `warden_watch`, matched on warden (flagArgs: warden_communion_earned) | the key's fallback line, if it has one |
| `{hold_glass}` | line | lines key `hold_glass`, matched on traitor | the key's fallback line, if it has one |
| `{penance_kept}` | line | lines key `penance_kept`, matched on traitor, answered (flagArgs: shadow_<traitor>_penance) | the key's fallback line, if it has one |
| `{walk_in}` | line | lines key `walk_in`, matched on traitor | the key's fallback line, if it has one |
| `{seen_coming}` | line | lines key `seen_coming`, matched on glass (flagArgs: angle_6_seen) | the key's fallback line, if it has one |
| `{at_sphere}` | line | lines key `at_sphere`, matched on traitor | the key's fallback line, if it has one |
| `{treachery_kept}` | line | lines key `treachery_kept`, matched on traitor, answered (flagArgs: shadow_<traitor>_treachery) | the key's fallback line, if it has one |
| `{lost_to_him}` | line | lines key `lost_to_him`, matched on traitor | the key's fallback line, if it has one |
| `{voice_words}` | line | lines key `voice_words`, matched on traitor | the key's fallback line, if it has one |
| `{seventh_layer}` | line | lines key `seventh_layer`, matched on layer (flagArgs: namer_seventh_layer) | the key's fallback line, if it has one |
| `{rebinding_pieces}` | line | lines key `rebinding_pieces`, matched on fragments_home | the key's fallback line, if it has one |
| `{rebinding_begin}` | line | lines key `rebinding_begin`, matched on fragments_home | the key's fallback line, if it has one |
| `{hess_watch}` | line | lines key `hess_watch`, matched on disp_hess | the key's fallback line, if it has one |
| `{first_sight}` | line | lines key `first_sight`, matched on remembered | the key's fallback line, if it has one |
| `{study_line}` | line | lines key `study_line`, matched on study (flagArgs) | the key's fallback line, if it has one |
| `{deal_line}` | line | lines key `deal_line`, matched on refused, accepted (flagArgs) | the key's fallback line, if it has one |
| `{path_read}` | line | lines key `path_read`, matched on path | the key's fallback line, if it has one |
| `{his_last}` | line | lines key `his_last`, matched on path | the key's fallback line, if it has one |
| `{rebound_pieces}` | line | lines key `rebound_pieces`, matched on fragments_home | the key's fallback line, if it has one |
| `{warden_held}` | line | lines key `warden_held`, matched on warden (flagArgs) | the key's fallback line, if it has one |
| `{honored_spirits}` | line | lines key `honored_spirits`, matched on honored, path | the key's fallback line, if it has one |
| `{fates_open}` | line | lines key `fates_open`, matched on anchor | the key's fallback line, if it has one |
| `{fates_again}` | line | lines key `fates_again`, matched on anchor | the key's fallback line, if it has one |
| `{anchor_volunteer}` | line | lines key `anchor_volunteer`, matched on anchor | the key's fallback line, if it has one |
| `{anchor_after}` | line | lines key `anchor_after`, matched on anchor, fragments_home | the key's fallback line, if it has one |
| `{anchor_last}` | line | lines key `anchor_last`, matched on anchor | the key's fallback line, if it has one |
| `{conferral_setting}` | line | lines key `conferral_setting`, matched on path | the key's fallback line, if it has one |
| `{conferral_place}` | line | lines key `conferral_place`, matched on anchor | the key's fallback line, if it has one |
| `{conferral_speaker}` | line | lines key `conferral_speaker`, matched on disp_wenna, path, seats_present | the key's fallback line, if it has one |
| `{conferral_words}` | line | lines key `conferral_words`, matched on disp_wenna, path | the key's fallback line, if it has one |
| `{conferral_hand}` | line | lines key `conferral_hand`, matched on disp_wenna, path, seats_present | the key's fallback line, if it has one |
| `{examiner_opinion}` | line | lines key `examiner_opinion`, matched on highest | the key's fallback line, if it has one |
| `{examiner_margin}` | line | lines key `examiner_margin`, matched on intention_match | the key's fallback line, if it has one |
| `{erratum_margin}` | line | lines key `erratum_margin`, matched on heard (flagArgs: erratum_second_heard) | the key's fallback line, if it has one |
| `{defeat_where}` | line | lines key `defeat_where`, matched on lost_phase | the key's fallback line, if it has one |

## Appendix C: Flags

| Flag | Layer | Set by | Read by |
|---|---|---|---|
| `chronicle_convergence_entered` | Eternal | the Gathering | The Unfinished Sentence (9); the second-finale aside |
| `chronicle_all_seats_once` | Eternal | the Gathering (again) | The Unfinished Sentence (8) |
| `convergence_path_<path>` | Timeline | the three cards | the director (Convergence.Path) |
| `examiner_nod_complete` | Eternal | the nod | Begin When the Bell Stills (4) |
| `synthesis_kept_1 to 3` | Timeline | the questions' gated answers | the director (+0.1 each one missing) |
| `chronicle_reckoning_seen` | Eternal | the Reckoning | the Reckoning, next time |
| `chronicle_convergence_won` | Eternal | the conferral | The Unfinished Sentence (10) |
| `aurel_annotation` | Timeline | Aurel's hour inside | the spell |
| `namer_seventh_layer` | Timeline | Cael's hour inside | the second wave; the news |
| `warden_communion_earned` | Eternal | the Warden arc (W4) | the Fracture, the banners, the aftermath |
| `shadow_<traitor>_penance, _treachery` | Timeline | the shadow endings | the mirror beat |
| `angle_5_seen, angle_6_seen` | Eternal | W4's angles | the mirror beat; question 3 |
| `kassian_study_heard` | Eternal | Part III | the Reckoning |
| `deal_refused, deal_accepted` | Eternal | Part II | the Reckoning |
| `erratum_second_heard` | Eternal | Part II | question 3; the conferral |
| `chronicle_aurel_pages_heard, chronicle_aurel_shadow_pages_heard` | Eternal | Aurel's arc | question 1 |
| `chronicle_conductor_fault_heard, chronicle_conductor_shadow_fault_heard` | Eternal | Ondria's arc | question 2 |
| `remember_maren_arc_complete` | Eternal | Maren's arc | question 2 |
| `fallen_seat_walked` | Eternal | Part III | question 2 |
| `chronicle_counter_reading` | Eternal | Part II | question 3 |

## Appendix D: The hook

`on_convergence` (C6): ConvergenceDirector (C6), once at each step of the finale, in the order the finale doc gives (docs/chronicle_finale_v1.md, How it plays). Every finale beat is immediate: show the panel the raise returns, apply the chosen choice through the narrative applier, then raise the next step; a step that returns nothing is skipped. path is none until the commitment, then restoration, harness or synthesis (the code ids; Harness displays as Dominion). traitor_disp is the pinned co-conspirator's disposition this reading, or none before C3. disp_<seat> is each seat's disposition. fragments_home counts placed fragments; reports counts examiner_report_1 to 3. council_split comes from the council's votes, one per companion present: empty with nobody to vote, unanimous when every vote is the same path, majority when one path has more than half of them, otherwise split. dissent is true when anyone dissents after the commitment. seats_present counts seats other than Wenna's that are allied or coerced, leaving out the traitor's seat unless the traitor is allied (a coerced traitor breaks the glass again). anchor is none until the anchor step; at that step and after it, on Restoration only, it is the seal anchor's companion id, or wizard when nobody qualifies. highest is the school with the most SchoolMastery points (ties in CardSchool order), lower case; intention_match is true when it is the stated intention's school. honored is true when the guild has honored dead. lost_phase names the phase a defeat came in (the defeat step only, otherwise none). council_votes, dissenter_names, front_news, companion_fates and reading_recap are text the director composes from this file's director lines.

| Argument | Values |
|---|---|
| `step` | gathering, council, commit, dissent, nod, fracture, mirror, fracture_won, threshold, question_1, question_2, question_3, reckoning, reckoning_mid, reckoning_won, aftermath, anchor, fates, conferral, minutes, defeat |
| `path` | none, restoration, harness, synthesis |
| `traitor_disp` | allied, coerced, overthrown, corrupted, none |
| `disp_wenna` | allied, coerced, overthrown, corrupted |
| `disp_aurel` | allied, coerced, overthrown, corrupted |
| `disp_hess` | allied, coerced, overthrown, corrupted |
| `disp_joren` | allied, coerced, overthrown, corrupted |
| `disp_namer` | allied, coerced, overthrown, corrupted |
| `disp_conductor` | allied, coerced, overthrown, corrupted |
| `disp_engineer` | allied, coerced, overthrown, corrupted |
| `fragments_home` | 0, 1, 2, 3, 4, 5, 6 |
| `reports` | 0, 1, 2, 3 |
| `council_split` | unanimous, majority, split, empty |
| `dissent` | true, false |
| `seats_present` | 0, 1, 2, 3, 4, 5, 6 |
| `anchor` | none, wizard, bram_thistlewade, brannoc_helm, corvin_ashdown, dagny_thornhelm, elara_stormcaller, fenna_boltwright, harl_denner, isolde_marrec, kael_ashblade, maren_gravesong, miro_fletch, odile_vantrec, ondrej_vael, petra_quillane, ruslan_vane, sable_voss, seraphine_duskwell, tamsin_greywood, torrin_ironward, wren_holloway, yara_ellswood |
| `highest` | adept, arcanist, chronomancer, druid, elementalist, enchanter, necromancer, tinker |
| `intention_match` | true, false |
| `honored` | true, false |
| `lost_phase` | none, fracture, threshold, reckoning |
| `council_votes` | text the director composes |
| `dissenter_names` | text the director composes |
| `front_news` | text the director composes |
| `companion_fates` | text the director composes |
| `reading_recap` | text the director composes |

## Appendix E: Director line keys

| Key | Arguments | Caller tokens | What it is for |
|---|---|---|---|
| `council_lean` | companion: 22 values; school: 9 values; trait: Stoic, Loyal, Reckless, Cunning, Curious | (none) | Each companion's vote: the path code they argue for. Authored companions by id; anyone else by school, then by personality trait; restoration if nothing matches. A lookup table, not copy. |
| `council_vote` | companion: 22 values; arc: complete, incomplete; lean: restoration, harness, synthesis | `{companion_name}` | One paragraph per companion at the council: the authored line when their arc is complete, otherwise the template for their lean (council_lean), in their own pronoun. |
| `fate` | companion: 22 values; fate: unique, distant, unfinished, leaves, plain | `{companion_name}` | One paragraph per companion in the morning (the anchor is left out). The director picks the state: leaves for a dissenter; unique for a finished arc at Trusted or above; distant for a finished arc below Trusted; unfinished for an unfinished arc at Trusted or above; plain otherwise. |
| `front_name` | front: observatory, stair, door | (none) | The three fronts' names (front assignment, the news). |
| `front_desc` | front: observatory, stair, door | (none) | One line under each front at assignment. |
| `front_news` | front: observatory, stair, door; result: held, lost; holder: named, none | `{holder_name}` | One paragraph per front after the Fracture, in front order. holder is named when someone was posted there. |
| `fracture_wave` | wave: 1, 2; layer: true, false | (none) | The Fracture's two wave announcements (ReinforcementWave.Announce). Wave 2 reads the seventh layer: when namer_seventh_layer is set, the gate turns the second wave back (F-4). |
| `objective` | phase: fracture, threshold, reckoning, reckoning_2; path: restoration, harness, synthesis | (none) | The objective banner for each finale fight (CombatObjectiveDef.Description). |
| `warden_banner` | phase: fracture, threshold, reckoning | (none) | The Warden's Watch, at the start of each finale fight when warden_communion_earned is set (convergence spec 6.3). |
| `invocation_name` | piece: primal, axiom, moment, binding, schema, deathless, warden | (none) | The Seal Invocations' names (convergence spec 6), and the Warden's Watch. |
| `invocation_desc` | piece: primal, axiom, moment, binding, schema, deathless, warden | (none) | One line under each invocation in the ledger. The ledger is the contract; the mechanism may degrade gracefully (spec 6.4). |
| `activation` | piece: primal, axiom, moment, binding, schema, deathless | (none) | Restoration's Threshold: one wave announcement per piece set back, in the order the pieces came home. |
| `weapon` | piece: primal, axiom, moment, binding, schema, deathless | (none) | Dominion's Threshold: the line when a piece's invocation is spent there, upgraded (spec 4, Phase 3). |
| `reckoning_shift` | path: restoration, harness, synthesis | (none) | Said when he changes form, per path. On Synthesis, at the start of the second fight. |
| `ledger_title` | (none) | (none) | The prep ledger's title (spec 5). |
| `ledger_intro` | (none) | (none) | The prep ledger's first line. |
| `ledger_row` | kind: 10 values | `{source}`, `{power_name}`, `{power}`, `{seat_name}`, `{uses}` | One ledger row per source. power is the archmage's allyAbilityDescription or shardInvocationDescription, or an invocation_desc line. |
| `recap` | outcome: Abandoned, CorruptionLoss, ConvergenceDefeat, WizardFallen, Victory, current | `{reading_ordinal}` | The minutes: one paragraph per closed reading in LoopHistory (its Outcome), then current for this one. reading_ordinal is the director's word for its number (first, second). |
| `era_banner` | path: restoration, harness, synthesis | `{year}` | One line on the strategic view after Perfect the Timeline (spec 8). |

**Verified:** Every key matches its C# class on `main`; no id, title or quest collides with `main`, the prologue or any story package; every flag a beat, choice or quest waits on is produced; the copy rules hold; every step has its beat, one per path where it varies; the mirror beat follows T9-3; the entrance line, the spec's defeat copy (checked against `main`) and the prologue's clause are carried word for word; Kassian never apologizes, threatens or says Sundering; every director line key covers every combination of its arguments; the C3 patch applies after the prologue's and not without it; the log's last two objectives and the bell quest's last are produced here; every line about the traitor or a companion is filled in for each of them, and no other sentence about a variable person guesses a pronoun. `_build/simulate_finale.py` plays every step through the reference scheduler for every path, every traitor and none, every traitor disposition, every disposition of every seat, every report count and fragment count, every flag variant and every anchor, every council split, the archmagi present with and without the traitor, and each traitor's and companion's pronouns, and resolves every director line it can be asked for.

**Not verified:** nothing has run in Godot; C1, C6 and the raise sites do not exist yet.

