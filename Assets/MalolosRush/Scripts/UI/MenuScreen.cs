using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Base for the full-screen menu pages (Shop, Relics, Settings, How to Play): a sky backdrop with the Philippine
/// sun's rays, a slate top bar with paint drips and the coin pill, a big outlined title, a content area and a dark
/// halftone bottom bar and a shared top-left blue Back button. Subclasses fill <see cref="Content"/>.
/// Built on top of whatever canvas it is given; closing destroys it and calls <see cref="OnClosed"/>.
/// The device Back button closes it too.
/// </summary>
public abstract class MenuScreen : MonoBehaviour
{
    protected RectTransform Design, Content;
    protected float H, Top, Bottom;
    protected TMP_Text CoinsText;
    public Action OnClosed;
    float shown;
    RectTransform animated;
    Vector2 animatedBase;
    CanvasGroup animatedGroup;

    protected static MalolosUIArt Art => MalolosUI.Art;
    protected static TMP_FontAsset TitleFont => MalolosUI.TitleFont;
    protected static TMP_FontAsset BodyFont => MalolosUI.BodyFont;

    /// <summary>Opens a screen on the canvas. <paramref name="configure"/> runs before it builds (pass data in there).</summary>
    public static T Open<T>(Canvas canvas, Action<T> configure = null, Action onClosed = null) where T : MenuScreen
    {
        var go = new GameObject(typeof(T).Name, typeof(RectTransform));
        go.transform.SetParent(canvas.rootCanvas.transform, false);
        MalolosUI.Stretch((RectTransform)go.transform);
        go.transform.SetAsLastSibling();
        var s = go.AddComponent<T>();
        s.OnClosed = onClosed;
        configure?.Invoke(s);
        s.BuildFrame();
        return s;
    }

    /// <summary>Height of <see cref="Content"/> in design units (its width is 700).</summary>
    protected float ContentH;

    protected abstract string Title { get; }
    protected virtual string Subtitle => null;
    // Opt-in compact chrome for the ME dressing room; other screens keep their existing frame.
    protected virtual bool CompactFrame => false;
    protected virtual bool HangingSignHeader => false;
    protected virtual bool ShowCoins => true;
    protected virtual bool FullHeightContent => false;
    protected virtual bool BackToProfile => false;
    /// <summary>Shortest design height before the 760 column is fitted to the height instead, with space at the sides.</summary>
    protected virtual float MinDesignH => MalolosUI.MinDesignHeight;
    protected abstract void BuildContent();

