using System.Collections;
using TMPro;
using UnityEngine;

// The screen-game HUD kit (header, action bar, timer, round notices, recap). Codex laid it out (1 Dec); Claude Code restyled it the same
// day to the game's own "Takbo" UI style (docs/UI_STYLE_GUIDE.md, DON: "match our game theme colors"): sticker plates with an ink
// outline, a darker bevel edge, a glossy top and a drop shadow; Barlow Chunky titles in white/yellow with an ink outline; Montserrat
// body text in ink on white; Sky for headers, Green for "do it now", Red for misses, Yellow for coins and wins, Ink glass for bars.
// Codex's version is kept in docs/backup_minigame_ui_2026-12-01/codex_version/.
public sealed partial class PistaGames
{
    static readonly Color HudPanel = MalolosUI.Ink;                                  // bars and tracks over the art
    static readonly Color HudPanelEdge = new Color32(9, 14, 30, 255);
    static readonly Color HudInset = MalolosUI.Slate;
    static readonly Color HudMuted = new Color32(216, 227, 246, 255);
    static readonly Color HudGood = MalolosUI.Green;
    static readonly Color BodyInk = new Color32(0x33, 0x40, 0x5F, 0xFF);           // style guide: body text, ink at ~80%

    // 1 Dec polish (DON: be consistent with the spacing and the text alignment; ui-ux-pro-max rules: one modular type scale, one spacing
    // unit, equal padding, stable slots for changing numbers). Every screen game uses only these.
    const float PanelW = 640f;        // full-width plates: header, action bar, beat track (60 units each side on the 760 design)
    const float ScreenEdge = 40f;     // gap from the safe area to the header (top) and to the action bar (bottom)
    const float StackGap = 18f;       // gap between stacked plates (header to timer, beat track to action bar)
    const float Pad = 14f;            // inner padding of a plate
    const float HeaderH = 136f, TimerH = 50f, FooterH = 60f;
    // a plate's ink outline + bevel reach past its rect (top / bottom); gaps are measured between what the eye sees
    const float PlateTop = 8f, PlateBottom = 16f;
    const float TTitle = 60f, TButton = 40f, TLabel = 32f, TBodyL = 28f, TBody = 24f, TCaption = 18f;   // type scale

    static float SafeInset(Ui ui, bool top)
    {
        if (Screen.height <= 0 || ShowcaseAlbum.DebugCamera != null) return 0f;
        float pixels = top ? Screen.height - Screen.safeArea.yMax : Screen.safeArea.yMin;
        return pixels / Screen.height * ui.h;
    }

    /// <summary>A sticker plate: drop shadow, ink outline, darker bevel edge, face and a glossy top half. 'edge' is the bevel colour.</summary>
    static RectTransform HudCard(Transform parent, string name, float x, float y, float width, float height, Color face, Color edge)
    {
        var root = MalolosUI.Rect(parent, name);
        MalolosUI.PlaceC(root, x, y, width, height);
        float cx = width / 2f, cy = height / 2f;
        Shape(root, "Shadow", MalolosUI.Rounded, new Color(MalolosUI.Ink.r, MalolosUI.Ink.g, MalolosUI.Ink.b, .35f), cx, cy + 14f, width + 10f, height + 10f);
        Shape(root, "Outline", MalolosUI.Rounded, MalolosUI.Ink, cx, cy + 4f, width + 16f, height + 24f);
        Shape(root, "Edge", MalolosUI.Rounded, edge, cx, cy + 4f, width + 8f, height + 16f);
        Shape(root, "Ring", MalolosUI.Rounded, Cream, cx, cy, width + 8f, height + 8f);     // the loading bar's cream ring
        Shape(root, "Face", MalolosUI.Rounded, face, cx, cy, width, height);
        Shape(root, "Gloss", MalolosUI.Rounded, new Color(1f, 1f, 1f, .2f), cx, height * .27f, width - 14f, height * .42f);
        return root;
    }

    /// <summary>Title text (Chunky, ink outline + hard shadow) or body text (Montserrat, no outline).</summary>
    static TMP_Text HudText(Transform parent, string text, float size, Color color, float x, float y, float width, float height, bool body = false)
    {
        var label = MalolosUI.Text(parent, text, size, body ? MalolosUI.BodyFont : MalolosUI.TitleFont, color);
        MalolosUI.PlaceC(label.rectTransform, x, y, width, height);
        label.enableAutoSizing = true;
        label.fontSizeMin = size * .74f;
        label.fontSizeMax = size;
        label.overflowMode = TextOverflowModes.Truncate;
        if (!body) MalolosUI.Outlined(label, size >= 50f ? .28f : .24f, size >= 50f ? 1f : .7f);
        return label;
    }

