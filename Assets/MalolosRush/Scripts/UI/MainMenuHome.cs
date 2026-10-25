using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The main menu home screen. School-steps mode shows a seated student and six friends;
/// the legacy cathedral chase presentation remains available when schoolStepsLayout is off. The world is layered and tapping anywhere starts the run, in the style of the big mobile runners. Around it:
/// coin and best-score pills, the Malolos Rush logo over the Philippine sun, side buttons (How to Play, Exit),
/// a settings gear and a bottom bar (Missions, Profile, Shop). Every button calls the existing
/// <see cref="MainMenuManager"/> handlers, so the menu flow from the capstone paper is unchanged.
/// Lives on the MainMenuPanel; the old buttons are hidden, not deleted.
/// </summary>
public class MainMenuHome : MonoBehaviour
{
    [SerializeField] private MainMenuManager manager;
    [SerializeField] private TMP_FontAsset titleFont;
    [SerializeField] private TMP_FontAsset bodyFont;

    [Header("Art (Assets/MalolosRush/UI/Menu)")]
    [SerializeField] private Sprite background;
    [SerializeField] private Sprite runners;
    [SerializeField] private Sprite sun;
    [SerializeField] private Sprite glow;
    [SerializeField] private Sprite gradient;
    [SerializeField] private Sprite coinIcon, trophyIcon, shopIcon, gearIcon, helpIcon, powerIcon, starIcon, relicIcon;

    [Header("School steps menu (Codex v01)")]
    [SerializeField] private bool schoolStepsLayout;
    [SerializeField] private Material centerStudentIdleMaterial;

    // where the runners sit inside the 1080x2160 background render (normalised, from the bottom-left)
    static readonly Rect RunnersRect = new Rect(341f / 1080f, 1f - 1769f / 2160f, 506f / 1080f, 675f / 2160f);

    RectTransform design, bg, runnersRt, sunRt, logo, tapLabel;
    TMP_Text coinsText, bestText, missionBadge;
    float H, shown;
    readonly List<(RectTransform rt, Vector2 from, Vector2 to, float delay)> slides = new();
    bool built;

    void OnEnable()
    {
        if (!built) Build();
        Refresh();
        shown = 0f;                                    // replay the entrance each time we come back
        foreach (var s in slides) s.rt.anchoredPosition = s.from;
    }

    public void Refresh()
    {
        if (!built) return;
        if (coinsText != null) coinsText.text = SkinShop.GetCoins().ToString("N0");
        int best = 0;
        try { var pb = ScoreDatabase.PersonalBest(); if (pb != null) best = pb.Score; } catch { }
        best = Mathf.Max(best, PlayerPrefs.GetInt("HighScore", 0));
        if (bestText != null) bestText.text = best.ToString("N0");
        if (missionBadge != null && manager != null)
        {
            int complete = (best >= 1000 ? 1 : 0) + (manager.RelicsFound >= 1 ? 1 : 0)
                + (manager.RelicsTotal > 0 && manager.RelicsFound >= manager.RelicsTotal ? 1 : 0);
            missionBadge.text = $"{complete}/3";
        }
    }

    // ---------------------------------------------------------------- build

    /// <summary>Throws the screen away and builds it again for the current canvas size (e.g. after a resize).</summary>
    public void Rebuild()
    {
        if (design != null) Destroy(design.parent.gameObject);
        slides.Clear();
        built = false;
        Build();
        Refresh();
        shown = 0f;
    }

    void Build()
    {
        built = true;
        foreach (Transform child in transform) child.gameObject.SetActive(false);   // the old buttons
        var panelImage = GetComponent<Image>();
        if (panelImage != null) panelImage.enabled = false;

        design = MalolosUI.DesignRoot((RectTransform)transform, "Home", out H);
        float top = SafeTop(), bottom = SafeBottom();

        BuildWorld();

        // tap anywhere on the world to run
        var tap = MalolosUI.Img(design, "TapToRun", null, new Color(0, 0, 0, 0), true);
        MalolosUI.Stretch(tap.rectTransform);
        tap.gameObject.AddComponent<Button>().onClick.AddListener(Play);

        BuildLogo(top);
        BuildTopBar(top);
        BuildSideButtons(top);
        BuildBottomBar(bottom);

        // "TAP TO RUN" just above the bar
        var t = MalolosUI.Text(design, "TAP TO RUN!", schoolStepsLayout ? 54 : 64, titleFont, Color.white);
        MalolosUI.Outlined(MalolosUI.Gradient(t, Color.white, MalolosUI.YellowLight), .28f, 1.2f);
        tapLabel = MalolosUI.PlaceC(t.rectTransform, 380f, H - bottom - (schoolStepsLayout ? 300f : 250f), 560f, 80f);
    }

