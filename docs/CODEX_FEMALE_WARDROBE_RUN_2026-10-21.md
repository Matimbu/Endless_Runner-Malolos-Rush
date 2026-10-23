# Codex handoff: female wardrobe, skirt and run (21 Oct 2026)

Scope: Profile customization and both female gameplay visuals. Do not overwrite the user's manual scene edits, loading/fog fixes, coin/unlock work, or Settings/Album. No commit or build was made.

## Installed changes
- Profile now has independent Character (Male/Female), Outfit (School Uniform/Singkaban) and Hair accessory (None/Flowers) choices. The female outfit is remembered when switching to male and back. WardrobeSelection calls SkinShop.TryEquip, so existing ownership, coins and gameplay equipped-skin storage remain authoritative.
- The Profile character preview now frames the full body, rotates, and puts the raw T-pose arms into a relaxed standing pose. This is a preview-only pose; the source rig/FBX is unchanged.
- School uniform uses Player_Default_F_SkirtFix_v05.prefab through Skin_Student_Female.asset. It adds a navy skirt shell attached to hips plus SkirtRunPoseLimiter, which shortens the thigh swing only in Run to stop the visible leg poke. The original prefab and mesh remain.
- Both female prefabs have FemaleRunPose: a subtler upright torso and small hip sway during Run. Singkaban also uses a shorter stride. Run-only guard leaves Jump, Slide, Caught and bike poses alone. Uniform keeps its stricter SkirtRunPoseLimiter (.20); its FemaleRunPose thigh factor is 1.
- The uniform skirt material is matte (.08 smoothness), closer to cloth.
- The user supplied Meshy_AI_Airport_Staff_Member_1021143025_texture.fbx as a clothing silhouette reference. It is a single dense unrigged mesh (~118k vertices), so it was not installed or used to replace the game rig.

## Verification
- Unity compilation: no errors; 3 pre-existing warnings.
- Play-mode Profile hierarchy: Character, Outfit and Hair accessory controls present.
- Clicked Male -> Female -> Singkaban -> Uniform in Play mode. Equipped ID updated each time; coins stayed 7244 throughout.
- Gameplay loaded with the uniform female visual and both run components active. Gameplay auto-ended at a catch before a clean live running screenshot. The run-only pose and skirt need a human visual pass during an uninterrupted run, especially side and rear angles; bike pickup/catch should also be rechecked after any further mesh edits.
- T-pose comparison and Profile screenshot: C:/Users/DON/Blender Projects/ChatGPT/SkirtClip_v01_codex_version/tpose_current.png and profile_wardrobe_play.png.
- Raw Singkaban FBX still has oversized round sleeves in a T-pose; the Profile standing pose improves presentation, but a topology/weight-paint pass is still open if the user wants the underlying model changed.

## Backups and files
Backups: C:/Users/DON/Blender Projects/ChatGPT/backups/wardrobe_skirt_2026-10-21 (Profile scripts, original uniform prefab/skin assets, and Singkaban test prefab). Versioned skirt assets: Assets/MalolosRush/Art/Characters/Skins/Outfits/Female/SkirtFix_v05. The experimental SK_Default_F_NoLegPoke_v05.asset is unused and should not be attached; it disconnected the calves in a test. Preserve it until cleanup is approved. Core code: Scripts/WardrobeSelection.cs, Scripts/UI/PlayerProfileScreen.cs, Scripts/UI/ProfileCharacterPreview.cs, Scripts/MainMenuManager.cs, Art/Characters/Skins/Outfits/Female/FemaleRunPose.cs.
