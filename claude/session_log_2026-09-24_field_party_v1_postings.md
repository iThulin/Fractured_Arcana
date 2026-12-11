# Session log, 2026-09-24: Field Party v1, postings and detachments

Appended to `docs/session_log_2026-09-21_expedition_v2_step1_data_layer.md` in the repo as increment 14. Mirrored here.

---

# Increment 14: Field Party v1, postings and detachments

Built 2026-09-24 against the Mac working tree (uncommitted increments 13 and
13a underneath), to `docs/field_party_task_force_spec_v1.md`. The five taste
calls in spec section 12 were taken as recommended: overseer-by-fiat and the
castle's depot siege retired, overrun in Hostile ground only, envoy at half
gold (not built this pass), the ally's echo every third moon, the second
party at Grand Hall III (not built this pass).

## What the spec met on arrival

The spec was written against `main` at 19678d5. The working tree had moved
under it: increment 13 replaced the lunation with a day clock, retired the
dive budget, and turned `FieldWork.Tick` into `StepDay` with `WorkDaysLeft`.
Nothing in the spec's shape changed; its durations are now days (a survey is
`3 * DaysPerLunation`), its per-moon costs and effects fire in
`RunLunationTick` where they always would have, and "costs a dive" became
"costs the days the dive eats", which the deploy path already charges.

## Built

**Data (additive, no version bump).** `FieldParty.ParentId`, `WorkStalled`,
`WorkProgress`, `WorkSide`; `ShardZone.Surveyed`. Round-tripped in
`FieldExpeditionSaveAssert`, including a detachment with a parent, because a
detachment that deserialises with an empty `ParentId` becomes a phantom party
the roster will offer to march.

**`FieldPostings.cs` (new).** The catalogue and the effects. Four kinds:

| Kind | Site | Supplies a moon | Runs | Effect at the new moon |
| --- | --- | --- | --- | --- |
| garrison | Secured staging point, or a guild depot | 2 | until stopped | first able member becomes the depot's overseer; an outpost cannot be overrun |
| survey | discovered shard zone, not surveyed, shard not taken | 3 | 84 days | one more ring of the footprint Explored, +6 splinters; on completion the whole footprint and `Surveyed = true` |
| hold | a kingdom warfront's focus tile | 4 | until stopped | `Advance` shifts 3 per able body (cap 9), Defend or Aid; every third moon an echo to that court |
| siege | a discovered depot the guild does not hold | 4 | until stopped | opens or maintains the player siege: +12 plus 4 per body (cap 24) against the shipped 15-a-moon wane; at 100 the depot flips through the Seize path |

`OptionsAt` returns only what the tile allows, which is what hides the verb
rather than greying it. `Begin` posts the whole party (the party itself goes
Working) or a subset (a detachment is made). `Stop`, `Collect`, `Recall`,
`CanCollect`, `CanRecall`. `TickLunation` pays, rolls, works, in that order.

The player-siege arithmetic was read from `SupplyCacheSystem.Tick` before the
numbers were chosen: a player-laid siege wanes 15 a moon and NEVER resolves on
its own (the loop `continue`s past `ResolveCacheSiege` for guild sieges), so
only a fight ever closed one. The posting is therefore the patient road: one
body keeps a siege alive at +1 net, three bodies raise it 9 a moon and starve
the depot out in about six.

**Detachments.** A `FieldParty` with `ParentId`. Same struct on purpose:
`ReconcilePostings`, the roster, `SetPieces`, `PruneDeadSorties` and the save
assert all iterate `FieldParties` already, so a detachment is reachable
everywhere the moment its id exists. It does not move (`CanMarchTo` and
`CanTeleportTo` refuse it), cannot take the field, and does not count
against `MaxFieldParties`. A party cannot detach its last member; it posts
itself instead, which `FieldWork.Begin` already did.

**`PostingThreats.cs` (new).** Same shape as `SortieThreats`: base 8, stance
bonus or penalty, +10 stalled, minus 5 per body past the first (cap 20),
floored at 3, deterministic per moon, tile, kind and force. A hit injures one
able member for two moons and the moon's work is lost; a line held in Hostile
country is driven off 30 percent of the time instead. `RollOverruns`: every
Secured staging point in a Hostile kingdom with no garrison rolls 10 percent
to be overrun (`Available = false`, which the deploy drawer, the leash and the
anchor list already honour). `Resecure` runs from `FieldMarch.BankHere`, so
arriving or teleporting onto an overrun outpost takes it back.

**Supplies bind.** `TickLunation` pays `cycle.Supplies` per posting before
anything else. Short, the posting stalls: no effect, `WorkStalled`, a desk
Note, threat +10. It never ends for want of coin (spec 5.2).

