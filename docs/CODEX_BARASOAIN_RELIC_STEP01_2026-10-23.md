# Claude handoff: Barasoain three-piece set — Step 1, v01

> Delivery root for the Backups/, Source/ and Validation/ references below: `C:/Users/DON/Blender Projects/ChatGPT/Barasoain_RelicSet_Step01_v01_codex_version/`.

Installed in `C:/Users/DON/Endless_Runner` on 23 October 2026 (Asia/Manila).

This implements only the approved first step: three distinct Barasoain pieces, per-run progress, a 0/3 HUD counter and queued one-line pickup facts. The next quiz/scoring/Album steps are not implemented.

## Installed files

- `Assets/MalolosRush/Scripts/RelicSetDefinition.cs`: ScriptableObject set identity, icon and three fact entries, each with source URL and VERIFY/Approved review status.
- `Assets/MalolosRush/Scripts/RelicRunProgress.cs`: separate single-set, three-bit run progress and presented-fact flags. No persistence or permanent unlocks.
- `Assets/MalolosRush/Scripts/RelicSetPiecePickup.cs`: distinct pickup IDs 0/1/2; validates player/run state and bypasses the legacy CollectRelic method.
- `Assets/MalolosRush/Scripts/UI/RelicSetHUD.cs`: existing Takbo kit, 0/3 counter, piece pips, VERIFY badge and FIFO fact popup.
- `Assets/MalolosRush/Data/RelicSets/RelicSet_Barasoain_v01.asset`: draft Barasoain data, separate ID `barasoain_three_piece_v1`.
- `Assets/Scenes/GamePlay.unity`: new `_Gameplay/BarasoainRelicSet_Step01_v01` holder with tracker and three pickup roots; one new RelicSetHUD component on the existing Canvas.

The pickup centers are (-515.4, 1.2, 650), (-551.4, 1.2, 650) and (-587.4, 1.2, 650), all on the center lane inside the existing Barasoain showcase no-spawn stretch. Each reuses the existing Barasoain scroll visual at 65% scale, the shared materials, RelicHover and a smaller PickupAura. No original pickup or scene prop was moved, disabled or removed. Existing legacy Barasoain pickup remains independent and retains its original legacy unlock behavior.

Run counts reset on the new scene's Awake, not on enable, pause, revive or new lap. Repeating the same piece never advances progress. Facts queue for about two readable seconds each, using unscaled time through showcase slow motion. Pause/revive offers/player death/final game over hide and suspend them. A fact gets its presented flag only after the complete interval. Later quiz code must select only presented facts and require content approval before release. Step 1 does not grant points or unlock a new Album card.

`Backups/GamePlay.unity` is the exact pre-installation scene. `Source/` contains all new code and the new data asset/meta snapshots. The install command refuses an existing holder/data asset to preserve later hand edits. Test commands are workspace evidence, not installed runtime scripts. `Validation/` contains the results, preservation records and actual HUD screenshot.

## Candidate fact sources — all remain VERIFY

1. Congress opened here: 15 Sept 1898. Candidate source: [NHCP Aguinaldo marker](https://philhistoricsites.nhcp.gov.ph/registry_database/emilio-aguinaldo-y-famy-malolos/).
2. Felipe Calderon led the Constitution's drafting. Candidate source: [NHCP Church of Barasoain registry](https://philhistoricsites.nhcp.gov.ph/registry_database/church-of-barasoain/).
3. First Republic inaugurated here: 23 Jan 1899. Candidate sources: the two NHCP entries above.

The sources were read for this prototype, but no fact has been marked team-approved. No bakery claims, banknote claims or brand names were added.

## Next steps agreed with DON

Step 2 should follow crash → revive offer → decline → eligible quiz → +500 if correct → final score/high-score save → Game Over. The current GameManager saving order is deliberately unchanged in Step 1. Quiz questions must test facts actually presented in the run. Step 3 handles the three-piece Album display and permanent quiz unlock; preserve the existing nine-piece data until a separate approved migration. Multiple completed sets per run and food/currency decisions remain deferred. Coins remain shop/revive currency.

DON's latest skin decision: each skin is a complete outfit set. No interchangeable cosmetics between skins. This policy is recorded for future skin/wardrobe work; no skin or wardrobe implementation was changed in Step 1.

## Editor test checklist

1. Enter GamePlay: counter starts at 0/3. Reach the Barasoain center-lane pieces, or temporarily move the player there in Play Mode only.
2. Collect the three distinct pieces: 1/3 → 2/3 → 3/3. Each shows a different one-line VERIFY fact for about two readable seconds; rapid pickups queue.
3. Attempt the same pickup/ID again: no extra credit. NPCs cannot collect pieces.
4. Crash at 2/3: set stays incomplete. Retry or Menu → Play returns to 0/3 and restores all three pickup objects.
5. Pause mid-fact for several seconds, then resume: reading time continues. Revive and another lap preserve the current run count; they do not refill/reset it.
6. Complete 3/3: no new permanent Album unlock or +500 yet. No quiz is expected in this step.
7. Exit Play Mode and enter again: 0/3. Existing permanent relic unlocks, nine-piece Album values, high score, coins and selected skin remain as before.

The previous testing APK predates this step and has not been rebuilt. No Git commit/push was made.
