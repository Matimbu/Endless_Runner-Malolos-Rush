# Malolos Rush — Claude checkpoint, 24 October 2026

DON asked for this checkpoint so Claude Code can continue. **The changes below are installed in `C:/Users/DON/Endless_Runner`. The new testing APK has NOT been built.**

Latest instruction: continue the earlier capstone work and simplify the wardrobe using the supplied references. This checkpoint takes priority over older “Update 3 is planned/not installed” notes.

## Update 25 Oct 2026 (Claude): steps 1-4 done

- Kalesa shop duration fixed: `PowerUpManager.KalesaBaseDuration = 10` is the single source of truth. `MainMenuManager.ShopBaseDurations()` overrides only the Motorcycle entry, so the serialized `powerUpBaseDurations` list in MainMenu is unchanged. The Shop, the legacy rows and UI Preview > Shop all show 10s. A new check, "Shop Kalesa duration matches gameplay", was added.
- `CoreCompletionValidation.Run()` rerun: **263 PASS, 0 FAIL**, ending with "COMPLETE: checks passed; original saved values restored." Shield different-obstacle grace and three Game Over/Menu/Play cycles pass. No Console errors, bank = 0, MainMenu still dirty and was not saved.
- **APK built**: `Build/MalolosRush_Core_Test_v01.apk`, 349,889,197 bytes, SHA-256 `3cdda92705f8dfe47d8cd40fd61c73a0d46c715bc1a1442ced18c9df5bf55723`. Result: Succeeded, with 1 error and 7 warnings. The error is URP's `LogIncludedAssets` touching the destroyed runtime shadow copy left from the validation play session. Afterwards, the authored Mobile/PC RP assets were confirmed intact, so the build is not affected.
- Remaining: on-device checks (FPS, notch safe area, run difficulty, full-route balance) and the pending content listed below.

## Confirmed decisions — do not reopen these

- Every landmark set completed in a run receives its quiz, in completion order. **The old two-quiz cap is superseded.** Incomplete pieces reset on the next run; revive and laps do not reset them.
- Teach first. Pickup facts queue for at least 2.5 readable seconds; quizzes recap required facts that were not fully presented. Content remains **VERIFY** for team review. Current quizzes use the previously approved three choices, not the original four-choice proposal.
- Correct quiz + Continue earns **+500 points and one Relic Token per set/run**, unlocks its separate Album story, then the final score/high score and coins save after all eligible quizzes.
- Keep `RelicManager.CollectRelic()` and old nine-piece saves untouched. Matching old 9/9 or a new quiz unlock counts for Presidential; old completion does not fabricate quiz attempts, tokens or streaks.
- Presidential still requires all seven landmark milestones. Its explicit checklist remains unapproved, its model is pending, and it cannot currently be claimed. Do not silently reduce the requirement to the five placed sets.
- Photo puzzles are deferred. Show **“Photo puzzles coming later”**, with no active x/9 HUD or photo-puzzle Presidential gate.
- **Santa Isabel and Marcelo del Pilar world pickups remain pending**, explicitly selected by DON. Prepare their content and Album entries without inventing a placement or moving the map.
- Guard defaults off, files retained. Untimed **Salakot Shield: 1 HIT**. Coins remain shop/revive currency; tokens are separate.
- Revive sequence: **100, 200, 500, 1000, 2000, 3000, 4000…** (+1000 after 1000).
- New male skins are whole character outfits. Existing female skins and the working Singkaban Flowers exception stay. No new independent cosmetic items.
- Rounded Style03 models and chunky Takbo UI. Wardrobe now has a light cream studio background with blue/gold cards. Remove unusable category controls; retain usable outfit/runner and female Flowers choices.
- Robinzons stays an optional Around Malolos Album bonus, outside educational completion/quiz requirements.
- No Git commit/push. Preserve hand edits, the Cathedral placement, original Robinzons logo and 09_Cement_Mixer.

## Installed in this work batch

