# MALOLOS RUSH — OPENING STORY CUTSCENE
## Master Execution Prompt V2 — “The Lost Yellow Student Pass”
### For Claude Code and Codex | Approved direction | Implement, don't interview me

> **Mission:** Build a functioning, polished, **12-second maximum** opening cinematic for the existing Malolos Rush Unity mobile endless runner. It must tell a funny, school-respectful story through clear acting, six intentional camera shots, simple audio/subtitles, and a seamless transition to the real game. This is **not** a request for another concept document, animation-only render, new game, or lengthy discovery discussion.

## 0. LOCKED CREATIVE DECISIONS — DO NOT ASK AGAIN

- **Story:** A student accidentally drops a **fictional yellow Student Pass** outside school. A nearby guard picks it up and hurries to return it. The student misinterprets the approaching guard, panics, and runs. The guard is **helpful, not an antagonist**; the joke is the misunderstanding.
- **Style:** Existing **Malolos Rush Rounded Style 03** — rounded miniature silhouettes, soft edges, warm rich colors, stylized expressive acting, mobile-efficient geometry. Low-poly is an efficiency constraint, **not** a voxel/angular visual target.
- **Timing:** **6 consecutive shots; exactly 12 seconds as the planned editorial timeline, with gameplay input active by the end in a normally loaded build.** Do not create extra holding shots or exceed 12 seconds of animated presentation. Allow natural shortening if necessary for performance or clarity, but never lengthen it.
- **Camera:** Story understandable without dialogue; follow coherent screen direction and the 180-degree continuity principle, with motivated camera moves where needed.
- **Lost item:** Fictional yellow card labeled **STUDENT PASS**, **NOT** an official STI exam permit. No real logo, real student information, real ID, school policy, disciplinary joke, or visual imitation of an official permit.
- **Audience:** Students. Humor must be respectful to the school and security guards, never insulting, threatening, or humiliating.
- **Gameplay:** Existing runner systems, scoring, skins, Relics, power-ups, landmarks, Museum, routes, saves, and UI must remain unchanged unless directly needed for the cutscene integration.
- **Guard gameplay rule:** The project's current **guard-off-by-default** behavior remains intact. A *cinematic visual guard* does not authorize enabling the gameplay chase or changing difficulty.
- **Play behavior:** Auto-show on **first deliberate Play/start of a new game** only; subsequent Play goes straight to gameplay. Provide **Replay Intro** from an existing suitable menu, and **SKIP** during playback. Replay should return to the menu it came from when appropriate; it must not accidentally launch a duplicate run.
- **Autonomy:** Choose routine reversible technical/art decisions yourself; don't ask about camera coordinates, animation choices, temporary visuals, UI spacing, or whether to proceed. Stop only for destructive/protected changes or meaningful unapproved visual identity changes.

## 1. MANDATORY PROJECT AUDIT (SHORT; THEN BUILD)

Read the installed, up-to-date project source of truth in this order:

1. `CLAUDE.md` and **the entire** `docs/NEXT_SESSION.md`.
2. The current checkpoint, including `docs/CODEX_CORE_CHECKPOINT_2026-10-24.md` and newer installed handoffs where available.
3. `PERFORMANCE_DEBUGGING_HISTORY.md` **before** changing loading, spawning, startup, or run reset. Respect its observed Editor asset-lock stall, transition/first-use costs, and unresolved hypotheses. Do not call an issue fixed without evidence.
4. Current `ART_DIRECTION.md` / `ART_DIRECTION(3).md` and visually inspect `Art_Direction/Rounded_Style03/Rounded_Style03_Concept.png` if accessible.
5. Locate the **real** startup/menu-to-gameplay path; student model, guard model, Animator/rigs; gameplay camera; scene management; input controller; audio, UI safe areas; persistent settings and save mechanisms; Timeline/Cinemachine **if installed**.
6. Check existing models/prefabs for the school entrance. Reuse and preserve them; never invent file names, assets, classes, scene paths, or package availability.

Give a concise findings summary to the user, then **automatically implement**. Actual live code and newer explicit decisions outrank old plans. Do not ask for approval after the ordinary audit.

### Project protection

- Never erase or overwrite user hand-edits, manually deleted material, source FBX, original approved characters, scene placements, or protected assets.
- Never move Malolos Cathedral; do not touch `09_Cement_Mixer` or original Robinzons logo.
- Do not rebuild/modify the route or obstacle system to make the cutscene work; reuse an isolated cinematic stage if needed.
- Back up any files/scenes you must touch; use focused changes and versioned assets. Preserve Unity GUIDs and prefab references.
- No Git commit/push without explicit request. Do not let Claude Code and Codex edit the same Unity scene/prefab simultaneously.

