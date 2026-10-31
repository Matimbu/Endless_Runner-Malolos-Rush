# World Bend, phase 1 (29 Oct 2026, Claude Code)

DON decided the curved-world look ships. Codex's `WorldBendPreview/` is Editor-only and uses tessellation, so it cannot ship on Android. Phase 1 adds a phone-safe copy beside it. Nothing in a scene or on an existing material was changed. Nothing is committed.

## Added (all under `Assets/MalolosRush/WorldBend/`)
- `BentLit.shader` ("MalolosRush/BentLit"): the URP Lit shader with the bend in the vertex stage, in the forward, shadow, depth, depth-normals and GBuffer passes. No hull/domain, no tessellation. Compiles with 0 messages, 9 passes, supported.
- `*Pass.hlsl` and `WorldBend.hlsl`: copies of Codex's pass files with the tessellation block removed. The bend math is unchanged: `ws.y -= (max(0, dist - flat))^2 * curvature * strength`.
- `WorldBendController.cs`: runtime (not Editor-only) driver. Sets `_MRBendSettings` / `_MRBendOrigin` and the 110-240 m fog for the gameplay camera only (curvature 0.00085, flat 30 m, as approved). `UserEnabled` (PlayerPrefs `MR_WorldBend`, default on) is for a future Settings switch. Not added to any scene yet.
- `TestMaterials/`: three bent copies (`Bent_M_DustyRoad`, `Bent_Robinzons_FaustaBranch`, `Bent_PowerUp_CoinMagnet Color`). Originals untouched.

## Not done yet
- Subdivide long flat meshes (roads, ground, walls) on the visual mesh only; a vertex bend cuts straight across the curve otherwise.
- Swap the ~489 URP Lit materials (with backup) and handle non-Lit shaders (particles, TMP).
- Widen renderer bounds, retune LOD and fog on a phone.
- Android build and a real-device frame-rate check. Settings switch for weak phones.
- Do not run Codex's preview and `WorldBendController` together: both set the same globals.
- Live Play test of the new shader has not been done (Unity MCP only compiled it).
