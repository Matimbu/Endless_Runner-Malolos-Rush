# Heritage Reels - status (28 Oct 2026, Claude)

Real-time Museum reels, one shared player. Reels play ONLY from the Album: REELS shelf (`HeritageReelsScreen`) and the Barasoain card's WATCH STORY. Watching costs nothing and changes no progress.

Code: `Scripts/HeritageReels/` (Definition, Library, Player), `Scripts/UI/HeritageReelsScreen.cs`, `Editor/HeritageReelAssetBuilder*.cs` (create assets; never overwrite unless asked). Data: `UI/Resources/HeritageReels/Reel_*.asset` (hand-editable). Sources and REVIEW notes are stored in each asset (`sourceUrls`, `sourceNotes`).

## Reels (16) - all first-pass, stand-ins/game models, all flagged `historicalReviewRequired`
| Reel ID | Length | Unlock rule |
|---|---|---|
| barasoain | 20 s | Album story (set + quiz) |
| malolos_congress_delegates | 12 s | Barasoain story |
| pedro_paterno | 10 s | Barasoain story |
| casa_real | 14 s | Casa Real story |
| malolos_cathedral | 14 s | Cathedral story |
| women_of_malolos | 14 s | Women of Malolos story |
| heneral_luna | 9 s | Own skin SK_HeneralLuna_M (model pending, stays locked) |
| presidential_outfit | 9 s | Own SK_Presidential_M |
| katipunero | 9 s | Own Skin_Katipunero |
| singkaban_outfit | 9 s | Open (test skin is owned by default) |
| singkaban_powerup | 7 s | Collect power-up `Ambulance` (Singkaban parade) |
| karatig | 9 s | Open (no "seen Karatig" data exists) |
| inipit | 7 s | Collect `CobraEnergyDrink` (or upgraded) |
| ensaymada | 7 s | Collect `CoinMagnet` (or upgraded) |
| old_malolos_house | 12 s | Ledger stop containing "Outer Road" visited |
| old_malolos_stone_house | 10 s | same |

## Not built (no item in the registry yet)
General MacArthur (no skin; check Douglas vs Arthur Jr. first), STI College (modern campus), Marcelo H. del Pilar and Santa Isabel (no world placement), Salakot Shield / Fiesta band / Kalesa power-up reels.

## Polish list
Skins play the default (running) animation - need idle/pose; stand-in people are capsules (need Rounded Style 03 characters, approval gate); no audio; Ensaymada/Inipit need cutaway; Karatig material very chrome; landmark cameras framed by a size formula (tune per landmark); Cathedral/Ensaymada captions need real cited facts; replace Wikipedia-level sources with NHCP / Official Gazette; phone layout checked only for Barasoain.

## 28 Oct update: Barasoain story + cinematic tools
- Barasoain is now a 7-shot, 29.5 s story: TODAY -> 1898 time-shift -> Sept 15 1898 (Congress convenes) -> Dec 1898 (Calderon draft approved) -> Jan 21 1899 (Aguinaldo promulgates) -> Jan 23 1899 (Paterno administers oath; Aguinaldo President) -> "Often called the first constitutional republic in Asia."
- Sources (Wikipedia citing Kalaw 1927 / Guevara 1972 / Tucker 2009, plus the NHCP and Official Gazette links) are in the asset's sourceNotes/sourceUrls. NHCP and Official Gazette pages returned HTTP 403 to the fetch tool, so the facts are NOT yet checked against them. historicalReviewRequired stays on. Jan 21 vs 22 conflict is recorded.
- New per-reel flag `cinematic` (letterbox bars slide in, soft vignette) and per-shot `tint` (colour grade). Other reels are unchanged; set `cinematic` on them to opt in.
- Re-apply the story: Tools > Malolos Rush > Heritage Reels > Apply Barasoain Story (5 acts). Edits shots/sources only; actors and stage stay.
- Kalesa reel and the admin PIN (1234, Settings) exist; admin unlocks all reels for testing.

## 28 Oct update 2: a different story and mood per reel
All 16 other reels now have their own 16-22 s sourced story, camera language and colour grade (Tools > Malolos Rush > Heritage Reels > Apply Stories To All Other Reels; code in Editor/HeritageReelStoriesAll.cs). Moods: Congress tense/hopeful, Paterno diplomat portrait, Women of Malolos quiet defiance, Casa Real ink-red urgency, Cathedral solemn, Luna fierce then tragic (dark red), Katipunero secret night-green, Presidential triumphant gold, Singkaban festive bright (outfit and power-up), Inipit/Ensaymada warm food macro, Kalesa nostalgic, Karatig everyday bright, the two houses documentary.
Sources are secondary (Wikipedia, travel/food/heritage pages, EO 173, Diocese of Malolos); NHCP and Official Gazette were unreachable (HTTP 403). Every reel keeps historicalReviewRequired. Conflicts left out on purpose: petitioner counts, Rizal letter place, Casa Real building date, Inipit original baker, Ensaymada dates, Paterno PM start day, Luna death circumstances.

