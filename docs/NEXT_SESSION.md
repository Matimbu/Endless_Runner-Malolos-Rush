> **World bend / LOD / fog — 29 Oct 2026:** DON requested saving the preview and telling Claude. Read [handoff](CODEX_WORLD_BEND_HANDOFF_2026-10-29.md) before continuing. Code/backups/checkpoint saved locally. Latest LOD/event/fog changes compile offline but need live testing after Unity MCP approval is restored. Gentle curvature 0.00085; radial bend stays consistent through turns; fog 110–240 m. Preview is Editor/desktop only. Original scenes and gameplay logic preserved; only PooledObject gains an optional Editor visual activation event. No build/commit.

> **Opening cutscene — 28 Oct 2026:** 12 s "Lost Yellow Student Pass" intro installed (first Play only, SKIP, Settings > OPENING STORY > REPLAY). Read [handoff](CODEX_OPENING_CUTSCENE_2026-10-28.md). Natural, skip (0/4/9/11.9 s), bypass and replay tests pass in the Editor; animations/sounds are provisional; nothing committed or built.

> **Performance debugging history — 27 October 2026 (analysis only, no fix installed):** Read [the shared history](../PERFORMANCE_DEBUGGING_HISTORY.md) before loading/spawning/reset work. A 2.76-second Editor stall was traced to Scene-view resource loading waiting on an asset-manager lock during menu gameplay preload; activation/GC and first-use font/spawn costs were also measured. The longer-run cause is still open. Evidence, limitations, cleanup and next experiments are recorded there for Codex and Claude Code.

> **Latest installed checkpoint — 24 October 2026:** Read [CODEX_CORE_CHECKPOINT_2026-10-24.md](CODEX_CORE_CHECKPOINT_2026-10-24.md) before continuing. Guard-off/economy, all-completed-set quizzes, Goal HUD/toasts, laps/Ledger/missions, five placed collection sets, seven-entry Album, supplied Kalesa/themes, simplified wardrobe and settings are installed. Photo puzzles and two world placements remain deferred. Last full core run: 230 passing checks; final shield/lifecycle regression and APK build are still pending. The checkpoint lists a known Kalesa shop-duration mismatch and preserves the dirty MainMenu state. Older planning-only/two-quiz-limit notes below are superseded.

> **Latest confirmed decisions — 24 Oct 2026:** [Presidential/old-9 correction](CODEX_PRESIDENTIAL_LEGACY9_2026-10-24.md) is installed: matching old 9/9 or real quiz completion counts per required landmark; no photo-puzzle gate. Coins were explicitly reset from 8,733 to zero, with other progress retained. Read [Update 3 confirmed plan](CODEX_UPDATE03_CONFIRMED_PLAN_2026-10-24.md): guard-off mode, untimed 1 HIT Salakot Shield, local power-up themes, Goal HUD with “Photo puzzles coming later”, and revive prices 100,200,500,1000,2000,3000,4000... are planned, not implemented. Two-quiz priority needs the requested visual explanation. Earlier all-photo Presidential text below is superseded.

> **Update 2 Phase A + optional Robinzons bonus — 24 Oct 2026 (explicit go):** Read [skin rewards and Album bonus handoff](CODEX_SKINSETS_REWARDS_BONUS_2026-10-24.md). Installed full male set metadata/placeholders, one Relic Token per completed correct quiz after Continue, purchase/equip guards, male set grid, explicit all-quiz/all-photo Presidential requirements and optional Around Malolos / Robinzons card. Existing female/Flowers, legacy saves, scene files and world assets preserved. Models/prices/full content checklist pending. Random zone spawners and separate per-run photo puzzles remain planned Phase B; no APK rebuilt.

> **Revised Barasoain P2 — 24 Oct 2026 (approved go):** Read [the three-choice/timer/Game Over handoff](CODEX_CAPSTONE_QUIZ_REVISION_P2_2026-10-24.md). Installed supplied VERIFY facts/questions, all-required-fact teaching, 15s timed quiz, saved Relaxed mode, Game Over distance/relic status/ALBUM and four new Unity preview entries. 13 previews, eight run flows, natural timeout, Relaxed and Album/catalogue navigation checked. Original saves restored; both scene file hashes unchanged. No APK rebuild. Seven-story map/fog/read-only legacy 9/9 compatibility is still the next separate P3 follow-up; no skin model or cosmetic mixing changes.
> **Barasoain Step 3 — 24 Oct 2026:** Read [Album/unlock/preview handoff](CODEX_BARASOAIN_ALBUM_STEP03_2026-10-24.md). Correct quiz + Continue persists a separate story unlock; the approved Album route now opens a sourced real-photo story card. New Unity top-menu UI Preview submenus: Relic Set, Quiz, Album Story. Nine preview states and seven flow cases checked. Legacy keys and whole-outfit skins preserved. No APK rebuilt.

