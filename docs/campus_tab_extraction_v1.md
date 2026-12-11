# Campus tab extraction — plan v1

Turns `CampusScreen.cs` from a 3,400-line god object hosting nine tab bodies into a shell
hosting independent panels. Prerequisite for the tab bar being *deletable* rather than
something the 3D campus map has to replace wholesale.

**Phases 0, 1 and 2 are DONE (2026-08-03). `CampusScreen.cs`: 3,401 → 1,321 lines.**
All eight extractions verified in-engine by the user.

---

## 0. The measurement that decided the approach

Field-ownership analysis across all nine tabs found **every private field owned by exactly
one tab** except `_campusNarrativePanel` (Quests + Council), which is a screen-level service.
Two apparent overlaps were false and are recorded so nobody "finds" them again:
`_loreContainer` had already been consolidated into `BuildQuestsTab`; `_scriptoriumList` is
built inside `BuildExpeditionTab`, not the Campus tab.

Extraction was therefore mechanical, not archaeological. **Move the code before redesigning
any of it** — that rule held for all eight commits.

---

## 1. There are NINE tabs

`Guild, Companions, Campus, Expedition, Armory, Training, Records, Quests, Council`.
Earlier campus docs say six; those were written against the GitHub-synced snapshot of `main`
from 2026-06-22, before the promotion.

---

## 2. Quests and Council are NOT duplicates of their overlays

Both also exist as global overlays on the `HudManager` bar. Neither is redundant:

```
QuestLogScreen.cs   QuestLogView.BuildInto(box, save);
CampusQuestsPanel   QuestLogView.BuildInto(box, save, OnBeginCompanionMission);
```

The overlay cannot launch a companion-arc mission — that needs a narrative host it does not
have. And `CouncilScreen` (~1,400-line CanvasLayer) shares **no** renderer with the Council
tab; they are two independent implementations. Reconciling either is design work for the map
redesign, not a dedup. Do not assume either side is a superset.

---

## 3. Phase 0 — DONE: one lore renderer

`RefreshLoreSection` + `PrettifyLoreId` deleted; `QuestLogView.BuildLoreInto` used instead
(the parked follow-up from session log 2026-07-18). One deliberate visual delta: the *empty*
codex stub changed font/colour, because `BuildLoreInto` styles it differently. Populated
state identical.

---

## 4. Phase 1 — DONE: the seam

**`CampusUi.cs`** — six shared helpers (`AddSectionHeader`, `MakeVBox`, `MakeMargins`,
`MakeButton`, `MakeStubLabel`, `ApplyTabStyle`), all pure, reached via file-scoped
`using static CampusUi;` so all **89** call sites stayed byte-identical.

> **Gotcha:** inside `CampusScreen` (a `Control`) bare `SizeFlags.ExpandFill` resolved through
> inheritance. In a standalone class it does not — every panel qualifies it as
> `Control.SizeFlags`. Same for `LayoutPreset` and `GrowDirection`. This bit every extraction.

**`CampusContext.cs`** — the one object a panel may reach through. Grew 5 → 9 members:

| member | added | why |
|---|---|---|
| `Save` | P1 | **property**, not a stored reference — the save object is replaced on slot switch and `BeginNewCycle` |
| `Toasts` | P1 | campus-local ToastManager |
| `ShowNarrative` | P1 | a **verb**, not the panel — showing without wiring completion fails silently |
| `RequestRefreshAll` | P1 | gold/unlock changes other panels display |
| `Host` | P1 | escape hatch for `ChangeSceneToFile` / full-screen pickers |
| `RefreshGold` | Expedition | narrow: scribing must not rebuild eight panels mid-purchase |
| `EnterStrategicMap` | Expedition | wraps `EnsureCycleWorld` + scene change |
| `BeginNextCycle` | Expedition | the most consequential call a panel can make |
| `EnsureSaveSeeded` | Guild | idempotent save seeding |

Four of nine exist for one cluster each. Worth watching; if it keeps growing, the seam is wrong.

**`BuildUI` construction order** — `_campusNarrativePanel` and `_campusToasts` are
**constructed before** the panels (so `_ctx` is valid at build time) but **added to the tree
after** them, because Godot draws later siblings on top. Splitting construction from
`AddChild` is load-bearing.

---

## 5. Phase 2 — DONE: one pattern, eight panels

