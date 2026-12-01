using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// The shared look of the menu screens: a chunky, saturated mobile-game style (thick navy outlines, beveled
/// "sticker" buttons, outlined titles) with Malolos flavour - jeepney sign colours and the Philippine sun.
/// Screens are built in code from these helpers so they all stay in step.
/// Layout is in "design units": a screen is designed 760 wide and scaled to the canvas (see <see cref="DesignRoot"/>).
/// </summary>
public static class MalolosUI
{
    // ink + jeepney palette
    public static readonly Color Ink = new Color32(0x16, 0x21, 0x40, 0xFF);        // outlines, dark text
    public static readonly Color Sky = new Color32(0x2E, 0x8B, 0xEA, 0xFF);
    public static readonly Color SkyDark = new Color32(0x18, 0x5C, 0xB4, 0xFF);
    public static readonly Color Green = new Color32(0x4C, 0xC4, 0x3C, 0xFF);
    public static readonly Color GreenDark = new Color32(0x28, 0x8C, 0x28, 0xFF);
    public static readonly Color Yellow = new Color32(0xFF, 0xC4, 0x30, 0xFF);
    public static readonly Color YellowLight = new Color32(0xFF, 0xE8, 0x8C, 0xFF);
    public static readonly Color YellowDark = new Color32(0xD6, 0x84, 0x16, 0xFF);
    public static readonly Color Red = new Color32(0xE6, 0x39, 0x46, 0xFF);
    public static readonly Color RedDark = new Color32(0xA0, 0x1E, 0x2D, 0xFF);
    public static readonly Color Cream = new Color32(0xFF, 0xF4, 0xDC, 0xFF);
    public static readonly Color Glass = new Color(0.086f, 0.13f, 0.25f, 0.72f);   // translucent ink for pills
    public static readonly Color Slate = new Color32(0x3E, 0x44, 0x66, 0xFF);       // top bars
    public static readonly Color Orange = new Color32(0xFF, 0x96, 0x20, 0xFF);
    public static readonly Color OrangeDark = new Color32(0xC8, 0x62, 0x10, 0xFF);
    public static readonly Color Grey = new Color32(0xB8, 0xBE, 0xCC, 0xFF);
    public static readonly Color GreyDark = new Color32(0x84, 0x8B, 0x9E, 0xFF);
    public const float DesignWidth = 760f;

    static MalolosUIArt art;
    /// <summary>All menu sprites and fonts (Assets/MalolosRush/UI/Resources/MalolosUIArt.asset).</summary>
    public static MalolosUIArt Art => art != null ? art : art = Resources.Load<MalolosUIArt>("MalolosUIArt");
    public static TMP_FontAsset TitleFont => Art != null ? Art.titleFont : null;
    public static TMP_FontAsset BodyFont => Art != null ? Art.bodyFont : null;
    /// <summary>1 Dec 2026 (DON): the jeepney signboard accent font - Jeepney Brush (Freeware, Non-Commercial; see UI/Fonts/JeepneyBrush_LICENSE.txt).
    /// Only for street flavour: jeepney route boards, the Karatig Jeepney Rush event, road-event shouts. Never for menus, HUD numbers or body text.</summary>
    public static TMP_FontAsset SignFont => signFont != null ? signFont : signFont = Resources.Load<TMP_FontAsset>("Fonts/JeepneyBrush SDF");
    static TMP_FontAsset signFont;
    /// <summary>Switches a label's font (Title by default) and re-applies the ink outline for the new font's material.</summary>
    public static void UseFont(TMP_Text t, TMP_FontAsset font, float outline = .26f, float shadow = .8f)
    {
        if (t == null) return;
        if (font == null) font = TitleFont;
        if (t.font == font) return;
        t.font = font;
        Outlined(t, outline, shadow);
    }

    // ---------------------------------------------------------------- generated sprites

    static Sprite rounded;

