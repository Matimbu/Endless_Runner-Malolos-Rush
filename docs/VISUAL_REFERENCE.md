# Malolos Rush — Visual Reference (Rounded Style 03)

This document shows what the game looks like and states the art rules behind it. Use it as the reference when creating or changing any 3D asset, so new work matches the existing world.

All images are rendered from the current `GamePlay` scene in Unity (URP, mobile quality settings). They are in [`docs/images/`](images/).

---

## 1. The style in one paragraph

**Rounded Style 03** is rounded, lively, stylized miniature art for a mobile runner. *Low-poly* is an efficiency goal, **not** an instruction to make objects square or visibly faceted. Forms are soft and readable from the running camera, colors are warm and rich, surfaces are matte and painted, and real Malolos landmarks keep their recognizable features. The block, voxel or "Minecraft" look is explicitly not wanted.

Subway Surfers and Clash of Clans are references for approachable, readable, rounded art and polished motion — not for copying assets.

---

## 2. Art rules

**Shapes**
- Rounded stylized forms, soft edge highlights, clear silhouettes.
- Curved surfaces stay smooth; architectural corners stay crisp where they define the building.
- Small bevels (2–3 segments) on edges visible from the running camera — not on every edge.
- Cylinders stay round, wheels stay round, foliage stays organic.
- More care on what the runner sees up close; less on hidden backs and interiors.

**Proportions**
- Playful but modest: a softened bumper or an enlarged pickup symbol is fine; distorting a landmark's footprint is not.
- Landmarks follow the team's street photos and Street View references, including fences, gates and plazas. Plaza depth may be shortened for gameplay.

**Geometry starting points** (adjust by screen size and profiling)

| Element | Starting approach |
|---|---|
| Small poles and tubes | 8–12 sides (12–16 if near and visibly round) |
| Wheels | 12–16 sides near the camera, fewer in distant LODs |
| Large curved facades or canopies | 24–40 segments over a broad arc |
| Bevelled props | 2–3 segment bevel on prominent edges |
| Trees | 3–5 overlapping rounded canopy masses and a visible trunk |

**Materials and color**
- Matte painted surfaces, soft highlights, subtle value variation. No noisy textures, no heavy metal gloss, no strong bloom.
- Opaque painted glass (blue/grey) for windows; transparency only when it has a visible purpose.
- Restrained emission; pickups must read without relying on bloom.

| Swatch | Hex | Typical use |
|---|---|---|
| Warm cream | `#FBEBD2` | Walls, trims |
| Orange | `#D87A38` | Roofs, accents |
| Deep blue glass | `#174B66` | Windows |
| Foliage | `#447B20` / `#75A936` / `#284E18` | Trees and grass |
| Pickup red | `#E82B3A` | Power-up bodies |
| Gold | `#EEB748` | Coins, highlights |
| Violet | `#6F35BF` | Relics, special pickups |
| Cream rope | `#F1D6A5` | Ropes, ornaments |

**Technical constraints** (see [`ART_ASSET_SPECS.md`](ART_ASSET_SPECS.md) for the full list)
- 1 Unity unit = 1 metre; model at real-world scale.
- Blender −Y (front) exports to Unity +Z. Check that models stand upright in Unity — three power-ups were once exported lying down because Blender's Z-up axis was not converted.
- Real brands are fictionalised (for example *Robinzons*, *SKI College*).

---

## 3. Landmarks

Landmarks are placed by **Tools → Malolos Rush → Build Route** and can be fine-tuned by hand in the scene (hand adjustments survive rebuilds — see `DEVELOPMENT_LOG.md`, Section 3.4).

### SKI College Malolos — start of the run (MacArthur Highway)
![SKI College](images/landmark_07_ski_college_campus.jpg)

### Robinzons Malolos — MacArthur Highway, right side
Fictionalised mall. The in-game "site" version removes the model's built-in highway and uses the *Rz* logo on the street side.
![Robinzons](images/landmark_12_robinzons_malolos_site.jpg)

### Barasoain Church — Paseo del Congreso
Dark weathered stone, as requested by the team; full fence, gate and plaza.
![Barasoain Church](images/landmark_13_barasoain_church.jpg)

### Casa Real Shrine — corner of Paseo and Bank of Commerce Rd
![Casa Real](images/landmark_15_casa_real_shrine.jpg)

### Malolos Cathedral — Jacinto St
Cream and white paint; the plaza was extended toward the road, and the road on its west side runs right along the church.
![Malolos Cathedral](images/landmark_14_malolos_cathedral.jpg)