    float SafeTop() => Screen.height > 0 ? (Screen.height - Screen.safeArea.yMax) / Screen.height * H : 0f;
    float SafeBottom() => Screen.height > 0 ? Screen.safeArea.yMin / Screen.height * H : 0f;

    void BuildWorld()
    {
        // background "cover" fit, positioned so the runners sit a little below the middle of the screen
        bg = MalolosUI.Img(design, "World", background, Color.white).rectTransform;
        bg.GetComponent<Image>().preserveAspect = false;
        float s = Mathf.Max((MalolosUI.DesignWidth + 2f * MalolosUI.Bleed(design)) / 1080f, H / 2160f);
        float bw = 1080f * s, bh = 2160f * s;
        float topY = schoolStepsLayout ? (H - bh) * .5f : Mathf.Clamp(.60f * H - .655f * bh, H - bh, 0f);
        bg.anchorMin = bg.anchorMax = new Vector2(.5f, 1f); bg.pivot = new Vector2(.5f, 1f);
        bg.sizeDelta = new Vector2(bw, bh); bg.anchoredPosition = new Vector2(0f, -topY);

        // warm sunlight behind the runners
        var g = MalolosUI.Img(bg, "Glow", glow, new Color(1f, .86f, .55f, schoolStepsLayout ? 0f : .55f)).rectTransform;
        g.anchorMin = new Vector2(.15f, .1f); g.anchorMax = new Vector2(.85f, .55f); g.offsetMin = g.offsetMax = Vector2.zero;
        g.GetComponent<Image>().preserveAspect = false;

        runnersRt = MalolosUI.Img(bg, "Runners", runners, Color.white).rectTransform;
        runnersRt.anchorMin = schoolStepsLayout ? Vector2.zero : RunnersRect.min;
        runnersRt.anchorMax = schoolStepsLayout ? Vector2.one : RunnersRect.max;
        runnersRt.offsetMin = runnersRt.offsetMax = Vector2.zero;
        runnersRt.GetComponent<Image>().preserveAspect = false;
        if (schoolStepsLayout && centerStudentIdleMaterial != null)
        {
            // Animate original group pixels locally; the six friends and seated feet remain fixed.
            runnersRt.GetComponent<Image>().enabled = false;
            var idleObject = new GameObject("CenterStudentIdle", typeof(RectTransform), typeof(CenterStudentIdleGraphic));
            idleObject.transform.SetParent(runnersRt, false);
            MalolosUI.Stretch((RectTransform)idleObject.transform);
            idleObject.GetComponent<CenterStudentIdleGraphic>().Configure(runners, centerStudentIdleMaterial);
        }

        // readability shades: ink from the top (logo, pills) and from the bottom (bar)
        Shade(0f, 520f, true, .55f);
        Shade(H - 460f, 460f, false, .75f);
    }

    void Shade(float y, float h, bool fromTop, float alpha)
    {
        var img = MalolosUI.Img(design, "Shade", gradient, new Color(MalolosUI.Ink.r, MalolosUI.Ink.g, MalolosUI.Ink.b, alpha));
        img.preserveAspect = false;
        var rt = img.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(.5f, 1f); rt.pivot = new Vector2(.5f, 1f);
        rt.sizeDelta = new Vector2(MalolosUI.DesignWidth + 40f, h); rt.anchoredPosition = new Vector2(0f, -y);
        if (fromTop) rt.localScale = new Vector3(1f, -1f, 1f);               // gradient image is clear at the top
        if (fromTop) rt.anchoredPosition = new Vector2(0f, -(y + h));
    }

