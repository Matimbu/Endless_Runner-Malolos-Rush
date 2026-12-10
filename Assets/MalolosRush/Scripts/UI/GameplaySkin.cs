using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Gives the in-game UI the chunky menu style (see MalolosUI) without replacing any of it: the existing HUD
/// objects (score, coins, pause button, zone name, power-up text, guard bar, relic toast, landmark card) are
/// moved into a 760-wide design layer and decorated, so every script reference to them keeps working.
/// The pause and game over panels get new cards whose buttons call the same GameManager methods.
/// Lives on the GamePlay canvas.
/// </summary>
public class GameplaySkin : MonoBehaviour
{
    [SerializeField] private GameManager gameManager;

    [Header("Existing HUD objects")]
    [SerializeField] private TMP_Text scoreText;
    [SerializeField] private TMP_Text coinText;
    [SerializeField] private Button pauseButton;
    [SerializeField] private TMP_Text zoneText;
    [SerializeField] private TMP_Text powerUpsText;
    [SerializeField] private RectTransform guardGroup;
    [SerializeField] private Image guardBarBg;
    [SerializeField] private Image guardBarFill;
    [SerializeField] private Image guardAvatar;
    [SerializeField] private TMP_Text relicToastText;
    [SerializeField] private RectTransform showcasePanel;
    [SerializeField] private TMP_Text showcaseName;
    [SerializeField] private TMP_Text showcaseHistory;

    [Header("Panels")]
    [SerializeField] private GameObject pausePanel;
    [SerializeField] private GameObject gameOverPanel;
    [SerializeField] private TMP_Text finalScoreText;
    [SerializeField] private TMP_Text bestText;
    [SerializeField] private TMP_Text finalCoinsText;
    [SerializeField] private Button retryButton;
    [SerializeField] private Button menuButton;

    RectTransform design;
    float H, top, bottom;
    readonly List<(GameObject decor, GameObject source)> follow = new();

    static TMP_FontAsset TitleFont => MalolosUI.TitleFont;
    static MalolosUIArt Art => MalolosUI.Art;

    void Start()
    {
        if (Art == null) return;                                   // no art: keep the old look
        design = MalolosUI.DesignRoot((RectTransform)transform, "HUDSkin", out H);
        design.parent.SetAsFirstSibling();                        // behind panels and overlays
        top = Screen.height > 0 ? (Screen.height - Screen.safeArea.yMax) / Screen.height * H : 0f;
        bottom = Screen.height > 0 ? Screen.safeArea.yMin / Screen.height * H : 0f;

        Pill(scoreText, Art.star, 40f, top + 56f, 270f, Color.white);
        Pill(coinText, Art.coin, 40f, top + 136f, 220f, MalolosUI.Yellow);
        HeritageRelicPill();
        PauseButton();
        Zone();
        bool goalHud = GetComponent<RelicSetHUD>() != null;
        if (!goalHud) { PowerUps(); Toast(); }
        else
        {
            if (zoneText != null) zoneText.enabled = false;
            if (powerUpsText != null) powerUpsText.enabled = false;
            if (relicToastText != null) relicToastText.enabled = false;
        }
        GuardBar();
        Showcase();
        if (pausePanel != null) pausePanel.AddComponent<PauseCard>().Init(gameManager);
        if (gameOverPanel != null) gameOverPanel.AddComponent<GameOverCard>().Init(this);
    }

    void LateUpdate()
    {
        foreach (var (decor, source) in follow)
            if (decor != null && source != null && decor.activeSelf != source.activeInHierarchy) decor.SetActive(source.activeInHierarchy);
    }

    // ---------------------------------------------------------------- HUD

