# Model slots (CC BY / CC0 external models)

This folder is where downloaded `.glb` model files go. The game runs fully
without them (procedural fallback models are built by `TreeFactory` and
`PlayerController`), and each slot below is wired in code by file name:
when a file appears here, the loader in `Assets/Scripts/ModelSlots.cs`
prefers it over the procedural fallback.

## Slots

| File name | Used for | Source | License |
| --- | --- | --- | --- |
| `tree-scene-nicholas.glb` | Island trees (scene is split into single trees at load) | Sketchfab, "Low Poly Tree Scene Free" by Nicholas-3D (@Nicholas01), https://sketchfab.com/3d-models/low-poly-tree-scene-free-89daa5e21f0d4f08a59dba0d566e88bd | CC BY 4.0 |
| `trees-djmaesen.glb` | Extra tree variants | Sketchfab, "Trees" by DJMaesen | CC BY 4.0 |
| `stone-pack.glb` | Rocks / stone nodes | Sketchfab, "Stone Pack" | CC BY 4.0 |
| `hero-viking.glb` | Borys hero model (rigged) | Sketchfab, "Viking - rigged for animation" | CC BY 4.0 |
| `palisade.glb` | Wall building piece | Sketchfab, palisade model | CC BY 4.0 |
| `viking-house.glb` | Smokehouse building | Sketchfab, viking house model | CC BY 4.0 |
| `watchtower.glb` | Watchtower building | Sketchfab, watch tower model | CC BY 4.0 |
| `catapult.glb` | Catapult building | Sketchfab, catapult model | CC BY 4.0 |
| `fire-pit.glb` | Campfire building | Sketchfab, fire pit model | CC BY 4.0 |

## How to fill a slot

1. Sign in to Sketchfab with your own account (downloads require an account;
   the API answers 401 to anonymous requests).
2. Download the model in glTF/GLB format.
3. Rename the file to the slot name above and put it in this folder.
4. Rebuild. No code changes are needed.

Attribution for every CC BY model is kept in `CREDITS.md` in the project
root and in the in-game credits screen. Do not add models under CC BY-NC,
CC BY-ND, or "editorial only" licenses: they cannot be used in a commercial
Google Play release.
