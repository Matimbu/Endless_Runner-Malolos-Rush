using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

/// <summary>
/// Handles the Game Over flow for the Gameplay scene:
///   Player hits obstacle -> optional revive -> eligible relic quiz -> final score/save -> Game Over,
///   offers Retry (reload Gameplay) or
///   Back to Menu (load MainMenu scene).
///
/// Setup: Attach to an empty "GameManager" GameObject in your GamePlay scene.
/// Assign the Game Over panel and its texts/buttons in the Inspector.
/// </summary>
[DefaultExecutionOrder(-200)]
public class GameManager : MonoBehaviour
{
    // Simple singleton so PlayerController can call GameManager.Instance.EndGame(...)
    public static GameManager Instance { get; private set; }

    [Header("Run mode")]
    [SerializeField] private bool guardEnabled = false;
    public bool GuardEnabled => guardEnabled;
    public static bool IsGuardModeEnabled => Instance != null && Instance.guardEnabled;

    [Header("Game Over UI")]
    [SerializeField] private GameObject gameOverPanel;
    [SerializeField] private TMP_Text finalScoreText;
    [SerializeField] private TMP_Text highScoreText;
    [SerializeField] private TMP_Text newHighScoreLabel; // optional "NEW HIGH SCORE!" text, can be left empty
    [SerializeField] private TMP_Text finalCoinsText; // optional "Coins: X" on Game Over panel

    [Header("HUD (hidden during Game Over)")]
    [SerializeField] private GameObject hudScoreText;
    [SerializeField] private TMP_Text hudCoinText;
    public TMP_Text HudCoinText => hudCoinText;   // 21 Nov: RunFx bounces it on every coin
    /// <summary>21 Nov: trick points (Lakas meter, close calls, sabit) go into the same bonus as the power-up bonus, so the live HUD score and the final score both include them.</summary>
    public void AddBonusScore(int points)
    {
        if (isGameOver || points <= 0) return;
        powerUpBonusScore = (int)System.Math.Min(int.MaxValue, (long)powerUpBonusScore + points);
    }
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
    private int powerUpBonusScore;

    public int CoinsThisRun => coinsThisRun;

    // ---- Heritage Relics (3 Nov 2026 relic economy) ----
    // Keys picked up this run are counted here and banked once at Game Over (RelicWallet.TryAwardRun with this run's ID).
    private int relicsThisRun;
    private string runId = System.Guid.NewGuid().ToString("N");
    public int RelicsThisRun => relicsThisRun;
    /// <summary>Relics banked by the run that just ended (shown on the Run Over card).</summary>
    public int LastRunRelics { get; private set; }
    /// <summary>Run count changed (HUD counter and "+1").</summary>
    public event System.Action<int> RelicsThisRunChanged;

