# Session log 2026-10-31 — Tinker1 rig: left-arm elbow kink

**File analysed:** `Assets/Player/Tinker1.blend` as last saved 2026-10-02 (Blender 5.0.1, zstd). Parsed directly from the binary (no bpy available); the open Blender session had unsaved changes.

## Root cause
Control / mechanism bones had **Deform ON** and own vertex weights on `Geo_Body` (Automatic Weights was re-run on the body after the FK/IK/IsoRot bones and the `.002` arm segments were added — `Geo_Eyes`/`Geo_Tongue` predate them):

| Bone | Verts | Max weight | Notes |
|---|---|---|---|
| `MCH_FK_Bicep.L` | 130 | 0.499 | Coincident with `DEF_Bicep.L.001/.002` → 50/50 heat-weight split. Unposed (T-pose), in hidden `FK_Arm` collection. **This is the kink.** |
| `MCH_FK_Hand.R` | 66 | 0.475 | Coincident with `DEF_Hand.R.001`, identical split. Masked today because it copies `DEF_Hand.R.001`. |
| `MCH_FK_Arm_Parent.L/R.001` | 58 / 64 | 0.82 | Shoulder caps |
| `MCH_IsoRot_Arm.L/R.001` | 27 / 36 | 0.35 | Shoulder caps |
| `DEF_Shoulder.L/R.002–.004` | 16 / 19 each | 0.12 | Six stray-extrude bones, 2.03 µm long |

- The deform chain follows IK (`CTRL_IK_Hand.L` moved down into the A-pose); `MCH_FK_Bicep.L` stays horizontal → half of every upper-arm vertex is held back.
- Edit Mode can't show this: the Armature modifier's edit-mode display is off, and Multires (levels 3/3/3) sits above it in the stack.
- **Verification:** linear-blend-skinning simulation from the saved pose matrices. Left arm vs mirrored right arm: current = max 79 mm / mean 4.6 mm; Deform off on the 12 bones = max 6.4 mm / mean 0.37 mm. The mesh is perfectly X-symmetric (5565/5565 mirror partners).

## Fix delivered
`tinker1_rig_cleanup.py` (sent in chat), which is rule-based:
1. Deform OFF on every non-`DEF` bone.
2. Delete bones shorter than 0.1 mm, unless they are referenced.
3. Remove stale vertex groups on skinned meshes.
4. Renormalise only the affected vertices.

Selection rules verified against the file: exactly 6 control bones + 6 junk bones, and 12 groups on `Geo_Body` (none on the eyes or tongue). **Do not re-run Automatic Weights**: it would discard any manual painting.

## Rig state ("where we were")
- Rest pose is a T-pose, and the character faces **+Y** (`.L` = −X). There are 97 bones; 30 are control/junk, leaving 67 real `DEF` bones after cleanup.
- Bone collections: `Bones`, `Control`, `IK_Arm` visible; `Bones_Hips`, `FK_Arm` hidden.
- **IK works on both arms**: `CTRL_IK_Hand.L/R` with poles `CTRL_IK_Bicep.L/R.001` (pole angles −87.8° / −92.4°).
- **FK is not functional on either arm:**
  - Left: `DEF_Bicep.L.001`, `DEF_Forearm.L.001` and `DEF_Hand.L.001` each have Copy Transforms → FK, then Copy Transforms → IK, both at influence 1.0. IK always wins, and there is no switch property or driver.
  - Right: the DEF bones copy IK only, and `MCH_FK_*.R` copy the DEF bones (FK is slaved to DEF).
- **Isolate-rotation is unfinished:**
  - `MCH_IsoRot_Arm.L/R.001` have no children, and their Copy Rotation copies *from* `MCH_FK_Arm_Parent` (backwards).
  - The influence driver is `var + 1.0`, with var = `CTRL_COG.001["IsoRot_FK_L/R"]`. That pins it at ≥1, so the toggle is dead.
- `DEF_Bicep.X.002` / `DEF_Forearm.X.002` are rigid connected children with no twist wiring.
- `Geo_Teeth_Lower/Upper` are not parented or skinned.

## Godot import (`Tinker1.blend.import`)
- `blender/nodes/visible=0` (All): `Geo_BaseSculpt` (7,948,148 verts), the `WGT_*` meshes and the reference empties are exported on every reimport.
- `blender/nodes/modifiers=1`: Multires level 3 is applied, so `Geo_Body` exports at ≈356k quads (≈712k tris). Level 1 ≈ 44k tris; level 2 ≈ 178k tris.
- `export_bones_deforming_mesh_only=false`: all 97 bones go into the Skeleton3D.
- `skins=2` (all influences): some vertices have 10 influences, and Godot caps at 8.

## Open decisions
- IK/FK switch design. Recommended: the left-arm pattern on both arms, with the IK Copy Transforms influence driven by a 0–1 property on `CTRL_COG.001`; delete the FK→DEF constraints on `MCH_FK_*.R`.
- IsoRot rewire: Copy Rotation on `MCH_FK_Arm_Parent.X.001` targeting `MCH_IsoRot_Arm.X.001`, with driver `var`.
- Export density (Multires level) and Godot import settings: Visible → Renderable, deform bones only, 4 influences.
