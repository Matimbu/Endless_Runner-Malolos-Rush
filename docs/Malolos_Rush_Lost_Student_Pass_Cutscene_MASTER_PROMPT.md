# MALOLOS RUSH — 12-SECOND OPENING CUTSCENE MASTER EXECUTION PROMPT
## The Lost Student Pass / The Great Misunderstanding
### For Claude Code and Codex — execute, don't interview me

## ROLE AND MISSION
Act as the Unity technical director, cinematographer, animator, gameplay-integrator, and QA engineer for the **existing** Malolos Rush mobile endless runner. **Build a polished, functional, skippable 12-second opening cutscene** that directly transitions into gameplay. This is an implementation assignment, not a request for brainstorming or a long planning-only response.

**Premise:** A student accidentally drops a **fictional yellow Student Pass** outside school. A well-meaning security guard notices, picks it up, and rushes to return it. The student misreads the approach, panics, and runs. The guard is helpful, not a villain; the comedy is the misunderstanding, not school policy.

**Creative approvals already decided:** use the fictional yellow pass, a short silent-readable comedic premise, **12.0 seconds total**, Rounded Style 03 art, six cinematic shots, optional subtitles and sound, and a match transition into the existing rear-follow runner camera. Choose routine implementation details yourself.

## 1. REQUIRED READ-ONLY AUDIT FIRST
Read project instructions, using the CURRENT installed versions as the authority:
- `CLAUDE.md`
- `docs/NEXT_SESSION.md`
- `docs/CODEX_CORE_CHECKPOINT_2026-10-24.md`
- `PERFORMANCE_DEBUGGING_HISTORY.md` before any scene loading, spawning, or run/reset changes
- Current `ART_DIRECTION.md` / `ART_DIRECTION(3).md` and the actual Rounded Style 03 target concept image
- Existing gameplay, startup/menu flow, player/guard art and rigs, camera, animations, audio, save, game-over, and cutscene/Timeline systems

Inspect actual files, component names, existing packages, and current scene ownership. Older documents can be outdated; prefer newer explicit decisions and actual installed state. Preserve current assets, user scene hand-edits, scene GUIDs, data, settings, and all protected work. Never modify the Cathedral position, original Robinzons logo, or `09_Cement_Mixer`. Do not change the route or trigger a route rebuild. Do not git commit/push.

Perform a **brief audit** and choose the smallest safe integration. **Continue to implementation automatically**; do not ask the user to approve routine architecture, shot choices, UI placement, or placeholders.

## 2. CINEMATOGRAPHY POLICY — CORRECT TERMINOLOGY
There is **no universal film rule** requiring a shot to end at 9 seconds or a scene at 12 seconds. For this game, use a **PROJECT-SPECIFIC editorial limit**:
- **Total opening runtime:** target 12.0 seconds, hard cap 12.0 seconds from first picture to gameplay input becoming active (except actual loading failures, which must be handled gracefully).
- **Individual shots:** mostly 1.5–2.3 seconds; none longer than 3 seconds for this opening.
- **Six shots**, alternating wide/close/medium/subjective/tracking/rear follow as storyboarded below.
- **Escalating cut rhythm:** readable setup, then faster reaction and flight.
- **180-degree rule / consistent screen direction:** define the line of action and keep student and guard screen positions/movement consistent; only cross it with a motivated continuous camera move.
- Match direction, eye lines, and key character positions across cuts. Keep essential information centrally framed for portrait mobile display.
- Do not introduce extra intro-logo holds, black gaps, long dissolves, decorative filler, or a 12-second fade-out after the 12-second cutscene.
- This cutscene contains a *sequence of six shots*; don't mislabel each shot as a whole story scene.

**Silent-viewing test:** someone who hears no dialogue should still clearly understand: dropped pass -> guard retrieves it -> student sees guard -> student mistakenly bolts.

