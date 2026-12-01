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
        Shape(root, "Outline", MalolosUI.Rounded, MalolosUI.Ink, cx, cy + 4f, width + 10f, height + 18f);
        Shape(root, "Edge", MalolosUI.Rounded, edge, cx, cy + 4f, width, height + 8f);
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
        float y = SafeInset(ui, true) + 118f;
        var panel = HudCard(ui.design, "GameHeader", 380f, y, 640f, 136f, MalolosUI.Sky, MalolosUI.SkyDark);
        YellowTitle(HudText(panel, title, 60f, Color.white, 320f, 44f, 590f, 66f));
        // the instruction sits on a white card inside the plate: dark body text, easy to read over any art
        Shape(panel, "HintCardEdge", MalolosUI.Rounded, MalolosUI.SkyDark, 320f, 104f, 596f, 44f);
        Shape(panel, "HintCard", MalolosUI.Rounded, Color.white, 320f, 101f, 592f, 40f);
        HudText(panel, instruction, 27f, BodyInk, 320f, 101f, 570f, 36f, true);
        panel.gameObject.AddComponent<PistaPopIn>();
    }

    sealed class FiestaCue
    {
        public RectTransform panel;
        public TMP_Text status, action;
        public UnityEngine.UI.Image actionFace, actionEdge;
        public PistaPopIn beat;

        public void Show(string text, bool active = true)
        {
            if (action.text != text) action.text = text;
            // "do it now" = the green Go button of the style guide; waiting = slate, quiet
            actionFace.color = active ? MalolosUI.Green : MalolosUI.Slate;
            actionEdge.color = active ? MalolosUI.GreenDark : new Color32(40, 44, 70, 255);
            action.color = active ? Color.white : HudMuted;
            if (beat != null) beat.pulse = active;
        }
    }

    static FiestaCue FiestaFooter(Ui ui, string status, string action, bool active = true)
    {
        var panel = HudCard(ui.design, "ActionBar", 380f, ui.h - SafeInset(ui, false) - 82f, 652f, 92f, new Color(HudPanel.r, HudPanel.g, HudPanel.b, .92f), HudPanelEdge);
        // the action button: its own sticker inside the bar (outline, bevel, face, gloss)
        var btn = MalolosUI.Rect(panel, "ActionButton"); MalolosUI.PlaceC(btn, 432f, 46f, 420f, 66f);
        Shape(btn, "Outline", MalolosUI.Rounded, MalolosUI.Ink, 210f, 36f, 428f, 80f);
        var edge = Shape(btn, "Edge", MalolosUI.Rounded, MalolosUI.GreenDark, 210f, 37f, 420f, 70f);
        var face = Shape(btn, "Face", MalolosUI.Rounded, MalolosUI.Green, 210f, 33f, 420f, 64f);
        Shape(btn, "Gloss", MalolosUI.Rounded, new Color(1f, 1f, 1f, .22f), 210f, 18f, 404f, 24f);
        var cue = new FiestaCue
        {
            panel = panel,
            status = HudText(panel, status, 32f, Color.white, 112f, 46f, 190f, 60f),
            action = HudText(btn, action, 40f, Color.white, 210f, 33f, 396f, 60f),
            actionFace = face, actionEdge = edge,
            beat = btn.gameObject.AddComponent<PistaPopIn>()
        };
        cue.beat.delay = .1f;
        cue.Show(action, active);
        return cue;
    }

    static UnityEngine.UI.Image HudMeter(Transform parent, string name, float x, float y, float width, float height)
    {
        var track = Shape(parent, name, MalolosUI.Rounded, new Color32(9, 14, 30, 255), x, y, width, height);
        var fill = Shape(track.transform, "Fill", MalolosUI.Rounded, MalolosUI.Yellow, width * .5f, height * .5f, width - 6f, height - 6f);
        fill.rectTransform.anchorMin = fill.rectTransform.anchorMax = new Vector2(0f, .5f);
        fill.rectTransform.pivot = new Vector2(0f, .5f);
        fill.rectTransform.anchoredPosition = new Vector2(3f, 0f);
        var gloss = Shape(fill.transform, "Gloss", MalolosUI.Rounded, new Color(1f, 1f, 1f, .3f), 0f, 0f, 10f, 10f);
        var g = gloss.rectTransform; g.anchorMin = new Vector2(0f, .55f); g.anchorMax = Vector2.one; g.offsetMin = new Vector2(4f, 0f); g.offsetMax = new Vector2(-4f, -2f);
        return fill;
    }

    static void FillMeter(UnityEngine.UI.Image fill, float fraction)
    {
        float width = ((RectTransform)fill.transform.parent).rect.width - 6f;
        fill.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width * Mathf.Clamp01(fraction));
        // style guide: yellow while there is time, orange past half, red at the end (callers may still set red themselves)
        fill.color = fraction < .25f ? MalolosUI.Red : fraction < .5f ? MalolosUI.Orange : MalolosUI.Yellow;
    }

    static UnityEngine.UI.Image FiestaTimer(Ui ui, out TMP_Text seconds)
    {
        var panel = HudCard(ui.design, "ClimbTimer", 380f, SafeInset(ui, true) + 232f, 430f, 56f, new Color(HudPanel.r, HudPanel.g, HudPanel.b, .92f), HudPanelEdge);
        var meter = HudMeter(panel, "TimeRemaining", 160f, 28f, 290f, 22f);
        seconds = HudText(panel, "", 32f, Color.white, 366f, 28f, 100f, 44f);
        return meter;
    }

    /// <summary>A round notice: a white sticker card with a big outlined word. Cream (the old "miss" colour) becomes the style guide's Red.</summary>
    static RectTransform FiestaNotice(Ui ui, string title, string detail, Color color, float y)
    {
        bool hasDetail = !string.IsNullOrEmpty(detail);
        Color word = color == Cream ? MalolosUI.Red : color == Gold ? MalolosUI.Yellow : color;
        var panel = HudCard(ui.design, "RoundFeedback", 380f, y, hasDetail ? 430f : 300f, hasDetail ? 118f : 96f, Color.white, MalolosUI.Grey);
        float center = panel.rect.width * .5f;
        var t = HudText(panel, title, 58f, word, center, hasDetail ? 38f : 48f, panel.rect.width - 28f, 62f);
        if (color == Gold) YellowTitle(t);
        if (hasDetail) HudText(panel, detail, 25f, BodyInk, center, 88f, 390f, 34f, true);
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
        var notice = FiestaNotice(ui, title, detail, color, Mathf.Max(SafeInset(ui, true) + 270f, ui.h * .285f));
        yield return Hold(ui, seconds);
        Destroy(notice.gameObject);
    }

    static IEnumerator FiestaRecap(Ui ui, float seconds, string title, string detail, int coins, string fact = null, string source = null)
    {
        bool hasFact = fact != null;
        float height = hasFact ? 470f : 280f;
        var card = HudCard(ui.design, "GameResult", 380f, ui.h * .51f, 596f, height, Color.white, MalolosUI.Grey);
        // a sky title band across the top of the card
        Shape(card, "BandEdge", MalolosUI.Rounded, MalolosUI.SkyDark, 298f, 52f, 572f, 92f);
        Shape(card, "Band", MalolosUI.Rounded, MalolosUI.Sky, 298f, 48f, 572f, 84f);
        Shape(card, "BandGloss", MalolosUI.Rounded, new Color(1f, 1f, 1f, .2f), 298f, 26f, 556f, 34f);
        YellowTitle(HudText(card, title, 64f, Color.white, 298f, 48f, 548f, 72f));
        HudText(card, detail, 28f, BodyInk, 298f, 124f, 548f, 42f, true);
        // the reward: a yellow coin sticker
        var reward = MalolosUI.Rect(card, "Reward"); MalolosUI.PlaceC(reward, 298f, 200f, 320f, 68f);
        Shape(reward, "Outline", MalolosUI.Rounded, MalolosUI.Ink, 160f, 38f, 328f, 84f);
        Shape(reward, "Edge", MalolosUI.Rounded, MalolosUI.YellowDark, 160f, 39f, 320f, 74f);
        Shape(reward, "Face", MalolosUI.Rounded, MalolosUI.Yellow, 160f, 34f, 320f, 68f);
        Shape(reward, "Gloss", MalolosUI.Rounded, new Color(1f, 1f, 1f, .28f), 160f, 18f, 304f, 26f);
        Shape(reward, "CoinInk", Circle, MalolosUI.Ink, 44f, 34f, 50f, 50f);
        Shape(reward, "Coin", Circle, MalolosUI.YellowLight, 44f, 34f, 42f, 42f);
        Shape(reward, "CoinIn", Circle, MalolosUI.YellowDark, 44f, 34f, 24f, 24f);
        HudText(reward, $"+{coins} COINS", 42f, Color.white, 176f, 34f, 230f, 58f);
        reward.gameObject.AddComponent<PistaPopIn>().delay = .2f;
        card.gameObject.AddComponent<PistaPopIn>();
        if (!hasFact)
        {
            yield return Hold(ui, seconds);
            Destroy(card.gameObject);
            yield break;
        }

        Shape(card, "Divider", null, MalolosUI.Grey, 298f, 258f, 520f, 3f);
        HudText(card, "ALAM MO BA?", 34f, MalolosUI.Sky, 298f, 288f, 520f, 42f);
        var factLabel = HudText(card, fact, 26f, BodyInk, 298f, 346f, 520f, 78f, true);
        factLabel.textWrappingMode = TextWrappingModes.Normal;
        HudText(card, source, 18f, MalolosUI.GreyDark, 298f, 398f, 540f, 30f, true);
        var cont = MalolosUI.Rect(card, "Continue"); MalolosUI.PlaceC(cont, 298f, 440f, 300f, 46f);
        Shape(cont, "Outline", MalolosUI.Rounded, MalolosUI.Ink, 150f, 26f, 306f, 58f);
        Shape(cont, "Edge", MalolosUI.Rounded, MalolosUI.GreenDark, 150f, 27f, 300f, 50f);
        Shape(cont, "Face", MalolosUI.Rounded, MalolosUI.Green, 150f, 23f, 300f, 46f);
        HudText(cont, "TAP TO CONTINUE", 28f, Color.white, 150f, 23f, 280f, 40f);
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
        // 1 Dec (DON: "white arrow instead of a hand/finger"): a white arrow with an ink outline (the triangle sprite points down at 0 deg)
        Color w = Color.white;
        switch (kind)
        {
            case HintKind.Tap:       // points down at the spot to tap
                HintInked(hand, "Shaft", MalolosUI.Rounded, w, 5f, 5f - 92f, 26f, 76f, 0f, 10f);
                HintInked(hand, "Head", Tri, w, 5f, 5f - 34f, 70f, 54f, 0f, 10f);
                break;
            case HintKind.SwipeUp:   // points up and slides up
                HintInked(hand, "Shaft", MalolosUI.Rounded, w, 5f, 5f - 40f, 26f, 90f, 0f, 10f);
                HintInked(hand, "Head", Tri, w, 5f, 5f - 104f, 70f, 54f, 180f, 10f);
                break;
            default:                 // tilt: a double arrow, left and right
                HintInked(hand, "Shaft", MalolosUI.Rounded, w, 5f, 5f, 150f, 24f, 0f, 10f);
                HintInked(hand, "HeadL", Tri, w, 5f - 92f, 5f, 64f, 50f, -90f, 10f);
                HintInked(hand, "HeadR", Tri, w, 5f + 92f, 5f, 64f, 50f, 90f, 10f);
                break;
        }
        var h = root.gameObject.AddComponent<PistaHint>(); h.kind = kind; h.hand = hand; h.ripple = ripple;
    }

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
