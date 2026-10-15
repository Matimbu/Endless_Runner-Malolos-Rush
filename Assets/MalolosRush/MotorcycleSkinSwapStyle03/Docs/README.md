# Malolos Rush — motorcycle rider skin swap, Codex version

Delivered 14 October 2026. This is the reusable replacement for the earlier fixed riding pose in `Motorcycle_Rider_codex_version`. It preserves the current rounded School Boy, his face, uniform, backpack, texture and original skeleton. The new side references guide the **pose**, not a change back to angular art.

## Open first

- `Delivery/Malolos_Motorcycle_SkinSwap_Rig_URP.unitypackage`: Unity URP package.
- `Delivery/AutoFit_Side.png`, `AutoFit_Front.png`, `AutoFit_Rear.png`: actual fitted geometry rendered in Blender from Unity's skinning matrices. These are not screenshots of the running game.
- `Delivery/Motorcycle_Rider_SkinSwap_Source.zip`: editable bike, character source copy, textures, runtime/editor scripts, references and this guide.
- `QUICK_START.md`: short setup and API examples.
- `Delivery/Unity_Validation.txt` and `PlayMode_Validation.txt`: verification results.

The live character and earlier motorcycle deliveries remain unchanged. Backups are in `Backup/`. This work does not edit the Unity game project or install a new gameplay effect.

## What changed

The hips sit toward the middle of the saddle. Thighs are almost horizontal, knees forward, shins slope back, and shoes stay level. Elbows bend instead of stretching the arms straight. Palm targets follow the grips; shoe contacts follow the tops of the pegs. Sole support is toward the inner third of each shoe, which places the boots farther outside the engine housing.

Only this bike variant sweeps the bars, grips, levers and mirrors **168 mm backward** to make the reference pose reachable. The wheels, main body and frame keep their previous design. The full bike remains 2 m long and 7,124 triangles: body 4,748; front/rear wheels 1,188 each. The preserved School Boy is 21,318 triangles. No new character mesh, texture redesign or bind-skeleton replacement was introduced.

The default profile normalizes the thigh-plus-shin chain to 0.74 bike-local metres. Its preferred torso lean is 24°, with automatic adjustment up to 36° for reachable arms. The supplied character resolves to **28°**. The pelvis target is Unity local `(0, 0.95, -0.30)`. The rig faces Unity +Z and assumes positive uniform scale.

## Preparing and swapping skins

Each visual skin gets one `RiderSkinBinding` and one fit profile. Prepare it once in the Editor, then reuse it. No repeated manual posing or mesh reading is required during riding.

1. Import the package into a Unity URP project. Its assets live under `Assets/MalolosRush/MotorcycleSkinSwapStyle03`.
2. Use `Motorcycle_Empty_SkinSwap_Rig.prefab` for integration. `SchoolBoy_AutoFit_Riding_Demo.prefab` is a standalone automatic-start preview; it is not the game player prefab.
3. Select the bike. In its Inspector, assign a **visual-only** skin prefab to **Next skin visual prefab** and click **Prepare skin copy**. This creates a separate prefab under `Assets/MalolosRush/RidingSkins`; it does not overwrite your source.
4. Assign `SchoolBoy_Default.asset` initially. Duplicate that profile for a skin that needs different size, hand, shoe or torso corrections.
5. Click **Swap to prepared skin** to inspect the fit. Adjust the profile or the scene target handles if necessary. Click **Restore skin** before saving a prefab or closing a preview.

Humanoid avatars map through Unity's human bones. Mixamo names map automatically too, including namespace prefixes. An unfamiliar skeleton needs manual bone assignment before baking. Use **Auto-map and bake this skin** after a new mesh, shoe shape, hand shape, skeleton or bind-pose change. A simple recolour of identical geometry can reuse its prepared binding.

The selected visual prefab must contain its skinned mesh, skeleton and Animator, without the player collider or Rigidbody. The existing player root remains responsible for movement and collisions. A valid Animator controller is preserved; the rig temporarily disables the Animator while IK holds the riding pose.

For the current player visual, use `AttachSkin(binding, profile)`. For a prepared prefab selected from the skin shop, use `SwapSkin(prefab, profile)`. Set **Return Mount** to the normal player visual parent, outside the bike. A successfully swapped skin returns there when riding ends, so hiding the motorcycle does not hide the player. Existing externally attached visuals infer their original parent. Old visuals are hidden after a successful change; an invalid candidate leaves the current rider intact.

Call `ExitRide()` before hiding/removing the motorcycle. Update your existing skin manager's active visual/Animator reference from `rig.skin` after a successful swap. The game still needs to connect these calls to its motorcycle effect start/end and selected-skin events; this delivery does not replace your player controller, timer or skin shop.

