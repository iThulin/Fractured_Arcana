# Standing Orders O2: chapter I, the last fire

**Status, 2026-11-02:** decided under the standing delegation (D166 to D174); no new rulings needed. Built behind a per-guild debug switch until the arc can be walked end to end (O6). Written to the Windows checkout at about 12:55 your time, over `62a17c0` plus O1b; see `claude/session_log_2026-11-02_o2_chapter_one.md`. Grounded in a read of the founding's code over `62a17c0` plus O1b: `FoundingStage.cs`, `PrologueDirector.cs`, `DefaultDirections.Founding`, `StageDirection.Pose`, `NewGameScreen`'s founding, the prologue's panels, and Legible's trigger in `ExpeditionManager`.

Chapter I as designed is section 4.1 of `docs/standing_orders_first_reading_v1.md`. This doc says how it is built and where it differs.

---

## 0. The counterargument

Chapter I changes the one path every new guild walks: the Anchorhold, the Grand Hall, the Door. The rest of the arc does not exist yet. A guild that walked chapter I now would come out of the gate into an interval it cannot finish: the home shut, and three of the quest's five steps reachable only from the debug panel.

The answer:
- chapter I is built behind a switch written on the save (D166), so every other guild founds exactly as today;
- it reuses the founding's stage and shots, with no new direction sequences (D167), so the direction scene you author needs no change;
- each beat resumes after a quit (D171).

---

## 1. What the reading found

- **The stage is already there.** `FoundingStage` is the Grand Hall's scene: a lens, your puppet, five sequences (open, west, take_lectern, door_wait, go_out), three cues for the hall's beats (the name, the Register, the Roll), two panels (the founding, the Door), and a resume path.
- **The same condition sends a guild to chapter I.** `FoundingDue` holds from the Anchorhold until `prologue_complete`. Chapter I ends at "Go out.", which sets `prologue_complete`, so no change is needed now. O6 adds a second condition for chapter V (the door set, the founding not done).
- **`Founded` counts `prologue_complete` as founded** (for saves from before S4). For a guild on the arc that would draw the Roll of Cycles' line during the interval, before any founding.
- **The full skip (the recap) sets `prologue_complete`.** For a guild on the arc it has to stop short of the gate.
- **Brannoc's greeting is already canon**, in I-11 ("Strangers"): "It is, word for word, what he said on the first morning of the first reading." In the arc he first says it at the gate, before the first reading. That is a copy pass item.
- **Legible is guarded by its own flag** (`chronicle_first_sortie`), so playing it at the gate first means the first sortie passes it over.
- **Posing a sequence seeks it**, so the founded resume path's pose is reused for chapter I's resume.

---

## 2. Decisions

- **D166. Chapter I is built behind a per-guild switch** until the arc can be walked end to end (O6).
  - Debug Mode's **Walk the Arc** (PROLOGUE) is for the next guild you found, like Unlock All Classes.
  - The founding screen writes it onto the save as `interval_arc` (`Interval.ArcFor`), so a quit keeps it.
  - Guilds without it found in the Grand Hall as today (S4), then walk the first lunation.
- **D167. The first visit is the founding's stage and shots, with two beats left out.** No name cuts itself into the lintel, and the Roll takes no line. The Register is still set down on the lectern. No new direction sequences.
- **D168. Three new panels in `prologue.json`:**
  - **The Statutes** (`prologue_statutes`): the first visit and the statutes, from section 4.1's draft. "Take a light from the hearth." lights the lantern (`interval_lantern`).
  - **The Door**, amended, as its own entry (`prologue_the_door_arc`): the four paragraphs, and Brannoc's paragraph before the Register's. "Light the hearth." lights the bastion (`interval_hearth_lit`).
  - **The Helm** (`prologue_the_helm`): Brannoc's greeting, and "Go out.", which sets `prologue_complete`.
  - The old Door stays for guilds without the arc until O6. Until then the copy pass keeps the two Doors in step.