    /// <summary>Called once per Heritage Key pickup. Ignored after Game Over, so a late trigger cannot add to a banked run.</summary>
    public bool AddHeritageRelic()
    {
        if (isGameOver || HasFinalizedScore) return false;
        relicsThisRun++;
        RelicsThisRunChanged?.Invoke(relicsThisRun);
        return true;
    }
    public int CurrentGuardBonus => guardEnabled ? Mathf.RoundToInt(guardBonusAccumulator) : 0;
    public int CurrentPowerUpBonus => powerUpBonusScore;
    public int CurrentCoinScore => coinsThisRun * pointsPerCoin;
    public bool IsGameOver => isGameOver;
    public const int QuizCorrectBonus = 500;
    public RelicQuizCard ActiveQuiz { get; private set; }
    public bool HasFinalizedScore { get; private set; }
    public int LastQuizBonus { get; private set; }
    public int LastFinalScore => lastFinalScore;
    public int LastDistanceScore => lastDistanceScore;
    public RelicRunProgress RunRelics { get; private set; }
    public readonly System.Collections.Generic.List<RelicRunProgress> RunSets = new();
    private AlbumRouteScreen activeRunAlbum;
    private bool ledgerRecorded;
    public int LastLaps { get; private set; }
    private void RecordRunLedger(int distance)
    {
        if (ledgerRecorded || !HasRunStarted || !Application.isPlaying || TestRun.Active) return;
        ledgerRecorded = true;
        int pieces = 0; bool complete = false; string sets = "";
        foreach (var run in FindObjectsByType<RelicRunProgress>(FindObjectsSortMode.None))
            if (run.gameObject.scene == gameObject.scene)
            {
                pieces += run.CollectedCount; complete |= run.IsComplete;
                if (run.Definition != null && run.CollectedCount > 0)
                    sets += (sets.Length > 0 ? ", " : "") + run.Definition.landmarkName + " " + run.CollectedCount + "/3";
            }
        LastLaps = LandmarkZoneManager.Instance != null ? LandmarkZoneManager.Instance.CompletedLaps : 0;
        RunLedger.RecordRun(distance, LastLaps, pieces, complete, sets);
    }
    private void OnApplicationQuit()
    {
        var player = FindFirstObjectByType<PlayerController>();
        if (player != null && player.gameObject.scene == gameObject.scene) RecordRunLedger(Mathf.FloorToInt(player.CurrentDistance));
    }
    // ---------------- interrupted-run autosave ----------------
    // Coins and relic keys are banked only when a run ends. If the phone call, home button or an OS kill interrupts a run,
    // the run's earnings are journaled when the app is paused and banked at the next launch (once, by run ID).
    const string PendingCoinsKey = "PendingRunCoins_v1", PendingRelicsKey = "PendingRunRelics_v1", PendingRunKey = "PendingRunId_v1";
    private void OnApplicationPause(bool paused) { if (paused) { SaveInterruptedRun(); AutoPause(); } }
    private void OnApplicationFocus(bool focused) { if (!focused) AutoPause(); }
    // A call, the home button or the notification shade must not leave the run going: open the pause menu (CONTINUE counts down).
    private void AutoPause()
    {
        if (Application.isEditor || TestRun.Active || !HasRunStarted || HasFinalizedScore || isGameOver || IsPaused || SceneLoader.IsGameplaySuspended) return;   // Editor focus changes must not pause tests
        OnPauseButtonPressed();
    }
    private void SaveInterruptedRun()
    {
        if (TestRun.Active || !HasRunStarted || HasFinalizedScore || isGameOver || (coinsThisRun <= 0 && relicsThisRun <= 0)) return;
        PlayerPrefs.SetInt(PendingCoinsKey, coinsThisRun);
        PlayerPrefs.SetInt(PendingRelicsKey, relicsThisRun);
        PlayerPrefs.SetString(PendingRunKey, runId);
        PlayerPrefs.Save();
    }
    static void ClearPendingRun()
    {
        PlayerPrefs.DeleteKey(PendingCoinsKey); PlayerPrefs.DeleteKey(PendingRelicsKey); PlayerPrefs.DeleteKey(PendingRunKey);
    }
    /// <summary>2 Dec 2026 (DON): Developer Mode only - the DEMO panel adds or takes saved coins (the bank, never below 0). The coins of
    /// the run in progress are untouched and still bank at the end as usual. Returns the new bank.</summary>
    public static int DevAdjustBank(int delta)
    {
        int bank = PlayerPrefs.GetInt(TOTAL_COINS_KEY, 0);
        if (!AdminMode.UnlockAll || delta == 0) return bank;
        bank = (int)System.Math.Max(0L, System.Math.Min(int.MaxValue, (long)bank + delta));
        PlayerPrefs.SetInt(TOTAL_COINS_KEY, bank); PlayerPrefs.Save(); CloudSave.ProgressChanged();
        return bank;
    }
    /// <summary>Call once at app launch, before the city is prepared: banks the coins and relic keys of a run that was cut off.</summary>
    public static void RecoverInterruptedRun()
    {
        string id = PlayerPrefs.GetString(PendingRunKey, "");
        if (string.IsNullOrEmpty(id)) return;
        int coins = Mathf.Max(0, PlayerPrefs.GetInt(PendingCoinsKey, 0)), relics = Mathf.Max(0, PlayerPrefs.GetInt(PendingRelicsKey, 0));
        ClearPendingRun();
        if (coins > 0)
            PlayerPrefs.SetInt(TOTAL_COINS_KEY, (int)System.Math.Min(int.MaxValue, (long)PlayerPrefs.GetInt(TOTAL_COINS_KEY, 0) + coins));
        PlayerPrefs.Save();
        if (relics > 0) RelicWallet.TryAwardRun(id, relics);
        CloudSave.ProgressChanged();
    }
    private void OnDestroy() { if (Instance == this) Instance = null; }
    // the "Continue?" card counts as paused: no input, showcases wait
    public bool IsPaused => isPaused || offeringRevive || resumeCountdown != null;
    Coroutine resumeCountdown;
    RunPausePresentation pausePresentation;
    public RunPausePresentation PausePresentation => pausePresentation != null ? pausePresentation : pausePresentation = RunPausePresentation.Create(transform);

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
        SceneLoader.RegisterGameplay(this);
        if (!guardEnabled)
            foreach (var guard in FindObjectsByType<GuardController>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (guard.gameObject.scene == gameObject.scene) guard.gameObject.SetActive(false);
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
            guardProximityDisplay.SetActive(guardEnabled);

        if (pausePanel != null)
            pausePanel.SetActive(false);

        // Make sure gameplay isn't paused from a previous run
        isPaused = false;
        HasRunStarted = !SceneLoader.IsGameplaySuspended;
        Time.timeScale = SceneLoader.IsGameplaySuspended ? 0f : 1f;

        if (HasRunStarted && AudioManager.Instance != null) AudioManager.Instance.PlayGameplayMusic();
    }

