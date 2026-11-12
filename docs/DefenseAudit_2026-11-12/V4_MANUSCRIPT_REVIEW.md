# Review of the latest Malolos Rush manuscript

Reviewed 12 November 2026, Asia/Manila. Authoritative current paper for this review: `D:/Downloads/Malolos_Rush_Capstone_2_Revised_Requirements_v4.docx`, supplied by the user. This supersedes the earlier audit's identification of the local November 8 working manuscript as the latest paper. The original June proposal remains the baseline for original REQ001–REQ113 traceability; v4 is the current final-paper candidate, not proof of approval of every scope change.

Read-only review of 1,086 nonempty document paragraphs, all tables, and embedded-picture metadata. Locators below count nonempty paragraphs including table cells; they are not printed page numbers. Text extracts: `Logs/DefenseAudit/manuscript-v4.txt` and `manuscript-v4-tables.txt`. No edits were made to the supplied Word file. This review assesses content and consistency; it does not certify rendered pagination, visual layout or the external validity of every citation.

## What v4 gets right

- P0221 and P0317 distinguish SQLite run records from PlayerPrefs/local progression. P0640 explicitly notes that survival time and landmark history are not established by the existing score schema. **Do not interpret the earlier audit as accusing v4 of claiming all unlocks are in SQLite.** The remaining issue is original-scope fulfillment and approval, not that particular description.
- P0225 distinguishes connected services from unrestricted signed-in offline behavior. This is more accurate than the first proposal's blanket fully-offline promise.
- P0161, P0309 and P0668 consistently describe direct story unlocks and no active quiz. A retired class name is not a missing player feature.
- P0669–0670 disclose reduced obstacle coverage and the limited scope of historical service verification.
- P0373–0375 acknowledge a researcher-developed questionnaire, review needs, N/O responses and valid-denominator handling. N/O is not zero.
- P0164 limits claims to the tested sample/session and avoids claiming historical learning or actual tourist visits.
- P0737–0745 provide a fuller deployment/support plan. A deployment plan remains planned work until the corresponding records exist.
- Appendix E provides a scope-change record; it does not pretend that the original and revised project are identical.

These are strengths in the paper. A disclosed limitation or change is not automatically a software pass, a completed study result, or an approved reduction.

## Priority findings in v4

