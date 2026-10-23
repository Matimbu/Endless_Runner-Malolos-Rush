# Skins future-proofing: tasks for Codex (21 October 2026)

Follow-up to `CODEX_FEMALE_STUDENT_INSTALL_2026-10-21.md`. Read `docs/NEXT_SESSION.md` and the project rules in `CLAUDE.md` first.

**Out of scope:** the 0-coin unlock and `ownedByDefault` behaviour. DON handles that himself, so don't change it.

Before deleting or moving anything, list what you will touch and wait for DON's OK. No commits.

## 1. One skin list instead of two
Right now each skin has to be added in two places:
- `GamePlay.unity` → `PlayerSkinController.availableSkins`
- `MainMenu.unity` → `MainMenuManager.allSkins`

If a skin is added to only one list, the shop and the game disagree.

**Do:** create one `SkinCatalog` ScriptableObject (for example `Assets/MalolosRush/Data/Skins/SkinCatalog.asset`) that holds the list. Point both components at it. Keep the order the lists have now. Add an editor check (menu item or `OnValidate`) that reports any `SkinDefinition` in `Data/Skins/` that is missing from the catalog, and any duplicate `skinId`.
**Done when:** a new skin needs exactly one edit. Both scenes still load every current skin, and you've confirmed it in Play Mode.

## 2. One folder layout for every character
- Boy: `Art/Characters/School_Boy/`
- Girl: `Art/Characters/Skins/Outfits/Default/Female/`

**Do:** propose one layout (for example `Art/Characters/Skins/<SkinName>/` holding the FBX, texture, material, prefab, portrait and riding profile), then move files with Unity's AssetDatabase so GUIDs stay intact. Never move files in the file system directly.
**Done when:** both characters follow the same layout, nothing in either scene is missing, and the team README (`Art/Characters/README.md`) explains the layout plus a step-by-step "add a new skin" checklist.

## 3. Move work files out of `Assets/`
`Skins/WorkInProgress/` holds an old FBX copy, generation reference images and `FailedGeneration_Cube_NotCharacter.prefab`. They get imported for no reason.

**Do:** check that nothing references them, then move them to a folder outside `Assets/` (for example `ArtSource/FemaleStudent/`, next to the Blender sources). Ask DON before deleting the failed cube prefab.

## 4. Real height instead of root scale 1.5
The girl's prefab root is scaled to 1.5, while the FBX keeps its original height. Colliders, the guard's catch distance, camera framing and the bike fit can all react differently from the boy.

**Do:** set the scale in the FBX import settings (or re-export from Blender) so the prefab root is 1.0 and her height matches the boy's. Re-run the bike fit afterwards.
**Done when:** root scale is 1, her height is within a few cm of the boy's, and a guard catch plus a bike pickup look the same for both skins in Play Mode.

## 5. Same Animator triggers for every skin
`animatorController` is empty on both skins, so they share the player's controller. That's fine as long as every rig responds to the same triggers (`Jump`, `Slide`, `Caught`, `Restart`).

**Do:** add an editor check that every skin's prefab has a Humanoid avatar and responds to those triggers, and that warns when one doesn't. Add the Slide trigger to the README's trigger table if it's real.

## 6. Small cleanups
- Change the Portrait PNG's import max size to 512 (it's 964 KB now).
- Give her a description in the same style as the boy's (ask DON for the wording).

## 7. Back-item slot (sling bags, backpacks and so on)
A cosmetic slot separate from skins. One bag should fit every character.

**Do:**
- Add a `BackItemDefinition` ScriptableObject with: `itemId`, `displayName`, `price`, `icon`, `prefab`, `hideOnMotorcycle` (default true) and an optional riding offset.
- Keep all back items in one shared catalog, the same pattern as task 1. Never keep a list per scene.
- Add a runtime attach script: find the Humanoid `UpperChest` bone (fall back to `Chest`) with `Animator.GetBoneTransform` and parent the item prefab there. Re-attach whenever the skin changes (`SkinShop.EquippedChanged`).
- Store per-skin fit (position, rotation and scale offset) on the skin side, for example a small list on `SkinDefinition` or a separate fit asset, because the boy's and girl's shoulders differ.
- Save the equipped back item separately from the equipped skin, with its own PlayerPrefs key and owned keys in the same style as `SkinShop`. "None" is a valid choice.
- The item must be stiff or swing lightly from a simple script. Don't use cloth simulation.
- Hide the item or move it to its riding offset during the motorcycle power-up.

