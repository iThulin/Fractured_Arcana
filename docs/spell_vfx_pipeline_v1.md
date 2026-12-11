# Spell VFX Pipeline v1 — the presentation seam

Date: 2026-09-11
Status: **Phase 1 and 2a verified in-engine 2026-09-11** (player casts, enemy/martial
strikes). **Phase 2b built, awaiting build+run**: card-JSON `vfx` block and element-tag
palette. Nothing git-committed yet.
Scope: give every cast, hit and death a visible animation without the rules engine ever
waiting on one. Projectiles, bursts, damage numbers and deferred death-hide, driven by data
the engine already has (`Delivery`, card school). Hand-authored art plugs in later without
touching the engine seam.

Engine facts this doc is written against (verified on the live checkout 2026-09-11):

- Godot 4.6.1, .NET 8, C#, **Forward+**.
- The rules engine is synchronous: `Resolver.ResolveTop` runs every effect of a `StackItem`
  to completion; `DealDamageEffect.Resolve` → `Unit.ApplyDamage` mutates `Stats` and
  called `RefreshHealthBar()` on the spot.
- `CombatSim.Active` is the R22 preview gate: the real resolver runs in simulation on every
  card hover and must produce no visuals.
- `TargetSet.Delivery` (`Untyped | Bolt | Arc | Burst | Ground | Melee`) is set by the
  selectors for cover; `Untyped` is the legacy default on most school cards.
- `StackItem` carries `CasterUnit`, `Targets`, `SourceCard`; `Rules.SchoolOfCard(card)`
  yields the school name; `SchoolColors.GetBorderColor(CardSchool)` is the palette.
- `Unit.Die()` hid the body immediately (`Visible = false`); the node is freed later by a
  cleanup pass in `CombatManager`.

---

## 1. Ruling — event queue, not async effects

**Rejected:** making `Resolve` async / awaiting a projectile inside an effect. It would break
the stack model, Spell Storm / Convergence (casts inside casts), the R22 preview (which
runs the real resolver), and would put scene-tree lifetime into rules code.

**Adopted:** the rules emit `VisualEvent`s into a queue and return. A `CombatPresenter`
node replays the queue in order on its own clock and applies the *displayed* consequences
(health-bar refresh, damage number, hide-on-death) only when the matching event lands.
The rules never wait on it and know it only through three static entry points that no-op
when no presenter is live or `CombatSim.Active` is true.

Consequences that follow from this and are deliberate:

- **Self-draining.** The presenter's `_Process` starts playback whenever the queue is
  non-empty. Enemy turns, DoT ticks, triggers and out-of-band resolves all get the same
  treatment as a player cast; nothing has to call a flush.
- **Numbers are the mitigated numbers.** The Damage event is emitted from
  `Unit.ApplyDamage` after `ComputeMitigation`, so what pops is what landed
  (hp / shield / armour split).
- **No input lock in phase 1.** The sim is already resolved when visuals play, so overlap
  is cosmetic. `CombatPresenter.IsPlaying` exists for a later lock; a backlog above 6 events
  auto-fast-forwards 2.5×, and `Skip()` runs 6× until the queue empties.
- **Positions are snapshotted at emit time.** Cast targets and damage victims are recorded
  as world points, so a unit that moves, dies or is freed before playback does not break
  the visual.

## 2. Files

| file (Scripts/Systems/Combat/Presentation/) | role |
|---|---|
| `VisualEvent.cs` | the record: Cast / Damage / Death; builders `ForCast(StackItem)`, `ForDamage`, `ForDeath` |
| `CombatPresenter.cs` | queue owner + player; static `EmitCast`, `TryDeferDamageVisual`, `TryDeferDeathVisual`, `Ensure(host)` |
| `VfxLibrary.cs` | (archetype, school) → node; procedural defaults; `Register(key, PackedScene)` for authored overrides |
| `ProjectileVfx.cs` | emissive core + additive particle trail; `Launch(from, to, speed)` awaitable; straight or lobbed |
| `BurstVfx.cs` | flash sphere + sparks (+ ground ring); `Play(speed)` awaitable; used for burst, impact, caster release |
| `DamageNumber.cs` | billboard `Label3D` "-N" rise-and-fade, colour by pool |

Commit the `.cs.uid` siblings Godot generates on first open.

## 3. Seam patches (four, all applied; one-match asserted)

1. `RulesManager.cs` `Resolver.ResolveTop` — `CombatPresenter.EmitCast(item);` immediately
   before `s.ResolutionDepth++`, i.e. before the effect loop, so the projectile precedes the
   numbers it causes.
2. `Unit.cs` `ApplyDamage` — the `RefreshHealthBar()` after `Stats.Health = …` became
   `if (!CombatPresenter.TryDeferDamageVisual(this, hpLoss, shieldLoss, armorLoss)) RefreshHealthBar();`
3. `Unit.cs` `Die` — `Visible = false` became `if (!CombatPresenter.TryDeferDeathVisual(this)) Visible = false;`
4. `CombatManager.cs` `_Ready` — `CombatPresenter.Ensure(this);` after `State = new GameState();`
   (adds via `CallDeferred`, per the Mac build rule).

Every other `RefreshHealthBar()` call site is untouched and still refreshes immediately;
the only deferred one is the direct-hit path. `ApplyDamageSkippingLinks` (redirect path)
is unchanged.

