# Barasoain west-side balcony house and lane — 31 October 2026

DON supplied a two-story residential reference, then clarified the layout: a new side road beside the church, with the house on the lot to the left of that road. The red-outline screenshot controls placement.

The house includes cream/gray vertical cladding, shallow pitched roof and eaves, curved upper balcony grilles, diamond window grilles, modest laundry, a corrugated porch canopy, slim porch supports, garden and low plaster/wrought-iron front fence. It is an original stylized reconstruction of the supplied photo.

Source: `build_house.py` and `Barasoain_Balcony_House_v01.blend`. Run with Blender 5.1 from the repository. Unity art/prefab: `Assets/MalolosRush/Art/Buildings/Rebranded/Barasoain_LeftHouse_v01/`. Three LODs: **13,722 / 8,918 / 4,528 triangles**, one shared opaque palette material. Unity may split vertices at UV and normal boundaries.

Installed scene: `Assets/Scenes/GamePlay.unity`.

- `_Environment/Barasoain_LeftHouse_v01`: (-620, 0, 666.9), yaw 180, unit scale.
- `_Environment/Barasoain_WestRoad_v01`: lane centered at x-607.2, from z655.5 to z685.5. Asphalt width 6.4m, with 1.3m sidewalks on both edges. Its mouth clips the existing sidewalk/verge in local mesh copies and connects to Paseo.
- New lane is scenery/ground; no automatic player-turn or main-route logic was changed.
- Existing church and pole transforms were preserved. The lane is offset to keep the existing pole outside its driving surface. Existing palm clump behind the lane is retained.

Tools: `Assets/MalolosRush/Editor/BarasoainWestRoadOpening.cs`, `BarasoainWestHouseBuilder.cs`. Install opening before house/lane; both preserve already-installed content. Do not rebuild over hand edits. Opening assets: `Assets/MalolosRush/Art/RoadKit/BarasoainWestRoad_v01/`.

Backups: `_Backups/BarasoainWestRoad/` and `_Backups/BarasoainWestHouse_20261031/`. Inspected road and context captures: `docs/images/BarasoainWestHouse/House.png` and `Context.png`. Unity import/tool execution completed; separate FBX LOD naming warnings are harmless. No APK, commit or push. Device performance and full-lap playtesting were not part of this scenery change.
