# MacArthur spawning plan — 3 Nov 2026 (Phase 1 BUILT 3 Nov, see NEXT_SESSION note; Mixed Action changed to O,L,O / O,W,W / H,O,O)

DON supplied the "Master Obstacle & Coin Spawning Design Guide" and asked to apply it to **MacArthur Highway first** (zones 0 STI College and 1 Malolos Flyover).
DON's rules: the left lane is always the incoming traffic lane; e-jeeps and buses only on MacArthur; the yellow PiTUPI bus is rare; stopped vehicles
in the left lane face the runner; gaps in a jam column are random, never bumper to bumper.

## What already exists (keep, don't rebuild)

- `Patterns/PatternDirector.cs` already picks weighted patterns by tier (distance), with cooldowns, no repeats, mirroring and a breather after a hard pattern.
- `Patterns/PatternValidator.cs` already proves every pattern is solvable from every entry lane, using the runner's real timings.
- `Editor/PatternSimulation.cs` runs thousands of metres with a fixed seed (Tools > Malolos Rush > Patterns: Validate + Simulate).
- Coin trails already curve between lanes, arc over jumpable obstacles (since 3 Nov), and go low under slide-under obstacles.
- Pooling is in place (double-return bug fixed 3 Nov).

So the guide's framework is mostly there. The problems are content and pacing.

## Problems measured on MacArthur

Runner timings (scene values): lane change 0.22 s, reaction 0.3 s, jump about 0.6 s in the air (jump force 9, gravity -30), slide 1 s. Speed was about 21 m/s at 460 m.

1. **Too few patterns.** Only 6 are enabled, and one is the Breather (3 empty rows). The two highway-only patterns are switched off (`enabled = false`).
2. **Long empty stretches.** Every encounter starts with a rest row of 2.8 s at tier 1 (about 60 m at 21 m/s); a Breather adds about 2.2 s more. That is **80–110 m of nothing**. The director log showed Breather, Breather, Breather repeated.
3. **Thin obstacle palette.** Before today there was no plain jump obstacle (the pothole and the orange barrier are trip hazards) and only one slide-under (the scaffolding). Today's cone barrier, jersey barrier and cone line fix the jump side; slide-under is still only the scaffolding.
4. **Fills sit outside the director.** The 3 Nov side fills and jam columns are placed by `RoadSpawner.SideJamFill`, which the validator doesn't see. They are safe (one lane always open; only jump/slide obstacles), but they aren't part of the planned rhythm.
5. **Moving traffic arrives only at tier 4 (from 800 m).** Before that, the left (incoming) lane never has oncoming vehicles inside patterns.

## Proposed Phase 1 (MacArthur only; town zones untouched)

1. **New MacArthur pattern set** (zone mask zones 0 and 1), using our own assets:
   - *Jeepney Queue*: a jam column in a side lane, with a jumpable cone barrier in the centre; coins arc over it.
   - *Cone Weave*: cones that move the safe lane L → C → R, with a curved coin trail through the gaps.
   - *Jump Rhythm*: 2–3 jumpable barriers in a row, spaced to the real jump, each with a coin arc.
   - *Scaffold Slide*: a slide-under scaffolding, then a lane switch; coins at slide height.
   - *Oncoming Squeeze* (tier 2+): an oncoming e-jeep in the left lane and a stopped jeepney on the right, so the centre is the read.
   - *Bus Stop Choice*: a safe lane with a few coins, and a riskier lane (jump + slide) with a bigger trail.
   - *Mixed Action* (tier 3+): jump → lane switch → slide.
   - *Highway Recovery*: a short coin curve with a stopped vehicle at the side for scenery (replaces the 3-row empty Breather on MacArthur).
2. **Jam columns become a pattern cell**, so the validator knows a lane is walled for 30–60 m. The random side fill is switched off on MacArthur and kept for the town.
3. **Pacing targets from the guide**, converted with the measured speed (Distance = speed × time):
   - Rest between encounters: tier 1 1.8–2.3 s, tier 2 1.5–1.9 s, tier 3 1.2–1.6 s, tier 4+ 1.0–1.4 s (now 2.8 / 2.4 / 2.1 / 1.8 / 1.6 s).
   - Breather only after a demanding pattern, at most one row long on MacArthur.
4. **Left lane = incoming, always.** Patterns may put oncoming vehicles in the left lane from tier 2 (now tier 4), with the validator's closure rule. The right lane only gets same-direction or stopped traffic.
5. **Coins per pattern**: each pattern names its coin shape (straight, lane curve, arc, slide, risk lane), and keeps the coins-don't-hide-hazards rule.
6. **Inspector tuning**: rest seconds per tier, breather length, the jam-column chance and gap range, and the bus weight stay editable on `RoadSpawner` and the zone profiles.

## Testing (before DON plays it)

- `PatternSimulation`: every new pattern from every entry lane at 18–38 m/s; 10,000+ transitions with a fixed seed; report impossible routes, repeats and the longest empty stretch.
- Play on MacArthur: count empty stretches over 40 m, take game-camera shots, check that the save is unchanged.

## Risks

- Faster pacing makes MacArthur harder. Keep the tier 1 rest at the top of its range and adjust after DON plays it.
- Unity MCP drops after script reloads, so live checks may need DON to reconnect.
