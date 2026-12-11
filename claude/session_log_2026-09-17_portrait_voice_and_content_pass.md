# Session log — 2026-09-17 — Portrait voice replaced; v3 content pass

Bound to **mac-lan**, `/Users/ianthulin/Development/Fractured_Arcana`. Working tree still carries the whole uncommitted, unbuilt v3 batch (see `claude/session_log_2026-09-16_negotiation_v3_build.md`); this session adds to it. **Godot build remains the gate.**

## Mandate
"The sound isn't working for me, it's very annoying. Other than that let's continue building out the diplomacy according to the new system changes."

## 1. Portrait voice — synthesizer removed, sample bank in its place

**Diagnosis (confidence: high on the mechanism, moderate on which symptom the user hit).** `NegotiationPortrait._Ready` built an `AudioStreamGenerator`, called `Play()` and immediately took `GetStreamPlayback()`; the generator playback is not reliably live on that same frame, so on some runs `_playback` was null → no sound at all ("isn't working"). When it *was* live, `Blip` pushed ~90 ms of raw square/saw/triangle at −6 dB every other typed character (~60 ms cadence) into a 0.25 s buffer: the bursts overlapped into a continuous buzz ("very annoying"). Both symptoms come from the same design; tuning the envelope would not have fixed the null-playback path.

**Fix (`Scripts/Systems/Negotiation/NegotiationPortrait.cs`, Claude-authored drop-in, committed with mtime guard).**
- The `AudioStreamGenerator` path is gone entirely. The portrait now owns one plain `AudioStreamPlayer` (−4 dB) and a `List<AudioStream>` bank loaded from `res://Assets/Audio/Voice/Negotiation/<archetype>/` (`.wav`/`.ogg`, `.import` stubs stripped for exported builds), falling back to `.../common/`.
- `Blip(char)` picks a random clip (never the same one twice running), applies a per-archetype pitch centre (Commander 0.82 … Idealist 1.22), a ±6 % wobble and a small consonant lift, and enforces a **70 ms minimum gap** so fast typing cannot stack.
- **Silent when the folder is empty**, with one `GD.Print` naming the folders it looked in. `StopTalking` also stops any in-flight clip. `VoiceEnabled` and `NegotiationDebug.Voice` keep their meaning (default on; on-with-no-clips is silent).
- Bracket parity checked with the string-before-comment stripper (the earlier comment-first stripper false-alarmed on `"res://…"` literals — noted so the next session doesn't chase it).

**Placeholder bank on demand: `tools/generate_voice_placeholders.py` (new).** Writes six clips per archetype — 60–95 ms formant-shaped vowel mumbles (14 harmonics through two Gaussian formants, 8 ms attack, raised-cosine decay, −14 dBFS peak, nothing meaningful above 4 kHz), per-archetype f0/breath/brightness. Deterministic seeds. Run from the project root; delete the generated folders to go silent again. **Not run this session** — the user asked for the noise to stop, so the default state is silence; they can opt in.

Spec `docs/negotiation_ledger_spec_v1.md` as-built deltas updated with this ruling.

## 2. Content pass on the migrated tables (`Data/Negotiations/*.json`, validator 0/0)

- Legacy wording fixed where the payload had already been converted: `generic_opportunist/smugglers_path` ("saving you 2 steps" → charted route + castle fuel + patrols look away, matching `fuelDelta 1 / chartRadius 10 / safeConductSteps 15`), `generic_scholar/survey_data` ("revealing 3 hexes" → charted + fuel), `generic_survivor/dead_wells` and `walk_me_out`, `sunken_archive_scholar/catalog_labor`. Fuel is written in the walking-castle idiom the rest of the game uses ("fuel for the castle"), not flasks. `jade_coast_merchant/harbor_charts` keeps "twelve hexes" — hexes are the map unit and the chart radius is literally 12.
- `generic_merchant/discount` no longer says "(tracked as faction rep)" in player-facing text.
- **`confidence` lines authored for the ten tables that lacked one** (cogwork_reach_merchant, dustreach_commander, frontier_wilds_commander, generic_idealist, generic_merchant, generic_opportunist, generic_scholar, generic_survivor, jade_coast_merchant, sunken_archive_scholar). Register matches the fourteen existing ones: one true thing about the counterpart, spoken once on reaching Warm, never a deal fact. All 24 tables now carry one.

## 3. Checked, not changed
- `NegotiationDragDrop.cs` (v2 token chip) is still referenced by the v3 Manager (`NegotiationTokenChip`) and compiles against nothing that was removed — its only `NegotiationState` mention is a comment. Leave it.
- Table coverage: every table has 4 theirs / 4+ yours; riders on 8 tables, Warm-sealed clauses on 6.

## Next
1. **Godot build** of the tree; fix compiler findings (risk list unchanged from the 09-16 build log, minus the generator-audio item, which is gone).
2. In-game pass over all six archetypes via the Diplomacy Debug Launcher; tune `NegotiationTuning` and per-table `npcValue`s from `user://negotiation_telemetry_v3.csv`.
3. If the voice is wanted back for evaluation: `python3 tools/generate_voice_placeholders.py`, judge it, delete the folders if it grates. Real VO stays scoped to the ≤ 8 fixed lines × 6 archetypes.
4. Portrait art rigs (6 × 9 PNG layers) per the header contract in `NegotiationPortrait.cs`.
5. Commit the batch once it builds. `_to_delete_claude_tmp/` and `_to_delete/` still need a hand on the keyboard.
