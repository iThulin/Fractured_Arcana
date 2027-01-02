# Expedition crossings

The expedition renderer now checks both masks on revealed land edges. The
lower world index owns the span. Curved half channels meet under a raised
timber deck or at a shallow patch with five stepping stones. Road shoulders,
bank shading and fewer reeds distinguish the approaches. Debug F4 toggles
ground samples along travel, with red at the higher world index.

The renderer now uses local axial coordinates for edge and weather costs.
ExpeditionManager includes the supply surcharge in adjacent prices and
suppresses detour estimates on direct orders. Guarded tiles omit the price.
The Atlas, generator, movement charges and save format use their existing code.

Compiled with tools/build-check.cmd, exit 0, existing CS0649 in SceneMomentAssert.
Ran Godot 4.8 headless and Forward+ with a disposable copy of the seed 9
drill world. Positioned the test sortie at (119,56) in the Hollow Mire,
where a generated bridge and ford meet. The native display check confirmed
primary screen 1 with a 1600 by 900 window before scene load. The first
probe stopped before load because the root window had not initialized.

Screen picks and hover matched in both directions under Ashfall. The ford
to (118,57) and back took 3 days each, including 3 extra rations for distance
from supply. The bridge to (119,55) and back took 0.5 days each. The pool
went from 40 to 28, 16, 14 and 12. The window retained one bridge and two
fords through all four refreshes. Captures and logs are in the ignored
folder `Codex outputs/crossing-test/`.

Still to check in game are a steep crossing, a confluence, fog reveal and
window streaming, F4 visualization, dry lighting and the Atlas. The party
can obscure part of the deck from the default angle. Broader terrain
studies, detailed road wear and authored models remain future work.

Rulings needed: none.
