# Claude handoff: Robinsons / Fausta-side junction — 19 October 2026

DON's request: **remember the intersection Codex designed near Robinsons, and blend it with the latest map**. This handoff records the source design and current Unity evidence. Codex did not move, rebuild or replace the live map during this handoff.

## What Codex designed earlier

The photo-guided frontage review includes a Fausta Road side branch / left kanto, connected to the highway near the mall. It includes rounded curb returns, an interrupted opposite sidewalk, keep-clear box, stop bar, direction arrows, civic sign, corner barriers/drums, fence and shade tree. This is scenery, not an implemented playable turn or traffic simulation.

Latest editable source: `C:/Users/DON/Blender Projects/Malolos Rush Assets/Town_Assets/Robinzons_Roadside_Frontage_v08_codex_version/source/Robinzons_Roadside_Frontage_v08.blend`. Working copy is in ChatGPT under the same delivery name. The v08 vehicle revision retains the v06 site/junction geometry. See v04 previews `07_v04_Junction_And_LeftStreet.png` and `08_v04_Junction_StreetLevel.png`, plus its marked Fausta reference 10 and Street View reference 11. Use those photos only for this frontage area.

Source collection names are `SM_Robinzons_FaustaJunction_LOD0/1/2`. The v06 `source/design_audit.json` records **Blender coordinates**, not Unity world positions:

| Feature | Authoring value |
|---|---|
| Junction centre X | −67 m |
| Main-road centre Y | −41 m |
| Branch direction | local −Y, left while travelling local −X |
| Branch width | 9 m |
| Curb return radius | 3.5 m |
| Branch end Y | −75.6 m |
| Keep-clear box X | −73 to −61 m |

These are visual estimates from photos, not surveyed dimensions. The entire road/bridge/junction was shifted 10.6 m toward local −Y in v06 to fit the three frontage parts. **That is historical authoring context; do not apply another 10.6 m offset to the live map.** V08's vehicle-facing direction is local −X, intended to become the character's northbound direction through the appropriate import/parent mapping.

Preserve the user's three-part frontage: central entrance canopy, large parking/tree island, separate narrow planted roadside island. A service lane separates the islands; the highway is beyond the narrow strip. Keep the aligned six-bay tricycle terminal, corrected tower and fourteen red cones only on the mall/right side, with driveway gaps.

## What is actually in Unity now

Read-only MCP audit of the currently open `Assets/Scenes/GamePlay.unity` found the **v08 prefab already installed**. Older 17 October README entries saying “no Unity installation” described that earlier point in time and are superseded by this observed state. This audit does not attribute the later installation to Codex.

| Item | Observed current state |
|---|---|
| Prefab | `Assets/MalolosRush/Art/Buildings/Landmarks/12_Robinzons_Malolos_Site_v08/Prefabs/12_Robinzons_Malolos_Site_v08.prefab` |
| Scene hierarchy | `_Environment/Landmarks/Route_Landmarks/12_Robinzons_Malolos_Site` |
| Block root | world (0, 0, 217), rotation (0, 0, 0) |
| Site child | world (43.6, 0, 213), Y rotation 270° |
| ZoneRoad child | world (0, 0, 217), rotation identity |
| Zone road ownership | `MalolosRoute.RobinzonsRoadZ0=140.835`, `RobinzonsRoadZ1=289.385`; RouteBuilder deliberately leaves that stretch to this prefab |
| Cones | active; renderer centered approximately (5.02, 0.37, 241.25), 59.93 m long |
| Old mall / old legacy bridge | inactive; preserve rather than reactivating blindly |

Game coordinates: +Z north, −X west. Lane spacing remains 2.7 m. `RouteBuilder.PlaceZoneBlock` and `RoutePlacement` retain the zone assembly and user offsets. Check actual current placements before modifying anything; these values are a dated snapshot.

The audit did **not** find a separately named Fausta junction/branch inside the installed prefab. Static site LOD meshes are combined, so names alone do not prove the branch's geometry is absent. Treat that branch's import/blending as **unverified**, and compare the live geometry against the source/photo before extracting or adding anything. Do not tell DON it is already connected without inspecting it.

Do not confuse it with `RoadPad_SideJunction` at world (4, 0, 650): that is the separate Paseo/flyover-area junction. `MalolosRoute.KantoZ` is also a different, decorative right-side corner near the direction sign. Neither is a replacement for the Fausta-side design by Robinsons.

Full raw observations: `Evidence/Unity_Map_Audit.txt`. Current source-of-truth files: `Assets/MalolosRush/Editor/MalolosRoute.cs`, `RouteBuilder.cs`; read `docs/MAP_SESSION.md` for hand-edit preservation rules. Live source constants take precedence over stale numbers in older prose.

## Requested continuation for Claude

1. Compare the source Fausta branch and marked references to the installed v08 block from above and from the northbound runner view. Confirm its correct side and along-road position with DON before a large layout change. The earlier local −X direction must be reconciled with current world +Z; do not paste Blender coordinates into Unity transforms.
2. Retain the installed zone road ownership. If geometry is missing, extract only the needed branch/corner parts, and join the current cross-section, asphalt level, curb radius, materials/UV scale and road markings cleanly. Avoid duplicated highway slabs, continuous curbs across the street mouth, floating edges and overlapping faces. Preserve the terminal, islands, bridge and mall-only cones.
3. Keep current 2.7 m runner lanes and user hand placements. Do not rebuild the whole route, run Fill Ground, re-enable legacy copies, move the Cathedral, edit protected originals, or undo deleted objects to solve this local seam.
4. Treat the branch as decorative unless DON separately requests playable turning. A traffic signal, stop bar or parked barrier is visual context; no new turn trigger, collision/spawn policy or traffic logic is authorized by this documentation request.
5. Back up the scene, prefab and touched builders; version changes and document exactly what changed, why, checks and remaining work. Check LOD alignment and provide one local top-down/runner comparison. Keep the original `12_Robinzons_Malolos` logo and `09_Cement_Mixer` unchanged.

This handoff changed documentation only. No junction geometry, road length, runtime behavior, APK or Git changes were made in this pass.