| Area | Installed behavior |
|---|---|
| Guard/economy | Default-off GameManager flag, inactive guard and chase HUD, zero guard bonus, obstacle-fall wording. Inipit grants score bonus without multiplying spendable bank coins. Exact revive progression above. |
| Power-ups | Existing enum names and integer values retained for save compatibility. Inipit Rush, Ensaymada Magnet, Kalesa, Salakot Shield, Fiesta Marching Band. Shield has no duration upgrades and blocks fatal hits, pothole trips and side bumps. Band clears traffic ahead. |
| Kalesa | Supplied textured Meshy source reduced from 968,094 to **24,000 triangles**, one material, 2048 texture. Unity bounds approximately **1.8 × 2.25 × 3.92 m**. Existing reusable riding controller now loads the Kalesa rig, seats prepared skins, restores them on exit, gives a **10-second base ride**, speed/invincibility and item attraction. Random spawner allows at most one Kalesa spawn per lap. |
| Power-up art | New rounded Inipit (1,316 tris), Ensaymada (8,636), Salakot (2,676) and brass-band trumpet/music-note pickup (3,740), with rendered icons. Existing art retained; runtime pickup visuals and shared UI icon references use new assets. |
| Run goals | Existing `RelicSetHUD` extended into landmark x/3 slots, Next hint, deferred-photo label, LAP display, permanent x/7 collection and Knowledge Streak display. Actual timed effects use shrinking bars and final-two-second flash; Shield says 1 HIT. |
| Toasts | Existing `RelicToastUI` now owns one non-blocking queue for pickup facts, set completion, laps, start banner and power-ups. Fact seen-state records only after a full readable interval. |
| Laps/Ledger | Existing zone loop trigger drives LAP 01/02 and completed laps, with duplicate/start-crossing protection and partial debug-lap handling. New `MalolosLedger_v1` stores runs, distance, laps, quiz accuracy/streak, best relic run and mission milestones. Knowledge x1/x2/x3 is reserved for delicacies; it does not multiply coins, tokens or +500. |
| Missions/tutorial | Goals are run 500 m with a relic, complete 3/3, pass a quiz and unlock 3 Album entries. Missions opens the Ledger. Tutorial describes the educational loop, currencies, power-ups and current revive prices. |
| Content/Album | Seven set definitions/catalog entries with 3 sourced VERIFY facts and 2 questions each. Five have existing world-zone bindings: STI, Barasoain, Casa Real, Cathedral and Women of Malolos. Santa Isabel and Marcelo have `roadZoneIndex = -1`. Existing Album route now has seven discovery/fog pins, preserves legacy Relics navigation, and clearly marks missing photographs/pending stops. |
| Random spawning | Reuses `RoadSpawner` pooling, zone profiles and hazard rules. Relics randomize near authored legacy landmark centers, deduplicate uncollected pieces, reserve coin clearance, avoid nearby hazards, and retain per-run progress across laps. Planned traffic cannot cross zone/lap boundaries using an old zone profile. Pooled objects are explicitly assigned to their spawner's gameplay scene. |
| Protected strips | Collection-only exceptions permit the matching landmark's learning strip and old relic strip. Women of Malolos also uses the existing SouthStreet learning leg after its real corner. Hazard exclusions, construction and corner protection remain. Short-road collection cadence was adjusted so Casa Real has three opportunities. |
| Wardrobe | Light cream presentation, simpler usable categories, full-set grid, preserved female outfit/Flowers choices. Placeholder Hair/Accessories/Shoes/Bag and empty Casual/Event filters removed from visible navigation. Preview restores the bind pose and model facing before relaxing arms. |
| Settings/previews | Saved shadows control uses a runtime copy of the URP asset; authored pipeline is not edited. Optional pause-at-landmark freezes/resumes the real-time showcase. Relaxed quiz mode remains. Unity top menu adds **UI Preview > Education > My Ledger** and **Goal HUD > Power-ups and Lap 02**; existing set, quiz, Album and wardrobe previews remain. |

## Test status — distinguish passed evidence from unfinished final checks

1. **Last comprehensive successful run: 230 assertions**, including all five real-scene collection sets reaching 3/3, three completed sets receiving three quizzes, +1000/two tokens for two correct answers, lap duplicate protection, shield/no coin multiplication, Ledger/mission persistence, shadow toggle, pause/resume showcase, and prepared Student/Female Student/Singkaban Kalesa contact fits. Native UI captures exist at 760×1350 and 760×1688. See `Validation/CORE_REGRESSION_RESULTS.txt`.
2. Subsequent refinements scope Shield's 0.15-second multi-collider grace to the **same obstacle**, and add the original bug's **three Game Over → Menu → Play cycles** to the suite. **These final combined checks are not yet rerun successfully.**
3. The first lifecycle attempt failed because the validation fixture temporarily disabled the open MainMenu roots before entering Play. Unity reused that unsaved scene snapshot on reload. The helper now restores the original root activation flags in newly loaded runtime copies. **Do not “fix” this by overwriting the user's authored scene/root flags.**
4. A final helper event-delegate compile error was repaired (`UnityAction<Scene, LoadSceneMode>`). Both runtime and Editor Roslyn compiles now pass, and Unity successfully loaded `CoreCompletionValidation` after refresh. `Validation/RESULTS.txt` still contains the earlier lifecycle failure; it is not a fresh final result.
5. MCP checkpoint: **not playing, not compiling, bank = 0**. MainMenu is open and **dirty**. Preserve that unsaved state; do not save/discard it blindly. The exact known empty validation scene was closed. Both saved scene files and protected female/Flowers/legacy-manager files match the before hashes in `Validation/PROTECTED_FILES.json`.

## Exact next steps

