using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Handles the opening menu flow exactly as per the capstone flowchart:
///
///   Start -> Main Menu -> [Play | Settings | High Score | Exit]
///     Play      -> Start Gameplay -> Go to Gameplay System (loads scene)
///     Settings  -> Adjust Volume/Mute -> Save and Return to Main Menu
///     High Score-> Display Local High Score -> Back to Main Menu
///     Exit      -> Confirm Exit? -> No: Return to Main Menu | Yes: Close Game
///
/// Setup: Attach this to an empty "MenuManager" GameObject in your Main Menu scene.
/// Assign each panel (as a Canvas child GameObject) in the Inspector.
/// Panels should all be children of the same Canvas, positioned on top of each other.
/// </summary>
public class MainMenuManager : MonoBehaviour
{
    [Header("Panels")]
    [SerializeField] private GameObject mainMenuPanel;
    [SerializeField] private GameObject settingsPanel;
    [SerializeField] private GameObject highScorePanel;
    [SerializeField] private GameObject exitConfirmPanel;

    [Header("Settings UI")]
    [Tooltip("Music volume.")]
    [SerializeField] private Slider volumeSlider;
    [Tooltip("Sound effects volume - jumps, coins, crashes, clicks.")]
    [SerializeField] private Slider sfxVolumeSlider;
    [SerializeField] private Toggle muteToggle;

    [Header("High Score UI")]
    [SerializeField] private TMP_Text highScoreText;

    [Header("Achievements")]
    [SerializeField] private GameObject achievementsPanel;
    [Tooltip("Every relic definition in the game, same assets referenced by RelicManager in the GamePlay scene.")]
    [SerializeField] private List<RelicDefinition> allRelics = new();
    [Tooltip("One pre-placed AchievementEntryUI row per relic above, same order - " +
             "duplicate the row object directly in the scene (Ctrl+D) rather than making a prefab.")]
    [SerializeField] private List<AchievementEntryUI> achievementEntries = new();

    [Header("Tutorial")]
    [Tooltip("Static how-to-play panel. Content is authored in the scene rather than driven from " +
             "here - it never changes at runtime.")]
    [SerializeField] private GameObject tutorialPanel;

    [Header("Shop")]
    [SerializeField] private GameObject shopPanel;
    [Tooltip("Every skin in the game, in the order they should appear in the shop.")]
    [SerializeField] private SkinCatalog skinCatalog;
    [SerializeField, HideInInspector] private List<SkinDefinition> allSkins = new();
    public List<SkinDefinition> CatalogSkins => skinCatalog != null ? skinCatalog.skins : allSkins;
    [Tooltip("One pre-placed SkinEntryUI row per skin above, same order - duplicate the row object " +
             "in the scene (Ctrl+D) rather than making a prefab, same as the achievement rows. " +
             "Spare rows are hidden automatically.")]
    [SerializeField] private List<SkinEntryUI> skinEntries = new();

    [Header("Power-Up Upgrades")]
    [Tooltip("The power-ups offered for upgrade, in shop order. Ambulance can be listed - it shows " +
             "as INSTANT and can't be bought, since its effect has no duration to extend.")]
    [SerializeField]
    private List<PowerUpType> upgradeablePowerUps = new()
    {
        PowerUpType.CoinMagnet, PowerUpType.CobraEnergyDrink,
        PowerUpType.Motorcycle, PowerUpType.CrowdEvasion, PowerUpType.Ambulance,
    };
    [Tooltip("One pre-placed PowerUpEntryUI row per entry above, same order. Spares are hidden.")]
    [SerializeField] private List<PowerUpEntryUI> powerUpEntries = new();
    [Tooltip("Base durations, read from the GamePlay scene's PowerUpManager. Kept here because the " +
             "menu has no PowerUpManager to ask - keep in step if those are retuned.")]
    [SerializeField]
    private List<float> powerUpBaseDurations = new() { 6f, 6f, 5f, 4f, 0.1f };

    [Header("Coins")]
    [Tooltip("Coin balance shown in the corner of the menu - the coins banked across all runs, " +
             "which is what the shop spends.")]
    [SerializeField] private TMP_Text coinBalanceText;

