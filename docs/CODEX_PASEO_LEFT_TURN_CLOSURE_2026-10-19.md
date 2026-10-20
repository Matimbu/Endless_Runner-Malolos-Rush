# Paseo automatic-left-turn road closure — v01, 19 October 2026

DON asked to recreate the straight-ahead road end in his Unity screenshot with a roadblock that explains the player's automatic left turn. Read-only Scene View coordinates identified this as the **Paseo / flyover corner around world (10.6, 0, 650)**, not the Fausta Road junction by Robinsons. The existing `Turn_C1_PaseoTurn` already turns the player −90 degrees. This delivery adds a visual roadworks closure around that existing behavior.

## Installed result

Scene: `C:/Users/DON/Endless_Runner/Assets/Scenes/GamePlay.unity`.

New root: `_Environment/Paseo_LeftTurnClosure_v01`, at (10.6, 0, 650), outside `Route_Generated`. Current route rebuilds do not own this new holder. There is no automatic reposition/rebuild hook; revisit placement if this corner later moves. Preserve DON's edits and deletions rather than rerunning placement blindly.

- Seven existing blue hoarding modules across the straight road, 10.6 m past the corner.
- Seven existing orange barriers, 8.25 m past the corner.
- Original rounded **ROAD CLOSED / TURN LEFT** sign with a large left arrow, 7.65 m past the corner. Two amber-colored lenses are static artwork, not new flashing lights.
- Two yellow left-chevron panels on the blue wall.
- A smaller advance sign on the right shoulder, 31 m before the corner.
- Four shoulder cones and two existing amber lamp props. The left exit and three 2.7 m runner paths stay clear.

The new props are ordinary runtime-visible scenery with **no enabled colliders**, all untagged. They do not cause collisions, force lane changes, or perform the turn. The existing PathTurnTrigger remains responsible for the automatic turn. No new random spawner, gameplay script, route constants, road topology, existing road arrows, trigger settings, original landmark, protected mixer or logo was changed. No route rebuild, Fill Ground, APK or Git action.

## New assets and sources

Installed under `Assets/MalolosRush/Art/Construction/PaseoLeftTurnClosure_v01/`:

- `Models/TurnLeftClosureSign_LOD0.fbx`, `LOD1.fbx`, `LOD2.fbx` and `LeftChevronPanel.fbx`.
- `Textures/TurnClosurePalette.png`: 64×8 palette with the intended sRGB swatches.
- `Materials/M_TurnClosure.mat`: one shared URP Lit palette material, rough painted finish.
- `Prefabs/TurnLeftClosureSign.prefab` and `LeftChevronPanel.prefab`. The sign has a manually assembled three-level LODGroup. Separate FBX LOD1/2 imports produce the known naming warning because each file contains one LOD, not a complete group; the prefab combines them explicitly.

Existing construction source prefabs are referenced, not modified: `Assets/MalolosRush/Art/Construction/TownConstruction_v04/Prefabs/BlueHoarding_2p4m`, `PlasticBarrier_2m`, `TrafficCone`, `WarningLamp`.

Editable source: `Source/TurnLeftClosureSign_v01.blend`. `Source/build_sign.py` recreates the original sign and chevron meshes; `Delivery/` contains their exports and palette. `Source/PlaceClosure.cs.txt` records the MCP placement operation and refuses to overwrite an existing holder. `Source/ReviewClosure.cs.txt` records capture and clearance checks. These review scripts are outside Unity Assets and do not ship as game behavior.

Native geometry counts in `Source/geometry_counts.json`: sign LOD0 **2,450 triangles**, LOD1 **1,505**, LOD2 **709**; chevron panel **120**. Imported split-vertex counts can differ from native Blender vertices. These are geometry counts, not phone performance measurements.

## Validation and actual previews

`Evidence/After_PlayerHeight.png` is an actual Unity render at player height; `After_Runner.png` is the wider approach; `After_Top.png` shows the open left exit. `Before_Runner.png` was rendered from the same camera with only the new closure holder temporarily hidden, then restored.

- 1,377 sampled body positions across three incoming and outgoing lanes passed expanded renderer-bound checks, using 0.65 m lateral/depth margin and three body heights. This checks the new scenery, not all existing map objects.
- Existing turn and trigger collider serialized fields match `Evidence/Turn_before.json`. New prop collider check passed.
- Isolated Play Mode physics check moved the real CharacterController through the existing trigger from all three lanes; the forward direction became west (−X), the expected left turn. Normal player Update, guard, spawning and other trigger effects were temporarily isolated for this check and discarded on leaving Play. The first attempt was paused by an existing showcase (timeScale 0); physics resumed after isolation and all three retests passed. This does not validate a full lap, zone-showcase sequencing, traffic, high-speed camera behavior or Android performance.
- Banked coins, high score, equipped skin ID and stored name matched their pretest values. No game build.
- Preview caught an incorrect default cube UV channel on the first sign import; the final mesh exports use only PaletteUV and the final rich yellow/navy colors were visually verified.

Backups: `C:/Users/DON/Endless_Runner/_Backups/CodexPaseoLeftClosure_20261019_v01/` contains the original saved scene and pre-placement scene snapshot. Documentation backups are under its Docs folder. The new root can be disabled or removed to undo this scenery pass; keep the existing turn trigger.

## Claude continuation

Read `C:/Users/DON/Endless_Runner/docs/CODEX_PASEO_LEFT_TURN_CLOSURE_2026-10-19.md` and compare the actual previews. Keep this separate from `CODEX_ROBINZONS_INTERSECTION_HANDOFF_2026-10-19.md`: the Fausta work is a different area. Preserve this closure and DON's hand edits when rebuilding nearby route objects. If the corner moves, align the new scenery with the current leading edge of `Turn_C1_PaseoTurn`, recheck all three outgoing lanes, and update this README/change log. Back up and version every later edit.
