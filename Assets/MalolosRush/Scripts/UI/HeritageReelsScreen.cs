using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Heritage Museum shelf: tabs, one feature card and a scrolling collection. Reels play only from here and from a landmark's
/// Album card; watching saves nothing and costs nothing. Layout follows DON's 941 x 1672 mockup in 760-wide design units (mockup px x .8077):
/// everything down to the top of the collection panel is pinned, only the panel gets longer on tall phones, tablets keep the same column.</summary>
public sealed class HeritageReelsScreen : MenuScreen
{
    protected override string Title => "HERITAGE MUSEUM";
    protected override bool CompactFrame => true;
    protected override bool ShowCoins => false;   // the mockup's pill is built with the header below
#if UNITY_EDITOR
    /// <summary>Layout captures only: safe-area fractions (top, bottom) to use instead of the Editor's own screen.</summary>
    public static Vector2? PreviewSafe;
#endif
    protected override float MinDesignH
    {
        get
        {
            float top = Screen.height > 0 ? (Screen.height - Screen.safeArea.yMax) / Screen.height : 0f;
            float bottom = Screen.height > 0 ? Screen.safeArea.yMin / Screen.height : 0f;
#if UNITY_EDITOR
            if (PreviewSafe.HasValue) { top = PreviewSafe.Value.x; bottom = PreviewSafe.Value.y; }
#endif
            return MockupH / Mathf.Max(.5f, 1f - top - bottom);
        }
    }

    enum Tab { All, Landmarks, Culture, Outfits }
    static readonly string[] TabNames = { "All", "Landmarks", "Culture", "Outfits" };
    static readonly string[] TabIcons = { null, "Chrome/Icon_Landmarks_Temple", "Chrome/Icon_Culture_Fan", "Chrome/Icon_Outfits_Hanger" };
    static readonly float[] TabX = { 127, 292, 468, 633 }, TabW = { 125, 176, 153, 148 };

    public string StartSelected;
    HeritageMuseumCatalog catalog;
    Tab tab = Tab.All;
    string selectedId = "barasoain_church";
    RectTransform page, listContent, scrollThumb;
    float listScrollY;
    HeritageReelPlayer active;
    ScrollRect listScroll;
    RectTransform popCard;
    float popAge = 1;
    bool popOnDraw;
    const float FlingSpeed = 120;

    const float MockupH = 1351, TabsY = 236, TabsH = 60;
    const float CardX = 380.5f, CardY = 412, CardW = 693, CardH = 274;
    const float ArtX = 220, ArtY = 411.5f, ArtW = 335, ArtH = 238;
    const float TextX = 556, TextW = 300;
    const float PanelTop = 557, PanelW = 700, PanelHeadH = 58, BottomGap = 27;
    const float ViewW = 690, ViewLeft = 35;
    const float TileW = 218, TileH = 216, TileStepX = 227, TileStepY = 226;
    const float WideW = 655, WideH = 133, WideStep = 141;

    static readonly Color Navy = new Color32(1, 38, 106, 255);
    static readonly Color BarBlue = new Color32(0, 47, 134, 255);
    static readonly Color Rim = new Color32(15, 111, 249, 255);
    static readonly Color TileRim = new Color32(127, 216, 245, 255);
    static readonly Color Gold = new Color32(255, 204, 51, 255);
    static readonly Color Ice = new Color32(222, 236, 255, 255);
    static readonly Color Dimmed = new Color(.42f, .5f, .68f, 1);   // DON 1 Nov: locked items stay visible, just dimmed

    float TopEdge => Top;
    // Outfit chest cards are about 3:1 and must keep their chest details, so their rows are taller.
    float RowH => tab == Tab.Outfits ? 220 : WideH;
    float RowStep => RowH + (WideStep - WideH);

    protected override void BuildContent()
    {
        catalog = HeritageMuseumCatalog.Load();
        OpenOn(StartSelected);
        ConfigureChrome();
        Draw();
    }

    /// <summary>Ledger link: selects the card, on a tab that shows it (some landmarks are not on the All tab).</summary>
    void OpenOn(string id)
    {
        if (catalog == null || string.IsNullOrEmpty(id)) return;
        foreach (var e in catalog.entries)
        {
            if (e == null || e.id != id) continue;
            selectedId = id;
            // From the Ledger, open the card's own category tab (Outfits for a gown) when it has art there; else the old rule.
            if (!string.IsNullOrEmpty(e.wideArt) || (!e.moreShelf && string.IsNullOrEmpty(e.gridArt))) tab = (Tab)((int)e.category + 1);
            return;
        }
    }

