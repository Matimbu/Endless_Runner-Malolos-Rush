<p align="center"><img src="images/logo/MalolosRush_Logo.png" width="380" alt="Malolos Rush: Heritage Runner logo"></p>

# Malolos Rush — Progress Timeline

**Project:** Malolos Rush, a 3D endless runner set in Malolos, Bulacan (capstone project)
**Period covered:** August 6, 2026 – December 7, 2026
**Prepared for:** the capstone adviser
**Current version:** v0.4.8, the capstone final (defense on November 14, 2026), plus the post-defense gameplay work up to December 7 (Unity only, no new APK yet)

This document records the full history of the project in date order: the game programming, the 3D modelling and asset work done in Blender, the design decisions (including ideas that were tried and later changed), and the main debugging work. It includes work that was done locally before being added to the repository, so it gives a complete picture of the effort behind the current build. Screenshots are included for every phase that has them; the August and September work has no saved screenshots.

Related documents: [`DEVELOPMENT_LOG.md`](DEVELOPMENT_LOG.md) (technical record and full debugging log) and [`VISUAL_REFERENCE.md`](VISUAL_REFERENCE.md) (screenshots and art rules).

---

## Team

| Member | Role |
|---|---|
| Camua, Charles Vincent M. | 3D Modeler |
| De Guzman, Oneil C. | Quality Assurance, Documentation Officer |
| Martin, Raywel Francis T. | Project Manager, Technical Writer, 3D Environment Artist |
| Tongol, Daniel Josef T. | Lead Game Developer, Database Engineer |

---

## At a glance

| Phase | Dates | Outcome |
|---|---|---|
| 1. First assets and project setup | Aug 6 – Aug 9 | Placeholder models, player character, Unity project and repository |
| 2. Core gameplay | Aug 9 – Aug 13 | Running, spawning, guard chase, landmark zones |
| 3. Game systems and menus | Aug 14 – Aug 19 | Turns, relics, achievements, pause, shop, audio, tutorial, showcases |
| 4. First Android build | Aug 19 – Aug 21 | First playable APK (**v0.1.0, August 20**) |
| 5. Characters and vehicle fleet | Sep 6 – Sep 28 | Player and guard rigged; Malolos vehicle fleet through five revisions; first power-up models |
| 6. Landmarks and art direction | Oct 9 – Oct 13 | Robinzons, landmark buildings; **Rounded Style 03** adopted; vehicles revised to match real photos |
| 7. Expanded content | Oct 13 – Oct 15 | Road kit, shops, relics, power-ups, motorcycle, player skin, UI drafts |
| 8. Real Malolos map | Oct 14 – Oct 15 | Loop rebuilt four times until it matched the real streets |
| 9. Gameplay redesign and testing | Oct 15 – Oct 16 | Coin trails, traffic, slide, debugging, Android 15 test |
| 10. Documentation and release | Oct 15 – Oct 16 | Development log, visual reference, timeline, **v0.2.0-dev** |
| 11. New UI, corners and outfits | Oct 17 – Oct 27 | Chunky "Takbo" UI, per-lane corner turns (**v0.4.2**), runner outfits, **Core Test v01** |
| 12. World bend, cutscene and Android | Oct 28 – Oct 31 | Curved-world look, opening cutscene, Android tests (**v0.4.3 – v0.4.6**), Unity upgrade |
| 13. Heritage content and online | Nov 1 – Nov 9 | Heritage Museum and reels, Gmail sign-in, cloud save, leaderboard, decision lanes |
| 14. Testing and capstone defense | Nov 10 – Nov 14 | Tester fixes, **v0.4.7**, **v0.4.8** final, oral defense on **Nov 14** |
| 15. Post-defense re-demo | Nov 15 – Dec 7 | New power-ups, jump pad and roof run, Tanong Gate, road events, Pista mini-games |

---

## Detailed timeline

### Phase 1 — First assets and project setup (August 6 – 9, 2026)