    [Header("Gameplay Scene")]
    [Tooltip("Exact name of your gameplay scene, must be added in Build Settings")]
    [SerializeField] private string gameplaySceneName = "Gameplay";

    private const string VOLUME_KEY = "SavedVolume";
    private const string MUTE_KEY = "SavedMute";
    private const string HIGH_SCORE_KEY = "HighScore";

    private void Start()
    {
        SkinShop.ClaimEligibleCollections(CatalogSkins);
        SkinShop.RepairEquipped(CatalogSkins);
        LoadSavedSettings();
        RefreshCoinBalance();
        ShowMainMenu();

        if (AudioManager.Instance != null) AudioManager.Instance.PlayMenuMusic();

        // Load the city ahead of Play: behind a loading screen when the app first opens, in the background on
        // later visits to the menu, so Start doesn't freeze
        SceneLoader.PreloadOnFirstLaunch(gameplaySceneName);
        _ = OnlineAccounts.Instance;
        // Start immediately with the saved identity (or local guest). Google connection lives in Settings.
        PlayerAccount.EntryChosen = true;
        if (!PlayerAccount.IsGuest) OnlineAccounts.Instance.SyncNow();
    }

    // ---------------- TUTORIAL ----------------
    public void OnTutorialButtonPressed()
    {
        if (NewUI(out var canvas))
        {
            MenuScreen.Open<HowToPlayScreen>(canvas, s => s.OnPlay = OnPlayButtonPressed, RefreshHome);
            return;
        }
        SetActivePanel(tutorialPanel);
    }

    public void OnTutorialBackButtonPressed()
    {
        ShowMainMenu();
    }

    // ---------------- SHOP ----------------
    public void OnShopButtonPressed()
    {
        if (NewUI(out var canvas)) { OpenShopScreen(canvas, RefreshHome); return; }
        PopulateShop();
        SetActivePanel(shopPanel);
    }

    public void OnShopBackButtonPressed()
    {
        ShowMainMenu();
    }

    /// <summary>
    /// Rebuilds every row from saved state. Called on opening the shop and again after any purchase
    /// or equip, so one code path decides how a row looks and the list can't get out of step with
    /// what's actually saved.
    /// </summary>
    private void PopulateShop()
    {
        for (int i = 0; i < skinEntries.Count; i++)
        {
            SkinEntryUI entry = skinEntries[i];
            if (entry == null) continue;

            // More rows than skins - hide the spares rather than leaving empty ones on screen.
            if (i >= CatalogSkins.Count) { entry.gameObject.SetActive(false); continue; }

            SkinDefinition skin = CatalogSkins[i];
            entry.Setup(skin, () => OnSkinPressed(skin));
        }

        PopulatePowerUpUpgrades();
        RefreshCoinBalance();
    }

    /// <summary>
    /// Power-up upgrade rows, rebuilt from saved state the same way the skin rows are - one code
    /// path decides how a row looks, so the list can't drift from what's actually saved.
    /// </summary>
    private void PopulatePowerUpUpgrades()
    {
        for (int i = 0; i < powerUpEntries.Count; i++)
        {
            PowerUpEntryUI entry = powerUpEntries[i];
            if (entry == null) continue;

            if (i >= upgradeablePowerUps.Count) { entry.gameObject.SetActive(false); continue; }
            entry.gameObject.SetActive(true);

            PowerUpType type = upgradeablePowerUps[i];
            float baseDuration = ShopBaseDuration(i);
            entry.Setup(type, baseDuration, () => OnPowerUpUpgradePressed(type));
        }
    }

    // The serialized list predates the 10s Kalesa ride; only the ride entry is overridden.
    float ShopBaseDuration(int i)
    {
        if (i < upgradeablePowerUps.Count && upgradeablePowerUps[i] == PowerUpType.Motorcycle)
            return PowerUpManager.KalesaBaseDuration;
        return i < powerUpBaseDurations.Count ? powerUpBaseDurations[i] : 5f;
    }