    void Pill(TMP_Text text, Sprite icon, float x, float y, float w, Color numberColor)
    {
        if (text == null) return;
        var pill = MalolosUI.Img(design, text.name + "_Pill", MalolosUI.Rounded, MalolosUI.Glass).rectTransform;
        MalolosUI.PlaceC(pill, x + w / 2f, y, w, 64f);
        var border = MalolosUI.Img(pill, "Border", MalolosUI.Rounded, new Color(1f, 1f, 1f, .18f));
        MalolosUI.Stretch(border.rectTransform, -3f); border.transform.SetAsFirstSibling();
        MalolosUI.PlaceC(MalolosUI.Img(pill, "Icon", icon, Color.white).rectTransform, 14f, 32f, 88f, 88f);
        follow.Add((pill.gameObject, text.gameObject));

        var rt = text.rectTransform;
        rt.SetParent(design, false);
        MalolosUI.PlaceC(rt, x + w / 2f + 34f, y, w - 80f, 64f);
        rt.localScale = Vector3.one;
        Restyle(text, 46, numberColor, .24f, .8f);
        text.alignment = TextAlignmentOptions.Left;
    }

    /// <summary>3 Nov relic economy: Heritage Keys picked up this run, top right (under the Knowledge pill when the quiz is on), same
    /// glass pill as the coins. HeritageRelicHUD keeps the number, the "+1" and its visibility.</summary>
    void HeritageRelicPill()
    {
        if (coinText == null) return;
        var text = MalolosUI.Text(design, "0", 46, TitleFont, MalolosUI.Yellow);
        text.name = "HeritageRelicCount";
        text.raycastTarget = false;
        const float w = 228f;
        float y = top + 222f;   // 10 Nov: under the coins, clear of the coin pill (the zone counter that sat here is gone)
        Pill(text, HeritageRelicArt.Icon != null ? HeritageRelicArt.Icon : Art.relic, 22f, y, w, MalolosUI.Yellow);
        text.transform.SetAsLastSibling();   // the number was made before its pill, so bring it in front of the glass
        design.gameObject.AddComponent<HeritageRelicHUD>().Init(gameManager, text, coinText);
    }

    static void Restyle(TMP_Text t, float size, Color color, float outline, float shadow)
    {
        if (TitleFont != null) t.font = TitleFont;
        t.fontSize = size;
        t.enableAutoSizing = false;
        t.color = color;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        MalolosUI.Outlined(t, outline, shadow);
    }

    void PauseButton()
    {
        if (pauseButton == null) return;
        var rt = (RectTransform)pauseButton.transform;
        rt.SetParent(design, false);
        MalolosUI.PlaceC(rt, 690f, top + 60f, 92f, 92f);
        rt.localScale = Vector3.one;
        var img = pauseButton.GetComponent<Image>();
        if (img != null) img.color = new Color(0, 0, 0, 0);          // keep it as the hit area
        foreach (Transform c in rt) c.gameObject.SetActive(false);  // old "II" label
        var chunky = MalolosUI.Chunky(rt, "Look", MalolosUI.Sky, MalolosUI.SkyDark, out var face, 8f, 5f);
        MalolosUI.Stretch(chunky);
        var t = MalolosUI.Text(face, "II", 56, TitleFont, Color.white);
        MalolosUI.Outlined(t, .26f, .8f);
        MalolosUI.Fill(t);
        pauseButton.transition = Selectable.Transition.None;
        rt.gameObject.AddComponent<PressPop>();
    }

    void Zone()
    {
        if (zoneText == null) return;
        var rt = zoneText.rectTransform;
        rt.SetParent(design, false);
        MalolosUI.PlaceC(rt, 380f, top + 210f, 700f, 60f);
        rt.localScale = Vector3.one;
        Restyle(zoneText, 44, MalolosUI.YellowLight, .26f, 1f);
        zoneText.alignment = TextAlignmentOptions.Center;
    }

    void PowerUps()
    {
        if (powerUpsText == null) return;
        var rt = powerUpsText.rectTransform;
        rt.SetParent(design, false);
        MalolosUI.PlaceC(rt, 380f, H - bottom - 170f, 700f, 120f);
        rt.localScale = Vector3.one;
        Restyle(powerUpsText, 34, Color.white, .24f, .8f);
        powerUpsText.alignment = TextAlignmentOptions.Bottom;
        powerUpsText.textWrappingMode = TextWrappingModes.Normal;
    }

