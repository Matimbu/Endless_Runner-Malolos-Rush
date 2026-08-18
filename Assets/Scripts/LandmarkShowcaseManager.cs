using System.Collections;
using UnityEngine;
using TMPro;

/// <summary>
/// Runs the "landmark moment": as the player reaches a historic building, time eases into slow
/// motion, the camera turns to frame the building, and a card appears with its history. Then
/// everything eases back and the run continues.
///
/// One of these lives in the scene and owns the shared UI. The per-landmark data (name, history,
/// which building to look at) lives on each LandmarkShowcaseTrigger, so adding a landmark means
/// dropping in a trigger, not touching this script.
///
/// Deliberately does NOT stop the game. The player keeps control the whole time - slow motion
/// actually makes the stretch easier, and the trigger's own no-spawn zone keeps it clear of traffic
/// so looking at the building can't get you killed.
/// </summary>
public class LandmarkShowcaseManager : MonoBehaviour
{
    public static LandmarkShowcaseManager Instance { get; private set; }

    [Header("UI")]
    [SerializeField] private GameObject showcasePanel;
    [SerializeField] private TMP_Text landmarkNameText;
    [SerializeField] private TMP_Text historyText;
    [Tooltip("Optional CanvasGroup on the panel - fades the card in and out instead of popping it.")]
    [SerializeField] private CanvasGroup panelGroup;

    [Header("Camera")]
    [SerializeField] private CameraFollow cameraFollow;

    [Header("Timing (real seconds, unaffected by the slow motion itself)")]
    [SerializeField] private float easeInDuration = 0.4f;
    [SerializeField] private float holdDuration = 2.5f;
    [SerializeField] private float easeOutDuration = 0.6f;

    public bool IsShowcasing { get; private set; }

    private Coroutine routine;

    private void Awake()
    {
        Instance = this;
    }

    private void Start()
    {
        if (showcasePanel != null) showcasePanel.SetActive(false);
        if (panelGroup != null) panelGroup.alpha = 0f;
    }

    /// <summary>Called by a LandmarkShowcaseTrigger when the player reaches that landmark.</summary>
    public void Play(string landmarkName, string history, Transform focusTarget, float slowMoTimeScale)
    {
        if (GameManager.Instance != null && GameManager.Instance.IsGameOver) return;

        if (routine != null) StopCoroutine(routine);
        routine = StartCoroutine(ShowcaseRoutine(landmarkName, history, focusTarget, slowMoTimeScale));
    }

    private IEnumerator ShowcaseRoutine(string landmarkName, string history, Transform focusTarget, float slowMoTimeScale)
    {
        IsShowcasing = true;

        AudioManager.Play(AudioManager.Sfx.LandmarkShowcase);

        if (landmarkNameText != null) landmarkNameText.text = landmarkName;
        if (historyText != null) historyText.text = history;
        if (showcasePanel != null) showcasePanel.SetActive(true);
        if (cameraFollow != null) cameraFollow.SetFocus(focusTarget);

        // Ease into slow motion. Real time throughout, so the beat lasts the same wall-clock
        // duration no matter how far timeScale drops.
        yield return RampTimeScale(1f, slowMoTimeScale, easeInDuration, true);

        float held = 0f;
        while (held < holdDuration)
        {
            if (IsInterrupted()) { Cleanup(); yield break; }
            held += Time.unscaledDeltaTime;
            yield return null;
        }

        yield return RampTimeScale(slowMoTimeScale, 1f, easeOutDuration, false);

        Cleanup();
    }

    private IEnumerator RampTimeScale(float from, float to, float duration, bool fadeCardIn)
    {
        float t = 0f;
        while (t < duration)
        {
            if (IsInterrupted()) { Cleanup(); yield break; }

            t += Time.unscaledDeltaTime;
            float k = Mathf.SmoothStep(0f, 1f, t / duration);
            Time.timeScale = Mathf.Lerp(from, to, k);
            if (panelGroup != null) panelGroup.alpha = fadeCardIn ? k : 1f - k;
            yield return null;
        }

        Time.timeScale = to;
        if (panelGroup != null) panelGroup.alpha = fadeCardIn ? 1f : 0f;
    }

    /// <summary>
    /// Game over and the pause menu both drive Time.timeScale themselves. If either takes over
    /// mid-showcase we must bail out without stomping their value on the way out.
    /// </summary>
    private bool IsInterrupted()
    {
        if (GameManager.Instance == null) return false;
        return GameManager.Instance.IsGameOver || GameManager.Instance.IsPaused;
    }

    private void Cleanup()
    {
        // Only hand time back if nothing else has claimed it.
        if (!IsInterrupted()) Time.timeScale = 1f;

        if (showcasePanel != null) showcasePanel.SetActive(false);
        if (panelGroup != null) panelGroup.alpha = 0f;
        if (cameraFollow != null) cameraFollow.ClearFocus();

        IsShowcasing = false;
        routine = null;
    }

    private void OnDisable()
    {
        // Never leave the game stuck in slow motion because this object went away mid-beat.
        if (IsShowcasing && !IsInterrupted()) Time.timeScale = 1f;
        IsShowcasing = false;
    }
}