    private void Update()
    {
        if (isGameOver || SceneLoader.IsGameplaySuspended) return;

        // Accumulate bonus score while the Guard is Far (multiplier > 1), per the capstone
        // flowchart's "Increase Score Multiplier" branch. Normal/Close proximity = no bonus.
        if (guardEnabled && GuardController.Instance != null)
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

        if (amount <= 0) return;
        coinsThisRun = (int)System.Math.Min(int.MaxValue, (long)coinsThisRun + amount);
        RunGoals.Add(RunGoals.Kind.Coins, amount);   // 15 Nov: run goals

        if (hudCoinText != null)
        {
            hudCoinText.text = coinsThisRun.ToString("N0");
            PunchCoinText();
        }
    }

    /// <summary>Inipit adds points, never extra spendable coins. Fused pickups use the same per-coin rule.</summary>
    public void AddCoinPickup(int baseValue, int bonusPerCoin)
    {
        if (isGameOver || baseValue <= 0) return;
        // 15 Nov 2026 (pack 1): Double Pera counts every coin twice (coins and the Inipit bonus score both use the doubled value)
        if ((PowerUpManager.Instance != null && PowerUpManager.Instance.IsDoublePeraActive) || Bilis.Active || RunMechanics.FeverActive) baseValue *= 2;   // 21 Nov: the BILIS gate doubles coins too; 28 Nov: so does Relic Fever
        AddCoins(baseValue);
        powerUpBonusScore = (int)System.Math.Min(int.MaxValue,
            (long)powerUpBonusScore + (long)baseValue * Mathf.Max(0, bonusPerCoin));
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
    [HideInInspector, Tooltip("Legacy serialized field retained; GetReviveCost uses the approved 100,200,500,1000,+1000 rule.")]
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

    public static int GetReviveCost(int used)
    {
        if (used <= 0) return 100;
        if (used == 1) return 200;
        if (used == 2) return 500;
        return (int)System.Math.Min(int.MaxValue, ((long)used - 2) * 1000);
    }
    public int ReviveCost => GetReviveCost(revivesThisRun);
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
        if (!offeringRevive || isGameOver) return;
        int cost = ReviveCost;
        int bank = PlayerPrefs.GetInt(TOTAL_COINS_KEY, 0);
        int fromBank = Mathf.Min(bank, cost);
        if (!TestRun.Active)   // test runs revive for free and never touch the saved coin bank
        {
            PlayerPrefs.SetInt(TOTAL_COINS_KEY, bank - fromBank);
            PlayerPrefs.Save();
        }
        coinsThisRun = Mathf.Max(0, coinsThisRun - (cost - fromBank));   // the rest comes out of this run's coins
        if (hudCoinText != null) hudCoinText.text = coinsThisRun.ToString("N0");
        revivesThisRun++;

        offeringRevive = false;
        Time.timeScale = 1f;
        var pc = FindFirstObjectByType<PlayerController>();
        if (pc != null) pc.Revive(reviveGrace);
        if (guardEnabled && GuardController.Instance != null) GuardController.Instance.ResetAfterRevive(6f);
        // 7 Nov: 2-3 s of safe road, then an easy pattern; distance, score and speed progression are kept
        if (RoadSpawner.Instance != null) RoadSpawner.Instance.RecoverAfterRevive();
        AudioManager.Play(AudioManager.Sfx.ButtonConfirm);
    }

