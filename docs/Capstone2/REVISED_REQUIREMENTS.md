# Malolos Rush revised requirements

Prepared 8 November 2026 against the current project and the proponents' confirmed no-quiz direction. These 67 requirements define the proposed Capstone 2 acceptance baseline. Each acceptance check still requires recorded evidence from the exact evaluated APK; source inspection alone does not establish a passing test. Material changes from the June proposal remain subject to adviser and panel resolution.

Identifiers distinguish the revised baseline from the original REQ001–REQ113. MR-F identifies functional requirements, MR-N nonfunctional requirements, MR-O operational requirements, MR-S security and data-handling requirements, and MR-C cultural-content requirements. The original IDs remain available for scope-change traceability.

### Functional Requirements for Movement and Run Flow

| ID | Requirement | Acceptance check |
| --- | --- | --- |
| MR-F001 | The game shall move the runner forward automatically during an active run. | Start a normal run; forward movement begins without a held movement control. |
| MR-F002 | The player shall change to the available path on the left using a left swipe. | Test from every path; no movement beyond the left boundary occurs. |
| MR-F003 | The player shall change to the available path on the right using a right swipe. | Test from every path; no movement beyond the right boundary occurs. |
| MR-F004 | The player shall jump using an upward swipe to clear designated low obstacles. | Test a valid jump and a mistimed jump against the same obstacle type. |
| MR-F005 | The player shall slide using a downward swipe to pass designated overhead obstacles. | Test a valid slide and a missed slide; collision behavior follows the obstacle's rule. |
| MR-F006 | The normal chase mode shall pursue the runner with a fictional guard and provide pursuit feedback. | Observe pursuit and its feedback before and after a qualifying mistake. |
| MR-F007 | A designated stumble hazard shall apply its stumble and guard-pressure response. | Contact the hazard; verify the configured stumble rather than treating every contact as identical. |
| MR-F008 | An unprotected terminal collision or guard catch shall end active running. | Trigger each condition; verify the failure flow and stopped active run. |
| MR-F009 | The revive flow shall resume the same run when an eligible revive is accepted, or proceed to completion when declined or expired. | Test acceptance, refusal and expiry; check cost, distance and progress against the configured rules. |
| MR-F010 | Retry shall start a fresh run with reset session counters and preserved permanent progress. | Retry after a completed run; check new session values and retained ownership/story progress. |
| MR-F011 | The player shall return from results to the main menu and start another run. | Complete repeated result-to-menu-to-play cycles; no duplicate player or carried-over session state appears. |

### Functional Requirements for Route and Road Content

| ID | Requirement | Acceptance check |
| --- | --- | --- |
| MR-F012 | The route shall connect its authored streets and corners without requiring free steering. | Complete the evaluated route; automatic turns retain the intended running direction. |
| MR-F013 | Reaching the route loop boundary shall begin the next lap without resetting total run distance. | Cross a lap boundary and compare total distance and lap records. |
| MR-F014 | The run shall increase challenge according to its configured distance progression. | Observe specified progression checkpoints and compare the configured speed or pattern tier. |
| MR-F015 | Road content shall use authored patterns and placement rules that preserve their intended action choices. | Audit enabled patterns and observe safe-run cases; record any unavoidable obstruction as a defect. |
| MR-F016 | Traffic and hazards shall follow the road-specific direction, placement and exclusion rules of the evaluated build. | Check the frozen road-profile roster, including oncoming/same-way lanes and restricted areas. |
| MR-F017 | Collecting a coin shall update the current run's coin count and apply the configured scoring or wallet rules. | Collect a known number of coins; reconcile HUD and completion records. |

### Functional Requirements for Power Ups and Scoring

| ID | Requirement | Acceptance check |
| --- | --- | --- |
| MR-F018 | Inipit Rush shall provide the configured temporary speed and coin-score benefit. | Compare movement and coin scoring before, during and after the effect. |
| MR-F019 | Ensaymada Magnet shall attract eligible nearby coins while active. | Compare coin pickup inside and outside the configured attraction area and after expiry. |
| MR-F020 | Kalesa shall activate the configured temporary ride, speed and protection behavior. | Observe mounting, active effects, expiry and return to ordinary running. |
| MR-F021 | Salakot Shield shall protect against one eligible hit and then be consumed. | Trigger one protected hit followed by a separate hit; verify it is not an ordinary timed effect. |
| MR-F022 | Singkaban Festival shall present its festival effect and clear eligible hazards according to its configuration. | Observe activation, eligible clearing, visual duration and cleanup. |
| MR-F023 | The HUD shall distinguish active timed power-ups from available one-hit shield protection. | Compare HUD states during activation, timed expiry and shield consumption. |
| MR-F024 | Final score shall use the evaluated build's documented distance, coin and applicable bonus components. | Calculate an expected result from a controlled run and reconcile the recorded total. |
| MR-F025 | The result screen shall display the final score, distance and coins, together with supported progression information. | Compare the visible result with the completed session records. |

