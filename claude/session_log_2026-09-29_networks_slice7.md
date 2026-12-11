# Session log 2026-09-29: Courier Station and Undercroft (slice 7)

**Status:** Magos confirmed slice 6 (Dissolution Chamber and Arcane Library) works.

**Spec:** `docs/campus_building_upgrades_design_v1.md` §14.

**Rulings:**
- Build an Undercroft panel first. Espionage had no player controls, only debug buttons.
- Trade Routes as proposed.

**Delivery:** `networks_slice7_2026-09-29.patch`, applied on the device. The combined md5 of all 11 files matched. **Not compiled.**

A subagent compile review found no compile errors. Its logic fixes were applied before commit:
- **Saboteur branch:** the Spy Network block had split the informant if/else chain, which would have stopped Saboteurs from bleeding sieges. It now sits after the chain.
- **Turned secrets:** turning a secret into an informant now spends the secret, so it cannot also be sold.
- **Cutout double-charting:** before Concord contact a Cutout already charts at half budget, so the Spy Network no longer charts it a second time.
- **Debug shim:** the Undercroft debug shim now explains that Assassination needs the Silent Floor.

## Built

- **`Networks.cs` (new):**
  - Doctrine gates.
  - `InformantCap(save)`.
  - Whisper Market: `SellSecretToCourt`, `WhisperPrice`.
  - Trade Routes: `Routes`, `TickTradeRoutes`.
- **`CampusUndercroftPanel.cs` (new):** the espionage panel, registered as tab 12 with the "undercroft" door. It can be floated on the strategic map.
- **ShadowMarket:** Assassination needs the Silent Floor.
- **ShadowTick:**
  - The Marked discount needs the Silent Floor.
  - The plant cap now reads `Networks.InformantCap`.
  - Spy Network charting.
  - `TryTurnSecret` spends the secret.
- **StrategicView:** `TickTradeRoutes` runs in the lunation tick.
- **JSON:**
  - `courier_station.json`: T3 doctrines, and the T3 Connections cards set to 2.
  - `undercroft.json`: `hostsSystem`, and the T3 doctrines.

## Test list

1. **Door and status:** the Undercroft card opens the panel from the campus and the strategic map. The Network section shows the caps.
2. **Turn a secret:** with a held secret (from a court mission, or a debug grant), Turn it as a Watcher. It appears under Informants and the secret row disappears.
3. **Concord:** once contacted (a posting, or debug Contact Concord), Fence a secret. Pick a court and courtier, then commission. Favour and Marked update.
4. **Whisper Market:** charter it, sell a secret to another contacted court. Gold goes up and the source court's Exposure rises.
5. **Silent Floor:** charter it; Assassination appears in the market.
6. **Spy Network:** charter it; the cap is +2, and a Cutout or Saboteur's monthly report charts tiles.
7. **Trade Routes:** charter it with a held cache or secured site. At the new moon the desk reports caravan income, or a raid.

## Open

- Handler assignment UI.
- A Whisper Market limit, if regard farming shows up.
- Live doctrines still unbuilt: Scriptorum (Refinement; Dissemination is blocked) and Scrying Chambers (Third Eye; The Hand is blocked).
- Blocked doctrines wait for their systems: The Hand, Sally Port, Dissemination, Patronage, Concordat.