> **Revised capstone brief + six skin drafts — 24 Oct 2026:** Read [the next-phase plan](CODEX_CAPSTONE_REVISED_PLAN_2026-10-24.md) and [supplied brief](CODEX_CAPSTONE_REQUESTED_BRIEF_2026-10-24.md). New three-choice/timed quizzes, seven-story roster, old complete 9/9 compatibility and later Ledger/Kalesa/delicacy work are requested, not implemented. Each additional phase requires its file/data/risk plan and a new go. The six draft sheets are complete-outfit references; no interchangeable cosmetics or six new rigged models.
> **Barasoain Step 2 — 23 Oct 2026:** Read [the quiz/scoring handoff](CODEX_BARASOAIN_QUIZ_STEP02_2026-10-23.md). Four-choice Takbo quiz now runs after revive decline/timeout for 3/3; correct answer adds 500 before final score saving. Wrong answer shows the fact. Untaught questions get a brief recap first. Facts/questions remain VERIFY; permanent Album unlocks are Step 3. Legacy saves and complete-outfit skin policy are preserved.

> **Barasoain Step 1 — 23 Oct 2026:** Read [the three-piece relic handoff](CODEX_BARASOAIN_RELIC_STEP01_2026-10-23.md). Installed separate per-run tracker, three pickups and Takbo HUD/VERIFY fact queue. Legacy relic unlocks, nine-piece saves, scoring and skins are untouched. Quiz/scoring refactor is Step 2. DON now requires complete outfit skins with no cosmetics mixed between sets.

> **Codex gameplay and traffic — 23 Oct 2026:** Read [replay cleanup and MacArthur traffic handoff](CODEX_GAMEPLAY_TRAFFIC_HANDOFF_2026-10-23.md). SceneLoader now fully replaces outgoing scenes; MacArthur uses e-jeeps/buses/trucks/regular jeepneys, while other random-spawn roads use Karatigs/tricycles. Preserve all eight zone-profile bindings. Backups and Editor test limits are recorded in the handoff.

> **Live Canvas — 21 Oct 2026:** DON requested the real UI in Scene view, not the grey legacy panels. Editor-only UIPreview now auto-restores native UI, temporarily hides/restores the source Canvas, and provides UI Preview > Frame Live Canvas. Read [live Canvas handoff](CODEX_LIVE_CANVAS_HANDOFF_2026-10-21.md). Layout edits belong in builders; preview children are temporary.

> **Album route — 21 Oct 2026:** DON approved the v03 route map. MY ALBUM on Home opens the native trail with eight selectable landmarks; Editor preview: Malolos Rush > UI Preview > Album Route. Resynced to Claude's latest 16-corner return via Kuatro Kantos and Kaluag. Read [Codex album handoff](CODEX_ALBUM_ROUTE_HANDOFF_2026-10-21.md). Puzzle earning/history reveal and Hat/Outfit rewards are still pending; other v02 screens remain browser proposals. No world route edits by Codex.

> **Paseo turn closure — 19 Oct 2026:** DON requested a roadblock in the supplied screenshot. New blue-wall/orange-barrier scenery explains the existing automatic left turn at z650; no route rebuild or turn-script change. Read [Codex closure handoff](CODEX_PASEO_LEFT_TURN_CLOSURE_2026-10-19.md). This is separate from the Robinsons/Fausta junction.

> **Codex update — 19 Oct 2026:** DON authorized the school-steps center idle and MISSIONS / PROFILE / SHOP navigation. Read [menu handoff](CODEX_MENU_HANDOFF_2026-10-19.md). For his Robinsons intersection blending request, read [junction handoff](CODEX_ROBINZONS_INTERSECTION_HANDOFF_2026-10-19.md): current v08 is installed; the specific Fausta branch needs comparison. No map rebuild was performed in this pass.

