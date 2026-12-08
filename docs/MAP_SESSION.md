> **Zone banner HUD — 30 Nov 2026 (Claude Code):** DON then said "not arch in the road, maybe just a HUD like an arch design so it displays where we are". Both road arches are OFF (`StreetArch.RoadGateways = false`, `LandmarkArrival.RoadArch = false`; code kept). New `Scripts/UI/ZoneBanner.cs`: a gateway-shaped banner (gold pillars, cream arched crest with a spinning golden sun, red band, navy name plate with gold edge, banderitas) slides down at the top for ~2.8 s when the runner enters a named street (from `StreetArch_Layout.json`; MacArthur shows at the run start) or comes up to a landmark ("PAMANA NG MALOLOS" line; the cheering crowd still appears). Display only, no taps. Checked in Play: MacArthur, Paseo, Barasoain (`docs/images/zone_banner_hud_2026-11-30.png`). Redesigned after DON's photos of the real Malolos city arch ("make the arch like this architecture design, same with our game art style"): dark stone pillars with cream arched niches, stone beam with spaced cream letters and a cream band for the second line, round gold seals, golden sunburst with a little church, cannons on red wagon wheels with Philippine flags; scaled to 74% so it sits above the STREAK / Lakas / multiplier pills (checked in a 1080x1920 render with the whole HUD: `docs/images/zone_banner_malolos_arch_2026-11-30.png`). Earlier overlap check (30 Nov): in the Editor's 640x480 landscape Game view the banner touches the Heritage key counter, the Lakas bar and the motorbike double-tap badge, but that view is not phone-shaped; check on a portrait phone (or a 9:16 Game view) and move/shrink the banner if it covers them. No commit.

> **Street gateways — 30 Nov 2026 (Claude Code):** a panelist asked for "an arch so the player knows where we are when running, be fancy". RUNTIME, no scene change: `Scripts/StreetArch.cs` builds a gateway 26 m into each named street when the runner is 25-150 m away on that street (cream pillars on brick bases, gold finials, red beam under an arched crest with a golden sun, navy + gold name board with the lettering baked into its texture so it bends, parol lanterns, bunting; no colliders; removed once passed). Positions from `Tools > Malolos Rush > Street Arches: Place` (`Editor/StreetArchTools.cs` -> `Art/StreetLife_v01/Resources/StreetArch_Layout.json`): Paseo del Congreso, Jacinto Street, South Street, Lucero Street (Pamilihang Bayan), MacArthur Highway. Landmarks keep their own welcome arch (`LandmarkArrival.cs`). Checked: Paseo in Play (`docs/images/street_gateway_paseo_2026-11-30.png`; its crest sits under the NSCR viaduct). All five captured from runner height 16 m before each (`docs/images/street_gateways_all_2026-11-30.png`; South St and Lucero stand in building shade). `StreetArch.DebugShow(i)` builds one for tests. No commit.