## 3. LOCKED 12-SECOND SHOT LIST (DIRECTOR'S STORYBOARD)
| Time | Duration | Shot / framing | On-screen action & animation | Sound / caption | Edit / purpose |
|---|---:|---|---|---|---|
| **0.0–2.3s** | 2.3s | Side medium-wide at school entrance, slightly low angle; gentle track with student | Student walks away, adjusts backpack, **yellow Student Pass slips out and falls in clear view**. Keep the dropping action readable. | Backpack rustle + light paper/plastic tap. No long text. | Establish place and inciting incident. |
| **2.3–4.0s** | 1.7s | Insert close-up on ground/pass; tilt to guard's hand | Guard steps into frame, picks up the yellow pass. A glance connects student to item. Pass reads **STUDENT PASS**, fictional generic graphics, no real school exam-permit design. | Pickup sound. | Clarify guard's good intention to the audience. |
| **4.0–5.7s** | 1.7s | Low-angle medium of guard, then short push-in | Guard looks up and starts running toward student, waving pass naturally; not aggressive. | Guard: **“Hey! Wait!”** with subtitle if voiced. | Establish urgency and friendly misunderstanding. |
| **5.7–7.9s** | 2.2s | Student POV or over-shoulder reverse with guard approaching; fast close-up reaction | Guard appears suddenly large because of perspective and speed. Cut or push to student's startled face. | Student: **“What did I do?!”** Subtitles timed to be readable. | Show subjective panic, not an actual attack. |
| **7.9–10.0s** | 2.1s | Side tracking then three-quarter rear | Student bolts; guard follows holding pass, attempting to explain. Student begins moving into the route. | Footsteps accelerate; guard starts **“You dropped your—”** (optional, cut off by movement). | Transition the misunderstanding into the chase. |
| **10.0–12.0s** | 2.0s | One motivated camera swing/blend into **existing gameplay rear-follow camera** | Student reaches normal run framing; hand control and runner state to existing gameplay controller when ready. Brief **MALOLOS RUSH** title can appear without covering hazards. | Short musical sting / existing start cue. | Gameplay begins **at 12.0s or earlier**, no loading screen. |

**No excessive dialogue:** if spoken lines cannot be fitted naturally and readably, keep only “Hey! Wait!” and communicate the student's panic through facial animation. Prefer visuals over rushed captions. The actual dropped pass must be visible to the audience, but not clearly visible to the fleeing student.

## 4. ART, CHARACTERS, ASSETS
- **Rounded Style 03**: rounded friendly miniature forms, subtle bevels, smooth silhouettes, matte color treatment, appealing warm lighting, mobile-efficient low-poly geometry. Not voxel, visibly sharp faceting, photorealistic, or generic AI slop.
- Reuse the **actual approved student and guard** models, rigs, materials, and animation clips wherever compatible, WITHOUT modifying their originals. Do not change the playable character's collider, controls, equipment, or skin selection.
- Pass: a small **fictional yellow Student Pass** with clear title and optional fictional SKI-style generic academic iconography **only if consistent with existing branding rules**. Avoid STI trademark, actual exam permit layout, real student name, photograph or private student data. A simple prop is sufficient.
- School entrance: reuse existing approved entrance/background assets; if it is not safely available in game flow, use a small isolated stage with existing art. Do not build an entire new school.
- Guard motion should be enthusiastic and funny, but **not threatening**. No violence or humiliation of school staff.
- Animations: walk, backpack adjustment, pass drop, pick-up, glance, start sprint, student look-back / panic, fleeing sprint. Reuse existing clips or create minimal custom animation; label temporary poses honestly.
- Camera and lighting: reuse installed Unity tools (Timeline/Animator/Cinemachine if present). Do not install unnecessary packages.
- Use clever framing and animation to minimize new modeling.

## 5. IMPLEMENTATION & STATE MANAGEMENT
- Prefer a **separate lightweight introductory cutscene setup** (or isolated Timeline/stage), referencing existing prefabs, rather than rebuilding the main gameplay scene.
- Wire startup from the appropriate existing menu / New Run flow. **First-time intro by default**, with **Skip** and a **Replay Intro** entry in an existing suitable menu (without redesigning it). If the user taps Play on later launches, start gameplay normally unless they choose to replay.
- Preserve pause behavior, touch controls, existing camera, selected skin, saved settings, and scene lifecycle.
- Cutscene uses isolated visual character instances or carefully controlled animation that cannot affect the active run's physics, input, spawner, obstacle collisions, or save economy.
- Skipping must route through the **same finalization path** as natural completion. No double-start, repeated transitions, duplicated player instances, duplicated UI, or camera left in wrong mode.
- If the scene is unloaded, disabled, interrupted, or restarted, restore input, cameras, audio, cursor/touch state, timescale, and temporary objects safely.
- Preserve existing guard behavior. In particular, **do not enable the gameplay guard/chase globally if it is currently disabled by default**. The guard may appear in the intro without changing game mechanics. Existing shield, revive, coins/Relics, museum, historical quizzes, power-ups, mission progression, etc. must remain intact.
- Do not introduce a real exam permit rule, institutional punishment, or a mechanic requiring a yellow pass for access to a quiz.
- Store only a small **intro seen/skip preference** with existing persistence. Do not reset or migrate unrelated saves.
- Optional game-over payoff **only if compatible and non-invasive**: where player is actually caught by guard, show a 2–4 second skippable reveal (“You dropped this.” / “...That’s why?!”), but **do not** present that as the cause of unrelated collisions, and **do not delay the main intro** or require its completion for the first milestone. If compatibility is uncertain, defer payoff and report it as optional.

