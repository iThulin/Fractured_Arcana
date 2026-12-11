# The declaration exams: rulings E1 to E6 (as built)

**Status, 2026-10-26:** written to the PC (`D:\Development\Fractured Arcana`), uncommitted, on top of the R7e pass (`docs/declaration_exams_v1.md`), all on `f3788cf`. Build: pending. No compiler is reachable from this workspace, so every check below is static.

**Amended later the same day by rulings G1 to G5** (section 10): G1 is built (section 3, "The loadout"); G2 to G5 keep what is built.

**Amended 2026-10-27** (`docs/apparatus_wards_and_exam_checklists_v1.md`):
- Each brief now ends with a wards paragraph that names its checklist, then "'Take as many rounds as you need.'" (the practicals have no round cap; section 12 there). So section 1's Swing Arm page ends "'Take as many rounds as you need, but a spell still set when the arm breaks lands after the bell.'"
- The opening page reads "Break the apparatus, and {faculty_name} finishes the line that stopped. If you yield, or it puts you on the floor first, you may sit the practical again."
- Seraphine Duskwell's terms now read "The apparatus gets its wards." (was "its rounds").
- The fitting (section 3) fits the wards too, since a ward's floor is read from live max health.
- D12's "the practical's rounds" no longer apply: with no cap, the threefold limit bounds how long a break takes, not whether it fits.

**Rulings (Magos, 2026-10-26):** "E1, lets do free. E2 the teacher. E3 Grand hall set. E4, Scaled to the wizard. E5, Yes. E6, No."

| # | Question | Ruling | Built |
|---|---|---|---|
| E1 | Retries | Free and immediate | Already so. Nothing changed. |
| E2 | Who gives the brief | The teacher, in their own voice | Section 1 |
| E3 | The exam's floor | A Grand Hall set | Section 2 |
| E4 | The exam's strength | Scaled to the wizard | Section 3 |
| E5 | The first goal in the quest log | Yes | Section 4 |
| E6 | Credit for a school practical passed in an old save's prologue | No | Already so. Nothing changed. |

## 1. E2: the teacher sets the practical

**Where the text lives:**
- `Data/Story/declaration_exams.json`: the teachers' lines, as a story file with no beats.
- `Data/Encounters/declaration_exams.json`: the two pages, `declaration_exam_open` and `declaration_exam_missed`.
- The R7e pages in `prologue.json` (`declaration_exam_open`, `declaration_exam_failed`) are gone, and so are `PrologueDirector.ExamPanel`, its two panel ids and `Render`'s extra tokens.

**How a page is filled:** `ChronicleScheduler.Page(file, panelId, args)`, new and public.
- It fills a story file's panel by the beat rules: the code tokens and the arguments first, then the file's line tokens (the first line whose `when` matches), two passes, and empty paragraphs dropped.
- It writes nothing: no once flag, no queue, no grant.
- It returns null when the save is not live (inside the prologue) or the data is missing. The row then says the page is missing.

**The arguments** (`DisciplineExam.PageArgs`):

| Argument | Value |
|---|---|
| `school` | The school, lower case. The briefs match on it. |
| `faculty` | The teacher's id (`ChronicleScheduler.FacultyIdFor`, by `DeclarationService.FindFacultySource`'s rule). The teachers' lines match on it, and `{faculty_name}` reads it. |
| `exam_name` | The practical's title, "The Frost Plate". |
| `exam_remark` | The practical's `remarkTime`. |
| `exam_plate`, `exam_mend` | The fitted plate and mend numbers, in words (E4). |
| `fitted` | "true" when the apparatus is fitted (E4). |

**The opening page:**

> {exam_setting}
>
> {exam_teacher}
>
> {exam_brief}
>
> {exam_fitted}
>
> Break the apparatus within its rounds, and {faculty_name} finishes the line that stopped. If it is still standing at the end, you may sit the practical again.

Its choices are "Begin the practical." and "Not yet.", which the row's two buttons use.

**The miss page:**

> The apparatus is still standing, and the line that stopped stays stopped.
>
> In the margin, the Register writes the note for a candidate who misses it, in the hand of {faculty_name}: '{exam_remark}'
>
> {exam_again}

Its one choice is "When I am ready."

**The setting** (`exam_setting`, one line): "The long tables of the Grand Hall stand back along the walls, and the floor between them is clear. In the middle of it waits an examination apparatus of Master Korro's pattern, with a fitting for every discipline."

**The fitting** (`exam_fitted`): "It has been set to your measure, not to the candidate of that morning. You have grown since Commencement, and the practical has grown with you." It shows only when the apparatus is fitted.