    public List<float> ShopBaseDurations()
    {
        var list = new List<float>();
        for (int i = 0; i < upgradeablePowerUps.Count; i++) list.Add(ShopBaseDuration(i));
        return list;
    }

    private void OnPowerUpUpgradePressed(PowerUpType type)
    {
        PowerUpUpgrades.TryUpgrade(type);
        PopulateShop();
    }

    /// <summary>One button per row, and what it does depends on whether the skin is owned yet.</summary>
    private void OnSkinPressed(SkinDefinition skin)
    {
        if (skin == null) return;

        if (SkinShop.IsOwned(skin)) SkinShop.TryEquip(skin);
        else if (SkinShop.TryPurchase(skin)) SkinShop.TryEquip(skin); // wear it straight away

        PopulateShop();
    }

    private void RefreshCoinBalance()
    {
        if (coinBalanceText != null)
            coinBalanceText.text = SkinShop.GetCoins().ToString();
    }

    // ---------------- MAIN MENU ----------------
    public void ShowMainMenu()
    {
        SetActivePanel(mainMenuPanel);
    }

    // ---------------- PLAY ----------------
    public void OnPlayButtonPressed()
    {
        PlayerAccount.EntryChosen = true;
        // "Start Gameplay -> Go to Gameplay System" - switches to the preloaded scene, or shows the loading bar
        SceneLoader.PlayFromMenu(gameplaySceneName);
    }

    // ---------------- SETTINGS ----------------
    public void OnSettingsButtonPressed()
    {
        if (NewUI(out var canvas)) { MenuScreen.Open<SettingsScreen>(canvas, null, RefreshHome); return; }
        SetActivePanel(settingsPanel);
    }

    // Sliders now show what AudioManager actually loaded, rather than reading PlayerPrefs
    // separately - two places reading the same keys is how they drift apart.
    private void LoadSavedSettings()
    {
        var audio = AudioManager.Instance;

        float music = audio != null ? audio.MusicVolume : PlayerPrefs.GetFloat(VOLUME_KEY, 1f);
        float sfx = audio != null ? audio.SfxVolume : 1f;
        bool muted = audio != null ? audio.IsMuted : PlayerPrefs.GetInt(MUTE_KEY, 0) == 1;

        if (volumeSlider != null) volumeSlider.value = music;
        if (sfxVolumeSlider != null) sfxVolumeSlider.value = sfx;
        if (muteToggle != null) muteToggle.isOn = muted;

        // The 30/60 FPS switch is deliberately not handled here - FrameRateToggleUI owns it, so the
        // Settings panel and the in-game pause menu run the same code rather than two copies that
        // can drift apart.
    }

    /// <summary>Hook to both sliders' and the toggle's OnValueChanged. Previews live, doesn't save.</summary>
    public void OnVolumeOrMuteChanged()
    {
        if (AudioManager.Instance == null) return;

        AudioManager.Instance.SetVolumes(
            volumeSlider != null ? volumeSlider.value : 1f,
            sfxVolumeSlider != null ? sfxVolumeSlider.value : 1f,
            muteToggle != null && muteToggle.isOn);
    }

    // "Save and Return to Main Menu"
    public void OnSettingsSaveButtonPressed()
    {
        OnVolumeOrMuteChanged();          // make sure the manager has the latest slider values
        if (AudioManager.Instance != null) AudioManager.Instance.SaveSettings();

        ShowMainMenu();
    }

    // ---------------- HIGH SCORE ----------------
    [Header("Leaderboard")]
    [Tooltip("Title font for the leaderboard card (Barlow Condensed)")]
    [SerializeField] private TMP_FontAsset leaderboardTitleFont;
    [Tooltip("Body font for the leaderboard card (Montserrat)")]
    [SerializeField] private TMP_FontAsset leaderboardBodyFont;

    public void OnHighScoreButtonPressed()
    {
        // The Leaderboards page: Top 5 + Personal Best from the on-device SQLite database.
        var canvas = mainMenuPanel != null ? mainMenuPanel.GetComponentInParent<Canvas>() : null;
        if (canvas != null)
        {
            try
            {
                LeaderboardUI.ShowBoard(canvas.rootCanvas, leaderboardTitleFont, leaderboardBodyFont, RefreshHome);
                return;
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning("[MainMenu] Leaderboard unavailable, showing the simple high score: " + ex.Message);
            }
        }

        int highScore = MenuProgress.BestScore();

        if (highScoreText != null)
            highScoreText.text = "High Score: " + highScore;

        SetActivePanel(highScorePanel);
    }