    void GuardBar()
    {
        if (!GameManager.IsGuardModeEnabled)
        {
            if (guardGroup != null) guardGroup.gameObject.SetActive(false);
            if (guardAvatar != null) guardAvatar.gameObject.SetActive(false);
            return;
        }
        if (guardGroup == null) return;
        guardGroup.SetParent(design, false);
        float cy = H - bottom - 70f;
        MalolosUI.PlaceC(guardGroup, 410f, cy, 540f, 44f);
        guardGroup.localScale = Vector3.one;
        if (guardBarBg != null)
        {
            guardBarBg.sprite = MalolosUI.Rounded; guardBarBg.type = Image.Type.Sliced; guardBarBg.pixelsPerUnitMultiplier = .9f;
            guardBarBg.color = MalolosUI.Ink;
            var frame = MalolosUI.Img(guardGroup, "Frame", MalolosUI.Rounded, new Color(1f, 1f, 1f, .9f)).rectTransform;
            MalolosUI.Stretch(frame, -4f); frame.SetAsFirstSibling();
            frame.GetComponent<Image>().pixelsPerUnitMultiplier = .8f;
        }
        if (guardBarFill != null)
        {
            var fr = guardBarFill.rectTransform;
            fr.anchorMin = Vector2.zero; fr.anchorMax = Vector2.one; fr.offsetMin = new Vector2(6f, 6f); fr.offsetMax = new Vector2(-6f, -6f);
        }
        var label = MalolosUI.Text(design, "GUARD", 30, TitleFont, Color.white, TextAlignmentOptions.Left);
        MalolosUI.Outlined(label, .24f, .6f);
        MalolosUI.PlaceC(label.rectTransform, 290f, cy - 44f, 200f, 36f);
        follow.Add((label.gameObject, guardGroup.gameObject));

        if (guardAvatar != null)
        {
            var art = Art.guard;
            var rt = guardAvatar.rectTransform;
            rt.SetParent(design, false);
            MalolosUI.PlaceC(rt, 96f, cy - 6f, 104f, 104f);
            rt.localScale = Vector3.one;
            guardAvatar.sprite = MalolosUI.Rounded; guardAvatar.type = Image.Type.Sliced; guardAvatar.pixelsPerUnitMultiplier = .38f;
            guardAvatar.color = MalolosUI.Ink;
            var face = MalolosUI.Img(rt, "Face", MalolosUI.Rounded, MalolosUI.Red).rectTransform;
            face.GetComponent<Image>().pixelsPerUnitMultiplier = .42f;
            MalolosUI.Stretch(face, 5f);
            var mask = face.gameObject.AddComponent<Mask>(); mask.showMaskGraphic = true;
            var g = MalolosUI.Img(face, "Guard", art, Color.white).rectTransform;
            g.anchorMin = g.anchorMax = new Vector2(.5f, 1f); g.pivot = new Vector2(.5f, 1f);
            g.sizeDelta = new Vector2(170f, 170f); g.anchoredPosition = new Vector2(0f, 6f);
            follow.Add((guardAvatar.gameObject, guardGroup.gameObject));
        }
    }

    void Toast()
    {
        if (relicToastText == null) return;
        Restyle(relicToastText, 22, MalolosUI.YellowLight, .24f, .6f);
        relicToastText.textWrappingMode = TextWrappingModes.Normal;
        relicToastText.alignment = TextAlignmentOptions.Center;
        relicToastText.rectTransform.sizeDelta = new Vector2(340f, 60f);
    }