    void BuildFrame()
    {
        Design = MalolosUI.DesignRoot((RectTransform)transform, "Screen", out H, MinDesignH);
        Top = Screen.height > 0 ? (Screen.height - Screen.safeArea.yMax) / Screen.height * H : 0f;
        Bottom = Screen.height > 0 ? Screen.safeArea.yMin / Screen.height * H : 0f;

        // backdrop (blocks clicks to the home screen behind)
        var bg = MalolosUI.Img(Design, "Backdrop", Art.backdrop, Color.white, true);
        bg.preserveAspect = false;
        var bgr = bg.rectTransform; bgr.anchorMin = Vector2.zero; bgr.anchorMax = Vector2.one;
        float bleed = MalolosUI.Bleed(Design);
        bgr.offsetMin = new Vector2(-40f - bleed, -40f); bgr.offsetMax = new Vector2(40f + bleed, 40f);

        // top bar
        float barH = Top + (CompactFrame && ShowCoins ? 94f : 108f);
        var bar = MalolosUI.Img(Design, "TopBar", null, MalolosUI.Slate).rectTransform;
        bar.anchorMin = new Vector2(0f, 1f); bar.anchorMax = Vector2.one; bar.pivot = new Vector2(.5f, 1f);
        bar.offsetMin = new Vector2(-30f - bleed, -barH); bar.offsetMax = new Vector2(30f + bleed, 0f);
        var lip = MalolosUI.Img(bar, "Lip", null, MalolosUI.Ink).rectTransform;
        lip.anchorMin = Vector2.zero; lip.anchorMax = new Vector2(1f, 0f); lip.pivot = new Vector2(.5f, 1f); lip.sizeDelta = new Vector2(0f, 8f);
        MalolosUI.Drips(bar, MalolosUI.Slate, -6f, 11, 1.3f);
        MalolosUI.Drips(bar, MalolosUI.Slate, -6f, 37, 1.1f);
        if (ShowCoins) CoinsText = CoinPill(Design, 465f, Top + 54f);

        // title
        if (HangingSignHeader) BuildSign(barH);
        var title = MalolosUI.Text(Design, Title, CompactFrame ? 58 : 96, TitleFont, Color.white);
        MalolosUI.Outlined(MalolosUI.Gradient(title, Color.white, new Color(.85f, .93f, 1f)), .3f, 1.4f);
        if (HangingSignHeader) title.gameObject.SetActive(false);
        else if (CompactFrame)
        {
            MalolosUI.PlaceC(title.rectTransform, ShowCoins ? 283f : 380f, Top + 54f, ShowCoins ? 324f : 400f, 78f);
            title.enableAutoSizing = true; title.fontSizeMin = 36; title.fontSizeMax = 58;
        }
        else MalolosUI.PlaceC(title.rectTransform, 380f, Top + 190f, 720f, 110f);
        float contentTop = Top + (HangingSignHeader ? 330f : CompactFrame ? (ShowCoins ? 124f : 132f) : 250f);
        if (!string.IsNullOrEmpty(Subtitle) && !HangingSignHeader)
        {
            var sub = MalolosUI.Text(Design, Subtitle, 28, BodyFont, Color.white);
            MalolosUI.Outlined(sub, .18f, 0f);
            MalolosUI.PlaceC(sub.rectTransform, 380f, Top + 258f, 700f, 40f);
            contentTop += 36f;
        }

        // Decorative bottom bar. Page navigation is always at the top left.
        float bottomH = Bottom + (CompactFrame ? 70f : 120f);
        var bb = MalolosUI.Img(Design, "BottomBar", null, MalolosUI.Ink).rectTransform;
        bb.anchorMin = Vector2.zero; bb.anchorMax = new Vector2(1f, 0f); bb.pivot = new Vector2(.5f, 0f);
        bb.offsetMin = new Vector2(-30f - bleed, -30f); bb.offsetMax = new Vector2(30f + bleed, bottomH);
        var dots = MalolosUI.Img(bb, "Halftone", Art.halftone, new Color(1f, 1f, 1f, .08f));
        dots.type = Image.Type.Tiled; dots.preserveAspect = false; MalolosUI.Stretch(dots.rectTransform);
        var stripe = MalolosUI.Img(bb, "Stripe", null, MalolosUI.Sky).rectTransform;
        stripe.anchorMin = new Vector2(0f, 1f); stripe.anchorMax = Vector2.one; stripe.pivot = new Vector2(.5f, 1f); stripe.sizeDelta = new Vector2(0f, 8f);
        if (FullHeightContent) bb.gameObject.SetActive(false);

        var back = MenuNavigation.Back(Design, Top, Close);

        Content = MalolosUI.Rect(Design, "Content");
        Content.anchorMin = Vector2.zero; Content.anchorMax = Vector2.one;
        float closeGap = CompactFrame ? 80f : 120f;
        float contentBottom = FullHeightContent ? Bottom + 24f : bottomH + closeGap;
        Content.offsetMin = new Vector2(30f, contentBottom); Content.offsetMax = new Vector2(-30f, -contentTop);
        ContentH = H - contentTop - contentBottom;
        Content.SetSiblingIndex(back.GetSiblingIndex());          // under the navigation button
        animated = Content;
        animatedBase = Content.anchoredPosition;
        animatedGroup = Content.gameObject.AddComponent<CanvasGroup>();
        animatedGroup.alpha = .6f;   // start where the fade starts, so there is no 1 -> .6 -> 1 flicker

        BuildContent();
        RefreshCoins();
        builtRelics = RelicWallet.Balance; builtCoins = SkinShop.GetCoins();
    }

    // 12 Nov (DON): a screen left underneath another (e.g. the Ledger under the Museum) kept showing the old Keys/coins until it
    // was reopened from the main menu. Screens that opt in rebuild once when they are back on top and a balance changed.
    protected virtual bool RebuildOnReturn => false;
    int builtRelics, builtCoins;
    bool wasTopmost = true;
    void RebuildIfBalancesChanged()
    {
        bool top = IsTopmost();
        bool returned = top && !wasTopmost;
        wasTopmost = top;
        if (!returned) return;
        if (RelicWallet.Balance == builtRelics && SkinShop.GetCoins() == builtCoins) return;
        if (!RebuildOnReturn) { RefreshCoins(); builtCoins = SkinShop.GetCoins(); return; }
        if (Design != null) Destroy(Design.gameObject);
        BuildFrame();
        animatedGroup.alpha = 1f; animated = null;   // no fade on a silent refresh
    }