## 4. Archetype × school matrix

Archetype comes from `Delivery`; palette from the card's school (neutral warm-grey when
unknown — enemy abilities, triggers).

| Delivery | archetype | plays as |
|---|---|---|
| `Bolt` | `bolt` | caster release flash → straight fast projectile per unit target → impact burst per target |
| `Arc` | `arc` | same, lobbed parabola, slower ("willed") |
| `Burst`, `Ground` | `burst` | caster release flash → ground burst at the centroid, radius grown to cover the points |
| `Melee` | `impact` | impact burst on each target, no travel |
| `Untyped` + unit targets | `arc` | the legacy default for school cards reads as magic (the cover rule's "magic goes around walls") |
| `Untyped` + tile targets | `burst` | |
| `Untyped`, no targets | — | nothing (self buffs, draw, mana) — phase 2 adds a buff aura |

Palette precedence (2b): `vfx.style` named palette → first element tag on the half
(`fire`, `ice`/`frost`, `storm`, `earth`/`stone`, `arcane`, `necrotic`, `spirit`, `temporal`,
`enchant`, `construct`, `growth`, `glyph`; emissive variants in `VfxLibrary` where defined,
else `ElementColors.Get`) → school border colour → neutral. Archetype precedence:
`vfx.archetype` (`bolt|arc|burst|impact|none`) → `Delivery` table above.

Card JSON, per half, optional and additive:

```json
"vfx": { "archetype": "bolt", "style": "void" }
```

Upgrade nodes can patch it like any field (`"field": "vfx.style"`). Built-in style palettes:
fire, ember, frost, ice, storm, lightning, earth, stone, void, shadow, blood, holy, light,
nature, growth, spirit, temporal, arcane, gold, glyph, oil, steam.

Override keys for `VfxLibrary.Register`: `"<archetype>/<style>"`, then `"<archetype>/<School>"`,
then `"<archetype>/*"`; archetypes are `bolt`, `arc`, `burst`, `impact`, `cast`. An authored
scene root must derive from `ProjectileVfx` (bolt/arc) or `BurstVfx` (burst/impact/cast).

Timing contract: projectile duration = distance / speed (bolt 14 m/s, arc 9 m/s) clamped
to [0.22, 0.60] s; release flash leads the launch by 0.08 s; damage numbers stagger 0.05 s;
death hide waits 0.35 s after its position in the queue.

## 5. Phase plan

| phase | contents | status |
|---|---|---|
| 1 | seam + procedural bolt/arc/burst/impact + numbers + deferred death | **verified** |
| 2a | martial strike paths emit via `CombatPresenter.EmitStrike` (player attack, enemy `ResolveStrike` both branches, construct shot, siege station, ZoC); no release flash on melee | **verified** |
| 2b | `"vfx": { "archetype", "style" }` on a card half (`CardHalf.VfxArchetype/VfxStyle`, loader, schema) → `VisualEvent` → archetype override + palette; element tag on the half (fire/ice/storm/…) picks the palette ahead of school with no block at all | **built, unverified** |
| 2c | cast animation hook (`UnitVisual.PlayOnce("cast_release")` when the humanoid rig lands); heal/status events; self-buff aura; construct nova/detonation as bursts | next |
| 3 | authored scenes registered under `"<archetype>/<style>"` for signature cards (Disintegrate, Eye of the Storm) | after 2c |
| 4 | input lock while `IsPlaying`; hold-to-skip; quality gate for trails/sparks (no-GPU laptop floor) | polish |
| 5 | painterly art pass: flipbook sprites for sparks/trail, toon-lit bolt core, school-specific burst shapes | art |

## 6. Verification protocol (do before anything else)

1. `dotnet build` — the first real gate. Likely first-compile risks, in order: a Godot C#
   property name I have wrong (all were checked against 4.x docs from memory, not a
   compiler), `Node.MethodName.AddChild` under `CallDeferred`, and `Tween.TweenMethod`
   with `Callable.From<float>`.
2. Open a Skirmish. Cast a single-target damage card: expect release flash at the caster's
   chest, a lobbed school-coloured bolt, an impact flash, then the number and the bar
   moving *after* arrival, not before.
3. Cast an AoE: expect one ground burst at the centre, then staggered numbers.
4. Hover a card (R22 preview): expect **no** visuals — that is the `CombatSim` gate.
5. Kill a unit: the body stays for ~0.35 s after its number, then hides.
6. Enemy turn: enemy strikes show numbers (no travel yet — phase 2).
7. Cast Spell Storm: backlog fast-forward engages; nothing hangs.

## 7. Pitfall index

- **Numbers pop before the bolt arrives** → an effect is refreshing the bar through a
  different path than the patched one; find the `RefreshHealthBar()` and decide whether
  it should defer.
- **Preview hover spawns bolts** → `CombatSim.Active` not set on that path; the presenter's
  `Live` check reads it directly.
- **Nothing ever plays** → `CombatPresenter.Ensure` not reached (scene without
  `CombatManager`), or the presenter exited the tree and `Current` cleared.
- **Body vanishes instantly on death** → cleanup pass freed the node before the Death event
  played; harmless, and the number still pops at the snapshotted point.
- **Bolt flies from the sky** → `CasterUnit` was null on the StackItem (enemy trigger); the
  presenter falls back to an origin above the first target on purpose.
