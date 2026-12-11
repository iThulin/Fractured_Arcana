# Negotiation v3 — The Ledger (spec v1)

**Date:** 2026-09-16
**Status:** RULED. Rulings from Magos this session: rebuild negotiation around a ledger of concrete trades with hidden NPC valuations; **kill stances**; keep the closing squeeze but make it **rare and grievance-gated** (mismatched creed or similar). This document is the spec gate for code; nothing in `Scripts/Systems/Negotiation/` is touched until the worked examples and acceptance tests below are agreed.
**Supersedes:** `claude/negotiation_redesign_v1.md` (v2 "The Table"), the July 30 fairness/readability passes as design, and `negotiation_system.docx` §3–§4 (tension meter, token effect table). It keeps that doc's philosophy §1, archetype roster §4, term catalogue §7a, and star rating §7b.
**Implementation status (2026-09-16, later the same day):** BUILT on the working tree (uncommitted, unbuilt — no C# toolchain reachable from the session; Godot is the arbiter). See `claude/session_log_2026-09-16_negotiation_v3_build.md` for the file list and the as-built deltas below.

**As-built deltas from this spec (all ruled by Claude during the build, logged inline):**
- *Collapse rule.* v3 needed a table-ending failure for the escalation branch (`Escalates` → combat) to key off. Ruled: **goodwill driven to 0 by a refusal, insult, intimidation or bristle ends the table** ("Collapsed"). Cold tables are fragile by design.
- *Sweetener is a real clause.* The archetype gift on a Warm close is an agreed clause with a payload (Merchant +15 gold, Commander +3 fuel, Scholar chart r4, Opportunist safe conduct 10, Idealist +4 supplies, Survivor +2 fuel) applied through the normal reward verbs — the game has no "next table" token memory.
- *`unlock` verb deferred.* No locked-POI system exists; `revealPoiKinds` (discover one undiscovered POI of a kind in the origin kingdom) is the honest implementation. `patrolEvasion` and `safeConduct` collapse into one verb, `safeConductSteps` (the Passage-favor mechanism).
- *`confidence` field.* The v2 hidden "truth" terms (rumours about the counterpart, not obligations) have no slip; each table's one becomes `confidence`, spoken once when the mood turns Warm.
- *Authored spell clauses are Warm-sealed* (tuition is the Warm reward, per S4), so they are excluded from par.
- *Druid pool*: Charm ×2 + Patience ×1 (was generalist Persuade). Adept: Persuade ×2 + Insight ×1.
- *Continuity shifts* on goodwill: 4★+ signed +1, walked/timed-out −1, collapsed −2.
- *Courier dossier / War Room / chronicle familiarity* reveal valuations (their top wants) instead of stances.
- *NpcLine log kind* added so the portrait voices only the counterpart's speech.
- *Portrait voice is a sample bank, not a synthesizer* (2026-09-17). The first build's AudioStreamGenerator tone-blips were pulled after playtest ("not working / very annoying"): 90 ms square/saw bursts pushed every 30 ms overlapped into a buzz, and the generator playback was not reliably live at `_Ready`. The portrait now plays one short clip per mouth flap from `res://Assets/Audio/Voice/Negotiation/<archetype>/` (fallback `common/`), pitched per archetype, with a 70 ms minimum gap, and is **silent when the folder is empty**. `tools/generate_voice_placeholders.py` writes soft formant-vowel placeholders on demand; real VO stingers for fixed beats remain the art contract.

**Companion prototype:** `negotiation_ledger_prototype.html` — implements every rule here for two tables (Corvo Saldini / Merchant, Sister Maretta / Idealist with a creed clash).

---

## 0. Why v2 failed, in one paragraph

v2 was a symmetric tug-of-war. Every player pull was answered by a mirror-image NPC pull, so the board's net state barely moved; hidden information (face-down penalties, Guile fine print, Offering-feeds-Resolve) only ever cost the player; and the complexity budget (tension × stance × three NPC pools × weights × squeeze) sat on modifiers around a single boring verb. Three legibility/tuning passes did not change the feel because the feel was structural. v3 changes the verb.

## 1. Design principles (the four rules everything else follows)

1. **Trades, not sliders.** The unit of play is a concrete clause changing hands — "you get the harbor charts", "he gets an escort to Tidewrack". Nothing has a position. A clause is open, agreed, or gone.
2. **Commitment.** Agreed is agreed. You cannot un-agree a clause; you can only add to the package or walk. Every action changes the table irreversibly. This is what makes it feel like a negotiation instead of a dial.
3. **Hidden information is the prize, never the trap.** The only hidden state is *how much the NPC cares* about each clause. Learning it is always good for you. **No fact about the deal is ever revealed after signing.** Riders (conditions attached to a clause) surface the moment you Ask for that clause, before you agree.
4. **Asymmetric sides.** The NPC does not take a mirror turn. They *react* (agree / counter / refuse) and, at two fixed moments, *demand*. Every reaction leaks information about their valuations, so their agency feeds you rather than grinding you.

Cut from v2 (do not port): stances, stance tells, portrait stance states, NPC Resolve/Guile/Poise pools, term positions and weights, Hostile seals, Offering→Resolve loop, face-down hidden terms, tension meter as a 10-step score. Keep: token vocabulary and sources (`BuildTokenPool` inputs), archetype roster, patience clock, the closing squeeze *mechanism* (re-gated), school signature moves (re-targeted), Hall of Records `DealRecord`, all cross-system integrations listed in §11.

---

## 2. Objects on the table

### 2a. Clause

| Field | Type | Visible? | Meaning |
|---|---|---|---|
| `id` | string | — | stable id |
| `text` | string | yes | what it is, in plain words |
| `side` | `theirs` / `yours` | yes | `theirs` = they hold it, you may **Ask** for it. `yours` = you hold it, you may **Concede** it. |
| `kind` | enum `gold, goods, lore, service, passage, honor, favor, obligation, spell` | yes | drives the archetype default valuation (§5) and barks |
| `value` | int 1–6 | yes | **what it is worth to you.** Authored. Always shown on the slip. |
| `npcValue` | int 0–5 | **hidden** | **what it is worth to them.** Authored, or defaulted from `(archetype, kind)` (§5). Revealed by Insight, by their reactions (§4), or by school moves. |
| `rider` | clause id, optional | surfaces on Ask | a `yours`-side clause that must be in the package if this clause is. "The introduction comes with a favor owed." |
| `requiresWarm` | bool | yes (shown as a wax seal) | only signable if Mood is Warm at handshake. Used for the S4 spell-tuition clause and Cordial-only extras. |
| `state` | `open / agreed / struck / refused` | yes | struck = removed by Persuade; refused = they flat-refused it and it cannot be Asked again this table (it can still return via counter-proposal or Intimidate) |
| payload | one or more reward verbs (§2f) | yes | what actually happens on sign — shown in plain words on the slip |

Every clause is face-up from the first frame. The player can read every `value` and every payload before doing anything. The *only* unknown is the `npcValue` column.

### 2f. Reward verbs (the payload vocabulary — ruled 2026-09-16)

`stepsDelta` is retired; the budget is **fuel**. Services stop paying in abstract resources and pay in the expedition map. A clause carries any of:

| Verb | JSON | What it does on sign | Typical `kind` |
|---|---|---|---|
| Gold | `goldDelta` | treasury ± | gold |
| Supplies | `suppliesDelta` | `CycleState.Supplies` ± (at-risk until extraction, as built) | goods |
| Fuel | `fuelDelta` | expedition fuel ± this run | service |
| Reputation | `reputationDelta` + `factionId` | standing ± | honor |
| Chart | `chartRadius` (+ optional `chartCenter` POI id) | writes `Charted` on a disc of world tiles; the strategic map fills in | lore |
| Reveal | `revealPoiKinds` (e.g. `["SupplyCache","Vault"]`) or `revealPoiId` | discovers hidden POIs in the NPC's kingdom — the existing `RevealCachesInKingdom` path generalised | lore |
| Unlock | `unlockPoiId` | a sealed/locked map element (vault, reliquary, customs house) becomes enterable — its own rewards are inside | service |
| Anchor | `supplyAnchorPoiId` | that POI counts as a supply anchor this run (extends the leash; free extraction there) | passage |
| Evasion | `patrolEvasion: {factionId, lunations}` | that faction's patrols cannot track the party for N lunations (or `run`) | passage |
| Safe conduct | `safeConduct: factionId` | that faction's patrols don't engage this run | passage |
| Lore | `loreUnlock` | codex entry | lore |
| Spell | `spellId` (+ `requiresWarm`) | tuition (S4 path) | spell |
| Companion lead | `companionLeadId` | recruitment opportunity flagged on the map | honor |
| Obligation | `obligationId` | a future-run debt recorded on the save (rider material) | obligation / favor |

Authoring rule: a `service`/`passage` clause on the NPC's side should pay in **map** (chart, reveal, unlock, anchor, evasion, safe conduct), not in gold. Gold is what merchants sell; access is what services buy. A `service` clause on the player's side costs fuel or supplies.

### 2b. Goodwill and Credit

Two numbers, both shown.

- **Goodwill** (int, 0–10, starts from faction standing — §6). The relationship temperature. Moves with Charm, refusals, insults, Intimidate, generosity. Replaces the tension meter; the meter object in the UI stays (the balance scale reads better here than it did in v2, since it is literally a ledger).
- **Credit** = `Goodwill + Σ npcValue(agreed yours-side) − Σ npcValue(agreed theirs-side)`. This is the NPC's private running balance of the deal. **An Ask succeeds iff `npcValue(clause) ≤ Credit`.** Credit is shown to the player only as a *band* (see §4c) unless the Embassy tier-2 intent line is built, which shows the number.

The whole game in one sentence: give things they value and you don't, so you can take things you value and they don't.

### 2c. Mood (derived from Goodwill only)

| Mood | Goodwill | Effect |
|---|---|---|
| **Cold** | 0–2 | Refused Asks cost 2 patience instead of 1. No sweetener at close. |
| **Even** | 3–6 | Baseline. |
| **Warm** | 7–10 | `requiresWarm` clauses become signable. At handshake they add a **sweetener** (the archetype gift, §5) and +1 faction rep. Once per table, on reaching Warm, they volunteer one `npcValue` reveal (their highest-valued open `yours` clause). |

Warm is the v3 meaning of "Cordial" for every existing integration (§11).

### 2d. Patience

Integer, authored per encounter (`basePatience`, default 8). Each player action that "spends a turn" (§3) decrements it. Two fixed beats fire from it (§4d). At 0 the NPC leaves; nothing signs. Target table length 6–9 actions.

### 2e. Grievance (the squeeze gate)

A boolean, starts false, set true by any of:
- **Creed clash**: the player's wizard school is in the encounter's `distrustsSchools` list (authored; archetype defaults in §5).
- **Faction standing ≤ −1** with the NPC's faction at table open.
- **Intimidate was played** at this table (any target).

Grievance is the *only* thing that enables the closing squeeze (§4e). A clean table with a neutral or friendly NPC never squeezes. Shown as a small mark on the portrait ring with a tooltip naming the cause, so its rarity is legible and the player knows why it's happening when it does.

---

## 3. Player verbs

All verbs are targeted at a clause except Charm, Patience, Handshake, Walk. "Turn" = patience −1 and the NPC reacts.

| Verb | Costs | Turn? | Effect |
|---|---|---|---|
| **Ask** *(theirs clause)* | nothing | yes | Request the clause. NPC reacts per §4a: agree (state→agreed, Credit falls by its npcValue), counter (§4b), or refuse (state→refused, Goodwill −1, or −2 if deficit ≥ 4). If the clause has a `rider`, the rider is named in the reaction and is agreed alongside it if you accept. |
| **Concede** *(yours clause)* | the clause | yes | Give it. State→agreed. Credit rises by its npcValue. If npcValue ≥ 3, Goodwill +1 ("generous"). Their reaction bark leaks the npcValue band (§4c). |
| **Probe** *(any open clause)* | 1 Insight | yes | Reveal its npcValue exactly. If it has a rider, reveal that too. |
| **Argue** *(theirs clause, open)* | 1 Persuade | yes | Lower its npcValue by 1 (min 0), once per clause; the new value is shown. Against Scholar/Idealist: by 2. Alternatively, target a `yours` clause that is a rider: strike it (rider removed from its parent). |
| **Charm** | 1 Charm | yes | Goodwill +1 (+2 vs Idealist/Survivor, 0 vs Commander/Scholar — they bark why). |
| **Press** *(theirs clause)* | 1 Intimidate | yes | Force the clause agreed regardless of Credit. Goodwill −2. Sets Grievance. Idealist: instant walkaway (unchanged rule). Commander: Goodwill −1 only, no bark of offence — but Grievance still sets. |
| **Offer** | 1 Offering | yes | Put a new `yours` clause on the table from inventory: 40 gold (`kind: gold`, value 2) — or an inventory item if the item hook exists. Its npcValue comes from the archetype table. It is not agreed yet; you still Concede it. |
| **Demonstrate** | 1 Demonstration | yes | Put a new `yours` clause "A display of {school} magic" (`kind: honor`, value 0 — it costs you nothing) with npcValue from the (archetype × school) table in §5. Then you Concede it like anything else. |
| **Call in** | 1 Connections | yes | Reveal npcValue of **every** clause whose `factionId` matches the NPC's faction, and Goodwill +1. Only in the pool if faction rep ≥ 1 (unchanged source rule). |
| **Wait** | 1 Patience token | **no** | The next verb does not cost patience and does not trigger the mid/final demand beats. Use: probing without burning clock. |
| **Handshake** | — | ends | Sign the agreed package (§4e). Disabled while the package is empty. |
| **Walk away** | — | ends | Nothing signs. Faction rep unchanged. |

There is no Pass. Doing nothing is not a move at a table; if you have nothing to do, shake or walk.

Design note on why Ask is free: the cost of a bad Ask is the refusal (Goodwill −1/−2 and a burned turn, doubled when Cold). That is enough to stop spray-and-pray, and it keeps the core verb available every turn without a token economy gating it — the token economy gates *information and modifiers*, which is where the build expression lives.

---

## 4. NPC behaviour

The NPC has no independent turn. They react to every turn-costing player verb, and they act on their own at exactly two patience beats.

### 4a. Reaction to Ask

Let `d = npcValue − Credit` (the deficit).

| Condition | Reaction |
|---|---|
| `d ≤ 0` | **Agree.** Bark by band of npcValue (0–1 "take it", 2–3 "fair", 4–5 "…very well" — a tell that this cost them). |
| `0 < d ≤ CounterWindow` (2) and a counter target exists | **Counter-propose** (§4b). |
| otherwise | **Refuse.** Clause → refused. Goodwill −1 (−2 if `d ≥ 4`, "insulted"). Bark by deficit band: 1 "not quite", 2–3 "no", ≥4 "you insult me". The band is a free, honest tell of how far off you were. |

If the clause has a rider, the reaction adds the rider to the ask before computing `d` (the rider's npcValue is *credited* — it's something you'd give — so riders make asks *easier* to get agreed while costing you value; that's the trade they represent).

### 4b. Counter-proposal

They name one open `yours` clause and say "that, if you add this." Selection by `counterStyle` (authored, archetype default in §5):

- **fair**: the open `yours` clause with the *smallest* npcValue that still covers `d`.
- **greedy**: the open `yours` clause with the *largest* npcValue.

The player sees a two-button prompt: **Accept** (both clauses → agreed, Credit updated for both; costs no extra turn) or **Decline** (the Ask'd clause stays open — not refused — no Goodwill change; the turn is already spent). Either way, the player has just learned that the named clause has npcValue ≥ d (fair) or is their top want (greedy). The counter is the NPC's main way of talking, and it always tells you something true.

### 4c. Reaction to Concede (the tell that replaces stances)

Bark intensity by npcValue band of the conceded clause: 0 "shrug", 1 "nod", 2–3 "that's worth something", 4–5 "eyes light up". The portrait uses **three** expression states (neutral / pleased / displeased) driven by the last reaction — the v2 five-stance art contract collapses to this, which is also cheaper.

Credit band shown to the player at all times, derived from Credit: **"in your debt"** (Credit ≥ 3), **"square"** (0–2), never negative (an Ask that would go negative is refused or countered, so Credit never drops below 0). Embassy II replaces the band with the exact number.

### 4d. The two demand beats

- **Mid-table** (`patience == floor(basePatience/2)`, once): the NPC names the open `yours` clause they value most: "Before we go further — I'll want {clause} in this." Free information, no forced action. Fires *after* the player's action resolves.
- **Final warning** (`patience == 1`, once): they name it again (or the next-best if it's agreed) as an ultimatum. If the player's next action is to Concede that clause, patience +2 and the table continues. Any other turn-costing action ends the table (they leave). Handshake and Walk are always available.

Opportunist only: the mid-table beat instead **adds a rider** to their highest-`value` open clause ("the charts? Those come with a finder's cut now"). It is announced, visible, and can be struck with Argue. This is the one place the Opportunist's "always has an angle" identity survives — as a *visible* twist, not a face-down penalty.

### 4e. Handshake and the rare squeeze

On Handshake:
1. If Grievance is **false**: sign immediately. Warm adds sweetener + rep.
2. If Grievance is **true**: the squeeze. They demand the open `yours` clause they value most ("One more thing, {school}…"). Player chooses **Concede it** (→ agreed, sign), **Hold firm** (shown odds: `HoldOdds = clamp(35 + 8 × (Goodwill − 3), 20, 80)`% — blink = sign as is; bristle = Goodwill −2, patience −1, table continues, no second squeeze), or **Walk**. Grievance cause is shown in the prompt so the player knows this was earned, not random.

Expected frequency: Grievance requires a creed clash (roughly 1–2 schools per archetype), a bad faction standing, or having intimidated. Neutral-faction, non-clashing tables — the majority — never squeeze. That satisfies "much more rare / tied to mismatched ideology."

---

## 5. Archetype tables

### 5a. Default `npcValue` by `(archetype, kind)` — used when a clause doesn't author its own

| kind → | gold | goods | lore | service | passage | honor | favor | obligation | spell |
|---|---|---|---|---|---|---|---|---|---|
| Merchant | 4 | 3 | 1 | 2 | 2 | 1 | 3 | 3 | 1 |
| Commander | 2 | 2 | 1 | 4 | 3 | 3 | 2 | 4 | 1 |
| Scholar | 1 | 1 | 4 | 2 | 1 | 2 | 2 | 2 | 4 |
| Opportunist | 3 | 3 | 2 | 2 | 2 | 0 | 4 | 3 | 2 |
| Idealist | 1 | 1 | 2 | 3 | 2 | 4 | 2 | 1 | 2 |
| Survivor | 4 | 4 | 1 | 3 | 3 | 2 | 1 | 2 | 1 |

`kind` is an authoring convenience; authors override `npcValue` freely. The *differences between rows* are the game: a clause the Merchant rates 1 and you rate 3 is where surplus comes from, and different archetypes make different clauses cheap.

### 5b. Archetype flavour

| Archetype | Patience | Start Goodwill mod | counterStyle | Default `distrustsSchools` | Sweetener (Warm close) |
|---|---|---|---|---|---|
| Merchant | 8 | 0 | greedy | — | +1 Offering token next table / 20 gold |
| Commander | 6 | 0 | fair | Enchanter, Necromancer | +1 Demonstration |
| Scholar | 10 | 0 | fair | Necromancer | lore unlock |
| Opportunist | 6 | −1 | greedy | — | +1 Connections |
| Idealist | 7 | +1 | fair | Necromancer, Enchanter | +1 Charm |
| Survivor | 5 | +2 | fair | Necromancer | +1 Patience |

Necromancer is distrusted by four of six — that's the school's stated negotiation identity (feared) and the reason its signature move is information (Commune) rather than warmth.

### 5c. Demonstration value by `(archetype × school)`

| | Adept | Elem. | Druid | Necro | Tinker | Ench. | Arcanist | Chrono |
|---|---|---|---|---|---|---|---|---|
| Merchant | 1 | 2 | 1 | 0 | 3 | 2 | 1 | 2 |
| Commander | 1 | 4 | 1 | 2 | 3 | 0 | 1 | 1 |
| Scholar | 2 | 1 | 2 | 1 | 3 | 1 | 4 | 4 |
| Opportunist | 1 | 2 | 1 | 2 | 3 | 3 | 1 | 2 |
| Idealist | 2 | 1 | 4 | 0 | 1 | 1 | 1 | 2 |
| Survivor | 1 | 3 | 4 | 0 | 3 | 1 | 1 | 1 |

A Demonstration costs you 0 value, so a 3–4 here is nearly free Credit — the school-fit payoff the original doc wanted.

### 5d. School signature moves (once per table, free action unless noted)

| School | Move | v3 effect |
|---|---|---|
| Adept | Improvise | +1 token of choice (unchanged) |
| Elementalist | Show of Power | Your next Ask this table is resolved with Credit +3 (awe). Costs the turn. |
| Druid | Quiet Grove | Goodwill +2 |
| Necromancer | Commune | Reveal npcValue of their two highest-valued open clauses (either side). "The dead know what he wants." |
| Tinker | Fabricate | Add a `yours` clause "Fabricated device" (`kind: goods`, value 1, npcValue 3 for all archetypes). |
| Enchanter | Beguiling Weave | Choose one *agreed* `theirs` clause: its npcValue counts as 0 in Credit from now on (they forget what it cost them). Costs the turn. |
| Arcanist | Omniscient Read | Reveal every npcValue on the table. |
| Chronomancer | Rewind | Restore the snapshot taken before your last action (existing implementation, re-pointed at the new state). |

---

## 6. Starting values

- **Goodwill** = 3 + faction standing modifier (Allied +2, Friendly +1, Neutral 0, Unfriendly −1, Hostile −2) + archetype modifier (§5b) + court-standing pre-load where the court system supplies one (Trusted → +3, Welcome → 0), clamped 0–10. The `factionRep = 0` hardcode flagged in July is removed for real this time: read `GuildSaveData` standing for `Data.FactionId`.
- **Credit** = Goodwill (nothing agreed yet).
- **Patience** = `basePatience` (§5b defaults; JSON overrides).
- **Grievance** per §2e.
- Token pool: `BuildTokenPool` unchanged.

---

## 7. Scoring

- **Surplus** `S = Σ value(agreed theirs) − Σ value(agreed yours)`.
- **Par** `S*` = the maximum surplus over all feasible packages using **starting Goodwill only, no tokens, riders enforced, `requiresWarm` clauses excluded**. Tables are ≤ 12 clauses, so this is a brute-force over ≤ 2^12 subsets at table open; cache it. (The prototype's solver and `ledger_solve.py` are the reference.)
- **Stars**: `S ≥ S*` → 5; `≥ 0.75 S*` → 4; `≥ 0.5 S*` → 3; `≥ 0.25 S*` → 2; else 1. `S ≤ 0` → 1 regardless. Tokens and school moves can push `S` past `S*`; cap at 5.
- Warm close: +1 rep and sweetener (not stars — stars measure the deal, mood measures the relationship; keep them separate so a cold-blooded 5★ is possible and a warm 2★ is possible).
- `DealRecord` unchanged in shape; `Zone` field is written as the Mood name.

Why par is computed rather than authored: it makes every authored table self-balancing. An author can add or remove clauses and the star ladder stays honest without retuning thresholds — the failure mode of v1/v2 where "4–5★ was mathematically unreachable" cannot recur.

---

## 8. Encounter JSON (v3 schema, additive)

```json
{
  "id": "jade_coast_merchant",
  "title": "The Spice Factor",
  "npcName": "Corvo Saldini",
  "archetype": "Merchant",
  "factionId": "saldini_combine",
  "basePatience": 8,
  "counterStyle": "greedy",
  "distrustsSchools": [],
  "openingText": "...",
  "dialogueAccept": "...", "dialogueWalkaway": "...",
  "clauses": [
    { "id": "charts",   "side": "theirs", "kind": "lore",    "text": "Harbor charts of the Jade Coast",         "value": 3, "npcValue": 1, "chartRadius": 12, "chartCenter": "tidewrack_harbor", "revealPoiId": "sunken_customs_vault" },
    { "id": "contract", "side": "theirs", "kind": "gold",    "text": "Spice contract",                          "value": 5, "npcValue": 4, "goldDelta": 90 },
    { "id": "passage",  "side": "theirs", "kind": "passage", "text": "Berth on the Combine's sloop",            "value": 3, "npcValue": 2, "supplyAnchorPoiId": "tidewrack_harbor" },
    { "id": "intro",    "side": "theirs", "kind": "honor",   "text": "Customs seal of the Combine",             "value": 2, "npcValue": 2, "patrolEvasion": {"factionId":"saldini_combine","lunations":"run"}, "reputationDelta": 1, "rider": "favor" },
    { "id": "tuition",  "side": "theirs", "kind": "spell",   "text": "Tuition: Silver Tongue",                  "value": 3, "npcValue": 2, "spellId": "enchanter_silver_tongue", "requiresWarm": true },
    { "id": "gold60",   "side": "yours",  "kind": "gold",    "text": "60 gold",                                 "value": 3, "npcValue": 3, "goldDelta": -60 },
    { "id": "escort",   "side": "yours",  "kind": "service", "text": "Escort his caravan to Tidewrack",         "value": 2, "npcValue": 4, "fuelDelta": -4 },
    { "id": "tides",    "side": "yours",  "kind": "lore",    "text": "Your tide tables",                        "value": 1, "npcValue": 1 },
    { "id": "exclusive","side": "yours",  "kind": "favor",   "text": "Exclusive dealing this cycle",            "value": 2, "npcValue": 3 },
    { "id": "favor",    "side": "yours",  "kind": "favor",   "text": "A favor owed to the Combine",             "value": 2, "npcValue": 2 }
  ]
}
```

`npcValue` omitted → §5a default. `counterStyle`/`distrustsSchools` omitted → §5b default. The old `terms` array is still parsed by a migration shim (§10) so existing files load until rewritten.

---

## 9. Worked decode — Corvo Saldini, Enchanter wizard, Neutral standing

Setup: Goodwill 3 (+0 faction, +0 archetype). Credit 3. Patience 8. Pool: 2 Charm (Enchanter innate ×2), 1 Connections (gated off — rep 0), 1 Persuade (universal), 1 Demonstration (universal), 1 Insight (Library building). Grievance false (Enchanter not distrusted, rep 0, no Intimidate yet).

Par (brute force, Goodwill 3): **S\* = 9** — take charts + contract + passage (npcValue 1+4+2 = 7) for the escort alone (4): Credit 3 + 4 − 7 = 0. Take-everything-give-everything is +3 → 2★. The spread between "sign whatever" and "read the table" is the game.

| # | Player | Credit before | NPC | Credit after | Pat. | What the player learned |
|---|---|---|---|---|---|---|
| 1 | Ask **charts** | 3 | Agree, band 0–1 bark: "Charts? Take them, they're a season old." | 2 | 7 | charts npcValue ≤ 3, and the bark band says 0–1. |
| 2 | Ask **contract** | 2 | d = 2 → counter (greedy): "The contract — if you ride escort for my caravan." | 2 | 6 | escort is his top want. contract npcValue ∈ {3,4}. |
| — | **Decline** the counter | 2 | "Suit yourself." contract stays open. | 2 | 6 | (no cost beyond the turn already spent) |
| 3 | Probe **escort** (Insight) | 2 | "…worth 4 to him." | 2 | 5 | escort = 4. Escort costs the player 2 value. Good trade. |
| 4 | Concede **escort** | 2 | Eyes light (band 4–5). Credit +4, Goodwill +1 → 4 ("generous"). **Mid-table beat fires (patience 4):** "Before we go on — I'll want 60 gold in this." (his top *remaining* want; gold60 and exclusive tie at 3, first in authored order wins) | 6 | 4 | gold60 is his top remaining want — a thing you'd rather keep. |
| 5 | Ask **contract** | 6 | Agree (d = 4−6 < 0), band 4 bark: "…very well. The contract is yours." | 2 | 3 | contract = 4 (bark band). |
| 6 | Ask **passage** | 2 | Agree (d = 0), band 2. | 0 | 2 | passage = 2 exactly — a 0-credit agree is a precise tell. |
| 7 | **Handshake** | 0 | Grievance false → signs. Mood Even (Goodwill 4) → no sweetener. Final warning never fired (patience 2). | — | — | — |

Package: charts (3) + contract (5) + passage (3) = 11 taken; escort (2) given. **S = 9 = S\* → 5★.** Payload: +90 gold, 12 hexes of coast charted with the sunken customs vault marked, Tidewrack harbor as a supply anchor this run, −4 fuel. Two Charms and the Demonstration unspent — had the player wanted the tuition clause, Charm ×2 + Demonstration (Enchanter vs Merchant = 2) → Goodwill 6, not Warm; needs one more Charm source or Connections. Correct: tuition should require building for it.

Naive line for contrast: Ask contract turn 1 (d = 1 → counter: escort; accept) → Credit 3+4−4 = 3; Ask passage (agree) → 1; Ask charts (agree) → 0; Ask intro + favor rider (2 credited, 2 debited → d = 0, agree) → 0; Concede gold60 (+3) → 3; handshake. S = (5+3+3+2) − (2+2+3) = 6 → 67% of par → 3★. Still a good deal — the naive player who just trades is *rewarded*, they just don't hit par. Nobody signs a losing deal by accident: the only way to go negative is to concede things you value without asking for anything.

## 9b. Worked decode — Sister Maretta (Idealist), Necromancer wizard, Neutral standing

Goodwill 3 + 1 (Idealist) = 4. Patience 7. **Grievance TRUE** (Necromancer ∈ distrustsSchools). Par at Goodwill 4: **S\* = 9** — take everything, give **vow** (value 1, npcValue 4) + **heal** (2/3): credit 4 + 7 − 10 = 1. The vow is the entire puzzle: worthless to you, everything to her.

Short line: Commune (free) → reveals vow = 4 and tithe = 4 (her two highest). Concede vow (Credit 8, Goodwill +1 → 5). Ask novice (3 → Credit 5). Ask shelter (1 → 4). Ask tithe (4 → 0). Ask blessing (d = 2 → counter, fair style: smallest open `yours` npcValue ≥ 2 is the relic (2) → "the blessing, if the relic goes to the Circle" → Accept: Credit 0 + 2 − 2 = 0). Package so far: S = (3+2+3+4) − (1+3) = 8. Handshake → **squeeze** (Grievance: creed clash): "One more thing, deathspeaker. The sick in the east cloister." Odds to hold: 35 + 8×(5−3) = 51%. Concede heal → sign at S = 6 → 67% → 3★. Hold firm and blink → S = 8 → 89% → 4★; bristle → Goodwill 3, patience −1, keep playing. Par 9 needed skipping the blessing (it cost the relic, value 3, for value 2 — a trap the fair counter makes tempting). That's the squeeze doing its job: a real risk beat that only exists because you brought a Necromancer to a shrine, sitting on top of a table that already had a real decision in it.

---

## 10. Migration from v2

**Data (`Data/Negotiations/*.json`, 8 files):** rewrite each by hand — they are small. Shim for the transition: loader accepts `terms[]` and converts: `favorPlayer:true` → `side: theirs`, `false` → `side: yours`; `value = clamp(round(|goldDelta|/20) + 2·|reputationDelta| + (loreUnlock?2:0) + |stepsDelta|, 1, 6)`; `isHidden` penalty terms (favorPlayer false + hidden) → become a `rider` on the highest-`value` theirs clause; hidden bonus terms → `requiresWarm: true`; `startingPosition/weight/npcResolve/npcGuile/npcPoise` ignored. Log a warning per shimmed file so they get rewritten.

**Code:**
- `NpcArchetype.cs`: `DealTerm` → `Clause` (fields §2a; keep the payload fields byte-for-byte). Delete `NpcStance`, `NpcResource`, `DealTerm.Position/Weight/Locked/StartingPosition`, `ArchetypeBehavior.RollStance/DefaultNpcPool/ResolveDisplayName`. Add `ArchetypeBehavior.DefaultNpcValue(archetype, kind)`, `DemonstrationValue(archetype, school)`, `DefaultDistrusts(archetype)`, `DefaultCounterStyle`, `DefaultPatience`, `StartGoodwillMod`, `Sweetener`.
- `NegotiationState.cs`: rewrite. State = clauses, Goodwill, Credit (computed), Patience, Grievance, flags (midBeatFired, finalBeatFired, warmRevealFired, squeezeFired, showOfPowerArmed), token pool, log, `LastReaction` for the UI. Verbs §3, reactions §4, scoring §7 incl. `ComputePar()`. Keep `NegotiationLogKind` and `OnLogEntry`; drop `OnStanceChanged`, `OnTensionChanged` → `OnGoodwillChanged`, add `OnReaction(ReactionKind, clauseId, band)`. Keep Rewind snapshot machinery. Keep `UseSchoolMove` with §5d bodies.
- `NegotiationBarks.cs`: replace stance tables with reaction bands: `AgreeBark(archetype, band)`, `CounterBark(archetype, clauseText)`, `RefuseBark(archetype, deficitBand)`, `ConcedeBark(archetype, band)`, `MidDemand`, `FinalDemand`, `SqueezeOpen(archetype, cause)`, `SqueezeBlink/Bristle`, `WarmReveal`. Spoken-move lines (Module D) survive as the verb labels: "Ask for the charts" / "Give him the tide tables" — the verb *is* the sentence, no separate bark table needed for player lines.
- `NegotiationManager.cs`: two columns of slips (THEY HOLD / YOU HOLD) with a ledger strip between them showing agreed items moving across; goodwill scale; credit band; patience pips. **Interaction model (ruled 2026-09-16 after prototype v1 felt clunky): the slip is the verb.** Selecting a `theirs` slip offers exactly one button, "Ask for it"; a `yours` slip offers exactly one, "Give it". No helper copy on the slip — the button is the whole affordance. Tokens live **on the table** (the rack sits at the foot of the ledger column, "your leverage"), as clickable chips with a glyph: Insight / Persuade / Intimidate enter a targeting mode (valid slips highlight, others dim, one-click cancel); Charm / Offering / Demonstration / Connections / Patience fire on click. The only table-level buttons are the school move, Shake hands, and Walk away. No verb list ever appears.
  **Tokens are magic and must visibly act on the board (ruled 2026-09-16, "orphaned buttons" note).** FX contract, one per token, all Godot tweens/shaders on existing nodes: Insight — target slip glows violet and its hidden value *flips* face-up; Persuade — amber burn, slip shivers, the value re-writes lower; Charm — goodwill cells fill one by one with a warm pulse, portrait ring pulses green; Intimidate — table shakes, slip slams into the ledger with a red rim, portrait ring flashes red; Offering — purse slip drops onto your side; Demonstration — a slip *materialises* in the school's colour with a screen wash; Connections — every favor/honor slip flips at once; Patience — the patience pips freeze blue. School moves add a full-screen wash in the school colour plus the relevant slip FX. The prototype implements all of these in CSS as the reference timing. Counter/squeeze modal; result panel with S / S\* / stars and the payload list. Portrait: three states. Delete stance label, NPC pool chips, threat markers, ghost trails, "Table details" toggle (nothing technical is left to hide — every line is dialogue or scene).
- `NegotiationManager.cs` reward application on sign: the §2f verbs route through `NegotiationContext` on return exactly as `RevealSupplyCaches`/`SuppliesDelta` do today (fuel, chart, reveal, unlock, anchor, evasion, safe conduct are new context fields; anchor/evasion/safe conduct are run-scoped flags on `ExpeditionManager`, chart/reveal/unlock write the world array).
- `NegotiationTuning.cs`: `CounterWindow=2`, `InsultDeficit=4`, `GenerousThreshold=3`, `WarmGoodwill=7`, `ColdGoodwill=2`, `HoldOddsBase=35`, `HoldOddsPerGoodwill=8`, `HoldOddsMin/Max=20/80`, `FinalDemandPatienceRefund=2`, star fractions `0.75/0.5/0.25`, `MaxParClauses=12`. Remove all v2 constants.
- `NegotiationPortrait.cs` — **animated, voiced portrait (ruled 2026-09-16).** Not static PNGs per expression: a layered 2D rig per archetype (head, hair, brows L/R, eyes, mouth as separate sprites — AnimatedSprite2D/Skeleton2D, no plugin) driven by three inputs: `mood` (neutral/pleased/displeased → brow angle + resting mouth), `talking` (mouth flap synced to the typed bark, ~30 ms/char), `blink` (timer). Voice: **archetype gibberish, not recorded lines** — a short per-archetype syllable bank (or a synthesised blip with a base pitch and waveform per archetype: Commander low/saw, Idealist high/sine, Merchant mid/triangle, etc.) played per voiced character while the bark types. Real VO only for the fixed-text beats that never substitute a `{clause}` — opening, walkaway, accept, squeeze open, blink/bristle: ≤ 8 lines × 6 archetypes, recordable in an afternoon and localisable. Barks with substitutions stay gibberish + text. Art contract: 6 rigs (5–6 layers each) replaces the 36-PNG stance sheet.
- Slip face: **one number** — the trade value in a gold seal. No "worth N to you" prose. Their valuation, once known, is a small violet ◉ N pip under the seal; hidden = nothing shown.
- `DealRecord`: no shape change; `Zone` string carries Mood.

**Order of work:** (1) this spec agreed → (2) prototype playtest (already delivered) → (3) `NpcArchetype.cs` + `NegotiationTuning.cs` + JSON rewrite (data first, builds against nothing) → (4) `NegotiationState.cs` with a headless test harness that replays §9 and §9b and asserts the tables in §12 → (5) `NegotiationBarks.cs` → (6) `NegotiationManager.cs` → (7) build gate, in-Godot playtest across all six archetypes. Live-file paste rule applies to `NegotiationManager.cs` (integration-heavy) before (6).

---

## 11. Integrations preserved (verbatim semantics, renamed inputs)

| Integration | v2 hook | v3 hook |
|---|---|---|
| S3 Beguile `TensionShift` | tension −N | Goodwill +N |
| S4 spell tuition injection + Cordial gate | injected term, `Zone == Cordial` at accept | injected clause `requiresWarm: true` on `theirs`, `kind: spell` |
| S5 `ResolvedCordial` | `Zone == Cordial` | `Mood == Warm` at sign |
| C5 patron token | +1 token | unchanged |
| Court standing → starting tension | tension mod | Goodwill mod (§6) |
| Court "seeds hidden terms" | face-down terms | riders / `requiresWarm` clauses seeded from Regard |
| `EncounterRouter` return path | `SetResult(...)` | unchanged signature; `cordial` argument = Warm |
| Hall of Records `RecordDeal` | stars/score/zone | stars / S / Mood |
| Embassy tier 2 | precise intent line | exact Credit number instead of band |
| War Room / Courier Station | intent preview / archetype pre-reveal | Courier: archetype pre-reveal unchanged. War Room: reveal one npcValue at table open. |

---

## 12. Acceptance tests (headless harness, must pass before the Manager is written)

1. **Par**: Corvo table at Goodwill 3 → `S* == 9`; Maretta at Goodwill 4 → `S* == 9`.
2. **§9 replay** produces exactly the Credit column and reaction kinds in the table, final `S == 9`, stars 5, Mood Even, no squeeze.
3. **§9b replay** (Concede heal at squeeze) → `S == 6`, stars 3; squeeze fired with cause `CreedClash`. Hold-firm forced to blink (seeded RNG) → `S == 8`, stars 4.
4. **Credit never negative**: fuzz 10k random verb sequences on all 8 tables; assert `Credit ≥ 0` after every step.
5. **No post-sign reveals**: after Handshake, the set of payload deltas applied equals the set displayed on agreed slips at the moment Handshake was pressed. (Fuzz.)
6. **Rider surfaces on Ask**: Ask `intro` → the reaction text names `favor`; agreeing agrees both; declining leaves both open.
7. **Refuse costs**: deficit 1–3 → Goodwill −1, clause state refused; deficit ≥ 4 → −2. Cold mood → patience −2 on refuse.
8. **Counter selection**: greedy Merchant counters with the largest-npcValue open yours clause; fair Idealist counters with the smallest that covers `d`; no candidate → refuse.
9. **Beats**: mid beat fires exactly once at `patience == floor(base/2)` and names the max-npcValue open yours clause; final beat at 1; conceding the named clause refunds +2; any other turn-costing verb at patience 1 → `TheyLeft`.
10. **Wait**: a Patience token followed by any verb leaves patience unchanged and does not fire beats.
11. **Squeeze gate**: Grievance false → Handshake signs with no prompt on all 8 tables for all 8 schools except the authored clashes; Intimidate anywhere → Grievance true.
12. **Idealist + Intimidate** → immediate walkaway (unchanged).
13. **Warm**: Goodwill ≥ 7 at sign → sweetener applied, +1 rep, `requiresWarm` clause signable; at 6 → not signable, no sweetener.
14. **Stars monotone**: for any table, adding a clause with value > 0 to the taken set never lowers stars.
15. **Rewind** restores clauses' states, Goodwill, Patience, Grievance, flags, pool.
16. **Migration shim**: all 8 current JSONs load through the shim with no exception and produce ≥ 2 theirs clauses and ≥ 2 yours clauses each.

---

## 13. Rulings needed (before step 3 of §10)

1. **Credit visibility**: band by default and exact number behind Embassy II (spec), or exact number always? (I recommend the spec: the band keeps Insight/Commune/Omniscient Read meaningful; exact-always makes the table a solved knapsack from turn 1.) 
2. **Refused clauses**: permanently refused this table (spec), or re-askable after a Concede? (Spec: permanent — it is the commitment rule applied to the NPC too, and it makes a wild Ask actually cost something you can see.)
3. **Survivor ethics**: the design doc's "exploit the refugees for 1★ with rep consequences" — in v3 a Survivor table with Goodwill 5 start and cheap asks is *easy* to strip. Author negative `reputationDelta` on the exploitative asks (my default), or add a rule?
4. **Confirm the art contract shrink** (36 → 24 portrait PNGs) before any portrait work starts.

*Confidence: that the ledger fixes the three structural complaints (symmetric verb, punitive hidden info, complexity on governors) — high. That the specific numbers in §5 and §7 are tuned — low; they are seeded so the prototype and the harness can start, and the par-relative star ladder is designed so that mis-tuned authoring degrades gracefully instead of making stars unreachable.*