    void ConfigureChrome()
    {
        // The full-screen plaza replaces the shared frame; only the shared Back button stays.
        Design.Find("TopBar").gameObject.SetActive(false);
        Design.Find("BottomBar").gameObject.SetActive(false);
        var backdrop = Design.Find("Backdrop").GetComponent<Image>();
        backdrop.sprite = null; backdrop.color = Navy;
        foreach (var t in Design.GetComponentsInChildren<TMP_Text>(true))
            if (t.text == Title) t.gameObject.SetActive(false);
        if (Design.Find("Back") is RectTransform back) MalolosUI.PlaceC(back, 65, TopEdge + 52, 78, 78);
    }

    List<HeritageMuseumCatalog.Entry> Visible()
    {
        var list = new List<HeritageMuseumCatalog.Entry>();
        if (catalog == null) return list;
        foreach (var e in catalog.entries)
        {
            if (e == null) continue;
            // 8 Nov (DON): All shows every card, even ones with only wide art, in a shuffled order
            if (tab == Tab.All) { if (e.moreShelf || !string.IsNullOrEmpty(TileArt(e))) list.Add(e); }
            else if (!string.IsNullOrEmpty(e.wideArt) && (int)e.category == (int)tab - 1) list.Add(e);
        }
        if (tab == Tab.All) list.Sort((a, b) => ShuffleKey(a.id).CompareTo(ShuffleKey(b.id)));
        return list;
    }

    /// <summary>Square art for the All grid: the grid card, else the feature or wide art (cropped to fit by Cover).</summary>
    static string TileArt(HeritageMuseumCatalog.Entry e)
        => !string.IsNullOrEmpty(e.gridArt) ? e.gridArt : !string.IsNullOrEmpty(e.featureArt) ? e.featureArt : e.wideArt;

    // One shuffle per visit to the Museum: stable while the screen is open (tab switches, card taps), new next time.
    static int shuffleSeed;
    int ShuffleKey(string id)
    {
        if (shuffleSeed == 0) shuffleSeed = UnityEngine.Random.Range(1, int.MaxValue);
        unchecked { int h = shuffleSeed; foreach (char c in id ?? "") h = h * 31 + c; return h ^ (h >> 15); }
    }
    void OnDestroy() => shuffleSeed = 0;

    HeritageMuseumCatalog.Entry Selected()
    {
        var visible = Visible();
        foreach (var e in visible) if (e.id == selectedId) return e;
        if (visible.Count == 0) return null;
        selectedId = visible[0].id;
        return visible[0];
    }

    void Draw()
    {
        if (listContent != null) listScrollY = listContent.anchoredPosition.y;   // keep the list where the player left it
        if (page != null)
        {
            page.gameObject.SetActive(false);
            if (Application.isPlaying) Destroy(page.gameObject); else DestroyImmediate(page.gameObject);
        }
        page = MalolosUI.Rect(Content, "MuseumPage");
        MalolosUI.Stretch(page);
        var items = DesignLayer();
        Header(items);
        DrawTabs(items);
        Feature(items, Selected());
        Collection(items);
        RefreshCoins();
    }

    /// <summary>The page root, in plain design coordinates (0,0 = top left of the 760 column), on the full-screen plaza.</summary>
    RectTransform DesignLayer()
    {
        float contentTop = -Content.offsetMax.y;
        var items = MalolosUI.Rect(page, "MuseumContent");
        MalolosUI.PlaceC(items, 350, H * .5f - contentTop, 760, H);
        float fullW = 760 + MalolosUI.Bleed(Design) * 2 + 4;
        var plaza = HeritageMuseumCatalog.Art("Chrome/Museum_Background");
        if (plaza != null)
        {
            float scale = Mathf.Max(fullW / plaza.rect.width, (H + 4) / plaza.rect.height);
            var image = MalolosUI.Img(items, "Plaza", plaza, Color.white);
            image.preserveAspect = false;
            MalolosUI.PlaceC(image.rectTransform, 380, H * .5f, plaza.rect.width * scale, plaza.rect.height * scale);
        }
        return items;
    }

