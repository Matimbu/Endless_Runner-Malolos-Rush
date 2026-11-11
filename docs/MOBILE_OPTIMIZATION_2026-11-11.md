# Mobile visibility and performance pass — 11 November 2026

Target: Realme 10 and Samsung Galaxy A23. Neither phone was connected during this pass (`adb devices` empty). Changes are intended to improve Medium and remove unfair obstacle pop-in on Low; no device FPS or thermal claim is established.

## Changes

- RoadSpawner previously built at 60 × 1.2 = 72m ahead. It now builds hazards at max(authored window, clamp(speed × 4 + 20, 100, 220)) metres, independent of graphics quality. Normal-speed examples: 19m/s → 100m, 30m/s → 140m, 41m/s → 184m. Corner restrictions remain in force.
- A hazard that falls behind the build budget is skipped if it would appear within 2.5 seconds of closing time plus an 8m margin. Incoming vehicle speed is included. This protects both the planned queue and direct SpawnItem calls. Pickups retain their existing behavior. The existing 2ms construction budget and maximum one fresh instance per frame remain intact.
- Pooled objects retain their cheapest LOD down to 0.001 screen height, instead of disappearing at 0.02–0.025. Near-detail mesh transitions are preserved. This is applied once per instance; scenery LODs are unchanged.
- Low fog/draw scale increases from 0.5 to 0.7; Medium from 0.7 to 0.8. This provides a clearer road ahead. It also increases visible distance, so hardware measurements must check the net cost.
- Medium shadows shorten from 22m to 14m. The mobile pipeline uses vertex additional lights and disables reflection-probe blending and box projection. Existing forward rendering, no HDR/depth/opaque textures, and resolution scales (Low 0.6 / Medium 0.75) remain.
- Curved-world renderer bounds sweep only along the shader's downward world-Y displacement. The previous all-axis expansion kept nearby off-screen scenery within the camera frustum. Rotation and nonuniform scale are handled by converting the world displacement to local space. Editor preview and Android runtime share the calculation.
- GraphicsQuality caches the saved quality choice rather than repeatedly reading preferences and querying hardware while calculating fog/draw distances. Settings changes still apply immediately; startup resets the cache.

Saved graphics selections and first-install conservative device detection are preserved. Medium remains selectable; it is not forced on unmeasured hardware.

## Validation

Unity 6000.3.27f2 compiled the changes. `Tools > Malolos Rush > Tests > Mobile performance safety` passed 168 assertions covering spawn horizons at 19/30/41m/s, late obstacle rejection, incoming closing speed, pickup preservation, rotated/scaled bounds coverage, distant pooled LOD visibility, and mobile pipeline configuration. Evidence: `Logs/MobilePerformance/safety-checks.txt`. Tests run in Edit mode without changing player saves.

This is mathematical/configuration regression coverage, not a Play-mode or phone performance measurement. The APK includes the workspace's existing uncommitted changes as well as this pass.

## Device acceptance test

Install the Release APK over the existing installation with the same package/signature. Start with Medium, 60 FPS, sound on. Run at least one full map lap, including corners, showcases, oncoming traffic, power-up boosts and a late-run fast section. Repeat on Low to check obstacle visibility. Check sustained frame timing after 10–15 minutes, not just a cold start. A23 variants and RAM configurations must be recorded with measurements. No performance guarantee should be made before these checks.

Release build output: `Builds/Android/MalolosRush-MobileOptimized-20261111.apk` (ARMv7 + ARM64, Development flag off, Developer Mode default off). Build completion is recorded separately in `Builds/Android/mobile-optimized-build-status.txt`.

Build succeeded at approximately 21:28 Asia/Manila, taking 771 seconds. APK size: 486,259,276 bytes (the build report's totalSize includes other outputs and is not the APK file size). SHA-256: `fbba1e7a444c865cb981b4129cac5081ad621fa52b4498004284abbf3216a07f`.

Post-build checks: `apksigner verify` exited 0; `aapt dump badging` reports package `com.malolosrush.capstone`, version 0.4.8/code 12, min SDK 25, target SDK 36, `arm64-v8a` and `armeabi-v7a`, and no `application-debuggable` flag. Unity Console returned zero errors/exceptions. Existing APK outputs were not overwritten.
