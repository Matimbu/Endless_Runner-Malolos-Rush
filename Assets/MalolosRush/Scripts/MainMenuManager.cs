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
    [Tooltip("The Home panel (MainMenuHome builds the real menu on it). Every other page is a runtime MenuScreen.")]
    [SerializeField] private GameObject mainMenuPanel;

    [Header("Relics")]
    [Tooltip("Every relic definition in the game, same assets referenced by RelicManager in the GamePlay scene.")]
    [SerializeField] private List<RelicDefinition> allRelics = new();

    [Header("Shop")]
    [Tooltip("Every skin in the game, in the order they should appear in the shop.")]
    [SerializeField] private SkinCatalog skinCatalog;
    [SerializeField, HideInInspector] private List<SkinDefinition> allSkins = new();
    public List<SkinDefinition> CatalogSkins => skinCatalog != null ? skinCatalog.skins : allSkins;

    [Header("Power-Up Upgrades")]
    [Tooltip("The power-ups offered for upgrade, in shop order. Ambulance can be listed - it shows " +
             "as INSTANT and can't be bought, since its effect has no duration to extend.")]
    [SerializeField]
    private List<PowerUpType> upgradeablePowerUps = new()
    {
        PowerUpType.CoinMagnet, PowerUpType.CobraEnergyDrink,
        PowerUpType.Motorcycle, PowerUpType.CrowdEvasion, PowerUpType.Ambulance,
    };
    [Tooltip("Base durations, read from the GamePlay scene's PowerUpManager. Kept here because the " +
             "menu has no PowerUpManager to ask - keep in step if those are retuned.")]
    [SerializeField]
    private List<float> powerUpBaseDurations = new() { 6f, 6f, 5f, 4f, 0.1f };

    [Header("Gameplay Scene")]
    [Tooltip("Exact name of your gameplay scene, must be added in Build Settings")]
    [SerializeField] private string gameplaySceneName = "Gameplay";

    private void Start()
    {
        GameManager.RecoverInterruptedRun();   // a run cut off by a call or an OS kill still banks its coins and relic keys
        SkinShop.ClaimEligibleCollections(CatalogSkins);
        SkinShop.RepairEquipped(CatalogSkins);
        ShowMainMenu();

        if (AudioManager.Instance != null) AudioManager.Instance.PlayMenuMusic();

        // Load the city ahead of Play: behind a loading screen when the app first opens, in the background on
        // later visits to the menu, so Start doesn't freeze
        SceneLoader.PreloadOnFirstLaunch(gameplaySceneName);
        _ = OnlineAccounts.Instance;
        CloudSave.Existing?.RequestSync();
        // Start immediately with the saved identity (or local guest). Google connection lives in Settings.
        PlayerAccount.EntryChosen = true;
        if (!PlayerAccount.IsGuest) OnlineAccounts.Instance.SyncNow();
    }

    // ---------------- TUTORIAL ----------------
    public void OnTutorialButtonPressed()
    {
        if (NewUI(out var canvas)) MenuScreen.Open<HowToPlayScreen>(canvas, s => s.OnPlay = OnPlayButtonPressed, RefreshHome);
    }

    // ---------------- SHOP (power-up upgrades; opened from the ME hub) ----------------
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
        var types = ShopPowerUps();
        for (int i = 0; i < types.Count; i++) list.Add(i < upgradeablePowerUps.Count ? ShopBaseDuration(i) : PowerUpUpgrades.BaseSeconds);
        return list;
    }

    // 21 Nov (DON: "Shop + How To Play" for the pack's power-ups): the serialized list in the menu scene predates them, so they are
    // appended here instead of editing the scene. Siesta Time is left out (it no longer spawns).
    static readonly PowerUpType[] PackPowerUps = { PowerUpType.JumpBoots, PowerUpType.DoublePera, PowerUpType.Motorbike, PowerUpType.HintCandle };
    List<PowerUpType> ShopPowerUps()
    {
        var list = new List<PowerUpType>(upgradeablePowerUps);
        foreach (var t in PackPowerUps) if (!list.Contains(t)) list.Add(t);
        return list;
    }

    // ---------------- MAIN MENU ----------------
    public void ShowMainMenu()
    {
        if (mainMenuPanel != null) mainMenuPanel.SetActive(true);
    }

    // ---------------- PLAY ----------------
    public void OnPlayButtonPressed()
    {
        if (!CloudSave.CanMutate) { OnSettingsButtonPressed(); return; }
        // 15 Nov 2026: first run only: "How old are you?" (an age BAND, kept on the phone only; see AgeBand). Pressing START continues here.
        if (!AgeBand.IsSet && NewUI(out var ageCanvas)) { AgeBandPopup.ShowIfNeeded(ageCanvas, OnPlayButtonPressed); return; }
        PlayerAccount.EntryChosen = true;
        // "Start Gameplay -> Go to Gameplay System" - switches to the preloaded scene, or shows the loading bar
        SceneLoader.PlayFromMenu(gameplaySceneName);
    }

    // ---------------- SETTINGS ----------------
    public void OnSettingsButtonPressed()
    {
        // 10 Nov 2026 (DON, tester report #14): no EXIT GAME row any more; phones close apps themselves.
        // OnExitButtonPressed is kept; pass it again as OnExitRequested to bring the row back.
        if (NewUI(out var canvas)) MenuScreen.Open<SettingsScreen>(canvas, null, RefreshHome);
    }

    // ---------------- WIKI MALOLOS (replaces the old Album page) ----------------
    public void OnWikiButtonPressed()
    {
        if (NewUI(out var canvas)) MenuScreen.Open<WikiMalolosScreen>(canvas, null, RefreshHome);
    }

    // ---------------- LEADERBOARD (ME hub) ----------------
    [Header("Leaderboard")]
    [Tooltip("Title font for the leaderboard card (Barlow Condensed)")]
    [SerializeField] private TMP_FontAsset leaderboardTitleFont;
    [Tooltip("Body font for the leaderboard card (Montserrat)")]
    [SerializeField] private TMP_FontAsset leaderboardBodyFont;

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

    // ---------------- EXIT ----------------
    public void OnExitButtonPressed()
    {
        if (NewUI(out var canvas))
            ConfirmPopup.Show(canvas, "LEAVING ALREADY?", "Your coins, relics and scores are saved.\nThe guard will be waiting!",
                              "EXIT", "STAY", OnExitConfirmYesPressed, null);
    }

    // ---------------- PAGES ----------------
    // Standard Back: a page returns to the page that opened it. Home pages return to Home, ME pages to ME,
    // and Relics opened from the Album returns to the Album.
    private void OpenShopScreen(Canvas canvas, System.Action closed)
    {
        MenuScreen.Open<ShopScreen>(canvas, s =>
        {
            s.Skins = CatalogSkins; s.PowerUps = ShopPowerUps(); s.BaseDurations = ShopBaseDurations();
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

    // ME hub: Customize, Power-Ups and Leaderboards are the only things it opens.
    public void OnProfileButtonPressed()
    {
        if (NewUI(out var canvas)) MenuScreen.Open<PlayerProfileScreen>(canvas, screen =>
        {
            screen.Skins = CatalogSkins;
            screen.Catalog = skinCatalog;
            screen.RelicsFound = RelicsFound; screen.RelicsTotal = RelicsTotal;
            screen.OnScores = OpenScoresFromMe;
            screen.OnShop = OpenPowerUpsFromMe;
            screen.OnReopen = OnProfileButtonPressed;
        }, RefreshHome);
    }

    private void OpenPowerUpsFromMe()
    {
        if (NewUI(out var canvas)) OpenShopScreen(canvas, OnProfileButtonPressed);
    }

    private void OpenScoresFromMe()
    {
        var canvas = mainMenuPanel != null ? mainMenuPanel.GetComponentInParent<Canvas>() : null;
        if (canvas == null) return;
        // Popup over the ME profile (which stays open behind it); closing it just reveals ME again.
        try { LeaderboardUI.ShowBoard(canvas.rootCanvas, leaderboardTitleFont, leaderboardBodyFont); }
        catch (System.Exception ex) { Debug.LogWarning("[MainMenu] Leaderboard unavailable: " + ex.Message); }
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

    public void RefreshRetainedMenu()
    {
        CloudSave.ProgressChanged(); CloudSave.Existing?.RequestSync();
        ShowMainMenu();
        var home = GetComponent<MainMenuHome>(); if (home != null) home.Refresh();
        if (AudioManager.Instance != null) AudioManager.Instance.PlayMenuMusic();
    }

}
