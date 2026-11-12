# Malolos Rush defense readiness audit

> **Latest-paper update:** The user subsequently supplied `D:/Downloads/Malolos_Rush_Capstone_2_Revised_Requirements_v4.docx` as the current manuscript. Use **[V4_MANUSCRIPT_REVIEW.md](V4_MANUSCRIPT_REVIEW.md)** for current manuscript findings; v4 supersedes references below to the older local working manuscript. The original 113-requirement comparison and unrelated-HR-test-sheet finding remain applicable. In particular, the older four screenshot placeholders are no longer the right v4 locator: v4 uses an input/output evidence register and still contains only two embedded picture references.

**Audit date:** 12 November 2026, Asia/Manila. **Planned defense:** 14 November 2026, based on the user's stated two-day deadline. This is a source/document/evidence audit, not a panel grade or a new final-build acceptance test. The game is demonstrable, but the available evidence does **not** justify saying that every original manuscript requirement passed.

The original proposal is the primary comparison baseline. The revised manuscript explains changes; it does not independently prove those changes were approved. The supplied rubric has **70 points**, not 100. No numerical score is assigned because the panel's judgment, final manuscript, participant dataset and complete final-device evidence are not available.

## Documents actually inspected

- Rubric screenshot provided by the user: Software/System 30, Methodology 10, Results and Discussion 10, Conclusion 10, Writing 10.
- `D:/Documents/STI - SCHOOL/3 - BSIT - 32C/CAPSTONE/AFTER REVISION JUNE.docx`: extracted original REQ001–REQ113 and study method. The filename and project notes identify the proposal copy; no approval/signature verification was performed.
- `docs/Capstone2/Malolos_Rush_Capstone_2_Revised_Requirements.docx`: identified as the latest local working manuscript by `docs/Capstone2/README.md`. Also inspected the older `Malolos_Rush_Capstone_2_Manuscript_Draft.docx`. Findings about unfinished chapters apply to these local copies; a newer submission may differ.
- `D:/Downloads/Test-Cases_Unit-Testing.docx`: all nine test rows inspected, preserving cell boundaries.
- `docs/reports/Eunalink_Alpha_Test_Report_EL-AR-2026-003_2026-11-10.pdf`: all five pages extracted and read. Textual findings reviewed; document signatures/authenticity were not certified.
- Current relevant Unity source/configuration, original/revised scope records, device history, release build notes and historical test records. No historical webpage citations were reverified in this audit.

Text extracts and paragraph locators are retained under `Logs/DefenseAudit/`. Paragraph numbers count nonempty Word paragraphs, including tables; they are **not printed page numbers**. No manuscript, original test document, save, scene or production service was changed by this audit.

## Rubric findings

| Criterion | Maximum | Current evidence | Main vulnerability | What must be ready for the panel |
|---|---:|---|---|---|
| Software/System | 30 | Android Release APK exists; runner, localized power-ups, route, score/persistence, Museum and menus have source implementation. Older expert/Editor tests document working flows. User reports Realme P4 Lite smooth on Low. | Original scope mismatches; pickup defect has only a local source patch; no full exact-build device acceptance matrix; content accuracy review incomplete. | Demonstrate a frozen APK, reconcile original requirements, retest blockers and persistence, and state supported-device limits accurately. |
| Methodology | 10 | Original proposal specifies GDLC and an actual intended evaluation procedure; development history and expert alpha report exist. Revised manuscript describes iterative development and a proposed survey. | Original method versus revised wording not reconciled; no completed student evaluation dataset supplied; HR sheet does not test this game. | Show the actual four GDLC phases with dated artifacts, executed game cases and the real approved participant procedure. |
| Results and Discussion | 10 | Expert alpha report provides 15 positive/neutral observations and 17 issues. Performance history includes older Redmi measurements. | Latest local manuscript still contains participant counts, questionnaire results and discussion placeholders; expert comments are not student survey results. | Present real coded responses, denominators, distributions/summaries, functional results, defect/retest table and objective-linked interpretation. |
| Conclusion | 10 | Local manuscript sets sensible limits on awareness versus learning/tourist visits. | Findings and objective conclusions are still placeholders. | Conclude only from actual implemented/tested functions and collected results; identify unresolved objectives and limitations. |
| Writing | 10 | Revised manuscript has organized sections, appendices, requirements and bibliography. | Bracketed fields, four screenshot placeholders, planned/final tense mixture and scope/count/terminology inconsistencies remain. | Complete verified fields, insert final-build screenshots, align terminology and citations, refresh contents/list fields and proofread rendered pages. |

