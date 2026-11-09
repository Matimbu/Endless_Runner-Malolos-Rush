# Cathedral roadside homes — 9 November 2026

DON requested random houses beside the empty roads in the supplied Cathedral neighbourhood screenshot.

Added 12 existing OldMalolos2 house prefab instances under `_Environment/Cathedral_Roadside_Homes_v01`, with deterministic variants and 0.88–1.06 scale. Filled available South Street, Jacinto and Cathedral West frontage slots; occupied Bahay Paaralan slots were skipped. Homes face their street with bounds at least 10.7 m from its centre line. Existing renderer footprints and route clearance checked before accepting each placement.

No route rebuild, ground refill, moved landmarks, replacement of user objects, gameplay scripts or save-data changes. Existing LODs/materials shared. GamePlay saved. Backup `_Backups/CathedralRoadsideHomes_20261109/GamePlay_before.unity`.

Editor placement tool: `Assets/MalolosRush/Editor/CathedralRoadsideHomesV01.cs`. Re-running preserves the existing holder and hand edits. Placement list and overhead/street captures: `Logs/CathedralRoadsideHomes/`.

Validated: editor compilation, overhead spacing, street clearance and active camera cleanup. Not tested: full lap or phone. No build/commit/push.

## Correction: regular houses, different styles

DON clarified ordinary modern houses, not heritage houses. Replaced only the 12 additions with four new models: cream bungalow/red roof, blue two-storey balcony/blue roof, sage two-storey flat roof, peach compact home/gray roof and carport. Each has three LODs (LOD0 1,036–1,560 triangles) and a shared 64px palette. Preserved facing, scale, frontage planes and DON's two closer-street adjustments. Original scene before replacement backed up under `_Backups/RegularRoadsideHomes_20261109/`. Four reusable prefabs in `Assets/MalolosRush/Art/Buildings/RegularHomes_v01/Prefabs/`; Blender source/build script in `Tools/ArtBuilders/RegularHomes_v01/`. Placement tool now uses these regular models. Final street capture `Logs/CathedralRoadsideHomes/Regular_Street.png`. Scene saved; no full-lap/phone test.

## Marked full frontage infill

DON marked all remaining frontage gaps on both streets. Added nine regular/compact homes after footprint checks (total 21 at first pass), including north-left corner, north-right row and the lower frontage. Compact sizes avoid the creek edge and existing palms. Then tested two small-lot bungalow infills; see live holder count for accepted placements. All prior user placements preserved. Backup before infill: `_Backups/RegularRoadsideFill_20261109/`. Saved GamePlay; scene-view inspection checked road/sidewalk clearance. No build or full lap.
