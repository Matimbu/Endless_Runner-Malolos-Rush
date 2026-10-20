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