    void BuildLogo(float top)
    {
        logo = MalolosUI.PlaceC(MalolosUI.Rect(design, "Logo"), 380f, top + 285f, 700f, 330f);
        sunRt = MalolosUI.Img(logo, "Sun", sun, new Color(1f, .85f, .35f, .9f)).rectTransform;
        MalolosUI.PlaceC(sunRt, 350f, 150f, 520f, 520f);

        var malolos = MalolosUI.Text(logo, "MALOLOS", 150, titleFont, Color.white);
        MalolosUI.Outlined(MalolosUI.Gradient(malolos, MalolosUI.YellowLight, MalolosUI.Yellow), .3f, 1.4f);
        MalolosUI.PlaceC(malolos.rectTransform, 350f, 95f, 700f, 150f).localEulerAngles = new Vector3(0, 0, 3f);
        malolos.characterSpacing = -2f;

        var rush = MalolosUI.Text(logo, "RUSH", 190, titleFont, Color.white);
        MalolosUI.Outlined(MalolosUI.Gradient(rush, new Color(1f, .45f, .4f), MalolosUI.RedDark), .3f, 1.4f);
        MalolosUI.PlaceC(rush.rectTransform, 360f, 225f, 700f, 190f).localEulerAngles = new Vector3(0, 0, 3f);

        // jeepney-sign ribbon
        var rib = MalolosUI.Chunky(logo, "Ribbon", MalolosUI.Sky, MalolosUI.SkyDark, out var face, 6f, 4f);
        MalolosUI.PlaceC(rib, 360f, 335f, 440f, 58f).localEulerAngles = new Vector3(0, 0, 3f);
        var rt = MalolosUI.Text(face, "TAKBO NA, MALOLENYO!", 34, titleFont, Color.white);
        MalolosUI.Outlined(rt, .2f, 0f);
        MalolosUI.Stretch(rt.rectTransform);
    }

    void BuildTopBar(float top)
    {
        float y = top + 70f;
        coinsText = Pill("Coins", 44f, y, 250f, coinIcon, MalolosUI.Yellow, () => manager.OnShopButtonPressed(), true);
        bestText = Pill("Best", 350f, y, 236f, trophyIcon, Color.white, () => manager.OnHighScoreButtonPressed(), false);

        var gear = MalolosUI.Chunky(design, "Settings", MalolosUI.Sky, MalolosUI.SkyDark, out var face, 8f, 5f, () => manager.OnSettingsButtonPressed(), false);
        MalolosUI.PlaceC(gear, 690f, y, 92f, 92f);
        MalolosUI.Stretch(MalolosUI.Img(face, "Icon", gearIcon, Color.white).rectTransform, 6f);
        AddSlide(gear, new Vector2(0f, 200f), .05f);
    }

    TMP_Text Pill(string name, float x, float y, float w, Sprite icon, Color numberColor, System.Action onClick, bool plus)
    {
        var pill = MalolosUI.Chunky(design, name, new Color(.12f, .35f, .64f), new Color(.07f, .19f, .39f),
            out var pillFace, 4, 4, onClick, false);
        MalolosUI.PlaceC(pill, x + w / 2f, y, w, 68f);
        var ic = MalolosUI.Img(pill, "Icon", icon, Color.white).rectTransform;
        MalolosUI.PlaceC(ic, 14f, 32f, 92f, 92f);
        var t = MalolosUI.Text(pill, "0", 44, titleFont, numberColor, TextAlignmentOptions.Left);
        t.enableAutoSizing = true; t.fontSizeMin = 28; t.fontSizeMax = 44;
        MalolosUI.Outlined(t, .22f, .8f);
        var tr = t.rectTransform; tr.anchorMin = Vector2.zero; tr.anchorMax = Vector2.one;
        tr.offsetMin = new Vector2(66f, 0f); tr.offsetMax = new Vector2(plus ? -60f : -12f, 0f);
        if (plus)
        {
            var p = MalolosUI.Chunky(pill, "Plus", MalolosUI.Green, MalolosUI.GreenDark, out var pf, 4f, 3f, onClick, false);
            MalolosUI.PlaceC(p, w - 31f, 32f, 62f, 62f);
            var pt = MalolosUI.Text(pf, "+", 52, titleFont, Color.white);
            MalolosUI.Outlined(pt, .2f, 0f);
            MalolosUI.Stretch(pt.rectTransform).anchoredPosition = new Vector2(0f, 3f);
        }
        AddSlide(pill, new Vector2(0f, 200f), plus ? 0f : .08f);
        return t;
    }

