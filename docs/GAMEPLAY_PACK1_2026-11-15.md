# Gameplay pack 1 — 15 Nov 2026 (Claude Code)

DON asked for more in-run interactivity for the re-demo (panelist: "add power-ups and challenge"). Plan: pack 1 (Jump Boots, Double Pera, Jump Pad), then Heritage Showcase upgrade + Tanong Gate (lane-answer boards, age-band slider, picture answers), then Singkaban Beat + run goals, then balance/test/build. Age: **band only, stored locally, never uploaded** (DON agreed).

## Installed (code only, compiles; NOT tested in Unity — Unity MCP was not connected)
- `PowerUpType`: `JumpBoots`, `DoublePera` appended at the END (values 5, 6; saved 0-4 unchanged).
- **Tsinelas Boots**: `PlayerController.SetJumpHeightBoost` (take-off speed x sqrt(boost), same gravity). `PowerUpManager.jumpBootsHeightMultiplier` = 1.5. Reset on expiry, game over and `ClearActivePowerUps`.
- **Double Pera**: `GameManager.AddCoinPickup` doubles the coin value while `PowerUpManager.IsDoublePeraActive`.
- Durations use the existing 3-6 s upgrade table (`PowerUpUpgrades`); display names added. They are NOT yet in the Shop upgrade list.
- Placeholder pickup look (`PowerUpPickup.BuildPlaceholder`): green boots / gold "x2" coin. Real art: drop prefabs at `Resources/PowerUpThemes_v01/5` (boots) and `/6` (pera).
- `Editor/GameplayPack1Installer.cs`: menu **Tools > Malolos Rush > Gameplay Pack 1 > Install Boots + Double Pera** makes `PowerUp_JumpBoots/DoublePera.prefab` (copies of CoinMagnet) and adds them to every ZoneProfile that has its own power-up list. Safe to re-run.

## Checked in Unity (15 Nov, Unity MCP back)
- Compiles, 0 errors. Installer ran: `PowerUp_JumpBoots` / `PowerUp_DoublePera` prefabs exist with the right type.
- All 6 ZoneProfiles have EMPTY power-up lists (they inherit the list on `RoadSpawner` in `Assets/Scenes/GamePlay.unity`), so the installer added nothing to them. The two entries were added to that scene list instead (5 -> 7 entries) and GamePlay was **saved**. Backup: `backup_gameplay_pack1_2026-11-15/GamePlay_before_pack1.unity`.
- Play probe: normal jump 1.61 m / 0.59 s air; Boots jump 2.44 m (1.52x) / 0.82 s air; Boots expire and boost returns to 1; Double Pera: +1 coin gives 2. Total coins 2890 before and after.
- Not checked: the pickups visually on the road, hitting an overhead slide gate with Boots, a real phone, how often they spawn.

## Jump Pad (15 Nov, built after DON approved the side-view sketch)
- `Scripts/JumpPad.cs` (trigger, `launchHeight` 3.2 m, 6 "AirCoin" children re-placed on every enable for the current speed), `PlayerController.LaunchFromPad` / `PadAirTime`, `Editor/JumpPadBuilder.cs` (menu **Tools > Malolos Rush > Gameplay Pack 1 > Build Jump Pad Prefab**, rebuilds `Prefabs/JumpPad/Obs_JumpPad.prefab` in place).
- `RoadSpawner`: new `jumpPadPrefab` field (set in GamePlay, scene saved), `JumpPadStep` (first pad ~350 m, then every 450-700 m, never in the oncoming lane, only where the flight path is clear), `padZones` + a `Plan` guard so no hazard is planned inside the flight path, a coin block so no ground coins sit under the air coins, new `SpawnCategory.Feature` (appended last; pads do not use the power-up schedule).
- Play probe: launched, peak 3.06 m, 0.82 s in the air at 19.6 m/s, 6 of 6 air coins collected, no game over.
- Natural spawn (Play, invincible runner): first pad at ~378 m in the centre lane. A first test run showed only one pad in 1,116 m: the scheduler tries once per spawn row and also refused any spot whose 28 m flight window touched a NoSpawn box. Fix: only the pad's own spot is checked against NoSpawn. Re-test at 3x time scale: 2 pads placed in 1,015 m, each on its first try (about one per 450-700 m). Counters in `SpawnDiagnostics`: "pad: due row", "pad: no open lane", "pad: lane has a row", "pad: no-spawn zone", "pad: hazard in flight path", "pad: plan refused", "pad: placed", plus "jump pad flight" (hazards refused inside a flight path).
- Not checked: a pad in a pattern-director zone with traffic around it, a real tap/swipe on a phone, how the launch feels, whether the runner animation looks right in the air (Jump trigger reused), sound (reuses the jump sound).
- GamePlay.unity: Unity's save also flipped 12 MeshRenderers from disabled to enabled (an Editor side effect, not DON's edit). Those 12 lines were reverted in the file; the scene diff is now only additions (2 power-up entries, jumpPadPrefab fields, jumpBootsHeightMultiplier, turnClearSeconds fields). **If Unity asks to save GamePlay, choose Don't Save** (my changes are already on disk).
- Test runs banked 6 coins; TotalCoins was set back to 2890 (HighScore 27825 untouched).
- Backups: `RoadSpawner_before_jumppad.cs`, `PlayerController_before_jumppad.cs` in `backup_gameplay_pack1_2026-11-15/`.

## Rooftop Run prototype (15 Nov, DON approved "roof prototype on one jeepney")
- `PlayerController`: `rideableRoofs` (on), `maxRoofHeight` 2.4 m, `roofForgiveness` .45 m, `IsRoofContact`, `IsOnRoof`. A **parked** vehicle (VehicleMover.IsParked) no taller than 2.4 m is safe to touch when the runner's feet are within .45 m of its roof; everything else still crashes. The runner already uses Unity's `CharacterController.isGrounded`, so standing on the roof needed no ground-check change.
- Prototype vehicle: `Art/Vehicles/GamePrefabs/12_Blue_Roof_Jeepney_Game.prefab` (one BoxCollider 1.84 x 2.09 x 7.0 m, roof 2.09 m). The e-jeep is 3.27 m: not rideable.
- `RoadSpawner`: new `roofJeepneyPrefab` (set in GamePlay, saved) and `padRoofChance` 0.6. After placing a pad, `JumpPadStep` may plan a parked Blue Roof Jeepney in the same lane centred at pad + 0.8 + (flight - 8) x 0.96, so the launch comes down on the roof (`allowInPadZone`/`planningJam` bypass the pad-flight guard and stop a jam column from adding a possibly too-tall vehicle behind it). The flight zone and coin block extend 14 m past the roof so the drop-off is clear.
- Play checks (invincible runner, staged pad + jeepney): launch peak 3.15 m, landed on the roof at y 2.17, stayed on it, jeepney NOT removed, no game over, then dropped off the back. Front hit with a normal jump (apex 1.75 m) into a parked jeepney: game over (fair). Screenshot of the runner on the roof taken from a temp camera.
- Not checked: a naturally spawned pad+roof combo (`pad: roof jeepney placed` / `refused` counters exist), landing with the Boots, running along a longer roof, phone feel, camera when high, coins on the roof (none yet), the roof run is short (7 m = about 0.35 s at 20 m/s).
- Backups: `PlayerController_before_roof.cs`, `RoadSpawner_before_roof.cs`, `GamePlay_before_roof.unity` in `backup_gameplay_pack1_2026-11-15/`. Temporary `Editor/TempRoofFrontTest.cs` was deleted after use. Test runs banked 15 coins; TotalCoins reset to 2890.
- Scene note: after the roof save, Unity again flipped the same 12 renderers; they were reverted in the file (one hunk first landed on the wrong line, fixed by hand). GamePlay diff vs HEAD is additions only.

## Roof hop (15 Nov, DON's idea from a marked screenshot: swipe from a jeepney roof onto the taller bus roof beside it)
- `PlayerController`: `TryRoofHop` (called from `ChangeLane`; only when `IsOnRoof`), `StartHop`/`EndHop`/`UpdateHop`. Rays down at the next lane at the runner (+1.2 m, +0, +2.6 m ahead) find a parked vehicle roof. Higher roof (up to `maxHopRise` 2.0 m): arc with apex .35 m above it and collisions with that vehicle ignored until the runner is above it (so its side wall never crashes the climb). Lower roof: snap-down at -9 m/s (a plain fall overshot the 7 m jeepney roof). No roof in that lane: the normal lane change (fall to the road).
- `roofHeightLimit` 4.2 m (renamed from `maxRoofHeight` so the old 2.4 value saved in GamePlay is ignored; no scene save needed). Heights: jeepney 2.09, minibus 2.83-2.94, e-jeep 3.27, bus 3.50, Biliwak 3.72, container truck 4.09. A pad launch (about 3.15 m) can now also reach a bus roof near its apex.
- Play checks (staged, not invincible): up-hop jeepney 2.10 -> bus 3.58, stayed on the bus (R), no game over; down-hop bus 3.58 -> jeepney 2.17, stayed on it, no game over. Temporary `Editor/TempRoofHopTest.cs` deleted.
- Not checked: a real swipe on a phone, a hop onto a lane where the vehicle is only partly ahead, camera while high, coins on roofs, natural spawning of side-by-side roofs (the spawner does not yet put a bus beside the pad jeepney).
- Backup: `PlayerController_before_hop.cs`.

## Roof combos + roof coins (15 Nov, DON: "Yes, roofs + coins")
- `RoadSpawner.JumpPadStep`: decides `wantRoof` first (`padRoofChance` .6). On MacArthur a roof pad goes in the RIGHT lane only (DON's rule: no stopped vehicle in the centre lane). After the roof jeepney is planned, `padRoofBusChance` (.6) plans a taller stopped vehicle in the neighbouring lane (`PickTallParked`: a vehicle from the CURRENT zone's own obstacle list with a roof of 2.5-4.2 m; only MacArthur lists have buses/e-jeeps), centred 2 m past the jeepney so its roof spans the jeepney's. Counters: "pad: roof jeepney placed/refused", "pad: roof bus placed/refused".
- **One exception to DON's MacArthur rule, switchable:** **DON decided: OFF (15 Nov), the MacArthur rule is kept; default is now false.** `roofComboCentreVehicle` (was ON) would let that bus stand in the centre lane, because the bus must sit beside the right-lane jeepney. OFF = rule kept, so no bus beside the jeepney on MacArthur (the roof-to-roof hop then only happens where other zones have tall vehicles: none do today). DON to decide.
- Roof coins: `JumpPad.Awake` clones `AirCoin0` into 6 `RoofCoin` children (prefab unchanged); `JumpPad.ConfigureRoof` (called from `RoadSpawner.SpawnItem` through the `padCombos` dictionary keyed by the planned item) puts 3 on the jeepney roof and 3 on the bus roof at standing height (roof + .95 m). Hidden again on every pooled re-enable. Ground coins are blocked along both roofs (`coinBlocks`) and later hazards are refused in both lanes (`padZones`).
- Not changed in the scene: new RoadSpawner fields have code defaults, so GamePlay needs no save for this step.
- Backups: `RoadSpawner_before_roofcombo.cs`, `JumpPad_before_roofcoins.cs` (taken just after the rewrite).

## Showcase photography + polaroid album (15 Nov, DON: showcase = photography, NOT a reel; polaroid layout B shown after the showcase through a button; add a top-down and a portrait angle)
- **Photos:** `Editor/ShowcasePhotoRenderer.cs` (menu Tools > Malolos Rush > Showcase Photos > Render Barasoain) renders each landmark's polaroid set from the open GamePlay scene into `UI/Resources/ShowcasePhotos/barasoain_1..6.png` (+ metas, sprite import set in code). Level cameras on a physical-camera SHIFT LENS (straight verticals), 24-85 mm lenses, 1200x800 (portrait shot 800x1200). Camera spots are INSIDE the plaza (the street side is fence, gate, poles, wires). The `Barasoain` array in that file is the recipe; edit it and re-render. Barasoain set: facade, from the plaza, rose window, convent arcade, from above (aerial, 70 m up, 62 deg), bell tower (portrait). Contact sheet: `docs/images/BarasoainPhotoSet_2026-11-15.png`; layout options: `docs/images/ShowcaseCollage_Mockups_2026-11-15.png`.
- **Data:** `Scripts/UI/ShowcasePhotoLibrary.cs` (landmark -> photos + labels + sourced facts). Facts only from `docs/REELS_LANDMARK_RESEARCH.md` items marked OK. Barasoain has 4 (Congress 15 Sep 1898; Aguinaldo's oath 23 Jan 1899; church burned twice before the 1885-88 building; the 200-peso bill) with their sources.
- **Screen:** `Scripts/UI/ShowcaseAlbum.cs`: built in code over a screen-space canvas in the shared 760-wide menu design units (`MalolosUI`). `ShowcaseAlbum.Offer(name)` shows a pulsing PHOTOS button (right edge, 8 s) after a showcase; tapping opens the polaroid album (6 tilted photos with labels; tap a photo = large view; tap the cream card = next fact; CONTINUE = resume). Opening uses new `GameManager.BeginOverlayPause()` / `EndOverlayPause()` (same freeze as Pause, no pause menu; resume uses the normal 3-2-1 countdown). `ShowcaseAlbum.DebugCamera` is a test-only hook (renders the album into a render texture).
- **Showcase:** `LandmarkShowcaseManager` now plays Barasoain as DON's two angles + a runtime aerial view (`Barasoain_AerialView`, -566,70,628, pitch 62) with the line "The church and its plaza, seen from above."; `Offer(landmarkName)` is called after Cleanup. Other landmarks are unchanged (2 shots) and have NO photo set yet, so they show no button.
- **Checked in Unity (Play):** album renders correctly into a 1080x1920 texture (looks like the mockup); button appears, album opens, run freezes (timeScale 0, paused), CONTINUE resumes (run moved 38 m afterwards); the real Barasoain trigger runs the showcase, auto-hold works, camera reaches the aerial (70 m, pitch 62), screenshot taken. Temporary test scripts deleted.
- **Not checked:** the PHOTOS button + album on a real phone (touch, notch, other aspect ratios), button after the REAL showcase end (the flow test froze on the aerial before the end), what the old facade auto-hold feels like with 3 shots, the other 5 landmarks (Cathedral, Casa Real, Bautista House, Bahay Paaralan, STI: need photo sets, sourced facts, positions inside their plazas), a portrait angle INSIDE the showcase (the portrait photo is only in the album for now).
- **UPDATE (same day, DON: "interactive photos", "quiz too", "show it right after the top-down, right or wrong then go back to running")**:
  - The album is now FLIP polaroids: tap a polaroid and it flips to its own sourced fact (one per photo, in `ShowcasePhotoLibrary.Photo`); a + on each photo opens it large; progress card "Facts found n / 6". The old tabs/fact-card idea was dropped.
  - NEW `Scripts/UI/ShowcaseQuiz.cs`: a quick 2-round quiz that plays INSIDE the showcase right after the last angle (for Barasoain: after the aerial), camera still on that angle behind it. Round 1 PUZZLE: a clue per photo ("the round window, up close"), tap the matching photo. Round 2 TRIVIA: one multiple-choice question (3 answers shuffled; first answer in the data is right) from `Set.quiz`, with its source. Right = +5 coins (`GameManager.AddCoins`); wrong shows the right one in green; SKIP leaves at once. Either way the showcase then finishes and the run resumes.
  - `LandmarkShowcaseManager`: after the last shot it sets `ReadingPaused` + timeScale 0, `yield return ShowcaseQuiz.Run(name)`, then restores `ShowcaseTimeScale` and carries on (camera return, runway clear, grace). `ReadingPaused` also holds the runner's input (existing rule).
  - Play test of the REAL flow (runner entered the Barasoain trigger): quiz appeared 2.2 s in (after the aerial), puzzle + trivia answered (one wrong on purpose, source shown), closed at 5.7 s, then showcasing false, timeScale 1, readingPaused false, runner moved 29.9 m; PHOTOS button present; two polaroids flipped (progress 2 / 6). Screenshots: `docs/images/ShowcaseQuiz_puzzle_2026-11-15.png`, `ShowcaseQuiz_trivia_2026-11-15.png`, `ShowcaseAlbum_flip_2026-11-15.png` (the empty dark bottom strip in them is a test-camera artifact, not the game).
  - Not checked: phone touch/notch/aspect ratios, the quiz on the OTHER landmarks (none have photo sets/questions yet, so they play as before), whether 2 questions feel too long (SKIP exists), the age-band slider (not built), coin farming (the quiz plays once per landmark per run).
  - Backups: `ShowcaseAlbum_before_flip.cs`, `ShowcasePhotoLibrary_before_flip.cs`, `LandmarkShowcaseManager_before_quiz.cs`.
- **UPDATE 2 (DON: "remove this [the PHOTOS button], and only one question first and later loop another generated questions")**:
  - The PHOTOS button is gone: `LandmarkShowcaseManager` no longer calls `ShowcaseAlbum.Offer`. `ShowcaseAlbum.cs` (flip polaroids) stays in the project, unused, in case DON wants it back (one line to restore the call after `Cleanup()`).
  - `ShowcaseQuiz` now asks ONE question per showcase. Pool per landmark = every photo's clue puzzle + every trivia question, alternating (Barasoain: 6 puzzles + 5 trivia = 11). The position is a tiny PlayerPrefs counter per landmark (`ShowcaseQuiz_<key>`, e.g. `ShowcaseQuiz_barasoain`), so each new run asks the next question and loops back to the first after the last. That key is the ONLY new save data from this whole pack; deleting it just restarts the rotation.
  - "Generated" = the questions are built from the landmark's data (clue per photo, quiz list), not hard-coded screens: adding a landmark's photos and quiz entries adds its questions automatically.
  - Play test (real Barasoain trigger, two runs): run 1 asked the puzzle, run 2 the trivia question "When did the Malolos Congress first meet at Barasoain?"; each showed exactly one question, no PHOTOS button, showcase ended, timeScale 1, runner moved about 24 m afterwards; counter 1 then 2. Counter reset afterwards; temp test deleted.
  - Backups: `ShowcaseQuiz_before_one_question.cs`, `LandmarkShowcaseManager_before_removing_button.cs`.
- **UPDATE 3 (DON: "next showcase, puzzle pieces para ma buo, 9 pieces, only 5 seconds")**: `ShowcaseQuiz` has a JIGSAW question. The landmark photo is cut into 3x3 = 9 `RawImage` tiles (uvRect), shuffled with `JigsawSwaps` = 3 swaps (6 pieces out of place, never starts solved); tap a piece, tap another to swap; a bar counts down `JigsawSeconds` = 5 s (starts 0.5 s after the board shows; bar turns red in the last third). Built in time: pieces lock, +`CoinsPerJigsaw` (10) coins. Time's up: pieces assemble themselves, "Time's up! Here it is.", no coins, no penalty. Both show the photo's own fact and source; SKIP works. Rotation order per photo k: tap-the-photo puzzle k, jigsaw k, trivia k (Barasoain pool = 6 + 6 + 5 = 17), so the SECOND showcase asks the jigsaw. Tune difficulty with the three constants at the top of `ShowcaseQuiz.cs`.
  - Play test (real Barasoain trigger): win path: 3 swaps solved it, +10 coins, showcase ended, ts 1, runner moved 23.9 m; time-up path: bar empty, pieces assembled, message + fact + source, 0 coins, run resumed (23.7 m). Screenshots: `docs/images/ShowcaseJigsaw_shuffled_2026-11-15.png`, `ShowcaseJigsaw_timeup_2026-11-15.png`. Rotation counter reset afterwards.
  - Open: 5 s for 6 misplaced pieces by finger is tight (3 swaps = 6 taps); easier = `JigsawSwaps` 2 or more seconds. Many tiles are plain sky, which is hard; not yet checked by a real player on a phone. Backup: `ShowcaseQuiz_before_jigsaw.cs`.
- **UPDATE 4 (DON saw the screen: "what is this? remove this ... the question is wtf tho")**: the tap-the-photo question is OUT of the rotation (`ShowcaseQuiz.IncludeTapPhotoPuzzle = false`; code kept). Reason: its clue fits several near-identical photos (e.g. "the church seen across the wide plaza" matched two). Pool per photo k is now jigsaw k, trivia k (Barasoain = 6 jigsaws + 5 trivia = 11); rotation index 0 = jigsaw, 1 = trivia (menu Malolos Rush > Showcase Quiz updated). Also fixed the clutter in his screenshot: the quiz background is fully solid (alpha 1) and `LandmarkShowcaseManager` hides the old name/history card (`showcasePanel`) before the quiz, so nothing of the old card or the HUD shows through. Checked in Play: first question = jigsaw, old card hidden, dim alpha 1, showcase ended, run resumed (25 m). New one-click menu: `Editor/PlayNearLandmark.cs` (Malolos Rush > Play Near Landmark + a window). Backups: `ShowcaseQuiz_before_removing_tapphoto.cs`, `PlayNearLandmark_before_quizmenu_change.cs`.
- Conflicting old trivia (Casa Real "1580s", women "twenty-one", Cathedral "1580"): FIXED 21 Nov (UPDATE 14).
- Backups: `GameManager_before_album.cs`, `LandmarkShowcaseManager_before_album.cs`.

## Not done yet (updated 21 Nov, see UPDATE 14)
- Jump Pad air coins: done (15 Nov). Shop rows + How To Play: done 21 Nov. Spawn rate: gates proven 21 Nov; power-up gap not measured alone.

Backup of changed scripts: `docs/backups/backup_gameplay_pack1_2026-11-15/`. No commit, no build, no scene or save changes.

## UPDATE 5 (15 Nov 2026): Tanong Gate (Knowunity-style lane quiz)
DON: "build the quiz, 3 options, the decision". A question banner (screen top) and three answer signs across the three lanes; the lane the runner passes through is the answer.
- Right = +12 coins (+4 per streak step, max +24 total), green sign, "TAMA!". Wrong = no coins, red sign, "MALI. It was X" + source, NEVER a crash.
- Files: Scripts/TanongGate.cs (gate + TanongHud banner, 15 sourced questions, only OK items from REELS_LANDMARK_RESEARCH, first answer is the right one and is shuffled), Editor/TanongGateBuilder.cs (Tools > Malolos Rush > Gameplay Pack 2 > Build Tanong Gate Prefab), Prefabs/TanongGate/Obs_TanongGate.prefab.
- RoadSpawner.TanongGateStep (called after JumpPadStep): first gate ~260 m, then every 520-760 m; needs all three lanes clear (no hazard -16/+18 m, no jam, no no-spawn box, no jump pad within 30 m); keeps hazards and ground coins out of the gate. Counters "gate: ..." in SpawnDiagnostics. Skipped on the Kalesa ride.
- Scene: ONE line added to GamePlay.unity (tanongGatePrefab after jumpPadPrefab, text edit; backup GamePlay_before_tanong.unity, RoadSpawner_before_tanong.cs).
- Tested in Play (temporary hook, deleted): gate spawned, signs + banner read well, wrong lane = red + no harm, right lane = +12 coins. NOT tested on a phone; sign text from far away is small, check on device.
- Note: git diff of GamePlay.unity vs HEAD was already large before this edit (not caused by it).

UPDATE 5b (15 Nov): Tanong Gate signs made bigger and on theme (cream face, navy frame, gold strip, Barlow text; rebuilt prefab keeps the same GUID/fileID). DON also asked for slow-mo + a timer slider: when the gate is ~6.5 s away the world slows to 0.45x with a draining bar on the banner (TanongGate.AnswerSeconds = 6.5, SlowScale = .45; DON wrote "65 seconds", read as 6.5). Time returns to 1x when answered, when the bar empties, or on game over. Checked in Play: slow-mo on, reached the gate in 6.3 s, timeScale back to 1 after. New power-ups (beyond Boots + Double Pera) NOT built yet: DON gave no preference; idea list: Siesta Time (slow runner), hint candle for the gate.

UPDATE 6 (15 Nov): (a) Tanong Gate slow-mo now starts only 30 m before the signs (SlowDistance 30, SlowScale .38, bar = real seconds to reach them, about 3 s) because 60 m was too far to read. Question banner still appears at 90 m. (b) NEW power-up **Siesta Time** (PowerUpType.SiestaTime appended): runner speed x0.65 for the normal 3-6 s level duration; Inipit Rush / Kalesa beat it if active; only the RUNNER slows (traffic keeps its speed). Pickup = lavender pillow + "Zzz" placeholder; prefab Prefabs/PowerUps/PowerUp_SiestaTime.prefab (Tools > Malolos Rush > Gameplay Pack 1 > Create Siesta Time Pickup Prefab); added to RoadSpawner's scene power-up list by a text edit (backup GamePlay_before_siesta.unity). Checked in Play: speed 1 -> 0.65 -> 1 after 3 s. NOT done: Shop upgrade row / How To Play text / HUD icon for Boots, Double Pera and Siesta (menu screens, DON's "perfect" area, so left alone), phone test.