**Readiness conclusion:** software evidence is substantially stronger than research-completion evidence. More features alone will not solve the four written-study categories, which account for 40 of the 70 points. Missing local evidence is not proof that no work was done elsewhere; bring the newer records if they exist.

## Critical finding about the supplied test-case document

`Test-Cases_Unit-Testing.docx` is an HR/employee-portal example. It contains login/password reset, Admin/Employee roles, announcements, tool accountability, leave approvals, PDF reports, SQL Server password storage and DevExpress. All nine rows say Passed, but none establishes a Malolos Rush result.

Examples of traceability collisions:

| Supplied row | Its claim | What the original game ID actually requires |
|---|---|---|
| TC-AUTH-01 / REQ001 | Login restriction passed | Move left across available paths |
| TC-AUTH-02 / REQ002 | Password reset passed | Move right across available paths |
| TC-ROLE-03 / REQ003, REQ020 | Admin module permissions passed | Jump low obstacles; change landmark environment |
| TC-EMP-04 / REQ004, REQ020 | Employee profile permissions passed | Slide high obstacles; change landmark environment |
| TC-ANN-05 / REQ006–007 | Announcement feed passed | Same-direction traffic lane; center path |
| TC-ACC-06 / REQ008–009 | Equipment accountability passed | Local vehicle obstacles; pedestrian obstacles |
| TC-LEAVE-07 / REQ010–011 | Leave approval passed | Road hazards; collect coins |
| TC-REP-08 / REQ025 | PDF report export passed | Store audio settings locally |
| TC-SEC-09 / REQ026 | SQL Server password encryption passed | Store high score in PlayerPrefs |

Use its **seven-column format only**. Do not transfer its Actual Result or Passed entries. The replacement `GAME_TEST_CASES.md` contains 113 original-requirement cases plus five targeted regressions. Each new case remains NOT RUN until someone executes and records it. Most are integration/system/device/content tests; separately named unit tests should exercise isolated logic such as scoring, revive-cost calculation and distinct-piece deduplication. A table titled Unit Testing does not make phone navigation or manual content review a unit test.

## Original-manuscript mismatches to resolve

The companion `ORIGINAL_113_REQUIREMENT_AUDIT.md` gives exact wording, source paragraph and disposition for every ID. These are the most consequential findings:

| Original promise | Current evidence | Honest disposition and next step |
|---|---|---|
| REQ014–015, REQ035, REQ046: continuous guard chase, harder pursuit, guard catch and proximity indicator | Authored GamePlay has `guardEnabled: 0`; GameManager disables guards and guard-dependent behavior. | Not delivered in the default configuration as originally written. Decide with the adviser whether to retain the guard-off scope or require an implemented and tested mode. Do not enable it untested merely for a demonstration. |
| REQ039: Exit on the main menu | Current design removed Exit after the alpha evaluator's recommendation. | A justified change can be acceptable, but it is not unchanged compliance. Record the decision and relevant review acceptance. |
| REQ031–033: view last-run landmark, survival time and date | ScoreEntry has score, coins, distance, timestamp and owner; no survival-duration field. Current Ledger shows recent run/progression records, but the exact three requested visible fields were not demonstrated. | Evidence gap/possible omission. Find the actual player-visible fields, implement/test what is still required, or document an accepted reduction. A stored timestamp alone is not a visible date. |
| REQ058: fully without internet; REQ067–068: no personal information/local gameplay-only data | Google identity, public username/best score and cloud backups are disclosed in Privacy. | Connected expansion conflicts with blanket original wording. Define and test offline guest play separately from internet-dependent services; update data inventory and accepted scope. |
| REQ064: SQLite unlockable status | Skin ownership/equipment, relic wallet and album progression use PlayerPrefs; SQLite stores run records. | Architecture changed. Do not claim all progression is in SQLite or that SQLite was removed. Provide an accurate storage table and change explanation. |
| REQ053–056: at least 30 FPS, five-second launch, stable later-run performance, midrange optimization | Older Redmi evidence; newer mobile optimization; Realme P4 Lite Low smoothness reported by the user. | No final-device quantitative pass yet. Measure the exact candidate. Five-second launch is a stated target, not an achieved result; preload/warmup work and a three-second minimum loading screen leave little headroom. |
| Original eight-zone/single-relic progression and extended obstacle roster | Collection design now has seven three-piece sets; Santa Isabel/Marcelo assets have `roadZoneIndex: -1`. U-turns excluded from random spawning; moving motorcycle obstacle not established. | Museum availability is not proof of normal world acquisition. Count route zones, playable sets, Museum entries and outfits separately. State precisely which original assets/behaviors were replaced/deferred. |
| REQ092: fictional characters instead of directly representing real people | Runner narrative is fictional; Museum uses named historical figures. | Distinguish fiction in the runner from historical representation in optional content; avoid the blanket claim that every character is fictional. |
| Historical accuracy / respectful representation | Source revision exists, but inspected reel assets retain `historicalReviewRequired: 1`. | Improved citations do not close review status automatically. Retain source excerpts and a reviewer/content register; do not silently clear flags or call every reconstruction verified. |
| Quiz scope | `QuizSettings.Enabled` is false. Original proposal excluded quizzes. | No quiz is not itself an original-scope failure. Retired code names do not make quizzes an active feature. Do not claim quiz results or measured learning. |