**`CampusPanel`** — abstract, `Build(scroll, ctx)` / `Refresh()`. **Not a Node**: a panel holds
references to widgets it built into a container it was handed, exactly as the tab methods did.
Making them Nodes would add `_Ready` ordering and `_ExitTree` cleanup to a refactor whose
value is changing nothing.

**One pattern for all eight, revising the original plan.** The plan called for static
`BuildInto` for "stateless" tabs following `QuestLogView`. That was wrong: `QuestLogView` is
static because it has TWO hosts and must hold neither's state. The tabs have one host each, so
the precedent does not transfer, and uniformity is what lets the shell reduce to one
`Show(panelId)`. Armory settled it — three pieces of live selection state a static builder
would have had to thread through parameters.

| panel | lines | note |
|---|---|---|
| `CampusGuildPanel` | 608 | slots + identity + debug — see §6 |
| `CampusArmoryPanel` | 450 | sticky selection; unit switch resets filter to "All" |
| `CampusExpeditionPanel` | 383 | cycle lifecycle deliberately left behind |
| `CampusTrainingPanel` | 361 | empty until Training Grounds is built — correct |
| `CampusCompanionsPanel` | 171 | two refresh scopes on purpose |
| `CampusRecordsPanel` | 149 | |
| `CampusCouncilPanel` | 130 | thin host over two existing Controls |
| `CampusQuestsPanel` | 102 | thin host over `QuestLogView` |

### What deliberately did NOT move

- **`EnsureCycleWorld` / `BeginNextCycle`** — cycle lifecycle, not tab UI. `EnsureCycleWorld`'s
  own comment marks it for a future `CycleInitializer`; moving it into a UI class would have
  moved it away from that destination.
- **`EnsureStarterItems`** — save seeding, not drawing.
- **The Campus tab** — `BuildCampusTab` builds the viewport, grid, input controller and camera
  rig *and* the building list; `RefreshBuildingList` calls `LoadCampusGrid`; placement runs
  list→grid. Splitting costs two more context verbs for a panel that **dissolves in Phase 3**,
  when the map becomes the shell. Left in place deliberately.

### Refresh call-site counts were wrong four times running

Training, Council, Armory and Guild each had more refresh call sites than reading suggested
(building construction repaints Training; archmage resolution repaints Council; three sites
for Armory). Every one was caught by an assertion, not by reading. **Anchor patches on
assert-exactly-N, and prefer the bare call over an indented one** — a 16-space-indented string
is a substring of a 24-space-indented line, which silently over-matches.

---

## 6. Two bugs found (both pre-existing, both verified via `git diff` before claiming)

**`AddChild` before `Configure`.** `CampusInputController` was parented before being
configured; `AddChild` runs `_Ready` synchronously, so its NodePath fallback logged two errors
every campus load. Fixed by configuring first. General rule: **a code-built Godot node must be
configured before parenting**, or its `_Ready` must defer validation.

**Empty armory on a new guild.** `EnsureStarterItems` had exactly one call site —
`OnSlotSelected` — but two routes never pass through it: founding a guild (the empty-slot
branch early-returns to `NewGameScreen`) and `AutoLoadLast` on boot. Both land in `BuildUI`,
which called only `EnsureRostersAndBuildings`. Fixed by **folding** the two into
`EnsureSaveSeeded` rather than adding a second call — the failure mode was two seeding steps
that had to stay in sync, and a second call site preserves that shape.

Both are **initialisation-order** faults in a screen that builds itself entirely in code. The
Phase 3 shell should have one explicit ordered startup — seed save, build panels, wire input,
refresh — instead of seeding scattered across whichever handler needed it.

---

## 7. Phase 3 — next

`CampusScreen` becomes a shell owning the tab bar, the 3D viewport, toasts, the narrative
host, and one `Show(panelId)`. The tab bar and the campus map become two selectors calling the
same method, at which point the bar is deletable rather than replaceable.

Open items it should absorb:

1. **`Building.HostsSystem` still has no consumer.** Authored on the five foundational
   buildings (`guild`, `expedition`, `companions`, `armory`, `deck`) precisely so the routing
   table lands as data. Phase 3 is where `CampusLocationRegistry` reads it.
2. **Slots and the debug panel lift out of `CampusGuildPanel`** to the Menu overlay. They are
   chrome — a building cannot host "load a save".
3. **The Campus tab dissolves.** Its grid fields are promoted to shell fields in place; the
   building list becomes placement on the map.
4. **One ordered startup sequence**, per §6.

## 8. Housekeeping

New `.cs` files need their `.cs.uid` siblings, which Godot generates on next project open —
commit them alongside.