    /// <summary>Dark-blue sign hanging from the top bar on two straps, with rivets, the title and a gold subtitle.</summary>
    void BuildSign(float barH)
    {
        float cy = Top + 226f, w = 620f, h = 150f;
        foreach (float sx in new[] { -1f, 1f })
        {
            var edge = MalolosUI.Img(Design, "StrapEdge", MalolosUI.Rounded, MalolosUI.Ink).rectTransform;
            MalolosUI.PlaceC(edge, 380f + sx * 230f, (barH + cy - h / 2f) / 2f + 4f, 26f, cy - h / 2f - barH + 24f);
            MalolosUI.Stretch(MalolosUI.Img(edge, "Strap", MalolosUI.Rounded, new Color(.36f, .45f, .6f)).rectTransform, 4f);
        }
        var shadow = MalolosUI.Img(Design, "SignShadow", MalolosUI.Rounded, new Color(0f, 0f, .1f, .35f)).rectTransform;
        MalolosUI.PlaceC(shadow, 380f, cy + 12f, w, h);
        var sign = MalolosUI.Chunky(Design, "HangingSign", new Color(.15f, .3f, .52f), new Color(.07f, .14f, .3f), out var face, 8f, 5f, null, false);
        MalolosUI.PlaceC(sign, 380f, cy, w, h);
        foreach (float sx in new[] { 0f, 1f })
        {
            var rivet = MalolosUI.Img(face, "Rivet", MalolosUI.Rounded, new Color(.75f, .8f, .88f)).rectTransform;
            rivet.anchorMin = rivet.anchorMax = new Vector2(sx, 1f); rivet.sizeDelta = new Vector2(18f, 18f);
            rivet.anchoredPosition = new Vector2(sx < .5f ? 22f : -22f, -22f);
        }
        var t = MalolosUI.Text(face, Title, 84, TitleFont, Color.white);
        MalolosUI.Outlined(t, .25f, 1.2f);
        MalolosUI.PlaceC(t.rectTransform, w / 2f - 8f, 62f, w - 60f, 90f);
        t.enableAutoSizing = true; t.fontSizeMin = 44; t.fontSizeMax = 84;
        if (!string.IsNullOrEmpty(Subtitle))
        {
            var s = MalolosUI.Text(face, Subtitle, 26, BodyFont, MalolosUI.Yellow);
            MalolosUI.PlaceC(s.rectTransform, w / 2f - 8f, 116f, w - 60f, 32f);
        }
    }

    /// <summary>Coin pill like the home screen's (icon, amount, green plus that opens the shop).</summary>
    protected TMP_Text CoinPill(Transform parent, float x, float y)
    {
        float w = 260f;
        var pill = MalolosUI.Img(parent, "Coins", MalolosUI.Rounded, MalolosUI.Glass).rectTransform;
        MalolosUI.PlaceC(pill, x + w / 2f, y, w, 62f);
        var ic = MalolosUI.Img(pill, "Icon", Art.coin, Color.white).rectTransform;
        MalolosUI.PlaceC(ic, 14f, 31f, 88f, 88f);
        var t = MalolosUI.Text(pill, "0", 44, TitleFont, MalolosUI.Yellow, TextAlignmentOptions.Left);
        MalolosUI.Outlined(t, .22f, .8f);
        MalolosUI.Fill(t, 64f, 14f);
        return t;
    }

    protected void RefreshCoins()
    {
        if (CoinsText != null) CoinsText.text = SkinShop.GetCoins().ToString("N0");
    }

    /// <summary>False while a page, card or popup opened after this one is still showing, so Escape/Back only
    /// ever closes the top layer (a popup on a page must not also close the page, or jump to the menu behind it).</summary>
    protected bool IsTopmost()
    {
        if (AccountGate.IsOpen) return false;   // the name/account popup lives on its own canvas, so it is not a sibling
        var parent = transform.parent;
        if (parent == null) return true;
        for (int i = transform.GetSiblingIndex() + 1; i < parent.childCount; i++)
        {
            var sibling = parent.GetChild(i);
            if (!sibling.gameObject.activeInHierarchy) continue;
            foreach (var b in sibling.GetComponents<MonoBehaviour>())
            {
                if (b == null) continue;
                string n = b.GetType().Name;
                if (b is MenuScreen || b is HeritageReelPlayer || n.EndsWith("Popup") || n.EndsWith("Card") || n.EndsWith("Screen") || n == "LeaderboardUI") return false;
            }
        }
        return true;
    }