| Date | Work completed |
|---|---|
| **Aug 6** | First placeholder 3D models exported for the game: low-poly coin, barricade, orange barrier, test flyover, footbridge and a guard placeholder. Work started on the **school boy player character** in Blender |
| **Aug 9** | GitHub repository created; Unity project, README, team roles and setup instructions added |

### Phase 2 — Core gameplay (August 9 – 13, 2026)

| Date | Work completed |
|---|---|
| **Aug 11** | Road spawning based on templates (rows of obstacles, vehicles and coins), with automatic vehicle clean-up |
| **Aug 12** | Guard catch detection fixed; Coin Magnet made reliable; Game Over screen cleaned up |
| **Aug 13** | **Landmark zone system**: the run is divided into Malolos zones, with zone and guard indicators on screen |

### Phase 3 — Game systems and menus (August 14 – 19, 2026)

| Date | Work completed |
|---|---|
| **Aug 14** | Project upgraded to Unity 6 (6000.3.21f1) |
| **Aug 17** | **Relic collectibles** and **Achievements** menu; guard chase rebalanced; **pause menu**; game typography applied |
| **Aug 18** | **Corner turns** (later extended to any angle); per-zone difficulty profiles; no-spawn zones; first version of the Malolos circuit; **landmark showcase** (slow-motion history moment); **skin shop**; 3D asset specifications documented |
| **Aug 19** | Shop interface; **audio system** with working volume settings; showcases for Casa Real, the Cathedral and Bahay Paaralan; **game feel pass** (coin burst, camera shake, crash flash); **How To Play** tutorial; main menu reworked; **power-up upgrades**; UI scaling for phone screens |

### Phase 4 — First Android build (August 19 – 21, 2026)

| Date | Work completed |
|---|---|
| **Aug 19** | Android build problems fixed: input handling, audio across scenes, broken font assets, 64-bit target |
| **Aug 20** | **60 fps by default** with a 30/60 toggle; **first playable APK — release v0.1.0** |
| **Aug 21** | Frame-rate toggle fixed; duplicate button actions removed |

### Phase 5 — Characters and vehicle fleet (September 2026)

| Date | Work completed |
|---|---|
| **Sep 6 – 23** | **School boy** player character completed and prepared for animation. Lesson recorded: AI-generated characters must be reduced in polygon count and turned to face the front before Mixamo can rig them |
| **Sep 21** | **Guard** character modelled in low poly, textured and rigged through Mixamo |
| **Sep 24** | **Malolos vehicle fleet, first version**: six vehicles as separate Blender projects with fictional operators and Malolos destination signs. Vehicle reference sheets prepared from the team's photos. Single-mesh tricycle exported as the first game-ready test |
| **Sep 24 – 25** | Fleet revised three more times: **Refined** (closer to the photos), **Photo-match** (including the approved green tricycle side doorway) and **Studio upgrade** (e-jeep and minibuses rebuilt from new photos) |
| **Sep 25** | **Mobile fleet**: every vehicle given three levels of detail (near, normal and far) for phone performance |
| **Sep 26** | Shared asset library `Malolos Rush Assets` created to hold all final models |
| **Sep 27** | Fleet added to the game; guard fixed; traffic density and performance tuned |
| **Sep 28** | First **power-up models**: Ambulance, Coin Magnet and Crowd Evasion |

### Phase 6 — Landmarks and art direction (October 9 – 13, 2026)

| Date | Work completed |
|---|---|
| **Oct 10** | **Robinzons Malolos** mall modelled (fictionalised Robinsons) |
| **Oct 11** | Robinzons reworked from street and aerial photos: true curved glass corner, wrap-around lettering, entrance and canopy. More vehicles matched to photos: yellow coach, *Karatig*, *Silaya* e-jeep, *Kalaya* minibuses and the tricycle. Work files and shared scripts organised |
| **Oct 11 – 13** | Robinzons forecourt redesigned (landscaping, roofs, parked vehicles), prioritising the highway-facing side |
| **Oct 13** | **Art direction decision: Rounded Style 03.** The earlier angular, faceted interpretation was rejected by the team as "too blocky"; the new direction is rounded, lively miniature art with a warm palette. All existing assets were rebuilt in the new style. Vehicles revised against real photos: windshield angles, door positions, rounded glass and Malolos route text. Charles's 3D models imported and reviewed |

