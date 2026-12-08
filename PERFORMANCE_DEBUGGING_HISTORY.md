# Malolos Rush — shared performance debugging history

## 29 October — World Bend prototype LOD and spawn material follow-up (offline only)

DON requested farther cone visibility and reported props dropping into place at speed. The Editor-only bend preview previously discovered new renderers once per second, allowing new pooled instances to render briefly with their original flat material. Added an optional UNITY_EDITOR activation event to PooledObject; the preview subscribes to prepare only that hierarchy synchronously. Spawn planning, pool sizes and update budgets are unchanged; global polling frequency is not increased. Preview also extends LOD visibility and crossfades and pushes fog farther. These changes may increase rendering cost; **no live timings or performance improvement are claimed**. Unity MCP connection was revoked, so validation was limited to a standalone successful C# compile. See `docs/WorldBendPreview/README.md` for scope, backup paths and pending live checks. This is not a fix for PERF-001.

Last updated: **27 October 2026 (Asia/Manila)**. Project: `C:/Users/DON/Endless_Runner`. Audience: DON, Codex, Claude Code, and future AI/developer sessions.

**Current status: investigated and partially reproduced; no performance fix installed.** DON requested this history before any fix. This document records evidence and lessons; it does not authorize an implementation. Read it before changing loading, spawning, scene ownership, run resets, or performance settings.

## Issue PERF-001 — multi-second freezes in Unity

DON reports random freezes while objects spawn, when entering gameplay from MainMenu, and when returning to MainMenu. Clarification: this occurs in Unity's Game view, about three seconds or more, sometimes worse after a longer run. Android behavior has not been established.

Desired result: load/initialize the environment ahead of time, keep the city ready between runs, and reset run state safely so Play is smooth. Preserve the map, skins, educational progress, economy, settings, and saves.

### Culprit we actually measured

A fresh detailed Editor capture reproduced a **2,762.54 ms frame after returning to MainMenu**. The nested call path was:

```text
EditorLoop
  Application.Tick / Application.UpdateScene / UpdateScene
    GUIView.RepaintAll.PlayerLoopController
      SceneView.Paint                         2758.54 ms
        SceneView.Repaint / GUIUtility.ProcessEvent
          UIElementsUtility.DoDispatch / SceneView.Render
            UIR.DrawChain / IMGUIContainer
              EditorResources.Load            2754.79 ms
                AssetDatabase.GetGUIDFromAssetPathV2
                  Loading.LockPersistentManager 2677.75 ms
```

The menu was preloading GamePlay again at that time. **Confirmed:** the reproduced large stall was an Editor Scene-view repaint waiting on an asset-manager lock. **Supported hypothesis:** the background gameplay load contended with Editor resource loading. A controlled preload-disabled comparison is still required to establish that causal relationship fully.

Do not report this as a 2.76-second `RoadSpawner.Update`, a proven asset leak, a proven Android problem, or the explanation for every random gameplay hitch. An earlier capture recorded a 2,542.43 ms menu-return frame without Editor detail; do not assign the later call stack to that earlier frame.

### Other measured contributors

| Capture and event | Measured cost | What it establishes |
| --- | --- | --- |
| Capture02, first Play | 1464.99 ms frame; 1180.98 ms `Application.LoadLevelAsync Integrate` | Activation remains expensive despite preloading |
| Same first Play frame | `CompleteAwakeSequence` 466.44 ms; static batching 189.59 ms; `GC.Collect` 485.82 ms; collision-mesh baking present | Initialization, batching and collection contribute; timings are nested |
| Capture02, second Play | 1278.89 ms frame; static batching 200.82 ms; `GC.Collect` 492.21 ms | Re-entering still repeats substantial work |
| Capture02, menu after short run | 566.77 ms transition frame; `GC.Collect` 455.03 ms; unload 47.97 ms | Real game-side transition costs exist separately from the larger Editor-only stall |
| Capture02, menu after extended session | 632.39 ms transition frame; `GC.Collect` 455.66 ms; unload 46.45 ms | Same caveat; does not prove scaling with run duration |
| Capture02, gameplay font preparation | 210.90 ms frame; TMP parsing 192.40 ms; font/OpenType work 150.46 ms nested within it | First text/font use is another measured spike source |
| Capture02, spawning/render spike | `RoadSpawner.Update` 17.77 ms, `Instantiate` 17.57 ms in a slow frame with rendering work | Instantiation has a measured cost, but no three-second spawn function was captured |
| Capture03_Editor, menu transition | 582.66 ms frame; `GC.Collect` 447.21 ms | Separate from its later 2762.54 ms Scene-view wait |

**Never add nested sample times together.** These are Editor diagnostic measurements, not mobile frame-time promises. Typical captured medians were around 17 ms; rare stalls are the issue.

### Confirmed code and scene facts at this checkpoint