## 6. SOUND / SUBTITLES / ACCESSIBILITY
- Keep sound light: pass drop, guard steps, student sprint, short energetic transition sting. Reuse licensed/project-owned sounds where available; do not pull copyrighted media without approval.
- Subtitles must remain readable in portrait mode, high contrast, with safe areas and visibility time suitable for the line. If voice-over assets don't exist, use subtitles + animation, no blocking question.
- Mute and reduced-motion settings, if already present, should be respected. Avoid flashing/rapid strobe transitions.
- The viewer should understand the plot on mute; add captions only where they help.

## 7. QA AND ACCEPTANCE
Test and record evidence for:
1. All six shots play in the intended order.
2. The intro runtime is **at most 12 seconds** in working conditions; no dead air before gameplay.
3. Pass visibly falls, is retrieved, and the guard holds it while calling to student.
4. Student's panic is readable but not portrayed as justified fear of malicious guard.
5. Screen direction and cut continuity stay intelligible.
6. Shot composition/text remain readable in the actual portrait device aspect/safe area.
7. Final camera aligns with gameplay follow camera without noticeable teleport/pop.
8. Existing runner movement and obstacle systems work after natural finish and after SKIP at early/mid/late points.
9. Replay Intro works without altering museum, skins, currency, save, progression, or run state.
10. Exiting or pausing during playback doesn't strand the player or leave leftover objects.
11. No prohibited original assets altered; no unrequested route/spawner modifications.
12. Existing project tests and appropriate Unity Play Mode checks pass, or exact blockers are reported. Performance claims require actual measurement.

Record actual timeline captures/frame screenshots and tests. Do not claim an APK or verified device FPS without building/testing it.

## 8. LOW-QUESTION AUTONOMY POLICY
**Do not ask the user to choose camera angles, prop size, exact sound, facial expression, routine file locations, Timeline versus Animator, placeholder use, or whether to continue after an audit.** These decisions are supplied above or can be inferred from the existing project.

Choose safe reversible defaults, work with files actually present, and continue through a working milestone in this run. Ask only if a truly destructive/irreversible modification, protected-asset change, or major new story/art identity requires explicit permission. If blocked by missing content, use labeled technical placeholders and continue building the underlying functionality.

Do not edit the same scene or files concurrently with another coding agent. If both Claude Code and Codex participate, assign separate ownership or use isolated working copies and hand off changes safely.

## 9. IMPLEMENTATION ORDER (DO, THEN REPORT)
1. Inspect live project/docs/assets briefly; summarize constraints without stopping.
2. Implement a working 12-second cutscene timeline, camera direction and transitions using existing assets.
3. Add/prepare the small fictional yellow pass prop and required gestures/animation placeholders.
4. Hook into existing startup with skip / first-time play / replay, preserving game state.
5. Test natural completion, multiple skip points, replay, mobile portrait legibility, and start-of-run behavior.
6. Fix integration bugs and document exact changed files, evidence, timings, any temporary assets, and unresolved limitations.
7. Defer optional game-over punchline if unsafe or out of scope.

## 10. DEFINITION OF DONE
**A player can open Malolos Rush, watch or skip the complete 12-second visual story, understand the funny lost-pass misunderstanding, enter actual endless-runner gameplay smoothly, then replay the intro later—without breaking the existing game.**

Deliver working Unity assets and integration, not just a storyboard or explanation. Explain what was implemented versus mocked or deferred. No git commit/push. Begin now.
