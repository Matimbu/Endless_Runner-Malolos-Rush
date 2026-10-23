using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

/// <summary>
/// Handles the Game Over flow for the Gameplay scene:
///   Player hits obstacle -> EndGame() called -> shows Game Over panel,
///   saves high score if beaten, offers Retry (reload Gameplay) or
///   Back to Menu (load MainMenu scene).
///
/// Setup: Attach to an empty "GameManager" GameObject in your GamePlay scene.
/// Assign the Game Over panel and its texts/buttons in the Inspector.
/// </summary>
public class GameManager : MonoBehaviour
{
    // Simple singleton so PlayerController can call GameManager.Instance.EndGame(...)
    public static GameManager Instance { get; private set; }

    [Header("Game Over UI")]
    [SerializeField] private GameObject gameOverPanel;
    [SerializeField] private TMP_Text finalScoreText;
    [SerializeField] private TMP_Text highScoreText;
    [SerializeField] private TMP_Text newHighScoreLabel; // optional "NEW HIGH SCORE!" text, can be left empty
    [SerializeField] private TMP_Text finalCoinsText; // optional "Coins: X" on Game Over panel

    [Header("HUD (hidden during Game Over)")]
    [SerializeField] private GameObject hudScoreText;
    [SerializeField] private TMP_Text hudCoinText;
    [SerializeField] private GameObject powerUpsText;
    [SerializeField] private GameObject zoneDisplay;
    [SerializeField] private GameObject guardProximityDisplay;

    [Header("Pause")]
    [SerializeField] private GameObject pausePanel;

    [Header("Scene Names")]
    [Tooltip("Must match the exact Gameplay scene name in Build Profiles")]
    [SerializeField] private string gameplaySceneName = "GamePlay";
    [Tooltip("Must match the exact Main Menu scene name in Build Profiles")]
    [SerializeField] private string mainMenuSceneName = "MainMenu";

    [Header("Scoring")]
    [Tooltip("How many points each coin adds to the Final Score (Distance + Coin Score, per capstone design)")]
    [SerializeField] private int pointsPerCoin = 10;
    [Tooltip("Base bonus points earned per second while the Guard is Far away (multiplied by the Guard's current multiplier)")]
    [SerializeField] private float bonusPointsPerSecond = 5f;

    private const string HIGH_SCORE_KEY = "HighScore";

    /// <summary>Coins banked across all runs. Public because SkinShop spends from this same bank -
    /// one key shared deliberately, so a shop balance can never drift from what was actually earned.</summary>
    public const string TOTAL_COINS_KEY = "TotalCoins";

    private bool isGameOver = false;
    private bool isPaused = false;
    private int coinsThisRun = 0;
    private float guardBonusAccumulator = 0f;

    public int CoinsThisRun => coinsThisRun;
    public int CurrentGuardBonus => Mathf.RoundToInt(guardBonusAccumulator);
    public bool IsGameOver => isGameOver;
    // the "Continue?" card counts as paused: no input, showcases wait
    public bool IsPaused => isPaused || offeringRevive;

