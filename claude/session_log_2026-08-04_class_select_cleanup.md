# Session log — 2026-08-04 — Class-select cleanup (post-playtest, three rounds)

Bound to **mac-lan**, working tree on `main` at `84269fc` (uncommitted). Three
rounds in one day: minimal founding screen (ruled back) → browser with lockout +
the real bug found → confirm gate + text trim.

## Round 3 rulings (final form)

Playtest of round 2 confirmed the Guild tab works. Two refinements ruled:

1. **A locked selection must not be confirmable.** With a 🔒 school selected, the
   "Found the Guild" button is now **disabled**, its text becomes
   "🔒 <School> is locked", and its tooltip explains the Adept start. Selecting
   Adept re-enables it. A belt-and-braces guard in `OnConfirmPressed` rejects a
   stale click with the same message via `ShowError`. `StylePrimaryButton` gained
   an explicit `disabled` stylebox + `font_disabled_color` — the button now
   spends real time disabled and the engine-default grey read as broken.
2. **The Disciplines section had too much text.** The intro paragraph is now two
   short lines; the Adept row reads "Always yours."; and each school is **one
   line**: glyph (✦/→/🔒) + name + `Teacher ✓ <name> / — · Mastery x/y ·
   Grand Hall ✓/—` (declared rows: "Declared · Mastery n"). The per-school prose
   blockers ("No one here can teach…") are gone — the checklist carries the two
   facts that matter: unlock status and teacher presence. The Declare button
   still appears only on eligible rows.

Note: the round-3 adversarial subagent died to a session usage limit mid-review;
verification was completed by hand instead (confirm-button build order vs
UpdateAll, no stale locals, flattened-region integrity, balance parse). One
finding from that manual pass produced the disabled-stylebox fix above.

## Round 2 ruling (superseded round 1)

**"I liked the last class select better — just add a lockout to the other
classes."** The founding screen is the 8-school browser with an explicit lockout:
non-Adept schools render `🔒 <name>` dimmed; Adept renders gold with "· you begin
here"; the locked detail line names the Grand Hall path. Confirm still founds
Adept (A1 unchanged). The round-1 minimal screen is dead.

## THE ACTUAL BUG — the Disciplines section had never rendered

Playtest screenshot showed the section header with nothing under it, on every
save state. Root cause: **`CampusGuildPanel.Refresh()` had zero call sites.**
`CampusScreen.RefreshAll()` called `_guildPanel.RefreshSlots()` directly (slots
only — why slots worked), and the tab-switch refresh switch had cases 3–8 but no
`case 0`. So `RefreshGuildIdentityPanel`, `RefreshGuildResultPanel`, and
`RefreshDeclarations` — built in the progression session — had **never executed
in any build**. Fix: `RefreshAll()` → `_guildPanel.Refresh()`; tab-switch gains
`case 0`. Confirmed working in round-3 playtest screenshots.

## Three latent defects exposed by wiring it (round 2, all fixed)

1. **`RefreshGuildResultPanel` consumed `RunResultData` while rendering** — and
   `Refresh()` fires twice on campus boot, so the last-expedition banner rendered
   for one frame and was destroyed by its own second call. Fixed with
   consume-then-cache (do NOT just drop `Clear()` —
   `StrategicView.ResolveReturnedWarfrontIntervention` depends on `HasResults`
   being consumed per run).
2. **`UpdateSchoolCards` clobbered the lockout palette before first paint** —
   `BuildUI` ends in `UpdateAll()`. The update method now mirrors the palette,
   and (round 3) also drives the confirm-button state.
3. **Between-cycles loads reported Elementalist as declared.** `CycleState`'s
   field initializer is `"Elementalist"`; `LoadFromSlot`'s fresh CycleState now
   sets `SelectedSchool = DeclarationService.StartingSchool` explicitly.

## Files (5 total across rounds 2–3, md5-verified both sides)

- `Scripts/UI/NewGameScreen.cs` — restored 802-line browser + lockout palette
  (BuildSchoolCard AND UpdateSchoolCards) + round 3: `_confirmBtn` field,
  `UpdateConfirmButton` (disable + "🔒 <School> is locked" + tooltip), stale-click
  guard, disabled stylebox. SchoolData canon warning stands: **"Ondria Vell"
  et al. contradict roster canon — lore pass before reuse.**
- `Scripts/Systems/Campus/CampusScreen.cs` — the two Refresh wiring fixes.
- `Scripts/Systems/Campus/CampusGuildPanel.cs` — result-banner cache; Disciplines
  section: short intro, tally, "Always yours." Adept row, one-line school rows.
- `Scripts/Data/SaveState/SaveManager.cs` — between-cycles SelectedSchool fix.

## First-launch checklist (round 3 deltas)

1. New game → select a locked school: confirm button disables and reads
   "🔒 <School> is locked" (dim panel, not engine-grey); select Adept: button
   re-enables as "Found the Guild"; founding works.
2. Guild tab → Disciplines: two-line intro, tally, one line per school; locked
   rows show `Teacher — · Mastery 0/8 · Grand Hall ✓`; no prose blockers.
3. (Carried) between-cycles Elementalist check; declared school unlocks the
   cycle picker; expedition banner survives tab switches.