<p>
  <img src="images/landmark_13_barasoain_church.jpg" width="320" alt="Barasoain Church in the game">
  <img src="images/landmark_14_malolos_cathedral.jpg" width="320" alt="Malolos Cathedral in the game">
</p>

*Two of the six landmarks in Rounded Style 03: Barasoain Church (left) and Malolos Cathedral (right).*

### Phase 7 — Expanded content (October 13 – 15, 2026)

| Date | Work completed |
|---|---|
| **Oct 13** | **Eight relic models** (one per landmark zone) and the three power-ups rebuilt in Style 03 |
| **Oct 14** | **Brand-safe names** applied as required by the paper (e.g. *STI College*, *Robinzons*, *Kalayaan*). **Energy drink (*Malo Rush*) and motorcycle power-ups**, including a full-size rideable motorcycle and a fitted riding pose for the school boy. **Katipunero player skin**. Relic icons improved for readability at small size. **15 shop frontages**, MacArthur left side (footbridge, *Lungsod ng Malolos* waiting shed, talisay trees, Catmon Bridge, flyover underside), maintenance-worker obstacles with idle animation, backdrop houses and trees |
| **Oct 15** | UI design drafts for the **gameplay HUD**, the **shop** and the **relic collection** screen (for review before building them in Unity) |

<img src="images/system_powerups.jpg" width="440" alt="Power-up models in the game">

*The power-up models placed on the road.*

### Phase 8 — The real Malolos map (October 14 – 15, 2026)

The map was redrawn **four times** as the team refined it against the real town. Each version is recorded here because each one solved a problem the previous one had.

| Date | Version | What changed and why |
|---|---|---|
| **Oct 14** | 1. Red-line map | Loop rebuilt on the team's hand-drawn route. The paper's zone list was **not** used as the order; the real street order was chosen instead |
| **Oct 14** | 2. Bigger loop | The loop felt too short ("I circled the map too fast"), so it was enlarged and the old town redrawn from a new drawing |
| **Oct 15** | 3. Scene sketch | Old town redrawn from a sketch made directly in the Unity scene |
| **Oct 15** | 4. **Real streets (final)** | Rebuilt from Google Maps marks and Street View: Paseo del Congreso → Casa Real → Bank of Commerce Rd (river bridge) → fountain → Jacinto St (Cathedral) → Bahay Paaralan → Lucero → School Rd |

Key decisions in this phase:
- **The flyover problem.** The real flyover sits in the middle of MacArthur Highway and its side roads are one lane wide. Options considered: running on the one-lane service road, removing the flyover, or shifting the road. **Chosen:** the runner's road jogs right with two 20° turns, so the flyover keeps the centre and all three lanes stay playable. The team plans to remodel the area as a construction zone so this reads naturally.
- **One layout file.** All map tools were changed to read a single layout file, so redrawing the map no longer breaks other parts.
- **Keeping hand adjustments.** Landmarks moved by hand in the scene now keep their position when the map is rebuilt.

<img src="images/overview_old_town.jpg" width="560" alt="Overview of the old town loop">

*The final real-streets loop around the Cathedral plaza and the river bridge.*

### Phase 9 — Gameplay redesign and testing (October 15 – 16, 2026)

| Date | Work completed |
|---|---|
| **Oct 15** | Cathedral plaza extended toward the road; showcases fixed to look at the buildings; power-ups and relics placed; visual quality raised (full resolution, anti-aliasing); **potholes changed to a stumble**; guard fixed; **traffic pile-ups**; pickup glow; **coin spawning redesigned** as continuous trails |
| **Oct 16** | Lane changes and jumps re-timed to match the coin trails; vehicles **stop and queue at junctions** with brake lights; corner areas kept clear; flyover stretch simplified; screen flash on turns removed; road moved to run along the Cathedral; **slide animation**; full-lap automated check of every spawned object; **Android 15 device test passed** |

