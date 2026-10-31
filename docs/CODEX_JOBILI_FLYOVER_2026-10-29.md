# Jobili at the flyover — installed 29 October 2026

DON's red-outlined corner lot is now an original **Jobili** restaurant based on his two supplied Street Views. Model: taupe two-story shell, white overhanging flat roof, red vertical fins, wraparound glazing on the road and south side-street faces, cream Jobili lettering, original chick-chef badge, double-sided drive-thru / 24 sign, steps, small forecourt and planters.

- Saved scene: `Assets/Scenes/GamePlay.unity`.
- Scene object: `_Environment/Jobili_Flyover_v01`, latest saved position approximately `(24.16, 0, 589.1)`, yaw `270`, unit scale. Live placement was being adjusted closer to the road after the initial install; the current placement was preserved and saved. Prefer the live scene over these coordinates.
- Prefab: `Assets/MalolosRush/Art/Buildings/Rebranded/Jobili_Flyover_v01/Prefabs/Jobili_Flyover_v01.prefab`.
- Source/README: `Tools/ArtBuilders/Jobili_v01_codex_version/` (kept within the authorized workspace).
- Installation/capture editor tool: `Assets/MalolosRush/Editor/JobiliFlyoverBuilder.cs`.
- Before-install disk/live backups: `_Backups/Jobili_Flyover_v01_20261029/`.
- Captures: `docs/images/Jobili_Flyover_v01/Jobili_from_road.png` and `Jobili_context.png`.

The active pharmacy placeholder at `(26.2, 0, 588.8)` is preserved **inactive**. Do not reactivate it over Jobili. Other pharmacy instances are untouched. Jobili lives outside the generated `RoadKit_Shops` holder, so existing shop-row blockers can preserve its lot.

Each LOD is one renderer/submesh with a shared opaque palette material. Triangle counts: **16,018 / 7,504 / 3,206**. All LOD pivots align. No runtime code/font dependency or gameplay obstacle was introduced.

Unity compilation/import and visual road/elevated checks completed. The final saved scene differs from its live pre-install snapshot by 2 added serialized blocks, no removed blocks, and only 2 modified original blocks: the placeholder active flag and the environment child list. Road layouts, neighboring buildings, gameplay and menu work remain untouched. No rebuild, APK, commit or push.
