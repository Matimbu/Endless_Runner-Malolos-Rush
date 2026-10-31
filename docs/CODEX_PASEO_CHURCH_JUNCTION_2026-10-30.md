# Paseo church fence and side-road openings — 30 October 2026

Completed in the active `Assets/Scenes/GamePlay.unity` after DON resumed this task. Earlier experimental work was in test-scene copies; do not substitute those for the current main scene.

- `Paseo_CornerChurch`: building root position/rotation preserved. Only disconnected low fence/gate components are aligned to the main-road sidewalk edge (z636.25) and side-road boundary (x-370.55), across all three mesh LODs. Connected-component selection keeps palms, flowers, signage and church body intact.
- At x-362.03, both side-road entrances are open. The marked raised sidewalk/verge geometry is clipped from local mesh copies; original source assets remain unchanged.
- `_Environment/Paseo_Church_OpenJunction_v01`: two flat asphalt connections spanning the removed strips. Surface material/UVs match the adjacent clean road palette. Ground collision checked: road colliders remain flat, with no raised sidewalk collider across these openings.
- Assets: `Assets/MalolosRush/Art/RoadKit/PaseoChurchJunction_v01/`.
- Editor utility: `Assets/MalolosRush/Editor/PaseoChurchJunctionFix.cs`.
- Timestamped pre-edit scene copies: `_Backups/PaseoChurchJunction/`.
- Final inspected capture: `docs/images/PaseoChurchJunction/Finished.png`.

The builder compiles, and the final scene is saved. No route logic, automatic turns, route-length constants, neighboring buildings or Cathedral placement were changed. No full route/ground rebuild, build, commit or push. The capture is an Editor visual check, not a full gameplay lap test.
