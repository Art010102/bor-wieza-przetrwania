# Bór: Wieża Przetrwania: Unity

Unity port of the web game "Bór: Wieża Przetrwania" (Bór: Forest Tower
Survival). Procedural forest island survival: gather wood, berries and
fiber, build through a 10-level development plan, defend against wolf
sieges, craft a boat, fish, and sail to three neighbour islands.

- Unity **7000.0.0b1** (Unity 7 beta) (see `ProjectSettings/ProjectVersion.txt`)
- Rendering: **Universal Render Pipeline (URP)**. Unity 7 disables the
  Built-In Render Pipeline (it renders black), so the project uses URP
  everywhere: URP Lit for procedural parts and water, and a small custom
  shader `Bor/VertexColorLit` (`Assets/Shaders/`) for the
  vertex-coloured terrain.
- Bundle ID: **com.bor.wiezaprzetrwania**
- Default language: Polish; 7 languages in total (Polski, English,
  Español, Deutsch, Français, 中文, हिन्दी), switchable in Settings
- The world is generated at runtime from code and the scene itself is
  built by an editor script. The 9 real CC BY models and the 14
  synthesized sound effects are binary files, so they are not in git:
  the models live in this repository's GitHub Release **models-v1**,
  the sounds in Release **audio-v1**, and one script installs both
  (see below). The models replace their procedural counterparts at
  load; see `Assets/Models/README.md`.

## Open the project

1. Install the models and sounds first, from this `unity/` folder. Windows:
   `powershell -ExecutionPolicy Bypass -File .\fetch-models.ps1`
   macOS / Linux: `./fetch-models.sh`
   The script downloads the 9 model archives (about 186 MB) from the
   GitHub Release **models-v1** and puts each one into
   `Assets/Models/<slot>/` and `Assets/StreamingAssets/Models/<slot>/`,
   then downloads the 14 sound effects from Release **audio-v1** into
   `Assets/Resources/Audio/` (mirror in `Assets/Audio/`). Without this
   step the game still runs, but with the procedural fallback models
   and no sound. No manual unzipping is needed.
2. Install Unity Hub and Unity 7000.0.0b1 (Unity 7 beta) with the Android Build Support
   module (SDK, NDK, OpenJDK).
3. In Unity Hub, "Add project from disk" and select this folder.
4. Let Unity import and regenerate `Library/` and the rest of
   `ProjectSettings/` (only `ProjectVersion.txt` is kept in git).
   Packages restore from `Packages/manifest.json`: URP
   (`com.unity.render-pipelines.universal`), uGUI and glTFast
   (`com.unity.cloud.gltfast`) used for GLB loading.
5. On first open, the editor script `Assets/Editor/BorUrpSetup.cs`
   runs by itself: it creates the URP pipeline and renderer assets
   under `Assets/Settings/`, assigns them in Graphics and Quality
   settings, adds the runtime-referenced shaders (URP Lit/Unlit,
   `Bor/VertexColorLit`, glTFast) to Always Included Shaders, and, if
   Active Input Handling was set to the new Input System only,
   switches it to Both (gameplay still polls the legacy Input API).
   That input change needs one editor restart; the Console says so
   when it happens. No manual pipeline setup is needed. The same
   setup can be re-run any time via **Bor -> Setup URP (Unity 7)**,
   and **Bor -> Build Main Scene** runs it too.

## Build the scene (required once)

The scene is not hand-edited YAML. In the Unity Editor menu:

1. **Bor -> Build Main Scene**: creates `Assets/Scenes/Main.unity`
   with all systems, Borys, camera, sun, the full HUD and the menu
   flow, and adds it to Build Settings.
2. Press **Play** to run in the editor. The main menu opens first;
   choose New Game or Continue.

## Build for Android

1. **Bor -> Configure Android**: sets company, product name and the
   bundle ID `com.bor.wiezaprzetrwania`, min API 26 (the lowest Unity
   supports now), ARM64, IL2CPP scripting backend.
2. Run `fetch-models.ps1` (Windows) or `./fetch-models.sh` once, so
   the real models sit in both `Assets/Models/` and
   `Assets/StreamingAssets/Models/` (see `Assets/Models/README.md`)
   and the 14 sounds sit in `Assets/Resources/Audio/`.
3. File -> Build Settings -> Android -> Build (APK for testing) or
   Build App Bundle (AAB for Google Play).
