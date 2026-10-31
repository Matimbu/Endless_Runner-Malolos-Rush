# Jobili flyover corner v01 — 29 October 2026

DON requested a fictional **Jobili** restaurant at the red-outlined lot in his Unity screenshot, using two supplied Jollibee Street Views. The real signage is replaced with the requested name and an original chick-chef badge.

The two-story taupe restaurant has red facade fins, a broad white flat roof, wraparound dark glazing, raised cream lettering, entrance steps, a canopy, planting, yellow bollards, parking lines, a service-lane exit canopy, and a double-sided 24-hour drive-thru pylon. The south side faces the side street.

## Source and outputs

- Editable Blender source: `Jobili_Flyover_v01.blend` beside this README.
- Reproducible builder: `build_jobili.py`. Run from the repository with Blender 5.1: `blender.exe -b --python Tools/ArtBuilders/Jobili_v01_codex_version/build_jobili.py`.
- Unity assets: `Assets/MalolosRush/Art/Buildings/Rebranded/Jobili_Flyover_v01/`.
- Prefab: `Prefabs/Jobili_Flyover_v01.prefab`.
- One shared opaque URP/Lit material and a 128 × 8 palette; no runtime font dependency.
- Triangles: LOD0 **16,018**, LOD1 **7,504**, LOD2 **3,206**. Each LOD has one renderer/submesh/material. Blender vertex counts are in `geometry_counts.json`; Unity splits vertices at UV/normal boundaries.

## Installed scene

`Assets/Scenes/GamePlay.unity`, `_Environment/Jobili_Flyover_v01`, latest saved editor position approximately **(24.16, 0, 589.1)**, yaw **270°**, unit scale. The object was being moved closer to the road in the live editor after installation; the current placement was preserved and saved. Always prefer the live scene over these coordinates. The installer retains its initial default x29.5 and refuses to replace an existing installation. This is scenery outside the runner lanes, without a new gameplay obstacle collider or script.

Only the marked active `Shop_BotikaNiAlingNena` placeholder at (26.2, 0, 588.8) was switched off. It remains in the scene for recovery. The inactive old-route pharmacy elsewhere is untouched.

Jobili is outside the disposable `RoadKit_Shops` holder. Existing `ShopRowPlacer` blocker logic sees scenery outside Roads and avoids occupied ground. No route/shop/ground rebuild was run or changed.

The install menu is `Tools > Malolos Rush > Jobili > Install Flyover Restaurant`; it refuses to replace an existing installation. Preserve hand edits rather than rerunning installation. `Capture Installed Restaurant` creates temporary cameras, forces LOD0 for the image, and restores automatic LOD and lighting afterward. Captures temporarily suppress lights in other loaded scenes to use GamePlay lighting only.

Before-install disk and live scene snapshots: `_Backups/Jobili_Flyover_v01_20261029/`. The `.blend1` retains the previous model revision.

## Verification

Unity imported all three FBXs, the editor tool compiled, and both road-level and elevated captures were inspected. The initial inspection caught the glazed side facing the neighbor; the final geometry faces the side street. Final captures: `docs/images/Jobili_Flyover_v01/`.

Compared the saved scene to its live pre-install snapshot by serialized object ID: **13,192 → 13,194 blocks**, **2 added**, **0 removed**, **2 existing changed** (the marked placeholder's active flag and `_Environment`'s child list). No existing transforms or road geometry changed. No device performance claim, APK build, commit or push.