## Fit controls and runtime behaviour

`RideFitProfile` controls size, preferred/max lean, pelvis placement, palm/sole contact offsets, hand/foot orientation and finger curl. Palm/sole corrections use bike-local metres **along the bone's local axes**, rather than the FBX's centimetre units. Profiles let different shoes or body proportions share the same bike targets.

`BikeRiderRig` uses analytic two-bone IK for arms and legs, a cached bind pose and cached surface contacts. The hands orient to the grips; available finger joints curl around them. The current School Boy has limited finger bones, so this is a stylized grip rather than individually articulated fingers. `RiderVisualLean` tilts the bike and rider together. `MotorcycleWheelMotion` follows world displacement or accepts distance from a scrolling-world controller. Neither component drives the player.

Targets and the rider are children of the same lean visual. Entering suspends the skin's Animator; exiting restores the saved parent, local transforms, bone pose and Animator enabled state. The controller reference is not replaced. This does not promise restoration of every Animator state time or externally changed parameter.

Baking happens in Edit mode. Model Read/Write is disabled in the delivered runtime imports. The package needs the normal Unity Animation module and URP; it does not need the Animation Rigging package. `ApplyPoseNow()` reuses cached pose arrays during normal riding. Re-fitting and skin preparation are occasional operations.

## Evidence and limits

Verified in Unity **6000.3.21f1**: saved default profile, arm/sole contacts, exit restoration, skin root scales 0.85/1.2, whole-bike scales 0.8/1.3, invalid candidate recovery, two successive swaps and Humanoid mapping on a duplicate of the same School Boy source. A synthetic +12% upper-arm / −6% thigh-length variant also passed. This is not a second real skin.

The final 18-frame Play Mode check passed automatic start, moving/turning/leaning, two live swaps, invalid swap, unchanged root collider, Animator restoration, selected-skin return parent, hiding the bike without hiding the player, and restarting. Maximum measured **virtual palm/sole target error was 0.003 mm**. That measures IK contact alignment; it is not a whole-mesh collision or clothing simulation test.

Only the supplied School Boy has been visually reviewed. Future skins may need their own profile or manual bone mapping. Extreme proportions, unusual rest poses, nonuniform/mirrored scale, extra backpacks and different finger rigs require review. No phone FPS or full-game integration benchmark is claimed. Validate the selected skin from the runner camera in your actual Unity lighting.

## Editable files and rebuilding

`Models/School_Boy.fbx` is a copy of the current rounded character source. Its 2048px texture is in `Textures/`. The bike uses the existing 128px palette and metallic/smoothness mask.

`Assets/Motorcycle_Ride/Motorcycle_Ride.blend` contains the full-size bike with separate body/wheels, also exported as GLB and three FBXs. `Models/Motorcycle_SweptBars_Editable.blend` preserves individual bike pieces at the original pickup scale for modelling. `Models/AutoFit_Unity_Snapshot.blend` is a **static pose review**, with packed textures; it is not a replacement rig or an animation file. The runtime rider remains skinned in Unity.

`source/` contains runtime code, Editor preparation tools, the bike export script, package builder, smoke check and Blender render script. `prepare_unity.py` stages FBX/PNG assets and scripts into the included `UnityProject`. `BuildSkinSwap.Run` rebuilds and validates; `RunSkinSwapSmoke.Run` executes the Play Mode check; `BuildSkinSwap.ExportFinal` removes build-only duplicate test assets and exports the clean package. Builder and smoke scripts stay outside the exported package.

## User correction patterns — handoff for Claude Code and Codex

- Preserve an approved object's identity, face, costume, colours and material feel. Placement corrections do not authorize a new design.
- Read side references and the red joint lines literally: hips on the saddle, knees forward, shins back, flat shoes on pegs, bent elbows and hands at the grips. Check front, side and rear; numbers alone do not prove a good pose.
- Make riding reusable across skins: prepare/bake each skin once, use per-skin profiles, retain the existing player root and controller.
- The current art direction is rounded stylized miniature. Angular reference illustrations communicate pose only unless the user explicitly changes the style.
- Keep changes scoped. The earlier HAGONOY correction meant move the existing red sign, then enlarge it a little; it did not mean turn it white or replace its font.
- Use actual references for recognizable shapes. Make original game branding where requested, and preserve the approved fictional branding in later revisions.
- Back up before edits; write a separate version; show actual rendered geometry; record what was tested and what still needs game integration.

Read the shared `ART_DIRECTION.md` and `Art_Direction/Rounded_Style03/Rounded_Style03_Concept.png` before further art edits. Later explicit user instructions take precedence.