## 2. CINEMATOGRAPHY STANDARD (PROJECT RULE, NOT FAKE FILM LAW)

There is **no universal filmmaking rule** that a shot must be <9 seconds or a story must be <12 seconds. We choose a **12-second intro cap** for mobile playability and attention. In filmmaking, a *shot* is continuous camera action; a *scene* can contain multiple shots. Six shots ≠ six separate scenes.

### Editorial rules

- **Six shots exactly** in the initial storyboard. Each typically 1.7–2.3 seconds; **no shot over 3 seconds**. If a shot description says “reframe,” do it as a **continuous move**, not an undocumented extra cut.
- **Visual logic:** Setup → Lost item → Guard's good intention → Student's mistaken reaction → Chase → Gameplay. First viewing must make sense **on mute**.
- Establish a consistent **line of action** between the guard and student. Maintain screen direction, eyelines, subject position, and the 180-degree rule unless a visible camera swing intentionally crosses the axis.
- Use motivated, readable camera movement: side-track, insert close-up, restrained push-in, over-shoulder perspective, tracking, and final rear-camera match.
- **Portrait mobile:** compose for the *actual project portrait aspect*, safe area, heads/hands/permit readability, subtitles clear of buttons and HUD. Do not assume landscape framing or crop off the pass.
- Fast but not chaotic: don't add whip-pan overload, strobing, camera shake, long fades, extra intro splash, or large blocking title cards.
- Use natural easing, appropriate focal lengths, depth cues and clear silhouettes. Character positions should remain spatially understandable.
- Start controls **at or before 12.0s** in a preloaded and functioning build; if content loading takes longer, **do not lie about timings**. Measure startup separately and use asynchronous preparation/fallback safely.

## 3. LOCKED SIX-SHOT DIRECTOR'S TIMELINE

| Time | Duration | Camera and framing | Acting and event | Audio/caption | Why it exists |
|---|---:|---|---|---|---|
| **00:00–00:02.3** | 2.3s | **Side medium-wide**, school entrance; gentle lateral tracking | Student walks, adjusts backpack; **yellow pass visibly slips and falls**, unknown to student | Soft backpack rustle; pass taps ground | Introduces student, place and inciting incident |
| **00:02.3–00:04.0** | 1.7s | **Ground-level insert close-up**, one continuous tilt following guard hand | Guard notices card, retrieves it, glances toward receding student. Card reads **STUDENT PASS** | Light pickup sound | Audience understands guard is helping |
| **00:04.0–00:05.7** | 1.7s | **Low-angle medium** of guard; subtle push-in | Guard begins to run, pass visible in hand; friendly urgency, not anger | Guard: **“Hey! Wait!”** | Establishes approaching movement |
| **00:05.7–00:07.9** | 2.2s | **Over-shoulder/student perspective**, continuous move to reaction framing | Student looks back, sees guard approaching fast; panicked face and backward recoil | Student: **“What did I do?!”** or expressive gasp | Funny subjective misunderstanding |
| **00:07.9–00:10.0** | 2.1s | **Continuous side tracking → rear three-quarter** camera move | Student bolts; guard follows, still holding card and trying to explain | Faster footsteps; optional guard **“You dropped your—”** | Converts misunderstanding into pursuit |
| **00:10.0–00:12.0** | 2.0s | **One continuous camera swing/blend to EXISTING runner follow view** | Characters enter appropriate run framing; gameplay player/camera/control handoff finishes | Short game-owned sting; unobtrusive MALOLOS RUSH title only if readable | At 12s player is actually running and in control |

**Directing clarification:** The audience can read the pass clearly, but the fleeing student must **not** realize what the guard is waving. The guard must never look threatening or malicious. No jump scare.

**Dialogue fallback:** If voice files don't exist, use expressive animation, basic project-owned sounds, and small subtitles. If lines compete with timing, prioritize **“Hey! Wait!”**; shorten or remove other dialogue instead of extending the cutscene.

## 4. VISUAL ASSET DIRECTION — ROUNDED STYLE 03

