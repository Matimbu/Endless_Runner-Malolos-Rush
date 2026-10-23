# Singkaban female v04 — shorter neck and lower collar

21 October 2026. DON requested a shorter neck and lower collar after reviewing the linen v03 outfit. The head, hair and separate headwear were lowered together by 0.024 source metres (3.6 cm at Unity Scale Factor 1.5). Face shape and head size were preserved. Neck bind length was shortened from 0.050 to 0.026 source metres; the matching neck surface was adjusted and a smooth weighted bridge added where the tall collar previously concealed missing surface.

The collar top is now source Z 0.72581 instead of 0.761, lowering it by about 5.3 cm at Unity scale. Its height above its base was roughly halved. Linen blouse/skirt, brown shawl/overskirt, gold ribbons and light trim remain the v03 colors.

## Files

- Models/SK_Singkaban_F_v04.blend — editable source, rig and removable headwear.
- Models/SK_Singkaban_F_v04.fbx — outfit and shortened skeleton.
- Models/Headwear_Singkaban_v04.fbx — matching separate headpiece.
- Models/T_Singkaban_F_Linen.png — 1024 atlas.
- Paired FBX importer metas copied from Unity after the bind-pose correction.
- Previews/Singkaban_Neck_v04.png and Singkaban_Neck_Side_v04.png — checked Blender views.
- Previews/Unity_Run_Neck_v04.png — actual Run clip sampled in an isolated Unity Editor preview at 0.18s, after correcting avatar setup.

Unity prefab: Assets/MalolosRush/Art/Characters/Skins/Outfits/Female/Singkaban_v04/Player_Singkaban_F_NeckFix_Preview.prefab. Root scale 1, importer Scale Factor 1.5. Valid Humanoid avatar; zero missing headwear bone references. Headwear follows the character skeleton and remains separately toggleable.

## Import findings and reproduction

Copying the old humanDescription with an empty skeleton carried an incorrect cached Neck rotation into the new avatar. It caused a severe head flip during animation despite isHuman/isValid=True. Fixed only in v04 by explicitly populating humanDescription.skeleton from the new FBX's actual bind hierarchy (names/local position/local rotation/local scale), retaining the Humanoid mapping. The final Neck rotation is about (5.18,0,0), matching its FBX. The actual Run animation was sampled again and visually inspected after this correction. Preserve the delivered importer configuration; do not repeat the earlier empty-skeleton shortcut. Older preview versions were not changed.

The v03 Blender source retained an old packed orange image even though its exported PNG/render were linen. This builder explicitly loads v03's delivered linen PNG, assigns it to the outfit/headwear materials, and packs that fresh image. The final front/side renders were checked for the correct colors.

Source/shorten_neck.py reproduces the Blender work from v03. Backups/Singkaban_v03_before_neck_fix.blend preserves the previous model. Source/Report.json records the geometric adjustment. Outfit now 18,552 triangles, including the added neck surface; headwear remains 1,560 triangles. No face resculpt or body rescale.

## Scope and remaining work

Separate art preview only. Existing school-uniform FBX, skin data/catalog, prices/unlocks and active gameplay were not changed. No scenes saved or map/camera/fog edits. Full clip inspection, deep-slide shoe clipping, cuff/hair/hem seams, real motorcycle fitting and optimization remain open. One successful Run sample does not approve the entire animation set or gameplay. No commits or builds. Latest entry for Claude is this v04; retain older deliveries as history.