<p>
  <img src="images/system_coin_trail.jpg" width="320" alt="Continuous coin trail">
  <img src="images/system_junction_queue.jpg" width="320" alt="Vehicles queueing at a junction">
</p>

*Continuous coin trails (left) and traffic that stops and queues at junctions (right).*

### Phase 10 — Documentation and release (October 15 – 16, 2026)

| Date | Work completed |
|---|---|
| **Oct 15 – 16** | Development log, visual reference with 17 screenshots, this timeline; README updated; GitHub releases **v0.1.0** and **v0.2.0-dev** published as development pre-releases |

### Phase 11 — New UI, corners and outfits (October 17 – 27, 2026)

| Date | Work completed |
|---|---|
| **Oct 18** | **Chunky "Takbo" UI**: every menu rebuilt in code from one style kit (thick outlines, sticker buttons, jeepney colours). Story descriptions written for all 8 landmark relics (adviser item) |
| **Oct 20** | **v0.4.2**: per-lane corner turns, guard chase fix, camera duck and showcase viewpoints |
| **Oct 21 – 23** | **Runner outfits**: male and female student sets, Singkaban festival outfits, back cosmetics and the album route screen |
| **Oct 25** | HUD rebuilt, two-horse kalesa, responsive UI, obstacle sequences in the road spawner. **Core Test v01** released to the adviser and testers |
| **Oct 26 – 27** | PE, Presidential and Festival HD outfits; road-work and heritage obstacles; Karatig skins; guard cameo |

<p>
  <img src="ui/01_home.png" width="200" alt="Home screen">
  <img src="ui/02_shop_runners.png" width="200" alt="Runner shop">
  <img src="ui/09_ingame_hud_revive.png" width="200" alt="In-game HUD with revive">
</p>

*The Takbo UI: home screen, runner shop and the in-run HUD with the revive card.*

### Phase 12 — World bend, opening cutscene and Android (October 28 – 31, 2026)

| Date | Work completed |
|---|---|
| **Oct 28** | **Opening cutscene**: the student drops the pass in the lobby, the guard notices, and the chase begins |
| **Oct 29** | **World bend**: the road gently curves away like a small planet, with farther level of detail and lighter fog. Runner animation, size and speed tuned; Jobili flyover rebuilt |
| **Oct 30** | World bend tested on Android: **v0.4.3-dev to v0.4.5-dev**, then **v0.4.6** signed as a release build. Firebase online project set up |
| **Oct 31** | Settings redesigned (vector icons, graphics row, Developer Mode TEST RUN). Low graphics turns shadows off. **Unity upgraded to 6000.3.27f2** |

<p>
  <img src="WorldBendPreview/gentle-preview.png" width="420" alt="World bend preview">
  <img src="images/OpeningCutscene_contact_sheet_2026-10-28.png" width="230" alt="Opening cutscene frames">
</p>

*The gentle world bend (left) and frames from the opening cutscene (right).*

### Phase 13 — Heritage content and online (November 1 – 9, 2026)

| Date | Work completed |
|---|---|
| **Nov 2 – 5** | **Heritage Museum and Reels v3**: cinematic reels about the landmarks, with sources shown on screen. Heritage Key economy balanced for the Museum and outfits |
| **Nov 5 – 6** | **Gmail sign-in and cross-device cloud save**, with conflict and offline handling |
| **Nov 7** | New loading screen cover; opening lobby redone; spawning overhaul |
| **Nov 8** | **Decision-making lanes**: curated rows force a lane choice, one clean coin line per stretch. Pickups get a sunburst shine. Achievement badges on the ME page. Capstone 2 manuscript prepared |
| **Nov 9** | Phone performance, online leaderboard and cloud-save fixes, menu music, How To Play, new app icon, release builds |