4. For a Play release, set your keystore under Player Settings ->
   Publishing Settings.

## Controls

- Move: on-screen joystick (bottom right) or WASD / arrow keys.
  Movement is camera-relative; the camera yaw follows Borys.
- Axe: "Topór" button, Space, or mouse click (outside build mode).
- Eat: berry (+30 hunger), cooked meat (+5 HP), cooked fish
  (+50 hunger) buttons.
- Build: "Budowa" button, pick an unlocked piece, tap/click a cell.
- Use ("Użyj"): board / leave the boat. Fish ("Łów"): cast and reel
  in at fishing buoys.
- Plan ("Plan"): development plan panel. Backpack ("Plecak"):
  inventory and workbench crafting.
- Pause: "II" button or Esc. Quick save: F5 (also auto-saves when the
  app pauses; the pause panel's Save also syncs to the cloud when
  signed in).

## Gameplay (ported from the web version, including its expansion)

- Round island with an uneven shoreline, sand ring, meadow, animated
  water; 4 tree species (maple, birch, pine, oak) plus beach palms,
  berry bushes, rocks and grass tufts. Nodes respawn after ~80 s.
- Borys: HP 10, hunger 100 draining to 0 in about 150 s; starving
  costs 1 HP per 5 s. Death respawns him on the shore; buildings stay.
  6 wild wolves live on the island from the start.
- Progression: 10 levels, XP for chopping, building, kills, crafting
  and fishing. Thresholds 0 / 30 / 80 / 150 / 240 / 360 / 520 / 720 /
  980 / 1300. Unlocks: L1 floor, wall, door, bed, campfire; L2 fence,
  workbench, catapult; L3 watchtower; L4 spikes, torch; L5 pier +
  boat and fishing rod crafting; L6 stone wall, ballista; L7
  smokehouse (cooking twice as fast); L8 lighthouse (rotating beam,
  slows beasts); L9 keep (double shots); L10 harbor + golden rod.
  Locked build buttons show the required level; the Plan panel lists
  every level.
- All 18 building parts have procedural models and costs (wood /
  fiber). Durability 5 hits (catapult 2, ballista 4, stone wall and
  keep 12). Campfires cook raw meat and raw fish (4 s, 2 s with a
  smokehouse).
- Siege: starts at the first building, first wave after 10 s, then a
  wave every 20 s; wave size doubles every minute (1, 2, 4, 8, ...),
  max 50 siege wolves alive; an alpha wolf joins from player level 3.
  Siege wolves bite buildings first, then the player. The siege
  pauses while no buildings stand.
- Towers auto-fire arcing stones: catapult (1.75 s, damage 5),
  ballista (2.6 s, damage 8), watchtower (2.2 s, damage 3), keep
  (double shots). Tower kills drop no meat; axe kills do.
- Boat: craft at a workbench from level 5 (12 wood, 6 fiber), board
  at the shore / pier / harbor with Use, sail with the joystick.
  Borys sits and rows (oars swing), the hull bobs and leaves a foam
  wake. Step off near any shore.
- Fishing: 6 buoy spots (3 at the main island, 1 per neighbour
  island) with fish circling under the surface. Cast with a crafted
  rod, reel in inside the bite reaction window (longer with the
  golden rod). Cooked fish restores +50 hunger.
- Neighbour islands: rocky island (2 bears, 30 HP / damage 3, and a
  boar), meadow island (fast boars), small island (feral dog pack).
- Save: one JSON world in `persistentDataPath` (resources, XP, craft
  state, language, buildings). Google sign-in and Play Games Saved
  Games cloud save (snapshot `bor-world-main`) are wired in
  `GoogleAuth.cs` behind the `BOR_PLAYGAMES` define; without the
  plugin the game uses a local stub profile (see below).

## Code layout