### Bahay Paaralan ng Kababaihan — after the Cathedral
![Bahay Paaralan ng Kababaihan](images/landmark_16_bahay_paaralan_kababaihan.jpg)

---

## 4. The route from the runner's view

These are taken at the run camera's height (about 4.4 m) looking down the road.

| | |
|---|---|
| **MacArthur Highway, start** — shops on the right, railway viaduct, trees and stalls on the left | **Approach to the flyover** — over the Catmon Bridge; the road then jogs right so the flyover keeps the centre |
| ![MacArthur start](images/gameplay_01_macarthur_start.jpg) | ![Flyover approach](images/gameplay_02_flyover_approach.jpg) |
| **Flyover stretch** — one-way, hand-dressed with a few fixed obstacles | **Paseo del Congreso** — Barasoain on the right |
| ![Flyover stretch](images/gameplay_03_flyover_stretch.jpg) | ![Paseo and Barasoain](images/gameplay_04_paseo_barasoain.jpg) |
| **Bank of Commerce Rd** — Casa Real on the left, the humped river bridge, the Cathedral ahead | **Jacinto St** — the Cathedral on the left |
| ![Bank of Commerce Rd](images/gameplay_05_bank_of_commerce_bridge.jpg) | ![Jacinto St](images/gameplay_06_jacinto_cathedral.jpg) |

### The old town from above
The Cathedral block, the road along its west side, the Malolos River bridge, and Casa Real (bottom).
![Old town overview](images/overview_old_town.jpg)

---

## 5. Gameplay visuals

### Power-ups
All five power-ups use Style 03 models: Cobra Energy Drink, Motorcycle, Coin Magnet, Crowd Evasion, Ambulance.
![Power-ups](images/system_powerups.jpg)

### Power-up and relic aura
Power-ups glow cyan and relics glow violet with a light beam, so they are never mistaken for gold coins.
![Pickup auras](images/system_pickup_auras.jpg)

### Coin trail
Continuous coin lines that pass between vehicles and never sit in front of an obstacle.
![Coin trail](images/system_coin_trail.jpg)

### Traffic at a junction
Vehicles driving away from the runner stop before a corner and queue, with brake lights on.
![Junction queue](images/system_junction_queue.jpg)

---

## 6. Vehicles: what represents Malolos

Traffic must look like Malolos, not like a generic city. Each zone now has its own vehicle set (set in `Assets/ZoneProfiles/`):

| Zone | Real traffic | In the game now |
|---|---|---|
| **MacArthur Highway** (SKI College, Robinzons, flyover) | Buses, jeepneys, trucks, everything | Full mix: buses, e-jeeps, jeepneys, Karatig, tricycles, container hauler |
| **Town streets** (Paseo del Congreso, the old town, Lucero St, School Rd) | Tricycles, motorcycles, sedans, L300 vans, Karatigs, jeepneys — **no buses** | E-jeeps and jeepneys oncoming; mostly tricycles, then Karatigs and the odd jeepney |

### Note for the next 3D models

**Needed** — vehicles that make the town streets feel like Malolos:
- **Motorcycles** (with riders) as moving traffic — the most common vehicle on Malolos side streets
- **Sedans** — ordinary local cars, older and modest models
- **L300-style van** (fictionalised name)
- **Multicab**
- **More tricycles** — different colors and sidecar styles
- **Oncoming versions** of the tricycle and Karatig (currently they only drive away from the runner; this is a prefab setting, not new modelling)

**Avoid** — vehicles that look cool but do not represent Malolos street life:
- Large SUVs such as the Toyota Fortuner, luxury cars, sports cars
- Foreign-style vehicles (yellow cabs, double-decker buses, American pickups)
- Any real brand or logo — fictionalise names as with the existing fleet

Rule of thumb: **if you would not see it on Lucero St or Paseo del Congreso on a normal day, it does not go in the town zones.**

The full prioritized list (with sizes and the flyover construction set) is in **[`TOWN_ASSET_PLAN.md`](TOWN_ASSET_PLAN.md)**.

---

## 7. Checklist for a new asset

- [ ] Rounded silhouette from the running camera; no blocky or voxel look
- [ ] Real-world scale; stands upright with the correct front in Unity
- [ ] Colors from the palette above; matte surfaces; no texture noise
- [ ] Recognizable real features kept (for landmarks: fence, gate, plaza, signage)
- [ ] Brand names fictionalised
- [ ] Measurements from `ART_ASSET_SPECS.md` respected (road width, vehicle width, obstacle height)
- [ ] Vehicles: something you would actually see on Malolos streets (see Section 6)
- [ ] Viewed in the `GamePlay` scene next to existing assets before committing