<p>
  <img src="images/LoadingBarCover_2026-11-07.png" width="200" alt="Loading screen cover">
  <img src="images/OpeningLobby_2026-11-07.png" width="300" alt="Opening lobby cutscene frames">
</p>

*The loading screen cover (left) and the redone opening lobby (right).*

### Phase 14 — Testing and capstone defense (November 10 – 14, 2026)

| Date | Work completed |
|---|---|
| **Nov 10** | **v0.4.7** testing build for the user survey. Alpha tester report fixes: mute covers the horn, How To Play scroll, clear runway after turns, bigger power-ups, crash fall |
| **Nov 11** | **v0.4.8**: mobile obstacle visibility, 32-bit phone support (after a Samsung rejected the 64-bit-only APK). Every reel source re-checked; blog-only claims removed |
| **Nov 12** | Tester fixes: reels play straight through, leaderboard refresh and scroll, guest scores upload after linking Gmail |
| **Nov 13 – 14** | Final defense build: power-up timers 3–6 s, Kababaihan rename, Back-key fixes, Relics renamed to Keys. **Final oral defense on November 14** |

<img src="images/PowerUps_Bigger_2026-11-10.png" width="200" alt="Bigger power-ups on the road">

*Power-ups made bigger and easier to see after the tester report.*

### Phase 15 — Post-defense re-demo (November 15 – December 7, 2026)

The panel asked for more power-ups and more challenge, so the run was expanded for a re-demo.

| Date | Work completed |
|---|---|
| **Nov 15** | **Gameplay pack**: Tsinelas Boots, Double Pera, Hint Candle and Motorbike power-ups; **jump pad** and **rooftop run**; **Tanong Gate** lane quiz with 39 sourced questions and an age band kept on the phone; run goals; Singkaban Beat |
| **Nov 21** | Lakas combo meter, close-call slow-mo, fireworks and crowds, the Baha flood, risky lanes with ×3 gold coins, bamboo bridge shortcut |
| **Nov 22** | Sorpresa box and Bilis/Ingat gates; 8-second quiz timer; photo jigsaw; first Pista mini-games: Palosebo, Basag-Palayok, Pabitin, Patintero |
| **Nov 23** | Sky run onto bus and jeepney roofs; Tumbang Preso, Luksong Baka and Sipa; Meshy props; fiesta stalls and taho vendor |
| **Nov 27** | Paseo del Congreso bayan corner; jump-on cars and jump obstacles on MacArthur |
| **Nov 28 – 29** | **Themed road events**: Karatig Jeepney Rush, Kalesa, Singkaban, Market Order, Marching Band, Heritage Photo. Traffic lights, market carts, festival parade, Pista Bonanza |
| **Nov 30 – Dec 1** | Painted sky and warm light, street-life props, drawn animated kids and painted backdrops for the screen games, new Kalesa Ride, new buses in traffic, one shared mini-game UI style |
| **Dec 2** | School Rd crossing from Street View; DEMO shortcut panel shown only in Developer Mode |
| **Dec 7** | Animation and bug pass: marching band, carts, parade dancers, kids in the screen games; HUD kept clear of banners and signs; lighter outfit previews on Android |

<p>
  <img src="images/demo_2026-12-01/04_market_memory.png" width="160" alt="Tanong Gate">
  <img src="images/skyrun_roof_2026-11-23.png" width="160" alt="Rooftop run">
  <img src="images/demo_2026-12-01/01_karatig_shout.png" width="160" alt="Karatig Jeepney Rush">
  <img src="images/demo_2026-12-01/10_palosebo_play.png" width="160" alt="Palosebo">
  <img src="images/demo_2026-12-01/06_preso_play.png" width="160" alt="Tumbang Preso">
</p>

