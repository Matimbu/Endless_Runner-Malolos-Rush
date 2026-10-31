# Opening cutscene "The Lost Yellow Student Pass" — 28 Oct 2026

Implements `MALOLOS_RUSH_LOST_STUDENT_PASS_MASTER_PROMPT_V2.md`. **Nothing committed, no APK built.** Scenes and prefabs untouched.

## What it does
First deliberate Play (once per install) shows a 12.0 s, six-shot story on the real road behind the start line, then hands over to the normal run:
1. 0–2.3 side medium-wide, student walks, pass slips out and falls (camera drifts to keep it in frame)
2. 2.3–4.0 ground insert on the pass, tilts up as the guard bends and picks it up (card reads STUDENT PASS)
3. 4.0–5.7 low-angle medium of the guard running with the pass held out — "Hey! Wait!"
4. 5.7–7.9 over-the-shoulder arc to the student's panicked face — "What did I do?!"
5. 7.9–10.0 side tracking swings to a rear three-quarter as he bolts, guard following — "You dropped your—"
6. 10.0–12.0 one continuous blend into the real follow-camera pose (position, look and FOV equal `CameraFollow.ResetForNewRun`), student at the start line at 18 m/s; title "MALOLOS RUSH" fades in/out; `run.Begin()` runs at 12.0.
Camera stays on the +right side of the road for shots 1–5 (180° rule). SKIP (top right, safe-area aware) works at any moment. Replay: Settings → OPENING STORY → REPLAY, plays then returns to the menu without starting a run.

## Files
New: `Scripts/Intro/OpeningCutscene.cs` (timeline, stage, UI, synthesized SFX, single idempotent `Finish`), `Scripts/Intro/OpeningCutsceneConfig.cs`, `Resources/OpeningCutsceneConfig.asset` (School_Boy.prefab/controller, Guard.prefab/controller), `Editor/OpeningCutsceneTest.cs` (Tools > Malolos Rush > Opening Cutscene > tests).
Edited (backups in `_Backups/OpeningCutscene_2026-10-28/`): `Scripts/SceneLoader.cs` (intro hook before `run.Begin()`, `ReplayIntro`, `IsGameplaySuspended` includes the intro), `Scripts/UI/SettingsScreen.cs` (REPLAY row).
Save data: one new PlayerPrefs int `MalolosRush.OpeningIntroSeen`. Reset via Tools > Malolos Rush > Opening Cutscene > Reset intro-seen flag.

## Design notes
- Visual-only clones (colliders, rigidbodies and every MonoBehaviour disabled). The real player renderers and gameplay Canvases are hidden while it plays and restored in `Finish`.
- Gameplay stays suspended via `OpeningCutscene.Active`; guard-off setting, GameManager, spawner, scores, skins, relics are not touched.
- Student's path is integrated backwards from the start line so he is exactly at the spawn at t=12.
- Time uses unscaled delta clamped to 0.1 s per frame, so a stall or app pause cannot fast-forward it.

## Provisional / not done
- No walk, pickup or gasp clips exist. Walk = Run clip slowed; "frozen" poses = Run clip paused; bend and raised arm are bone overrides on the guard; student recoil is a lean. Real Mixamo clips (humanoid avatars, so they retarget) would replace these.
- No school gate prop: the story plays on the road behind the start line.
- All sounds are small synthesized placeholders (rustle, tap, pickup, footsteps, gasp, sting). No voice; subtitles only.
- Pass is a runtime sprite plus TMP text, not a prefab.
- Not tested: app-focus loss, pause/quit during playback, failed-load fallback, target device FPS, portrait phone build.

## Update 29 Oct 2026: lobby + stairs version
Replaced the road-only story with DON's 7-shot storyboard (menu shot skipped): lobby drop, guard pickup, chase "Hey! Wait!", panic, down the stairs, the pass slips again on the sidewalk, swing into the run. `Scripts/Intro/OpeningStage.cs` builds the lobby from primitives (STI COLLEGE MALOLOS text only, no logo; DON approved the real name). Old road version backed up in `_Backups/OpeningCutscene_2026-10-28/OpeningCutscene_road_version.cs.bak`.
Tested on this version: skip at 0/4/9/11.9 s, second-Play bypass, replay (all pass, 14:17-14:29 in the log). The first natural run measured 13.24 s (slow Editor first frame), so the clock is now wall-clock driven; that fix is NOT yet re-measured. Contact sheet: `images/OpeningCutscene_lobby_sheet_2026-10-29.png`.
Tests need Play Mode free: touching the Game view during an automated run starts a real run and stalls the queue.
