# Claude handoff: curved world, LOD and fog preview

DON explicitly asked to save this work and tell Claude what changed. Read this before modifying the preview or PooledObject. Everything is saved locally, uncommitted. No push, scene save or APK build was performed.

## User decisions

- DON liked the globe-style horizon, then requested a gentler curve. Keep curvature **0.00085** (original trial 0.0015), strength 1 and flat radius 30 m.
- Keep a simple OFF switch and preserve original road layout, materials, movement, collisions and saves.
- DON reported floating scenery, a flat/curved reset at turns, cones disappearing too near the flyover and white fog silhouettes.
- Latest request: better distant LOD, eliminate floating-then-dropping at speed, push fog farther and reduce whiteness.

## Saved implementation

Latest follow-up: DON asked for MainMenu Play to enter the globe view. Preview registration now handles both additive sceneLoaded and activeSceneChanged, creates the temporary root explicitly in GamePlay, and finds existing hidden instances to avoid duplicates. Renderer/LOD replacement is scoped to GamePlay; the player and follow camera are resolved from that scene rather than Camera.main in MainMenu. Retained hide/show restores and reapplies the preview. OpeningCutscene.Active suppresses the bend/fog during the intro only. SceneLoader and MainMenuManager source remain unchanged. This is still an Editor-only preview, not an APK integration.

1. `Assets/MalolosRush/WorldBendPreview/WorldBendPreview.cs`: UNITY_EDITOR-only runtime trial. Menu **Malolos Rush > World Bend Preview > ON (Play Mode)** or **OFF — Original Flat View**. Temporary material copies; original renderer materials/bounds and LOD settings restore on OFF/disable/reload. No persistent effect component added to the scene. SessionState stores ON/OFF only for the current Editor session.
2. `WorldBend.hlsl`: world-XZ radial bend, independent of runner heading, so corner yaw no longer resets strength. Gentle bend is constant across turns. The deformation is visual only.
3. `WorldBendLit.shader` plus five copied URP passes: forward/GBuffer/shadow/depth/depth-normal agree. Long sparse surfaces receive adaptive hardware tessellation before bending (6 m XZ edge target, maximum factor 64), reducing mismatch between road triangles and props. Double-sided temporary copies plus a temporary dense floor beneath the map reduce see-through/gaps. **Requires desktop tessellation support; not a shipping Android solution.**
4. Latest LOD tuning is reversible inside the preview: earlier thresholds x0.6; cheapest final LOD retained toward 200 m at 60 degree vertical FOV with scale/LOD bias accounted for; crossfades enabled. No global quality settings changed. Construction TrafficCone original size 0.603 m, final cutoff 0.012: approximately 43.5 m at FOV 60 / bias 1. Keeping its low detail model farther away does not guarantee visibility through the curved crest or fog.
5. **Only existing gameplay source edited:** `Assets/MalolosRush/Scripts/PooledObject.cs`. Added a UNITY_EDITOR-only activation event and OnEnable invocation; preview subscribes and prepares that hierarchy immediately. Prior periodic discovery could leave newly instantiated pooled objects flat for up to one second before they visibly dropped into the bend. Pool sizes, planning, spawn timing and build behavior are unchanged. The event is absent from player builds and harmless without a subscriber.
6. Latest fog defaults **110–240 m**, previously 60–125 m. Blend original fog color 60% toward sky blue (0.64,0.76,0.88). Original enabled/mode/start/end/color restore after each camera and on OFF. Parameters are exposed on the temporary component.

## What passed / what is still pending

Latest live result after connection restoration: MainMenu preload owned one hidden preview in GamePlay; real Play-button handler reached active globe gameplay with strength 1 and one instance. Intro rendering was preserved; Seen flag and in-memory account guard restored. Root disable/re-enable reapplied the effect without duplicating it. Disposable cone activation had 0 unbent material slots immediately, final cutoff 0.002611066. Capture `docs/WorldBendPreview/menu-play-globe.png`. Latest code is compiled in Unity. Full fast-approach distance/visual LOD/OFF comparisons remain pending; earlier revoked-connection notes below are historical limitations, not the current connectivity state.

Earlier live Unity checks: shader variants compiled, straight and three corner camera angles rendered with constant strength 1, OFF restored zero remaining bent material slots and removed temporary ground, collider count unchanged, original fog restoration passed. Captures and detailed notes live in `docs/WorldBendPreview/`.

**The latest LOD/event/farther-fog changes have NOT passed live checks.** Unity MCP repeatedly returned `Connection revoked`, including retries after DON said the connection was ready. No alternative Editor-control route was used. Standalone Roslyn compilation of the two changed C# sources against installed Unity assemblies/current Assembly-CSharp passed (`docs/WorldBendPreview/compile_preview.py`). The normal generated csproj build lacked project.assets.json; no package restore performed. Do not confuse offline compilation with live testing.

Next: restore Unity MCP approval, inspect current Play state safely, test cones at multiple distances, instantiate/reuse an obstacle and verify bend material before its first rendered frame, watch a fast approach and corner, verify new fog appearance, then exercise OFF/ON and verify exact LOD/fog/material restoration. Investigate any remaining object/LOD position mismatch rather than assuming all floating artifacts are solved. Record actual observations. GPU cost/full-lap/boost/intro/showcase/Android checks remain pending. Shared performance history is `PERFORMANCE_DEBUGGING_HISTORY.md`; this is not a fix for PERF-001.

## Preservation and rollback

- Both original scenes and CameraFollow, PlayerController and RoadSpawner were SHA256-identical at the last completed check. No cutscene, character, movement or route source changed in this feature. Preserve all unrelated dirty work and DON's hand edits.
- `docs/WorldBendPreview/before/`: pre-preview scene/script copies and hashes. Never restore them over later unrelated changes.
- `before-consistency-fix/`: earlier preview controller/bend source.
- `before-lod-fog-fix/`: exact PooledObject.cs and preview controller before latest changes (stored as .txt).
- To disable visually: use OFF. To remove: exit Play after OFF, remove only the WorldBendPreview asset folder and associated meta files. Optional exact source cleanup removes only PooledObject's added UNITY_EDITOR event/OnEnable block; compare its backup first. No git reset/revert of the whole workspace.
- A source checkpoint ZIP with SHA256 manifest is saved under `docs/WorldBendPreview/checkpoints/`. It preserves current feature code and handoff, not the whole Unity project or user save data.

Claude was not available as an identifiable Codex chat to message directly. This handoff is linked at the top of CLAUDE.md and NEXT_SESSION.md so the shared Claude Code session can discover it.
