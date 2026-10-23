# Malolos Rush characters

## Folder layout

Playable outfit art lives in `Assets/MalolosRush/Art/Characters/Skins/Outfits/<Male|Female>/`.
Each folder owns its model, color texture, material, visual prefab, portrait and riding profile. Subfolders such as Models, Textures and Animations are fine. Shared/default running animations currently live under `Male/Animations/`; both students reuse that controller. The Guard remains a separate non-selectable chaser under `Art/Characters/Guard/`.

- Male: `Skins/Outfits/Male/Player_SchoolBoy_RideReady.prefab`; active model `Models/School_Boy_Rounded_Humanoid.fbx`; controller `School_Boy.controller`; profile `Student_Riding.asset`; material `M_Default_M.mat` and texture `Textures/T_Default_M.png`. Shared motorcycle-demo originals remain in their original folders.
- Female: `Skins/Outfits/Female/Player_Default_F.prefab`; model `SK_Default_F.fbx`; profile `Default_F_Riding.asset`.
- Definitions: `Assets/MalolosRush/Data/Skins/`.
- **One ordered list:** `Data/Skins/SkinCatalog.asset`. MainMenuManager, PlayerSkinController and the live editor shop preview read it. The old hidden arrays are only compatibility fallbacks, empty in the main scenes. Do not add skins there.
- Blender/high-resolution source and failed generation files stay outside Assets. The old WIP package is archived with metadata under `C:/Users/DON/Blender Projects/ChatGPT/Skin_FutureProofing_v01_codex_version/ArtSource/FemaleStudent/`. The failed cube is preserved, not a usable character.

## Add a new skin

1. Back up the current scene/prefab. Ask DON before moving or deleting existing assets. Use Unity AssetDatabase moves for imported art, preserving GUIDs and metas.
2. Create the outfit's gender folder above. Import a grounded, forward-facing FBX with Mixamo bone names, a Humanoid avatar, about 10k triangles, one material and a 1024 color texture. Match the current player height, about **1.461 m**. Normalize source/import units before building the prefab; new prefab roots should be scale 1. Female now uses importer Scale Factor 1.5 with a root of 1. The existing male visual still uses its historical 1.5 scale; measure world height rather than copying that number blindly.
3. Check Configure Avatar, assign a URP material, and turn Apply Root Motion off. Create a visual-only prefab with no player controller, collider or Rigidbody. Keep game physics on the existing Player.
4. Add RiderSkinBinding to the visual root, auto-map and Bake. Give the skin its own RideFitProfile, then check hands, feet, all riding poses and return-to-run. Do not assume solver contact error proves clothing or fingers look right.
5. Create a SkinDefinition in Data/Skins with a stable unique skinId, name, DON-approved description, portrait sprite (import max 512), visual prefab and riding profile. Leave animatorController empty to share the catalog/player controller, or provide a compatible override. DON owns prices and unlock/default-ownership behavior; do not change those rules during art work.
6. **Add the definition once to SkinCatalog.asset**, at the desired shop position. No scene list edits are needed. Keep its defaultAnimatorController aligned with the player's runningController.
7. Run **Malolos Rush > Skins > Validate Catalog and Animators**. Fix null/missing catalog entries, duplicate IDs, bad Humanoid avatars, missing Trigger parameters or unused triggers. Existing Jeepney/Katipunero/Kalesa placeholders currently report missing visuals; they are not playable models yet.
8. Run the optional **Run Play Mode Smoke Check** for the two base students. For a new skin, also test that skin explicitly: Run, Jump, Slide, Caught, Restart, physical guard catch, physical motorcycle pickup, riding and return-to-run. This check never runs automatically during ordinary play and restores the test's high-score/coin writes; it does not buy or persistently equip skins.
9. Inspect clothing/hair through the whole animations and a full route at the final size. Save real gameplay captures, report remaining clipping, and write a short handoff. A green avatar or a single sampled pose does not approve the art.

## Animator contract

| Trigger | Expected state / behavior |
| --- | --- |
| none | Run loops by default |
| Jump | Jump, then returns to Run; movement is handled by PlayerController |
| Slide | Slide, then returns to Run; the player controls slide duration and collider |
| Caught | Fall and hold for the guard/game-over sequence |
| Restart | Return from Caught to Run |

Keep Apply Root Motion off. The existing delayed game-over and SceneLoader handle timing and scene switching; skin changes must preserve those systems. The Guard has its own controller and is not subject to the playable-skin trigger contract.

## Current limits

The female remains a playable art preview: skirt leg poke-through and sleeve/hair deformation in stronger poses still need work. The targeted trigger, pickup and catch checks are not a full-route or device art approval. Do not move landmarks or change camera/fog settings while fixing skins. No commits or builds without DON's instruction.