## 2 Nov 2026: Bautista House reel "Rizal Was Here" (Claude)
- New reel-only model from DON's photos + Street Views: Blender `Malolos Rush Assets/Town_Assets/BautistaHouse_v01_claude_version` (house 45.7k tris LOD0, separate kalachuchi tree 4k). Copied to `Art/Reels/Resources/ReelModels/bautista_house/<piece>/Models|Textures`.
- Menu **Tools > Malolos Rush > Heritage Reels > Install Bautista House Reel** (`Editor/HeritageReelBautistaSetup.cs`): makes the prefabs (MarketKitInstaller), measures facing, creates `Reel_BautistaHouse.asset` only if missing (9 shots, 27.5 s, cinematic, Open unlock, 3 stand-ins, tree prop). Ran 2 Nov: yaw 0 (front faces +Z), tree/marker on +X. Shot framings checked with an edit-mode camera (Logs/ReelPreview/sheet.png); shot 4 re-aimed at bracket/lantern/grille. Not yet watched in Play mode from the Museum.
- `HeritageReelLibrary.Order`: `bautista_house` after the Cathedral.
- Story/facts: docs/REELS_STORYBOARDS.md, docs/REELS_LANDMARK_RESEARCH.md (City of Malolos marker 2014 = primary source).
- 2 Nov v2: people (cast skins), kalesa arrival, candles, banderitas, birds, crowd, film grain, crane/whip/ink/time-shift cuts (menu Apply Bautista v2 Story).
- Pending: Rizal needs a suit skin; lanterns overlap the brackets at x = +-2.6 (move lanterns in Blender v02); cutaway model for shot 4 (posts visible), camera tuning per shot after a first playback.
- Museum catalog: entry `bautista_house` (Landmarks, after the Cathedral, badge Relic_Quill, reel bautista_house). PLACEHOLDER art from the Blender render: `UI/Resources/HeritageMuseum_v01/Wide/10_Bautista_House_Card_Art.png` (1516x262) and `Feature/10_Bautista_House.png` (950x675). DON replaces these files with his own art, same names and sizes.

## 2 Nov 2026: Barasoain v2 "Born by One Vote" - outside shots (Claude)
- Replaced the 28 Oct story (backup: `_Backups/2026-11-02_Barasoain_reel_v1/Reel_Barasoain.asset.bak`). Stage, unlock rule and set ID kept.
- Menu: Tools > Malolos Rush > Heritage Reels > Apply Barasoain v2 Story (overwrites shots) - `Editor/HeritageReelBarasoainV2.cs`.
- 9 shots, 29.9 s: crane opening, TimeShift to 1898 (kalesa passes), delegates walk to the door (tracking), Aguinaldo + Mabini seated
  by the convent, closed doors + Dutch tilt (the tie), bell tower flash (ONE vote), ink wipe to students at the convent university,
  Aguinaldo's procession with townspeople cheering/clapping, TimeShift back to today. 1898 flag waving, birds at the tower.