    void Showcase()
    {
        if (showcasePanel == null) return;
        showcasePanel.SetParent(design, false);
        // DON 25 Oct: smaller and see-through, high on screen so the road stays clear.
        float h = 190f;
        MalolosUI.PlaceC(showcasePanel, 380f, top + 330f, 680f, h);
        showcasePanel.localScale = Vector3.one;
        var card = MalolosUI.Card(showcasePanel, "Card", new Color(1f, 1f, 1f, .88f), out var cf);
        MalolosUI.Stretch(card); card.SetAsFirstSibling();
        var tag = MalolosUI.Chunky(showcasePanel, "Tag", MalolosUI.Orange, MalolosUI.OrangeDark, out var tf, 4f, 4f);
        MalolosUI.PlaceC(tag, 130f, 0f, 220f, 38f).localEulerAngles = new Vector3(0f, 0f, 3f);
        tag.SetSiblingIndex(1);
        MalolosUI.Fill(MalolosUI.Outlined(MalolosUI.Text(tf, "A MOMENT IN HISTORY", 21, TitleFont, Color.white), .2f, 0f));
        if (showcaseName != null)
        {
            var rt = showcaseName.rectTransform;
            MalolosUI.PlaceC(rt, 340f, 52f, 630f, 48f);
            if (TitleFont != null) showcaseName.font = TitleFont;
            showcaseName.fontSize = 40; showcaseName.color = MalolosUI.Ink; showcaseName.enableAutoSizing = true;
            showcaseName.fontSizeMin = 28; showcaseName.fontSizeMax = 40; showcaseName.alignment = TextAlignmentOptions.Left;
        }
        if (showcaseHistory != null)
        {
            var rt = showcaseHistory.rectTransform;
            MalolosUI.PlaceC(rt, 340f, 128f, 630f, 100f);
            if (MalolosUI.BodyFont != null) showcaseHistory.font = MalolosUI.BodyFont;
            showcaseHistory.fontSize = 22; showcaseHistory.color = new Color(.2f, .25f, .38f);
            showcaseHistory.enableAutoSizing = true; showcaseHistory.fontSizeMin = 16; showcaseHistory.fontSizeMax = 22;
            showcaseHistory.alignment = TextAlignmentOptions.TopLeft;
        }
    }

    // ---------------------------------------------------------------- shared by the panel cards

    internal static RectTransform PanelDesign(GameObject panel, out float h)
    {
        foreach (Transform c in panel.transform) c.gameObject.SetActive(false);
        MalolosUI.Stretch((RectTransform)panel.transform);                  // full screen on any phone shape
        var img = panel.GetComponent<Image>();
        if (img != null) img.color = new Color(.03f, .06f, .15f, .72f);
        return MalolosUI.DesignRoot((RectTransform)panel.transform, "Card", out h);
    }

    internal static RectTransform Header(RectTransform card, string title, Color face, Color edge, float cardW)
    {
        var head = MalolosUI.Chunky(card, "Header", face, edge, out var hf, 8f, 5f);
        MalolosUI.PlaceC(head, cardW / 2f, 0f, 480f, 108f).localEulerAngles = new Vector3(0, 0, -2f);
        MalolosUI.Fill(MalolosUI.Outlined(MalolosUI.Gradient(MalolosUI.Text(hf, title, 66, TitleFont, Color.white), Color.white, MalolosUI.YellowLight), .28f, 1f));
        return head;
    }

    internal static Button BigButton(Transform parent, string label, float cx, float cy, float w, Color face, Color edge, System.Action onClick)
    {
        var b = MalolosUI.Chunky(parent, label, face, edge, out var f, 9f, 5f, onClick);
        MalolosUI.PlaceC(b, cx, cy, w, 92f);
        MalolosUI.Fill(MalolosUI.Outlined(MalolosUI.Text(f, label, 50, TitleFont, Color.white), .26f, .8f));
        return b.GetComponent<Button>();
    }

    internal GameManager Manager => gameManager;
    internal TMP_Text FinalScore => finalScoreText;
    internal TMP_Text Best => bestText;
    internal TMP_Text FinalCoins => finalCoinsText;
    internal Button Retry => retryButton;
    internal Button Menu => menuButton;
}

/// <summary>The pause card: PAUSED banner, music and sound sliders, RESUME and MAIN MENU.</summary>
public class PauseCard : MonoBehaviour
{
    GameManager gm;
    RectTransform root;
    float shown;
    RectTransform card;

    public void Init(GameManager gameManager) { gm = gameManager; }

