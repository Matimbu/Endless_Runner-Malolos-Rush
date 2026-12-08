# Obstacle, traffic and collectible overhaul — 7 Nov 2026 (Claude Code)

DON's request: the "Master Obstacle, Traffic & Collectible System Overhaul" brief (phases 0-15). Reuse PatternDirector; nothing deleted; no commit, push or APK.

**Status:** installed in code and data. Checked by offline compile and an offline simulation. **Not checked in Unity Play mode**: Unity MCP said "Connection revoked" for the whole session (DON must re-approve it in Project Settings > AI > Unity MCP).

## Backups
`docs/backups/backup_spawning_overhaul_2026-11-07/` holds the pre-change copies of all 23 touched files (scripts, builders, 6 ZoneProfiles, the two barrier prefabs). None of them had uncommitted changes before this session.

## Files changed
New (pure C#, no Unity types, so the offline test runs the same code as the game):
- `Scripts/Patterns/SpawnPolicy.cs` — which prefabs are excluded, scenery only, construction only, rare, standing trip barriers; MacArthur vehicle mix.
- `Scripts/Patterns/RewardSchedule.cs` — when Heritage Keys and power-ups are due.
- `Scripts/Patterns/PatternAudit.cs` — the overhaul audit (menu: Tools > Malolos Rush > Patterns: Overhaul Audit (7 Nov), writes `Logs/overhaul_audit.txt`).

Edited: `RoadSpawner.cs`, `ZoneProfile.cs` (new `forbidMovingTraffic`), `GameManager.cs` (revive calls `RoadSpawner.RecoverAfterRevive()`), `Patterns/PatternDirector.cs`, `PatternLibrary.cs`, `PatternTypes.cs`, `PatternValidator.cs`, `Editor/PatternSimulation.cs`, `Editor/MarketObstacleBuilder.cs`, `Editor/OldMalolosObstacleBuilder.cs`, the 6 `Data/ZoneProfiles/*.asset`, `Prefabs/Obstacles/Static/Obs_ConeBarrier_Game.prefab` and `Obs_JerseyBarrier_Game.prefab`.

## What changed
**Pools (nothing deleted; scene placements untouched).** Removed from profile spawn lists and refused by `RoadSpawner.Plan()` whatever path asks:
- Excluded: banana peel, cabbage, watermelon, rolled fruit, all marching-band variants, U-turn jeeps (lane changers; in no profile today).
- Scenery only: asphalt roller, DPWH signage, bakeshop stall, both Pabalat stands, tapayan, market motorcycle row, green multicab, fruit stall, parked jeepney, cone line; also market J02 tarp, J03 yellow barrier, J04 basins, S04 banner (DON kept only the listed market items).
- Construction only (scaffolding, excavation, road-work barrier, worker barricade/manhole/sign): used only by patterns flagged `construction` (Roadworks Escape, Scaffold Slide, Bus Stop Choice, Mixed Action).
- Rare (carabao cart, Singkaban arch, broken planks): 600 m spacing; Old Malolos weights x0.3; Arch Slide cooldown 900 m; Pothole Surprise cooldown 1500 m.
- Builders skip blocked prefabs, so a profile rebuild cannot bring them back. Market builder also sets `forbidMovingTraffic`, walls weight 0.5.

| Profile | centre list before → after | notes |
|---|---|---|
| STI College | 16 → 13 | −DPWH, roller, cone line |
| Flyover | 17 → 14 | same |
| Paseo | 8 → 7 | −DPWH (still the old random picker) |
| OldTown | 17 → 13 | −DPWH, both Pabalat, bakeshop |
| Public Market | 19 → 7 | J01 crates, J05 sacks, S01 rack, S02 umbrella, S03 awning, W01 tricycle, W04 cart |
| Old Malolos | 7 → 6 (all three lists) | −tapayan; carabao/planks rare |

**Collision.** Cone barrier and jersey barrier prefabs are now trigger + `StumbleHazard` (stumble + guard pressure, like the existing road-work barrier). This also applies to DON's 11 hand-placed cone barriers in GamePlay. Everything else unchanged: vehicles, crates, walls and failed slides end the run unless protected. No prefab has `isLowVehicle` on, so no vehicle can be slid under. No moving motorcycle prefab exists, so none spawn.

**Traffic.** MacArthur: never a vehicle (moving or parked) in the centre lane; left = oncoming, right = same-way. Same-direction vehicles (all roads) drive at most 0.4x the runner speed, and on directed rows are planned earlier so the runner overtakes them at the row the validator checked. MacArthur moving mix 65% jeepney / 30% e-jeep / 5% bus (bus = name Bus/Coach or body ≥ 9.5 m; container hauler left out). Patterns with traffic are never mirrored. Market: no moving vehicles at all.

**Patterns / director.** Tiers by total run metres 0/500/1000/2000/3000 (EARLY = tiers 1-2, MID 3-4, LATE 5; laps never reset). Three-lane rows only from tier 3 and 250-450 m apart. 1.5-2 s recovery after demand-3 or three-lane patterns. Last 3 patterns avoided when others are free. Runs and revives open with an easy pattern. Fruit Spill disabled. Jump and Slide, Clothes Line, Racks And Carts moved to tier 3 (full rows). New: Overtake, Highway Stagger, Traffic Gauntlet `[T][J][T]` (MacArthur), Karatig Stagger (town). A Low cell is always a real jump obstacle (no pothole fallback).

**Coins.** Pattern coin lines capped at 15 straight / 12 across a jump / 8 under a slide. Intro line of 10 coins at every run start.

**Start, revive.** First row ≥ 3.8 s of running ahead (`startRunwaySeconds`). Revive clears 2.5 s of hazards (oncoming further), keeps coins/keys/power-ups, director opens easy, distance and speed untouched. Showcase safety unchanged.

**Keys and power-ups (`RewardSchedule`).** Key: first 240-360 m, then 480-700 m; pending until a safe coin spot; missed keys not replaced. Power-up: every 250-400 m, pending through corners/zone changes/unsafe rows and any Kalesa ride; never a type that is active, no immediate repeat when others are eligible, no Kalesa during Inipit; key wins when both are due; never within 20 m of each other; reset each run. Old chance logic kept behind `useLegacyPowerUpChance` (off). Old key fields `heritageRelicFirst/Spacing*` are now unused (kept for the scene).

## Checked
- Offline compile of Assembly-CSharp and Assembly-CSharp-Editor against Unity's built package dlls (dotnet 10): both succeed.
- Offline audit (`PatternAudit`, 200 runs x 8 km per road, revive mid-run): **0 failures**. Report: `Logs/overhaul_audit_offline_2026-11-07.txt`. All 33 enabled patterns solvable at 19.4-41 m/s from every entry lane; 0 unsolvable row pairs (~90,000 checks); 0 three-lane rows before 1000 m; closest three-lane gap 456 m; shortest recovery 2.17 s; openers easy; keys 1.64/km, power-ups 2.8/km, all spacing rules held.

## Not checked / open
- Nothing tested in Unity Play mode, game camera, Console, or on Android (MCP revoked). Needs: new run, Retry, revive, each road, a Kalesa ride, a showcase return, cone/jersey stumble feel, coin readability.
- Unity must import the 3 new .cs files (meta files are created on import).
- Floor chevrons were not removed (prefab art; needs a visual pass with DON).
- Skill vs safe coin routes exist only in existing patterns (Bus Stop Choice, Relic Temptation); no general bonus-route system.
- Kalesa *obstacle* doesn't exist as a prefab; nothing built.
- Town (zone 6 before the market) now has no plain jump obstacle (Pabalat/bakeshop went to scenery), so it uses walls, arch, traffic and rare potholes. Paseo (2) and Barasoain (3) keep the older picker as DON asked earlier; zones 4-5 stay hand-placed only.
- Bus detection by length is a guess until checked in Unity (`SpawnPolicy.BusMinLength`).

## Preserve
DON's hand-placed scene objects, Codex's cutscene/reel work and all other uncommitted edits. Revert path: copy files back from the backup folder.

## 8 Nov follow-up: DON played it — "gaps too big, too boring, I want cars and Karatigs coming at me"
Measured (offline, 200 runs): heritage streets had dropped to 6-10 obstacle rows/km (was 13-20), and on MacArthur every centre "wall" was silently dropped in game (its only walls are stopped vehicles, now banned from the centre).
Changed:
- `PatternDirector`: shorter rests (MacArthur 1.35/1.15/1.0/0.9/0.85 s by tier, town 1.5/1.3/1.15/1.0/0.95 s); moving traffic from the first metre; **ambient oncoming traffic**: about 60% of rests get an oncoming vehicle (jeepney/e-jeep/bus on MacArthur, Karatig/tricycle in town) in the left lane, kept only if the validator proves it passable from every lane (`AmbientOncomingChance`).
- `PatternLibrary`: Overtake, Karatig Stagger, Oncoming Squeeze, Tricycle Squeeze from tier 1.
- `RoadSpawner`: a MacArthur centre Wall becomes a barrier instead of vanishing.
- `ZoneProfile_OldTown.asset`: cone barrier and jersey barrier added (town had no jump obstacle left).
Result (offline): MacArthur 0-1,000 m 30 obstacle rows/km (~1.4 s apart) with ~10 moving-traffic rows/km (was 4); town 24 rows/km with ~9 traffic rows/km. Audit still 0 failures (`Logs/overhaul_audit_offline_2026-11-08.txt`); both assemblies compile. Still not tested in Unity (MCP revoked).

## 8 Nov, second pass: DON's screenshots — "still too empty, too easy to dodge, where are the patterns"
Unity MCP worked this time. In Play mode (GamePlay, invincible test runner) the spawner was not dropping much; the problem was the patterns: most rows had one obstacle and two open lanes.
Changed:
- `PatternTypes.PatternDef.weight` (new, default 1) and the director uses it. Busy patterns weight 2.2; Easy Choice, Jeepney Queue, Karatig Queue 0.5.
- New patterns (two lanes taken in most rows): Rush Hour, Double Traffic, Barrier Slalom (MacArthur + town), Traffic Weave, Jeepney Wall, Karatig Rush, Karatig Squeeze.
- Ambient traffic in rests: 85%, oncoming left, slow same-way right, or (tier 2+) both with the centre open; each option validated from every lane.
- Paseo del Congreso (zone 2) now uses the pattern director with the town set (`PatternLibrary.Town` includes zone 2; `ZoneProfile_PaseoDelCongreso` usePatternDirector 1, cone + jersey barriers added; pre-change copy `docs/backups/backup_spawning_overhaul_2026-11-07/ZoneProfile_PaseoDelCongreso_before_8Nov.asset`).
- `RoadSpawner.SpawnDiagnostics` (new): counts why planned hazards were dropped (NoSpawn, hand-placed, vehicle/obstacle overlap, corner...). Reset each run.
Checked in Play mode: at 251 m on MacArthur, 9 hazards in the next 65 m (oncoming bus left, same-way jeepneys right, barriers centre); game-camera shot taken. Offline audit 0 failures with Paseo added (`Logs/overhaul_audit_offline_2026-11-08.txt`). Both assemblies compile; Unity Console has no errors.
Still empty by design: NoSpawn boxes (e.g. MacArthur around 440-520 m, Barasoain showcase). Barasoain (zone 3) still uses the old sparse random picker (it places parked Karatigs in the centre lane; old behaviour) — DON to decide. No scene saved, no commit.

## 8 Nov, third pass: zone obstacles back, Barasoain, DON's Old Malolos patterns everywhere, bigger obstacles
DON: "each zone has its designated obstacles so it feels alive", "yes Barasoain too", "find the first Old Malolos pattern, I like that one", "make the obstacles bigger".
DON chose (question card) to bring the zone sets back. This **replaces the 7 Nov scenery-only list** except asphalt roller, DPWH signage and cone line (still scenery) and the produce trips + marching band + U-turn jeeps (still excluded).
- Profiles (pre-change copies `docs/backups/backup_spawning_overhaul_2026-11-07/*_before_8Nov_pass3.*`): Public Market back to 15 items (original 19 minus the 4 produce trips; original weights), Old Malolos exactly as DON had it (tapayan back), OldTown back to its heritage set (Pabalat stands, bakeshop; DPWH out; the generic cone/jersey barriers removed again). OldTown `patternDirectorSkipZones` emptied and `PatternLibrary.Town` includes zone 3: Barasoain runs the busy pattern set (its showcase NoSpawn strip stays clear).
- `SpawnPolicy`: carabao cart no longer rare (it is the wall in DON's Old Malolos sets); Pabalat, bakeshop, tapayan, bayong are standing trip obstacles (jump them, a miss stumbles).
- DON's favourite is the first Old Malolos wave set, **Duck and Weave** (`OldMalolosObstacleBuilder`: carabao cart | bamboo gate | carabao cart, then bayong, then carabao cart). Rebuilt for every zone from the zone's own items as director patterns: Duck and Weave (town + market), Duck and Weave Roadworks (MacArthur: parked jeeps + scaffolding), Pinch, Wall Choice, High-Low Gate, Zig-Zag Sweep. New `PatternDef.mixedWallRow` lets walls stand beside the slide/jump in those rows. Old Malolos itself (zone 7) keeps its own sets.
- Bug fixed: road-works patterns (Scaffold Slide, Bus Stop Choice, Mixed Action, Duck and Weave Roadworks) never ran since 7 Nov (the director did not count construction items in the palette).
- `RoadSpawner.LaneFillScale` (new, Inspector "Obstacle size (8 Nov)"): spawned obstacles are grown to fill the 2.7 m lane: width 2.3 m; walls evenly to at least 2.2 m tall (max 1.8x, never wider than 2.5 m); jump items widened only, very low ones raised to 1.0 m, never above 1.2 m, never deeper; slide items widened only (gap unchanged); flat trip hazards and parked vehicles unchanged. Hand-placed scene objects are not touched.
Checked: offline audit 0 failures (`Logs/overhaul_audit_offline_2026-11-08.txt`); both assemblies compile; Play mode from Barasoain (debugStartAtZone set to 3 for the test, restored to -1, scene not dirty): a Pabalat | Singkaban arch | Pabalat v2 gate spawned at 1.25-1.3x width. Measured obstacle sizes listed in this session (most were 1.1-1.9 m wide).
Not checked: how the scaled models look up close on every zone (game-camera shots of the scaled items were not captured in time), Android. Casa Real and Cathedral (zones 4-5) are still hand-placed only (DON's 4 Nov rule), so they stay calm.

## 8 Nov, fourth pass: spawns in Casa Real and Cathedral, their hand-placed obstacles switched off (DON)
- GamePlay scene **saved**. Before: `docs/backups/backup_spawning_overhaul_2026-11-07/GamePlay_before_8Nov_zone45.unity`. Nothing deleted: 21 objects set inactive, listed in `Logs/zone45_disabled_2026-11-08.txt` (re-enable to restore): `CathedralJam_Permanent_v01`, `ParkedKaratigs`, `OldTownObstacleSets_v01/Set_A_Fiesta/Red_CasaRealSt` and `Yellow_Jacinto` (obstacles and their coin lines), 12 loose Karatigs/carts/excavations on Casa Real and the Cathedral roads, and the road NoSpawn boxes `NoSpawn_CasaReal`, `NoSpawn_CathedralWestRd/EastRd/SouthRd`, `NoSpawn_Cathedral_Jacinto`. Kept: showcase triggers, after-corner NoSpawn boxes, `Set_A_Fiesta/Magenta_SouthSt` (South St = zone 6), Barasoain's loose Karatigs.
- `RoadSpawner.handPlacedOnlyZones` emptied (scene and code default).
- Scene diff vs the backup: only those SetActive changes and the new RoadSpawner fields (12 hazard-blinker renderers saved mid-blink were put back on).
Checked in Play mode (start at zone 4): spawning runs (a power-up and a Heritage Key on Casa Real). Not checked visually: the Cathedral loop. Expect these streets to stay fairly calm anyway: Casa Real is 110 m with a corner runway (60 m) and the showcase clear; the Cathedral loop is three short streets with 90 m after-corner NoSpawn boxes (12 rows fell in them in the test). Shortening those runways there is DON's call.

## 8 Nov, fifth pass: shorter corner runways into Casa Real and the Cathedral street (DON: "yes, shorten them")
Measured first: the after-corner NoSpawn boxes sit on the straight line past each corner and only touch the first/last ~15 m of these streets. What emptied them was the 60 m corner runway, the showcase clear-out (kept, brief protects it) and a normal rest before the first pattern. Zone 5 "Malolos Cathedral" is Jacinto St (182 m) only; the West/South/East roads round the church are on the Bahay Paaralan stretch (zone 6) — the 4th pass also switched off the jam and NoSpawn boxes there.
- `RoadSpawner`: `shortRunwayCorners` = Turn_C2_CasaRealCorner, Turn_C3_Fountain; `shortRunwayAfterTurn` = 25 m (60 m everywhere else). Applied at the turn and at the zone change (both happen at those corners). Corner found once per turn (nearest PathTurnTrigger within 20 m).
- `PatternDirector.QuickStart()`: after those corners the first rest is at most 0.8 s (still validated).
- Backups: `docs/backups/backup_spawning_overhaul_2026-11-07/RoadSpawner_before_8Nov_corners.cs`, `PatternDirector_before_8Nov_corners.cs`.
Checked: compiles, offline audit 0 failures; Play mode from Barasoain through the C2 corner: Casa Real had 7 obstacles in 67 m (waiting Karatig column, Pabalat stand); Jacinto 4 in 65 m (Pinch). Shots in `Logs/screens/2026-11-08_*`. GamePlay saved (new RoadSpawner fields; test start back to -1; blinker renderers restored after being saved mid-blink — that blink save happens whenever the scene is saved right after Play mode).
Note: on heritage streets parked Karatigs may stand in the centre lane (only MacArthur bans centre vehicles).

## 8 Nov, sixth pass: the rest of the route ("continue next for others")
Measured a full lap in Play mode (invincible, 3x, temporary meter counting spawned obstacles 0-80 m ahead per zone; meter deleted after):
| Zone | before | after |
|---|---|---|
| 0 MacArthur/STI | 3.4 per 100 m, longest empty 195 m (flyover jog J1/J2 + permanent flyover jam, protected, not changed) | same |
| 2 Paseo | 4.1 | same |
| 3 Barasoain | 3.0, 116 m empty (Barasoain showcase strip, kept) | same |
| 4 Casa Real | 6.3 | same |
| 5 Jacinto | 3.3 | same |
| 6 Bahay Paaralan loop + market | 1.8, 405 m empty, no moving traffic | 2.0 overall, 181 m empty; first 150 m of the loop 5.8 |
| 7 outer road | 1.1, 605 m empty, no traffic | 3.5, 137 m empty, moving traffic |
Causes and fixes:
- **Bug:** after the Old Malolos street hands zone 7 back to the town profile, the director had no patterns for zone 7 (Town mask stopped at 6) and only laid empty rests. `PatternLibrary.Town` now includes zone 7. The Old Malolos street itself (legacy picker) is unchanged.
- Rows planned past the next corner were thrown away at the turn (14 in one pass of the loop). `RoadSpawner.Update` no longer plans past the next corner (`nextSpawnDistance < cornerLimit`).
- Short-runway corners extended to C4-C9 (the Bahay Paaralan loop); `shortRunwayAfterTurn` 25 -> 20 m (scene and code).
- `ZoneProfile_OldTown.patternRestScale` 1 -> 0.75 (town rests 25% shorter, still validated).
- South Street's hand-placed `Set_A_Fiesta/Magenta_SouthSt` and `NoSpawn_SouthStreet` set inactive (list appended to `Logs/zone45_disabled_2026-11-08.txt`). Kept: `NoSpawn_BahayPaaralan` (showcase strip), `NoSpawn_LuceroMarket` (no traffic in the market).
- Backups: `docs/backups/backup_spawning_overhaul_2026-11-07/GamePlay_before_8Nov_zone67.unity`, `PatternLibrary_before_8Nov_zone67.cs`, `RoadSpawner_before_8Nov_zone67.cs`.
Checked: offline audit 0 failures (outer road zone 7 added, town rest 0.75); both assemblies compile; GamePlay saved (diff vs backup: only the 2 inactive objects, corner list, runway value).
Still open: some rows are still dropped at corners in the loop (21 in a lap; likely jam columns that run past a corner or corners the corner finder does not see); the meter ran at 3x, where the build budget can lag, so real play may be a little busier than measured; the flyover jog and the Barasoain/Bahay Paaralan showcase strips stay calm by design.

## 8 Nov, seventh pass: zone 6 (Bahay Paaralan loop + Lucero market), DON: "fix zone 6 more"
Measured with a temporary Play-mode probe (start at zone 6, 3x speed, runner made invincible for the test only; probe deleted).

| Zone 6 (1010 m) | Before | After |
|---|---|---|
| Hazards per 100 m | 1.8 | **3.3** |
| Longest empty stretch | 221 m | 160 m (the protected Bahay Paaralan showcase street) |
| Rows thrown away at corners | 9+ per pass | **0** |

Causes and fixes:
- **Corners missed for a few frames** (`PathTurnTrigger.NextCornerSegmentDistance`): the outer lane turns 3-4 m *past* the corner point (`PlayerController.LaneTurnPoint`). In that gap the corner counted as behind, the spawner saw no corner and planned ~120 m of rows down the old straight, all dropped at the turn. A corner passed but not turned at (within 10 m) now still counts.
- **Double rest on busy roads** (`PatternDirector.Fill`): after a demand-3 pattern the director forced a whole empty breather pattern *as well as* the 1.5-2 s recovery (the market's "Clear Market Run" left ~110 m empty). On roads with `patternRestScale < 1` (town streets 0.75, market 0.35) only the recovery rest remains, and breathers are not picked at random there. MacArthur/Paseo (scale 1) unchanged.
- **Short streets**: rest after a short-street corner 0.8 -> 0.35 s (`QuickStartRest`). First pattern now about 30 m after each loop corner (was 36-54 m on 60-120 m streets).
- **Three-lane spacing** now counted from the end of the pattern (without breathers two could land 218 m apart in the market).
- **Bug fix**: `RoadSpawner.ResetForNewRun` had half its line inside a comment since 7 Nov (coin plans, coin blocks, lane hazards, side-fill and jam fronts were not reset on a new run).
- Diagnostics: `SpawnDiagnostics` now names the corner and reason for a corner drop and the NoSpawn volume that blocked a cell.

Offline audit (`Logs/overhaul_audit_offline_2026-11-08_zone6.txt`): 0 failures. Heritage streets 6.6 -> 7.8 patterns/km (longest open 286 -> 115 m), outer road 6.6 -> 7.8 (282 -> 111 m), market 5.7 -> 7.3 (298 -> 198 m).
Left as is: Bahay Paaralan showcase street (NoSpawn), the market's no-traffic box, the hard-pattern recovery rest.
Not tested: normal 1x feel, Android. GamePlay re-saved byte-identical (only `debugStartAtZone` restored to -1). Backups: `docs/backups/backup_spawning_overhaul_2026-11-07/*_before_8Nov_zone6.cs`. No commit or build.

## 8 Nov, eighth pass: "ang gulo dito" — the street after the Cathedral, before Bahay Paaralan (DON's screenshot)
DON chose "fix both" (coins and obstacles). Before/after shots: `Logs/screens/zone5_cathedral_to_bahay_messy_2026-11-08.png`, `..._clean_2026-11-08.png`.
- **Hand-placed Roadworks set was still live.** `_Environment/OldTownObstacleSets_v01` has a `HandPlacedSetSwitcher` that shows Set A (Fiesta) or Set B (Roadworks) per pass. The fourth pass switched off Set A's three streets but missed Set B, so on some runs its barricades, cones and their own coin lines sat on top of the spawned patterns. Set B's `Red_CasaRealSt`, `Yellow_Jacinto`, `Magenta_SouthSt` and the two loose `Obs_PlasticBarrier_SingleMesh` on Jacinto (x -955) are now inactive (not deleted). List: `Logs/setB_roadworks_disabled_2026-11-08.txt`. Scene backup: `docs/backups/backup_spawning_overhaul_2026-11-07/GamePlay_before_8Nov_setB.unity`; the saved diff is exactly those 5 `m_IsActive` flips.
- **Coins hopped lanes every row.** With patterns back to back (seventh pass), each row's short coin line in its own lane showed as three lines at once. `RoadSpawner.CoinLaneFor`: the coin line now stays in its current lane while that lane is completely open in this row and the next, and only moves to the pattern's own (validated) coin lane when something is coming. Reset to the centre at corners, new runs and revives. `PatternDirector.PeekNext(int ahead, ...)` added for the bend target.
Audit 0 failures, compiles, Play-mode screenshot on that street: one coin line, heritage stalls only. Not tested at 1x across a whole lap. No commit or build.

## 8 Nov, ninth pass: "boring to look at, make it fun" (DON: do the suggestions, camera, invent obstacles), then "use my Singkaban arch"
- **Slide obstacle on MacArthur and Paseo = DON's Singkaban arch** (`Obs_OB_SingkabanArch_Game`). MacArthur had no slide obstacle outside road-works patterns, so every slide pattern was skipped there. DON: Malolos has a festival almost every month, so the arch belongs. Added to `ZoneProfile_STICollege`, `_MalolosFlyover`, `_PaseoDelCongreso`; removed from `SpawnPolicy.Rare` (no 600 m spacing any more).
- I first built a tarpaulin banner gate (`Obs_TarpaulinGate_Game`, `TarpaulinGate.cs`, `Editor/TarpaulinGateBuilder.cs`, art in `Art/Obstacles/TarpaulinGate_v01/`). DON chose the Singkaban arch instead, so the tarp is in **no** profile (builder adds it nowhere). Files kept, not deleted.
- **New MacArthur patterns**: Singkaban Duck (t1), Singkaban Street (t2), Duck and Weave Highway (t3, DON's favourite with parked jeeps both sides). Audit roads for MacArthur and Paseo now include the slide.
- **No free centre lane**: patterns that never put anything in the centre are picked at 0.35x weight (`PatternDirector.CentreFreeWeight`).
- **Coins lead into the action**: when the pattern's coin line arcs over a jump or runs under a slide, it goes there (`RoadSpawner.CoinLaneFor`).
- **Oncoming traffic announces itself** (`OncomingVehicleCue.cs`, added at spawn): headlight glows (FX_Glow_Warm) that flash when the vehicle is in the runner's lane, and one synthesized jeepney "beep-beep" at ~40 m (SFX volume). `RoadSpawner.oncomingCue` / `oncomingGlowMaterial`.
- **Near miss pays 3 coins** (`RunFeedback.nearMissCoins`; the chime was already there).
- **Camera** closer and lower: offset (0, 3.8, -5.8) -> (0, 3.3, -5.1), look-ahead 6 -> 7, look height 1.3 -> 1.5 (GamePlay, `CameraFollow`).
- **Pause stops the music** (DON: "the bgm doesn't pause"): `AudioManager.SetMusicPaused`, called by `GameManager.OnPauseButtonPressed` and at the end of the resume countdown. Tested in Play mode: paused at 17.62 s, held, carried on after 3-2-1. DON's exact failing path (from the main menu) was not reproduced; the new call pauses whatever track is playing.
Audit 0 failures (`Logs/overhaul_audit_offline_2026-11-08_fun.txt`). Screens: `Logs/screens/fun_singkaban_macarthur.png`, `fun_test_gameview.png`. GamePlay saved; diff = camera, oncoming cue, near-miss coins only. Backups `*_before_8Nov_fun*`, `*_before_8Nov_pause*`, `*_before_8Nov_singkaban*`.
**Found, not fixed**: on MacArthur only ~2 of 7 planned traffic rows became vehicles in one test (refused: "vehicle would hit obstacle", flyover ramp-split / bus-stop NoSpawn, near hand-placed). That is a big part of "where are the moving cars". Also watch performance: each Singkaban arch has a point light and sparkles, and it is now common on MacArthur. Headlight glows and the horn were not seen or heard in a test (no oncoming vehicle reached the runner's lane during the check). Not tested at 1x for feel, not on Android.

## 8 Nov, tenth pass: MacArthur traffic (DON: "yes, fix traffic")
Measured with a temporary Play-mode probe (zones 0-1, 3x, runner unable to crash; probe deleted). New counters in `SpawnDiagnostics`: `traffic cell` (asked for by a pattern) and `traffic cell placed`.

| MacArthur, one run (~650 m) | Before | After |
|---|---|---|
| Traffic cells asked for | 7 | 5 |
| Became vehicles | 3 | 4 |
| Refused "vehicle would hit obstacle" | 2 | 0 |
| In a NoSpawn box (bus stop / flyover ramp) | 2 | 1 |

- **Cause:** `VehicleWouldHitObstacle` refused an oncoming vehicle if any obstacle lay in its lane between the runner's position *at planning time* and the vehicle. Rows are planned ~120 m early, so that was ~190 m of lane. The vehicle really only crosses [meeting point, its spawn point]. New `OncomingPathStart` (meeting point from SpawnAhead, runner speed and the vehicle's spawn speed, minus `oncomingPathMargin` = 10 m) is used for that check and for the hand-placed check.
- **More oncoming traffic** (`PatternDirector.InjectOncoming`, chance 0.35, MacArthur only): DON's 3 Nov rule, the left lane is live oncoming traffic. An empty left cell in a pattern row may get an oncoming vehicle when the row keeps an open lane (never a new three-lane row), no coin line runs in the left lane into or out of it, the row before leaves the left lane open, and the whole pattern still validates at oncoming closing speed; otherwise the pattern stays as authored. Offline (200 runs): oncoming rows/km 8.3 -> 9.3 (0-1 km), 4.9 -> 6.0 (1-3 km), 3.5 -> 4.3 (3-6 km). Higher chances barely add more (1.0 gives 10.2), so it stays at 0.35.
- NoSpawn boxes (bus stop, flyover ramp split) still refuse traffic on purpose.
Audit 0 failures, 0 unsolvable (`Logs/overhaul_audit_offline_2026-11-08_traffic.txt`). GamePlay saved (only the new `oncomingPathMargin` field). Backups `*_before_8Nov_traffic*`.
**Still open:** traffic thins later in a run (oncoming ~4/km after 3 km) because rows get further apart as speed rises. Headlights and horn still not seen/heard in a test. Not tested at 1x or on Android. No commit or build.

## 8 Nov, eleventh pass: MacArthur without barriers (DON: "too many barriers, this road isn't construction, just put parked vehicles")
- `PatternDirector.DressMacArthur` (MacArthur, not road-works or breather patterns): a barrier (Low) in the **right** lane becomes one parked jeepney at the curb (Column), in the **left** lane an oncoming jeepney (Traffic; parked if it can't drive there), in the **centre** DON's Singkaban arch (High; vehicles never in the MacArthur centre). Skipped where the row's coin line runs in that lane, and a parked jeepney is never joined onto another parked column (the validator treats each row on its own). The dressed pattern must validate with all gaps 15% tighter than real (a jeepney is longer than a barrier); else a lighter version (centre + right), else the pattern as authored.
- MacArthur centre Wall cells now stand in as the Singkaban arch instead of a barrier (`RoadSpawner.PickDirectedItem`).
- Road-works patterns are picked at 0.2x weight on MacArthur (`PatternDirector.RoadworksWeight`).
Offline, 200 runs, MacArthur per km (0-1 km): barriers 16.8 -> **2.1**, Singkaban arches 2.1 -> 13.2, parked jeepneys 9.4 -> 12.2, oncoming 9.3 -> 9.0. Audit 0 failures, 0 unsolvable (`Logs/overhaul_audit_offline_2026-11-08_nobarriers.txt`). Screen at DON's footbridge spot: `Logs/screens/macarthur_no_barriers_2026-11-08.png`. GamePlay re-saved unchanged. Backups `*_before_8Nov_nobarriers*`.
**Watch:** MacArthur now has almost no jump obstacle (the remaining jumps are the ~2/km barriers under coin arcs and rare potholes); the centre action is mostly sliding. Each arch has a point light and sparkles (Android cost). Not tested at 1x or on Android. No commit or build.

## 8 Nov, twelfth pass: decision-making lanes, a real jump obstacle, quiz removed (DON)
DON: "our priority is a decision-making lane, not empty open lanes", "yes, add [a jump obstacle]", "remove the quiz, we're not going to implement it", and after this session the work goes back to Heritage Reels and animation showcasing.
- **New jump obstacle `Obs_CargoSpill_Game`** (`Editor/CargoSpillBuilder.cs`, art `Art/Obstacles/CargoSpill_v01/`): three taped balikbayan boxes and a rice sack fallen off a jeepney roof, 0.95 m, solid collider (crash), yellow jump chevrons. Added to `ZoneProfile_STICollege` / `_MalolosFlyover`; **cone and jersey barriers removed** from both (still in Paseo).
- MacArthur centre barriers: 50% Singkaban arch (slide), 50% stay a jump (now the cargo spill) (`PatternDirector.CentreArchShare`).
- **Decision weighting** (`PatternDirector.DecisionWeight`, all roads): patterns averaging two blocked lanes per row x1.4, 1.5-2 x1.0, under 1.5 (two lanes wide open) x0.55.
- **Ambient traffic in rests tries two-lane rows first**: oncoming left + same-way right, or on MacArthur oncoming left + a parked jeepney at the curb (never joined onto a parked column). Single vehicles only when no pair validates.
- **Shorter rests** on MacArthur and Paseo: `patternRestScale` 1 -> 0.8 (STI, Flyover, Paseo profiles), which also drops the extra empty breather patterns there (busy-road rule).
Offline, 200 runs, 0-3 km: MacArthur rows blocking only one lane 35% -> 26% (two lanes 62% -> 71%), longest gap 132 -> 121 m, patterns 6.7 -> 7.6 per km; Paseo one-lane rows 29% -> 19%, longest open stretch 297 -> 220 m. Audit 0 failures, 0 unsolvable (`Logs/overhaul_audit_offline_2026-11-08_decision.txt`). Screen: `Logs/screens/cargo_spill_macarthur.png`.
- **Quiz removed from everything the player sees** (it was already switched off in code since 28 Oct): run summary now "STORY UNLOCKED" / "N STORIES UNLOCKED", Album route "3/3 - STORY UNLOCKED" / "0/3 - COLLECT 3 TO UNLOCK", Stamp Book "3/3 COLLECTED - STAMP EARNED" / "Collect all 3 relics in one run". The internal quiz-passed flags, `RelicQuizCard` and save fields are kept so saves and cloud saves keep working. Not checked on screen.
GamePlay re-saved unchanged. Backups `*_before_8Nov_cargo*`, `*_before_8Nov_decision*`, `*_before_8Nov_noquiz*`. Not tested at 1x or on Android. No commit or build.
**Next (DON):** back to Heritage Reels and the animation showcase, the main part of the game.

## 8 Nov, thirteenth pass: pickups shine and are bigger (DON's reference shots: a sunburst behind each pickup)
- **`PickupShine.cs`** (new): behind each pickup, two additive ray layers turning opposite ways plus a pulsing core, facing the camera, tinted per pickup; Low graphics keeps one ray layer. `PickupShine.Burst()` = the collect flash (rays expand to ~4.5 m and fade in 0.34 s; a pool of 4). Textures/materials `Resources/PickupFx/` built by **Tools > Malolos Rush > Pickups: Build Shine FX (8 Nov)** (`Editor/PickupShineBuilder.cs`).
- **Power-ups** (`PowerUpPickup`): model 1.6x (trigger unchanged, so no grabbing from the next lane), shine in a warm colour per type from its HUD icon (`PowerUpPickup.ShineColor`: ensaymada gold, inipit orange-gold, kalesa amber, salakot peach-gold, Singkaban pink-gold), flash on collect.
- **Inipit Rush pickup = the reel's model** (DON): `ReelModels/inipit_three_stack/Reel_Inipit_ThreeStack` (three inipit on the green banana-leaf plate), fitted from 0.34 m to ~1 m and tipped 28 degrees toward the camera.
- **Heritage Key**: model 1.35x, gold shine following its float, gold flash on collect (its own sparkles/trails kept). **Relic set pieces**: gold shine + flash.
- **Old cyan aura dropped** where the shine is present (`PickupAura`): under the world bend its soft-glow halo drew as a solid cyan square. Its bounce stays.
- Coins unchanged on purpose (one clean coin line; a shine on every coin would be clutter).
Screens: `Logs/screens/pickup_shine_inipit.png`, `pickup_shine_key.png`, `pickup_collect_flash.png`. GamePlay unchanged. Backups `*_before_8Nov_shine*`. Not tested on Android (additive quads only, no lights or particles) or at 1x for feel. No commit or build.

## 8 Nov, fourteenth pass: vehicles never drive through objects; the key vanishes on hit and shines blue (DON)
- **"Wag banggain ng sasakyan yung display object"** (`VehicleMover`): same-way and oncoming traffic look ahead in their own lane (`obstacleLookAhead` 28 m, more at high speed; one overlap box about 8 times a second) and brake to a stop `obstacleGap` 2.5 m behind anything solid: obstacles, stumble barriers, parked jeeps, hand-placed props with a solid collider. Flat things (potholes, road), pickups, coins, the runner and moving cars (they keep their own queue rule) are ignored. Oncoming traffic had no braking at all before (`StopForObjectsAhead`). Test: an oncoming Karatig sent at 12 m/s toward a cargo spill in its lane stopped and held 2.5 m short of it, measured twice (unblocked it would have been ~70 m past). No screenshot (the test objects were cleared at a corner).
- **Heritage Key**: disappears the moment it is collected (model, trails and shine off at once; the burst and a blue flash stay), and its shine, halo and ground glow are blue so it stands out from the gold coins. Checked in Play mode (`Logs/screens/key_blue_shine.png`; after the hit: visual off, shine off).
Backups `VehicleMover_before_8Nov_noram.cs`, `HeritageKeyPickup_before_8Nov_blue.cs`. GamePlay unchanged. Not tested at 1x for feel or on Android. No commit or build.