    // "Back to Main Menu"
    public void OnHighScoreBackButtonPressed()
    {
        ShowMainMenu();
    }

    // ---------------- ACHIEVEMENTS ----------------
    public void OnAchievementsButtonPressed()
    {
        if (NewUI(out var canvas)) { MenuScreen.Open<RelicsScreen>(canvas, s => s.Relics = allRelics, RefreshHome); return; }
        PopulateAchievements();
        SetActivePanel(achievementsPanel);
    }

    public void OnAchievementsBackButtonPressed()
    {
        ShowMainMenu();
    }

    public int RelicsTotal => allRelics.Count;
    public int RelicsFound
    {
        get
        {
            int n = 0;
            foreach (var relic in allRelics)
                if (relic != null && PlayerPrefs.GetInt(RelicManager.RELIC_SAVE_PREFIX + relic.relicId, 0) == 1) n++;
            return n;
        }
    }

    private void PopulateAchievements()
    {
        int count = Mathf.Min(allRelics.Count, achievementEntries.Count);

        for (int i = 0; i < count; i++)
        {
            RelicDefinition relic = allRelics[i];
            AchievementEntryUI entry = achievementEntries[i];
            if (relic == null || entry == null) continue;

            bool unlocked = PlayerPrefs.GetInt(RelicManager.RELIC_SAVE_PREFIX + relic.relicId, 0) == 1;
            entry.Setup(relic, unlocked);
        }
    }

    // ---------------- EXIT ----------------
    public void OnExitButtonPressed()
    {
        if (NewUI(out var canvas))
        {
            ConfirmPopup.Show(canvas, "LEAVING ALREADY?", "Your coins, relics and scores are saved.\nThe guard will be waiting!",
                              "EXIT", "STAY", OnExitConfirmYesPressed, null);
            return;
        }
        SetActivePanel(exitConfirmPanel);
    }

    // ---------------- MISSIONS / PROFILE (Codex, 19 Oct 2026) ----------------
    public void OnMissionsButtonPressed()
    {
        if (NewUI(out var canvas)) OpenMissionsScreen(canvas, RefreshHome);
    }

    // One builder per page; only where Back returns to differs (Home, or the ME hub).
    private void OpenShopScreen(Canvas canvas, System.Action closed)
    {
        MenuScreen.Open<ShopScreen>(canvas, s =>
        {
            s.Skins = CatalogSkins; s.PowerUps = upgradeablePowerUps; s.BaseDurations = ShopBaseDurations();
        }, closed);
    }

    private void OpenMissionsScreen(Canvas canvas, System.Action closed)
    {
        MenuScreen.Open<MissionsScreen>(canvas, screen =>
        {
            screen.BestScore = MenuProgress.BestScore();
            screen.RelicsFound = RelicsFound; screen.RelicsTotal = RelicsTotal;
            screen.OnRelics = OnAchievementsButtonPressed;
        }, closed);
    }

    public void OnLedgerButtonPressed()
    {
        if (NewUI(out var canvas)) MenuScreen.Open<LedgerScreen>(canvas, screen => screen.ShowMuseumPass = true, RefreshHome);
    }

    public void OnMuseumButtonPressed()
    {
        if (NewUI(out var canvas)) MenuScreen.Open<HeritageReelsScreen>(canvas, null, RefreshHome);
    }

    public void OnProfileButtonPressed()
    {
        if (NewUI(out var canvas)) MenuScreen.Open<PlayerProfileScreen>(canvas, screen =>
        {
            screen.Skins = CatalogSkins;
                        screen.Catalog = skinCatalog;
screen.RelicsFound = RelicsFound; screen.RelicsTotal = RelicsTotal;
            screen.OnScores = OpenScoresFromMe;
            screen.OnShop = OpenPowerUpsFromMe;
            screen.OnMissions = OpenMissionsFromMe;
            screen.OnAlbum = OpenAlbumFromMe;
              screen.OnReopen = OnProfileButtonPressed;
        }, RefreshHome);
    }

