# APK builds: which file came from which code

Newest first. Every APK is built from the commit named in its row; the only uncommitted files at build time were unrelated (TextMeshPro font assets, URP global settings, scratch folders).

| Built (local time) | File | Type | Developer Mode default | Commit | Size (bytes) | SHA-256 |
|---|---|---|---|---|---|---|
| 10 Nov 2026 00:11 | `Builds/Android/MalolosRush-Capstone-Release.apk` (v0.4.7, code 11) | **Release, for testing/survey (fresh start)** | OFF (no `BuildFlavor.txt`) | `706e9a8` **plus uncommitted working-tree changes** (reels, UI, skins work in progress; Shop "All upgrades maxed!" star-box fix) | 442,524,494 | `194bc3a18315cb477d9c35ebe9f0b614cc2601d25b79a7d11c2cd772c46abccc` |
| 9 Nov 2026 16:58 | `Builds/Android/MalolosRush-Capstone-Release.apk` | **Release, for the survey and defense** | OFF (no `BuildFlavor.txt`) | `007f0f3` | 426,015,762 | `86d98519faac5ede3d41c811959941188ac954519d12c2d3aefaa79cb5d65613` |
| 9 Nov 2026 16:40 | `Builds/Android/MalolosRush-Tester-Release.apk` | Release, tester (own phone) | ON by default | built just before `007f0f3`, same code except the quality guard script | 425,988,118 | `1adfb482f030b561c1dd8106dfcb18a525495b38592e2d9ddf1e20a6edb578a2` |
| 9 Nov 2026 16:28 | `Builds/Android/MalolosRush-Tester-Debug.apk` | Development, tester | ON by default | before `007f0f3` | 560,938,306 | `fe0e2a6c6c70d8e6d4c3ad954da37c2175bbb03897494b760fb7ceeaa8bd52e2` |

v0.4.7 button check (Editor Play mode, 9-10 Nov, `Assets/MalolosRush/Editor/ButtonAuditTool.cs`): every menu screen opened; all buttons wired; Settings toggles, Privacy/What's New, Profile (name, Customize, Power-Ups, High Scores), Ledger tabs, Museum tabs/chevrons/unlocked cards, Wardrobe Details, Stamp Book page, all 11 Back buttons, Tap to Run, Pause, Continue (countdown), Pause > Main Menu, revive timeout, Game Over Leaderboards/Retry/Menu pressed with 0 errors. Not pressed: Exit, Sign in/out, Developer Mode, Report Bug (email), Buy/Equip, Watch reel, REVIVE. Not tested on a phone. The build log showed one editor-side URP `MissingReferenceException`; the Mobile quality level still uses `Mobile_RPAsset`.

How to rebuild (Unity menu): `Tools > Malolos Rush > Build Online Test APK (Release, for the survey)` for the survey APK; `Build Tester APK (Developer Mode on)` / `Build Tester APK (Release speed test)` for tester builds. Install over USB with `adb install -r <file>` (see `docs/INSTALL_GUIDE.md`).
Measured on a Redmi (Helio G99, LOW graphics): Development build about 52 fps, Release build about 59 fps (see `PERFORMANCE_DEBUGGING_HISTORY.md`). Not yet tested on a Realme C100.
