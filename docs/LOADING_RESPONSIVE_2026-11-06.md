# Loading screen responsiveness — 6 Nov 2026

Requested: keep both original illustrations and the existing loading/variant logic, remove blue letterboxing, respect safe areas, and verify phone shapes.

Installed: SceneLoader.cs now displays a dimmed aspect-preserving cover copy of the selected existing artwork behind the full original illustration. The foreground artwork fits within Screen.safeArea; its existing live progress bar remains attached to the illustration. One lightweight component checks for changes in screen dimensions and safe area. No artwork, import settings, scene loading, progress or variant selection was changed. The cover layer uses the same texture as the foreground and no blur shader or RenderTexture.

Backups: docs/backups/backup_loading_responsive_2026-11-06/SceneLoader.cs and NEXT_SESSION.md.

Checked: source inspection, both resource references, existing texture import settings, and Unity Console error query (none returned). Not checked: actual Unity Game View captures, requested resolutions/simulated notches, progress at 0/50/100, gameplay transitions, phone or tablet. The dimmed cover copy is not blurred and may show hard edges or recognisable duplicated details; visually review both artworks before calling the redesign finished. Per-frame safe-area check adds no textures or allocations in this code path. No commit, push, APK build or deployment.
