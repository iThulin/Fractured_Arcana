# Main Story Outline v1

**Status:** Draft, 2026-10-12. **Ruled the same day (Magos):** R1 Liberation, R2 Collateral, R3 fixed per save, R17 Wenna Aldric is the Provost. Proposals still marked *(Rn)* take the recommended answer in §11 until ruled. Checked against `main` at `ba8a0bb`.

**Reads with:** `docs/canon_sheet_v1.md` (story canon with every ruling applied; it wins over this outline on facts), `docs/narrative_frame_intro_finale_v1.md` (the canon this schedules), `docs/narrative_frame_addendum_r7_register.md`, `docs/quest_system_narrative_spec_v1.md`, `docs/quest_hooks_compendium_v1.md`, `docs/convergence_finale_spec_v1.md`, `docs/field_party_addendum_a1_wizard_leads.md`.

**Purpose:** one ordered list of every main-story event from new game to credits. Each event lists its trigger, its persistence layer, where it is delivered, what must be written and what must be wired. This document does not replace the narrative frame. It puts the frame on a schedule.

---

## Synopsis (the whole main story in one paragraph)

You are a candidate at Commencement. Wenna Aldric, the Academy's founder and its Provost, is halfway through naming you into a discipline when the wards break from inside. One of the archmagi on the dais has opened the hall to Kassian Vor-Aleth's Keepers. The magisphere shatters and the Seal fragments scatter across the world. The traitor's spell is meant for the Provost, and you are standing between them; as it reaches you, the second stops. A version of Kassian who read the sky differently has hidden one instant where Kassian cannot read it, and you are standing in it, unnamed. You wake inside the Long Second, the only person who moves on a frozen campus and the only door into it. Beyond its edge, the running world believes you died, and Wenna knows a student took the spell that was hers. Across lost and perfected timelines you bring the fragments home, and each one replays the Sundering from a new angle. You start reading Kassian's sky back. He notices the blank in his margin and offers you a gentle eternity if you will stop. In the fallen university, in the timeline where you died, you hear his reason: the Seal was starving the world's magic, the schools were dying slowly behind it, and he broke it to let magic live, knowing what it would cost. Some of the archmagi think he is right. When every seat in one timeline is answered, the Conjunction becomes the Convergence. The Anchorhold opens its door, the Sundering plays again in the same hall with the roles mirrored, and Kassian walks into the only room he cannot read. Whatever path you take, the sentence Wenna began finally finishes.

---

## 0. The counterarguments this has to survive

1. **A roguelite loop eats authored story.** Players replay timelines. Anything that replays gets skipped by the third time, and anything order-dependent breaks, because fragments and seats arrive in any order. **Answer:** the main story is an Eternal chronicle. Its beats fire once per save and are keyed to permanent milestones (fragments brought home, declarations, timelines lived), never to a specific fragment or seat. What does replay (archmage arcs) compresses through dossier tiers and remembrance flags, as the quest spec already rules.
2. **The antagonist is absent.** Today Kassian is a dossier and a final boss. A player fights two or three timelines of his corruption without hearing him speak. **Answer:** seven Kassian touchpoints, six of them cheap (§2.3).
3. **Story must never block the win.** The Convergence gate stays "every seat answered in one timeline". Chronicle beats change what the finale says; none is a prerequisite. A strong player who reaches the finale early gets a thinner story, not a locked door.
4. **Volume.** The full outline is roughly 27,000 words of copy (§12.3). That fits a vacation if Claude drafts and you edit. It does not fit if every beat also needs a new system, so §12 splits the work: about 85% lands as data in schemas that already load.

Confidence: high on 1 and 3; moderate on the volume estimate.

---

## 1. Shape

### 1.1 Three threads

| Thread | The question the player carries | Answered by |
|---|---|---|
| **A. The Sundering** | What happened at Commencement, and who was the spell for? | The prologue, the six angles (§9.3), the co-conspirator's arc end (III-3), Wenna's arc, the finale's mirror beat |
| **B. Kassian** | Who is he, what did he read, why did he break the seal? | Borrowed language, the empty chair, "As read.", the margin note in the sky, the Deal, his study at the fallen seat, the Reckoning |
| **C. The unfinished sentence** | What am I? | The stated intention, the declarations, the Erratum's second message, the Remembrancer's Hall, the Examiner's nod, the conferral |

### 1.2 Six parts

| Part | Name | Opens when | Usually lands in |
|---|---|---|---|
| Prologue | **Commencement** | New game | The first twenty minutes |
| I | **The Running World** | Prologue ends | Timeline I |
| II | **The Counter-Reading** | The first unmaking, or the second angle seen, whichever comes first | Timeline II |
| III | **The Fallen Seat** | The fourth angle seen, or any timeline reaches five answered seats, or Timeline III begins | Timelines II to III |
| Finale | **The Convergence** | Every seat answered in one timeline (existing gate, unchanged) | Timelines II to III |
| Epilogue | **The Conferral** | The Convergence won | The end |

Parts are Eternal flags (`chronicle_part_1` to `chronicle_part_3`). Opening a part plays its opening beat and makes its beats eligible. It never cancels an earlier beat that has not fired yet; those stay eligible.

The OR-gates are deliberate. A player who never unmakes (Continue chains) still reaches Part II through fragments, and a player racing seats still reaches Part III before the finale.

### 1.3 Two layers (the existing law, unchanged)

- **Chronicle beats:** Eternal, once per save, stored as `MetaNarrativeFlags`.
- **Arcs and first-contact lines:** Timeline layer. They replay each reading, compressed by dossier tier (quest spec §4b) and remembrance flags (§5b).

---

## 2. Canon this outline assumes

### 2.1 Backstory, in order