### Functional Requirements for Discovery and Progression

| ID | Requirement | Acceptance check |
| --- | --- | --- |
| MR-F026 | Available landmark sets shall track their three distinct pieces during the run. | Collect each piece and repeat one piece; verify the distinct-piece count. |
| MR-F027 | A completed available landmark set shall unlock its story directly when completion is processed. | Complete a set from a fresh state; access its story without a question screen. |
| MR-F028 | Set rewards shall follow the documented first-completion and repeat-completion rules without unintended duplication. | Repeat completion and completion-screen processing; reconcile token and story records. |
| MR-F029 | The player shall open available stories and reels through the Museum or corresponding Album interface. | Test accessible and locked entries from the normal player menu. |
| MR-F030 | Closing a story or reel shall return to the intended screen and preserve unrelated player progress. | Open, play and close content repeatedly; compare progress before and after. |
| MR-F031 | The wardrobe shall distinguish owned, purchasable and unavailable whole outfits. | Review each available state and attempt a purchase with sufficient and insufficient currency. |
| MR-F032 | Equipping an owned outfit shall apply that outfit and preserve its selection after restart. | Equip, start a run and restart; verify the selected appearance and ownership. |
| MR-F033 | The Ledger shall display supported exploration and run-progression records. | Complete specified progression actions and reconcile the visible Ledger entries. |
| MR-F034 | Missions shall show their configured progress and grant an eligible claim only according to their reward rules. | Test incomplete, eligible and already-claimed mission states. |

### Functional Requirements for Records and Settings

| ID | Requirement | Acceptance check |
| --- | --- | --- |
| MR-F035 | The local score interface shall show stored scores and the applicable personal best. | Finish controlled runs and compare the displayed records and personal best. |
| MR-F036 | SQLite run records shall retain the supported player name, score, coins, distance, timestamp and owner association. | Inspect a saved test run after restart and reconcile the stored fields. |
| MR-F037 | Music, sound-effects and mute settings shall change the corresponding audio and persist locally. | Adjust each control, verify playback and reopen the game. |
| MR-F038 | Available frame-rate, graphics, shadow and haptic settings shall apply their selected behavior. | Change each exposed option and verify its visible effect or saved setting; FPS targets are measured separately. |
| MR-F039 | The opening-story setting shall control opening playback, and Skip shall release the player into the intended run state. | Test setting on/off, natural completion and Skip; normal gameplay begins without retained intro objects. |

### Functional Requirements for Connected Services

| ID | Requirement | Acceptance check |
| --- | --- | --- |
| MR-F040 | Google sign-in and sign-out shall show the current account or guest state. | Complete both actions on an Android phone and compare the visible identity. |
| MR-F041 | The online score service shall submit eligible scores and retrieve its supported leaderboard view when connected. | Use an authenticated test account; confirm submission and returned score data. |
| MR-F042 | Cloud-save controls shall show synchronization status and support the configured account restoration flow. | Upload and restore an approved test profile on separate devices; reconcile supported records. |
| MR-F043 | Guest and signed-in account progress shall remain associated with their intended profiles during identity changes. | Switch between a guest and two test accounts; check wallet and unlock separation. |
| MR-F044 | Interrupted or conflicting account operations shall display an actionable state without silently reporting success. | Interrupt connectivity and trigger a controlled conflict; check status and preserved progress. |

### Nonfunctional Requirements

| ID | Requirement | Acceptance check |
| --- | --- | --- |
| MR-N001 | The evaluated game shall target sustained gameplay of at least 30 FPS on the declared supported devices. | Record sustained frame-rate samples, test duration, settings and device details; document dips and failures. |
| MR-N002 | The evaluated build shall target an interactive main menu within five seconds of launch under the declared test conditions. | Define launch start and interactive endpoint, record repeated cold/warm trials, and report actual times. |
| MR-N003 | Essential menu and HUD information shall remain readable and actionable within the tested portrait screen areas. | Check declared resolutions, safe areas, text clipping and access to controls. |
| MR-N004 | Selecting 30 or 60 FPS shall set the requested frame-rate target without representing it as a guaranteed device result. | Verify the requested setting and separately record achieved frame rates. |
| MR-N005 | Repeated runs, retries, route laps and Museum visits shall complete without crashes or duplicate session objects during the declared stability test. | Execute the predeclared cycle count and duration; retain errors and outcomes. |
| MR-N006 | Interactive hazards, collectibles and background scenery shall be visually distinguishable during tested play. | Review final captures and task observations; log ambiguous objects and collision expectations. |

### Operational Requirements