| File | System |
| --- | --- |
| `Assets/Scripts/GameManager.cs` | Central state, resources, fish, crafting, pause, save hooks, startup preload |
| `Assets/Scripts/ProgressionSystem.cs` | 10 levels, XP sources, unlock table |
| `Assets/Scripts/Localization.cs` | 7-language string table, building names |
| `Assets/Scripts/MenuController.cs` | Main menu, settings (language, camera), how-to |
| `Assets/Scripts/IslandGenerator.cs` | Procedural island, water, population, GLB trees/rocks |
| `Assets/Scripts/NeighborIslands.cs` | Three neighbour islands and their beasts |
| `Assets/Scripts/TreeFactory.cs` | Materials + procedural trees, bush, grass |
| `Assets/Scripts/PlayerController.cs` | Borys: movement, axe, hunger/HP, seated pose, GLB hero swap |
| `Assets/Scripts/CameraFollow.cs` | Tilted follow camera, yaw follows facing |
| `Assets/Scripts/VirtualJoystick.cs` | Touch joystick |
| `Assets/Scripts/ResourceNode.cs` | Harvestable nodes with respawn and Chop XP |
| `Assets/Scripts/WolfAI.cs` | Wild/siege wolf behaviour, meat drops |
| `Assets/Scripts/BeastAI.cs` | Bears, boars, fast boars, feral dogs |
| `Assets/Scripts/SiegeManager.cs` | Wave spawning and siege rules |
| `Assets/Scripts/BuildingSystem.cs` | All 18 parts: placement, costs, cooking, tower/lighthouse/spike wiring, GLB visuals |
| `Assets/Scripts/CatapultTower.cs` | Tower auto-fire, volleys, arcing projectile |
| `Assets/Scripts/TowerEffects.cs` | Lighthouse beam + BeastSlow field, floor spikes |
| `Assets/Scripts/BoatSystem.cs` | Boat crafting anchor, boarding, sailing, rowing, wake |
| `Assets/Scripts/FishingSystem.cs` | Buoy spots, fish, bite reaction window |
| `Assets/Scripts/HUDController.cs` | uGUI HUD, build locks, plan and inventory panels |
| `Assets/Scripts/BuildingButton.cs` | Build-menu button self-wiring |
| `Assets/Scripts/SaveSystem.cs` | JSON save in `persistentDataPath`, cloud JSON helpers |
| `Assets/Scripts/GoogleAuth.cs` | Google sign-in + Play Games Saved Games behind `BOR_PLAYGAMES` |
| `Assets/Scripts/ModelSlots.cs` | Real glTF folder-set / GLB loading via glTFast, scale normalization, procedural fallback |
| `Assets/Scripts/AudioManager.cs` | Synthesized sound effects from `Resources/Audio`, volume and mute in PlayerPrefs |
| `Assets/Editor/SceneBuilder.cs` | Menu: build Main scene (systems, HUD, menus), configure Android |

## External models

All 9 free CC BY models from Sketchfab are glTF folder sets. Binary
files do not go through this repository's git history, so the archives
live in the GitHub Release **models-v1** of this repository, one zip
per slot, named exactly like the slot. `fetch-models.ps1` /
`fetch-models.sh` in this folder download all 9 and install them into
`Assets/Models/<slot>/` plus the `Assets/StreamingAssets/Models/<slot>/`
copies Android builds need, and also download the 14 synthesized
sound effects from Release **audio-v1** into `Assets/Resources/Audio/`.
That script is the only step between a fresh clone and the complete
assets, models and sounds alike. The loader is real (glTFast, loading
each slot's `scene.gltf`), model scale is normalized at load in
`ModelSlots.cs`, the slots are listed in `Assets/Models/README.md`,
and attribution is in `CREDITS.md`.

## Google Play Games (optional plugin)

`GoogleAuth.cs` compiles and runs without the plugin (stub profile,
local "cloud" file). To enable real sign-in and Saved Games:

1. Import the Google Play Games plugin for Unity (.unitypackage from
   the play-games-plugin-for-unity releases).
2. Add the scripting define symbol `BOR_PLAYGAMES` (Player Settings ->
   Other Settings -> Scripting Define Symbols).
3. Configure the plugin with the Play Console app ID; cloud saves use
   the snapshot name `bor-world-main`, the same world JSON as local.

## Known simplifications

- Terrain colors use the custom URP shader `Bor/VertexColorLit`
  (vertex colour, main light with shadows, fog). It replaced the
  Built-In `Sprites/Default` trick, which Unity 7 no longer renders.
- The hero GLB is swapped in as a static visual; its rig animations
  are not driven (no Animator controller ships with the project).
- Model scale is normalized at load to the game grid (measured
  per slot in `ModelSlots.cs`); the hero model is rotated upright
  there too, because its file lies along the ground.
- The lighthouse beam cone uses the standard opaque material cache
  (no transparency), and tower projectiles target wolves only, as in
  the web version (beasts are fought with the axe and spikes).
