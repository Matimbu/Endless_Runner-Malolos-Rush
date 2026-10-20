# Malolos power-ups — style 03

Coin Magnet, Crowd Evasion, and Ambulance restyled from the existing editable models to match the Miniature Diorama low-poly environment. The originals are unchanged; a complete ZIP backup was created before work began and checked against every original file.

Clean flat palette colors, one-segment chamfers, opaque stylized glass, subdued metal, and modest emission replace the ornamental texture grain, engraved normal map, and high gloss. Identifying symbols remain: red horseshoe with sun caps and charm; purple crowd medallion and swooshes; ivory/red medical vehicle with healing pluses. Some small decorative parts were removed. The original pickup sizes and centered pivots are retained, except bounds occupied by removed ornaments.

| Pickup | Triangles | Meshes | Materials |
| --- | ---: | ---: | ---: |
| Coin Magnet | 708 | 1 | 1 |
| Crowd Evasion | 675 | 1 | 1 |
| Ambulance | 624 | 1 | 1 |

All three share the same three 128px palette maps and Unity URP Lit material. No normal map is needed. These pickups are already small enough to use one detail level. FPS has not been benchmarked in the actual game.

## Unity

Import `Delivery/Malolos_PowerUps_Style03_URP.unitypackage` into a URP project, then use prefabs in `Assets/MalolosRush/PowerUpsStyle03/Prefabs`.

Each prefab contains one visual mesh and a stationary trigger BoxCollider. A uniquely named `Style03PickupHover` component provides the same 0.04m gentle bob and 18-degree sway as the original assets. Only the visual child moves. Connect the trigger to your game's collection/effect logic; the old packages also did not implement that gameplay logic. Keep old placed prefabs until you deliberately replace them. New files use separate names and paths.

Unity editor checks confirm mesh/submesh/triangle counts, material assignment, serialized visual references, working hover motion, and stationary trigger bounds. This does not test player collision handling or effects in the runner game. FBX and GLB exports were reimported into Blender and checked for bounds, UVs, mesh and material counts.

## Editable files

Each asset folder contains a part-by-part editable `.blend`, a joined `.blend`, FBX, GLB, and daylight preview. `restyle.py` regenerates these from the original models in the neighboring `Power Ups` folder. The Unity builder source is retained in `Delivery/BuildPowerUps03.cs` for reproducibility and is not imported into the game package.

