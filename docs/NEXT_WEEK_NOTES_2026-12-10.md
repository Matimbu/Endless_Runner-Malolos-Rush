# Next week notes — 10 Dec 2026 (Claude Code)

DON tested the game on his Redmi Note 14 over USB (9–10 Dec) and asked for these notes for next week's updates.

## State on 10 Dec

The tester APK `Exports/MalolosRush_Tester_2026-12-10.apk` (446 MB, Developer Mode on) is installed on DON's phone and shared. The 9–10 Dec code was pushed on 10 Dec (DON: "push"). Code backups are in `docs/backups/backup_phone_polish_2026-12-09/` and `docs/backups/backup_powerup_icons_2026-12-10/`.

Installed 9–10 Dec and checked on the phone (all 17 DEMO buttons recorded, with no game errors in logcat):

- **Graphics:** HIGH is now the default (`GraphicsQuality.DefaultLevel`); a saved choice still wins. It runs at 55–60 FPS.
- **Obstacle hits:**
  - With protection on, a hit obstacle flies away instead of vanishing (`KnockAway.cs`).
  - A crash plays a burst (`PlayerController`).
- **World bend fixes** (`WorldBendRuntimeMaterials.Prepare`):
  - Bonanza coins, Paputok fireworks, the crowd and the hazard lights now follow the bend.
  - Text renderers are moved on the CPU.
- **Banner:** the arch banner can no longer get stuck half-faded (`ZoneBanner`).
- **Run Over:** the box is now "THIS RUN", with mini-games, Tanong score, best streak and the place reached (`RunHighlights.cs`).
- **DEMO panel:**
  - New INVINCIBLE toggle.
  - The 7 Pista games are now buttons: Palosebo, Pabitin, Palayok, Patintero, Luksong Baka, Sipa and Tumbang Preso (`RoadSpawner.DemoPista`).
  - Buttons are in 3 columns.
- **Power-up icons:** the pick-up popup, timer rows, Shop and How To Play all use the new sticker icons in `UI/Resources/PowerUpIcons_v02/<PowerUpType>.png`.
  - The first five are the Malolos pickups: Ensaymada, Inipit, Kalesa, Salakot and Singkaban.
  - The five newer ones are rendered from their pickup models.
  - The code is `MalolosUIArt.ThemedPowerUp`.
- **Heritage Photo is removed** (DON: "maybe remove it").
  - `ThemedEvents` no longer starts it; the code is kept but switched off.
  - The DEMO button and the How To Play card are gone.
- **Screen games:** each one builds its scene before the fade-in (`PistaGames.Overlay`).
  - This fixed the blank blue screen when the Kalesa Ride opens; that fix was confirmed on the phone.
- **Builds:** `TesterApkBuild.BatchRelease` builds the APK from the command line, with Unity closed (about 12 min).

### Later on 10 Dec (v2–v4 APKs, DON: "ok na yan pwede na")

- **Screen games:** DEMO opens Palosebo, Palayok, Sipa and Tumbang Preso right away (`PistaGames.DemoOpenNow`).
  - Before, the road trigger skipped them with no message when the runner was mid-jump.
- **Every DEMO press starts its event now** (`RoadSpawner.DemoClearRoad` / `DemoDropGates`). It clears the way:
  - the running themed event, road mechanic, Bonanza and any unplayed road Pista game end;
  - Tanong Gates whose question hasn't begun are removed.
- **What still makes a press wait:**
  - a turn ("AFTER THE TURN"), since the road bends;
  - the flyover sky run;
  - the Barasoain plaza showcase;
  - a gate whose question is already on screen.
- **Traffic cars floating** (DON: "slowly floating go down"): fixed by calling `WorldBendRuntimeMaterials.Prepare` explicitly.
  - Cause: objects created at runtime land in another scene than the bend adapter, so the activation hook skipped them.
  - The call now also rechecks next frame and after 1 s.
  - It was added to `RunMechanics.Place`, `ThemedEvents.Root`/`Visual`, `PistaGames.Place`, `StreetArch`, `LandmarkArrival`, `SingkabanParade` and `StumbleGuardCameo`.
- **Checked on the phone, 11 road events** (zoomed on far objects): Traffic, Carts, Parade, Karatig, Kalesa, Singkaban, Market, Band, Pabitin, Patintero and Luksong Baka all sit on the road.
  - Not seen in the clips: the parade dancers, the guard cameo and the landmark arrival arches.
- **Shared APK:** `Exports/MalolosRush_Tester_2026-12-10_v4.apk`.

## To do next week (each needs DON's go)

1. **Truck run** (DON: "the truck jump dapat mahaba and naka elevated... running on a truck"). The proposed plan, which DON put off on 10 Dec:
   - **Higher launch:** the jump pad launches up to about 5 m (`JumpPad.launchHeight`, 3.2 m now).
   - **Truck landing:** you land on `06_Container_Hauler_Game` (roof 4.09 m, 15.9 m long), which is already in the scene's vehicle lists.
   - **Long run:** two trucks parked back to back give about 32 m of roof, with a coin line on top.
   - **Code:** change `RoadSpawner.JumpPadStep`, which today lands on `roofJeepneyPrefab` (roof 2.09 m).
   - **Rules:** sides and fronts still crash, and the MacArthur centre-lane rule is kept.
2. **Big block on the road after the Bautista House** (DON: "malaking harang sa daan"). Not found yet; get DON's screenshot, then find the object. This is map work, so use the `malolos-map` rules.
3. **Overhead boards sweep across the HUD:** the footbridge sign "INGAT SA PAGTAWID" and the Singkaban board, as the camera passes under them. This is map art, so it needs DON's OK.
4. **Particle sparkles don't bend:** stall steam, HeritageRelic and SingkabanArch sparkles. They are excluded on purpose and only drift slightly at 30–37 m.
5. **Pabitin:** the hanging prize strings and candy pass very close to the camera. Check whether DON finds that awkward.

## Phone test notes

- **adb:** `.../Unity/Hub/Editor/6000.3.27f2/Editor/Data/PlaybackEngines/AndroidPlayer/SDK/platform-tools/adb.exe`. "Install via USB" is on, so `adb install -r` works.
- **DEMO taps, 1080x2400:**
  - DEMO button: 990,1460.
  - Grid: x = 250 / 540 / 830, y = 730 + 118 × row.
  - INVINCIBLE: 395,1438.
- **Timing:** tap DEMO within about 1 s of TAP TO RUN, otherwise the runner can hit an early crate.
