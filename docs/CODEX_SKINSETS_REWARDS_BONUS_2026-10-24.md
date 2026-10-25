> **Latest confirmed decisions — 24 Oct 2026:** [Presidential/old-9 correction](CODEX_PRESIDENTIAL_LEGACY9_2026-10-24.md) is installed: matching old 9/9 or real quiz completion counts per required landmark; no photo-puzzle gate. Coins were explicitly reset from 8,733 to zero, with other progress retained. Read [Update 3 confirmed plan](CODEX_UPDATE03_CONFIRMED_PLAN_2026-10-24.md): guard-off mode, untimed 1 HIT Salakot Shield, local power-up themes, Goal HUD with “Photo puzzles coming later”, and revive prices 100,200,500,1000,2000,3000,4000... are planned, not implemented. Two-quiz priority needs the requested visual explanation. Earlier all-photo Presidential text below is superseded.

# Claude handoff — Update 2 skin rewards and optional Robinzons Album extra

24 October 2026. Installed in `C:/Users/DON/Endless_Runner` after DON explicitly answered **“Go—install Phase A and Robinzons bonus.”** Read this before changing the new reward setup. The full earlier plan is `../SkinSets_Spawner_Plan_Update02_v01_codex_version/PLAN_AND_CLAUDE_HANDOFF.md`.

## Result and scope

- Existing skin purchase/equip authority reused. Seven male complete-set identities are now represented; no separate backpack, lanyard, sash or hat inventory was introduced.
- One **Relic Token** per completed, correctly answered relic quiz per run, awarded only after Continue. Another successful run may earn another token. Wrong answer, incomplete run and repeated award calls do not earn a token. Existing +500 score and final score/high-score/coin order remain.
- A scrollable male set grid displays locked silhouettes, locks and landmark associations. Empty models/refit-pending skins cannot equip or charge tokens. Token prices are **unset**; zero means unavailable, never free.
- Presidential uses an explicit complete collection checklist, with permanent earned ownership. It cannot be bought with coins/tokens. Both all required quiz sets and all required separate photo puzzles must be complete across runs.
- Album -> **AROUND MALOLOS / BONUS** opens an optional Robinzons spotlight. It uses an unchanged existing game-art render, fictional spelling, and the line “Takbo muna. Gala later!” It invents no historical claim, supplies no quiz, writes no progress, awards no tokens, and does not count toward Presidential or the route story count.
- Unity menu adds **UI Preview > Wardrobe > Full Male Sets** and **UI Preview > Album Bonus > Robinzons Spotlight**. They use disposable native UI.

## Protected existing work

Existing female skin assets, HeadwearSelection and PlayerSkinController are untouched. Existing None/Flowers wardrobe rows/callbacks remain; no new headwear was added. Student and Katipunero keep their IDs/GUIDs and prior ownership. Original nine-piece/legacy relic keys and CollectRelic behavior are untouched. No Cathedral, mixer, mall model/logo, route geometry, scene file, traffic pool or hand-placed object was edited. 39 protected-file hashes matched; see Validation/PRESERVATION.json.

Takbo builders and existing rounded art assets are reused. The new mall image is a copy of `Robinzons_Roadside_Frontage_v08_codex_version/Previews/02_v08_Jeepneys_Same_Direction.png`, explicitly captioned FROM OUR GAME WORLD; it is a render, not a real-world photo.

## Save/data details

`RelicWallet.SaveKey = RelicTokens_v1` is a new integer wallet. Existing `TotalCoins`, `EquippedSkin`, `SkinOwned_*`, female outfit/Flowers keys, `RelicStoryUnlocked_v1_*` and legacy `AlbumPieceMask_v1_*` retain their meanings. New per-run TokenRewarded is in memory and resets with the existing run tracker, not revive/lap. No save migration.

SkinDefinition adds gender (Unspecified=0, Male, Female), setId, unlockLandmarkId/name, needsRiderRefit, unlockMethod (LegacyCoins=0, RelicTokens, CollectionCompletion), relicTokenCost and unlockRequirements. Zero defaults retain untouched female/legacy behavior; existing female IDs are still recognized. New full sets additionally require a prepared baked Humanoid and rider fit before equipping/spending.