    void Header(RectTransform items)
    {
        var banner = MalolosUI.Img(items, "Banner", HeritageMuseumCatalog.Art("Chrome/Museum_Header"), Color.white);
        banner.preserveAspect = false;
        MalolosUI.PlaceC(banner.rectTransform, 380, TopEdge + 110, 760, 220);

        // 3 Nov relic economy: Museum cards are bought with Heritage Relics, so the pill shows the relic wallet (coins are not spent here).
        var relics = Pill(items, "Relics", 646, TopEdge + 42, 190, 56, Rim, Navy, 4);
        var icon = MalolosUI.Img(relics, "Icon", HeritageRelicArt.Icon != null ? HeritageRelicArt.Icon : Art.relic, Color.white);   // 3 Nov: the Heritage Key
        icon.preserveAspect = true;
        MalolosUI.PlaceC(icon.rectTransform, 26, 24, 62, 62);
        var amount = MalolosUI.Text(relics, RelicWallet.Balance.ToString("N0"), 36, TitleFont, MalolosUI.Yellow);
        amount.enableAutoSizing = true; amount.fontSizeMin = 20; amount.fontSizeMax = 36;
        MalolosUI.PlaceC(amount.rectTransform, 112, 24, 112, 44);
    }

    void DrawTabs(RectTransform items)
    {
        float y = TopEdge + TabsY;
        Panel(items, "TabBar", 381, y, 699, TabsH, Rim, BarBlue, 4, 30);
        Chevron(items, "<", 46, y, -1);
        Chevron(items, ">", 716, y, 1);
        for (int i = 0; i < TabNames.Length; i++)
        {
            int index = i;
            bool on = (int)tab == i;
            var chip = Pill(items, "Tab_" + TabNames[i], TabX[i], y, TabW[i], 46, on ? new Color32(255, 240, 170, 255) : new Color32(70, 150, 245, 255),
                on ? Gold : new Color32(11, 91, 196, 255), 3, () => PickTab((Tab)index));
            Color ink = on ? Navy : Color.white;
            float innerW = TabW[i] - 6;
            var word = MalolosUI.Text(chip, TabNames[i], 24, TitleFont, ink);
            var iconSprite = TabIcons[i] != null ? HeritageMuseumCatalog.Art(TabIcons[i]) : null;
            if (iconSprite != null)
            {
                float textW = word.GetPreferredValues(TabNames[i]).x, left = (innerW - 30 - 6 - textW) * .5f;
                var glyph = MalolosUI.Img(chip, "Icon", iconSprite, on ? Navy : Color.white);
                MalolosUI.PlaceC(glyph.rectTransform, left + 15, 20, 32, 32);
                MalolosUI.PlaceC(word.rectTransform, left + 36 + textW * .5f, 20, textW + 4, 34);
            }
            else MalolosUI.PlaceC(word.rectTransform, innerW * .5f, 20, innerW - 8, 34);
        }
    }

    void Chevron(RectTransform items, string glyph, float x, float y, int step)
    {
        var root = MalolosUI.Rect(items, "Chevron" + step);
        MalolosUI.PlaceC(root, x, y, 34, 56);
        var hit = root.gameObject.AddComponent<Image>(); hit.color = Color.clear;
        var button = root.gameObject.AddComponent<Button>();
        button.transition = Selectable.Transition.None; button.targetGraphic = hit;
        button.onClick.AddListener(() =>
        {
            AudioManager.Play(AudioManager.Sfx.ButtonConfirm);
            PickTab((Tab)(((int)tab + step + TabNames.Length) % TabNames.Length));
        });
        var label = MalolosUI.Text(root, glyph, 34, TitleFont, Color.white);
        MalolosUI.PlaceC(label.rectTransform, 17, 28, 34, 44);
    }

    void PickTab(Tab next)
    {
        if (next == tab) return;
        tab = next;
        listContent = null; listScrollY = 0;
        var visible = Visible();
        if (!visible.Exists(e => e.id == selectedId) && visible.Count > 0) selectedId = visible[0].id;
        Draw();
    }