1. **The Collapse**, centuries ago: the Outer Void broke through once *(R5)*. Six archmages forged the Sixfold Seal to end it. Region texts that say "pre-Collapse" stay true. In Kassian's telling (R1), the Collapse was also the last time magic ran free.
2. The Seal has been failing for decades. Its fragments were housed in the magisphere at the seat of the university (frame R4).
3. **What Kassian read (R1, ruled: Liberation).** The Seal does not only hold the Void out. It holds magic in, and the world behind it has been starving slowly ever since. The eight schools are how a starving world rations what is left; each generation, fewer students can learn at all. In every passage where the Seal holds, the last wizard dies within a few lifetimes and magic ends. In the passage where it breaks, many people die, the Void seeps through, and magic lives. He chose the deaths. That is the whole of his "preferable to the alternative".
4. A version of him who read the same passage and could not accept the price, **the Erratum**, wrote an anchor contingency into the seat of the university and chose its instant: the naming at Commencement (frame R1).
5. The night before, Kassian showed the co-conspirator the passage. Their task: open the wards from inside, and silence the voice that names new wizards, so the schools stop renewing themselves and the old order ends with the Seal. The target was **the Provost**.
6. **Commencement.** Kassian's chair on the dais was empty *(R7)*. The co-conspirator, seated nearest the sphere, had opened the wards from inside that morning. The Provost, **Wenna Aldric** (R17, ruled), began the conferral.
7. **The Sundering.** The sphere shattered and the fragments scattered as shrapnel, each one leaking its school's magic into the world (shard spec §2). The co-conspirator cast at Wenna, mid-sentence. The candidate had just stepped forward into the conferral, between them **(R2, ruled: Collateral)**. The spell was rushed. The Long Second froze it half-cast, an arm's length from you and never meant for you.
8. In the running world the Sundering finished. The spell struck the candidate instead of the Provost. The seat fell, most of the graduating class died, and the archmagi who survived, Wenna among them, went home to their seats. **The world believes no candidate survived, and Wenna knows a student died in her place.**
9. Each reading begins at the first new moon after the Sundering. The Grand Conjunction falls on Commencement's anniversary *(R6)*. "Year N" means the Nth year after the Sundering.
10. The Anchorhold's door opens in a different place each reading. The code already re-sites the home each timeline (`CycleInitializer`); the fiction is that this is why he cannot find it.

### 2.2 Cast

| Who | Role | Status |
|---|---|---|
| **The player** | `WizardName` from founding. Undeclared (frame R6). Copy addresses them in the second person and never genders them. | canon |
| **The Register** | Narrator. Its first entry is the stated intention, written in the margin. | canon (R7 addendum) |
| **The Examiner** | Referee of your Trial, frozen mid-nod in the ceremony hall. She keeps her opinion until the board has had theirs. | canon (frame Beat 1, compendium 3.4) |
| **The Provost** | Wenna Aldric. Speaks the conferral, stops mid-sentence, and survives in the running world because the spell meant for her hit you. | ruled (R17) |
| **The Erratum** | The divergent Kassian. Speaks at Beat 4 and once more at the Moment Eternal. | canon, plus *R8* |
| **Kassian Vor-Aleth** | The Astrologer; leads the Keepers of the Broken Seal. | canon |
| **The co-conspirator** | One of the resolvable archmagi, fixed per save. | canon, plus *R3* |
| **The seven seats** | Wenna Aldric (Adept), Aurel Pendry (Arcanist), Hess (Druid), Joren Kall (Elementalist), Cael Morn (Enchanter), Ondria Vell, the Conductor (Necromancer), Bram Korro (Tinker) | canon (`Data/Archmagi`) |
| **The Keepers** | Kassian's forces. They speak in borrowed language. | canon |
| **21 companions** | Built arcs, three stages each. | canon (`Data/Companions`) |

**Name fixes owed:**
- A comment in `NewGameScreen.cs` calls the Conductor "Maren Gravesong". The archmage JSON and the founding screen both say Ondria Vell, and Maren Gravesong is a companion. The comment is wrong; fix it.
- Two Brams: Bram Korro (archmage) and Bram Thistlewade (companion). Rename the companion *(R16)*.

### 2.3 Kassian's seven touchpoints (thread B)

| # | Beat | Part | Cost |
|---|---|---|---|
| 1 | Borrowed language (systemic, every timeline) | I onward | barks and Keeper lines |
| 2 | The empty chair | Prologue, angle 1 | one line in each |
| 3 | "As read." (first seat lost to corruption) | I | one encounter |
| 4 | A margin note written into the sky | II | one encounter |
| 5 | The Offered Ending (the Deal) | II | one encounter and two lines (compendium 2.8) |
| 6 | His voice in the fallen seat: he talks to the blank where you stand and makes the case for Liberation | III | one encounter; the motive reveal |
| 7 | The Reckoning | Finale | already specced |

He never appears in person before the finale *(R11)*. Every touchpoint before it is text he wrote, a voice in a room, or a line in the sky. That is cheaper than a mid-game boss, and it is the point: he cannot see you, so he can only address the space where you are.

### 2.4 Liberation has to stay arguable (consequence of R1)

**The risk:** if the game confirms that Kassian is right, Restoration becomes the wrong ending and he becomes a misunderstood hero. That breaks `convergence.docx` principle 1 ("no correct answer"). So the starvation is **his reading**, never the narrator's fact. The Register never confirms it, and the evidence runs both ways through characters who already exist.

| For his reading | Against it |
|---|---|
| **Wenna's number fifteen.** The failure on her desk she has avoided for eleven years: every year, fewer students can learn magic at all. Her list of the ways magical education fails is a list of starvation symptoms she never named. | **Aurel's sixty pages.** His canon `postUniteDialogue` says Kassian's timeline mathematics has three fundamental errors. United, he hands you the document; the errors are real, and they may or may not touch the conclusion. |
| **The leaks.** Near every shard zone, magic stirs: wild talents, new phenomena, the world answering the open wound. | **The blight and the severed land.** The same leak poisons ground, and Hess has watched the land change under his hand. The Void seeps; nobody has read where the seep stops. |
| **His Keepers' name.** Keepers of the *Broken* Seal: they keep it broken on purpose. | **The deaths.** He counts them as a price. The Conductor's dead count them as people, and they have started asking whose fault it was. |