    private void DeclineRevive()
    {
        if (!offeringRevive || isGameOver) return;
        offeringRevive = false;
        FinishGameOver(pendingDistanceScore, true);   // the fall already played
    }

    private void FinishGameOver(int distanceScore, bool skipDelay)
    {
        if (isGameOver) return;
        isGameOver = true;
        StartCoroutine(ResolveGameOver(distanceScore, skipDelay));
    }

    private System.Collections.IEnumerator ResolveGameOver(int distanceScore, bool skipDelay)
    {
        // Preserve the caught animation before freezing. Revive decline has already played it.
        if (gameOverDelay > 0f && !skipDelay) yield return new WaitForSecondsRealtime(gameOverDelay);
        Time.timeScale = 0f;
        HideRunHud();

        int quizBonus = 0;
        RunSets.Clear();
        foreach (var run in FindObjectsByType<RelicRunProgress>(FindObjectsSortMode.None))
            if (run.gameObject.scene == gameObject.scene && run.Definition != null) RunSets.Add(run);
        RunSets.Sort((a,b) => a.CompletionOrder.CompareTo(b.CompletionOrder));
        RunRelics = RunSets.Count > 0 ? RunSets[0] : null;
        var canvas = gameOverPanel != null ? gameOverPanel.GetComponentInParent<Canvas>() : null;
        // Every completed landmark gets its question. Latest user decision removes the former two-quiz cap.
        foreach (var progress in RunSets)
        {
            if (!progress.IsComplete || progress.QuizResolved) continue;
            if (!QuizSettings.Enabled)
            {
                // Quiz switched off: completing the 3 pieces counts as passed. No quiz attempt is invented for the Ledger.
                if (progress.TryRecordQuizResult(true))
                {
                    quizBonus += QuizCorrectBonus;
                    // A landmark's quiz relic is a one-time reward: only the pass that first unlocks its story pays it.
                    if (RelicAlbumProgress.TryUnlock(progress)) RelicWallet.TryAwardQuiz(progress);
                }
                continue;
            }
            if (canvas == null) continue;
            ActiveQuiz = RelicQuizCard.Show(canvas.rootCanvas, progress);
            while (ActiveQuiz != null && !ActiveQuiz.IsFinished) yield return null;
            if (ActiveQuiz == null) continue;
            bool correct = ActiveQuiz.IsCorrect;
            if (progress.TryRecordQuizResult(correct))
            {
                RunLedger.RecordQuiz(correct);
                if (correct)
                {
                    quizBonus += QuizCorrectBonus;
                    // A landmark's quiz relic is a one-time reward: only the pass that first unlocks its story pays it.
                    if (RelicAlbumProgress.TryUnlock(progress)) RelicWallet.TryAwardQuiz(progress);
                }
            }
            ActiveQuiz.gameObject.SetActive(false);
            Destroy(ActiveQuiz.gameObject);
            ActiveQuiz = null;
        }

        FinalizeScoreAndShowGameOver(distanceScore, quizBonus);
    }

