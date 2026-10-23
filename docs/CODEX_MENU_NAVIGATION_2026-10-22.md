# Consistent menu navigation — 22 October 2026

DON found the mixed top/bottom locations and blue/red/cream return controls confusing. All eight menu pages now use the same shared blue Back arrow: ME, Customize, Shop, Heritage Relics, Missions, Settings, How to Play and Album. The button is 80 x 72 design units, centered at x64 and safeTop+54. Same shape, icon, color, hit area and callback semantics everywhere. MenuNavigation.Back is the single placement/style entry point.

Removed the bottom red X/splat from MenuScreen and the separate Customize Back styling. Album's cream arrow now uses the shared blue control at the same coordinates. Currency moves consistently to the top right on MenuScreen pages; compact titles occupy the middle. Existing content bounds are preserved so the customizer footer and scroll areas keep their spacing. The bottom decorative strip is not a navigation control.

How to Play's lower card paging control is labeled PREVIOUS instead of BACK, avoiding confusion with leaving the page. Home EXIT remains the red power button with confirmation because it quits the application. Popup choices such as Cancel/Save, Stay/Exit and leaderboard Continue retain their explicit action labels; they are not page-return arrows. Home ME remains text only.

Changed project sources under Assets/MalolosRush/Scripts/UI: MenuScreen.cs, WardrobeScreen.cs, AlbumRouteScreen.cs, HowToPlayScreen.cs; added MenuNavigation.cs. It reuses CustomizeUI's blue surface and placeholder back symbol. No new textures, gameplay code, models, scenes, save keys or purchases. Backups contains pre-edit sources, UI_DIRECTION and NEXT_SESSION.

Verification: Unity compilation passed. All eight pages rendered at 1080x1920 and 1080x2340. Sixteen checks confirmed exactly one Back control, identical size and safe-area-relative coordinates, absence of old Close/Splat/BackToMe controls, and a single successful return callback after clicking Back. ME, Album and Settings native 1920 images visually reviewed. Name, coins and equipped skin unchanged; actual current save values were sampled, not hardcoded from older screenshots. Existing script logic still closes only the name modal on Escape before the profile, and Customize's existing onClosed callback reopens ME. These were not rewritten.

Final tutorial Previous/Next and ME -> Customize -> Back -> ME -> Back callback checks also passed. Editor-only layout/callback verification, not device touch or a new Play-mode test. No scene saved, commit or build.