> **World look + street life — 30 Nov 2026 (Claude Code):** DON: "improve the environment art" (the in-game world: road and sidewalks, street life, sky and lighting; "the sky should not be awkward"). All RUNTIME, the scene file is not changed. **Sky/light:** `Scripts/WorldLook.cs` applies on GamePlay load: painted sky `Art/WorldLook_v01` (`Resources/WorldLook/WL_Sky.mat`, Skybox/Panoramic; texture painted by `Town_Assets/StreetLife_v01_claude_version/paint_world_sky.py`, small crisp clouds 1.5-32 degrees up (DON: "add more clouds to fill that a bit empty part" - a higher band added; game-camera shots with bend: `docs/images/world_look_more_clouds_2026-11-30.png`), horizon matched to the bent fog), sun (1,.93,.80) x1.12, shadow strength .62, trilight ambient. LandmarkNightMood still works (it captures this day look). Switch: `Tools > Malolos Rush > World Look: Toggle` (PlayerPrefs `WorldLook_v01`). **Later the same day (DON: warmer golden sun, softer shadows, brighter; road detail):** a warmer/brighter light was tried and REVERTED (DON: "too bright, revert it") - FINAL (DON compared three lights, `docs/images/world_light_pick_2026-11-30.png`, and picked "A (original)"): World Look only swaps in the painted sky; the scene's own sun and ambient are untouched (`WorldLook.ChangeLight = false`). Earlier tries, kept for reference only: calmer light (DON: "too bright tho"): sun (1,.94,.84) x0.98, shadow .66, dimmer trilight ambient (sky .60/.67/.80, equator .64/.62/.58, ground .40/.36/.32) - before/after `docs/images/world_light_dimmer_2026-11-30.png`; `SL_Crosswalk` (zebra across the road 15 m before each corner, 12 placed) and `SL_KerbPaint` (yellow/black kerb stripes 8.15 m off centre near corners, 176) - only on plain road tiles (`PlainRoad` raycast: no crossing, bridge or set piece). Shots: `docs/images/world_warm_light_crossings_2026-11-30.png`. **Street life:** Blender kit `Town_Assets/StreetLife_v01_claude_version` (planter, pot cluster, bench, bicycle, scooter, bin, vendor cart with umbrella, water drum, manhole, kerb drain) -> `Tools > Malolos Rush > Street Life: Build Props` -> `Street Life: Place Along Route` writes `Resources/StreetLife/StreetLife_Layout.json` (sidewalk 9.9-10.6 m off centre, only free spots: buildings, NoSpawn boxes and corners block; busier on Lucero market St; manholes 5.7 m and drains 8.35 m off centre, outside the run lanes). `Scripts/StreetLife.cs` builds it at load (no colliders, PooledObject so it bends). DON: keep the sky, do more. Props now sit on the kerb strip 9.4-9.6 m off centre with a slim footprint (buildings start ~10 m out), tried every 13 m (market every 6 m): 93 sidewalk props + 36 road details; 227 spots skipped because buildings / NoSpawn boxes are there. Street shots: `docs/images/street_life_2026-11-30.png`. The effect is subtle; more life needs DON's marked spots (vendors, people). Checked with world bend (DON asked): the gameplay camera with the Editor bend preview ON vs OFF at 5 points of a run (`docs/images/world_look_bend_vs_flat_2026-11-30.png`, top flat, bottom bent): the sky and fog meet the curved horizon cleanly and the street props bend with the road (they use the PooledObject bend hook). The GamePlay scene has no WorldBendController; the bend seen in Editor Play is WorldBendPreview, and the mobile-safe bend is still open. Before/after: `docs/images/world_look_before_after_2026-11-30.png`. Not checked: a phone, frame rate on a phone. No commit.

