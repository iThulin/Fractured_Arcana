# Unit Visual Pipeline v1 — one rigged humanoid for every unit

Date: 2026-08-07 (renderer facts corrected 2026-09-11: Forward+, not GL Compatibility)
Scope: replace the two current stand-ins — `Player with hat.obj` (players) and the red
`TargetDummy.tres` capsule (enemies) — with a single rigged, animated humanoid built in
Blender, differentiated per unit by **body-shape variant**, **school/archetype tint**, and
**attachment props**. Target: better playtesting readability, not final art. Everything
here is disposable-by-design: when real character models arrive, they replace meshes and
clips but reuse the skeleton, sockets, materials contract, and all the Godot-side code.

Engine facts this doc is written against:

- Godot **4.6.1**, .NET 8, C#, **Forward+ renderer** (migrated from GL Compatibility on
  2026-07-15 — see `painterly_style_guide.md` for the migration learnings: Linear tonemap,
  SSAO off, TAA off, MSAA 4× is the AA of record). Verified on the live Mac checkout
  2026-09-11: `config/features` lists "Forward Plus" and `[rendering]` carries no
  `rendering_method` override (Forward+ is Godot's default). The GitHub copy synced into
  project knowledge lags the repo; trust the checkout, not the synced `project.godot`.
- `project.godot` already sets `animation/compatibility/default_parent_skeleton_in_mesh_instance_3d=true`.
- `Scenes/Combat/Players/Unit.tscn`: `Unit (Node3D)` root → `MeshInstance3D`
  (scale 0.75, y≈0.569, the hat OBJ), `StaticBody3D/CollisionShape3D` (capsule h=1.055 at
  scale 1.35 → ~1.42 world units tall), `NameLabel` at y≈2.59, `HealthBarRoot`.
- `Unit.SetBodyColor(Color)` does `GetNodeOrNull<MeshInstance3D>("MeshInstance3D")` and
  overrides **surface 0** — this breaks silently with a rigged scene and must be rewritten (§12.2).
- `HonoredDeadRecord.MeshResourcePath` is loaded via `GD.Load<Mesh>(...)` in
  `ApplySpiritAppearance` — a .glb is a **PackedScene, not a Mesh**, so this system needs a
  schema change (§12.6).
- Differentiation axes available in data: 8 `CardSchool` colors (`SchoolColors.cs`) and 5
  `EnemyArchetype`s (Soldier, Brute, Defender, Ranger, Wizard) plus the 62-unit JSON roster
  from the enemy-identity work.

---

## 1. Architecture — decide this before opening Blender

One `.blend` file produces one `base_humanoid.glb` containing:

| element | count | purpose |
|---|---|---|
| Armature (skeleton) | 1 | shared by every unit in the game, forever |
| Body meshes | 3 (`Body_Slim`, `Body_Mid`, `Body_Bulky`) | silhouette per role; all skinned to the same armature; Godot shows exactly one |
| Socket bones | 6 | prop attachment points, consumed by `BoneAttachment3D` |
| Animation clips | 7 | idle, walk, attack_melee, cast_channel, cast_release, hit, death |
| Materials | 3 (`M_Tint`, `M_Skin`, `M_Accent`) | the tint contract — code recolors `M_Tint` only |

A second file, `props.blend` → `props.glb`, holds every attachable prop as a separate
named mesh (§9). Props are static meshes — no rigging — positioned so their origin sits at
the grip/contact point.

Why this shape and not alternatives:

- **One armature, multiple bodies** beats per-role models because every animation you
  author works for all 62 units on day one, and the final art can be skinned to the same
  bones later (or retargeted via Godot's `BoneMap`, §8.5).
- **Sockets as bones** beats hardcoded transforms because props then follow animation for
  free — the staff stays in the hand mid-swing.
- **Named-material tint contract** beats "override surface 0" because surface order is an
  import artifact you don't control; material *names* survive the glTF round-trip.

### 1.1 Scale ruling

Author at real-world scale: **1 Blender unit = 1 m, character height 1.75 m** (Mid
variant). glTF is defined in meters and Godot 4 imports it 1:1; authoring at any other
scale is the single most common source of pain (physics, IK, shadow bias all assume
meters). The current in-game stand-in is ~1.4–1.6 units tall, so expect to set a uniform
scale of roughly **0.8–0.9** on the instanced visual in `Unit.tscn` — measure first:
select the current `MeshInstance3D` in the Godot editor and read its AABB in the
inspector (Mesh → expand → AABB), or just drop the new model next to the old one in the
scene and eyeball against a hex tile. Put the correction on the **instance node in
Unit.tscn**, never inside the .glb.

---

## 2. Blender setup

Use **Blender 4.2 LTS or newer** (any 4.x/5.x works; menu names below are 4.x — if a
panel moved in your build, the option names are unchanged). Do not use 3.x — the glTF
exporter's animation modes are better behaved from 4.0 on.

1. New file → General. Delete the default cube; keep the camera/light or delete them
   (they won't export if you use Selected-only export, §10).
2. Scene properties → Units: Metric, Unit Scale 1.0.
3. `N` panel → Item tab stays visible: you will constantly check world positions against
   the proportion table in §4.1.
4. Add two reference planes if you want front/side reference images
   (Add → Image → Reference); optional — the proportion table is enough for a stand-in.
5. Save as `Assets/Source/base_humanoid.blend` **inside the repo** but add
   `*.blend` and `*.blend1` to `.gitignore`'s Godot-visibility only if you don't want
   Godot importing it — better: keep source files in a top-level `Source/` folder OUTSIDE
   the Godot project root, or add a `.gdignore` file to `Assets/Source/` so the Godot
   importer never touches the .blend. **Do the `.gdignore`** — Godot 4 will otherwise
   auto-import .blend files whole, which you don't want (you want the controlled .glb
   export instead).

---

## 3. Modeling strategy

Box-model half the body with a **Mirror modifier** (X axis) from the start; apply it only
before rigging. Order of operations: torso → legs → arms → head → hands/feet → merge →
UVs → materials → variants → rig.

Budget for the Mid body: **1,500–2,500 triangles**. At tactical camera distance this is
plenty, and skinning quality — not poly count — is what makes animation look acceptable.
Limbs are 8-sided cylinders; torso is a 10–12 sided tube shaped in side view; head is a
subdivided cube (~200–350 tris) with a nose suggestion only — no eyes, mouth, or ears at
this distance.

Rules that matter for deformation later:

- Quads in all deform areas. Triangles are fine on the head and feet; n-gons nowhere.
- **Three edge loops at every hinge** (elbow, knee): one at the joint line, one 3–5 cm
  above, one below. Two loops minimum at wrists and ankles.
- Shoulder: run loops diagonally from armpit up over the deltoid; give the armpit its own
  loop. This is the region that will look worst if under-looped.
- Hips: a loop at the waistline, one at the crotch, one around each leg root.
- Model in **A-pose, arms ~30° below horizontal, legs straight, feet hip-width apart,
  slight elbow and knee bend (2–5°) pointing the correct hinge direction** — the bend
  tells IK which way to fold and auto-weights behave far better than in T-pose.

### 3.1 Hands and feet — simplify aggressively

Full five-finger hands are the most expensive part of any character and read as noise at
this camera distance. Build a **mitten + thumb**: a flattened box for the four fused
fingers (one edge loop across the knuckle line so it can curl slightly) and a separate
two-segment thumb. ~80–120 tris per hand. Feet are simple wedges with one loop at the
toe-bend line; no toes.

### 3.2 Material slots — the tint contract

Assign exactly three materials, by name, before export. Names are load-bearing; the Godot
code in §12.2 finds surfaces by material `ResourceName`:

| material | covers | Blender viewport color | tinted by code? |
|---|---|---|---|
| `M_Tint` | robe/tunic/torso, upper legs — the largest visible area | neutral 0.9 grey (albedo WHITE at export) | **yes** — school/archetype color multiplies straight in |
| `M_Skin` | head, hands, neck | pale desaturated tan | no |
| `M_Accent` | belt, boots, trim, collar | dark grey-brown | no |

`M_Tint` **must be pure white albedo** — the runtime tint multiplies it, so any baked-in
color pollutes all 8 school colors. Set Metallic 0, Roughness ~0.85 on all three. Plain
`StandardMaterial3D` is all a stand-in needs; nothing about Forward+ changes the contract.

Forward+ notes for when real art arrives (not needed for the stand-in):

- Hair cards / any cutout: export as glTF `MASK` (Blender: alpha through a `Math →
  Greater Than` node into the Principled alpha socket, or Alpha Clip on ≤4.1), which
  Godot imports as **Alpha Scissor**. On Forward+ you can additionally enable
  **Alpha Hash** or **alpha-to-coverage** (with the project's MSAA 4×) to soften scissor
  edges — both are Forward+-only and were not options under Compatibility.
- Any material that must survive the tint loop untouched (hair, eyes, glow bits) gets
  its own name (`M_Hair`, `M_Emissive`) — the `SetTint` loop in §12.2 matches on
  `M_Tint` only, so extra names are ignored automatically.
- Emissive props (orbs, glyph trim) can use real `EMISSION` + WorldEnvironment glow on
  Forward+; keep it quality-gated per the art-pass plan (no-GPU laptop is the floor).

### 3.3 UVs

Flat-color materials don't strictly need UVs, but do a 2-minute pass anyway so a painterly
texture pass later doesn't force a re-export: select all → `U` → Smart UV Project,
Island Margin 0.02. Done.

### 3.4 Proportions (Realistic, 7.5 heads, 1.75 m)

Heights are **meters from the floor**; widths are total (both sides).

| landmark | height | notes |
|---|---|---|
| Crown | 1.75 | |
| Eye line | 1.63 | |
| Chin | 1.52 | head unit ≈ 0.233 m |
| Shoulder line | 1.43–1.45 | |
| Nipple line | 1.28 | |
| Elbow / navel | 1.05–1.09 | elbow hangs at navel height in A-pose reference |
| Wrist / crotch | 0.83–0.85 | wrists reach the crotch line |
| Fingertips | ~0.65 | mid-thigh |
| Knee | 0.48 | |
| Ankle | 0.09 | |

| width/depth | Mid | notes |
|---|---|---|
| Shoulder width | 0.44–0.46 | ≈ 2 head-widths |
| Hip width | 0.34–0.36 | |
| Chest depth | 0.24 | |
| Head width | 0.16 | |
| Upper arm Ø | 0.09 | |
| Calf Ø | 0.11 | |

---

## 4. Body variants — Slim / Mid / Bulky

Build **Mid** completely (including UVs and materials). Then:

1. Duplicate the mesh object twice (`Shift+D`, Esc). Rename `Body_Slim`, `Body_Bulky`
   (original → `Body_Mid`).
2. Shape each duplicate with **proportional editing** (`O`, sphere falloff) and
   `Alt+S` (shrink/fatten along normals). Do not add/remove geometry, and — critically —
   **do not move the joint lines**: elbows, knees, shoulders, hips must stay at the §3.4
   heights on all three bodies, because all three share one skeleton.
3. Targets: **Slim** = −25–30% limb/torso girth, shoulders to ~0.40, slightly sunken
   chest — reads as caster. **Bulky** = +35–45% girth, shoulders to ~0.55, thicker neck,
   forward head carry — reads as brute/defender. Silhouette difference must be visible
   at 40 m camera distance; exaggerate more than feels tasteful up close.
4. Assignment intent (wire in data later, §13): players default Slim (they're wizards);
   enemy Soldier/Ranger → Mid; Brute/Defender → Bulky; enemy Wizard → Slim.

All three stay in the same .blend and are parented to the same armature in §6. Exporting
all three in one .glb costs nothing at runtime — Godot loads the scene once and the code
frees the two unused bodies per unit (§12.3).

---

## 5. Skeleton — build it by hand, skip Rigify

Recommendation, stated plainly: **hand-build a ~26-bone game skeleton** instead of using
Rigify. Rigify generates ~100+ deform bones (segmented twist chains, face bones, per-finger
chains) that buy nothing for a mitten-handed stand-in, bloat every animation track, and
make the "deform bones only" export fiddly. A hand-built rig is an hour of work, you'll
understand every bone in it, and simple IK (§7.2) covers the animation needs. If you
already know and love Rigify, it does work — delete the face/finger bones from the
metarig first and export with Deform Bones Only checked — but everything below assumes
the manual rig.

Add → Armature at the origin. Enter Edit Mode. In Armature properties → Viewport
Display, enable **Names** and **Axes**. Build (positions in meters, `.L` side; then
select all `.L` bones → right-click → Symmetrize for `.R`):

| bone | head → tail | parent | connected? |
|---|---|---|---|
| `Root` | (0,0,0) → (0,0,0.25)* | — | — |
| `Hips` | (0,0.93,0) → (0,1.05,0) | Root | no |
| `Spine` | (0,1.05,0) → (0,1.20,0) | Hips | yes |
| `Chest` | (0,1.20,0) → (0,1.43,0) | Spine | yes |
| `Neck` | (0,1.43,0) → (0,1.53,0) | Chest | yes |
| `Head` | (0,1.53,0) → (0,1.75,0) | Neck | yes |
| `Shoulder.L` | (0.03,1.44,0.02) → (0.18,1.45,0) | Chest | no |
| `UpperArm.L` | (0.19,1.44,0) → (0.42,1.24,0) | Shoulder.L | no |
| `Forearm.L` | (0.42,1.24,0) → (0.63,1.05,0) | UpperArm.L | yes |
| `Hand.L` | (0.63,1.05,0) → (0.72,0.96,0) | Forearm.L | yes |
| `Thigh.L` | (0.10,0.90,0) → (0.11,0.48,0.01) | Hips | no |
| `Shin.L` | (0.11,0.48,0.01) → (0.12,0.09,−0.02) | Thigh.L | yes |
| `Foot.L` | (0.12,0.09,−0.02) → (0.12,0.02,0.12) | Shin.L | yes |

\* `Root` lies flat on the floor pointing +Y (Blender −Y…; point it along the ground
plane, direction is cosmetic). It exists so the whole character can be offset/turned in
animation without touching `Hips`, and Godot treats it as the skeleton root. Keep it
keyed to identity in all seven clips — movement is code-driven (§8.1).

Bone-roll pass: select all → Armature → Bone Roll → Recalculate Roll → Global −Z (limbs)
usually suffices; the visible check is that every elbow/knee bone's local X axis points
along the hinge. Fix stragglers with `Ctrl+R` in Edit Mode. Wrong rolls are why mirrored
animation flips joints inside-out — spend the five minutes.

### 5.1 Socket bones

Add six more bones. Small (5 cm), oriented deliberately — the prop inherits this frame,
so aim +Y along the prop's long axis, and they must have **Deform enabled** (checkbox in
Bone properties) even though they carry no weights, so that a Deform-Bones-Only export
keeps them. Never weight any vertex to them.

| bone | parent | placement / orientation |
|---|---|---|
| `Socket_Hand.R` | `Hand.R` | in the fist center, +Y pointing out of the top of the fist (staff shaft direction) |
| `Socket_Hand.L` | `Hand.L` | mirror of above (shield/tome side) |
| `Socket_Head` | `Head` | at (0,1.72,0), +Y up — hats, hoods, circlets |
| `Socket_Back` | `Chest` | at (0,1.32,−0.13), flush with shoulder blades, +Y up — backpacks, quivers |
| `Socket_Hip.L` | `Hips` | at (0.17,0.90,0.02) — scabbards, pouches |
| `Socket_Front` | `Chest` | at (0,1.25,0.14) — floating orbs, amulets; casters orbit things here |

### 5.2 Cloth / hair bone chains (optional, future-proofing)

Cloth and hair are **never** a Blender modifier or particle system in this pipeline —
neither exports through glTF. They are skinned geometry on extra bones. If moving cloth
is wanted later, add the chains to this armature now (Deform = ON): a 3–4 bone chain off
`Chest` for a cape/mantle, 2–3 short bones off `Hips` for a robe hem, 3–5 off `Head` for
a ponytail. Two ways to drive them, both consuming the same bones: bake the swing into
each Action in Blender (art-directed, zero runtime cost), or export them unanimated and
add a `SpringBoneSimulator3D` (Godot 4.5+, available in 4.6.1) under `Skeleton3D` for
reactive secondary motion. Rigid `Prop_Mantle` (§9) remains the stand-in answer.

---

## 6. Skinning

1. Object Mode: select all three body meshes, then Shift-select the armature last →
   `Ctrl+P` → **Armature Deform → With Automatic Weights**. All three bodies in one go.
2. Test immediately: Pose Mode, grab `UpperArm.L`, rotate. Check armpit and shoulder on
   all three bodies (use the outliner eye to swap visibility). Then `Thigh.L`, then
   `Head`.
3. Fix problems in Weight Paint mode (select body mesh, Shift-click armature; bone-select
   with `Ctrl+click`). The usual offenders: chest verts grabbed by `UpperArm`, opposite-
   thigh bleed at the crotch, jaw-line verts grabbed by `Neck`. Use Subtract brush at low
   strength; keep gradients smooth over 2–3 loops.
4. When done: Weights menu → **Limit Total = 4**, then **Normalize All**. glTF exports 4
   influences per vertex; do the limiting yourself so the exporter's silent truncation
   doesn't choose for you.
5. `Alt+R`/`Alt+G` on all pose bones (or Pose → Clear Transform → All) to return to rest
   pose before animating.

Bulky's auto-weights will be the roughest (more volume between bones). Expect 20 minutes
of cleanup there vs 5 on the others.

---

## 7. Animation-time controls (stay out of the export)

### 7.1 The rule

Anything that exists to make *animating* easier — IK targets, pole targets — must be
**non-deform** bones (Deform checkbox OFF). Combined with §5.1 (sockets deform ON) this
gives a clean split: export "Deform Bones Only" ships exactly the game skeleton + sockets
and strips the animation scaffolding, while the baked motion is preserved because the
exporter samples the deform bones' final transforms.

### 7.2 Minimal IK

Add per side, parented to `Root` (so they don't follow the legs), non-deform:
`IK_Foot.L` at the ankle, `IK_Knee.L` 0.5 m in front of the knee. On `Shin.L` add an
**Inverse Kinematics** constraint: target `IK_Foot.L`, pole `IK_Knee.L`, chain length 2,
pole angle adjusted (usually −90°) until the knee points forward without popping. Feet
now stay planted when the hips move — this alone makes idle/walk authorable by a
non-animator. Arms: skip IK, animate FK (rotate `UpperArm`/`Forearm` directly); casting
poses are easier in FK.

---

## 8. The seven clips

### 8.1 Ground rules

- **Animate in place.** The game moves units by tweening the `Unit` node across tiles;
  root motion would double-move them. `Root` stays at identity in every clip.
- 24 fps. Keyframe pose-to-pose: block key poses first, let Bezier interpolation do the
  rest, fix curves only where it visibly fails.
- One **Action** per clip, named exactly as below (these names become the Godot
  animation names verbatim, and §12.4's code plays them by string).
- After finishing each Action, in the Dope Sheet → Action Editor click the **shield icon**
  (Fake User) AND **Push Down** to the NLA stack. Actions not in the NLA or without fake
  user get silently dropped from the export or lost on file close. This is the #1
  "where did my animation go" trap.

| action name | frames @24fps | loops? | content / conventions |
|---|---|---|---|
| `idle` | 96 | yes | weight shift, breathing chest bob (~1 cm), micro head turn. First frame = last frame. |
| `walk` | 24 | yes | in-place cycle, contact poses at f1/f13, passing at f7/f19. Stride tuned visually against tween speed later (§12.4). |
| `attack_melee` | 22 | no | wind-up f1–8, **impact at f9 (~40%)**, recover f10–22. The 40% convention is code-visible: damage numbers pop at `0.4 * length`. |
| `cast_channel` | 48 | yes | hands raised toward `Socket_Front`, gentle pulsing sway. This is the held pose for Channel (the enemy Wizard's `ranged_charge` hold and player channels). |
| `cast_release` | 20 | no | sharp forward thrust of both arms, **release at f8 (40%)**, settle. |
| `hit` | 10 | no | flinch back-left, return. Short — it interrupts other clips. |
| `death` | 36 | no | crumple (knees → hips → torso), end lying on side. **Hold the final pose 4+ frames**; Godot keeps the last frame on non-looping clips. |

Set loop per action in Blender: with the action active, Dope Sheet → in 4.x the glTF
exporter reads loop from nothing — **looping is set on the Godot side at import**
(§11.2), so don't hunt for a loop flag in Blender; just make first/last frames match on
the three looping clips.

### 8.2 Authoring order

idle → walk → hit → death → attack_melee → cast_channel → cast_release. Idle first
because it teaches you the rig's weak spots cheaply; walk second because it's the
hardest and everything after feels easy.

### 8.3 If a clip fights you

A serviceable walk cycle is 2–3 hours the first time. If any clip exceeds that budget,
ship a placeholder (walk = idle with 4° forward lean; attack = single arm swing with two
keys) and move on — this is a playtest rig, and every clip is replaceable per-Action
without touching the mesh, rig, or Godot code.

### 8.4 Timeline hygiene

Keep scene frame range irrelevant: the exporter (with Animation mode = Actions, §10)
uses each Action's own frame range. Verify each Action's range in the Action Editor
(the range comes from its keyframes).

### 8.5 The escape hatch: Mixamo + retargeting

If hand-animating stalls the project: Godot 4 retargets humanoid animations via
**Skeleton3D → BoneMap → SkeletonProfileHumanoid**. Upload any T/A-pose FBX to Mixamo,
download clips, import in Godot, map both skeletons to the humanoid profile once, and
Mixamo's clips play on this rig. Your bone naming above maps cleanly (Hips/Spine/Chest/
Neck/Head/UpperArm.L/…). This also future-proofs the final art: same trick moves these
stand-in animations onto the real models.

---

## 9. Props — the role vocabulary

Separate file `props.blend` → `Assets/Units/props.glb`. Each prop is one mesh object,
**origin at the grip/contact point, +Y along its long axis** (matching the socket frames
in §5.1), scale applied (`Ctrl+A`). Budget 50–300 tris each. Reuse the same three
material names (`M_Tint`/`M_Skin`→skip/`M_Accent`) — props with an `M_Tint` surface
inherit the unit's school color automatically with the §12.2 code, which is exactly what
you want for hat bands and tabards.

First-pass set, chosen to cover the current roster:

| prop mesh name | socket | who reads it |
|---|---|---|
| `Prop_Staff` | Socket_Hand.R | player casters, enemy Wizard |
| `Prop_Wand` | Socket_Hand.R | alt caster read |
| `Prop_Sword` | Socket_Hand.R | enemy Soldier |
| `Prop_Club2H` | Socket_Hand.R | enemy Brute (oversized — scale 1.3 in data) |
| `Prop_Shield` | Socket_Hand.L | enemy Defender |
| `Prop_Bow` | Socket_Hand.L | enemy Ranger |
| `Prop_Quiver` | Socket_Back | enemy Ranger |
| `Prop_Tome` | Socket_Hand.L | Arcanist/Enchanter read |
| `Prop_Orb` | Socket_Front | Chronomancer/Necromancer read (floats — give it +0.05 y offset in data) |
| `Prop_HatWizard` | Socket_Head | players — continuity with the beloved hat |
| `Prop_Hood` | Socket_Head | Necromancer, enemy Wizard |
| `Prop_Goggles` | Socket_Head | Tinker |
| `Prop_Pauldrons` | Socket_Back | Defender/elite marker (two lumps bridging the shoulders; acceptable cheat at this distance) |

Skip capes: cloth needs sim or skinning and reads badly when rigid. A `Prop_Mantle`
(stiff shoulder cape ending at mid-back) is the acceptable rigid compromise if you want
the shape. When moving cloth is wanted, see §5.2 — it is bone chains, never a modifier.

School → default prop mapping to start from (players): Adept staff only; Elementalist
staff; Druid staff+hood; Necromancer orb+hood; Tinker wand+goggles; Enchanter tome+wand;
Arcanist tome+circlet(hat); Chronomancer orb+hat. All overridable per unit JSON (§13).

---

## 10. Export — exact settings

File → Export → glTF 2.0. Save as `Assets/Units/base_humanoid.glb` (and separately
`props.glb`). Settings that matter:

- Format: **glTF Binary (.glb)**.
- Include → Limit to: **Selected Objects** ON (select armature + 3 bodies first) — keeps
  reference planes/lights out.
- Transform: +Y Up ON (default).
- Data → Mesh: Apply Modifiers ON, UVs ON, Normals ON, Tangents OFF, Vertex Colors: none.
- Data → Armature: **Export Deform Bones Only ON** (this is why sockets are deform=ON
  and IK helpers deform=OFF). Remove Armature Object OFF.
- Data → Skinning: Include All Bone Influences OFF (4 is the glTF cap you already
  limited to).
- Animation: Animation mode **Actions**; Bake All Objects OFF; Optimize Animation ON;
  export Rest & Ranges defaults. Shape Keys OFF (none exist).
- Compression: OFF (Draco costs import time, saves nothing at this size).

Before every export: Object Mode, select bodies, `Ctrl+A` → All Transforms on the
**meshes**; armature object itself must sit at identity (never `Ctrl+A` a skinned
armature after animating — build it at the origin and leave it there).

Re-export is idempotent: overwrite the .glb, alt-tab to Godot, it reimports. Commit the
`.glb` and its `.import` file together (the repo's merge runbook already warns about
import churn — same discipline applies).

---

## 11. Godot import

### 11.1 First import

Drop `base_humanoid.glb` in `Assets/Units/`. Godot imports it as a scene:
`Node3D → Skeleton3D → [Body_Slim, Body_Mid, Body_Bulky (MeshInstance3D)]` +
`AnimationPlayer`. The already-set
`compatibility/default_parent_skeleton_in_mesh_instance_3d=true` flag means the mesh
instances parent under the skeleton as expected — no action needed.

### 11.2 Import dock settings (double-click the .glb → Advanced)

- Animation tab → for `idle`, `walk`, `cast_channel`: set **Loop Mode: Linear**. This is
  where looping lives (not in Blender).
- Skeleton3D node → Retarget → **Bone Map**: assign a new BoneMap with profile
  `SkeletonProfileHumanoid` and auto-map now, while the rig is fresh. Costs one minute,
  makes §8.5 (Mixamo) and final-art retargeting a checkbox later.
- Materials: they import as embedded StandardMaterial3D with the Blender names — verify
  `M_Tint` shows `ResourceName == "M_Tint"` (click a body mesh → Surface material →
  inspect). The §12.2 code depends on it.

### 11.3 Unit.tscn restructure

Open `Scenes/Combat/Players/Unit.tscn`:

1. Delete the old `MeshInstance3D` (the hat OBJ).
2. Instantiate `base_humanoid.glb` as a child, rename the instance **`Visual`**, set the
   §1.1 scale correction on it.
3. Keep `StaticBody3D/CollisionShape3D` (it's the mouse-pick target) but re-fit the
   capsule to the new height; keep `NameLabel` and `HealthBarRoot`, nudging their y if
   the height changed.
4. Enemies: wherever the code assigns `TargetDummy.tres` / spawns enemy units, they now
   flow through the same scene — differentiation moves entirely into
   `SetBodyColor` + variant + props. Grep for `TargetDummy` and `Player with hat.obj`
   to find every assignment site; each becomes a call into the new visual API (§12).

---

## 12. Code integration

### 12.1 One new script owns all visual logic

Add `Scripts/Systems/Combat/UnitVisual.cs`, attached to the `Visual` instance node
inside `Unit.tscn` (the instanced .glb keeps its imported children when you attach a
script to its root). Keeping this out of `Unit.cs` matters because `Unit.cs` is already
load-bearing for combat logic — `Unit` calls into it through a handful of methods and
knows nothing about skeletons or materials.

```csharp
using Godot;
using System.Collections.Generic;

// ============================================================
// UnitVisual.cs
// Purpose:  Runtime control of the shared humanoid visual —
//           body variant, school/archetype tint, prop
//           attachment, animation playback.
// Layer:    Combat (visual)
// Collaborators: Unit.cs (owner), SchoolColors.cs (tints),
//           Assets/Units/base_humanoid.glb, props.glb
// ============================================================
public partial class UnitVisual : Node3D
{
    private Skeleton3D _skeleton;
    private AnimationPlayer _anim;
    private readonly List<MeshInstance3D> _bodies = new();
    private static PackedScene _propsScene;   // props.glb, cached

    public override void _Ready()
    {
        _skeleton = FindChild("Skeleton3D", true, false) as Skeleton3D;
        _anim     = FindChild("AnimationPlayer", true, false) as AnimationPlayer;
        foreach (var child in _skeleton.GetChildren())
            if (child is MeshInstance3D mi) _bodies.Add(mi);
        PlayLooped("idle");
    }

    // ── Body variant ─────────────────────────────────────────
    public void SetVariant(string variant) // "slim" | "mid" | "bulky"
    {
        string want = $"Body_{variant.Capitalize()}";
        foreach (var b in _bodies)
            b.Visible = b.Name == want;
        // Optionally QueueFree the hidden ones after spawn settles.
    }

    // ── Tint: recolor every surface whose material is M_Tint ─
    public void SetTint(Color color)
    {
        var mat = new StandardMaterial3D { AlbedoColor = color, Roughness = 0.85f };
        foreach (var b in _bodies)
            TintMesh(b, mat);
        foreach (var p in _props.Values)
            foreach (var mi in FindMeshes(p))
                TintMesh(mi, mat);
    }

    private static void TintMesh(MeshInstance3D mi, Material tint)
    {
        for (int s = 0; s < mi.Mesh.GetSurfaceCount(); s++)
            if (mi.Mesh.SurfaceGetMaterial(s) is Material m &&
                m.ResourceName == "M_Tint")
                mi.SetSurfaceOverrideMaterial(s, tint);
    }

    // ── Props ────────────────────────────────────────────────
    private readonly Dictionary<string, Node3D> _props = new();

    public void AttachProp(string propName, string socketBone,
                           float scale = 1f, Vector3 offset = default)
    {
        _propsScene ??= GD.Load<PackedScene>("res://Assets/Units/props.glb");
        var propRoot = _propsScene.Instantiate<Node3D>();
        Node3D found = propRoot.FindChild(propName, true, false) as Node3D;
        if (found == null) { propRoot.QueueFree(); return; }
        found.GetParent().RemoveChild(found);
        propRoot.QueueFree();

        var attach = new BoneAttachment3D { BoneName = socketBone };
        _skeleton.AddChild(attach);
        attach.AddChild(found);
        found.Position = offset;
        found.Scale = Vector3.One * scale;
        _props[propName] = found;
    }

    // ── Animation ────────────────────────────────────────────
    public void PlayLooped(string name) { if (_anim.HasAnimation(name)) _anim.Play(name); }
    public void PlayOnce(string name, string returnTo = "idle")
    {
        if (!_anim.HasAnimation(name)) return;
        _anim.Play(name);
        if (returnTo != null && _anim.HasAnimation(returnTo))
            _anim.Queue(returnTo);   // death passes returnTo: null — hold last frame
    }
    public float ClipLength(string name) =>
        _anim.HasAnimation(name) ? (float)_anim.GetAnimation(name).Length : 0f;

    private static IEnumerable<MeshInstance3D> FindMeshes(Node n)
    {
        if (n is MeshInstance3D mi) yield return mi;
        foreach (var c in n.GetChildren())
            foreach (var m in FindMeshes(c)) yield return m;
    }
}
```

Attach this script to the `Visual` instance node in `Unit.tscn` (Scene → instance →
attach script; the instance keeps its imported children).

### 12.2 Rewire `Unit.SetBodyColor`

The current implementation (`GetNodeOrNull<MeshInstance3D>("MeshInstance3D")` + surface-0
override) finds nothing after the restructure and silently no-ops. Replace the body with:

```csharp
public void SetBodyColor(Color color)
{
    GetNodeOrNull<UnitVisual>("Visual")?.SetTint(color);
}
```

Every existing caller (school tints, archetype colors, spirit tints) keeps working
unchanged through this one seam.

### 12.3 Spawn-time wiring

Wherever a unit is configured at spawn (player deploy and `CombatManager`'s enemy spawn
path), add:

```csharp
var vis = unit.GetNode<UnitVisual>("Visual");
vis.SetVariant(visualData.Body);                 // from JSON, §13
foreach (var p in visualData.Props)
    vis.AttachProp(p.Mesh, p.Socket, p.Scale);
unit.SetBodyColor(/* SchoolColors.GetBorderColor(school) or archetype color */);
```

Archetype defaults if a unit JSON has no `visual` block: Soldier mid+sword,
Brute bulky+club (scale 1.3), Defender bulky+shield+pauldrons, Ranger mid+bow+quiver,
Wizard slim+staff+hood — keyed off the existing `EnemyArchetype` enum so all current
encounters upgrade with zero data edits.

### 12.4 Animation hooks — four call sites

1. **Movement**: where the move tween starts → `vis.PlayLooped("walk")`; where it
   completes → `vis.PlayLooped("idle")`. If feet visibly skate, adjust tween duration or
   re-time the walk cycle — match speeds by eye, don't chase math.
2. **Attack**: on attack execution →
   `vis.PlayOnce("attack_melee"); float impactDelay = vis.ClipLength("attack_melee") * 0.4f;`
   and delay the damage-number/HP-apply visual by `impactDelay` (a `SceneTreeTimer`).
   The 40% convention from §8 is the contract.
3. **Channel/Release**: `ExecuteChannelStart` → `PlayLooped("cast_channel")`; the release
   → `PlayOnce("cast_release")`. Player spell casts can use the same pair.
4. **Hit/Death**: damage application → `PlayOnce("hit")` (skip if a one-shot is already
   playing, or let it interrupt — try interrupt first, it reads better). Death →
   `PlayOnce("death", returnTo: null)`; guard `PlayOnce` against a null `returnTo`
   (don't queue) and suppress further clips on dead units.

### 12.5 Selection ring instead of full-body flash

If anything currently signals selection/hover by swapping the whole body material,
switch it to a flat ring/decal mesh at the feet — full-body overrides now fight the
tint system. (`SetSelected` is the place to check.) On Forward+ a real `Decal` node is
available for the ring; a flat mesh still works and is cheaper.

### 12.6 Honored Dead — schema change required

`HonoredDeadRecord.MeshResourcePath` + `GD.Load<Mesh>` assumes a single Mesh resource
(true for `.obj`/`.tres`, false for `.glb` — that path yields a PackedScene). Change the
record to store the visual *description*, not the mesh:

```csharp
public string BodyVariant = "mid";
public string PropsCsv    = "";      // "Prop_Staff:Socket_Hand.R,Prop_HatWizard:Socket_Head"
// keep MeshResourcePath for old saves; treat "" as "use descriptor"
```

`ApplySpiritAppearance` then rebuilds the look via `SetVariant`/`AttachProp` and applies
the existing gold/blue ghost tint over **all** surfaces (spirits override `M_Skin` and
`M_Accent` too — a ghost is monochrome; loop surfaces without the name check). Old
records with a `MeshResourcePath` ending in `.obj` can keep the legacy path as fallback.

---

## 13. Data schema — `visual` block in unit JSON

Additive and optional; absent block = archetype/school defaults from §12.3.

```json
"visual": {
  "body": "bulky",
  "tintFrom": "archetype",
  "props": [
    { "mesh": "Prop_Club2H", "socket": "Socket_Hand.R", "scale": 1.3 },
    { "mesh": "Prop_Hood",   "socket": "Socket_Head" }
  ]
}
```

This is also where the enemy-identity work cashes in: the U3 spec's complaint that
`mire_lurker` and `dire_wolf` are indistinguishable at decision time gets a visual
answer — elites get `Prop_Pauldrons`, channelers get orbs, the 8-unit bulwark cluster
all read as bulky+shield at a glance. Cheap to author: one JSON block per unit, no new
meshes beyond the §9 set.

---

## 14. Order of work

| step | deliverable | first-time estimate |
|---|---|---|
| 1 | Blender setup + Mid body modeled, materials named | 3–5 h |
| 2 | Slim + Bulky variants | 1–2 h |
| 3 | Skeleton + sockets + skinning all three | 2–4 h |
| 4 | Export smoke test: idle-less .glb into Godot, check scale/materials/BoneMap **before animating** | 0.5 h |
| 5 | idle, walk, hit, death | 4–6 h |
| 6 | attack_melee, cast_channel, cast_release | 2–4 h |
| 7 | props.blend (13 props) | 3–5 h |
| 8 | Godot: Unit.tscn restructure + UnitVisual.cs + SetBodyColor | 2–3 h |
| 9 | Spawn wiring, archetype defaults, animation hooks | 2–3 h |
| 10 | Honored Dead schema change | 1 h |

Do step 4 religiously — it catches scale, roll, and material-name mistakes while they
cost minutes instead of after seven animations bake them in. Steps 8–10 can be built
against the step-4 .glb in parallel with animating.

## 15. Pitfall index

- **Actions vanish from export** → not pushed to NLA / no Fake User (§8.1).
- **Tint colors all wrong** → `M_Tint` albedo wasn't pure white (§3.2).
- **`SetBodyColor` silently does nothing** → old node-path code; must go through
  `UnitVisual.SetTint` (§12.2).
- **Sockets missing in Godot** → socket bones weren't Deform=ON with Deform-Bones-Only
  export (§5.1/§10).
- **Props point sideways** → prop origin/axis doesn't match socket frame (§9).
- **Knees/elbows twist inside-out in animation** → bone rolls; recalculate (§5).
- **Character double-moves during walk** → root motion crept into a clip; `Root` must
  stay at identity (§8.1).
- **Godot imports the .blend itself** → missing `.gdignore` in the source folder (§2.5).
- **Spirit summons crash/blank** → `GD.Load<Mesh>` on a .glb path (§12.6).
- **Mid looks fine, Bulky's armpits collapse** → variant edits moved joint lines, or
  skipped weight cleanup (§4, §6).
- **Hair/cloth vanished on export** → it was a particle system or Cloth modifier; must
  be mesh + bones (§5.2).
- **Cutout hair renders as a solid blob** → its material was named `M_Tint` and got
  replaced by the tint loop; give it its own name (§3.2).

## 16. Acceptance checklist

In a Skirmish encounter with one player unit per school color and all five archetypes:
every unit visibly resolves to (a) its silhouette class at max camera zoom-out, (b) its
school/archetype color, (c) at least one identifying prop; walk plays during every move
with no skating worse than "acceptable for playtest"; melee damage numbers land on the
impact frame; the enemy Wizard holds `cast_channel` during its charge turn; deaths hold
their final pose; summoning an Honored Dead spirit reproduces the fallen unit's body +
props under the ghost tint; and `SetBodyColor` still tints correctly after a
re-export of the .glb (proving the material-name contract survives reimport).
