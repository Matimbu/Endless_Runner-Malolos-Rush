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
/// With Pause at Landmarks enabled, a tap freezes the scene for reading. A second tap resumes
/// immediately; the top pause button opens the pause menu, whose Continue uses a countdown.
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
    [SerializeField] private float holdDuration = 3f;
    [SerializeField] private float easeOutDuration = 0.6f;

    public bool IsShowcasing { get; private set; }

    private Coroutine routine;
    public bool ReadingPaused { get; private set; }
    bool readingAvailable, finishReading, tapArmed;
    Vector2 tapStart;
    float beforeReading;
    readonly System.Collections.Generic.List<UnityEngine.EventSystems.RaycastResult> tapHits =
        new System.Collections.Generic.List<UnityEngine.EventSystems.RaycastResult>();

    bool OnMenuControl(Vector2 position)
    {
        var system=UnityEngine.EventSystems.EventSystem.current;
        if(system==null) return false;
        tapHits.Clear();
        system.RaycastAll(new UnityEngine.EventSystems.PointerEventData(system){position=position},tapHits);
        foreach(var hit in tapHits)
            if(hit.gameObject.GetComponentInParent<UnityEngine.UI.Selectable>()!=null) return true;
        return false;
    }
    void Update()
    {
        var gm=GameManager.Instance;
        if(gm==null) return;
        if(IsShowcasing || readingAvailable)
            gm.PausePresentation.SetReading(IsShowcasing && readingAvailable && !Paused,ReadingPaused);
        if(!IsShowcasing || !readingAvailable || Paused || Over) { tapArmed=false; return; }
        bool down=false,up=false; Vector2 position=Vector2.zero;
        if(Input.touchCount>0)
        {
            var touch=Input.GetTouch(0); position=touch.position;
            down=touch.phase==TouchPhase.Began; up=touch.phase==TouchPhase.Ended;
            if(touch.phase==TouchPhase.Canceled) tapArmed=false;
        }
        else { position=Input.mousePosition; down=Input.GetMouseButtonDown(0); up=Input.GetMouseButtonUp(0); }
        if(down) { tapStart=position; tapArmed=!OnMenuControl(position); }
        if(up)
        {
            bool tap=tapArmed && (position-tapStart).sqrMagnitude<900 && !OnMenuControl(position);
            tapArmed=false;
            if(tap) ToggleReadingPause();
        }
    }
    public void ToggleReadingPause()
    {
        if(!IsShowcasing || !readingAvailable || Paused || Over) return;
        if(!ReadingPaused)
        {
            beforeReading=ShowcaseTimeScale; ReadingPaused=true;
            ShowcaseTimeScale=0; Time.timeScale=0;
        }
        else
        {
            ReadingPaused=false; finishReading=true; readingAvailable=false;
            ShowcaseTimeScale=beforeReading;
            Time.timeScale=beforeReading;
            GameManager.Instance.PausePresentation.SetReading(false,false);
        }
    }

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
    /// <param name="viewPoint">Optional fixed camera spot: the camera cuts there and watches the runner (and
    /// the guard) go past with the building in the background, then glides back. Null = the usual swing.</param>
    public void Play(string landmarkName, string history, Transform focusTarget, float slowMoTimeScale, Transform viewPoint = null)
    {
        if (Over || Paused || ReadingPaused) return;

        if (routine != null) StopCoroutine(routine);
        routine = StartCoroutine(ShowcaseRoutine(landmarkName, history, focusTarget, slowMoTimeScale, viewPoint));
    }

    /// <summary>The time scale the showcase is currently using - Resume restores this, so pausing mid-showcase
    /// continues the slow motion where it stopped instead of snapping back to full speed.</summary>
    public float ShowcaseTimeScale { get; private set; } = 1f;
    private bool aborted;

    private bool Paused => GameManager.Instance != null && GameManager.Instance.IsPaused;
    private bool Over => GameManager.Instance != null && GameManager.Instance.IsGameOver;

    private IEnumerator ShowcaseRoutine(string landmarkName, string history, Transform focusTarget, float slowMoTimeScale, Transform viewPoint)
    {
        IsShowcasing = true;
        aborted = false;
        ShowcaseTimeScale = 1f;
        ReadingPaused=false; finishReading=false; readingAvailable=false; tapArmed=false;

        AudioManager.Play(AudioManager.Sfx.LandmarkShowcase);

        if (landmarkNameText != null) landmarkNameText.text = landmarkName;
        if (historyText != null) historyText.text = history;
        if (showcasePanel != null) showcasePanel.SetActive(true);
        if (cameraFollow != null) cameraFollow.SetFocus(focusTarget);
        if (cameraFollow != null && viewPoint != null) cameraFollow.SetViewPoint(viewPoint);

        // Ease into slow motion. Real time throughout, so the beat lasts the same wall-clock
        // duration no matter how far timeScale drops. Pausing freezes the beat; game over ends it.
        yield return RampTimeScale(1f, slowMoTimeScale, easeInDuration, true);
        if (aborted) yield break;

        readingAvailable=LearningSettings.PauseShowcase;
        float held = 0f;
        while (held < (readingAvailable ? Mathf.Max(5f,holdDuration) : holdDuration) && !finishReading)
        {
            if (Over) { Abort(); yield break; }
            if (!Paused && !ReadingPaused) held += Time.unscaledDeltaTime;
            yield return null;
        }

        readingAvailable=false;
        if(GameManager.Instance!=null) GameManager.Instance.PausePresentation.SetReading(false,false);

        // Handing the camera back: the player was watching the building, not the road, so clear the road
        // ahead before they're back in control of reading it.
        if (cameraFollow != null) cameraFollow.ClearViewPoint();
        if (RoadSpawner.Instance != null) RoadSpawner.Instance.ClearRunwayAfterShowcase();

        yield return RampTimeScale(slowMoTimeScale, 1f, easeOutDuration, false);
        if (aborted) yield break;

        Cleanup();
    }

    private IEnumerator RampTimeScale(float from, float to, float duration, bool fadeCardIn)
    {
        float t = 0f;
        while (t < duration)
        {
            if (Over) { Abort(); yield break; }
            if (Paused || ReadingPaused) { yield return null; continue; }      // hold everything while the pause menu is up

            t += Time.unscaledDeltaTime;
            float k = Mathf.SmoothStep(0f, 1f, t / duration);
            ShowcaseTimeScale = Mathf.Lerp(from, to, k);
            Time.timeScale = ShowcaseTimeScale;
            if (panelGroup != null) panelGroup.alpha = fadeCardIn ? k : 1f - k;
            yield return null;
        }

        ShowcaseTimeScale = to;
        if (!Paused && !Over) Time.timeScale = to;
        if (panelGroup != null) panelGroup.alpha = fadeCardIn ? 1f : 0f;
    }

    /// <summary>Game over took over mid-showcase: tidy up without touching the time scale it set.</summary>
    private void Abort()
    {
        aborted = true;
        Cleanup();
    }

    private void Cleanup()
    {
        ReadingPaused=false; readingAvailable=false; tapArmed=false;
        if(GameManager.Instance!=null) GameManager.Instance.PausePresentation.SetReading(false,false);
        // Only hand time back if nothing else has claimed it.
        if (!Over && !Paused && !SceneLoader.IsGameplaySuspended) Time.timeScale = 1f;
        ShowcaseTimeScale = 1f;

        if (showcasePanel != null) showcasePanel.SetActive(false);
        if (panelGroup != null) panelGroup.alpha = 0f;
        if (cameraFollow != null) { cameraFollow.ClearFocus(); cameraFollow.ClearViewPoint(); }

        IsShowcasing = false;
        routine = null;
    }

    private void OnDisable()
    {
        // Never leave the game stuck in slow motion because this object went away mid-beat.
        if (IsShowcasing && !Over && !Paused) Time.timeScale = 1f;
        ReadingPaused=false; readingAvailable=false;
        if(GameManager.Instance!=null) GameManager.Instance.PausePresentation.SetReading(false,false);
        IsShowcasing = false;
    }

    public void ResetForNewRun() { StopAllCoroutines(); aborted = true; Cleanup(); }

}
