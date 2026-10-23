# Singkaban v04 installed for DON's gameplay test — 21 October 2026

DON explicitly requested putting the outfit into the game for testing before more adjustments. Added a separate **Singkaban (Test)** entry, stable ID `Skin_Singkaban_F_Test`, to the shared SkinCatalog. Price 0 and ownedByDefault true allow this new test entry to be used immediately. Existing definitions, prices, owned flags and purchase logic were not modified. The new test entry was selected through `SkinShop.TryEquip`; previous selection was `Skin_Student_Female`. Coins remained 7,181 before/after equip.

## New assets

Under `Assets/MalolosRush/Art/Characters/Skins/Outfits/Female/Singkaban_v04/`:

- `Player_Singkaban_F_Test.prefab`: copied from the v04 preview, root scale 1, added and baked RiderSkinBinding. Model forward +Z. All required binding bones validated; renderers update when offscreen for riding.
- `Singkaban_F_Riding.asset`: separate copy of Default_F_Riding, an initial functional fit for testing, not bespoke skirt/finger approval.
- `Portrait_Singkaban_F_Test.png`: existing v04 art render imported as a Sprite, max 512.

Data definition: `Assets/MalolosRush/Data/Skins/Skin_Singkaban_F_Test.asset`. Catalog now has six entries, original order retained and this test entry appended. No scene list edits.

## Actual gameplay check

Added explicit Editor-only `Assets/MalolosRush/Editor/SingkabanPlayModeCheck.cs`, adapted from the existing skin smoke check and restricted to the new skin. Menu: **Malolos Rush > Skins > Test Singkaban Outfit**, run from GamePlay. It never runs automatically. It enters Play in the current GamePlay scene and leaves Unity's restored unsaved scene snapshot intact on exit; it does not save or reopen scenes. SessionState flag controls execution across domain reload.

All targeted checks passed: complete gameplay catalog, actual runtime skin application, Jump, Slide, Caught and Restart transitions, physical motorcycle pickup, bike contact residual below 2 cm (observed 6.051046e-7 m), physical guard catch. Captures of actual game Run/Bike/Caught and PlayMode.txt are under this package's Checks. The script uses a transient owned test definition and temporarily disables player/guard movement during isolated checks, restores HighScore/TotalCoins including key existence, then exits Play. The intentional equipped test skin remains selected for DON.

The first call to the original-style check refused a dirty scene before entering Play. The new checker was then adjusted to test the current scene without saving/opening it. No manual scene changes were discarded. No game scenes, map, camera/fog or loading logic were edited or saved.

## Preservation and limits

Backups/GameplayInstall contains the catalog and meta before addition plus the previous equipped ID/coin/high-score values. The original school uniform remains selectable. The v04 preview and source are also preserved separately from the test prefab. For later economy integration DON should decide the final price/ownership; this is currently an immediately available test entry.

Clothing clipping remains, especially deep slides and skirt/bike intersections. Functional contacts do not prove cloth/finger appearance. Full-route/device visual review and optimization remain open. No commits or builds.