    private void FinalizeScoreAndShowGameOver(int distanceScore, int quizBonus)
    {
        if (HasFinalizedScore) return;
        HasFinalizedScore = true;
        ClearPendingRun();   // the run ended normally: nothing left to recover
        LastQuizBonus = quizBonus;
        RecordRunLedger(distanceScore);

        int coinScore = coinsThisRun * pointsPerCoin;
        int guardBonus = CurrentGuardBonus;
        int finalScore = distanceScore + coinScore + guardBonus + powerUpBonusScore + quizBonus;

        int previousHighScore = PlayerPrefs.GetInt(PlayerAccount.BestScoreKey, 0);
        bool testRun = TestRun.Active;
        bool isNewHighScore = !testRun && finalScore > previousHighScore;

        if (isNewHighScore)
        {
            PlayerPrefs.SetInt(PlayerAccount.BestScoreKey, finalScore);
            PlayerPrefs.Save();
        }

        // Heritage Relics: bank this run's keys once (the run ID makes a repeat call add nothing).
        LastRunRelics = relicsThisRun;
        if (!testRun) RelicWallet.TryAwardRun(runId, relicsThisRun);

        // Save total coins collected across all runs (coin economy total)
        if (!testRun)
        {
            int totalCoins = PlayerPrefs.GetInt(TOTAL_COINS_KEY, 0) + coinsThisRun;
            PlayerPrefs.SetInt(TOTAL_COINS_KEY, totalCoins);
            PlayerPrefs.Save();
        }

        if (Application.isPlaying) RunLedger.FinishRunReport(finalScore, isNewHighScore);
        CloudSave.ProgressChanged();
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

        ShowGameOverPanel();
    }

    [Header("Fall Moment")]
    [Tooltip("Seconds of real time between the catch/crash and the Game Over panel + freeze, " +
             "so the fall and the guard's walk-up can play. 0 = old instant behaviour.")]
    [SerializeField] private float gameOverDelay = 2.2f;

    [Header("Leaderboard")]
    [Tooltip("Show the SQLite leaderboard (Top 5 + Personal Best, name entry on a top score) at Game Over")]
    [SerializeField] private bool showLeaderboard = true;
    [Tooltip("Body font for the leaderboard card (Montserrat). Titles use the Final Score text's font.")]
    [SerializeField] private TMP_FontAsset leaderboardBodyFont;
    private int lastFinalScore, lastDistanceScore;

    private void ShowGameOverPanel()
    {
        AudioManager.Play(AudioManager.Sfx.GameOver);
        // Persist once before optional presentation so a UI failure cannot lose or duplicate the run.
        bool testRun = TestRun.Active;
        var savedScore = testRun ? null : ScoreDatabase.Save(PlayerAccount.Username, lastFinalScore, coinsThisRun, lastDistanceScore);
        if (!testRun) OnlineAccounts.Instance.SyncNow();
        if (gameOverPanel != null)
            gameOverPanel.SetActive(true);

        // 4 Nov: the leaderboard no longer pops up on its own; the Game Over card's LEADERBOARDS button opens it.
        // The score is already saved and synced above.

        HideRunHud();

        // Freeze gameplay behind the panel.
        Time.timeScale = 0f;
    }

    private void HideRunHud()
    {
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

    }

    // ---------------- PAUSE ----------------

    // Wire this to the in-game Pause button's OnClick()
    public void OnPauseButtonPressed()
    {
        if (isGameOver || IsPaused) return;

        isPaused = true;
        Time.timeScale = 0f;
        if (AudioManager.Instance != null) AudioManager.Instance.SetMusicPaused(true);   // 8 Nov (DON): the music stops with the game

        if (pausePanel != null)
            pausePanel.SetActive(true);
    }

    // Wire this to the Pause panel's "Resume" button OnClick()
    public void OnResumeButtonPressed()
    {
        if (!isPaused) return;

        if (resumeCountdown != null) return;
        if (pausePanel != null) pausePanel.SetActive(false);
        ResumeWithCountdown(() => { isPaused = false; });
    }