`SkinUnlockRequirements` reads explicit quiz story keys and future **completion flags only**, `PhotoPuzzleCompleted_v1_<puzzleId>`. It never reads or writes a photo fragment mask. `Presidential_RequiredCollections_v01.asset` contains seven proposed quiz IDs and seven photo IDs and deliberately has `contentChecklistApproved=false` until the full content/IDs are finalized. Only Barasoain currently exists. Do not change that checklist to “all currently available sets”; that would award Presidential too early. Optional Robinzons is absent.

Collection ownership is claimed by the existing SkinShop at MainMenu start/refresh and real Shop/Wardrobe opening. Once earned, the existing SkinOwned flag keeps the reward owned even if later content is added. Previews perform queries only.

## Definitions and FBX readiness

| setId | Definition | Acquisition | Current visual |
| --- | --- | --- | --- |
| sti_default | Skin_Student (stable ID) | Starting set | Existing School Boy and fit retained |
| presidential | SK_Presidential_M | Complete all required educational collections | Empty; refit pending |
| festival | SK_Festival_M | Relic tokens; Casa Real theme | Empty; refit pending |
| farmer | SK_Farmer_M | Relic tokens; Women of Malolos theme | Empty; refit pending |
| katipunero | Skin_Katipunero (stable ID/GUID reused) | Relic tokens; Marcelo H. del Pilar theme | Empty; refit pending; old ownership retained |
| barong | SK_Barong_M | Relic tokens; Barasoain theme | Concept/model pending per latest table |
| street | SK_Street_M | Relic tokens; STI Malolos theme | Concept/model pending |

Landmark associations on token-priced sets are labels/themes, not an extra hidden purchase gate. Their actual acquisition condition is tokens. No live costs were invented. Old Jeepney/Kalesa/female entries remain in the catalog and their old coin behavior is retained.

For each arriving FBX: Humanoid green avatar, unchanged Mixamo names, School_Boy proportions, feet Y=0, +Z forward, metre scale; about 10k triangles/one material/1024 texture (2048 only where needed for Festival/Presidential). Accessories belong to each full mesh and are weighted to the appropriate bones. Farmer salakot about 20% smaller. Test Run/Jump/Slide/Caught/riding and clipping before clearing needsRiderRefit. No new headwear items. No pink materials.

## Validation and practical limits

81 assertions passed in the completed Unity validation run. Validation uses a temporary additive scene, temporarily deactivates and then restores original roots, preserves unsaved authoring scenes, and restores original saved values. It does not save production scenes. An initial helper cleanup error left its own empty Untitled scene open; recovery closed that empty test scene and the helper now closes temporary scenes independently of their reverted names. See EDITOR_RESTORATION.txt.

Checks cover unique sets, placeholders refusing purchase/equip, female classification and existing Flowers support, explicit all-content gating, permanent collection ownership without revocation, unset token prices, legacy purchases and Katipunero ownership, actual GameManager correct/wrong/incomplete quiz finalization, one-time token rewards, successful replay, bonus open/back, and both preview menu registrations. The final run also tests a configured token purchase using a disposable definition referencing an existing prepared rig; no model asset is edited.

Native captures use actual camera-target Canvas dimensions at 760x1350 and 760x1688. On shorter screens the bonus page scrolls; its complete optional footer is visible by scrolling. The male grid scrolls to Street. TMP's existing title/outline font bounds and map-arrow decorations can report overflow even though their reviewed native renders are readable; these are logged as TEXT REVIEW, not hidden. No device profiling, cold APK restart, new character import/fit or APK rebuild was performed.

## Editor test checklist for DON/Claude

