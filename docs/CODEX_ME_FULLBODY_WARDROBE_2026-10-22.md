# ME full-body wardrobe handoff — 22 October 2026 (v03 current)

Supersedes CODEX_ME_PAGE_HANDOFF_2026-10-22.md's pending Q&A and model-free page, and the intermediate UI_ME_v02_codex_version.

## User decisions
Home navigation and screen title: ME.
Customization first: Character / Outfit / Hair tabs, stats below.
Item icons/tiles may use placeholders for now.
Try choices locally, then EQUIP to confirm.
Latest clarification: the whole 3D character must be visible and draggable through 360 degrees, like the supplied full-body wardrobe reference. The model-free interpretation was superseded by this explicit correction.
Do not commit or build. Preserve manual scene edits. Settings, Album and gameplay are outside this scope.

## Installed files
- Scripts/UI/MainMenuHome.cs: v01's PROFILE -> ME visible label remains. Original Profile object identity/handler retained.
- Scripts/UI/PlayerProfileScreen.cs: compact identity/summary, three category tabs, responsive large full-body dressing area on left, two placeholder item tiles stacked right, persistent Reset/Equip footer. Stats and Scores/Shop shortcuts remain in the scroll content below.
- Scripts/UI/ProfileCharacterPreview.cs: isolated cloned visual on layer 31 and transparent render target; relaxed standing arms; full-body framing from actual posed bounds; rotate without automatic spinning via drag or 45-degree turn buttons. Preview yaw survives category and draft changes. Flowers reflect the draft accessory and draft skin, not saved selection.
- No prefab, mesh, model rig, SkinCatalog, WardrobeSelection, HeadwearSelection, Settings/Album builder, route or gameplay code edits.
- The existing catalog and MainMenuManager still supply the visual prefabs and floral accessory. Source FBX and gameplay poses remain unchanged.

## Draft and equip behavior
Clicking an item changes only in-memory draft fields; summary and live 3D preview update.
Reset restores saved selections. Closing/back or leaving for Scores/Shop discards unconfirmed changes.
EQUIP validates ownership through SkinShop.TryEquip, uses the existing EquippedSkin / MalolosRush.FemaleOutfit / MalolosRush.Headwear storage, and commits the independent accessory through HeadwearSelection. No new save keys and no purchases.
Male currently has the school uniform and no supported head accessory; those tabs explain availability while preserving the remembered female draft.
The female outfit is retained across switching to male/back; changing outfit keeps the selected hair accessory.
Unsupported/locked selections cannot be equipped. Artwork is represented by explicit initial tiles M/F/U/S/FL, not invented new inventory.

## Preview safety
Clones, stage, camera and light are temporary DontSave objects outside the world route, with explicit cleanup on redraw/close and component destruction. Clone scripts, animators, collisions and dynamic bodies are disabled.
The imported female rig uses scale 100 on its renderer transform; its baked posed mesh already includes effective scale. Framing applies rotation/translation to baked bounds without multiplying that scale again. Original prefabs are untouched.
Stage instances are cleaned up in both Editor and runtime. No source scene was saved.
There is one 640-pixel-wide preview render target/camera; phone GPU cost has not been profiled.
Existing clothing/mesh polish limitations in the female wardrobe handoff remain; this is a UI preview improvement, not a mesh repair.

## Backups and versioned delivery
C:/Users/DON/Blender Projects/ChatGPT/UI_ME_v03_codex_version/Backups_20261022:
PlayerProfileScreen.cs before the full-body revision (v02), and ProfileCharacterPreview.cs before this work.
UI_ME_v02_codex_version/Backups_20261022 has v01 page and scene; UI_ME_v01_codex_version/Backups_20261022 has the original Home/Profile scripts and scene.
Current script copies and front/back/uniform-flower captures are in UI_ME_v03_codex_version. Do not wholesale restore over later edits.

## Verification
- Compilation completed; console query returned zero errors.
- v02 Edit-mode callbacks verified no draft writes, Reset, Equip, independent outfit/hair, remembered female outfit and close discards.
- Final v03 menu Play check used the actual MainMenuManager entry. Eight right-turn clicks completed a 360-degree rotation; synthetic horizontal drag changed yaw; category switch retained yaw; draft Uniform/Flowers changed the live model's PreviewSkinId / PreviewFlowers before saving; all three original save keys remained unchanged before EQUIP.
- Explicit EQUIP saved uniform + flowers; closing after trying None left flowers equipped, proving discard. Original three keys (including absent-key state) restored in finally after checks; equipped Skin_Singkaban_F_Test and coins 7244 restored.
- After a frame following close, Resources inventory found zero ME_PreviewStage objects.
- Actual Unity front/back and draft uniform+flowers renders visually inspected at 1080x2160; full-body short-phone renders inspected at 1080x1920. All show head and shoes; stats scroll below on shorter layouts. These are native Unity builder renders on a temporary canvas, not generated mockups.
- No physical-phone touch/FPS test, world playtest, build, commit or scene save. Last final change removed a clipped placeholder caption only; runtime behavior unchanged.

## Continue
Review the full-body layout with DON. Keep real model visible and 360 drag; replace placeholder icons separately when requested. Do not return to a portrait-only or model-free page. Preserve try-then-Equip semantics, independent choices and the existing Takbo art direction.
