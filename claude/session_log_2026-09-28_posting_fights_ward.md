# Session log, 2026-09-28: increment 22, posting fights and ward

Appended to `docs/session_log_2026-09-21_expedition_v2_step1_data_layer.md` in the Mac tree. Mirrored here.

---

# Increment 22: fights at a posting, and warding an ally

Items 7 and 8 of the 2026-09-27 gap list, taken after 1 to 6 (increment 21).

## 7. A posting in hostile country can be fought for

Before: a posting hit by `PostingThreats` in any ground resolved abstractly
(one hurt, or a held line driven off). Now, in HOSTILE ground only, a hit is
soldiers: the moon's work is lost at once, and the wound is OWED.
`CycleState.PendingPostingAssaultForceId` / `KingdomId` /
`PostingDefenseLaunched` (additive) carry it, one at a time, never a second
while one is unanswered (the castle assault's rule, for the castle
assault's reason).

On the next strategic load, after the castle's own owed fight if there is
one, `OfferPendingPostingDefense` asks: **Stand and fight** or **Yield**.

- Stand: `LaunchPostingDefense` picks a Skirmish from the kingdom's template
  region pool on the posting's terrain, sets `PlayerSession.ExpeditionRunKind
  = Field` and `ExpeditionFieldPartyId` to the posted force's id, which is all
  `CompanionRoster.RunRosterIds` needs to spawn exactly those people, and
  routes through `EncounterRouter` back to the strategic scene.
  `StrategicView._Ready` already resets both statics on the way back. Win:
  gold and splinters banked, nobody hurt, the post holds. Lose:
  `PostingThreats.Beaten`, two hurt for two moons and the posting stopped.
- Yield: `PostingThreats.Yield`, the old abstract outcome (a held line is
  given up; any other post holds and one member is hurt, Physician rules
  applied).
- Escape defers; the fight stays owed. A force collected, recalled or all
  hurt since the roll clears the debt: the soldiers find nobody.
- `ConsumePostingDefenseReturn` keys on the launched flag and the router's
  return override, so a mid-combat reload leaves it owed.

Not in Neutral or Friendly ground: there the abstract roll stands, because
the world does not send soldiers after people it is not at odds with.

## 8. Ward the city

A posting at a city or town of a Friendly or Allied kingdom whose tile is
not a warfront's focus (that is Hold the line's ground). 2 supplies a moon,
open-ended. Each moon: the kingdom's `Stability` +3 (cap 100), and every
neighbour's `BorderPressure` toward it eased by 6, which is the number that
opens a warfront at 60. Every third moon, a `settlement_defended` echo to its
court. Banner `[W]`.

**Escort is not built.** There are no convoys, caravans or envoys in transit
in the simulation to escort; a posting with nothing to attach to would be a
stub, and the house rule says no stubs.

Also: banner letters for Rest `[R]` and Scout `[C]`, and FieldWork verbs for
rest, scout and ward, which increment 21 had missed.

## Verification

Balance deltas against HEAD unchanged on `StrategicView.cs`, `CycleState.cs`,
`FieldWork.cs`; `FieldPostings.cs` and `PostingThreats.cs` balance. Em-dash
gates clean. Every new method has a definition and a caller.

**In-engine confirm owed:** (1) Post a garrison in a Hostile kingdom (debug
stance), pass moons until the desk says soldiers came: on the map, Stand or
Yield. Stand: the skirmish spawns that detachment's members and the wizard.
Win: back on the map, the report says they held. (2) Yield instead: one
member injured, the post intact. (3) In a Friendly city, Post here offers
Ward; pass a moon; the report names the stability and the eased borders.
