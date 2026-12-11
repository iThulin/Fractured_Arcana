# Discovery Loop — Spec v1

**Date:** 2026-07-18 · **Purpose:** translate the "why Stellaris pulls me" analysis into a buildable loop for Fractured Arcana, in the game's own symbols, sitting on top of the encounter-outcome tranches. Goal: make the player *want to keep exploring and expanding reach*. Specced against the live working tree (PoiKind, EncounterChoice, ExpeditionManager, Strategic layer, OverworldSpells, fragments/Convergence).

## The reframe
Today the loop is **clear fog → maybe a fight → walk to exit**. Fog-clearing is information without suspense. The target loop is **hunt anomalies → chase promises → leave a mark on a world that visibly grows**. Three layers make that true: a per-run **discovery** layer, a persistent **reach** layer, and a **frontier** layer that makes direction-choice real. Below, each is mapped to code you already have.

---

## Layer A — Discovery (per run): load the unknown with narrative promise
The Stellaris anomaly = signal → project → branching event → reward → (sometimes) chain. Map:

- **Signal (the telegraph).** A revealed-but-unentered POI shows a *hint of flavor*, not its content. Add a `signal` string/enum to POIs ("faint arcane hum", "carrion birds circling", "a cold that shouldn't be here"). This is the curiosity-gap hook — the player reads intent and chooses whether it's worth steps. Rendered on the silhouette/adjacent tile.
- **Project → event.** Entering runs a `NarrativeEncounterData` (you have the system). The *promise* is that most POIs are minor but some open a chain. This is variable-ratio: keep the jackpot rate low and unpredictable.
- **Chain (the hook that makes it Stellaris, not a slot machine).** A choice sets a flag (`SetFlags`, already written to `CompletedEvents`) and can seed a follow-up that reads differently later. **Requires Tranche 1 gate-wiring** (`RequiredFlag` is currently never read). Without causality, every anomaly is a dead one-shot.
- **Reward vocabulary** (Tranche 2): `SpellReward` (wired), plus `ItemReward`, `CompanionUnlock`, `ReputationDelta`, `LoreId`, and a `RevealPois` intel drop (Tranche 3). Intel-as-reward is the literal expression of run_structure's "information is the primary resource."

**Anti-goal:** do not make every POI a chain. Density of *promise* + scarcity of *payoff* is the schedule. All-jackpots is as dead as no-jackpots.

---

## Layer B — Reach (persistent): make the map a scoreboard
This is where the *expansion* craving actually lives — NOT the 30-min expedition, which resets. The thing that must visibly accumulate run-over-run is the guild's footprint on the **strategic/world map** (`Strategic/`, `KingdomState`, `OverworldFactionManager`, archmage seats).

- **Visible accumulation.** Secured outposts (`PoiKind.Outpost` exists), staging points, charted-and-held territory, and kingdom disposition shifts (Hostile→Neutral→Allied) must render as *your* growing presence on the one map the player returns to. Reach you can't see is reach that doesn't compel.
- **The ratchet.** Each run leaves a permanent mark: a claimed outpost, a shifted disposition, a lore entry, a companion recruited. Stopping should feel like abandoning accumulation. Wire encounter `ReputationDelta` / outpost-secure / `CompanionUnlock` into persistent world state so the strategic map *changes because you played*.
- **Legibility beats depth here.** A simple "guild influence" overlay that spreads color as you secure sites will do more for the expansion fantasy than any number of hidden stat changes.

---

## Layer C — Frontier: make direction-choice a real decision
Stellaris expansion is a *choice of frontier* with asymmetric, telegraphed payoffs. Yours:

- **2–3 secondary landmarks visible through fog** (gap report item — currently only the single exit objective is force-revealed). Each advertises a *flavor*: a companion in distress, a fragment rumor, a wealthy court (negotiation-forward), a guarded cache (combat-forward), a blighted zone (risk/reward).
- The player chooses which frontier to push under step-budget pressure. Telegraph enough to decide, hide enough to lure. This turns the step budget from a leash into a *strategic allocation*.

---

## Layer D — Long arcs: seed the fragments early
The reason to keep expanding is a mystery shown early. Use the **fragments + Convergence** as the precursor chains you already own but haven't wired.

- From run 1, scatter breadcrumbs: rumors, partial maps (intel `RevealPois`), a recurring signal type ("a resonance that matches no known ley-line"). Each fragment gets a multi-run chain that surfaces across regions.
- Gate fragment discovery behind accumulated flags/lore (Tranche 1 read-side) so progress feels earned, not handed over. This is your endgame spine finally casting a shadow backward into the early game.

---

## Layer E — Living map: something other than you must move
Stellaris's galaxy is never still; yours is a diorama with patrols. Minimum viable life (from run_structure §7, currently zero):
- **Threat/blight creep** advancing from an edge (you already have `CorruptionSpread` substrate — surface it on the map).
- **One roaming non-hostile agent** (a merchant caravan or refugee column) that crosses paths and creates opportunity, so the map generates a moment you didn't author tile-by-tile.

---

## Content strategy — the solo-dev honesty
Stellaris's density is hundreds of authored events. You have 8. You cannot hand-author that volume solo while also refusing AI text. The design escape is **systemic recombination**: author *fragments* (openings, complications, outcomes, flavor lines) tagged by `TerrainTags`/`RegionTags`/faction/flag, and let the map's *state* assemble them. A "carrion birds" signal in the blighted Hollow Mire reads differently than in the Amber Downs not because you wrote two encounters but because the assembler swaps region-tagged flavor into one skeleton. Fewer authored pieces, combinatorial apparent variety. This plays to what you've already built (tagged regions, faction state) and is the only version of "Stellaris density" a solo dev reaches.

---

## Build order (sits on the encounter tranches)
1. **Tranche 1 gate-wiring** — causality. Nothing below matters without it.
2. **One complete vertical chain** (prove the loop before scaling): a single fragment breadcrumb — signal → anomaly encounter → flag + partial-map reward → follow-up encounter that reads the flag → a mark on the strategic map. If *that one chain* makes you want to keep going, the loop is real and you scale it. If it doesn't, you've spent a day, not a month.
3. **Signal telegraph** on POIs (cheap, high curiosity payoff).
4. **Strategic reach overlay** — make accumulation visible.
5. **Secondary-landmark reveal** — frontier choice.
6. **Systemic content assembler** — turn N skeletons × M tagged fragments into apparent density.
7. **Living-map minimum** — creep + one roamer.

**The test that governs everything:** after building step 2, do you want to run again to see the chain resolve? That single question is your whole design validated or falsified, cheaply.
