# Opening lobby cinematic — 7 November 2026

Scope: `OpeningStage.cs`, the presentation/timeline in `OpeningCutscene.cs`, and the existing Editor validation helper. No scene authoring, road rebuild, player physics, shared character/controller edits, package changes, commit, push or APK build.

## Reference interpretation

The twelve supplied `photo_6302929889627149342_y.jpg` through `...9354_y.jpg` references show: double-height cream panel ceiling; grey concrete entrance piers; navy-blue entrance portal within a silver window grid; yellow reception wall on the RIGHT when looking out; cream counter top with silver horizontal flutes; black TV; four clocks (Manila, Tokyo, London, New York); a tall orange/blue abstract mural on the opposite wall; cream mezzanine and glazed rear hallway; light floor tiles; blue queue belt; broad shallow exterior steps, open stainless side rails, top/bottom landings and sidewalk.

The photographs establish doors -> top landing -> straight stair flight -> sidewalk. They show lateral sidewalk space; they do not measure the continuation into the game's road. The RIGHT turn is DON's explicit direction. It is implemented as a tangent-continuous quarter-circle that joins the existing run axis behind its start line. Dimensions are estimated from photographs and compressed for the 12-second story, not a measured architectural survey. No reference photo or private student/staff information was imported into the game.

## Installed behavior

| Seconds | Picture/action |
|---|---|
| 0–2 | Wide portrait lobby establishing view |
| 2–4 | Yellow STUDENT MUSEUM PASS falls; guard crouches and retrieves it |
| 4–5.5 | Camera arcs from guard approach to the original student's startled face |
| 5.5–8 | Student accelerates through the glass entrance, across landing and down eight steps; elevated side view reveals the rails |
| 8–10 | Continuous right turn from the sidewalk toward the unchanged gameplay road |
| 10–12 | Moving camera blends to the existing CameraFollow pose; student arrives at real start |

- Temporary low-poly stage combines primitive geometry by material. Cream/yellow/blue/concrete palette, reception, four clocks, TV/monitors/logbooks, glass portal and open leaves/pulls, tile and ceiling joints, hallway/mezzanine, mural strips, benches, extinguisher, queue belt/posts, soffit, landings, steps/nosings, rails and low-poly shrubs. One shadowless fill light. No stage colliders or per-frame scenery scripts.
- Original School Boy and Guard prefab visuals/faces/controllers remain unchanged. Intro-only student clone uses the existing gameplay School Boy's 1.5 fitting scale. Existing humanoid Walk_A and Idle clips blend with each actor's original run clip through manual Playables; walking follows distance while run cadence matches gameplay and ends on the Run clip start phase; the guard pickup/held arm and planted crouch use procedural limb solving. No dedicated new pickup or facial clip was created. Full subjective animation approval remains useful.
- The stage temporarily occupies the space behind the start. The adjacent `08_Cassys_Restaurant` exterior cuts through this space, so only its renderers' `forceRenderingOff` state is temporarily masked and restored by stage cleanup. The actual school, city, road and physics remain active and unchanged; no scene file is saved. The restaurant is behind the final gameplay view when restored.
- No cut-time guard reposition. Shared Hermite velocities connect student path segments; the route has continuous position/tangent through its right turn. Camera shot boundaries ease continuously, and the 12-second end pose is explicitly evaluated before cleanup. Skip uses the same idempotent finalization and sets the normal follow pose before releasing the camera.
- Existing auto-play preference, Seen key, Skip UI, Replay Intro/return-to-menu flow, audio mute/SFX settings, pause clock and SceneLoader integration remain in place. The current installed auto-play behavior is controlled by `OpeningStoryOnPlay_v1`, not by Seen alone; the old test labeled "second Play" was corrected to test story-setting OFF.
- Runtime pass sprite/texture, synthesized clips, Playable graphs, stage meshes/materials and temporary actor/UI objects are released on cleanup.

## Backups

`docs/backups/backup_opening_lobby_2026-11-07/` contains pre-edit `.bak` copies of OpeningStage.cs, OpeningCutscene.cs, OpeningCutsceneTest.cs and NEXT_SESSION.md. Protected scene/road/player/camera/loading source hashes and private PlayerPrefs/score database backups are in ignored `Library/OpeningValidation/`, not in shared docs.

## Validation

Final Unity Editor results: Evidence: `Logs/OpeningCutsceneTest.log`, individual `Logs/OpeningLobby_00.png` through `_11.png`, and the contact sheet. Captures wait for actual player-loop frames after each seek; the old same-callback capture reused stale GPU skinning and was corrected.

Not tested: an Android phone, GPU/device FPS, touch input on a physical screen, subjective audio listening, app-focus interruption, every playable skin at the actor swap, other device aspect ratios, or an APK. Android performance is an implementation target, not a measured claim.


| Check | Actual result |
|---|---|
| Unity compilation / Console error query | Compiled and executed the final helpers; zero Console errors |
| Natural completion | 12.00 s on main regression; 12.01 s on final repeat (one-frame scheduling precision); real gameplay starts and moves, no game over |
| Skip button at 0 / 4 / 9 / 11.9 seconds | Button.onClick invoked, duplicate request added; measured .04 / 4.03 / 9.02 / 11.93 seconds; one intro start, one real player, one follow camera, no intro objects left, gameplay moving |
| Replay Intro | 12.01 s; returns to MainMenu; no run started and no intro objects left. Menu report has its two screen cameras and paused menu timeScale=0; gameplay reports one screen camera and timeScale=1 |
| Story preference OFF | No intro instantiated; real run starts directly |
| Exact endpoint | Camera position error 0.000000 m, rotation error 0.000000 degrees, student root error 0.000000 m against actual player start |
| Boundary continuity | Samples at +/-0.0001 s around 2/4/5.5/8/10 s: maximum camera displacement .003725 m; no guard-position discontinuity (max .000835 m); angular delta below reported precision |
| Visual review | All 12 portrait frames inspected; corrected overlapping adjacent building, reaction framing, grounded guard crouch, pass holding and stair side view. Final labels are legible and clock order follows the photograph |
| Stage budget | 26 renderers, 4,904 mesh triangles, zero colliders, 16-bit combined mesh indices. This excludes the existing actors and city and is not a device-FPS measurement |
| Save preservation | Coins 488 before/after each flow; 57 PlayerPrefs restored with zero mismatches; score database SHA256 identical to pre-test backup |
| Protected files | GamePlay.unity, MainMenu.unity, PlayerController.cs, CameraFollow.cs and SceneLoader.cs match their pre-test hashes |
| Cleanup | Editor returned to Edit mode, scene not dirty, OCT mode/queue empty and OCT_next false. No request file or auto-running test left armed |

Final labeled preview: [OpeningLobby_2026-11-07.png](images/OpeningLobby_2026-11-07.png). Backups and this report are local; nothing committed or built.

## Pacing revision — 7 November 2026, after DON's feedback
The road approach felt too long. Shared story-clock remapping now gives the lobby establishing shot 3.5 seconds; the existing story beats continue through the stair foot at 9.5 seconds, and the right-turn/road/camera approach is compressed from 4 seconds to 2.5 seconds. Total remains 12 seconds. Camera, actors, pass, captions and audio share this remapping. This supersedes the earlier timing table and makes the earlier preview outdated. Unity refresh command passed; new full-speed Play/Skip visual testing has not been performed on this pacing revision. Backup: docs/backups/backup_opening_pacing_2026-11-07/OpeningCutscene.cs.bak. No scene, road, physics, commit or build changes.