- `Assets/MalolosRush/Scripts/SceneLoader.cs`: background load uses `LoadSceneAsync(..., Single)` with `allowSceneActivation=false`. Startup hides its overlay at 0.9, before scene activation. Play activates it later. Returning/retrying replaces the scene, destroying the city and scene-owned pools. A loading overlay masks work; it does not remove it.
- `RoadSpawner.cs`: pools instantiate on an empty queue; `Start` has no pool warm-up. `Update` drains eligible planning/spawn/coin queues without an explicit per-frame work budget. This is a candidate for targeted preparation/budgeting, not proof that it caused every freeze.
- `PowerUpPickup.Awake`: synchronous themed `Resources.Load` plus visual instantiation on each new instance. Reusing a pooled instance avoids repeating Awake; pool misses still construct visuals.
- `SingkabanParade.Begin`: constructs dancers, props, arms/arches and particles when the effect is absent; immediate stop destroys it. Cold use/recreation need separate measurement.
- Fresh-run state often relies on Awake/Start in GameManager, PlayerController and LandmarkZoneManager. `RelicRunProgress.ResetForNewRun` exists, but is only one part of a complete run reset. Reactivating objects does not rerun Awake/Start.
- The inspected GamePlay scene had 12,420 authored objects and 7,988 renderers, including editor previews. `_Environment` alone contained 10,419 objects, including moving vehicles, coins, relics, route/zone triggers and other scripts. It is not purely immutable scenery. These are authoring counts, not runtime draw calls.
- The saved scene had `LandmarkZoneManager.debugStartAtZone = 7`. Tests preserved it; do not mistake those captures for a normal start/full-route run. Some old source comments describe additive transitions or older city counts; executable code and fresh measurements take precedence.

### What the longer test did NOT establish

Capture02 waited 120 seconds in gameplay, but distance stopped at 4353 m after starting near 3109 m. The reason was not instrumented. Invincibility was set on player creation, while power-up lifecycle can change that flag later. This was an extended session, not 120 seconds of proven continuous movement or a full-lap regression.

Its last sampled spawner state was 24 live objects and 29 inactive pooled objects across 17 queues, with no sampled null/inactive entries in the active list. No unbounded pool leak was demonstrated. Profiler/tooling memory is included in Editor process counts. The user's worsening-after-long-runs symptom remains open for controlled reproduction.

## Investigation history and corrections

| Step | Action / finding | Outcome and lesson |
| --- | --- | --- |
| Initial code analysis | Located Single-mode reloads, no warm-up, resource loads and runtime effect creation | Candidate causes only; no performance code changes |
| v01 evidence search | Found old `Logs/menu_load_test.txt`, `game_to_menu_test.txt`, `flow_timing_test.txt` after an earlier search missed them | Corrected the earlier “no timing reports found” conclusion; these reports lack reliable device/build identity |
| Historical reports | Play peak 1534 ms; menu peak 2629 ms; older flow test also had transition spikes | Context only; not a controlled baseline for today's source |
| Exploratory capture | CPU module was disabled, so no usable CPU frame baseline was recorded | Aborted, restored saves, corrected recorder setup; do not cite as a successful CPU test |
| Capture02 | CPU profiling enabled, deep profiling off; short run and extended session | Measured activation/GC/font/spawn costs and 2542.43 ms Editor-loop peak; continuous-run limitation above |
| Capture03_Editor | Short repeat with Editor profiling enabled | Located the 2762.54 ms Scene-view/asset-lock stall; settings differ, so this is not a strict numerical A/B with Capture02 |
| Cleanup | Removed temporary Editor probe and meta; restored prefs/database/profiler and original clean GamePlay scene | 36 prefs restored with zero mismatches; preference snapshots agree; database SHA256 matches original; ten snapshotted gameplay scripts unchanged |

## Evidence locations and measurement limits

Portable project evidence: [docs/Performance_Debugging/2026-10-27_v02](docs/Performance_Debugging/2026-10-27_v02/). Each corrected capture includes `summary.txt`, `spikes.txt`, `inventory.txt`, `frames.csv`, and `restoration.txt`. `final_cleanup.txt` records preservation checks. Historical timing reports are in `Historical/`. Private save backups are deliberately not copied into the shared evidence folder.

Full original investigation/source snapshots and local save backups remain at:

- `C:/Users/DON/Blender Projects/ChatGPT/Performance_Investigation_v01_codex_version/`
- `C:/Users/DON/Blender Projects/ChatGPT/Performance_Investigation_v02_codex_version/`

The probe sampled main-thread profiler data, not GPU timing or an exhaustive call tree; slow-frame logs include samples above 5 ms and at most eight recent frames per editor update. Early startup data can include play-entry boundaries. Inventories ran every three seconds; one measured probe update cost 48.45 ms. Treat that as instrumentation overhead. Spawn randomness was not fixed. Editor domain reload/tool reconnection was separately slow and must not be counted as an in-game transition. No deliberate MCP commands/screenshots were issued inside the corrected capture windows. Captures reported zero game errors.

## Next debugging steps before choosing a fix

1. Repeat the same menu loop with background preload disabled temporarily; restore the setting afterward. Test whether the Editor asset-lock stall disappears.
2. Repeat with only Game view visible to isolate Scene-view repaint overhead. Changing the Editor view is a diagnostic experiment, not a proven game fix.
3. Use a normal-start, continuously moving test and repeated laps. Record why progression stops, active power-ups/pause/game-over state, pool misses and per-prefab creation counts. Compare matched short/long runs rather than elapsed idle time.
4. Record allocations/GC, CPU/GPU and retained memory. Distinguish Editor tools/profiler overhead from gameplay. Profile Android separately if that platform is affected.
5. Compare the exact same scenarios after an authorized implementation; append results here, including regressions or failed hypotheses.