    void OnEnable()
    {
        if (MalolosUI.Art == null) return;
        if (root != null) Destroy(root.parent.gameObject);
        root = GameplaySkin.PanelDesign(gameObject, out float H);
        float w = 620f, h = 815f;   // 15 Nov (DON: "put the goal in the pause menu under the volume, just extend the card"): 640 -> 790 for the run goal
        card = MalolosUI.Card(root, "Pause", Color.white, out var cf);
        MalolosUI.PlaceC(card, 380f, H / 2f, w, h);
        GameplaySkin.Header(card, "PAUSED", MalolosUI.Sky, MalolosUI.SkyDark, w);

        var audio = AudioManager.Instance;
        float music = audio != null ? audio.MusicVolume : 1f, sfx = audio != null ? audio.SfxVolume : 1f;
        bool muted = audio != null && audio.IsMuted;
        Slider("MUSIC", cf, 160f, music, v => { music = v; audio?.SetVolumes(music, sfx, muted); });
        Slider("SOUND FX", cf, 285f, sfx, v => { sfx = v; audio?.SetVolumes(music, sfx, muted); });

        BuildGoal(cf, 372f, w);
        GameplaySkin.BigButton(cf, "CONTINUE", w / 2f, 612f, 460f, MalolosUI.Green, MalolosUI.GreenDark, () =>
        {
            audio?.SaveSettings();
            if (gm != null) gm.OnResumeButtonPressed();
        });
        GameplaySkin.BigButton(cf, "MAIN MENU", w / 2f, 730f, 460f, MalolosUI.Red, MalolosUI.RedDark, () =>
        {
            audio?.SaveSettings();
            if (gm != null) gm.OnPauseMainMenuButtonPressed();
        });
        shown = 0f;
    }

    /// <summary>The current run goal, under the volume sliders (15 Nov, DON). Read once when the pause card opens: the game is paused, so it cannot change while it is up.</summary>
    void BuildGoal(RectTransform parent, float y, float w)
    {
        var goalCard = MalolosUI.Card(parent, "RunGoal", MalolosUI.Cream, out var gf);
        MalolosUI.PlaceC(goalCard, w / 2f, y + 70f, 540f, 150f);
        var title = MalolosUI.Text(gf, "RUN GOAL", 30, MalolosUI.TitleFont, MalolosUI.SkyDark, TextAlignmentOptions.Left); MalolosUI.PlaceC(title.rectTransform, 160f, 26f, 270f, 36f);
        var g = RunGoals.Current; bool has = RunGoals.HasGoal;
        var count = MalolosUI.Text(gf, has ? Mathf.Min(RunGoals.Progress, g.target) + " / " + g.target : "", 30, MalolosUI.TitleFont, MalolosUI.SkyDark, TextAlignmentOptions.Right); MalolosUI.PlaceC(count.rectTransform, 400f, 26f, 190f, 36f);
        var text = MalolosUI.Text(gf, has ? g.text : "Start running to get a goal", 36, MalolosUI.TitleFont, MalolosUI.Ink); MalolosUI.PlaceC(text.rectTransform, 270f, 72f, 500f, 46f);
        text.enableAutoSizing = true; text.fontSizeMin = 24; text.fontSizeMax = 36;
        var track = MalolosUI.Img(gf, "GoalTrack", MalolosUI.Rounded, MalolosUI.GreyDark).rectTransform; MalolosUI.PlaceC(track, 270f, 112f, 480f, 12f);
        if (has)
        {
            var fill = MalolosUI.Img(track, "GoalFill", MalolosUI.Rounded, MalolosUI.Yellow); MalolosUI.Stretch(fill.rectTransform);
            fill.rectTransform.pivot = new Vector2(0f, .5f); fill.rectTransform.localScale = new Vector3(Mathf.Clamp01(RunGoals.Progress / (float)Mathf.Max(1, g.target)), 1f, 1f);
            var reward = MalolosUI.Text(gf, "REWARD +" + g.reward + " COINS", 24, MalolosUI.BodyFont, MalolosUI.GreyDark); reward.fontStyle = FontStyles.Bold; MalolosUI.PlaceC(reward.rectTransform, 270f, 134f, 480f, 24f);
        }
    }

    void Slider(string label, RectTransform parent, float y, float value, System.Action<float> onChange)
    {
        var t = MalolosUI.Text(parent, label, 40, MalolosUI.TitleFont, MalolosUI.Ink, TextAlignmentOptions.Left);
        MalolosUI.PlaceC(t.rectTransform, 200f, y - 30f, 320f, 46f);
        var s = MalolosUI.SliderBar(parent, label, value, onChange);
        MalolosUI.PlaceC((RectTransform)s.transform, 310f, y + 22f, 540f, 60f);
    }

