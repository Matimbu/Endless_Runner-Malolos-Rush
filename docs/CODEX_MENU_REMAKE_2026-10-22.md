# Menu remake v01 — 22 October 2026

Installed directly in Unity following DON's approval of the three supplied Home, profile and classroom references. Latest correction: the Home ME button is text only, with a centered ME label and no icon or portrait. This preference takes precedence over the illustrated reference.

## Changes

- Home retains the school and seated group. Reworked currency/score pills, side controls, bottom button spacing and mission badge. Existing navigation handlers remain. ME contains text only; Missions and Shop retain icons.
- ME uses a warm school-desk background, paper photo/name card, EDIT NAME, Personal Best, coins and actual unlocked relic icons. CUSTOMIZE YOUR RUNNER opens the separate dressing page. The profile photo is a rendered model portrait, not the interactive preview.
- Customize uses a classroom backdrop, left Runner/Outfit/Hair tabs, full-body model, rotation controls, bottom choice tray and separate Reset/Equip footer. Placeholder item symbols remain as requested. Draft choices still require explicit EQUIP; Back discards drafts.
- Existing name validation and saved-name behavior retained. Profile no longer requires the old initial badge when refreshing a saved name. Relic count uses the configured relic list and actual unlock keys.

Installed scripts: Assets/MalolosRush/Scripts/UI/MainMenuHome.cs, PlayerProfileScreen.cs, WardrobeScreen.cs, MenuPresentation.cs and MenuPresentationArt.cs. Art/config: Assets/MalolosRush/UI/Resources/MenuRefresh_v01. MenuScreen and ProfileCharacterPreview retain the prior v05 implementation. No models, rigs, gameplay, catalogs or scene files changed in this pass.

Backups_20261022 contains the pre-remake source/scene and the Home version immediately before removing its ME portrait. The portrait PNGs remain available as resources but are unused by the Home button.

## Verification

Unity compiled successfully. Home native render inspected at 1080x2160; Profile and Customize rendered at 1080x1920 and 1080x2160, with 1920 images visually reviewed. Home Profile button hierarchy contains surfaces and its ME text, no icon/portrait child.

Isolated Editor callback checks passed: edit-name prefill, blank rejection, 12-character clamp, Cancel preserving name and restoring background buttons; ME opens Customize; trying another runner leaves equipped save untouched; full rotation through four quarter turns wraps correctly; Reset and Back return to ME. Name, coins, equipment, hair and remembered outfit remained unchanged. Zero temporary preview stages after cleanup.

An initial QA assertion incorrectly expected an unbounded 360 yaw; the existing preview intentionally wraps yaw to 0–360. Corrected the assertion and reran successfully; no product change was required. No new physical phone/keyboard, Play-mode or purchase/Equip persistence tests this pass; prior v05/v06 handoffs cover existing behavior. Existing clothing fit limitations remain visible. No scene save, commit or build.

## Image generation record

Tool: built-in image_gen / imagegen skill. Mode: generate (new images, no reference-image editing), opaque backgrounds. No UI/text was baked into these backgrounds. Model photos/portraits were rendered from existing Unity models, not generated.

ME_Desk_Background.png prompt: Portrait 9:16 game UI background, top-down warm Philippine school desk flat-lay. Navy notebook or mat across the uncluttered center, honey-colored wood edges, cream paper, tape and a pen restricted to the perimeter, gentle leaf shadows. Rounded stylized miniature 3D game art, warm afternoon light, rich navy and gold, softened edges. Keep the central 85 percent quiet and dark enough behind cream UI cards. No people, characters, writing, UI, buttons, numbers, text, logos or watermarks.

Customize_Classroom_Background.png prompt: Portrait 9:16 Philippine school classroom game background, eye-height front view. Warm afternoon light from tall windows on the left, blue chairs and wood desks near the outer edges, chalkboard on rear wall, warm tile floor. Leave the central 65 percent empty from head height to the floor for a separate full-body 3D character. Rounded stylized miniature 3D game rendering, smooth softened forms, navy blue and golden light, slightly softened environmental detail. No people, characters, UI, buttons, writing, words, text, school logos or watermarks.

These record the generation specifications; the original generated PNGs were copied without image edits. Captures home_after.png, me_profile_1920/2160.png and customize_1920/2160.png show actual Unity UI.