    /// <summary>The only place with the item's name, context, requirement and Watch / Locked button. Locked items can always be selected.</summary>
    void Feature(RectTransform items, HeritageMuseumCatalog.Entry entry)
    {
        float top = TopEdge;
        Panel(items, "FeatureCard", CardX, top + CardY, CardW, CardH, Rim, Ice, 6, 30);
        if (entry == null) return;
        bool unlocked = entry.IsUnlocked;
        var reel = entry.Reel;

        // Picture
        var window = Window(items, "FeatureArt", ArtX, top + ArtY, ArtW, ArtH, 20, Navy);
        var art = HeritageMuseumCatalog.Art(entry.featureArt) ?? HeritageMuseumCatalog.Art(entry.gridArt) ?? HeritageMuseumCatalog.Art(entry.wideArt);
        if (art != null) Cover(window, art, ArtW, ArtH, unlocked ? Color.white : Dimmed);
        else MalolosUI.PlaceC(MalolosUI.Img(window, "ExhibitIcon", MuseumStampArt.For(entry), Color.white).rectTransform, ArtW * .5f, ArtH * .5f, 170, 170);
        if (!unlocked) Glyph(window, "Chrome/Icon_Lock_White", ArtW * .5f, ArtH * .5f, 76, Color.white);

        // Words
        Label(items, entry.displayName, 38, TextX, top + 306, TextW + 16, 46, Navy, TitleFont);
        var teaserPill = MalolosUI.Img(items, "Teaser", MalolosUI.Rounded, new Color32(198, 220, 250, 255));
        Radius(teaserPill, 14);
        MalolosUI.PlaceC(teaserPill.rectTransform, TextX, top + 343, TextW, 28);
        Label(teaserPill.rectTransform, entry.Teaser, 19, TextW * .5f, 14, TextW - 16, 24, Navy, BodyFont);

        var heading = Label(items, unlocked ? "Unlocked" : "Unlock Requirement", 22, TextX + 10, top + 373, 260, 28, Navy, TitleFont);
        float headingW = heading.GetPreferredValues(heading.text).x;
        var mark = MalolosUI.Img(items, "HeadingIcon", unlocked ? Art.check : HeritageMuseumCatalog.Art("Chrome/Icon_Lock_White"), unlocked ? Color.white : Navy);
        MalolosUI.PlaceC(mark.rectTransform, TextX + 10 - headingW * .5f - 18, top + 373, 26, 26);

        int cost = entry.CanBuy ? entry.RelicCost : 0;
        bool affordable = cost > 0 && RelicWallet.Balance >= cost;
        string detail = reel == null ? (unlocked ? "Reel coming soon" : entry.Requirement)
            : unlocked ? $"{Mathf.RoundToInt(reel.TotalDuration)} second story"
            : cost > 0 ? (affordable ? $"{cost} Keys - you have {RelicWallet.Balance}" : $"Need {cost} Keys to Unlock")
            : entry.Requirement;
        var hint = MalolosUI.Img(items, "Requirement", MalolosUI.Rounded, new Color32(0, 49, 117, 255));
        Radius(hint, 18);
        MalolosUI.PlaceC(hint.rectTransform, TextX, top + 409, TextW + 14, 42);
        var hintText = Label(hint.rectTransform, detail, 19, (TextW + 14) * .5f, 21, TextW, 38, Color.white, BodyFont);
        hintText.fontSizeMin = 13;

        // One state button
        bool canWatch = unlocked && reel != null;
        bool comingSoon = reel == null;
        bool canBuy = !canWatch && affordable;
        Color buttonRim = canWatch ? new Color32(214, 250, 200, 255) : comingSoon ? new Color32(175, 201, 224, 255) : new Color32(255, 244, 190, 255);
        Color buttonFill = canWatch ? new Color32(46, 168, 58, 255) : comingSoon ? new Color32(77, 109, 148, 255) : new Color32(255, 196, 48, 255);
        Color buttonInk = canWatch || comingSoon ? Color.white : (Color)Navy;
        var button = Pill(items, "WatchButton", TextX, top + 462, 266, 54, buttonRim, buttonFill, 4,
            canWatch ? () => Watch(reel) : canBuy ? () => Buy(entry) : (Action)null);
        string word = canWatch ? "WATCH REEL" : comingSoon ? "COMING SOON" : canBuy ? $"UNLOCK - {cost} KEYS" : cost > 0 ? $"NEED {cost} KEYS" : "LOCKED";
        var buttonText = Label(button, word, 32, 129, 23, canBuy ? 244 : 180, 42, buttonInk, TitleFont);
        buttonText.fontSizeMin = 16;
        if (!canWatch && !comingSoon && !canBuy)
        {
            float textW = buttonText.GetPreferredValues(word).x;
            var padlock = MalolosUI.Img(button, "Lock", HeritageMuseumCatalog.Art("Chrome/Icon_Lock_White"), Navy);
            MalolosUI.PlaceC(padlock.rectTransform, 129 - textW * .5f - 24, 23, 34, 34);
        }

        string line = canWatch ? "Tap to watch the story."
            : comingSoon ? "This story is still being made."
            : canBuy ? "Unlock once - watch it any time after."
            : cost > 0 ? $"Collect {cost - RelicWallet.Balance} more Heritage Keys on your runs."
            : "Open to see details, then view more when unlocked!";
        var footer = Label(items, line, 17, TextX, top + 514, TextW + 10, 42, new Color32(10, 70, 190, 255), BodyFont);
        footer.fontStyle = FontStyles.Italic; footer.fontSizeMin = 13;
    }

