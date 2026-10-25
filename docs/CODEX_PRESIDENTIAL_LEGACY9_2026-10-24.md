# Claude handoff — Presidential and old 9/9 compatibility

Installed 24 October 2026 after DON's go and explicit decisions:

- **Old 9/9 completion also counts toward Presidential**, for its matching landmark.
- **Defer photo puzzles; finish core features first.**
- Two-quiz priority is undecided; explain visually later, do not assume the recommended selection rule.

## Installed behavior

Each required landmark can count through either its real new quiz-pass milestone or its matching old complete nine-piece mask. A partial 8/9 is not complete. Old + new for the same landmark counts once. The full explicit seven-landmark checklist and unfinished-content lock remain; current Barasoain alone cannot award Presidential. Existing earned skin ownership remains permanent.

No photo puzzle is required. Presidential asset has seven required quiz IDs, seven parallel legacy mapping slots, and zero photo requirements. Five proven matches: Barasoain -> barasoain_church, Casa Real -> casa_real_shrine, Cathedral -> malolos_cathedral, Women of Malolos -> bahay_paaralan, STI -> sti_student_id. Marcelo H. del Pilar and Santa Isabel legacy slots stay empty: the unrelated flyover/Paseo/outer-road legacy entries are not silently relabeled as those landmarks. Finalize remaining content/IDs before enabling contentChecklistApproved.

Legacy masks are read-only. No migration, mask overwrite, false quiz-pass flag, score reward or token award is performed just for reading an old 9/9. A later real quiz pass still records its true milestone even if the old completion already revealed the Album card.

Album story source labels now distinguish OLD ALBUM 9/9 from 3/3 + QUIZ. Existing route progress can recognize old complete entries without claiming they passed a quiz. This is compatibility in the current eight-stop route, not the unfinished seven-story Heritage Map/fog feature. Unity adds UI Preview > Album Story > Legacy 9 of 9; its state is simulated without changing real saves. Wardrobe/Shop no longer mention photo puzzles as a Presidential gate.

## Files changed

- `Assets/MalolosRush/Scripts/RelicAlbumProgress.cs`
- `Assets/MalolosRush/Scripts/SkinUnlockRequirements.cs`
- `Assets/MalolosRush/Data/Skins/Presidential_RequiredCollections_v01.asset`
- `Assets/MalolosRush/Scripts/SkinShop.cs`
- `Assets/MalolosRush/Scripts/UI/WardrobeScreen.cs`
- `Assets/MalolosRush/Scripts/UI/AlbumRouteScreen.cs`
- `Assets/MalolosRush/Scripts/UI/RelicAlbumCard.cs`
- `Assets/MalolosRush/Editor/UIPreview.cs`
- `Assets/MalolosRush/Editor/Update02Validation.cs`

Backups/ contains the pre-edit versions/metas. Source/ mirrors the installed files. `RelicAlbumProgress.HasPassedQuiz` remains a truthful quiz-only query; `IsUnlocked` additionally accepts the matching old 9/9. `SkinUnlockRequirements.CompletedLandmarks` counts quiz-or-legacy per index; `CompletedQuizzes` counts only real quiz keys. Optional photo fields remain as a compatibility/data extension, empty for Presidential; no new photo-puzzle gameplay exists.

## Validation

**103 assertions passed** in the final Unity runtime/portrait check report. Covers old partial/full/mixed milestones, all-legacy completion, no duplicate landmark counting, no fake quiz flags or currency grants, invalid/duplicate mappings, genuine quiz recording after legacy unlock, permanent ownership, empty checklist guards, model-pending equip guards, token purchases, old coin purchases, existing female/Flowers classification, real correct/wrong/incomplete GameManager quiz flow, repeat-run/duplicate token guards, native Album/Shop/Wardrobe/bonus navigation and three preview menu registrations.

An initial YAML empty-slot import was truncated to four entries. Fixed using explicit quoted empty strings. The final production assertion and Unity MCP read-back both confirm **seven legacy slots and zero photo requirements**. Native captures at 760x1350 and 760x1688 were reviewed; existing TMP title/map-decoration font-bound warnings are retained as TEXT REVIEW. No new quiz/history facts or images were authored.

Unity MCP was used when it became available. A final rerun initially hit an automatic-review usage-limit failure; later review succeeded and the final checks completed. No approval bypass was used. The helper's immediate post-Play scene cleanup left its recorded empty test scene open; Unity MCP verified its exact recorded handle, empty path/zero roots and closed only that empty test scene after Play stopped. Production MainMenu roots were active. If rerunning this helper, verify its temporary scene cleanup after Play rather than treating every untitled authoring scene as disposable.

Original saved test values were restored. DON then separately requested a coin reset during this work: **TotalCoins 8,733 -> 0**, performed through Unity MCP. Subsequent tests restored the new zero value, and MCP confirmed it. No relic-token/skin/score/upgrade/history reset. **56 protected-file hashes matched**, including GamePlay, RelicManager, run tracker/wallet/GameManager, female definitions, Flowers behavior and landmark/relic assets. MainMenu's file hash changed during the Editor/MCP session; its cause was not established. The saved file was inspected: all six authoring roots are active and no validation/preview objects were saved. Its current version was retained, with an after-session snapshot, rather than overwriting potential hand edits. See PRESERVATION.json for the exception. No protected geometry, logo or mixer edit, no APK build, no Git action.

## Quick manual check

1. On a backed-up/disposable save, set a matching old mask to 8/9: it must not reveal the story or count as complete. Set it to 9/9: it reveals that landmark and counts once.
2. No quiz-pass key/tokens/score should appear from opening an old card. Complete a real quiz afterward: its actual pass still saves and normal rewards apply once.
3. Mixed quiz/legacy milestones can satisfy a finalized fixture checklist; all required entries remain necessary. Duplicate mappings/empty required lists cannot grant the skin. Existing earned ownership is retained.
4. Preview the legacy Album card and male-set grid. Presidential says All 7 landmarks / Quiz or old 9/9, no photo requirement. Placeholders cannot equip.
5. Existing quiz, revive, female/Flowers, coins/tokens and Menu->Play behavior remain. Device cold-start/APK test still needed.

## Next confirmed plan

DON supplied Update 3: guard-off switch, local power-up themes, untimed one-hit Salakot Shield, Goal HUD/shared toasts, explicit revive sequence and score-only Inipit coin bonus. Read `../Update03_GuardOff_GoalHUD_Plan_v01_codex_version/CLAUDE_CONFIRMED_PLAN.md`. **Those Update 3 runtime/UI/model/economy-rule changes are planned, not installed.** Only the requested saved-coin reset and this Presidential correction are complete.