- **D169. "Go out." begins the interval** (`Interval.Begin`): the moon is held, the route is placed, and the castle stands on the road. Then the lens comes down onto the page, and Legible plays as the bastion first crosses the edge (moved from the first sortie). The map rises from the castle, behind the curtain "The Summer Road".
- **D170. The quest enters the log at "Go out."**, with the fire already done. The statutes name the four needs in the panel. The log cannot be reached inside the hall anyway. Section 4.1's "The quest opens" is read as the story's beat, not the log's.
- **D171. Each beat resumes after a quit.** `PrologueDirector.ChapterOneStep` reads the flags: the statutes, then the Door, then the Helm. Back after the lantern, you stand at the lectern for the gate.
- **D172. The full skip lands at the gate with the lantern lit** (a guild on the arc). The recap writes the Anchorhold seen and the lantern, not `prologue_complete`, and its choice reads "To the gate." The city then sends you to the Grand Hall stage, which opens at the Door.
- **D173. The interval's skip (U17) is offered at the gate**, before the Door, where `StandingOrders.SkipOffered` allows it. Taken:
  - the guild is founded at once (the founding's flag and `prologue_complete`), and the orders count as adopted;
  - the interval counts as skipped and over (`StandingOrders.Skip`);
  - the map rises from home, as for a guild without the arc.
  O6 adds the rest of the arc's end state (the quorum, the feast).
- **D174. Debug: Rehearse Chapter I** plays the first visit, the gate and Legible on the current guild, with nothing applied, then back to the city.

Also: **`Founded` reads only the founding's own flag for a guild on the arc**, so the gate's `prologue_complete` does not draw the Roll's line before the founding.

---

## 3. The flow (a guild on the arc)

1. The walk-out, the Anchorhold ("Walk to the Grand Hall."), as today.
2. The Grand Hall: the doors shot (no name), the west end (the Register set down, no Roll line).
3. **The Statutes.** "Take a light from the hearth." The lantern.
4. The direction's wait, then the gate. If the interval's skip is offered, it is asked here.
5. **The Door**, amended. Brannoc stands from the bastion's step. "Light the hearth."
6. **The Helm.** "'Brannoc Helm.' ... Where to?" "Go out." The prologue completes, and the interval begins.
7. The lens onto the open page. **Legible** ("Onward.").
8. "The Summer Road". The map rises from the castle on the road. The Next line reads the store (O1b).

---

## 4. Files

| File | Before | After | What |
|---|---|---|---|
| `Data/Encounters/prologue.json` | `8daf18e` | `e5951b4` | the three panels |
| `Data/Encounters/founding_stage.json` | `e4e7373` | `fe9b1df` | the arc's curtain out ("The Summer Road") |
| `Scripts/Systems/Prologue/FoundingStage.cs` | `9834c48` | `ba3ccb4` | chapter I's mode: the first visit, the statutes, the gate, the skip offer, "Go out." onto the road, Legible, the resume, Rehearse Chapter I |
| `Scripts/Systems/Prologue/PrologueDirector.cs` | `166b900` | `37b391d` | the panel ids and flags, `ChapterOneStep`, `Founded`, the recap to the gate, `SkipInterval`, `ForceComplete` for a guild on the arc, the curtain's title, the assert |
| `Scripts/Systems/Tutorial/Interval.cs` | `f2c3b44` | `ced27d1` | `ArcFlag`, `ArcFor`, `MarkArcForDebug` |
| `Scripts/Data/SaveState/PlayerSession.cs` | `b48f56d` | `adfb255` | `DebugWalkArc` |
| `Scripts/UI/NewGameScreen.cs` | `1548dd3` | `9acb7c9` | the founding writes the arc onto the save |
| `Scripts/Systems/Campus/CampusGuildPanel.cs` | `f4d39fe` | `e06e53b` | Walk the Arc, Rehearse Chapter I |

No new save struct: the arc and its beats are flags on the ledger.

---

## 5. The assert (in Assert Prologue, and on the hall's first load)

1. The three panels are there, each with one choice that sets its flag.
2. On scratch saves, each beat resumes where its flags say.
3. The recap lands a guild on the arc at the gate with the lantern lit, and leaves every other guild's recap as it was.
4. A guild on the arc is not founded by the gate's `prologue_complete`; a guild without it still is.

---

## 6. Found while reading

- I-11 calls Brannoc's greeting "what he said on the first morning of the first reading". In the arc he says it at the gate, before the first reading (copy pass).
- The old Door and the amended Door duplicate four paragraphs until O6 retires the old one.