1. Open MainMenu; UI Preview > Wardrobe > Full Male Sets. Confirm all seven identities (scroll for Street), silhouettes/locks/landmark labels and no duplicate Katipunero. Preview must not change the equipped skin or balance.
2. In Play, open ME/Customize. Existing female Uniform/Singkaban and None/Flowers still work. New full-set placeholders show MODEL PENDING and cannot equip or charge either bank.
3. Collect Barasoain 3/3, crash and decline/timeout revive, answer correctly. Before Continue no token/final score save; afterward +500 and +1 token, final score/high score saved. Wrong/timeout/2-of-3 gives no token. Retry/Menu->Play clears loose pieces; wallet remains. Repeated button input gives no duplicate reward.
4. Album -> Around Malolos -> Robinzons; Back returns to Album, then Back returns normally. No story count, quiz milestone, token or ownership change.
5. Presidential remains locked with only current Barasoain. Test all requirements only on disposable fixture/save backup. Once earned, later list additions must not revoke ownership. A model-less earned skin still cannot equip.
6. Quit/reopen the Editor/game and confirm the token wallet persists. Actual Android cold-start/device test remains to do with a newly built APK.
7. Optional developer check: Malolos Rush > Skins > Run Update 2 Validation. The helper refuses pre-existing unsaved Untitled authoring scenes before making changes; save them first. Do not run concurrently with other Play Mode work.

## Next phase, not installed

Phase B still needs its separate go: reuse RoadSpawner/pools for zone-weighted non-repeating obstacle/vehicle/power-up variation; matching-landmark relics and a separate per-run photo puzzle; safe slot/turn/revive cleanup and duplicate guards; permanent completed photo milestones only. Preserve MacArthur's e-jeeps/buses/trucks/regular jeepneys, no Karatigs, and old-town restrictions. Do not call the new photo completion reader a working photo-puzzle feature. No spawner changes occurred in Phase A.

## Exact changed/new source and data

- `Assets/MalolosRush/Data/Skins/Presidential_RequiredCollections_v01.asset`
- `Assets/MalolosRush/Data/Skins/SK_Barong_M.asset`
- `Assets/MalolosRush/Data/Skins/SK_Farmer_M.asset`
- `Assets/MalolosRush/Data/Skins/SK_Festival_M.asset`
- `Assets/MalolosRush/Data/Skins/SK_Presidential_M.asset`
- `Assets/MalolosRush/Data/Skins/SK_Street_M.asset`
- `Assets/MalolosRush/Data/Skins/SkinCatalog.asset`
- `Assets/MalolosRush/Data/Skins/Skin_Katipunero.asset`
- `Assets/MalolosRush/Data/Skins/Skin_Student.asset`
- `Assets/MalolosRush/Editor/SkinCatalogValidation.cs`
- `Assets/MalolosRush/Editor/UIPreview.cs`
- `Assets/MalolosRush/Editor/Update02Validation.cs`
- `Assets/MalolosRush/Scripts/GameManager.cs`
- `Assets/MalolosRush/Scripts/MainMenuManager.cs`
- `Assets/MalolosRush/Scripts/RelicRunProgress.cs`
- `Assets/MalolosRush/Scripts/RelicWallet.cs`
- `Assets/MalolosRush/Scripts/SkinDefinition.cs`
- `Assets/MalolosRush/Scripts/SkinEntryUI.cs`
- `Assets/MalolosRush/Scripts/SkinShop.cs`
- `Assets/MalolosRush/Scripts/SkinUnlockRequirements.cs`
- `Assets/MalolosRush/Scripts/UI/AlbumRouteScreen.cs`
- `Assets/MalolosRush/Scripts/UI/BonusAlbumScreen.cs`
- `Assets/MalolosRush/Scripts/UI/RelicQuizCard.cs`
- `Assets/MalolosRush/Scripts/UI/ShopScreen.cs`
- `Assets/MalolosRush/Scripts/UI/WardrobeScreen.cs`
- `Assets/MalolosRush/Scripts/WardrobeSelection.cs`
- `Assets/MalolosRush/UI/Resources/AlbumBonus_v01/Robinzons_GameArt.png`

Backups/ contains pre-edit files/metas. Source/ is a mirror of the installed project paths; source preparation scripts at the delivery root are not game assets. Do not copy compiled validation DLLs/RSP/logs into Assets. No Git commit/push or message to Claude was sent; this Markdown is the handoff.