- Checked in Play mode: `Logs/ReelCapture/barasoain_v2_sheet.png`.
- Pending: interior set (DON's nave/altar photos) to move shots 5-6 inside; shot 8 orbit lets a townsperson block the view near
  the end; the stage model's modern gate flags show in some 1899 frames.
- 2 Nov later: 1898 session-hall interior built from DON's reference photos (reference only, cited in sourceNotes):
  Blender `Town_Assets/BarasoainInterior_v01_claude_version` (24.6k tris LOD0), copied to `ReelModels/barasoain_interior/`.
  Reel script updated: interior is a prop at stage (0,0,-150) visible in shots 5-6; shot 5 = crane down over 12 seated delegates
  (left half then right half raise hands = tie, Paterno talking at the presiding table), shot 6 = close-up of the LAST VOTE hand.
  Run and checked in Play mode 2 Nov: `Logs/ReelCapture/barasoain_in2_sheet.png` (shot 5 ends beside the rows; shot 6 looks back from the dais at the faces and the last hand).

## 2 Nov 2026: Cathedral v2 "The President Lived in a Church" (Claude)
- Replaced the 28 Oct story (backup `_Backups/2026-11-02_Cathedral_reel_v1/`). Menu: Apply Cathedral v2 Story - `Editor/HeritageReelCathedralV2.cs`.
- New reel-only Kalayaan (siar) tree: Blender `Town_Assets/KalayaanTree_v01_claude_version` -> `ReelModels/malolos_cathedral_extra/KalayaanTree`.
- Engine: new ambient kind `Fire` (flickering emissive flames sized by `size`, rising smoke, orange light).
- 9 shots, 29.5 s: crane past the tree; TimeShift to the convent (Presidential Palace); Aguinaldo + aide walk to the palace, guards;
  officials meet under the siar tree (City Government of Malolos source); 31 Mar 1899 night fire, people flee; crane over the smoke
  (Arthur MacArthur hook); scorched trunk; rebuilt church 1813-1999; today pullback from the tree.
- Frames: `Logs/ReelCapture/cathedral2_sheet.png` (shots labelled). Waiting for DON's angle notes.
- Known: the night tint fades in over ~1 s, so paused captures look less dark than playback; tree flames read mostly as smoke.

## 2 Nov 2026: Casa Real v2 "The Building That Almost Became a Gas Station" (Claude) - RUN + CAPTURED
- Backup of the 28 Oct story: `_Backups/2026-11-02_CasaReal_reel_v1/`. Menu: Apply Casa Real v2 Story - `Editor/HeritageReelCasaRealV2.cs`.
- New reel-only props (Blender `Town_Assets/CasaRealProps_v01_claude_version` -> `ReelModels/casa_real_extra/`): CR_HandPress,
  CR_GasStation1965 (unbranded), CR_Rubble.
- Engine: new reel field `stageShots` hides the main model in chosen shots (here 5-6, the 1965 demolition).
- 9 shots: today crane; TimeShift 1898 printing office; ink wipe to the press with printer + helper; runner carries papers out;
  TimeShift 1965 (building gone: rubble + gas station); citizens point / talk / cheer (court win); flash 1980 rebuilt; today museum orbit;
  pullback "saved by its people". Court case + 1980 photo rebuild are single-source (REVIEW).
- Run and captured in Play mode: `Logs/ReelCapture/casareal_sheet.png`; shot 3 re-aimed over the front fence (`casareal_s3b_sheet.png`). Waiting for DON angle notes.

## 2 Nov 2026: Women of Malolos v2 "Twenty Women Said Yes" (Claude) - RUN + CAPTURED
- Backup: `_Backups/2026-11-02_WomenOfMalolos_reel_v1/`. Menu: Apply Women of Malolos v2 Story - `Editor/HeritageReelWomenV2.cs`.
- Cast tool now also copies the two female skins (Singkaban gown, PencilSkirt student) into `ReelModels/_cast/`.
- 9 shots, 28 s: today crane; TimeShift Dec 12 1888 petition on the porch; the women walk toward the gate (plan: Spanish at night,
  Teodoro Sandiko); whip: turned down at the gate (priest opposed, not shown); flash 1889 cheering at the fountain; ink wipe Feb 22
  1889 Rizal's letter read by candlelight; Alberta Uitangcoy-Santos portrait; today: school site on Sto. Nino St. (City Government).
- Frames: `Logs/ReelCapture/women2_sheet.png`. Left out (single source): the permission conditions, 20 Feb 1889, "ran ~3 months".
- 2 Nov later: women now wear the new baro't saya reel cast (`ReelModels/_cast/Reel_BaroSaya_F_v01`, built on SK_Default_F; Blender `Malolos Rush Assets/Characters/BaroSaya_v01_claude_version`). Checked in Play mode: `Logs/ReelCapture/women3_sheet.png`.
- 2 Nov later: baro't saya women added to the PERIOD crowds (not today's): Bautista shots 3/8 crowd, Barasoain shots 3/8 crowd +
  TOWNSWOMAN clapping in the Jan 23 1899 procession, Cathedral shot 3 crowd + FLEEING 2 in the 1899 fire. Bautista CLERK 2 changed
  from the modern Street skin to Barong. Frames: `Logs/ReelCapture/crowds_sheet.png`, `crowd2_barasoain_sheet.png`.
  Still open: near the end of Barasoain shot 8 the orbiting camera passes close to a townsperson.

## 2 Nov 2026: Myth vs Fact reels (Claude) - RUN + CAPTURED
- Engine: new cut `Glitch` (screen tears into shifting colour slices + grain burst), per-shot `stamp` (MYTH? red / FACT green,
  slams in), per-shot `rewindOf` (people play an earlier shot backwards; camera path set by the author).