**First test item:** one simple canvas sling bag. Use placeholder art if needed, and use fictional brand names only.

**Done when:** the sling bag fits both the boy and the girl in Play Mode during Run, Jump, Slide, Caught and the bike, with no obvious clipping. Switching skins keeps the bag. Unequipping removes it. Add an "add a new back item" section to the README checklist.

**Not in this task:** shop UI design. Add only the minimum needed to test equipping, and ask DON before building any shop page.

**Later ideas (don't build yet):** bayong, market basket, delivery box bag, a tube with a rolled Constitution scroll, a bolo in a scabbard, a small Katipunan flag, a parol, a back umbrella, a pet chick basket. Wings or capes would need swing animation, so they're out of scope for now.

## 8. Swappable shoe meshes (with clipping debug)
Shoes are a cosmetic slot like back items, but they are **skinned meshes**, not stiff props, because they have to bend with the foot. Cosmetic only, no stat boosts. Fictional brand names and logos only: no Jordans, Nike or other real brands.

**Do:**
- **Split the feet:** in Blender, separate each body's current shoes into their own mesh, or hide the foot area under the new shoe, for the boy and the girl. Keep the original FBX files as backups. Keep the face and UVs untouched.
- **One shoe, one fit per body:** skin each shoe to the same Humanoid bones (`LeftFoot`/`RightFoot`, `LeftToes`/`RightToes`, plus the lower leg for the collar). Bind it to the character's existing skeleton at runtime by matching bone names, so there is no second Animator.
- Add a `ShoeDefinition` ScriptableObject (id, name, price, icon, one mesh per body type) in one shared catalog, the same pattern as tasks 1 and 7. Save the equipped pair separately from skin and back item, with "Default" as the fallback.
- **The trouser and skirt hem must cover the shoe collar:** either hide the shoe's top edge under the hem or shrink the collar slightly.

**Clipping debug (do this before calling any shoe finished):**
- **Shoe under the road:** compare the lowest point of the soles with the road surface during Run, Jump landing, Slide and Caught. Find out whether it's the mesh (a thicker sole than the original), the root height or the collider. Fix it at the root cause: match the new sole thickness to the old one, or raise the visual root by the difference. Don't hide it by lowering the road or moving the camera.
- Add an editor debug toggle that draws a line at road height and marks frames where a sole goes more than about 1 cm below it, so it can be checked on every animation quickly.
- Check the shoe against the trousers and skirt hem, the other leg on crossover frames, and the bike footrest and pedal in every bike phase.
- Take real Play Mode screenshots of each phase for the boy and the girl, at final size.

**First test pair:** one fictional high-top sneaker in a bold colourway.

**Game feel (small, optional, after the mesh works):** a per-shoe footstep sound (squeak), a landing puff, and an optional trail colour.

**Done when:** the test pair swaps on and off on both bodies, switching skins keeps the shoes, no sole sinks under the road in any phase, no visible poke-through in normal gameplay view, and the README gets an "add a new shoe" checklist.

## Still open from the install (art, not structure)
These weren't fixed and still need a visual pass: leg poke-through on run; skirt, sleeve and hair warping on jump, slide and caught; hands and every phase of the bike animation. Do a full route playthrough with real Play Mode screenshots at final size before calling the skin approved.

## Rules
- Use AssetDatabase moves only, and keep backups of scenes before saving.
- Don't touch other screens, runtime gameplay code beyond what a task needs, the Cathedral, `09_Cement_Mixer` or the Robinzons logo.
- Write a short handoff doc when you finish: what changed, what you checked, what's still open.