UPDATE 7 (15 Nov): Tanong Gate polish from DON's notes. (1) Answer time is now 8 s: the slow-mo starts 30 m before the signs and is as slow as needed (timeScale about 0.17 at normal speed) to make those 30 m last 8 s; checked 7.4 s in Play. (2) The question banner now shows ONLY when the slow-mo starts (BannerDistance = 30). (3) The timer bar sits on the top edge of the question card (Knowunity style). (4) Clean zone: RoadSpawner keeps hazards, power-ups, features and ground coins out of 45 m before to 22 m after a gate (gateZones, Plan refusal "tanong gate clean zone"), and the gate waits if an oncoming vehicle is coming through it. (5) Effects: gold sunburst behind each sign, signs pulse and throw sparkles; a right answer pops a "+coins!" label and festival-colour confetti (red/yellow/blue/green/pink/orange/cream paper, screen UI so no shader risk) from the runner out to both sides, plus the power-up chime. Wrong answer: no confetti. Checked in Play; the confetti sideways spread was seen only in its first frames (blob at the runner), not fully traced. Not tested on a phone. Backups: *_before_8s.cs, RoadSpawner_before_cleanzone.cs.

UPDATE 8 (15 Nov): (a) During the Tanong Gate slow-mo the runner's LANE CHANGE no longer slows (PlayerController.LaneIgnoresSlowMo, LaneDelta; forward run and world stay slow). Checked: at timeScale 0.18 a lane swipe finished in under 0.6 s real. (b) Confetti now pops at the runner's legs, in front of them (world origin up .35 m, forward 1.3 m). (c) Tsinelas Boots jump multiplier 1.5 -> 1.25 (DON: "sends me flying too fast"); changed in PowerUpManager default AND the GamePlay.unity serialized value (line jumpBootsHeightMultiplier). Not re-tested by feel; tweak that one number if still too much. Backup: PlayerController_before_laneslow.cs.

## UPDATE 9 (15 Nov, evening): age band, balance, more questions, Hint Candle, Motorcycle power-up with DON's real bike
- **Gate questions**: 15 -> 39, tagged by landmark (Barasoain 11, Cathedral 8, Casa Real 4, Bautista House 4, Women of Malolos 5, Malolos 6), all OK items with a source line. A shuffled bag asks every question once before repeating and never the same landmark twice in a row (checked: 14 draws, no repeat of a landmark).
- **Age band** (DON: local only, never uploaded): `Scripts/AgeBand.cs` (one PlayerPrefs int `MalolosRush_AgeBand_LocalOnly`, 0..3 = 6-9, 10-12, 13-17, 18+), `UI/AgeBandPopup.cs` ("HOW OLD ARE YOU?" slider, same look as ConfirmPopup), asked once from `MainMenuManager.OnPlayButtonPressed` (Escape/back = no run, no band saved). It only changes quiz time: gate 12/10/8/7 s, jigsaw 9/7/5/5 s. Not read by CloudSave/leaderboard. Checked in Play from the main menu (popup shows, band 6-9 gives 12 s and 9 s). Unset = the 13-17 timings.
- **Balance**: gate first at ~300 m then every 650-950 m (about 30-45 s); power-up gap 230-360 m (was 250-400, edited in the GamePlay.unity text); jump pad unchanged (350 first, 450-700). Reasoned from run speed, NOT measured over full runs: re-check on a phone.
- **Hint Candle** (PowerUpType.HintCandle, "Hint Candle"): lights the right sign green when the next gate's slow-mo starts, then is used up; lasts 60 s if no gate comes. Checked in Play.
- **Motorcycle power-up** (PowerUpType.Motorbike, shown as "Motorcycle"; the Kalesa stays the old `Motorcycle` enum): speed x1.25, ONE extra mid-air jump (3.8 m peak vs 1.6 m), and the runner rides DON's real motorcycle. `MotorcycleRideController` now keeps both rigs (motorcycleRig = the scene's original bike, kalesaRig = the Kalesa) and `BeginRide(true)` picks the motorcycle. DON's `Motorcycle_Right_Exhaust.fbx` (exhaust on the right) is one merged mesh; `Editor/MotorcycleRightExhaustBuilder.cs` splits it into Body / FrontWheel / RearWheel (islands, scaled x2.222 to the rig's wheel size, wheels centred on the ride_info.json anchors), saves `Motorcycle_RE_*.asset` and swaps them inside `Motorcycle_Empty_SkinSwap_Rig.prefab` (backup in docs/backups/backup_gameplay_pack1_2026-11-15). The pickup model is `Resources/PowerUpThemes_v01/8.prefab` (same meshes, spinning). Checked: rider sits on the new bike from behind. NOT checked: side view of the exhaust, wheel spin, rider fit from the side, the pickup seen on the road.
- **Run HUD**: Boots, Double Pera, Siesta, Motorcycle and Hint Candle now have a timer row bottom-left; a collected power-up's icon flies up to the top, holds with its name, then into its row.
- **Not built**: run goals, Singkaban Beat (rhythm taps), Shop and How To Play rows for the new power-ups, phone test.
- **Scene edits**: the new power-up prefabs are added to RoadSpawner's power-up list by TEXT edits of GamePlay.unity (Unity then asks to Reload). From now on do not edit the scene: put new pickup prefabs through a runtime list instead.

## UPDATE 10 (15 Nov, night): Run goals
`Scripts/RunGoals.cs` + a goal card bottom-right in `UI/RelicSetHUD.cs` (same baseline as the first power-up row). One mission at a time, shuffled per run, never the same kind twice in a row (except when only equal kinds are left at the end of a round): collect 30/60 coins, answer 1/2 Tanong Gates right, pick up 2 power-ups, use a jump pad, jump 8/15 times, run 400/800 m. Finishing pays coins (15-50, not counted towards the next coin goal), plays the chime and pops the confetti from the runner's legs, then the next goal starts. Hooks: GameManager.AddCoins, PowerUpManager.ActivatePowerUp, TanongGate.Answer (right), JumpPad.TryLaunch, PlayerController.Jump (ground and air). A new run is detected by the player's distance dropping. Not saved anywhere, not uploaded. Checked in Play: card shows "Pick up 2 power-ups 0/2", completing it paid +25 coins with confetti and "+25!", next goal "Jump 8 times 0/8". The empty gate panel that showed behind a goal celebration was fixed afterwards (TanongHud.Celebrate hides the panel when no gate owns it) and NOT re-checked. Backups: *_before_goals.cs. Not committed yet.

## UPDATE 11 (15 Nov, night): Singkaban Beat (rhythm taps)
`Scripts/SingkabanBeat.cs`, created once by RelicSetHUD (`SingkabanBeat.Ensure()`), plays only while the Singkaban Festival power-up (the band parade, `SingkabanParade.IsActive`, 8 s) is active. Colourful bubbles with a shrinking ring appear in the upper screen; tap one when the ring meets it: PERFECT (within 0.16 s) +3 coins, GOOD (0.34 s) +2, doubled from a 3-in-a-row combo; too early or too late = MISS/TOO EARLY, which only breaks the combo (nothing is taken away). Each bubble is a UI Button on its own overlay canvas (sorting 210), so only the bubble takes the touch and swipes elsewhere still steer. At the end, 4+ hits pop the confetti with the total. The disc and ring sprites are generated at runtime (no art file, nothing to strip). Checked in Play with a scripted perfect player: 8 bubbles, 8 hits, 42 coins, 0 misses, stops when the parade ends; the coin counter went up and the combo label "PERFECT x2 +6" showed. NOT checked: real finger taps on a phone, bubble size and timing for kids (Approach 1.0 s, intervals 0.7-0.95 s, all constants at the top of the file), whether taps near the pause button clash. Backup: RelicSetHUD_before_beat.cs. Not committed yet.