- Menu: Tools > Malolos Rush > Heritage Reels > Create or Update Myth vs Fact Reels (`Editor/HeritageReelMythsV2.cs`) makes
  `Reel_Myth_FirstRepublic`, `_KalayaanTree`, `_BarasNgSuwail`, `_ChurchStateVote`, `_HeritageSafe` (16.3 s each, Open unlock).
  Beat: myth -> glitch + MYTH? -> << REWIND -> FACT + real story -> one more detail -> today.
- Museum catalog: 5 entries on the All tab "more shelf" (teaser "MYTH vs FACT", no art yet).
- Frames: `Logs/ReelCapture/myth_m1_sheet.png`, `myth_others_sheet.png`, `myth_m5_sheet.png`.
- REVIEW: M2 "old 1898 photos show the tree" (find the photo), M3 needs a source naming the "baras ng suwail" folk story,
  M5 court case / 1980 rebuild are single-source. M1 shot 1 cheering fans are small in frame.
- 2 Nov later (DON): myths belong at the END of the landmark reels. New reel field `followUpReelIds`: when a landmark reel
  finishes (or is skipped), its myth reel(s) play straight after with a "PLOT TWIST: MYTH vs FACT" title, then the last end card.
  Barasoain -> First Republic, Church/State vote, Baras ng Suwail; Cathedral -> Kalayaan Tree; Casa Real -> Heritage Safe.
  The 5 myth cards were removed from the Museum shelf. Checked in Play: Cathedral skip -> myth reel starts with the PLOT TWIST title.