    private void Awake()
    {
        // Basic singleton setup - only one GameManager should exist per scene. One left over in a scene that's being
        // replaced (SceneLoader keeps the old scene loaded, switched off, until the new one is up) is taken over.
        if (Instance != null && Instance != this && Instance.gameObject.scene == gameObject.scene)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    private void Start()
    {
        if (gameOverPanel != null)
            gameOverPanel.SetActive(false);

        if (hudScoreText != null)
            hudScoreText.SetActive(true);

        if (hudCoinText != null)
        {
            hudCoinText.gameObject.SetActive(true);
            hudCoinText.text = "0";
        }

        if (powerUpsText != null)
            powerUpsText.SetActive(true);

        if (zoneDisplay != null)
            zoneDisplay.SetActive(true);

        if (guardProximityDisplay != null)
            guardProximityDisplay.SetActive(true);

        if (pausePanel != null)
            pausePanel.SetActive(false);

        // Make sure gameplay isn't paused from a previous run
        isPaused = false;
        Time.timeScale = 1f;

        if (AudioManager.Instance != null) AudioManager.Instance.PlayGameplayMusic();
    }

    private void Update()
    {
        if (isGameOver) return;

        // Accumulate bonus score while the Guard is Far (multiplier > 1), per the capstone
        // flowchart's "Increase Score Multiplier" branch. Normal/Close proximity = no bonus.
        if (GuardController.Instance != null)
        {
            float multiplier = GuardController.Instance.CurrentScoreMultiplier;
            if (multiplier > 1f)
            {
                guardBonusAccumulator += bonusPointsPerSecond * multiplier * Time.deltaTime;
            }
        }
    }

    /// <summary>
    /// Called by CoinCollectible when the player picks up a coin.
    /// </summary>
    public void AddCoins(int amount)
    {
        if (isGameOver) return;

        coinsThisRun += amount;

        if (hudCoinText != null)
        {
            hudCoinText.text = coinsThisRun.ToString("N0");
            PunchCoinText();
        }
    }

    [Header("Coin Counter Punch")]
    [Tooltip("How much the coin counter scales up when a coin lands. 1 = no punch.")]
    [SerializeField] private float coinPunchScale = 1.25f;
    [SerializeField] private float coinPunchDuration = 0.18f;

    private Coroutine coinPunchRoutine;

    /// <summary>
    /// Pops the coin counter so the number visibly reacts instead of silently ticking over. Restarts
    /// rather than stacking, so a run of coins under the magnet reads as continuous pulsing.
    /// </summary>
    private void PunchCoinText()
    {
        if (coinPunchScale <= 1f || !isActiveAndEnabled) return;

        if (coinPunchRoutine != null) StopCoroutine(coinPunchRoutine);
        coinPunchRoutine = StartCoroutine(CoinPunchRoutine());
    }

    private System.Collections.IEnumerator CoinPunchRoutine()
    {
        Transform t = hudCoinText.transform;
        Vector3 baseScale = Vector3.one;
        float elapsed = 0f;

        while (elapsed < coinPunchDuration)
        {
            elapsed += Time.unscaledDeltaTime; // survives the showcase's slow motion
            float k = elapsed / coinPunchDuration;
            // Out and back within the one duration.
            float scale = Mathf.Lerp(coinPunchScale, 1f, k);
            t.localScale = baseScale * scale;
            yield return null;
        }

        t.localScale = baseScale;
        coinPunchRoutine = null;
    }

    /// <summary>
    /// Called by PlayerController when the player hits an obstacle.
    /// Pass in the player's distance traveled - this method combines it with
    /// coins collected to compute the capstone-design Final Score:
    ///   Final Score = Distance Score + Coin Score (Coins x pointsPerCoin)
    /// </summary>
    [Header("Revive")]
    [Tooltip("Coins for the first revive in a run; each further revive in the same run doubles it (100, 200, 400...)")]
    [SerializeField] private int reviveBaseCost = 100;
    [Tooltip("Seconds of the fall shown before the Continue card appears (real time)")]
    [SerializeField] private float reviveOfferDelay = 1.0f;
    [Tooltip("Seconds the Continue card waits before it counts as No")]
    [SerializeField] private float reviveCountdown = 5f;
    [Tooltip("Invincible seconds after a revive")]
    [SerializeField] private float reviveGrace = 2f;
    private int revivesThisRun;
    private bool offeringRevive;
    private int pendingDistanceScore;

    public int ReviveCost => reviveBaseCost << Mathf.Min(revivesThisRun, 10);
    private int CoinsAvailable => PlayerPrefs.GetInt(TOTAL_COINS_KEY, 0) + coinsThisRun;

    public void EndGame(int distanceScore)
    {
        if (isGameOver || offeringRevive) return;

        // Revive offer first (when affordable): the fall plays, then "Continue?" - if declined, Game Over goes on.
        if (CoinsAvailable >= ReviveCost && gameOverPanel != null)
        {
            offeringRevive = true;
            pendingDistanceScore = distanceScore;
            StartCoroutine(OfferRevive());
            return;
        }
        FinishGameOver(distanceScore, false);
    }

    private System.Collections.IEnumerator OfferRevive()
    {
        yield return new WaitForSecondsRealtime(reviveOfferDelay);
        Time.timeScale = 0f;
        var canvas = gameOverPanel.GetComponentInParent<Canvas>();
        if (canvas == null) { DeclineRevive(); yield break; }
        LeaderboardUI.ShowRevive(canvas.rootCanvas, ReviveCost, CoinsAvailable, reviveCountdown,
                                 finalScoreText != null ? finalScoreText.font : null, leaderboardBodyFont,
                                 AcceptRevive, DeclineRevive);
    }

    private void AcceptRevive()
    {
        int cost = ReviveCost;
        int bank = PlayerPrefs.GetInt(TOTAL_COINS_KEY, 0);
        int fromBank = Mathf.Min(bank, cost);
        PlayerPrefs.SetInt(TOTAL_COINS_KEY, bank - fromBank);
        PlayerPrefs.Save();
        coinsThisRun = Mathf.Max(0, coinsThisRun - (cost - fromBank));   // the rest comes out of this run's coins
        if (hudCoinText != null) hudCoinText.text = coinsThisRun.ToString("N0");
        revivesThisRun++;

        offeringRevive = false;
        Time.timeScale = 1f;
        var pc = FindFirstObjectByType<PlayerController>();
        if (pc != null) pc.Revive(reviveGrace);
        if (GuardController.Instance != null) GuardController.Instance.ResetAfterRevive(6f);
        if (RoadSpawner.Instance != null) RoadSpawner.Instance.ClearAroundPlayer(35f);
        AudioManager.Play(AudioManager.Sfx.ButtonConfirm);
    }

    private void DeclineRevive()
    {
        offeringRevive = false;
        FinishGameOver(pendingDistanceScore, true);   // the fall already played
    }

    private void FinishGameOver(int distanceScore, bool skipDelay)
    {
        if (isGameOver) return;
        isGameOver = true;

        int coinScore = coinsThisRun * pointsPerCoin;
        int guardBonus = CurrentGuardBonus;
        int finalScore = distanceScore + coinScore + guardBonus;

        int previousHighScore = PlayerPrefs.GetInt(HIGH_SCORE_KEY, 0);
        bool isNewHighScore = finalScore > previousHighScore;

        if (isNewHighScore)
        {
            PlayerPrefs.SetInt(HIGH_SCORE_KEY, finalScore);
            PlayerPrefs.Save();
        }

        // Save total coins collected across all runs (coin economy total)
        int totalCoins = PlayerPrefs.GetInt(TOTAL_COINS_KEY, 0) + coinsThisRun;
        PlayerPrefs.SetInt(TOTAL_COINS_KEY, totalCoins);
        PlayerPrefs.Save();

        int highScoreToShow = isNewHighScore ? finalScore : previousHighScore;
        lastFinalScore = finalScore;
        lastDistanceScore = distanceScore;

        if (finalScoreText != null)
            finalScoreText.text = finalScore.ToString("N0");

        if (highScoreText != null)
            highScoreText.text = "Best: " + highScoreToShow;

        if (finalCoinsText != null)
            finalCoinsText.text = "Coins: " + coinsThisRun;

        if (newHighScoreLabel != null)
            newHighScoreLabel.gameObject.SetActive(isNewHighScore);

        // Let the "caught" moment play out (player stumbles back and falls, guard walks up)
        // before the panel appears and gameplay freezes.
        if (gameOverDelay > 0f && !skipDelay) StartCoroutine(ShowGameOverAfterDelay());
        else ShowGameOverPanel();
    }

    [Header("Caught Moment")]
    [Tooltip("Seconds of real time between the catch/crash and the Game Over panel + freeze, " +
             "so the fall and the guard's walk-up can play. 0 = old instant behaviour.")]
    [SerializeField] private float gameOverDelay = 2.2f;

    private System.Collections.IEnumerator ShowGameOverAfterDelay()
    {
        yield return new WaitForSecondsRealtime(gameOverDelay);
        ShowGameOverPanel();
    }

    [Header("Leaderboard")]
    [Tooltip("Show the SQLite leaderboard (Top 5 + Personal Best, name entry on a top score) at Game Over")]
    [SerializeField] private bool showLeaderboard = true;
    [Tooltip("Body font for the leaderboard card (Montserrat). Titles use the Final Score text's font.")]
    [SerializeField] private TMP_FontAsset leaderboardBodyFont;
    private int lastFinalScore, lastDistanceScore;

    private void ShowGameOverPanel()
    {
        if (gameOverPanel != null)
            gameOverPanel.SetActive(true);

        if (showLeaderboard && gameOverPanel != null)
        {
            var canvas = gameOverPanel.GetComponentInParent<Canvas>();
            if (canvas != null)
            {
                try
                {
                    LeaderboardUI.ShowAfterRun(canvas.rootCanvas, lastFinalScore, coinsThisRun, lastDistanceScore,
                                               finalScoreText != null ? finalScoreText.font : null, leaderboardBodyFont);
                }
                catch (System.Exception ex)
                {
                    Debug.LogWarning("[GameManager] Leaderboard unavailable: " + ex.Message);   // never block Game Over
                }
            }
        }

        if (hudScoreText != null)
            hudScoreText.SetActive(false);

        if (hudCoinText != null)
            hudCoinText.gameObject.SetActive(false);

        if (powerUpsText != null)
            powerUpsText.SetActive(false);

        if (zoneDisplay != null)
            zoneDisplay.SetActive(false);

        if (guardProximityDisplay != null)
            guardProximityDisplay.SetActive(false);

        // Freeze gameplay behind the panel (optional - remove if you don't want a hard pause)
        Time.timeScale = 0f;
    }

    // ---------------- PAUSE ----------------

    // Wire this to the in-game Pause button's OnClick()
    public void OnPauseButtonPressed()
    {
        if (isGameOver || isPaused) return;

        isPaused = true;
        Time.timeScale = 0f;

        if (pausePanel != null)
            pausePanel.SetActive(true);
    }

    // Wire this to the Pause panel's "Resume" button OnClick()
    public void OnResumeButtonPressed()
    {
        if (!isPaused) return;

        isPaused = false;
        // back to the speed the game was at - the slow motion of a landmark showcase if one was playing
        var showcase = LandmarkShowcaseManager.Instance;
        Time.timeScale = showcase != null && showcase.IsShowcasing ? showcase.ShowcaseTimeScale : 1f;

        if (pausePanel != null)
            pausePanel.SetActive(false);
    }

    // Wire this to the Pause panel's "Main Menu" button OnClick()
    public void OnPauseMainMenuButtonPressed()
    {
        isPaused = false;
        Time.timeScale = 1f;
        SceneLoader.Go(mainMenuSceneName);   // behind the loading screen, not a frozen frame
    }

    // ---------------- BUTTON HANDLERS ----------------

    // Wire this to the Game Over panel's "Retry" button OnClick()
    public void OnRetryButtonPressed()
    {
        Time.timeScale = 1f;
        SceneLoader.Go(gameplaySceneName);   // behind the loading screen; the old plain reload froze ~3 s
    }

    // Wire this to the Game Over panel's "Menu" button OnClick()
    public void OnMenuButtonPressed()
    {
        Time.timeScale = 1f;
        SceneLoader.Go(mainMenuSceneName);   // behind the loading screen, not a frozen frame
    }
}