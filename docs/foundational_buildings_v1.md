# Foundational buildings — spec v1 (implemented 2026-08-03)

Establishes the split the diegetic campus needs: a small set of **foundational**
buildings that are free, always standing, and host the systems the game is
unplayable without — against an **optional** layer that costs gold and materials
and is therefore a real choice.

Prerequisite for retiring the `CampusScreen` tab bar. Does not itself wire any
click routing.

---

## 1. Why seeding alone was not enough

`EternalLedger.Buildings` survives cycle resets — `SaveManager.BeginNewCycle`
replaces `CycleState` and never touches the ledger. So a building seeded once is
already permanent across reset windows.

What that does **not** survive is damage or schema drift.
`BuildingDatabase.EnsureBuildings` only ever fired when a template's entry was
*missing*. A foundational building destroyed by a siege (`BuildingSaveData.ApplyDamage`
→ integrity 0) or left at tier 0 by an older save is *present*, so the seed branch
skips it forever — and once the campus map replaces the tab bar, its system becomes
permanently unreachable with no error.

Hence two distinct passes, documented on the method:

| pass | fires | does |
|---|---|---|
| **SEED** | entry missing | adds at tier 0/unplaced, or tier 1 + sited when `startsBuiltAt` is authored |
| **REPAIR** | every load, foundational only | floors tier at 1, re-sites if `!IsPlaced`, restores 0 integrity |

Repair deliberately does **not** move a foundational building the player has
relocated — `IsPlaced` stays true and `Q`/`R` are left alone.

---

## 2. `StartsBuiltAtCampusCenter` retired

The old bool hardcoded `(0,0)` in `BuildingDatabase.cs:119`, so it could only ever
describe **one** building; five more would have stacked on the same hex. Replaced by:

```csharp
public HexOffset StartsBuiltAt = null;   // authored anchor, null = normal backfill
public bool IsFoundational = false;      // enables the repair pass
public string HostsSystem = "";          // "guild"|"expedition"|"companions"|"armory"|"deck"
```

`HostsSystem` has **no consumer yet** — it is authored ahead of the campus click
dispatcher so the routing table lands as pure data. Same convention as
`BuildingSaveData.Rotation`.

A building marked `isFoundational` with no `startsBuiltAt` logs `GD.PrintErr` and
degrades to an ordinary constructed building rather than throwing.

---

## 3. The set

All five: `category: "Core"`, `maxTier: 1`, `goldCost: 0`, `materialsCost: 0`.

| id | name | anchor | hostsSystem | replaces |
|---|---|---|---|---|
| `grand_hall` | The Grand Hall | (0, 0) | `guild` | Guild tab, minus save slots |
| `gatehouse_yard` | The Gatehouse Yard | (0, 2) | `expedition` | Expedition tab |
| `dormitory` | The Dormitory | (−2, 1) | `companions` | Companions tab |
| `armory` | The Armory | (2, 0) | `armory` | Armory tab |
| `sanctum` | The Sanctum | (−1, −1) | `deck` | Guild tab's Deck Editor button |

**Tier 1 only, by choice.** These are doors, not ladders. Every upgrade lever the
engine actually reads (`BonusStartingHP`, `BonusStartingSteps`, `SlotCostReduction`,
`UnlocksFeatures`, …) already lives in the optional layer; giving the foundational
set invented tier-2/3 numbers would have been fabricated balance. Adding a ladder
later is one JSON edit per building.

**Training Grounds stays optional.** It is authored as pure upgrade (stance slots,
+1 damage, +4 HP). A player with no Training Grounds simply has no training yard on
the map — the diegetic system working, not a gap.

**The advanced card systems were already split correctly** and stay optional:
Arcane Library = browse, Scriptorum = upgrade, Dissolution Chamber = disenchant.
The Sanctum covers only deck editing, which is ungated today.

### Save slots are not a building
Save-slot selection, settings and quit stay chrome on the `HudManager` bar. A
building cannot host "load a save" — it only exists once a save is loaded.

---

## 4. Teleport Sigil relocated: (0,0) → (−3, 3)