## 2 Nov 2026: unique cameras + source audit (Claude)
- DON: keep all 3 myths after Barasoain; every reel needs its own camera language; every claim needs a concrete, credited source.
- Cameras: each landmark reel now has its own opener/ending (Bautista crane / marker pull-back; Barasoain bird's-eye drop / low
  slide along the facade; Cathedral pull-out of the Kalayaan canopy / POV from the cathedral door; Casa Real side-scroll / god's-eye
  rise; Women tilt-down from the sky / bird's-eye rise over the fountain). Myth reels no longer reuse their landmark's shots
  (map views, dolly zooms, snap zoom, worm's-eye, telephoto, reverse angle from the presiding table, floor level between chairs...).
- Engine: per-shot `cite` -> "SOURCE: ..." line inside the caption card.
- Casa Real rewritten on: Executive Order No. 173 (4 Oct 1965, Pres. Diosdado Macapagal, lawphil.net: first printing press of the
  First Republic, La Independencia; seat of town government in the early American regime; National Shrine) and the NHCP / Museo ng
  Kasaysayang Pampulitika post (demolished 1965, reconstructed 1980). Gas station, court case and the photo-guided 1980 rebuild come
  from the Akyat-Bahay Gangster heritage blog (2016) and are credited on screen, per DON.
- Removed: "One night" in Bautista (no source says night), Aranguren hometown in the Barasoain myth (Wikipedia only).
- DON's c1930 Socony station photo (Antigua Bulacan, foot of Gen. Estrella bridge) is not evidence for the 1965 Casa Real station.
- Incident: a regex edit truncated HeritageReelBarasoainV2.cs and HeritageReelCathedralV2.cs; both restored (Barasoain rebuilt from
  the session's latest version, Cathedral from a backup taken just before). Re-applied and compiled clean.
- 2 Nov later: gas station prop restyled after DON's c1930 Malolos station photo (unbranded kiosk, shield sign with a red diamond,
  globe pumps, rope barrier) and reinstalled; checked in Casa Real shots 5-6 and Myth M5 (`Logs/ReelCapture/v5_station_sheet.png`).
  On-screen SOURCE lines show under the captions.
- 2 Nov later: Casa Real shot 3 (the press) re-aimed: over the printer's shoulder from the garden side of the front yard (no fence bars, no porch pillar). Checked: `Logs/ReelCapture/v7_cr_s3_sheet.png`.

- 2 Nov later: Kalesa recoloured to black lacquer with brass kept, after DON's photo of Aguinaldo's carriage at the Barasoain museum. Reel copy only: `ReelModels/kalesa/Textures/Kalesa_Black_BaseColor_2048.png` + `Materials/Kalesa_Black_Reel.mat`, set on `Kalesa_Rounded_Mobile_v01` in `Reel_Main_Kalesa_Visual_v01.prefab`. The horses and the in-game kalesa are unchanged. Not yet checked in a Play capture (Bautista shot 5, Barasoain shot 2).
- 2 Nov later: The generic period cast goes to Codex. Prompt: `docs/CODEX_REEL_CAST_MASTER_PROMPT.md`. No commit.

- 3-4 Nov: **Ensaymada de Malolos v3 reel** (engine v3, `HeritageReelPlayerCooking.cs`).
  - Story: menu *Apply Ensaymada v3 Story*, script `Editor/HeritageReelEnsaymadaV2.cs`. 7 shots, 29.5 s, storyboard `docs/REELS_ENSAYMADA_STORYBOARD.md`.
  - New engine fields: shot `chip`/`chipCite`/`chipAt`/`step`; reel `nearClip`; ambient kinds PopIn, Knead, RollOut, Coil, Sprinkle, Drop with `delay`/`color2`/`rise`/`riseTime`/`yaw`.
  - Set: kitchen kit `ReelModels/ensaymada/Kitchen` (Blender: `Town_Assets/EnsaymadaKitchen_v01_claude_version`). Fictional sign "Panaderia Kalayaan". Cup ensaymadas from `Ensaymada_v01_claude_version`.
  - Old asset: `_Backups/2026-11-03_Ensaymada_reel_v1/`. Checked: `Logs/ReelCapture/e1_sheet.png`, `e2_sheet.png`, `e3_sheet.png`.
  - Seek now also ticks ambients. Codex's world-bend preview swaps in material copies on activation, so cooking code tints `renderer.sharedMaterial`, not its own material.
- 4 Nov: **Walk fix + jog for women.** Walk clip time now comes from the distance walked (stride sync, always loops). Women in baro't saya (`BaroSaya` cast) use `ReelClips/Jog` (DON's Mixamo Jogging, in place). Crowd extras now build their model (the resource was never passed before). Checked: `w4_sheet.png`.
- 4 Nov: **Rizal model.** DON's Meshy model prepared for Mixamo: `Characters/Rizal_v01_claude_version/Rizal_v01_Mixamo.fbx` (10k tris, 1.8 m, faces front, 1K base colour). Not rigged yet. DON uploads it to Mixamo, then it becomes a `_cast` copy and replaces the Presidential stand-in.
- Also fixed: `ShopScreen.cs:268` literal newline (Codex edit) that blocked compiling. No commit.

- 4 Nov: **Ensaymada reel opener.** New shot 1 shows a reel copy of the in-game bakeshop stall (`ReelModels/ensaymada/Kitchen/Reel_EK_BakeshopStall`: visual, warm light and steam only; no hint icon, chevrons, collider or scripts). Wide shot, then a lens push onto the ensaymada tray with inipit beside it; cite Pinoy Adventurista (2014). Reel is now 8 shots, 30.0 s; later shots trimmed and their numbers shifted by one. Checked: `Logs/ReelCapture/e4_sheet.png`. The in-game `Obs_OB_BakeshopStall_Game` is untouched.

- 4 Nov: **Reel cast prepared for Mixamo** (6 Meshy models from DON): `Characters/ReelCast_v01_claude_version/<Name>/<Name>_v01_Mixamo.fbx`, each 10k tris, 1.8 m, facing front, 1K base colour. Overview: `ReelCast_overview.png`. Not rigged.
  - Elegant_Resolve is Mabini in his wheelchair (seated and baked in). Use it as a static prop; no rig needed.
  - Distinguished_Gentleman has a hand on his chest and holds a scroll, not an A-pose, so Mixamo animation may warp his arms.
  - The two Elder zips were identical; one was used.

- 4 Nov: **Mabini in Barasoain shot 4.** DON's Meshy wheelchair model is a static prop (`ReelModels/_cast/Mabini_Wheelchair_v01`, yaw 135, fit 1.35 m); the seated Barong stand-in is removed. Checked: `Logs/ReelCapture/mab3_01.png` (faces camera, small in the wide shot).
  - Fixed: the first character prep had saved the normal map as the base colour. All 7 `*_BaseColor_1K.png` files were rebuilt from Meshy's `_texture.png`. The textures embedded in the `_Mixamo.fbx` files may still be the normal map; that only affects the Mixamo preview, because Unity uses our own material.
- 4 Nov: **Team test APK** built with Tools > Malolos Rush > Build Online Test APK: `Builds/Android/MalolosRush-Capstone-Debug.apk` (447 MB, development, 411 s). The build log has one MissingReferenceException for the URP asset; the build still succeeded. The previous APK is kept as `MalolosRush-Capstone-Debug_2026-11-01.apk`. Not installed or tested on a phone. No commit.

- 4 Nov 2026 (Codex): Walk/rig inspection requested by DON. Read docs/codex_skills/malolos-reels and references. Verified in Unity that reel Barong and BaroSaya prefabs both have valid Humanoid avatars. Captured four sequential poses each in Women of Malolos (6.3-6.9 s) and Barasoain (7.2-7.8 s), inspected all eight on Logs/ReelCapture/codex_walk_sheet.png. Men visibly change leg/arm poses; women move with jogging arm poses, with legs obscured by long skirts and garden foliage. First Barasoain frame is obscured by a transition; later frames show the actors. Existing rigs can share retargeted clips; no need to re-rig existing stand-ins. New Meshy cast remains documented as unrigged and needs skinning before Humanoid retargeting. No animation or model edits made; this was capability inspection, not full-speed playback or a deformation/foot-contact assessment. Batch completed; exited Play mode. No commit.

- 4 Nov 2026 (Codex): Imported DON's returned female, bautista, rizal, luna and pedro Mixamo FBXs into reel-only `_cast/Mixamo_20261104/`, with corrected source BaseColor textures, matte URP materials and prefabs. Unity reports valid Humanoid avatars for all five. Female_UpperBody.mask excludes root, legs and foot IK; prepared for upper-body layering, not yet connected to the reel player. No story cast swaps or animation visual checks yet. DON requests female legs remain unused and Marcelo be a static statue at a school location he will specify later; no Marcelo placement performed. Texture mapping follows prior prepared uploads (pedro uses Victor Montclair), identities need visual confirmation before swapping. No commit.

- 4 Nov 2026 (Codex): DON directed a Marcelo statue reel from the circled School Rd monument and his supplied monument photo. New editor builder `HeritageReelMarceloV1.cs`, menu Apply Marcelo Statue v1. Uses the unrigged Distinguished Gentleman scroll-holding mesh as a completely static bronze reconstruction (not pedro/Victor). New reel-only models in `ReelModels/marcelo_statue/`: statue, normalized HighSchool visual copy with placeholder head/body replaced, and a dark portrait set with warm key/blue rim lights. Original GamePlay scene and school builder are untouched. Reel_MarceloStatue: 25 s / six shots, school push-in, portrait reveal, scroll close-up, upward face/moustache detail, hero arc, school return. No unsupported biographical captions; sourceNotes records DON's reference-only photographs and stylized reconstruction. Museum catalog now has Marcelo Statue on More Reels. Backups in `_Backups/2026-11-04_Marcelo_reel/`. First capture exposed school local-coordinate offset; corrected before final batch. Checked all seven final Play-mode frames in `Logs/ReelCapture/marcelo_v2_sheet.png`; batch done, exited Play. No audio added, no phone test, no full real-time playback review. No commit.

- 4 Nov 2026 (Codex): Ledger museum UI now follows DON's attendance-pass / stamp-card reference, with Attendance, Stamp Card and Run Records tabs. `LedgerScreen.cs` preserves the original run-only entry point; new `LedgerScreen.Museum.cs` renders the ruled paper, attendance table, 5-column circular stamp grid, real relic balance and museum unlock states. `MuseumStampArt.cs` loads 27 distinct original transparent pictograms from `UI/Resources/MuseumStamps_v01/`, reproducible via `tools/Build-MuseumStampIcons.ps1`. Museum no-art cards/features and landmark/culture badges now use the same icons (`HeritageReelsScreen.cs`). Existing unlock/purchase rules remain the source of truth; stamp counts represent unlocked exhibits, not a new watched/attendance save. `Editor/LedgerLayoutCapture.cs` imports sprites and captures previews without changing progress. Verified compilation, 27/27 icon coverage, 27 attendance rows/stamp buttons, tab switching, Marcelo selection -> Museum -> return, run report presence, unchanged relic wallet and one scene EventSystem. Visually inspected phone, tall-phone and portrait-tablet captures in `Library/LedgerCaptures/`, plus the Museum Marcelo fallback icon in `Library/WardrobeCaptures/marcelo_stamp.png`. Fixed attendance info/summary overlap and a pictogram drawing-coordinate issue after first preview. No reel story, player, model or gameplay scene changes; no Play-mode touch/drag or physical-phone test. No commit.

- 4 Nov 2026 (Codex): Applied DON's six labeled MP3s to four reels via new editor menu Apply DON's Reel Music (`HeritageReelMusicSetup.cs`). Barasoain_1 from start, Barasoain_2 at shot 5 / 13.0 s (interior vote); Rizal_1 on Bautista House from start, Rizal_2 at shot 5 / 12.0 s (Rizal arrival); Cathedral and Marcelo each use their named track throughout. New definition musicCues/resource paths and musicVolume; runtime `HeritageReelPlayerMusic.cs` handles shot-relative looping, 0.4 s outgoing/incoming fades, pause/seek, replay reset, finish stop and close cleanup. AudioManager reference-counts reel music suppression to avoid menu/gameplay music overlapping, and reel volume respects Music/mute settings. Source MP3s copied to ReelMusic resources; originals unchanged. Short clips loop (Barasoain_2 is 3.672 s, Marcelo 14.688 s). Backed up scripts and four assets in `_Backups/2026-11-04_ReelMusic/`. Play-mode checks passed all six cue selections, paused seek offsets at 0.6 s, backward seeks, and live playback seeks for all four reels. No subjective listening/mix approval, full replay/end-chain test or phone check performed. Exited Play. No commit.

- 4 Nov 2026 (Codex): DON combined Katipunero + Farmer museum cards. New `Editor/HeritageReelKatipuneroFarmer.cs` applies 27 s / six-shot symbolic reel using both existing reel-only cast, whole/split unlettered paper props, NHCP Pugadlawin marker and NCCA 2003 on-screen citations, and Barasoain return. Marker date is attributed, not presented as undisputed. No claim that these generic costumes identify actual Cry participants. Paper reveal uses cuts/static split props, not hand-tearing animation. Supplied wide/square PNGs copied unchanged to HeritageMuseum_v01/Combined. Catalog Katipunero renamed; separate Farmer and unfinished MacArthur cards removed from catalog only; playable skins untouched and existing Katipunero unlock retained. Backup catalog/reel in _Backups/2026-11-04_KatipuneroFarmer. Compiled and applied; museum preview Library/WardrobeCaptures/katipunero_farmer.png. Play batch done 1; inspected all six frames Logs/ReelCapture/kat_farmer_sheet.png. Existing capture includes distant gameplay scenery at stage edges; presentation needs further polish. No physical-phone check or subjective full-speed approval. Exited Play. No commit.

- 5 Nov 2026 (Codex): DON clarified Barasoain_2 is a one-time transition only. MusicCue now supports intra-shot timing, clip offsets, bounded duration and oneShot. At vote shot 5 / 13 s, Barasoain_2 plays once for 3.672 s; Barasoain_1 resumes its interrupted 13 s position at reel time 16.672 s. Paused/backward seeks reproduce that timeline. Added MYTH SESSION.mp3 as ReelMusic/Myth_Session; waveform has separate decaying hits near 0, 4.8 and 9.7 s. Per DON's first/second instruction, first section (0-4.75) sounds when MYTH stamps pop, second (4.8-9.6) when FACT stamps pop, each starts .25 s into its stamped shot. Third hit is unused. Applied to all five myth reels (10 cues). Sound effects have short attack/release rather than BGM fade-in. Existing Rizal, Cathedral and Marcelo music assignments retained.
  Walking: reel-only Walk_A/Walk_B/Jog importers now enable loopPose; Walk_A end/start limb difference measured 1.42 -> 0.81 degrees. Actor PlayableGraphs now sample manually after updating reel-time clip clocks and actor position, avoiding a separate automatic animation clock; idle is driven from reel time, walk uses an unwrapped clock and looped importer rather than manually resetting time each cycle. Crowd stride distance corrected from x*.9 to x*velocity.magnitude. Kept actor paths/durations and original game rigs untouched. Imported female upper-body mask is still only staged; not integrated by this change.
  Checks: compiled clean; all 10 myth/fact audio offsets and one-shot flags passed; Barasoain transition/resume and backward seek passed (t16.8 -> Barasoain_1 sample13.128). Repeated walk phases over four cycles match, while different phases differ by 33.99 degrees (not frozen). Live validation ran 110 frames, observed limb motion and confirmed automatic music return without seeking; diagnostic max angular rate 733.5 deg/s, so this is not a frame-perfect smoothness certification. Captured and inspected all 12 Barasoain/Women frames, batch done 2, Logs/ReelCapture/walkfix_sheet.png. Supporting editor-only diagnostic is ReelWalkDiagnostics.cs; live result in walk_audio_live_validation.txt. No subjective audio listening or physical-phone verification. Exited Play; console error query returned no errors. Backups: _Backups/2026-11-05_ReelAudioWalk/. No commit.

- 5 Nov 2026 (Codex): DON reported reel BGM too loud. Lowered musicVolume from .65 to .16 on all nine music-enabled reels (about one quarter of previous amplitude, -12 dB). New-reel default and Apply DON's Reel Music builder also use .16, including myth/fact cues to avoid loud surprises. Unity compiled and confirmed saved volume values. Music slider/mute still apply. Backups in _Backups/2026-11-05_QuieterReelMusic/. No subjective listening test. No commit.

- 5 Nov 2026 (Codex): DON supplied Shared Epic/Dreamy/Suspense MP3 for remaining reels and clarified to use each returned character FBX's OWN embedded animation, not shared Walk_A/Jog. All five returned FBXs contain humanoid clips (female/bautista 3.967s, rizal 2.733s, luna1.4s, pedro1.033s). New `HeritageReelOwnCastSetup.cs` extracts those as ReelClips/Cast/{name}.anim and enables in-place loop/loop-pose imports on reel-only FBXs. Applies named model/clip replacements across reels: RIZAL, BAUTISTA, LUNA, PATERNO/PEDRO, and period women/Alberta. Generic remaining extras use the returned Pedro clip instead of Walk_A; original game skins/animations untouched. Female uses her own upper-body animation with hips/legs/toes fixed; removed her walking/Sit actions and base velocity so she does not slide across the stage with locked legs. This is a deliberate stationary female blocking choice respecting DON's earlier instruction. Reapply menu Apply DON's own character clips and shared BGM after rebuilding story assets.
  Mabini fix: reel prefab previously stored its required -90 degree mesh import rotation on its ROOT, which BuildStage replaced with shot yaw. Rebuilt only that reel prefab with an identity parent and ImportedMesh child holding the original rotation/scale/material/mesh. Chair and seated figure now remain upright when yaw135 is applied.
  Music: Shared_Epic.mp3 copied into ReelMusic, assigned by ApplySharedMusic to 15 previously silent playable reels, at .16. Existing labeled BGM and myth/fact sound cues retained. Apply DON's Reel Music now calls the shared fallback too. Backups in _Backups/2026-11-05_OwnCastClips/.
  Unity connector unavailable; used computer-use skill/native UI to refresh editor and run specific editor import/capture helpers. Imported/compiled successfully; five-reel capture batch completed (11 frames), auto-exited Play. Inspected all frames in Logs/ReelCapture/owncast_sheet.png: upright Mabini, returned Rizal/Bautista/Luna/Pedro/female models visible. No subjective audio listening, full-speed deformation/foot contact approval or phone test. Captures still show existing faceted/dark character surface detail and unrelated capsule extras in older reels. Per-character clip selection now replaces the previous generic-walk attempt; no claim that frame captures certify final animation quality. No commit.

- 5 Nov 2026 (Codex): DON requested moderate slow motion for all animation/camera movement and a moving rather than frozen/snapped final angle. Shared reel clock now advances at PlaybackRate=.8 (walk, action clips, procedural hands/claps/cheers, ambient motion, spin and overlays); legacy procedural/idles now use reel time rather than independent wall clocks. Real playback takes 25% longer (30 authored seconds -> 37.5 real seconds), an intentional pacing change requested by DON; source shot timing/data remain unchanged. Music and sound effects stay pitch1/normal speed; cue offset and one-shot completion/resume calculations account for the slower reel clock so Barasoain transition does not leave a silent gap. Camera path easing retains 10% linear travel to avoid endpoint dead stops, half-strength steady sway, .14 s positional/angular damping within a shot, exact seek/cut framing, and a subtle same-angle end-card drift. Reel delta is capped at .1 s to prevent a loading hitch jumping several seconds. Deliberate shot cuts still cut; no automatic blending between unrelated sets.
  Backups _Backups/2026-11-05_CinematicPacing/. Unity compiled with no console errors visible (existing unrelated warnings). Live editor validation measured .8000044 clock rate, final camera drift .00321 m, successful one-shot BGM return and audio pitch1. Capture batch done2; inspected all six final Barasoain/Mabini/ending and Marcelo ending frames in Logs/ReelCapture/pacing_sheet.png. Returned to Edit mode. Full subjective playback/phone review still needed; no claim every authored hard cut has been redesigned. No commit.

- 5 Nov: **Marcelo statue reel is on the Del Pilar outfit card.** DON asked for the statue to sit on the Del Pilar outfit button. The `del_pilar` Museum entry now has `reelId = marcelo_statue`, and the separate "Marcelo Statue" More-shelf tile is removed. `Reel_MarceloStatue` unlocks with the Del Pilar outfit (SkinOwned `SK_DelPilar_M`). `HeritageReelMarceloV1.cs` no longer re-adds the tile when a card already uses the reel. Backups: `_Backups/2026-11-05_DelPilar_card/`. Not checked in Play. No commit.
