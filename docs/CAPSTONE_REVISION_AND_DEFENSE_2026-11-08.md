# Malolos Rush capstone revision and scope defense

Prepared 8 November 2026 and corrected after the proponents confirmed that the current game has no quiz. `QuizSettings.Enabled` explicitly returns false. Three-piece collection directly unlocks the story; retained quiz classes and variable names are legacy implementation, not current player features. This comparison connects the June proposal to the current working project and the supplied final manuscript template. Keep the central objective: develop and evaluate an Android endless runner that presents Malolos culture through locally grounded gameplay.

Implementation evidence supports the changes below. Suggested reasons are arguments for the proponents to review, not a record of adviser approval or proof of the team's original intentions. Source code establishes implementation, not successful testing on every phone.

The current Capstone 2 requirements baseline is `docs/Capstone2/REVISED_REQUIREMENTS.md`: 67 requirements with individual IDs and acceptance checks. The updated manuscript is `docs/Capstone2/Malolos_Rush_Capstone_2_Revised_Requirements.docx`. These replace the earlier twelve broad summary groups; the original REQ001–REQ113 remain the proposal baseline for scope-change traceability.

## Source documents

- Original proposal: `D:/Documents/STI - SCHOOL/3 - BSIT - 32C/CAPSTONE/AFTER REVISION JUNE.docx`. The Desktop shortcut points to an unavailable redirected user path; this is the existing original document at its old D drive location.
- Final manuscript template: `D:/Downloads/FT-CRD-191-00_IT_IS_Capstone_Project_Manuscript_Template(2) (1).docx`.
- Proposal locators below use numbered nonempty paragraphs in document order, including table paragraphs. They are reproducible extraction locators, not printed page numbers.
- The template's highlighted instructions describe manuscript requirements. They are reference material, not authorization to alter the game or invent research results.

## What changed and how to explain it

| Area | June proposal | Current project and manuscript action | Suggested defense explanation |
| --- | --- | --- | --- |
| Opening story | Student accidentally triggers a fire alarm and runs after a misunderstanding, P0081–0085. | `Scripts/Intro/OpeningCutscene.cs` describes a dropped yellow student pass, a helpful pursuing guard, and the student's misunderstanding. Current `Duration` is 8 seconds. Rewrite Game Story and related figures. | We preserved the fictional chase while using an ordinary lost-item misunderstanding. This supports the runner premise without making emergency equipment part of the joke. The short opening also gets players into gameplay quickly. Confirm this rationale with the team. |
| Map and movement between landmarks | Straight-path, distance-triggered visual zones; actual road turns and geographic movement excluded, P0074, P0105–0108, P0164–0165. | Authored route and corner systems exist in `Editor/MalolosRoute.cs`, `PathTurnTrigger.cs` and `RoadSpawner.cs`. Describe a stylized route informed by actual street order with automatic turns and repeating laps. Verify the final zone names/order against the final build. | We added recognizable spatial continuity to strengthen local identity while retaining compressed distances and a controlled runner path. This is still not navigation software or a surveyed reconstruction. |
| Five power-ups | Cobra Energy Drink, Coin Magnet, Motorcycle, Crowd Evasion, Ambulance; all timed, P0078, P0093, P0123–0124. | `PowerUpManager.cs` presents Inipit Rush, Ensaymada Magnet, Kalesa, Salakot Shield and Singkaban Festival. Shield is a consumable one-hit protection, not a timed effect. Update descriptions, icons, mechanics and tests. Legacy enum names remain in code for compatibility. | We kept the five gameplay roles while making their presentation more specific to local food, transport, clothing and celebration. The shield gives a clear single-use protection rule. Do not describe old enum names as the visible final design. |
| Relics and rewards | Eight individual zone relics unlock skins and achievement points, P0127–0137. | `Data/RelicSets` defines seven three-piece collection sets; `RelicRunProgress.cs`, `RelicAlbumProgress.cs` and `RelicWallet.cs` support collection, direct story unlocks and tokens. Update the requirement and reward tables. | We connect collection completion directly with optional heritage content. Road zones, collection sets and Museum entries are different counts. |
| Historical content | Brief slow-motion labels only; quizzes and full lessons excluded, P0168–0172. | Album progress and Heritage Reels exist. Describe short facts, directly unlocked story cards and optional Museum reels. The interim quiz is disabled. | Optional stories add context beyond landmark labels while keeping the runner free of graded historical questions. This is not proof of educational effectiveness. |
| Account and network scope | No login, online profile or online leaderboard; local data only, P0179–0182. | `Scripts/Leaderboard/` contains account, online score and cloud-save systems. `docs/CLOUD_SAVE_DEPLOYMENT_2026-11-06.md` records deployed database rules and explicitly unfinished authenticated phone checks. Rewrite the old exclusions. | Guest play preserves local access; connected features support account-linked scores and recovery. Explain internet requirements separately for sign-in, leaderboard access and synchronization. Verify guest and signed-in offline behavior before promising either. |
| Data responsibilities | SQLite for structured records, relics, skins and achievements; PlayerPrefs for simple settings, P0097–0103, P0137–0139. | SQLite remains in `Leaderboard/ScoreDatabase.cs` for run records. Relic unlocks, wallet, wardrobe ownership and Ledger use PlayerPrefs, including JSON records; cloud-save integration adds synchronization. Revise the data dictionary and architecture. | We retained structured score storage and used small local key/value records for progression. The paper should describe each actual storage responsibility rather than claim all progression resides in SQLite. |
| Menu and progression screens | Main Menu, Settings, High Score, Game Over, Retry and Achievements, P0140–0154. | Current scripts include Museum/Album, Ledger, missions, wardrobe, profile and connected settings. Update the storyboard, user guide and navigation diagram to final visible screens. | These screens make discovery, rewards and account state accessible outside the fast runner session. Use screenshots from the final build rather than early mockups. |
| Display options | No adjustable frame rate or graphics configurations, P0161. | `UI/SettingsScreen.cs` has 30/60 FPS selection and other display controls. Remove the blanket exclusion and document the supported controls. | Configurable settings allow players to choose a suitable presentation for their device. A 60 FPS option is not proof of sustained 60 FPS performance. |
| Guard and accessibility | Guard pursuit throughout every run; no full landmark pause, P0120, P0151, P0171. | Development notes document guard-off practice and pause-at-landmark options. Confirm final names, accessibility and availability in the release build. Distinguish developer Test Run from normal play. | Optional assistance lets players inspect heritage content and practice. Keep the standard chase rules clear and explain whether assisted runs affect scores and progression. |
| Spawn design | Rule-based vehicles, road hazards and extended obstacles, P0117–0121. | Curated patterns, safety validation, spacing and road-specific restrictions are documented in `docs/SPAWNING_OVERHAUL_2026-11-07.md` and implemented in `Scripts/Patterns/`. | Predictable action rules and adequate escape routes support fair reactions. Curated randomness also allows us to restrict objects to suitable roads. This remains rule-based logic, not machine learning. |
| Android minimum | Android 8.0 or above, P0101. | `ProjectSettings/ProjectSettings.asset` currently sets minimum SDK 25 and ARM64. Decide whether the study retains an Android 8.0 support baseline or validates a broader baseline; align requirements with the actual evaluated devices. | A build setting defines installation eligibility. The tested support range must be justified by the devices actually evaluated, not inferred from successful installation. |

