# Google Cloud Save — 5 November 2026

Installed locally in response to DON's Google Cloud Save Master Prompt V3. No commit, push, APK/player build, Firebase deployment, or real cloud save writes. Existing Google authentication, Keystore refresh tokens, leaderboard history, November 5 navigation/menu work and unrelated reel changes are preserved.

## Current status

The implementation and feasible local checks are finished. Production rollout and the two-Android-phone acceptance check are NOT verified. Firebase MCP rule validation returned **Invalid URL** for both rule sources; emulator/rule-language and real authorization checks remain open. The prepared rules are not deployed, so this is not yet a claim of working production cross-device restoration.

## Architecture and files

Added (with Unity .meta files):

- Assets/MalolosRush/Scripts/Leaderboard/CloudSave.cs — persistent per-account local state, conditional restoration/activation/upload, recovery copies, retry and lifecycle handling.
- Assets/MalolosRush/Scripts/Leaderboard/CloudSaveData.cs — raw whitelist capture/apply, strict bounded JSON/schema validation, permanent-only merging, Ledger/selection checks.
- Assets/MalolosRush/Resources/CloudSaveWhitelist.json — 109 exact approved keys, actual catalog skin defaults/genders; no preference enumeration. Derived from current skin, relic, set, requirement and Museum definitions. Maintain it when content IDs change; self-tests check shipping SkinCatalog, Museum entries and Album stories/masks.
- Assets/MalolosRush/Editor/CloudSaveSelfTest.cs — production state machine with fake Firebase; complete affected-key backup and finally restoration; real GameManager callbacks with temporary SQLite.
- Assets/MalolosRush/Editor/CloudSavePresentationSelfTest.cs — isolated Settings renders and identity restoration.

Changed existing files (backed up before editing):

- Leaderboard/OnlineAccounts.cs: RequestSave reuses existing EnsureToken/Request, serializes with Busy, checks UID before/after refresh, demands ETag for PUT; existing account selection is retained.
- Leaderboard/PlayerAccount.cs: save/switch profile before identity replacement; complete switch journal after identity persistence.
- SkinShop.cs, PowerUpUpgrades.cs, RelicWallet.cs: restoration guards and local-first mutation hooks.
- RelicAlbumProgress.cs, RelicManager.cs, RunLedger.cs, HeritageReels/HeritageReelLibrary.cs: progression notification/guards.
- HeadwearSelection.cs, WardrobeSelection.cs, UI/WardrobeScreen.cs: valid account mutation/equip notifications.
- MainMenuManager.cs: request synchronization on start/return; route blocked Play to Settings.
- GameManager.cs: notify after final score/rewards/Ledger commit; blocked Retry returns to menu. Existing scoring, revive cost and banking formulas are unchanged.
- UI/SettingsScreen.cs: cloud status plus explicit first association, fresh-save, guest-import and reactivation choices in existing connection card/scroll. Existing Back and other screens remain intact.
- backend/firebase/database.rules.json and backend/firebase-capstone/database.rules.json: saves rule only; runners/usernames objects are semantically identical to backups.
- docs/NEXT_SESSION.md: short linked status note.

## Storage and schema

Firebase endpoint: saves/<authenticated Firebase UID>. The flat object has exactly version (1), updatedAt (nonnegative integer, device UTC milliseconds, diagnostic only), and snapshot (JSON string, maximum 131072 characters).

The serialized Snapshot has schemaVersion=1; revision; activeDevice (random installation GUID); sessionId (random activation GUID); sessionGeneration; lastConfirmedRevision; operationId (random write GUID); updatedAt; and progress.values. Each progress value is a whitelisted key, integer number and string text. The client rejects unknown/duplicate fields/keys, unsupported versions, wrong types, negative/impossible values, unsupported mask bits, oversized input and invalid Ledger data before application.

Installation IDs are opaque random GUIDs, scoped to the configured backend; no hardware IDs, emails, tokens, guest IDs or usernames are in gameplay snapshots. Metadata uses revisions and session ownership; device time never selects a winner.

Local state uses CloudSave_v1_<SHA256(databaseUrl|googleWebClientId)>_... PlayerPrefs keys: Installation, Active, Profile_<SHA256(UID or guest)>, GuestAssociated, SwitchPending, and immutable Recovery_<UID hash>_<random GUID>. Profiles contain approved raw data, confirmed revision/session/generation, dirty/mutation counters, an acknowledged progress baseline, migration state, known-takeover flag and outstanding write intent. These local synchronization keys are never gameplay-whitelisted/uploaded.

