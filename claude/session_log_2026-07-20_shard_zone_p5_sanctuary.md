# Session log — 2026-07-20 — Shard zone P5 (Sanctuary interior) + step-budget check

Bound to **desktop-2e3anmt**, `D:\Development\Fractured Arcana` (Windows dev copy).
Model claude-opus-4-8. **UNCOMMITTED** (edited in working tree only).

## Correction to a prior claim (tier law) — READ THIS
An earlier framing (and the spirit of the fragment-guardian session log) leaned on
"veterans have a deep card pool, so a guardian tuned above starter power is inherently
a multi-cycle gate." **That is wrong.** Verified in source:
- `GuildSaveData` is an in-memory envelope, never serialized; it wraps `Ledger`
  (EternalLedger, tier 3, permanent) + `Cycle` (CycleState, tier 2, replaced wholesale
  each cycle) and exposes legacy fields as `[JsonIgnore]` forwarding shims.
- `PlayerDeck` shims onto **`Cycle.PlayerDeck`** — the owned collection (upgrade tiers,
  grafts = raw combat power) is **per-cycle, wiped**. `BeginNewCycle` does
  `Cycle = new CycleState{…}` then `SeedDeckForSchool → StarterDeckLoader.SeedStarterDeck`.
  Every cycle everyone restarts from the 10-card starter. Gold, Companions, Armory are
  Cycle shims too — all wiped.
- `UnlockedCardBlueprintIds` shims onto **`Ledger`** ("Discovered blueprints — knowledge,
  so it lives in the loom"). Only draft-pool **breadth** persists.
- EternalLedger header is explicit design **law**: *"Nothing in this file may grant raw
  combat power — breadth and knowledge only."*

**Consequence:** a single guardian can only ever be a single-cycle skill/attrition gate;
the loom cannot make you start a cycle stronger. "Planned across cycles" for shards lives
in the **sixfold seal** (six permanent `fragment_<key>_collected` flags, un-collectable in
one cycle), not in any one guardian's HP. Do not tune a single guardian to be a multi-cycle
wall — that produces "impossible," not "climactic."

## Step-budget check — verdict
See `shard_zone_refactor_plan_v1.md` §"Step-budget check" for the full numbers.
TL;DR: 32 expeditions/cycle, 40-step reach, 6 zones scattered across a 158×96 world,
deck resets each cycle, one school per cycle. **The sixfold seal is genuinely
multi-cycle (~1–3 shards/cycle; a 2–5 cycle project).** Not a one-cycle sweep. Real risk
is grind if it drifts to 4–6 cycles → raise `LunationsPerCycle`, never nerf guardians.
The current numbers already deliver the intended shape (first shard single-cycle-able,
full seal multi-cycle) with no tuning. Confidence: moderate-high (direction), moderate
(exact rate — inter-seat distances estimated analytically, not from a dumped world).

## P5 built — Sanctuary interior
User chose "Sanctuary" from a 3-way fork (Sanctuary / threshold-resupply-only / themed
vault hazard). Inside a shard footprint, the three **wilderness tolls** are suppressed:
terrain HP drain, corruption drain, W3 supply leash. **Step cost + out-of-range
exhaustion still apply** (sortie-budget mechanics, not wilderness attrition). The lethal
cost stays the APPROACH to the gate + the guardian — never gate→sanctum attrition.

## Files changed (1)
- **`Scripts/Systems/Overworld/Expedition/ExpeditionManager.cs`**
  - New `InsideShardZone(Vector2I local)` helper: `_window.TryLocalToWorld(local, …)` →
    `_world.ShardZoneAt(col,row) != null`.
  - `OnPartyMoved`: compute `bool inVault` once; suppress terrain `hpDrain` (`if inVault`),
    corruption `corruptionDrain` (`if inVault`), and leash (`int band = inVault ? 0 :
    SupplyBandAt(newCoord)`). One-time entry toast via new `_lastInVault` field.

## Verify
Static only (no .NET SDK in the edit environment, consistent with mac-lan practice):
brace 519/519, paren 1755/1755; `InsideShardZone` 1 def / 1 ref; `WorldData.ShardZoneAt(int,int)`
and `WorldWindowBuilder.TryLocalToWorld` signatures confirmed. Edit applied via an
assertion-guarded patch (each of 6 anchors matched exactly once). Backup moved to
repo-root `_to_delete/` (device bridge can't `rm`). **In-engine confirm still owed:** walk
into a footprint → entry toast fires, no terrain/corruption/leash HP loss inside, steps
still deplete.

## NOT done / next
- **P6** (content binding): bind `fragment_arcs.json` arcs to zones via FragmentKey; the
  zone becomes the `location_known` step; retire free-firing seek; rumor stays off-site.
  Optional gate narrative-trial encounter before the guardian.
- **Guardian tuning** still ×1.6 (untuned). Fix = pick the reference deck (lose to a
  mid-cycle drafted deck, crush a starter), not crank the multiplier.
- Themed per-fragment interior hazard deferred (the "replace" alternative to Sanctuary).
- Uncommitted; `_to_delete/ExpeditionManager.cs.p5bak` awaits the user's manual delete.
