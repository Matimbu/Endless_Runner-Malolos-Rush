# How to Play — 9 November 2026

Replaced the five-card swipe tutorial with a single portrait overview in `Assets/MalolosRush/Scripts/UI/HowToPlayScreen.cs`.

- Real gameplay scene captures: movement, jump pose, slide pose, Ensaymada, Inipit, Kalesa ride, Salakot, Singkaban parade, and Heritage Key.
- Museum image supplied by DON: Screenshot 2026-11-09 221635.png.
- Actual HUD pickup sprites and HeritageRelicArt.Icon supplement the screenshots.
- Copy now describes the current Heritage Key wallet rather than the retired three-piece tutorial.
- Back and Let's Run retain their existing menu callbacks.

Pictures: `Assets/MalolosRush/UI/Resources/HowToPlay_v01/`.
Preview exports: `Exports/HowToPlay/` (540x960, 540x1200, 768x1024).
Original tutorial backup: `docs/backups/backup_HowToPlay_2026-11-09/HowToPlayScreen.cs.txt`.

The editor helper `HowToPlayCapture` stages the actual GamePlay models for clear screenshots: player movement and collisions are disabled, the jump is posed above the road, and each power-up is captured separately. Collection flags are restored immediately after activation. Captures do not save scenes. The helper's Preview method renders the tutorial without running the game or changing progress.

Validated: Unity compilation; rendered phone, tall-phone and tablet layouts; Let's Run callback exactly once; Back callback; no Unity error/exception logs after the final changes.

Follow-up: restored the original blue sunburst/halftone backdrop; retained the sun-free logo; removed keyboard text; increased card and type sizes; changed the guide into one vertical scroll with a fixed Let's Run button. Power-ups now have individual rows. InipitCurrent.png renders the actual `ReelModels/inipit_three_stack/Reel_Inipit_ThreeStack` prefab used by PowerUpPickup, including its green leaf plate, instead of the older rounded sandwich. Copy was shortened throughout.

Spacing follow-up: replaced the wide blue/gold title ribbons with navy headings, pale-blue numbered badges and thin divider lines. Added header/body separation and increased card/power-row spacing; each power-up now has defined photo, icon, heading and description columns. Retook InipitCurrent.png inside the GamePlay road scene with the current three-stack model, matching the other power-up screenshots. Retained the blue background, logo, scrolling and fixed Run button. Checked phone top/lower cards and tablet preview. No scene save or commit.