    void Collection(RectTransform items)
    {
        float panelTop = TopEdge + PanelTop, panelH = H - Bottom - BottomGap - panelTop;
        // A short wide-card list keeps the plaza visible below it instead of an empty panel.
        if (tab != Tab.All) panelH = Mathf.Min(panelH, PanelHeadH + 10 + 10 + Visible().Count * RowStep);
        Panel(items, "CollectionPanel", 381, panelTop + panelH * .5f, PanelW, panelH, new Color32(10, 66, 150, 255), new Color32(1, 41, 105, 255), 3, 26);
        var reelIcon = MalolosUI.Img(items, "ReelIcon", HeritageMuseumCatalog.Art("Chrome/Icon_Reel"), Color.white);
        MalolosUI.PlaceC(reelIcon.rectTransform, 70, panelTop + 29, 40, 40);
        var heading = MalolosUI.Text(items, "MUSEUM COLLECTION", 32, TitleFont, Color.white, TextAlignmentOptions.Left);
        MalolosUI.PlaceC(heading.rectTransform, 105 + 190, panelTop + 29, 380, 40);
        var visible = Visible();
        string countWord = tab == Tab.Landmarks ? "LANDMARKS" : tab == Tab.Outfits ? "OUTFITS" : "ITEMS";
        var count = MalolosUI.Text(items, $"{visible.Count} {countWord}", 24, TitleFont, new Color32(127, 216, 245, 255), TextAlignmentOptions.Right);
        MalolosUI.PlaceC(count.rectTransform, 708 - 90, panelTop + 29, 180, 34);

        // Scrolling list. The view is a little wider than the cards so the gold glow is not clipped.
        float viewTop = panelTop + PanelHeadH, viewH = panelH - PanelHeadH - 10;
        var view = MalolosUI.Rect(items, "CollectionView");
        MalolosUI.PlaceC(view, ViewLeft + ViewW * .5f, viewTop + viewH * .5f, ViewW, viewH);
        view.gameObject.AddComponent<RectMask2D>();
        var hit = view.gameObject.AddComponent<Image>(); hit.color = Color.clear;
        var entries = MalolosUI.Rect(view, "Cards");
        entries.anchorMin = entries.anchorMax = new Vector2(.5f, 1); entries.pivot = new Vector2(.5f, 1);

        const float firstY = 6;
        float y = firstY;
        if (tab == Tab.All) y = Grid(entries, visible, y);
        else
        {
            for (int i = 0; i < visible.Count; i++) WideCard(entries, visible[i], WideW * .5f + 9, y + RowH * .5f + i * RowStep);
            y += visible.Count * RowStep;
        }

        float contentH = y + 4;
        entries.sizeDelta = new Vector2(ViewW, contentH);
        var scroll = view.gameObject.AddComponent<ScrollRect>();
        scroll.viewport = view; scroll.content = entries; scroll.horizontal = false;
        bool overflow = contentH > viewH + 1;
        scroll.vertical = overflow; scroll.inertia = overflow;
        scroll.movementType = ScrollRect.MovementType.Clamped; scroll.scrollSensitivity = 30;
        listScroll = scroll;
        float maxScroll = Mathf.Max(0, contentH - viewH);
        entries.anchoredPosition = new Vector2(0, Mathf.Clamp(listScrollY, 0, maxScroll));
        listContent = entries;

        scrollThumb = null;
        if (overflow)
        {
            float trackX = tab == Tab.All ? 725 : 712;
            var track = MalolosUI.Img(items, "ScrollTrack", MalolosUI.Rounded, new Color(1, 1, 1, .12f));
            Radius(track, 4);
            MalolosUI.PlaceC(track.rectTransform, trackX, viewTop + viewH * .5f, 8, viewH - 8);
            var thumb = MalolosUI.Img(track.rectTransform, "Thumb", MalolosUI.Rounded, new Color(1, 1, 1, .75f));
            Radius(thumb, 4);
            float trackH = viewH - 8, thumbH = Mathf.Max(50, trackH * viewH / contentH);
            scrollThumb = thumb.rectTransform;
            Action place = () =>
            {
                float k = maxScroll > 0 ? Mathf.Clamp01(entries.anchoredPosition.y / maxScroll) : 0;
                MalolosUI.PlaceC(scrollThumb, 4, thumbH * .5f + k * (trackH - thumbH), 8, thumbH);
            };
            place();
            scroll.onValueChanged.AddListener(_ => place());
        }
    }

