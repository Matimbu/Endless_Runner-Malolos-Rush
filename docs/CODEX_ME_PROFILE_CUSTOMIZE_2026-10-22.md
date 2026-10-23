# ME profile -> Customize handoff — 22 October 2026 (v05 current)

This supersedes the single-page dressing room in CODEX_ME_FULLBODY_WARDROBE_2026-10-22.md and intermediate v04. Latest explicit user direction wins over the earlier customization-first Q&A:
"i want the me profile right your scores coins etc and theres a button to customize to next page with proper buttons design and spacings ui ux"

## Current flow
Home ME -> PlayerProfileScreen (ME hub) -> CUSTOMIZE YOUR RUNNER -> WardrobeScreen (CUSTOMIZE).
BACK TO ME returns to the profile hub; unconfirmed choices are discarded.
EQUIP commits the draft; returning to ME refreshes its equipped-look summary.
ME's normal close returns to Home. Existing HIGH SCORES and RUNNER SHOP actions remain on the profile.

## Installed
- Scripts/UI/PlayerProfileScreen.cs: profile-only hub with initial badge/name, Personal Best, saved coin balance, relic progress, prominent yellow Customize button, equipped-look text, Scores and Shop. No model or wardrobe tabs here.
- Scripts/UI/WardrobeScreen.cs (new): dedicated dressing page, full-body 360 preview, spaced Character / Outfit / Hair tabs, smaller placeholder item tiles, green primary Equip, quieter Reset, explicit Back to ME. Stats were removed from this page.
- Scripts/UI/ProfileCharacterPreview.cs: v04 motion retained: subtle chest breathing/head motion on the cloned preview, direct drag with gentle deceleration, eased 45-degree turn buttons. Posed bounds frame the entire model and ground its shoes at the platform. No automatic spinning.
- Scripts/UI/MenuScreen.cs: opt-in CompactFrame and BackToProfile properties. Only ME / Customize opt in. Compact header keeps currency + title; compact bottom reduces the close gap. Long compact titles auto-fit. Other screen defaults keep the original full frame and close.
- MainMenuHome's earlier ME label remains; MainMenuManager's existing OnProfileButtonPressed / OnReopen wiring remains unchanged.
- No Settings/Album source, model/prefab, route, gameplay, ownership or coin-system edits.
- Existing models have zero blink blendshapes; no new blinking animation or mesh edits were invented. Motion is preview-only.

## Layout and behavior
ME cards align to the 700-unit content grid, with 20-unit horizontal gaps between the paired 340-unit cards/buttons and consistent vertical breathing room.
Customize tabs are 218 x 84, 22 units apart, yellow when active; item cards are 190 wide, roughly 154-188 tall, with 22-unit gaps. Turn targets are 84 x 84.
The large character is unboxed on an oval platform/shadow. Reset and Equip remain visible while browsing; the equipped state remains green.
Selected items pop briefly; successful Equip pulses and shows confirmation.
Try choices uses only draft fields. SkinShop.TryEquip checks ownership. Existing EquippedSkin, MalolosRush.FemaleOutfit and MalolosRush.Headwear keys are used on Equip; no new save keys or automatic purchases.
Independent Character / Outfit / Hair choices remain, including remembered female outfit and flowers across outfit changes. Unsupported male tabs explain current availability.
Source rigs and gameplay animation remain untouched. The existing clothing fitting limitations remain open.

## Backups / outputs
C:/Users/DON/Blender Projects/ChatGPT/UI_ME_v05_codex_version/Backups_20261022 contains PlayerProfileScreen.cs, ProfileCharacterPreview.cs, MenuScreen.cs as installed immediately before the split, plus MainMenu.unity and documentation backups.
UI_ME_v04_codex_version/Backups_20261022 contains all three scripts before the spacing/motion pass. Earlier v01-v03 folders remain.
Current sources and native Unity captures:
- me_profile_1920.png / me_profile_2160.png
- customize_1920.png / customize_2160.png
The capture fixture passes 3/8 relics to exercise the progress bar. This is NOT the player's inventory value; actual runtime uses MainMenuManager's existing relic counts. Names, coin balance and Personal Best in captures are existing local values at capture time.
Do not restore whole backups over later user edits.

## Verification
- Unity compilation and error query: no errors.
- Actual Unity builder captures at 1080x1920 and 1080x2160 were visually inspected. Corrected progress-track placement and long header fitting.
- Invoked the real UI callbacks on an isolated canvas: Profile -> Customize -> Back -> Profile; verified no 3D preview on the hub, correct next-page component, draft discard, Reset, explicit Equip, independent skin/accessory changes and updated equipped summary on the returning hub.
- Exercised eased turning through AdvancePreview (the same step used by LateUpdate), drag, yaw retention across category changes, and chest breathing through deterministic sampled time.
- All three original save keys (including whether a key existed) restored in finally. Coins unchanged at 7071; this current value supersedes older session snapshots of 7244. Do not reset the user's coins or name to old handoff values.
- Resource inventory after cleanup found zero ME_PreviewStage objects.
- Rendered a standard HowToPlayScreen and asserted original title size 96 / width 720 and close size 120; opt-in frame defaults remain intact.
- GamePlay scene was open during this pass. Tests used temporary canvases/catalog and did not switch the scene or enter Play mode. This final split/motion check is an Editor callback/sampled-frame check, not a fresh Play-mode or phone/FPS test. v03's earlier actual menu runtime checks predate the latest split.
- No scene save, commit or build. Preserve any current unsaved user scene state.

## Next
Review the two pages with DON. Preserve ME as the profile hub with stats and a Customize entry; do not merge the wardrobe back onto the profile. Keep whole-body 360, placeholder item icons until requested, explicit Equip, independent choices and Takbo styling.
