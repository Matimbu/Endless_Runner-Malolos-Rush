# Female Student game installation — 21 October 2026

Installed as a playable preview. Shop > Runners > Female Student: unlock for 0 coins, then equip. Existing selected-skin preference was not changed by the test.

New assets:
- Assets/MalolosRush/Art/Characters/Skins/Outfits/Default/Female/: FBX, 1024 color texture, URP material, female face portrait, Player_Default_F.prefab, Default_F_Riding.asset.
- Assets/MalolosRush/Data/Skins/Skin_Student_Female.asset. Stable skinId Skin_Student_Female. price=0; ownedByDefault=false so the existing shop does not mark both base characters equipped when no saved selection exists. Use its ordinary free purchase/equip flow.
- FBX Humanoid avatar valid, baked RiderSkinBinding, +Z forward. Prefab root scale 1.5 matches GamePlay's original initialSkin scale. Model source remains unchanged at its original source height. Copied Student riding profile; auto fitting adjusts riding size.
- GamePlay PlayerSkinController.availableSkins and MainMenu MainMenuManager.allSkins each gained one reference. Compared saved scenes to backups: exactly one added line in each. Original incidental scrollbar serialization changes were restored. No runtime scripts or other pages edited.

Validation:
- Actual Play Mode PlayerSkinController.TryApplySkin returned true without error. Screenshot UnityChecks/GamePlay_Female.png is before final 1.5x root size correction; do not present it as the final-size screenshot.
- Sampled 45% of Run, Jump, Slide, Caught through Unity Humanoid playable graph. UnityChecks/*_Baked.png are frozen mesh editor previews, not runtime screenshots. Earlier unsuffixed and initially blank preview captures were superseded.
- Motorcycle solver entered successfully, palm/sole maximum contact residual 0.0000002801m in the isolated existing bike rig. Motorcycle_Baked.png shows actual fitted geometry. This measures solver contacts, not perfect fingers or garment fit.
- Known remaining defects: a small leg poke-through on run; skirt, sleeve/shoulder, and hair/clothing deformation during jump/slide/caught. Do not mark the skin production approved or clipping-free. Hand pose and all phases of motorcycle animation need fuller visual review.
- Runtime equip check was before changing ownedByDefault to false; this deliberately makes the menu require its 0-coin unlock before equip. No coins charged.
- No full route playthrough/device test, commits or builds. Play Mode exited.

Backups: Backups/GameInstall_20261021_150648 contains original MainMenu/GamePlay scenes and metas. Backups/Player_Default_F_before_scale.prefab preserves initial newly created prefab. Original Tripo source, prior Blender versions and manual scene placements preserved.

Source model: Models/SK_Default_F_ClothingFix03Rig.blend / .fbx and Source/rig_clothing_fix03.py. Preserve face and UVs when polishing. The later profile arms-crossed pose, rotation and cosmetics system are still pending.
