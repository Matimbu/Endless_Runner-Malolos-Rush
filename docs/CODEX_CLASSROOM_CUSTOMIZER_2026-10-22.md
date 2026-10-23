# Classroom customizer v02 — 22 October 2026

DON requested the clearer blue/gold customizer layout, accurate classroom colors and furniture from personal reference photos, generic uniformed classmates without copying the photographed people, and placeholder icons. A later close-up clarified the chairs: cobalt-blue molded seats/backrests on black tubular frames with a compact attached black writing paddle, not separate full-width student desks.

## Installed

- Final art: Classroom_SHS_TabletArms_v03.png. The earlier Classroom_SHS_v02.png is retained as an intermediate, superseded after the chair correction. Grey/off-white walls, long whiteboard, left windows/blinds, fluorescent fixtures, grey tile floor and blue tablet-arm chairs. The teacher desk remains full-sized. Background classmates are fictional generic uniformed students, with no photographed likeness reproduced. Uniform styling follows the approved white shirt/grey vest/navy school outfit; this is an art approximation, not a newly verified uniform specification.
- WardrobeScreen.cs uses a blue inset-button treatment with cyan rims, navy outlines and gold active states. Five left categories, top Back/Change Runner/Reset, right Random/Save Look, full-body preview with turn controls/platform, four collection tabs, item tray, gold Equip and blue Details.
- CustomizeUI.cs generates eleven replaceable placeholder symbols. Transparent 128px PNG exports are under Placeholder_Icons; icons_128.png and icons_48.png show the set. Runtime uses native generated sprites rather than importing duplicate icon textures.
- Outfit/Hair/Runner retain existing draft/equip logic and current saved selection. Random uses owned modeled runners and drafts only. Save Look calls the same explicit Equip method. Details shows the current draft and ownership. Back discards the draft. School offers the existing uniform; Special offers Singkaban. Casual/Event and Accessories/Shoes/Bag explicitly show coming-soon placeholders, with no invented item purchases or unlocks.
- Central runner is the existing live 3D model, not the illustrated mockup person. The school-uniform screenshot is a temporary unsaved draft; the user's equipped outfit was preserved. Existing clothing/model fit limitations remain. Home ME stays text only, as requested previously.

Installed project files: Assets/MalolosRush/Scripts/UI/WardrobeScreen.cs, new CustomizeUI.cs; new background resources under Assets/MalolosRush/UI/Resources/CustomizeClassroom_v02; MenuRefresh_v01/MenuPresentationArt.asset points to the corrected v03 image. Shared MenuScreen, MainMenuHome, profile/name code, gameplay models, catalogs, rigs and scene files were not changed in this pass. Backups contains pre-edit sources/config and NEXT_SESSION.

## Verification

Unity compiled and executed the final capture commands successfully. Native captures at 1080x1920/2160/2340; 1920 and tall 2340 layouts visually inspected. Initial overlap between rotation/Save Look and collection tabs was corrected before final captures. School uniform draft shown in uniform_draft_1920.png; current saved outfit in customize_1920/2160/2340.png.

Editor callback checks: all five categories and four collections, uniform and flower draft selection, actual placeholder availability cards, Random draft, Reset, Details open/close, four quarter turns and Back. Current name, coins, equipped skin, hair and remembered outfit matched before/after. Temporary preview stages counted zero after cleanup. An initial QA helper incorrectly searched for Availability as a Button; it is deliberately a passive card. Corrected the helper and reran successfully.

No new Play-mode/device/physical keyboard or purchase tests; no actual Equip save was committed during this art/layout verification. Save Look shares the existing Equip handler. No scene saved, commit or build. Earlier hair/details captures use the intermediate background; the final customize captures and uniform_draft_1920.png use corrected tablet-arm art.

## Generated artwork

Built-in image_gen mode: generation from reference images, followed by targeted image editing for chair correction. Final prompts and reference roles are recorded in PROMPTS.md. Project-bound final artwork is saved here and installed in Unity. No image-generation API key or CLI fallback used. Icon shapes were authored natively in CustomizeUI.cs.
