# The Hall of Lore v1 (W7)

**Status:** Ruled 2026-10-22 (W7-1 to W7-10, as recommended); drafted the same day. W7, task 13: an entry for every lore id the game grants, the codex that shows them (C7, new), its Register bark, and the quest-log fixes found on the way. Checked against `main` at `ac7ad6d` and every story package: the prologue v1.1.1, Part I v1.0.4, all seven seat arcs (Aurel and Cael now v1.0.1), W4 v1.0.2, Parts II and III and the finale. **In the same delivery:** F-1 to F-17 recorded as ruled (the finale doc and canon v1.9), and three point releases for the gatehouse (W7-9). Re-rendered the same day for the rulings (canon v1.10); the data is unchanged.

**Package:** `lore_codex_v1.zip`: two data files, one new C# file, one Register bark and three patches. This doc and the JSON are rendered from one source, so every entry below is exactly what ships.

**Reads with:** `docs/story_wiring_v1.md` (C7, new), `docs/canon_sheet_v1.md` (4.5, 6.4, 8.1, 10), `docs/main_story_outline_v1.md` (12, W7), `docs/quest_hooks_compendium_v1.md` (1.1 to 1.6) and the docs of the packages whose ids these are.

## Summary

The Hall of Lore today is a list of ids made to look like titles: "The Primal Shard Recovered". With W7 it is a codex: 116 entries in ten subjects, each a title and a short body, 8,743 words in all. 53 entries are for ids `main` grants today, so the codex is worth installing before any story package; the other 63 are for the ids the story packages grant, and stay invisible until those packages grant them.

The codex is C7, the smallest wiring item: a loader in one new file and a renderer in one patch to `QuestLogView`. The first time the Hall holds anything, the Register explains it once. Two fixes to `main`'s quest log come with it, and the gatehouse point releases fix six shipped sentences that stop being true once the wards are raised again.

**The strongest case against this:** the outline budgeted W7 at about forty short entries and 1,500 words, and this is nearly six times the words, plus a new piece of engine in a project whose engine queue (C1 to C6) is long and unstarted. Bodies for ids main already grants are also my retelling of scenes I did not write.

**The answer:**

1. The count is not a choice. The Hall shows whatever the ledger holds, and the ledger already holds main's 53 ids; a codex that shows bodies for half its entries looks broken. The build counts every grant, so nothing is missed and nothing is extra.
2. C7 is an hour of work, independent of C1 to C6: one drop-in file that mirrors `QuestLoader`, one patch, one bark. Without it the 63 story ids stay prettified titles forever, whatever else lands.
3. The retellings stay close to main's own sentences (each entry names what grants it), and they are data: overrule one and one string changes.

**Confidence:** high on coverage and copy rules (the build checks both against the repo and every package); moderate to high on the C# (it is not compiled here); moderate on the subject list and the voice, which are taste.

**Cost:** 8,743 words of entries (5,176 for the story's ids, 3,567 for main's) and a 55-word bark. The loader is 158 lines; the patch turns 30 lines of `BuildLoreInto` into 84.

**Needs:** nothing else. Install it on `main` as it is; the story packages' ids light up as they are granted.

## Rulings

**Ruled 2026-10-22:** all ten, as recommended. They were accepted with the go-ahead for the export loader fix, with no overrules.

**W7-1. Every granted id gets an entry, main's included**

The Hall of Lore lists every id in the ledger. `main` already grants 53 (the campus, the fragments, the dossiers, fluency, the companion missions, the marks and three negotiation clauses) with no text behind them, and the story packages add 63. Every one gets a body, so the Hall never shows a bare title. The bodies for main's ids retell main's own scenes in the story's terms: a reading, not a timeline in the narration; no clocks; nothing chosen.

*Recommended:* yes. *Confidence:* high.

**W7-2. The codex is data plus one small loader (C7)**

Entries live in `Data/Lore/*.json` as `{id, title, category, body}`. `LoreCodex.cs` loads them the way `QuestLoader` loads quests, and `QuestLogView.BuildLoreInto` shows them. It ships as one drop-in file and one patch, uncompiled here, needs no other wiring item, and works on `main` today.

*Recommended:* yes. *Confidence:* moderate to high (no compiler here; the loader mirrors `QuestLoader` and every API it uses is already used on `main`).

**W7-3. Ten subjects, and inside each the order you learned things**

The Sundering, the Anchorhold, the Running World, the Fast, the Seal, the Astrologer, the Seven Seats, Companions, the Schools and the Convergence, in that order; each subject's entries in the order they were unlocked, so the Hall reads like the minutes. An id with no entry keeps today's prettified line, under the heading Unindexed.

*Recommended:* yes. *Confidence:* moderate.

**W7-4. A plain voice, not the Register's**

Entries are short summaries in the second person: past tense for what happened, present for what still stands, the speakers' own words quoted. The Register's voice trails off and fusses, and over 116 entries it would wear thin, so it keeps the one bark and the quotes.

*Recommended:* yes. *Confidence:* moderate.

**W7-5. Static bodies that hold on every path**

No tokens. Each body is true on every path that grants it: for every possible traitor, for every choice that grants it, in the normal and the shadow arc alike, and for every variant inside a finale path. None names or genders the traitor (the build bans they/them/their in the entries where the traitor is present). None tells more than the grant has shown. None confirms Kassian: starving and narrowing appear only as someone's reading, words or showing (a build check).

*Recommended:* yes. *Confidence:* high.

**W7-6. One Register bark, for the Hall's first entry**

`lore.first_entry`, an explain bark shown once, raised by `BuildLoreInto` the first time the Hall holds an entry. Not one bark per entry: lore arrives at five different sites, and a slip at each would chatter.

*Recommended:* yes. *Confidence:* moderate.

**W7-7. Fix five campus objectives on main**

Five campus restoration quests open on an objective built from the quest title: "Find the relight the refectory", "Find the ring the half-rung bell", "Find the hold the mending", "Find the the counter-reading" and "Find the raise the threshold wards". Each becomes its landmark's own first-beat label ("Climb the silent stair"). Five strings, one patch.

*Recommended:* yes. *Confidence:* high.

**W7-8. Leave a Mark's summary, in the fiction**

Its summary is a note about the encounter layer: "The gap report's charge against the encounter layer was that it behaves like a vending machine: coin in, coin out, nothing left behind. Prove otherwise in three places." It becomes: "Most of what you do in a reading is struck through when it closes. Leave something behind that the world keeps, in three places."

*Recommended:* yes, unless the note is a deliberate in-joke. *Confidence:* moderate.

**W7-9. The gatehouse point releases**