    float Grid(RectTransform parent, List<HeritageMuseumCatalog.Entry> list, float y)
    {
        for (int i = 0; i < list.Count; i++)
            Tile(parent, list[i], 118 + (i % 3) * TileStepX, y + TileH * .5f + (i / 3) * TileStepY);
        return y + (list.Count + 2) / 3 * TileStepY;
    }

    /// <summary>Square card. Pack composites already carry their corner category icon, so only state overlays are added here.</summary>
    void Tile(RectTransform parent, HeritageMuseumCatalog.Entry entry, float x, float y)
    {
        var card = CardRoot(parent, entry, x, y, TileW, TileH);
        bool unlocked = entry.IsUnlocked;
        float inset = entry.id == selectedId ? 5 : 4, innerW = TileW - inset * 2, innerH = TileH - inset * 2;
        var window = Window(card, "Art", TileW * .5f, TileH * .5f, innerW, innerH, 18 - inset, new Color32(14, 60, 140, 255));
        var art = HeritageMuseumCatalog.Art(TileArt(entry));
        if (art != null)
        {
            Cover(window, art, innerW, innerH, unlocked ? Color.white : Dimmed);
            // The older composites have this icon baked in; the outfit cards are clean art, so it is drawn live to match them.
            if (entry.category == HeritageMuseumCatalog.Category.Outfits)
            {
                var ring = MalolosUI.Img(card, "CategoryRing", MalolosUI.Rounded, unlocked ? new Color32(45, 165, 245, 255) : new Color32(30, 95, 165, 255));
                Radius(ring, 29);
                MalolosUI.PlaceC(ring.rectTransform, 37, 35, 58, 58);
                var disc = MalolosUI.Img(ring.rectTransform, "Disc", MalolosUI.Rounded, unlocked ? new Color32(9, 44, 125, 255) : new Color32(6, 28, 80, 255));
                Radius(disc, 25);
                MalolosUI.Stretch(disc.rectTransform, 4);
                Glyph(ring.rectTransform, CategoryIcon(entry.category), 29, 29, 44, unlocked ? Color.white : new Color(.65f, .72f, .85f, 1));
            }
        }
        else
        {
            // Existing reel with no pack art yet: the card names itself.
            MalolosUI.PlaceC(MalolosUI.Img(window, "ExhibitIcon", MuseumStampArt.For(entry), new Color(1, 1, 1, unlocked ? 1f : .65f)).rectTransform, innerW * .5f, innerH * .36f, 104, 104);
            var name = Label(window, entry.displayName, 24, innerW * .5f, innerH * .74f, innerW - 18, 66, Color.white, TitleFont);
            name.fontSizeMin = 15;
        }
        if (!unlocked) Glyph(card, "Chrome/Icon_Lock_White", TileW * .5f, TileH * .5f, 62, Color.white);
    }