**The briefs** (`exam_brief`, one per school, plus a short default):
- The mechanics paragraphs are the prologue's, word for word. The script that wrote the file took them from `prologue.json` and checked each change applied exactly once.
- The first paragraph is restaged without the students and Master Korro: "The fitting goes on first: ...".
- Every "the Examiner says" became "{faculty_name} says".
- **The Frost Plate:** "loses {exam_plate}". The clause "which is exactly what the plate takes away" is cut, because a fitted plate is larger than brittle's three (the wizard's spell damage makes up the rest).
- **The Proving Coil:** "{exam_mend} or more". "Spread your work across the afternoon" became "Spread your work out".
- **The Swing Arm:** "Yes, I told you not to read ahead. The board set the folio, not me." is cut: it was the Examiner's joke about her trial minutes. The page ends "'Three rounds, and a spell set in the last of them lands after the bell.'"
- **The Tiller:** "plowshare", the American spelling (the prologue's brief now spells it so too).

**Who can set each practical** (by the faculty rule, a companion at arc stage 2 or an Allied archmage):

| School | Companion | Archmage |
|---|---|---|
| Elementalist | Elara Stormcaller | Joren Kall |
| Arcanist | Ondrej Vael | Aurel Pendry |
| Chronomancer | Isolde Marrec | Kassian Vor-Aleth (the default line) |
| Enchanter | Seraphine Duskwell | Cael Morn |
| Necromancer | Maren Gravesong | Ondria Vell |
| Druid | Bram Thistlewade | Hess |
| Tinker | Fenna Boltwright | Bram Korro |

**The teachers' lines, for your text pass.** The archmagi's echo their `faculty_manner` lines in Part I's conferral (Aurel's corrected words, Hess in the doorway, the storm in Joren, Cael's seven layers, Ondria's poured cup, Bram's card). The companions' come from their backstories.

| Teacher (id) | School | `exam_teacher`: setting the practical | `exam_again`: after a miss |
|---|---|---|---|
| Elara Stormcaller (`elara_stormcaller`) | Elementalist | Elara Stormcaller shoves the apparatus the last yard into place with her boot. 'Nobody examined me,' she says. 'People shot at me until I learned. This is kinder. Slightly.' | 'Again,' Elara Stormcaller says. 'Sooner is better. You are angry now, and angry is useful if you aim it.' |
| Maren Gravesong (`maren_gravesong`) | Necromancer | Maren Gravesong sets a ledger on the long table beside the lectern, a thin one, and writes the date and your name before she says a word. 'I keep a record of everyone I teach,' she says. 'It is much shorter than the other one.' | Maren Gravesong writes a line in the thin ledger and closes it. 'Attempted,' she says. 'Not failed. I only write failed in the other book, and you are not in it.' |
| Fenna Boltwright (`fenna_boltwright`) | Tinker | Fenna Boltwright has had the apparatus's back panel off twice already, and has put it back on once. 'Master Korro's pattern,' she says, with real love. 'Half of it is held on with optimism. Do not lean on the left side.' | Fenna Boltwright is already tightening something on the apparatus. 'It survived,' she says, delighted. 'That is data. Come back and break it properly.' |
| Seraphine Duskwell (`seraphine_duskwell`) | Enchanter | Seraphine Duskwell reads the practical's terms aloud as if they were a contract she had been asked to witness, and initials the page. 'Standard terms,' she says. 'The apparatus gets its rounds. You get everything else. I would sign.' | 'The terms stand,' Seraphine Duskwell says. 'They always stand. Come back when you have read them more closely.' |
| Ondrej Vael (`ondrej_vael`) | Arcanist | Ondrej Vael sets out paper, ink and a ruler on the long table beside the lectern, and rules two columns. 'Spent, and gained,' he says. 'Every point of mana you cast today goes in one or the other. I will know which.' | Ondrej Vael totals the two columns and turns the page so you can see the difference. 'Spent,' he says, tapping it. 'Next time, gained.' |
| Isolde Marrec (`isolde_marrec`) | Chronomancer | Isolde Marrec is already standing beside the apparatus when you arrive, which should not be possible, since you came straight here. 'I read your itinerary,' she says. 'Everyone's is three days old by the time it reaches me. Yours was early.' | 'I knew how that would go,' Isolde Marrec says. 'I came anyway. So will you.' |
| Bram Thistlewade (`bram_thistlewade`) | Druid | Bram Thistlewade sets a clay pot of grove cuttings on the corner of the long table where the light falls, and checks the soil before anything else. 'They are watching,' he says, quite seriously. 'Show them something worth growing toward.' | Bram Thistlewade turns the pot of cuttings a quarter turn toward the window. 'What roots slowly holds best,' he says. 'Again, when you are ready.' |
| Aurel Pendry (`aurel`) | Arcanist | Master Aurel Pendry has the practical's page in his own copy, annotated, and has corrected two of its words. 'The originals are adequate,' he says. 'I will hold you to mine.' | Master Aurel Pendry makes a note in his margin. 'Revision is the discipline,' he says. 'Again.' |
| Hess (`hess`) | Druid | Hess will not come past the doorway. She leans in the frame of the east doors, where she can see out, and sets the practical from there, as if the land had set it and she were only passing it on. | Hess is already gone from the doorway. Outside, the light has moved a little, as if the land is willing to wait. |
| Joren Kall (`joren`) | Elementalist | Joren Kall does not speak until the storm in him has said the practical first. Then he says it again, more slowly, for you. | The storm in Joren Kall has an opinion about the result. He keeps it to himself. 'Again,' he says, 'when you are ready for it.' |
| Cael Morn (`namer`) | Enchanter | Cael Morn sets the practical in seven layers. You hear the first. The other six, the Register assures you afterward, were mostly encouragement. | Cael Morn says something in seven layers. The first is 'again'. The Register writes all seven, very small, and keeps the other six to itself. |
| Ondria Vell (`conductor`) | Necromancer | Ondria Vell lays a place at the end of the long table before she begins: one cup, poured, for whoever ought to be setting this practical instead of her. | Ondria Vell fills the cup at the end of the table again. 'It keeps,' she says. 'So will you. Come back hungrier.' |
| Bram Korro (`engineer`) | Tinker | Bram Korro walks twice round the apparatus before he lets anyone near it, checking each fitting against a card from his pocket. Every one matches. He looks faintly let down. 'Well,' he says. 'Let us find out what it does.' | Bram Korro is on his knees beside the apparatus, measuring something with great happiness. 'It held,' he says. 'Splendid. Now come back and prove me wrong. Please.' |
| Anyone else (the default) |  | This practical is set by {faculty_name}, who has never set one before and reads it carefully from the page the board left, as if carrying something full to the brim. | 'Again, when you are ready,' says {faculty_name}. |

## 2. E3: the Grand Hall set (`HallSet.GrandHall.cs`)

**Canon it is built from** (`Data/Buildings/grand_hall.json`):
- "The one room the Stillness never reached all the way into. The guild's name is cut over the door; the roll of every cycle you have spent is kept inside."
- Tier 2, the Great Hall: "doubles its long tables".
- Tier 3, Seat of the Guild: "Banners, a dais, and room for every voice."
- Each tier holds a charter.

**The look:** a guildhall, warm where the Ceremony Hall is lean.
- An oak floor, with the examination floor laid into it in a dark timber frame and a brass line.
- A timber wainscot under ochre plaster.
- A hammerbeam roof.
- Long tables on trestles down both sides.
- A hearth that still burns.
- Tall mullioned windows.

**Layout,** in meters, on the exams' 13 x 5 board (30.9 x 15.2 padded). X runs west to east.
- **The hall:** 40.9 long by 31.6 wide. The walls are 11 high to the wall plate. There are seven bays of 5.84, with a post and a truss between each pair.
- **Out from the board's long edges:**
  - a 1.3 aisle to the first bench
  - row 1: bench, table (1.0 wide, top at 0.76), bench
  - row 2 (from tier 2): 3.0 further out
  - a 1.6 walk along the wall
- The room is the same size at every tier. At tier 1, row 2's band is bare floor.
- **The tables:** seven a row, 4.1 long. They run 1 m past the board's ends. The north rows leave out the middle table, clear of the hearth.
- **The south wall:** seven windows (2.0 x 6.0, sill at 3.8, an iron mullion and transom). Each has a shaft of daylight at 65 degrees, landing 2.4 to 4.0 m from the wall: on row 2's tables from tier 2, on the bare floor at tier 1. The nearest a shaft comes to the board is 3.5 m short of its frame.
- **The stilled motes:** twelve dust motes hang in each south shaft, unmoving. That is the Stillness reaching partway into the room. **Invented.**
- **The north wall:**
  - six windows, with no shafts
  - in the middle bay, the hearth: a stone chimney breast, its opening recessed 0.5, a sooted back, a stone lintel, a timber mantel at 1.95, the hearthstone, an ember bed, two logs and three flames
  - a warm light in front of the hearth that flickers (`TickHearth`, called from `HallSet._Process`). Nothing else in the hall moves.
- **The west wall** is what the camera faces in an exam (the apparatus stands west). It holds:
  - **The Roll of Cycles,** in the middle: a parchment in a timber frame, 2.2 x 3.4, its bottom at 2.0. It has a heading and one ink line per `LoopHistory` entry (up to 30). Each line opens with a mark in the color of the school that cycle was spent in. **The mark is invented.**
  - **The charters,** framed over the Roll at 6.4: one frame per charter seat the hall holds (`Charters.Slots`). A held charter (`Charters.Used`) shows a page under a wax seal; an empty seat shows the bare backing.
  - a tall window either side
- **The lectern,** 1.4 out from the board's west end, with the Register open on it. Its reader stands west of it, facing the hall. A candle on an iron stand beside it has a small light.
- **Tier 3:**
  - A timber dais, 0.45 high, 3.0 deep and 12 wide, with a step. The lectern stands on it.
  - Eight chairs along its back, four either side of the lectern: "room for every voice".
  - **Eight banners,** one per school, four on each long wall, hung on the posts away from the middle. A declared school's banner is dyed its color; the rest are undyed with a stripe of their color. **The dyeing rule is invented.**
- **The east wall:** the doors (two leaves strapped in iron, shut), with the guild's name over them as one gilt block per letter, up to 22. A tall window either side.
- **The roof** is in the ceiling group, and hides with the camera above the wall plate less 1.5, as the Ceremony Hall's ceiling does. It has:
  - hammer beams, braces, hammer posts and principal rafters
  - a collar with arch braces
  - the ridge, and two purlins a side
  - the boards, and stepped gables
- **Lights:** five lamp-stands on the walks (bays 1 and 5 on both sides, and the south's middle bay), the hearth, and the candle. Seven lights, none with shadows. The walls, windows, banners and roof cast no shadows; the tables, benches, dais, chairs and lectern do.

**The recipes:** `bf_grand_hall.json` (`grand_hall`) and `bf_grand_hall_frost.json` (`grand_hall_frost`, with the Frost Plate's radius-1 frost patch).
- They are the Ceremony Hall's recipes with the set, light and floor changed. The board, anchors (0.75 and 0.25) and obstacles are the same, so the practicals keep their tuning.
- The light is warmer. The sun is (1.0, 0.9, 0.74) at 0.7, and the ambient (0.62, 0.56, 0.48) at 0.7.
- The board is a darker flagstone, (0.58, 0.55, 0.50) to (0.66, 0.61, 0.53), so it stands out from the oak. The Tiller's "Stone floor" still holds.

**Wiring:**
- `HallSet.Look` picks the set. `HexGridManager.Interior` accepts `grand_hall`, sets `Look`, and names the node "GrandHall".
- Each school practical in `prologue_fights.json` has `"examMapRecipe"`: `grand_hall`, or `grand_hall_frost` for the Elementalist. `PrologueDirector.LaunchExam` passes it to `LaunchFight`, which overrides the encounter's `mapRecipe` for the exam only. The prologue's own practicals stay in the Ceremony Hall.

**Swappable piece:** `long_table` (4.0 long, 1.0 wide, top at 0.76, origin on the floor at its center; stretched along X), at `Assets/Hall/`. The bench, chair, lectern and lamp-stand are the Ceremony Hall's.

**Layout check** (a script mirroring the placement math, at tiers 1, 2 and 3):
- nothing stands on the board
- no piece overlaps another
- nothing pokes through a wall
- no shaft crosses the board
- windows, posts, banners and the hearth do not collide on the long walls
- the windows, Roll and charters do not collide on the west wall
- the Roll's 30th line stays on the parchment
- 22 letters fit the lintel
- the braces clear the banners

## 3. E4: the apparatus fitted to the wizard

**What it measures** (`ExamScaling.ForWizard`): the equipment the wizard will field, from `EquipmentLoadout.Get("wizard")`, the loadout combat applies.
- `BonusMaxMana`
- `BonusSpellDamage`
- `BonusMaxHP`
- `BonusArmor`
- `StartCombatWithShield` passives

**What the practicals were tuned for:** the candidate, with 20 health, 3 mana, no armor, no shield and no spell damage. A wizard who fields nothing more is not fitted, and the exam is the prologue's practical.

**The formula:**
- **Health:** the apparatus's health is multiplied by (3 + mana) / 3 x (4 + spell damage) / 4, up to threefold. A plated apparatus (chitin) takes the spell damage on its plate instead, so its health counts mana only.
- **Plate:** chitin plus the spell damage. So the Frost Plate still has to be met with brittle ground.
- **Mend:** the regrowth threshold scales with health.
- **Blows:** damage is multiplied by (20 + health + shield) / 20 (never below 1), plus the wizard's armor.
- **Practice dummies** (role `summon`) are not fitted.

**Applied** (`CombatManager.Exam.cs`, `ScaleExamToWizard`): once every enemy stands, before the roster draws. It sets health, blows and a per-unit copy of the abilities, with the description's number replaced, then recaches the auras and redraws the health bar. The log line is "── The apparatus is fitted to you. ──". The fitting rides on `EncounterRouter.ExamFitting`, which every other launch clears.

**The pages print the same numbers** ("loses five", "fifty or more").

**Worked examples** (health, and blows where the apparatus strikes):

| Wizard fields | Plate | Mend | Frost Plate | Proving Coil | Swing Arm | Walking Frame | Dummy Rack | Tiller | Target Frame |
|---|---|---|---|---|---|---|---|---|---|
| nothing | 3 | 20 | 16 | 24 | 32, 6 | 26, 3 | 20 | 34, 3 | 36, 4 |
| +1 mana | 3 | 27 | 21 | 32 | 43, 6 | 35, 3 | 27 | 45, 3 | 48, 4 |
| +1 spell damage | 4 | 25 | 16 | 30 | 40, 6 | 32, 3 | 25 | 42, 3 | 45, 4 |
| +1 mana, +1 spell damage | 4 | 33 | 21 | 40 | 53, 6 | 43, 3 | 33 | 57, 3 | 60, 4 |
| +10 health, +1 armor | 3 | 20 | 16 | 24 | 32, 10 | 26, 5 | 20 | 34, 5 | 36, 7 |
| +2 mana, +2 spell damage, +10 health, +5 shield, +2 armor | 5 | 50 | 27 | 60 | 80, 12 | 65, 7 | 50 | 85, 7 | 90, 9 |

**The loadout (G1, ruled later the same day):**
- **Before:** loadouts were built only at an expedition's deploy and in debug fights. So a campus fight, the exam included, fielded the last-built loadout, or none on a fresh boot.
- **Now:** `DisciplineExam.Fitting` builds them as a deploy does (`EquipmentLoadout.BuildForRun`, with the run roster). It runs when the exam's page opens and again when the exam launches, except during an expedition, when the run's loadout stands.
- So the page's numbers, the fitting and the wizard's equipment in the fight all come from the Armory as it stands.
- **A side effect:** a campus fight after that fields the same fresh loadouts. Nothing else builds them outside a deploy.

## 4. E5: the first goal in the quest log

**`Data/Quests/first_goal.json`:** seven quests, one per school that declares by examination.
- **Title:** "As Intended: <School>".
- **Category** First Goal, Eternal.
- **Shown** only for the stated intention's school (`requiredFlag`: `stated_intention_<school>`). Adept and unstated have none, as the Disciplines line.
- **Summary:** "On the morning of Commencement you stated the discipline you intended to be named into, and the Register wrote it in the margin. The line it was writing for you stopped at the Sundering. It finishes in the Grand Hall, once someone is left who can teach <School>."

**Objectives** (the gate's own steps, live):
1. Find someone left who can teach <School>.
2. Earn <School> mastery (x/8).
3. Reopen the Grand Hall.
4. Pass the <School> practical: the <apparatus>.
5. Be named into the discipline of the <School plural>. Done, it reads "Named into the discipline of the <School plural>. As intended."

**The counters** (`QuestTracker`, a new `declare:<school>:<step>` family):
- `teacher`: `FindFacultySource`
- `mastery`: SchoolMastery points, with its target from `SchoolMasteryService.DeclarableThreshold` (code-owned, as `mastery:` does for Fluency)
- `hall`: `HasGrandHall`
- `practical`: `DisciplineExam.HasPassed`
- `named`: `IsDeclared`
- **A declared school counts every step,** so a school declared before the exams existed reads complete.

**The log** (`QuestLogView`):
- First Goal is the first Eternal category.
- Its locked quests are neither shown nor counted as undiscovered. Six of the seven are locked for good in any save.
- The toasts are `QuestNotifier`'s usual: each step done, mastery progress, and the completion.

## 5. Also changed

- **`PrologueDirector.AssertRoundTrip`** ("Assert Prologue") now also checks two things:
  - every school practical's `examMapRecipe` is a recipe
  - both exam pages render for every school with no token left literal. This needs a loaded save outside the prologue, so it runs only then. The PASS line counts them: "14 exam page(s)".
- **`DisciplineExam.MissedPanel`** (new) is the miss page. `ConsumeReturn` uses it.
- **Comments** that still said the Examiner sets the exam now say the teacher: `CampusGuildPanel`, `StrategicView.Exam`, `CampusScreen`.

## 6. Files

| File | Change | Blob on the PC |
|---|---|---|
| `Scripts/Systems/Campus/DisciplineExam.cs` | pages through the chronicle; `ExamScaling`; `MissedPanel`; G1's `Fitting` | `a210a5262cc78f4786410c449a4004d5c882cf57` |
| `Scripts/Systems/Chronicle/ChronicleScheduler.cs` | `Page`, `FacultyIdFor` (replaces `FacultyNameFor`) | `9f88fde79836bb6550dced00a55d482f636300c9` |
| `Scripts/Systems/Prologue/PrologueDirector.cs` | `PracticalScript`, `PracticalTitle`, `ExamMapRecipe`, the fitting at launch, asserts | `bf74c13bf0b6c25fcea3491dd0d44c992757218b` |
| `Scripts/Systems/Overworld/Expedition/EncounterRouter.cs` | `ExamFitting` | `8b2fdc5667130bff6252a026d49a5abd18f68b64` |
| `Scripts/Systems/Combat/Core/CombatManager.Exam.cs` | new | `ca1af87cc0815bcb3ad120818955a065f91ca076` |
| `Scripts/Systems/Combat/Core/CombatManager.cs` | one hook in the enemy spawn | `a2f34de0d61232c72f9d3d3bc7877619a9825878` |
| `Scripts/Systems/Combat/Terrain/HallSet.GrandHall.cs` | new | `621ef5b808d03b5a2414edee198de626d4df8b9d` |
| `Scripts/Systems/Combat/Terrain/HallSet.cs` | the dispatch, the hearth tick, a header line | `199b425b70abe1bc0d267be8c71dfc62e455ebeb` |
| `Scripts/Systems/Combat/Terrain/HexGridManager.Interior.cs` | accepts `grand_hall` | `0a9820be6cc2b85629467bb567f1828a6bf5b4a8` |
| `Scripts/Data/FeatureBuilders/QuestTracker.cs` | the `declare:` family | `151eb8ca06129823a323ff93323f5effe39602b6` |
| `Scripts/Data/FeatureBuilders/QuestLogView.cs` | the First Goal category | `1d85baab0ed5d98ed4125e8772f4c540b4e9042a` |
| `Scripts/Systems/Campus/CampusGuildPanel.cs` | a comment | `902fa941f3f53339e4440440e18ec054a42c497d` |
| `Scripts/Systems/Campus/CampusScreen.cs` | a comment | `286929e3f00a527c6a8a412af855ffcb15a6501e` |
| `Scripts/Systems/Strategic/StrategicView.Exam.cs` | a comment | `93df2aedf133473f8a80be91673fbbf7091cfaee` |
| `Data/Story/declaration_exams.json` | new | `e864ccdfcb6d9b469a51e5c5b4517796d0e0ec64` |
| `Data/Encounters/declaration_exams.json` | new | `fb94b04b35f2375b1828e4342d4b7e506dbd4550` |
| `Data/Encounters/prologue.json` | the two R7e exam pages removed; "plowshare" | `5c90bf9cd5ab2c38c515b092615be34c3b4164ed` |
| `Data/Encounters/prologue_fights.json` | `examMapRecipe` on the seven school practicals | `8d67a9997dac7d4eeef35571300c363b745f42d5` |
| `Data/Maps/bf_grand_hall.json` | new | `b6de2496c38d030a44f8dac5a9540fdb1e13d017` |
| `Data/Maps/bf_grand_hall_frost.json` | new | `f0fa9f3a5220e41ca005051ff12e0ed283da3cbd` |
| `Data/Quests/first_goal.json` | new | `6a77d22c805dbbc5023a8fa7a2968f15560c5241` |

- **Live files** were changed by exact-once edits. `DisciplineExam.cs` is Claude-authored and was rewritten whole. The data is round-trip-checked JSON.
- **Before the write,** all 14 changed files on the PC matched the version this work started from, byte for byte, and the 7 new ones did not exist. Each write had a modification-time guard. Afterwards all 21 matched by hash.
- **G1 rewrote `DisciplineExam.cs` later the same day.** Before that write the PC's copy matched the E2 to E5 version (`8f835a8a25502ded085251d2749b0aa645b7ea9d`). The write had a modification-time guard, and afterwards the file matched the blob in the table.
- **`CombatManager.cs` and `CampusScreen.cs`** keep their byte-order marks.
- **Godot will generate** `.uid` files for `CombatManager.Exam.cs` and `HallSet.GrandHall.cs` when the project opens. Commit them with the scripts.

## 7. Checks

- **Lexer:** all 14 changed or new C# files pass. The only members lost are the six meant to go: `ExamPanel`, `ExamOpenPanelId`, `ExamFailedPanelId`, `FacultyNameFallback`, `SchoolName` (in the director) and `FacultyNameFor`. Nothing references them.
- **Declarations:** every repo name the new code uses is declared, with the access it needs (for example, `Charters.GrandHallId` is public where `DeclarationService`'s is private).
- **Partials:**
  - The Grand Hall's 99 members share no name with the Ceremony Hall's 127.
  - `CombatManager.Exam.cs` shares none with the 32 other `CombatManager` partials.
- **Data:**
  - All seven JSON files parse and round-trip.
  - No recipe id, quest id or chronicle panel id is duplicated.
  - Every line token has lines, defaults last.
- **Pages:** 84 rendered from the data (7 schools, each possible teacher and the default, fitted and not, both pages), with no token left literal, nothing outside ASCII and no em dash.
- **Grand Hall:** the layout check in section 2 found nothing.
- **Em dash:** none on the PC, either grep.
- **G1:** the lexer passes on `DisciplineExam.cs`. `CompanionRoster.RunRosterIds`, `PlayerSession.IsOnExpedition`, `EquipmentLoadout.BuildForRun` and `CycleState.Armory` are declared and public. The armory is read as `save?.Cycle?.Armory`, because `GuildSaveData.Armory`'s getter dereferences `Cycle`.
- **Not verified:** nothing has run in Godot. These rest on reading the code:
  - that the Grand Hall reads as intended (nothing of it has been seen)
  - that `Unit.Stats` is built from `StartMaxHealth` by the time the enemies stand (`_Ready` runs at `AddChild`)

## 8. Test after `dotnet build`

1. **Campus debug panel, "Assert Prologue",** with a save loaded: PASS, now with "14 exam page(s)".
2. **A school's row, gate met:** "Sit the practical" opens the teacher's page under the row. The Frost Plate with Elara Stormcaller teaching opens "Elara Stormcaller shoves the apparatus the last yard into place with her boot." The fitting paragraph shows only when the wizard has equipment.
3. **Begin:**
   - The log reads `[Prologue] Launching prologue_practical_<school> (deck folio, mode , map grand_hall, back to ...)`. It reads `grand_hall_frost` for the Elementalist.
   - The hall builds, and the log reads `[Hall] The Grand Hall, tier N: 40.9 x 31.6 m around a 30.9 x 15.2 m examination floor, ...`.
   - The hearth flickers. The motes in the south windows' light do not move.
   - The west wall shows the Roll, a line per past cycle, and a frame per charter seat.
4. **With equipment** (anything equipped on the wizard in the Armory, no expedition needed):
   - Opening the page logs `EquipmentLoadout: Built loadouts for N unit(s).`
   - The page's plate or mend number matches the fight's.
   - In the fight, the log reads `[Exam] korro_<apparatus>: health A to B, ...`, and the action log reads "── The apparatus is fitted to you. ──".
   - The apparatus's tooltip shows the fitted plate or mend.
5. **Miss:** the miss page shows the Register's note in the teacher's hand, then their word.
6. **The quest log:**
   - "First Goal" is the first Eternal heading, with "As Intended: <School>" for the founding intention. Nothing shows for Adept or unstated.
   - The undiscovered count does not include the other six.
   - Declaring the school completes it, with the done text.
7. **The prologue's own practical** is still in the Ceremony Hall, unfitted.

## 9. Decisions I made, with reasons

| # | Decision | Why |
|---|---|---|
| D1 | The pages are chronicle story data shown by a new `ChronicleScheduler.Page`, not prologue panels with code tokens. | E2 needs a line per school and per teacher. The chronicle already matches lines on arguments, holds the teachers' names (`{faculty_name}`) and drops empty paragraphs. One public method reuses it, and writes nothing. |
| D2 | The briefs keep the prologue's mechanics paragraphs word for word, restaged for the hall. | They are the tuned teaching text, and the exam is the same fight. Only staging and attribution change, plus the four edits in section 1. |
| D3 | The setting names "an examination apparatus of Master Korro's pattern", with no model number. | Canon puts the fourth model in the Academy's hall on Commencement morning (R30). Where the guild's comes from is not canon. "Pattern" claims nothing. My first draft's "the third model, which never left this hall" invented a history, and is dropped. |
| D4 | The miss page has the Register write the note "in the hand of" the teacher. | It is canon that the Register writes what is said in the speaker's hand. It also reads right for every teacher, including the fallback name "someone who stayed", which cannot open a sentence. |
| D5 | Kassian has no teacher line, so the default speaks for him. | He has no resolution arc (he is the finale), so an Allied Astrologer is not a state the campaign is built to reach. The faculty rule only allows it in principle. |
| D6 | The Grand Hall is one room size at every tier. The tiers change its dressing (row 2, the dais, the chairs, the banners, the charters). | The camera and the board stay the same at every tier, and tier 1's bare band reads as room to grow. |
| D7 | The exams keep the Ceremony Hall's board, anchors and obstacles. | The practicals were tuned on them: the swing arm's range, the frame's walk and the six-hex start. |
| D8 | The board is darker flagstone in an oak floor. | It sets the board apart from the room, and the Tiller's "Stone floor" stays true. |
| D9 | The south light lands on the tables, never the board. | It is the Ceremony Hall's rule (D13 there): the board stays readable. |
| D10 | The fitting is computed once, from the loadout combat applies, and carried to the fight. The pages and the fight both read it. | The brief's numbers and the fight cannot disagree. |
| D11 | Health scales with mana and spell damage. Blows scale with health and shield, plus armor. A plate grows by spell damage, and a plated apparatus's health ignores it. | Each bonus is met where it lands. Spell damage is a flat add per blow, and so is a plate. More mana is more casts. More health and shield is more blows survived. Armor takes a flat amount off each blow. |
| D12 | The fitting is capped at threefold health. | A geared wizard should still be able to pass in the practical's rounds. |
| D13 | Practice dummies are not fitted. | They are the rack's material. The Necromancer's verb is using them, not breaking them. |
| D14 | The first goal's steps are live counters, and a declared school counts every step. | A flag would leave a school declared before the exams (or grandfathered) forever incomplete. |
| D15 | The six locked first-goal quests are not counted as undiscovered. | They are not rumors. Each save can only ever see one. |
| D16 | "plowshare", in the prologue's brief too. | House copy is American spelling. It was the one British spelling in the text these pages reuse. |
| D17 | G1 builds the loadout when the page opens, as well as at launch. | The page prints the fitted numbers. Built only at launch, the page would read the old loadout and the fight the new one. The cost is one log line each time the page draws. |

## 10. Risks and rulings needed

**The strongest case against the Grand Hall** (moderate confidence): long tables, school banners, a hearth and a hammerbeam roof are a medieval great hall. That is close to the vocabulary you asked the Ceremony Hall to move away from ("less directly hogwarts main hall").
- The tables and banners are the building's own canon (`grand_hall.json`), not mine.
- The hall differs from the one you named: no high table (a lectern and the Roll instead), no candles in the air, an ochre and oak palette, the banners on the walls rather than over the tables, and the banners undyed until earned.
- It is still the riskiest look in this pass, and no one has seen it.

**Smaller risks:**
- **The fitting is a model, not a measurement** (moderate confidence). The Enchanter's Geas (6 a move) and the glyphs' damage may not grow with spell damage. If so, a fitted Walking Frame is harder than its peers. The table in section 3 is where to look first.
- **The exam pages are long inline:** the Swing Arm's opening page is now 7 paragraphs (8 when fitted). The R7e note stands: a narrative panel would read better, and needs a choice-aware verb on both hosts.
- **Invented details,** listed so your text pass can strike them:
  - the stilled motes
  - the Roll's school marks
  - the banners' dyeing rule
  - Master Korro's "pattern"
  - every companion line, which goes beyond its one-line backstory: Elara's "People shot at me until I learned", Maren's thin ledger, Fenna's back panel, Seraphine initialing the page, Ondrej's two columns, Isolde's itinerary, Bram Thistlewade's cuttings

**Ruled later the same day** ("G1, default. G2, default. G3, Keep for now. G4, default. G5, Default."):

| # | Question | Default offered | Ruled |
|---|---|---|---|
| G1 | Build the wizard's loadout when an exam launches (`EquipmentLoadout.BuildForRun` with the run roster, as a deploy does), so the exam fields and is fitted to the equipment the Armory shows? Before, it used the last-built loadout, or none on a fresh boot. | Yes, when no expedition is underway (mid-run, the run's loadout stands). | **Default.** Built: `DisciplineExam.Fitting`, at the page and at launch (section 3, D17). |
| G2 | The teachers' lines and the restaged briefs (section 1). | Keep as drafted until your text pass. | **Default.** |
| G3 | The Grand Hall's look: keep the guildhall, or move further from the great-hall vocabulary (tables crosswise, no hammerbeams)? | Keep, and tune from your screenshots. The tones are constants at the top of `HallSet.GrandHall.cs`, and the floor's are in the recipes. | **Keep for now.** |
| G4 | Banners at tier 3: dyed only for declared schools (as built), or all eight dyed? | Dyed when declared. It shows progress on the wall. | **Default.** |
| G5 | The fitting: keep the formula, or tune per practical after playtests? | Keep. Tune from playtests, starting with the Walking Frame. | **Default.** |

**Still open from before:**
- T1 to T4 (`docs/prologue_founding_and_checklist_v1.md`). T2 defaults to yes and is unbuilt.
- H10 and H1.
- The copy pass for `docs/prologue_script_v1.md`.
- Slice 3 (C6), the Remembrancer's Hall anchoring, A1, RevealPois.
- The `TerrainNoiseAmplitude` cleanup.