**The three paths become answers to him:** Restoration says he was wrong, or the price was too high. Dominion says he was right, and takes the power he freed. Synthesis says both halves were true, and makes the Seal a membrane that lets magic breathe without the flood. Each path's Reckoning lines judge him differently (§7).

---

## 3. Prologue: Commencement

One scripted flow, once per save. Frame §3 holds the canonical lines; this section adds triggers, delivery and the A1 change.

**Written 2026-10-13:** `docs/prologue_script_v1.md` holds the final text, the two fights and the director spec, and supersedes the beat details below where they differ.

#### P1 · The Trial
- **Layer / trigger:** Eternal, once. New game, immediately after founding.
- **What happens:** Your final examination is a refereed duel in the ceremony hall against the Examiner. You hold the Adept deck. Before it starts, she asks the stated-intention question (R7b): you name one of the eight schools or decline to say, and the Register writes your answer in the margin. The fight teaches draw, mana, movement and one reaction. The existing Register explain barks (`combat.basics.hand`, `combat.basics.halves`, `combat.basics.move`, `combat.reflex_window`, `combat.tile_intent`) fire here as onboarding. On a clean win she gives her "Adequate" line and the line about keeping her opinion.
- **Delivery:** scripted combat on a small grid, plus panels before and after.
- **Write:** the Examiner unit and encounter; four panels; the intention prompt with a one-line description of each school in her voice.
- **Wire:** C4 (intro director); `EternalLedger.StatedIntention` (R7b).

#### P2 · Commencement
- **Layer / trigger:** Eternal, once. Follows P1.
- **What happens:** Under a minute. The archmagi sit on the dais with the magisphere behind them. The co-conspirator sits nearest the sphere, honored. One chair stands empty and nobody looks at it *(R7)*. The Provost speaks the conferral line. The Register begins writing your name.
- **Delivery:** two or three panels.
- **Write:** the dais description (seat order generated from data), the Provost line (canon, unchanged: "Six" is liturgy, *R18*), the Register's first line, which trails off.
- **Wire:** C4.

#### P3 · The Sundering
- **Layer / trigger:** Eternal, once. Follows P2.
- **What happens:** The wards break from inside. The co-conspirator rises and speaks their `introBetrayalLine` (data, one per archmage, with the canon fallback). Keepers pour in. Wenna does not stop speaking the conferral, and the player defends her for three rounds while the enemy count escalates past absurdity. In the final frame the co-conspirator, one palm on the breaking sphere, casts at Wenna to stop the sentence. You are standing in front of her. The spell is fast and ugly.
- **Delivery:** scripted combat (`protect` objective with the Provost as the ward, already built in the O-track) with no defeat state; any outcome continues.
- **Write:** the encounter roster and the panel at the cast.
- **Wire:** C4 (forced end at round 3 and no-defeat flag); C3 (`introBetrayalLine` field).

#### P4 · The Long Second
- **Layer / trigger:** Eternal, once. Follows P3.
- **What happens:** Mid-deathblow, everything stops. The spell hangs half-cast an arm's length from you, aimed past you at the Provost. The co-conspirator is frozen mid-stride with one palm on the sphere, which is caught mid-break, and dust hangs in the light. The Erratum speaks (canon speech, frame Beat 4). The Register's line has stopped on your name, with your stated intention sitting in the margin.
- **Delivery:** panels only.
- **Write:** one framing panel and one Register line. The speech already exists.
- **Wire:** C4.

#### P5 · Waking into the Anchorhold
- **Layer / trigger:** Eternal, once. Follows P4.
- **What happens:** You walk out of the hall onto the campus. The landmarks show their frozen states: steam over the refectory, the bell's held note, the mending spell still running, the observatory dark, the gatehouse replaying its half-second of shattering, books hanging in the air of the library wing. The Register introduces itself. The quest log opens with **The Unfinished Sentence** (new, §10), **The Academy Wakes** (exists) and **Restore the Sixfold Seal** (exists). The gatehouse opens onto the bastion, the Academy's old walking hall (the Bastion Errant). Under A1 you leave with it; you do not settle in as an administrator. Inside its walls the reading cannot find you; beyond them it can *(R15)*.
- **Delivery:** campus host with panels; the existing `campus.visit` bark.
- **Write:** three panels and two Register lines; the Ceremony Hall landmark's starting state (C2).
- **Wire:** C2 and C4.

#### P6 · Legible
- **Layer / trigger:** Eternal, once. The first sortie, as the Wizard's Party crosses the edge.
- **What happens:** One beat of sensation: the world notices you. The first field encounter is gentle and points at Part I's opening hooks (I-1, and the first fragment rumor).
- **Delivery:** one panel and one Register line.
- **Write:** both.
- **Wire:** C1 (`on_sortie_start`, first).

---

## 4. Part I: The Running World

**Goal:** the player learns what the world became, meets Kassian through his works, is named for the first time, meets the traitor alive in the world, and brings the first fragment home.

#### I-1 · News of the Fall
- **Layer / trigger:** Eternal, once. The first time the Wizard's Party stands in a settlement or opens an audience.
- **What happens:** You hear the running world's account of Commencement. The seat fell, the graduating class died, and the archmagi who lived went home. Nobody speaks of a survivor. Whoever you talk to assumes you are a mourner. One account is a sermon: an almoner of the Fast preaching that Commencement was a feast and the Sundering its bill (`docs/canon_sheet_v1.md` §3.6). This sets the premise: the world thinks you are dead.
- **Write:** one city-event encounter. **Wire:** C1 (`on_settlement_enter`).

