# Claude handoff: replay cleanup and MacArthur traffic

**Date:** 23 October 2026, Asia/Manila  
**Unity project:** `C:/Users/DON/Endless_Runner`

These changes are installed. Preserve DON's hand placements, current route, 2.7 m lanes and gameplay rules. No road rebuild is needed.

## 1. Game Over → Menu → Play cleanup

DON reported that returning through the menu left the old game-over screen/run visible and spawned another character on top.

Changed `Assets/MalolosRush/Scripts/SceneLoader.cs`:

- Background preload and immediate asynchronous loads now use `LoadSceneMode.Single`.
- Removed the additive transition's old-root snapshot, `sceneLoaded` callback, root migration and manual old-scene unload. Unity now replaces the outgoing scene on activation.
- Retained background preload, the persistent loading overlay, transition input guard and temporary camera.

The exact reported pile-up did not reproduce in the initial manual Editor attempts. This change removes the manual carry-over path and enforces a full scene replacement; do not describe the original trigger as conclusively identified.

**Verification:** three game-over → menu → play cycles, Run Again, and pause → menu → play passed in Editor Play Mode. Each new run had one player, one guard and one GameManager; the prior player was destroyed, the scene handle changed, the game-over panel was hidden and `Time.timeScale` was 1. No runtime errors appeared during the regression. Tests invoked the actual game-over Menu/Retry button callbacks and existing Play/pause handlers.

**Tradeoff:** Single mode can add cleanup work during activation. Phone loading time has not been measured. MainMenu and GamePlay scene files were unchanged by this fix; the separate traffic change below subsequently updated one GamePlay reference.

**Backup and evidence:**

`C:/Users/DON/Blender Projects/ChatGPT/GameOver_MenuReplay_Fix_v01_codex_version/`

- `Backups/SceneLoader.cs`: exact previous script.
- `Source/SceneLoader.cs`: installed version.
- `Source/ReplayRegression.command.cs` and `VALIDATION.txt`: isolated Editor regression and results. The command is not installed as a game script.

## 2. MacArthur-only highway traffic

DON circled MacArthur and confirmed this mix: **e-jeeps, buses, trucks and regular jeepneys; no Karatigs.** The highway mix is restricted to this road. Other random-spawn road pools now use Karatigs/tricycles.

The marked stretch runs from the School Rd return at z=-310, north past SKI College, Robinzons and Catmon, through the flyover approach, ending at the left turn into Paseo near (10.6, 0, 650).

Used the existing LandmarkZoneManager/RoadSpawner profile system. No additional spawner or runtime script was added.

### Changed assets

Under `Assets/MalolosRush/Data/ZoneProfiles/`:

| Asset | Installed vehicle pools |
| --- | --- |
| `ZoneProfile_SKICollege.asset` | Zone 0: six incoming and three same-direction highway entries |
| `ZoneProfile_MalolosFlyover.asset` | Zone 1: same highway mix |
| `ZoneProfile_PaseoDelCongreso.asset` | Zone 2: incoming and same-direction Karatigs/tricycles |
| `ZoneProfile_OldTown.asset` | Zones 3–7, including outer road and School Rd: incoming and same-direction Karatigs/tricycles |

Highway incoming entries: Saraya, Kalayaan and Kismi e-jeeps; Biliwak Transit and Malolos Dyamante buses; Container Hauler truck. Same-direction entries: PiTUPI G bus, Green Commuter and Blue Roof Jeepney. Both highway pools exclude Karatigs and tricycles. The prior town pools included e-jeeps and a regular jeepney; those highway entries were removed from the town pools.

Added two prefab variants under `Assets/MalolosRush/Art/Vehicles/GamePrefabs/`:

- `05_Malolos_Karatig_Incoming_Game_v01.prefab`
- `Tricycle_Green_SideDoor_Incoming_Game_v01.prefab`

These retain the original visuals/collision, set VehicleMover to Incoming at the existing incoming base speed of 8, and apply a 180-degree root turn. Original same-direction prefab files were not edited.

`Assets/Scenes/GamePlay.unity` has exactly one changed reference: zone 1, Malolos Flyover, now points to `ZoneProfile_MalolosFlyover.asset` instead of null. All eight zones have explicit profiles. **Keep these bindings when rebuilding or editing zones.** RoadSpawner's global fallback pools were not changed; removing a profile could reintroduce mixed traffic.

Lane positions, geometry, hand placements, difficulty/pacing, safe patterns, coins, power-ups and no-spawn volumes were preserved. This controls random spawns; hand-placed scenery vehicles remain. Existing no-spawn areas can still suppress traffic within a configured zone.

### Verification and limits

All eight profile assignments and traffic-direction settings passed configuration checks. Isolated Play Mode sampling of actual RoadSpawner spawning produced:

| Phase | Vehicle spawns | Result |
| --- | ---: | --- |
| MacArthur, zone 0 | 134 | All nine highway variants; no Karatig/tricycle |
| Paseo, zone 2 | 147 | All four town variants; no highway vehicles |
| Outer road, zone 7 | 147 | All four town variants; no highway vehicles |
| New lap, MacArthur zone 0 | 127 | All nine highway variants restored; no Karatig/tricycle |

Total: **555 vehicle spawns passed**. The sampler used existing `EnterZone`/`StartNewLap` methods, disabled player/guard motion and temporarily shortened the runtime post-turn runway to fit more samples in the window. Production no-spawn checks stayed enabled. Test changes were discarded on exiting Play Mode; the production runway was verified back at 60 m. This was not a continuous full-lap traversal.

Original Karatig/tricycle prefab hashes and `RoadSpawner.cs` matched before/after. No transform changes occurred in the scene diff. Unity returned to Edit Mode with a clean GamePlay scene; the MacArthur profile was selected for review.

**Backup and evidence:**

`C:/Users/DON/Blender Projects/ChatGPT/MacArthur_TrafficZone_v01_codex_version/`

- `Backups/`: pre-edit GamePlay scene, four profiles and RoadSpawner source.
- `Source/`: installed profile/prefab snapshots and install/validation commands.
- `Validation/RESULTS.txt`: detailed checks.

The install command refuses to overwrite the new prefab variants. Do not rerun it blindly. No APK, device performance test, Git commit or push was performed for either task.
