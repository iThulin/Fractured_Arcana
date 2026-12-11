# Session Log — 2026-07-23 — Companion arcs complete: all 20 companions

**Commit:** `d7e5deb`. Follows `claude/session_log_2026-07-23_roster_sustainability.md`.
User request: expand out the remaining arcs now. Result: **full coverage — every
companion in the roster (16 original + 4 new) has an authored arc.** Mission pool:
101 encounters. All refs cross-validated, 180 flags unique. Pure content on the
existing delivery seam — one code touch (Isolde's unlock).

## Code
- **CompanionUnlocks.Sync** — `isolde_marrec` now unlocks at **Favored standing
  at any court** (`Council.Courts.Values.Any(Band() >= Favored)`), fitting her
  "released as repayment of a Major favor" story. Her unlockCondition text
  updated. The last unreachable companion is reachable.

## The 12 new arcs (each: 3 stages + 1 remembrance variant + 1 reprise)

| Companion | Arc | Spine |
|---|---|---|
| Elara Stormcaller | **The Burned Charter** | The mission gone wrong named at a burn scar → the survivor who says "you're the only one who ever came back to wear it" → a new charter, one clause: *Nothing the fire can't give back.* Variant: she knows the meeting is survivable. |
| Fenna Boltwright | **How It Works** | Formally requests to dismantle the anchor (no) → fixes a warding engine by keeping its 200-year-old promise → withdraws the request and becomes *machinist to the held moment*. Variant: her own instrument readings from a lost rendering. |
| Isolde Marrec | **The Retainer's Release** | The patron's read-ahead letters → her replacement-watcher caught using her own technique → burning nine years of correspondence inside the Second, where the sky cannot read. Variant: the ash smudges the redeal couldn't erase — "he missed a spot." |
| Kael Ashblade | **Round Four** | Why he counts in rounds → the unsummoned elemental, round four, a bell rung fair → training recruits under the campus bell ("refusing to make it easy" = lesson one). Variant: the rematch as exhibition match. |
| Ondrej Vael | **On Loan** | His secondment papers and the blank where his entry should be → doctrine amended mid-cascade ("someone document ME") → a two-sentence petition to Aurel; the reply strikes "freely" as *redundant — no other basis was ever entered.* Variant: Aurel annotates across renderings. |
| Sable Voss | **The Eighteenth Way** | The seventeen as inventory of restraint → the beast that saw her, twenty paces, the appointment kept → the seventeen run backwards as campus warding. Variant: both of them remember. |
| Torrin Ironward | **Putting It Down** | Nine years of spear arithmetic → winter barley from the burned village planted in held light → the bracket by the door. Variant: the barley from a lost rendering already growing in his own rows. |
| Yara Ellswood | **The Other Way** | The pre-written surveys (the Astrologer's hand wearing a crown stamp) → warding the grove she was marched away from → the guild oath, three words: *WE LOOK. ALWAYS.* Variant: your briefing already filed in her own hand. |
| Odile Vantrec | **A New Banner** | The granary road, forty-one wagons → the resettled who still muster for their Marshal → guild colors with a grain-sheaf canton on the empty gatehouse pole. Variant: "roofs remember being counted." |
| Petra Quillane | **The Borrowed Hand** | Entry forty-one in her own hand ("you are keeping your mind in more than one place") → the witnessed note to her next self → the reply from a PREVIOUS self; the correspondence goes backwards. Keeper of the Correspondence. Variant: entry forty-two, signed *love, us.* |
| Harl Denner | **The Opened Door** | Thirty years guarding an unknown → viewing the fragment standing up, warden's inspection of its new post → Warden of the Anchorhold ("the best door I've ever seen"). Variant: his knees remember a last watch never stood. |
| Tamsin Greywood | **Material** | The saga (*The Guild That Argued With the Sky*) → the chapter she skips (House Greywood, lost to arithmetic; "carried, not kept") → one shelf in the frozen wing where forgetting can't reach. Variant: her completed saga already on the shelf, with a note: *finish it yourself, coward. — T.G.* |

Emergent cross-texture (deliberate): the campus accrues its cast — Dagny's Round,
Sable's web, Odile's gate, Harl's doors, Miro's dreams at the gate, Torrin's field,
Fenna humming at the anchor, Petra's post office, Maren's readings, Tamsin's shelf.
Multiple arcs converge on "the Second as the one thing the unmake can't take,"
which is the game's thesis doing its job.

## Verify in Godot
Build; console should log `CompanionArcLoader: 20 arc(s) loaded` on Quests-tab
open. Spot-check one new arc end-to-end (Kael unlocks at 2 combat wins; his
stage 1 is party-gated expedition). JSON-only content otherwise — main compile
risk is the one CompanionUnlocks edit (CourtStandingBand comparison).

## Remaining
- Ripples + echoes content (the last dormant machinery).
- SwayResistance tuning, resolution boss difficulty, walkable campus.
- Portraits for the 4 new companions (art side).
- Remembrancer's Hall build (anchor choice at unmake — arc data fields all ready).
