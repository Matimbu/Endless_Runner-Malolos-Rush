# Festival dual-quality replacement — installed 26 October 2026

Installed into `C:/Users/DON/Endless_Runner` through the configured Unity MCP relay. DON explicitly authorized replacing the old Festival skin after accepting the v12 flat pads. This supersedes the earlier review-only choice. Scope is Festival male; the remaining male wardrobe polish is not delivered by this installation.

## Delivered behavior

- Gameplay: 22,730 triangles, 1024px diffuse texture, one skinned mesh/four materials, valid existing Humanoid avatar and motorcycle binding. Both shoulder decorations are rigidly weighted to the common upper chest (`mixamorig:Spine2`), preserving the accepted flat profile while running.
- Menu skin preview: original-detail 813,811 triangle mesh, 4096px diffuse texture, 1024px-wide preview render target with 4x MSAA. Uses the supplied Standing Idle pose, retargeted to the existing rig. The texture ignores the global mipmap limit where Unity supports it.
- `SkinDefinition.previewResourcePath` selects the HD prefab only for this skin. Gameplay retains its original `visualPrefab` reference. Other skins keep their existing preview behavior.
- Original face mesh/atlas retained in HD; gameplay is decimated from the same character. No replacement shared face was installed. PE uniform lettering and other outfits remain outside this installation.

## Live Unity assets

All paths below are relative to the Unity project.

- Gameplay prefab, unchanged GUID/root file ID: `Assets/MalolosRush/Art/Characters/Skins/Outfits/Festival/Male/Player_Festival_M.prefab`.
- Lightweight source and bound mesh: `Festival_Gameplay_v13.fbx` and `Festival_Gameplay_Bound.asset` in that same folder.
- HD source: `Assets/MalolosRush/Art/Characters/Skins/Outfits/Festival/Male/SourceHD_v13/Festival_HD.fbx`. Kept outside Resources to avoid including an additional raw HD model there.
- HD runtime prefab: `Assets/MalolosRush/Art/Characters/Skins/Resources/FestivalPreview_v13/Preview_Festival_HD.prefab`, alongside its bound mesh, materials, texture, idle clip and preview controller.
- Skin data: `Assets/MalolosRush/Data/Skins/SK_Festival_M.asset`; adds `FestivalPreview_v13/Preview_Festival_HD` as the preview resource path.
- Runtime edits: `Assets/MalolosRush/Scripts/SkinDefinition.cs` and `Assets/MalolosRush/Scripts/UI/ProfileCharacterPreview.cs`.
- Manual installer/check helper: `Assets/MalolosRush/Editor/FestivalDualQualityInstallV13.cs`. No automatic startup handler.

The original `SK_Festival_M.fbx` stays in place as the retained avatar/rig source. Do not remove it. No scene was saved or replaced, no Play Mode was entered, and player ownership/save data was not changed.

## Validation and evidence

`Checks/UNITY_INSTALL.txt` ends with `INSTALL_COMPLETE`; `Checks/UNITY_VALIDATION.txt` ends with `VALIDATION_COMPLETE`. The latter checks the real menu widget, original-detail HD mesh, visible rendering, standing pose, valid gameplay Humanoid, equippability, and 32 sampled frames of the actual game run animation. Maximum sampled rigid-pad distance error was approximately 0.00000015m. The wider accepted-source motion verification remains in the v12 delivery.

Actual installed Unity renders are in `Previews/Unity_Menu_HD_000.png`, `Unity_Menu_HD_180.png`, `Unity_Gameplay_Run_Front.png`, and `Unity_Gameplay_Run_Back.png`. These are isolated editor renders, not a packaged-device benchmark. APK/device FPS, memory and menu loading time have not been measured; the HD mesh is intentionally dense and only selected by the menu preview.

`Checks/PROTECTION_RESULT.json` verifies 279 protected files unchanged, including other outfit/data assets and scene files. `Checks/UNITY_FINAL_STATE.json` records the final editor state. Existing authoring scenes and dirty flags were preserved.

An intermediate HD detail increase exposed a Unity render-buffer mismatch when copying into an existing Mesh asset. The installer now clears and rebuilds the mesh channels and index buffer explicitly, preserving asset references; final rendering validation passed after the repair. Old console errors from the intermediate attempt may remain in the user's console history.

## Backups and maintenance

`Backups/Assets/...` and `Checks/BACKUP_MANIFEST.json` preserve the 18 original changed files. `Backups/HD_BeforeFinalDetail` retains the intermediate reduced HD source. Accepted source geometry remains untouched in `../MaleSkins_FlatPads_v12_review`.

`Staging` contains versioned exports and runtime source copies; `Source` contains the export, MCP and installer tools. `stage_runtime.py` and `deploy_inputs.py` are historical initial-staging scripts: do not rerun them on the installed project or overwrite the original backups. `DEPLOYED_INPUTS.json` records the final HD source location. Use the installed manual helper only for an intentional Festival rebuild, preserving backups first. No rejected v03 shared-head installer was applied.