## Fix direction discussed — NOT installed or approved by this history

Measured repeated activation/batching/collection and the preload contention support evaluating a city that is initialized once and retained between runs. Candidate designs: retain initialized scenery and recreate a smaller run scene, or retain gameplay with an explicit complete reset. Measure memory and reference ownership before choosing. Merely switching to additive loading or retaining `_Environment` is insufficient.

A reset must cover: once-only run/ledger finalization; score/coins/revives/quiz/toast/HUD state; power-ups/parade/rider/skin parents; player movement/lane/path/jump/slide/stumble/input/animator; camera/audio/time scale; zone/lap/showcase/turn state; moving hand-placed traffic and consumed pickups; active objects/pool queues/planned rows and coins; per-run relic flags; and event/singleton ownership. Keep earned saves, currencies, owned/equipped outfits, milestones and settings. Do not reset relics on revive or lap changes.

Pool/visual/font preparation and bounded spawn work are separate candidates. Preserve warning distances, obstacle/coin clearance and authored patterns. Do not blindly warm every asset, disable GC, globally remove static batching, rebuild the route, or lower art quality based on these captures.

## How every AI/developer should maintain this history

Append a dated entry for each investigation or fix; preserve earlier measurements and explicitly mark superseded conclusions. Record the symptom, platform/Unity/build version, source checkpoint, reproduction steps, configuration (including debug start and profiler options), evidence path, confirmed cause versus hypothesis, exact changes/backups, validation, save restoration, remaining uncertainty, and next experiment. A suspected cause becomes a confirmed fix only after a matching before/after test. Keep failed experiments and corrections so future sessions do not repeat them.

Before editing, read project instructions and current session notes. Back up files; preserve DON's scene edits, protected art, progress and economy. Performance work is separate from PE_Lanyard_Cleanup_v20. No gameplay fix, scene save, art change, APK, Git commit/push, or message to another AI was performed for this documentation request.

## Entry 2026-10-27 (later) — Claude Code handoff to Codex (Codex was away: usage limits)

**What Claude Code did: read-only review only. No code, scene, save, prefs, profiler setting, commit or push was changed.** Files read: this history and `docs/NEXT_SESSION.md`, then `SceneLoader.cs` and `Debug/MenuLoadTest.cs`.

**Discrepancy found (this document is stale on one point):** the status line above says "no performance fix installed", but the working tree differs. `SceneLoader.cs` and `RoadSpawner.cs` were modified at 19:47 on 27 Oct, after this history was last saved at 19:31. Current `SceneLoader.cs` already implements a retained-city design:
- Gameplay is loaded with `LoadSceneAsync(..., Additive)` and allowed to fully activate (no `allowSceneActivation=false`).
- Scenes are hidden/shown by toggling root objects, not unloaded. Return-to-menu resets the run and does not reload the city.
- `PrepareRun(true)` calls `run.Reset()`, `RoadSpawner.WarmPools()`, `SingkabanParade.Prepare(...)`, and pre-populates dynamic TMP font atlases.
- New untracked `Scripts/RetainedRunState.cs`; `GameManager.LeaveRetainedRun`, `MainMenuManager.RefreshRetainedMenu` also exist. Untracked `Editor/CodexPerformanceProbe.cs` is present again (the history says the temporary probe was removed; confirm whether this is a new one).
- `SceneLoader.PreloadDisabled` still exists as a static flag.

**Consequences:**
1. Planned Experiment 1 (preload off vs on) was written for the old Single-mode preload and no longer tests the same code path. Do not run it as written.
2. The retained-city fix is **installed but has no before/after validation, and compile/Play status was not checked by Claude Code.** Per this document's own rule it is not a confirmed fix yet.
3. Reset coverage still needs checking against the list in "Fix direction discussed" (once-only ledger finalization, power-ups/parade, moving traffic, consumed pickups, pools, per-run relic flags, singleton/event ownership; keep saves/economy/settings).

**Suggested next steps (DON chose to wait for his go on which):** (a) confirm Unity compiles with zero errors; (b) back up PlayerPrefs/save database and the gameplay scripts, then repeat the Capture02/Capture03 menu→play→menu loops and compare against 1464.99 ms / 1278.89 ms (Play), ~566–632 ms (menu return, incl. `GC.Collect` ~450 ms) and the 2762.54 ms Editor stall; (c) restore saves and append results here; (d) note `debugStartAtZone = 7` if still saved in the scene.

**User preference:** DON asked that replies be in English from now on.

## Entry 2026-10-27 (evening) — Claude Code: post-fix evidence review (Pass01 / Pass02_NormalStart)

**Scope:** analysis of existing captures only. Claude Code did NOT launch a new Play-mode run, and changed no code, scene, saves or prefs. Evidence read: `C:/Users/DON/Blender Projects/ChatGPT/Performance_Fix_v01_codex_version/Checks/Pass01` (19:45) and `Pass02_NormalStart` (19:53), which were produced by `Assets/MalolosRush/Editor/CodexPerformanceProbe.cs` (Codex, against the retained-city loader). Unity console at 20:52 showed no compile errors; its only error was the unrelated Unity AI Assistant relay process exiting.

