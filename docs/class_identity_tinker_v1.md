# Class identity: Tinker v1

**Status:** Ruled 2026-10-02 (Magos):
- Construct parts are accepted (2 per construct; each lost part adds +1 Schematics).
- The trap system is retired.
- The rewording is accepted.
- The field kits were "ok, not sold", so the Field Kit archetype is **replaced by the Conduit network** (§3D), and weapon oil and smoke move to the **item system** (§5). This swap is the default; revert it if wanted.

Extends the verb ownership table in `docs/class_identity_elementalist_v1.md` §0.

## 1. Identity

**In one line:** the Tinker builds machines that act on their own, runs them hot, and learns from every one that breaks.

Source: Bram Korro, the Engineer. *"Half his devices work. The other half are research."* *"That wasn't supposed to do that. Write it down."*

**Owns:**
- Constructs that act on their own (the autonomous control model)
- Construct parts
- Heat and Burnout
- Schematics (learning from failure)
- Conduit Links
- Searching the deck for construct cards (Blueprint Requisition)

**Never does:** traps (retired; Enchanter owns them); push or Root; reading other schools' tiles; runes or effects on tiles; structures that bend spells (Arcanist); scry; healing.

**Boundaries:**
- **Schematics versus Grief:** both grow from losses. Schematics is permanent for the fight and improves future constructs; Grief decays and is spent.
- **Summon control models:** Tinker constructs act on their own; Necromancer spirits move when a card tells them to; Druid wildlife is controlled directly.

**Design goal:** new cards add **decisions**, not just more machines: what to bolt where, when to push a construct into Burnout, how to wire the network.

## 2. Engine changes

### 2a. Parts
- Attached to a construct permanently; **max 2 per construct** (the Prototype holds 3).
- When the construct is destroyed its parts are lost, and **each lost part adds +1 Schematics**.
- Each part shows as an icon on the construct's nameplate (readability requirement).

### 2b. Retire the trap system (RULED)
Remove `PlaceTrapEffect`, the `place_trap` registration, `TrapSystem` and the `TrapSystem.OnUnitEntered` call in `Unit.cs`. No card data uses them.

### 2c. Known bug
Chainflex's bottom half moves the caster instead of the construct (flagged 2026-07-10). Fix it with the rewording pass.

### 2d. Shared-board defaults
A non-Tinker caster that deploys a construct (via an Adept off-school card or a signature grant) uses a default construct cap of 2.

## 3. Archetypes and new cards (13; pool 24 → 37)

### A. The Emplacement (turrets and siege)
Existing cards that fit: Deploy Turret, Deploy Cannon, Deploy Sentinel, Bench Turret, Grand Turret, Siege Engine, The Foundry.

| Card | Rarity | Top | Bottom |
|---|---|---|---|
| Firing Solution | C | 1 mana, Studied: Each of your turrets fires at target enemy now. It takes +1 damage per turret. | 1 mana, Reflex: Reduce a construct's setup by 1 turn. |
| Deploy Mortar | U | 2 mana, Studied: Deploy a Mortar (8 HP, 6 damage, range 4–6, indirect fire that ignores line of sight, 1 turn of setup). | 1 mana, Reflex: Your immobile constructs gain 3 armor. |

### B. Redline (Heat and Burnout)
Existing cards that fit: Overclock, Siege Engine (bottom).

| Card | Rarity | Top | Bottom |
|---|---|---|---|
| Vent | C | 1 mana, Studied: Remove all Heat from a construct. Deal that much damage to each enemy adjacent to it. | 1 mana, Reflex: A construct gains 1 Heat and repairs 3. |
| Redline | U | 2 mana, Studied: All your constructs gain 2 Heat and act immediately. | 1 mana, Reflex: A construct at or over its Burnout threshold detonates now, dealing twice its Heat to adjacent enemies. |
| Controlled Demolition | R | 3 mana, Studied: For the rest of the fight, your Burnout detonations don't hurt your allies, and each one adds 2 Schematics. | 2 mana, Reflex: Destroy a construct you control. Deploy a construct card from your hand onto its tile for free. |

### C. Modular (construct parts)

| Card | Rarity | Top | Bottom |
|---|---|---|---|
| Bolt-On Grapple | C | 1 mana, Studied: Attach to a construct: its attacks pull the target 1 tile toward it. | 1 mana, Reflex: Repair a construct 4. |
| Bolt-On Furnace | C | 1 mana, Studied: Attach to a construct: +3 damage, and it gains 1 Heat per attack. | 1 mana, Reflex: Gain 3 armor, or 5 if you control a construct with a part. |
| Plating Kit | U | 2 mana, Studied: Attach to a construct: +6 HP and +2 armor, and enemies within 2 prefer to attack it. | 1 mana, Reflex: Move a part from one construct to another. |
| Prototype | R | 3 mana, Studied: Deploy a Prototype (10 HP, 4 damage) with 3 part slots. Parts attached to it have double effect. | 1 mana, Reflex: Gain 1 Schematics. |

### D. The Conduit Network (replaces Field Kit)
Existing cards that fit: Conduit Link, Chainflex, Arc Bolt, Conduit Web, Conduit Singularity, Drone Bay (bottom).

| Card | Rarity | Top | Bottom |
|---|---|---|---|
| Daisy Chain | C | 1 mana, Studied: Link a construct to an ally within 3. While they are Linked, whenever the ally attacks, the construct fires at the same target. | 1 mana, Reflex: Repair every Linked construct 2. |
| Ground Fault | U | 2 mana, Studied: Deal 3 damage to every enemy Linked to anything, +1 per Link you control (max +4). | 1 mana, Reflex: Break a Link. The two units it joined each gain 4 shield. |
| Capacitor Bank | R | 3 mana, Studied: Deploy a Capacitor (construct, 10 HP, no attack). Each time a Linked unit takes damage, it stores 1 Volt (max 6). | 2 mana, Reflex: Discharge your Capacitor: deal twice its Volts to the nearest enemy and to each enemy Linked to it. |

