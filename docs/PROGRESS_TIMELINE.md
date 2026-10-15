# Malolos Rush — Progress Timeline

**Project:** Malolos Rush, a 3D endless runner set in Malolos, Bulacan (capstone project)
**Period covered:** August 9, 2026 – October 16, 2026
**Prepared for:** the capstone adviser
**Current version:** v0.2.0-dev (development build, not the finished game)

This document summarizes what the team has built so far, in date order, so that the adviser can follow the project's progress from the first commit to the current development build. Technical details are in [`DEVELOPMENT_LOG.md`](DEVELOPMENT_LOG.md); screenshots and art rules are in [`VISUAL_REFERENCE.md`](VISUAL_REFERENCE.md).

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
| 1. Project setup and core gameplay | Aug 9 – Aug 13 | Unity project, running, spawning, guard chase, landmark zones |
| 2. Game systems and menus | Aug 14 – Aug 19 | Corner turns, relics, achievements, pause menu, skin shop, audio, tutorial, landmark showcases |
| 3. First Android build | Aug 19 – Aug 21 | First playable APK (**v0.1.0, August 20**) at 60 fps |
| 4. Vehicle fleet and performance | Sep 27 | Low-poly Malolos vehicle fleet in the game, guard fixes, performance tuning |
| 5. Art direction and 3D asset production | Oct 10 – Oct 14 | *Rounded Style 03* adopted; vehicles, landmarks, road kit, shops, power-ups and relics modelled |
| 6. Real Malolos map | Oct 14 – Oct 15 | Full loop rebuilt on the real street order with all main landmarks |
| 7. Gameplay redesign and testing | Oct 15 – Oct 16 | Coin trails, traffic behavior, slide animation, bug fixing, Android 15 test |
| 8. Documentation and release | Oct 15 – Oct 16 | Development log, visual reference, **v0.2.0-dev** release |

---

## Detailed timeline

### Phase 1 — Project setup and core gameplay (August 9 – 13, 2026)

| Date | Work completed |
|---|---|
| **Aug 9** | Repository created on GitHub; Unity project, README, team roles and setup instructions added |
| **Aug 11** | Road spawning based on templates (rows of obstacles, vehicles and coins), with automatic vehicle clean-up |
| **Aug 12** | Guard catch detection fixed; Coin Magnet made reliable; Game Over screen cleaned up |
| **Aug 13** | **Landmark zone system**: the run is divided into Malolos zones, with zone and guard indicators on screen and scripted lane steering |

### Phase 2 — Game systems and menus (August 14 – 19, 2026)

| Date | Work completed |
|---|---|
| **Aug 14** | Project upgraded to Unity 6 (6000.3.21f1) |
| **Aug 16** | README revised for clarity |
| **Aug 17** | **Relic collectibles** and an **Achievements** menu; guard chase rebalanced; **pause menu**; game typography applied |
| **Aug 18** | **Temple Run-style corner turns** (later extended to any angle); per-zone difficulty profiles; no-spawn zones; first version of the Malolos circuit; **landmark showcase** (slow-motion history moment at each building); **skin shop** (coins, purchases, equipping); 3D asset specifications documented |
| **Aug 19** | Skin shop interface; **audio system** with working volume settings and distinct button sounds; showcases for Casa Real, Malolos Cathedral and Bahay Paaralan; **game feel pass** (coin burst, camera shake, crash flash); **How To Play** tutorial; main menu reworked; **power-up upgrades** in the shop; UI scaling for phone screens |

### Phase 3 — First Android build (August 19 – 21, 2026)

| Date | Work completed |
|---|---|
| **Aug 19** | Android build problems fixed: input handling, audio persisting across scenes, broken font assets, 64-bit (ARM64) target |
| **Aug 20** | **60 fps by default**, with a 30/60 toggle in Settings; unused input package removed; **first playable APK built — release v0.1.0** |
| **Aug 21** | Frame-rate setting turned into a toggle; five buttons with duplicate actions fixed |

### Phase 4 — Vehicle fleet and performance (September 2026)

| Date | Work completed |
|---|---|
| **Sep 27** | **Low-poly Malolos vehicle fleet** added to the game; guard behavior fixed; traffic density and performance tuned |

### Phase 5 — Art direction and 3D asset production (October 10 – 14, 2026)

| Date | Work completed |
|---|---|
| **Oct 10 – 11** | Asset production pipeline set up in Blender (scripted builders, shared materials, export to Unity); vehicle fleet and first landmark buildings started |
| **Oct 13** | **Rounded Style 03 adopted** as the official art direction: rounded, lively miniature style with a warm palette (replacing an earlier angular, blocky look). Vehicles revised against real photos (windshield angles, door positions, rounded glass). First versions of the **eight relic models**. Character, power-up and Unity delivery package set up |
| **Oct 14** | **Brand-safe names** applied (real brands fictionalised, as required by the paper). **Energy drink and motorcycle power-ups** modelled (including a full-size rideable motorcycle). Rebranded vehicles and **shop frontages** placed in the game. **MacArthur Highway left side**: footbridge, *Lungsod ng Malolos* waiting shed, talisay trees, Catmon Bridge, flyover underside. **Robinzons** placed |

### Phase 6 — The real Malolos map (October 14 – 15, 2026)

| Date | Work completed |
|---|---|
| **Oct 14** | The loop rebuilt on the **real route** from the team's map drawings; the **flyover stretch** made playable (one-way, hand-dressed obstacles); empty ground filled with houses and trees |
| **Oct 15** | The **flyover solution**: the runner's road jogs right so the flyover keeps the centre and all three lanes stay playable. The **old town rebuilt from Google Maps and Street View**: Paseo del Congreso → Casa Real → Bank of Commerce Rd (with the river bridge) → fountain → Jacinto St (Cathedral) → Bahay Paaralan → Lucero → School Rd. All map tools were unified to read **one layout file**, so the map can be rebuilt safely. Landmark positions adjusted by hand are now kept on rebuild |

