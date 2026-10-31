# World Bend preview — 29 October 2026

Requested by DON after the curved-horizon comparison. This is a reversible Unity Editor trial, excluded from player builds by UNITY_EDITOR. Original scenes and material assets are preserved. The later LOD/pop-in follow-up adds one optional Editor-only event to PooledObject.cs (backed up separately); gameplay spawn logic is unchanged. No commit or APK build.

## Try / revert

- Open GamePlay and press Play. Preview is requested by default for this Editor session.
- Menu: **Malolos Rush > World Bend Preview > OFF — Original Flat View** restores original renderer materials/bounds immediately and clears shader globals.
- **ON (Play Mode)** enables again. Exit Play to discard runtime changes. The ON/OFF choice persists for this Editor session only.
- Temporary `World Bend Preview — temporary` object exposes strength, flat distance and curvature in Inspector.
- Complete removal: disable, exit Play, remove only `Assets/MalolosRush/WorldBendPreview` and its generated meta files. No backup restoration is necessary because originals are unchanged.
- After the LOD follow-up, PooledObject.cs also contains a harmless Editor-only event with no subscriber after removal. Remove its UNITY_EDITOR event/OnEnable block for an exact source rollback; `before-lod-fog-fix/PooledObject.cs.txt` preserves its pre-change contents. Do not overwrite subsequent user changes.

## Implementation

DON requested a gentler curve after seeing the first preview. Default curvature reduced from 0.0015 to 0.00085 (about 43% less displacement at the same distance). Current capture: `gentle-preview.png`.

Separate shader fork from installed URP Lit (17.3.0), with deformation in forward, GBuffer, shadow, depth and depth-normal vertex passes. Uses 527 temporary material copies in the checked run, about 8,000 renderers including inactive pools. Skips Canvas descendants and unsupported shaders. No transforms, meshes, physics, input, camera settings, save data or spawn timing changes. Bounds are temporarily expanded and restored. New renderers are picked up by a once-per-second Editor trial scan; this allocation-heavy discovery is not a shipping performance solution.

Current consistency revision: the flat area is a fixed 30 m radius. Circular world-XZ distance replaces forward distance, so rotating through corners does not change the shape. Removed the corner/camera suppression, speed-dependent flat distance and capped far drop that changed the shape. Only the main game camera receives the effect. A dense 1,200 m temporary ground layer at y=-1.5 seals under-map gaps from huge sparse ground boxes; it has no collider. Temporary material copies use double-sided rendering to avoid disappearing facade backs. Lighting normals and unsupported text/particle/unlit shaders retain their original behavior; large low-poly meshes can still show angular bends. These are preview limitations.

Consistency checks: straight and authored first-jog viewpoints before/mid/after camera yaw captured as `consistent-straight.png` and `consistent-turn-0/1/2.png`. All three yaw views kept strength 1. These are paused render checks, not a full live route traversal. OFF removed every preview material slot and the support layer; collider count stayed unchanged. ON restored one preview instance. Shader messages contained no errors. Both scene files and the three backed-up gameplay scripts remained byte-identical. The temporary camera/player poses used for captures were restored. Previous preview code is backed up in `before-consistency-fix/`.

## Validation

### MainMenu Play integration — live connection restored

DON requested that the main menu Play flow start globe gameplay. The preview now handles additive sceneLoaded using the explicit scene argument and activeSceneChanged for retained gameplay. Temporary root is moved into GamePlay before its component is added. Inactive instances are reused. Material/LOD scans and player/follow-camera selection are scoped to the gameplay scene. Intro shots retain original rendering while OpeningCutscene.Active. SceneLoader and MainMenuManager were not edited.

Live check passed: started in MainMenu; city preloaded with one hidden preview root in GamePlay; invoked MainMenuManager.OnPlayButtonPressed (temporary in-memory EntryChosen guard restored immediately, no account change); after intro/transition the automatic check paused gameplay with preview active=True, strength=1, instances=1. Intro Seen flag restored to its pre-test value. Retained root disable/enable reused the same instance and reapplied materials. Fresh disposable construction cone received bend materials immediately (0 original Lit slots before any frame); final LOD cutoff 0.002611066. Test cone removed. Capture `menu-play-globe.png`. This validates menu entry/reactivation and immediate material preparation, not the whole fast run/full lap/Android case. Left paused in gameplay for DON.