    void Update()
    {
        if (card == null) return;
        shown += Mathf.Min(Time.unscaledDeltaTime, .05f);
        float k = Mathf.Clamp01(shown / .3f);
        const float c1 = 1.70158f, c3 = c1 + 1f;
        float x = k - 1f;
        card.localScale = Vector3.one * (k >= 1f ? 1f : 1f + c3 * x * x * x + c1 * x * x);
    }
}

/// <summary>The game over card: "HULI KA!" banner, the score, coins and best, RUN AGAIN and MENU.
/// Reuses the GameManager's own texts and buttons so their values and actions stay as they are.</summary>
public class GameOverCard : MonoBehaviour
{
    GameManager manager;
    TMP_Text scoreText, coinsText, bestText, distanceText, summaryName, summaryStatus, heritageText;
    Button retryButton, menuButton;
    bool initialized, built;
    RectTransform card;
    float shown, fitScale = 1;
    RelicSetDefinition previewSet;
    int previewPieces;
    bool previewPassed;

    public string RelicSummaryText => summaryName != null ? summaryName.text + "\n" + summaryStatus.text : "";

    public void Init(GameplaySkin skin)
    {
        manager = skin.Manager;
        scoreText = skin.FinalScore; coinsText = skin.FinalCoins; bestText = skin.Best;
        retryButton = skin.Retry; menuButton = skin.Menu;
        initialized = true;
        if (isActiveAndEnabled) OnEnable();
    }

    void OnEnable()
    {
        if (MalolosUI.Art == null || !initialized) return;
        if (!built) Build();
        RefreshSummary();
        shown = 0f;
    }

    void Build()
    {
        built = true;
        var root = GameplaySkin.PanelDesign(gameObject, out float H);
        const float w = 650, h = 1123;
        card = MalolosUI.Card(root, "GameOver", Color.white, out var cf);
        MalolosUI.PlaceC(card, 380, H / 2, w, h);
        float safeHeight = Screen.height > 0 ? Screen.safeArea.height / Screen.height * H : H;
        fitScale = Mathf.Clamp((safeHeight - 120) / (h + 60), .25f, 1);
        GameplaySkin.Header(card, GameManager.IsGuardModeEnabled ? "HULI KA!" : "RUN OVER!", MalolosUI.Red, MalolosUI.RedDark, w);
        Text(cf, GameManager.IsGuardModeEnabled ? "The guard caught you!" : "Another run, another discovery.", 325, 104, 570, 40, 28, MalolosUI.BodyFont, MalolosUI.Slate);
        Text(cf, "SCORE", 325, 150, 300, 40, 34, MalolosUI.TitleFont, MalolosUI.SkyDark);
        Reuse(scoreText, cf, 325, 214, 560, 110, 100, MalolosUI.YellowLight, MalolosUI.Orange, true);
        distanceText = Text(cf, "", 325, 285, 560, 38, 28, MalolosUI.BodyFont, MalolosUI.Slate);
        // 3 Nov relic economy: a third row for the Heritage Keys banked this run; the rows and the landmark card moved down to fit.
        Row(cf, coinsText, MalolosUI.Art.coin, 340, w);
        Row(cf, bestText, MalolosUI.Art.trophy, 428, w);
        heritageText = MalolosUI.Text(cf, "HERITAGE RELICS +0", 38, MalolosUI.TitleFont, MalolosUI.Ink);
        heritageText.name = "HeritageRelics";
        Row(cf, heritageText, HeritageRelicArt.Icon != null ? HeritageRelicArt.Icon : MalolosUI.Art.relic, 516, w);
        heritageText.fontSize = 40; heritageText.enableAutoSizing = true; heritageText.fontSizeMin = 26; heritageText.fontSizeMax = 40;

        var summary = MalolosUI.Card(cf, "RunRelicSummary", MalolosUI.Cream, out var sf);
        MalolosUI.PlaceC(summary, 325, 651, 566, 170);
        Text(sf, "THIS RUN", 283, 28, 530, 40, 32, MalolosUI.TitleFont, MalolosUI.SkyDark);   // 9 Dec (DON): was LANDMARK PIECES
        summaryName = Text(sf, "", 283, 80, 530, 48, 34, MalolosUI.TitleFont, MalolosUI.Ink);
        summaryStatus = Text(sf, "", 283, 132, 530, 38, 28, MalolosUI.TitleFont, MalolosUI.GreyDark);
        Restyle(retryButton, "RUN AGAIN", cf, 325, 795, 520, MalolosUI.Green, MalolosUI.GreenDark);
        // 4 Nov: LEADERBOARDS opens the online board popup (it no longer appears by itself after a run).
        var board = GameplaySkin.BigButton(cf, "LEADERBOARDS", 325, 909, 520, MalolosUI.Orange, MalolosUI.OrangeDark, OpenLeaderboard);
        board.name = "Leaderboards";
        Restyle(menuButton, "MENU", cf, 325, 1023, 520, MalolosUI.Sky, MalolosUI.SkyDark);
    }