#### I-2 · Borrowed Words
- **Layer / trigger:** Eternal, once. The first combat against a Keepers unit or a corrupted faction.
- **What happens:** A Keeper speaks one of Kassian's lines word for word. The Register notes that the phrasing is not theirs. Lore entry: `borrowed_language`. After this, borrowed language is systemic (Keeper and corrupted-unit barks in every timeline).
- **Write:** five Keeper barks in Kassian's diction, one Register line, one lore entry. **Wire:** a new bark trigger key.

#### I-3 · The Survivor (each seat's first contact)
- **Layer / trigger:** Timeline layer, replays each reading. The first time an archmage's disposition leaves Unknown in this timeline (`ShiftSentiment` already makes that transition, so it is one hook site).
- **What happens:** Every archmage was on the dais and saw the candidate die. Their first line to you says so, in their own voice. Wenna's is the heaviest: the spell was hers, and you took it. She does not thank you; she corrects the tense of your greeting, and her arc (§9.1) is the debt she will not name. From dossier tier 1 onward the Register adds that they do not remember meeting you before, and you do.
- **Write:** seven first-contact lines plus seven remembrance variants. **Wire:** C3 (`firstContactLine` field).

#### I-4 · The One Nearest the Sphere
- **Layer / trigger:** Timeline layer, with an Eternal chronicle entry the first time. First contact with the co-conspirator.
- **What happens:** They watched you die. Their spell killed you; it was meant for someone else. Seeing you alive is the one thing their reading did not prepare them for, and their reaction is guilt or contempt depending on who they are. They try to end the meeting. Their resolution arc opens in its shadow variant (§9.2).
- **Write:** one template scene with a per-archmage line that calls back to their `introBetrayalLine`. **Wire:** C1 and C3.

#### I-5 · As Intended (the first declaration)
- **Layer / trigger:** Eternal. The first declaration in the Grand Hall.
- **What happens:** The conferral finishes for the first time (built in `DeclarationService`), followed by the stated-intention callback (R7b): it matches, it differs, or the intended school's faculty was lost this timeline.
- **Write:** the callback lines (three shapes; per-school variants are optional). **Wire:** the R7b build.

#### I-6 · Shrapnel
- **Layer / trigger:** Eternal, once. The first shard zone surveyed or entered.
- **What happens:** The Register explains that each fragment is a piece of the Sundering, the zone is the wound, and the leak is its school.
- **Write:** one Register line and one lore entry. **Wire:** a bark trigger key.

#### I-7 · The First Angle
- **Layer / trigger:** Eternal. The first fragment brought home.
- **What happens:** You return the fragment to its place in the sphere, frozen mid-break in the Ceremony Hall. The hall replays the instant from the fragment's position: angle 1 (§9.3). The breaking sphere is also the Seal Chamber that `convergence.docx` §3 asks for, so one room serves both.
- **Write:** angle 1, plus that fragment's frame paragraph. **Wire:** C2 (hall beats gated on the count of fragments home).

#### I-8 · As Read
- **Layer / trigger:** Eternal, once. The first seat lost to corruption, in any timeline.
- **What happens:** Among the corrupted archmage's forces you find a sealed note with two words in Kassian's hand: "As read." This is the first time you see his handwriting. It also reveals an Astrologer dossier hint.
- **Write:** one encounter. **Wire:** C1 (`on_disposition_change` to Corrupted, first).

#### I-9 · The Examiner, first report
- **Layer / trigger:** Eternal. After the first fragment comes home.
- **What happens:** You stand where the Trial happened and report. The quest logs it as "reported". One detail of her frozen nod has advanced (compendium 3.4).
- **Write:** one landmark beat. **Wire:** C2.

#### I-10 · The Sky Re-reads Itself
- **Layer / trigger:** Eternal, once. The first unmaking (Bank or defeat).
- **What happens:** The anchor reels you back. From the Anchorhold's edge you watch the timeline close like water. The Register gives its first new reading (R2; the bark key `cycle.first_unmaking` already exists), and the Unfinished Business archive appears in the log. If the player chooses Continue at the first Conjunction instead, a short "the world hardens" beat plays, and this beat waits for the first real unmaking.
- **Write:** one scene and the new-reading summary format. **Wire:** C1 (`on_new_reading`, first).

#### I-11 · Strangers
- **Layer / trigger:** Eternal, once. In Timeline II, the first time you meet a companion you recruited in an earlier timeline.
- **What happens:** They do not know you. The Register: they were in the timeline; you were in the margin.
- **Write:** one generic beat with a companion-name token. **Wire:** C1 (companion recruit while a `remember_*` flag for them exists).

---

## 5. Part II: The Counter-Reading

**Goal:** you start reading Kassian back, he notices the blank in his margin, he offers his deal, and the Erratum returns.

#### II-0 · Part opens
- One Register line: a second reading, and the minutes now run to two volumes.

#### II-1 · The Counter-Lens
- **Layer / trigger:** Eternal, once. On completion of the existing campus quest `q_the_counter_reading` (the observatory is restored).
- **What happens:** From inside the Second the sky does not move, so for the first time someone can read it slowly. You see the script, a blank line in it where you stand, and the text changing as you watch, because Kassian is reading at the same moment. He writes one line toward the blank. Draft: *"To whoever stands in my margin: you are welcome to it. It is the only room in the world I did not furnish."*
- **Write:** one encounter. **Wire:** C2 (a third observatory landmark beat).

#### II-2 · The Offered Ending (the Deal)
- **Layer / trigger:** Eternal, once *(R10)*. Whichever comes first: the first Seizure, a second seat Corrupted in one timeline, or Timeline II lunation 6.
- **What happens:** A corrupted envoy finds the Wizard's Party wherever it stands (A1). His offer: stop collecting the fragments, keep your bubble, live the same gentle year inside it forever, and he will simply write around you. The quest log shows a real quest with one objective: "Answer." Refusing reveals an Astrologer dossier hint. Accepting is refused by the game: the envoy returns your acceptance unopened, with one line in his hand, *"Not the answer I read. Interesting."* (compendium 2.8).
- **Write:** one encounter and the quest. The two key lines exist. **Wire:** C1.

