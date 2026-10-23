# ME page handoff — 22 October 2026

User scope: Home PROFILE label -> ME; remove disliked player-model display from Profile/ME. Develop customization ideas through Q&A before settling on a redesign. This explicit request authorizes Unity changes despite the older UI-art-only guidance.

## Installed
- Assets/MalolosRush/Scripts/UI/MainMenuHome.cs: visible center navigation label ME, original Profile object identity and OnProfileButtonPressed handler retained.
- Assets/MalolosRush/Scripts/UI/PlayerProfileScreen.cs: title ME; removed both ProfileCharacterPreview instantiation and portrait fallback from the runner card. Player name / selected-character text remains in a compact 180-unit card. Later cards and scroll height moved up 120 units.
- No changes to ProfileCharacterPreview.cs, WardrobeSelection, HeadwearSelection, catalog/skins, gameplay, Settings or Album.
- Existing Character / Outfit / Hair callbacks retained. Current page still uses stacked cards; the proposed tab design is NOT installed.

## Backups and output
C:/Users/DON/Blender Projects/ChatGPT/UI_ME_v01_codex_version/Backups_20261022 contains the two scripts immediately before this edit and MainMenu.unity before this work. Do not restore these wholesale over subsequent manual edits.
Versioned folder includes resulting script copies and me_current_1080x2160.png. Screenshot contains the user's saved name; no name edits were made.

## Verification
- Unity MCP confirmed C:/Users/DON/Endless_Runner, MainMenu scene, Edit mode.
- Compilation completed, console error query returned zero.
- Actual MenuScreen.Open<PlayerProfileScreen> rendered at 1080x2160 and visually inspected. No model/portrait gap. Hair remains below the scroll viewport. Snapshot relic count 0/8 is fixture data, not an inventory audit.
- Hierarchy: zero ProfileCharacterPreview components and zero RawImages. Scores, ChangeSkin, MaleRunner, FemaleRunner, Uniform, Singkaban, NoHeadwear, Flowers, Close controls present.
- Invoked actual UI button callbacks in an isolated Edit-mode canvas: Male -> Female -> Singkaban -> Flowers -> Uniform -> Male -> Female -> None. Correct skin IDs, hair preserved across outfit changes, female outfit remembered across character changes; coins stayed 7244.
- Original EquippedSkin, MalolosRush.FemaleOutfit and MalolosRush.Headwear keys restored, preserving both values and whether keys existed. Equipped skin restored to Skin_Singkaban_F_Test.
- This was an Editor callback/render check, not a new Play-mode or phone test. No commit, build or scene save.
- Scene initially clean, dirty after existing live-preview recreation/script reload. It was already dirty at entry to isolated QA and remained dirty; do not save or reload over user work.

## Design discussion — pending user answers
Reviewed both supplied references: face/hair selector with item tiles, and full-body wardrobe with categories.
Proposed direction (not approved): compact name card; Character / Outfit / Hair tabs; large readable item tiles and selected state; stats lower down. Keep Takbo navy outlines, saturated jeepney palette and chunky typography.
Questions sent to user:
1. Customization first (tabs; stats below) vs profile first (name/stats; Customize entry).
2. Small 2D portraits/outfit tiles vs no imagery vs new 3D preview later.
3. Immediate equip for owned items vs try then confirm Equip.
Continue the Q&A before replacing the layout. Do not infer answers from silence. Independent Character, Outfit and Hair choices must continue working; do not invent unsupported skin/color options.