    void RefreshSummary()
    {
        var run = manager != null ? manager.RunRelics : null;
        var set = run != null ? run.Definition : previewSet;
        int pieces = run != null ? run.CollectedCount : previewPieces;
        bool passed = run != null ? run.QuizPassed : previewPassed;
        distanceText.text = manager != null ? "Distance: " + manager.LastDistanceScore.ToString("N0") + " m" : "Distance: 500 m";
        if (heritageText != null) heritageText.text = "HERITAGE RELICS +" + (manager != null ? manager.LastRunRelics : 5);
        // 9 Dec (DON: "0 pieces and 0 complete sets is irrelevant, show other information"): run highlights instead
        if (manager != null)
        {
            summaryName.text = "MINI-GAMES " + RunHighlights.MiniGames + "   ·   TANONG " + RunHighlights.GatesRight + "/" + RunHighlights.GatesTotal;
            summaryStatus.text = "BEST STREAK " + RunHighlights.BestStreak + "   ·   " + (RunHighlights.Place.Length > 0 ? RunHighlights.Place : "MALOLOS");
            summaryStatus.color = MalolosUI.GreyDark;
            return;
        }
        summaryName.text = set != null && pieces > 0 ? set.landmarkName + "  " + pieces + "/3" : "No relics this run";
        // 8 Nov (DON: "remove the quiz"): a complete set unlocks its story directly; no quiz wording anywhere
        summaryStatus.text = passed ? "STORY UNLOCKED" : pieces == 3 ? "SET COMPLETE"
            : pieces > 0 ? "INCOMPLETE - RESETS" : "FIND A SET NEXT RUN";
        summaryStatus.color = passed ? MalolosUI.GreenDark : pieces == 3 ? MalolosUI.RedDark : MalolosUI.GreyDark;
        if (manager != null && manager.RunSets.Count > 1)
        {
            int found = 0, complete = 0, quizzes = 0;
            foreach (var entry in manager.RunSets)
            {
                found += entry.CollectedCount; if (entry.IsComplete) complete++; if (entry.QuizPassed) quizzes++;
            }
            summaryName.text = found + " PIECES | " + complete + " COMPLETE SETS";
            summaryStatus.text = quizzes + (quizzes == 1 ? " STORY UNLOCKED | +" : " STORIES UNLOCKED | +") + manager.LastQuizBonus + " POINTS";
        }
    }

    void OpenLeaderboard()
    {
        if (manager != null) manager.OnLeaderboardButtonPressed();
    }

    static TMP_Text Text(Transform parent, string value, float x, float y, float w, float h,
        float size, TMP_FontAsset font, Color color)
    {
        var t = MalolosUI.Text(parent, value, size, font, color);
        MalolosUI.PlaceC(t.rectTransform, x, y, w, h);
        t.enableAutoSizing = true; t.fontSizeMin = size - 3; t.fontSizeMax = size;
        return t;
    }

#if UNITY_EDITOR
    public static GameOverCard Preview(Canvas canvas, RelicSetDefinition set, int pieces, bool passed)
    {
        var panel = new GameObject("GameOverPreview", typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(canvas.rootCanvas.transform, false);
        MalolosUI.Stretch((RectTransform)panel.transform);
        var ui = panel.AddComponent<GameOverCard>();
        ui.previewSet = set; ui.previewPieces = pieces; ui.previewPassed = passed;
        ui.scoreText = MalolosUI.Text(panel.transform, passed ? "1,000" : "500", 100, MalolosUI.TitleFont, Color.white);
        ui.coinsText = MalolosUI.Text(panel.transform, "Coins: 12", 40, MalolosUI.TitleFont, Color.white);
        ui.bestText = MalolosUI.Text(panel.transform, "Best: 27825", 40, MalolosUI.TitleFont, Color.white);
        ui.retryButton = PreviewButton(panel.transform, "Retry");
        ui.menuButton = PreviewButton(panel.transform, "Menu");
        ui.initialized = true;
        ui.OnEnable();
        ui.shown = .3f; ui.card.localScale = Vector3.one * ui.fitScale;
        return ui;
    }

    static Button PreviewButton(Transform parent, string name)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        return go.GetComponent<Button>();
    }
#endif