The first feature launch assigns existing raw progression to its currently saved identity once (guest or that saved UID). Historical shared local data cannot be retrospectively proven to belong to an earlier identity; future switches are isolated. Switching persists the outgoing profile before touching global keys. A durable journal handles process death between raw-cache replacement and identity change; startup recovers the saved profile for the actual identity instead of misassigning the raw cache.

## Restore, active-device and currency policy

- A new account/device GETs with ETag before any PUT. A successful null response alone can mean no save; network/permission failures never do.
- Validate and stage the authoritative account save, retaining a recovery copy of same-account local data. Activate with If-Match, a new session GUID, generation+1 and revision+1. Apply the staged restore/enable account progression only after server acknowledgment (or a later GET confirming its operation ID).
- For switching onto an existing account, the cloud wallet, Ledger, run-award ID and equipped choices are authoritative. Server-confirmed same-account permanent flags OR; nine-piece masks bitwise OR; upgrade levels use max clamped to 1..4; account best uses max. Unconfirmed conflicting local progress is archived for recovery instead of being silently merged. Existing guest score-history transfer still requires its original separate explicit approval; SQLite history is never restored from a cloud snapshot.
- Active uploads verify session ID, installation ID, generation and exact confirmed revision on a fresh GET. Only that session can upload its wallet/Ledger changes. Permanent flags also OR with the confirmed remote snapshot, preserving purchased content after an accidental local flag deletion.
- Stale/inactive sessions and conflicting revisions stop uploads, retain pending data and persist the need for deliberate reactivation across restarts. USE THIS DEVICE restores the current cloud progress and can retain previously acknowledged permanent items; it archives the conflicting local profile. An unuploaded offline purchase must stay with its spent wallet in that recovery copy, because OR-ing its ownership into the unspent cloud wallet would make it free. A cloud revision moving backward is blocked even on reactivation and needs manual recovery. Wallets are never MAXed or SUMmed.
- A 412 triggers a fresh GET and ownership/revision decision; at most three conditional attempts per operation. A takeover stops retries. Lost acknowledgments are reconciled using the persisted operation ID; later local mutations cannot be cleared by an earlier acknowledgment.
- Legacy local progression without an acknowledged baseline also stops for a recovery decision when it conflicts with an existing cloud wallet, ownership or Ledger. No-cloud accounts must explicitly approve local/guest association or creation of a fresh account save. Existing-cloud guest import is separately approved, merges permanent data/upgrades/best only, leaves the cloud wallet and Ledger authoritative, and preserves guest currency in the guest profile. A local association marker prevents repeats or associating that guest again to another account on the installation.
- Recovery copies are preserved locally for support/manual inspection. There is intentionally no automatic recovery-wallet merger or in-game archive browser.

## Local-first triggers, offline and UI

Progression writes/saves locally before setting durable dirty state. Hooks cover outfit purchase/claim/equip, Museum/shared-wallet purchase, quiz/run awards, relic/story/power-up flags, Ledger, upgrades and wardrobe choices. Final run notification follows committed score/rewards. Menu return, identity changes, resume/focus, pause/quit and a two-second whitelist comparison cover other changes. No per-frame uploads; unchanged polls do not write PlayerPrefs.

Uploads defer while a run/quiz finalization is pending. Cloud I/O is asynchronous with the existing 15-second REST timeout. Failures retain dirty state and retry at increasing delays capped at 300 seconds; lifecycle/user sync can request a fresh attempt. Android suspension is handled by persisted state, not reliance on pause upload completion. The previously verified active profile remains usable offline. An offline device cannot know a takeover immediately; reconnection validation prevents it overwriting the active session.

New/unrestored account mutations and Play/Retry are guarded. Guest profiles stay separate. The Settings connection card uses the existing blue/green/orange language, with no gameplay popups or redesigned pages.

Production cloud automation/profile switching is deliberately disabled in UNITY_EDITOR. Editor tests use explicit fake transport; performance/progression fixtures therefore cannot write real cloud saves. Raw capture never calls AdminMode-aware ownership getters. Developer OFF/ON produced identical captured gameplay JSON, and an unowned equipped outfit falls back while valid independent female/headwear choices survive. Skin_Singkaban_F_Test is a real paid shipping outfit, so its legitimate raw ownership key is included; _ValidationGuard and other Editor fixtures are excluded. GuardIntroTest has no shipping scene/prefab reference; MotorcycleIntegrationChecks is referenced only by its validation scene. Debug/menu/FPS/audio/graphics/haptics/auth preferences are excluded.

