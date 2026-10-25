# Claude handoff: Barasoain quiz and score flow — Step 2, v01

Installed 23 October 2026 (Asia/Manila) in `C:/Users/DON/Endless_Runner` after DON selected "Proceed with Step 2: quiz and scoring."

## Result

Crash → existing affordable revive offer → decline or timeout → quiz when the Barasoain set is 3/3 → answer feedback → Continue → add +500 for a correct answer → save final score/high score and bank run coins → existing Game Over panel/leaderboard.

An accepted revive continues the same run and preserves the set. An incomplete set skips the quiz. The existing caught-animation delay remains before the quiz when no revive offer is shown. Existing coin scoring, guard bonus, revive costs and leaderboard code remain in use.

## Changed files

- `Assets/MalolosRush/Scripts/GameManager.cs`: ResolveGameOver coroutine now waits for the quiz; FinalizeScoreAndShowGameOver performs the existing score/economy writes afterward. HasFinalizedScore guards against duplicate finalization. Public read-only ActiveQuiz, LastQuizBonus and LastFinalScore expose the result. Revive callbacks reject repeated/stale actions.
- `Assets/MalolosRush/Scripts/RelicSetDefinition.cs`: adds question ID, linked fact index, prompt, four distinct choices, correct-choice index and review status. Validates question configuration.
- `Assets/MalolosRush/Scripts/RelicRunProgress.cs`: adds in-memory QuizResolved/QuizPassed and one-result-per-run recording. No permanent unlock/save writes; flags reset with the next run.
- **New:** `Assets/MalolosRush/Scripts/UI/RelicQuizCard.cs`: Takbo-style four-choice modal, taught-fact selection, compact fact recap, answer lock, correct/wrong feedback and Continue. It never saves scores or grants permanent rewards itself.
- `Assets/MalolosRush/Data/RelicSets/RelicSet_Barasoain_v01.asset`: two linked draft questions; existing facts and IDs are retained.

No scene edits or new manager objects were needed. The card is built at runtime under the existing gameplay Canvas. MainMenu and GamePlay scene file hashes are unchanged, as are RelicManager, GameplaySkin, AlbumRouteScreen and SkinCatalog.

## Learning/content behavior

The first question tests the opening date already taught by piece 0. The second tests the Constitution drafter already taught by piece 1. Selection prefers questions whose linked fact completed its readable interval during this run. Other questions are not selected while a taught question is available.

If a player collects 3/3 and crashes before any question-linked fact finishes, the quiz first displays one collected fact for two foreground/unpaused real-time seconds, records its presentation, then enables the corresponding question. The compact recap works while gameplay time is frozen. This avoids testing unseen material and avoids dropping an otherwise complete set's quiz.

Both questions and all three facts remain **VERIFY**, displayed as "VERIFY - TEST CONTENT." No team historical approval was inferred. Candidate sources remain the [NHCP Aguinaldo marker](https://philhistoricsites.nhcp.gov.ph/registry_database/emilio-aguinaldo-y-famy-malolos/) and [NHCP Church of Barasoain registry](https://philhistoricsites.nhcp.gov.ph/registry_database/church-of-barasoain/). Distractor choices are quiz alternatives, not additional historical claims.

Choosing an answer locks all four buttons. Feedback highlights the correct choice and shows the linked fact; wrong answers add no bonus. Continue completes the quiz and hands the outcome to GameManager, which awards at most 500 points and finalizes the run once. Until Continue, the run's final score/coins are not committed. Leaving or terminating an unresolved quiz does not grant its pending bonus; this step does not add crash-recovery journaling.

## Preserved/deferred decisions

Legacy RelicManager.CollectRelic behavior and legacy unlock keys are unchanged. Existing nine-piece Album masks are untouched. QuizPassed is per-run only. **Permanent Album unlocking and the three-piece Album display belong to Step 3**; no permanent unlock is granted in this step.

Multiple completed sets, unlock migration, Ledger/lap statistics, food currency, Kalesa and food power-ups remain deferred. Coins remain shop/revive currency. DON's complete-outfit skin rule remains recorded: do not mix cosmetics between skins. No skin or wardrobe implementation changed here.

The existing chunky Takbo kit, fonts, navy outlines, beveled blue/green/red buttons and rounded cards were reused. No new image/model assets or world edits were introduced.

## Backup and validation

Delivery root: `C:/Users/DON/Blender Projects/ChatGPT/Barasoain_Quiz_Step02_v01_codex_version/`.

`Backups/` contains exact pre-edit copies of the three changed scripts and the set asset. `Source/` contains installed sources, the set-asset snapshot, question-install command and Editor-only test commands. Do not blindly rerun the install command over existing questions. `Validation/RESULTS.md` documents seven passing scenarios, the focused recap-layout check, screenshots and test limits. Test wallet/high score values were restored; no test leaderboard records were submitted.

## Editor checklist

1. Collect only 2/3, crash and decline/finish revive: no quiz and no quiz bonus.
2. Collect 3/3 and read pickup facts. Crash and decline revive: four choices appear before Game Over; the question tests a presented fact.
3. Choose correctly: one choice is accepted, +500 is shown, then Continue saves the combined final score and shows Game Over.
4. Repeat with a wrong answer: the correct answer/fact is shown; Continue finalizes without a quiz bonus.
5. Tap answer/Continue repeatedly: no duplicate reward, coin banking or quiz result.
6. Accept a revive with 3/3: keep the set, pay the normal cost, continue running; quiz waits until the run finally ends. Also allow the revive offer to time out.
7. Crash immediately after rapidly obtaining all pieces: the brief fact recap precedes its question, and answer buttons are unavailable during teaching.
8. Retry or Menu → Play: pieces and quiz flags reset. Existing legacy relic/Album progress and selected skin remain intact.

No APK, Git commit or push was made. The earlier testing APK does not include Steps 1 or 2.