# Malolos Rush — next session plan (written 19 Oct 2026)

Paste this into a new Claude Code session: **"Continue Malolos Rush. Read docs/NEXT_SESSION.md first."**

> **Map-only work (roads, layout, buildings)?** Use `docs/MAP_SESSION.md` instead. It's shorter and has no script/UI/build context.

## Where things stand

Everything since commit `9671415` is **uncommitted**. That includes the Assets reorganisation, the new route, the Lucero market, the flyover worksite, the viaduct street, UI Preview and relic work. Commit only when DON says so.

| Area | State | Tool / file |
|---|---|---|
| Route layout | Old town wraps round the Cathedral, then Lucero market (200 m), then a 600 m outer road. The Cathedral never moves. | `Editor/MalolosRoute.cs`, `RouteBuilder.cs` |
| Lucero St market | Done (v02 right side from Street Views) | `MarketDresser.cs`, Blender `Town_Assets/LuceroMarket_v01_claude_version` |
| Flyover worksite | Done. DON hand-placed the billboard and walls; water barriers are orange (menu switches to yellow); the real Calumpit / Malolos City Proper sign is in. | `WorksiteDresser.cs`, Blender `Town_Assets/FlyoverConstruction_v05_claude_version` |
| Road beside the flyover | Slimmed (extra right lane cut); decorative side street (kanto) at the sign | `MalolosRoute.Wide = 0`, `KantoZ` |
| Viaduct street (Paseo under the NSCR) | Done: dusty work road, blue walls + flower planters both sides, crane, workers, traffic light, side road with tricycles + jeepney. A second wall row with tree planters faces the southbound road (`EastWall` group). The Paseo end is closed off (`Corner` group: walls, yellow barriers, greeting tarps, shade tree, new concrete pole; DON deleted the old post and Build Route now skips it). | `ViaductStreetDresser.cs` |
| Worksite motion ("alive town") | Arrow board blinks, dump truck backs/fills 10 m, boom-truck crane swings, excavator arm digs. Boom truck and excavator are split in Blender (`Con_*_Base` + `Con_BoomTruck_Boom` / `Con_Excavator_Arm`, same look). Runs only on screen. DON checked the first two in Play. | `WorksiteLife.cs`, Tools > Malolos Rush > Worksite Life > On/Off |
| MacArthur x A. Mabini | TURN LEFT barricade replaced by a rush-hour jam (mostly Karatig jeeps, blue-roof jeepney, Kismi e-jeep, a tricycle) on MacArthur north and both ways on Mabini, 2 traffic aides waving left. Horn sound effects still to add. NSCR gantry/DETOUR board and Singkaban arch/dancers are built and kept in the kit, unplaced; flyover deck has a double yellow centre line (`FlyoverLines.cs`) | `MabiniCornerDresser.cs`, Blender `Town_Assets/MabiniCorner_v01_claude_version` |
| Puregaling Jr. | Moved 12 m west (x -65) for the side road; **facade not rebuilt yet** | `ShopRowPlacer.cs` (`PaseoRightStartX`) |

## What to do next, in order

1. **Rebuild Puregaling Jr.** from DON's Street Views:
   - yellow facade with big green lettering and a "jr." badge;
   - green/yellow vertical bands on the long side wall, with two poster boards;
   - a curved white canopy over the entrance, entrance steps, an ATM, promo posters in the windows;
   - parked yellow tricycles and a food cart in front.

   Keep the fictional name "PUREGALING Jr." Build it in Blender like the other kit pieces and install it as `Shop_PuregalingJr` (same prefab path, so ShopRowPlacer keeps working).
2. **Road lengths**: DON wants to revisit them. Ask DON which straights before changing anything. Never move or rotate the Cathedral.
3. Leftover adviser items:
   - 6: guard taunt (needs a Mixamo FBX from DON);
   - 7: Hall of Justice (needs photos);
   - 8: the collectibles catalogue (relic text is done).
4. Playtest the whole lap in GamePlay (nothing has been playtested since the route change).

## Rules (learned the hard way, follow them)