> **Paseo bayan corner — 27 Nov 2026 (Claude Code):** DON's Street View of 3 Paseo del Congreso St: "same na same sa Malolos bayan". New holder `_Environment/Paseo_Bayan_v01`, built by Tools > Malolos Rush > Paseo Bayan: Build (`Editor/PaseoBayanDresser.cs`; re-running replaces only that holder). Right (north, x -817..-783): long white bahay na bato with capiz lattice upper floor, red-brown hip roof, shops with A-frame signs, bougainvillea. Left (south): white 3-storey BANKO BAYAN block (x -797..-781, stops before the Casa Real Shrine at x -798) and a 2-storey shop-house. Parked cars/SUVs (new kit `Art/PaseoBayan_v01/Parked_Sedan|SUV.fbx`, Blender source in Town_Assets/ParkedCars_v01_claude_version) only in the gaps between the north poles and south solar lights, outside the lanes, no colliders; motorcycle row, 2 tricycles, standee, extra wires. Later the same night (DON's 2nd Street View + red marks): the END of the street got a white 3-storey billiards building with balconies behind Codex's shop fronts and billboard frames (yellow BILLIARDS board on the tall frame), a plain white neighbour, an empty lot with big trees, a tin-roof shed and street signs behind Codex's fence, a 3-storey block with a blue band plus a sari-sari house-shop across the side street (DON's red circle), and a tall corner pole with transformer cans and wires drooping into the billiards building ("with pole"). Switched OFF (not deleted): `Backdrop_Block_A` (x -799), `Backdrop_Block_C (1)` (x -780) and both `Backdrop_Block_D` (x -846 z 642, x -836 z 666). Codex's `Paseo_CasaReal_BendFrontages` and Casa Real untouched. Scene saved; backup `_Backups/2026-11-27_PaseoBayan/`. Images `docs/images/paseo_bayan_*_2026-11-27.png` (donmarks = DON's marked angle). Not checked: a Play run through it, a phone. No commit.

> **Flyover sky run — 23 Nov 2026 (Claude Code):** DON's red marks (pads → long vehicles → jeepneys, coins on the roofs) on the MacArthur flyover straight. He chose to put it **before** his jam; `FlyoverJam_Permanent_v01` and `FlyoverStretch_Fixed` are untouched.
> - Added at RUNTIME, no scene change: `Scripts/FlyoverSkyRun.cs` (prefabs in `Resources/SkyRun/SkyRunSet.asset`, made by `Editor/SkyRunBuilder.cs`).
> - 3 jump pads at z 550 (5.5 m launch). From z 560.5: bus (left lane), container hauler (centre), Biliwak transit (right), parked with hazard lights, coins on their roofs.
> - Jeepneys didn't fit before the jam.
> - Checked in Play at 22 m/s: all 3 lanes, no crash. Details: [GAMEPLAY_PACK1](GAMEPLAY_PACK1_2026-11-15.md) UPDATE 32.

> **Old-town obstacle sets — 3 Nov 2026:** At DON's request, `_Environment/OldTownObstacleSets_v01` adds hand-placed static obstacles to the NoSpawn old-town streets: red Casa Real St (z 590→568), yellow Jacinto (x −885→−997) and magenta South St (x −980→−902). There are two complete sets, `Set_A_Fiesta` (Pabalat stands, bakeshop, Singkaban arch, cone barrier, DPWH sign) and `Set_B_Roadworks` (cones, pothole, road-work barrier, scaffolding, DPWH sign), each with one clean coin line and no Karatigs. `HandPlacedSetSwitcher` (Scripts) shows one random set at start and re-picks whenever the runner enters zone 2 (Paseo), out of sight. Every obstacle and coin has `HandPlacedItem`, so smashed or collected ones return. Blue Bahay Paaralan is left clear: its showcase (z 516) plus the corner runway cover the whole 62 m street. Windows keep 45 m clear after the Casa Real and Cathedral showcases and about 30 m after corners. Both sets were validated with PatternValidator at 18–38 m/s (all pass, tightest slack 0.13 s). Checked: runner-eye renders of both sets on Jacinto; a Play-start pick and 200 re-picks (97/103); no errors; saves identical; scene saved. Not checked: running through them in Play, a phone. Scene backup: `docs/backups/backup_oldtown_obstacle_sets_2026-11-03`. No commit or build.

> **Lucero right-side buildings — 22 Oct 2026:** DON's red outline identifies the SOUTH side of the empty LuceroMarket extension (x -590..-300, road z480), not OuterRoad. New chapel, shops, houses and a decorative bridge are saved under _Environment/SanVicente_RightSide_v01. See [Codex handoff](CODEX_SAN_VICENTE_RIGHT_SIDE_2026-10-22.md). Preserve this holder and hand edits.

> **Paseo turn closure — 19 Oct 2026:** DON requested a roadblock in the supplied screenshot. New blue-wall/orange-barrier scenery explains the existing automatic left turn at z650; no route rebuild or turn-script change. Read [Codex closure handoff](CODEX_PASEO_LEFT_TURN_CLOSURE_2026-10-19.md). This is separate from the Robinsons/Fausta junction.

> **Robinsons junction request — 19 Oct 2026:** Read [Codex intersection handoff](CODEX_ROBINZONS_INTERSECTION_HANDOFF_2026-10-19.md) before blending the Fausta-side design into the installed v08 ZoneRoad. Preserve current placements; this is a documentation/audit handoff, not a new map rebuild.

> **Jobili flyover corner — 29 Oct 2026:** Installed on DON's red-outlined corner lot. `_Environment/Jobili_Flyover_v01` replaces only the active pharmacy placeholder at z588.8 (kept inactive). See [Jobili handoff](CODEX_JOBILI_FLYOVER_2026-10-29.md). Preserve its placement; no route rebuild.

> **MCronald's Cathedral corner — 29 Oct 2026:** Installed at the marked gap opposite the bell tower. `_Environment/MCronalds_Cathedral_v01` uses DON's live adjusted placement; preserve it. See [MCronald's handoff](CODEX_MCRONALDS_CATHEDRAL_2026-10-29.md). Cathedral and roads were not rebuilt.

# Malolos Rush: map session (roads and layout only)

Paste this into a new Claude Code session:

> **Map session. Read `docs/MAP_SESSION.md` only.**

**Scope of this session: the map only.**
- **In scope:** main roads, road lengths, corners, street layout, and placing or adjusting buildings and props.
- **Out of scope:**
  - Gameplay scripts, UI, menus, leaderboard and adviser items.
  - APK builds.
  - Git commits and pushes, unless DON asks.
- **Don't read** other docs (DEVELOPMENT_LOG, UI_STYLE_GUIDE, NEXT_SESSION…) unless DON points to them. This keeps tokens low.

---

## 1. How the map is made

| Piece | Where | What it does |
|---|---|---|
| **Route layout (single source of truth)** | `Assets/MalolosRush/Editor/MalolosRoute.cs` | Every road position, length, corner and turn angle. All map tools read it. **Change roads here, nowhere else.** |
| Road builder | `Assets/MalolosRush/Editor/RouteBuilder.cs` | Lays road tiles, corners, turn triggers and landmarks from `MalolosRoute` |
| Shop rows | `ShopRowPlacer.cs` | Shopfronts along the streets (e.g. `PaseoRightStartX` for Puregaling Jr.) |
| Flyover stretch | `FlyoverStretchBuilder.cs` | MacArthur beside the flyover |
| Ground | `GroundFiller.cs` | Fills empty land |
| Area dressers | `MarketDresser.cs`, `WorksiteDresser.cs`, `ViaductStreetDresser.cs` | Lucero market, flyover worksite, viaduct street. They **keep an existing holder** on Build Route. Only their own menu item re-lays one. |
| Scene | `Assets/Scenes/GamePlay.unity` | DON's hand edits live here |

Game frame: **+Z is north**. MacArthur runs north at x = 0. **−X is west**. Turn angles are clockwise seen from above.

### The loop (current, 19 Oct)

1. Start on MacArthur at STI College (z 0).
2. North past Robinzons (z 140–294), Catmon Bridge (z 490), the 20° jog (z 515) and the flyover.
3. Left into **Paseo del Congreso** (z 650), under the NSCR viaduct.
4. Bank of Commerce Rd (110 m, river bridge), then Jacinto St (180 m), then Bahay Paaralan (60 m), then South St (117 m).
5. Round **three sides of the Cathedral** (63 / 79 / 63 m).
6. Lucero St past the Public Market (200 m).
7. The straight outer road (Saint Elizabeth lots).
8. Left onto School Rd (z −120), then left back onto MacArthur.

Key constants in `MalolosRoute.cs`:

| Constant | Value | Notes |
|---|---|---|
| `SchoolZ` | −120 | |
| `PaseoZ` | 650 | |
| `FlyoverZ` | `PaseoZ` − 74.1 | |
| `CatmonZ` | 490 | |
| `JogZ` / `JogAngle` | 515 / 20° | |
| `NorthX` | 10.6 | |
| `Wide` | 0 | The extra lane was cut |
| `KantoZ` | | Decorative side street |
| `BankOfCommerceLen` | 110 | |
| `JacintoLen` | 180 | |
| `BahayLen` | 60 | |
| `SouthStreetLen` | 117 | |
| `MarketLen` | 200 | |
| `CathedralSouthOff` / `CathedralEastOff` | 63.4 / 78.8 | |
| `BridgeAlong0` / `BridgeLen` | 70 / 20 | |
| `Corners[]` / `LegNames[]` | | Every corner of the loop |
| `PaseoExtra` | 270 | Paseo stretched west; the whole old town moves with it (Cathedral now x −761) |
| `BarasoainAlong` | 470 | Barasoain, metres along Paseo (zone, showcase, no-spawn, relic follow it) |
| `PaseoBridgeAlong0` / `PaseoBridgeLen` | 120 / 15 | **Pugon Bridge** (`RoadTile_PugonBridge`, Casa Real hump + Street View rail). `ClearBridgePosts` keeps poles and solar lights off it |

Lanes are **2.7 m** wide (road kit).

---

## 2. Changing a main road: the safe workflow

1. **Read DON's marks.** He sends a Unity screenshot with red lines or circles, plus Street Views or satellite images.
   - Reply with your reading in 2–3 lines, or a quick top-down sketch.
   - Say which constants you'll change and what moves as a result.
   - **Wait for his yes.** A misread once cost a full redo of the old town.
2. **Save the scene** (GamePlay). Back up `GamePlay.unity` and `MalolosRoute.cs` to `_Backups/<date>_<what>/`.
3. **Edit only the constants in `MalolosRoute.cs`.** Don't hand-move road tiles: the next Build Route overwrites them.
4. **Rebuild in this order**, from the Tools > Malolos Rush menu. Save the scene after each step.
   1. Build Route.
   2. Place Shop Rows.
   3. Build Flyover Stretch.
   4. Fill Ground.
   5. Setup Pickups. This only re-places coins and relics; it's a menu click, not script work.
5. **Check:**
   - One top-down capture of the changed area, plus one runner-camera render.
   - Show them next to his photo or marks.
   - Don't re-render the whole map.
6. **If DON then hand-adjusts things in the editor:**
   - Keep his edits.
   - If he moved a single LOD child, run **Tools > Malolos Rush > Match LODs And Save**.

### DON's hand-arranged houses live in `Backdrop`

- Build Route no longer deletes `Backdrop` (changed 19 Oct). **Fill Ground still wipes and regenerates it**, so don't run Fill Ground unless DON says so.
- When stretching a road instead: shift the `Backdrop` children past the stretch point by hand, shift `Route_Market`, run Build Route + Setup Pickups, then rebuild only the `Ground_*` cells around the water rects (same logic as GroundFiller).

### When a road length changes, everything after it shifts

- Check that the corner turn triggers still sit on the new corners. They're generated by Build Route; verify after the rebuild.
- Shop rows, dressers and NoSpawn zones follow the route constants. Hand-placed items in the scene do **not**. List any that end up in the road or floating, and ask DON before moving them.

---

## 3. Hard rules

- **Never move or rotate the Cathedral (`14_Malolos_Cathedral`).** Roads wrap round it; it stays put.
- **Never touch `09_Cement_Mixer` or the original `12_Robinzons_Malolos` logo.**
- **Never undo DON's hand edits. Never re-create things he deleted.**
  - The old flyover gantry stays gone; Build Route uses the `Flyover_WithoutOldGantry_*` meshes.
  - The old Paseo-end post stays gone.
- **Red marks are the spec.** Change only what's marked. Extending one road must not drag other landmarks with it unless DON says so.
- **Real Malolos, recognizable.** Match his photos: layout, signs, barriers, colours.
  - Real businesses get fictional names (Puregold becomes Puregaling, etc.).
  - Busy and colourful, never slum-like.
- **Taste choices:** build both options with a switch and let DON pick.
- **Scale:** road lengths and kanto spacing are at most 50% of the real Malolos distances.
- **Colour and traffic:** the market is the colourful spotlight. Other streets stay calm, with landmarks as accents and few tricycles.
- **Newest direction wins.** Check the latest handoff for an area first, and preserve Codex's unrelated work.
- **No commits** unless DON says "commit" / "push".

---

## 4. Tool gotchas

**Unity MCP** (`Unity_RunCommand`):
- **Unity disallows:**
  - No `System.Reflection`, `Regex`, `SortedDictionary` or `HashSet`.
  - Write `UnityEngine.Mesh`, not `Mesh`.
  - `result.Log` takes 3 arguments at most.
  - It can't delete assets; delete with bash `rm` (plus the `.meta`).
- **Scene handling:**
  - Editor tools reopen the scene, which **throws away unsaved edits**. Always save first.
  - After moving colliders in edit mode, call `Physics.SyncTransforms()`.
- **C# pitfalls:**
  - Don't use `??` or `?.` with Unity objects.
  - Some editor scripts may not be visible to the MCP; call menu items with `EditorApplication.ExecuteMenuItem("Tools/Malolos Rush/…")`.
- **Captures:** for a top-down view, create a temporary camera, `Render()` it to a RenderTexture, then save a PNG to `Logs/`. Don't save the camera into the scene.

**Blender** (for new kit pieces only):
- Run headless with `"C:/Program Files/Blender Foundation/Blender 5.1/blender.exe" -b`.
- Output goes in `C:/Users/DON/Blender Projects/Malolos Rush Assets/Town_Assets/<Name>_vNN_claude_version`, with a README and a backup before editing.
- In kit builders, `lsp(a, b, n)` returns n+1 points.
- Put long Python in a file, not an inline heredoc.
- Style: **Rounded Style 03**. See `C:/Users/DON/Blender Projects/ChatGPT/ART_DIRECTION.md` (read only the parts you need).

**Saving tokens:**
- Read only the files you need.
- Use `grep` for constants instead of reading whole scripts.
- Make one check image per change.
- Keep replies short and casual; DON writes Taglish.

---

## 5. Open map items (from 19 Oct)

- **Road lengths:** DON wants to revisit them. Ask which straights first.
- **Puregaling Jr. facade rebuild** (Paseo, x −65), from DON's Street Views:
  - Yellow facade with green lettering and a "jr." badge.
  - Green/yellow side bands.
  - A curved white canopy, steps, an ATM, and parked tricycles.
  - Install it as `Shop_PuregalingJr` (same prefab path).
- **Saint Elizabeth church** on the outer road: needs DON's photos.
- **Hall of Justice:** needs photos.
- Nothing has been playtested since the 19 Oct route change. After road edits, DON may want a quick Play-mode drive of the changed stretch. Just press Play and look; no script changes.
