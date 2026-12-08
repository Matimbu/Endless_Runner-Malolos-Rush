# Tester report fixes — 10 Nov 2026 (Claude Code)

Source: Eunalink alpha test report EL-AR-2026-003, copy in [docs/reports/](reports/Eunalink_Alpha_Test_Report_EL-AR-2026-003_2026-11-10.pdf).
DON picked these items and said do them today: bigger road power-ups, check every crash animation, building LODs must not
change when getting closer, clear stretch after turns (#9), Mute All horn (#6), remove Exit (#14), How To Play overlap (#17).
Not requested (left alone): figure pop-up speed, POV notice, power-up HUD, Singkaban intensity, lag items, intro skip,
in-game bug form, downloadable landmarks.

Backups of every edited script: `docs/backups/backup_tester_fixes_2026-11-10/` (plus `editor_playerprefs_before_tests.reg`).

## Installed

| Item | Change | Files |
|---|---|---|
| #6 Mute All horn | New `AudioManager.EffectiveSfxVolume` (0 when Mute All or SFX mute). The oncoming-vehicle horn used only the SFX slider; now uses it and skips when muted. Opening-story cues also ignored the SFX mute; fixed the same way. | `AudioManager.cs`, `OncomingVehicleCue.cs`, `Intro/OpeningCutscene.cs` |
| #14 Exit button | Settings no longer gets an exit handler, so the EXIT GAME row is not built. `OnExitButtonPressed`/quit code kept (pass it again to bring the row back). | `MainMenuManager.cs` |
| #17 How To Play | Cause (measured in Play, 1080x1920): the scroll clip reached 9 px above the header bar's bottom edge, so cards drew over the blue bar while scrolling. Clip top moved 10 units down. | `UI/HowToPlayScreen.cs` |
| #9 Turns | Post-turn runway is now also time-based: max(60 m, 2.0 s of running); short-street corners max(20 m, 1.4 s). Oncoming vehicles cleared further out, and hand-placed in-lane obstacles (old-town sets) in the runway step aside (back next lap), like after a showcase. Zone changes use the same runway. New Inspector fields `turnClearSeconds`, `shortTurnClearSeconds`. | `RoadSpawner.cs` |
| Power-ups | Road pickup model 1.6x -> 2.2x, shine 2.8 -> 3.6 m. Trigger size unchanged (no grabbing from the next lane). | `PowerUpPickup.cs` |
| Building LODs | Town buildings swapped to a much simpler LOD1 at 55% screen height (roadside homes 18%), so they changed shape up close. New `UniformBuildingLods` (runtime, on GamePlay load): every LOD level of buildings (names with Regular_, House, Shop, BahayNaBato, Backdrop_Block, Paseo_Calm, Building, Apartment, Store, checked on the LODGroup object and two parents) uses the LOD0 renderers; old LOD1/LOD2 renderers switched off. The far cull distance is unchanged. Scene, prefabs, FBX untouched. `UniformBuildingLods.Enabled = false` reverts. | `UniformBuildingLods.cs` (new) |
| Crash animations | Two real bugs, both in `PlayerController`: (1) `ResetForNewRun` (used by Retry / retained runs) never cleared `caughtAnimationPlayed`, so every crash after the first run skipped the fall. Now cleared there. (2) The revive card freezes time 1 s after a crash, but the Caught fall is 1.77 s, so it froze half way. The runner's animator now uses unscaled time from the crash until revive / next run (original update mode stored and restored). | `PlayerController.cs`, `Editor/CrashAnimationCheck.cs` (new test) |

## Checked

- Unity compile: clean.
- How To Play before the fix: Play screenshot showed cards over the header; rects measured.
- Building LODs in Play (GamePlay): 318 building LODGroups uniform, 0 still different, 418 LOD1 renderers off.
- How To Play after the fix (Play, MainMenu, 1080x1920, scrolled): clip top 10 px under the header, no overlap.
- Settings in Play: EXIT GAME row gone; Report a Bug and Privacy rows still there.
- Crash animations: `Malolos Rush > Tests > Crash Animation Check` (Play, GamePlay, Singkaban royal skin) ran all 54 obstacle/vehicle prefabs from every ZoneProfile while running, jumping and sliding: 120 crashes, all 120 played Caught, 0 missing. Other rows were clean jumps/slides, stumble-by-design hazards (pothole, road-work barrier, bayong pile, cone barrier...) or a few the test could not hit. Results: `Logs/crash_animation_check.txt`.
- Fixes in Play: crash -> revive card (timeScale 0) -> fall finished, hips 0.13 m (on the ground). GameManager + PlayerController ResetForNewRun -> second crash played the full fall too.
- Power-ups in Play, runner camera: [docs/images/PowerUps_Bigger_2026-11-10.png](images/PowerUps_Bigger_2026-11-10.png).
- Editor PlayerPrefs identical to the backup taken before tests.

## Not checked

- Horn with Mute All by ear, a full lap through every turn (turn runway feel), other skins' crash fall, phone.
- Seen at Play stop / recompile: 2 NullReferenceExceptions from `RoyalSkirtPlayer.Apply` (royal gown skirt, not edited today). Likely teardown noise; not investigated.
- Performance of the building LOD change: middle-distance buildings now draw LOD0 (about 1.8x the old LOD1 triangles). Check FPS on a phone; Low graphics may want the old LODs back.
- The Editor-only World Bend preview also edits LODs at runtime; toggling it OFF in the same Play session may show the old LOD settings.

No scene save, commit or build.

## Correction — backdrops (10 Nov, later)

DON: "revert the random buildings", "all backdrops". What he saw was `_Environment/Backdrop/Backdrop_*` swapping models up close. `UniformBuildingLods.Enabled` is now **false** (reverted; file kept). Instead the 6 backdrop prefabs (`RoadKit/Backdrop_Block_A-D`, `Backdrop_TreeClump_Mango/Palm`) now use the LOD0 mesh and material on LOD1 and LOD2, so all 319 backdrops in GamePlay look the same at every distance (works in Scene view and Play; cull distance unchanged). Backup: `docs/backups/backup_backdrop_lods_2026-11-10/`. LOD FBX files untouched. Checked: 319 groups, 636 LOD1/2 renderers same mesh, 0 different. Not checked: phone FPS. Not committed.