    void BuildSideButtons(float top)
    {
        float y = top + (schoolStepsLayout ? 452f : 520f);
        SideButton("HowToPlay", "HOW TO PLAY", helpIcon, MalolosUI.Yellow, MalolosUI.YellowDark, 90f, y, () => manager.OnTutorialButtonPressed(), -1, .15f);
        SideButton("Exit", "EXIT", powerIcon, MalolosUI.Red, MalolosUI.RedDark, schoolStepsLayout ? 670f : 90f, y + (schoolStepsLayout ? 0f : 190f), () => manager.OnExitButtonPressed(), schoolStepsLayout ? 1 : -1, .22f);
        var albumIcon = Resources.Load<Sprite>(AlbumRouteScreen.ResourceFolder + "Album_Book");
        SideButton("Album", "MY ALBUM", albumIcon != null ? albumIcon : relicIcon,
            new Color32(76,196,130,255), MalolosUI.GreenDark, 670f, y + 164f,
            () => manager.OnAlbumButtonPressed(), 1, .26f);
    }

    void SideButton(string name, string label, Sprite icon, Color faceC, Color edgeC, float cx, float cy, System.Action onClick, int side, float delay)
    {
        var b = MalolosUI.Chunky(design, name, faceC, edgeC, out var face, 8f, 5f, onClick, false);
        MalolosUI.PlaceC(b, cx, cy, 104f, 104f);
        MalolosUI.Stretch(MalolosUI.Img(face, "Icon", icon, Color.white).rectTransform, 8f);
        var t = MalolosUI.Text(b, label, 28, titleFont, Color.white);
        t.enableAutoSizing = true; t.fontSizeMin = 24; t.fontSizeMax = 28;
        MalolosUI.Outlined(t, .26f, .8f);
        MalolosUI.PlaceC(t.rectTransform, 52f, 138f, 158f, 40f);
        AddSlide(b, new Vector2(side * 260f, 0f), delay);
    }

    void BuildBottomBar(float bottom)
    {
        float barH = (schoolStepsLayout ? 188f : 150f) + bottom;
        var bar = MalolosUI.Img(design, "Bar", MalolosUI.Rounded, MalolosUI.Ink).rectTransform;
        bar.anchorMin = new Vector2(0f, 0f); bar.anchorMax = new Vector2(1f, 0f); bar.pivot = new Vector2(.5f, 0f);
        float bleed = MalolosUI.Bleed(design);
        bar.offsetMin = new Vector2(-30f - bleed, -30f); bar.offsetMax = new Vector2(30f + bleed, barH);
        var stripe = MalolosUI.Img(bar, "Stripe", MalolosUI.Rounded, MalolosUI.Yellow).rectTransform;
        stripe.anchorMin = new Vector2(0f, 1f); stripe.anchorMax = Vector2.one; stripe.pivot = new Vector2(.5f, 1f);
        stripe.sizeDelta = new Vector2(0f, 10f); stripe.anchoredPosition = new Vector2(0f, 4f);
        AddSlide(bar, new Vector2(0f, -260f), 0f);

        float y = schoolStepsLayout ? H - bottom - 110f : H - barH + 52f;
        NavButton("Missions", "MISSIONS", MalolosUI.Art.check, MalolosUI.Sky, MalolosUI.SkyDark, 132f, y, () => manager.OnMissionsButtonPressed(), .05f, true);
        NavButton("Profile", "ME", null, MalolosUI.Yellow, MalolosUI.YellowDark, 380f, y, () => manager.OnProfileButtonPressed(), .1f, false);
        NavButton("Shop", "SHOP", shopIcon, MalolosUI.Red, MalolosUI.RedDark, 628f, y, () => manager.OnShopButtonPressed(), .15f, false);
    }

