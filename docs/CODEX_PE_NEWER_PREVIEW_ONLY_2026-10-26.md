# Newer PE source — menu preview only, 26 October 2026

DON authorized a narrow PE correction for the skin preview: shirt lettering and face, with gameplay left as restored. He then explicitly supplied `D:/Downloads/Meshy_AI_High_School_Sports_Student_Mascot_20261026_texture_fbx.zip` as the newer model to use. This delivery supersedes the v16 preview and the rejected v14 garment experiments.

**Installed and validated through Unity MCP.** The PE menu preview now uses the newer ZIP's complete, detailed model and original face/UVs. Its shirt reads HIGH SCHOOL, STI, 83 / 83 and PHYSICAL EDUCATION. The original blue/yellow pants, shoes, watch, ID and backpack remain part of the supplied model. No replacement head, new shirt shell, separate reconstructed sleeves or replacement backpack were installed.

The source's raised lettering was reduced only in the printed chest area, with printed-surface normals and soft preview shading cleaned so the previous embossed words do not appear beneath the new text. Source topology, vertex count and UVs were retained. Geometry outside the printed area, including the face, is unchanged. The model has 667,342 triangles / 333,529 authoring vertices. The 4096px color atlas comes from the ZIP's external color PNG; its face is preserved. Shirt text is baked into the existing UVs rather than placed on overlapping text meshes.

The menu retains the existing relaxed standing presentation and manual 360-degree rotation. Printed chest and backpack weights are anchored to the torso; face weights follow the head. This is a menu-only rig/visual. The old 12,000-triangle gameplay PE FBX, prefab, material, normal map, proportions and riding data were not replaced. `SkinDefinition.previewResourcePath` is the only existing data-field change.

## Unity paths

Relative to `C:/Users/DON/Endless_Runner`:

- Active preview resource: `Assets/MalolosRush/Art/Characters/Skins/Resources/PEPreview_Source_v17/Preview_PE_Source_v17.prefab`.
- The same resource folder contains its own bound mesh, material and `PE_Preview_Color_v17.png`.
- Authoring FBX: `Assets/MalolosRush/Art/Characters/Skins/PreviewSources/PE_Source_v17/PE_NewerSource_Preview_v17.fbx`, outside Resources.
- Existing skin data: `Assets/MalolosRush/Data/Skins/SK_Street_M.asset`, preview path `PEPreview_Source_v17/Preview_PE_Source_v17`. Its original gameplay `visualPrefab` reference, price and unlock fields are retained.
- Manual Editor helper: `Assets/MalolosRush/Editor/PEPreviewSourceV17.cs`. No startup handler and no gameplay-prefab save.

## Evidence and preservation

`Checks/INPUT.json` records the exact supplied ZIP SHA-256 and its extracted FBX/PNG hashes. `BUILD.json`, `PRINT_SURFACE.json` and `TEXTURE.json` describe the source and narrow printed-area repair. `ACTIVATION.txt` and `VALIDATION.txt` end in completion markers. Actual Unity renders at four angles are in `Previews/PE_Preview_*.png`; the separately labeled Blender review is not an installed-game screenshot.

Unity checks confirm the real widget selects this HD resource, renders at 1024px width with a 4096px source atlas, keeps all 667,342 source triangles, resolves the preview material and normalized weights, and produces finite geometry over sampled idle times. The original gameplay mesh remains the existing 12,000-triangle FBX and remains equippable/ride-ready. `PRESERVATION.json` verifies existing protected files, including every gameplay PE asset and runtime preview scripts; `SKIN_DATA_DIFF.txt` records the preview-path-only data change.

The user explicitly approved stopping the running Unity play test and later re-enabled Unity MCP when access was revoked. The test was stopped for the import. Authored scenes were not saved or replaced. No save-data/economy edit or APK rebuild was performed. Phone loading, memory and FPS were not benchmarked; the dense model is deliberately confined to the menu resource.

`References` contains the supplied source files. `Models/PE_NewerSource_Preview_v17.blend` is the final editable model with the cleaned atlas packed; the FBX and PNG are alongside it. `Backups` preserves the skin definition before the newer-source switch. Original gameplay backups remain in v14, which was fully rolled back. The old v16 resource/source additions are superseded and preserved outside Unity; do not reactivate the old v14/v16 workflows over this source.