    public void Close()
    {
        OnClosed?.Invoke();
        if (Application.isPlaying) Destroy(gameObject); else DestroyImmediate(gameObject);
    }

    protected virtual void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape) && IsTopmost()) { Close(); return; }
        RebuildIfBalancesChanged();
        // content slides up into place
        shown += Mathf.Min(Time.unscaledDeltaTime, .05f);
        if (animated != null)
        {
            // 28 Oct: DON found the old 80-unit slide-up (plus fade from 0) felt like a shake/fps drop, especially when going
            // back. Now a short, gentle fade only: no movement, and it never starts from an empty screen.
            float k = Mathf.Clamp01(shown / .18f);
            float e = k * k * (3f - 2f * k);
            animated.anchoredPosition = animatedBase;
            animatedGroup.alpha = Mathf.Lerp(.6f, 1f, e);
            if (k >= 1f) animated = null;
        }
    }

    // ---------------------------------------------------------------- shared pieces for subclasses

    /// <summary>Two (or more) tabs in a blue bar, like the reference's Characters / Boards.</summary>
    protected Button[] Tabs(Transform parent, float y, string[] labels, int active, Action<int> onPick)
    {
        var buttons = new Button[labels.Length];
        float w = 700f / labels.Length;
        for (int i = 0; i < labels.Length; i++)
        {
            int idx = i;
            bool on = i == active;
            var tab = MalolosUI.Chunky(parent, "Tab" + i, on ? MalolosUI.Sky : MalolosUI.SkyDark, on ? MalolosUI.SkyDark : MalolosUI.Ink,
                                       out var face, 8f, 5f, () => onPick(idx));
            MalolosUI.PlaceC(tab, 350f - 350f + w * (i + .5f), y, w - 10f, 76f);
            var t = MalolosUI.Text(face, labels[i], on ? 44 : 40, TitleFont, on ? Color.white : new Color(.75f, .85f, 1f));
            MalolosUI.Outlined(t, .24f, on ? .8f : 0f);
            MalolosUI.Fill(t);
            buttons[i] = tab.GetComponent<Button>();
        }
        return buttons;
    }

    /// <summary>A vertical scroll area placed at <paramref name="y"/> in Content; returns the scrolling rect
    /// (700 wide, place children from its top-left) - set its height with <see cref="SetScrollHeight"/>.</summary>
    protected RectTransform ScrollArea(Transform parent, float y, float height)
    {
        var view = MalolosUI.Rect(parent, "Scroll");
        MalolosUI.PlaceC(view, 350f, y + height / 2f, 760f, height);
        view.gameObject.AddComponent<RectMask2D>().padding = new Vector4(0f, -4f, 0f, -4f);
        var hit = view.gameObject.AddComponent<Image>(); hit.color = new Color(0, 0, 0, 0);
        var content = MalolosUI.Rect(view, "Items");
        content.anchorMin = new Vector2(0f, 1f); content.anchorMax = new Vector2(1f, 1f); content.pivot = new Vector2(.5f, 1f);
        content.offsetMin = new Vector2(30f, 0f); content.offsetMax = new Vector2(-30f, 0f);
        var sr = view.gameObject.AddComponent<ScrollRect>();
        sr.horizontal = false; sr.viewport = view; sr.content = content;
        sr.movementType = ScrollRect.MovementType.Clamped; sr.scrollSensitivity = 30f;
        return content;
    }

    protected static void SetScrollHeight(RectTransform items, float h)
    {
        items.sizeDelta = new Vector2(items.sizeDelta.x, h);
        var scroll = items.parent.GetComponent<ScrollRect>();
        if (scroll != null)
        {
            bool overflow = h > scroll.viewport.rect.height + 1;
            scroll.vertical = overflow;
            scroll.inertia = overflow;
            if (!overflow) { scroll.StopMovement(); scroll.verticalNormalizedPosition = 1; }
        }
    }

    protected static void ClearChildren(Transform t)
    {
        for (int i = t.childCount - 1; i >= 0; i--)
        {
            var child = t.GetChild(i).gameObject;
            if (Application.isPlaying) Destroy(child); else DestroyImmediate(child);
        }
    }

    /// <summary>Wrapped body text inside a rect.</summary>
    protected static TMP_Text Body(Transform parent, string text, float size, Color color, TextAlignmentOptions align = TextAlignmentOptions.TopLeft)
    {
        var t = MalolosUI.Text(parent, text, size, BodyFont, color, align);
        t.textWrappingMode = TextWrappingModes.Normal;
        return t;
    }
}