| Priority | Finding and exact locator | Required action |
|---|---|---|
| Critical | **Survey structure and reporting structure disagree.** P0373 and Appendix B P0797 onward specify six experience domains, four items each. P0228 and P0729–0736 request mean tables for five requirement types: functional, nonfunctional, operational, security/data handling and cultural/scope. | Use the actual administered instrument and its real scoring plan. If those six domains were surveyed, report their results accurately. If five requirement-type tables are required, establish which actual measured items belong in them and justify the mapping, or supply separate appropriate evidence. Do not invent security ratings or rename unrelated engagement items as technical compliance. A player-perception mean cannot certify access-control enforcement. Resolve the format with the adviser/panel using the real instrument. |
| Critical | **Results are still absent.** P0675 has build/test placeholders; Table 17 P0682–0703 has actual-result placeholders; Table 18 P0712–0726 has phone/measurement placeholders; P0731–0736 are insertion markers instead of computed tables. | Insert real execution records and the actual survey computation output. Preserve counts, missing/N/O handling, distributions, summaries and conditions. If evidence is not available, report the limitation and seek the appropriate academic decision; never estimate positive findings. |
| Critical | **Abstract and conclusions remain unfinished.** P0069 still has respondent/date/version/findings/conclusion markers. P0749 and P0751 still ask for actual findings and objective conclusions. | Complete these last, using the real Results chapter. Do not use the expert's 15 strengths and 17 issues as respondent counts or questionnaire means. |
| High | **Current game does not match v4's claimed guard feature.** P0069, P0166, objective P0175, scope P0203, requirement P0400, flow P0637 and task P0792 describe guard pursuit/feedback. Unity read-only check and authored GamePlay both confirmed `guardEnabled=False`. | Decide whether a normal chase mode must actually be delivered. If retained, implement/configure and verify it with safe test saves; if intentionally out of scope, obtain the real decision and revise every affected objective, requirement, diagram and questionnaire/task claim. Merely retaining guard source files does not demonstrate a playable normal chase mode. |
| High | **Original methodology commitments still need reconciliation.** V4 P0314 calls development iterative. P0367 leaves sampling/count blank; P0370 leaves exposure duration/stop rule blank. Original proposal P0385–0388 specifies four GDLC phases, at least 30 purposively selected students with prior mobile gaming, two complete runs and interpretation bands. | Explain real iterative work within GDLC if accurate, or record the approved methodological change. Fill actual recruitment/session details and distinguish intended counts from completed valid responses. The six domains with four items each fit the original three-to-five-item range; the unresolved issues are actual execution and changed reporting structure. |
| High | **Build identity and acceptance evidence are incomplete.** P0201, P0358, P0675 and Table 18 are unfinished. The latest inspected APK predates the local Ensaymada interaction patch; the APK was built from a dirty working tree. | Freeze a candidate after retesting blockers. Record APK hash/version/date, complete source snapshot/configuration, phone conditions and actual outcomes. A commit alone does not identify the exact existing APK source. Do not label target 30/60 FPS as measured FPS. |
| High | **Cultural accuracy remains a review obligation.** P0255 and P0665 acknowledge content review. Inspected assets still have historical-review flags. | Keep the source/claim/reviewer record and source excerpts for the content actually accessible in the evaluated APK. Institutional links and an animation do not automatically certify every factual caption or historical reconstruction. |
| Medium | **Visual evidence remains incomplete, with different locations from the old draft.** V4's figure list contains only Figures 1–2. Two embedded picture references were found; Appendix C P0934, P0937, P0940, P0943, P0946 and P0949 still request screenshots/video/database/restart/authenticated evidence. | Insert or link genuine final-build evidence in the register. The earlier audit's statement about four old figure placeholders must not be copied as a v4-specific finding. Do not present the two diagrams as final gameplay screenshots. |
| Medium | **Planned and completed study language is mixed.** P0069 says evaluation is planned and then uses “The final evaluation involved” with blank values. P0730 says values are taken from a computation file, but no values/file were supplied with v4. | Use the tense supported by actual study status. Include the genuine computation file if it exists elsewhere; the current document does not establish that the computation was completed. |
| Medium | **Front matter and hand-over details remain unfinished.** Early paragraphs contain official/name/date/acknowledgement fields; participant information and deployment responsibilities contain future arrangements. | Complete only verified information, check the actual required signatures, and confirm who owns distribution, service maintenance and support. Treat the rollback/reinstallation paragraph as a plan requiring a tested data-preservation procedure, not a guarantee. |

## Rubric reassessment using v4

| Criterion | Points | V4 assessment |
|---|---:|---|
| Software/System | 30 | More accurate scope and architecture descriptions, but guard mismatch, pickup retest and final-device evidence remain. A paper change does not itself change software behavior. |
| Methodology | 10 | Thoughtful instrument limits and data-handling guidance; incomplete actual procedure and original-GDLC reconciliation; six-domain/five-type scoring mismatch needs resolution. |
| Results and Discussion | 10 | Better placement of a prototype description and proposed requirement-type mean tables, but no populated final results in the supplied file. |
| Conclusion | 10 | Sensible claim boundaries; outcome-dependent findings/conclusions remain insertion fields. |
| Writing | 10 | Clearer scope/data/deployment organization. Missing evidence, placeholders, tense and instrument/reporting consistency still need completion; visual pagination not certified here. |

**No defensible numerical grade can be assigned from this file alone.** The improvements should be recognized, but the paper is still a working final-manuscript candidate rather than a complete evaluated-results report.

## What changes in the earlier audit

1. Use this v4 file as the current paper; keep the June proposal for original-requirement comparison.
2. Keep the findings about the unrelated HR test sheet, original guard/Exit/storage/online-scope changes, final-build testing and uncompleted outcome evidence.
3. Recognize that v4 already describes several architecture and scope changes honestly. The issue is whether the changes were accepted and actually verified, not whether every old feature name must be restored.
4. Replace older paragraph references with the v4 locators above. Replace the old four-screenshot-placeholder finding with Appendix C's current evidence register.
5. Add the newly identified survey-to-results mismatch to the immediate pre-defense checklist.

## Recommended completion order

First reconcile the actual administered questionnaire and required results format, then obtain the real computation/test evidence. In parallel, resolve the guard feature decision and retest the pickup issue before freezing a candidate. Complete Results, objective-linked Conclusion and Abstract in that order; finish the screenshot/evidence register, front matter and rendered proofread afterward. Do not fabricate response data, passing test outcomes or adviser approval to make the document appear complete.

The original 113-item register and 118 proposed acceptance cases remain available in this audit folder. Their NOT RUN statuses were not changed by receiving v4.
