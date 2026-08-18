# 📐 3D Asset Specifications — Malolos Rush

> **Who this is for:** anyone building roads, vehicles, obstacles, or landmark environments for the game.
>
> These are the numbers the gameplay code actually depends on. Assets that ignore them still *look* fine in isolation but break in play — the player falls through the road, gets hit while correctly dodging, or vehicles drive sideways. Everything here was measured from the live project, not estimated.

**Scale:** 1 Unity unit ≈ 1 metre. Model at real-world scale — the jeepney is 6.4 × 2.5 units, which is a real jeepney.

---

## 🏃 Player Dimensions (the reference frame)

Every other number on this page derives from these.

| Property | Value |
|---|---|
| Capsule radius | `0.50` (so the player is **1.0 wide**) |
| Capsule height (standing) | `1.80` |
| Height while sliding | `1.00` |
| Peak jump height | `1.35` |
| Lane spacing (centre to centre) | `1.80` |

---

## 🛣️ Road Segments

| Property | Value |
|---|---|
| Segment length (tiling step) | `30` units |
| Total width incl. verges | `27.2` units |
| Height of props (poles, cables) | up to `11.2` units |

### Rules

**1. Centre the drivable surface on local X = 0.**
The player runs down the middle of the road. If the asphalt is off-centre in the prefab, the player runs off-centre on it.

**2. The drivable surface needs at least 6 units of clear asphalt.**
See *Lane Spacing* below for where this comes from. This is the number that matters most for the narrow downtown streets — the wide MacArthur Highway has plenty of room, but a two-lane Paseo del Congreso street must still clear 6 units of drivable surface.

**3. ⚠️ The road surface MUST have a MeshCollider with its mesh assigned.**

This one has already cost us a bug. On `SM_MacArt Road with Cables` the MeshCollider component exists but **its Mesh field is empty**, so a fresh copy of the prefab has *no collision at all*. The segments in the scene only work because someone assigned the mesh by hand on each instance and never applied it back to the prefab.

Symptom: the player sinks through newly-placed road.
Check: select the road-surface child → MeshCollider → the **Mesh** field must not be `None`.
Fix: assign the mesh, then **Overrides → Apply All** so the prefab itself carries it.

**4. Keep segments seamless when tiled at the step distance.**
Butt them exactly, or overlap by a small amount (≤0.5). A gap of even 1 unit drops the player through.

---

## 🚦 Lane Spacing & Vehicle Width — the important one

The game has three lanes: **left / centre / right**, currently `1.80` apart. This is independent of how wide the road art is — a two-lane street and a six-lane highway both use the same three lanes. That part is fine.

What is **not** fine is a vehicle wider than the lane spacing. When the player dodges into the neighbouring lane, the gap they squeeze through is:

```
clearance = lane spacing − (vehicle half-width + player radius)
```

Measured against the current `1.80` spacing:

| Prefab | Width | Clearance in the next lane | |
|---|---|---|---|
| `jeepney Same Direction` | 2.54 | **0.03** | ⚠️ effectively touching |
| `jeepney Incoming` | 2.45 | **0.07** | ⚠️ effectively touching |
| `SM_Tricycle_Base` | 1.80 | 0.40 | ok |
| `Obstacle_Barrier_Static` | 1.49 | 0.56 | ok |
| `SM_Barrier_Orange` | 1.40 | 0.60 | ok |

Three centimetres is not a dodge. The player dodges correctly and still gets clipped, which reads as the game cheating.

### What this means for new assets

**Keep road vehicles at or under ~2.0 units wide** unless lane spacing is raised first. Tricycles, motorcycles and small cars are fine. Buses and trucks are *not*, at the current spacing.

**Likely change:** lane spacing moves to **~2.30** (a comfortable 0.5 gap past a jeepney). Not yet applied — it changes dodge distance and game feel, so it needs a playtest decision.

**Build roads so either value works:** at 2.30 spacing the player's outer edge sits `2.80` from centre, so **6 units of drivable asphalt** covers both cases with margin. That's the single number to design the downtown streets around.

If lane spacing does change, three values move together — `PlayerController.laneDistance`, and `RoadSpawner.incomingLaneX` / `sameDirectionLaneX`. They must stay equal.

---

## 🚗 Vehicle Prefabs