## Removed or reduced items that matter in the defense

Do not use the single label “removed” for replacements, features never implemented, and postponed work. These cases require different explanations.

| Item | Classification and evidence | Defense wording to review |
| --- | --- | --- |
| Fire-alarm incident | Replaced by the student-pass opening, not removal of the chase story. | We retained the fictional misunderstanding and chase while changing the incident that starts it. |
| Original power-up identities | Replaced by the five local themes, with changed shield mechanics. The gameplay system remains. | We improved the connection between the power-ups and the game's cultural setting. |
| Eight individual relic design | Reworked into collection sets and direct story rewards. Some legacy save compatibility remains. | We redesigned progression to connect collectible completion with contextual content rather than cosmetic collection alone. |
| Post-run quiz | Retired interim experiment; `QuizSettings.Enabled` is false. The June proposal already excluded quizzes. | Completing a set unlocks the story directly. The current study evaluates experience and awareness perceptions, not quiz performance or objectively tested historical learning. This is not a removed June deliverable. |
| U-turning vehicles | Explicitly excluded from random spawning by the 7 November spawning record; originally promised at P0118. | We reduced lateral traffic behavior to keep required reactions readable within the three-path runner. This is a proposed design justification; confirm it with playtest evidence. |
| Moving motorcycle obstacles | The spawning record reports no moving motorcycle prefab; originally listed at P0117. Do not confuse this with the retired Motorcycle power-up identity. | State that this obstacle was not delivered in the evaluated version. Use demonstrated schedule or asset constraints if these were the real reason. Do not invent a performance result. |
| Maintenance-worker moving obstacles | The current record restricts construction objects to suitable patterns; it does not prove every promised worker obstacle is implemented. | Audit the final build. A background worker model alone does not satisfy a functional pedestrian obstacle requirement. |
| Fruit spill and marching-band random hazards | Removed from random pools; several larger props were made scenery-only. See the spawning overhaul. Festival power-up dancers are a separate feature. | We separated environmental decoration from interactive hazards so objects with collision consequences are easier to recognize. Confirm using final captures and testing. |
| Santa Isabel and Marcelo del Pilar world collection | Deferred, not established as permanently removed. Both set assets currently have `roadZoneIndex: -1`; five other sets have zone bindings. Museum content does not establish in-run availability. | These collection sets are defined but not currently placed on the runner route. Either finish and test them or explicitly delimit the evaluated version to available sets and list the rest as future work. Adviser acceptance of a reduction is not evidenced here. |
| Separate photograph puzzles | Development checkpoint says deferred; the inspected June scope does not explicitly promise this mechanic. | Present as a later idea not delivered, unless another approved revision made it mandatory. Do not claim it was removed from the June scope. |
| Mixing separate cosmetic pieces | Simplified to complete outfit sets in the development checkpoint. June already excludes advanced customization at P0177. | Whole outfits keep the cosmetic scope bounded. This is not proof that advanced customization was removed from the approved June requirements. |
| SQLite | Retained for run records; the allocation of other data changed. | Do not defend “removing SQLite.” Explain the actual division between SQLite, PlayerPrefs and cloud saves. |
| Offline core and local scores | Retained in architecture, expanded with connected features; real-device offline flows still need confirmation. | Explain a local core with network-dependent services, rather than saying offline support was removed or everything works offline. |