## Methodology check against the first proposal

The inspected proposal's **P0385–P0388** states GDLC with **Pre-Production, Production, Testing and Post-Production**. P0388 specifies at least **30 selected STI College Malolos students**, **purposive sampling** targeting prior mobile gaming experience, at least **two complete runs**, adviser questionnaire review, six domains, three to five items per domain, five-point ratings and defined interpretation bands (1.00–1.79 Very Poor; 1.80–2.59 Poor; 2.60–3.39 Fair; 3.40–4.19 Good; 4.20–5.00 Excellent).

The revised local manuscript P0277–0278 uses iterative-development and planned descriptive-evaluation wording; P0330 and P0333 still leave sample and exposure details blank. Iteration can occur within GDLC, but the paper must explicitly connect the real work to the approved phase model. Do not claim a different sample or completed pilot without records. If the actual method changed, show the actual approved change; do not retrofit an invented history.

Prepare one factual evidence table: phase, actual dates, team activity, output file/build and test/review evidence. Use the real session instructions and actual item count. If the original two-run/minimum-30 procedure was not followed, disclose the deviation and seek the appropriate academic decision rather than counting expert observations as respondents.

The proposal uses both Ting and Tham in related-study/evaluation wording. Check author names, in-text citations and bibliography against the actual retained publication before submission; this audit has not externally authenticated those references.

## What the expert alpha report does and does not prove

The 10 November Eunalink report is useful evidence of a completed expert playtest and defect discovery. Pages 2–3 list **15 positive/neutral observations and 17 issues**. These are observations, not 32 respondents, 32 unit tests, a pass rate or a statistically validated survey score. Its general favorable performance descriptions do not identify a full named-device measurement protocol.

Create a 17-row issue response table with report issue number, original observation, code/build change, device retest, outcome and remaining limitation. The project already documents work on mute horns, larger pickups, turn runways, crash animations, intro controls, How to Play layout, preload and performance. Those notes establish development responses; they do not certify all 17 issues are closed on the final APK. Downloadable landmarks and an in-game reporting form are recommendations, not automatically approved original requirements; classify them explicitly instead of promising a rushed new subsystem.

## Build and test evidence boundary

- Current pushed fixes: commit `863458a`. The working tree contains additional preexisting changes and the uncommitted power-up pickup patch.
- Inspected APK: `Builds/Android/MalolosRush-MobileOptimized-20261111.apk`; rechecked SHA-256 `fbba1e7a444c865cb981b4129cac5081ad621fa52b4498004284abbf3216a07f`; 486,259,276 bytes, v0.4.8/code 12, ARMv7 + ARM64 per existing build verification. It was built from a dirty working tree: **do not equate its source state with commit 863458a alone**.
- The Ensaymada/Singkaban pickup patch is local source only, compiled with zero errors in the prior step; it has not been proven in a new phone APK. Retest persistent overlap, player child colliders and pickup preservation during clearing. This is still an open reported defect until retest.
- `Logs/MobilePerformance/safety-checks.txt`: 168 historical mathematical/configuration assertions. This is not 168 Android functional passes.
- `docs/GAME_OVER_EDITOR_FIX_2026-11-11.md`: historical real Editor crash/results/Retry/Menu checks after Canvas restoration. It addresses an Editor-only preview cleanup; it does not establish all Android flow cases.
- User-reported Realme P4 Lite smooth Low gameplay is valuable field feedback. Build identity, Android/RAM, duration, achieved FPS and thermal conditions were not recorded; report it as observation.
- Previous cloud rule/emulator checks and read-only service checks exist; authenticated final-phone upload/restore/account-isolation acceptance remains unevidenced in the inspected deployment record. Do not test with or overwrite real player balances just to produce evidence.
- No new comprehensive Play-mode test was completed during this audit. The read-only Unity check eventually succeeded: out of Play mode, not compiling, GamePlay scene clean, version 0.4.8, minimum SDK25, ARMv7 + ARM64, guard disabled and quiz disabled. This corroborates configuration, not functional acceptance.

