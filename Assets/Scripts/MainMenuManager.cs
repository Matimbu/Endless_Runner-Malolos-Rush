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

    [Header("Performance")]
    [Tooltip("On = 60 FPS, off = 30 FPS. Same style as the mute toggle.")]
    [SerializeField] private Toggle frameRateToggle;

    [Header("Tutorial")]
    [Tooltip("Static how-to-play panel. Content is authored in the scene rather than driven from " +
             "here - it never changes at runtime.")]
    [SerializeField] private GameObject tutorialPanel;

    [Header("Shop")]
    [SerializeField] private GameObject shopPanel;
    [Tooltip("Every skin in the game, in the order they should appear in the shop.")]
    [SerializeField] private List<SkinDefinition> allSkins = new();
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
        LoadSavedSettings();
        RefreshCoinBalance();
        ShowMainMenu();

        if (AudioManager.Instance != null) AudioManager.Instance.PlayMenuMusic();
    }

    // ---------------- TUTORIAL ----------------
    public void OnTutorialButtonPressed()
    {
        SetActivePanel(tutorialPanel);
    }

    public void OnTutorialBackButtonPressed()
    {
        ShowMainMenu();
    }

    // ---------------- SHOP ----------------
    public void OnShopButtonPressed()
    {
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
            if (i >= allSkins.Count) { entry.gameObject.SetActive(false); continue; }

            SkinDefinition skin = allSkins[i];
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
            float baseDuration = i < powerUpBaseDurations.Count ? powerUpBaseDurations[i] : 5f;
            entry.Setup(type, baseDuration, () => OnPowerUpUpgradePressed(type));
        }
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
        // "Start Gameplay -> Go to Gameplay System"
        SceneManager.LoadScene(gameplaySceneName);
    }

    // ---------------- SETTINGS ----------------
    public void OnSettingsButtonPressed()
    {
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

        RefreshFrameRateLabel();
    }

    // ---------------- FRAME RATE ----------------

    /// <summary>
    /// Wire to the frame rate toggle's OnValueChanged. Applies straight away so the change can be
    /// felt while still in the menu - it does not close the panel, only Save does that.
    /// </summary>
    public void OnFrameRateToggleChanged()
    {
        if (syncingSettings || frameRateToggle == null) return;

        DisplaySettings.SetTargetFrameRate(
            frameRateToggle.isOn ? DisplaySettings.Fps60 : DisplaySettings.Fps30);
    }

    private void RefreshFrameRateLabel()
    {
        if (frameRateToggle == null) return;

        // Guarded so writing the saved value into the toggle doesn't come straight back as if the
        // player had flipped it.
        syncingSettings = true;
        frameRateToggle.isOn = DisplaySettings.Is60;
        syncingSettings = false;
    }

    // True while settings controls are being populated from saved values rather than by the player.
    private bool syncingSettings;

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
    public void OnHighScoreButtonPressed()
    {
        int highScore = PlayerPrefs.GetInt(HIGH_SCORE_KEY, 0);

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
        PopulateAchievements();
        SetActivePanel(achievementsPanel);
    }

    public void OnAchievementsBackButtonPressed()
    {
        ShowMainMenu();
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
        SetActivePanel(exitConfirmPanel);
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
}