    /// <summary>A yellow title (light-to-deep vertical gradient) like the logo and the Home titles.</summary>
    static TMP_Text YellowTitle(TMP_Text t) => MalolosUI.Gradient(t, MalolosUI.YellowLight, MalolosUI.Yellow);

    static void FiestaHeader(Ui ui, string title, string instruction)
    {
        const float H = HeaderH;
        float y = SafeInset(ui, true) + ScreenEdge + H * .5f;
        var panel = HudCard(ui.design, "GameHeader", 380f, y, PanelW, H, MalolosUI.Sky, MalolosUI.SkyDark);
        YellowTitle(HudText(panel, title, TTitle, Color.white, PanelW * .5f, Pad + 31f, PanelW - Pad * 4f, 62f));
        // the instruction sits on a white card inside the plate (same inner padding all round): dark body text over any art
        float cardW = PanelW - Pad * 2f, cardY = H - Pad - 20f;
        Shape(panel, "HintCardEdge", MalolosUI.Rounded, MalolosUI.SkyDark, PanelW * .5f, cardY + 3f, cardW + 4f, 44f);
        Shape(panel, "HintCard", MalolosUI.Rounded, Color.white, PanelW * .5f, cardY, cardW, 40f);
        HudText(panel, instruction, TBodyL, BodyInk, PanelW * .5f, cardY, cardW - Pad * 2f, 36f, true);
        panel.gameObject.AddComponent<PistaPopIn>();
    }

    // ---------------------------------------------------------------- the loading screen's capsule (DON: "consistent like the loading
    // screen bar - use the loading screen elements in our mini-game UI"). Same art and the same measurements as SceneLoader /
    // MRLoadingBarView: navy track with the gloss stripe, the cream ring frame on top, the striped yellow fill.
    static Sprite capTrack, capFrame, capFill;
    static Sprite CapSprite(ref Sprite cached, string name, float capBorder)
    {
        if (cached != null) return cached;
        var tex = Resources.Load<Texture2D>("LoadingBarPack/" + name);
        if (tex != null) cached = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(.5f, .5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(capBorder, 0f, capBorder, 0f));
        return cached;
    }
    static UnityEngine.UI.Image CapImage(Transform parent, string name, Sprite sprite)
    {
        var img = MalolosUI.Img(parent, name, sprite, Color.white);
        img.type = UnityEngine.UI.Image.Type.Sliced; img.fillCenter = true; img.preserveAspect = false; img.raycastTarget = false;
        return img;
    }
    // art measurements (LoadingBar_Track / FrameOverlay are 1200x200: capsule 168 tall, 8 above, 24 below for the shadow)
    const float CapArtH = 168f, CapArtTop = 8f, CapArtBottom = 24f, CapArtSide = 4f, CapOpenX = 24f, CapOpenTop = 20f, CapOpenBottom = 25f, CapFillArtH = 116f;
    static float CapK(float h) => h / CapArtH;
    static float CapVisualTop(float h) => CapArtTop * CapK(h);
    static float CapVisualBottom(float h) => CapArtBottom * CapK(h);

    sealed class Capsule { public RectTransform root, inner; public UnityEngine.UI.Image frame; }

