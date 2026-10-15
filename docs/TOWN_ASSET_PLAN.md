# Malolos Rush — Town Zone Asset Plan

**Purpose:** the list of 3D assets needed to make the town streets (Paseo del Congreso, the old town, Lucero St and School Rd) and the flyover area feel like real Malolos. Ordered by priority.

**Rules for every asset:** Rounded Style 03 ([`VISUAL_REFERENCE.md`](VISUAL_REFERENCE.md)), real-world scale, built from our own photos of Malolos, and **no real brand names or logos** (fictionalise them, as with the existing fleet).

**Rule of thumb:** if you would not see it on Lucero St or Paseo del Congreso on a normal day, it does not go in the town zones.

---

## Priority 1 — Rebuild what is wrong now

| Asset | Problem today | Target |
|---|---|---|
| **Tricycle** | Far too big: 2.67 m wide and 2.48 m tall (almost twice a real one); older, high-polygon model (11,000 triangles) from before Style 03 | Rebuild in Style 03 at real size: about **1.5 m wide, 1.8 m tall, 2.6 m long**. Sidecar with roof, rider on the motorcycle. Target about 3,000–5,000 triangles. Make **2–3 color variants** (Malolos tricycles are painted by their association/route) |
| **Karatig** | Older model from before Style 03; proportions need checking against photos | Rebuild in Style 03 from photos, at real size |

Both also need an **oncoming version** (a prefab setting, not new modelling) so town traffic is not only jeepneys in the oncoming lane.

---

## Priority 2 — Town traffic

| Asset | Why | Notes |
|---|---|---|
| **Motorcycle with rider** | The most common vehicle on Malolos side streets | 2–3 rider variations (helmet colors, shirts). Low vehicle: the player can slide under or switch lanes |
| **Delivery rider** | Very common in town, instantly recognizable | Motorcycle with a box on the back. **Fictional brand only** — no Foodpanda or Grab logos. Use our own name and colors (e.g. a pink or green "Malolos Eats"-style box) |
| **Motorcycle taxi rider** (Angkas/JoyRide type) | Common, and it fits the town | Rider plus passenger, **fictional brand**, plain jacket color. Optional; lower priority than the delivery rider |
| **Sedan** | Ordinary private cars | Modest, older-model look, 2–3 colors. **No luxury cars** |
| **L300-style van** | Typical delivery and family van in Bulacan | Fictionalised name; white or silver |
| **Multicab** | Common small utility vehicle | Optional |

**Avoid in the town zones:** large SUVs (such as the Toyota Fortuner), luxury and sports cars, foreign-style vehicles, buses and trucks.

---

## Priority 3 — The flyover construction zone

The team plans to dress the flyover stretch as a construction site, so it is clear why the runner stays on the side road and never goes onto the flyover.

| Asset | Notes |
|---|---|
| **Construction barriers** | Long orange-and-white barriers and concrete blocks along the flyover side |
| **Construction signs** | "Road works ahead"-style signs (fictional agency, no real DPWH logo unless cleared) |
| **Scaffolding and covered pillars** | Visible on the flyover structure |
| **Parked construction equipment** | Backhoe or small roller, set back from the road (static decoration) |
| **Workers** | The existing animated maintenance workers can be reused here |
| **Dust or warning lights** | Optional, small and restrained for performance |

---

## Priority 4 — Malolos life and events (optional)

These would make the town feel alive. They are larger ideas; decide as a team whether they fit the schedule.

| Idea | What it is | How it could work in the game |
|---|---|---|
| **Pedestrians** | People crossing and walking on sidewalks | Sidewalk crowds as decoration; occasional crossing pedestrians at crosswalks as obstacles |
| **Singkaban Festival** | Bulacan's provincial festival of culture and the arts, held every September in Malolos, the provincial capital | A **special event version** of Paseo del Congreso: bamboo arches (*singkaban*), banderitas, street dancers and parade floats. Dancers and floats could be obstacles. A good fit for the capstone's goal of showing Malolos identity |
| **Street vendors** | Fishball carts, taho vendors, sari-sari stores | Carts as obstacles; stores as frontage |

---

## Summary checklist

- [ ] Tricycle — rebuild at real size, Style 03, 2–3 color variants, oncoming version
- [ ] Karatig — rebuild in Style 03 from photos, oncoming version
- [ ] Motorcycle with rider (2–3 variations)
- [ ] Delivery rider (fictional brand)
- [ ] Sedan (2–3 colors)
- [ ] L300-style van
- [ ] Motorcycle taxi rider (optional)
- [ ] Multicab (optional)
- [ ] Flyover construction set
- [ ] Pedestrians (optional)
- [ ] Singkaban Festival set (optional, team decision)
- [ ] Street vendor carts (optional)
- [ ] Saint Elizabeth church on Lucero St (seventh landmark — see the progress timeline)

When a new vehicle is ready, add it to the town vehicle set in `Assets/ZoneProfiles/ZoneProfile_OldTown.asset` (and `ZoneProfile_PaseoDelCongreso.asset`).
