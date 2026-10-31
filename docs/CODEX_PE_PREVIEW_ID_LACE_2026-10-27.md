# PE preview ID lace — 27 October 2026

Installed through Unity MCP after DON requested that the ID lace sit in front of the shirt lettering and read **STI SENIOR HIGH SCHOOL**. The two supplied photo examples are preserved in `References`.

The preview now has continuous navy ribbons with gold-yellow lettering along both sides. They follow the collar, hang in front of the shirt print and curve back to the original ID fastener. The ribbons have rounded cross-sections and 1.8 mm thickness. Their surface is a separate 4096 × 256 exact-typeset texture, with opposite reading directions along the two sides of the loop.

The approved v18 body, face, wider shoulders, shirt lettering, original ID and backpack were retained. The Blender build asserts that all pre-existing body vertex positions and UVs are unchanged. The new ribbons are chest-weighted overlay geometry; the old source lace remains underneath. Added geometry is 2,584 triangles, bringing the complete menu preview to 669,926 triangles and two materials. Gameplay remains the original 12,000-triangle PE outfit.

## Files

- Editable model: `Models/PE_Preview_Lanyard_v19.blend`, with packed textures.
- Export: `Models/PE_Preview_Lanyard_v19.fbx`.
- Lace texture: `Models/PE_Lanyard_STI_v19.png`.
- Actual Unity close-ups: `Previews/PE_Detail_000.png`, `PE_Detail_035.png`, `PE_Detail_180.png`.
- Full-body Unity renders: `Previews/PE_Preview_*.png`.
- Source workflow: `Source/prepare.py`, `Source/build_lanyard.py`, `Source/prepare_unity.py`, `Source/install_draft.py`, then the saved Unity MCP build/capture/activation requests.

Active Unity resource is `Assets/MalolosRush/Art/Characters/Skins/Resources/PEPreview_Source_v19/Preview_PE_Source_v19.prefab`. The authoring FBX is under `Assets/MalolosRush/Art/Characters/Skins/PreviewSources/PE_Source_v19`. The manual builder is `Assets/MalolosRush/Editor/PEPreviewSourceV19.cs`. `SK_Street_M.asset` selects the v19 preview resource; its gameplay prefab and other fields are retained. Prior preview versions remain available for rollback.

## Verification

`Checks/BUILD.json` verifies unchanged body vertices/UVs and ribbon attachment depth. `Checks/VALIDATION.txt` records passing checks of the actual menu widget, retained 11.5% shoulder-width increase, body topology, both materials and textures, normalized skin weights, five idle samples, gameplay/ride readiness and preserved open scene state. Front, angled and side Unity renders were visually inspected to verify readable wording and layering over the shirt print. `Checks/PRESERVATION.json` and `SKIN_DATA_DIFF.txt` record file-level preservation.

A running play test was stopped under DON's earlier authorization for finishing preview imports. No authored scene was saved by this workflow, no game save/economy edit was made, and no APK or device-performance benchmark was produced. The inherited v18 source-renderer limitations remain documented in its README; the delivered screenshots are from the actual Unity renderer.