    /// <summary>A loading-bar capsule of any size: opaque backing, track, (your content in 'inner'), then call Close() for the cream frame on top.</summary>
    static Capsule LoadingCapsule(Transform parent, string name, float x, float y, float w, float h)
    {
        var root = MalolosUI.Rect(parent, name); MalolosUI.PlaceC(root, x, y, w, h);
        float k = CapK(h);
        var back = MalolosUI.Img(root, "Backing", MalolosUI.Rounded, new Color32(22, 72, 134, 255));
        back.raycastTarget = false; var br = back.rectTransform; br.anchorMin = Vector2.zero; br.anchorMax = Vector2.one;
        br.offsetMin = new Vector2(36f * k, 26f * k); br.offsetMax = new Vector2(-36f * k, -22f * k);
        PlaceCapArt(CapImage(root, "Track", CapSprite(ref capTrack, "LoadingBar_Track", 100f)), k);
        var inner = MalolosUI.Rect(root, "Inner");   // the opening inside the ring
        inner.anchorMin = Vector2.zero; inner.anchorMax = Vector2.one;
        inner.offsetMin = new Vector2(CapOpenX * k, CapOpenBottom * k); inner.offsetMax = new Vector2(-CapOpenX * k, -CapOpenTop * k);
        return new Capsule { root = root, inner = inner };
    }
    static void CloseCapsule(Capsule c)
    {
        c.frame = CapImage(c.root, "FrameOverlay", CapSprite(ref capFrame, "LoadingBar_FrameOverlay", 100f));
        PlaceCapArt(c.frame, CapK(c.root.rect.height));
    }
    static void PlaceCapArt(UnityEngine.UI.Image img, float k)
    {
        var r = img.rectTransform; r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
        r.offsetMin = new Vector2(-CapArtSide * k, -CapArtBottom * k); r.offsetMax = new Vector2(CapArtSide * k, CapArtTop * k);
        img.pixelsPerUnitMultiplier = 1f / k * .01f * 100f;
    }
    /// <summary>The striped yellow loading fill as a capsule inside 'parent' (left x, width w, full height of the parent).</summary>
    static UnityEngine.UI.Image YellowCapsule(RectTransform parent, float left, float w)
    {
        var y = CapImage(parent, "YellowFill", CapSprite(ref capFill, "LoadingBar_YellowFill_Solid", 58f));
        var r = y.rectTransform; r.anchorMin = new Vector2(0f, 0f); r.anchorMax = new Vector2(0f, 1f); r.pivot = new Vector2(0f, .5f);
        r.anchoredPosition = new Vector2(left, 0f); r.sizeDelta = new Vector2(w, 0f);
        y.pixelsPerUnitMultiplier = CapFillArtH / Mathf.Max(1f, parent.rect.height);
        return y;
    }

    sealed class FiestaCue
    {
        public RectTransform panel;
        public TMP_Text status, action;
        public PistaPopIn beat;

        public void Show(string text, bool active = true)
        {
            if (action.text != text) action.text = text;
            // the cue is words, not a button: yellow when it is time to act, muted while waiting
            action.color = active ? MalolosUI.YellowLight : HudMuted;
            if (beat != null) beat.pulse = active;
        }
    }

    /// <summary>1 Dec (DON: the bottom bar looked like a button): a quiet glass strip - no bevel, no fill, no ring - with the status on the
    /// left, a thin divider, and the cue words on the right.</summary>
    static FiestaCue FiestaFooter(Ui ui, string status, string action, bool active = true)
    {
        const float W = 520f, H = FooterH, StatusW = 170f;
        var panel = MalolosUI.Rect(ui.design, "ActionBar");
        MalolosUI.PlaceC(panel, 380f, ui.h - SafeInset(ui, false) - ScreenEdge - H * .5f, W, H);
        Shape(panel, "Glass", MalolosUI.Rounded, new Color(MalolosUI.Ink.r, MalolosUI.Ink.g, MalolosUI.Ink.b, .55f), W * .5f, H * .5f, W, H).raycastTarget = false;
        Shape(panel, "Divider", null, new Color(1f, 1f, 1f, .25f), StatusW, H * .5f, 2f, H - 24f).raycastTarget = false;
        var cueRoot = MalolosUI.Rect(panel, "Cue"); MalolosUI.PlaceC(cueRoot, StatusW + (W - StatusW) * .5f, H * .5f, W - StatusW, H);
        var cue = new FiestaCue
        {
            panel = panel,
            status = HudText(panel, status, TBodyL, HudMuted, StatusW * .5f, H * .5f, StatusW - Pad * 2f, H - 12f),
            action = HudText(cueRoot, action, TLabel, MalolosUI.YellowLight, (W - StatusW) * .5f, H * .5f, W - StatusW - Pad * 2f, H - 12f),
            beat = cueRoot.gameObject.AddComponent<PistaPopIn>()
        };
        cue.beat.delay = .1f;
        cue.Show(action, active);
        return cue;
    }

    static void FillMeter(UnityEngine.UI.Image fill, float fraction)
    {
        fraction = Mathf.Clamp01(fraction);
        if (fill.type == UnityEngine.UI.Image.Type.Filled) fill.fillAmount = fraction;
        else { var view = fill.GetComponentInParent<MRLoadingBarView>(); if (view != null) view.SetProgress(fraction); }
        // yellow while there is time, orange past half, red (and a soft blink) near the end
        Color c = fraction < .25f ? MalolosUI.Red : fraction < .5f ? MalolosUI.Orange : MalolosUI.Yellow;
        if (fraction < .25f) c = Color.Lerp(c, Color.white, .35f * (.5f + .5f * Mathf.Sin(Time.unscaledTime * 12f)));
        fill.color = c;
    }