## Firebase rules and commands — prepared, NOT deployed

Both sources restrict saves/$uid reads and writes to matching authenticated UID with the existing verified Gmail/Google-provider condition. They require version, updatedAt and snapshot, reject unknown fields, enforce version/type/string-size checks and deny deletion or malformed replacement. JSON structure and unchanged runners/usernames were checked. **Rule-language/emulator authorization validation remains unconfirmed because Firebase MCP returned Invalid URL.**

The server cannot verify legitimate purchases, balances, Ledger contents or session metadata inside a client-generated JSON string, nor enforce honest-client session behavior against a deliberately modified authenticated client. This implementation prevents accidental stale-device overwrites through conditional client writes; it is not a server-authoritative economy/anti-cheat system.

The active Resources/OnlineServices.json database URL and backend/firebase-capstone/.firebaserc both identify malolos-rush-capstone. After separate rule validation and DON's later deployment authorization, the exact PowerShell commands are:

~~~powershell
Set-Location 'C:/Users/DON/Endless_Runner/backend/firebase-capstone'
firebase deploy --only database --project malolos-rush-capstone
~~~

The older backend/firebase/.firebaserc identifies malolos-rush. Only if DON explicitly intends to update that separate legacy project:

~~~powershell
Set-Location 'C:/Users/DON/Endless_Runner/backend/firebase'
firebase deploy --only database --project malolos-rush
~~~