*Tanong Gate, rooftop run, Karatig Jeepney Rush, Palosebo and Tumbang Preso. More pictures are in the [README](../README.md#-post-defense-update-15-nov--7-dec-2026).*

**Checked:** in Unity Play mode with scripted runs and screenshots. **Not checked:** a new APK on a phone; v0.4.8 is still the last phone-tested build.

---

## Ideas that were tried and changed

Recording these shows how design decisions were made through testing and feedback.

| Date | Original idea | What happened | Final decision |
|---|---|---|---|
| Oct 13 | Angular, faceted "low-poly" style | Looked blocky on screen | **Rounded Style 03** for every asset |
| Oct 14 | Map order taken from the paper's zone list | Did not match the real town | Real street order |
| Oct 14 – 15 | Four map layouts | Each fixed problems in the last | Real streets from Google Maps |
| Oct 15 | Run on the flyover's one-lane side road | Would break the three-lane layout | 20° road jog beside the flyover |
| Oct 15 | Potholes end the run | Too punishing; four potholes before the first lap | Stumble, rare and spaced out |
| Oct 15 | Coins placed one per row | Scattered coins, often hidden behind obstacles | Continuous coin trails |
| Oct 16 | Coin arcs over potholes | The coins hid the potholes | Arcs disabled; obstacles always visible |
| Oct 16 | Flyover showcase and flash | Felt like a glitch | Removed |
| Oct 16 | Screen flash at every corner | Unnecessary once corners were clean | Removed |
| Oct 16 | Busy flyover stretch | Too hard for the first lap | Three simple obstacles |

---

## Main debugging work

The full list (33 issues, each with cause and fix) is in [`DEVELOPMENT_LOG.md`](DEVELOPMENT_LOG.md#7-debugging-log). The most significant were:

| Date | Problem | Cause | Fix |
|---|---|---|---|
| Aug 19 | Android build failed | Input handling, fonts, audio persistence | Each fixed; APK built Aug 20 |
| Oct 14 | Map built in the wrong direction | Satellite screenshots had south at the top | Directions checked against landmarks |
| Oct 15 | Player character invisible | Model offset 30 m inside the player | Offset reset |
| Oct 15 | Power-ups lying flat or sinking into the road | Exported with the wrong up-axis; animation in the wrong units | Rotation and scale corrected |
| Oct 15 | Guard appeared from the side of the street | Guard model 10 m away from its catch box | Aligned; guard always arrives from behind |
| Oct 16 | Cars drove off the end of the road | Cars could only drive straight | Junction stops and queues |
| Oct 16 | Coins appeared past the turn, unreachable | Gap in the corner no-spawn zones | Zones extended to 12 m before each corner |
| Oct 16 | A fix seemed to do nothing | A tool reloaded the scene and discarded the unsaved change | Rule added: save before running any tool |
| Oct 16 | Zigzag coins hard to follow | Lane change and coin curves had different timing | Both use the same timed movement |

---

## 3D assets produced (as of October 16, 2026)

All final assets follow **Rounded Style 03**, are modelled at real-world scale from the team's photos of Malolos, and use fictionalised brand names.

| Category | Count | Items |
|---|---|---|
| Landmarks | 6 | STI College, Robinzons Malolos, Barasoain Church, Casa Real Shrine, Malolos Cathedral, Bahay Paaralan ng Kababaihan |
| Vehicles | 13 | E-jeepneys, PTP bus, *Karatig*, green tricycle, silver and blue-roof jeepneys, Baliwag Transit, cement mixer, Malolos Diamond, Green Commuter, container hauler, rideable motorcycle |
| Shops and frontages | 15 | Local-style storefronts (pharmacy, clinic, bakeries, restaurants, auto shops, mall strip, roadside stalls) |
| Road kit | 30+ | Road tiles, bridge tiles, corner pieces for five angles, junction pads, plaza fountain |
| Street furniture | 10+ | Footbridge, waiting shed, flyover crossing, railway viaduct, sign gantry, street lights, posts, guard rails, fences, trees |
| Obstacles | 10 | Cone, plastic and Jersey barriers, water drum, bollard, median fence, pothole, three animated maintenance workers |
| Backdrop | 6 | House blocks and tree clumps |
| Power-ups | 5 | Energy drink, motorcycle, coin magnet, crowd evasion, ambulance |
| Relics | 8 | Student ID, flyover sign, Congress medal, Barasoain scroll, printing block, Kababaihan petition, Cathedral bell, Saint Elizabeth key |
| Characters | 3 | School boy (player), guard, Katipunero skin |
| UI drafts | 3 | Gameplay HUD, shop, relic collection (for review) |

---

## Releases

| Version | Date | Description | Link |
|---|---|---|---|
| v0.1.0 | August 20, 2026 | First playable Android build | [Release page](https://github.com/Matimbu/Endless_Runner-Malolos-Rush/releases/tag/v0.1.0) |
| v0.2.0-dev | October 16, 2026 | Malolos route development build | [Release page](https://github.com/Matimbu/Endless_Runner-Malolos-Rush/releases/tag/v0.2.0-dev) |
| v0.4.2-dev | October 20, 2026 | Corner turns and guard chase | [Release page](https://github.com/Matimbu/Endless_Runner-Malolos-Rush/releases/tag/v0.4.2-dev) |
| Core Test v01 | October 25, 2026 | Core gameplay checkpoint for the adviser | [Release page](https://github.com/Matimbu/Endless_Runner-Malolos-Rush/releases/tag/core-test-v01) |
| v0.4.3-dev – v0.4.5-dev | October 30, 2026 | World bend, LOD and fog on Android | [All releases](https://github.com/Matimbu/Endless_Runner-Malolos-Rush/releases) |
| v0.4.6 | October 30, 2026 | First release-signed test build | [Release page](https://github.com/Matimbu/Endless_Runner-Malolos-Rush/releases/tag/v0.4.6) |
| v0.4.7 | November 10, 2026 | Release build for testing and the user survey | See [`APK_BUILDS.md`](APK_BUILDS.md) |
| **v0.4.8** | November 11, 2026 | **Capstone final, used at the defense** | See [`APK_BUILDS.md`](APK_BUILDS.md) |

Builds before v0.4.6 are **development pre-releases**. No APK has been built yet with the post-defense work (Phase 15).

---

## Status against the project scope

Status on December 7, 2026.

| Area | Status |
|---|---|
| Core gameplay (three lanes, jump, slide, guard chase) | Complete |
| Malolos route with real landmarks | Six landmarks in place on the real street order; Saint Elizabeth church still planned |
| Landmark showcases | Complete, with a reading pause and a photo quiz or jigsaw |
| Coins, power-ups, Heritage Keys | Complete: 5 capstone power-ups plus 4 added after the defense |
| Traffic and obstacles | Complete, with traffic lights, jump-on cars and rooftops |
| Menus, settings, shop, How To Play, audio | Complete (Takbo UI) |
| Heritage Museum and reels with sources | Complete |
| Runner outfits | Complete; Heneral Luna and 1899 Officer models still pending |
| Gmail sign-in, cloud save, online leaderboard, SQLite history | Complete |
| Android build | v0.4.8 tested on real phones (about 59 fps on a Helio G99 phone on Low) |
| Road events and Pista mini-games | Working in Unity; not yet tested on a phone |
| New APK with the post-defense work | Not built yet |
| Lucero and School Rd shops | School Rd crossing done; more shops after the capstone |

---

## Tools used

- **Unity 6** (6000.3.27f2, Universal Render Pipeline; upgraded from 6000.3.21f1 on 31 October 2026 as a security and maintenance update) — game engine
- **Blender 5.1** — 3D modelling, using scripted builders so models can be regenerated consistently
- **Mixamo** — character rigging and animations (run, jump, slide)
- **Git and GitHub** — version control, releases and documentation
- AI-assisted coding, modelling and image tools were used under the team's direction; all design decisions, references, reviews and testing were done by the team.
