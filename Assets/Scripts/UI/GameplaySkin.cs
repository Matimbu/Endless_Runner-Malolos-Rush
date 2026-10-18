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
        PauseButton();
        Zone();
        PowerUps();
        GuardBar();
        Toast();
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
        float h = 270f;
        MalolosUI.PlaceC(showcasePanel, 380f, H - bottom - 330f, 700f, h);
        showcasePanel.localScale = Vector3.one;
        var card = MalolosUI.Card(showcasePanel, "Card", Color.white, out var cf);
        MalolosUI.Stretch(card); card.SetAsFirstSibling();
        var tag = MalolosUI.Chunky(showcasePanel, "Tag", MalolosUI.Orange, MalolosUI.OrangeDark, out var tf, 4f, 4f);
        MalolosUI.PlaceC(tag, 150f, 0f, 260f, 46f).localEulerAngles = new Vector3(0f, 0f, 3f);
        tag.SetSiblingIndex(1);
        MalolosUI.Fill(MalolosUI.Outlined(MalolosUI.Text(tf, "A MOMENT IN HISTORY", 26, TitleFont, Color.white), .2f, 0f));
        if (showcaseName != null)
        {
            var rt = showcaseName.rectTransform;
            MalolosUI.PlaceC(rt, 350f, 70f, 640f, 64f);
            if (TitleFont != null) showcaseName.font = TitleFont;
            showcaseName.fontSize = 56; showcaseName.color = MalolosUI.Ink; showcaseName.enableAutoSizing = true;
            showcaseName.fontSizeMin = 34; showcaseName.fontSizeMax = 56; showcaseName.alignment = TextAlignmentOptions.Left;
        }
        if (showcaseHistory != null)
        {
            var rt = showcaseHistory.rectTransform;
            MalolosUI.PlaceC(rt, 350f, 175f, 640f, 140f);
            if (MalolosUI.BodyFont != null) showcaseHistory.font = MalolosUI.BodyFont;
            showcaseHistory.fontSize = 26; showcaseHistory.color = new Color(.2f, .25f, .38f);
            showcaseHistory.enableAutoSizing = true; showcaseHistory.fontSizeMin = 18; showcaseHistory.fontSizeMax = 26;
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
        float w = 620f, h = 640f;
        card = MalolosUI.Card(root, "Pause", Color.white, out var cf);
        MalolosUI.PlaceC(card, 380f, H / 2f, w, h);
        GameplaySkin.Header(card, "PAUSED", MalolosUI.Sky, MalolosUI.SkyDark, w);

        var audio = AudioManager.Instance;
        float music = audio != null ? audio.MusicVolume : 1f, sfx = audio != null ? audio.SfxVolume : 1f;
        bool muted = audio != null && audio.IsMuted;
        Slider("MUSIC", cf, 160f, music, v => { music = v; audio?.SetVolumes(music, sfx, muted); });
        Slider("SOUND FX", cf, 285f, sfx, v => { sfx = v; audio?.SetVolumes(music, sfx, muted); });

        GameplaySkin.BigButton(cf, "RESUME", w / 2f, 430f, 460f, MalolosUI.Green, MalolosUI.GreenDark, () =>
        {
            audio?.SaveSettings();
            if (gm != null) gm.OnResumeButtonPressed();
        });
        GameplaySkin.BigButton(cf, "MAIN MENU", w / 2f, 550f, 460f, MalolosUI.Red, MalolosUI.RedDark, () =>
        {
            audio?.SaveSettings();
            if (gm != null) gm.OnPauseMainMenuButtonPressed();
        });
        shown = 0f;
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
    GameplaySkin skin;
    bool built;
    RectTransform card;
    float shown;

    public void Init(GameplaySkin s) { skin = s; }

    void OnEnable()
    {
        if (MalolosUI.Art == null || skin == null) return;
        if (!built) Build();
        shown = 0f;
    }

    void Build()
    {
        built = true;
        var root = GameplaySkin.PanelDesign(gameObject, out float H);
        float w = 640f, h = 760f;
        card = MalolosUI.Card(root, "GameOver", Color.white, out var cf);
        MalolosUI.PlaceC(card, 380f, H / 2f, w, h);
        GameplaySkin.Header(card, "HULI KA!", MalolosUI.Red, MalolosUI.RedDark, w);
        var sub = MalolosUI.Text(cf, "The guard caught you!", 28, MalolosUI.BodyFont, new Color(.3f, .35f, .48f));
        MalolosUI.PlaceC(sub.rectTransform, w / 2f, 104f, 560f, 40f);
        var label = MalolosUI.Text(cf, "SCORE", 34, MalolosUI.TitleFont, MalolosUI.SkyDark);
        MalolosUI.PlaceC(label.rectTransform, w / 2f, 150f, 300f, 40f);

        Reuse(skin.FinalScore, cf, w / 2f, 214f, 560f, 110f, 100, MalolosUI.YellowLight, MalolosUI.Orange, true);
        Row(cf, skin.FinalCoins, MalolosUI.Art.coin, 325f, w);
        Row(cf, skin.Best, MalolosUI.Art.trophy, 420f, w);

        Restyle(skin.Retry, "RUN AGAIN", cf, w / 2f, 555f, 520f, MalolosUI.Green, MalolosUI.GreenDark);
        Restyle(skin.Menu, "MENU", cf, w / 2f, 668f, 520f, MalolosUI.Sky, MalolosUI.SkyDark);
    }

    static void Reuse(TMP_Text t, RectTransform parent, float cx, float cy, float w, float h, float size, Color top, Color bottom, bool big)
    {
        if (t == null) return;
        t.gameObject.SetActive(true);
        var rt = t.rectTransform;
        rt.SetParent(parent, false);
        MalolosUI.PlaceC(rt, cx, cy, w, h);
        rt.localScale = Vector3.one;
        if (MalolosUI.TitleFont != null) t.font = MalolosUI.TitleFont;
        t.fontSize = size; t.enableAutoSizing = false; t.alignment = TextAlignmentOptions.Center;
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
        card.localScale = Vector3.one * (k >= 1f ? 1f : 1f + c3 * x * x * x + c1 * x * x);
    }
}