- Reuse **approved student and guard visuals**, compatible Animator assets and clothing. Avoid changing their mesh, body proportions, rig, collider, gameplay skin manager or materials. For the intro, a **separate visual-only instance** is safer if gameplay uses different states.
- Small card asset: rectangular with slight rounded corners, rich warm yellow, legible **STUDENT PASS** at close camera distance, plain fake icon, blank/nonidentifying fields. Don't mimic a real STI exam permit or use private student data. Use original generic fictional branding; if existing SKI branding helps, reuse only within project rules.
- If the approved school entrance cannot be safely shown in the game scene, build a **tiny isolated intro stage** with the approved art style; reuse background pieces, do not generate a new full street or relocate real buildings.
- Minimum acting: student walk and bag shift → card drop → guard bend/pickup/eyeline → guard start sprint → student head turn/gasp → student sprint. Reuse compatible clips; make minimal bespoke motions where needed.
- Smooth skin/limb silhouettes, short normal necks, rounded heads and clothing, matte surfaces, controlled shadows. Not blocky/voxel, visibly triangulated, photorealistic, or a different game's style.
- Keep character faces expressive yet restrained; respectful comedy rather than cartoon humiliation.
- Reuse the installed rendering/camera stack. Only use Timeline, Cinemachine, Animator or packages **actually present**; do not install packages or create elaborate Blender models unnecessarily.

## 5. GAME STATE AND FLOW — IMPLEMENT AS ONE SAFE STATE MACHINE

Prefer existing game states and managers. A suggested **logical** flow (adapt names to real project, do not assume classes exist):

**MENU → (first Play only) PREPARE INTRO → PLAY INTRO → COMPLETE / SKIP → HANDOFF TO CURRENT GAME START → RUNNING**

**MENU → (Replay Intro) PREPARE INTRO → PLAY INTRO → RETURN TO THE MENU**, unless initiated from the same new-run flow with an explicitly intentional start.

- Treat **natural completion and SKIP as one idempotent finalization/handoff path**; a second callback must not start the game again.
- Only mark intro seen after it actually starts and either completes or the user skips (do not mark seen on failed load). Store with existing minimal persistence; do not touch other game saves.
- Do not let active gameplay collisions, obstacles, touch input, physics or mission counters run behind the intro. Use the existing startup readiness / preload flow and an isolated visual stage; preserve a single authoritative gameplay player.
- **Do not change guard gameplay state.** If guard chasing is currently disabled by default, leave it disabled. Intro guard is a character in the story, not a new default hostile gameplay mechanic.
- On finish, cancel, skip, scene unload, pause or error: restore camera, AudioListener, input ownership, time scale, UI visibility, selected skin, audio mixing and temporary instances. Avoid double camera/audio listeners.
- Replay must not duplicate the player, reset inventory/Relics, alter scores, grant rewards, trigger a run, or update Museum/quiz progress.
- If a selected skin differs from the School Boy, keep story identity coherent by using the approved student visual for the intro only; gameplay resumes with the selected skin unchanged.
- Fail safe: if animation/prefab/Timeline fails to load, log the error, **skip to the existing gameplay start** on first-Play flow or return to menu on Replay; never trap player behind a blank screen.

### First-launch decision defaults

- First-time experience: triggered by first manual **Play** in the menu, not on app startup before the user chooses to play.
- Skip button appears immediately and remains tappable throughout; a single press works even during camera blends.
- On subsequent runs, start existing normal gameplay without repeat intro.
- Add **Replay Intro** within an existing settings/help/menu location if there is a safe UI place. Do not redesign main menu or replace Missions, ME, or Museum. If menu insertion is unsafe, expose a temporary test/replay entry in a developer-only menu and disclose limitation.
- Keep the 12-second introductory sequence separate from Heritage Reels in the Museum. It may reuse their camera utilities if available, but **do not couple** the two features or stall either on the other.

## 6. AUDIO, TEXT, ACCESSIBILITY

- Use only project-owned, properly licensed or newly original lightweight sound effects. **Do not copy recognizable music or copyrighted football commentary**.
- Sound cues: card tap, guard voice/footsteps, accelerating student footsteps, upbeat start sting. Voice acting is optional; **do not block implementation over missing voice recordings**.
- Optional dialogue subtitles need safe-area placement, high contrast, legible duration and proper sync; no full-screen dialogue boxes.
- Visual clarity must survive mute, moderate frame drops, and lowered visual settings. Respect existing mute, captions, or reduced-motion preferences when available; avoid flashes.
- Short on-screen game title only in final shot, and only if it does not obscure obstacles/HUD at gameplay takeover.

