# Codex handoff — menu and Robinsons junction, 19 October 2026

DON authorized direct Unity menu work and asked for an explanation for Claude. Keep his current map hand edits. No APK or Git operation was performed.

## Menu now installed

School-steps Home retains seven students as two 2D illustration layers. The center student now has subtle localized breathing, head/hand movement and an eye-only blink; six friends and planted feet are intended to stay still. This is a 2D mesh/shader pass, not seven 3D rigs, talking/laughing animation or the intro story. The experimental seated 3D rig was rejected for this integration because its expression did not match the approved smirk.

Bottom navigation is **MISSIONS / PROFILE / SHOP**. Missions shows three starter lifetime goals using existing best score/relic saves. Profile reads the existing leaderboard name, best score, coins, relic count and selected/default skin. Profile links to existing High Scores and Shop; Missions links to the existing Heritage Relics screen. Shop purchases/equipping remain in the existing code. There are no new reward claims, name changes, save keys, online accounts or skin models. The fixed seated Home art does not automatically switch with the selected gameplay skin.

Code: `Assets/MalolosRush/Scripts/UI/MainMenuHome.cs`, `CenterStudentIdleGraphic.cs`, `MenuProgress.cs`, `MissionsScreen.cs`, `PlayerProfileScreen.cs`; `Assets/MalolosRush/Scripts/MainMenuManager.cs`; `Assets/MalolosRush/Editor/CenterStudentIdlePreview.cs`; material/shader/blink texture in `Assets/MalolosRush/UI/CenterStudentIdle_v01`. `Assets/Scenes/MainMenu.unity` has the idle material reference. Existing Takbo styling and original school-steps source textures are retained.

Detailed source, README, change logs and actual captures:

- `C:/Users/DON/Blender Projects/ChatGPT/UI_CenterStudent_Idle_v01_codex_version`
- `C:/Users/DON/Blender Projects/ChatGPT/UI_Missions_Profile_v01_codex_version`

Backups under `_Backups/CodexCenterStudentIdle_20261019_v01` and `_Backups/CodexMissionsProfile_20261019_v01`. The latter script backup follows the idle integration. Layout captures cover three portrait ratios; menu-only Play checks exercised real Missions, Profile, Shop, Relics and high-score callbacks, rendering/time progression, and confirmed existing saved values were unchanged. No purchase/equip, gameplay run, Android build or target-device performance test. Original editor scene setup and Play-start setting were restored afterward.

## Robinsons intersection — DON's next map request

Read **`docs/CODEX_ROBINZONS_INTERSECTION_HANDOFF_2026-10-19.md`**. It records the earlier photo-guided Fausta-side junction, source model, estimated authoring dimensions, current v08 prefab installation and how to blend only the local road connection into the current zone-owned road. This handoff did not rebuild or move the map. The specific Fausta branch's installed geometry is unverified; do not confuse it with the separate Paseo/flyover junction at z650 or its decorative kanto. Old October 17 “Blender only” descriptions are historical: v08 is now present in the current scene, as confirmed by read-only audit.

Back up before future changes. Follow DON's marked photos, current route code, rounded Style03 and Takbo UI; preserve protected originals and user deletions/placements. Document each subsequent edit and its actual validation.