**Confirmed (the earlier "installed but unvalidated" note is superseded for logic, not for timing):**
- The retained-city fix compiles and passed every functional check in both passes (0 FAIL): same city and player instance across first Play, second Play and Retry; start distance, lane, score/coins, shield/ride/parade, quiz card, per-run relic flags, one camera, one EventSystem all reset; menu and city both retained; preparation does not start a run; saved ledger preserved.
- Saves/prefs restored by the probe: 36 prefs, 0 mismatches, save file restored, 0 game errors (both passes).
- Transition frames are now small. Pass02: Play from menu (`play_short_transition` / `play_long_transition`), Retry 24.99 ms, menu-after-short single frame 14.48 ms; Pass01: Play 34.71 / 41.56 ms. Compare the pre-fix 1464.99 ms / 1278.89 ms Play and ~566-632 ms menu-return frames. Long-run median 19.48 ms (Pass02) vs ~51 ms (Pass01; Pass01 predates the NormalStart config, so not a strict A/B).

**NOT fixed / new findings (Editor, nested times, do not add):**
1. **Startup (menu loading screen) now carries the whole city cost:** frames of 1603 ms, 1328 ms, **30,393 ms** (Pass02) and 7930 / 13,799 ms (Pass01). Expected to move here, but 30 s in the Editor is large; Android cost unknown.
2. **Pass02 `short_run` 8,885.77 ms frame at 52.6 s (just after first Play):** `Application.LoadLevelAsync Integrate` 7,831 ms containing `StaticBatching.Combine` 5,624 ms (via `BuildPipelineInterfaces.OnSceneProcess`), `CompleteAwakeSequence` 2,164 ms, `Physics.BakePhysXCollisionMeshData` ~1.1 s total, `MergePrefabs` 752 ms. A scene is still being integrated at first Play. Which scene, and why not during startup, is UNEXPLAINED (possibly a second scene load, or a deferred activation). Next experiment: log `SceneManager.sceneLoaded`/`sceneCount` with timestamps around Play.
3. **Pass02 `retry_run` 10,045 ms frame at 209 s (just after Retry):** `Canvas.SendWillRenderCanvases` -> `TMP Parse Text` -> `TMP.TryAddCharacter` 8,757 ms -> `FontEngine.GetOpenTypeFontFeatures` 8,645 ms (`Get_GPOS_Table` 4,439 ms). So a TMP font still builds OpenType tables on first use after Retry. `SceneLoader.PrepareRun` pre-adds a Latin character set to Dynamic atlases, but that evidently does not cover this font/text (candidates: a font not reached by `run.All<TMP_Text>()`, a character outside the preload list, or a Static atlas with OpenType features). Earlier, pre-fix, the first-use font spike was 210.90 ms; this one is far worse. UNCONFIRMED which font.
4. Smaller recurring spikes remain (up to ~650 ms in `long_run`, 307 ms in `menu_after_long`); not yet attributed.

**Caveats:** Editor with profiler on; the probe is invincible and uses `debugStartAtZone=-1`; Pass01 is not normal-start; one capture each, no repeat, so the 30 s / 8.9 s / 10 s frames may vary run to run. Pre-fix and post-fix numbers are different configurations, not a controlled A/B.

**Next experiments (not run):** (1) identify the TMP font/text behind finding 3 (log `text.font.name` for every TMP_Text at first render after Retry; check whether it is in `run.All<TMP_Text>()`). (2) Timestamp scene loads to explain finding 2. (3) Repeat Pass02 once to see whether findings 1-3 reproduce. Each requires saves/prefs backup (the probe does this) and a new go from DON.

## Entry 2026-10-27 (night) — Claude Code: Experiment "name the font behind the Retry stall" (static pass, INCONCLUSIVE)

**Scope:** one experiment only, no Play run, no project file changed (only this doc). Question: which TMP font/text caused the 10,045 ms Pass02 `retry_run` frame (`TMP.TryAddCharacter` 8,757 ms -> `FontEngine.GetOpenTypeFontFeatures` 8,645 ms)?

**Checked:**
- All project TMP fonts are **Dynamic**: BarlowCondensedExtraBold-Chunky SDF (src BarlowCondensed-ExtraBold), BarlowCondensedExtraBold-SDF, MontserratMedium-SDF, plus `LiberationSans SDF - Fallback` (**Dynamic, 0 characters**). `LiberationSans SDF` is Static (250 chars, no source font file).
- In all of `spikes.txt` for both passes, that GetOpenTypeFontFeatures cost appears only once (Pass02 `retry_run`). Absence elsewhere is NOT proof the other loads were cheap: the probe logs only samples >5 ms and caps each spike at 100 samples (`Take(100)`), and the 30,393 ms startup frame is truncated, so the warm-up's own font loads may be hidden there.
- Scanned all non-Debug C# string literals for characters outside `SceneLoader.PrepareRun`'s preload set (`A-Za-z0-9 /:!?.,'-+()` and the Spanish accents). Gameplay HUD/run text stays inside the set; the outliers (`%` in SettingsScreen, `&`, `#`, `<`, `>`, `—` in comments/menu screens, etc.) are menu screens, code or comments. No `\uXXXX` text found in `Data`/`Resources` assets. **No unpreloaded character was found to explain the stall.**
- Side note: the three Dynamic font assets show large uncommitted changes in git (`Assets/MalolosRush/UI/Fonts/*.asset`, ~5,300 lines deleted, i.e. atlas/character data cleared by Editor play sessions). The probe's restoration does not cover them; DON/Codex should decide whether to keep or revert those asset changes. Do not treat them as intended edits.