    /// <summary>15 Nov 2026: a screen that sits over the run (the landmark photo album) freezes the game exactly like Pause, but without the pause menu.
    /// Pair with EndOverlayPause, which uses the normal 3-2-1 countdown.</summary>
    public bool BeginOverlayPause()
    {
        if (isGameOver || isPaused) return false;
        isPaused = true;
        Time.timeScale = 0f;
        if (AudioManager.Instance != null) AudioManager.Instance.SetMusicPaused(true);
        return true;
    }
    public void EndOverlayPause()
    {
        if (!isPaused || isGameOver) return;
        ResumeWithCountdown(() => { isPaused = false; });
    }

    public void ResumeWithCountdown(System.Action completed)
    {
        if (resumeCountdown != null || isGameOver || !isActiveAndEnabled) return;
        resumeCountdown = StartCoroutine(ResumeRoutine(completed));
    }
    System.Collections.IEnumerator ResumeRoutine(System.Action completed)
    {
        Time.timeScale = 0;
        for(int n=3;n>=1;n--)
        {
            PausePresentation.ShowCount(n);
            yield return new WaitForSecondsRealtime(1);
            if (isGameOver || SceneLoader.IsGameplaySuspended) { CancelResumeCountdown(); yield break; }
        }
        PausePresentation.HideCount();
        resumeCountdown = null;
        if (AudioManager.Instance != null) AudioManager.Instance.SetMusicPaused(false);  // 8 Nov: music back with the run
        completed?.Invoke();
        var showcase=LandmarkShowcaseManager.Instance;
        if (showcase != null) showcase.ResumeFromPauseMenu();   // CONTINUE also ends a landmark reading pause
        Time.timeScale=showcase!=null && showcase.IsShowcasing ? showcase.ShowcaseTimeScale : 1;
    }
    void CancelResumeCountdown()
    {
        if(resumeCountdown!=null) StopCoroutine(resumeCountdown);
        resumeCountdown=null;
        if(pausePresentation!=null) { pausePresentation.HideCount(); pausePresentation.SetReading(false,false); }
    }

    // Wire this to the Pause panel's "Main Menu" button OnClick()
    public void OnPauseMainMenuButtonPressed()
    {
        var player = FindFirstObjectByType<PlayerController>();
        if (player != null) RecordRunLedger(Mathf.FloorToInt(player.CurrentDistance));
        isPaused = false;
        Time.timeScale = 1f;
        SceneLoader.Go(mainMenuSceneName);   // behind the loading screen, not a frozen frame
    }

    // ---------------- BUTTON HANDLERS ----------------

    public void OnAlbumButtonPressed()
    {
        if (!HasFinalizedScore || activeRunAlbum != null || gameOverPanel == null) return;
        var canvas = gameOverPanel.GetComponentInParent<Canvas>();
        if (canvas == null) return;
        var relics = RelicManager.Instance != null ? RelicManager.Instance.AllRelics : null;
        OpenRunAlbum(canvas.rootCanvas, relics);
    }

    // Relics opened from the Album comes back to the Album on Back, not straight to the results card.
    private void OpenRunAlbum(Canvas root, System.Collections.Generic.IReadOnlyList<RelicDefinition> relics)
    {
        activeRunAlbum = AlbumRouteScreen.Open(root, relics,
            () => MenuScreen.Open<RelicsScreen>(root, screen =>
            {
                if (relics != null) screen.Relics = new System.Collections.Generic.List<RelicDefinition>(relics);
            }, () => OpenRunAlbum(root, relics)), () => activeRunAlbum = null);
    }

    private LedgerScreen activeRunLedger;

    public void OnLedgerButtonPressed()
    {
        if (!HasFinalizedScore || activeRunLedger != null || gameOverPanel == null) return;
        var canvas = gameOverPanel.GetComponentInParent<Canvas>();
        if (canvas == null) return;
        activeRunLedger = MenuScreen.Open<LedgerScreen>(canvas.rootCanvas, null, () => activeRunLedger = null);
    }

