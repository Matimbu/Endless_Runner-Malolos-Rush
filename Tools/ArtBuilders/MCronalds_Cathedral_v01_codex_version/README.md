# MCronald's Cathedral corner v01 — 29 October 2026

Built from DON's two supplied Street Views and red-marked Unity corner. Requested spelling: **MCronald's**. Original gold **MC** monogram replaces the reference arches. The upper event venue uses fictional `MALOLOS EVENT HALL` signage.

Three-story white building, gridded upper windows, upper railing, flat roof/parapet, dark slatted ground frontage, white fascia/name on two elevations, raised entrance, stairs/rails/ramp, red open-frame 24-hour pylon, planters, posters and two stylized parked scooters.

## Editable source

- `MCronalds_Cathedral_v01.blend`: full LOD0 source.
- `build_mcronalds.py`: reproducible Blender 5.1 builder. Run from repository: `blender.exe -b --python Tools/ArtBuilders/MCronalds_Cathedral_v01_codex_version/build_mcronalds.py`.
- `geometry_counts.json`: Blender mesh statistics. Triangles **14,294 / 7,131 / 3,552**. Unity splits additional vertices for UVs/normals.
- Unity output: `Assets/MalolosRush/Art/Buildings/Rebranded/MCronalds_Cathedral_v01/`.
- Prefab: `Prefabs/MCronalds_Cathedral_v01.prefab` within that folder.
- One opaque URP/Lit material, one renderer/submesh per LOD, one 128 × 8 palette texture. No runtime text/font or gameplay script.

## Scene placement

Saved in `Assets/Scenes/GamePlay.unity` under `_Environment/MCronalds_Cathedral_v01`, outside generated Roads/Backdrop holders. Latest saved placement approximately **(-911.37, 0, 464.65)**, yaw **0**, unit scale. DON adjusted the position live during installation; prefer the current scene over these coordinates. Front faces north; glazed return faces east toward the Cathedral road.

Menu: `Tools > Malolos Rush > MCronalds > Install Cathedral Corner`. Installer refuses to replace an existing installation, preserving hand edits. Its default position is the initial corrected placement near (-909.8, 0, 465.23), not an instruction to reset the live instance.

The original palm clump north of the intersection is restored. Existing houses, Cathedral and roads were not rebuilt. Concurrent live edits to background houses were preserved when saving.

Backups: `_Backups/MCronalds_Cathedral_v01_20261029/`, disk and live pre-install scenes. `.blend1` retains the previous modeling revision.

## Checks

All three LODs imported with one shared material and matching pivots/footprints; LOD2 omits the thin rooftop rail and fine details. Unity editor tool compiled; Console error query returned no errors. Inspected both road and Cathedral context renders. The first view exposed wrong facing; source was corrected for the final two street faces.

Captures: `docs/images/MCronalds_Cathedral_v01/MCronalds_from_road.png` and `MCronalds_context.png`. `Before_NW.png` records the area before installation. Capture menu temporarily suppresses lights from other loaded scenes, forces LOD0, renders, then restores automatic LOD and lights.

Scene comparison against live pre-install backup: 13,194 → 13,200 serialized blocks, six added, none removed. Original modified blocks include environment/Backdrop child lists and concurrent background prefab edits. Cathedral remains at **(-861, 0, 480.68)** with zero rotation. No APK, device profiling, commit or push.
