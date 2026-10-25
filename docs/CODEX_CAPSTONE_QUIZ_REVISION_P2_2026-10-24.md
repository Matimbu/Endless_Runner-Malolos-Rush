# Claude handoff — revised P2, 24 October 2026

The user approved the exact next-phase plan with “go”. This phase aligns the existing Barasoain P2 with the newly supplied three-choice brief. Keep the rounded art and Takbo kit; each skin remains one complete outfit, with no cross-set cosmetics. The six skin sheets are references preserved separately; no new models were created here.

## Installed files

Relative to `Assets/MalolosRush/`:

| File | Change |
|---|---|
| `Scripts/RelicSetDefinition.cs` | `QuizChoiceCount=3`, validation for three unique choices, `requiredFactIndices` plus the existing `factIndex` fallback, optional three relic names. Existing fields/set ID retained. |
| `Data/RelicSets/RelicSet_Barasoain_v01.asset` | Exact supplied Barasoain facts and two three-choice questions, all VERIFY. Congress/Republic question requires facts 0 and 2; Constitution question requires fact 1. Names: Congress Bell, Constitution Page, Church Facade Stone. Existing icon/Album render/photo/source fields retained. No new pickup meshes. |
| `Scripts/UI/RelicQuizCard.cs` | Existing card upgraded to A/B/C, RELIC SET COMPLETE header, a 15s bar/label, sequential teaching for every missing required fact, timed/Relaxed behavior, timeout/wrong/correct feedback and one-shot answer/Continue guards. No score/save/unlock calls inside this UI. |
| `Scripts/QuizSettings.cs` (new) | `MalolosQuizRelaxed_v1` int preference, default false; setter saves this new key only. |
| `Scripts/UI/SettingsScreen.cs` | Real RELAXED MODE toggle, scrollable rows on short phones, adjusted row/hint bounds. Existing music/sound/mute/FPS controls remain. Editor preview toggles are visual only. |
| `Scripts/GameManager.cs` | Exposes final distance/run relic state; retains existing quiz -> +500/unlock -> final save ordering. Adds guarded Album opening from finalized Game Over and a callback to the original Heritage Relics catalogue. |
| `Scripts/UI/GameplaySkin.cs` | Reuses GameOverCard and original score/coin/best/retry/menu objects. Adds distance, run relic status and ALBUM. Fits/animates the taller card to safe height. Editor-only preview uses dummy values. |
| `Scripts/UI/RelicSetHUD.cs` | Necessary text-fit correction: the supplied longer facts use two lines in a taller card, rather than being ellipsized and incorrectly counted as fully taught. Tracker/queue/timing behavior otherwise retained. Zone-aware/toast redesign is still deferred. |
| `Editor/UIPreview.cs` | Existing states use three-choice data. Adds Quiz/Relaxed - No Timer, Quiz/Timeout, Game Over/Incomplete Relics and Game Over/Quiz Passed. Disposable state, no real saving. |

## Runtime contract

One Barasoain set per run remains deliberate. Each quiz randomly selects one of the two configured questions. Every required fact must have been collected and shown for its full teaching interval before answers are accepted. The new two-fact question gets sequential recap cards if the crash interrupted those pickup facts. The question timer starts afterward at 15s, runs with timeScale=0, pauses on application pause/lost focus, and stops after answering. Resume discards the first frame's delta so background time is not charged.

Timeout records UI `TimedOut=true`, `SelectedChoice=-1`, `IsCorrect=false`; the correct answer turns green and the taught facts are shown. Wrong selections turn red. Both wait for Continue. GameManager then records the per-run quiz result; correct still adds exactly +500 and calls the existing separate story unlock helper before final score/high-score/coin banking. Duplicate answer, Continue, EndGame and Album-open calls are guarded.

New preference only: `MalolosQuizRelaxed_v1` (0/1). Story key remains `RelicStoryUnlocked_v1_barasoain_three_piece_v1`. No old key rename or migration. `RelicManager.CollectRelic`, `RelicUnlocked_*`, `AlbumPieceMask_v1_*`, shop/revive coin semantics and complete-outfit skin selection are unchanged.

Game Over statuses: no pieces -> No relics this run / FIND A SET NEXT RUN; 1–2 pieces -> INCOMPLETE - RESETS; complete set with failed/timed-out quiz -> QUIZ NOT PASSED - RESETS; correct -> QUIZ PASSED. New runs reset only run state. Distance is the existing rounded travelled-metre distance passed into EndGame; it is not the total score. No lap/food totals are fabricated before their systems exist.

## Content boundaries

Facts/questions were copied from the user's supplied revised brief, not marked as verified by this implementation. Review enums remain VERIFY. Existing NHCP URLs are research pointers, not evidence that team review is complete. Question IDs are now `barasoain_congress_republic_v2` and `barasoain_constitution_v2`; the stable set/save ID is unchanged. Existing Album history/photo remain as delivered in Step 3.

## Validation and recovery

See `Validation/RESULTS.md` for the final measured outcomes and limitations. Sources of all checks are preserved. Native portrait UI renders are in Validation; Settings has a real Game view capture.

Unity initially reported compilation pending without starting a build; bringing the Editor forward let it finish the import. Computer-use skill was used for window inspection/recovery only, not to change security settings. Later tests explicitly simulate foreground/pause messages because the user can keep using other applications. A real 15s countdown was measured with unscaled runtime updates; Relaxed was left for >15s. A pre-existing Settings title/chrome overflow diagnostic is outside the new row checks; native capture remains readable. Measured text-fit issues in the affected frame-rate hint and Game Over score were fixed.

Test wallet/high-score/story/preference values were captured before any probe and must be restored exactly, including whether each key existed. Legacy flags/masks and equipped skin are checked against that fresh snapshot. Leaderboard submissions are disabled only in runtime test objects so no test scores go into SQLite. Test helpers never belong in Assets. Do not reuse stale SessionState snapshots in a later session.

## Still deferred

Seven-landmark map/fog/seals and read-only 9/9 compatibility are the next separately approved P3 follow-up. Current map still has its original eight display stops and existing three-piece story behavior. Max-two-set quizzes, Ledger/streak, Kalesa, delicacy currency, missions and additional verified sets remain later phases. P1 zone-aware tracker/lap HUD/toast integration is also not silently implemented. No APK/device cold-start/performance claim.