No invented aliases/targets and no deployment was executed. Reference: [Firebase conditional REST requests](https://firebase.google.com/docs/database/rest/save-data#section-conditional-requests), [Realtime Database validation rules](https://firebase.google.com/docs/database/security/rules-conditions).

## Checks and evidence

- Unity Editor compile: no errors from the new code. Console error check empty. Existing obsolete/unused-field warnings remain.
- Android-symbol C# compilation with Unity Roslyn and the existing Android AOT Newtonsoft.Json reference: exit 0, 12 existing unused-field warnings. This was compile-only, not a player/APK/IL2CPP build. Details: CLOUD_SAVE_ANDROID_COMPILE_2026-11-05.txt; response file/output under Library/CloudSaveTests/.
- CloudSaveSelfTest: **86 passed, 0 failed, 0 skipped**. Actual production state machine with fake HTTP covers A–H, ETag rereads/412, missing-save consent, guest once-only import, dirty restart, lost acknowledgment, mutation-in-flight, late old-account acknowledgment, switch-crash journal, known takeover persistence, unuploaded purchase versus unspent cloud-wallet recovery, legacy unconfirmed progress, backward cloud revisions, safe selections/upgrade bounds, raw developer capture and all current catalogs. Includes real power-up upgrade/equip paths and actual GameManager revive/finalization callbacks with temporary SQLite. See CLOUD_SAVE_TEST_RESULTS_2026-11-05.txt.
- Affected saves restored: 168 tracked keys, **0 mismatches**, preserving existence/type. One real SQLite file backed up and preserved byte-for-byte. All generated profile/recovery/test keys were removed/restored in finally; test gameplay scores were written only to temporary SQLite in Library.
- RelicEconomySelfTest.cs unchanged: first run on DON's already-equipped Singkaban profile was 20 pass/1 fail at its pre-existing 'Unlocking does not equip' assumption. Ran it unchanged with only equipment temporarily neutralized after a separate backup: **21 pass/0 fail**, original equipment/existence restored. Both outcomes are retained in CLOUD_SAVE_EXISTING_TEST_RESULTS_2026-11-05.txt and CLOUD_SAVE_RELIC_TEST_ISOLATED_2026-11-05.txt. No test was weakened.
- OnlineScoreSyncSelfTest: passed existing best upload, busy request, conflict, rejected-score preservation and retry cases. Guest history consent path unchanged.
- Settings layout: new-account, another-device and synced states at 760x1350, 760x1647 and 1200x1600. Nine renders passed text-fit/scroll checks; phone takeover and tablet initial-association images visually inspected. Identity values/existence restored. See CLOUD_SAVE_UI_CHECKS_2026-11-05.txt; PNGs in Library/CloudSaveTests/UI/.
- No scene saved; MainMenu scene remained clean. No lingering Library/*.request files. Existing unrelated changes listed in the initial backup status were preserved.

Not performed: real Firebase save traffic/auth/token refresh for this feature, Firebase emulator rule authorization/syntax evaluation, deployment, two real Android phones, Android process-kill/network-flap/OAuth/pause behavior, IL2CPP/APK build, live run/revive/Museum button taps on a phone, or full-route gameplay testing. Editor mocks do not prove cross-device phone restoration.

## Backups and reruns

Original 18 edited files are mirrored under docs/backups/backup_cloud_save_2026-11-05/ with their full relative paths. preexisting-status.txt records the dirty tree at start. NEXT_SESSION.md's pre-existing content was preserved and the status note prepended.

Latest full isolated test backup/results: Library/CloudSaveTests/97c5852d06c2419c873aa1577b7bbee2/ (save-backup.json, copied original SQLite, temporary test database and results.txt). Separate existing-test equipment backup: Library/CloudSaveTests/existing-economy-equipment-backup.json. UI identity backup: Library/CloudSaveTests/UI/identity-backup.json. Do not use test fixture data as a player restore.

With Play stopped and MainMenu open, rerun Tools > Malolos Rush > Cloud Save Self-Test and Cloud Save Settings Layout Check. GameManager checks skip rather than touching a loaded live gameplay scene or existing online service. Relic Economy Self-Test retains its original equipment-state assumption; isolate/restore equipment as documented if that outfit is already equipped.

## Real-phone verification for DON

1. Keep both phones' existing app data; never clear data/uninstall to test an account with unuploaded progress. Back up each device's current local save and known balances first.
2. Validate the prepared RTDB rules in an emulator (anonymous, wrong UID, unverified/non-Google identity denied; correct verified owner allowed; extras, deletion, missing fields, wrong version/types and oversize rejected). Deploy only when DON explicitly requests it, using the capstone command above.
3. When DON separately authorizes a test Android build, install an update preserving app data. Phone A: Google sign-in, explicitly associate local progress if no cloud save exists, then wait for Cloud Save Synced. Record exact coins/relics, owned outfits/Museum items, selected outfit/headwear, upgrades, Ledger and account best.
4. Earn a run reward and make one real purchase; record post-spend balances and wait for acknowledgment. Phone B: same Google account, wait for Cloud Restore Complete. Confirm exact post-spend wallets, permanent ownership, selections, upgrades and Ledger. Confirm an empty new-install save was never written first.
5. Previously active Phone A: retain pending offline run/purchase data, let B activate, reconnect A. It must show Another Device Is Active and make no cloud write. Restart A to confirm the attention state/pending data remain. Deliberate USE THIS DEVICE must restore B's authoritative progress and preserve A's recovery copy. Specifically test a purchase made only on offline A: it must remain paired with A's spent balance in recovery, never appear free alongside B's unspent wallet.
6. On the active phone, test airplane-mode play/purchase, background/kill/restart, reconnect, and check one charge/one reward plus eventual acknowledgment. Takeover during that interval must block stale upload. Do not expect an offline phone to know a takeover immediately.
7. Switch between two Google accounts and guest on one phone. Check currency, ownership, Ledger and best remain isolated. Approve a guest import once; check currency stays in the guest profile and score-history publishing still has its own confirmation.
8. Toggle Developer Mode on/off around the same saved data, restore, then disable it: only legitimate raw ownership remains. Check existing Back/Home/Wiki/ME/Power-Ups/leaderboard/game-over/revive flows on phone.

## Remaining risks and rollback

Cloud saves do not exist retroactively for players who have never uploaded/associated their old local data; a lost old phone cannot be recovered from a leaderboard-only record. Invalid local/cloud data fails closed and may require support/manual repair. Preserved unconfirmed paid items and their recovery wallets are intentionally not automatically imported. They remain together in the archive and require a safe manual resolution; the conflicting purchase cannot be enabled on the active account while also restoring an unspent cloud wallet. This is a deliberate safety limitation rather than a claim that every offline branch can be combined. Client JSON authenticity and deliberate modified-client cheating require a future trusted server if desired. Keep the existing Newtonsoft JSON package/runtime dependency when changing packages.

To roll back source, compare later edits first, then restore only the listed changed code/rule files from docs/backups/backup_cloud_save_2026-11-05/. Remove only this feature's five new source/manifest files and their matching .meta files. Keep current PlayerPrefs, UID profile/recovery data, SQLite and all unrelated assets/changes; do not reset saves or restore entire directories. Merge documentation changes rather than overwriting newer handoffs. No remote rollback is needed for this session because nothing was deployed. If rules are deployed in a later session, plan any remote rule rollback separately; removing access must not delete saves.

## Full exact save-key whitelist

HighScore is a portable field mapped to OnlineBest_<current UID> for Google profiles; the guest HighScore key remains guest-scoped. Wallet/Best values are nonnegative Int32; Flag is 0/1; Mask is bits 0..8 (0..511); Level is 1..4. Selection/Headwear/RunId/Ledger use raw strings. Only current implemented upgrade types are included; Ambulance and CrowdEvasion have no duration upgrades. Photo keys are explicitly supported known IDs; no active photo-puzzle writer currently exists.

| Exact key | Kind |
|---|---|
| `AlbumPieceMask_v1_bahay_paaralan` | Mask |
| `AlbumPieceMask_v1_barasoain_church` | Mask |
| `AlbumPieceMask_v1_barasoain_republic_scroll` | Mask |
| `AlbumPieceMask_v1_casa_real_printing_block` | Mask |
| `AlbumPieceMask_v1_casa_real_shrine` | Mask |
| `AlbumPieceMask_v1_kababaihan_petition` | Mask |
| `AlbumPieceMask_v1_malolos_cathedral` | Mask |
| `AlbumPieceMask_v1_malolos_cathedral_bell` | Mask |
| `AlbumPieceMask_v1_malolos_congress_medal` | Mask |
| `AlbumPieceMask_v1_malolos_flyover` | Mask |
| `AlbumPieceMask_v1_malolos_flyover_sign` | Mask |
| `AlbumPieceMask_v1_marcelo_del_pilar` | Mask |
| `AlbumPieceMask_v1_outer_road_transition` | Mask |
| `AlbumPieceMask_v1_paseo_del_congreso` | Mask |
| `AlbumPieceMask_v1_saint_elizabeth_heritage_key` | Mask |
| `AlbumPieceMask_v1_santa_isabel` | Mask |
| `AlbumPieceMask_v1_sti_student_id` | Mask |
| `EquippedSkin` | Selection |
| `HeritageReel_PowerUpCollected_Ambulance` | Flag |
| `HeritageReel_PowerUpCollected_CobraEnergyDrink` | Flag |
| `HeritageReel_PowerUpCollected_CoinMagnet` | Flag |
| `HeritageReel_PowerUpCollected_CrowdEvasion` | Flag |
| `HeritageReel_PowerUpCollected_Motorcycle` | Flag |
| `HeritageRelicRunAwarded_v1` | RunId |
| `HighScore` | Best |
| `MalolosLedger_v1` | Ledger |
| `MalolosRush.FemaleOutfit` | Selection |
| `MalolosRush.Headwear` | Headwear |
| `MuseumUnlocked_v1_bahay_na_bato` | Flag |
| `MuseumUnlocked_v1_barasoain_church` | Flag |
| `MuseumUnlocked_v1_barong_tagalog` | Flag |
| `MuseumUnlocked_v1_bautista_house` | Flag |
| `MuseumUnlocked_v1_casa_real` | Flag |
| `MuseumUnlocked_v1_congress_delegates` | Flag |
| `MuseumUnlocked_v1_del_pilar` | Flag |
| `MuseumUnlocked_v1_ensaymada` | Flag |
| `MuseumUnlocked_v1_golden_crown` | Flag |
| `MuseumUnlocked_v1_heneral_luna` | Flag |
| `MuseumUnlocked_v1_heritage_house` | Flag |
| `MuseumUnlocked_v1_inipit` | Flag |
| `MuseumUnlocked_v1_kalesa` | Flag |
| `MuseumUnlocked_v1_katipunero` | Flag |
| `MuseumUnlocked_v1_khaki_revolutionary` | Flag |
| `MuseumUnlocked_v1_malolos_cathedral` | Flag |
| `MuseumUnlocked_v1_municipal_building` | Flag |
| `MuseumUnlocked_v1_officer_1899` | Flag |
| `MuseumUnlocked_v1_pedro_paterno` | Flag |
| `MuseumUnlocked_v1_presidential_suit` | Flag |
| `MuseumUnlocked_v1_silver_karatig` | Flag |
| `MuseumUnlocked_v1_singkaban_powerup` | Flag |
| `MuseumUnlocked_v1_singkaban_suit` | Flag |
| `MuseumUnlocked_v1_women_of_malolos` | Flag |
| `PhotoPuzzleCompleted_v1_bahay_paaralan` | Flag |
| `PhotoPuzzleCompleted_v1_barasoain_church` | Flag |
| `PhotoPuzzleCompleted_v1_barasoain_republic_scroll` | Flag |
| `PhotoPuzzleCompleted_v1_casa_real_printing_block` | Flag |
| `PhotoPuzzleCompleted_v1_casa_real_shrine` | Flag |
| `PhotoPuzzleCompleted_v1_kababaihan_petition` | Flag |
| `PhotoPuzzleCompleted_v1_malolos_cathedral` | Flag |
| `PhotoPuzzleCompleted_v1_malolos_cathedral_bell` | Flag |
| `PhotoPuzzleCompleted_v1_malolos_congress_medal` | Flag |
| `PhotoPuzzleCompleted_v1_malolos_flyover` | Flag |
| `PhotoPuzzleCompleted_v1_malolos_flyover_sign` | Flag |
| `PhotoPuzzleCompleted_v1_outer_road_transition` | Flag |
| `PhotoPuzzleCompleted_v1_paseo_del_congreso` | Flag |
| `PhotoPuzzleCompleted_v1_saint_elizabeth_heritage_key` | Flag |
| `PhotoPuzzleCompleted_v1_sti_student_id` | Flag |
| `PowerUpLevel_CobraEnergyDrink` | Level |
| `PowerUpLevel_CoinMagnet` | Level |
| `PowerUpLevel_Motorcycle` | Level |
| `RelicStoryUnlocked_v1_barasoain_three_piece_v1` | Flag |
| `RelicStoryUnlocked_v1_casa_real_three_piece_v1` | Flag |
| `RelicStoryUnlocked_v1_cathedral_three_piece_v1` | Flag |
| `RelicStoryUnlocked_v1_marcelo_del_pilar_three_piece_v1` | Flag |
| `RelicStoryUnlocked_v1_santa_isabel_three_piece_v1` | Flag |
| `RelicStoryUnlocked_v1_sti_malolos_three_piece_v1` | Flag |
| `RelicStoryUnlocked_v1_women_malolos_three_piece_v1` | Flag |
| `RelicTokens_v1` | Wallet |
| `RelicUnlocked_bahay_paaralan` | Flag |
| `RelicUnlocked_barasoain_church` | Flag |
| `RelicUnlocked_barasoain_republic_scroll` | Flag |
| `RelicUnlocked_casa_real_printing_block` | Flag |
| `RelicUnlocked_casa_real_shrine` | Flag |
| `RelicUnlocked_kababaihan_petition` | Flag |
| `RelicUnlocked_malolos_cathedral` | Flag |
| `RelicUnlocked_malolos_cathedral_bell` | Flag |
| `RelicUnlocked_malolos_congress_medal` | Flag |
| `RelicUnlocked_malolos_flyover` | Flag |
| `RelicUnlocked_malolos_flyover_sign` | Flag |
| `RelicUnlocked_outer_road_transition` | Flag |
| `RelicUnlocked_paseo_del_congreso` | Flag |
| `RelicUnlocked_saint_elizabeth_heritage_key` | Flag |
| `RelicUnlocked_sti_student_id` | Flag |
| `SkinOwned_SK_Barong_M` | Flag |
| `SkinOwned_SK_DelPilar_M` | Flag |
| `SkinOwned_SK_Farmer_M` | Flag |
| `SkinOwned_SK_Festival_M` | Flag |
| `SkinOwned_SK_HeneralLuna_M` | Flag |
| `SkinOwned_SK_Officer1899_M` | Flag |
| `SkinOwned_SK_PE_Mixamo_M` | Flag |
| `SkinOwned_SK_Presidential_M` | Flag |
| `SkinOwned_SK_Street_M` | Flag |
| `SkinOwned_Skin_Jeepney` | Flag |
| `SkinOwned_Skin_Kalesa` | Flag |
| `SkinOwned_Skin_Katipunero` | Flag |
| `SkinOwned_Skin_Singkaban_F_Test` | Flag |
| `SkinOwned_Skin_Student` | Flag |
| `SkinOwned_Skin_Student_Female` | Flag |
| `TotalCoins` | Wallet |