"Volt", not "Charge": Charge is the Arcanist's resource.

### Legendary (Regalia candidate)

| Card | Top | Bottom |
|---|---|---|
| Write It Down | 4 mana, Studied: For the rest of the fight, Schematics gains are doubled, and each destroyed construct's parts move to the next construct you deploy. | 3 mana, Reflex: Deploy a copy of the last construct destroyed this fight, with its parts. |

## 4. Final text changes to the existing 24 cards (RULED)

| Card | Change |
|---|---|
| Impact Calculus (top) | **Your nearest construct rams the target: 8 damage to it, 4 to the construct.** |
| Conductor's Baton (top) | **Deal 4 damage. If the target is Linked, deal 4 to each enemy Linked to it.** |
| Conductor's Baton (bottom) | **Repair a construct 3.** |
| Shock Net (top) | **Target enemy is Slowed for 1 turn. If it stands beside one of your constructs, it also takes 4 damage.** |
| Conduit Link (bottom) | **Pull target enemy 2 tiles toward one of your constructs, then deal 4 damage.** |
| Voltaic Lattice (bottom) | **Deploy a Disruptor (construct, 6 HP). At the end of your turn, enemies within 2 of it take 3 damage and are Slowed.** |
| Overclock (bottom) | **Your next construct deploys with +3 HP and +3 damage.** |
| Conduit Feedback (bottom) | **Attach a spare part to a construct: +2 damage and +2 HP.** |
| Chainflex (bottom) | Text unchanged; **fix the wiring** so it moves the construct. |

The other 15 cards stay as they are. **Starter deck:** unchanged apart from the rewording.
**Pool:** 37 cards, roughly 15 C / 11 U / 7 R / 4 L.

## 5. Weapon oil and smoke move to the item system
The 2026-09-29 action audit found weapon oil and smoke **missing from the code**. They are consumables, not Tinker cards:

| Item | What it is | Needs |
|---|---|---|
| **Weapon Oil** | A charge-limited consumable: a martial's next 3 weapon attacks deal +3 and cause Bleed | An attack-rider status |
| **Smoke Bomb** | A thrown consumable: smoke blocks line of sight on a tile and its ring for 2 rounds | The line-of-sight hook built for Elementalist **Steam**; shares that code |

**Supply:** the Scribe's Tower or the city market, per the building-lever note in the audit.

## 6. Build order
1. Retire the trap system; fix Chainflex; apply the rewording (§4).
2. Parts (attachment, cap, nameplate icons, Schematics on loss).
3. Redline and Modular cards; then Emplacement; then Conduit Network.
4. Items (§5), after Steam's line-of-sight hook exists.
5. Register triggers: first part attached, first Burnout, first Schematics tier.

## 7. As built (2026-12-28)

Sections 2 to 4 are built, and so are the Register lines of section 6. Section 5 (items) is not. Where the text above left a gap, this is what the code does. These are working choices, not rulings.

**Burnout**
- Burnout hurts everyone next to the construct, your side included (RULED by Magos, 2026-12-28). Before this it hurt only enemies. Controlled Demolition's ruled text ("Burnout does not damage your units") means nothing otherwise.
- Blow the Valve and Emergency Scuttle hurt only enemies, as their texts say.
- Redline makes each construct act at once and then checks its Heat. The construct still takes its normal action at the end of your turn.

**Constructs**
- They pick the nearest enemy they can hit, so range, line of sight and a Mortar's minimum all count. One that is frozen, stunned or bound does not act.
- A turret is a construct that cannot move and shoots at range 2 or more.
- A side with no Tinker holds at most 2 constructs. The Tinker's own cap and its growth are unchanged.
- New numbers: a Mortar reaches 4 to 6 tiles. A Prototype has Speed 1, range 3 and Burnout 6. A Capacitor gains at most 1 Volt per hit on a Linked unit, and Discharge uses your fullest one.

**Parts** (`ConstructParts.cs`)
- 2 slots, or 3 on a Prototype. A part with no use on a construct is refused (Grapple and Furnace need one that attacks).
- Moving a part takes its HP along but never destroys a construct. If the construct holds several, you choose.
- Plating's pull on enemies reaches 2 tiles, or 4 on a Prototype.

**Links**
- Daisy Chain may link you. The construct fires once per attack, at the first enemy struck, and its shot never sets off another Daisy Chain.
- Trip the Breaker breaks your side's newest Link.
- Magnetic Clamp with no construct on the board pulls nothing and still deals its damage.

**Learning from losses**
- Write It Down: parts it keeps are not lost, so they give no Schematics. They wait until a construct has room.
- The copy gets the lost construct's own parts first, then any that wait.
- Controlled Demolition gives 2 Schematics for a Burnout instead of 1.
- Clear the Site deploys a construct card from your hand onto the freed tile. It costs no more mana and discards the card. A half that works once per fight cannot be used this way.

**Upgrades:** all four tiers of the 13 new cards, and the changed tiers of the reworded ones, had no ruling and are Claude's.

**Conductor's Baton** is finished and in the game (RULED by Magos, 2026-12-28). Its four upgrade tiers are Claude's: the top hits harder and draws a card at tier 4, and the repair adds armor from tier 2.

**Removed:** the code for runes on tiles and for disruption zones. No card uses it now.

**Checking it:** `python3 tools/combat_playtest/run.py tinker --godot <path>`.