1. **Correct the known Kalesa shop-duration mismatch before APK:** gameplay/HUD uses 10s, but `MainMenuManager.powerUpBaseDurations` and the Shop fallback still contain the legacy 5s ride value. Reuse an authoritative base duration or override only the ride entry; preserve serialized hand edits and existing upgrade keys. Add a check that the shop's displayed Kalesa duration matches gameplay/upgrades.
2. Rerun the final combined `CoreCompletionValidation.Run()` through Unity MCP. It now includes core checks, actual world slots, native captures and three real menu/play cycles. Confirm the latest Shield distinct-obstacle test and the lifecycle fixture correction pass. Original saves are snapshotted/restored by the helper. Do not rely on old screenshots/reports as fresh proof.
3. Check the existing MainMenu dirty state and current UI preview without discarding hand edits. After validation, verify only one player and fresh 0/3 sets after each actual menu/play transition; verify no new Console errors and original coin bank stays zero.
4. Then call **`CodexCoreTestBuild.Queue()`** in Edit Mode. Android support is installed, active target is Android, backend IL2CPP, and both MainMenu/GamePlay are enabled. The queued helper builds a Development APK at:
   `C:/Users/DON/Blender Projects/ChatGPT/Capstone_Core_Completion_v01_codex_version/Build/MalolosRush_Core_Test_v01.apk`
   It writes `STATUS.txt` and `BUILD_REPORT.txt`; it refuses to overwrite an existing versioned APK. **No new APK exists at this checkpoint.**
5. Verify build success and APK file/hash, update this handoff's status, and give DON the APK and a concise device checklist. Device FPS, notched-phone safe area, real run difficulty and full-route balance are not yet verified.

## Still pending content/assets — do not fake completion

- Santa Isabel/Marcelo approved world placements, as DON explicitly deferred them.
- Six real Album photographs/credits and appropriate game render art. Only the existing Barasoain card currently has its sourced real photograph. New entries clearly show PHOTO PENDING.
- Final team review of VERIFY facts. Women petitioner counts conflict between historical markers, so no question tests the count. STI's 1983 **network** founding is not the unknown Malolos campus opening year. Casa Real's Spanish-era office/printing uses have NHCP sources in the data.
- Approved full new male skin FBXs, their fit/clipping checks and final token prices. Placeholder definitions remain locked/model-pending; no invented complete meshes or free purchases.
- Final Presidential content checklist approval after all seven milestones are actually available; preserve old matching 9/9 compatibility and no photo gate.
- Unique relic-piece meshes for the additional sets (currently reuse the existing glowing three-piece visual kit), horse gallop/wheel animation and deeper band presentation/audio are art polish still to finish. The supplied segmentation FBX was inspected but not rigged or installed as a replacement.
- Separate photo puzzles and drag-stamp quiz polish remain later work. Tap quizzes are the functional defense flow. Food currency/delicacy pickups remain deferred; Ledger does not invent food totals.

## Files and delivery locations

- **Live Unity:** `C:/Users/DON/Endless_Runner`.
- **This versioned delivery:** `C:/Users/DON/Blender Projects/ChatGPT/Capstone_Core_Completion_v01_codex_version`.
- `Source/`: snapshot of installed scripts and assets; `Backups/`: originals preserved before editing; `changed_files.json` / `FILE_MANIFEST.json`: file inventory/hashes.
- Main script groups: `GameManager`, `PlayerController`, `GuardController`, `RoadSpawner`, `LandmarkZoneManager`, `CoinCollectible`, `PowerUpManager`, `PowerUpPickup`, `PowerUpUpgrades`, `PowerUpEntryUI`, `RelicPickup`, `RelicRunProgress`, `RelicSetPiecePickup`, `RelicSetDefinition`, `RelicAlbumCatalog`, `RelicToastUI`, `RunLedger`, `LearningSettings`, `LearningShadowRuntime`; existing UI builders for HUD/Game Over/Album/Wardrobe/Shop/Missions/How To Play/Settings; existing `MotorcycleRideController` and Editor `UIPreview`.
- New art lives under `Assets/MalolosRush/Art/PowerUps/KalesaCore_v01` and `MalolosThemes_v01`. Data uses existing `Data/RelicSets` and `UI/Resources/RelicAlbumCatalog.asset`. No world scene geometry was rewritten.
- Editable Blender sources, source inspection, renders and model reports: `Kalesa/` and `PowerUpThemes/` in this delivery. Original supplied files remain at their Downloads paths.
- `CONTENT_REVIEW.json`: exact draft facts/questions/source URLs for the six added sets.

**Do not rerun the one-time `stage_*.py` / `prepare_*.py` scripts over the installed project.** Some are preparation transforms, not idempotent installers. Continue editing the live project with fresh backups. The intended executable follow-up tools are the Unity validation and APK builder above. No Git operation has been performed.
