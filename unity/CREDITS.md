# Credits

## Game

Bór: Wieża Przetrwania. Design and code in this repository.

## External 3D models (drop-in GLB slots, see Assets/Models/README.md)

The loader is implemented (`ModelSlots.cs`, glTFast): when a `.glb`
file below is placed in `Assets/Models/` under the exact slot name,
the game uses it instead of the procedural fallback. All models are
licensed under Creative Commons Attribution 4.0 (CC BY 4.0,
http://creativecommons.org/licenses/by/4.0/), which allows commercial
use with attribution.

| Slot file | Model | Author / source |
| --- | --- | --- |
| `tree-scene-nicholas.glb` | "Low Poly Tree Scene Free" (https://skfb.ly/oGw7Y) | Nicholas-3D (@Nicholas01), Sketchfab |
| `trees-djmaesen.glb` | "Trees" | DJMaesen, Sketchfab |
| `stone-pack.glb` | "Stone Pack" | Sketchfab (CC BY 4.0 listing) |
| `hero-viking.glb` | "Viking - rigged for animation" | Sketchfab (CC BY 4.0 listing) |
| `palisade.glb` | Palisade model | Sketchfab (CC BY 4.0 listing) |
| `viking-house.glb` | Viking house model | Sketchfab (CC BY 4.0 listing) |
| `watchtower.glb` | Watch tower model | Sketchfab (CC BY 4.0 listing) |
| `catapult.glb` | Catapult model | Sketchfab (CC BY 4.0 listing) |
| `fire-pit.glb` | Fire pit model | Sketchfab (CC BY 4.0 listing) |

Required attribution line for the Nicholas-3D scene, also shown in
the game's credits: "Low Poly Tree Scene Free"
(https://skfb.ly/oGw7Y) by Nicholas-3D is licensed under Creative
Commons Attribution 4.0.

Not used:

- "Long Trees Collection" by Nicholas-3D: paid royalty-free pack;
  only usable after purchase, not included here.
- "Viking Character" by YB on Sketchfab: not downloadable and carries
  no license, so it cannot be used.
- Any CC BY-NC, CC BY-ND or non-downloadable Sketchfab listing:
  incompatible with a commercial Google Play release.

## Textures

- Poly Haven (https://polyhaven.com), CC0.
- ambientCG (https://ambientcg.com), CC0.
- Kenney (https://kenney.nl), CC0: nature and prop models used by the
  web version and as fallback reference.

## Libraries

- glTFast (`com.unity.cloud.gltfast`, Unity registry), Apache-2.0:
  runtime GLB loading in `ModelSlots.cs`.
- Google Play Games plugin for Unity (optional, not bundled): sign-in
  and Saved Games in `GoogleAuth.cs` behind the `BOR_PLAYGAMES`
  scripting define.

