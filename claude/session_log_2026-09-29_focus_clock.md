# Session log 2026-09-29: focus a force, the clock, resupply in days (field party increment 26)

Mirror of increment 26 in the running log (docs/session_log_2026-09-21_expedition_v2_step1_data_layer.md).

The reported "1 day left, but I had to skip 20" was a display bug, not a clock bug. The resupply is counted in lunations but runs on the day clock, and the readouts said "1 lunation(s)". All readouts now show days via `WorldClock.ResupplyDaysLeft`. Pass time already stops at every completion.

Focus:
- Clicking a piece (body or name) or a roster row calls `FocusForce`: it selects the force, frames its reach with the camera (`FrameRange`), and washes the reach (`SetRangeOverlay`: tinted inside, darkened outside).
- The castle's reach is its fuel range. A party's reach is the walk it can finish before the new moon.
- A readout at the bottom centre says the reach in words. The × button, or any ordinary map click, clears it.

Clock:
- A top-centre panel shows the date and the next event with its day count.
- A big "Pass N day(s)" button uses the existing confirm; a "+1 day" button needs no confirm.

Open design question raised with Magos: castle downtime is 1 lunation (28 days) after every march and 1 or more lunations after every sortie. Under the day clock that makes the castle idle most of the time.

Files:
- WorldClock (ResupplyDaysLeft), CastleMarch, CastleThreats, ForcesScreen, StrategicDebug, ExpeditionManager: string changes only;
- StrategicView and WorldAtlas3D: hooks;
- StrategicView.Dispatch and WorldAtlas3D.Dispatch: the new code.

## 26b. Resupply in days (ruled: "Price it in days")

`CastleRepairLunations` now holds days; the name is kept for save compatibility. `StepDay` ticks it daily, and `CastleRepairDayAccum` is retired.

| Cost | Now |
|---|---|
| Camp after a march | 4 days |
| Resupply after a sortie | 5 days pristine to 21 wrecked, linear in missing Hull |
| Kingdom assault | +10 days, won back on a hold |
| Withdrawing under fire | +5 days |
| Cap | 28 days |

Renames: `ResupplyDaysFor`, `ArrivalCampDays`, `AssaultResupplySetbackDays`, `MaxTotalResupplyDays`, `Min/MaxRepairDays`.

To watch: CastleThreats still rolls once per lunation, and only if the camp is exposed at the new moon. Parking in hostile ground is now much safer; the fix would be a per-exposed-day roll.

## 26c. Camp threats rolled per exposed day

`CastleThreats.RollForLunation` became `RollForDay`, called from `WorldClock.StepDay` before the day's resupply; the RunLunationTick call is removed. The seed uses `AbsoluteDay`.

The per-lunation tuning is converted to the rate that compounds to it over 28 days: `DailyChance = 1 - (1 - P)^(1/28)`. That gives Neutral 1.0%/day, Unfriendly 1.5%, Hostile 2.4%.

| Hostile ground | Chance of a hit |
|---|---|
| 4-day march camp | 9.4% |
| 5-day clean resupply | 11.6% |
| 21-day wreck | 40.5% |

Assault share, the one-at-a-time rule, crew drive-off and the 28-day cap are unchanged.