    // Existing Reuse, Row and Restyle helpers are retained below.

    static void Reuse(TMP_Text t, RectTransform parent, float cx, float cy, float w, float h, float size, Color top, Color bottom, bool big)
    {
        if (t == null) return;
        t.gameObject.SetActive(true);
        var rt = t.rectTransform;
        rt.SetParent(parent, false);
        MalolosUI.PlaceC(rt, cx, cy, w, h);
        rt.localScale = Vector3.one;
        if (MalolosUI.TitleFont != null) t.font = MalolosUI.TitleFont;
        t.fontSize = size; t.enableAutoSizing = true; t.fontSizeMin = size * .75f; t.fontSizeMax = size; t.alignment = TextAlignmentOptions.Center;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        MalolosUI.Outlined(MalolosUI.Gradient(t, top, bottom), .3f, big ? 1.2f : .8f);
    }

    static void Row(RectTransform parent, TMP_Text t, Sprite icon, float cy, float w)
    {
        if (t == null) return;
        var strip = MalolosUI.Img(parent, t.name + "_Row", MalolosUI.Rounded, new Color(.92f, .95f, 1f)).rectTransform;
        MalolosUI.PlaceC(strip, w / 2f, cy, 520f, 80f);
        MalolosUI.PlaceC(MalolosUI.Img(strip, "Icon", icon, Color.white).rectTransform, 40f, 40f, 90f, 90f);
        t.gameObject.SetActive(true);
        var rt = t.rectTransform;
        rt.SetParent(strip, false);
        MalolosUI.Stretch(rt); rt.offsetMin = new Vector2(100f, 0f); rt.offsetMax = new Vector2(-24f, 0f);
        rt.localScale = Vector3.one;
        if (MalolosUI.TitleFont != null) t.font = MalolosUI.TitleFont;
        t.fontSize = 46; t.enableAutoSizing = false; t.color = MalolosUI.Ink; t.alignment = TextAlignmentOptions.Left;
    }

    static void Restyle(Button b, string label, RectTransform parent, float cx, float cy, float w, Color face, Color edge)
    {
        if (b == null) return;
        b.gameObject.SetActive(true);
        var rt = (RectTransform)b.transform;
        rt.SetParent(parent, false);
        MalolosUI.PlaceC(rt, cx, cy, w, 92f);
        rt.localScale = Vector3.one;
        var img = b.GetComponent<Image>(); if (img != null) img.color = new Color(0, 0, 0, 0);
        foreach (Transform c in rt) c.gameObject.SetActive(false);
        var look = MalolosUI.Chunky(rt, "Look", face, edge, out var f, 9f, 5f);
        MalolosUI.Stretch(look);
        MalolosUI.Fill(MalolosUI.Outlined(MalolosUI.Text(f, label, 50, MalolosUI.TitleFont, Color.white), .26f, .8f));
        b.transition = Selectable.Transition.None;
        rt.gameObject.AddComponent<PressPop>();
    }

    void Update()
    {
        if (card == null) return;
        shown += Mathf.Min(Time.unscaledDeltaTime, .05f);
        float k = Mathf.Clamp01(shown / .3f);
        const float c1 = 1.70158f, c3 = c1 + 1f;
        float x = k - 1f;
        card.localScale = Vector3.one * fitScale * (k >= 1f ? 1f : 1f + c3 * x * x * x + c1 * x * x);
    }
}

