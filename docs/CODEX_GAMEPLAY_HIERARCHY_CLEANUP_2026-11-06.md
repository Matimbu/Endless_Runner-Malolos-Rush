# Gameplay hierarchy audit — 6 November 2026 (partial)

## State and scope

GamePlay was already modified in Git before this work. The connected Unity Editor reported it loaded and not dirty. The saved scene was backed up without saving or reopening it. No scene objects were moved, deleted, or rebuilt. The requested `malolos-map` and `malolos-handoff` skills were not found in the available Codex skill catalog, the local skill directory, or project skill files; CLAUDE.md, NEXT_SESSION.md and MAP_SESSION.md were read.

## Initial live Editor measurements

| Measurement | Before | After |
|---|---:|---:|
| GameObjects, including inactive | 13,105 | Not remeasured; scene file unchanged |
| Root GameObjects | 50 | Not remeasured |
| Flyover holders | 2 (one of each name) | Not remeasured |
| Prefab instance roots | 3,000 | Not remeasured |
| Missing MonoBehaviour scripts | 0 | Not remeasured |
| Missing-asset prefab objects | 0 | Not remeasured |
| Confirmed duplicates | Not fully audited | Not measured |

Active holders: `_Environment/Roads/FlyoverStretch_Fixed`, `_Environment/FlyoverJam_Permanent_v01`, and `_Environment/OldTownObstacleSets_v01`; each holder position was (0, 0, 0). Stretch and Jam have separate builders and different locations along the route, so they are intentional separate groups, not duplicates. One GameManager, RoadSpawner, and LandmarkZoneManager were found in the scene; this is not a complete singleton audit. Overlap, ownership, full transforms, serialized references and collider audit remain outstanding.

## Changes

- `FlyoverStretchBuilder.cs`: Build now operates on the active loaded scene rather than opening GamePlay; it checks inactive holders, preserves existing holders, checks the environment/roads parent and validates required prefabs before creation. It marks the scene dirty but does not save it. Capture refuses to open a scene when a scene is already loaded. The existing holder remains at its original path.
- `FlyoverJamBuilder.cs`: Build checks the active scene, includes inactive holders, preserves existing holders, and validates all prefabs before creating the group. Remove is disabled pending manual inspection. Lane values derive from `MalolosRoute.NorthX` and 2.7 m; with the current 10.6 centre these retain the intended values. The existing holder remains at its original path.
- Both builders now refuse to rebuild an existing holder rather than compare its contents; this is a protective limitation, not the requested full manual-modification comparison or a complete rebuild workflow. Their output paths remain inconsistent. No hierarchy cleanup was performed.

Backups: `docs/backups/backup_gameplay_hierarchy_2026-11-06/` contains the original scene and both scripts. The saved scene hash matches its backup after the edits.

## Validation and remaining work

Unity read-only commands ran successfully; a Console error query returned zero errors, and asset refresh was requested. A completed project compilation after refresh has not been independently confirmed. No disposable-scene builder test, complete hierarchy auditor utility, exhaustive gameplay-script audit, world-transform comparison, Play Mode, progression backup/restore, performance test, or Android test was performed. Do not infer that gameplay or rebuilds are verified. Inspect parent transforms, references, ownership and manual overrides before moving either holder, implement the requested read-only auditor, align output paths, test builders twice in an isolated copy, and perform the requested regression tests with isolated save data. No commit, push, APK build, or Firebase deployment was performed.