### LOD / first-frame material / fog follow-up

DON requested earlier cone visibility, less drop-in at speed and farther/lighter fog. Source inspection: construction TrafficCone has size 0.603 m and LOD thresholds 0.25/0.08/0.012; at 60 degree vertical FOV and LOD bias 1, final culling is about 43.5 m. Preview now keeps the cheap last LOD to approximately 200 m (screen-relative calculation accounts for world scale and current LOD bias), reduces earlier thresholds to 60%, and enables 18% transition crossfades. Existing LOD arrays/mode/animate values are cached/restored by OFF. No authored LOD transforms, scene files, prefab assets or global quality settings changed. Visibility can still be limited by the curved crest, camera and fog.

PooledObject now exposes an Editor-only activation event, invoked synchronously on creation/re-enable. Preview prepares the activated hierarchy's materials and LODs immediately. Previously a fresh pooled renderer could wait up to one second for the periodic scan and visibly sink from flat to curved position. Full-scene polling is not increased. Backup of the original source and preview controller: `before-lod-fog-fix/`.

Fog defaults now 110–240 m rather than 60–125 m; its color blends 60% toward muted sky blue (0.64, 0.76, 0.88), with original color cached/restored alongside the original enabled/mode/ranges. Sliders are exposed on the temporary preview component.

**Validation limitation:** Unity MCP returned “Connection revoked” before live inspection. No alternative Editor-control mechanism was used. Standalone compilation of both changed C# files against the installed Unity assemblies and current gameplay assembly passed via `compile_preview.py` (Roslyn, UNITY_EDITOR defined). Standard dotnet build could not run because the generated project lacks project.assets.json; no package restore was attempted. These changes have NOT been visually or performance validated in the live Editor. Reconnect via Project Settings > AI > Unity MCP to finish the distance/fast-approach/OFF checks. Do not represent these offline compile checks as live gameplay results.

### Attachment/alignment follow-up

DON supplied a portrait screenshot showing separated distant streetlight heads/scenery. Ground filler alone did not resolve surface interpolation. The copied Lit passes now use desktop hardware tessellation before the common bend (adaptive edge factors target 6 m XZ edges, capped at 64). Matching shared-edge factors and the same interpolation in forward/GBuffer/depth/depth-normal/shadow passes allow sparse roads and ground to follow the same deformation as props. Shader target is 4.6 in these passes; startup explicitly checks `SystemInfo.supportsTessellationShaders`. **This implementation is a desktop Editor experiment, not an Android implementation or a performance-approved shipping solution.** GPU cost has not been profiled.

Added temporary per-game-camera linear horizon haze, 60–125 m, using the existing fog color. This also blends the tops of distant structures whose bases are naturally occluded behind the crest. Original fog enabled/mode/start/end values restore after each render and on OFF. Same paused stretch near z388 captured as `attached-environment.png`; checked shader variants report no errors. Explicit fog restoration check passed. OFF again left 0 bent material slots and no support floor. Original scene and mesh assets, collider geometry and gameplay source remain untouched. Full live lap/mobile testing remains pending; do not claim every distant structure has been individually validated.

- C# compiled; checked shader variants reported no errors after fixing the depth pass attribute name.
- Active GamePlay capture at strength 1 saved as `curved-preview.png`.
- ON/OFF/ON exercised: OFF left **0** bent material slots and global strength **0**.
- SHA256 comparison against `before/sha256.json`: GamePlay, MainMenu, CameraFollow, PlayerController and RoadSpawner unchanged.
- A pre-existing RelicSetHUD.Refresh index error surfaced during Play recompilation; this feature does not edit that code.
- Full lap, actual corner transitions, boosts, intro/showcase coverage, Android performance and obstacle fairness still require gameplay testing. Do not describe those as passed.

`before/` contains exact pre-preview copies of both scene files and the three relevant scripts; do not restore these over later concurrent work. Shader generator touches only the new preview shader/include files, and preserves existing backup files.