    void NavButton(string name, string label, Sprite icon, Color faceC, Color edgeC, float cx, float cy, System.Action onClick, float delay, bool badge)
    {
        bool big = name == "Profile";
        float w = big ? 228f : 216f, h = 144f;
        var b = MalolosUI.Chunky(design, name, faceC, edgeC, out var face, 10f, 5f, onClick, false);
        MalolosUI.PlaceC(b, cx, cy, w, h);
        if (badge) BuildMissionIcon(b, w);
        else if (!big) MalolosUI.PlaceC(MalolosUI.Img(b, "Icon", icon, Color.white).rectTransform, w / 2f, 4f, 112f, 112f);
        var t = MalolosUI.Text(face, label, big ? 64 : 43, titleFont, Color.white);
        MalolosUI.Outlined(t, .26f, 1f);
        MalolosUI.PlaceC(t.rectTransform, w / 2f, big ? h * .5f : 100f, w - 12f, 72f);
        if (badge)
        {
            var bd = MalolosUI.Chunky(b, "Badge", MalolosUI.Red, MalolosUI.RedDark, out var bf, 4f, 4f, null, false);
            MalolosUI.PlaceC(bd, w - 28f, 4f, 76f, 50f);
            missionBadge = MalolosUI.Text(bf, "0/8", 30, titleFont, Color.white);
            MalolosUI.Outlined(missionBadge, .2f, 0f);
            MalolosUI.Stretch(missionBadge.rectTransform);
        }
        AddSlide(b, new Vector2(0f, -320f), delay);
    }

    void BuildMissionIcon(Transform parent, float width)
    {
        var root = MalolosUI.Rect(parent, "ClipboardIcon");
        MalolosUI.PlaceC(root, width * .5f, 4, 112, 120);
        root.localEulerAngles = new Vector3(0, 0, -7);
        var board = MalolosUI.Card(root, "Board", MalolosUI.Sky, out var f);
        MalolosUI.PlaceC(board, 56, 60, 96, 112);
        var paper = MalolosUI.Img(f, "Paper", MalolosUI.Rounded, Color.white);
        MalolosUI.Stretch(paper.rectTransform, 8);
        var check = MalolosUI.Img(f, "Check", MalolosUI.Art.check, Color.white);
        MalolosUI.PlaceC(check.rectTransform, 48, 65, 68, 68);
        var clip = MalolosUI.Card(f, "Clip", MalolosUI.Sky, out var clipFace);
        MalolosUI.PlaceC(clip, 48, 5, 48, 21);
    }

    void AddSlide(RectTransform rt, Vector2 offset, float delay)
    {
        var to = rt.anchoredPosition;
        slides.Add((rt, to + offset, to, delay));
    }

    void Play()
    {
        AudioManager.Play(AudioManager.Sfx.ButtonConfirm);
        manager.OnPlayButtonPressed();
    }

    // ---------------------------------------------------------------- motion

    void Update()
    {
        if (!built) return;
        float dt = Mathf.Min(Time.unscaledDeltaTime, .05f);
        shown += dt;
        float t = Time.unscaledTime;

        // entrance: everything springs in from the edges, the logo pops
        foreach (var s in slides)
        {
            float k = Mathf.Clamp01((shown - s.delay) / .45f);
            s.rt.anchoredPosition = Vector2.LerpUnclamped(s.from, s.to, BackOut(k));
        }
        float lk = Mathf.Clamp01((shown - .1f) / .5f);
        logo.localScale = Vector3.one * BackOut(lk) * (1f + Mathf.Sin(t * 2.2f) * .015f);

        sunRt.localEulerAngles = new Vector3(0f, 0f, -t * 8f);                                 // slow turning sun
        float pulse = 1f + Mathf.Sin(t * 5f) * .06f;
        tapLabel.localScale = Vector3.one * pulse;
        tapLabel.gameObject.SetActive(shown > .7f);

        // gentle drift on the world and a slight counter-move on the runners (parallax)
        if (schoolStepsLayout)
        {
            // Seated friends must stay registered to their steps; no running bob or parallax.
            bg.localScale = Vector3.one;
            runnersRt.anchoredPosition = Vector2.zero;
            return;
        }
        float drift = Mathf.Sin(t * .35f);
        bg.localScale = Vector3.one * (1.02f + drift * .02f);
        runnersRt.anchoredPosition = new Vector2(drift * -6f, Mathf.Abs(Mathf.Sin(t * 6f)) * 6f);
    }

    static float BackOut(float k)
    {
        const float c1 = 1.70158f, c3 = c1 + 1f;
        if (k <= 0f) return 0f;
        if (k >= 1f) return 1f;
        float x = k - 1f;
        return 1f + c3 * x * x * x + c1 * x * x;
    }
}