## 7. OPTIONAL GAME-OVER COMEDY PAYOFF (DEFER BY DEFAULT)

The joke may resolve later if an existing **guard-caught** condition naturally occurs:

Guard: **“You dropped this.”**
Student: **“...THAT'S why?!”**

Do **not** automatically add this to every collision or game-over condition. Do **not** change guard-off settings or invent a capture mechanic to justify it. Do **not** include this payoff in the 12-second opening. Treat as a later optional extension after core intro is stable.

## 8. IMPLEMENTATION APPROACH — FASTEST SAFE PATH

1. **Audit** current source and runtime readiness in a short report; continue automatically.
2. Create a **single isolated cinematic sequence** or existing equivalent using real project assets. Use technical placeholders for missing minor animations or card details, **mark them clearly**.
3. Implement six shots and precisely defined camera movement and framing for portrait; reuse the existing camera framework if safe.
4. Implement simple prop drop/pickup and guard/student acting; prioritize readable silhouette and pass handoff over facial polish.
5. Integrate first-Play, SKIP, one-time state, Replay Intro, and a real gameplay camera+input takeover, without altering player physics or world routes.
6. Run Unity import/compilation, Play Mode tests if available, actual timing capture, safe-area checks and natural/skip/replay regressions.
7. Fix defects found; report measured evidence. If Unity runtime access is unavailable, implement compile-ready assets/configuration where possible and clearly state what was not executed.

Do not create a lengthy planning PDF, extra alternative script, multiple competing prototypes, new gameplay systems, or unrelated environment work.

## 9. ACCEPTANCE TESTS — MUST REPORT PASS/FAIL/UNTESTED

### Cinematic
- Six shots in correct order, durations totaling **12.0 seconds**; no unintended extra cuts.
- Card visibly falls and is recovered; guard's intention is evident; student misses that information.
- Character acting, eye lines, reaction, screen direction, and camera movement are readable on mute.
- Portrait layout keeps heads, hands, yellow pass, and captions visible.
- No shot exceeds 3 seconds. No overlong loading gaps or start title delay.

### Runtime and gameplay
- Starting a new first-time game shows intro; normal completion takes player into a real running game.
- SKIP at ~0s, ~4s, ~9s, ~11.9s takes user to the **same valid result** and never launches twice.
- Subsequent Play bypasses intro. Replay Intro is accessible and returns to menu without starting a run.
- No duplicate player, AudioListener, active cameras or UI; normal follow camera doesn't pop or teleport on handoff.
- Gameplay input, jumping, sliding, lane switching, pickup, collision, scoring and existing settings behave as before.
- Guard-off-by-default is preserved. No changes to Relic economy, Museum, missions, achievement progress, saves or skin selections.
- Pause, quit, app focus loss, scene cancellation, and failed-preload fallback do not strand input or UI.
- Project's existing relevant checks pass; real target-device FPS and APK claims only if actually measured/built.

### Preservation
- All protected assets and landmark placements unchanged, with backups and focused diffs documented.
- No Git commit or push unless requested.

## 10. REQUIRED DELIVERY REPORT

Give a concise final report containing:

1. **Exactly what works** (not what was merely planned).
2. **Actual files/scenes/prefabs changed**, with reasons and version/backups.
3. **Actual shot/timeline timings** and available screenshots, Unity scene captures or test footage.
4. Play, Skip, Replay, pause/cancel, and gameplay handoff test outcomes.
5. Missing assets or provisional animation details, clearly identified.
6. Remaining issues and precise manual validation steps if no Play Mode/device access.
7. School-defense note: *the fictional pass is an important lost belonging; the humor is the student misunderstanding a helpful guard. The inciting incident explains the chase but is not a commentary on exam-permit rules or school discipline.*

## 11. NO-QUESTION EXECUTION MANDATE

**Do the work now.** Do not ask for permission to inspect, select ordinary cameras, tune shot positions, place captions, reuse approved prefabs, choose an available Unity animation approach, or continue from the audit into implementation. Make reasonable, reversible decisions and move forward.

Ask for **one concise, consolidated approval** only when truly necessary for a destructive change, a protected asset, an unsafe save migration, or a substantially different story/character identity. If blocked on that one decision, continue all independent safe tasks and document the blocker.

**Definition of done:** A student taps Play, watches (or skips) a visual 12-second misunderstanding in which a guard tries to return a fictional yellow Student Pass, enters working Malolos Rush gameplay without a scene/camera/control glitch, and can replay the intro later without harming any game progress.