    void WideCard(RectTransform parent, HeritageMuseumCatalog.Entry entry, float x, float y)
    {
        float rowH = RowH;
        var card = CardRoot(parent, entry, x, y, WideW, rowH);
        bool unlocked = entry.IsUnlocked;
        float inset = entry.id == selectedId ? 5 : 4, innerW = WideW - inset * 2, innerH = rowH - inset * 2;
        var window = Window(card, "Art", WideW * .5f, rowH * .5f, innerW, innerH, 18 - inset, Navy);
        var art = HeritageMuseumCatalog.Art(entry.wideArt);
        // 9 Nov (DON): zoom in a little so the frame baked into the wide art (yellow/blue edges) is cropped off
        if (art != null) Cover(window, art, innerW, innerH, unlocked ? Color.white : Dimmed, 1.12f);

        // 8 Nov (DON): wide (rectangle) cards show the art only, no badge or category icon; square tiles keep theirs
        if (!unlocked) Glyph(card, "Chrome/Icon_Lock_White", WideW * .5f, rowH * .5f, 62, Color.white);
    }

    /// <summary>Tappable card root with its live frame: gold glow when selected, blue rim otherwise, greyer rim when locked.</summary>
    RectTransform CardRoot(RectTransform parent, HeritageMuseumCatalog.Entry entry, float x, float y, float w, float h)
    {
        bool selected = entry.id == selectedId;
        var card = MalolosUI.Rect(parent, "Card_" + entry.id);
        MalolosUI.PlaceC(card, x, y, w, h);
        var hit = card.gameObject.AddComponent<Image>(); hit.color = Color.clear;
        var button = card.gameObject.AddComponent<Button>();
        button.transition = Selectable.Transition.None; button.targetGraphic = hit;
        button.onClick.AddListener(() =>
        {
            // A tap that only stops a gliding list is not a pick.
            if (listScroll != null && listScroll.velocity.sqrMagnitude > FlingSpeed * FlingSpeed) { listScroll.StopMovement(); return; }
            AudioManager.Play(AudioManager.Sfx.ButtonConfirm);
            selectedId = entry.id;
            popAge = 0; popOnDraw = true;
            Draw();
            popOnDraw = false;
        });
        // DON: touching a card must not move it, since that touch may be a scroll. The card only reacts once a tap is released.
        if (selected && popOnDraw) popCard = card;
        if (selected)
        {
            var halo = MalolosUI.Img(card, "SelectedGlow", MalolosUI.Rounded, new Color(1f, .82f, .25f, .5f));
            Radius(halo, 22);
            MalolosUI.Stretch(halo.rectTransform, -4);
        }
        var border = MalolosUI.Img(card, "Border", MalolosUI.Rounded, selected ? Gold : entry.IsUnlocked ? TileRim : new Color32(130, 160, 215, 255));
        Radius(border, 18);
        MalolosUI.Stretch(border.rectTransform);
        return card;
    }

    static string CategoryIcon(HeritageMuseumCatalog.Category c) =>
        c == HeritageMuseumCatalog.Category.Landmarks ? "Chrome/Icon_Landmarks_Temple" : c == HeritageMuseumCatalog.Category.Culture ? "Chrome/Icon_Culture_Fan" : "Chrome/Icon_Outfits_Hanger";

    void Glyph(Transform parent, string path, float x, float y, float size, Color color)
    {
        var sprite = HeritageMuseumCatalog.Art(path);
        if (sprite != null) MalolosUI.PlaceC(MalolosUI.Img(parent, "Icon", sprite, color).rectTransform, x, y, size, size);
    }

    /// <summary>Rounded clipping window; children are placed in its own coordinates.</summary>
    RectTransform Window(Transform parent, string name, float x, float y, float w, float h, float radius, Color fill)
    {
        var window = MalolosUI.Img(parent, name, MalolosUI.Rounded, fill);
        Radius(window, radius);
        MalolosUI.PlaceC(window.rectTransform, x, y, w, h);
        window.gameObject.AddComponent<Mask>().showMaskGraphic = true;
        return window.rectTransform;
    }

    /// <summary>Fills the window without stretching; the overflow is cropped evenly.</summary>
    static void Cover(RectTransform window, Sprite sprite, float w, float h, Color color, float zoom = 1f)
    {
        float scale = Mathf.Max(w / sprite.rect.width, h / sprite.rect.height) * zoom;
        var image = MalolosUI.Img(window, "Picture", sprite, color);
        image.preserveAspect = false;
        MalolosUI.PlaceC(image.rectTransform, w * .5f, h * .5f, sprite.rect.width * scale, sprite.rect.height * scale);
    }

