# Town streets spawning plan, Phase 2 — 3 Nov 2026 (PLAN ONLY, waiting for DON's go)

Phase 1 (MacArthur) is installed; see the NEXT_SESSION notes and [the MacArthur plan](MACARTHUR_PATTERN_PLAN_2026-11-03.md).
DON asked to continue to the next phase. This one covers the town streets.

## Zones and what they have now (measured in Unity, 3 Nov)

| Zone(s) | Profile | System now | Jump | Slide | Trip | Wall | Stopped | Traffic |
|---|---|---|---|---|---|---|---|---|
| 2 Paseo del Congreso | PaseoDelCongreso | old rows + 17 sequences | **none** | scaffolding | pothole, road-work barrier, excavation | worker signs, DPWH sign | **none** | Karatigs, tricycles |
| 3–6 Barasoain, Casa Real, Cathedral, Bahay Paaralan | OldTown | old rows + 20 sequences | Pabalat stand v2 | scaffolding, Singkaban arch | pothole, barriers, excavation, Pabalat, bakeshop | worker signs, DPWH | 3 Karatigs | Karatigs, tricycles |
| 7 Outer road (Old Malolos) | OldMalolos | old rows + 11 sequences | **none** | bamboo gate | bayong pile, tapayan, broken planks | market cart, carabao cart, crate stack | none | its own props |

The simulation showed town gaps up to **247 m** (median 46 m) versus MacArthur's 95 m (median 36 m). Coins there still come from the free trail.

## Proposed Phase 2

1. **Zones 2–6 use the pattern director**, with town patterns (zone mask zones 2–6). The left lane stays the incoming lane (oncoming Karatigs/tricycles):
   - *Karatig Queue*: stopped Karatigs on one side, a hop in the middle.
   - *Fiesta Stalls*: Pabalat/bakeshop stalls that move the open lane, with a coin curve.
   - *Singkaban Slide*: slide under the arch, then a lane switch.
   - *Tricycle Squeeze*: an oncoming tricycle on the left, stopped Karatigs on the right, a centre hop.
   - *Fiesta Street*: the marching band covers two lanes (already built but held; switched on here).
   - *Town Recovery*: a parked Karatig at the side and a coin curve (the town breather).
   - Easy Choice, Jump and Slide, Zigzag, Pothole Surprise and Relic Temptation stay.
2. **Paseo gets stopped Karatigs and the new cone/jersey barriers** (it has no jump obstacle and no stopped vehicles today).
3. **Town pacing** a little calmer than MacArthur (heritage sightseeing): rest 2.3 / 1.9 / 1.6 / 1.4 / 1.25 s by tier.
4. **One coin source**: pattern coins only, as on MacArthur (fixes messy coins in town too).
5. **Landmark approach (guide 4-I)**: keep the existing NoSpawn landmark strips and showcase runway clearing as they are.
6. **Zone 7 Old Malolos stays as it is** (its own hand-authored props and sequences). Its own phase if wanted.

## What is kept

- The authored obstacle sequences stay in the zone profiles untouched. The director simply doesn't use them, and switching `usePatternDirector` off brings them back.
- Relic collection rules, NoSpawn strips, the Kalesa/power-up spacing and the redirect to Old Malolos after 3,010 m all stay.

## Testing

- The offline .NET simulation on zones 2–6: every pattern at 18–38 m/s, 10,000+ transitions, 0 unsolvable; report the longest gap.
- Play in Unity on Paseo and Barasoain: game-camera shots of coins (one clean line), stopped Karatigs facing the runner in the left lane, no errors, saves identical.

## Risks

- Town streets get busier; that may crowd the heritage views. Calmer rest times are the guard, and they're easy to tune.
- Unity MCP drops after script reloads, so live checks may need DON to reconnect.
