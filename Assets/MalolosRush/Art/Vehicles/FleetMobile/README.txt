MALOLOS MOBILE FLEET - RIGHT-SIDE DOOR REVISION
Target: Unity 6.3 LTS with Universal Render Pipeline (URP 17.3).
Six vehicles, 18 single-mesh FBX files, 12 URP materials, 12 small palette textures.

Import using Assets > Import Package > Custom Package and select this .unitypackage.
Install/enable URP first. This package does not install URP or change project quality settings.
Import all items so the GUID-based material and texture links remain intact.
Drag the main vehicle FBX from Assets/MalolosFleetMobile/Vehicles into your scene.
The FBX importer metadata maps Body and Glass directly to the supplied .mat assets.
The three e-jeeps now include passenger entrances behind the front wheel:
Silaya and Kalaya White have a glazed door with a white lower panel;
Kalaya Blue has a two-leaf, full-height glazed door.

Optional: Tools > Malolos > Mobile Fleet > Create LOD Prefabs creates LODGroup prefabs and box colliders.
This is a setup action in your Unity editor; prebuilt prefabs are not included.
The meshes are joined static props. Doors and wheels are not rigged for animation.
LOD0 is the close version. LOD1 and LOD2 are for progressively greater distance.
Tune LOD thresholds and approximate colliders to your actual gameplay camera.

VALIDATION LIMIT
The FBX geometry was reimported and checked in Blender.
Package contents and material/texture GUID links were checked offline.
The optional editor helper compiled successfully against Unity 6000.3.16f1 editor assemblies.
This .unitypackage was assembled offline and has NOT been imported or play-tested in Unity.
Unity execution was blocked by the automatic approval review service's usage limit.
Have the game team test import and rendering in a copy of their URP project before integration.
No Android frame-rate or device performance guarantee is implied.