## Scope wording for the new version

The following is proposed manuscript text. Finalize the supported devices, included landmark collection sets and evaluated build before adopting it.

Malolos Rush is a single-player, portrait-oriented Android endless runner developed using Unity and C#. It presents a stylized Malolos-inspired route through three-path movement, automatic forward running, jumping, sliding, traffic and road hazards, collectible coins, and a fictional guard chase. Its route uses recognizable streets and selected landmarks while adapting their dimensions and road layout to the requirements of runner gameplay. Obstacle generation uses curated patterns and rule-based difficulty progression.

The game presents five locally themed power-ups, character outfits, landmark collection sets, short contextual facts, and a Museum containing story content and short heritage reels. Completing a three-piece set directly unlocks its story. No quiz is active in the current game. The evaluated scope includes only collection sets and content accessible in the final test build. Incomplete world placements and unverified content are identified separately as future work.

Local run records are maintained in SQLite, while settings and progression use Unity PlayerPrefs and serialized local records. The application also includes Google account integration, online leaderboard functions, and account-linked cloud saves. Network access is required for connected services. The guest gameplay flow and the behavior of signed-in accounts during connection loss must be reported according to final device tests.

Evaluation will involve selected STI College Malolos students and will address gameplay engagement, immersion, cultural relatability, perceived tourism or heritage awareness, usability, and satisfaction. These perception measures do not independently establish long-term learning, increased tourist visits, or historical expertise.

## Boundaries to retain

- No multiplayer gameplay, GPS guidance, augmented reality, travel booking, or full tourism-guide functions.
- No claim of an architecturally exact, geographically measured city reconstruction or realistic traffic simulation.
- No machine-learning guard or vehicle behavior; explain authored rules.
- No claim that the game replaces formal lessons or official heritage resources.
- No generalization from selected STI respondents to all tourists, residents or Filipino players.
- No long-term learning or tourism-impact claim without a corresponding study.
- Confirm the final build before retaining the original no-advertising/no-real-money-purchase restriction. In-game currency purchases are different from monetization.
- Separate deliberate scope exclusions from research limitations such as limited participant coverage and untested device diversity.

## What to revise in the supplied manuscript template

| Template section | Work needed |
| --- | --- |
| Title and approval pages | Use final-project wording, verified proponent/adviser/panel names and actual dates. Do not carry proposal approval signatures or dates forward as final approval. |
| Abstract | Write after results are available; the template recommends 150–350 words. Include purpose, approach, actual participants, measured results and supported conclusion. |
| Project Context and Purpose and Description | Retain the localized-game problem and update the actual awareness features. Verify the existing external citations before reuse. |
| Objectives | Make each objective match a delivered feature or measured evaluation construct. Add revised learning-content and connected-service objectives if included in the final evaluated scope. |
| Scope and Limitations | Use the change matrix above; identify the final build and available landmark sets. Retain the no-quiz boundary and revise obsolete exclusions for login, cloud services and display controls. |
| Review of Related Literature Studies Systems | Rewrite around cultural awareness, heritage representation, engagement and relevant local games. Keep only necessary historical context. Remove programming formulas and coding discussion from RRL. Recheck authors, dates, source existence and relevance. |
| Technical Background and Requirements | Document the actual Unity version, Android baseline, SQLite/PlayerPrefs/cloud split and network dependencies. Preserve original requirement IDs in a traceability appendix and label each retained, revised, added, deferred or unmet. |
| Design and Development | Replace obsolete route, story, data and flow diagrams. Include run → failure/revive → direct collection/story processing → final result flow and account/save flow. Describe actual development activities and evidence. |
| Results and Discussion and Testing | Report executed tests, devices, outcomes and unresolved defects. Separate code/editor checks, Android tests and respondent evaluation. Do not convert historical passing checks into proof that the present version passes. |
| Prototype and Implementation Plan | Use final screenshots and installation steps; cover guest play, sign-in, synchronization states and recovery guidance. |
| Conclusion | Answer each objective with actual findings. Place deferred placements, content review and device coverage in justified recommendations. |
| References and Appendices | Reconcile cited works with references. Include the instrument, consent/recruitment materials where required, actual test records, guide, requirements traceability and this scope-change record. |

