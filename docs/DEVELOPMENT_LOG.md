# Malolos Rush — Development Log (October 2026)

This document records what was built, changed, and fixed during the October 2026 development sprint. It covers the map rebuild, the flyover and corner strategy, the gameplay systems that were redesigned, the debugging history, and how to safely rebuild the map with the editor tools.

For screenshots of the game and the Rounded Style 03 art rules, see **[`VISUAL_REFERENCE.md`](VISUAL_REFERENCE.md)**.

It is written for the team. Anyone continuing work on the map, the spawner, or the tools should read **Sections 3, 4, 7 and 8** before changing anything.

---

## Contents

1. [Summary of the sprint](#1-summary-of-the-sprint)
2. [Art direction and asset pipeline](#2-art-direction-and-asset-pipeline)
3. [The map: how the route is defined and built](#3-the-map-how-the-route-is-defined-and-built)
4. [Corners and turns: making them feasible](#4-corners-and-turns-making-them-feasible)
5. [The flyover stretch](#5-the-flyover-stretch)
6. [Gameplay systems that were added or redesigned](#6-gameplay-systems-that-were-added-or-redesigned)
7. [Debugging log](#7-debugging-log)
8. [Working with the editor tools (rules that prevent regressions)](#8-working-with-the-editor-tools-rules-that-prevent-regressions)
9. [Performance and Android build](#9-performance-and-android-build)
10. [Tuning reference](#10-tuning-reference)
11. [Known limitations and next steps](#11-known-limitations-and-next-steps)

---

## 1. Summary of the sprint

| Area | Before | After |
|---|---|---|
| Map | A straight placeholder road with grey boxes for landmarks | A full ~2.7 km loop of Malolos following the real street order, with all main landmarks placed |
| Map authoring | Hand-placed tiles, easy to break | One layout file (`MalolosRoute.cs`) read by every map tool; the map is rebuilt from it |
| Corners | Objects and coins could appear past the turn point or off the road | Clear zones around every corner; vehicles stop and queue at junctions |
| Coins | One coin per row, often hidden behind obstacles | Continuous coin trails that steer around obstacles and never hide them |
| Potholes | Instant game over, very frequent | A stumble (the guard closes in); rare and spaced out |
| Lane change / jump | Snappy exponential glide; coins did not match the movement | Timed, eased lane change and a designed jump; coin curves match both exactly |
| Traffic | Vehicles drove off the end of the road at corners | Vehicles brake, stop before junctions, queue, and pile up after a crash, with brake lights |
| Power-ups and relics | Grey placeholders | Style 03 models with a glow aura; 8 relics placed along the route |
| Visual quality | 80% render scale, no anti-aliasing | Full resolution, 2× MSAA, 60 fps by default |
| Slide | Hitbox only, no animation | Mixamo running-slide animation, synced with the hitbox |

The Android build was tested on an Android 15 device and runs well.

---

## 2. Art direction and asset pipeline

- **Style:** all assets follow *Rounded Style 03* — rounded, lively miniature art with softened edges and a warm palette. The shared specification is `ChatGPT/ART_DIRECTION.md` (outside this repository); `docs/ART_ASSET_SPECS.md` holds the gameplay measurements.
- **Real-world reference:** vehicles and landmarks were modelled from the team's own street photos. Real brands are fictionalised (for example *Robinzons*). STI College uses its real name, by DON's decision on 30 Oct 2026.
- **Pipeline:** models are built in Blender 5.1 by Python builder scripts, exported to FBX, packaged into a Unity package, and copied into `Assets/MalolosRush/RoundedStyle03/`.
- **Coordinate convention:** Blender −Y (front) becomes Unity +Z. Pieces made for the game frame are rotated 180° about Z before export.

New asset groups added this sprint (all under `Assets/MalolosRush/`):

| Group | Contents |
|---|---|
| Road kit | Standard, wide-taper, one-way, river-bridge (with a 0.45 m hump) tiles; corner pavings for 20°/45°/60°/70°/90°; side-junction pads; reserved lots; fountain plaza |
| MacArthur left side | Footbridge, *Lungsod ng Malolos* waiting shed, talisay tree rows, Catmon Bridge, flyover underside and gateway |
| Backdrop | House blocks and tree clumps for the areas behind the street frontage |
| Workers | Three maintenance-worker obstacles (barricade, manhole, sign) with idle animations |
| Landmarks | STI College, Robinzons (site version), Barasoain Church, Casa Real, Malolos Cathedral (with a deeper plaza), Bahay Paaralan ng Kababaihan |
| Power-ups / relics | Style 03 pickup models for the five power-ups and eight zone relics |

---

## 3. The map: how the route is defined and built

### 3.1 One layout, many tools

The whole loop is defined in a single file:

```
Assets/MalolosRush/Editor/MalolosRoute.cs
```

It lists every corner (position and turn angle), the key distances, and the positions of fixed features. **Every map tool reads this file**, so the road, shops, ground, triggers and relics can never drift out of line with each other. To change the map, change this file and rebuild — never move road tiles by hand.

### 3.2 The route (real street order)

The route follows the real order of the streets, confirmed against Google Maps with the team (note: the satellite screenshots used had **south at the top**, which caused early misreadings — see the debugging log).

| # | Corner | Position (x, z) | Turn | Street that follows |
|---|---|---|---|---|
| — | Start | (0, 0) | — | MacArthur Highway, northbound, beside STI College |
| J1 | Flyover jog right | (0, 515) | +20° | Short jog |
| J2 | Flyover jog left | (10.6, 544) | −20° | MacArthur north, beside the flyover |
| C1 | Paseo turn | (10.6, 650) | −90° (left) | Paseo del Congreso, westbound (Barasoain on the right) |
| C2 | Casa Real corner | (−460, 650) | −90° (left) | Bank of Commerce Rd (Casa Real on the left, humped river bridge) |
| C3 | Fountain | (−460, 540) | +90° (right) | Jacinto St (Cathedral on the left) |
| C4 | Bahay Paaralan | (−640, 540) | −90° (left) | Bahay Paaralan leg |
| C5 | South Street | (−640, 480) | −90° (left) | South Street, eastbound |
| C6 | Cathedral west | (−523, 480) | +90° (right) | Road along the Cathedral's west side |
| C7 | Lucero | (−523, 420) | −20° | Long leg to Lucero |
| C8 | School Rd | computed (≈ −326, −120) | −70° | School Rd, eastbound |
| C9 | Back to MacArthur | (0, −120) | −90° (left) | MacArthur, northbound — the lap repeats |

![The old town from above: the Cathedral block, the road along its west side, the river bridge, and Casa Real](images/overview_old_town.jpg)

C8 is **computed** from C7 so that the Lucero leg is always exactly 20°. When C6 was moved 27 m east (so the road runs right along the Cathedral's side), C8 moved with it automatically.

### 3.3 The build chain

The map is generated by editor tools under **Tools → Malolos Rush**. Run them in this order:

1. **Build Route** — lays every road leg, the corner pavings, the flyover, the fountain, the landmarks, and all triggers (turns, zones, showcases, no-spawn volumes).
2. **Place Shop Rows** — places street-frontage buildings along both sides, the railway viaduct, footbridge and stalls.
3. **Build Flyover Stretch** — places the fixed obstacles and coins on the flyover stretch.
4. **Fill Ground** — fills empty space with ground, backdrop houses and trees, leaving the rivers open.
5. **Setup Pickups** — dresses the power-up prefabs, replaces the old pothole, and places the eight relics.

Optional: **Add Early Showcases** re-adds the STI College showcase without rebuilding everything.

### 3.4 Landmarks and hand adjustments

Build Route places each landmark at its street position. Team members can then **move or rotate a landmark by hand** in the scene. Each landmark carries a `RoutePlacement` component that remembers where the tool put it, so on the next rebuild the hand adjustment is kept as an offset instead of being reset. **Always adjust landmarks by moving them in the scene, not by editing numbers in the tool.**

Each landmark also has a `FocusPoint` child. The landmark showcase camera looks at this point, so it follows any hand adjustment.

---

## 4. Corners and turns: making them feasible

Turning is the hardest part of an endless runner on a real street map. The approach that made it work:

### 4.1 Movement is measured per straight, not in world space

The player always runs "forward" along the current straight. `PlayerController` keeps a forward and right direction and a **segment origin** that resets at every corner. Lanes, the spawner, the guard and the camera all use these directions rather than world X/Z, so every system keeps working after a turn of any angle (90°, 70°, 20°).

### 4.2 The turn itself

A `PathTurnTrigger` sits at each corner. When the player reaches it, the player's directions rotate by the corner angle, the camera eases around the turn, and the guard is swung around the same pivot so it stays behind the player.

### 4.3 Keeping the corner clean

Most "buggy-looking" problems happened around corners: coins continuing straight past the turn, obstacles in the middle of the junction, and cars driving off the end of the road. The rules now are:

- **Corner no-spawn zones.** Each corner has a `NoSpawn_PastCorner_*` volume that starts **12 m before the corner's centre** and runs to 70 m beyond the end of the road. Nothing spawns there, and coin trails end before it. (Originally the zone started *after* the road edge, which left an unprotected strip between the turn point and the end of the road.)
- **Clear runway after a turn.** After turning, the spawner waits 60 m before placing anything on the new street, and clears anything left in that runway.
- **Vehicles stop at junctions.** A car driving away from the player cannot turn, so it brakes and stops 10 m before the corner instead of driving off the road. Cars behind it queue with a 3 m gap. If a car is somehow already past the turn point, it stops where it is.
- **No flash.** The screen flash and smoke that originally masked the turn were removed: with the corners kept clean, the camera swing reads well on its own.

### 4.4 Small-angle turns

The 20° turns (the flyover jog and the Lucero leg) use the same system. Their corner zones cover the old straight line beyond the turn, which matters most at small angles because the old line stays close to the new road for a long distance.

---

## 5. The flyover stretch

**Problem:** the real Malolos flyover sits in the middle of MacArthur Highway, and the service roads beside it are one-way and only one lane wide. A three-lane runner cannot fit there without breaking lane alignment.

**Solution (the "jog"):**

1. Before the flyover, the runner's road **jogs right** with two 20° turns (J1, J2), so the flyover stays on the original highway centre line and the full three lanes continue to its right.
2. The stretch beside the flyover is **one-way** and dressed by hand: a no-spawn zone covers it, and a fixed sequence of obstacles is placed by **Build Flyover Stretch**.
3. The fixed sequence was simplified for a calmer first lap: three single-lane moments about 23 m apart (cones in the centre, a parked jeepney on the right, a barrier on the left), plus a coin trail along the open path.
4. The flyover showcase and the zone-change trigger before the left turn under the flyover were removed; they added a flash without adding anything to play.

| Approach (Catmon Bridge, then the jog) | The one-way flyover stretch |
|---|---|
| ![Flyover approach](images/gameplay_02_flyover_approach.jpg) | ![Flyover stretch](images/gameplay_03_flyover_stretch.jpg) |

Planned: the team will remodel this area so it reads as a construction zone, which explains visually why the runner never goes onto the flyover itself.

---

## 6. Gameplay systems that were added or redesigned

### 6.1 Spawning: planned ahead (`RoadSpawner.cs`)

Rows of obstacles, vehicles and power-ups are now **decided 55 m before they appear**. They still appear at the usual 60 m distance; the planning lead lets the coin trails see what is coming and plan around it.

### 6.2 Coin trails

Coins are laid as continuous trails (one coin every 2.4 m, 10–24 coins per trail) instead of one coin per row:

- A trail **curves smoothly into a free lane** before any blocker. If no lane is free, it ends cleanly before the blocker.
- Some trails weave from lane to lane on purpose (about 30%).
- **No coin may hide an obstacle.** From the run camera (4.4 m up, 5.8 m back), a coin hides a flat obstacle up to about 15 m behind it, so no coin is placed in an obstacle's lane for 18 m in front of it, or just behind it.
- No coins in front of an oncoming vehicle (it drives through them), or in the lane of a car that may stop at the next corner.
- Jump arcs over low obstacles exist but are **switched off**, because the arc coins hid potholes.

![A coin trail passing between vehicles](images/system_coin_trail.jpg)

### 6.3 Lane change, jump and slide (`PlayerController.cs`)

- **Lane change:** a fixed 0.22 s eased move (fast start, soft landing), with a small body turn. Coin-trail curves are sized from this time and the current speed, so the coins sit exactly where a swipe takes the runner.
- **Jump:** designed by height and air time (1.7 m, 0.62 s). Jump force and gravity are derived from these two values.
- **Air drop:** swiping down in the air drops the runner quickly and starts a slide on landing.
- **Slide:** the Mixamo *Running Slide* clip (`School_Boy_Slide`) plays from the Run or Jump state; the slide hitbox lasts 0.8 s.

### 6.4 Potholes become a stumble

Hitting a pothole no longer ends the run. The runner slows to 60% for 0.7 s and the guard closes to about 2.4 m for 5 seconds. A second stumble inside that window means the guard catches the runner. The Motorcycle rides over potholes. Potholes are at least 300 m apart.

### 6.5 The guard (`GuardController.cs`)

- The guard model and catch box were moved back onto the guard's pivot (they were 10.45 m and −4.64 m away from it).
- While out of view (more than 5 m behind), the guard lines up with the runner's lane instantly, so it always appears from directly behind, never from the side of the street.
- The guard is never allowed ahead of the runner.

### 6.6 Traffic (`VehicleMover.cs`)

- Vehicle rows are half as frequent as before (`vehiclePatternWeightScale` = 0.5).
- Cars stop at junctions and queue behind each other (Section 4.3), with brake lights.
- **Crash pile-up:** the vehicle the player hits stops, and the cars behind it brake one after another.

![Two buses stopped and queued before the Paseo corner, brake lights on](images/system_junction_queue.jpg)

### 6.7 Power-ups, relics and the aura

- The five power-up prefabs use Style 03 models scaled to about 1.1 m.
- Eight relics, one per zone, are placed along the route, each in a short no-spawn strip.
- Every power-up and relic has a `PickupAura`: a camera-facing halo, a ripple ring on the road, and a bounce (cyan for power-ups, violet with a light beam for relics) so they are never mistaken for coins.

![Power-ups (cyan) and a relic (violet, with a light beam)](images/system_pickup_auras.jpg)

### 6.8 Landmark showcases

Showcases (slow motion, camera on the landmark, history card) exist for STI College (from lap 2), Barasoain, Casa Real, the Cathedral and Bahay Paaralan. Each stretch has a no-spawn zone so the player is not dodging traffic while the camera looks away.

---

## 7. Debugging log

This is the most important section for the team. Each entry gives the symptom as reported in play, the root cause that was found, and the fix.

### 7.1 Map and placement

| # | Symptom | Root cause | Fix |
|---|---|---|---|
| 1 | The route was built in the wrong direction twice | The Google Maps satellite screenshots had **south at the top** | Confirm direction from the relative positions of known landmarks before reading any turn from a screenshot |
| 2 | Catmon Bridge and the river bridge tiles were placed sideways | The tool turned any tile wider than it is long, and the water made bridge tiles wider than long | Bridge tiles are excluded from automatic rotation |
| 3 | The waiting shed overlapped the footbridge | Fixed distances placed both in the same spot; backdrop houses counted as blockers | Shed moved to z 111; backdrop excluded from the overlap check |
| 4 | Build Route crashed with *MissingReferenceException* | The tool looked up objects it had just destroyed | Null checks on every lookup |
| 5 | Hand-moved landmarks jumped back after every rebuild | Build Route placed landmarks from fixed numbers each time | `RoutePlacement` stores the tool's placement; hand moves are kept as offsets |
| 6 | Turn under the flyover had no room for three lanes | The real flyover occupies the highway centre | The 20° jog (Section 5) |
| 7 | The road beside the Cathedral was 35 m away from the church | Corner C6 was placed from an approximate drawing | C6 moved 27 m east; the road's edge now touches the Cathedral's west side |
| 8 | Disabled power poles came back after a rebuild | Place Shop Rows only *hid* them, and re-enabled hidden posts on each run | The tool now deletes the posts at that corner |

### 7.2 Corners and spawning

| # | Symptom | Root cause | Fix |
|---|---|---|---|
| 9 | Coins ran straight past a turn onto the sidewalk; they could never be collected | Corner no-spawn zones started after the road's end, leaving the strip between the turn point and the road's end unprotected | Zones now start 12 m before the corner centre |
| 10 | A bus drove off the end of the road at a corner | It had spawned inside that same strip, already past the turn point, so it never considered the corner to be ahead of it | Zone fix (#9), and cars already in the junction stop where they are |
| 11 | Cars drove off the end of the road at every corner | Cars could only drive straight | Junction stop and queue logic with brake lights (Section 4.3) |
| 12 | The corner zone fix appeared to do nothing | The fix was applied in the editor, then **Build Flyover Stretch reopened the scene from disk**, discarding the unsaved change | Always save the scene before running a tool (Section 8) |
| 13 | An oncoming tricycle appeared inside a showcase area | Spawned legally, then drove in | Accepted; noted as a known limitation |

### 7.3 Coins

| # | Symptom | Root cause | Fix |
|---|---|---|---|
| 14 | Coins hidden behind obstacles; frustrating to collect | Coins were placed per row without knowledge of nearby obstacles | Clearance rules, later replaced by planned coin trails |
| 15 | Coins scattered, with gaps | One coin per row every 15–25 m, with coins deleted near obstacles | Continuous coin trails (Section 6.2) |
| 16 | Potholes could not be seen behind coins | Coins in front of a flat obstacle hide it from the camera; jump-arc coins sat right over potholes | 18 m sight clearance in front of every obstacle (derived from the camera geometry); jump arcs switched off |
| 17 | Hand-placed flyover coins hid cones, drums and the pothole | The fixed coin list was written before the obstacle list was finalised | Build Flyover Stretch skips any coin within 18 m in front of an obstacle |
| 18 | Zigzag coins felt impossible to follow | The lane change was an exponential glide (63% of the move in 0.07 s), while coin curves were 9 m long — the runner crossed in about 4 m | Timed, eased lane change; coin curves sized from the lane-change time and current speed, using the same easing |
| 19 | Coin jump arcs did not match the jump at higher speeds | The arc length was fixed while the distance flown in a jump grows with speed | Arcs computed from the jump height and air time at the current speed |

### 7.4 Player, guard and camera

| # | Symptom | Root cause | Fix |
|---|---|---|---|
| 20 | The character was invisible | The character model was offset −30.69 m inside the player object | Offset reset to 0 |
| 21 | The camera felt too high and the runner was hard to see | Camera offset was tuned for the old road | Camera set to (0, 4.4, −5.8) |
| 22 | The guard approached from the other side of the street | The guard slid sideways at 20 m/s toward the runner's lane, and corners could leave it off to one side; its model and catch box were also far from its pivot | Model and box moved onto the pivot; instant lane alignment while out of view; never ahead of the runner |
| 23 | Four potholes before the first lap, each ending the run | High pothole weight, two fixed potholes on the flyover, and instant game over | Stumble mechanic, 300 m minimum spacing, fixed potholes removed |
| 24 | The slide animation did not appear in tests | The slide plays for about one second, and the checks ran later | Verified by slowing time; the animation plays correctly |

### 7.5 Visuals and UI

| # | Symptom | Root cause | Fix |
|---|---|---|---|
| 25 | Showcase camera did not look at the landmark | Three triggers had no target; the Cathedral's pointed at a disabled placeholder | `FocusPoint` child on each landmark, assigned automatically |
| 26 | "The slow-motion showcase is gone" | After the map rebuild the first showcase was about 935 m into the run | STI College showcase added near the start (from lap 2) |
| 27 | Power-up models were huge or invisible | Renderer bounds are not valid while a prefab is being edited | Size measured from the mesh data instead |
| 28 | Three power-ups lay flat or on their side | Those models were exported without converting Blender's Z-up axis | 90° correction on the inner model; the hover sway now turns around the true up axis |
| 29 | The Coin Magnet sank into the road | The hover bob used the model's local units, and the model is scaled ×129, so a 4 cm bob became 2.6 m | Bob height divided by the parent scale |
| 30 | The view looked low quality | Render scale 0.8 with no anti-aliasing | Render scale 1.0, 2× MSAA (`Mobile_RPAsset`) |
| 31 | A random white flash before the left turn under the flyover | An old zone-transition trigger that did nothing else | Trigger switched off; transition flash disabled globally |
| 32 | The zone name overlapped the score on narrow screens | Banner anchored near the top centre | Moved below the score and coins, with auto-sizing |
| 33 | The brown placeholder pothole | Old prototype prefab | Replaced in every spawn pool by the road-kit pothole |
| 34 | Outlined titles showed grey boxes behind the letters | TextMesh Pro computes glyph padding before the shadow is switched on, so the shadow was clipped to each glyph's quad | `UpdateMeshPadding()` after styling, plus a wide-padding "Chunky" title font (atlas padding 20) |
| 35 | Menu screen threw `MissingComponentException` every frame | `GetComponent<CanvasGroup>() ?? AddComponent(...)`: Unity's "missing" component is not C# `null`, so `??` never added it | Component added when the screen is built; never use `??` / `?.` with Unity objects |
| 36 | Game Over panel did not cover tall phones | Panel was a fixed 376×557 rectangle from the old layout | Stretched to the full screen when the new card is built |

**UI redesign (18 Oct 2026).** Every menu and in-game screen was rebuilt in the chunky "Takbo" style, from one code kit, keeping all original handlers. Full write-up, reasoning and Codex asset specs: [`UI_STYLE_GUIDE.md`](UI_STYLE_GUIDE.md).

---

## 8. Working with the editor tools (rules that prevent regressions)

1. **Save the scene before running any Tools → Malolos Rush command.** The tools reopen `GamePlay.unity` from disk; unsaved edits are lost silently (debugging log #12).
2. **Change the map in `MalolosRoute.cs`, then rebuild.** Do not move road tiles, triggers or no-spawn volumes by hand — they are regenerated.
3. **Move landmarks by hand in the scene, never in the tool.** Their offsets survive rebuilds (Section 3.4).
4. **Run the tools in order:** Build Route → Place Shop Rows → Build Flyover Stretch → Fill Ground → Setup Pickups.
5. **Scripts that move colliders in edit mode** must call `Physics.SyncTransforms()` before running any physics query, otherwise the query sees the old positions.
6. **Before committing deletions**, check that the deleted assets are not referenced. In this sprint, 73 files that looked deleted had actually been moved, and were safe only because Unity kept the same GUIDs.
7. **Scene merges:** `GamePlay.unity` is regenerated by the tools and is large. Coordinate before editing it, as described in the README.

---

## 9. Performance and Android build

- **Frame rate:** 60 fps by default (`DisplaySettings`, stored in PlayerPrefs as `TargetFrameRate`, with V-Sync off). If a phone shows 30 fps, the setting was saved at 30 in the in-game Settings — set it back to 60 or clear the app data.
- **Animation frame rate is separate:** Mixamo's 30 "Frames per Second" setting only controls how many keyframes the file stores; Unity interpolates, so animations remain smooth at 60 fps.
- **Rendering:** URP `Mobile_RPAsset` at render scale 1.0 with 2× MSAA. If a device struggles, lower these two first.
- **Build:** release APK, IL2CPP, ARM64 only, minimum Android 7.1 (API 25), debug-signed (suitable for testing, not for the Play Store). Size about 124 MB. Tested on Android 15.
- **Do not commit:** `Builds/`, `Logs/`, the `*_BurstDebugInformation_DoNotShip` and `*_BackUpThisFolder_ButDontShipItWithYourGame` folders, or `_Backups/`. All are ignored by `.gitignore`.

---

## 10. Tuning reference

| Component | Field | Value | Effect |
|---|---|---|---|
| `PlayerController` | `laneChangeDuration` | 0.22 s | Time to move one lane |
| | `laneChangeLean` | 12° | Body turn during a lane change |
| | `jumpHeight` / `jumpAirTime` | 1.7 m / 0.62 s | Jump shape; coin arcs follow it |
| | `fastDropMultiplier` | 1.6 | Speed of the air drop |
| | `slideDuration` | 0.8 s | Slide hitbox length |
| | `stumbleSpeedFactor` / `stumbleDuration` | 0.6 / 0.7 s | Pothole stumble |
| `GuardController` | `stumbleGap` / `stumbleWindow` | 2.4 m / 5 s | How close the guard gets after a stumble, and for how long |
| | `outOfViewGap` | 5 m | Beyond this, the guard snaps into the runner's lane |
| `RoadSpawner` | `planLeadDistance` | 55 m | How far ahead rows are decided |
| | `coinSpacing` | 2.4 m | Distance between coins in a trail |
| | `trailMinCoins` / `trailMaxCoins` | 10 / 24 | Trail length |
| | `snakeTrailChance` | 0.3 | Share of weaving trails |
| | `coinClearSightBeforeObstacle` | 18 m | No coins in front of an obstacle |
| | `jumpArcs` | off | Coin arcs over low obstacles |
| | `minStumbleSpacing` | 300 m | Minimum distance between potholes |
| | `vehiclePatternWeightScale` | 0.5 | Share of vehicle rows |
| `VehicleMover` | `cornerStopBefore` / `queueGap` | 10 m / 3 m | Junction stop and queue |
| | `pileUpDelay` / `brakeDeceleration` | 0.25 s / 22 | Crash pile-up |
| `PickupAura` | colour, halo size, beam, bounce | — | Power-up / relic glow |
| `TransitionEffectManager` | `flashOnTransition` | off | Flash and smoke on turns and zone changes |

---

## 11. Known limitations and next steps

- **Flyover construction remodel** — planned by the team (Section 5).
- **Oncoming vehicles** can drive into showcase areas after spawning legally.
- **A car waiting at a junction** blocks its lane just before the turn; if this feels unfair, waiting cars can pull onto the shoulder.
- **Slide pose** — verified to play; a close visual review on device is still recommended.
- **Content still to add:** Saint Elizabeth church on Lucero St (the seventh landmark; photos needed), shops along Lucero and School Rd, pedestrian obstacles.
- **Town traffic models:** each zone now has its own vehicle set — the highway keeps buses and trucks; the town streets use jeepneys, tricycles and Karatigs only. Still needed for the town streets: motorcycles with riders, sedans, an L300-style van, a multicab, more tricycle variants, and oncoming versions of the tricycle and Karatig. Avoid vehicles that do not represent Malolos (large SUVs such as the Fortuner, luxury or foreign-style vehicles). See `VISUAL_REFERENCE.md`, Section 6.
- **Technical requirements from the capstone paper** (SQLite storage, Game Over fields) are scheduled after the 3D work.
- **Release build:** a proper signing keystore is needed before any Play Store upload.
