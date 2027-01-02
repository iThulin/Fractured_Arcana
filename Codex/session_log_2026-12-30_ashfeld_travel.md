# Ashfeld phase five travel

Compiled with tools/build-check.cmd and ran Godot 4.8 .NET. The gate exited 0 with one existing CS0649 warning in SceneMomentAssert. All rendered tests verified primary landscape screen 1 at 3840 by 2160 before loading the game in a 1600 by 900 window. Other probes ran headless. All used disposable seed 9 profiles under Codex outputs.

## Changes

The pointer card shows the party's time, extra rations, next weather and immediate health risk. Known paths use a warm stroke on a dark outline. Unknown routes show a dashed bearing. The planner still routes around intervening sites. The quote excludes that routing weight and adds actual supply costs after momentum. Longer routes use current conditions and can change when weather, vision or the route changes.

The token publishes accepted step progress to the field party. Slow frames advance at most a quarter edge per rendered update to keep streaming stalls from hiding whole steps. The party turns and walks on sampled terrain, compresses at crossings and follows the deck or stones. Timers check order identity. A halt keeps the accepted charge. No save fields changed.

Set ASHFELD_TRAVEL_TRACE to 1 for order, request, acceptance, vision, charge, arrival, site and halt events. Patrol interception can happen during the move signal before arrival. Site resolution follows arrival. The next request can occur on the arrival frame.

## Verification

- Compared p5forest and p5finalmarch on the same staged forest route from (67,47) to (77,47). Both used (68,48), (69,48), (70,49), (71,49), (72,50), (73,49), (74,49), (75,48), (76,48), (77,47). Balances were 88, 86, 84, 83, 82, 81, 80, 79, 78, 77 from 90. Preview was 3.25 days, exactly 13 rations. The rendered run recorded 66 moving samples and zero backward X samples.
- p5finalcross used the existing Hollow Mire crossing. Ford each way cost 12 including 3 extra for supply. Bridge each way cost 2. Balances went from 40 to 28, 16, 14 and 12. Forecast health losses of 3, 2, 0 and 2 matched. A stash resolved at bridge arrival.
- p5discovery forced a route through a previously unknown combat site at (72,50). The scout report opened there with 82 remaining. p5combat loaded Battlefield after one patrol interception. p5panel showed a narrative panel during travel and stopped after one paid step.
- p5finaldry stopped at 1 from 5 after two charges. p5low stopped at 5 of 20 health after four swamp steps, matching the baseline. p5death forced recall from 2 health. p5finalhalt stopped on the first tile. p5reload restored the earlier halt test at (68,48) with 88 rations and no further movement.

## Still open

The [model checklist](../docs/ashfeld_model_checklist_v1.md) records future art deliveries. Final rigs, all terrain and weather combinations and frame-by-frame foot contact across other seeds remain unverified. No authored GLBs were added.

## Rulings needed

The existing march gate includes a six-point penalty for intervening sites and checks supply only when charging the step. A direct step can spend the last partial balance. Those rules remain unchanged. Decide whether the gate should use the full payable amount instead. The current preview distinguishes insufficient time from the movement estimate.
