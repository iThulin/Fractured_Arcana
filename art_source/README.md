# Art source

Blender files, their glTF exports and concept sheets. The game does not load
anything in this folder. The `.gdignore` file keeps Godot from importing it, so
a machine without Blender can import the project, and none of it ships.

To change a mesh, edit the `.blend` here, export it, and replace the matching
`.tres` or `.obj` under `Assets/`.

| Folder | Contents |
|---|---|
| `characters/` | The player model (`Assets/Player/Player with hat.obj`) |
| `terrain/` | Grass, flowers, rocks and the stone pillar (`Assets/Terrain/`) |
| `concepts/` | Concept sheets for map obstacles |

`.gitignore` skips `*.blend` because most are too large for GitHub. The files
here are small and already tracked. Add a new one with `git add -f`.