- **Images:** DON shares many Street Views. Only use the ones for the area being worked on, and ask which spot when unsure.
- **Never undo DON's hand edits.**
  - Dressers (Market, Worksite, ViaductStreet) keep an existing holder on Build Route. Only their own menu re-lays one (force).
  - Before any rebuild, save the scene.
  - Never re-create things DON deleted. The old flyover gantry stays gone (Build Route uses the `Flyover_WithoutOldGantry_*` meshes).
- **LODs:** when DON moves a single LOD child, run Tools > Malolos Rush > Match LODs And Save.
- **Before big changes:** draw or describe the plan and get a yes. Misreading cost a full redo of the old town once.
- **Never touch** `09_Cement_Mixer` or the original `12_Robinzons_Malolos` logo. The Cathedral never moves.
- **Brand-safe names:** real businesses get fictional rebrands (Puregold → Puregaling, Jollibee-style → Manok Sarap, etc.).
- **Look:** busy and colourful but never slum-like or mocking.
- **Versioned outputs:** Blender work goes in `Town_Assets/<Name>_vNN_claude_version`, with backups before edits and a README per kit.
- **Unity MCP gotchas:**
  - no `Regex` / `SortedDictionary` / `HashSet` in RunCommand;
  - `result.Log` takes at most 3 arguments;
  - write `UnityEngine.Mesh`, not `Mesh`;
  - FBX LOD names produce harmless "inconsistent LOD naming" warnings;
  - deletes need disk `rm` because the MCP blocks DeleteAsset.
- **Blender:** headless with `"C:/Program Files/Blender Foundation/Blender 5.1/blender.exe" -b`. In kit builders, `lsp(a, b, n)` returns **n+1** points. Long Python patches go in a file, not an inline heredoc.
- **Save tokens:** read only the files needed, render one check image per change, and don't re-render whole areas.

## Rebuild order (only when the route itself changed)

Tools > Malolos Rush:
1. Build Route
2. Place Shop Rows
3. Build Flyover Stretch
4. Fill Ground
5. Setup Pickups

Save the scene between steps.

## How DON works (read this so you understand his approach)

- **Red marks are the spec.** He sends Unity screenshots with red circles or lines, plus Street Views and satellite images. Do exactly what's marked and leave everything else alone (for example, extending roads must not move the Cathedral).
- **Real Malolos, recognizable.**
  - Match the photos: layout, sign design, barrier type, stall style, colours.
  - Real brands become fictional rebrands.
  - Busy and colourful, never slum-like.
- **He edits in the editor himself.** Then he says "save it, fix LODs". His placements are final; tools must preserve them.
- **Blunt feedback.** "Looks shit" or "meh" means replace it, don't argue.
- **Taste choices:** build both options with a switch (like the orange/yellow barrier menu) and let him pick.
- **Workflow he likes:**
  1. Confirm your reading of his marks, briefly (a top-down sketch helps).
  2. Build.
  3. Show one runner-camera render next to his photo.
  4. Iterate.
- **No commits until he says.** Keep replies short and casual; he writes Taglish.


> Female Student playable preview — 21 Oct: free unlock in Shop > Runners. New female prefab and skin catalog entries installed; runtime equip passed. Clothing clipping remains. Read [female installation handoff](CODEX_FEMALE_STUDENT_INSTALL_2026-10-21.md). No commits/builds.


> Skin future-proofing — 21 Oct: shared SkinCatalog, approved male-folder moves, WIP archive with cube preserved, female importer scale normalized to root 1, and trigger/physical bike/guard checks completed. Coins/unlocks untouched. Read [skin handoff](CODEX_SKINS_FUTURE_PROOFING_HANDOFF_2026-10-21.md). Clothing polish/full-route art approval still open; preserve SceneLoader and camera/fog fixes.


> Singkaban female outfit v01 — 21 Oct: separate orange/cream festival outfit and removable floral comb modeled and imported under Outfits/Female/Singkaban_v01. Humanoid avatar and sampled existing animation clips checked. Preview only: slide shoe clipping, cuff/neck seams, real motorcycle fit and optimization remain open. No catalog/unlock changes, commits or builds. Read CODEX_SINGKABAN_FEMALE_V01_2026-10-21.md.


> Singkaban v02 — gold replaces white fabric; neckline raised without changing face/neck proportions. New separate preview under Female/Singkaban_v02. v01 preserved. See CODEX_SINGKABAN_FEMALE_V02_2026-10-21.md. Gameplay fitting remains open. No commits/builds.