**Result:** hypothesis "a character missing from the preload set" is **not supported** by code/data; hypothesis "text/font not reached by `run.All<TMP_Text>()` at warm-up" and "fallback font (Liberation, Dynamic) first use" remain **open**. A static read cannot decide this.

**Next single experiment (needs a Play run via the probe, which backs up/restores saves):** add a temporary Editor-only hook that logs, for every TMP_Text rebuild between Retry and +5 s, `font.name`, the text string, and whether its font was in the warm-up set; also log time spent in `TMP_FontAsset.TryAddCharacters` per font during `PrepareRun(true)`. Remove the hook afterwards. Compare against a baseline where the warm-up also touches `LiberationSans SDF - Fallback`.

## Entry 2026-10-27 (late night) — Claude Code: Pass03 runs (scene-load timestamps, font-character hook, repeat of Pass02) — DON authorized "do it all"

**Setup:** two full probe runs through `CodexPerformanceProbe.Start()` (Codex's harness, which backs up/restores PlayerPrefs and the save DB), plus a temporary Editor hook (`TempClaudePerfHook.cs`, since deleted) that logged scene load/unload/active-scene events with timestamps and, every 0.2 s, any new characters added to any TMP font asset, and Editor stalls >1 s. Run 1 used the probe unmodified; it hit the probe's own 235 s timeout during `long_run` because Editor startup took ~110 s (vs ~50 s in Pass02), so Retry was never reached. Run 2 temporarily changed two probe constants (timeout 235 -> 520 s; long run 125 s -> 25 s) so Retry was reached; the file was restored byte-identical afterwards (MD5 fd8330af...). Because of the shortened run, run 2 has one expected `FAIL normal-start session advanced over 1000m` — an artifact of the patch, not a regression; all other checks passed (0 other FAIL, 0 game errors). Evidence: `Checks/Pass03_ClaudeHook/` (`hook_log_run1.txt`, `hook_log.txt`), `Checks/Pass03a_probe_timeout/` (run 1 probe output), `Checks/Pass02_NormalStart/` (now holds run 2 output; Codex's original Pass02 is preserved in `Checks/Pass02_NormalStart_keep/`).

**Restoration verified:** probe reported prefs mismatches=0 and save file restored (both runs); `GamePlay.unity` and `MainMenu.unity` MD5 unchanged from before; the three TMP font assets MD5 unchanged; probe source restored; hook file and meta deleted; Unity left in Edit mode, GamePlay scene clean. No commit, push, build or gameplay edit.

**Answers to the open questions**
1. **Scene loads (finding 2): explained.** Exactly ONE `sceneLoaded GamePlay mode=Additive` occurred per run, during startup behind the loading screen. There was no second scene load at first Play; Play afterwards only swaps active scene (MainMenu <-> GamePlay). The 8.9 s `LoadLevelAsync Integrate` frame in the original Pass02 therefore appears to be the startup city load's activation (static batching, collision-mesh baking, Awake) overlapping the probe's "first Play" phase boundary, not an extra load at Play. Run 2: `StaticBatching.Combine` 34.4 s inside a 46.5 s `LoadLevelAsync Integrate` frame during startup.
2. **Retry font stall (finding 3): did NOT reproduce.** Run 2 `retry_run` max 515 ms, no `GetOpenTypeFontFeatures` sample, and the hook saw **zero new characters added to any font** in either run. Every Dynamic font already held its characters at play start (Chunky 96, Montserrat 92, Barlow 88, Liberation Fallback 0). So the 10 s Pass02 stall most likely happens only when a Dynamic font's character table is cold/incomplete at first use (the Editor assets carry saved glyph tables; a player build starts them empty and `PrepareRun` warm-up must cover them). Still UNCONFIRMED for Android. Note the warm-up set omits `% & # * = < > @ $ _ | ~ ; [ ] " -` style characters and curly quotes/em dash; none was found in gameplay-run UI text, but any future run-time string using them on a cold font would pay this cost.
3. **Transitions (post-fix, run 2):** Play from menu 508.57 ms (first) and 15.85 ms (second); Retry 13.71 ms median / 30.36 ms max; `menu_after_short` max 1,862 ms; `menu_after_long` max 434 ms; `long_run` p50 41 ms, max 779 ms (Editor, profiler on). Compare pre-fix Play 1,279-1,465 ms and menu return ~570-630 ms. Play/Retry are clearly better; menu-return still has sub-2 s frames.
4. **New: Editor startup time grew on every repeated run** in the same Editor session: ~50.7 s (Codex Pass02) -> ~110 s (run 1) -> ~164.8 s (run 2), with a single startup stall of 87.6 s and a 46.5 s frame in run 2; Editor allocated memory was ~5.2 GB at the end of run 1. Cause not established (candidates: accumulating profiler history/Editor tool memory, the Unity AI Assistant packages, domain-reload state). Start fresh Editor sessions for clean baselines, and do not cite repeat-run startup times as game cost. Android startup cost remains unmeasured.

**Corrections to earlier entries:** my earlier remark that Editor play sessions cleared the font atlases (git shows ~5,300 deleted lines in the three `UI/Fonts/*.asset` files) is **not supported** — two full runs left those files byte-identical, so those uncommitted font changes pre-date this session and are not caused by the probe.

**Remaining / next:** (a) reproduce the cold-font stall on purpose (e.g. clear a Dynamic font's glyph table in a throwaway copy, or test in a development Android build) and verify the warm-up covers it; consider also warming `LiberationSans SDF - Fallback`; (b) measure the real startup load on Android, since the Editor startup (static batching 34 s) is not representative; (c) if startup must shrink, evaluate what static batching/collision baking can be done at build time; (d) fresh-Editor repeat for a clean post-fix baseline.

## Entry 2026-11-09 (Claude Code): phone gameplay measured; the Mobile render pipeline link was empty

**Symptom:** DON's Redmi (MediaTek MT6789 / Helio G99, Mali-G57, 8 GB, 120 Hz screen) lagged in runs even on LOW; objects vanished in Developer Mode (separate cause, see below).
**Platform/build:** Android development APK `MalolosRush-Tester-Debug.apk` (IL2CPP, Vulkan), graphics level 0 (LOW), 60 fps target, shadows off. Measured with `adb screenrecord` + ffmpeg `showinfo` (frame timestamps of the screen recording) and the new `[Perf]` logcat lines from `DevFpsOverlay` (FrameTimingManager + ProfilerRecorder). Editor numbers were not used.
**Before (15:44, build 15:43):** video mean 27.6 fps, median frame gap 33.6 ms, 1,697 gaps > 34 ms; overlay 26-32 fps. `[Perf]`: CPU main 8.8-10.4 ms, render thread 1.2 ms, **GPU 24-41 ms**, DC 66-229, SP 42-62, tri 9k-230k. => GPU-bound, not geometry-bound by those counters. Menu alone held 58 fps. Log: "Vulkan: Too much vertex data per render pass...".
**Cause (confirmed by reading and then fixing it):** `ProjectSettings/QualitySettings.asset` level "Mobile" had `customRenderPipeline: {fileID: 0}` (HEAD has `Mobile_RPAsset`). Builds fell back to default `PC_RPAsset` = Deferred, ScreenSpaceAmbientOcclusion, HDR, depth+opaque texture, 4 cascades; `GraphicsQuality` only adjusts a few of its values at runtime. Likely mechanism (hypothesis): GraphicsQuality's runtime pipeline copy was serialized when the Editor was left in Play. The link was restored to `Mobile_RPAsset` (forward, no SSAO/HDR/depth/opaque texture, 1 cascade).
**After (16:16, build 16:14, same phone and settings):** video mean **52.7 fps**, median gap 16.7 ms, 38 gaps > 34 ms, 2 gaps > 100 ms; overlay 43-60 fps. `[Perf]`: **GPU 14-20 ms**, CPU main 11-18 ms, DC 286-816, SP 39-56, **tri 1.0-1.6 M, vert 0.6-1.0 M per frame**. One run, one phone; not repeated; no thermal data taken after.
**Conclusion:** confirmed large improvement from the pipeline fix (about 28 -> 53 fps). The scene now draws 1-1.6 M triangles per frame, which is the next suspect for a steady 60 fps (and for weaker phones). CPU main at 11-18 ms is also near the 16.7 ms budget; this is a Development build.
**Not done / next experiments:** find the biggest triangle contributors; LOD/far-clip/bend-subdivision changes (one at a time, measured with the same capture); Vulkan vs OpenGL ES 3; a non-Development build; a guard so the Mobile level cannot lose its pipeline again.
**Separate finding:** `RoadSpawner.testRunActive = AdminMode.UnlockAll` made Developer Mode run a power-up test sequence that deleted cars/obstacles near its pickups (`ClearTestArea`); now false. `VehicleMover` no longer calls `Collider.ClosestPoint` on non-convex mesh colliders.
**Evidence:** capture scripts and outputs in the Claude scratchpad (not in the repo); handoff in `docs/SESSION_ONLINE_SURVEY_FIXES_2026-11-09.md`.

## Entry 2026-11-09 (Claude Code, later): LOD bias test failed; Release build reaches ~59 fps

Same phone, LOW graphics, 60 fps target, Mobile pipeline, 150 s screen recording each (ffmpeg showinfo), Developer Mode FPS overlay on.
| Build | Video mean fps | Frames > 34 ms | Notes |
|---|---|---|---|
| Development, LOW lodBias 0.6 (16:16) | 52.7 | 38 | [Perf] GPU 14-20 ms, CPU main 11-18 ms, 1.0-1.6 M tri |
| Development, LOW lodBias 0.35 (16:29) | 52.4 | 52 | avg GPU 18.2 ms, CPU main 17.2 ms, 1.29 M tri: **no gain, reverted to 0.6** (hypothesis "LOD bias reduces triangles" rejected) |
| **Release (no Development flag)** (16:48) | **58.9** | **11** | fps per 5 s mostly 59-60; [Perf] GPU 14-21 ms, CPU main 8-20 ms, 1.0-1.6 M tri; APK 425,988,118 vs 560,938,306 bytes |
**Editor attribution** (triangles at run start, Editor, Mobile pipeline, 986 k total): hiding `_Environment/Landmarks` saves 40%, `Roads` 26%, `Backdrop` 4%, everything else ~0-1%. Landmarks and Roads already use LODGroups (1,863 in `_Environment`).
**Conclusion (confirmed on the phone, one run each):** the Development flag costs about 6-7 fps; a release build holds ~60 fps on the Redmi (Helio G99). The Realme C100 was not tested. Survey and defense builds should be Release: new menu `Tools > Malolos Rush > Build Online Test APK (Release, for the survey)`; tester variant `Build Tester APK (Release speed test)` (Developer Mode ON by default).
**Open:** triangle count is still 1.0-1.6 M (Landmarks and Roads are the targets) for weaker phones; Vulkan vs OpenGL ES 3 untested; the "Vulkan: Too much vertex data per render pass" warning still logs.

## Entry 2026-11-10 (Claude Code): DON confirms LOW runs well on the Redmi

**Result (DON's own play test, no numbers captured):** on the Redmi (Helio G99, Mali-G57) with LOW graphics, the game runs well. This matches the 9 Nov Release measurement (~59 fps).
**Default for weaker phones:** no code change needed. `GraphicsQuality.DefaultLevel()` already starts weak GPUs (Mali-G3x/G5x/T, PowerVR, Adreno 5xx/610-613) or phones under ~4.5 GB RAM on LOW. The Redmi's Mali-G57 matches `Mali-G5`, so a fresh install picks LOW. A saved choice (`MR_GraphicsQuality`) still wins.
**Open:** Realme C100 untested; triangle count still 1.0-1.6 M.

## 11 Nov 2026 (Claude Code): sound effects loaded mid-run; preload fix installed (NOT measured)

**Symptom (DON, own feel test, no numbers):** runs feel smooth with Mute All on, laggy with sound on. Phone not stated (Redmi / Samsung).
**What Mute All changes (code read):** `AudioManager.PlaySfx` returns early, so no effect plays; music keeps playing at volume 0 (streaming Vorbis, unchanged by mute). The procedural jeepney horn is static and built once; it is not the cause.
**Found:** all 18 clips in `Resources/Sfx` had `preloadAudioData: 0` and were loaded lazily by `AudioManager.Slot()` on their first play, i.e. during a run (first coin, lane swap, slide, power-up, relic, game over). Load type was already DecompressOnLoad, so later plays cost nothing; only the first one per clip loaded and decoded on the main thread (largest: `relic_pickup.wav`, 460 KB, also used for the three relic pieces).
**Change:** preload ON, load-in-background OFF for every clip in `Resources/Sfx` (format unchanged); `AudioManager.WarmSfx()` in Awake loads every effect at startup. Editor Play check: all 18 clips `Loaded` on the main menu before any run. Backups: `docs/backups/backup_sfx_preload_2026-11-11/`.
**Status:** HYPOTHESIS. Not measured on a phone; one-time mid-run hitches would fit "smoother when muted", a steady FPS difference would not. If DON still feels a difference with sound on, measure with the phone connected (adb screenrecord + `[Perf]` logcat) with Mute All on vs off.

## 10 Nov 2026 — building LODs made uniform (Claude Code, visual request, not a perf fix)

DON: town buildings must not change shape when the runner gets close. New runtime `Scripts/UniformBuildingLods.cs` makes every LOD level of building LODGroups (shop rows, Old Malolos houses, market shops, Paseo/backdrop blocks, roadside homes; 318 groups in Play) use the LOD0 renderers; the far cull is unchanged. Measured whole-map totals: LOD0 1.11M vs LOD1 0.62M triangles over 404 groups, so middle-distance buildings now cost about 1.8x. One GamePlay frame at the STI start in Editor: tri 588k, DC 855, 60 FPS (not a before/after comparison). **Not measured on a phone.** If phone FPS drops, first suspect this; `UniformBuildingLods.Enabled = false` reverts.

## 7 Dec 2026 (Claude Code): APK size breakdown of the members' build (measurement only, nothing changed)

**Symptom:** DON: "now optimize the game". Members' APK `Builds/Android/MalolosRush_v0.4.12_members_2026-12-07.apk` (Tester Release, Developer Mode on) is **513 MB** (9 Nov release: 426 MB).
**Evidence:** Unity build report in Editor.log (Unity 6000.3, Android, 7 Dec 21:40): user assets 621.5 MB uncompressed = textures 313.7 MB, meshes 265.8 MB, sounds 22.0 MB, animations 5.9 MB. By area: `Art/Characters/Skins` 262.7 MB, `UI/Resources/HeritageMuseum_v01` 64.3 MB, `Art/Reels/Resources` 63.2 MB, `Art/Buildings/Landmarks` 43.2 MB.
**Biggest single cause:** the three HD outfit preview models (Runner Outfits / ME pages), 198 MB together:
- `FestivalPreview_v13`: Festival_HD_Bound mesh 444k verts / 814k tris (50 MB, Read/Write ON) + Festival_Body_HD.png 4096x4096 (21.3 MB).
- `PresidentialPreview_v14`: 385k verts / 679k tris (43 MB, Read/Write ON) + 4096x4096 texture (21.3 MB).
- `PEPreview_Source_v19`: 364k verts / 670k tris (35.5 MB, Read/Write ON) + 4096x4096 texture (21.3 MB) + 4096x256 lanyard.
For scale: a whole gameplay frame draws 1.0-1.6 M triangles; one preview is 0.7-0.8 M. The 4096 textures have no Android override (the Android default cap of 2048 is not applied because the importer max is 4096).
**Speed:** not measured: no phone connected (adb shows no device). The 10 Nov uniform building LODs (1.8x middle-distance building cost) are still unmeasured on a phone.
**Status:** measurement only. Fix options were put to DON (cap the preview textures to 2048 on Android; turn off Read/Write on the preview meshes if nothing reads them; simplify the preview meshes; phone FPS capture with the Redmi connected).

## 7 Dec 2026 (Claude Code, later): outfit preview size cut installed (DON: "safe size cuts first, also simplify previews")

**Changed (Editor, Unity 6000.3, Android target):**
- **Textures:** Android override max 2048 on `Festival_Body_HD.png`, `Presidential_HD_v14.png`, `PE_Preview_Color_v19.png`, `PE_Lanyard_STI_v19.png` (were 4096 with no Android override). Editor/PC keep 4096. Expected build saving about 48 MB uncompressed (3 x 21.3 MB -> 3 x 5.3 MB).
- **Read/Write kept ON:** `ProfileCharacterPreview.MeasureBounds` calls `SkinnedMeshRenderer.BakeMesh`, which needs readable meshes on the phone.
- **Meshes simplified** (new `Editor/PreviewMeshSimplify.cs` + `Tools/blender_decimate.py`, Blender 5.1 headless): weld, protect UV seams and the head (top 28% along mesh +z, which is world up after the rig), Decimate collapse; the **original head triangles are put back exactly**; written back INTO the same mesh asset (same GUID / file ID), same 35 bones and bind poses.
  - `Festival_HD_Bound`: 814k -> **180k tris** (444k -> 118k verts), file 50 -> 25.7 MB.
  - `Presidential_HD_Bound`: 679k -> **180k tris** (385k -> 112k verts), file 43 -> 24.6 MB.
  - `PEPreview_Source_v19`: **left original**: at 180k and 300k its chest print (HIGH SCHOOL) smeared below the protected head.
**Checks:** fixed-camera captures (bind pose, front + 3/4, body + face close-up; the capture repeats with 0.0% pixel difference): pixels differing by > 30/255 vs the original: Festival body 1.0%, face 1.7-2.2%; Presidential body 0.8-1.8%, face 3.0-5.3% (mostly edge shading; faces look the same by eye). Play: `SkinPreviewPreload` warmed all previews, `BakeMesh` works (readable), 0 errors. Pictures: `Exports/MiniGame_Screens_2026-12-07/Preview_*_Before_After.png`.
**Lessons:** these meshes lie along +z in mesh space (a y-based "head" band cut a thin slice and simplified the face); copying the dense mesh's normals onto a simplified surface makes it blotchy; `EditorUtility.CopySerialized` onto a loaded mesh needs `AssetDatabase.ImportAsset(ForceUpdate)` before a SkinnedMeshRenderer can draw it.
**Not measured:** the new APK size (needs a build) and phone memory / FPS in Runner Outfits (no phone connected).
**Save note:** a plain Play entry auto-started a run (coins 3019 -> 3047, runs 741 -> 742); restored to 3019 / 741 by hand. Keys 25 and best 11974 unchanged.
**Backups:** `docs/backups/backup_preview_optimize_2026-12-07/` (original meshes and texture metas).

## 7 Dec 2026 (Claude Code, night): bug check of the preview optimization STARTED, not finished (continue tomorrow)
DON: "check if there's a bug in the optimization", then "push and we come back tomorrow".
- Planned checks: (1) open edges / cracks where the restored original head meets the simplified body; (2) the preview in its idle animation pose, not only the T-pose (captures so far were bind pose only, so bone weights are not yet verified visually); (3) bone weights summing to 1, part (submesh) counts, bind poses; (4) the Android texture overrides.
- The first check (a Unity command copying the original meshes into a temp `Assets/_TmpOrigPreview` folder and counting open edges) hung the Unity command channel for 30 minutes and was stopped by DON; nothing was measured. The temp folder was deleted (originals stay in `docs/backups/backup_preview_optimize_2026-12-07/`). Next time: run the edge/weight count on the exported .bin files outside Unity (Blender or Python) instead of loading 50 MB meshes in a Unity command.
- Unity may need a moment (or a restart) after the stopped command before the next session.