### Phase 7 — Gameplay redesign and testing (October 15 – 16, 2026)

| Date | Work completed |
|---|---|
| **Oct 15** | Cathedral plaza extended toward the road; **landmark showcases** fixed to look at the buildings; **power-ups and eight relics** placed in the game; visual quality raised (full resolution, anti-aliasing); **potholes changed to a stumble** (the guard closes in) instead of an instant game over; guard fixed so it always arrives from behind; **traffic pile-ups** after a crash; **pickup glow** so power-ups and relics are never confused with coins; **coin spawning redesigned** as continuous trails that steer around obstacles |
| **Oct 16** | Lane changes and jumps re-timed so coin trails match the runner's movement exactly; vehicles **stop and queue at junctions** with brake lights; coins kept from hiding obstacles; corner areas kept clear; flyover stretch simplified for the first lap; screen flash on turns removed; the road beside the Cathedral moved to run along the church; **slide animation** added; a **full-lap automated check** of every spawned object; **Android 15 device test passed** |

### Phase 8 — Documentation and release (October 15 – 16, 2026)

| Date | Work completed |
|---|---|
| **Oct 15 – 16** | [`DEVELOPMENT_LOG.md`](DEVELOPMENT_LOG.md) (complete technical record, including a 33-item debugging log); [`VISUAL_REFERENCE.md`](VISUAL_REFERENCE.md) (art rules and 17 screenshots); README updated with features, status and downloads; GitHub releases **v0.1.0** (August build) and **v0.2.0-dev** (current build), both marked as development pre-releases |

---

## 3D assets produced (as of October 16, 2026)

All assets follow **Rounded Style 03**, are modelled at real-world scale, and are based on the team's own photos of Malolos. Real brand names are fictionalised.

| Category | Count | Items |
|---|---|---|
| **Landmarks** | 6 | SKI College (fictionalised STI), Robinzons Malolos, Barasoain Church, Casa Real Shrine, Malolos Cathedral, Bahay Paaralan ng Kababaihan |
| **Vehicles** | 13 | E-jeepneys, PTP bus, Malolos Karatig, green tricycle, silver and blue-roof jeepneys, Baliwag Transit, cement mixer, Malolos Diamond, Green Commuter, container hauler, plus the rideable motorcycle |
| **Shops and frontages** | 15 | Local-style storefronts (pharmacy, clinic, bakeries, restaurants, auto shops, a mall strip, roadside stalls and others) |
| **Road kit** | 30+ | Road tiles (clean, worn, crosswalk, U-turn, one-way, wide taper, river bridge, Catmon Bridge), corner pieces for 20°/45°/60°/70°/90° turns, side-junction pads, plaza fountain |
| **Street furniture** | 10+ | Footbridge, waiting shed, flyover crossing, railway viaduct, sign gantry, solar street lights, electric posts, guard rails, construction fences, talisay tree rows |
| **Obstacles** | 10 | Traffic cone, plastic barrier, Jersey barrier, water drum, bollard, median fence, pothole, three animated maintenance workers |
| **Backdrop** | 6 | Four house blocks and two tree clumps for areas behind the street |
| **Power-ups** | 5 | Energy drink (*Malo Rush*), motorcycle, coin magnet, crowd evasion, ambulance |
| **Relics** | 8 | Student ID, flyover sign, Congress medal, Barasoain scroll, Casa Real printing block, Kababaihan petition, Cathedral bell, Saint Elizabeth key |
| **Characters** | 2 | School boy (player, with run, jump, slide and caught animations) and guard |

Screenshots of the landmarks and the route are in [`VISUAL_REFERENCE.md`](VISUAL_REFERENCE.md).

---

## Releases

| Version | Date | Description | Link |
|---|---|---|---|
| v0.1.0 | August 20, 2026 | First playable Android build | [Release page](https://github.com/Matimbu/Endless_Runner-Malolos-Rush/releases/tag/v0.1.0) |
| v0.2.0-dev | October 16, 2026 | Malolos route development build | [Release page](https://github.com/Matimbu/Endless_Runner-Malolos-Rush/releases/tag/v0.2.0-dev) |

Both are **development pre-releases**, not the finished game.

---

## Status against the project scope

| Area | Status |
|---|---|
| Core endless-runner gameplay (three lanes, jump, slide, guard chase) | Complete, being tuned |
| Malolos route with real landmarks | Complete for the main route; some streets still to be dressed |
| Landmark showcases (slow-motion awareness moment) | Complete |
| Coins, power-ups, relics | Complete, being balanced |
| Traffic and obstacles | Complete, being tuned |
| Menus, settings, shop, tutorial, audio | Complete |
| Android build | Working; tested on Android 15 |
| Flyover construction-zone remodel | Planned |
| Saint Elizabeth church; Lucero and School Rd shops | Planned |
| Database storage (SQLite) and Game Over records | Scheduled after the 3D work |
| Final release build (signed for distribution) | Not started |

---

## Tools used

- **Unity 6** (6000.3.21f1, Universal Render Pipeline) — game engine
- **Blender 5.1** — 3D modelling, using scripted builders so models can be regenerated consistently
- **Mixamo** — character animations (run, jump, slide)
- **Git and GitHub** — version control, releases and documentation
- AI-assisted coding and modelling tools were used under the team's direction; all design decisions, references and testing were done by the team.