### Orientation

The spawner **composes** its rotation on top of the prefab's own, rather than replacing it:

```
final rotation = path direction × prefab's authored rotation
```

So the rotation you save on the prefab root is preserved and carried around corners. Two consequences:

- **The vehicle's long axis must point along its direction of travel** once the prefab's own rotation is applied. Both jeepney models are authored with their length on local X, so they need `Y = 90` or `Y = 270` to line up with the road. Getting this wrong puts the vehicle sideways across the lane.
- `jeepney Incoming` uses `Y = 90`, `jeepney Same Direction` uses `Y = 270` — opposite facings. Match this convention for new vehicles.

Z-up models (from some exporters) need `X = 90` on the root to stand upright. Several prefabs already do this and it works fine — just don't remove it.

### Required setup

| Requirement | Value |
|---|---|
| Tag | `Obstacle` |
| Component | `VehicleMover` |
| Collider | non-trigger, sized to the body |
| `Behavior` | `SameDirection` or `Incoming`, matching the lane |
| `Is Low Vehicle` | tick **only** if the player should slide under it |

Vehicles do **not** need movement code — `VehicleMover` handles travel, and the spawner tells it which way the road runs so it works after corner turns.

---

## 🧱 Obstacle Prefabs

Same tag (`Obstacle`) and a non-trigger collider. Keep them under ~1.8 wide so a neighbouring lane stays passable.

If the player is meant to **jump** it, keep it under `1.35` tall (peak jump height) — with margin, aim for **1.0 or lower**.
If the player is meant to **slide** under it, leave more than `1.0` of clearance beneath.

---

## 🔀 Corners & Turns

Turns are **instant snaps** (the Temple Run approach), not curves. Consequences for layout:

- A corner can be **any fixed angle**, not just 90°. `PathTurnTrigger` takes a `Turn Angle` in degrees — negative turns left, positive right.
- **Smooth curves are not supported.** A road that bends continuously while you run it needs spline paths and per-item arc maths; that was deliberately ruled out. Approximate a curving real road with straight legs joined by shallow corners instead.
- Put something visually blocking at each corner — a flyover, a building — so the snap is hidden rather than seen.
- For a closed loop the turn angles must sum to 360° **and** the legs must vector-sum back to the start.

### The Malolos circuit

Traced from the satellite route, in the player's direction of travel. All four corners are **left** turns, and the real-world proportions close to within 2.8 m over 7 km — so scaling every leg by the same factor keeps the loop closed automatically. Fudging a single leg breaks closure.

| Leg | Road | Real length | Turn at its end |
|---|---|---|---|
| A | MacArthur Highway (start → flyover) | 2553 m | −90° |
| B | Paseo del Congreso | 1141 m | −103° |
| C | Southern road (Kaldag St) | 2797 m | −95° |
| D | East connector | 538 m | −72° |
| | **Circuit total** | **7029 m** | **−360°** |

Road **width may change at a corner** for free, since the turn already masks the seam. This is why the wide highway can become a narrow downtown street exactly at the flyover.

---

## 🚫 No-Spawn Zones

Where the painted lanes stop matching the straight three-lane grid — a ramp splitting away, a junction, a plaza — spawned traffic sits crooked across the markings.

Mark those stretches instead of fighting them:

1. Empty GameObject → **Box Collider** sized over the stretch
2. Add the **`NoSpawnZone`** component (it configures the trigger and layer itself)
3. Dress the area with hand-placed static props — parked cars, a construction site

Nothing will spawn inside. The volume draws as a red box in the Scene view.

---

## ✅ Quick Checklist

Before committing a new asset:

- [ ] Drivable surface centred on local X = 0
- [ ] At least 6 units of clear asphalt
- [ ] MeshCollider present **with its Mesh field assigned**, applied to the prefab
- [ ] Tiles seamlessly at its step distance
- [ ] Vehicles ≤ 2.0 wide, long axis along travel, `Obstacle` tag, `VehicleMover`
- [ ] Jump-over obstacles ≤ 1.0 tall
- [ ] Corners are 90° with something to hide the snap
- [ ] Dropped a fresh copy into the scene and run it — the player does not sink, clip, or get hit while dodging correctly

---

*Numbers measured from the live project. If a gameplay value changes, update this file in the same commit.*
