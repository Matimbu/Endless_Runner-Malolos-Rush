# PE preview detail and shoulder repair — 27 October 2026

Installed through Unity MCP after DON requested repair of the broken PE preview details and slightly wider shoulders. Uses the same newer Sports Student Mascot source ZIP as v17. Only the PE menu preview resource selection was changed in existing skin data; gameplay still uses the original 12,000-triangle PE model.

## Result

- Shoulder joint spacing is 11.5% wider, with the matching upper-body mesh and preview bind rig adjusted together. Each shoulder is 25 mm farther out and 5 mm higher in the 1.9 m authoring model.
- The shirt front follows a continuous curved fabric surface, removing the previous abrupt printed-area ridge. The actual ID card and lanyard are protected separately from the surrounding fabric.
- Chest/sleeve weights transition continuously, and color-based discontinuities at the shoulder straps were removed.
- The newer source face, original UV layout, complete outfit topology and 4096px lettering atlas are retained. This is a focused surface/rig repair, not a rebuilt character. Small source-model texture irregularities remain around accessory edges.

The final authoring model is `Models/PE_Preview_Detail_Shoulders_v18.blend`, with packed color texture. Matching FBX and color PNG are alongside it. Final reproducible geometry workflow: `Source/build.py`, then `Source/fit_fabric.py`. `smooth_fabric.py` and `inspect_patch.py` are exploratory scripts, not part of the final build; the general smoothing experiment was rejected because it distorted the print.

## Unity integration

Project: `C:/Users/DON/Endless_Runner`.

- Active resource: `Assets/MalolosRush/Art/Characters/Skins/Resources/PEPreview_Source_v18/Preview_PE_Source_v18.prefab`.
- Authoring FBX: `Assets/MalolosRush/Art/Characters/Skins/PreviewSources/PE_Source_v18/PE_Preview_Detail_Shoulders_v18.fbx`.
- Manual builder: `Assets/MalolosRush/Editor/PEPreviewSourceV18.cs`.
- Existing data change: `Assets/MalolosRush/Data/Skins/SK_Street_M.asset`, `previewResourcePath` selects v18. Original `visualPrefab`, unlock and riding fields are preserved.
- v17 remains available as the previous preview/rollback version. Do not rerun its activation helper over this version.

## Verification

`Checks/VALIDATION.txt` records successful checks of the actual menu widget, 11.5% wider shoulder spacing, 667,342-triangle HD mesh, 4096px texture, 1024px render target, normalized weights, finite geometry at five idle samples, original gameplay prefab/model and ride readiness, and preserved open scene state. `Checks/PRESERVATION.json` and `SKIN_DATA_DIFF.txt` record file-level preservation.

Of 377 protected files, 376 match the baseline, including all 12 PE gameplay files and the shared preview scripts. `Assets/Scenes/GamePlay.unity` changed on disk during the wider task interval; this workflow did not save that scene and has preserved its current contents. It was not reverted or counted as unchanged.

Actual Unity full-body renders at six angles are `Previews/PE_Preview_*.png`. `Previews/PE_Detail_*.png` are the real close-up widget at three angles sampled during the idle, not a separate illustrative render. These are the validated production-renderer results.

The optional Blender Cycles review showed black shading artifacts on the source's flattened embossed relief, unlike the verified Unity URP preview. Its render and posed review file are retained under `Backups/Blender_Raytrace_Diagnostic`; they are not presentation deliverables. The neutral editable source and export are intended for the current Unity preview material/rendering setup. A separate retopology pass would be needed before claiming compatibility with ray-traced renderers.

No authored scene was saved or replaced, no economy/save-data edits were made, and no APK or target-device performance benchmark was produced. The old skin definition and draft iterations are preserved under `Backups`.
