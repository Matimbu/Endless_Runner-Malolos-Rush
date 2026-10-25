# Claude handoff — Barasoain Album Step 3

Installed, validated and documented 24 October 2026. Continues the earlier three-piece Barasoain Steps 1 and 2. The user approved continuation plus updating Unity's top menu preview commands. Preserve complete outfit skins; no interchangeable cosmetics.

## Files

Changed under `Assets/MalolosRush/`:

- `Scripts/GameManager.cs`: after accepted quiz Continue and `TryRecordQuizResult(true)`, award the existing +500 and call `RelicAlbumProgress.TryUnlock`. Existing final score/coin saving remains afterward.
- `Scripts/RelicSetDefinition.cs`: optional Album fields (legacy route ID, game render, real photo, history, fun fact, source URLs, credit, review status). Existing set ID, facts and questions retained.
- `Scripts/UI/AlbumRouteScreen.cs`: upgrades the approved map rather than replacing it. Story progress is 0/3 until quiz passed, then 3/3. Opens the detail card through VIEW CARD. Other stories label pending. Retains `Pieces()` and the original nine-piece prefix unchanged, plus access to HERITAGE RELICS.
- `Editor/UIPreview.cs`: nine educational states, each using temporary state and never calling real game-over/reward code. Works from MainMenu or GamePlay. Still clears before Play/save/script reload and restores the original Canvas visibility.
- `Data/RelicSets/RelicSet_Barasoain_v01.asset`: same asset/GUID, extended with Album content and image references. History remains VERIFY.

Added:

- `Scripts/RelicAlbumProgress.cs`: new save helper with guarded `TryUnlock(RelicRunProgress)`; requires complete/resolved/passed run and ignores duplicate unlock.
- `Scripts/RelicAlbumCatalog.cs` + `UI/Resources/RelicAlbumCatalog.asset`: menu reference to the existing Barasoain SO.
- `Scripts/UI/RelicAlbumCard.cs`: locked teaser or unlocked story. Editor-only Preview method changes displayed state without saving.
- `UI/AlbumStories_v01/Barasoain_AnneRachelle_CC0.jpg` (+ metadata and source note).
- `docs/CODEX_BARASOAIN_ALBUM_STEP03_2026-10-24.md`, updated `docs/NEXT_SESSION.md`.

## Save contract

New permanent key: `RelicStoryUnlocked_v1_barasoain_three_piece_v1` (int 1).

Only the real GameManager finalization path calls the helper. Relic collection, merely reaching 3/3, choosing an answer before Continue, incomplete sets, wrong answers, revive acceptance and all Editor previews do not unlock the story. Each newly successful run still receives the previously agreed +500; repeat unlock is idempotent.

Legacy `RelicUnlocked_*`, `AlbumPieceMask_v1_*`, wallet/high-score and skin data are not migrated by this step. `RelicManager.CollectRelic()` is unchanged. The new story view does not automatically inherit old nine-piece progress yet. The user's *subsequent revised brief* requests that compatibility and must be implemented as a read adapter in the next approved phase, without writing old keys.

## Content and photo

History/fun fact source: https://philhistoricsites.nhcp.gov.ph/registry_database/church-of-barasoain/ . All team review flags remain VERIFY; no approval was inferred from finding a source.

Photo: Anne rachelle, 13 November 2023, “Barasoain church.jpg”, own work, CC0 1.0, https://commons.wikimedia.org/wiki/File:Barasoain_church.jpg . Original 2000x1500 JPEG retained; Unity import max 1024, no mipmaps, compressed sprite. Credit visible in-game and photo/history source buttons use HTTPS links. No generated image is represented as a real location photo.

## Validation and limits

Nine Editor preview states passed text-fit, expected-state, unchanged unlock-key and clean-scene checks. Seven actual quiz/revive scenarios passed final score + unlock assertions: correct, wrong, incomplete 2/3, revive decline, revive accept then crash, interrupted-fact recap, revive timeout. Scene reload preserved an earned unlock; reset/new run cleared only run progress. Original test wallet/high-score/unlock values were restored, including key existence. Legacy masks/unlocks and equipped skin were checked unchanged. Leaderboard submission was disabled for test runs.

A first navigation harness checked deferred destruction before the next game frame and reported a failure. The replacement waits between actions and passed the actual Home > Album > VIEW CARD > Back > Casa Real > Back callbacks without changing progress. An additional save-changing navigation probe was interrupted by automatic approval review; original saves were restored and the navigation-only check replaced it. No Android cold-start/device test or APK build was done. Native screenshots and test command sources are preserved.

## Subsequent user request — do not lose it

The user supplied a revised capstone brief and six skin turnaround references while this step was finishing. Copies and a scoped next-phase plan are in `C:/Users/DON/Blender Projects/ChatGPT/Capstone_Revised_Brief_2026-10-24_codex_version/`.

New brief requests three choices, 15s timer/Relaxed mode, seven landmark stories, old complete nine-piece entries counting as unlocked, eventual max-two-set quizzes, fog/seals, Ledger/streak and later delicacy currency/Kalesa. These are **pending**, not silently part of this four-choice, single-set Step 3. Before coding each additional phase the brief requires a file/data/risk plan and a new “go”. Outfit sheets are references only; no six new rigged models were created. Follow the rounded art direction and do not replace current models based on draft faceting.
