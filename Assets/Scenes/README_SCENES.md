# Scenes — which one to edit

- **GamePlay.unity** = THE real gameplay map. Edit this one (positions, props, hazards). The Editor World Bend preview and the APK build apply the bend on top automatically, so the file itself stays flat. The name is hard-coded in code and the build; never rename it.
- **MainMenu.unity** = the real menu.
- **GamePlay_TEST_Bend_Copy.unity** = experiment copy with test-only objects (BentSpawnSwapper, WorldBendController test). Not in the build. Do NOT edit or copy over GamePlay (it broke Play on 30 Oct 2026).
- **GamePlay_TEST_Flat_Backup.unity** = snapshot of the flat map taken 30 Oct 2026. Not in the build. Safety copy only.