**`FieldWork`.** 0 days is open-ended; `StepDay` skips it. `OnComplete` hands
to `FieldPostings.OnComplete` first. `ClearWork` clears the new fields.

**StrategicView.**

- Verbs: `Post here` (the posting sheet: an OptionButton of what the tile
  allows, its detail and cost, and who stays; every member checked by
  default, untick some to make a detachment of the rest), `Collect
  <detachment>` when standing with it, `Recall <detachment> through the
  waystone`, and `Intervene` which reads as `Storm the depot` or `Intervene
  at the front` by the tile. `Stop work` now goes through
  `FieldPostings.Stop` so an overseer steps down with the garrison. The debug
  `Survey here` stand-in and `OnDebugWorkPressed` are retired.
- FORCES roster: detachments indented under their parent, selectable, with
  `FieldPostings.Describe` as the status line ("garrison", "survey, ring 2",
  "holding the line", "besieging the depot", "stalled: no supplies"); a
  detachment with no job reads "awaiting collection", never "awaiting
  orders", because it can take none.
- The move verb hides for a selected detachment.
- Pass-time lines name each posting and its cost; idle forces exclude
  detachments.
- `RunLunationTick`: `FieldPostings.TickLunation` then
  `PostingThreats.RollOverruns`, after the field interception roll and BEFORE
  the council, kingdom and cache ticks, so a held line or a maintained siege
  lands in the moon it was paid for.
- The picker (`OpenFieldPartyPicker`) is capped at `MaxPartySize`, targets the
  SELECTED party rather than field_1 (with two parties the old code would
  have emptied the other one), and lists companions posted with a detachment
  disabled, named as such. `Deploy` hands the diving party's own id to the
  expedition scene.
- Warfront intervention and the depot siege are the PARTY's now.
  `CommitWarfrontIntervention` and `CommitCacheSiege` require a free party
  standing on the tile (`PartyStandingAt`, refusal names it), select it, set
  the same pending fields as before, and open the field picker. The castle no
  longer deploys to either. Worth knowing: increment 3c had already made the
  castle unable to work Combat and Objective POIs, so the castle-side
  intervention has been unwinnable since then; moving it to the party is a
  fix, not only a redesign.
- Supply-cache dialog: "Assign overseer" and "Recall overseer" replaced by a
  hint that a garrison oversees; "Lay siege (1 lunation)" became "Storm the
  depot". `ShowOverseerPicker` is left in place and unreached.

## Caught in review, before the compiler

`WorldTile` is a struct. The survey's first draft read a tile with `GetTile`
and set `Discovery` on the copy: a silent no-op that would have shipped a
posting whose entire yield did nothing. Now written through
`world.Tiles[idx]`, the way `FieldMarch.ChartCorridor` does it.

## Not built this pass, deliberately

- Envoy from the field (spec 3.3), Seek audience, Concord contact by foot.
  Each is one increment; none blocks the loop gate.
- `MaxFieldParties` from Grand Hall III. The id plumbing now works for two
  parties (picker, deploy, roster); the data field is not yet fed.
- Detachment banners on the map. A detachment draws as a party marker
  (`SetPieces` iterates all parties). Presentation pass.
- The FORCES panel is a fixed 300 px. Two detachments will crowd it.

## Verification (static; no compiler on this machine)

Balance deltas against HEAD unchanged on all six patched files; both new
files balance. Em-dash gates clean tree-wide, both forms. Every new method has
a definition and at least one caller (audited by name). Every external symbol
checked against its live declaration: `TryIndex`, `Tiles[]`, `StagingKeyOf`,
`SiegeFor`, `OpenPlayerSiege`, `ApplyCacheIntervention`, `ControllerOf`,
`GuildId`, `HostName`, `OverseerYieldBonus`, `EmitDeed`, `SettlementDefended`,
`CourtDisplayName`, `StanceFor`, `IsWaystone`, `PartyBusy`, `ScryInbox.Post`.

**In-engine confirm owed, in this order:** build. Then: (1) `Assert Field
Save` passes all groups including the four new fields. (2) Walk a party of
three onto a secured outpost, `Post here`, untick one, confirm: the roster
shows the detachment indented, the party still moves, `Collect` appears when
the party returns. (3) Set the treasury to 0 in debug and pass a moon: the
detachment reads stalled and the desk has the note. (4) Force a Hostile
stance and pass moons: an ungarrisoned outpost is lost within a handful; a
garrisoned one is not. (5) Post at an enemy depot and pass six moons with
three bodies: it flips.

## Housekeeping

A `git status` from the session left `.git/index.lock` behind (the mount
forbids unlinking). If git complains, delete that file by hand.