#### II-3 · More angles
- **Layer / trigger:** Eternal. Each further fragment brought home plays the next angle in order *(R9)*.

#### II-4 · The Erratum's Second Message
- **Layer / trigger:** Eternal, once. Moment Eternal brought home.
- **What happens:** The anchor visibly strengthens (frame §4 effect hook), and the Erratum's prepared echo speaks again. He spent the Moment Eternal to make the Second; now it has come home, and the anchor can hold one more person. He states the cost plainly: whoever stays will remember every timeline you spend together. This unlocks the Remembrancer's Hall, which ties to quest spec ruling #5 (already gated in code on `fragment_moment_collected`).
- **Write:** one speech of at most 200 words, in his voice of cost and apology. **Wire:** C2.

#### II-5 · The Room That Holds One Chair
- **Layer / trigger:** Eternal. The Remembrancer's Hall is built (compendium 1.7).
- **What happens:** The first anchoring scene: carry the fragment in, sit with it, name the chair's purpose.
- **Write:** three short beats. **Wire:** verify the Hall building and the anchoring scene (§13).

#### II-6 · Dossier milestones
- **Layer / trigger:** Eternal. Each dossier tier reached.
- **What happens:** The observatory renders the tier as a counter-reading line, so dossier progress gets a diegetic voice.
- **Write:** four lines per dossier (optional and cheap).

#### II-7 · The Examiner, second report
- **Trigger:** Part II open and the third fragment home, or the second declaration. **Write:** one landmark beat.

---

## 6. Part III: The Fallen Seat

**Goal:** the truth. You walk the university in the timeline where you died, hear Kassian's reasons, and get the traitor's answer.

#### III-0 · Part opens
- One Register line: the minutes are nearly complete, and the one missing page is in his hand.

#### III-1 · The Seat That Fell
- **Layer / trigger:** Eternal on the first visit; afterwards it is ordinary hostile ground. The Wizard's Party first enters the fallen seat, sited inside The Convergence region *(R4)*.
- **What happens:** The running world's university, after a year of weather, occupied by Keepers. The sphere's cradle is empty and the ceremony hall has no roof. You stand where you stood at Commencement, in the timeline where you died. Near the gate is a marker for the graduating class, cut by the people of the nearest town, and your name is on it.
- **Write:** two encounters (the approach and the hall) plus one fight roster. **Wire:** a fixed POI in The Convergence region; C1.

#### III-2 · The Study
- **Layer / trigger:** Eternal, once. The next step after III-1.
- **What happens:** His reading room. He is reading the room in real time and speaks to the blank where you stand. He cannot see you, and he explains himself because he has never had anyone to explain it to. This is the motive reveal (R1, Liberation): the starving world, the dying schools, the last wizard he read in every passage where the Seal held, and the price he chose instead. He does not ask you to agree. He corrects one of your assumptions, regrets the deaths without apologizing for them, and leaves the argument open (§2.4). He closes toward the finale. Draft: *"Come to the Convergence. You will have to open your door to fight me, and I will finally see what it looks like."* (This pays off frame §5: the one time the bubble is open is the one time he can enter it.)
- **Write:** one long encounter, the only one in the game where Kassian talks at length. **Wire:** the same POI chain.

#### III-3 · What Did He Show You?
- **Layer / trigger:** Timeline layer. The co-conspirator's arc end, available once Part III is open or angle 4 (the reading) has been seen.
- **What happens:** The ceremony-hall question gets its full answer, including their `introBetrayalLine`: what Kassian showed them, why they believed it, and why they aimed at Wenna. Whether they end in penance or continued treachery decides whether the finale's mirror beat redeems them or plays the second betrayal.
- **Write:** five variants (§9.2). **Wire:** C5.

#### III-4 · Every Seat Answered
- **Layer / trigger:** Eternal on first occurrence. The sixth of seven seats answered in one timeline.
- **What happens:** The Register warns that this Conjunction will be the Convergence. The Gathering is foreshadowed: whatever you want standing on the dais must be won in this timeline.
- **Write:** one Register sending and one encounter. **Wire:** C1.

#### III-5 · The Examiner, third report
- **What happens:** The nod is nearly complete. It completes at the Gathering. **Write:** one landmark beat.

---

## 7. Finale: The Convergence (story copy to write)

The mechanics are specced in `convergence_finale_spec_v1.md` (I2 to I6). The placeholder finale (I1) is built: `StrategicView.OpenAnchorhold` runs one authored fight and routes victory and defeat. The copy below is what remains unwritten.

| Phase | Copy needed |
|---|---|
| Conjunction | Written (spec §11). |
| 1. The Gathering | The dais assembly text (mirror staging, generated from dispositions); prep-ledger labels; one council-vote line per companion per path (template by school and arc state, about 63 lines); three path-commitment cards; the Unfinished Business reading (template); the Examiner's nod completing. |
| 2. The Fracture | The mirror beat: `finaleRedemptionLine` or `finaleSecondBetrayalLine` (C3 fields, one each per archmage); Kassian's announcement lines (spec); news lines for three fronts, won and lost. |
| 3. The Threshold | Bridge lines per path; six fragment-activation lines (Restoration); three Synthesis choice beats. |
| 4. The Reckoning | Entrance line (canon); one mid-fight line per path; three defeat lines, each judging Liberation differently (§2.4: wrong, right and taken, half right). **New:** variant lines when the player heard his study (III-2) or answered the Deal (II-2). |
| 5. The Aftermath | Three path resolutions; companion fate lines (template plus one unique line per completed arc); the seal-anchor scene (Restoration). |
| The Conferral | Three canon variants, plus the Examiner's withheld opinion *(R12)* and the name *(R13)*. **New (R17):** if Wenna is Allied or Coerced, she finishes her own sentence, a year late. If she was Overthrown or Corrupted, someone else speaks it and the Register notes whose sentence it was. |
| Defeat | Written (spec §11). |

