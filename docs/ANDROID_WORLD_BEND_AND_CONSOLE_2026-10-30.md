# Android world bend and Developer Mode console

The standard build list remains MainMenu + GamePlay. No scene was deleted.
The earlier visible bend came from WorldBendPreview, which is wrapped in UNITY_EDITOR and uses desktop tessellation; it never shipped in Android builds.

WorldBendBuildProcessor now processes the build copy of GamePlay:
- Adds WorldBendController and a reference to the mobile MalolosRush/BentLit shader.
- Copies Lit materials into bend materials and subdivides long visual edges at build time.
- Leaves source scene/material assets and physics colliders unchanged.
- Includes WorldBendRuntimeMaterials to convert pooled traffic/obstacle visuals through PooledObject.VisualActivated.
- Does not depend on the separate GamePlay_TEST_Bend_Copy scene.

The native development console follows AdminMode.UnlockAll (the PIN-protected Developer Mode setting). Turning it off hides and disables the console; logs remain available for diagnosis.
link.xml preserves the runtime primitive collider and renderer types needed by the opening story/reels, including CapsuleCollider.

Validation:
- Unity compilation completed and mobile bend shader reported no compilation errors.
- Preview-scene build conversion: 7,967 renderers, 525 materials, 4,131 subdivided visuals.
- Collider count stayed 595.
- A spawned primitive received the bend shader without replacing its collider.
- Console-off behaviour checked; Unity's native player console reports disabled in the Editor, so its on-state must be verified in a Development APK.

No APK was built in this change. Rebuild/reinstall and verify world curvature, mobile frame rate, opening/reel primitives, and Developer Mode console on the actual Android device.