    /// <summary>The timer is the loading screen's bar itself (MRLoadingBarView), the seconds where the loading % sits.</summary>
    static UnityEngine.UI.Image FiestaTimer(Ui ui, out TMP_Text seconds)
    {
        const float W = 480f, H = TimerH;
        float y = SafeInset(ui, true) + ScreenEdge + HeaderH + PlateBottom + StackGap + CapVisualTop(H) + H * .5f;   // under the header
        var cap = LoadingCapsule(ui.design, "ClimbTimer", 380f, y, W, H);
        var viewport = MalolosUI.Rect(cap.root, "FillViewport"); viewport.gameObject.AddComponent<UnityEngine.UI.RectMask2D>();
        var yellow = CapImage(viewport, "YellowFill", CapSprite(ref capFill, "LoadingBar_YellowFill_Solid", 58f));
        var track = cap.root.Find("Track").GetComponent<UnityEngine.UI.Image>();
        CloseCapsule(cap);
        var back = cap.root.Find("Backing");
        var view = cap.root.gameObject.AddComponent<MRLoadingBarView>();
        view.Configure(cap.root, track, cap.frame, viewport, yellow, null, back as RectTransform);
        view.SetProgress(1f);
        seconds = HudText(cap.root, "", TLabel, Color.white, W * .5f, H * .5f - 1f, W - 60f, H);
        return yellow;
    }

    /// <summary>1 Dec (DON: "make the loading bar around the question for the puzzle"): a timer that is the card's own border - a ring
    /// hugging a w x h card centred at (cx, cy) in 'host', draining from the top centre. Set it with SetBorderTimer. Used by the
    /// landmark showcase quiz (ShowcaseQuiz) around its question card.</summary>
    public static RingTimerGraphic BorderTimer(Transform host, float cx, float cy, float w, float h)
    {
        // the ring follows the card: the card's corner radius (the Rounded sprite: 20 px at .6 = 33 units) plus the offset,
        // a small even gap all round, then a 10-unit band; the dark track shows the time already used
        const float CardR = 33.3f, Gap = 5f, Band = 10f;
        float off = Gap + Band * .5f;
        RingTimerGraphic Ring(string n, Color c)
        {
            var rt = MalolosUI.Rect(host, n); MalolosUI.PlaceC(rt, cx, cy, w + off * 2f + Band, h + off * 2f + Band);
            if (rt.GetComponent<CanvasRenderer>() == null) rt.gameObject.AddComponent<CanvasRenderer>();
            var g = rt.gameObject.AddComponent<RingTimerGraphic>();
            g.pathWidth = w + off * 2f; g.pathHeight = h + off * 2f; g.cornerRadius = CardR + off; g.thickness = Band;
            g.color = c; g.raycastTarget = false;
            return g;
        }
        Ring("TimerTrack", new Color(MalolosUI.Ink.r, MalolosUI.Ink.g, MalolosUI.Ink.b, .85f));
        var fill = Ring("TimerRing", MalolosUI.Yellow);
        return fill;
    }
    public static void SetBorderTimer(RingTimerGraphic ring, float fraction)
    {
        fraction = Mathf.Clamp01(fraction);
        ring.SetFill(fraction);
        Color c = fraction < .25f ? MalolosUI.Red : fraction < .5f ? MalolosUI.Orange : MalolosUI.Yellow;
        if (fraction < .25f) c = Color.Lerp(c, Color.white, .35f * (.5f + .5f * Mathf.Sin(Time.unscaledTime * 12f)));
        ring.color = c;
    }

