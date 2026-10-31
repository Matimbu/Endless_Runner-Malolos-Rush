# TEST RUN (Developer Mode only) — added 31 Oct 2026

**What:** a **TEST RUN** toggle at the bottom of the DEVELOPER MODE area in Settings. It only appears while Developer Mode is on, and turning Developer Mode off turns it off (`TestRun.Active` = Developer Mode AND the toggle).

**A test run (sequence rewritten 31 Oct 2026, per DON):**
- tests the power-ups ONE AT A TIME, in this order: **Salakot Shield** (CrowdEvasion), **Inipit Rush** (CobraEnergyDrink), **Ensaymada Magnet** (CoinMagnet), **Singkaban Festival** (Ambulance), **Kalesa** (Motorcycle). Each is placed 45 m ahead only after the previous one's effect has ended (`PowerUpManager.IsActive`; the shield, which has no timer, ends after 8 s or when it blocks a hit). A pickup that is missed is spawned again ahead. Random power-ups are blocked during a test run.
- after all five, the 3 relic pieces of the current zone's set (otherwise the first set) are placed, one every ~2.5 s. Random relic spawns wait until then. Code: `RoadSpawner` TEST RUN region (`UpdateTestSequence`, `SpawnTestPickup`, `SpawnTestRelic`, `TestStatus`); started from `Start()` when GamePlay starts alone, from `ResetForNewRun()` in the menu flow. Pickups are not placed inside the 45 m before a corner; they wait until the road is straight.
- the bottom label shows the current stage (e.g. "Power-up 2/5: Inipit Rush (grab it)").
- spawns only ~1 in 12 spawner coins (`SpawnCoin`). Hand-placed scene coins (e.g. `FlyoverStretch_Fixed`) are untouched.
- skips the opening story (`OpeningCutscene.AutoPlayDue`).
- shows "TEST RUN - nothing is saved" at the bottom centre (`DevFpsOverlay`).

**A test run NEVER saves.** Every writer checks `TestRun.Active`: `RunLedger.Save`, `RelicWallet.TryAwardQuiz`, `RelicAlbumProgress.TryUnlock`, `RelicManager.CollectRelic`, `ScoreDatabase.Save` (leaderboard + upload), and in `GameManager`: the run ledger, the revive coin charge, best score, total coins, `ScoreDatabase.Save`/`SyncNow` and the leaderboard card.
**Any new code that saves progress, score, coins, tokens or relics MUST check `TestRun.Active` first.**

**Verified 31 Oct 2026 (Editor):** with an auto-driver (invincible runner, 6x game clock, pickups triggered in code) the full sequence ran Salakot -> Inipit -> Ensaymada -> Singkaban -> Kalesa -> 3 relic pieces (set completed 3/3), nothing spawned early, and TotalCoins / HighScore / RelicTokens / run-ledger were byte-identical afterwards. Also verified earlier: a normal game over during a test run saves nothing. NOT verified: physically driving through each pickup by hand, the Kalesa/Singkaban visuals, or a phone/APK.

Files: `Scripts/TestRun.cs`, `Scripts/RoadSpawner.cs` (TEST RUN region), `Scripts/UI/SettingsScreen.cs`, `Scripts/UI/SettingsIconGraphic.cs` (flask icon), `Scripts/DevFpsOverlay.cs`.
