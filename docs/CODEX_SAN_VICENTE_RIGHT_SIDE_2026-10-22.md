# San Vicente / Lucero market extension — v01, 22 October 2026

DON requested buildings, a short bridge and another chapel based on supplied street photos. His follow-up red outline fixes the location: **the empty SOUTH side of the LuceroMarket eastward extension**, immediately after the existing market, between x approximately -590 and -300 on the road at z480. This is screenshot-right. Do not confuse it with the long southbound OuterRoad at x-280.

## Installed in the game

Saved in C:/Users/DON/Endless_Runner/Assets/Scenes/GamePlay.unity under _Environment/SanVicente_RightSide_v01. Eleven independently editable placements:

| Object | Position X, Z |
|---|---|
| Gulong at Pedal tire/bicycle workshop | -580, 470 |
| Sulit Sapatos / Kopya Print / Happi Pet Feeds strip | -555, 470 |
| Blue two-storey balcony/shutter building | -536, 470 |
| San Vicente chapel | -517, 465.5 |
| Guday Manok yellow/orange roast-chicken kiosk | -477, 470 |
| Short concrete-railed creek bridge | -430, 480 |
| Cream / mint residential fronts | X -403, -381, -359, -337, -315; Z 468.5 |

The chapel preserves the cream/red treatment, three arched portals, gate arch, crosses, bell turret and right spire. The festival umbrellas are temporary decorations in one reference and were not included. Businesses have fictional names, per the shared guide. Proportions and placement are adapted to this game road; these are original simplified models, not surveyed reconstructions.

The bridge is a **scenery overlay**: concrete rails and end posts, opaque stylized creek strips and banks on either side. The existing flat running road and ground are retained. It does not replace the road tile, introduce a hump, carve terrain, add water physics or change the route. Its water is a simple matte surface.

## Preservation and correction

An initial draft was mistakenly placed along OuterRoad. DON corrected that reading with a red outline before final saving. All new draft objects were relocated into the marked Lucero strip; extra house instances were removed. **No active new placements remain on OuterRoad.** The corrected location is shown in Evidence/Marked_Location_Final.png, rendered from DON's Scene View camera.

Current scene backup and original on-disk scene are in Backup/GamePlay_open_before.unity and GamePlay_saved_before.unity. Backup/MalolosRoute.cs has the same SHA256 as the live route definition: DFDB4D5C623FDE4D6E4A8374AF6A11897F83923E2270B1722891D9C80F853B70. No route builder, Fill Ground, shop row builder, gameplay logic, UI, old landmark, vehicle or protected mixer was edited. Existing tree placements were retained; the chapel was shifted between the existing tree and blue building.

## Sources and delivery

- Source/SanVicente_Frontages_v01.blend and Source/build_frontages.py: editable geometry and rebuild source.
- Delivery/: eight FBX models, 128x8 shared palette, native geometry counts and SanVicente_RightSide_v01_URP.unitypackage.
- Unity folder: Assets/MalolosRush/Art/RoadKit/SanVicente_RightSide_v01. Contains models, one URP Lit material, individual prefabs and a complete assembly prefab.
- Assembly prefab stores world-space layout under an origin-zero root. Do not instantiate a second copy into the already populated GamePlay scene.
- Source/PlaceAssembly.cs.txt refuses to duplicate the existing holder. Preserve later user hand edits.
- FBX prefab roots retain Blender's coordinate conversion. Native front is Blender -Y, imported front is Unity +Z with the existing FBX basis. Do not replace the imported root rotation with identity when placing individual meshes.
- References/ retains the user's supplied photos and corrected annotation.

One shared opaque palette material per mesh, softly beveled visible edges, smooth small round rails. Initial export checks caught and corrected a secondary UV-channel error and overwritten FBX basis; delivered models use PaletteUV as their sole UV layer.

## Validation and practical limits

Evidence/Validation.txt records **2,619 conservative triangle-bound checks** at three body heights on all three 2.7 m lanes, with 0.45 m lateral margin: **zero new scenery intrusions**. All eleven placements have **zero colliders and zero runtime scripts**. The existing road colliders provide running ground.

Final installed mesh totals: **60,566 imported triangles / 99,142 split vertices** across eleven visible meshes. Native counts differ slightly where Unity triangulates text. The eight unique native sources total 51,920 triangles; source-specific counts are in Delivery/geometry_counts.json. No LODs were created. Standard separate renderer culling remains available. This is not a device performance measurement, full-lap test, or guarantee of FPS.

Actual Unity images: Marked_Location_Final.png, Chapel_Check.png, Shops_Check.png, Bridge_Check.png and Area_Check.png. Fog was disabled only during those captures and restored afterward; scene lighting settings were retained. The initial Audit images predate placement.

No APK build or Git action. Existing turns, lane spacing and user-authored placements remain owned by their existing systems. This holder is outside Route_Generated; no regeneration hook was added. A future road rebuild must preserve it and recheck clearances.