## Next two days

| When | Priority | Concrete output |
|---|---|---|
| November 12, first | Resolve academic scope discrepancies with the team/adviser; identify the actual latest submission. | Written original-to-final change table, including guard, Exit, storage, online scope, missing fields/sets and obstacle roster; retain any real approvals. |
| November 12 | Verify the pickup fix; resolve demonstrated blockers, then freeze one candidate APK and source snapshot. | One build/version/hash sheet; preserve prior candidate and saves. Do not keep changing the evaluated build without recording a replacement. |
| November 12 | Run the essential phone sequence below on the actual defense phone and a backup phone. | Executed cases, video/screenshots, defect IDs and explicit remaining NOT RUN items. |
| November 12–13 | Reconcile and analyze actual participant data if collection already occurred. If it has not, contact the adviser immediately about a feasible approved course. | Coded raw file, inclusion/exclusion record, real valid counts, summaries, comments and session conditions. Never fill placeholders with estimated positive results. |
| November 13 | Finish Results and Conclusion from that evidence; replace the unrelated HR test sheet and final-build screenshot placeholders. | Consistent manuscript, four genuine screenshots, executed game test report and objective-to-evidence conclusions. |
| November 13 | Proofread rendered manuscript, rehearse the demo and prepare offline fallback. | Checked contents/pages/citations, charged phones, cables, local APK, local copy of evidence, and an honest list of limitations. |

These are recommended priorities, not automatic reminders, academic approval or a promise that uncollected evaluation can be completed in one day. New cloud features, downloadable content, a quiz, a map expansion or a large visual overhaul are poor uses of the remaining validation window unless explicitly required and already feasible.

### Essential phone sequence before a confident demonstration

1. Record device model, Android/RAM, APK hash, graphics/FPS/audio and developer-mode state. Install the intended candidate without erasing valuable user progress.
2. Cold launch and warm launch with timed endpoints; check guest launch in airplane mode and explain connected-feature limits.
3. Start normally, verify every swipe action, one full route lap, corners/showcases and safe runway; run at least 10–15 minutes with sound on to observe sustained performance and interruptions.
4. Collect every power-up, test Ensaymada during Festival, Kalesa ride entry/exit and shield consumption; watch pickups and timers after reuse.
5. Crash, decline/expire revive, verify score/coins/distance, Retry, second crash and Menu; test pause/resume and lock/unlock interruption.
6. Verify coins/settings/owned outfit/high score survive normal app restart. Test purchases and rewards only on disposable profiles with known balances.
7. Complete a genuinely obtainable set normally, unlock the story without a quiz, play/close a Museum reel and return to running. Check text/sources and phone safe areas.
8. Test account upload/restore only if claimed in the demonstration and using approved test accounts. Otherwise explicitly mark unverified service scenarios and retain offline fallback.

## Statements the panel can safely assess

- “We implemented these functions; this table shows which were tested on this exact APK and which remain unverified.”
- “The original scope changed in these specific ways; here are the reasons and the actual review decisions we have.”
- “Our expert alpha review identified strengths and 17 issues; this log records what we changed and retested.”
- “The family phone test felt smooth on Low; our quantitative device results are shown separately.”
- “Our study measures participant experience and perceived awareness. It does not demonstrate historical learning or increased tourist arrivals.”

Avoid “all requirements passed,” “60 FPS on every phone,” “all data stays local,” “all unlocks are in SQLite,” “all seven sets are collectible,” “all history is verified,” or “the expert report is our 30-student survey” unless the corresponding evidence actually supports that exact claim.

## Deliverables and limitations

- `ORIGINAL_113_REQUIREMENT_AUDIT.md`: all original IDs, exact wording, source locator, evidence and required action.
- `GAME_TEST_CASES.md`: 118 ready-to-execute acceptance/regression cases in the supplied seven-column structure, with honest NOT RUN status.
- This report: rubric-weighted risk assessment, original-methodology crosscheck, invalid-test-sheet finding and two-day priorities.

No new panel score, participant result, academic approval, content certification or final-device pass has been invented. The audit is complete for the supplied/local evidence; missing newer documents and unexecuted device scenarios remain explicit limitations.