    /// <summary>White rounded rectangle, 9-sliced (Unity 6 no longer ships the old built-in UI sprite).</summary>
    public static Sprite Rounded
    {
        get
        {
            if (rounded != null) return rounded;
            const int size = 64, r = 20;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float cx = Mathf.Clamp(x + .5f, r, size - r), cy = Mathf.Clamp(y + .5f, r, size - r);
                    float d = Vector2.Distance(new Vector2(x + .5f, y + .5f), new Vector2(cx, cy));
                    px[y * size + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(r - d + .5f) * 255f));
                }
            tex.SetPixels32(px);
            tex.Apply();
            rounded = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(.5f, .5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(r, r, r, r));
            return rounded;
        }
    }

    // ---------------------------------------------------------------- layout

    /// <summary>A full-size child whose "design" area is 760 wide and as tall as the screen allows,
    /// scaled to the real width. Children are placed in design units.</summary>
    public static RectTransform DesignRoot(RectTransform parent, string name, out float designHeight, float minHeight = MinDesignHeight)
    {
        var holder = Rect(parent, name);
        Stretch(holder);
        Canvas.ForceUpdateCanvases();
        float w = parent.rect.width, h = parent.rect.height;
        if (w < 1f) { w = 376f; h = 559f; }
        float scale = w / DesignWidth;
        // Short or wide screens (tablets, 16:10): fit the height instead and centre the 760 column,
        // so cards never crowd together. Phones 16:9 and taller keep width-fit.
        if (h / scale < minHeight) scale = h / minHeight;
        designHeight = h / scale;
        var design = Rect(holder, "Design");
        design.anchorMin = design.anchorMax = design.pivot = new Vector2(.5f, .5f);
        design.sizeDelta = new Vector2(DesignWidth, designHeight);
        design.localScale = Vector3.one * scale;
        return design;
    }

    /// <summary>Shortest design height before the layout switches from width-fit to height-fit.</summary>
    public const float MinDesignHeight = 1280f;

    /// <summary>Extra design units visible left and right of the 760 column (0 on phones).
    /// Full-bleed backgrounds and bars add this so they still reach the screen edges.</summary>
    public static float Bleed(RectTransform design)
    {
        var holder = design.parent as RectTransform;
        if (holder == null || design.localScale.x <= 0f) return 0f;
        return Mathf.Max(0f, (holder.rect.width / design.localScale.x - DesignWidth) * .5f);
    }

    public static RectTransform Rect(Transform parent, string name)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    public static RectTransform Stretch(RectTransform rt, float inset = 0f)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(inset, inset); rt.offsetMax = new Vector2(-inset, -inset);
        return rt;
    }

    /// <summary>Places a rect by its centre, measured from the parent's top-left (y downwards), in design units.</summary>
    public static RectTransform PlaceC(RectTransform rt, float cx, float cy, float w, float h)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(.5f, .5f);
        rt.anchoredPosition = new Vector2(cx, -cy);
        rt.sizeDelta = new Vector2(w, h);
        return rt;
    }

    // ---------------------------------------------------------------- pieces

    public static Image Img(Transform parent, string name, Sprite sprite, Color color, bool raycast = false)
    {
        var rt = Rect(parent, name);
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = sprite;
        img.color = color;
        img.raycastTarget = raycast;
        if (sprite == Rounded) { img.type = Image.Type.Sliced; img.pixelsPerUnitMultiplier = .6f; }
        else img.preserveAspect = true;
        return img;
    }

    public static TMP_Text Text(Transform parent, string text, float size, TMP_FontAsset font, Color color,
                                TextAlignmentOptions align = TextAlignmentOptions.Center)
    {
        var rt = Rect(parent, "Text");
        var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        t.text = text; t.fontSize = size; t.color = color; t.alignment = align;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.overflowMode = TextOverflowModes.Overflow;
        t.raycastTarget = false;
        if (font != null) t.font = font;
        return t;
    }

    /// <summary>Thick ink outline plus a hard drop shadow - the "sticker" title look.</summary>
    public static TMP_Text Outlined(TMP_Text t, float outline = .26f, float shadow = 1f)
    {
        t.outlineColor = Ink;
        t.outlineWidth = outline;
        var m = t.fontMaterial;                                   // per-text instance
        if (shadow > 0f)
        {
            m.EnableKeyword("UNDERLAY_ON");
            m.SetColor("_UnderlayColor", new Color(Ink.r, Ink.g, Ink.b, .85f));
            m.SetFloat("_UnderlayOffsetX", 0f);
            m.SetFloat("_UnderlayOffsetY", -Mathf.Clamp(shadow, 0f, 1.5f) * .5f);   // keep inside the SDF padding
            m.SetFloat("_UnderlayDilate", Mathf.Min(outline, .3f));
            m.SetFloat("_UnderlaySoftness", 0f);
        }
        t.UpdateMeshPadding();                                    // grow the glyph quads for outline + shadow (else they clip into boxes)
        t.SetVerticesDirty();
        return t;
    }

    public static TMP_Text Gradient(TMP_Text t, Color top, Color bottom)
    {
        t.color = Color.white;
        t.enableVertexGradient = true;
        t.colorGradient = new VertexGradient(top, top, bottom, bottom);
        return t;
    }

    /// <summary>
    /// A beveled sticker button: ink outline, darker bottom edge, face, glossy top. Returns the root (clickable);
    /// put icons and labels in <paramref name="face"/>. The root's rect is the face; the edge hangs below it.
    /// </summary>
    public static RectTransform Chunky(Transform parent, string name, Color faceColor, Color edgeColor, out RectTransform face,
                                       float edge = 9f, float outline = 5f, Action onClick = null, bool drips = true)
    {
        var root = Rect(parent, name);
        var hit = root.gameObject.AddComponent<Image>();
        hit.color = new Color(0, 0, 0, 0);                           // invisible hit area
        Off(Img(root, "Shadow", Rounded, new Color(Ink.r, Ink.g, Ink.b, .35f)).rectTransform, -outline, -outline - edge - 8f, outline, outline - 8f);
        Off(Img(root, "Outline", Rounded, Ink).rectTransform, -outline, -outline - edge, outline, outline);
        Off(Img(root, "Edge", Rounded, edgeColor).rectTransform, 0f, -edge, 0f, 0f);
        face = Stretch(Img(root, "Face", Rounded, faceColor).rectTransform);
        var gloss = Img(face, "Gloss", Rounded, new Color(1f, 1f, 1f, .22f)).rectTransform;
        gloss.anchorMin = new Vector2(0f, .52f); gloss.anchorMax = Vector2.one;
        gloss.offsetMin = new Vector2(7f, 0f); gloss.offsetMax = new Vector2(-7f, -6f);
        if (drips) Drips(root, Ink, -outline - edge + 4f, name.GetHashCode(), .8f);
        if (onClick != null)
        {
            var b = root.gameObject.AddComponent<Button>();
            b.transition = Selectable.Transition.None;
            b.targetGraphic = hit;
            b.onClick.AddListener(() => { AudioManager.Play(UIClickSound.ForAction(name)); onClick(); });
            root.gameObject.AddComponent<PressPop>();        }
        return root;
    }

    /// <summary>Paint drips hanging under a surface - the signature of the reference style (jeepney paint here).
    /// <paramref name="y"/> is measured from the bottom edge of <paramref name="target"/>.</summary>
    public static void Drips(RectTransform target, Color color, float y, int seed, float scale = 1f)
    {
        var rng = new System.Random(seed);
        int count = 1 + rng.Next(2);
        float[] slots = { .14f, .32f, .58f, .82f };
        int start = rng.Next(2);
        for (int i = 0; i < count; i++)
        {
            float ax = slots[(start + i * 2) % slots.Length] + (float)(rng.NextDouble() - .5) * .08f;
            float len = (10f + (float)rng.NextDouble() * 16f) * scale, w = 13f * scale;
            var d = Img(target, "Drip", Rounded, color).rectTransform;
            d.GetComponent<Image>().pixelsPerUnitMultiplier = 20f / (w * .5f);
            d.anchorMin = d.anchorMax = new Vector2(ax, 0f); d.pivot = new Vector2(.5f, 1f);
            d.sizeDelta = new Vector2(w, len + 8f); d.anchoredPosition = new Vector2(0f, y + 4f);
            var blob = Img(target, "DripEnd", Rounded, color).rectTransform;                       // round bead at the end
            blob.GetComponent<Image>().pixelsPerUnitMultiplier = 20f / (w * .7f);
            blob.anchorMin = blob.anchorMax = new Vector2(ax, 0f); blob.pivot = new Vector2(.5f, .5f);
            blob.sizeDelta = new Vector2(w * 1.35f, w * 1.35f); blob.anchoredPosition = new Vector2(0f, y - len);
        }
    }

    /// <summary>White card with ink outline and a small bottom edge (not clickable unless onClick is given).</summary>
    public static RectTransform Card(Transform parent, string name, Color face, out RectTransform content, Action onClick = null)
        => Chunky(parent, name, face, Color.Lerp(face, Ink, .3f), out content, 7f, 5f, onClick, false);

    /// <summary>Dark track with a coloured fill and an outlined caption.</summary>
    public static TMP_Text Progress(Transform parent, string name, float fraction, string caption, Color fill)
    {
        var track = Img(parent, name, Rounded, Ink).rectTransform;
        var f = Img(track, "Fill", Rounded, fill).rectTransform;
        f.anchorMin = Vector2.zero; f.anchorMax = new Vector2(Mathf.Clamp01(fraction), 1f);
        f.offsetMin = new Vector2(6f, 6f); f.offsetMax = new Vector2(fraction > .001f ? -0f : 0f, -6f);
        f.gameObject.SetActive(fraction > .001f);
        var gl = Img(f, "Gloss", Rounded, new Color(1f, 1f, 1f, .25f)).rectTransform;
        gl.anchorMin = new Vector2(0f, .55f); gl.anchorMax = Vector2.one; gl.offsetMin = new Vector2(6f, 0f); gl.offsetMax = new Vector2(-6f, -3f);
        var t = Text(track, caption, 40, TitleFont, Color.white);
        Outlined(t, .26f, .8f);
        Stretch(t.rectTransform);
        return t;
    }

    /// <summary>Chunky slider: dark track, orange fill, white knob. Value 0..1.</summary>
    public static Slider SliderBar(Transform parent, string name, float value, Action<float> onChange)
    {
        var root = Rect(parent, name);
        var hit = root.gameObject.AddComponent<UnityEngine.UI.Image>();
        hit.color = Color.clear; hit.raycastTarget = true;
        var track = Stretch(Img(root, "Track", Rounded, Ink).rectTransform);
        track.offsetMin = new Vector2(0f, 14f); track.offsetMax = new Vector2(0f, -14f);
        var fillArea = Stretch(Rect(root, "FillArea")); fillArea.offsetMin = new Vector2(8f, 20f); fillArea.offsetMax = new Vector2(-8f, -20f);
        var fill = Img(fillArea, "Fill", Rounded, Orange).rectTransform; fill.sizeDelta = Vector2.zero;
        var handleArea = Stretch(Rect(root, "HandleArea")); handleArea.offsetMin = new Vector2(26f, 0f); handleArea.offsetMax = new Vector2(-26f, 0f);
        var handle = Img(handleArea, "Knob", Rounded, Ink, true).rectTransform; handle.sizeDelta = new Vector2(58f, 0f);
        handle.GetComponent<Image>().pixelsPerUnitMultiplier = .7f;
        var knobFace = Img(handle, "Face", Rounded, Color.white).rectTransform; Stretch(knobFace, 5f);
        knobFace.GetComponent<Image>().pixelsPerUnitMultiplier = .9f;
        var s = root.gameObject.AddComponent<Slider>();
        s.fillRect = fill; s.handleRect = handle; s.targetGraphic = handle.GetComponent<Image>();
        s.direction = Slider.Direction.LeftToRight; s.minValue = 0f; s.maxValue = 1f;
        s.transition = Selectable.Transition.None;
        s.SetValueWithoutNotify(value);
        s.onValueChanged.AddListener(v => onChange?.Invoke(v));
        return s;
    }

    /// <summary>Text on a parent, stretched to fill it.</summary>
    public static TMP_Text Fill(TMP_Text t, float l = 0f, float r = 0f)
    {
        var rt = Stretch(t.rectTransform); rt.offsetMin = new Vector2(l, 0f); rt.offsetMax = new Vector2(-r, 0f);
        return t;
    }

    static void Off(RectTransform rt, float l, float b, float r, float t)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(l, b); rt.offsetMax = new Vector2(r, t);
    }

    /// <summary>Makes any image clickable with the press "pop".</summary>
    public static Button Clickable(Graphic g, Action onClick)
    {
        g.raycastTarget = true;
        var b = g.gameObject.AddComponent<Button>();
        b.transition = Selectable.Transition.None;
        b.targetGraphic = g;
        b.onClick.AddListener(() => { AudioManager.Play(UIClickSound.ForAction(g.gameObject.name)); onClick(); });
        g.gameObject.AddComponent<PressPop>();
        return b;
    }
}

/// <summary>Squash on press, springy release - the tactile feel of the reference games.</summary>
public class PressPop : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
{
    float target = 1f, current = 1f, velocity;
    Vector3 baseScale = Vector3.one;
    bool pressed;

    void Awake() => baseScale = transform.localScale;
    public void OnPointerDown(PointerEventData e) { pressed = true; target = .9f; }
    public void OnPointerUp(PointerEventData e) { if (pressed) { pressed = false; target = 1f; velocity = 4f; } }
    public void OnPointerExit(PointerEventData e) { if (pressed) { pressed = false; target = 1f; } }

    void Update()
    {
        float dt = Mathf.Min(Time.unscaledDeltaTime, .05f);
        velocity += (target - current) * 380f * dt;                    // spring
        velocity *= Mathf.Exp(-16f * dt);                              // damping
        current += velocity * dt;
        transform.localScale = baseScale * current;
    }
}