    /// <summary>Game Over card's LEADERBOARDS button: the online board as a popup over the results (it no longer opens by itself).</summary>
    public void OnLeaderboardButtonPressed()
    {
        if (!HasFinalizedScore || gameOverPanel == null) return;
        var canvas = gameOverPanel.GetComponentInParent<Canvas>();
        if (canvas == null) return;
        try
        {
            LeaderboardUI.ShowBoard(canvas.rootCanvas, finalScoreText != null ? finalScoreText.font : null, leaderboardBodyFont, null, lastFinalScore);
        }
        catch (System.Exception ex) { Debug.LogWarning("[GameManager] Leaderboard unavailable: " + ex.Message); }
    }

    // Wire this to the Game Over panel's "Retry" button OnClick()
    public void OnRetryButtonPressed()
    {
        if (!CloudSave.CanMutate) { OnMenuButtonPressed(); return; }
        Time.timeScale = 1f;
        SceneLoader.Go(gameplaySceneName);   // behind the loading screen; the old plain reload froze ~3 s
    }

    // Wire this to the Game Over panel's "Menu" button OnClick()
    public void OnMenuButtonPressed()
    {
        Time.timeScale = 1f;
        SceneLoader.Go(mainMenuSceneName);   // behind the loading screen, not a frozen frame
    }

    public bool HasRunStarted { get; private set; }
    public void LeaveRetainedRun()
    {
        CancelResumeCountdown();
        var player = FindFirstObjectByType<PlayerController>();
        if (player != null) RecordRunLedger(Mathf.FloorToInt(player.CurrentDistance));
        HasRunStarted = false;
    }
    public void BeginPreparedRun()
    {
        HasRunStarted = true; isPaused = false;
        RunHighlights.Reset();   // 9 Dec: the Run Over THIS RUN box
        if (AudioManager.Instance != null) AudioManager.Instance.PlayGameplayMusic();
    }
    public void ResetForNewRun()
    {
        CancelResumeCountdown();
        StopAllCoroutines(); coinPunchRoutine = null;
        // Run-only cards have pending callbacks; destroy them without invoking their close/reward actions.
        foreach (var root in gameObject.scene.GetRootGameObjects())
            foreach (var behaviour in root.GetComponentsInChildren<MonoBehaviour>(true))
                if (behaviour is RelicQuizCard || behaviour is LeaderboardUI || behaviour is MenuScreen || behaviour is AlbumRouteScreen)
                { behaviour.gameObject.SetActive(false); Destroy(behaviour.gameObject); }
        ActiveQuiz = null; activeRunAlbum = null; activeRunLedger = null;
        ClearPendingRun();
        RunRelics = null; RunSets.Clear(); HasRunStarted = false; HasFinalizedScore = false;
        ledgerRecorded = false; LastLaps = 0; LastQuizBonus = 0; lastFinalScore = lastDistanceScore = 0;
        isGameOver = false; isPaused = false; offeringRevive = false; revivesThisRun = 0;
        pendingDistanceScore = coinsThisRun = powerUpBonusScore = 0; guardBonusAccumulator = 0;
        relicsThisRun = 0; LastRunRelics = 0; runId = System.Guid.NewGuid().ToString("N");
        RelicsThisRunChanged?.Invoke(0);
        if (gameOverPanel != null) gameOverPanel.SetActive(false);
        if (pausePanel != null) pausePanel.SetActive(false);
        if (hudScoreText != null) hudScoreText.SetActive(true);
        if (hudCoinText != null) { hudCoinText.gameObject.SetActive(true); hudCoinText.text = "0"; hudCoinText.transform.localScale = Vector3.one; }
        if (powerUpsText != null) powerUpsText.SetActive(true);
        if (zoneDisplay != null) zoneDisplay.SetActive(true);
        if (guardProximityDisplay != null) guardProximityDisplay.SetActive(guardEnabled);
    }

}