---

## 8. Epilogue: The Conferral and after

- Victory choice: "Perfect the Timeline" or "Let It Rest" (spec §3).
- One era-banner line per path on the strategic view (spec §8).
- **The Unfinished Sentence** completes in the log; the lore entry `the_conferral_completed` is written.
- A text recap from `LoopHistory` (spec §4, Phase 5). The full montage is polish.
- New Game Plus echoes come from `EchoSeeder` 5.4 ("The Song Nobody Wrote"), which starts firing once real victory records exist.

---

## 9. Running underneath (the timeline layer)

### 9.1 Archmage arcs

The compendium (§2) already designs every arc. What is built is one audience per seat (`resolutions.json`, four choices each). What is missing is the road to the audience.

| Seat | Arc (compendium) | Beats to write | The "brought inside" beat (on Unite) |
|---|---|---|---|
| Wenna Aldric, Adept | The Fifteenth Failure | Three field examinations, drawn from your weakest deed category this timeline. The last one is number fifteen (§2.4): she tells you what it is. | She stands on the dais where she stopped mid-sentence, in front of the spell that was hers, and finishes one sentence of something else |
| Aurel Pendry, Arcanist | The Unrevisable | Three broken workings brought to him for revision; then his sixty pages on Kassian's errors (§2.4) | He annotates the half-cast killing spell and confirms it was never addressed to you: "Look where the line ends." |
| Hess, Druid | The Ninth Ending | None performed: a hidden tally of choices made where no reward existed | One sentence (exists in compendium) |
| Joren Kall, Elementalist | The Argument's Verdict | Three elemental incursions, one per contested voice | He asks the storm your question (one strategic reveal) |
| Cael Morn, Enchanter | The Seventh Layer | A favor chain whose quest entries rename themselves layer by layer | The seventh layer on the gate, which fires once at the Fracture |
| Ondria Vell, Necromancer | Last Orders | One night tending her bar (negotiation format), then three last orders | She pours one measure for each of your honored dead |
| Bram Korro, Tinker | Not Yet, But Close | Three prototype field trials (a carried item slot) | He diagrams the frozen spell, the bell note and the mending |

**Per-seat writing kit:** three arc encounters, one "brought inside" beat, and a first-contact line with its remembrance variant (I-3). The five seats in the traitor pool (§9.2) also need three frame lines (`introBetrayalLine`, `finaleRedemptionLine`, `finaleSecondBetrayalLine`) and a shadow ending.

**Compression by dossier tier** (quest spec §4b, already ruled): tier 2 skips the first arc beat; tier 3 adds a foreknowledge choice; tier 4 shows the boss's second phase before you commit.

### 9.2 The co-conspirator's shadow

Rule (compendium 2.9): the arc's verbs stay the same, but every beat reads as penance or as continued treachery, and it ends with the ceremony-hall question: *"You opened the wards; what did he show you?"* Under R1 every answer is a version of the same passage (the starving world), seen through what that archmage cares about. Under R2 every answer also has to explain why they aimed at Wenna: Kassian's instruction was to silence the voice that names new wizards. The seeds below start from each archmage's own `postCorruptedDialogue`, so they are already canon-shaped.

| Seat | What he showed them (seed) |
|---|---|
| Aurel | The passage, and his own three errors in it. Aurel found the errors, checked whether they change the conclusion, and decided they do not. If he is the traitor, his sixty pages (§2.4) are a confession. Lucid all the way down. |
| Joren | The elements are starving too, and one voice of the storm said so in someone else's words. It asked him to open the door. He was too tired to keep arguing. |
| Cael | A name for the thing they had been trying to name for years: the narrowing. |
| Ondria | The passage where the Seal holds and the dead stop answering, because necromancy starves first. She opened the gate for her dead. |
| Bram | The measurements. The Seal reads as a governor throttling the engine of the world, and Bram can read a curve. A schematic where everything does exactly what it is supposed to. |

**The pool is five** *(part of R3, proposed)*:
- **Hess is excluded.** Canon says she walked out before the wards broke, and the prologue needs the co-conspirator on the dais with a hand on the sphere.
- **Wenna is excluded.** Under R2 and R17 she is the spell's target; she cannot also be the one casting it. Her place in the story is the debt, not the betrayal.

Five is enough variety for a choice that is fixed per save.

### 9.3 The six angles (fragment visions)

Each fragment brought home plays the **next** angle in a fixed order, whichever fragment it is *(R9)*. The fragment changes how the vision is told, not what it shows. That keeps the mystery in order while fragments arrive in any order. It also puts the key reveal (the reading, angle 4) within reach of a player who reaches the finale with only four fragments.

| Angle | What it shows |
|---|---|
| 1 · The Sphere | The hall seen from inside the magisphere: the dais, the empty chair, the candidate stepping forward, Wenna beginning the conferral. |
| 2 · The Hand | Earlier that morning: the co-conspirator alone at the ward-stone, opening the wards from inside. It was premeditated. |
| 3 · The Window | Outside the hall, Kassian on the ridge with his Keepers, reading. He never enters. He says one word: "Now." |
| 4 · The Reading | The night before, Kassian shows the co-conspirator the passage: the starving world, the last wizard. Their task is the wards and one more thing: silence the voice that names. The first time the player hears Liberation, secondhand, in a traitor's memory. |
| 5 · The Margin | Weeks earlier: a man with Kassian's face and a different hand writing the anchor into the hall's foundation stone, and choosing the instant of naming. |
| 6 · The Rushed Hand | The instant itself: the co-conspirator casts at Wenna as you step forward into the conferral. The line runs through where you are standing. Wenna saw it leave the hand and did not stop speaking (canon sheet R27). Pays off Aurel's annotation. |

