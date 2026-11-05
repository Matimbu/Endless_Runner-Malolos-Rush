5 Nov 2026 (Claude Code, DON approved): removed the dead legacy menu from MainMenu.unity and MainMenuManager.cs.
Scene: deleted Settings/HighScore/Achievements/ExitConfirm/Shop/Tutorial panels (no outside references; the runtime MenuScreen pages replace them).
Code: removed their serialized fields, Back/Save handlers, PopulateShop/PopulateAchievements/LoadSavedSettings/SetActivePanel, and the legacy fallbacks in the openers.
Kept: MainMenuPanel (MainMenuHome lives on it), allRelics, skinCatalog, upgradeablePowerUps, powerUpBaseDurations, gameplaySceneName, leaderboard fonts.
Unused classes left in place: SkinEntryUI, PowerUpEntryUI, AchievementEntryUI (AchievementRow.prefab still uses the last).
Restore: copy MainMenu.unity(+.meta) and MainMenuManager.cs from this folder back over the originals.
Tested in Play (15 openers, Back on each, coins unchanged, 0 console errors).

--- Step 2 (5 Nov 2026, same day, DON's navigation request) ---
Backups of the files before this step are in step2/ (MainMenuManager, MainMenuHome, PlayerProfileScreen, MenuScreen, GameManager, LeaderboardUI, MissionsScreen).
- Standard Back: Relics opened from the Album now returns to the Album (also on the Game Over album in GameManager). Escape/Back only closes the top layer: MenuScreen.IsTopmost() stops a page closing while a popup/card is on top; LeaderboardUI also closes on Escape.
- Home: coins pill and Best pill are display-only (no click, no + button). Shop (Power-Ups) and Leaderboards open from the ME hub only.
- Removed: orphaned Missions page (MissionsScreen.cs, no Home/ME button reached it), ME's unused OnMissions/OnAlbum hooks, the 7 hidden old buttons under MainMenuPanel in MainMenu.unity.
- Tested in Play (21 steps incl. Album>Relics>Back>Back, ME>PowerUps/Leaderboards/Customize>Back, popup-over-page topmost check): all OK, 0 console errors, coins unchanged.
