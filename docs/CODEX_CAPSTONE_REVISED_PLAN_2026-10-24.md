> **Status — 24 October 2026:** DON said go and the proposed Barasoain P2 is now implemented. Read `../Capstone_Quiz_Revision_P2_v01_codex_version/CLAUDE_HANDOFF.md` and its test checklist. The plan below is the approved design record. Subsequent P1/P3/P4/P5/P6 work remains deferred until separately approved.
# Revised capstone brief — understanding and next phase

Received 24 October 2026. `REQUESTED_BRIEF.md` is the user's supplied document, not a record of implemented features. The six unchanged PNGs in `References/` are outfit design references, not models or a request to generate new models immediately.

## Understanding

- Preserve the educational loop already installed. Reuse `RelicSetDefinition`, `RelicRunProgress`, `RelicQuizCard`, `GameManager`, `AlbumRouteScreen` and MalolosUI; do not introduce a second LandmarkSet manager or rewrite world scenes.
- Adopt the revised brief in phases: three-choice teaching-based quiz, timed/Relaxed modes, richer run summary, seven educational landmarks, later Ledger/streak and delicacy/power-up work.
- Each skin is one complete outfit. Hats, hair, accessories, clothes and shoes belong to that set. No cross-set mixing, no separate cosmetic unlock rewards. References suggest Student, ceremonial uniform, festival prince, farmer, Katipunero and Barong sets. Names/price/unlock conditions and rigged assets are not yet decided.
- Keep the rounded art direction and Takbo UI. The draft sheets' faceting does not automatically supersede the established rounded target. STI Malolos is now explicitly allowed by the user; use a real logo only if supplied/authorized.

## Completed before this new brief

Barasoain three-piece pickups, taught facts, four-choice quiz after revive, +500 before score saving, separate permanent Album unlock and real-photo story card; nine educational preview commands in Unity's top menu. Legacy nine-piece data remains intact. The route still has its original eight display stops; only Barasoain has a new playable set.

## Proposed next coding phase: align the existing Barasoain quiz and Game Over with revised P2

Files to change under `Assets/MalolosRush/`:

1. `Scripts/RelicSetDefinition.cs`: support the approved three-choice data and the list of facts each question tests; preserve the current set ID and existing serialized data. Keep team review flags; avoid a second SO schema or contradictory review fields.
2. `Data/RelicSets/RelicSet_Barasoain_v01.asset`: use the supplied Barasoain facts/questions only, flagged VERIFY for team sign-off. Relic names can be attached to the same three indices; no new 3D model generation in this phase.
3. `Scripts/UI/RelicQuizCard.cs`: A/B/C choices, header RELIC SET COMPLETE, 15s visible timer, timeout correction, Relaxed mode, existing teaching recap for every fact required by the selected question, correct/incorrect feedback. Keep button and Continue guards, safe area and Takbo styling.
4. `Scripts/UI/SettingsScreen.cs`: add Relaxed mode to the existing settings screen.
5. `Scripts/GameManager.cs`: retain crash -> revive -> quiz -> +500/unlock -> final save, expose the run result needed by the existing GameOverCard. Handle timeout exactly like a wrong answer. No duplicate banking or save migration.
6. `Scripts/UI/GameplaySkin.cs` (`GameOverCard`): add the Barasoain x/3 + QUIZ PASSED / INCOMPLETE-RESETS section and ALBUM button, keeping Retry/Menu. Do not fabricate lap or food totals before those systems exist.
7. `Editor/UIPreview.cs`: update the existing quiz previews and add timed/relaxed/timeout + Game Over relic-summary examples with disposable state.

One small new settings helper if needed: `Scripts/QuizSettings.cs`, new key `MalolosQuizRelaxed_v1`. No existing key is renamed/deleted. Existing `RelicStoryUnlocked_v1_*` remains the permanent story store.

## Risks and decisions already identified

- The old four-choice validator and layout both require coordinated changes; changing only the SO would silently disable quizzes. Teach-first currently tracks one fact per question; the supplied first Barasoain question combines Congress and Republic facts, so all tested facts must be presented before it becomes answerable.
- Timer must pause while the app is backgrounded, while teaching recap is visible and after answering. It must work with run timeScale=0. Relaxed mode must survive relaunch through its new key.
- The revised seven-landmark roster differs from the existing eight route stops. Preserve route geometry and old IDs; a later P3 pass must map the new educational nodes and add fog/seals without moving the Cathedral. Santa Isabel and STI content have TBD fields; keep them unavailable for quizzes until supplied, never invent answers.
- The new brief overrides the earlier deferred legacy-unlock rule. In the next P3 pass, a read-only adapter should count a complete old 9/9 mask as unlocked while never modifying/migrating the old key. Existing single-pickup relic flags must not automatically count as complete 9/9.
- Max two quizzes/multiple sets remains later work because current gameplay deliberately supports one Barasoain set. Food currency, Kalesa and streak multipliers remain P4/P5; do not intermingle coins with delicacies.
- The user's content is supplied material, not verified history. Retain VERIFY as requested; any claim outside that content needs explicit review. Existing sourced Step 3 text is recorded in its handoff and is not silently replaced here.

## Subsequent phases after separate approval

- P1 follow-up: zone-aware tracker, 2.5s two-line fact toast through existing toast presentation, lap HUD once a reliable loop event is connected.
- P3 follow-up: seven-story data-backed map nodes, fog/seals, stacked portrait photo comparison, read-only complete 9/9 compatibility, unlock animation.
- P4: Ledger and Knowledge Streak.
- P5: Kalesa, glowing food power-ups and separate delicacy currency.
- P6: remaining verified landmark sets, missions/tutorial and polish.

## Tests for the proposed next phase

Crash at 2/3; correct/wrong/timeout; recap interruptions; no timeout in Relaxed mode; foreground/background timing; revive acceptance/decline/timeout; repeated answer/Continue; bonus applied once before high-score saving; Game Over Album/Back; new setting reload; old masks/coins/skin unchanged; portrait clipping and preview no-save checks. Device cold-start and actual touch-size checks remain required before defense.

## Approval boundary

The supplied brief says: “Before coding each phase: list files you will add/change, data structures, and risks. Wait for \"go\".” The above is the concrete next phase for approval. No revised-phase implementation or six new skin models have been claimed or started.

