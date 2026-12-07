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
    [Tooltip("3 Nov (DON): seconds after the camera is back during which a hit can't end the run, so the road can be read first")]
    [SerializeField] private float safeGraceAfter = 1.5f;
    private PlayerController runner;
    private PlayerController Runner => runner != null ? runner : (runner = FindFirstObjectByType<PlayerController>());

    public bool IsShowcasing { get; private set; }

    private Coroutine routine;
    public bool ReadingPaused { get; private set; }
    // 7 Dec (DON: "auto tap continue"): a reading pause no longer waits forever for a tap - it carries on by itself (the prompt counts down);
    // a tap still continues at once. The landmark's own reading stop is shorter than one the player asked for.
    const float AutoHoldReadSeconds = 7f, PlayerReadSeconds = 12f;
    float readHeld, readLimit = -1f;
    public int ReadingSecondsLeft => ReadingPaused && readLimit > 0f ? Mathf.Max(1, Mathf.CeilToInt(readLimit - readHeld)) : -1;
    bool readingAvailable, finishReading, tapArmed;
    Vector2 tapStart;
    float beforeReading;
    Transform casaFrontView;
    Transform barasoainAerialView;
    Transform cathedralReadingView;
    Transform womenReadingView;
    Camera cathedralCamera;
    float cathedralPreviousFov;
    RectTransform cathedralCard;
    Vector2 cathedralCardPosition;
    Vector3 cathedralCardScale;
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
            gm.PausePresentation.SetReading(IsShowcasing && readingAvailable && !Paused,ReadingPaused,ReadingSecondsLeft);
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
    /// <summary>The pause menu's CONTINUE finished while the card was frozen for reading. Resume the showcase too: otherwise
    /// the time scale is restored to the card's frozen value (0) and the run stays frozen after the countdown (9 Nov, DON).</summary>
    public void ResumeFromPauseMenu()
    {
        if (!IsShowcasing || !ReadingPaused) return;
        ReadingPaused = false; finishReading = true;
        ShowcaseTimeScale = beforeReading;
        if (GameManager.Instance != null) GameManager.Instance.PausePresentation.SetReading(false, false);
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
            // 3 Nov (DON): resuming moves on to the next angle; every shot can be paused again
            ReadingPaused=false; finishReading=true;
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
    public bool Play(string landmarkName, string history, Transform focusTarget, float slowMoTimeScale, Transform viewPoint = null,
                     LandmarkShowcaseTrigger.Shot[] shots = null)
    {
        if (Over || Paused || ReadingPaused) return false;
        // 3 Nov (DON): a showcase right after another felt endless - the trigger stays armed and fires further on
        if (IsShowcasing || Time.realtimeSinceStartup - lastEndTime < minGapBetween) return false;

        if (routine != null) StopCoroutine(routine);
        routine = StartCoroutine(ShowcaseRoutine(landmarkName, history, focusTarget, slowMoTimeScale, viewPoint, shots));
        return true;
    }

    [Tooltip("3 Nov (DON): real seconds of plain running required between two showcases")]
    [SerializeField] private float minGapBetween = 4f;
    private float lastEndTime = -999f;
    // 3 Nov (DON): a sneak peek of about 2 seconds in all - two angles; the pause button is for reading
    private const float EaseIn = 0.15f, EaseOut = 0.1f, ShotHold = 0.8f;
    private const int MaxShots = 2;

    /// <summary>The time scale the showcase is currently using - Resume restores this, so pausing mid-showcase
    /// continues the slow motion where it stopped instead of snapping back to full speed.</summary>
    public float ShowcaseTimeScale { get; private set; } = 1f;
    private bool aborted;

    private bool Paused => GameManager.Instance != null && GameManager.Instance.IsPaused;
    private bool Over => GameManager.Instance != null && GameManager.Instance.IsGameOver;

    private IEnumerator ShowcaseRoutine(string landmarkName, string history, Transform focusTarget, float slowMoTimeScale, Transform viewPoint,
                                        LandmarkShowcaseTrigger.Shot[] shots)
    {
        if (landmarkName == "Bahay Paaralan ng Kababaihan" && shots != null && shots.Length > 1)
        {
            womenReadingView = new GameObject("Women_SelectedReadingView").transform;
            womenReadingView.SetParent(transform, false);
            womenReadingView.SetPositionAndRotation(new Vector3(-1009.6000f, 8.3895f, 496.4313f), Quaternion.Euler(18.2551f, 289.7479f, .0856f));
            var last = shots[shots.Length - 1];
            shots = new[] { shots[0], new LandmarkShowcaseTrigger.Shot { viewPoint = womenReadingView, trivia = last.trivia, followRunner = 0f } };
        }
        if (landmarkName == "Malolos Cathedral" && shots != null && shots.Length > 1)
        {
            cathedralReadingView = new GameObject("Cathedral_SelectedReadingView").transform;
            cathedralReadingView.SetParent(transform, false);
            cathedralReadingView.SetPositionAndRotation(new Vector3(-893.5291f, 10.0186f, 546.8732f), Quaternion.Euler(353.6752f, 153.0628f, .0744f));
            var last = shots[shots.Length - 1];
            shots = new[] { shots[0], new LandmarkShowcaseTrigger.Shot { viewPoint = cathedralReadingView, trivia = last.trivia, followRunner = 0f } };
        }
        if (landmarkName == "Casa Real de Malolos" && shots != null && shots.Length > 1 && focusTarget != null)
        {
            // First use DON's selected oblique zoom; then face the facade from street level.
            casaFrontView = new GameObject("CasaReal_FrontReadingView").transform;
            casaFrontView.SetParent(transform, false);
            Vector3 front = focusTarget.forward.normalized;
            casaFrontView.position = new Vector3(focusTarget.position.x, 0.5f, focusTarget.position.z) + front * 20f;
            casaFrontView.rotation = Quaternion.LookRotation(focusTarget.position - casaFrontView.position, Vector3.up);
            casaFrontView.position -= casaFrontView.right * 5.5f;
            shots = new[] { shots[1], new LandmarkShowcaseTrigger.Shot { viewPoint = casaFrontView, trivia = shots[1].trivia, followRunner = 0f } };
        }
        int maxShotsHere = MaxShots;
        if (landmarkName == "Barasoain Church" && shots != null && shots.Length > 1)
        {
            // 15 Nov (DON: "put another angle, top down"): DON's two Barasoain angles, then a photographer's aerial of the plaza.
            barasoainAerialView = new GameObject("Barasoain_AerialView").transform;
            barasoainAerialView.SetParent(transform, false);
            barasoainAerialView.SetPositionAndRotation(new Vector3(-566f, 70f, 628f), Quaternion.Euler(62f, 0f, 0f));
            shots = new[] { shots[0], shots[1], new LandmarkShowcaseTrigger.Shot { viewPoint = barasoainAerialView, trivia = "The church and its plaza, seen from above.", followRunner = 0f } };
            maxShotsHere = 3;
        }
        // 3 Nov (DON): a short cinematic of several angles, one trivia line each, pausable on every angle.
        // No shots authored = the old single angle.
        int shotCount = shots != null ? Mathf.Min(shots.Length, maxShotsHere) : 0;
        if (shotCount > 0 && shots[0].viewPoint != null) viewPoint = shots[0].viewPoint;
        if (shotCount > 0 && !string.IsNullOrEmpty(shots[0].trivia)) history = shots[0].trivia;
        IsShowcasing = true;
        aborted = false;
        if (Runner != null) Runner.SetShowcaseSafe(true);   // the camera is on the building, not the road
        ShowcaseTimeScale = 1f;
        ReadingPaused=false; finishReading=false; readingAvailable=false; tapArmed=false;

        AudioManager.Play(AudioManager.Sfx.LandmarkShowcase);
        LandmarkNightMood.Begin(landmarkName);   // 3 Nov (DON): optional blue-hour look

        if (landmarkNameText != null) landmarkNameText.text = landmarkName;
        if (historyText != null) historyText.text = history;
        if (showcasePanel != null) showcasePanel.SetActive(true);
        if (cameraFollow != null) cameraFollow.SetFocus(focusTarget);
        if (cameraFollow != null && viewPoint != null)
            cameraFollow.SetViewPoint(viewPoint, shotCount > 0 ? shots[0].followRunner : -1f);

        // Ease into slow motion. Real time throughout, so the beat lasts the same wall-clock
        // duration no matter how far timeScale drops. Pausing freezes the beat; game over ends it.
        yield return RampTimeScale(1f, slowMoTimeScale, EaseIn, true);
        if (aborted) yield break;

        for (int shot = 0; shot < Mathf.Max(1, shotCount); shot++)
        {
            if (shot > 0)
            {
                var s = shots[shot];
                if ((landmarkName == "Malolos Cathedral" || landmarkName == "Bahay Paaralan ng Kababaihan") && cameraFollow != null)
                {
                    cathedralCard = landmarkName == "Malolos Cathedral" && showcasePanel != null ? showcasePanel.transform as RectTransform : null;
                    if (cathedralCard != null)
                    {
                        cathedralCardPosition = cathedralCard.anchoredPosition;
                        cathedralCardScale = cathedralCard.localScale;
                        cathedralCard.localScale = Vector3.Scale(cathedralCardScale, new Vector3(.68f, .68f, 1f));
                        cathedralCard.anchoredPosition = cathedralCardPosition + new Vector2(-109f, -135f);
                    }
                    cathedralCamera = cameraFollow.GetComponent<Camera>();
                    if (cathedralCamera != null) { cathedralPreviousFov = cathedralCamera.fieldOfView; cathedralCamera.fieldOfView = 60f; }
                }
                if (cameraFollow != null && s.viewPoint != null) cameraFollow.SetViewPoint(s.viewPoint, s.followRunner);
                if (historyText != null && !string.IsNullOrEmpty(s.trivia)) historyText.text = s.trivia;
            }
            finishReading = false;
            // DON's selected Barasoain facade frame: hold the second authored angle for reading.
            bool autoHold = (landmarkName == "Barasoain Church" || landmarkName == "Casa Real de Malolos" || landmarkName == "Malolos Cathedral" || landmarkName == "Bahay Paaralan ng Kababaihan") && shot == 1 && shotCount > 1;
            bool autoHoldUsed = false;
            readingAvailable = autoHold || LearningSettings.PauseShowcase;
            float shotHold = shotCount > 1 ? ShotHold : holdDuration;
            float held = 0f; readHeld = 0f; readLimit = -1f;
            while (held < shotHold && !finishReading)
            {
                if (Over) { Abort(); yield break; }
                if (!Paused && !ReadingPaused) held += Time.unscaledDeltaTime;
                if (autoHold && !autoHoldUsed && held >= .4f && !Paused && !ReadingPaused)
                {
                    autoHoldUsed = true;
                    ToggleReadingPause();
                    readHeld = 0f; readLimit = AutoHoldReadSeconds;
                }
                if (ReadingPaused && !Paused)
                {   // auto-continue
                    if (readLimit < 0f) { readHeld = 0f; readLimit = PlayerReadSeconds; }   // the player tapped to read
                    readHeld += Time.unscaledDeltaTime;
                    if (readHeld >= readLimit) { ToggleReadingPause(); readLimit = -1f; }
                }
                else if (!ReadingPaused) readLimit = -1f;
                yield return null;
            }
            readLimit = -1f;
        }

        readingAvailable=false;
        if(GameManager.Instance!=null) GameManager.Instance.PausePresentation.SetReading(false,false);

        // 15 Nov (DON): "in the same showcase, after the top-down, show the quiz straight away; right or wrong, go back to running".
        // The quick quiz plays here with the camera still on the last angle; the game stays frozen while it is up (ReadingPaused also holds input),
        // then everything below carries on as before: the camera returns, the road is cleared and the run continues.
        if (ShowcaseQuiz.Available(landmarkName) && !Over && !aborted)
        {
            tapArmed = false;
            ReadingPaused = true; Time.timeScale = 0f;
            if (showcasePanel != null) showcasePanel.SetActive(false);   // the old name/history card must not sit behind the quiz
            if (panelGroup != null) panelGroup.alpha = 0f;
            yield return ShowcaseQuiz.Run(landmarkName);
            ReadingPaused = false;
            if (!Paused && !Over) Time.timeScale = ShowcaseTimeScale;
            if (Over) { Abort(); yield break; }
        }

        // Handing the camera back: the player was watching the building, not the road, so clear the road
        // ahead before they're back in control of reading it.
        if (cameraFollow != null) { cameraFollow.ClearViewPoint(true); cameraFollow.ClearFocus(); }   // smooth blend back to the run camera
        if (RoadSpawner.Instance != null) RoadSpawner.Instance.ClearRunwayAfterShowcase();

        float returnFov = cathedralCamera != null ? cathedralCamera.fieldOfView : 0f;
        StartCoroutine(BlendReturnFov(returnFov));

        yield return RampTimeScale(slowMoTimeScale, 1f, Mathf.Max(EaseOut, CameraFollow.ShowcaseReturnSeconds), false);
        if (aborted) yield break;

        // Keep showcase protection until the camera has actually reached the run view.
        while (cameraFollow != null && cameraFollow.IsReturningFromShowcase)
        {
            if (Over) { Abort(); yield break; }
            yield return null;
        }

        // Give the runner the full clear runway after the camera has settled.
        if (RoadSpawner.Instance != null) RoadSpawner.Instance.ClearRunwayAfterShowcase();

        Cleanup();
        // 15 Nov (DON): the PHOTOS button was removed ("remove this"). ShowcaseAlbum (the flip polaroids) stays in the project but is no longer offered.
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

    private IEnumerator BlendReturnFov(float from)
    {
        if (cathedralCamera == null) yield break;
        float elapsed = 0f;
        while (elapsed < CameraFollow.ShowcaseReturnSeconds && cathedralCamera != null && !aborted)
        {
            if (!Paused && !ReadingPaused) elapsed += Time.unscaledDeltaTime;
            float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / CameraFollow.ShowcaseReturnSeconds));
            cathedralCamera.fieldOfView = Mathf.Lerp(from, cathedralPreviousFov, k);
            yield return null;
        }
        if (cathedralCamera != null) cathedralCamera.fieldOfView = cathedralPreviousFov;
    }

    /// <summary>Game over took over mid-showcase: tidy up without touching the time scale it set.</summary>
    private void Abort()
    {
        aborted = true;
        Cleanup();
    }

    private void Cleanup(bool grace = true)
    {
        RestoreCathedralCard();
        if (cathedralCamera != null) { cathedralCamera.fieldOfView = cathedralPreviousFov; cathedralCamera = null; }
        if (cathedralReadingView != null) { Destroy(cathedralReadingView.gameObject); cathedralReadingView = null; }
        if (womenReadingView != null) { Destroy(womenReadingView.gameObject); womenReadingView = null; }
        if (casaFrontView != null) { Destroy(casaFrontView.gameObject); casaFrontView = null; }
        if (barasoainAerialView != null) { Destroy(barasoainAerialView.gameObject); barasoainAerialView = null; }
        LandmarkNightMood.End();
        if (Runner != null) Runner.SetShowcaseSafe(false, grace && !Over ? safeGraceAfter : 0f);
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
        lastEndTime = Time.realtimeSinceStartup;
    }

    private void OnDisable()
    {
        RestoreCathedralCard();
        if (cathedralCamera != null) { cathedralCamera.fieldOfView = cathedralPreviousFov; cathedralCamera = null; }
        if (cathedralReadingView != null) { Destroy(cathedralReadingView.gameObject); cathedralReadingView = null; }
        if (womenReadingView != null) { Destroy(womenReadingView.gameObject); womenReadingView = null; }
        if (casaFrontView != null) { Destroy(casaFrontView.gameObject); casaFrontView = null; }
        // Never leave the game stuck in slow motion because this object went away mid-beat.
        if (IsShowcasing && !Over && !Paused) Time.timeScale = 1f;
        LandmarkNightMood.EndNow();
        if (IsShowcasing && Runner != null) Runner.SetShowcaseSafe(false);
        ReadingPaused=false; readingAvailable=false;
        if(GameManager.Instance!=null) GameManager.Instance.PausePresentation.SetReading(false,false);
        IsShowcasing = false;
    }

    public void ResetForNewRun() { StopAllCoroutines(); aborted = true; Cleanup(false); LandmarkNightMood.EndNow(); lastEndTime = -999f; }

    private void RestoreCathedralCard()
    {
        if (cathedralCard == null) return;
        cathedralCard.anchoredPosition = cathedralCardPosition;
        cathedralCard.localScale = cathedralCardScale;
        cathedralCard = null;
    }

}
