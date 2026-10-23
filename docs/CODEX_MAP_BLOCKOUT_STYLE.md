# Map blockout style (for Codex and other sessions)

How to build a street zone the way the School Rd zone was built (21 Oct 2026). DON approved this look for map buildings:
simple coloured boxes, readable from the runner camera, matched to his Street Views. Reference code:
`Assets/MalolosRush/Editor/SchoolRdDresser.cs` (menu **Tools > Malolos Rush > Dress School Rd**).

## 1. Rules that come first

1. **Only what the runner sees.** Build the frontage strip and nothing behind it: about 25 m deep from the road edge.
   No track ovals, back buildings or interiors (DON, 21 Oct). Trees fill gaps; "if it doesn't look clean, put trees".
2. **Match DON's Street Views.** Layout, wall colours, gates, signs and the side the poles are on all come from his photos.
   His red marks are the spec. Busy and colourful, never slum-like.
3. **Fictional names** for real places (Marcelo H. del Pilar NHS → *Marcelino del Prado National High School*,
   Bulacan Sports Complex → *Bulakenyo Sports Complex*, Holy Infant → *Holy Child School*).
4. **One dresser per zone**, one holder (`Zone_<Name>`) at the scene root. Build Route must not touch it, so DON's hand
   edits survive route rebuilds. Only the zone's own menu item rebuilds it (and that wipes hand edits in that holder).
5. Never run Fill Ground. Never move the Cathedral. Read `docs/MAP_SESSION.md` for the rest.

## 2. Coordinates

- Game frame: **+Z north, −X west**. Road positions come only from `MalolosRoute.cs` (`Corners[]`, `SchoolZ`, leg indices).
  Never hard-code a road position; derive it (e.g. `Corners[SchoolRdLeg].p.x`).
- **Front line** (walls, gates, house fronts): **9.5 m** off the road centre line (`WallOff`). The road + sidewalk ends at ~9 m.
- Lanes are 2.7 m; the middle lane is on the centre line.
- Leave ~10 m clear after a corner before the first building, and put something small (a house) before a big landmark,
  so a turn doesn't open straight onto it.
- **Other side of the road:** build it with the same helpers as if it were the right side, with x mirrored by
  `B(x) = 2*Cx - x`, then parent the group under a pivot at `(Cx, 0, roadZ)` and turn the pivot 180° (see `LeftSide()`).
  Text stays readable; never use negative scale.

## 3. Building pieces (all primitives, no colliders)

| Piece | Spec |
|---|---|
| Wall | 2.0–2.2 m high, 0.25 m thick, on the front line |
| Grille on wall | rail at wall top + 0.7 m, bars 0.05 m every 0.45 m |
| Sports-complex wall | white 1.6 m, blue 0.5 m base band, posts every 4 m |
| Gate | 6–8 m wide, 2 m high, 0.15 m thick, its own colour |
| House | `House(x0, x1, depth, height, wall, roof, window, back)`: box + two 18° roof slabs (ridge along the road) + 1.4×1.3 m windows every 3.2 m on two floors |
| Storey heights | 1 storey 3.2 m, 2 storeys 5.8–7 m; frontages 8–12 m, 0.6 m apart |
| Arch gate | two 1.2 m posts 5.2 m high, 8.4 m beam with the name (`TextMesh`, LegacyRuntime font) |
| Canopy / sari-sari | 0.12–0.15 m slab at 2.4–2.6 m, out over the sidewalk |
| Side-street mouth | 8 m gap in the row + concrete ground strip |
| Trees | `Backdrop_TreeClump_Mango` prefab, every 16–18 m along the wall, a few behind |
| Big acacia (iconic) | `Acacia(g, pos, scale)`: 0.9 m trunk 6 m high, flat canopy blobs 14×4.5×12 m (M_SR_LeafDark/LeafMid); DON wants these big-leaf trees for colour |
| Tricycles | `Tricycle_Green_SideDoor_Mobile` prefab; 3–4 max (DON: few tricycles) |

Primitives: delete the collider, set `isStatic = true`, parent under the zone group.

## 4. Materials

URP/Lit, smoothness 0.1, plain colour, one asset per colour in `Assets/MalolosRush/Art/RoadKit/SchoolRd/`
(`Mat(name, colour)` creates it once, then reuses it). Reuse these names before making new ones:

| Material | RGB | Use |
|---|---|---|
| M_SR_WallGreen | .13 .33 .24 | chipped school wall |
| M_SR_White | .96 .96 .94 | walls, grilles, arches |
| M_SR_WallBlue | .12 .25 .70 | wall base band |
| M_SR_Navy | .16 .15 .35 | gates, roof bands |
| M_SR_Cream / M_SR_Yellow | .95 .90 .72 / .93 .80 .45 | school blocks |
| M_SR_RoofGreen / RoofRed / RoofBlue | .30 .55 .42 / .70 .25 .20 / .20 .35 .70 | roofs |
| M_SR_HousePeach / Mint / Sky / Lilac | pastel | house walls, cycle them |
| M_SR_Window | .16 .18 .20 | windows |
| M_SR_Canopy | .35 .55 .40 | canopies, sari-sari |
| M_SR_BarrierYellow | .95 .78 .20 | jersey barriers |

## 5. Obstacles inside a zone

A static obstacle the runner must dodge (e.g. `MiddleBarriers()`): a group tagged **Obstacle** on layer **Obstacle**
with **one BoxCollider** over the whole row (non-trigger), like `GamePrefabs/Obs_*_Game`. Keep coins out of it
(check triggers in its bounds after Setup Pickups).

## 6. Workflow

1. Save the scene. Back up the scene and the dresser to `_Backups/<date>_<what>/`.
2. Edit the dresser, `AssetDatabase.Refresh()`, then **check the console for compile errors before running the menu**:
   a broken editor script disables every Malolos tool for the other sessions.
3. Run the zone's menu item, save.
4. List any `Backdrop` objects the new pieces overlap; ask DON before moving or deleting them.
5. One runner-height capture (camera ~3.5 m up, on the road, looking along it) to `Logs/`, shown to DON.
