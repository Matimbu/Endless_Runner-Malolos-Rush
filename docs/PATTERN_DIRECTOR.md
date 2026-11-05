# Obstacle Pattern Director: how it works (28 Oct to 3 Nov 2026)

For Codex or any session that adds obstacles or patterns. Written by Claude for DON.

## What it is
In a zone whose `ZoneProfile` has `usePatternDirector = true`, obstacle rows come from authored patterns instead of the random row picker.
Today only zone 0 (STI/SKI College, `ZoneProfile_SKICollege.asset`) turns it on. Other zones use the older random rows and authored sequences.

## Files (Assets/MalolosRush/Scripts/Patterns and RoadSpawner.cs)
- `PatternTypes.cs`: `PCell` kinds, `PRow` (three lanes, left / centre / right, plus the gap in seconds before the row), `PatternDef`.
- `PatternLibrary.cs`: the authored patterns. Edit this file to add one.
- `PatternValidator.cs`: proves a runner can get from one row to the next from any lane (lane change 0.22 s, reaction 0.3 s, jump air 0.62 s, slide 1.0 s).
- `PatternDirector.cs`: picks patterns, no Unity types. Tier by run distance (0, 150, 400, 800, 1400 m), cooldown per pattern in metres, never the same pattern twice running, a breather after a heavy pattern, gaps widened until the validator passes.
- `RoadSpawner.cs`: `SpawnDirectedRow`, `BuildPalette`, `PickDirectedItem`. Turns a cell into a real prefab from the zone's `centerLaneObstacles`.
- `Editor/PatternSimulation.cs`: menu Tools > Malolos Rush > Patterns: Validate + Simulate, writes `Logs/pattern_report.txt`.
- `Editor/LaneGuardCheck.cs`: checks the vehicle vs obstacle rule.

## Cell kinds
| Cell | Meaning | How the spawner picks the prefab |
|---|---|---|
| Open | empty | nothing |
| Low | jump over (top at most 1.25 m) | `TopHeight <= jumpableMaxHeight` |
| High | slide under (clearance at least 1.05 m) | `SlideUnderClearance >= 1.05` |
| Wall | change lane | tall, not slideable (bus, cart, stall). In side lanes it may be a moving vehicle at tier 4 and up |
| Pit | trip tile (stumble) | prefab with `StumbleHazard` |
| Band | marching band, covers two lanes | name contains `MarchingBand`, `_Left` or `_Right` |

The palette is built from the zone profile's `centerLaneObstacles` by height. So a new prop becomes a Low, High, Wall or Pit just by being in that list.
A pattern is only used if the zone's palette has every kind it needs.

## Rules that are enforced
1. A wall row never has a jump or slide item beside it (`IsWallItem`, `DropJumpSlideBesideWall`, and the director check). Library rows follow this too.
2. A moving vehicle is never planned through a static obstacle in its own lane (`Plan` and `laneHazards`, `vehicleObstacleClearAhead` = 50 m).
3. Trip hazards are spaced (`StumbleSpacing`) so a second trip does not trigger the guard catch.
4. NoSpawn zones, coin trails, power-ups, Old Malolos (zone 7) hand-authored props stay as they were.

## To add a pattern
1. Add a `PatternDef` to `PatternLibrary.Build()`: `name`, `tier`, `demand` (0 to 3), `zoneMask`, `cooldownMeters`, `rows` (use `PRow(left, centre, right, gapSeconds)`), optional `mirrorable`, `allowMoving`, `relicPrize`.
2. Keep every row passable from every lane, and no wall beside a jump or slide.
3. Run Patterns: Validate + Simulate. It must report 0 library failures and 0 failed row checks.
4. Make sure the zone profile has `usePatternDirector` ticked and the prefabs in `centerLaneObstacles`.
5. `zoneMask` bits: 0 = STI/SKI, 1 = Flyover, 2 = Paseo, 3 to 6 = old town, 7 = Old Malolos. Check which bit the public market zone has before using it.

## Held patterns
`Roadworks Escape` and `Fiesta Street` are built but `enabled = false`. Roadworks Escape still mixes walls with jump items and needs the rule above before it is enabled.

## Public Market (built 3 Nov 2026)
Lucero St market, last stretch of zone 6 (Bahay Paaralan). The real zone index stays 6; the market profile gives the director a **virtual zone id 8**
(`ZoneProfile.directorZoneOverride`), so only patterns whose `zoneMask` has `PatternLibrary.Market` (bit 8) run there.

How the road is handed over (lap distance, `ApplyProfileFallback` follows redirects up to three hops):
`ZoneProfile_OldTown` redirects to `ZoneProfile_PublicMarket` from row lap 2400, which redirects to `ZoneProfile_OldMalolos` from lap 3010.
Row lap 2400 is about seg 25 of the Lucero leg (measured in Play: 2575 gave seg 200). Both numbers are in `MarketObstacleBuilder` (`MarketStartLap`, `HandBackLap`).

The existing `NoSpawn_LuceroMarket` box keeps Karatigs and buses out. The market profile has no vehicle lists and no parked columns, and
`ignoredNoSpawnVolumes = { "NoSpawn_LuceroMarket" }` lets only its own obstacles spawn inside that box. `NoSpawn_PastCorner_C9_LuceroMarket` still applies.

Obstacles (19 prefabs, `Obs_PM_*_Game`, model source `Town_Assets/PublicMarketObstacles_v01_claude_version/source`, built by `MarketObstacleBuilder`):
- Jump (box = visible shape, top at most 1.17 m): J01 fruit crates, J02 rolled tarp and bamboo, J03 fallen yellow barrier, J04 basin row, J05 sacks and boxes. Yellow floor chevrons.
- Slide (collider only the bar, lowest face 1.2 m or more; posts and feet are visual): S01 clothes rack (signature), S02 umbrella, S03 tarp awning, S04 banner. Blue floor chevrons (same `HeritageFx` as the heritage obstacles).
- Wall (ground to top, 1.4 m or more): W01 tricycle, W02 motorcycle row, W03 green multicab, W04 vendor cart, W05 fruit stall (collider is the table only), W06 jeepney. All are Obstacle category, static.
- Trip (trigger + `StumbleHazard`, like the pothole): T01a banana peel, T01b cabbage, T01c watermelon, T01d rolled fruit.

Patterns (`PatternLibrary`, all static, no moving traffic yet): Stall Alley, Clothes Line (signature: slide, recovery coins, crate), Umbrella Squeeze, Cart Zigzag, Fruit Spill,
Crate Rewards, Clear Market Run (breather). Each row is its own encounter. A wall row never holds a jump, slide or trip item.

Checks (Tools > Malolos Rush): Patterns: Validate + Simulate Public Market (Logs/market_pattern_report.txt), Check: Public Market palette, Public Market: Preview Sheet (Logs/market_sheet.png).
Moving market traffic (tricycle or multicab, one at a time) is not built yet.