    static void Panel(Transform parent, string name, float x, float y, float w, float h, Color rim, Color fill, float rimW, float radius)
    {
        var edge = MalolosUI.Img(parent, name, MalolosUI.Rounded, rim);
        Radius(edge, radius);
        MalolosUI.PlaceC(edge.rectTransform, x, y, w, h);
        var face = MalolosUI.Img(edge.rectTransform, "Fill", MalolosUI.Rounded, fill);
        Radius(face, radius - rimW);
        MalolosUI.Stretch(face.rectTransform, rimW);
    }

    /// <summary>Capsule with a coloured rim and a soft shadow; returns the inner face (children are placed in its own coordinates).</summary>
    RectTransform Pill(Transform parent, string name, float x, float y, float w, float h, Color rim, Color fill, float rimW, Action action = null)
    {
        var root = MalolosUI.Rect(parent, name);
        MalolosUI.PlaceC(root, x, y, w, h);
        var hit = root.gameObject.AddComponent<Image>(); hit.color = Color.clear;
        var shadow = MalolosUI.Img(root, "Shadow", MalolosUI.Rounded, new Color(0, .04f, .16f, .45f));
        Radius(shadow, h * .5f + 2);
        var s = MalolosUI.Stretch(shadow.rectTransform); s.offsetMin = new Vector2(-2, -5); s.offsetMax = new Vector2(2, 1);
        var edge = MalolosUI.Img(root, "Rim", MalolosUI.Rounded, rim);
        Radius(edge, h * .5f);
        MalolosUI.Stretch(edge.rectTransform);
        var face = MalolosUI.Img(root, "Face", MalolosUI.Rounded, fill);
        Radius(face, h * .5f - rimW);
        MalolosUI.Stretch(face.rectTransform, rimW);
        if (action != null)
        {
            var button = root.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None; button.targetGraphic = hit;
            button.onClick.AddListener(() => { AudioManager.Play(AudioManager.Sfx.ButtonConfirm); action(); });
            root.gameObject.AddComponent<PressPop>();
        }
        return face.rectTransform;
    }

    // The shared rounded sprite has a 20 px corner; the multiplier sets the corner size in design units.
    static void Radius(Image image, float radius) => image.pixelsPerUnitMultiplier = 20f / Mathf.Max(1f, radius);

    static TMP_Text Label(Transform parent, string text, float size, float x, float y, float w, float h, Color color, TMP_FontAsset font)
    {
        var label = MalolosUI.Text(parent, text, size, font, color);
        label.enableAutoSizing = true; label.fontSizeMin = size * .6f; label.fontSizeMax = size;
        label.textWrappingMode = TextWrappingModes.Normal;
        MalolosUI.PlaceC(label.rectTransform, x, y, w, h);
        return label;
    }

    protected override void Update()
    {
        base.Update();
        if (popCard == null) return;
        popAge += Mathf.Min(Time.unscaledDeltaTime, .05f);
        popCard.localScale = Vector3.one * (1 + .04f * Mathf.Sin(Mathf.Clamp01(popAge / .25f) * Mathf.PI));
    }

    ConfirmPopup buyPrompt;
    /// <summary>UNLOCK on the feature card: confirm, then one purchase through the shared relic wallet. Watching later is free.</summary>
    void Buy(HeritageMuseumCatalog.Entry entry)
    {
        if (entry == null || !entry.CanBuy || buyPrompt != null) return;
        var canvas = GetComponentInParent<Canvas>();
        void Confirm() { buyPrompt = null; entry.TryBuy(); Draw(); }
        if (canvas == null) { Confirm(); return; }
        buyPrompt = ConfirmPopup.Show(canvas, "UNLOCK EXHIBIT?", $"Spend {entry.RelicCost} Heritage Keys on {entry.displayName}?\nYou have {RelicWallet.Balance}.",
            "UNLOCK", "CANCEL", Confirm, () => buyPrompt = null, false);
    }

    void Watch(HeritageReelDefinition reel)
    {
        if (active != null) return;
        active = HeritageReelPlayer.PlayWithLoading(reel, () => active = null);
    }
}