    // ME hub tiles: each opens its page and returns to ME on Back.
    private void OpenPowerUpsFromMe()
    {
        if (NewUI(out var canvas)) OpenShopScreen(canvas, OnProfileButtonPressed);
    }

    private void OpenMissionsFromMe()
    {
        if (NewUI(out var canvas)) OpenMissionsScreen(canvas, OnProfileButtonPressed);
    }

    private void OpenAlbumFromMe()
    {
        if (NewUI(out var canvas))
            AlbumRouteScreen.Open(canvas, allRelics, OnAchievementsButtonPressed, OnProfileButtonPressed);
    }

    private void OpenScoresFromMe()
    {
        var canvas = mainMenuPanel != null ? mainMenuPanel.GetComponentInParent<Canvas>() : null;
        if (canvas == null) { OnHighScoreButtonPressed(); return; }
        // Popup over the ME profile (which stays open behind it): the same online board as the Home Best pill.
        try { LeaderboardUI.ShowBoard(canvas.rootCanvas, leaderboardTitleFont, leaderboardBodyFont); }
        catch (System.Exception ex) { Debug.LogWarning("[MainMenu] Leaderboard unavailable: " + ex.Message); OnHighScoreButtonPressed(); }
    }

    // Approved album route UI. Existing relic catalogue and save keys are retained.
    public void OnAlbumButtonPressed()
    {
        if (NewUI(out var canvas))
            AlbumRouteScreen.Open(canvas, allRelics, OnAchievementsButtonPressed, RefreshHome);
    }

    // ---------------- NEW SCREENS ----------------

    /// <summary>True when the restyled screens can be used (art asset found); they open over the home screen.</summary>
    private bool NewUI(out Canvas canvas)
    {
        canvas = mainMenuPanel != null ? mainMenuPanel.GetComponentInParent<Canvas>() : null;
        return canvas != null && MalolosUI.Art != null && mainMenuPanel.GetComponent<MainMenuHome>() != null;
    }

    /// <summary>Coins, best score and relic count on the home screen may have changed.</summary>
    private void RefreshHome()
    {
        if (Application.isPlaying) { SkinShop.ClaimEligibleCollections(CatalogSkins); SkinShop.RepairEquipped(CatalogSkins); }
        var home = mainMenuPanel != null ? mainMenuPanel.GetComponent<MainMenuHome>() : null;
        if (home != null) home.Refresh();
    }

    // "Confirm Exit? -> No"
    public void OnExitConfirmNoPressed()
    {
        ShowMainMenu();
    }

    // "Confirm Exit? -> Yes -> Close Game"
    public void OnExitConfirmYesPressed()
    {
        Debug.Log("Closing game...");

        Application.Quit();

#if UNITY_EDITOR
        // Quit doesn't work in the Editor, so this lets you test the button there
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }

    // ---------------- PANEL SWITCHING ----------------
    private void SetActivePanel(GameObject panelToShow)
    {
        mainMenuPanel.SetActive(panelToShow == mainMenuPanel);
        settingsPanel.SetActive(panelToShow == settingsPanel);
        highScorePanel.SetActive(panelToShow == highScorePanel);
        exitConfirmPanel.SetActive(panelToShow == exitConfirmPanel);

        // Null-checked because existing scenes won't have these panels wired up yet.
        if (achievementsPanel != null)
            achievementsPanel.SetActive(panelToShow == achievementsPanel);

        if (shopPanel != null)
            shopPanel.SetActive(panelToShow == shopPanel);

        if (tutorialPanel != null)
            tutorialPanel.SetActive(panelToShow == tutorialPanel);
    }

    public void RefreshRetainedMenu()
    {
        RefreshCoinBalance(); ShowMainMenu();
        var home = GetComponent<MainMenuHome>(); if (home != null) home.Refresh();
        if (AudioManager.Instance != null) AudioManager.Instance.PlayMenuMusic();
    }

}
