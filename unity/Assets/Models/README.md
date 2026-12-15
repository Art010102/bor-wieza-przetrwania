# Model slots (CC BY external models)

This folder is where downloaded `.glb` model files go. The game runs
fully without them (procedural fallback models are built by
`TreeFactory`, `PlayerController` and `BuildingSystem`), and each slot
below is wired in code by file name: `ModelSlots.PreloadAll()` loads
every filled slot with glTFast (`com.unity.cloud.gltfast`, declared in
`Packages/manifest.json`) before the world is built, and the loaded
models replace their procedural counterparts:

- trees and rocks are spawned from the loaded scenes variant by variant
  (`IslandGenerator`),
- the hero GLB replaces Borys's procedural body
  (`PlayerController.TryApplyExternalHero`),
- wall / campfire / catapult / watchtower / smokehouse use their GLB
  as the placed building's visual (`BuildingSystem.SlotFileFor`).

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

File names must match this table (and `CREDITS.md`) exactly.

## How a slot gets filled

Sketchfab downloads require a signed-in account: the API answers 401
to anonymous requests, so the files cannot be fetched automatically.

1. The user signs in to Sketchfab with his own account and downloads
   the 9 models above in glTF/GLB format (all free, Downloadable,
   CC BY, commercial use allowed).
2. The user sends the downloaded files to the agent.
3. The agent renames them to the slot names above and places them in
   this folder (`Assets/Models/`). No code changes are needed.
4. For device builds, also copy the same files to
   `Assets/StreamingAssets/Models/`: `ModelSlots` looks in
   `Application.dataPath/Models` first (editor / desktop) and in
   `StreamingAssets/Models` second (the path that survives into an
   Android build as loose files).

Attribution for every CC BY model is kept in `CREDITS.md` in the
project root. Do not add models under CC BY-NC, CC BY-ND, or
"editorial only" licenses: they cannot be used in a commercial
Google Play release.

## Notes

- The rigged hero model is swapped in as a static visual: the project
  ships no Animator controller for it, so its own walk/row animations
  are not driven yet. Movement and turning work through the player
  root transform either way.
- GLB scenes keep their authored scale. If a downloaded model is far
  off the procedural footprint (about 2 world units per building,
  3-5 units per tree), rescale it in Blender before export rather
  than in code.