Six shipped sentences describe the gatehouse as it is before its wards are raised again: five say the wards are still breaking (the close of W4's second angle, three lines in Aurel's arc, and Cael's hour inside), and a sixth, a choice in the second angle, has you look at the shattered sigils. Main's Raise the Threshold Wards stops the loop ("For the first time, the arch is simply an arch"), and nothing orders the two, so a player who restored the gatehouse first reads something false. Each sentence now holds either way: W4 v1.0.2, Aurel's arc v1.0.1 and Cael's arc v1.0.1, every other file byte-for-byte the same.

*Recommended:* yes. *Confidence:* high.

**W7-10. Two things stay unwritten**

The dossier counter-reading lines (outline II-6, optional, deferred by PII-9) wait for C5's dossier tiers, which are not defined yet. The Remembrancer's Hall anchoring scene waits for C2's last item: its choices are one per companion present, which today's encounter data cannot express. Both stay owed; the Hall's room and its cost already ship in Part II.

*Recommended:* yes. *Confidence:* moderate.

## How the Hall reads

Each subject is a small heading in the quest log's category style. Under it, each entry is its title, with the body beneath in the smaller font. Subjects come in the order of W7-3; entries come in the order the guild learned them. The first time the Hall holds anything, the Register says, once:

> **The Hall of Lore**
>
> Be it recorded that the guild has learned something. It has been indexed. The Register does not trust indexes, but it trusts them more than... memory.
>
> *The Hall of Lore keeps what the guild has uncovered: each entry under its subject, with what was learned. Entries are kept for good and carry into every reading.*

Here is the top of the Hall on `main` today, with no story package installed, after a few hours of play (from `_build/simulate_lore.py`):

> *The Sundering*
>
> **The Broken Wards.** The gatehouse wards were broken first, and from inside. Read in reverse, the sigil-work tells a story: whoever did it knew exactly where each ward anchored and how much force each seal could hold. It was not destruction. It was surgery, in a school's signature you almost recognize. Someone trained here. Until new wards are raised, the arch replays its half-second of shattering, silently, over and over.
>
> *The Anchorhold*
>
> **The Standing Spell.** In the infirmary a healer stands frozen over a student with a mending half-woven between them, and the spell is still running: the only working magic in the frozen campus. It is an ordinary mending, cast by a competent healer on an ordinary wound, and it was never meant to hold this long. It has rewritten itself a thousand times to keep running, each revision a little more desperate and a little more precise. It was very tired when you found it.
>
> **The Frozen Sky.** The observatory's great lens is aimed at the sky the Astrologer reads. From inside the Second the sky does not move, which means that for the first time in history someone could read it slowly. Forced open, the dome fills the lens with the sky held still, for you to study at your own pace. It is beautiful, and deeply unsettling. The leaked aether in the dome mimics constellations, star-shaped and cold.
>
> **The Ovens Lit.** The graduation feast is still on the refectory's tables: twenty-seven place settings, three chairs pushed back, the steam standing over the food. The kitchen-master's last order, for the feast, was never delivered. You carried the order in from the world, set the supplies out the way the ledger said, and lit the ovens with your own hands. The bread that had stood half risen since before the Sundering began to rise again.
>
> *The Seal*
>
> **The Marginalia.** A water-stained page bound into a book that has no business holding it, its margins dense with annotations in a hand that cites a library no map admits exists: one where every rule ever written is shelved, and still being written. You copied the citation and its impossible index, and somewhere a door in a wall of books noticed you. The Arcanist's piece of the Seal sleeps there, in the Infinite Athenaeum.
>
> **The Sunken Concord.** Above a sealed vault door whose lock fused long ago, a lintel dense with a script older than any kingdom tells of a concord that drowned itself rather than yield what it guarded. Copied in full, the inscription points the way to the Elementalist's piece of the Seal, which sleeps in the heart of a storm that never ends.
>
> **The Primal Shard.** In the eye of the storm that never ends, everything is still. The Primal Shard hung there in the silence: raw creation, fire that does not burn, lightning stopped mid-strike, the Elementalist's piece of the Seal. It settled into your keeping colder and heavier than anything its size should be. To the Fast it is the refusal of the saint who refused the storm. Its place in the sphere was waiting, back in the hall where it broke.
>
> *The Seven Seats*
>
> **Dossier: The Scholar.** Wenna Aldric, Founder of the Academy, the Scholar, an Adept. She wrote the curriculum every wizard you have met was taught from, and founded the Aldric Academy because she had identified, with rigorous precision, the seventeen ways magical education was failing its students. She has fixed fourteen. At Commencement she was the Provost, and the voice that was naming you. Her forces fight like a syllabus. Three weaknesses are on file.
>
> *Companions*
>
> **Long Time.** Wren Holloway washed out of three rooms at the Academy. Evocation bored her, and wards bored her, but in chronomantic theory she was wrong, and never got to find out why. Her thesis was on the examiner's desk the morning the sky tore, mid-grade, with a frozen quill two inches above her margin. It argued that a held moment is not stopped time. It is long time. She was marked wrong in a world that is currently one enormous held moment, and she wants her points.

An id with no entry (a future package's, say) keeps today's prettified line, under the heading Unindexed. A save from before `Data/Lore` existed shows exactly what it shows today, under that heading.

## The entries

116 entries, by subject. Under each, the panels, beats, quests or clauses that grant it. Every body holds on every path that grants it (W7-5).

### The Sundering (13)

**The Sphere** (`the_first_angle`)

The first piece you brought home went into its frozen self the way a reflection goes into a mirror, and the hall showed you the instant from inside the glass. Two chairs on the dais stood empty: the Witness's, and one that nobody looked at. In the honored chair nearest the sphere a hand lay flat on the cradle, very still. It was waiting. Then the Provost called the first name of the afternoon, and you stepped forward. The pieces you bring home are the only warm parts of the sphere.

*Granted by:* `chronicle_angle_1` (Part I v1.0.4).

**The Hand** (`the_hand`)

That morning, before the families came, the archmage who would sit nearest the sphere stood alone at the ward-stone in the gatehouse arch, where every ward in the seat is knotted together, and turned its sigils over one at a time. Afterward the wards looked the same as ever, and held, until someone said a word. Then the wards opened inward, all at once, from the inside. The hand that did it was not shaking. It had had all night to stop.

*Granted by:* `chronicle_angle_2` (W4 v1.0.2).

**The Window** (`the_window`)

Through the east windows the glass saw the ridge above the seat: the Keepers standing in rows, in a blue nearly the sky's own, and a man a little apart from them with his face turned up, reading the sky the way other people read a page held close. For one moment he looked down at the hall. An ordinary face, patient, a little tired. He closed his eyes and said one word: 'Now.' Kassian Vor-Aleth did not come in.

*Granted by:* `chronicle_angle_3` (W4 v1.0.2).

**The Reading** (`the_reading`)

The night before Commencement, in a high room at the seat with the shutters open on the sky, Kassian Vor-Aleth turned a passage across the table to the one who would open the wards. In it the Seal holds, and in every generation fewer people can learn to cast, until the last wizard dies in a cold room with no student to hand the lamp to. He asked for the wards, opened from inside, and for the voice that names, silenced. Many would die; he had read how many. It was said in a room where nobody was writing.

*Granted by:* `chronicle_angle_4` (W4 v1.0.2).

**The Margin** (`the_margin`)

Weeks before Commencement, at night, a man with Kassian's face came into the empty hall by the side door, knelt at the foot of the cradle, and wrote in the foundation stone with one finger. The letters are Kassian's letters, but they lean, and hurry, and once he went back to write a line again. He was writing a second down and fastening it to the naming. Where the name should go he left a blank. Then he laid his palm over one of the sphere's six lights, and in the margin beside the blank he wrote: "I am sorry."

*Granted by:* `chronicle_angle_5` (W4 v1.0.2).

**The Rushed Hand** (`the_rushed_hand`)

From inside the instant itself: a palm flat on the glass, so near you could count its lines, and under it a pulse, very fast. The other hand came up and drafted the spell all at once, without a second look: a line of white fire toward the lectern, toward the voice. It was aimed past you. It ran through the place where you stood because you were standing there. Wenna Aldric saw it leave the hand, looked at you, and did not change her voice.

*Granted by:* `chronicle_angle_6` (W4 v1.0.2).

**The One Nearest the Sphere** (`the_one_nearest_the_sphere`)

The first time your party crossed the forces of the archmage who sat nearest the sphere, a Sending came, and you knew the voice before it spoke: the last time you heard it, it was stopping a room from the dais. It did not greet you. For a while there was only breathing, as if checking that you were really there. Then the Sending ended. It did not finish. It was ended, from the other side, like a door pulled shut against a draft.

*Granted by:* `i4_nearest_the_sphere` (Part I v1.0.4).

**What He Showed Aurel** (`what_he_showed_aurel`)

The night before Commencement, Kassian Vor-Aleth showed Aurel Pendry the passage and did not ask him to believe it. He asked him to check it. Aurel found his three errors, and not one of them was in the ending. So he agreed to open the wards from inside and to silence the voice that names, Wenna Aldric's, so that the schools would stop renewing themselves and the old order would end with the Seal. The spell in the hall runs from his hand.

*Granted by:* `aurel_shadow_end_coerced_angle`, `aurel_shadow_end_coerced_part`, `aurel_shadow_end_united_angle`, `aurel_shadow_end_united_part` (Aurel's arc v1.0.1).

**What He Showed Joren** (`what_he_showed_joren`)

In the passage Kassian showed Joren Kall, the elements starve too: the fire goes out first, then the storm, and the earth goes on waiting with nothing left to wait for. The night before Commencement the storm said it to him at his table, in Kassian's words: open the door, and silence the voice that names. Joren was too tired to keep arguing. For the first time in thirty years he let the loudest voice win.

*Granted by:* `joren_shadow_end_coerced_angle`, `joren_shadow_end_coerced_part`, `joren_shadow_end_united_angle`, `joren_shadow_end_united_part` (Joren's arc).

**What He Showed Cael** (`what_he_showed_namer`)

Kassian showed Cael Morn the passage where the Seal holds and the world narrows inside it, one generation at a time, until the last wizard dies with no one to teach. Then he gave them a name for it: the narrowing. Cael had been trying to name it for years. He asked for two things, the wards opened from inside and the voice that names new wizards silenced, and Cael drew the design themselves. It was architectural.

*Granted by:* `namer_shadow_end_coerced_angle`, `namer_shadow_end_coerced_part`, `namer_shadow_end_united_angle`, `namer_shadow_end_united_part` (Cael's arc v1.0.1).

**What He Showed Ondria** (`what_he_showed_conductor`)

In the passage Kassian showed Ondria Vell, the Seal holds and the magic thins, and necromancy starves first because it needs the most. The dead stop answering. Her table goes quiet one chair at a time, until there is nobody left to pour for. The night before Commencement he asked her to open the gate and to silence the voice that names. She thought she was choosing where to stand before the last of them left. She filled her own bar instead.

*Granted by:* `conductor_shadow_end_coerced_angle`, `conductor_shadow_end_coerced_part`, `conductor_shadow_end_united_angle`, `conductor_shadow_end_united_part` (Ondria's arc).

**What He Showed Bram** (`what_he_showed_engineer`)

Kassian did not have to show Bram Korro anything Bram had not measured himself: the curve, and the Seal throttling the engine of the world. He read him the end of it, like a result. Then he showed him a schematic where everything did exactly what it was supposed to. The wards open from inside. The voice that names goes quiet. No misfires, and no research half. Then you stepped forward. That was not supposed to happen. Bram wrote it down.

*Granted by:* `engineer_shadow_end_coerced_angle`, `engineer_shadow_end_coerced_part`, `engineer_shadow_end_united_angle`, `engineer_shadow_end_united_part` (Bram's arc v1.0.1).

**The Broken Wards** (`the_broken_wards`)

The gatehouse wards were broken first, and from inside. Read in reverse, the sigil-work tells a story: whoever did it knew exactly where each ward anchored and how much force each seal could hold. It was not destruction. It was surgery, in a school's signature you almost recognize. Someone trained here. Until new wards are raised, the arch replays its half-second of shattering, silently, over and over.

*Granted by:* `campus_gatehouse_beat1` (main).

### The Anchorhold (13)

**The Second Message** (`the_second_message`)

When the Moment Eternal came home the stillness took a breath, and the voice from the first moment of the Second spoke once more. It was sorry the second came back in pieces. With this piece home the Second can hold one more person, and a room has been made ready. Whoever stays will remember every reading you lose, and will remember losing them with you. 'I know it better than anyone,' the voice said. 'I am the only one who remembers the reading I came from.'

*Granted by:* `chronicle_erratum_second` (Part II).

**The Remembrancer's Hall** (`the_remembrancers_hall`)

At the end of the tutors' corridor, where you had walked a hundred times and never seen a door, a door stands open. Inside is a small tutor's office: one window, a bare desk, and one chair facing the door, the way a chair is set for someone who is expected. On the desk is a card in a hand that leans and hurries: "For whoever stays." The Register named the room, and wrote under the name what the voice had said: whoever sits here will remember every reading you spend together, and all the ones where their friends forget them.

*Granted by:* `chronicle_room_one_chair` (Part II).

**The Examiner's Opinion** (`the_examiners_opinion`)

The Examiner examined you twice on the morning of Commencement: the fundamentals against her, then your practical. Then she closed her copy of your folio and froze at the foot of the dais in the middle of a nod. The nod was for you. She would keep her opinion until the board had had theirs. On the night of the Convergence the nod finished, the first thing in the hall to finish.

*Granted by:* `q_begin_when_the_bell_stills` (Part I v1.0.4).

**The Standing Spell** (`the_standing_spell`)

In the infirmary a healer stands frozen over a student with a mending half-woven between them, and the spell is still running: the only working magic in the frozen campus. It is an ordinary mending, cast by a competent healer on an ordinary wound, and it was never meant to hold this long. It has rewritten itself a thousand times to keep running, each revision a little more desperate and a little more precise. It was very tired when you found it.

*Granted by:* `campus_infirmary_beat1` (main).

**The Frozen Sky** (`the_frozen_sky`)

The observatory's great lens is aimed at the sky the Astrologer reads. From inside the Second the sky does not move, which means that for the first time in history someone could read it slowly. Forced open, the dome fills the lens with the sky held still, for you to study at your own pace. It is beautiful, and deeply unsettling. The leaked aether in the dome mimics constellations, star-shaped and cold.

*Granted by:* `campus_observatory_beat1` (main).

**The Accession List** (`the_accession_list`)

Deep in the hanging stacks stands the under-librarian's cart, and on it a day's accession list: three titles flagged for priority retrieval, pulled from the collection the week before the Sundering at the request of someone outside the Academy with standing enough to ask. The signature is Kassian Vor-Aleth's. The list describes the last of the three only as "the one about endings." He was researching something, and the titles are the seed of it.

*Granted by:* `campus_library_beat2` (main).

**The Ovens Lit** (`campus_refectory_restored`)

The graduation feast is still on the refectory's tables: twenty-seven place settings, three chairs pushed back, the steam standing over the food. The kitchen-master's last order, for the feast, was never delivered. You carried the order in from the world, set the supplies out the way the ledger said, and lit the ovens with your own hands. The bread that had stood half risen since before the Sundering began to rise again.

*Granted by:* `q_relight_refectory` (main).

**The Bell's Pitch** (`campus_belfry_restored`)

The commencement bell has held one note since the Second began, its clapper a finger's width from the rim. You climbed the stair through aether that eats sound, and brought the founder's tuning fork in from the world. The fork hummed. The bell did not ring, not yet, but its clapper trembled, a motion so small it might be a wish. Its pitch is right. The bell knows its own voice.

*Granted by:* `q_ring_the_bell` (main).

**One Stitch** (`campus_infirmary_restored`)

The mending spell in the infirmary had exhausted its reagents long ago. You brought heartleaf and stillwater moss from the Witness's country and fed them to it, and it drank deep. Its fraying edges tightened, and the healer's frozen hands steadied, as if the spell were remembering what confidence felt like. Through the weave the student's wound is one stitch more closed than it was. One stitch.

*Granted by:* `q_hold_the_mending` (main).

**The Counter-Reading** (`campus_observatory_restored`)

With the night-ledgers from the week of the Sundering in its frames and the counter-lens ground, the observatory hums to life. Before and after: what the sky showed that week, and what it shows now, held in the same instant. The difference is the counter-reading: what Kassian sees that you do not, and what you see that he cannot.

*Granted by:* `q_the_counter_reading` (main).

**The Wards Raised** (`campus_gatehouse_restored`)

To raise new wards you needed what the breaker had studied from: a warding primer from the breaker's own kingdom, carried in from the world. The new wards settled into the gatehouse arch like a sentence finding its period, and the loop of shattering stopped. For the first time since the Sundering the arch is simply an arch, still and whole. Its silence is the silence of something that no longer needs to scream.

*Granted by:* `q_raise_the_wards` (main).

**The Uncatalogued Wing** (`campus_library_wing_restored`)

Ten thousand books hang in the air of the library wing, stopped mid-flight between hands and shelves on a morning when its index was being rewritten, so that nothing in the room is anywhere twice. Whatever is here exists nowhere else, in any reading. Brush a book with a sleeve and it drops out of the Second and ages to dust before it lands. You walked the stacks carefully, and read the three titles Kassian Vor-Aleth requested.

*Granted by:* `q_catalogue_the_wing` (main).

**The Academy Wakes** (`the_academy_wakes`)

Six places on the campus stopped mid-motion when the Sundering took it, and none of them could be finished from inside the Second alone. Each needed something carried in from the running world, and you carried all six: the ovens are lit, the bell has its pitch, the mending holds, the counter-lens is ground, the wards are raised and the wing is read. The Second still holds. What you mended in it stays mended, in every reading.

*Granted by:* `q_the_academy_wakes` (main).

### The Running World (14)

**News of the Fall** (`news_of_the_fall`)

Everyone in the running world has heard. The seat of the university fell in an afternoon, with the graduating class in the hall, and nobody says how many of them came out. The archmagi who lived went home to their seats and shut their gates. There was one at the dais when it broke, being named, the first name of the afternoon, and the Provost never finished saying it. Nobody speaks of a survivor. Nobody would think to.

*Granted by:* `i1_news_of_the_fall` (Part I v1.0.4).

**Wild Talents** (`wild_talents`)

Near the wounds where the pieces came down, magic is turning up in people who never had it. In a farm wagon on the road a girl of nine or ten sat holding a cup of water that had boiled in her hands since breakfast without burning her. Since the sky broke, her father said. Before that she was ordinary. The reeve would want to send her to a school, and the only school anyone has heard of fell at Commencement.

*Granted by:* `wild_talent` (Part I v1.0.4).

**Something from the Old Books** (`the_old_bestiary`)

At dusk, near a wound in the hills, something crossed the road: tall as a horse, pale as frost, too many joints in its legs, a heron's head carried very high. It looked at you once, without fear, and stepped off the road into the dark. The next village knew it before you had finished describing it. Their grandmothers' stories had a name for it, and the stories said the last of its kind died when the Seal was forged.

*Granted by:* `old_bestiary_sighting` (Part I v1.0.4).

**A Face You Cannot Keep** (`the_unnamed_glamour`)

The brokers of the Veiled Concord are easy to talk to. You will remember the conversation for the rest of your life, and you will not remember the face: it slides off your attention like rain off oilcloth, even while you look straight at it. It is not an enchantment. You know enchantments. It is not anything any school you know would put a name to.

*Granted by:* `concord_glamour` (Part I v1.0.4).

**The Sky Re-reads Itself** (`the_new_reading`)

When a reading ends you watch it close from the edge of the Anchorhold. It does not burn or fall. It closes the way water closes over a dropped stone: the kingdoms first, then the roads between them, then the faces you knew, until nothing shows but the sky, which has already begun to write again. Behind you the campus is exactly as you left it, and everything you built is still built. The Register writes down what was carried over and what was struck through.

*Granted by:* `chronicle_sky_rereads`, `i10_sky_rereads` (Part I v1.0.4).

**Strangers** (`strangers`)

In a new reading the people you knew do not know you. They look at you the way people look at someone they have just met, politely and with nothing behind it. You know which of their stories are true, and what fear sounds like in their voices, and how much sugar goes in the tea, and none of it goes the other way. They were in the timeline. You were in the margin.

*Granted by:* `chronicle_strangers`, `i11_strangers` (Part I v1.0.4).

**The Stone by the Road** (`the_class_stone`)

A hundred paces short of the fallen seat's gate, where the families used to wait for the students to come down, the town at the foot of the hill has set up a stone for the class who died in the hall. They cut it themselves and signed it small along the base. Yours is the first name, because the Provost called you first, and it is cut a little deeper than the rest. Under every name stands a wooden bowl turned right way up, for the dead. Somebody turned up yours, and has been back since to pull the weeds.

*Granted by:* `chronicle_seat_that_fell` (Part III v1.0.1).

**The Hall Without a Roof** (`the_fallen_seat`)

In the running world the ceremony hall has no roof. Rain has had the rows for a long time, grass grows between the stones of the examination floor, and the cradle on the dais holds nothing but rain. Nothing in it is still. In this hall the afternoon finished, and the place in front of the lectern where you stood is where you died. Nobody in the running world knows you came back from it. Behind the dais is a stair the students were never allowed to climb.

*Granted by:* `chronicle_hall_without_a_roof` (Part III v1.0.1).

**Leave a Mark** (`leave_a_mark`)

Most of what you do in a reading is struck through when it closes. Some of it is not. In three places now you have left a mark the world kept: something done in a situation that did not have to go the way it went, which the next reading did not take back.

*Granted by:* `q_leave_a_mark` (main).

**A Deep World** (`a_deep_world`)

Seven marks now, in seven situations that did not have to go the way they went. When a reading closes it smooths over nearly everything you did in it, the way water closes over a stone. These it has left standing.

*Granted by:* `q_a_deep_world` (main).

**The World Remembers** (`the_world_remembers`)

Twelve marks. At this point the map is not a place you pass through. The sky writes the world fresh in every reading, and twelve times now it has had to write around something you did. Some of the page is in your hand.

*Granted by:* `q_the_world_remembers` (main).

**The Recovered Wing** (`archive_recovered_wing`)

Lector Imbrell receives visitors on a gantry above the waterline of the Sunken Archive, where every year the water gives back another floor of the stacks. She granted the guild reading rights in the recovered wing: you may copy whatever you can carry. Every year, she says, something in the lower stacks remembers being locked in.

*Granted by:* `clause reading_rights` (main).

**The Drowned Harbor** (`drowned_harbor_charts`)

Corvo Saldini, a spice factor on the Jade Coast, sold the guild charts of the drowned harbor and the mangrove passes, with the sunken customs house marked. Everything is for sale on that coast, he says. The only question is the price.

*Granted by:* `clause harbor_charts` (main).

**Pre-Collapse Cartography** (`pre_collapse_cartography`)

Lector Aldous Vey, an itinerant archivist who would rather be taking a rubbing of a ruin wall than talking to you, annotated the guild's charts with a fragment of cartography from before the Collapse: the world as it was mapped centuries ago, before the Seal. Knowledge, he says, appreciates when it moves.

*Granted by:* `clause marginalia` (main).

### The Fast (5)

**The Feast and the Bill** (`the_feast_and_the_bill`)

The Fast preaches that the Academy held a feast on the day it named its wizards. It laid the tables and filled the hall with the smell of bread, and something old and hungry smelled it from very far away. The Sundering was the bill. At the end of the sermon the almoner said to the whole square, 'I want them back. I refuse it.' Here and there in the crowd, people said it with her.

*Granted by:* `chronicle_news_of_the_fall` (Part I v1.0.4).

**The Refusal** (`the_refusal`)

The refusal is the Fast's only prayer. An almonry keeps its shutters closed and its doors open. Inside there are no benches, only people standing, and an altar that is a wooden bowl as wide as a cartwheel, turned upside down. One at a time, anyone who wishes to says aloud a thing they want, and then refuses it. 'I want my brother home. I refuse it.' Nobody asks for anything. The Fast never asks.

*Granted by:* `cs_the_refusal` (Part I v1.0.4).

**The Lean Barns** (`the_lean_barns`)

Every household refuses a tenth of its harvest to the Fast's lean barns: stone barns with iron doors and a turned bowl carved over the lintel, guarded by the Order of the Tenth in undyed cloth. The barns open in famine and not before. That is the whole of the rule, and it is why there is anything in them at all. The Fast has fed every famine for centuries. In a lean year that has not yet decided to be a famine, the village beside the barn goes thin.

*Granted by:* `lean_barn` (Part I v1.0.4).

**The Righted Bowls** (`the_righted_bowl`)

A bowl is turned right way up only for the dead, because the fast ends at death. Behind a tannery, where the almoner does not walk, somebody keeps a shelf of righted bowls, with a heel of bread or a spoon of honey or a copper in each, for the one who opened the sky. The almoner says it was a feast and the town is paying for it. A grandmother in the town says it was a door, and you leave a little something for whoever holds a door.

*Granted by:* `cs_righted_bowls` (Part I v1.0.4).

**A Refusal Repaid** (`a_refusal_repaid`)

An almoner refused warmth at the winter refusal for thirty-one years, and kept her hearth cold to prove it. The morning after her last refusal the snow melted off her roof and nowhere else in town, and nothing has settled there since, not even the dew. Since the Sundering, refusals have begun to be repaid, and nobody knows by whom. The Six Houses sent strangers in undyed cloth to look. Nobody is sure whether they came to bless the almonry or to close it.

*Granted by:* `cs_refusal_repaid` (Part I v1.0.4).

### The Seal (16)

**Shrapnel** (`the_shrapnel`)

When the sphere broke, its six pieces came down in the running world like hot coals, each near a kingdom's seat, and each has been leaking its school's magic ever since. The zone around each is the wound, and the same leak poisons its ground. A piece dreams its own guards in its school's idiom. Nobody stationed them, so no archmage can order them aside. A guardian holds the gate, and the piece waits beyond it.

*Granted by:* `i6_shrapnel` (Part I v1.0.4).

**The Road Down** (`the_seventh_angle`)

The land has an angle of its own. On the afternoon of Commencement the crows left the roof of the seat first, all at once, and a minute after them the Witness came out of the side door with a crow on her shoulder and walked down the old road. At the bend she stopped. Behind her, up on the hill, something gave way. For one breath she stood in the road with her back to the hall, deciding, and the land held its breath with her. Then she went on down, and did not look back.

*Granted by:* `warden_road_down` (W4 v1.0.2).

**The Ring of Stones** (`the_ring_of_stones`)

Where the old road below the fallen seat meets the plain stands a ring of standing stones, none taller than a person, each leaning a little toward the middle the way people lean in to listen. One place in the ring has no stone. When the six were forged, the Druids came here and stood in this ring, and stayed. The almonries count six refusals; the seventh school refused nothing. It gave itself. The ring is not a door, and it is not a relic. It is a watch, still kept.

*Granted by:* `warden_ring_of_stones` (W4 v1.0.2).

**The Land Will Hold** (`the_land_will_hold`)

At dusk the crows led you back to the ring, where the grass in the middle was pressed flat, as if someone had slept there and left before you came. The whole plain was listening, the way it waited in the road for the Witness to decide. You did not have to ask it for anything. The wardens never asked. A line came up through the Register's page in letters like roots in a cut bank: "At the end, the land will hold." Far off, something that slept through the Seal is waking.

*Granted by:* `warden_the_land_will_hold` (W4 v1.0.2).

**The Sunken Concord** (`sunken_concord_fate`)

Above a sealed vault door whose lock fused long ago, a lintel dense with a script older than any kingdom tells of a concord that drowned itself rather than yield what it guarded. Copied in full, the inscription points the way to the Elementalist's piece of the Seal, which sleeps in the heart of a storm that never ends.

*Granted by:* `vault_inscription` (main).

**The Primal Shard** (`the_primal_shard_recovered`)

In the eye of the storm that never ends, everything is still. The Primal Shard hung there in the silence: raw creation, fire that does not burn, lightning stopped mid-strike, the Elementalist's piece of the Seal. It settled into your keeping colder and heavier than anything its size should be. To the Fast it is the refusal of the saint who refused the storm. Its place in the sphere was waiting, back in the hall where it broke.

*Granted by:* `primal_recover`, `q_primal_shard` (main).

**The Marginalia** (`axiom_rumor_lore`)

A water-stained page bound into a book that has no business holding it, its margins dense with annotations in a hand that cites a library no map admits exists: one where every rule ever written is shelved, and still being written. You copied the citation and its impossible index, and somewhere a door in a wall of books noticed you. The Arcanist's piece of the Seal sleeps there, in the Infinite Athenaeum.

*Granted by:* `axiom_discovery` (main).

**The Axiom Stone** (`axiom_recovered_lore`)

At the still center of the Infinite Athenaeum the Axiom Stone rested on an empty lectern: a rule made solid, the grammar every spell obeys without knowing it, the Arcanist's piece of the Seal. It weighs nothing and settles everything; near it, contradictions quietly resolve. To the Fast it is the refusal of the saint who refused the last proof. Its place in the sphere was waiting, in the hall where it broke.

*Granted by:* `axiom_recover`, `q_axiom_stone` (main).

**The Repeating Second** (`moment_rumor_lore`)

A traveler's keepsake, found in the frost, held one second and would not let it go: the same held breath, repeating, over and over. Listened to long enough, the repeating second points to a place where the hours have pooled and stopped. The Chronomancer's piece of the Seal sleeps there.

*Granted by:* `moment_discovery` (main).

**The Moment Eternal** (`moment_recovered_lore`)

At the dead center of the place where the hours pooled hung the Moment Eternal, the Chronomancer's piece of the Seal: a single instant that never passes, lightning held mid-fork, a tear held mid-fall. When it folded into your keeping everything around you was briefly, perfectly still. It is the piece the Second was made from, and it knows the way home. To the Fast it is the refusal of the saint who refused the next second.

*Granted by:* `moment_recover`, `q_moment_eternal` (main).

**The Too-Happy Road** (`binding_rumor_lore`)

Every traveler on the road was smiling, every one, and spoke warmly of a city ahead where nobody wants for anything, and not one of them could tell you its name. A hard question broke one smile for an instant, and something frightened looked out before the glamour closed over it again. It was enough to give you the city's shape, and the thread that stitches it: the Enchanter's piece of the Seal, in the Charmed City.

*Granted by:* `binding_discovery` (main).

**The Binding Thread** (`binding_recovered_lore`)

At the silent core of the Charmed City waited the Binding Thread, the Enchanter's piece of the Seal and its connective piece: the strand that lets the other five be held together. Once it was in your keeping, the pieces you did not yet hold felt nearer, and every piece to come settles easier for it. To the Fast it is the refusal of the saint who refused the final knot.

*Granted by:* `binding_recover`, `q_binding_thread` (main).

**The Engine Under the Hill** (`schema_rumor_lore`)

Put a hand to the rock in that country and you feel it: a vast, patient mechanism turning somewhere below, tended by no one, stopping for nothing, older than the kingdom that forgot it. You charted the beat of the buried works and where its access shaft must lie. It is the Eternal Engine, and the Tinker's piece of the Seal is at its heart.

*Granted by:* `schema_discovery` (main).

**The Schema Core** (`schema_recovered_lore`)

At the heart of the Eternal Engine the Schema Core turned on its spindle: the pattern the machine is forever building toward, order made to run itself, the Tinker's piece of the Seal. When you lifted it the Engine slowed for the first time in an age, and was content. To the Fast it is the refusal of the saint who refused to finish. In the hall, the breaking sphere had a place this one fits.

*Granted by:* `q_schema_core`, `schema_recover` (main).

**The Grave That Answers** (`deathless_rumor_lore`)

You spoke the small rite for the unburied dead, as any decent traveler might, and the grave answered: one word, in a voice like cold mud settling. 'Hollow.' The dead there are not silent, and they are not free. They speak of the Hollow, a door the living do not find by walking, where the Necromancer's piece of the Seal sleeps.

*Granted by:* `deathless_discovery` (main).

**The Deathless Covenant** (`deathless_recovered_lore`)

At the still heart of the Hollow lies the Deathless Covenant, the Necromancer's piece of the Seal: the promise that binds the dead to order rather than hunger. It settled into your keeping cold and certain, and the wardens there bowed their ruined heads. To the Fast it is the refusal of the saint who refused rest. The dead of the hall would want to see it home.

*Granted by:* `deathless_recover`, `q_deathless_covenant` (main).

### The Astrologer (7)

**In Another Hand** (`borrowed_language`)

The Register writes what is said in the hand of whoever says it. That is the rule. After a fight it fell open at a line spoken across the field, and the line was not in the speaker's hand: "It was not broken. It was opened." The hand was small, upright and patient, the hand of someone who writes a great deal and has never once been hurried. The words were spoken by one person and said by someone else.

*Granted by:* `i2_borrowed_words`, `ripple_borrowed_overheard` (Part I v1.0.4).

**As Read** (`as_read`)

When a seat falls to the Astrologer's reading, its officers carry envelopes of heavy paper, sealed in wax the blue of a clear night sky and addressed to no one. In the first you found there was a single card with two words: "As read." The hand was small, upright and patient. You knew it: the hand the Register uses for words that are not the speaker's own. 'Be it recorded,' the Register said, very quietly, 'that the hand... matches.'

*Granted by:* `chronicle_as_read`, `i8_as_read` (Part I v1.0.4).

**The Margin Note** (`the_margin_note`)

Through the counter-lens the sky he reads is not stars but script, line under line from one horizon to the other, and all of it bends around a blank no wider than a word: the place where you stand. On every side the lines have been written and struck through so often they are nearly black. As you watched, a line came up beside the blank in a small, upright, patient hand: "To whoever stands in my margin: you are welcome to it. It is the only room in the world I did not furnish."

*Granted by:* `chronicle_counter_lens` (Part II).

**The Offered Ending** (`the_offered_ending`)

A Keeper envoy found the party with a letter for the one who is not here, his eyes passing over you twice. In it Kassian Vor-Aleth offered an ending. Keep your door, your campus, its bell and its bread. Stop bringing the pieces home, live the same gentle year as many times as you like, and he will write around you. "It is a good ending. I have read worse for better people." You refused. 'As read,' said the envoy, in a voice not quite his own.

*Granted by:* `chronicle_envoy_returns`, `chronicle_offered_ending` (Part II).

**Not the Answer I Read** (`not_the_answer_i_read`)

You accepted his ending, and at the next new moon the envoy brought your answer back unopened, its seal unbroken. Tucked under the seal was a card in the small, upright, patient hand: "Not the answer I read. Interesting." There was never a deal. Of everything he has written, it is the only line he did not read before he wrote it.

*Granted by:* `chronicle_returned_unopened` (Part II).

**The Study** (`the_study`)

Up the stair behind the fallen seat's dais is his reading room, its shutters open on the sky, and in the dust by the table the shape of two feet where someone stood the night before Commencement. Kassian Vor-Aleth reads on the roof above it, and he spoke down through the shutters to the hole in the room where you stood. In his reading the Seal keeps magic in, and the world behind it is starving. He chose the deaths, and would again. The spell was for the sentence, not for her. He has not read where the seep stops.

*Granted by:* `chronicle_the_study` (Part III v1.0.1).

**Dossier: The Astrologer** (`dossier_astrologer_complete`)

Kassian Vor-Aleth, Who Read the Sky: the eighth archmage, a Chronomancer, master of the Keepers of the Broken Seal. He has no patrols. His forces are the weather, the corruption and the slow arithmetic of the sky. He does not bend time, and he will correct you on this: the sky writes the outcome of every event before it happens, and he has spent a long time learning the script. What the corruption takes, it also teaches. Three fallen seats have taught you what they knew of him.

*Granted by:* `q_dossier_astrologer` (main).

### The Seven Seats (24)

**Number Fifteen** (`number_fifteen`)

Wenna Aldric's list of the ways magical education fails has seventeen lines. Fourteen are struck through, sixteen and seventeen are written out in full, and fifteen is a number and nothing else. For eleven years nobody sat it. Every year the entrance examination is easier, and every year fewer pass it; she has been lowering the bar to keep the rooms full, and she did not want to write down why. The Register wrote it down, in her careful script.

*Granted by:* `wenna_fifteen_after_exams`, `wenna_fifteen_unite_open` (Wenna's arc).

**The Provost's Hour** (`the_provosts_hour`)

Walked through the edge, the founder of the Academy spent her hour correcting the frozen chalkboards in her school, every one, in order, though the chalk leaves no mark. Last she stood at the foot of the dais, below the Wenna Aldric of that afternoon with her mouth open on the next word, and the spell pointing past the place where you stood, at her. 'It was meant for me,' she said. She had never said it before. The Register wrote it one line below the line that stops.

*Granted by:* `wenna_inside` (Wenna's arc).

**The Sixty Pages** (`the_sixty_pages`)

Aurel Pendry's sixty pages, close-written in a shorthand nobody else reads, find three errors in Kassian's reading. One: he reads the sky as a text and himself as its reader, and never allowed for a reader standing inside the text. Two: he took his rate from the Fast's dispensation rolls, which have stood nearly empty since Wenna Aldric struck the clause, and that is fatal to his timetable. Three: he priced the opening in lives, once, and never priced the seep. Wenna's own numbers fall too.

*Granted by:* `aurel_pages_after_trials`, `aurel_pages_unite_open`, `aurel_shadow_pages_after_trials`, `aurel_shadow_pages_unite_open` (Aurel's arc v1.0.1).

**The Annotation** (`the_annotation`)

Walked through the edge, Aurel Pendry went straight to the spell in the ceremony hall, walked its whole length twice the way he reads a page, and spent most of his hour annotating it. His last line: whoever drafted this was rushed. Look where the line ends. It was never addressed to you, and if it ever finishes casting, it will miss.

*Granted by:* `aurel_inside` (Aurel's arc v1.0.1).

**The Ninth Ending** (`the_ninth_ending`)

Hess has watched eight endings happen and let every one of them, because she does not intervene. At Commencement she felt the ninth coming up through the floor, and knew that if she stayed in her chair she would have to decide whether to let it. She has never decided anything. So she walked out by the side door, and let it, and did not have to watch. She has told you, and nobody else. The land is louder this year, and she has not decided if that is good.

*Granted by:* `hess_arrival_unite_open`, `hess_arrival` (Hess's arc).

**Her Chair** (`the_witness_sits`)

Walked through the edge, Hess stopped in the side door she left by. On the dais two chairs stand empty, the Astrologer's and hers. She crossed the hall, climbed the dais and sat down in hers for the hour. 'I have watched eight endings happen,' she said, to the hall or to the land under it. 'I am willing to watch one be refused.'

*Granted by:* `hess_inside` (Hess's arc).

**What He Told the Storm** (`what_he_told_the_storm`)

Thirty years ago a storm went on for three days over a field, and Joren Kall stood in it and asked it what it wanted. It told him. Then he told it something he would tell nobody else for thirty years: it could say anything through him, for as long as it liked, as long as it said it in its own words. That was the only condition. Now the storm speaks in someone else's words. Borrowed language breaks the one thing he asked of it.

*Granted by:* `joren_shadow_told_after_trials`, `joren_shadow_told_unite_open`, `joren_told_after_trials`, `joren_told_unite_open` (Joren's arc).

**Where the Weather Stops** (`where_the_weather_stops`)

Inside the Second nothing moves, not even weather. The fire has nothing to spread into, the ice nothing left to hold, the storm nowhere to go, and the earth, which only ever wanted to stay, has exactly what it wants. Walked through the edge, Joren Kall heard one voice in his head for the first time in thirty years, and it was his. At the gate, where the wind starts again, he offered to ask the storm one question for you, in its own words.

*Granted by:* `joren_inside` (Joren's arc).

**Where He Is** (`storm_answer_where`)

Asked where he is, the storm answered through Joren Kall: high pressure over the place where the lines cross. It has not moved in a year. It is sitting on a hall with no roof. It says he is reading, and it says it the way you would say a man is drowning.

*Granted by:* `arc_joren_inside` (Joren's arc).

**Whether He Was Right** (`storm_answer_right`)

Asked whether he was right, the storm said yes at once, in its own words for once, the first thing you had heard it say that was not borrowed. Then the earth said something under it, slowly. Joren Kall listened to both, and translated only that the earth says it is still here. That is all it ever says. He has never known if it is an answer.

*Granted by:* `arc_joren_inside` (Joren's arc).

**The Blank That Moves** (`storm_answer_you`)

Asked about you, the storm told Joren Kall that there is one place in every reading it cannot read. A blank. It moves. It is always where you are.

*Granted by:* `arc_joren_inside` (Joren's arc).

**The Narrowing** (`the_narrowing`)

Cael Morn builds seven layers into every working because, Cael says, every year there is less to build with, and it takes more layers to hold the same weight: more than the last working, every year, everywhere. Cael noticed it long before anyone could name it. Now it has a name, the narrowing, and Kassian says it in his own sentences. Once a thing is named, Cael says, it is true.

*Granted by:* `namer_five_after_favors`, `namer_five_unite_open`, `namer_shadow_five_after_favors`, `namer_shadow_five_unite_open` (Cael's arc v1.0.1).

**The Seventh Layer** (`the_seventh_layer`)

Walked through the edge, Cael Morn went nowhere but the gatehouse and spent the hour on the gate. You counted six layers going down, each fitted to the last, and lost count at the seventh, because it does not look like anything. It looks like the gate. It fires once, Cael says, when it matters. Then, for the first time you have ever heard, they said: 'I'm finished.'

*Granted by:* `namer_inside` (Cael's arc v1.0.1).

**Whose Fault** (`whose_fault`)

Every time the sky re-reads itself, Ondria Vell's regulars die again: Dace in his rout, Sister Ivo righting her bowl in the famine, Old Pell a day short of home. Then it un-happens, and then it happens again. They have noticed. They sit at their tables facing the door, and they want to know whose fault it is. It is the third of her last orders, and it is her own.

*Granted by:* `conductor_fault_after_orders`, `conductor_fault_unite_open`, `conductor_shadow_fault_after_orders`, `conductor_shadow_fault_unite_open` (Ondria's arc).

**Twenty-Six** (`the_class_named`)

Walked through the edge, Ondria Vell went straight to the ceremony hall. She walked the line of the graduating class, twenty-six of them, mid-step, and said their names the way she says her regulars' at closing. At the back of the hall a man sits half-risen from his seat, about to call out to someone in the line. He has sat at the back of her bar for a year. She did not pour anything. Nothing in the Second is dead.

*Granted by:* `conductor_inside` (Ondria's arc).

**The Governor** (`the_governor`)

Bram Korro has forty years of figures, and every one goes the same way: fewer people every year can learn to cast at all. He measured it every way he knows. He measured the Seal too, when it was whole, and it reads like a governor, the thing that keeps an engine from running too fast, turned down a little more every year. What happens when you take the governor off, nobody has measured.

*Granted by:* `engineer_shadow_third_after_trials`, `engineer_shadow_third_unite_open`, `engineer_third_after_trials`, `engineer_third_unite_open` (Bram's arc v1.0.1).

**Page Forty-Four** (`page_forty_four`)

Walked through the edge, Bram Korro kept both hands in his pockets, touched nothing, and diagrammed everything: the spell in its line of white fire, the bell holding its note, the steam standing over the refectory. In the infirmary he watched the mending spell for a long while. Then he wrote one line, underlined it, and showed you: "it's tired. bring it something. see p.44."

*Granted by:* `engineer_inside` (Bram's arc v1.0.1).

**Dossier: The Scholar** (`dossier_wenna_complete`)

Wenna Aldric, Founder of the Academy, the Scholar, an Adept. She wrote the curriculum every wizard you have met was taught from, and founded the Aldric Academy because she had identified, with rigorous precision, the seventeen ways magical education was failing its students. She has fixed fourteen. At Commencement she was the Provost, and the voice that was naming you. Her forces fight like a syllabus. Three weaknesses are on file.

*Granted by:* `q_dossier_wenna` (main).

**Dossier: The Reviser** (`dossier_aurel_complete`)

Master Aurel Pendry, the Reviser, an Arcanist, head of the Annotated Circle. He does not cast spells so much as revise them, including yours. His tome is a workshop, with the spells of every school laid out on the bench in pieces, annotated in three languages and a shorthand he has never explained. He has been checking the Astrologer's figures for twenty years. Three weaknesses are on file.

*Granted by:* `q_dossier_aurel` (main).

**Dossier: The Witness** (`dossier_hess_complete`)

Hess, Who Does Not Intervene, the Witness, a Druid of the Living Compact. She sleeps where she falls, eats what is in front of her, and has not had a permanent address for forty years. The land does what she asks because what she asks is generally what the land was going to do anyway. She sat on the dais at Commencement, and left by the side door before the naming. Three weaknesses are on file.

*Granted by:* `q_dossier_hess` (main).

**Dossier: The Vessel** (`dossier_joren_complete`)

Joren Kall, Who Answered the Storm, the Vessel, an Elementalist of the Elemental Covenant. Caught in a field by a storm that had been building for three days, he stayed and asked it what it wanted, and it told him. He has been translating ever since. Fire wants to spread, ice to hold, storm to move, earth to stay. They reach no conclusion through him, but they reach it loudly. Three weaknesses are on file.

*Granted by:* `q_dossier_joren` (main).

**Dossier: The Namer** (`dossier_namer_complete`)

Cael Morn, of the Seventh Layer, the Namer, head of the Enchanter school. An Enchanter does not stop you from doing things; an Enchanter makes sure that whatever you do, the next thing you have to do is worse. Cael builds seven layers into every working. At conferences other wizards have suggested that four is sufficient. Cael attended, did not respond, and the papers were withdrawn. Three weaknesses are on file.

*Granted by:* `q_dossier_namer` (main).

**Dossier: The Conductor** (`dossier_conductor_complete`)

Ondria Vell, Hostess of the Long Table, the Conductor, head of the Necromancer school. She runs a bar, which is also a funeral home, depending on what you need. Most of her regulars are dead, and she finds that restful: they listen better and drink less. She has never lost a patient in either direction, and the dead do not leave her establishment without her knowing where they are going. Three weaknesses are on file.

*Granted by:* `q_dossier_conductor` (main).

**Dossier: The Engineer** (`dossier_engineer_complete`)

Master Bram Korro, the Engineer, head of the Tinker school and the Korro Workshop. He arrives everywhere with a small cart, three projects in various states of completion, and a notebook of diagrams that other wizards call concerning and engineers call not yet, but close. Half his devices work. The other half are research. A turret, he says, is just a question with a satisfying answer. Three weaknesses are on file.

*Granted by:* `q_dossier_engineer` (main).

### Companions (8)

**Long Time** (`wren_thesis_long_time`)

Wren Holloway washed out of three rooms at the Academy. Evocation bored her, and wards bored her, but in chronomantic theory she was wrong, and never got to find out why. Her thesis was on the examiner's desk the morning the sky tore, mid-grade, with a frozen quill two inches above her margin. It argued that a held moment is not stopped time. It is long time. She was marked wrong in a world that is currently one enormous held moment, and she wants her points.

*Granted by:* `cm_wren_1` (main).

**The Notebook** (`native_marginalia`)

Every year on the same night, since he was small, Miro Fletch has dreamed of a stranger and written the dreams down, in a notebook of fletcher's vellum wrapped twice in oilcloth. The stranger is you: things you did in readings that no longer exist, a name you honored on a grave the world no longer contains. You told him the truth, that the sky re-reads itself and something of him listens through. 'So the dreams are marginalia,' he said. 'I'm marginalia.'

*Granted by:* `cm_miro_1` (main).

**Entry Forty-One** (`petra_marginalia`)

Petra Quillane keeps a catalog of her own haunting: forty-one appearances of her handwriting in books she never touched, indexed by shelf, ink and apparent mood. Forty are corrections. The forty-first, in the frozen library wing, sits in a margin beside nothing at all: "Petra, when you find this, you are not losing your mind. You are keeping it in more than one place." Somewhere in the shuffle of readings, a Petra who knew wrote to a Petra who would not. She calls it good archiving.

*Granted by:* `cm_petra_1` (main).

**The Terms of Transfer** (`seraphine_terms_of_transfer`)

Before she was a clause, Seraphine Duskwell was a negotiator's protege, and she was traded across a table: good humor, a round of drinks, her apprenticeship for a shipping route. The men who traded her were not cruel, and that is what she wants understood. It does not take cruelty. It takes a contract nobody reads from the inside. So she audits everyone she works for. You passed.

*Granted by:* `cm_seraphine_1` (main).

**The Grove That Held** (`grove_that_held`)

Bram Thistlewade's grove is green and quiet inside a blight-line that stops like a tide against nothing. He used to think he held it, standing there and refusing. He did not. When he steps outside the ring the grove attends, its leaves angling after him, and when he steps back in it settles like a dog that has found its person. Asked properly, in the Druid way, the grove said it had never refused anything before. It refused because someone finally stayed to see whether it could.

*Granted by:* `cm_bram_1` (main).

**The Eighteenth Way** (`the_eighteenth_way`)

Sable Voss knows seventeen ways to end something before it knows she exists, and keeps the list current so she always knows exactly what she is choosing not to do. It stopped at seventeen because the eighteenth looked at her. Years later the beast came back, gray at the muzzle, and stopped at twenty paces, the distance of that day. Nothing moved for a full minute. Then it left the territory open to her, a hunting right granted between equals. Sable never hunts it. That was the entire point.

*Granted by:* `cm_sable_2` (main).

**The Warding Engine** (`warding_engine_bargain`)

In a ruin sits a warding engine of old make, seized mid-rotation and scarred by everyone who tried force. Fenna Boltwright sat down and watched it for an hour. Its fourth gear was not jammed. It was waiting: something upstream had promised it a signal that never came, and it had held its half of the bargain for two hundred years. One tap on the right contact kept the promise, and the engine turned over, wards blooming like frost in reverse.

*Granted by:* `cm_fenna_2` (main).

**Pre-Written Surveys** (`prewritten_surveys`)

Yara Ellswood cut a thousand crown survey marks before she quit. In her last season the surveys started coming back pre-written, the findings filled in before anyone walked the ground: groves marked blighted that she had stood in that morning, green as spring. The hand was not the king's. A survey that arrives before the surveyor is a lie with paperwork, and she does not sign lies. 'He was writing my forests before he'd read them.'

*Granted by:* `cm_yara_1` (main).

### The Schools (8)

**The Generalist's Tongue** (`second_tongue_adept`)

Adept work is the grammar under every other school's vocabulary, which is why nobody respects it and everybody uses it. It is the tongue the Academy's own cards are written in. The guild's understanding of it has reached fluency, and fluency stays, in every reading, whether or not you have ever cast in it yourself.

*Granted by:* `q_second_tongue_adept` (main).

**The Recorded Tongue** (`second_tongue_arcanist`)

The Arcanist working language was standardized before the Collapse and has not moved since, which is either rigor or rigor mortis. The guild's understanding of it has reached fluency, and fluency stays, in every reading, whether or not you have ever cast in it yourself.

*Granted by:* `q_second_tongue_arcanist` (main).

**The Stopped Tongue** (`second_tongue_chronomancer`)

Chronomantic notation marks tense on the verb and certainty on the noun, and its speakers find every other school's grammar unbearably vague. The guild's understanding of it has reached fluency, and fluency stays, in every reading, whether or not you have ever cast in it yourself.

*Granted by:* `q_second_tongue_chronomancer` (main).

**The Green Tongue** (`second_tongue_druid`)

The Druid idiom has no word for a thing that is not alive, which makes it useless for half of magic and indispensable for the other half. The guild's understanding of it has reached fluency, and fluency stays, in every reading, whether or not you have ever cast in it yourself.

*Granted by:* `q_second_tongue_druid` (main).

**The Unleashed Tongue** (`second_tongue_elementalist`)

Elementalism is not a language for describing fire. It is a language fire is willing to be addressed in. The guild's understanding of it has reached fluency, and fluency stays, in every reading, whether or not you have ever cast in it yourself.

*Granted by:* `q_second_tongue_elementalist` (main).

**The Borrowed Tongue** (`second_tongue_enchanter`)

Enchantment's idiom is built to be overheard and misunderstood in a specific direction. Fluency is knowing which direction. The guild's understanding of it has reached fluency, and fluency stays, in every reading, whether or not you have ever cast in it yourself.

*Granted by:* `q_second_tongue_enchanter` (main).

**The Last Tongue** (`second_tongue_necromancer`)

Necromancy's working language is almost entirely in the past tense. Fluency means learning to hear the tense as a courtesy rather than a limitation. The guild's understanding of it has reached fluency, and fluency stays, in every reading, whether or not you have ever cast in it yourself.

*Granted by:* `q_second_tongue_necromancer` (main).

**The Charter Tongue** (`second_tongue_tinker`)

Tinker shorthand is a contract notation that grew into a spell notation, and it is the only school whose idiom is legally binding. The guild's understanding of it has reached fluency, and fluency stays, in every reading, whether or not you have ever cast in it yourself.

*Granted by:* `q_second_tongue_tinker` (main).

### The Convergence (8)

**The Gathering** (`the_convergence`)

On the night of the Convergence the hall is full again. The families sit in the rows. The twenty-six stand along the wall in borrowed robes, with a gap where you stood. The Keepers are stopped mid-step in the east doors. Among all of it, moving and keeping quiet, is everyone you brought through the edge. The Astrologer's chair is empty, as it was at the naming. Above the lectern the ink of the next letter still stands in the air: the one thing in the hall that is yours, and what he is coming to finish.

*Granted by:* `fin_gathering` (the finale).

**The East Doors** (`the_east_doors`)

You are the door. At the Convergence you stood in the east doors and opened, and the edge went out of you all the way around the Anchorhold at once. Through the doors stood this hall as the running world kept it: no roof, grass between the stones, rain on the empty dais, a lamp lit in a high window. Where the two floors met, the rain stopped in the air. Then everything in the hall that is his began to move. The Keepers finished their step, and the spell finished its flight toward the lectern.

*Granted by:* `fin_fracture` (the finale).

**Not As Read** (`not_as_read`)

Beaten, Kassian Vor-Aleth went up the steps of the dais slowly, the way a man goes up to bed, and sat down in his own chair, and the Second took him the way it took the afternoon: a man with ink on one finger, looking at the lectern. The Astrologer's chair is not empty anymore. The Register began to record it, stopped, and for a long moment did not go on. Then, in its own hand, very small: "Not as read."

*Granted by:* `fin_reckoning_won` (the finale).

**Restoration** (`the_rebinding`)

The breach closed the way a wound closes, from the edges in, and the last sound from the other side went with it. In the running world the wounds stopped leaking, the blight died back, and the things that came up through the seep went quiet, or went home. A child who lit a candle last winter with nobody to teach her tried again, and could not. The Fast will say the fast has been kept. Wenna Aldric's entrance examination will go on getting easier. You have bet the world that someone will be there to take the lamp.

*Granted by:* `fin_aftermath_restoration` (the finale).

**Dominion** (`the_harnessing`)

The breach did not close. It stays open the width of a hand, and it is yours: when you want it to come, it comes, and when you want it to stop, it stops. Mostly. In the running world the leaks became wells. Children light candles nobody taught them to light, the schools fill, and the Fast rings its bells for the dead and does not stop. Things still come up through the seep, and nobody has read where it stops. Now it is your hand that has to.

*Granted by:* `fin_aftermath_harness` (the finale).

**Synthesis** (`the_membrane`)

You did not close the breach, and you did not keep it. You changed it. Piece by piece, with the other hand writing beside yours, you set the Seal back into the glass as a weave: six refusals with room between them, a membrane the world can breathe through that still holds back the flood. Magic comes back slowly, as much as the world can hold. The seep still comes in by measures, and something on the far side of it is paying attention. Nobody can read where any of it goes.

*Granted by:* `fin_aftermath_synthesis` (the finale).

**The Seventh Light** (`the_seventh_light`)

On Restoration the glass took the pieces and held, and asked for one thing more. The Seal was never only six refusals: when it was forged a seventh school gave itself to keep it, and the land counted seven. The glass needed someone to stay in it and hold the places that would otherwise come apart, and someone stayed. The Register's voice was not steady when it recorded that the glass holds, and who holds it.

*Granted by:* `fin_anchor` (the finale).

**The Conferral** (`the_conferral_completed`)

The naming that stopped at Commencement is done. The name is yours, of the guild: not a school. Any faculty in the world could have named you into a school, and some did; the other half was never theirs to give. The Examiner kept her word at last and told you what she thinks. Then the Register finished a sentence, its first since the afternoon: "that the candidate was named." It read the sentence over to itself twice before it turned the page.

*Granted by:* `fin_conferral` (the finale); `q_unfinished_sentence` (the prologue v1.1.1).

## C7: the codex in the engine

Specified in full in `docs/story_wiring_v1.md` (C7); in short:

- `Scripts/Data/FeatureBuilders/LoreCodex.cs` (new): `LoreEntry`, `LoreFile` and the static `LoreCodex` with `Get(id)`, `Group(unlocked, out uncatalogued)` and `ClearCache()`. It reads every `.json` in `Data/Lore` in ordinal name order, with `QuestLoader`'s JSON options, and keeps the first entry for a repeated id.
- `patches/quest_log_codex.patch`: `BuildLoreInto` keeps its empty stub, raises `lore.first_entry`, then draws subjects and entries through two new helpers, `AddLoreCategory` and `AddLoreEntry`. Nothing else in the file changes.
- `patches/barks_append_lore.json`: append its one object to the `barks` array in `Data/Register/barks.json`.
- It drops `QuestLoader`'s existence check on a globalized `res://` path, which Godot documents as not working in an exported project. The same check in `QuestLoader`, `UnitRegistry` and `ItemDatabase` is fixed by `export_loader_fix.patch` (the wiring doc, found item 9).

## Quest-log fixes (W7-7, W7-8)

`patches/campus_quest_objectives.patch`, the first objective of five quests:

- `q_relight_refectory`: "Find the relight the refectory" becomes "Clear the frost from the hall".
- `q_ring_the_bell`: "Find the ring the half-rung bell" becomes "Climb the silent stair".
- `q_hold_the_mending`: "Find the hold the mending" becomes "Study the standing spell".
- `q_the_counter_reading`: "Find the the counter-reading" becomes "Unshutter the dome".
- `q_raise_the_wards`: "Find the raise the threshold wards" becomes "Trace the breaking, stroke by stroke".

`patches/incidental_leave_a_mark.patch`, `q_leave_a_mark`'s summary becomes: "Most of what you do in a reading is struck through when it closes. Leave something behind that the world keeps, in three places."

Both patches change those strings and nothing else (the build compares the files before and after, key by key).

## The gatehouse point releases (W7-9)

Each sentence, before and after. The packages are otherwise byte-for-byte the same, and every simulation and fault test of the story packages still passes on them.

**W4, the second angle, closing line**

> Before: The glass lets you go. Out at the gatehouse the broken wards go on breaking their half-second, over and over, and now you know whose sigils they are.
>
> After: The glass lets you go. Out at the gatehouse the arch stands where it always has, and now you know whose hand turned its sigils.

**W4, the second angle, choice "Go out to the gatehouse."**

> Before: You stand under the arch for a long time and look at the shattered sigils. Read in reverse, they make sense. They always did. Under your arm the Register writes down whose hand turned them, and underlines it, once.
>
> After: You stand under the arch for a long time. Read in reverse, the breaking always made sense. Under your arm the Register writes down whose hand turned the sigils, and underlines it, once.

**Aurel, the hour inside, choice "Thank him."**

> Before: ...On the way out he stops at the gatehouse, where the broken wards are still breaking, and watches them for a long time without taking out his pen.
>
> After: ...On the way out he stops under the gatehouse arch, where the wards were broken from inside, and looks at it for a long time without taking out his pen.

**Aurel, shadow penance, choice "'Then stand there.'"**

> Before: He nods. On the way out he stops at the gatehouse, where the wards he broke are still breaking, and stands with them until you call him...
>
> After: He nods. On the way out he stops under the gatehouse arch, where he broke the wards, and stands there until you call him...

**Aurel, shadow treachery, choice "Walk him out."**

> Before: You walk him out. At the gatehouse the broken wards are still breaking, and he does not look at them. (He knows them by heart.)
>
> After: You walk him out. Under the gatehouse arch, where he broke the wards, he does not look up. (He knows them by heart.)

**Cael, the hour inside, first paragraph**

> Before: ...They stop at the gatehouse, where the broken wards are still breaking, the same half-second of shattering over and over, and they watch it the way they watched you at first...
>
> After: ...They stop at the gatehouse, under the arch where the wards were broken from inside, and they study it the way they watched you at first...

## Not written, on purpose (W7-10)

- **The dossier counter-reading lines** (outline II-6, "optional and cheap"): four lines per dossier, voiced by the observatory, once C5 defines what a dossier tier is.
- **The Remembrancer's Hall anchoring scene:** the room, its name and its cost ship in Part II; asking one companion to stay needs a choice per companion present, which `NarrativeEncounterData` cannot express, and the carry-over across `BeginNewCycle` is C2's last item.
- **Later notes on old entries:** an entry is what was learned when it was granted. A second paragraph that appears once more is known (the hand in In Another Hand, named later) would need flag-gated text and a loader that reads flags. Not needed yet.

## Checked

- Coverage: every lore id granted by `main`'s data (53 ids, from choices, quest rewards, negotiation clauses and the ids `CampusLandmarkData.cs` sets in code) and by every story package (63 more) has exactly one entry; no entry is granted nowhere; every required id (6) is granted somewhere.
- Copy: ASCII only, no em or en dash, no spaced hyphen or double space, American spelling, no clocks, no "tithe", no liturgical loanwords, no "reset" or "time travel", nothing chosen; titles unique; bodies 20 to 110 words, static, ending a sentence; no they/them/their in the 10 entries where the traitor is present; starving and narrowing only as someone's reading or words.
- The C#: a lexer that accepts all 465 files on `main` accepts the loader and the patched `QuestLogView`; every API the new code uses is already used on `main`; the patch reads only fields the loader declares; no class name collides; the patch applies to `main` and reproduces the block swap exactly.
- The bark: no key collision with `main` or any package; an explain bark with a note; its raise site is in the patch.
- The quest patches apply to `main` and change only the six strings.
- `_build/simulate_lore.py` mirrors `LoreCodex.Group` and the patched renderer over the shipped JSON: a save on `main`, a full story save, repeats, an unknown id, an empty save, a save with no `Data/Lore`, and a subject the data does not list.
- `_build/negtest_lore.py` plants 27 faults (a missing entry, an orphan, a token, a clock, a pronoun for the traitor, an unframed claim, a bad subject, a repeated title, a short body, an extra key, British spelling, a dash, a bark without a note, a colliding key, a wrong objective, an unclosed brace, a renamed API, a missing field, a dropped raise, and more); the build names every one.
- The point releases: all twelve story packages rebuild byte for byte; the six story simulations and the W4, Aurel, Cael and finale fault tests pass on the new set.

**Not verified:** nothing has been compiled or run in Godot.

## Appendix: the numbers

| Subject | Entries |
|---|---|
| The Sundering | 13 |
| The Anchorhold | 13 |
| The Running World | 14 |
| The Fast | 5 |
| The Seal | 16 |
| The Astrologer | 7 |
| The Seven Seats | 24 |
| Companions | 8 |
| The Schools | 8 |
| The Convergence | 8 |
| **Total** | **116** |

| Bucket | Words |
|---|---|
| Entries for the story's ids (63) | 5,176 |
| Entries for main's ids (53) | 3,567 |
| The bark | 55 |
| **Total** | **8,798** |

| Package file | What |
|---|---|
| `Data/Lore/chronicle_lore.json` | 63 entries for the story packages' ids |
| `Data/Lore/world_lore.json` | 53 entries for main's ids |
| `Scripts/Data/FeatureBuilders/LoreCodex.cs` | the loader (new file) |
| `patches/quest_log_codex.patch` | the Hall's renderer, in `QuestLogView.cs` |
| `patches/barks_append_lore.json` | the `lore.first_entry` bark |
| `patches/campus_quest_objectives.patch` | five objectives (W7-7) |
| `patches/incidental_leave_a_mark.patch` | one summary (W7-8) |