**Fragment frames** (one paragraph each, written once):

| Fragment | How it tells the vision |
|---|---|
| Primal Shard | As weather: the hall rendered in pressure and heat. |
| Axiom Stone | As a proof with the hall for its diagram; one line is struck out. |
| Moment Eternal | As the instant itself, played at the speed of the Second. It is home, so it plays slowest and clearest. (It also triggers II-4.) |
| Binding Thread | As the threads between everyone in the hall: who was bound to whom that morning. |
| Schema Core | As a blueprint: the wards drawn as a mechanism, and the hand that unpinned them. |
| Deathless Covenant | Told by the dead of the hall: the class that died in the running world. |

### 9.4 The Warden arc (Hess; the seventh angle)

Convergence spec R-F5 reserves `warden_communion_earned` and the Warden's Communion boon. Proposal *(R14)*: three beats sited at the fallen seat.

1. **The road down.** The seventh angle, seen from outside the hall: Hess leaving before the wards broke, with the crows going first. Her ninth ending.
2. **The ring of stones.** Where the Druid school bound itself instead of a shard.
3. **The Communion.** Her line: *"I have watched eight endings happen. I am willing to watch one be refused."*

Open to every school; a declared Druid gets the aligned path.

### 9.5 Already built, and small touch-ups owed

- **Companion arcs:** 21 arcs of three stages each and 106 encounters, all authored, with companion POIs spawning. Nothing in the main story depends on them beyond the finale's fate lines.
- **Fragment arcs:** five four-stage chains plus Primal (still in `generic_encounters.json`). They predate the frame. Add one line to each recover beat that sends the fragment home to the hall, and check for hard-coded counts such as "Three remain".
- **Facets:** 35 facet sources owe story work (Magos, 2026-09-29). That work is outside this outline.

---

## 10. The Chronicle in the quest log

A new Eternal quest, **The Unfinished Sentence** (`q_unfinished_sentence`, category Story). Its objectives are the spine, so the log itself shows the player where the story stands.

| # | Objective | Flag |
|---|---|---|
| 1 | Survive Commencement | `prologue_complete` |
| 2 | Cross the bubble's edge | `chronicle_first_sortie` |
| 3 | Be named | `chronicle_first_declaration` |
| 4 | Bring a fragment home | `angle_1_seen` |
| 5 | Read the sky back | `chronicle_counter_reading` |
| 6 | Answer him | `deal_answered` |
| 7 | Walk the fallen seat | `fallen_seat_walked` |
| 8 | Answer every seat in one timeline | `chronicle_all_seats_once` |
| 9 | Open the Anchorhold | `chronicle_convergence_entered` |
| 10 | Be written | `chronicle_convergence_won` |

Companions in the log: **The Six Angles** (a counter, 0 of 6) and **Answer** (the Deal, II-2).

---

## 11. Rulings

### 11.1 Ruled 2026-10-12

| # | Question | Ruling | Applied in |
|---|---|---|---|
| **R1** | What did Kassian read? | **Liberation.** The Seal is starving the world's magic and the schools are dying slowly behind it; he broke it to let magic live and accepted the deaths. (Triage and the Synthesis twist were not chosen.) | §2.1, §2.4, III-2, §7, §9.2, §9.3 |
| **R2** | Why were you nearly killed? | **Collateral.** You were in the way. Applied as: the spell was meant for the Provost, and you had just stepped between them (see R20). | §2.1, P3, P4, I-3, I-4, §9.1, §9.3 |
| **R3** | Is the co-conspirator fixed per save? | **Fixed.** Chosen at new game, stored on `EternalLedger`, placed in a tier-3 region every reading. Today's code re-rolls it (verified, §13.1). | §9.2, C3 |
| **R17** | Who is the Provost? | **Wenna Aldric.** | §2.1, §2.2, I-3, §9.1 |

### 11.2 New proposals the rulings created