## UPDATE 12 (15 Nov, late): spawn fixes, gate look, goal in the pause menu, jigsaw time, Siesta off
- **Three lanes blocked** (DON: jeep + oncoming vehicle + parked vehicles, "can't jump over"): `RoadSpawner.Plan` now refuses a vehicle or tall obstacle when both OTHER lanes already hold something that cannot be jumped or slid under within 12 m (30 m when an oncoming vehicle is involved). `LaneHazard.blocker`, `IsBlockerItem`. Compiles; the blocked layout was NOT reproduced again to prove it is gone, watch for it.
- **Power-ups vs gates** (DON: a power-up's distance must end before the gate): a power-up is not planned if its effect (duration x runner speed x 1.25) would still run within 60 m of a gate (due or planned), and a gate waits until the last planned power-up's effect and any running one are over. A first version made gates almost never appear (one gate at 2,391 m): the incoming-traffic wait was too long (170 m -> 90 m) and the power-up refusal now also holds while a gate is due. After that the first gate came at 443 m in a test. The full multi-gate check was NOT finished (the test was interrupted by recompiles); verify that gates now come every ~30-45 s and that none arrives while a power-up is running. SpawnDiagnostics keys: "gate: ...", "power-up: ...".
- **Siesta Time** no longer spawns (DON: "looks like nonsense"); code and prefab kept. Not removed from the scene list.
- **Gate cards** zoom 15% (eased 0.45 s) when the slow-mo starts and use Unlit materials (Gate_CreamU/RightU/WrongU) so haze and shade cannot dull them. Checked in Play.
- **Run goal moved into the pause menu**, under the volume sliders: the PAUSED card is taller (815), CONTINUE and MAIN MENU moved down (`PauseCard.BuildGoal`). The bottom-right HUD card is hidden; goals still run and still celebrate. Checked in Play.
- **Jigsaw time** by age band: 30 / 25 / 20 / 18 s (was 9/7/5/5). No published average for a 9-piece puzzle exists (searched); derived from taps (3 swaps = 6 taps, ~1.5 s each, + 4-6 s to recognise the picture). Not played through by hand.
- Not committed since 3833015.

## UPDATE 13 (15 Nov, late): DON's power-up badge icons
DON's sheet of six round icons (docs/images/PowerUpBadgeSheet_2026-11-15.png) was cut into `UI/Resources/PowerUpBadges/Badge_*.png` (512 px, round, transparent corners) and assigned in `MalolosUIArt.asset`: Inipit -> puEnergy (Inipit Rush), Ensaymada+magnet -> puMagnet, Salakot+shield -> puCrowd, Kalesa -> puMotorcycle, Singkaban arch -> puAmbulance (Singkaban Festival). `Badge_Band.png` (brass horns, drum and banderitas) is the Singkaban parade band: not assigned yet (kept for the Singkaban Beat). Anything that shows `Art.PowerUp(type)` now uses them (run HUD checked in Play: Salakot Shield, Sticky Ensaymada, Inipit Rush rows). Backup: MalolosUIArt_before_badges.asset. NOT done: icons for Tsinelas Boots, Double Pera, Motorcycle (the new one), Hint Candle (still the coloured badge with a short word); menu screens (Shop, How To Play) use the same sprites but were not looked at. Not committed.

## NEXT SESSION PLAN (written 21 Nov 2026, re-demo about 29 Nov; freeze 2 days before)
Pushed up to `d0eb1a2`. NOT pushed: the power-up badge icons (UPDATE 13: `UI/Resources/PowerUpBadges/`, `MalolosUIArt.asset`, the sheet in docs/images). DON's source files (`Motorcycle_Right_Exhaust.fbx/.blend`, `PowerUp_Icons_For_Editing/`, preview png/py files, `docs/paper/`) are untracked and were left alone.

**1. Phone test first (nothing in this pack has been on a phone).** Build a testing APK and play a full lap. Check: gate slow-mo and the 8 s timer, lane swipes during slow-mo, jump pad + roof run, Motorcycle double jump, confetti cost on a weak phone, Singkaban Beat finger taps (bubble size, timing), run goals in the pause menu, jigsaw time, fly-to-HUD icon.

**2. Prove the two spawn fixes (they were coded but not shown working).**
- All three lanes blocked (DON saw jeep + oncoming + parked vehicles). Play a long run (or a Play-mode script with God mode and a counter of `SpawnDiagnostics["all three lanes would be blocked"]`) and look for any wall the runner cannot jump or slide under.
- Gate spacing: gates should come every ~30-45 s, and none while a power-up effect is running (rules in UPDATE 12). Read `RoadSpawner.SpawnDiagnostics` keys starting "gate:" and "power-up:" at the end of a run. If gates are still late, the likely cause is the hazard window around the gate (`GateCleanBefore` 45 m / `GateCleanAfter` 22 m) in busy streets: shrink it.
- DON also wrote "I seen a left" and said "I show you later": ask what he saw (a power-up or gate in the left lane, a leftover, or at a left turn).

**3. Look at the new bright gate cards.** The unlit faces (`Gate_CreamU/RightU/WrongU`) were only rebuilt after the last screenshot. Check them in Play.

**4. Art DON still owes or may bring.** Icons in the new badge style for Tsinelas Boots, Double Pera, the Motorcycle and the Hint Candle (now a coloured badge with a short word); pickup art for the same; the band icon (`Badge_Band.png`) is waiting for Singkaban Beat. Check the real motorcycle from the side (exhaust on the right, wheel spin, rider fit) and the pickup on the road.

**5. Content gaps.**
- Showcase photos + sourced quiz for Cathedral, Casa Real, Bautista House, Bahay Paaralan, STI (only Barasoain exists). Render with `Editor/ShowcasePhotoRenderer.cs`, show DON a contact sheet first, facts only from OK items in `docs/REELS_LANDMARK_RESEARCH.md`.
- DONE 21 Nov: the 3 old trivia lines (UPDATE 14).
- Shop upgrade rows and How To Play text for Boots, Double Pera, Motorcycle, Hint Candle (menus are DON's "perfect" area: ask before touching). Siesta Time no longer spawns; remove or keep it.

**6. Balance by feel.** Boots multiplier 1.25, Motorcycle speed x1.25 + double jump 3.8 m, gate slow-mo, age-band times (gate 12/10/8/7 s, jigsaw 30/25/20/18 s), run-goal rewards, power-up gap 230-360 m. All are constants; tune after the phone test.

**7. Process rules for the next session.** Never edit `GamePlay.unity` as text while Unity is open (it makes Unity ask to Reload): put new pickup prefabs in a runtime list instead. Do not edit scripts while a Play-mode test is running (it recompiles and kills the test). Read results from `%LOCALAPPDATA%\Unity\Editor\Editor.log` with grep instead of dumping the console. Use the `malolos-gameplay` skill first. Delete temporary test hooks after use. Commit only when DON says "push" (author Matimbu, no AI credit).

**Ideas not built yet:** more gate questions, a hint for wrong answers, Siesta-style slow power-up redesign, a Singkaban Beat result card, Tanong Gate for other age bands' difficulty (easier questions for 6-9).

## UPDATE 14 (21 Nov 2026): the missing items (DON: "read this and we do the missing" + "make the gates fancy, maangas, aesthetic")
- **Old trivia fixed** (GamePlay.unity text edit while Unity was closed; backup `docs/backups/backup_gameplay_missing_2026-11-21/GamePlay_before_missing.unity`): Casa Real "since the 1580s" -> "since Spanish times" (history + shot 1); Women "twenty-one" -> "about twenty" (history + 2 shots); Cathedral "Founded in 1580" -> "Burned in 1813, rebuilt by 1826" (history), shot 1 "Burned in 1813, rebuilt and consecrated in 1826.", shot 4 "A minor basilica since 1999." (all OK items in REELS_LANDMARK_RESEARCH). `Editor/CathedralShowcaseShots.cs` carries the same text so a re-run does not bring 1580 back. Not re-watched in a showcase.
- **Siesta Time removed** from RoadSpawner's power-up list in GamePlay.unity (DON). Enum, code and prefab kept; saves safe.
- **Tanong Gate = Singkaban-style arch** (`Editor/TanongGateBuilder.cs`, prefab rebuilt in place, same GUID): gold back plate, navy frame with light/dark gold bevel, gold hairline, corner diamond studs, diamond crest on each card, gold plinths/collars on the posts; two navy pillars with gold rings, capital, ball finial and spike; navy beam with gold trims; "TANONG GATE" crest plate; banderitas (one mesh `Gate_Banderitas.asset`, 6 festival colours). New unlit materials `Gate_GoldU/GoldLightU/GoldDarkU/NavyU/Flag0-5U`. Labels navy. `TanongGate.FitArch` moves the pillars to the real lane distance (2.7 m) and stretches the beam. Question banner got a gold rim (UI Outline). Images: `docs/images/TanongGate_Arch_2026-11-21.png`, `TanongGate_Arch_InRun_2026-11-21.png`.
- **Gate spacing fixed and PROVEN** (Play, invincible, 2.5x, 170 s): before = 5 gates in 9.2 km, first at 2,306 m, gaps up to 2,757 m, and power-ups starved ("waits for the gate" 107). Cause: the gate waited for a row that happened to be clean. Now a due gate RESERVES a clean stretch 75 m ahead (`GateReserveLead`, Plan refuses everything but the gate there; skips jump pad flights and no-spawn boxes), places the gate when the planner gets there, and gives up after 60 m ("gate: reservation missed", e.g. after a corner). The next gap subtracts the lead. After: first gate 475-492 m, gaps 730-1,146 m (one 2,266 m where reservations were lost at corners), 7 gates in 7.8 km; no TIMED power-up running at any gate (only the Salakot shield charge); "all three lanes would be blocked" refused 1-3 times per run, no game over seen (runner was invincible, so walls were not looked at one by one).
- **No coins into the gate**: `ClearCoinsForGate` blocks ground coins 45 m before to 8 m after, drops planned ones from both queues and pools already spawned ones, at reservation AND at placement (a corner clears coin blocks). Checked on 4 gates in Play: clean.
- **Shop + How To Play** (DON gave the go): `MainMenuManager.ShopPowerUps()` appends Boots, Double Pera, Motorcycle, Hint Candle at runtime (menu scene list untouched); Shop blurbs; Hint Candle shows "1 GATE / LASTS UNTIL USED / FOUND IN RUNS"; How To Play has 4 more rows (big word badge on a navy tile instead of a gameplay photo) and the Museum card moved down 608. `RelicSetHUD.PowerIcon/HasPowerUpArt` are now public so menus show the same word badge until DON's icons arrive. Screenshots in Play: `docs/images/Shop_PackPowerUps_2026-11-21.png`, `HowToPlay_PackPowerUps_2026-11-21.png`.
- Test notes: the Barasoain showcase "Paused for reading" hold stops an unattended test run (the hook tapped through it). Coins 49 / high score 1979 unchanged; the showcase quiz rotation key `ShowcaseQuiz_barasoain` was advanced by the test runs. Temp hooks deleted. Backups: `docs/backups/backup_gameplay_missing_2026-11-21/`. NOT tested on a phone. Not committed.
- Still open: phone test, DON's icons for the 4 pack power-ups (and How To Play gameplay photos for them), other landmarks' photo sets, balance by feel, reservation misses at corners.

## UPDATE 15 (21 Nov 2026): parkour pads, double-tap motorcycle, run effects
DON: "jump pad only near the vehicles so the player can jump over things, parkour", "more fun with many effects", "double tap the screen to have the motorcycle". DON picked: rides = 3 free + buy in Shop; a crash on the bike breaks the bike, not the run; all four effect groups.
- **Parkour pads** (`RoadSpawner.JumpPadStep`): every pad now plans the roof jeepney at the landing (padRoofChance no longer rolled) AND a low parked vehicle under the middle of the arc (`PickLowParked`: Karatig 2.19 m / tricycle 2.48 m from the zone's three vehicle lists, up to 5.4 m long; the arc peaks ~3.1 m). Play (invincible, 2x): 7 pads, roof jeepney 7/7, fly-over vehicle 5/7 (2 zones have no low vehicle), no game over. Counters "pad: fly-over vehicle placed/refused", "pad: no low vehicle in this zone". Image: `docs/images/JumpPad_Parkour_2026-11-21.png`.
- **Double-tap ride** (`Scripts/DoubleTapRide.cs`): two taps within 0.38 s (each under 0.28 s, not a swipe, not on a UI button such as pause or a Singkaban bubble) start `PowerUpManager.StartTapRide`: DON's motorcycle for `TapRideSeconds` 10 s, speed x1.25, one air jump. A hit while riding calls `BreakTapRide` (bike gone, obstacle poofs, runner flickers, 1 s safety, "BIKE SAVED YOU!"). Stock = `BikeRides` (PlayerPrefs `MalolosRush_BikeRides`, default 3, local only, NOT in CloudSave), Shop row "DOUBLE-TAP RIDE" first in the Power-ups list: BUY +1 for 300 coins. Run HUD badge bottom-right: 2UP icon, xN, "DOUBLE TAP" / "RIDING!" / "SHOP". How To Play Motorcycle row now says "Double tap to ride!". Play: rides 3 -> 2, speed 1.25, a real obstacle hit broke the bike and the run went on; a direct absorb test also passed. Double tap itself was NOT tested with real touches (the test called TryRide); taps near the swipe threshold on a phone must be checked.
- **RunFx** (`Scripts/RunFx.cs`, overlay canvas order 190, no raycasts, own sub-canvases, half the particles on Low graphics): coin sparkles + "+N" (max one per 0.12 s) + coin counter bounce (`GameManager.HudCoinText`); coin streaks 15/30/50 = NICE!/GALING!/ASTIG! + soft gold flash (+ confetti at 50); jump/landing dust; glowing trail while flying high; speed lines while boosted/riding; WHOOSH! + sparks when a MOVING vehicle passes in the next lane (1.6 s cooldown); pad launch = ASTIG! + green flash + confetti; roof landing = GALING!. Hooks: CoinCollectible.Collect, JumpPad.TryLaunch, RelicSetHUD (Ensure). Seen in Play screenshots: sparkles, +1, NICE!, ASTIG!, confetti, speed lines (`docs/images/RunFx_BikeRide_SpeedLines_2026-11-21.png`), RIDE!. NOT seen: WHOOSH near miss, dust, trail, roof-landing shout (code runs, no screenshot caught them). Cost on a weak phone not measured.
- Backups: `docs/backups/backup_gameplay_missing_2026-11-21/` (RoadSpawner_before_parkour, PowerUpManager, JumpPad, CoinCollectible, GameManager, RelicSetHUD). Coins 49 / high score 1979 unchanged, bike-ride key reset. No scene change. Not committed.

## UPDATE 16 (21 Nov 2026): Lakas meter, close-call slow-mo, sabit, fireworks, cheering crowd
DON: "more features/effects to make it more entertaining" (picked all four). All in `Scripts/RunFun.cs` (created by RelicSetHUD, `RunFun.Ensure`) + small hooks.
- **Lakas meter** (top-right under pause): tricks fill it (close call .35, clean jump/slide .2, WHOOSH .15, pad .35, roof .35, coin streak .25, right gate .4, sabit .4). Full = x2 -> x3 -> x5 ("LAKAS x3!" shout + flash). Above x1 each metre scores (mult-1) extra and each trick scores amount x100 x mult, through new `GameManager.AddBonusScore` (live HUD score and final score include it). 6 s with no trick or a hit the shield/bike took (`Lakas.Break` in PowerUpManager.TryAbsorbObstacle) = back to x1. x3+ = coloured screen-edge glow, x5 = fire embers at the feet (`RunFx.Fire`). Tricks come from new `RunFeedback.Trick` (late dodge / clean pass), RunFx (pad, roof, whoosh, coin streaks) and TanongGate.Answer. Play: forced to x3/x5 OK; later reached x2 on its own from real tricks; bonus 3,974 over 1,314 m with x5 held ~30 s (generous: tune DecaySeconds or the per-metre bonus if the leaderboard inflates).
- **Close call**: RunFeedback's late dodge past something tall -> timeScale .3 for .5 s real (only when time is exactly 1, never over a gate slow-mo or showcase; 3 s cooldown), lane swipes stay full speed (`LaneIgnoresSlowMo`), camera zoom-punch (`RunFeedback.FovPunch(-7)`), "MUNTIK NA!", +50 x mult. Play: ts .30 then back to 1.00, LaneIgnoresSlowMo restored.
- **Sabit**: swipe up (Editor: Up/W) with a moving same-direction vehicle in your lane within 9 m -> runner hangs on its back for 4.5 s (vehicle carried just ahead, runner model lifted .45 m, run anim at .35 speed, runner safe), everything in that lane ahead is poofed away (`ClearAhead`), "SABIT!" +40 x mult; then the vehicle speeds off (x1.6) "SALAMAT PO!". A lane swipe jumps off. Play (staged: a Karatig placed 7 m ahead): started, held, ended, no game over. Screenshot shows the runner on the Karatig's back. Natural trigger not seen in 60 s (needs same-direction traffic in the runner's lane), real swipe not tested.
- **Fireworks (paputok)**: rocket rises 50-70 m ahead, pops into 34 glowing festival-colour sparks + a flash, pop sound (`AudioManager.PlayAccent`). Uses `PickupFx/M_ShineCore` (existing additive material, no new shader), 170 pooled quads (90 on Low). Fired at every 1,000 m ("1000 m!"), Lakas x5 (5 rockets), gate streak 3 (4), run goal done (3). Seen in Play (moved lower/closer after the first shots were at the top edge; the lowered version not re-screenshotted).
- **Cheering crowd**: up to 4 runner outfits (not the equipped one, outfits with broken bounds skipped: Katipunero) with the reels' `ReelClips/Cheer` clip via a PlayableGraph, on both sidewalks 45-60 m ahead, hidden 8 m behind the runner; at Lakas x3/x5, gate streak 2, run goal; 12 s cooldown; "HOORAY!". Instantiated once on first use (a one-time hitch, not measured). Seen in Play: 3 fans cheering on the sidewalks.
- Images: `docs/images/Lakas_Meter_2026-11-21.png`, `Sabit_Fireworks_2026-11-21.png`, `Crowd_Cheering_2026-11-21.png`. Backups in `docs/backups/backup_gameplay_missing_2026-11-21/`. Coins 49 / high score 1979 unchanged. Not on a phone. Not committed.
- **Next (DON's idea, not built): "Baha" event zone after the first loop.** Proposal in the reply of 21 Nov: a flood stretch (~600 m) with a warning banner, water plane rising over the road, runner splashing slower, stalled cars as roof-hop platforms, floating coins/salbabida, a banca ride power-up, then the water drains. Needs DON's answer on what "after the first loop" means in the map.

## UPDATE 17 (21 Nov 2026): Baha (flood) event, every lap after the first
DON: "let's do the baha after the first loop". "First loop" = the route lap counted by `LandmarkZoneManager` (`OnLapCompleted`, the lap-start trigger at STI). New `Scripts/Baha.cs` (created by RelicSetHUD, `Baha.Ensure`) + `Editor/BahaBuilder.cs` (menu Malolos Rush > Gameplay > Build Baha Water).
- **Flow**: lap completed -> rain streaks + grey storm tint + navy/gold banner "BAHA! / Tirik ang mga sasakyan, tumalon sa bubong!". 140 m later (`LeadIn`) brown water rises over 3 s and stays for 450 m (`FloodLength`); then it drains, rain stops, banner "HUMUPA NA ANG BAHA! / Nakaligtas ka! +300" (300 x Lakas mult bonus), 4 fireworks + the cheering crowd. Repeats on every later lap. A new run clears it.
- **Water**: one disc mesh (radius 150 m, dense near the runner) that follows the runner at road height + 0.3 m (height tracked only while grounded and not on a roof). Material `Resources/Baha/M_BahaWater.mat` on `MalolosRush/BentLit` (curves with the world, kept in builds because it is in Resources) with a generated tiling ripple normal map `T_BahaRipple.png`; ripples are world-anchored and drift slowly.
- **Gameplay**: runner wades at x0.9 (`Baha.SpeedFactor` in `PowerUpManager.RecalculateSpeedMultiplier`, new public `RefreshSpeed()`; boosts/rides are not slowed). Moving traffic planned inside the flood becomes a stalled parked vehicle with hazard lights (`RoadSpawner.Plan` -> `StalledVersion`, counter "baha: stalled vehicle"; not in no-traffic zones), so all fairness checks treat it as parked. Jump pads come every 160-230 m in the flood (first one pulled in) for roof-hopping. Splashes (`RunFx.Splash`): steps, lane changes, take-off, landing crown.
- **Tested in Play** (temp hook started a flood 60 m ahead, deleted): banner, rain, rising water, wading x0.90 then back to 1.00, 6 stalled vehicles, pads with roof jeepney/fly-over car, end banner +300 + HOORAY; no exceptions. Images: `docs/images/Baha_Warning_2026-11-21.png`, `Baha_Flood_Stalled_2026-11-21.png`, `Baha_End_2026-11-21.png`. Coins 49 / high score 1979 unchanged.
- **Not tested**: a real lap completion triggering it (needs a full ~3 km lap), the tightened pad pull-in (changed after the test), phone performance (disc = 913 verts + 80 rain images), corners in the flood, Low quality. Not built: banca ride, salbabida/floating coins. Backups: `docs/backups/backup_baha_2026-11-21/`. Not committed.

## UPDATE 18 (21 Nov 2026): "juice" pass (DON's goal: professional level, fancy effects for kids)
All in `Scripts/RunFx.cs` (section JUICE; backup `docs/backups/backup_baha_2026-11-21/RunFx_before_juice.cs`):
- **Coins fly into the counter**: every pickup sends a copy of the HUD coin icon on a curved, spinning path into the coin counter (pool 26, 14 on Low; one per 0.04 s); the counter pops when it lands, with a tiny sparkle.
- **Power-up grab**: colour flash in the power-up's shine colour, two shockwave rings, confetti + sparks, a camera widen (`RunFeedback.FovPunch(6)`), an accent sound; RelicSetHUD's badge fly-up still runs on top.
- **Squash & stretch**: the runner model stretches on take-off and squashes on landing (bigger flights = bigger squash) through a damped spring on its scale; it always settles back to the exact base scale. Ground shockwave ring on landings and pad launches.
- Tested in Play (temp hook, deleted): coin flight and counter pop seen, power-up burst seen, squash range 0.90-1.15 and final scale 1.000, no errors. Images `docs/images/Juice_CoinFly_2026-11-21.png`, `Juice_PowerUpBurst_2026-11-21.png`. Not on a phone. Not committed.
- **Stumble**: three cartoon stars orbit the runner's head while stumbling (flat ellipse, front stars bigger, spinning), "ARAY!" pop, a squash. Hidden on game over / pause.
- **Saved by the shield or the double-tap bike** (`RunFx.Shatter`, called from `PowerUpManager.TryAbsorbObstacle`): shards burst in the power-up colour, soft flash, big ring, camera kick in, "SALBA!" (replaces the "LAKAS LOST" shout).
- Tested in Play: stumble stars seen and gone after; shield absorbed a forced hit with the burst; no errors; coins 49 / high score 1979 unchanged. After the screenshots the shatter flash was softened (.35 -> .22) and SALBA! made the big shout (not re-screenshotted). Images `Juice_DizzyStars_2026-11-21.png`, `Juice_ShieldShatter_2026-11-21.png`.
- **Stress check (Editor, High quality)**: flood + rain + magnet coin flights + Lakas x5 fire + repeated fireworks + jumps for 15 s: main thread averaged 16.4 ms (about 60 fps with vsync), no errors. The final SALBA! shout and softer flash were re-screenshotted (`Juice_Salba_Final_2026-11-21.png`, `Juice_StressAllEffects_2026-11-21.png`). Per-script timings could not be read (script profiler markers not available outside the Profiler window). **Still needed: a phone test** (no Android device was connected; adb showed none).
- **Per-effect CPU cost** (Editor, desktop CPU, flood + rain + magnet coin flights + fireworks + jumps, 715 frames, one extra timed Update of each script per frame): RunFx 0.132 ms avg (max 0.35), Baha 0.094 (max 0.24), RunFun 0.062 (max 0.18); together 0.29 ms avg of a 16.7 ms frame. Rough phone estimate 5-8x slower = 1.5-2.5 ms: acceptable, but unconfirmed until a device test.
- **Whole-run review (Editor)**: a natural 2-minute run (2,426 m, random lane changes and jumps, nothing forced): 0 errors, about 60 fps throughout, screenshot every 15 s (`docs/images/RunReview_2min_2026-11-21.png`). HUD, Lakas meter, Tanong Gate banner, power-up timer, coin trails and flying coins all read cleanly with no overlapping text. Test APK built: `Builds/Android/MalolosRush_v0.4.8_effects_test_2026-11-21.apk` (0 errors, 11 min 44 s). Phone test still pending (no device connected).

## UPDATE 19 (21 Nov 2026): Risky vs safe lanes (DON: "more decision making"; he picked Risky vs safe lanes + Shortcut alleys)
- `RoadSpawner.RiskyLaneStep` (called first in PowerUpStep): every 380-600 m (first ~420 m) a 75 m stretch. ONE lane (centre or right, never the oncoming lane; MacArthur = right lane) gets golden coins (worth 3, a third bigger, orange-gold via a MaterialPropertyBlock, `CoinCollectible.SetGolden`; each also adds .08 Lakas) that arc over 2-3 jumpable obstacles (or leave the gap under a slide bar). The other two lanes are kept free of hazards (Plan refuses anything but coins in the stretch: "risky lane stretch", and oncoming vehicles that would drive back through it) and of coins. Not started near a gate, a pad, a corner/no-spawn box, during a Kalesa ride, or where hazards are already planned (counters "risky: ...").
- `RunFx.MarkRisky`: a pulsing navy/orange "x3 GINTO!" tag with an arrow floats over the first gold coin from 120 m until 10 m away, so the player sees the choice coming.
- Tested in Play (3 x 100 s runs, temp hook deleted): 1-2 stretches per ~1.8 km, tag and gold coins seen (`docs/images/RiskyLane_Tag_2026-11-21.png`, `RiskyLane_GoldCoins_2026-11-21.png`), gold pickups counted 3 each, no errors. A first bug (tag anchored to the screen bottom, then its size line commented out by an edit) was fixed and re-screenshotted. Backups `docs/backups/backup_risky_lanes_2026-11-21/`. Not on a phone. Not committed.

## UPDATE 20 (21 Nov 2026): Bamboo bridge shortcut (DON picked it over a real side alley, which would need map work)
- `Scripts/BambooBridge.cs` + `Editor/BambooBridgeBuilder.cs` (menu Malolos Rush > Gameplay > Build Bamboo Bridge) -> `Resources/Bridge/Obs_BambooBridge.prefab` (materials and combined meshes in `Prefabs/BambooBridge/`): a 9 m ramp up to a 2.2 m bamboo deck, 69 m long with a 3.5 m gap at 40 m; posts with dark nodes, rails, cross ties and red/yellow/blue banderitas; 5 renderers (one per material), ~15k vertices; only the ramp and 2 deck pieces have colliders (plain ground, never an obstacle). Runner on the deck: "SHORTCUT!" + .3 Lakas.
- `RoadSpawner.BridgeStep` (loads the prefab from Resources, no scene field): every 600-900 m (first ~650 m) in the centre or right lane (MacArthur: right only), not near a gate, a risky stretch or a corner/no-spawn box, only in a lane with nothing planned. The whole lane is reserved (padZones) so nothing spawns on the ramp or under the deck, no pad lands there ("pad: bridge or pad zone"); a dense coin line runs up the ramp, along the deck and arcs over the gap. DespawnBehindPlayer keeps it until its far end is behind the runner.
- Tested in Play (temp hook made it come at 120 m, deleted): runner climbed the ramp, ran on the deck (2.28 m, grounded), crossed the gap, no game over; 2 bridges in 1.8 km; `docs/images/BambooBridge_2026-11-21.png`. Not tested: a real player skipping it / swiping off mid-deck, phone cost. Backup of RoadSpawner before this: `docs/backups/backup_risky_lanes_2026-11-21/RoadSpawner_before_bridge.cs`. Not committed.

## UPDATE 21 (22 Nov 2026): Sorpresa box vs sure coins, Bilis or Ingat gates (DON: "add more decision making features")
- Scripts: `RunChoices.cs` (`Bilis` static: 10 s, x1.3 speed, double coins), `BilisTicker.cs` (ends it on time with "TAPOS ANG BILIS", clears on a new run), `ChoiceGate.cs`, `SorpresaBox.cs`. Each MonoBehaviour MUST be in a file with its own name: in one shared file the prefabs saved with a missing script and nothing triggered (found in the first test).
- `Editor/RunChoicesBuilder.cs` (menu Malolos Rush > Gameplay > Build Run Choices) -> `Resources/Choice/Obs_Sorpresa`, `Obs_GateBilis`, `Obs_GateIngat` (materials in `Prefabs/Choice/`, text outlines use saved `Choice_TextOutline*.mat`). Gate signs sit at 4.6-5.8 m: at 3 m the camera went through the sign and it filled the screen.
- Sorpresa box (red gift, gold ribbon, "?", spins and shines) in the centre or right lane, a 9-coin sure line in the other. Opening: 35% SWERTE +20, 10% JACKPOT +50 + fireworks, 25% a random power-up (Magnet/Boots/Double Pera/Shield), 30% WALA +1. First ~520 m, then every 450-700 m.
- Bilis/Ingat arches over the left and right lanes (sides random), centre = no choice. BILIS: "BILIS! x2 COINS", speed lines, Lakas .3. INGAT: a Salakot shield. Clean zone 24 m before and after, no oncoming traffic within 140 m; skipped during a ride or while Bilis is on. First ~800 m, then every 700-1000 m.
- Hooks: `PowerUpManager.RecalculateSpeedMultiplier` (Bilis speed), `GameManager.AddCoinPickup` + `CoinCollectible` (Bilis doubles), `RunFx.Burst`.
- Tested in Play (temp hook forced them early and steered in; deleted): box gave SWERTE +20, a Shield and WALA +1 in three openings; Bilis gate gave Bilis on, speed lines, Lakas x2; 2 boxes + 1-2 gate pairs per ~1.2 km when forced. Images: `images/choices_sorpresa_ahead_2026-11-22.png`, `choices_gates_ahead_2026-11-22.png`, `choices_bilis_hit_2026-11-22.png`. Coins 49 / best 1979 unchanged.
- Not tested: the INGAT arch itself (same `ActivatePowerUp(CrowdEvasion)` call the box used successfully), the 24 m after-gate change (compiled only), JACKPOT, natural spacing, phone. Backups: `docs/backups/backup_run_choices_2026-11-21/`. The 21 Nov decisions APK never built (Unity was restarted); rebuild needed. Not committed.

## UPDATE 22 (22 Nov 2026): Quick Quiz trivia timer (DON: "the quick quiz have a timer too, a quick one like 8 seconds")
- `UI/ShowcaseQuiz.cs` (backup `docs/backups/backup_quiz_timer_2026-11-22/`): the trivia question now has a timer bar under the question card, the Tanong Gate time (`AgeBand.GateAnswerSeconds`: 8 s for 13-17, 12/10 s for kids, 7 s for 18+). Gold, then orange at half, red with a shaking bar, a throbbing number and a rising tick sound in the last 3 s. Time out = no coins, the right answer turns green ("Time's up! The green one is right.").
- Speed bonus: right in the first half of the time = "BILIS SAGOT!" +5 extra (10 coins); a "FAST ANSWER = +5 BONUS" line sits in the question card until half time. A right answer pops and throws festival confetti; a wrong one does a little "no" shake. The jigsaw round is unchanged.
- Tested in Play (temp hook, deleted): start, last seconds, time's up and a fast right answer (+10) screenshotted: `images/quiz_timer_*_2026-11-22.png`. The navy-on-gold number colour was compiled only. Not tested: a wrong answer shake, younger age bands, phone. A first manual try let the run end behind the quiz and banked 11 coins and +1 run; both were restored (coins 49, runs 137, best 1979). The run ledger's "last run" record from that test could not be restored.

## UPDATE 23 (22 Nov 2026): Quick Quiz art pass (DON: "not just black... an art design like in the heritage reels, it's giving vibe coded")
- `UI/ShowcaseQuiz.cs` (backup `docs/backups/backup_quiz_art_2026-11-22/`) + new `UI/QuizBackdropDrift.cs`. The solid navy screen is replaced by the reels' cinematic look: the landmark photo full-bleed behind the quiz with a slow drift (zoom 1.06 -> 1.16 over 14 s, unscaled time), a 58% navy wash and a dark film vignette. Still fully opaque, so the HUD and the old showcase card never show through (15 Nov rule). The jigsaw never uses its own photo as the backdrop.
- Header: a tilted cream "QUICK QUIZ" stamp with a red ink border and a shadow (the reels' MYTH?/FACT stamp), the landmark name in spaced gold caps under it. Question and clue cards: gold edge + drop shadow. Answers: printed-card shadows and navy A/B/C letter badges. Timer track: darker with a faint cream edge.
- Logic unchanged (timer, bonus, coins, skip, rotation). Rendered offscreen at 1080x1920, 1080x2400 and 1536x2048 (trivia), jigsaw, and a fast right answer: `images/quiz_art_*_2026-11-22.png`. Coins 49, runs 137, best 1979 after the tests. Not tested: a real phone, the tap-the-photo round (switched off), a landmark without photos (falls back to plain navy).

## UPDATE 24 (22 Nov 2026): Jigsaw postcard design + test APK
- `UI/ShowcaseQuiz.cs` (backup `docs/backups/backup_jigsaw_art_2026-11-22/`), DON: "can the puzzle image be better design than the in-game one". The jigsaw board is now a framed postcard: cream card with a shadow, gold line around the photo, navy cuts between rounded pieces (Mask per piece) with their own shadows, a warm print tone, a tilted red MALOLOS postmark, and a "BARASOAIN CHURCH · MALOLOS, BULACAN" caption. The picked piece lifts (x1.07) with a gold frame. When built or timed out the cuts close and the photo shows whole. Logic unchanged.
- Rendered 1080x1920: `images/jigsaw_art_1_start / 2_picked / 3_timeup_whole_2026-11-22.png`. The postmark nudge (-70) after those shots is compiled only. Not tested: tall/tablet shapes for the jigsaw, solving it by hand, phone. Saves: coins 49, runs 137, best 1979.
- Test APK built before the quiz art and jigsaw changes: `Builds/Android/MalolosRush_v0.4.9_choices_test_2026-11-22.apk` (Succeeded, 0 errors, 14.5 min). It has Baha, juice, risky lanes, bamboo bridge, Sorpresa, Bilis/Ingat and the quiz timer, but NOT the quiz art or the jigsaw postcard. Superseded by `Builds/Android/MalolosRush_v0.4.10_quiz_art_test_2026-11-22.apk` (Succeeded, 0 errors, 8 min), which has everything up to the postcard jigsaw. Not installed on a phone yet.

## NEXT (22 Nov): fiesta mini-games — requested, NOT started
DON asked for "more interesting engaging interactive features, mini games" and picked all four (22 Nov):
1. **Palosebo**: screen overlay with the run paused (`GameManager.BeginOverlayPause` / `EndOverlayPause`). Tap fast to climb the pole before the timer runs out and win the prize.
2. **Basag-Palayok**: screen overlay. A clay pot swings; tap at the right moment to break it. 3 pots, each faster; coins burst out.
3. **Pabitin**: a stretch of road with a bamboo frame over all lanes. Prizes hang at jump height in a zigzag; you have to jump to grab them. There's a grand prize on the last row.
4. **Patintero**: chalk lines across the road. A kid guard slides across each line; if the guard is in your lane, switch lanes. "LUSOT" pays coins, "TAYA" only loses the streak and never kills you.

Design notes (studied, no code written):
- Schedule Pabitin and Patintero in `RoadSpawner` like `ChoiceGateStep`: `ChoiceStretchClear`, `padZones`/`gateZones`, `ClearLaneCoins`. Hook them in at `PowerUpStep`.
- The overlay games need a safety grace after resuming (`PlayerController.SetShowcaseSafe(false, 1.5f)`). Skip them during a showcase, Baha, a ride or a pause.
- World materials: plain URP Lit/Unlit assets (as `Editor/RunChoicesBuilder.cs` makes them), loaded from `Resources/`.
- Guards: copy `RunFun.InitCrowd`, which uses other skins with the `ReelClips/Cheer` clip.
- Numbers: lanes are 3 m apart; jump height 1.7 m, air time 0.62 s; speed is 18 m/s rising to 38 m/s.

## UPDATE 25 (22 Nov): Pista mini-games — INSTALLED (replaces the "NOT started" plan above)
**Files**
- `Scripts/PistaGames.cs` (new): all four games. It also holds the small helper components PistaTap, PistaSway, PistaSpin, PistaSwayUi and PistaBob. These are only added at runtime, so the file-name rule doesn't matter.
- `Editor/PistaBuilder.cs` (new): menu Malolos Rush > Build Pista Mini-game Materials. It makes `Resources/Pista/M_PistaBase.mat` and `M_PistaGlow.mat`, both BentLit, so the props curve with the world.
- `RoadSpawner.cs`:
  - `PistaStep` runs first in `PowerUpStep`. First game at about 380 m, then every 520–760 m. One game at a time; the order is shuffled each round of four.
  - A due game reserves `at = segmentDist + 42` (beyond the planning frontier). The first strict version placed only 1 game in 3.2 km.
  - Its stretch goes into `gateZones` and `padZones`, and the coin trail is cleared there.
  - `Plan` refuses oncoming vehicles that would drive into the stretch (`PistaOncoming`, run-distance zones).
- `UI/RelicSetHUD.cs`: calls `PistaGames.Ensure()`.

**The games**
- **Palosebo** (screen game): a greased pole with a prize, beside the road. About 7 m before it the run pauses (`BeginOverlayPause`).
  - Tap fast: +4.6 per tap, slipping back 7.5/s, over 8 s (`max(8, AgeBand.GateAnswerSeconds)`).
  - Win: +40 plus fireworks. Lose: up to +12.
  - Afterwards: the 3-2-1 countdown, then 4.5 s of protection.
- **Basag-Palayok** (screen game): 3 pots swing, each faster than the last. Tap when the pot is over the gold ring (it turns green).
  - Pots pay +10, +15 and +25; all three gives +20 more.
  - Ages 6–9 get slower pots and a wider ring.
- **Pabitin** (in the world): a bamboo frame over the road. 6 rows, 14 m apart, with gifts at jump height on a zigzag lane path (+8 each), candies in the other lanes (+2), and a gold grand prize (+25).
  - A prize counts only while the runner is jumping.
  - All gifts gives +40.
- **Patintero** (in the world): 4 chalk lines, each with a guard. The guards are other runner outfits playing the Cheer clip, or a simple shape kid if those don't load.
  - Within 34 m, the guard chases your lane at 4.2–6.2 m/s (×0.8 for ages 6–9). Switch lanes late to get past.
  - LUSOT gives +7, +10, +13, +16. TAYA only loses that line's coins.
  - No tags gives +30.

**Checked:** Unity Play with scripted runs and offscreen captures (`docs/images/pista_*_2026-11-22.png`).
- All four placed and played via `DebugPlaceAhead`.
- Palosebo and Pabitin also spawned naturally on a clean road.
- Saves were the same before and after: coins 3019, runs 737, best 11974.

**Checked later the same day:**
- With the order forced, both remaining games spawned naturally.
- Basag-Palayok paused the run and paid exactly 70 (10+15+25+20).
- Patintero: switching late on 3 lines and staying on 1 gave 3 LUSOT, 1 TAYA and exactly 30 coins (7+10+13).
- Fix: in an earlier run a correct late switch was still tagged. The guard now plants its feet for the last 0.25 s before the line (`PatPlantSeconds`).

**Not checked:**
- Pabitin's prize count (only screenshots were checked).
- Finger feel on a phone.

**Known risk:** a same-direction vehicle planned before the stretch can drive slowly into it.

**Test note:** in the invincible test runs, the runner sometimes froze in place at a corner while the distance counter kept climbing. This was not seen without invincibility and not looked into.

Backup: `docs/backups/backup_pista_games_2026-11-22/`. Not on a phone. No APK.

## UPDATE 26 (22 Nov): DON's bug marks — bridge gap + sign size; Meshy prompts
**Requests**
- DON: "give that gap of the ramp something obvious that it needs a jump, and when you fall, crash".
- DON's red circle on the tiny BASAG-PALAYOK sign. I read it as "too small to read"; he hasn't confirmed this.
- DON: "don't build until I say so".

**Bridge gap**
- The bug: falling into the gap let the runner keep running UNDER the deck, and the camera got stuck behind the bamboo (DON's 2nd screenshot).
- `Editor/BambooBridgeBuilder.cs` (rebuilt `Resources/Bridge/Obs_BambooBridge.prefab`, same GUID) now adds:
  - red/white warning stripes on the deck at both edges of the gap;
  - red, lit cut faces at the gap;
  - striped warning posts on both rails;
  - two TALON! signs beside the deck (not over it, so the camera never hits them).
- `Scripts/BambooBridge.cs`:
  - a TALON! shout about 0.8 s before the gap;
  - dropping more than 1 m below the deck inside the gap means `TriggerGameOver` ("NAHULOG!");
  - a shield or revive protection instead bounces you up (`LaunchFromPad(3)`, "SALO!").

**Signs**
- `PistaGames.cs`: all four signs are about 1.6× bigger and set higher; Basag-Palayok's pots are 1.45× bigger.

**Checked (Unity Play)**
- A runner who didn't jump fell into the gap and got a game over (gameOver=True at z=43).
- The signs are readable from 60 m.
- Images: `docs/images/bridge_gap_*`, `pista_palayok_big_sign_*`.
- Saves restored.

**Also checked (Unity Play, later):**
- Jumping over the gap at 23.8 m/s: no crash, back on the deck.
- Falling in while protected: bounced 4.1 m up, no crash.

**Not checked**
- A phone.

**Other**
- Meshy AI prompts for civilians and structures: [MESHY_PROMPTS_2026-11-22.md](MESHY_PROMPTS_2026-11-22.md).
- The APK `Builds/Android/MalolosRush_v0.4.11_pista_minigames_test_2026-11-22.apk` was built BEFORE DON's "don't build" message, and before these bridge and sign fixes. No builds since; the temporary build script is deleted.
- Backup: `docs/backups/backup_bridge_gap_2026-11-22/`.

## UPDATE 27 (22 Nov): screen-overload check — findings only, NO changes yet
DON: "check for bugs like player uncomfortable experiences, too much going on on the screen, it's hard to catch up". He also said "not yet" to building.

**How it was checked:**
- A 180 s Unity Play run: invincible, no input except auto-taps in the mini-games.
- Every shout/say and every feature placement was logged with time and distance; full-screen captures every 2.5 s.
- The run stopped at 1,200 m on Barasoain's "Paused for reading" card, which waits for a tap by design. So only the first ~75 s are covered.
- The temporary log hook in `RunFx.cs` was removed, and saves were restored.

**Findings**
1. **Big shouts sit in the middle of the road view.** GALING!, and LAKAS x2! on top of the BILIS/INGAT choice, cover the area where the next hazards appear. Images: `docs/images/load_shout_over_*`.
2. **Too many messages.** 17 shouts/says in 72 s (NICE, GALING, ASTIG ×2, HOORAY, LAKAS x2/x3/ENDED, 1000 m!, SWERTE…). On top of that: WHOOSH near-misses, a "+1" for every coin, and sparkles. Some arrive two at once (t=9.7 "LAKAS x2!" + "GALING!"; t=65.2 "1000 m!" + "ASTIG!").
3. **Features bunch together.** From 650 to 1,140 m (about 20 s): Palosebo and the bamboo bridge at the same spot, Sorpresa, Bilis/Ingat gates, a jump pad, a Tanong gate, risky lanes, then the Barasoain showcase straight after.
4. **Celebrations in heavy traffic.** Fireworks and confetti go off while the bus and the traffic are close (`docs/images/load_busy_moment_*`).

**Proposed fixes (waiting for DON's go)**
- Move shouts up to the sky band under the HUD, a bit smaller, never over the road.
- Space messages at least 2.5 s apart. Drop praise words while anything else is showing. Cut "LAKAS ENDED".
- Keep at least ~150 m (about 6 s) between any two features, and nothing in the 150 m before a landmark showcase.
- Keep fireworks for the big wins only.

## UPDATE 28 (22 Nov): calmer screen — INSTALLED (the four fixes from UPDATE 27)
**Files.** Backup: `docs/backups/backup_calm_screen_2026-11-22/`.
- `RunFx.cs`:
  - Shouts and says pop in the sky band (y 480/420) instead of over the road. Shouts are 96 (was 120); says are 62.
  - Praise words (NICE, GALING, ASTIG, HOORAY, LAKAS xN, MUNTIK NA, SABIT, SALAMAT PO, SHORTCUT) are dropped if any message showed in the last 2.5 s, and come at most once per 6 s. Real news always shows.
  - The flash comes only with a shown word.
  - No confetti for coin streaks.
  - WHOOSH cooldown is 3 s (was 1.6).
  - `RunFx.Say` now returns bool.
- `RunFun.cs`: no "LAKAS ENDED"; the LAKAS xN flash only shows with its word; fireworks at most once per 20 s.
- `RoadSpawner.cs`: `FeatureRoom` / `MarkFeature` keep `featureGap` = 120 m of calm between pista, bridge, sorpresa, choice gate, pad, risky lanes and Tanong reservations (flood pads exempt), and nothing ending within `showcaseCalm` = 150 m before a `LandmarkShowcaseTrigger`. A dropped Tanong reservation frees its space.

**Checked (Unity Play, same 200 s audit, auto-continue on the reading pause)**

| | Before | After |
|---|---|---|
| Messages in the first 72 s | 17 | 6 |
| Messages over the full run | — | ~20 in 3.7 km (about 1 per 10 s) |
| Features | 9 within ~1.1 km | 9 in 3.7 km, bridge included |

- Says sit in the sky without covering signs (`docs/images/calm_say_in_sky_2026-11-22.png`).
- The first try at 150 m had no bridge in 4.2 km, so it's now 120 m.
- Saves unchanged.

**Not checked:**
- The choice gate didn't appear in the last 3.7 km run (it was refused 12 times as "too close"); it may need a priority.
- A phone. No build (DON: "not yet").

## UPDATE 29 (22 Nov): polish pass (DON: "polish it more")
Backup: `docs/backups/backup_polish_2026-11-22/`. No build (DON: "not yet").

**Changes**
- **Screen-game transitions** (`PistaGames.Overlay`):
  - Palosebo and Basag-Palayok now open with a gold flash wipe while the screen fades in and settles from 112% scale, with a whoosh.
  - They close with a 0.3 s fade.
  - Image: `docs/images/pista_wipe_in_2026-11-22.png`.
- **Kinder result words:**
  - Pabitin: "Sayang! Next time, TALON!" for 0 gifts, "GALING! x/6 regalo" otherwise.
  - Patintero: "TAYA! Switch lanes LATE!" for 0 passes, "x/4 LUSOT!" otherwise.
- **Spacing:** a feature that has waited 300+ m past its due point needs only half the feature gap.
- **Bilis/Ingat gates** now reserve their stretch 58 m ahead (beyond the planning frontier), the same way as the Pista games. Their zone also goes into `gateZones` and `pistaRunZones`, so later hazards and oncoming cars stay out.

**Checked (Unity Play)**
- Pabitin with real auto-jumps: 6/6 gifts and 109 coins (105 expected, plus about 2 candies).
- The Palosebo screen faded in and out, and the run resumed through the normal 3-2-1.
- In a 2.4 km run the Bilis/Ingat gates placed at 2,209 m. Before, none appeared in 4.8 km.
- Saves unchanged.

**Not checked:** a phone.

## UPDATE 30 (23 Nov): close-call slow-mo only for super tight dodges
DON: "change the slow mo for the close one, the muntik na, don't do it on a normal muntik na, maybe only a super tight gap".
- `RunFeedback.cs` remembers how close the obstacle was when the runner left its lane (`lastInPathAhead`). A near miss counts as TIGHT when that was under `TightSeconds` = 0.22 s of running (about 4–8 m, depending on speed). The result goes in `RunFeedback.LastNearMissTight`.
- `RunFun.CloseCall`: every near miss still gets "MUNTIK NA!", the Lakas boost and the bonus. Only a tight one gets the slow-mo, the FOV punch and the flash.
- Backup: `docs/backups/backup_polish_2026-11-22/RunFeedback.cs`, `RunFun_before_tight.cs`.
- Fix found in testing: the distance is now measured to the obstacle's FRONT face, not its centre (a 12 m bus added about 0.2 s).
- `RunFeedback.LastNearMissSeconds` is kept for tuning.
- **Checked in Play** with real lane changes (`ChangeLane`):
  - Dodges started 0.5–0.7 s before impact: no near miss and no slow-mo. They're beyond the 15 m near-miss window.
  - Dodges started 0.29–0.30 s before: "MUNTIK NA" with no slow-mo (0.236 s and 0.261 s left).
  - A dodge started 0.27 s before: TIGHT (0.220 s left), slow-mo to 0.30.
- **Not checked:** finger feel on a phone. If a tight dodge is too hard for kids, raise `TightSeconds` (0.25–0.3).

## UPDATE 31 (23 Nov): Luksong Baka + Sipa (DON: "build luksong baka and sipa", from his Singkaban Laro ng Lahi list)
Backup: `docs/backups/backup_baka_sipa_2026-11-23/`.
- `PistaKind` gains `LuksongBaka` and `Sipa` (appended). The rotation is now 6 games, shuffled each round.

**Luksong Baka** (in the run, a 96 m stretch)
- 4 rows of crouching kids across all 3 lanes at 22/42/62/82 m. Their backs are 0.6/0.82/1.02/1.22 m high, rising each round like the real game. Each row has a round-number board at the curb, with an arch and a sign at the start.
- Jump over a row ("LUKSO!") for +6/+9/+12/+15 coins. All 4 gives "BAKA MASTER! +30" with fireworks.
- Touching a kid is "BUMANGGA!": the kid tips over, nothing else happens (no crash).
- `RoadSpawner.PistaStep` lays one centre-lane coin line that arcs over every row.

**Sipa** (a screen game like Palosebo)
- A giant sipa hangs over the road. The run pauses, the sipa falls, and you TAP when it's in the gold ring (it turns green) to kick it up. Each kick is a little faster.
- 12 s. 2 coins per kick; +10 at 8 kicks (`SipaGood`), +20 at 11 (`SipaGreat`). Ages 6–9 get a wider window.

**Checked (Unity Play, both spawned naturally with the order forced)**
- Luksong Baka: jumped rows 1, 2 and 4 and skipped row 3. Result: lukso=3, bangga=1, as planned. Coins included the arc coins.
- Sipa: perfect auto-taps gave 10 kicks and "GALING! 10 SIPA +30" (10×2 + 10). That's why the tiers were lowered from 10/15 to 8/11.
- Fixed after the first screenshot: the ring sat over the kid, and the kicking leg was hidden behind the body.
- Images: `docs/images/baka_*`, `sipa_*`.
- Saves unchanged.

**Not checked:** a phone (tap feel, jump timing). The kids and the sipa are simple shapes until DON's Meshy models arrive.

## UPDATE 32 (23 Nov): flyover sky run (DON's red marks: jump pads + buses / trailer / jeepneys with coins on top, "so the player can enjoy flying")
- **Where:** the MacArthur flyover straight (NoSpawn_FlyoverRampSplit, z 546–652). DON chose "sky run before the jam", so his `FlyoverJam_Permanent_v01` (z 575–645) and `FlyoverStretch_Fixed` coins are untouched.
- **Files:**
  - `Scripts/FlyoverSkyRun.cs` builds the set at runtime, with no scene change.
  - `Scripts/SkyRunSet.cs` plus `Resources/SkyRun/SkyRunSet.asset` (made by `Editor/SkyRunBuilder.cs`) hold the prefabs.
  - `UI/RelicSetHUD.cs` calls `FlyoverSkyRun.Ensure()`.
- **Layout:**
  - 3 road jump pads at z 550 with a 5.5 m launch (normal pads are 3.2 m).
  - From z 560.5: 04 PiTUPI bus (left, roof 3.5), 06 container hauler (centre, roof 4.09), 08 Biliwak transit (right, roof 3.72). They're parked with VehicleMover.Park, so the hazard lights blink and the roofs can be landed on.
  - Coins: a 3-coin ramp up from each pad, then a line along every roof.
  - Coins and vehicles have HandPlacedItem, so they come back. The pads re-arm whenever the runner approaches again (each lap).
  - Jeepneys didn't fit before the jam.
- **Checked (Unity Play, 22 m/s, invincibility off near the set):** left, centre and right lanes all flew (peak 5.4 m), landed on the roof and collected coins (5/8/6), with no crash. Images: `docs/images/skyrun_*`.
- **Not checked:**
  - Higher speeds on later laps (30+ m/s). The flight gets longer, so the runner may come down past the bus end, near the jam's motorcycle row (z 590).
  - The world bend on a phone build.
  - A phone.

## UPDATE 33 (23 Nov): Tumbang Preso (DON: "build tumbang preso too")
- `PistaKind.TumbangPreso` (appended). It's a screen game like Sipa and Palayok, now 7 mini-games in rotation.
- **World cue:** a bamboo arch with a "TUMBANG PRESO!" sign, a chalk circle with a giant lata, and a tsinelas on the sidewalk side.
- **Game, 3 throws:**
  - An arrow swings from the thrower's hand (faster each throw: 1.9/2.5/3.1; window 9°/7.5°/6°; slower and wider for ages 6–9). Tap while it's green (pointing at the lata) to throw.
  - TUMBA! means the can flies, for +10/+12/+15.
  - Then TAP FAST: 7 taps (5 for ages 6–9) in 1.7 s to grab the tsinelas before the guard resets the can. NAKUHA! gives +5; TAYA! gives no bonus.
  - All 3 hits plus all 3 grabs gives PERFECT +20.
- **Checked (Unity Play, auto-taps):** "PERFECT! +72", coins gained exactly 72 (10+12+15 + 3×5 + 20). Images: `docs/images/preso_*`. Saves unchanged.
- **Not checked:** a phone, and natural spawning (it was placed with DebugPlaceAhead).

## UPDATE 34 (23 Nov): sky run v2 — roof chains into the jam (DON: "facing towards the traffic, make more of the traffic to connect them, make the gap jumpable for parkour, remove the potholes")
All changes are made by `FlyoverSkyRun.cs` at runtime; the scene file is untouched.

**Facing:** every chain vehicle, new and the jam's own, now has yaw 0, so its back is to the runner and it goes with the traffic. Checked in screenshots.

**Roof chains**
- **Left lane:** transit → bus → 3 e-jeeps. They only step down or stay level, so there are no small step-ups; those caused crashes in about 1 run in 2. The gaps are spread so the chain ends 3 m (`JumpGap`) before the jam's Biliwak, and that step-up is a JUMP marked with a coin arc.
- **Right lane:** transit → e-jeep → commuter → Dyamante, then a jump onto the jam's Saraya e-jeep, then its Karatig, then a jump onto the Kismi e-jeep, then the last Karatig.
- **Centre lane:** the container hauler, then the clean ground way through.
- The jam's vehicles in the two side lanes get their VehicleMover turned on and parked, so their roofs can be landed on.

**Hidden (SetActive false):** all potholes, plus every jam or fixed ground item under a roof or in the landing spot after a chain (cones, the multicab, the motorcycle row, the cone barrier, the tricycle, ground coins under roofs). Sidewalk dressing is kept.

**Coins:** a ramp from each pad, a line on every roof, and an arc over each jump gap.

**Checked (Unity Play, 22 m/s, invincibility off near the set, a bot that jumps at roof edges):** left lane ×2 and right lane ×2, all with no crash, reaching z 631–639 on roofs with 0–2 jumps and 26–33 coins. Images: `docs/images/skyrun2_*`.

**Not checked:**
- A player who does NOT jump at a step-up: they hit the back of the jam vehicle and crash. That's the parkour risk DON asked for.
- Faster laps.
- A phone.

## UPDATE 35 (23 Nov): MUNTIK NA removed; sky run tightened with rainbow arcs
- `RunFun.cs`: the MUNTIK NA word, slow-mo and flash are OFF (`RemovedCloseCallCue = true`). A near miss still adds score and Lakas quietly.
- `FlyoverSkyRun.cs`:
  - Roofs that need no jump sit 0.3 m apart (`TightGap`). Each chain is slid so it still ends 3 m before the jam's vehicle.
  - A rainbow coin arc follows the pad launch onto the first roof, and another follows a 1.7 m jump over every jump gap. Both are drawn for 22 m/s.
- **Checked:** left lane in Play, no crash, 1 jump, 61 coins. The right-lane result is in the Editor.log line `[Sky3]` and was not read before the usage limit.
- **Not checked:** the screenshots of the arcs (saved as `sky3_*.png` in the scratchpad), and a phone.

## UPDATE 36 (23 Nov): Meshy jump pad + VFX (DON's Bamboo Arrow Mat + VFX sheet)
- **Imports:** DON's 8 Meshy zips are unpacked in `_Imports/Meshy_20261123/`:
  - Arrow Mat, Striped Candy, Bamboo Lantern, Clay Pot with Rope Handle, Orange Fragments, Tri-Color Medal, 2 bridges;
  - plus a "Sweet Surprise" zip that was also in Downloads.
  Only the Arrow Mat is used so far.
- **The mat:**
  - Decimated in Blender 5.1 (headless) from 408,780 to 6,000 tris.
  - Lives in `Art/Meshy_20261123/JumpPadMat/`; textures are 1024, and the material is `JumpPadMat.mat` (URP Lit).
- **`Editor/JumpPadMeshyBuilder.cs`** (menu: Malolos Rush/Jump Pad: Use Meshy Mat) edits `Prefabs/JumpPad/Obs_JumpPad.prefab`:
  - A `MeshyMat` holder turns the mat 180 (launch edge and arrows toward +Z) and scales it to 2.28 × 0.33 × 3.0 m.
  - The old primitive parts only have their renderers switched off.
  - Three additive gold chevron overlays sit on the mat's arrows (texture `JumpPad_ChevronGlow.png`, material made from Resources/PickupFx/M_ShineCore), plus a soft `PadHalo`.
  - Collider, `JumpPad` timing and launch height are unchanged.
- **`Scripts/JumpPadGlow.cs`:** a warm gold wave runs through the chevrons from the low edge to the launch edge every 0.9 s, and the halo breathes.
- **`Scripts/JumpPadFx.cs`** (called from `JumpPad.TryLaunch`, replacing the green burst):
  - a gold flash at the lip (billboard, 0.3 s);
  - 3 gold PickupShine bursts;
  - a gold TrailRenderer on the runner's chest for 0.6 s.
- **Checked (Unity Play):** the flyover pads show the Meshy mat with glowing chevrons that read at 12–25 m; the launch shows the trail and sparkles. Images: `docs/images/jumppad_meshy_*`. Backup: `docs/backups/backup_jumppad_meshy_2026-11-23/`.
- **Not checked:**
  - The flash frame itself (the screenshot timing missed it).
  - The world bend on the overlays in a build.
  - A phone (frame cost: 6k tris per pad).

## UPDATE 37 (23 Nov): DON's other Meshy models swapped in
- **Decimated in Blender 5.1** (headless), in `Art/Meshy_20261123/Props/` with 512 textures and BentLit materials (`*_Bent.mat`):
  - Candy 1.5k
  - "Lantern" (a bamboo pole with a red prize bag) 394k → 2.5k
  - Clay Pot 310k → 3k
  - Pot Shards 58k → 2k
  - "Tri-Color Medal" (looks like a sipa) 133k → 2k
  - Timber Bridge 891k → 6k
  - Wooden Bridge 474k → 6k
  - Sweet Surprise gift 116k → 3k
- **`Editor/MeshyPropsBuilder.cs`** (menu: Malolos Rush/Meshy Props: Build):
  - makes normalised prefabs in `Prefabs/Meshy/` (bottom at 0, longest side 1 m);
  - makes `Resources/Pista/PistaMeshySet.asset` (`Scripts/PistaMeshySet.cs`);
  - gives the Sorpresa box (`Resources/Choice/Obs_Sorpresa`) the Meshy gift. The old box renderers are only switched off.
- **`PistaGames.cs` uses them**, falling back to the old shapes if the set is missing:
  - Palosebo: the pole + prize bag (7 m).
  - Basag-Palayok: 3 clay pots (1.6 m).
  - Sipa: the giant sipa (3.6 m).
  - Pabitin: the gift boxes (0.8 m; grand 1.15 m) and the candies (0.75 m).
- **Not used yet:** Pot Shards, and the 2 bridges (they could become bamboo bridge deck pieces).
- **Checked:** Unity Play screenshots of Palosebo, Palayok, Sipa and Pabitin, plus an offscreen render of the Sorpresa prefab. Images: `docs/images/meshy_*`. Saves unchanged.
- **Not checked:** the world bend in a build, and a phone.

## UPDATE 38 (23 Nov): all Meshy imports in use; bridges + pot shards (DON: "use the bridges, use all new imported assets, down scale them to fit a phone")
- **Bamboo shortcut bridge** (`MeshyPropsBuilder.BridgeLook`, prefab `Resources/Bridge/Obs_BambooBridge`):
  - Measured: the Meshy TIMBER bridge is itself a ramp (its deck rises 0.12 → 0.51 along its length) and the WOODEN bridge is flat.
  - The ramp is the timber piece, stretched to 9 m and lowered so it starts at the road.
  - The deck is wooden pieces (about 6 m each, railings about 1 m) on bamboo stilts.
  - The old bamboo and flag meshes are switched off.
  - Colliders, the gap, the warning stripes, the TALON! signs and BambooBridge.cs are unchanged, so jump and fall behave as in UPDATE 26.
  - Total 25k tris: the bridges were re-decimated, wooden 2k and timber 3k.
- **Pot shards:** after Basag-Palayok, each broken pot's Meshy model is hidden and Meshy shards land on the road under it (`PistaGames.ShardsOnRoad`, `PistaMeshySet.shards`).
- **Phone sizes:** every Meshy model is decimated:

  | Model | Tris |
  |---|---|
  | Pad mat | 6k |
  | Lantern pole | 2.5k |
  | Clay pot | 3k |
  | Shards | 2k |
  | Sipa ("medal") | 2k |
  | Gift | 3k |
  | Candy | 1.5k |
  | Wooden bridge | 2k |
  | Timber bridge | 3k |

  Textures: props 512, pad 1024. (Later: the 4K source PNGs were shrunk to 1024 to keep the repo small.)
- **Checked:** renders of the bridge (side, ramp, gap); shards present in the scene after a Palayok game (`Meshy_PotShards(Clone)` found). The shard screenshot was overwritten.
- **Checked later:** a Play run on the new bridge. The runner walked the Meshy deck, got TALON!, jumped the gap and landed back on the deck (y 2.31, z 49.8) with no crash. Image: `docs/images/meshy_bridge_inrun_2026-11-23.png`.
- **Not checked:** a phone.

## UPDATE 39 (23 Nov): fiesta stalls at every Pista (DON's Meshy market stand + fish ball cart)
- **What:** every Pista mini-game arch now has DON's Meshy **Sunshine Market Stand** on the left sidewalk (5 m before the arch, counter facing the road) and the **Fish Ball Cart** on the right sidewalk (3 m before). Outside the road edges, no colliders, never in a lane. Runtime only, no scene change.
- **Code:** `PistaGames.FiestaStalls(ev)` (called at the end of `Place`; constants `StallOut 2.2, StallSize 2.8, CartOut 1.8, CartSize 2.4`). `PistaMeshySet.stall / cart`; `MeshyPropsBuilder` makes `Meshy_MarketStand` / `Meshy_FishBallCart` (same normalised prefab + BentLit).
- **Phone size:** the cart decimated to 3,000 tris. The stall could not be decimated (1.77M tris; collapse wrecked it at 40k), so it was **rebuilt**: voxel remesh 12 mm, decimate to 8,000 tris, new UVs, colour baked from the original into a 1024 texture (script: `docs/backups/backup_fiesta_stalls_2026-11-23/blender_bake_lowpoly.py`). Textures import 1024, Android 512. All 4K Meshy source PNGs in `Art/Meshy_20261123` were shrunk to 1024.
- **Checked:** Play run with a Palosebo placed ahead: both props on the sidewalks, lanes clear. Image: `docs/images/fiesta_stall_cart_ingame_2026-11-23.png`. Saves restored (coins 3019, runs 737, best 11974).
- **Not checked:** a phone. The skewers on the stall are softer than the original (bake).
- Backups: `docs/backups/backup_fiesta_stalls_2026-11-23/`.

## UPDATE 40 (23 Nov): taho vendor beside the Pista stall
- DON (via a pasted placement plan) chose: add the taho vendor; keep Claude's 8k stall, not the heavier optimized stand in `Exports/MeshyMarketOptimized` (13.7 MB FBX). Cart/stand stay at every Pista (no extra roadside spawning yet).
- **Model:** Meshy Island Kid + Water Carrying Pole, joined with Codex's pole fit from `Exports/TahoPreview/preview.py`, rebuilt to 5,000 tris with one baked 1024 texture (`Art/Meshy_20261123/Props/TahoVendor.fbx`; script `docs/backups/backup_fiesta_stalls_2026-11-23/blender_taho_combine_bake.py`). Static (no rig).
- **Code:** `PistaMeshySet.taho`, `MeshyPropsBuilder` `Make("TahoVendor")`, `PistaGames.FiestaStalls` puts him 1.3 m outside the left road edge, 1.6 m before the arch, facing the road, 1.55 m tall.
- **Checked:** Play run (Palosebo placed ahead): vendor beside the stall, lanes clear. Image `docs/images/taho_vendor_ingame_2026-11-23.png`. Saves restored (coins 3019, runs 737, best 11974).
- **Not checked:** a phone. Not committed (no "push" yet).

## UPDATE 41 (27 Nov): jump cars + more jump-over obstacles (DON: "build cars so they jump over and run over it on the roads, and give me more they can jump over")
- **Jump cars:** `Obs_ParkedSedan_Game` (white) and `Obs_ParkedSUV_Game` (red), from Claude's parked-car kit (`Art/PaseoBayan_v01/Parked_*.fbx`). Stopped vehicles (VehicleMover, parked by RoadSpawner with hazard lights), so the spawner treats them as walls: side lanes only on MacArthur, never an unfair row. Dodge them, or JUMP before one: `Scripts/CarRoofHop.cs` lifts the jump onto the roof (reach 3.2 m before the bumper, apex 0.3 m above the roof, the car's collision is paused while the runner rises past the bumper), then drops them onto the roof (`PlayerController.SnapDown`, new) so they run across it; first landing shows "SAKAY!" with a gold burst. Running in without jumping is still a crash.
- **New jump-over obstacles** (top 0.98-1.02 m, yellow jump chevrons like the cargo spill): `Obs_BambooFall_Game` (bamboo poles on sawhorses with an INGAT! sign), `Obs_SackStack_Game` (rice sacks, BIGAS), `Obs_FruitCrates_Game` (mango crates, MANGGA).
- **Builder:** `Editor/JumpObstaclesBuilder.cs` (Tools > Malolos Rush > Obstacles: Build Jump Cars + Jump Obstacles). Adds all five to `ZoneProfile_STICollege` and `ZoneProfile_MalolosFlyover` centre-lane lists (weights 1 / 0.8 cars, 1 others); nothing removed. Paseo's profile untouched (DON called it perfect).
- **Checked (Editor Play, temporary hooks, deleted):** car placed in the runner's lane at ~20 m/s: sedan jump at 3.4 m / 1.3 m / 5.8 m before the bumper and SUV at 3.0-3.3 m / 1.9 m all landed on the roof, ran off the back, no crash. SUV jump only 1.1 m before the bumper (0.05 s) still crashes (fair: too late). 45 s invincible MacArthur run (745 m): SUV 5, sedan 2, sack stack 1, cargo spill 4 spawned; saves restored (coins 3019, runs 737, best 11974). Preview image `docs/images/jump_obstacles_set_2026-11-27.png`.
- **Not checked:** a phone; how often it feels (DON); a screenshot of the runner on a roof (the hook grabbed the wrong camera).
- Backups: `docs/backups/backup_jump_cars_2026-11-27/` (both zone profiles, PlayerController.cs).

## UPDATE 42 (28 Nov): Karatig Jeepney Rush (DON's Mini-Game Expansion Pack, event 1; reward = Heritage Keys, DON's pick)
- **Pack:** `_Imports/MiniGamePack_20261128/` (master prompt, design, implementation guide, reference images). Its "one universal Relic currency" maps to the game's **Heritage Keys** (GameManager.AddHeritageRelic, banked at Game Over); coins stay the shop money; RelicManager relics are one-of-a-kind museum items and are not used.
- **What it does:** on a clean ~120 m stretch a Festive Malolos Karatig (existing `GamePrefabs/05_Malolos_Karatig_Incoming_Festive_Game_v01`, look only: no colliders or scripts) drives 20 m ahead of the runner along centre -> left -> right -> centre (30 m legs, 7 m smooth lane changes) and a 37-coin gold trail follows its lanes. Banner "KARATIG JEEPNEY RUSH!" and a compact pill "KARATIG RUSH 12/24" under the HUD (navy glass, gold top line, safe-area aware). 65% of the trail = +1 Heritage Key, 90% = +2 ("PERFECT! +2 HERITAGE KEYS", blue burst, fireworks); less = "SAYANG! x/24", never a crash. Reward granted once per event.
- **Code:** `Scripts/KaratigRush.cs` (event: jeepney, banner, count, reward, cleanup on finish, death or a new run; everything follows the runner's position so pause freezes it), `Scripts/KaratigRushSet.cs` + `Resources/Karatig/KaratigRushSet.asset` (the jeep prefab), `RoadSpawner.KaratigStep` (first ~900 m, then every 1000-1400 m; reserves the stretch like a Pista game: FeatureRoom spacing, no hazards/power-ups/pads, no oncoming traffic, other coins cleared, never with a Pista game, Bilis or a motorcycle ride), `CoinCollectible.Collected` (new static event with the pickup position), `RelicSetHUD` Ensure line.
- **Checked (Editor Play, temporary hook, deleted):** event due -> placed on the first row (diagnostics "karatig: placed=1"), started at 193 m; a lane-following bot collected 27/37 (target 24) -> run keys 0 -> 1; banner and jeepney seen in renders (`docs/images/karatig_rush_ingame_2026-11-28.png`). Earlier run with a 75% target: 27/28 -> no key, so the target was lowered to 65%. Saves restored (coins 3019, key wallet 25, runs 737, best 11974).
- **Not checked:** a phone; pause mid-event in Play (by design nothing moves while paused); the jeepney briefly not visible in one render right after it appeared.
- Backups: `docs/backups/backup_karatig_rush_2026-11-28/` (CoinCollectible.cs, RoadSpawner.cs, RelicSetHUD.cs).

## UPDATE 43 (28-29 Nov): all pack events themed by place + "earn it first" + the smaller mechanics and Relic Fever
- **DON's picks:** events THEMED BY PLACE; mini-games are the "dessert" ("pag hirapan muna bago mag mini game"): nothing before 1,200 m and 600 m of normal road between any two (`ThemedEvents.Earned`, also gates the Pista games, which used to start at 380 m).
- **Themed events** (`Scripts/ThemedEvents.cs`, replaces KaratigRush.cs; art in `Resources/Karatig/KaratigRushSet.asset`: jeep, band prefabs, stopped cars):
  Karatig Jeepney Rush (MacArthur) and Kalesa Escort (Casa Real, old outer road): a guide leads a coin trail, 65% = +1 Heritage Key, 90% = +2.
  Singkaban Festival (Paseo): 3 ribbons of the called colour (PULA/DILAW/ASUL) then a Singkaban arch = +1 key. Market Order (Public Market): 3 of the ordered pastry (ensaymada/inipit) = +1 key, wrong one = "HINDI 'YAN!". Marching Band (Cathedral, Bahay Paaralan): band on the sidewalks, jump over 4 of 6 drum rings = +1 key. Heritage Photo (125-140 m before a landmark showcase, the road there is already clear): a camera frame turns green, tap = "SNAP! +1 HERITAGE KEY" (no real camera).
- **RoadSpawner:** `ThemedEventStep` (kind by zone, each kind once per 2,400 m, tighter 20 m/10 m reservation); the themed event of a place goes FIRST and the Pista games/other features wait while it is owed (`ThemedOwedHere`), giving up after 350 m without room.
- **Road mechanics** (`Scripts/RunMechanics.cs`, `RoadSpawner.MechanicStep`, every 650-950 m from 500 m, no reward): Traffic Light Challenge (MacArthur: gantry blinks yellow, then red/green ~70 m before; stopped sedan/SUV in the red lanes - they are the jump-on cars; coins in the green lane), Market Cart Escape (Public Market: two carts roll in from the sidewalks and stop in the centre and right lanes; left lane open with coins), Festival Parade (Paseo and old town: three floats with dancers roll ahead in different lanes, spectators wave).
- **Coin streak + Relic Fever** (everywhere): streak chip from 10 coins; a coin that passes uncollected resets it. 40 in a row = RELIC FEVER x2 for 8 s (gold screen-edge glow, coins count double in GameManager/CoinCollectible); keep the streak through Fever = +1 Heritage Key. `CoinCollectible.Live` registry added.
- **Checked (Editor Play, temporary hooks, deleted):** bot runs: Singkaban 6/3, Market 6/3, Band 5/4, Photo snap -> +1 key each; Kalesa guide renders. Natural 11.7 km run after the priority fix: Photo, Market, Kalesa, Singkaban placed 2-3 times each in their zones, nothing before 1,200 m; Band and Karatig found no room in that run (short NoSpawn streets / floods), which is why the 350 m give-up was added (not re-run since). Traffic Light, Market Cart, Parade: bot on the safe lane touched nothing. Fever: on after 45 coins, off after 8 s, clean streak -> +1 key. Saves restored every time (coins 3019, key wallet 25, runs 737, best 11974). Images: `docs/images/*_2026-11-29.png`.
- **Not checked:** a phone; a full natural run after the give-up change; how often it all feels (DON). Fever's "harder coin formations" from the pack not done (it doubles coins instead).

## UPDATE 44 (29 Nov): Pista Bonanza bonus round, How To Play card, Meshy prompts (re-demo week)
- **Pista Bonanza** (DON: bonus round, option 1 = after a perfect event): `RunMechanics.StartBonanza` from `ThemedEvents.Finish` when the event is perfect (Karatig/Kalesa 90% of the trail, Singkaban/Market/Band 5+, Photo snap). ~7 s: road ahead reserved and cleared (`RoadSpawner.ReserveBonusRoad`), gold coin rows built as the runner goes across all three lanes (lines, centre arcs, a carpet, a zig-zag), runner can't crash, traffic that drives in poofs, gold glow, "BONANZA! +N" at the end. Rows anchored to the road centre (a mid-swipe start shifted them a lane before). Bonus coins never break the streak.
- **Checked:** bot perfect Singkaban 6/3 -> Bonanza started, +89 coins with all three lanes full, invincibility back off after, saves restored. Image `docs/images/pista_bonanza_2026-11-29.png`.
- **How To Play** (`UI/HowToPlayScreen.cs`, backup `docs/backups/backup_howtoplay_2026-11-29/`): new card 05 PISTA MINI-GAMES (intro "Run far first... win it for Heritage Keys!" + 8 rows: Karatig & Kalesa, Singkaban, Market Order, Marching Band, Heritage Photo, Traffic Lights, Pista Bonanza, Relic Fever; real Play captures `UI/Resources/HowToPlay_v01/Event*.png` or navy word tiles). Museum is now card 06. Checked with `HowToPlayCapture.Preview` at 1080x1920 and 1080x2400; not checked: a tablet, finger scrolling, a phone.
- **Karatig ride** (sumabit / back-door seat): NOT built: the ride system needs a fitted seat rig per vehicle (BikeRiderRig + RideFitProfile, like the Kalesa) - after the re-demo.
- **Meshy prompts** for ensaymada, inipit, parade dancers, float and spectators: `docs/MESHY_PROMPTS_2026-11-22.md` section F.

- **Later (DON: "the cards are small, I can't read it"):** How To Play now has a short intro card 05 PISTA MINI-GAMES and then ONE BIG CARD PER MINI-GAME (06 Karatig & Kalesa ... 13 Relic Fever: 640x280 picture or word tile, 32 pt line), Museum is card 14. Checked with HowToPlayCapture.Preview at 1080x1920 (several scroll points); not checked: tablet, phone.

## UPDATE 45 (29 Nov 2026): DEMO shortcut + corner fixes (re-demo)
- **DEMO button** (`UI/DemoShortcuts.cs`, made by `RelicSetHUD`): shown in a run ONLY while Developer Mode is on (`AdminMode.UnlockAll`), right edge under the middle. Tap = the game freezes (`BeginOverlayPause`) and a navy card shows 11 big buttons: KARATIG, KALESA, SINGKABAN, MARKET, BAND, PHOTO (red = mini-games), TRAFFIC, CARTS, PARADE (blue = road mechanics), BONANZA, FEVER (gold), CLOSE. A pick resumes with the normal 3-2-1 and places it ~40 m ahead through the REAL placement path (`RoadSpawner.DemoThemed` / `DemoMechanic` -> `PlaceThemedAt` / `PlaceMechanicAt`, split out of `ThemedEventStep` / `MechanicStep`): zones, coin trail, cleared road (planned hazards dropped, built ones poof). It skips the 1,200 m earn rule and the zone rule. A corner, flood or another event in the way = it keeps trying for 30 s ("DEMO: AFTER THE TURN..."). Photo uses `DebugStartPhoto`, Bonanza `StartBonanza(.3f)`, Fever `RunMechanics.DemoFever()`. Rewards are given as in a normal run; nothing else is saved. Screenshot `docs/images/demo_panel_2026-11-29.png`.
- **Bug fixed (also in normal play): events stuck "busy" after a corner.** Road mechanics and Bonanza ended only when the runner was far enough along their own straight; after a turn that number stops growing, so the market carts stayed busy forever (every later event blocked) and Bonanza never ended (runner invincible + gold glow for good). Now `RunMechanics` (mechanics + Bonanza) and `ThemedEvents` also end when the road direction turns (dot < .9) or after a run-distance guard. Bonanza rows now stop before the next corner (`RoadSpawner.MetresToCorner`); under 45 m of straight it waits for the turn (after 15 s it accepts 20 m).
- **Tested in Editor Play (bot + temp hook, deleted):** all 11 shortcuts placed and finished, no stuck event: Karatig +1 key, Band, Traffic (waited 17 s for a corner), Parade, Carts x2 (+30 coins each), Singkaban +1, Market +2, Photo +2, Bonanza +68 coins, Fever, Kalesa +74 coins +1 key. Pause mid-event froze everything (0.00 m) and resumed. Death mid-Singkaban cleared every event, Bonanza and Fever; Retry started clean (not earned, nothing busy, timeScale 1). Saves restored (3019 / 25 / 737 / 11974). NOT tested: a real phone, finger taps on the DEMO button, natural (non-demo) Band/Karatig placement after the give-up fix. Card height trimmed 1180 -> 1080 after the screenshot (not recaptured).
- Backup: `docs/backups/backup_demo_shortcut_2026-11-29/`.

## UPDATE 46 (29 Nov 2026): event props polished to Rounded Style 03 (DON: "polish the assets ... match my game art style")
- DON picked: Parade, Traffic light gantry, Singkaban ribbons + arch; method: Blender low-poly now. (Pastries + drum rings NOT done.)
- **Blender kit** `Blender Projects/Malolos Rush Assets/Town_Assets/EventProps_v01_claude_version/build_event_props.py` (+ preview.py, README; copy in `docs/backups/backup_event_props_2026-11-29/`). Soft bevels, round tubes, ART_DIRECTION palette, matte. Runner side = Blender +Y (Unity -Z).
  - `EP_TrafficGantry` 5.6k tris: galvanised poles with yellow/black base bands, braces, curved-cap arm, 3 signal heads with yellow backplates and visor hoods, a blank green street blade. Lenses stay Unity discs (painted red/amber/green at runtime) inside the visors.
  - `EP_ParadeFloat_Pink/Yellow/Blue` 5.6k each: pleated skirt, scalloped rim, cream deck, gold parol star at the back (runner side), corner posts with banderitas. The existing rounded dancers (`SingkabanParade_v02` DancerF / DancerM / DancerF_Yellow, still bobbing) and `Parade_FlowerArch` ride on it. Spectators = the RunFun cheering crowd (runner outfits playing Cheer) via new `RunFun.CrowdAlong`; block people only as a fallback.
  - `EP_SingkabanArch` 6.1k: twin bamboo posts with nodes, double curved top beam, kayas (shaved-bamboo curl) fans at the crown, quarters and posts, bougainvillea tufts, cream sign board (SINGKABAN stays a TextMeshPro), banderitas.
  - `EP_SingkabanRibbon` 0.6k: pleated rosette + cream inner ring + gold ring + button + two V-cut tails; material `EP_Tint` is recoloured per ribbon with `SetPropertyBlock(mpb, materialIndex)`.
- **Unity:** FBX in `Art/EventProps_v01/Models`, prefabs by **Tools > Malolos Rush > Event Props: Build** (`Editor/EventPropsBuilder.cs`) into `Art/EventProps_v01/Resources/EventProps/`, 28 URP Lit matte materials in `Art/EventProps_v01/Materials`. `RunMechanics.BuildLights/AddFloat/BuildParade` and `ThemedEvents.AddRibbon/BuildArch` load them (old primitive builds kept as fallback); roots toggle SetActive for the world-bend adapter. Shadows: floats only.
- **Demo shortcut fix:** `RoadSpawner.DemoRoom` now waits for no-spawn boxes (the flyover sky run had swallowed a demo Singkaban).
- **Checked in Editor Play** (DEMO shortcuts + temp capture hook, deleted): gantry with lit green lens, floats with dancers + crowd, coloured rosettes and the arch all render facing the runner; `docs/images/event_props_2026-11-29.png`. Saves restored (3019 / 25 / 737 / 11974). NOT checked: phone FPS with the new props, world-bend look, tablet.
- **Round 2 (same day, DON: "do the pastries and drum rings too"):** `EP_Ensaymada` 1.8k (smooth brioche swirl, butter cap, grated cheese, pink fluted liner, plate), `EP_Inipit` 0.85k (two chiffon layers, cream filling, crust, red label band, same liner/plate), `EP_DrumPad` 1.3k (marching drum lying on the road: red shell, gold ring rims, cream head, red target, gold zig-zag cord, crossed sticks; the whole drum pulses to the beat as "DrumPulse"). Builder run: `blender -b -P build_event_props.py -- <dir> food` builds only these. `ThemedEvents.AddPastry/BuildDrums` load them (blocks = fallback). Checked in Play: Market 6/6 (+1 key), Band drums readable; `docs/images/event_props_food_2026-11-29.png`.
- **Fix:** a perfect event starts Bonanza 1.2 s later; in that gap another event could be placed and overlap it. New `RunMechanics.BonanzaSoon` (on or pending) now blocks Pista / mechanics / themed placement and the DEMO shortcuts. Not re-run after this one-line change (compile only).

## UPDATE 47 (29 Nov 2026): Pista Bonanza coins readable (DON: "only 3 lanes ... coins in between ... hard to track to follow")
- Old rows had in-between coins (carpet, zig-zag), centre jump arcs and all three lanes full the whole way. New `RunMechanics.MakeRow`: every coin on a lane line at running height. First 30 m and last 30 m: all three lanes full. Middle: ONE gold path, one lane step at a time (centre, left, centre, right...), each lane held ~2 s at the runner's speed (`bLeg` = speed x2, 25-50 m) and the next lane's coins start ~0.6 s early (`bLead` = speed x0.6, 6-14 m) so the swipe is visible. `DebugBonanzaLane(ahead)` = test helper.
- Checked in Editor Play (DEMO Bonanza, bot follows the path): +87 coins, clean path; `docs/images/bonanza_lanes_2026-11-29.png`. How To Play: Bonanza picture replaced (old in `docs/backups/backup_bonanza_lanes_2026-11-29/`) and text now "Win a mini-game perfectly, then follow the gold coin path!". Not checked on a phone or by a human player.

## UPDATE 48 (29 Nov 2026): power-up pickups in Rounded Style 03 (DON picked: power-up pickups, Pista game props, motorbike too)
- `build_pickups.py` (same Blender folder as the event props; reuses its helpers): `PU_JumpBoots` 3.0k (green tsinelas on gold springs with white wings), `PU_DoublePera` 2.1k (two gold coins, raised "x2", sparkles), `PU_SiestaTime` 1.4k (puffy lavender pillow, floppy blue nightcap with cream brim + pompom, Z z z), `PU_HintCandle` 2.1k (cream candle with drips on a brass dish with ring handle, gold flame with a soft emission).
- Unity: FBX in `Art/PowerUps/PowerUpPickups_v02/Models`, **Tools > Malolos Rush > Power-Up Pickups: Build** (`Editor/PowerUpPickupsBuilder.cs`) writes `PowerUpThemes_v01/5, 6, 7, 9` (with PickupSpin). `PowerUpPickup` already loads that path, so its code-block placeholders are no longer built (code unchanged). **8 = Motorbike was already DON's own model (7k tris) and was not touched.**
- Checked in Editor Play (5 pickups placed ahead, frozen frame): all show with their shine; `docs/images/powerup_pickups_2026-11-29.png`. Shop / HUD icons are unchanged (2D art). NOT done yet: Pista game props (next).
- DON's economy question (29 Nov): outfits already cost Heritage Keys only (15-85); coins buy power-up upgrades (200/400/600), motorcycle rides (300), revives. Proposal waiting for DON: top outfits cost keys + coins.

## UPDATE 49 (29 Nov 2026): showcase jigsaw = drag and drop (DON: "drag ... from the below has a section table ... 9 grid at the center")
- `UI/ShowcaseQuiz.cs` jigsaw round rewritten (backup `docs/backups/backup_jigsaw_drag_2026-11-29/`): the postcard board is an empty 3x3 with a faint ghost of the photo (alpha .13); the 9 pieces wait shuffled on a wooden tray under it (scale .56, 5+4). Drag a piece (new `JigsawDrag` component, finger or mouse): dropped within 55% of a tile of its own slot = snaps in with a pop + rising chime; anywhere else = flies back to the tray. All 9 = built (+10 coins, as before). Time = AgeBand jigsaw seconds + `DragExtraSeconds` 8 (28 s for 13-17). Time up / built: every piece goes home, the cuts close, fact + source as before. Skip unchanged.
- Checked in Editor Play (simulated drops, not a finger): 9 pieces, wrong drop flew back, 9 right = "Built it! +10 coins"; `docs/images/jigsaw_drag_2026-11-29.png`. Ghost dimmed .2 -> .13 after the shot. NOT checked: real finger drag on a phone, tall/tablet screens, portrait photos (only Barasoain landscape photos exist).
- **Same day, polish (DON: "polish it more so it doesn't look too plain"):** real jigsaw pieces (knobs and holes, procedural `ShowcaseQuiz.PieceMask` textures, random knob direction per inner edge, flat border edges) with a cream cardboard rim and a drop shadow; the board = navy with the photo ghost (alpha .14) and cream piece outlines; banderitas along the postcard top; the tray is a wooden mesa (planks, light top lip, dark front lip) with a navy "PIECES n/9" chip; a snap gives a pop + 8-diamond gold sparkle (`Sparkle`). Mask textures are destroyed when the round ends. Checked in Play (simulated drops): `docs/images/jigsaw_polish_2026-11-29.png`. Tray scale .5 -> .58 after the shot (4 per row; not re-captured).
- Current Sipa Pista game captured for DON (world cue + screen game): `docs/images/sipa_current_2026-11-29.png`.

## UPDATE 50 (29 Nov 2026): top outfits cost Heritage Keys + coins (DON: "yes the mix of coins and keys for skins")
- Why: Bonanza / Relic Fever raise coin income, and coins only bought upgrades (200/400/600), rides (300) and revives. Keys stay the main gate.
- `HeritageRelicPrices.OutfitCoins(skinId)` (code table, not the asset): Barong 30 keys + 800, Officer 1899 35 + 1,200, Del Pilar 40 + 1,500, Festival/Singkaban 45 + 2,000, Heneral Luna 65 + 3,000, Singkaban girl 85 + 4,000. Street / PE / Farmer / Katipunero stay keys only.
- `SkinShop.CoinCost`, `KeysAndCoins` ("65 KEYS + 3,000 COINS"); `CanAfford` needs both; `TryPurchase` checks coins, spends keys (RelicWallet.TryBuy), then coins: nothing is spent if either is short. Runner Outfits (`WardrobeScreen`): locked line "Need n more Keys and m more coins.", progress "40 / 65 KEYS · 3,019 / 3,000 COINS", button "NEED 65 KEYS + 3,000 COINS" / "UNLOCK", confirm popup names both. Backups `docs/backups/backup_outfit_coins_2026-11-29/`.
- Tested in the Editor (Developer Mode off for the test only): 30 keys/500 coins = blocked, 20/900 = blocked, 30/900 = bought, 0 keys / 100 coins left. Saves restored (3019 coins, 25 keys, Barong not owned, Developer Mode on). NOT checked: the outfit screen layout with the longer labels (auto-size), a phone.

## UPDATE 51 (29 Nov 2026): Sipa = TILT game, your own runner, barrio yard (DON: "instead of tap, the gyro tilt the phone"; "use the in-game selected skin as a 2D model"; his two barrio references)
- `PistaGames.SipaGame` rewritten (backup `docs/backups/backup_sipa_tilt_2026-11-29/PistaGames.cs`): tilt the phone (`Input.acceleration.x`; the project uses the old Input Manager) to move the runner left/right; Editor: arrow keys / A-D, or drag when there is no tilt sensor. The sipa falls with sideways drift; when it reaches your foot and you are within `reach` (95, 120 for the youngest age band) it is kicked up automatically, each kick a little higher and drifting further; a gold landing marker shows where it will come down. Ground = "Nahulog! Again!" and it drops again. 15 s; 2 coins a kick, +10 at 7 (GALING!), +20 at 11 (ASTIG!).
- The player is a 2D picture of the equipped outfit: `RunnerSnapshot` renders the real runner (frozen running pose) from the front with a temporary camera on layer 31, copied to a Texture2D (`Keep`; render textures were wiped a frame later) and retried up to 10 frames if empty. The runner's skinned bounds are broken (km away, moving every frame), so for the shot each SkinnedMeshRenderer gets a sane local box (`updateWhenOffscreen` off), restored right after. Fallback: a flat kid.
- `BarrioBackdrop` (Sipa only; other Pista games keep the fiesta sky): morning sky, far tree line, coconut palms, a river glimpse, a bamboo clump, a bahay kubo on stilts, a dirt yard with grass tufts and bushes, two kids and a puppy bobbing. Flat 2D shapes, no textures.
- Checked in Editor Play (bot steering via `DebugSipaSteer`): School Boy picture shows, 10-13 kicks per game, result banner; `docs/images/sipa_tilt_barrio_2026-11-29.png`. NOT checked: real phone tilt feel / sensitivity (x2.2 gain, 900 units/s), other outfits' pictures, tablets.

## UPDATE 52 (29 Nov 2026): Pista game props polish (DON: "continue the pista game props polish")
- Every Pista entrance (all 7 games share it, `PistaGames.cs`; backup `docs/backups/backup_pista_props_2026-11-29/`): the sign is a rounded cream board on a rounded red rim (procedural `RoundRect` mesh) with bamboo bars top and bottom and two ropes up; banderitas are real triangle pennants (`Pennant` mesh, was diamond cubes); bamboo poles get a rounded top, a cream rope lashing and a leaf tuft; beams get node rings and rope lashings. Everything keeps the bent Pista materials (`Mat`), so it still curves with the world.
- New Blender models (same kit, `build_event_props.py -- <dir> pista`): `EP_Lata` 1.5k (ribbed tin, red label) and `EP_Tsinelas` 1.1k for Tumbang Preso; `EP_KidCrouch` 2.8k (Luksong Baka kid, shirt recoloured per row) as a STAND-IN: DON will make the kid in Meshy (prompt 36 + pose turnaround in `docs/MESHY_PROMPTS_2026-11-22.md` section G, `docs/images/luksong_baka_kid_*.png`). `PistaGames.PropModel` loads them and swaps their materials for bent ones (blocks = fallback).
- Kept as they were: DON's Meshy prize pole, clay pots, sipa, gifts/candy; the Patintero guards (real runner outfits).
- Checked in Editor Play: `docs/images/pista_props_before_2026-11-29.png` vs `..._after_...`. NOT checked: a phone, the lata close up in a real run.
- **Luksong Baka kids = DON's 4 Meshy models (same day):** zips unpacked to `_Imports/LuksongBaka_20261129/v0-v3` (not committed); `Blender Projects/.../LuksongBakaKids_v01_claude_version/process.py` decimates each ~1M -> 6k tris, feet at 0, centred, scaled so the TOP OF THE BACK is 1 m, head toward the road forward, base colour kept at 1024 px -> `Art/EventProps_v01/Models/EP_BakaKid0-3.fbx/.png` -> prefabs `EventProps/EP_BakaKid0-3` (builder now copies `_BaseMap`). `CrouchKid` picks one of the four per kid (random start per row, a little random turn) scaled to the row height; `PropModel` keeps textures on a bent Pista material (`TexMat`). My `EP_KidCrouch` stays only as the fallback. Kid 1's head sits ~25% above its back (looks up a little). Checked in Editor Play: `docs/images/luksong_baka_meshy_kids_2026-11-29.png`. NOT checked: a phone.
- **Same day (DON: "the bent kids are too small, awkward, the gap too big?"):** `BakaHeights` .6/.82/1.02/1.22 -> .88/.98/1.08/1.2 (kid-sized on every row; the jump is 1.7 m so all stay clearable) and a soft dark patch under each kid. The 20 m between rows is KEPT on purpose: Pista games come after 1,200 m at 24-32 m/s and one jump (0.62 s) flies 15-20 m, so closer rows would land the runner on the next kid. `docs/images/luksong_baka_bigger_kids_2026-11-29.png`.
- **Same day (DON: "luksong baka still awkward, what's missing"):** each kid now plays on a banig (rounded mat in the row colour with cream/dark stripes) and breathes (`PistaBreathe`); two gold chevrons on the road 7.5 m before every kid show where to jump; the cheering crowd (`RunFun.CrowdAlong`) lines both curbs along the rows. Checked in Editor Play: `docs/images/luksong_baka_life_2026-11-29.png`. NOT checked: a phone.

## UPDATE 53 (30 Nov 2026): Luksong Baka choices + screenshots of every mini-game (DON: "sure 1 and 2, and give me every screenshot")
- Luksong Baka (`PistaGames`, backup `docs/backups/backup_baka_choice_2026-11-30/`): each row has a SMALL / MEDIUM / TALL kid in random lanes (`BakaSizeHeights` .8/.98/1.18 m + 3 cm per row; `BakaSizeCoins` 5/9/15) and one GOLD BAKA per row (gold banig + spinning glowing star, x2 coins, never in the same lane twice in a row; all 4 gold = +1 Heritage Key, "4 GOLD BAKA! +1 KEY"). Messages "ANG TAAS!" (tall), "GOLD BAKA!"; intro "Tall kid = more coins. GOLD = x2!". The centre coin line over the rows (`RoadSpawner.PistaStep`) is removed so every lane is a real choice. NOT played by hand.
- Screenshots of all 18 mini-games (two frames each, Editor Play, Tanong Gates and landmark stops switched off for the shots): `docs/images/minigames_2026-11-30/1_themed_events.png`, `2_road_bonanza_fever.png`, `3_pista_games_a.png`, `4_pista_games_b.png`. Carts / Parade / Bonanza frames missed their props (a corner right after the start); Photo shows no frame UI in the grab.

## UPDATE 54 (30 Nov 2026, Claude Code): road events "missing visuals"
- DON flagged Carts / Parade / Bonanza screenshots with no props. Cause: the capture grabbed 1.6 s after the DEMO press, but DEMO waits (up to 30 s) for a straight road after a turn. Recaptured with a hook that waits until the event is really on: all four show their props (`docs/images/minigames_2026-11-30/5_road_events_recapture.png`, rows Traffic, Carts, Parade, Bonanza).
- "What is happening" cues (`RunMechanics.cs`, backup `docs/backups/backup_road_cues_2026-11-30/`): a title shout ~55 m before the stretch ("TRAFFIC LIGHT! RUN THE GREEN LANE", "KARITON! CARTS ROLLING IN", "PARADA! DODGE THE FLOATS"), a cheer + 1 firework when passed ("GREEN LIGHT, GALING!" / "LIGTAS! NICE DODGE!"; not on a turn-cut end), and a bobbing yellow "!" sign over each market cart (shrinks once the cart has stopped).
- Tested: Play capture run, saves restored (3019 / 25 / 737 / 11974). Shout text is screen UI and does not show in the camera grabs. Not phone-tested, not committed.

## UPDATE 55 (30 Nov 2026, Claude Code): Market and Carts polish (DON: "polish others")
- Market (`ThemedEvents.cs`, backup `docs/backups/backup_market_polish_2026-11-30/`): an ORDER board over the road at the stretch start (bamboo posts, pink frame, pennants, "ORDER: <pastry>" text, the ordered pastry spinning on top); pastries 1.5 -> 2.0 scale, each on a woven bilao tray on the road (`Bilao`, `OrderBoard`).
- Carts (`RunMechanics.cs`): cart model 2.4 -> 3.0 scale; awning and "!" sign raised to match. Collider unchanged.
- Checked in an Editor Play capture (`docs/images/minigames_2026-11-30/6_market_carts_polish.png`); saves restored. Not phone-tested, not committed.

## UPDATE 56 (30 Nov 2026, Claude Code): studio-quality mini-game pass (DON goal: "polish all mini games assets ... multimillion company style")
Backups: `docs/backups/backup_overlay_portraits_2026-11-30/` (PistaGames.cs, ThemedEvents.cs).
- Screen games (Palosebo, Palayok, Tumbang Preso): the block kids are replaced by the illustrated outfit pictures in `UI/Resources/SipaArt` (`SkinArt`, `MyArt`, `Portrait`): the player is the equipped outfit, the Preso taya is SK_Street_M (mirrored); Palayok draws the red piring over the portrait's eyes. Block kids stay as a fallback if the art is missing.
- Fiesta backdrop: the cheering crowd is 9 illustrated outfits (bobbing, waist-deep behind the grass) instead of block heads; a soft town skyline (`Skyline`: church with bell tower, bahay na bato with lit capiz windows, swaying palms) adds depth.
- Props drawn properly: inked clay pot (belly shading, lip, dotted band, paper fringe), inked lata (ribs, rims, star label, shadow), Palosebo prize sack (gathered top, shading, shine, gold pole cap), tsinelas (rim, footbed, V strap).
- `PistaSwayUi` now sways around each item's own starting angle (before, it reset everything to 0 deg).
- Photo: a PHOTO SPOT arch with a camera on top stands where the tap window turns green (100 m before the landmark), plus white frame corners on the road (`ThemedEvents.PhotoArch`).
- Singkaban: each rosette gets a gold medal halo and a matching colour spot on the road, and sways to face the runner instead of spinning edge-on.
- IMPORTANT: `UI/Resources/SipaArt/*` (the outfit pictures + Riverside) was never committed; Sipa and now these screens load it. It must go in with the next push. Sipa also has a null guard now.
- Checked in Editor Play captures (`docs/images/minigames_2026-11-30/7_studio_polish.png`); saves restored (3019 / 25 / 737 / 11974). The tsinelas redraw compiled but was not re-captured. Not phone-tested, not committed.

## UPDATE 57 (30 Nov 2026, Claude Code): Sipa pictures back to Sipa only; Patintero court
- DON: "don't use the Sipa characters on other mini-games". Palosebo, Palayok and Tumbang Preso are back to their drawn kids, and the fiesta crowd is back to the block fans (the helpers `SkinArt`/`MyArt`/`Portrait` were removed). Kept: skyline, inked pot/lata/sack/tsinelas, PHOTO SPOT arch, Singkaban medals.
- New art is requested from Codex: `docs/CODEX_PROMPT_MINIGAME_ART_2026-11-30.md` (files go to `UI/Resources/PistaArt/`; Claude Code wires them in after).
- Patintero: a chalk court the whole way (side lines, dashed lane lines), bolder cross lines with a colour edge, and a red ring + pennant under each guard (`TayaRing`, scaled against the skin's own scale). Seen from a distance in Play; the guards up close were not captured.
- The UPDATE 56 portrait notes no longer apply. SipaArt still has to be committed for Sipa itself.
- Patintero guards (follow-up): the guard skins now use `updateWhenOffscreen` and `AlwaysAnimate` (their skinned bounds are the same broken ones as the runner's). A Play log shows all 4 guards present and visible at their lines; from the runner camera they sit partly behind the centre-lane coin trail. The tsinelas redraw shows in a Tumbang Preso capture. Saves restored.

## UPDATE 58 (30 Nov 2026, Claude Code): original drawn kids for the screen games
- `PistaGames.DrawKid` / `Inked`: an original inked cartoon kid built from UI shapes (outline on every part, eyes with glints, brows, cheeks, smile, short hair or pigtails, shirt with collar and stripe, shorts, tsinelas; arms on shoulder pivots, 0 = hanging, 180 = up). No Sipa art.
- Used for the Palosebo climber (arms up), the blindfolded Palayok hitter, the Tumbang Preso thrower and taya (arms out), and the fiesta crowd (11 cheering kids, mixed skin tones and hair, bobbing).
- Checked in an Editor Play capture (`docs/images/minigames_2026-11-30/8_drawn_kids.png`); saves restored. Codex art (`docs/CODEX_PROMPT_MINIGAME_ART_2026-11-30.md`) can still replace these later.

## UPDATE 59 (30 Nov 2026, Claude Code): environment art for the screen games (DON: "improve the environment art")
Backup: `docs/backups/backup_screen_env_2026-11-30/PistaGames.cs`. The single blue silhouette skyline (`Skyline`) is replaced by `Environment(d, h, bleed, kind)`: drifting clouds (`PistaDriftUi`), two layers of hills, then a place per game, drawn from UI shapes with inked outlines and a light haze (`Hz`) so the game pieces stay brightest:
- Palosebo `TownPlaza`: stone plaza, cream church with pediment, rose window and three-tier bell tower, bahay na bato (stone ground floor, wooden upper floor with capiz windows, terracotta roofs), trees, lamp posts with string lights.
- Palayok `BarrioYard`: dirt yard with grass tufts, two nipa huts on stilts (woven walls, thatch roof with fringe, ladder), coconut palms with swaying fronds, banana plants, bamboo fence.
- Tumbang Preso `BarrioStreet`: sari-sari store (goods, grille, striped awning, bench), houses with GI roofs, a basketball ring, power posts and wires, a low wall with bougainvillea.
Checked in an Editor Play capture (`docs/images/minigames_2026-11-30/9_screen_environments.png`); the hills were made a little stronger after it (compiled, not re-captured). Saves restored. Not committed.

## UPDATE 60 (30 Nov 2026, Claude Code): screen kids come alive; Pabitin parol (DON: "more changes" - mini-game screens + road mini-games)
- `PistaKidLife` on every drawn kid (`DrawKid`): breathing, blinking eyes, gentle arm sway; the crowd cheers with waving arms. `Pulse()`: the Palosebo climber swaps arms on every tap, the Palayok hitter swings both arms with the stick, the Tumbang Preso thrower throws. Backup `docs/backups/backup_screen_env_2026-11-30/PistaGames_before_kidlife.cs`. Capture: `docs/images/minigames_2026-11-30/10_screen_kids_alive.png` (motion is not visible in stills).
- Pabitin: a glowing paper star lantern (parol) with tails hangs between the lanes on every beam, above the prizes (no colliders, breathes). Capture: `11_pabitin_parol.png`.
- Saves restored after every test. Not committed, not phone-tested.

## UPDATE 61 (30 Nov 2026, Claude Code): HD real photos for the Barasoain puzzle and album (DON: "make it more HD", "like in real life")
- DON chose Wikimedia Commons and approved 6 files; they replace the low-poly renders in `UI/Resources/ShowcasePhotos/barasoain_1..6.png` (now 1800x1200 / 1200x1800, Android cap raised 1024 -> 2048). Old renders: `docs/backups/backup_puzzle_photos_2026-11-30/`. Originals: `_Imports/Commons_Barasoain_20261130/` (not committed).
- Credits are required (CC BY-SA): `ShowcasePhotoLibrary.Set.credits` / `Credit(i)`; shown under the puzzle timer and on the back of each album polaroid. Full list with links: `docs/CREDITS_PHOTOS.md`.
- Puzzle capture: `docs/images/minigames_2026-11-30/12_puzzle_hd_photos.png`. Saves restored.
- DON asked about a 2D comic version: two automatic comic filters were tried (`13_comic_filter_test.png`); both look cheap (blotches, lost detail), so they were not used. A good comic look needs a real illustration.

## UPDATE 62 (30 Nov 2026, Claude Code): road mini-game effects + landmark arrival arch (DON: polish Patintero, Karatig/Kalesa, Band, Market/Singkaban; landmarks "arrival moment")
- `ThemedEvents.cs` (backup `docs/backups/backup_road_games_2026-11-30/`): music notes float up from the Karatig jeepney; pale dust puffs behind the kalesa (`GuideFx` / `TickFx`, a few shapes, no colliders, cleared with the event); pink + blue confetti on every good Band beat; the cheering crowd (`RunFun.CrowdAlong`) lines Singkaban and Market (`CheerCrowd`, 2.6 m past the lanes, like the parade crowd).
- New `Scripts/LandmarkArrival.cs` (runtime, no scene change): 70-140 m before a landmark showcase trigger (Barasoain, Casa Real, Cathedral, Bahay Paaralan, Bautista house; not STI) a welcome arch stands over the road (bamboo posts, "MALIGAYANG PAGDATING!" + the landmark name, two Philippine flags, flag-colour bunting), plus the cheering crowd when no event uses it; removed once passed. Note: the TextMeshPro letters do not bend with the world, so from far away the text sits a little above the board; it lines up from ~40 m.
- Patintero: the court and guard rings from UPDATE 57 stay; no further change.
- Captures: `docs/images/minigames_2026-11-30/14_road_games_and_arrival.png` (Market crowd later moved from 1.5 to 2.6 m, not re-captured). Grounds detail around landmarks was not done (needs DON's marks; NoSpawn areas there are hand-built). Saves restored. Not committed.
- (UPDATE 62 follow-up) The welcome arch lettering is now baked into a texture on the board (a hidden orthographic camera on layer 29 renders the two TextMeshPro lines once per landmark), so it bends with the world and no longer floats above the board from far away. Market crowd at 2.6 m re-captured. `docs/images/minigames_2026-11-30/15_arch_baked_text_market.png`.

## UPDATE 63 (30 Nov 2026, Claude Code): DON's Meshy buses in traffic ("so the green and yellow buses are not redundant")
- Source: `D:/Downloads/Meshy_AI_First_North_Luzon_Transit_Bus_*` and `Meshy_AI_Red_City_Bus_*` (unpacked in `_Imports/Buses_20261130`, not committed). 479k / 683k tris: too heavy. DON's low-poly export (3k tris) has no texture, so it is not used.
- `Town_Assets/Buses_v01_claude_version/bake_buses.py`: decimate a copy to ~16k tris, fresh UVs, bake the high-poly colour to 2048 (Meshy UVs broke when decimated: white patches on the windows). Coach: red / yellow / blue side swoosh from DON's photo + fictional name "FIRST NORTE TRANSIT". Red bus: white plate + "MALOLOS CITY LINK" over the Chinese characters Meshy put on its sides. ~22k tris each.
- Unity: `Art/Vehicles/Meshy_Buses_v01` + `Editor/MeshyBusBuilder.cs` (Tools > Malolos Rush > Meshy Buses: Build): game prefabs `13_NorteTransit_Bus_Game`, `14_MalolosCityLink_Bus_Game`, copies of `04_PiTUPI_G_Bus_Game` (same VehicleMover, collider) with the visual swapped, scaled to the old length / never taller than the old bus, turned to face like the old one (checked in a side-by-side render).
- Traffic: `ZoneProfile_STICollege` and `ZoneProfile_MalolosFlyover` - every PiTUPI entry now shares its weight 50/50 with the Norte coach, every Biliwak entry 50/50 with City Link (same total bus share). The scene's own RoadSpawner lists and the SkyRun set are unchanged.
- Play check (after Unity reopened): both placed 55 / 75 m ahead in the side lanes the way RoadSpawner sets vehicles up (SetPathDirection) - both drive down the road with their rear to the runner like the old buses (`docs/images/new_buses_driving_2026-11-30.png`). A 70 s random run earlier spawned only old buses (weights are 50/50, so it is chance). Saves restored. Not committed.

## UPDATE 64 (1 Dec 2026, Claude Code): unique mini-game mechanics + breathers (DON: "make the mini games mechanics unique and better so it gives another room of breather than just running"; he picked all four)
Backup: `docs/backups/backup_minigame_mechanics_2026-12-01/` (PistaGames.cs, RoadSpawner.cs, ThemedEvents.cs before the change).
- **Market = memory order** (`ThemedEvents.cs`): 3 pastries in a random order (never all the same). The board shows them with 1-2-3 tags; the HUD pill shows the order for 3.5 s, then `???` for the rest (done ones turn green). Every row has BOTH pastries in two lanes; only the right NEXT one counts ("MALI ANG ORDER!"). Key at 3/3.
- **Tumbang Preso = flick throw** (`PistaGames.PresoGame`): swipe up anywhere; direction aims, length is strength (380 design units = full). Too short "KULANG!", too long "SOBRA!", off-line "SABLAY!". The taya patrols in front of the lata (faster each round, 25% slower for the youngest age band); hitting him = "SALO!". Grab race and payouts unchanged. Test hook: `PistaGames.DebugPresoFlick`.
- **Breather after screen games** (`RoadSpawner.PistaStep` + `BreatherCoins`, `PistaGames.BreatherSting`): Palosebo / Palayok / Sipa / Tumbang Preso reserve ~3 s more calm road (max(40 m, speed x 3)); a heart or smiley of coins (~40 m long, 3 lanes wide) replaces the trail there; "HINGA MUNA..." with a soft two-note cue after the 3-2-1.
- **Kalesa Ride** (new `PistaKind.KalesaRide`, appended; NOT in the Pista rotation): the Kalesa themed event (Casa Real / old outer road) now opens a calm screen ride instead of the escort trail. Horseshoes slide to a ring; tap on the clip-clop (SAKTO / AYOS, no fail). The old town rolls by (bahay na bato, bell tower, Casa Real), one sourced fact card mid-ride (EO No. 173, 1965; NHCP / Museo ng Kasaysayang Pampulitika). 18 beats; keys from ThemedEvents.Finish: 60% = 1 key, 90% = 2 keys + Bonanza. The gold trail stays on the road after it as calm coins. Test hook: `PistaGames.DebugRideAccuracy`.
- **Tested in Editor Play** (temporary hook, deleted): Market reveal then `???`, in-order picks turn green; Preso straight = TUMBA, short = KULANG, long = SOBRA, no taps in race = TAYA; Kalesa at 90% auto = "AYOS NA BIYAHE! +25"; coin heart/smiley read from the runner camera. Saves restored: coins 3019, keys 25, runs 737, best 11974.
- **Not tested:** real finger swipes and taps on a phone, rhythm feel at 60 fps (Editor ran at low fps, so auto taps scored low), the RoadSpawner breather in a real 1200 m+ run (shapes were injected), screen games in a true portrait layout.

## UPDATE 65 (7 Dec 2026, Claude Code): audit of every mini-game and new feature (DON: "audit all the mini games and all the new features")
- **Code:** full clean recompile, 0 errors; 8 harmless warnings (unused fields, an unused `dragging` local in PistaGames). Risky paths read:
  screen games that cannot open clear themselves when passed; the Kalesa Ride cannot get stuck (it checks pause first); the
  DEMO panel turns off with Developer Mode. **Fixed:** `ZoneBanner.Suppressed` (static) could stay on after quitting mid-Karatig, so
  the street banner never showed again - now reset in `ThemedEvents.OnDestroy` and at a new run.
- **Live run (temporary hook, deleted):** 19 features one after another through the real placement (DEMO picker / Pista place /
  quiz), screen games auto-played, errors and overlaps logged. Karatig, Kalesa Ride, Singkaban, Band, Traffic Light, Market Carts,
  Parade, Palosebo, Pabitin, Palayok, Patintero, Luksong Baka, Sipa, Tumbang Preso, Bonanza, Relic Fever, Barasoain quiz: all start,
  finish and give control back; **0 errors / exceptions**; saves restored. Market: the DEMO picker found no 130 m of free road in the
  old town within 30 s (no-spawn set pieces) - it plays fine elsewhere (demo 1). "Paused after Heritage Photo" = the landmark
  showcase waiting for a tap (expected). Tanong-gate frames during Palosebo/quiz came from the test's direct placement that skips
  the spawner's reservation (real placement reserves the stretch); 6 frames during Band = a passed gate still despawning.
- Not checked: a phone, real touch input, a full natural run to 3 km.

## UPDATE 66 (7 Dec 2026, Claude Code): bug hunt (DON: "check if there's a bug and fix it immediately")
- `ThemedEvents.RouteLaneAt`: Market items are judged at pick-up, so the hint always returned -1; it now points to the next pastry in the order.
- `ThemedEvents` Kalesa: once the ride was asked, nothing ever cleared the event if the ride never reported back (it would hold the event slot and block gates all run); now cleared at length + 400 m.
- `PistaGames.Overlay`: the "Sign" hide after a screen game now only touches that game's own banner (never during the Kalesa Ride or another event).
- Re-test in Play (temporary hook, deleted): Karatig, Kalesa Ride, Market (hint lane 1), Palosebo, Sipa, Tumbang Preso all ok, 0 errors; saves restored (3019 / 25 / 741 / 11974). Backups: `docs/backups/backup_bug_hunt_2026-12-07/`. Phone not tested.

## UPDATE 67 (7 Dec 2026, Claude Code): Kalesa Ride horse trot + motorcycle ramp-style jump
- **Horse legs** (`PistaGames.KalesaRideGame`): the 4 legs are cut from the same art (`FiestaArt/Kalesa_Leg0-3.png`, body without legs `Kalesa_Body.png`; original `Kalesa.png` kept). Each swings from its hip (13-15 deg, diagonal pairs, one stride per 2 beats), lifts a little going forward, swings more with a kept streak. Legs sit behind the body and reach up under it, so no gaps. Falls back to the single picture if a piece is missing.
- **Motorcycle jump** (`RiderVisualLean.SetPitch`, `MotorcycleRideController.JumpPitch`, `PlayerController.VerticalVelocity`): take-off kicks the nose up on the rear wheel, nose-up while rising (about 18 deg, air jump about 24 deg), levels at the top, dips about 8 deg falling, springs flat on landing. Motorcycle only; the Kalesa power-up ride stays level.
- Tested in Editor Play (temporary hooks, deleted): 0 errors, saves restored. GIFs in `Exports/MiniGame_Screens_2026-12-07/`. Backups: `docs/backups/backup_bug_hunt_2026-12-07/`, `docs/backups/backup_motorcycle_ramp_2026-12-07/`. Phone not tested.

## UPDATE 68 (7 Dec 2026, Claude Code): Kalesa Ride wheel spins
- Near wheel cut from the art (`FiestaArt/Kalesa_Wheel.png`, made a true circle); the spoke gaps in `Kalesa_Body.png` filled. `KalesaRideGame` spins it at road speed (`wheelAngle -= speed*300/radius`), then squashes it back to the art's 97% width so it never wobbles. Far wheel stays still (only its rim shows).
- Tested in Editor Play: 0 errors, saves restored. Body backup: `docs/backups/backup_bug_hunt_2026-12-07/Kalesa_Body_before_wheel.png`. Phone not tested.

## UPDATE 69 (7 Dec 2026, Claude Code): Marching Band marches, Parade float dancers dance (DON: "what other animations ... so it's not awkward")
- **Marching Band** (`ThemedEvents.BuildBand` + new `BandMarch.cs`): the band model was one frozen mesh. `Editor/BandSplitBuilder.cs` (Tools > Malolos Rush > Build Band Split) cuts OB_MarchingBand2/3 into 6 musicians each (body + nearest instrument pieces, pivot at the feet) into `Art/Obstacles/Heritage_v01/BandSplit/Resources/BandSplit/`. In the event each musician marches in place at 120 steps a minute: bob, weight shift, lean on the beat, tiny offsets so it isn't one block. Original FBX and obstacle prefabs untouched; falls back to the old mesh if the split is missing.
- **Parade floats** (`RunMechanics.AddFloat` + new `FloatDancer.cs`): the 3 dancers per float were armless statues. Now they get the Singkaban parade arms and dance like the Singkaban troupe: small hop, hip sway, twirl every few seconds, ribbons waving (girls) / fists pumping (boys).
- Tested in Editor Play (temporary hook, deleted): both start through the DEMO picker, 4 bands marching, 9 float dancers, 0 errors, saves restored. GIFs: `Exports/MiniGame_Screens_2026-12-07/Marching_Band_Steps.gif`, `Parade_Float_Dancers.gif`. Backups: `docs/backups/backup_band_parade_2026-12-07/`. Phone not tested.
- Next on DON's list (not started): market cart wheels, then the screen-game kids (Palosebo climb, Tumbang Preso taya / grab, Sipa kick, Palayok wind-up).

## UPDATE 70 (7 Dec 2026, Claude Code): Market carts move like pushed carts
- `RunMechanics` MarketCart: the cart (one Meshy mesh, wheels baked in, so they cannot spin on their own) used to slide in flat. Now a spring lean: it tips back as it gets going, jiggles and bounces over the road while it rolls, tips forward as it brakes and rocks to a stop (about 5-6 deg each way). Also removed the old Parade dancer bob that fought `FloatDancer`'s hop.
- Tested in Editor Play (temporary hook, deleted): leans +5 deg rolling out, -5 deg braking, 0 errors, saves restored. GIF `Exports/MiniGame_Screens_2026-12-07/Market_Cart_Push.gif`. Backup `docs/backups/backup_cart_motion_2026-12-07/`. Phone not tested.

## UPDATE 71 (7 Dec 2026, Claude Code): Marching Band bigger and beside the lanes (DON: "why is the march too small and at the very edge" -> "bigger, closer to lanes")
- `ThemedEvents.BuildBand`: the musicians were 1.3-1.4 m (kid height) in a deep block 4-7.7 m out. Now 1.35x (adult size) and re-formed into a marching column (2 files x 3 rows, 1.4 m apart) on the road shoulder: inner file 4.5 m, outer 5.5 m from the road centre; the outer lane edge is 4.1 m, so drums and runner stay clear. `BandMarch.Recache()` takes the new places as rest poses.
- Tested in Editor Play (temporary hook, deleted): 4 groups at 4.5-5.5 m, 0 errors, saves restored. Pictures `Exports/MiniGame_Screens_2026-12-07/Marching_Band_Bigger_*.png`. Backup `docs/backups/backup_band_size_2026-12-07/`. Phone not tested.

## UPDATE 72 (7 Dec 2026, Claude Code): screen-game kids move with their whole body (DON: "not awkward")
The kids are single drawings, so the motion is whole-body (no limb cuts), in `PistaGames.cs`:
- **Palosebo:** each tap gathers (squash), pulls up (stretch) and leans to the other hand; without taps he clings, shakes and slips.
- **Basag-Palayok:** sways and feels around with the stick while waiting; a tap winds up (stick back, lean back), swings with a lunge, settles; a miss leaves him dizzy.
- **Tumbang Preso:** the taya steps (bounce, waddle) and turns to face where he walks, also when running to the can; the throw winds up as you pull back; on the grab the kid runs out to the slipper with each tap and carries it home (it no longer slides back by itself).
- **Sipa:** running bounce and lean while moving, a bigger kick hop tilted toward the sipa.
- Tested in Editor Play (temporary hook, deleted): all four open, auto-play and close, 0 errors, saves restored. GIFs `Exports/MiniGame_Screens_2026-12-07/Kid_*.gif`. Backup `docs/backups/backup_kid_motion_2026-12-07/`. Phone / real touch not tested.

## UPDATE 73 (7 Dec 2026, Claude Code): Palosebo slides only when you stop (DON: "if not tapping he slides down by himself, but not difficult to win")
- `PistaGames` Palosebo: no grease while you keep tapping (0.4 s grip after each tap); stop and he slides down on his own, slowly then faster (8 -> 24 %/s over 1.2 s). Each tap climbs 5.4% (was 4.6% against an always-on 7.5%/s slide): 19 taps win, about 2.5 taps a second over the 8 s.
- Tested in Editor Play (temporary hook, deleted): tapping 2.6/s climbs about 13% a second with no loss; a 1.6 s stop slid 38% -> 15%; 0 errors, saves restored. Backup `docs/backups/backup_kid_motion_2026-12-07/PistaGames_before_palosebo_slip.cs`. Phone not tested.

## UPDATE 74 (7 Dec 2026, Claude Code): bug check of the new animations (DON: "check if there's a bug in the new animations")
Read every new animation (horse, wheel, motorcycle, band, floats, carts, screen-game kids, Palosebo) and fixed:
- **Tumbang Preso grab:** the loop ends on the winning tap, so the slipper jumped into the kid's hand from ~1/7 of the way; he now finishes the last step, picks it up, then carries it home.
- **Market carts:** after a pause the lean got a one-frame jolt (speed read as 0 while paused); the lean now holds while paused.
- **Parade fallback float** (only if the float model is missing): its block dancers lost their bob when it moved to `FloatDancer`; they keep it again.
- **Sipa:** the run lean plus kick could tip the runner about 31 deg; the lean is capped at 10 deg, the kick tilt 12.
- Re-tested in Editor Play (temporary hook, deleted): Band, Tumbang Preso (won grab, frames checked), Sipa, Market Carts with a 1 s pause mid-roll, Parade: 0 errors, saves restored. Backup `docs/backups/backup_anim_bugs_2026-12-07/`. Phone not tested.

## UPDATE 75 (7 Dec 2026, Claude Code): bug check of the mini-games (DON: "check if there's a bug in the new mini games")
- **Full run (temporary hook, deleted):** all 19 features through the real placement, screen games auto-played with taps (Palosebo won, Tumbang Preso grab, Sipa ASTIG): all start, finish and give control back, 0 errors, saves restored. Marching Band once "did not start": the DEMO picker found no free 130 m in 30 s (it started in 3 other runs).
- **Fixed: Heritage Photo over a Tanong Gate.** The photo starts 125-140 m before a landmark and only checked Pista games, so a gate already on the road (or a road mechanic) could run inside it (881 frames in the run). `TanongGate.AnyAhead` (gates on the road now) + `ThemedEvents.PhotoWatch` skips the photo when a gate stands in its stretch, or a road mechanic / Bonanza is on; the DEMO Photo button checks the same.
- Tidy: the Kalesa wheel's position line had slipped into a comment (worked by default, now explicit).
- Re-test: Photo twice, Band, Kalesa Ride: no gate during the photo, 0 errors, saves restored. Backup `docs/backups/backup_minigame_bugs_2026-12-07/`. Phone / real touch not tested.

## UPDATE 77 (7 Dec 2026, Claude Code): members' APK (DON: "build and we give it to our members")
- `Builds/Android/MalolosRush_v0.4.12_members_2026-12-07.apk` (copy of `MalolosRush-Tester-Release.apk`, Tools > Malolos Rush > Build Tester APK (Release speed test)): release speed, Developer Mode on (DEMO panel), same app ID and debug signature as earlier test builds (installs over them, saves kept). Built from master 08fac966 with 0 errors in 13 min; 513 MB. Not installed or played on a phone yet.
- Next (DON): optimize the game after this build (size and speed; see PERFORMANCE_DEBUGGING_HISTORY.md first).
