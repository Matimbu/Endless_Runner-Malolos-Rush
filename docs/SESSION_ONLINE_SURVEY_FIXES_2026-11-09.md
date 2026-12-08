# Online, survey and Developer Mode fixes — 9 Nov 2026 (Claude Code)

Commit `99b2d07` (pushed 9 Nov) holds the menu cleanup, WIKI MALOLOS page and Codex's cloud save. Everything below is **uncommitted** after that commit unless it says otherwise.

## DON's requests and rules
- Make the game fit the evaluation survey (ISO/IEC 25010 template stays as is; the game adjusts). No difficulty levels; audio settings + phone volume rocker count as the accessibility answer.
- Fix: signed-in phones showed an empty online leaderboard; save run earnings when the app is interrupted; privacy notice; version row; Firebase anti-cheat; auto-sync (no SYNC button needed).
- **Developer Mode rule (DON):** "unlock all" always wins; no reset, sync or restore may undo it. Written at the top of `Scripts/AdminMode.cs`.
- New app icon: the runner-in-Malolos art DON supplied.

## What changed
- `Leaderboard/OnlineAccounts.cs`: the public top-5 board is fetched first in `SyncRoutine` (it used to be skipped when the token/profile step failed or no username existed); board failure shows its HTTP code; `Guarded` now logs the exception it used to swallow.
- `Leaderboard/LeaderboardUI.cs`: opening the board always calls `FetchBoard()` then `SyncNow()`.
- `GameManager.cs` + `MainMenuManager.cs`: an interrupted run journals coins and relic keys on `OnApplicationPause` (`PendingRun*_v1` keys); `GameManager.RecoverInterruptedRun()` banks them once at next launch; cleared on game over and on reset. Revive/score maths untouched.
- `Leaderboard/CloudSave.cs`: auto-approves the two safe prompts (new account takes this device's progress; another device restores the cloud save, rate-limited to once per 120 s). Conflicts and invalid data still need the player. Exceptions are logged.
- `Leaderboard/CloudSaveData.cs`: `Apply` skips the equipped skin, outfit and headwear while Developer Mode is on.
- `AdminMode.cs`: rules 1-5; default ON only if the build contains `Resources/BuildFlavor.txt` = `developer` and the player never toggled it.
- `HeritageReels/HeritageMuseumCatalog.cs`: Developer Mode is checked first, so key-priced exhibits unlock too (Editor check: 17 of 18 locked with it off, 0 with it on).
- `Editor/TesterApkBuild.cs` (new, menu Tools > Malolos Rush > Build Tester APK): same app ID and debug key as the capstone build, writes then deletes `BuildFlavor.txt`, output `Builds/Android/MalolosRush-Tester-Debug.apk`. `Editor/FreshDataApkBuild.cs` does the same for its separate fresh-data app ID.
- `UI/SettingsScreen.cs`, `UI/InfoPopup.cs` (new), `Resources/InfoPages/Privacy.txt`, `Changelog.txt`: PRIVACY NOTICE and VERSION rows with scrolling popups. Edit the two text files, not code.
- `backend/firebase/` and `backend/firebase-capstone/database.rules.json`: score must be <= distance*3 + coins*200 + 100000, play time not in the future or before 2025, and not older than the previous best. DON deployed the capstone rules; the public board read returned HTTP 200 and the unfiltered read 401.
- App icon: `UI/AppIcon/AppIcon_Poster_1024.png`, `..._Adaptive_Back.png`, `..._Adaptive_Fore.png` replaced in place (same meta).
- `PEPreview_Source_v17` and `v18` moved from `Skins/Resources/` to `Skins/PreviewSources/Archive_NotShipped/` (unused by skin data; they were shipped in every build).
- `docs/INSTALL_GUIDE.md` written.

## Backups
`docs/backups/backup_leaderboard_fix_2026-11-09/` (all changed C# files, rules, SettingsScreen), `docs/backups/backup_app_icon_2026-11-09/` (old icons + the new source image).

## Checked
- Unity compiled with no errors after each change. Play mode: Settings popups open, scroll text exists, close back to Settings, Back goes Home.
- Phone (Redmi 24117RN76G, USB): tester APK installed 14:15; DON confirmed the nubi / uuu / nubi account switch works.

## Not checked / open
- On a phone: interrupted-run recovery, auto-sync prompts, privacy popup layout, Museum dev-mode fix, the new icon and the size saving (a rebuild with these was started at the end of the session).
- The "Play does not respond after dragging a volume slider" report on the phone could not be reproduced in the Editor and the phone log showed no error; treat as unconfirmed.
- Still to do: delete-my-data (touches Codex's cloud-save sessions, do it with care), music credits and track choice (needs DON's sources and licences), a release build.

## Must be preserved
- Developer Mode rules (never uploaded, never reset by sync; fresh-data tester builds start with it ON).
- `Resources/BuildFlavor.txt` must never stay in the project.
- Do not rerun `Editor/PEPreviewSourceV17.cs` / `V18.cs` (they recreate the folders in Resources).
- DON's uncommitted `UI/Fonts/*.asset`, `ProjectSettings/QualitySettings.asset` and `Assets/Settings/UniversalRenderPipelineGlobalSettings.asset` changes were deliberately left out of commit `99b2d07`; ask who made them before committing.

## Addendum (9 Nov, late): pause, Developer Mode road and phone performance
- `LandmarkShowcaseManager.ResumeFromPauseMenu()` + call in `GameManager.ResumeRoutine`: pressing the HUD Pause button while a landmark card was frozen for reading, then CONTINUE, left the run frozen (time scale 0). CONTINUE now also ends the reading pause.
- `GameManager.AutoPause()`: the run opens the pause menu when the app loses focus or is paused (calls, Home, notification shade). Skipped in the Editor.
- `RoadSpawner.cs`: `testRunActive` was `AdminMode.UnlockAll`, so Developer Mode ran a power-up test sequence whose `ClearTestArea` removed cars and obstacles around each test pickup and skipped side-jam traffic. It is now `false` (Developer Mode = unlock-all + FPS only, as TestRun.cs and DON's rule say). Backup: `docs/backups/backup_pause_fix_2026-11-09/`.
- `VehicleMover.SafeClosestPoint`: `Collider.ClosestPoint` on non-convex mesh colliders logged a warning every call and returned the query point; it now falls back to the collider bounds.
- `GraphicsQuality.DefaultLevel()`: weak GPUs (Mali-G3x/G5x/T, PowerVR, old Adreno) or < 4.5 GB RAM start on Low when no level was saved.
- Phone measurement (Redmi MT6789, 120 Hz screen): menu held ~58 fps; main thread ~35-43% of one core, so not CPU-bound; log shows "Vulkan: Too much vertex data per render pass". No gameplay frame timing captured yet. Next experiments: gameplay timing with the FPS overlay and a screen recording (ffmpeg showinfo works), then Vulkan vs OpenGL ES 3, then fewer bend subdivisions.
- Not checked on a phone: the pause fix, auto-pause, the road fix, the quality default.

## Addendum 2 (9 Nov, evening): the real cause of the phone lag, and reel loading
- **Cause found:** `ProjectSettings/QualitySettings.asset` had lost the Mobile quality level's `customRenderPipeline` (it was null; likely GraphicsQuality's runtime pipeline copy was saved while in Play). Builds therefore fell back to the default `PC_RPAsset` = Deferred rendering, SSAO, HDR, depth + opaque textures, 4 shadow cascades. On the Redmi (Mali-G57) the phone log showed `[Perf] ... CPU main ~9 ms, GPU 24-41 ms, only 66-229 draw calls and 9k-230k triangles`: GPU-bound, not geometry-bound. The level is now set back to `Mobile_RPAsset` (forward, no SSAO/HDR/depth/opaque texture, 1 cascade). The committed HEAD version already had it (plus a PC level that is no longer needed). Before/after numbers: see the next entry once measured.
- `DevFpsOverlay.cs` now shows CPU/GPU ms and draw call/triangle/vertex counts and logs them every 5 s as `[Perf]`; `PlayerSettings.enableFrameTimingStats` is on.
- **Reel loading screen:** `HeritageReelPlayer.PlayWithLoading` (new `HeritageReelPlayerLoading.cs`, `ReelLoadingOverlay`) shows "LOADING REEL" with a progress bar and builds the stage over a few frames; used by `HeritageReelsScreen` and `RelicAlbumCard`. Editor tools still use the synchronous `Play`. Checked in the Editor with Casa Real (overlay visible at once, ready after 0.66 s, overlay removed). Not checked on a phone. Casa Real's stage has 1,465 parts and is the heaviest reel.
- TO DO: guard so the Mobile level cannot silently lose its pipeline again; measure the Mobile pipeline on the phone; audit all reels on the phone.