    // a rounded-rect ring for a card of w x h design units, drawn at half size (one per size)
    static readonly System.Collections.Generic.Dictionary<long, Sprite> borderRings = new System.Collections.Generic.Dictionary<long, Sprite>();
    static Sprite BorderRing(float wDesign, float hDesign)
    {
        {
            int W = Mathf.Max(8, Mathf.RoundToInt(wDesign * .5f)), H = Mathf.Max(8, Mathf.RoundToInt(hDesign * .5f));
            long key = (long)W * 100000 + H;
            if (borderRings.TryGetValue(key, out var cached) && cached != null) return cached;
            const float R = 17f, T = 4.2f;   // half-size: corner radius and ring thickness
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[W * H];
            for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                // signed distance to the rounded rectangle's edge, then a ring of thickness T just inside it
                float qx = Mathf.Abs(x + .5f - W * .5f) - (W * .5f - R), qy = Mathf.Abs(y + .5f - H * .5f) - (H * .5f - R);
                float outside = new Vector2(Mathf.Max(qx, 0f), Mathf.Max(qy, 0f)).magnitude + Mathf.Min(Mathf.Max(qx, qy), 0f) - R;
                float ring = Mathf.Max(outside, -outside - T);
                byte a = (byte)(Mathf.Clamp01(.5f - ring) * 255f);
                px[y * W + x] = new Color32(255, 255, 255, a);
            }
            tex.SetPixels32(px); tex.Apply(false, true);
            return borderRings[key] = Sprite.Create(tex, new Rect(0, 0, W, H), new Vector2(.5f, .5f));
        }
    }

    /// <summary>A round notice: a white sticker card with a big outlined word. Cream (the old "miss" colour) becomes the style guide's Red.</summary>
    static RectTransform FiestaNotice(Ui ui, string title, string detail, Color color, float y)
    {
        bool hasDetail = !string.IsNullOrEmpty(detail);
        Color word = color == Cream ? MalolosUI.Red : color == Gold ? MalolosUI.Yellow : color;
        var panel = HudCard(ui.design, "RoundFeedback", 380f, y, hasDetail ? 430f : 300f, hasDetail ? 118f : 96f, Color.white, MalolosUI.Grey);
        float center = panel.rect.width * .5f;
        float ph = hasDetail ? 118f : 96f;
        var t = HudText(panel, title, TTitle, word, center, hasDetail ? Pad + 30f : ph * .5f, panel.rect.width - Pad * 2f, 62f);
        if (color == Gold) YellowTitle(t);
        if (hasDetail) HudText(panel, detail, TBody, BodyInk, center, ph - Pad - 18f, panel.rect.width - Pad * 2f, 34f, true);
        var pop = panel.gameObject.AddComponent<PistaPopIn>(); pop.duration = .22f;
        return panel;
    }

    static IEnumerator FiestaReady(Ui ui)
    {
        var ready = FiestaNotice(ui, "HANDA…", "", MalolosUI.Sky, ui.h * .5f);
        yield return Hold(ui, .8f);
        Destroy(ready.gameObject);
        var go = FiestaNotice(ui, "GO!", "", MalolosUI.Green, ui.h * .5f);
        AudioManager.PlayAccent(1.5f, .55f);
        yield return Hold(ui, .45f);
        Destroy(go.gameObject);
    }

    static IEnumerator FiestaRound(Ui ui, float seconds, string title, string detail, Color color)
    {
        // below the header and the timer slot, the same gap as everywhere else
        var notice = FiestaNotice(ui, title, detail, color, Mathf.Max(SafeInset(ui, true) + ScreenEdge + HeaderH + PlateBottom + StackGap * 2f + TimerH + 12f + PlateTop + 59f, ui.h * .285f));
        yield return Hold(ui, seconds);
        Destroy(notice.gameObject);
    }

    static IEnumerator FiestaRecap(Ui ui, float seconds, string title, string detail, int coins, string fact = null, string source = null)
    {
        bool hasFact = fact != null;
        const float W = 600f, BandH = 84f, RewardH = 68f;
        float cx = W * .5f, inner = W - Pad * 4f;
        // vertical rhythm: Pad, title band, detail line, reward, [divider, fact block, button], bottom padding = 2 x Pad
        float bandY = Pad + BandH * .5f, detailY = Pad + BandH + 36f, rewardY = detailY + 34f + RewardH * .5f + 8f;
        float height = hasFact ? rewardY + RewardH * .5f + 280f : rewardY + RewardH * .5f + Pad * 2f + 4f;
        var card = HudCard(ui.design, "GameResult", 380f, ui.h * .51f, W, height, Color.white, MalolosUI.Grey);
        // a sky title band across the top of the card (same Pad inset on top and both sides)
        Shape(card, "BandEdge", MalolosUI.Rounded, MalolosUI.SkyDark, cx, bandY + 4f, W - Pad * 2f, BandH + 8f);
        Shape(card, "Band", MalolosUI.Rounded, MalolosUI.Sky, cx, bandY, W - Pad * 2f, BandH);
        Shape(card, "BandGloss", MalolosUI.Rounded, new Color(1f, 1f, 1f, .2f), cx, bandY - BandH * .26f, W - Pad * 3f, BandH * .4f);
        YellowTitle(HudText(card, title, TTitle, Color.white, cx, bandY, inner, 72f));
        HudText(card, detail, TBodyL, BodyInk, cx, detailY, inner, 40f, true);
        // the reward: a yellow coin sticker
        var reward = MalolosUI.Rect(card, "Reward"); MalolosUI.PlaceC(reward, cx, rewardY, 320f, RewardH);
        Shape(reward, "Outline", MalolosUI.Rounded, MalolosUI.Ink, 160f, 38f, 328f, 84f);
        Shape(reward, "Edge", MalolosUI.Rounded, MalolosUI.YellowDark, 160f, 39f, 320f, 74f);
        Shape(reward, "Face", MalolosUI.Rounded, MalolosUI.Yellow, 160f, 34f, 320f, 68f);
        Shape(reward, "Gloss", MalolosUI.Rounded, new Color(1f, 1f, 1f, .28f), 160f, 18f, 304f, 26f);
        Shape(reward, "CoinInk", Circle, MalolosUI.Ink, 44f, 34f, 50f, 50f);
        Shape(reward, "Coin", Circle, MalolosUI.YellowLight, 44f, 34f, 42f, 42f);
        Shape(reward, "CoinIn", Circle, MalolosUI.YellowDark, 44f, 34f, 24f, 24f);
        HudText(reward, $"+{coins} COINS", TButton, Color.white, 176f, 34f, 230f, 58f);
        reward.gameObject.AddComponent<PistaPopIn>().delay = .2f;
        card.gameObject.AddComponent<PistaPopIn>();
        if (!hasFact)
        {
            yield return Hold(ui, seconds);
            Destroy(card.gameObject);
            yield break;
        }

        float y0 = rewardY + RewardH * .5f + 26f;
        Shape(card, "Divider", null, MalolosUI.Grey, cx, y0, inner, 3f);
        HudText(card, "ALAM MO BA?", TLabel, MalolosUI.Sky, cx, y0 + 34f, inner, 40f);
        var factLabel = HudText(card, fact, TBody, BodyInk, cx, y0 + 92f, inner, 72f, true);
        factLabel.textWrappingMode = TextWrappingModes.Normal;
        HudText(card, source, TCaption, MalolosUI.GreyDark, cx, y0 + 146f, inner, 28f, true);
        var cont = MalolosUI.Rect(card, "Continue"); MalolosUI.PlaceC(cont, cx, y0 + 198f, 300f, 46f);
        Shape(cont, "Outline", MalolosUI.Rounded, MalolosUI.Ink, 150f, 26f, 306f, 58f);
        Shape(cont, "Edge", MalolosUI.Rounded, MalolosUI.GreenDark, 150f, 27f, 300f, 50f);
        Shape(cont, "Face", MalolosUI.Rounded, MalolosUI.Green, 150f, 23f, 300f, 46f);
        HudText(cont, "TAP TO CONTINUE", TBodyL, Color.white, 150f, 23f, 280f, 40f);
        cont.gameObject.AddComponent<PistaPopIn>().pulse = true;
        var tap = TapArea(ui);
        for (float a = 0f; a < seconds; a += Time.unscaledDeltaTime)
        {
            if (a >= .5f && tap.count > 0) break;
            tap.count = 0;
            TickUi(ui, Time.unscaledDeltaTime);
            yield return null;
        }
        Destroy(tap.gameObject);
        Destroy(card.gameObject);
    }

    // ---------------------------------------------------------------- gesture hints (1 Dec, UX: show the gesture before the first try)
    public enum HintKind { Tap, SwipeUp, Tilt }

    /// <summary>A cartoon glove that shows the gesture at 'at' (design units) until the first touch or a few seconds.</summary>
    static void GestureHint(Ui ui, HintKind kind, Vector2 at)
    {
        var root = MalolosUI.Rect(ui.design, "GestureHint"); MalolosUI.PlaceC(root, at.x, at.y, 10f, 10f);
        var ripple = Shape(root, "Ripple", RingSprite, new Color(1f, 1f, 1f, 0f), 5f, 5f, 90f, 90f);
        var hand = MalolosUI.Rect(root, "Arrow"); MalolosUI.PlaceC(hand, 5f, 5f, 10f, 10f);
        // 1 Dec (DON: a soft FULL arrow - one solid shape, a big head, the tail cut round - not a little arrow on a stick).
        // One baked sprite (SoftArrowSprite, pointing up): white body, ink rim, soft rounded corners; a dark copy under it is the shadow.
        switch (kind)
        {
            case HintKind.Tap:       // points down at the spot to tap
                SoftArrow(hand, "Arrow", 5f, 5f - 74f, 128f, 180f);
                break;
            case HintKind.SwipeUp:   // points up and slides up
                SoftArrow(hand, "Arrow", 5f, 5f - 66f, 136f, 0f);
                break;
            default:                 // tilt: two arrows back to back, left and right
                SoftArrow(hand, "ArrowL", 5f - 60f, 5f, 108f, 90f);
                SoftArrow(hand, "ArrowR", 5f + 60f, 5f, 108f, -90f);
                break;
        }
        var h = root.gameObject.AddComponent<PistaHint>(); h.kind = kind; h.hand = hand; h.ripple = ripple;
    }

    /// <summary>The soft full arrow: 'len' long (tail to tip), turned 'rot' degrees from pointing up; a soft shadow sits under it.</summary>
    static void SoftArrow(Transform p, string n, float x, float y, float len, float rot)
    {
        float w = len * SoftArrowAspect;
        var sh = Shape(p, n + "Shadow", SoftArrowSprite, new Color(0f, 0f, 0f, .3f), x, y + 7f, w, len, rot);
        sh.raycastTarget = false;
        Shape(p, n, SoftArrowSprite, Color.white, x, y, w, len, rot).raycastTarget = false;
    }

    const int ArrowTexW = 128, ArrowTexH = 176;
    const float SoftArrowAspect = ArrowTexW / (float)ArrowTexH;
    static Sprite softArrowSprite;
    /// <summary>One solid arrow pointing up, drawn from a distance field: a thick body with a round tail flowing into a wide head with
    /// rounded corners; white face, an ink rim (the style guide's outline) and an anti-aliased edge.</summary>
    static Sprite SoftArrowSprite
    {
        get
        {
            if (softArrowSprite != null) return softArrowSprite;
            var tex = new Texture2D(ArrowTexW, ArrowTexH, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[ArrowTexW * ArrowTexH];
            Vector2 a = new Vector2(64f, 34f), b = new Vector2(64f, 104f);           // body: a capsule (round tail at the bottom)
            const float bodyR = 26f, round = 10f, rim = 7f;
            Vector2 t0 = new Vector2(64f, 166f), t1 = new Vector2(18f, 96f), t2 = new Vector2(110f, 96f);   // head, shrunk by 'round' then grown back
            Vector2 c = (t0 + t1 + t2) / 3f;
            t0 = Vector2.Lerp(t0, c, .16f); t1 = Vector2.Lerp(t1, c, .16f); t2 = Vector2.Lerp(t2, c, .16f);
            Color32 ink = MalolosUI.Ink;
            for (int y = 0; y < ArrowTexH; y++)
            for (int x = 0; x < ArrowTexW; x++)
            {
                var q = new Vector2(x + .5f, y + .5f);
                float body = SegDist(q, a, b) - bodyR;
                float head = TriDist(q, t0, t1, t2) - round;
                float d = Mathf.Min(body, head);
                float alpha = Mathf.Clamp01(.5f - d);
                float face = Mathf.Clamp01(.5f - (d + rim));                         // 1 inside the rim, 0 on it
                var col = Color32.Lerp(ink, new Color32(255, 255, 255, 255), face);
                col.a = (byte)(alpha * 255f);
                px[y * ArrowTexW + x] = col;
            }
            tex.SetPixels32(px); tex.Apply(false, true);
            return softArrowSprite = Sprite.Create(tex, new Rect(0, 0, ArrowTexW, ArrowTexH), new Vector2(.5f, .5f));
        }
    }

    static float SegDist(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 ab = b - a; float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
        return Vector2.Distance(p, a + ab * t);
    }

    /// <summary>Signed distance to a triangle (negative inside).</summary>
    static float TriDist(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
    {
        float d = Mathf.Min(SegDist(p, a, b), Mathf.Min(SegDist(p, b, c), SegDist(p, c, a)));
        float s1 = Cross(b - a, p - a), s2 = Cross(c - b, p - b), s3 = Cross(a - c, p - c);
        bool inside = (s1 >= 0f && s2 >= 0f && s3 >= 0f) || (s1 <= 0f && s2 <= 0f && s3 <= 0f);
        return inside ? -d : d;
    }
    static float Cross(Vector2 u, Vector2 v) => u.x * v.y - u.y * v.x;

    static UnityEngine.UI.Image HintInked(Transform p, string n, Sprite sp, Color c, float x, float y, float w, float h, float rot = 0f, float pad = 8f)
    {
        Shape(p, n + "Ink", sp, MalolosUI.Ink, x, y, w + pad, h + pad, rot);
        return Shape(p, n, sp, c, x, y, w, h, rot);
    }

    static Sprite horseshoeSprite;
    static Sprite HorseshoeSprite
    {
        get
        {
            if (horseshoeSprite != null) return horseshoeSprite;
            const int side = 64;
            var texture = new Texture2D(side, side, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[side * side];
            for (int y = 0; y < side; y++)
            for (int x = 0; x < side; x++)
            {
                var p = new Vector2((x + .5f) / 32f - 1f, (y + .5f) / 32f - .81f);
                float distance = p.y <= .29f ? Mathf.Abs(p.magnitude - .67f) : Vector2.Distance(new Vector2(Mathf.Abs(p.x), p.y), new Vector2(.604f, .29f));
                float alpha = Mathf.Clamp01(.5f + (.145f - distance) * 32f);
                pixels[y * side + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return horseshoeSprite = Sprite.Create(texture, new Rect(0, 0, side, side), new Vector2(.5f, .5f));
        }
    }
}

/// <summary>Style guide motion: pops in with a BackOut ease (0.3 s, unscaled time); 'pulse' then breathes it gently (the "do it now" button).</summary>
public sealed class PistaPopIn : MonoBehaviour
{
    public float duration = .3f, delay;
    public bool pulse;
    float t; Vector3 baseScale;
    void Awake() { baseScale = transform.localScale; transform.localScale = Vector3.zero; }
    void Update()
    {
        t += Time.unscaledDeltaTime;
        float k = Mathf.Clamp01((t - delay) / duration);
        const float s = 1.70158f;
        float back = k <= 0f ? 0f : 1f + (s + 1f) * Mathf.Pow(k - 1f, 3f) + s * Mathf.Pow(k - 1f, 2f);
        float breathe = pulse && k >= 1f ? 1f + .045f * Mathf.Sin((t - delay - duration) * 7f) : 1f;
        transform.localScale = baseScale * back * breathe;
    }
}

/// <summary>The gesture hint's motion: a tap press with a ripple, a swipe up, or a side-to-side tilt. Fades at the first touch or after 3.2 s.</summary>
public sealed class PistaHint : MonoBehaviour
{
    public PistaGames.HintKind kind;
    public RectTransform hand;
    public UnityEngine.UI.Image ripple;
    float t, fade = 1f; bool leaving;
    CanvasGroup group;
    void Awake() { group = gameObject.AddComponent<CanvasGroup>(); group.blocksRaycasts = false; group.interactable = false; }
    void Update()
    {
        float dt = Time.unscaledDeltaTime; t += dt;
        if (t > .35f && (Input.GetMouseButtonDown(0) || Input.touchCount > 0)) leaving = true;
        if (t > 3.2f) leaving = true;
        if (leaving) { fade -= dt * 4f; if (fade <= 0f) { Destroy(gameObject); return; } }
        else fade = Mathf.Min(1f, t * 4f);
        group.alpha = fade;
        if (hand == null) return;
        switch (kind)
        {
            case PistaGames.HintKind.Tap:
            {
                float c = (t * 1.6f) % 1f, press = c < .2f ? c / .2f : c < .4f ? 1f - (c - .2f) / .2f : 0f;
                hand.localScale = Vector3.one * (1f - .14f * press);
                hand.anchoredPosition = new Vector2(5f, -5f - 16f * press);
                float r = Mathf.Clamp01((c - .15f) / .6f);
                if (ripple != null) { ripple.rectTransform.localScale = Vector3.one * (.5f + 1.3f * r); ripple.color = new Color(1f, 1f, 1f, c > .15f ? (1f - r) * .9f : 0f); }
                break;
            }
            case PistaGames.HintKind.SwipeUp:
            {
                float c = (t * .9f) % 1f, e = c < .7f ? Mathf.SmoothStep(0f, 1f, c / .7f) : 1f;
                hand.anchoredPosition = new Vector2(5f, -5f + 230f * e);
                hand.localScale = Vector3.one * (c > .85f ? 1f - (c - .85f) / .15f : 1f);
                break;
            }
            case PistaGames.HintKind.Tilt:
                hand.anchoredPosition = new Vector2(5f + 50f * Mathf.Sin(t * 4f), -5f);
                break;
        }
    }
}