`CampusMapSaveData.GenerateDefault` dresses `(0,0)` as `"Plaza"` with the comment
*"Grand Hall's eventual home."* The sigil's 7-hex footprint was covering the plaza
and all six neighbours, with all three of its tiers marked
*"Placeholder — mechanical effects not yet designed."*

Moved to the empty SW quadrant. Its own flavour — *"a dormant circle of pathways
beneath the campus"* — never demanded the centre, and a portal attack vector
(`campus_siege_and_defense_v1` §3) reads better off-plaza.

Existing saves are unaffected: the sigil is already `IsPlaced` at (0,0) there and
is **not** foundational, so no repair pass moves it. Only new guilds get the new
anchor. Save v101 rejects v100 ledgers outright, so in practice this is moot.

---

## 5. Layout constraint: never site on a landmark hex

`LoadLandmarks` skips a landmark whose hex holds a building (buildings-win rule).
A foundational building on a landmark hex would therefore **silently delete that
landmark's restoration arc** — no error, no log.

Verified clear. Landmarks sit at distance 3–4; the foundational set at 0–2.

```
grand_hall     ( 0, 0) d0     belfry       ( 0,-4) d4
sanctum        (-1,-1) d2     refectory    ( 3,-4) d4
dormitory      (-2, 1) d2     infirmary    (-3, 1) d3
armory         ( 2, 0) d2     observatory  ( 3, 1) d4
gatehouse_yard ( 0, 2) d2     gatehouse    ( 0, 4) d4
teleport_sigil (-3, 3) d3 ×7  library_wing (-3,-1) d4
```

Twelve anchored hexes, zero collisions, all inside the radius-5 disc.

`gatehouse_yard` at (0,2) deliberately sits on the path toward the `gatehouse`
landmark at (0,4): the yard is the always-available door, the landmark arc is
content on the road out.

`CanPlaceBuilding` already rejects occupied hexes, so the player cannot build over
a foundational building once it is stamped. No change needed there.

---

## 6. Files

| file | change |
|---|---|
| `Scripts/Data/FeatureBuilders/BuildingDefinition.cs` | −1 bool, +3 fields |
| `Scripts/Data/FeatureBuilders/BuildingDatabase.cs` | `EnsureBuildings` rewritten (seed + repair) |
| `Data/Buildings/teleport_sigil.json` | flag → `startsBuiltAt: {q:-3, r:3}` |
| `Data/Buildings/{grand_hall,gatehouse_yard,dormitory,armory,sanctum}.json` | new |

No save-schema change — `BuildingSaveData` already carries `Q`/`R`/`IsPlaced`/
`Rotation`/integrity. No `.uid` files: `Data/Buildings/*.json` is read via
`FileAccess`, not the resource system.

---

## 7. Verification

**Done (static).** Script-checked all authored footprints: every hex inside the
radius-5 disc, zero building-to-building collisions, zero landmark collisions, tier
ladders contiguous 1..N, `maxTier` matching, foundational tier 1 free, all JSON
parses. Brace/paren balance on both C# files. One remaining
`StartsBuiltAtCampusCenter` string in the tree, inside the doc comment that records
the replacement.

**Owed (no .NET SDK in either the cloud container or the device VM).**

1. `dotnet build` clean.
2. Godot 4.6.1, errors panel clean.
3. New game → five foundational buildings stamped at their anchors; sigil in the SW.
4. All six landmarks still render (BL, RF, IF, OB, GH, UW) — this is the regression
   test for §5.
5. Enter build mode → the five foundational hexes reject placement.
6. Complete a cycle (`BeginNewCycle`) → all five still tier 1 and placed.
7. Force `CurrentIntegrity = 0` on a foundational building, reload → log line
   `Foundational '<id>' was destroyed — integrity restored.`

---

## 8. Next

`HostsSystem` needs a consumer. That is the `CampusLocationRegistry` step: one
table mapping hex → `{Kind, Id, OpensPanel}`, with `CampusInputController.HandleClick`
collapsing to a single lookup and a single `LocationActivated` signal. Extracting
the six `CampusScreen` tab bodies into standalone builders — the
`QuestLogView.BuildInto` pattern already proven on 2026-07-18 — must land first, or
the panels have nothing to open into.
