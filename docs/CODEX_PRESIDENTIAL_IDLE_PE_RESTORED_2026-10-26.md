# Presidential supplied standing idle — 26 October 2026

DON supplied both `Standing Idle.fbx` and `Standing Idle (1).fbx` and requested the Royal/Presidential standing motion for the 360-degree skin preview. The larger `(1)` file contains the segmented Presidential uniform, 33 Mixamo bones and a six-second animation. The smaller file contains animation only. Neither contains the outfit's color textures; this delivery uses the larger file as an animation source and retains the textured game skin.

The matching motion is retargeted by rest-pose world rotation onto 29 common bones of the retained Presidential rig. The idle uses a periodic 0.133-second smoothing filter and continuous cubic tangents. `Presidential_StandingIdle_Royal_v15.anim` now drives the existing HD preview controller. Running continues to use the existing gameplay animation. The supplied source was imported outside Resources, so its untextured model is not selected as the displayed outfit.

The complete separate gold shoulder pieces remain rigidly attached to `mixamorig:Spine2`, with 24mm-thick inset supports. The underlying shoulder/sleeve cloth is united into a continuous smooth surface and uses a gradual chest-to-arm weight transition. The original head, neck, embroidered torso, sash, cuffs and boots keep their native color UVs. No shared-head experiment was installed. Mesh budget and visual consistency do not imply identical topology across all outfits.

## Live paths

Relative to `C:/Users/DON/Endless_Runner`:

- Gameplay remains `Assets/MalolosRush/Art/Characters/Skins/Outfits/Presidential/Male/Player_Presidential_M.prefab`, with its original GUID, root ID, Humanoid avatar and motorcycle binding.
- Bound meshes: `Presidential_Gameplay_Bound.asset` in the same folder, and `Presidential_HD_Bound.asset` under `Assets/MalolosRush/Art/Characters/Skins/Resources/PresidentialPreview_v14`.
- HD prefab: `Resources/PresidentialPreview_v14/Preview_Presidential_HD_v14.prefab` under the skin art folder. The existing skin data points to this menu-only resource; its gameplay reference, price and unlock requirements are retained.
- Supplied animation source: `Outfits/Presidential/Male/Source_v15/StandingIdle_Royal_Supplied.fbx` under the skin art folder.
- Preview clip/controller: `Presidential_StandingIdle_Royal_v15.anim` and `Presidential_Preview_v14.controller` inside the HD resource folder.
- Runtime source FBX files retain the `Source_v14/Presidential_*_v14.fbx` paths and GUIDs; current versioned Blender/FBX authoring exports are in this delivery's `Models` folder.
- Manual editor helpers: `PresidentialSuppliedIdleV15.cs` and `SkinMeshFixV14.cs`. They have no startup hook. The latter explicitly refuses PE installation after DON stopped that work.

The menu renders at 1024 pixels wide with 4x MSAA and a 4096px body texture. Gameplay uses a 1024px body texture. Actual final mesh counts are in `Checks/SHOULDER_EXPORT.json`; the gameplay model is about 36.5k triangles. HD retains the original dense face/body detail. No packaged-device loading, memory or FPS benchmark was performed.

## Validation and preservation

`Checks/INSTALL.txt`, `VALIDATION.txt`, `MCP_SPIN.json` and the final preservation audit record the installed result. Checks cover the actual menu widget choosing the Royal v15 idle, visible rendering at four yaw angles, natural arms-down pose, a seamless six-second loop, valid gameplay Humanoid and motorcycle readiness, normalized weights, and 32 sampled frames of the actual game run. Both pads remain rigid to within floating-point noise (approximately 0.00000018m in sampled pair distances).

`Previews/RoyalIdle_Presidential_*.png` and `Presidential_RoyalIdle_360.gif` are actual Unity widget renders, not concept art. The animated review combines the six-second idle with a turntable rotation; the in-game widget remains manually rotatable.

**PE was rejected and stopped.** All 14 original PE files match their pre-edit backups. New PE additions were removed from Unity and preserved only in `../Skin_Idle_Presidential_PE_v14_fix/Quarantined_PE_Additions`. Do not reopen PE work without a new user instruction. Festival's separately validated idle precision/smoothing fix remains installed. Other skins, female/Flowers, gameplay logic, scenes, save data and unlock rules were preserved.

The initial correction backups are in v14; this folder's `Backups` preserves the Presidential state before v15 motion/shoulder refinement. No scene was saved or replaced, no Play Mode was entered, and no APK was rebuilt. Historical intermediate logs/renders remain for diagnosis; only the final checks and v15 renders describe the current Presidential preview.