## Defense questions and suggested answers

**Why did you change the approved scope?** We retained the Android runner and local-awareness objective. We revised the story, cultural presentation and discovery mechanisms, and expanded optional connected services. The change record identifies which requirements changed and which deliverables remain incomplete. These revisions still need to be reconciled with adviser and panel requirements.

**Did you remove features just because they were difficult?** We should explain each change separately. Some were replacements that better supported the local theme; others narrowed interactive hazards; unfinished items must be acknowledged as unfinished. Schedule, performance and usability reasons should be supported by actual records rather than asserted after the fact.

**Why no quiz in the current version?** The current design focuses on running, collection and optional heritage viewing. Three-piece completion directly unlocks a story. A quiz existed as an interim experiment but is disabled, and the June proposal already excluded quizzes. This is a scope decision, not evidence that testing proved quizzes ineffective.

**Why add online functions to an offline game?** The revised architecture distinguishes local gameplay from account-linked services. Connected services support scores and saved progress; their internet requirements and tested offline behavior must be clearly disclosed.

**Are all seven collection sets available?** Not according to the inspected assets: Santa Isabel and Marcelo del Pilar have no road-zone binding. We must either deliver and test those placements or limit our evaluated scope explicitly.

**Did you remove SQLite?** No. It stores local score records. Settings and several progression records use PlayerPrefs, with separate cloud synchronization for supported account progress.

## Evidence required before finalizing the paper

1. Identify the exact commit and APK used for respondent testing. Later code changes must not be described as evaluated by earlier respondents.
2. Record adviser/panel acceptance of material scope reductions and additions; this comparison does not supply approval.
3. Audit original REQ001–REQ113 against the final build, including survival-time and zone fields in run history, score formula, guard feedback and unavailable obstacle types. Record partial delivery rather than silently deleting requirements.
4. Verify final landmark roster, set availability, direct story unlocks and source credits. Reels with historical review flags are not automatically verified history.
5. Run actual phone tests for guest access, sign-in, leaderboard submission, save restore, connection loss and account changes. The 6 November deployment note explicitly leaves authenticated upload, Play and two-device restore unverified on a real phone.
6. Measure performance and launch time on named supported devices. The earlier requirements record includes 30 FPS and a five-second launch target; code settings alone do not satisfy these.
7. Finalize participant count, sampling approach, questionnaire, scoring and actual results. Do not fabricate values or write positive conclusions in advance.

## Repository evidence map

- `docs/CAPSTONE_SCOPE_AND_REQUIREMENTS.md` — saved proposal requirements REQ001–REQ113; cross-check against the supplied original.
- `Assets/MalolosRush/Scripts/Intro/OpeningCutscene.cs` — revised story and current opening duration.
- `Assets/MalolosRush/Scripts/PowerUpManager.cs` — actual power-up behavior; legacy enum comments can be outdated.
- `Assets/MalolosRush/Scripts/Leaderboard/ScoreDatabase.cs` — local SQLite schema.
- `Assets/MalolosRush/Scripts/Leaderboard/CloudSave.cs` and `CloudSaveData.cs` — synchronization implementation.
- `Assets/MalolosRush/Scripts/RunLedger.cs`, `RelicAlbumProgress.cs`, `RelicWallet.cs`, `SkinShop.cs` — progression storage responsibilities.
- `Assets/MalolosRush/Data/RelicSets/` — collection definitions and road bindings.
- `Assets/MalolosRush/Scripts/QuizSettings.cs` — authoritative disabled quiz flag; `GameManager.cs` processes completed sets without showing a question.
- `Assets/MalolosRush/Scripts/HeritageReels/` — Museum/reel implementation.
- `docs/CODEX_CORE_CHECKPOINT_2026-10-24.md` — historical implementation and deferred-content record; later code may supersede it.
- `docs/CLOUD_SAVE_DEPLOYMENT_2026-11-06.md` — deployed-service evidence and explicit test limitations.
- `docs/SPAWNING_OVERHAUL_2026-11-07.md` — obstacle exclusions, scenery restrictions, traffic policies and pattern changes.
- `Assets/MalolosRush/Scripts/UI/SettingsScreen.cs` and `ProjectSettings/ProjectSettings.asset` — actual display controls and build settings.
