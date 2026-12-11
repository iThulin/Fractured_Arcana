# The Register v1: the guild's babbling book

**Status:** Ruled 2026-10-02 (Magos): Option B, a guild-wide character, chosen for the continuity it gives the whole game. **Name ruled: the Register** (the Commencement Register). **The stated intention is adopted** (canon in `docs/narrative_frame_addendum_r7_register.md`). The Arcanist's Bench is its combat form (`docs/class_identity_arcanist_v1.md` §2).

## 0. Risks, and what limits them

- **Exposure multiplies annoyance.** One grating line per turn across a 40-hour game is worse than no narrator at all. The synthesized portrait voice was already removed for this reason (2026-09-18).
- **Scope creep.** A narrator touches every screen.

**Limits:**
- Text only.
- Rate-limited (§4).
- Separate mute toggles for flavor and for explanations.
- Every line is data, not code.
- Phase 1 is only the onboarding work the game needs anyway (the gap audit's biggest hole). The Register gives that work a voice instead of adding a separate tutorial system, so B *reduces* total scope.

*Moderate–high confidence.*

## 1. Fiction

The book the Provost was writing graduates' names into.

> **PROVOST:** "Step forward and be written."

The Sundering stopped it mid-sentence: yours. It is inside the Long Second with you, so it persists across every timeline, like the shards and the Regalia (narrative frame R5). It can't finish a sentence, so it keeps starting them. That is the babbling.

- It is the physical record of R6, the unfinished conferral. **Declaring a discipline is the Register finally finishing a line** (§2, R3).
- **Its first entry is your stated intention,** written in the margin at the Beat 1 trial (addendum R7b). It is the last thing the Register wrote before the Sundering.
- Possible tie to the Erratum, who hid you "inside a choice he never made": the Register is where that choice is written down, half-finished. Optional; for the lore pass.
- "The Errata" was rejected as a name: too close to **the Erratum**.

## 2. Roles (phased)

| # | Role | What it does | Existing hooks |
|---|---|---|---|
| R1 | **Onboarding narrator** | A one-time explanation the first time each mechanic appears, for every school and system. Flags live in `EternalLedger`, so explanations never repeat across cycles. Every note can be reread later from the Card Library and `StatusCatalog`. | Quest toast pattern, `StatusCatalog` |
| R2 | **Continuity across cycles** | On unmaking, and at the start of each new timeline, a short "new reading": what carried over, what changed, which echoes were seeded. This makes the cycle-2 systems visible. | `EchoSeeder`, rotation, `HeraldReport`, `RunEventLog` |
| R3 | **Declarations and the stated intention** | When `DeclarationService` declares a school, the Register writes the line (the conferral finishing), using the narrative frame's canonical conferral copy as written. It also speaks the stated-intention callbacks (addendum R7b). | `DeclarationService`, Grand Hall, `EternalLedger.StatedIntention` (new) |
| R4 | **Arcanist leaves** | Combat pages, Pen, Babble, the memorized page. | `docs/class_identity_arcanist_v1.md` §2 |
| R5 | *(later)* Sortie annals | The in-world voice of the run log. | `RunEventLog` |

## 3. Voice

Ceremonial and archival. Fussy about procedure and form. Starts formal sentences and trails off. Uses the frame's stillness and ink vocabulary (unfinished ink, the margin, the minutes, struck through), never clocks. Follows the naming vocabulary: disciplines are conferred, named, declared. **Not** Aurel's voice: Aurel can recognise it in his own dossier lines (optional).

Sample lines (placeholders, tone only):
- *"Be it recorded that the candidate— that the candidate has once again stood in the fire. Noted. Not approved."*
- *"Steam. Fire and frost, entered together, neither yielding. The minutes will reflect that the room can no longer see."* (first reaction)
- *"An attack deferred is not an attack excused. It will arrive. Stand elsewhere."* (first Defer)
- *"You have borrowed against the hour. The hour keeps accounts."* (first Overdrawn)
- *"Penned. Do not leave me holding three; I am not built for silence."* (first full leaf)
- *"A new reading. The sky has rewritten the—"* (start of a new timeline; the summary follows)
- *"As intended. Let it be written—"* (first declaration matching the stated intention)

## 4. Bark system

- **Data:** `Data/Register/barks.json`. Each entry: trigger key, conditions, lines, `once` or a cooldown, priority, and category (`explain` or `flavor`).
- **Priority:** `explain` > combat comment > flavor.
- **Rate limits:** at most one bark per combat turn; at most one per screen visit outside combat; `explain` notes may queue, and show one at a time.
- **Toggles:** "Register commentary" (flavor) and "Register explanations" (onboarding), set separately.
- **Persistence:** `once` flags live on `EternalLedger` (they cross cycles); cooldowns are per session.
- **UI:** a small book glyph docked in a corner of campus, strategic and combat screens. Notes open as a margin slip in `UITheme` colours. No portrait art needed, which matters given the art gap.

## 5. Initial explanation triggers (R1, first pass)

| Area | Triggers |
|---|---|
| Combat basics | First fight: draw, mana, movement, the two halves; first Reflex window; first tile-locked enemy intent |
| Elementalist | First reaction (each of the six gets a short note), first burst |
| Chronomancer | First Defer, first Advance, first Overdrawn, first matured schedule |
| Arcanist | First Pen, first Babble warning, first recital |
| Other schools | Added as each class identity doc is ruled |
| Strategic layer | First negotiation, first council, first field-party posting, first waystone, first lunation pass |
| Cycle | First unmaking, first new reading (R2), first declaration (R3) |

## 6. Build phases

1. **Bark system plus R1 combat basics and the ruled schools' triggers.** This is the onboarding foundation.
2. **R4 Arcanist leaves**, using the same bark system.
3. **R3 declarations, the stated-intention choice in Beat 1 and its callbacks, and R2 new readings.**
4. **R5 annals**, later.