| # | Question | Options | Recommended | Confidence |
|---|---|---|---|---|
| **R19** | Who can be the traitor? | **Five:** exclude Hess (she left before the wards broke) and Wenna (she is the spell's target) / six (exclude Hess only; Wenna betrays her own ceremony, and the spell then needs another target) | **Five** | high |
| **R20** | The target of the collateral spell | **The Provost:** the traitor was told to silence the voice that names, and you stepped between them; Wenna survives because you took it / **no one in particular:** a stray spell of the assault | **The Provost** | high |
| **R21** | How Liberation stays arguable (§2.4) | **Wenna's number fifteen** (fewer students can learn each year) argues for him; **Aurel's sixty pages** (three errors in his mathematics) argue against; the three paths answer him / let the game confirm him | **Keep it arguable** | high |

### 11.3 Still open (the recommendation stands until you rule; answer by number)

| # | Question | Options | Recommended | Confidence |
|---|---|---|---|---|
| R4 | Where is the fallen seat? | Inside The Convergence region / a new fixed high-tier region | Convergence region | moderate |
| R5 | What was the Collapse? | The ancient Void breach the Seal ended / the Sundering's aftermath | Ancient breach | moderate |
| R6 | When does each reading begin? | The first new moon after the Sundering, with the Conjunction on Commencement's anniversary / leave undated | The anniversary | moderate |
| R7 | Was Kassian's chair empty at Commencement? | Yes / he sat on the dais | Yes | high |
| R8 | Does the Erratum return? | Once, at the Moment Eternal / intro only | Once | high |
| R9 | Angle order | Fixed order, the fragment colors the telling / each fragment owns one angle | Fixed order | high |
| R10 | The Deal's trigger | First Seizure, or a second seat Corrupted in one timeline, or Timeline II lunation 6, whichever first / Seizure only | The three-way trigger (Seizure may not be built) | moderate |
| R11 | Kassian before the finale | Voice and handwriting only / a mid-game fight with an aspect of him | Voice only | moderate |
| R12 | The Examiner's withheld opinion | Spoken at the conferral, naming the discipline you hold highest mastery in, with an extra line if it matches your stated intention / a fixed authored line | Data-driven | moderate |
| R13 | The name the finale confers | "[WizardName], of [GuildName]": the guild is the half no faculty could supply / an epithet by path | WizardName of GuildName | moderate |
| R14 | The Warden arc | Open to every school with a Druid-aligned path, sited at the fallen seat, carrying the seventh angle / Druid-only, per R-F5 | Open to all | moderate |
| R15 | What is the bastion? | Its heart is a splinter of the Long Second: inside its walls you are unreadable, outside them legible / no fiction needed | Splinter | moderate |
| R16 | Two Brams | Rename the companion Bram Thistlewade / keep both | Rename | high |
| R18 | "By the Six Schools" when the Academy names eight | Keep "Six": it is the Fast's formula for the six who forged the Seal (canon sheet §3.6) / change to "Eight" | **Keep "Six"** (changed 2026-10-12) | moderate |

---

## 12. Build plan for the vacation

### 12.1 Write track (no engine time)

Everything lands as JSON in schemas that already load: `NarrativeEncounterData`, quests, Register barks, archmage fields.

| Step | Output | Sessions |
|---|---|---|
| W1 | Canon sheet: §2 with rulings applied | 1 |
| W2 | Prologue P1 to P6 | 1 |
| W3 | Chronicle beats, Parts I to III, plus the seven expansion seams (`docs/canon_sheet_v1.md` §13) | 2 to 3 |
| W4 | Six angles, six frames, the Warden arc | 1 to 2 |
| W5 | Seven archmage kits and five shadow endings (the largest item) | 4 to 5 |
| W6 | Finale copy (§7) | 2 |
| W7 | Quest, lore and Register entries | 1 |

### 12.2 Wire track (small and story-serving)

| Step | What | Size |
|---|---|---|
| C1 | **Chronicle scheduler.** One table (`Data/Story/chronicle.json`: trigger, conditions, once-flag, encounter or bark id), checked from about ten hook sites. Several already raise events through `QuestEvents`; add `on_sortie_start`, `on_settlement_enter`, `on_new_reading`, `on_disposition_change`, `on_fragment_home` and `on_lunation_turn`. | 1 to 2 sessions |
| C2 | **Ceremony Hall landmark** in `CampusLandmarkData`: the frozen tableau, the breaking sphere's six places (angles gated on the count of fragments home), the Examiner's reports, the Erratum's second message. | 1 session |
| C3 | **Archmage fields and the traitor pin:** `firstContactLine`, `introBetrayalLine`, `finaleRedemptionLine`, `finaleSecondBetrayalLine`; co-conspirator pinned per save (R3). | 1 session |
| C4 | **Intro director (F6)** and the stated intention (R7b). | 2 to 3 sessions |
| C5 | **Archmage-arc delivery:** arc encounters eligible in whichever region the archmage holds this reading, and a choice-level sentiment shift (neither exists today, §13). | 1 to 2 sessions |
| C6 | **Convergence I2 to I6** (already specced). | 6 to 10 sessions; after the vacation |

### 12.3 Volume

| Bucket | Units | Words (approx.) |
|---|---|---|
| Prologue | 6 beats, 2 scripted fights, the intention prompt | 1,500 |
| Chronicle beats, Parts I to III | about 22 beats | 4,500 |
| Angles, frames, Warden | 15 pieces | 2,500 |
| Kassian (Deal, sky, study) | 3 encounters | 1,200 |
| Archmage kits | about 28 encounters and 49 lines | 9,000 |
| Shadow endings | 5 scenes | 1,500 |
| Finale copy | about 40 pieces | 5,000 |
| Log, lore, Register | about 40 short entries | 1,500 |
| **Total** | | **about 27,000** |

### 12.4 Order

1. Rulings, then W1.
2. **W2 and W3 for Part I, then C1 and C2.** At this point the story fires in game from founding to the first unmaking, except the prologue's scripted fights.
3. W5 for two seats as templates, then the other five.
4. W4, then W3 for Parts II and III.
5. W6 and W7.
6. C3, C5 and C4 when you are back at the engine. C6 last.

**If the vacation only covers part of this,** stop after step 2 plus two seat kits. That is a playable story slice from founding through the first unmaking, and every later piece is a copy of something in it.

---

## 13. Verify against `main` before wiring

1. **The co-conspirator re-rolls each timeline (verified).** `CycleInitializer` regenerates `CycleState.Campaign` per reading from a cycle-mixed seed, and `CampaignGenerator` picks the traitor from that placement. R3 "Fixed" needs a pinned id on the ledger and a placement constraint.
2. **Archmage-arc siting.** Region encounters filter by `RegionTags`, but archmagi move between regions each reading. Check how resolution audiences find their seat, and reuse that for arc beats.
3. **No choice-level sentiment shift.** `EncounterChoice` has no sentiment field; `ShiftSentiment` is called only from `ExpeditionManager` (combat, deals, patrols). Arc beats need one.
4. **Register barks are code-raised keys** with no data conditions. Every new story bark needs a raise site, or C1 needs to emit bark keys.
5. **Seizure (shard spec P7).** Check whether it is built; R10's fallbacks cover it either way.
6. **The Remembrancer's Hall:** the building and the anchoring scene (quest spec §8 item 6). Check what exists before writing II-5.
7. **Fragment arc text:** hard-coded counts ("Three remain") and no tie to the frame.
8. **`NewGameScreen.cs` comment** naming the Conductor Maren Gravesong (§2.2).