> Singkaban v03 corrects rejected all-orange palette: pale linen/light peach blouse and skirt, caramel brown accents, muted gold ribbons. Higher neckline retained. Separate Female/Singkaban_v03 preview; older versions preserved. See CODEX_SINGKABAN_FEMALE_V03_2026-10-21.md. Gameplay fitting still open. No commits/builds.


> Singkaban v04 — neck shortened 3.6 cm at Unity scale, collar lowered; linen/brown palette retained. Separate Female/Singkaban_v04 preview. Avatar bind setup explicitly reconstructed from actual FBX transforms to fix a cached head-flip during animation; final Run sample checked. Older previews remain unchanged. See CODEX_SINGKABAN_FEMALE_V04_2026-10-21.md before further work. Gameplay fitting/optimization still open. No commits/builds.


> Singkaban v04 is now selectable/equipped as Singkaban (Test), free owned test entry Skin_Singkaban_F_Test. Separate baked visual and riding profile; all targeted runtime animation/physical bike/catch checks passed. Coins preserved. Clothing fitting remains open. Read CODEX_SINGKABAN_GAMEPLAY_TEST_2026-10-21.md. No scenes saved, commits or builds.


> ME full-body wardrobe — 22 Oct: Home PROFILE -> ME. Latest user clarification requires whole 3D character with 360 drag, not a model-free page. Installed Character / Outfit / Hair tabs, draft-driven full-body preview, placeholder item tiles, Reset and explicit Equip. Original selections/coins restored after runtime checks. Read [ME wardrobe handoff](CODEX_ME_FULLBODY_WARDROBE_2026-10-22.md). Supersedes the earlier ME v01 handoff. No scenes saved, commits or builds.


> ME profile + separate Customize — 22 Oct (latest user direction): ME now shows profile, Personal Best, coins and relic progress, with CUSTOMIZE YOUR RUNNER opening a separate 360 dressing page. Back to ME discards drafts; EQUIP confirms. Spacing, open platform and subtle preview idle/eased rotation retained. Read [latest ME handoff](CODEX_ME_PROFILE_CUSTOMIZE_2026-10-22.md); supersedes the earlier single-page wardrobe. Current user save preserved (7071 coins during this pass); no scene saves, commits or builds.


> ME Edit Name — 22 Oct: added name entry with Save/Cancel to the v05 profile hub; existing 12-character name key reused. Updates profile and future score name, preserves historical scores. Read [name editing handoff](CODEX_ME_NAME_EDIT_2026-10-22.md). Existing separate Customize/360/Equip flow retained. Original name and 7071 coins restored after checks; no scene saves, commits or builds.


> Menu remake — 22 Oct: Home buttons spaced and reshaped; latest user correction requires text-only ME with no portrait/icon. ME now uses a desk/photo/stats layout and separate classroom Customize page with full-body 360 preview, placeholder choices and explicit Equip. Name editing retained. Read [menu remake handoff](CODEX_MENU_REMAKE_2026-10-22.md). Editor renders/callback checks passed; phone/Play testing remains. Existing saves preserved; no scenes saved, commits or builds.


> Classroom customizer v02 - 22 Oct: updated blue/gold inset controls and eleven placeholder symbols; grey classroom/whiteboard/blinds and corrected blue tablet-arm chairs based on DON's photos. Generic uniformed classmates only. Latest art is Classroom_SHS_TabletArms_v03.png. Collection/category placeholders are explicitly coming soon. Draft/360/Equip retained; Random drafts only; Save Look aliases Equip. Three portrait-ratio renders and Editor callbacks checked, saves preserved. Read [classroom customizer handoff](CODEX_CLASSROOM_CUSTOMIZER_2026-10-22.md). Home ME remains text only. No scenes saved, commits or builds.


> Consistent menu navigation - 22 Oct: all eight menu pages now share MenuNavigation.Back, one blue arrow at top left (x64, safeTop+54, 80x72). Bottom X/splat removed, cream Album arrow and Customize exception replaced. Tutorial card BACK renamed PREVIOUS. Home EXIT remains a red confirmed quit action. Native 1920/2340 renders and return callbacks passed; existing saves preserved. Read [navigation handoff](CODEX_MENU_NAVIGATION_2026-10-22.md). No scenes saved, commits or builds.