| ID | Requirement | Acceptance check |
| --- | --- | --- |
| MR-O001 | The application shall be distributed as a portrait Android ARM64 APK within the declared evaluated support range. | Record actual installation/launch results; distinguish minimum SDK 25 from the devices formally supported by the study. |
| MR-O002 | The verified guest gameplay flow shall support local running and records without requiring online leaderboard access. | Test a clean guest session with networking unavailable and record any setup dependencies. |
| MR-O003 | Authentication, online scores and synchronization shall identify their connection requirements and unavailable-service states. | Test online/offline transitions for each service; do not infer account behavior from the guest test. |
| MR-O004 | Supported local settings, score records and progression shall persist across normal application restarts. | Save known states, close normally and relaunch; compare supported values. |
| MR-O005 | The evaluation package shall identify its APK version, code commit, hash, content roster and configuration. | Confirm that every test and respondent session references the same frozen package or a documented replacement. |

### Security and Data Handling Requirements

| ID | Requirement | Acceptance check |
| --- | --- | --- |
| MR-S001 | Shared research files, player-facing diagnostics and published captures shall exclude passwords and authentication tokens. | Inspect the final evidence package, screenshots and shared logs for credential exposure. |
| MR-S002 | Account-linked reads and writes shall enforce the intended account ownership rules. | Run authenticated and unauthorized test cases against the approved test setup; retain actual outcomes. |
| MR-S003 | PlayerPrefs shall not be represented as encrypted storage, and research identifiers shall be separated from public score names. | Review the data dictionary and evaluation procedure against actual storage behavior. |
| MR-S004 | Save restoration and identity changes shall prevent unintended currency duplication or transfer between profiles. | Test repeated restoration and account-switch cases using known starting balances. |
| MR-S005 | Evaluation data collection shall be limited to the approved study fields and use participant codes where possible. | Compare the questionnaire and exported dataset with the approved participant information and retention procedure. |

### Cultural Representation and Scope Requirements

| ID | Requirement | Acceptance check |
| --- | --- | --- |
| MR-C001 | Landmarks, local groups and cultural imagery shall be presented respectfully. | Complete content review and record corrections or unresolved concerns. |
| MR-C002 | The student-pass chase shall be identified as fiction rather than an actual school incident. | Review the opening, guide and manuscript for consistent fictional framing. |
| MR-C003 | The current player flow shall contain no active quiz or required graded history question. | Test ordinary runs, collection completion and story access; no quiz screen or quiz instruction is shown. |
| MR-C004 | Historical statements in evaluated stories and reels shall have recorded sources and a completed review status. | Audit each accessible entry against its source and approved caption; unreviewed claims are revised, withheld or explicitly identified. |
| MR-C005 | Historical statements shall be distinguished from fictional dialogue, compressed staging and reconstructed imagery. | Review captions, story scripts and the content register for that distinction. |
| MR-C006 | The study shall evaluate player experience and perceived awareness without presenting them as proof of historical learning or increased tourist visits. | Check survey constructs, analysis, discussion and conclusions for supported claims. |
| MR-C007 | Claimed playable collections shall be restricted to those obtainable in the evaluated build. | Verify normal world acquisition; unbound Santa Isabel and Marcelo del Pilar sets remain deferred unless completed and tested. |

### Original Proposal Traceability

This is a group-level crosswalk. Each original item still requires its own disposition in the final evidence register; a range does not mean that every original promise is delivered unchanged.

| Original proposal group | Revised baseline | Treatment |
| --- | --- | --- |
| REQ001–013 movement, paths, obstacles and pickups | MR-F001–005, MR-F012–023 | Retain runner actions; revise the obstacle roster and power-up identities. |
| REQ014–023 chase, scoring, zones and showcases | MR-F006–009, MR-F012–016, MR-F024–030 | Retain or revise chase, route and discovery; no current quiz. |
| REQ024–033 local records and run history | MR-F025, MR-F033, MR-F035–037, MR-O004 | Keep implemented records; verify survival-time and landmark-history promises individually. |
| REQ034–052 game over, menus, HUD and settings | MR-F008–011, MR-F023–025, MR-F029–039, MR-N003 | Retain core flow and expand discovery/settings screens. |
| REQ053–056 performance | MR-N001–006 | Retain measurable targets; actual results remain pending. |
| REQ057–066 platform, offline and storage | MR-F036–044, MR-O001–005 | Replace blanket local-only wording with local and connected responsibilities. |
| REQ067–073 personal information and local data | MR-F043–044, MR-S001–005 | Rewrite for account-linked data and research handling; do not claim all records stay local. |
| REQ074–113 respectful representation and awareness | MR-C001–007, MR-N006 | Retain cultural intent and add explicit source, fiction, no-quiz and availability boundaries. |

Removed or deferred scope is recorded separately: the alarm incident and old power-up identities are replacements; the post-run quiz was a retired interim experiment; U-turning traffic and unavailable moving-motorcycle obstacles must be reconciled with the proposal; Santa Isabel and Marcelo world collections remain deferred until verified. Road spawning details must match the final roster because the 8 November development revision supersedes portions of the earlier spawning note.

### Verification Record

For every requirement, record requirement ID, evaluated APK/hash, test case, device or review context, actual result, pass/fail/not-run status, evidence location, tester/reviewer, date, and linked correction/retest. Do not prefill a passing result from the requirement wording. Questionnaire responses support experience findings; they do not replace functional or security verification.
