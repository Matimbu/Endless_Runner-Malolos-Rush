using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Runner Outfits: local draft choices are committed only by EQUIP.
/// Layout follows DON's 1080 x 1920 guide, measured in 760-wide design units (guide px x .7037). DON's rule: the top of the page
/// (header, runner, name plate, DETAILS, top of the panel) never moves or resizes. Only the outfit grid gets longer on taller
/// phones. Tablets keep this same column and just show more of the classroom at the sides.</summary>
public sealed class WardrobeScreen : MenuScreen
{
    public List<SkinDefinition> Skins = new();
    public SkinCatalog Catalog;
#if UNITY_EDITOR
    public bool PreviewMaleSets;
#endif
    protected override string Title => "RUNNER OUTFITS";
    protected override string Subtitle => null;
    protected override bool CompactFrame => true;
    protected override bool BackToProfile => true;
    protected override bool ShowCoins => false;   // the header shows the Relics pill instead
#if UNITY_EDITOR
    /// <summary>Layout captures only: safe-area fractions (top, bottom) to use instead of the Editor's own screen.</summary>
    public static Vector2? PreviewSafe;
#endif
    /// <summary>Always tall enough for the whole mockup inside the safe area, so wide screens add side space and nothing shrinks.</summary>
    protected override float MinDesignH
    {
        get
        {
            float top = Screen.height > 0 ? (Screen.height - Screen.safeArea.yMax) / Screen.height : 0f;
            float bottom = Screen.height > 0 ? Screen.safeArea.yMin / Screen.height : 0f;
#if UNITY_EDITOR
            if (PreviewSafe.HasValue) { top = PreviewSafe.Value.x; bottom = PreviewSafe.Value.y; }
#endif
            // Whichever margin wins (guide margin or safe area), the whole guide still fits.
            return Mathf.Max(MockupH, Mathf.Max(GuideH + SafeGap, Mathf.Max((GuideH + GuideBottom) / Mathf.Max(.5f, 1f - top),
                Mathf.Max((GuideH + GuideTop + SafeGap) / Mathf.Max(.5f, 1f - bottom), (GuideH + SafeGap) / Mathf.Max(.5f, 1f - top - bottom)))));
        }
    }
    string draftSkin, femaleOutfit, draftHair;
    bool showDetails;
    RectTransform page, gridContent;
    float gridScrollY;
    string notice;
    ConfirmPopup buyPrompt;
    ProfileCharacterPreview preview;
    float viewingYaw = FrontYaw;
    RectTransform gridView;                       // the outfit grid is kept between taps; only the two affected tiles are redrawn
    bool selectionOnly;
    string previousDraft;
    readonly Dictionary<string, RectTransform> tileRoots = new();
    readonly Dictionary<string, Vector2> tilePos = new();
    bool resetYaw;
    RectTransform popTile, equipButton;
    float selectionAge = 1, confirmationAge = 1;
    bool popSelection;
    float tileH = TileMinH, gapY = TileMinGapY;
    const string OutfitKey = "MalolosRush.FemaleOutfit";
    const string ChromePath = "WardrobeChrome_v01/Wardrobe_";

    // Guide measurements in design units. Stage and panel tops are measured from TopEdge and never change.
    const float MockupH = 1351, GuideH = 1253, GuideTop = 46, GuideBottom = 53, SafeGap = 12;
    const float HeaderH = 74, StageTop = 91.5f, StageH = 461, PlateY = 520.7f, PlateW = 380, PlateH = 63, PanelTop = 563;
    const float PanelW = 692, PanelHeadH = 68, PanelFootH = 54;
    const float TileW = 202, TileMinH = 146, TileMaxH = 202, TileStepX = 214.6f, TileMinGapY = 13, TileMaxGapY = 24;
    const float ButtonW = 528, ButtonH = 81, ButtonToPanel = 24;
    const float FrameFraction = .88f, DetailsFrame = 1.08f;   // share of the runner's height shown: head to knees / full body
    const float FrontYaw = -20;                               // slight three-quarter angle

    static readonly Color Navy = new Color32(11, 31, 75, 255);
    static readonly Color PlateBlue = new Color32(1, 56, 149, 255);
    static readonly Color PanelRim = new Color32(16, 133, 242, 255);
    static readonly Color PanelFill = new Color32(14, 44, 93, 255);
    static readonly Color TileRim = new Color32(127, 216, 245, 255);
    static readonly Color Gold = new Color32(255, 204, 51, 255);
    static readonly Color GlassPanel = new Color(.07f, .13f, .29f, .97f);

    static Sprite Chrome(string name) => Resources.Load<Sprite>(ChromePath + name);
    static Material silhouetteMaterial;
    static Material SilhouetteMaterial
    {
        get
        {
            if (silhouetteMaterial == null)
            {
                var shader = Resources.Load<Shader>("WardrobeChrome_v01/WardrobeSilhouette");
                if (shader != null) silhouetteMaterial = new Material(shader) { hideFlags = HideFlags.DontSave };
            }
            return silhouetteMaterial;
        }
    }

    protected override void BuildContent()
    {
        ConfigureChrome();
        if (Application.isPlaying) { SkinShop.ClaimEligibleCollections(Skins); SkinShop.RepairEquipped(Skins); }
        ReadEquipped();
        // First open (or after leaving ME): the HD outfit models are not loaded yet. Show a quick loading cover, load them
        // properly, then build the page, so the player sees a calm screen instead of a frozen one.
        if (Application.isPlaying && !SkinPreviewPreload.Warm) StartCoroutine(OpenWithVeil());
        else { Draw(); if (Application.isPlaying) SkinPreviewPreload.Begin(Skins); }
    }

    System.Collections.IEnumerator OpenWithVeil()
    {
        var veil = MalolosUI.Img(Design, "LoadVeil", null, Navy, true).rectTransform;
        MalolosUI.Stretch(veil, -MalolosUI.Bleed(Design) - 40f);
        veil.SetAsLastSibling();
        var label = MalolosUI.Text(veil, "GETTING OUTFITS READY...", 40, TitleFont, Color.white);
        label.rectTransform.anchorMin = label.rectTransform.anchorMax = label.rectTransform.pivot = new Vector2(.5f, .5f);
        label.rectTransform.sizeDelta = new Vector2(640f, 70f);
        var group = veil.gameObject.AddComponent<CanvasGroup>();
        yield return null;                                   // let the veil draw first
        SkinPreviewPreload.Begin(Skins, true);
        float wait = 0f;
        while (!SkinPreviewPreload.Warm && wait < 4f)       // never hang on a slow device
        {
            wait += Time.unscaledDeltaTime;
            label.alpha = .65f + .35f * Mathf.Sin(wait * 6f);
            yield return null;
        }
        Draw();
        for (float t = 0; t < .15f; t += Time.unscaledDeltaTime) { group.alpha = 1f - t / .15f; yield return null; }
        Destroy(veil.gameObject);
    }

    void ReadEquipped()
    {
        var skin = MenuProgress.Equipped(Skins);
        draftSkin = skin != null ? skin.skinId : WardrobeSelection.MaleStudent;
#if UNITY_EDITOR
        if (!Application.isPlaying && PreviewMaleSets) draftSkin = WardrobeSelection.MaleStudent;
#endif
        femaleOutfit = WardrobeSelection.IsFemale(draftSkin) ? draftSkin
            : PlayerPrefs.GetString(OutfitKey, WardrobeSelection.FemaleUniform);
        if (!WardrobeSelection.IsFemale(femaleOutfit)) femaleOutfit = WardrobeSelection.FemaleUniform;
        draftHair = HeadwearSelection.IsFlowersEquipped ? HeadwearSelection.SingkabanFlowers : HeadwearSelection.None;
        notice = null;
    }

    SkinDefinition Find(string id) => Skins.Find(s => s != null && s.skinId == id);
    bool Female => WardrobeSelection.IsFemale(Find(draftSkin));
    bool Pending
    {
        get
        {
            var saved = MenuProgress.Equipped(Skins);
            string id = saved != null ? saved.skinId : WardrobeSelection.MaleStudent;
            return draftSkin != id || (draftHair == HeadwearSelection.SingkabanFlowers) != HeadwearSelection.IsFlowersEquipped;
        }
    }

    float TopEdge => Mathf.Max(Top, GuideTop);
    float BottomEdge => Mathf.Max(Bottom + SafeGap, GuideBottom);
    float ButtonY => H - BottomEdge - ButtonH * .5f;

    void Draw()
    {
        bool reuseGrid = selectionOnly && !showDetails && gridView != null;
        selectionOnly = false;
        if (reuseGrid) gridView.SetParent(Content, false);   // keep it out of the page that is about to be destroyed
        if (preview != null) { viewingYaw = resetYaw ? FrontYaw : preview.Yaw; preview.DisposePreview(); }
        resetYaw = false;   // a newly picked outfit always starts at the slight three-quarter angle
        if (gridContent != null) gridScrollY = gridContent.anchoredPosition.y;   // keep the list where the player left it
        if (page != null)
        {
            page.gameObject.SetActive(false);
            if (Application.isPlaying) Destroy(page.gameObject); else DestroyImmediate(page.gameObject);
        }
        page = MalolosUI.Rect(Content, "WardrobePage");
        MalolosUI.Stretch(page);
        gridContent = null;
        if (showDetails) { DrawDetails(); return; }

        // Everything above the panel is pinned to the top. The panel runs down to the button: on taller phones the tiles
        // first grow to full squares, then the rows spread a little; anything beyond that is panel space under the grid.
        float panelTop = TopEdge + PanelTop;
        float panelH = ButtonY - ButtonH * .5f - ButtonToPanel - panelTop;
        float gridSpace = panelH - PanelHeadH - PanelFootH;
        tileH = Mathf.Clamp((gridSpace - 2 * TileMinGapY) / 3f, TileMinH, TileMaxH);
        gapY = Mathf.Clamp((gridSpace - 3 * tileH) * .5f, TileMinGapY, TileMaxGapY);

        var items = DesignLayer();
        var draft = Find(draftSkin);
        bool ready = SkinShop.IsVisualReady(draft);
        bool owned = SkinShop.IsOwned(draft);
        bool locked = !owned || !ready;

        // Stage: the live runner, or the same model as a blue-rimmed silhouette while it is locked.
        float stageTop = TopEdge + StageTop, stageH = StageH;
        bool hasModel = draft != null && draft.visualPrefab != null;
        var stage = MalolosUI.Rect(items, "DressingRoom");
        MalolosUI.PlaceC(stage, 380, stageTop + stageH * .5f, 760, stageH);
        if (locked)
        {
            var glow = MalolosUI.Img(stage, "SilhouetteGlow", Art.glow, new Color(.2f, .5f, 1f, .5f));
            MalolosUI.PlaceC(glow.rectTransform, 380, stageH * .5f, 640, stageH * 1.05f);
        }
        if (hasModel)
        {
            var raw = new GameObject("CharacterPreview", typeof(RectTransform), typeof(RawImage));
            raw.transform.SetParent(stage, false);
            MalolosUI.PlaceC(raw.GetComponent<RectTransform>(), 380, stageH * .5f, 760, stageH);
            preview = raw.AddComponent<ProfileCharacterPreview>();
            preview.FrameFraction = FrameFraction;
            preview.Initialize(draft, Catalog, draftHair == HeadwearSelection.SingkabanFlowers, viewingYaw);
            if (locked) raw.GetComponent<RawImage>().material = SilhouetteMaterial;
        }
        else
        {
            preview = null;
            var sil = MalolosUI.Img(stage, "LockedSilhouette", Art.runnerStudent, new Color(.03f, .07f, .2f, 1f));
            sil.preserveAspect = true;
            MalolosUI.PlaceC(sil.rectTransform, 380, stageH * .5f, 520, stageH * .96f);
        }

        Header(items);
        float plateY = TopEdge + PlateY;
        if (locked)
        {
            var line = Label(items, LockedLine(draft), 24, 395, plateY - 56, 520, 40, false, Color.white);
            line.fontStyle = FontStyles.Italic;
            MalolosUI.Outlined(line, .2f, .8f);
            var lockIcon = MalolosUI.Img(items, "Lock", Chrome("Lock"), Color.white);
            lockIcon.preserveAspect = true;
            MalolosUI.PlaceC(lockIcon.rectTransform, 395 - line.GetPreferredValues(LockedLine(draft)).x * .5f - 28, plateY - 56, 30, 30);
            var pill = Pill(items, "RelicProgress", 380, plateY, PlateW, PlateH, Gold, PlateBlue, 5);
            var progress = Label(pill, ProgressLabel(draft), 42, (PlateW - 10) * .5f, (PlateH - 10) * .5f, PlateW - 50, 48, true, Color.white);
            progress.fontStyle = FontStyles.Italic;
            MalolosUI.Outlined(progress, .2f, .8f);
        }
        else
        {
            var plate = Pill(items, "NamePlate", 380, plateY, PlateW, PlateH, Gold, PlateBlue, 5);
            var nameText = Label(plate, CharacterName(draft), 44, (PlateW - 10) * .5f, (PlateH - 10) * .5f, PlateW - 50, 48, true, Color.white);
            nameText.fontStyle = FontStyles.Italic;
            MalolosUI.Outlined(nameText, .2f, .8f);
        }
        if (notice != null)
        {
            var toast = Label(items, notice, 22, 380, plateY - (locked ? 92 : 56), 680, 30, false, Color.white);
            MalolosUI.Outlined(toast, .22f, .8f);
        }

        var details = Pill(items, "Details", 623, TopEdge + StageTop + 38, 206, 66, new Color32(174, 243, 252, 255), new Color32(8, 62, 164, 255), 5,
            () => { showDetails = true; Draw(); });
        var book = MalolosUI.Img(details, "Book", Chrome("Book"), Color.white);
        book.preserveAspect = true;
        MalolosUI.PlaceC(book.rectTransform, 46, 28, 52, 52);
        var detailsLabel = Label(details, "DETAILS", 32, 129, 28, 112, 44, true, Color.white);
        MalolosUI.Outlined(detailsLabel, .16f, .6f);

        // Selection panel: fixed tile sizes, scrolls only if outfits outgrow the three rows.
        var panel = MalolosUI.Img(items, "SelectionPanel", MalolosUI.Rounded, PanelRim);
        Radius(panel, 27);
        MalolosUI.PlaceC(panel.rectTransform, 380, panelTop + panelH * .5f, PanelW, panelH);
        var panelFill = MalolosUI.Img(panel.rectTransform, "Fill", MalolosUI.Rounded, PanelFill);
        Radius(panelFill, 23);
        MalolosUI.Stretch(panelFill.rectTransform, 5);
        var heading = MalolosUI.Text(items, "OUTFIT SELECTION", 32, TitleFont, Color.white, TextAlignmentOptions.Left);
        MalolosUI.PlaceC(heading.rectTransform, 48 + 170, panelTop + 28, 340, 40);
        if (reuseGrid)
        {
            gridView.SetParent(items, false);
            gridContent = gridView.Find("Sets") as RectTransform;
            foreach (var id in previousDraft == draftSkin ? new[] { draftSkin } : new[] { previousDraft, draftSkin })
                if (id != null && tileRoots.TryGetValue(id, out var old) && tilePos.TryGetValue(id, out var pos))
                { Destroy(old.gameObject); Tile(gridContent, id, pos.x, pos.y); }
        }
        else Grid(items, panelTop + PanelHeadH - 14, panelH - PanelHeadH + 14 - 10);
        popSelection = false;

        // One wide state button (EQUIP / EQUIPPED / NEED n RELICS).
        bool buy = draft != null && !owned;
        bool canBuy = buy && ready && SkinShop.CanAfford(draft);
        bool canEquip = Pending && SkinShop.CanEquip(draft);
        string label; Color rimColor, fillColor, textColor = Color.white; bool check = false, padlock = false;
        if (!ready && draft != null && draft.UsesSetRewards) { label = "MODEL PENDING"; padlock = true; rimColor = new Color32(175, 201, 224, 255); fillColor = new Color32(77, 109, 148, 255); }
        else if (buy && !canBuy) { label = NeedLabel(draft); padlock = true; rimColor = new Color32(175, 201, 224, 255); fillColor = new Color32(77, 109, 148, 255); }
        else if (!buy && !Pending) { label = "EQUIPPED"; check = true; rimColor = new Color32(214, 250, 200, 255); fillColor = new Color32(46, 168, 58, 255); }
        else { label = buy ? SkinShop.ActionLabel(draft) : "EQUIP"; rimColor = new Color32(255, 244, 190, 255); fillColor = new Color32(255, 208, 58, 255); textColor = new Color32(14, 44, 110, 255); }
        var equip = Pill(items, "Equip", 380, ButtonY, ButtonW, ButtonH, rimColor, fillColor, 5, Equip);
        equipButton = equip.parent as RectTransform;
        equipButton.GetComponent<Button>().interactable = canEquip || canBuy;
        float innerW = ButtonW - 10, innerH = ButtonH - 10;
        bool hasIcon = padlock || check;
        const float iconSize = 48, iconGap = 26, maxTextW = 372;
        var buttonText = Label(equip, label, 44, innerW * .5f, innerH * .5f, hasIcon ? maxTextW : 440, 56, true, textColor);
        if (textColor == Color.white) MalolosUI.Outlined(buttonText, .16f, .6f);
        if (hasIcon)
        {
            float textW = Mathf.Min(maxTextW, buttonText.GetPreferredValues(label).x);
            float left = (innerW - iconSize - iconGap - textW) * .5f;
            var mark = MalolosUI.Img(equip, padlock ? "Lock" : "Check", padlock ? Chrome("Lock") : Art.check, Color.white);
            mark.preserveAspect = true;
            MalolosUI.PlaceC(mark.rectTransform, left + iconSize * .5f, innerH * .5f, iconSize, iconSize);
            buttonText.rectTransform.anchoredPosition = new Vector2(left + iconSize + iconGap + textW * .5f, -innerH * .5f);
        }
    }

    /// <summary>The page root, in plain design coordinates (0,0 = top left of the 760 column), on the full-screen classroom.</summary>
    RectTransform DesignLayer()
    {
        float contentTop = -Content.offsetMax.y;
        var items = MalolosUI.Rect(page, "WardrobeContent");
        MalolosUI.PlaceC(items, 350, H * .5f - contentTop, 760, H);
        float fullW = 760 + MalolosUI.Bleed(Design) * 2 + 4;
        // DON's pre-blurred 9:16 classroom, cover-fit so it never stretches on any screen shape.
        var room = Resources.Load<Sprite>("WardrobeChrome_v01/Malolos_Rush_Classroom_9x16_Blurred");
        if (room != null)
        {
            const float artW = 1080, artH = 1920;
            float scale = Mathf.Max(fullW / artW, (H + 4) / artH);
            var image = MalolosUI.Img(items, "Classroom", room, Color.white);
            image.preserveAspect = false;
            MalolosUI.PlaceC(image.rectTransform, 380, H * .5f, artW * scale, artH * scale);
        }
        return items;
    }

    /// <summary>Title and Relics pill, right on the classroom. The Back button is the shared one, placed in ConfigureChrome.</summary>
    void Header(RectTransform items)
    {
        float y = TopEdge + HeaderH * .5f;
        var title = MalolosUI.Text(items, Title, 58, TitleFont, Color.white);
        MalolosUI.Outlined(MalolosUI.Gradient(title, Color.white, new Color(.85f, .93f, 1f)), .28f, 1f);
        title.fontStyle = FontStyles.Italic;
        title.enableAutoSizing = true; title.fontSizeMin = 36; title.fontSizeMax = 58;
        MalolosUI.PlaceC(title.rectTransform, 288, y, 318, 62);

        var relics = Pill(items, "RelicsPill", 598, y, 256, 68, Gold, new Color32(14, 42, 85, 255), 5);
        var icon = MalolosUI.Img(relics, "Icon", HeritageRelicArt.Icon != null ? HeritageRelicArt.Icon : Art.relic, Color.white);   // 3 Nov: the Heritage Key
        icon.preserveAspect = true;
        MalolosUI.PlaceC(icon.rectTransform, 36, 29, 52, 52);
        var word = MalolosUI.Text(relics, "Keys", 34, TitleFont, Color.white);
        MalolosUI.PlaceC(word.rectTransform, 112, 29, 90, 40);
        var amount = MalolosUI.Text(relics, RelicWallet.Balance.ToString("N0"), 46, TitleFont, MalolosUI.Yellow, TextAlignmentOptions.Right);
        amount.enableAutoSizing = true; amount.fontSizeMin = 26; amount.fontSizeMax = 46;
        MalolosUI.PlaceC(amount.rectTransform, 188, 29, 88, 50);
    }

    /// <summary>Capsule with a coloured rim and a soft shadow; returns the inner face (children are placed in its own coordinates).</summary>
    RectTransform Pill(Transform parent, string name, float x, float y, float w, float h, Color rim, Color fill, float rimW, Action action = null)
    {
        var root = MalolosUI.Rect(parent, name);
        MalolosUI.PlaceC(root, x, y, w, h);
        var hit = root.gameObject.AddComponent<Image>(); hit.color = Color.clear;
        var shadow = MalolosUI.Img(root, "Shadow", MalolosUI.Rounded, new Color(0, .04f, .16f, .55f));
        Radius(shadow, h * .5f + 2);
        var s = MalolosUI.Stretch(shadow.rectTransform); s.offsetMin = new Vector2(-3, -7); s.offsetMax = new Vector2(3, 1);
        var edge = MalolosUI.Img(root, "Rim", MalolosUI.Rounded, rim);
        Radius(edge, h * .5f);
        MalolosUI.Stretch(edge.rectTransform);
        var face = MalolosUI.Img(root, "Face", MalolosUI.Rounded, fill);
        Radius(face, h * .5f - rimW);
        MalolosUI.Stretch(face.rectTransform, rimW);
        var gloss = MalolosUI.Img(face.rectTransform, "Gloss", MalolosUI.Rounded, new Color(1, 1, 1, .06f));
        Radius(gloss, h * .25f);
        gloss.rectTransform.anchorMin = new Vector2(0, .55f); gloss.rectTransform.anchorMax = Vector2.one;
        gloss.rectTransform.offsetMin = new Vector2(10, 0); gloss.rectTransform.offsetMax = new Vector2(-10, -2);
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

    // DON: Stacey on the female runner; male outfits show the outfit's name.
    string CharacterName(SkinDefinition skin)
    {
        if (WardrobeSelection.IsFemale(skin)) return "STACEY";
        switch (skin != null ? skin.setId : "")
        {
            case "sti_default": return "STUDENT";
            case "street":
            case "pe_mixamo": return "PE UNIFORM";
            case "festival": return "SINGKABAN";
            case "barong": return "BARONG TAGALOG";
        }
        return skin != null ? skin.displayName.ToUpperInvariant() : "";
    }

    string LockedLine(SkinDefinition skin)
    {
        if (skin != null && skin.unlockMethod == SkinDefinition.UnlockMethod.CollectionCompletion) return "Complete all 7 landmarks to unlock.";
        if (SkinShop.UsesRelics(skin))
        {
            int short_ = SkinShop.RelicCost(skin) - RelicWallet.Balance, shortC = SkinShop.CoinCost(skin) - SkinShop.GetCoins();
            if (short_ > 0 && shortC > 0) return $"Need {short_} more Keys and {shortC:N0} more coins.";
            if (short_ > 0) return $"Need {short_} more Keys.";
            if (shortC > 0) return $"Need {shortC:N0} more coins.";
            return "Enough - tap UNLOCK.";
        }
        if (skin != null && skin.unlockMethod == SkinDefinition.UnlockMethod.LegacyCoins && skin.price > 0) return "Collect more coins to unlock.";
        return "Collect more Keys to unlock.";
    }

    string ProgressLabel(SkinDefinition skin)
    {
        if (SkinShop.UsesRelics(skin))
        {
            int cost = SkinShop.RelicCost(skin), coins = SkinShop.CoinCost(skin);
            string keys = $"{Mathf.Min(RelicWallet.Balance, cost)} / {cost} KEYS";
            return coins > 0 ? keys + $"  ·  {Mathf.Min(SkinShop.GetCoins(), coins):N0} / {coins:N0} COINS" : keys;
        }
        if (skin != null && skin.unlockMethod == SkinDefinition.UnlockMethod.RelicTokens) return "COMING SOON";
        if (skin != null && skin.unlockMethod == SkinDefinition.UnlockMethod.CollectionCompletion) return "7 LANDMARKS";
        return SkinShop.RequirementLabel(skin).ToUpperInvariant();
    }

    string NeedLabel(SkinDefinition skin)
    {
        if (SkinShop.UsesRelics(skin)) return "NEED " + SkinShop.KeysAndCoins(skin);
        if (skin != null && skin.unlockMethod == SkinDefinition.UnlockMethod.RelicTokens) return "COMING SOON";
        return SkinShop.ActionLabel(skin);
    }

    /// <summary>Details view (DON's 3 Nov mockup, one template for every outfit): the whole runner on a glowing platform,
    /// DRAG TO ROTATE, and a cream name card. Pinned to the top like the outfit page; the header Back returns to the outfits.</summary>
    void DrawDetails()
    {
        var draft = Find(draftSkin);
        var items = DesignLayer();
        float top = TopEdge;
        bool locked = !SkinShop.IsOwned(draft);

        var platform = MalolosUI.Img(items, "Platform", Chrome("Platform"), Color.white);
        platform.preserveAspect = true;
        MalolosUI.PlaceC(platform.rectTransform, 380, top + 728 + 85, 565, 170);

        // DON 8 Nov: the male runners looked like they floated over the platform. A soft contact shadow under their feet
        // grounds them; the female gowns already cover the platform and keep their look.
        if (!WardrobeSelection.IsFemale(draft))
        {
            var shadow = MalolosUI.Img(items, "FootShadow", Art.glow, new Color(0, 0, .03f, .95f));
            shadow.preserveAspect = false;
            MalolosUI.PlaceC(shadow.rectTransform, 380, top + 790, 280, 40);
        }
        // Full body, feet on the platform centre (top + 774).
        var raw = new GameObject("CharacterCloseUp", typeof(RectTransform), typeof(RawImage));
        raw.transform.SetParent(items, false);
        // Male soles sit a little lower so they stand on the platform, not on its back rim.
        float footDrop = WardrobeSelection.IsFemale(draft) ? 0 : 18;
        MalolosUI.PlaceC(raw.GetComponent<RectTransform>(), 380, top + 100 + 350 + footDrop, 760, 700);
        preview = raw.AddComponent<ProfileCharacterPreview>();
        preview.FrameFraction = DetailsFrame;
        preview.Initialize(draft, Catalog, draftHair == HeadwearSelection.SingkabanFlowers, viewingYaw);
        if (locked) raw.GetComponent<RawImage>().material = SilhouetteMaterial;
        if (draft != null && draft.UsesSetRewards && !SkinShop.IsVisualReady(draft))
            Label(items, "MODEL PENDING", 30, 380, top + 450, 400, 44, true, MalolosUI.Yellow);
        Header(items);

        // DRAG TO ROTATE between two gold bars.
        float dragY = top + 858;   // centred between the platform rim and the bottom of its side
        // Icon + text centred as one group on the platform, with the gold bars evenly either side (DON 8 Nov).
        var hint = MalolosUI.Text(items, "DRAG TO ROTATE", 28, TitleFont, Color.white, TextAlignmentOptions.Center);
        MalolosUI.Outlined(hint, .18f, .6f);
        float textW = hint.GetPreferredValues("DRAG TO ROTATE").x, groupW = 44 + 10 + textW, left = 380 - groupW * .5f;
        // The label bends with the platform's curved side (DON 8 Nov); the icon and bars sit on the same curve.
        const float arcX = 215, arcY = 44;   // a little stronger than the platform rim so the bend reads
        float textX = left + 54 + textW * .5f;
        MalolosUI.PlaceC(hint.rectTransform, textX, dragY, textW + 4, 40);
        var arc = hint.gameObject.AddComponent<TextArc>();
        arc.Configure(arcX, arcY, 0);   // arched around the text's own middle so it reads as a curve, not a slant
        float iconX = left + 22;
        var rotate = MalolosUI.Img(items, "RotateIcon", Chrome("Rotate"), Color.white); rotate.preserveAspect = true;
        MalolosUI.PlaceC(rotate.rectTransform, iconX, dragY - TextArc.Rise(iconX - textX, arcX, arcY), 44, 44);
        foreach (float x in new[] { left - 30, 380 + groupW * .5f + 30 })
        {
            var bar = MalolosUI.Img(items, "GoldBar", null, Gold).rectTransform;
            MalolosUI.PlaceC(bar, x, dragY - TextArc.Rise(x - textX, arcX, arcY), 3, 30);
        }

        // Cream card with a gold frame and sun.
        float cardTop = top + 911, cardH = 271, cardW = 719;
        var outer = MalolosUI.Img(items, "OutfitInfo", MalolosUI.Rounded, new Color32(16, 38, 98, 255));
        Radius(outer, 30);
        MalolosUI.PlaceC(outer.rectTransform, 380, cardTop + cardH * .5f, cardW, cardH);
        var rim = MalolosUI.Img(outer.rectTransform, "Rim", MalolosUI.Rounded, new Color32(226, 178, 58, 255));
        Radius(rim, 27); MalolosUI.Stretch(rim.rectTransform, 4);
        var cream = MalolosUI.Img(outer.rectTransform, "Cream", MalolosUI.Rounded, new Color32(250, 241, 222, 255));
        Radius(cream, 22); MalolosUI.Stretch(cream.rectTransform, 11);
        var sun = MalolosUI.Img(items, "Sun", Chrome("Sun"), Color.white); sun.preserveAspect = true;
        MalolosUI.PlaceC(sun.rectTransform, 380, cardTop + 2, 74, 74);

        var name = Label(outer.rectTransform, DisplayName(draftSkin).ToUpperInvariant(), 60, cardW * .5f, 67, cardW - 80, 70, true, new Color32(19, 38, 94, 255));
        name.fontStyle = FontStyles.Italic;
        var ribbon = MalolosUI.Img(outer.rectTransform, "Ribbon", Chrome("Ribbon"), Color.white);
        ribbon.preserveAspect = false;
        MalolosUI.PlaceC(ribbon.rectTransform, cardW * .5f, 120, 331, 36);
        Label(ribbon.rectTransform, OutfitKind(draft), 24, 165.5f, 18, 280, 32, false, Color.white);
        MalolosUI.PlaceC(MalolosUI.Img(outer.rectTransform, "Divider", null, new Color32(226, 178, 58, 160)).rectTransform, cardW * .5f, 150, cardW - 120, 2);
        string about = draft != null && !string.IsNullOrEmpty(draft.description) ? draft.description : "Your STI Malolos runner.";
        if (locked) about += "\n<b>Locked:</b> " + SkinShop.RequirementLabel(draft);
        var body = Label(outer.rectTransform, about, 24, cardW * .5f, 205, cardW - 90, 92, false, new Color32(19, 38, 94, 255));
        body.fontSizeMin = 15;

        if (Female && HeadwearSelection.Enabled)
        {
            // The female Flowers accessory stays available here.
            bool on = draftHair == HeadwearSelection.SingkabanFlowers;
            var flowers = Pill(items, "Flowers", 623, top + StageTop + 38, 206, 66, on ? Gold : new Color32(174, 243, 252, 255),
                on ? new Color32(255, 208, 58, 255) : new Color32(8, 62, 164, 255), 5,
                () => { draftHair = on ? HeadwearSelection.None : HeadwearSelection.SingkabanFlowers; Draw(); });
            Label(flowers, on ? "FLOWERS ON" : "FLOWERS", 28, 98, 28, 176, 44, true, on ? (Color)new Color32(14, 44, 110, 255) : Color.white);
        }
    }

    /// <summary>The ribbon under the outfit name.</summary>
    static string OutfitKind(SkinDefinition skin)
    {
        if (skin == null) return "Runner Outfit";
        if (skin.skinId == WardrobeSelection.MaleStudent || skin.skinId == WardrobeSelection.FemaleUniform) return "School Uniform";
        switch (skin.setId)
        {
            case "street": case "pe_mixamo": return "PE Uniform";
            case "festival": return "Cultural Festival Outfit";
            case "presidential": return "Historical Outfit";
            case "katipunero": return "Revolutionary Outfit";
            case "farmer": return "Traditional Farm Wear";
            case "barong": return "Formal Filipino Wear";
        }
        return skin.skinId == WardrobeSelection.FemaleSingkaban ? "Cultural Festival Outfit" : "Runner Outfit";
    }

    void ConfigureChrome()
    {
        // The full-screen classroom replaces the shared frame; only the shared Back button stays.
        Design.Find("TopBar").gameObject.SetActive(false);
        Design.Find("BottomBar").gameObject.SetActive(false);
        var backdrop = Design.Find("Backdrop").GetComponent<Image>();
        backdrop.sprite = null; backdrop.color = Navy;
        foreach (var t in Design.GetComponentsInChildren<TMP_Text>(true))
            if (t.text == Title) t.gameObject.SetActive(false);
        var back = Design.Find("Back") as RectTransform;
        if (back == null) return;
        MalolosUI.PlaceC(back, 71, TopEdge + HeaderH * .5f, 74, 74);
        foreach (var image in back.GetComponentsInChildren<Image>(true))
        {
            if (image.sprite == MalolosUI.Rounded) Radius(image, image.name == "Shine" ? 22 : 42);
            if (image.name == "Edge") image.color = new Color32(14, 74, 170, 255);
            else if (image.name == "Face") image.color = new Color32(150, 226, 255, 255);
            else if (image.name == "Inset") image.color = new Color32(24, 120, 240, 255);
        }
        var icon = back.Find("Face/Inset/Icon_back") as RectTransform;
        if (icon != null) MalolosUI.PlaceC(icon, 32, 31, 48, 48);

        // In Details the header Back returns to the outfit grid; otherwise it leaves the page.
        var button = back.GetComponent<Button>();
        if (button != null)
        {
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() => { AudioManager.Play(AudioManager.Sfx.ButtonBack); BackPressed(); });
        }
    }

    void BackPressed()
    {
        if (showDetails) { showDetails = false; Draw(); }
        else Close();
    }

    string DisplayName(string id)
    {
        if (id == WardrobeSelection.MaleStudent) return "Student (M)";
        if (id == WardrobeSelection.FemaleUniform) return "Student (F)";
        if (id == WardrobeSelection.FemaleSingkaban) return "Singkaban (F)";
        var skin = Find(id);
        return skin != null ? skin.displayName : "Student";
    }

    string Status(SkinDefinition skin)
    {
        if (skin == null) return "";
        if (skin.UsesSetRewards)
            return SkinShop.RequirementLabel(skin) + (!SkinShop.IsVisualReady(skin) ? "\nModel pending" : "");
        if (!SkinShop.IsOwned(skin)) return "Locked: " + SkinShop.RequirementLabel(skin);
        return Pending ? "Trying on - tap EQUIP to save." : "Equipped";
    }

    string Summary()
    {
        string hair = Female ? " / " + (draftHair == HeadwearSelection.None ? "No accessory" : "Flowers") : "";
        return DisplayName(draftSkin) + hair;
    }

    void Equip()
    {
        if (!Pending) return;
        var target = Find(draftSkin);
        // The Shop is power-ups only now, so locked outfits are bought right here. Relic outfits: UNLOCK asks first and only
        // unlocks; EQUIP is a separate tap afterwards (3 Nov relic economy).
        if (!SkinShop.IsOwned(target) && SkinShop.UsesRelics(target))
        {
            if (!SkinShop.CanAfford(target) || buyPrompt != null) return;
            var canvas = GetComponentInParent<Canvas>();
            int cost = SkinShop.RelicCost(target);
            void Buy()
            {
                buyPrompt = null;
                notice = SkinShop.TryPurchase(target) ? CharacterName(target) + " unlocked! Tap EQUIP to wear it." : "Purchase failed - nothing was spent.";
                Draw();
            }
            if (canvas == null) { Buy(); return; }
            int coinCost = SkinShop.CoinCost(target);
            string spend = coinCost > 0 ? $"Spend {cost} Heritage Keys and {coinCost:N0} coins on {CharacterName(target)}?\nYou have {RelicWallet.Balance} keys and {SkinShop.GetCoins():N0} coins."
                                        : $"Spend {cost} Heritage Keys on {CharacterName(target)}?\nYou have {RelicWallet.Balance}.";
            buyPrompt = ConfirmPopup.Show(canvas, "UNLOCK OUTFIT?", spend,
                "UNLOCK", "CANCEL", Buy, () => buyPrompt = null, false);
            return;
        }
        if (!SkinShop.IsOwned(target)) SkinShop.TryPurchase(target);
        if (!SkinShop.TryEquip(target)) { notice = "Not unlocked yet: " + SkinShop.RequirementLabel(target); Draw(); return; }
        if (!CloudSave.CanMutate) return;
        if (SkinShop.IsOwned(Find(femaleOutfit))) PlayerPrefs.SetString(OutfitKey, femaleOutfit);
        HeadwearSelection.Equip(draftHair);
        PlayerPrefs.Save(); CloudSave.ProgressChanged();
        notice = null;
        confirmationAge = 0;
        Draw();
    }

    /// <summary>DON's order (2 Nov): male uniform, female uniform, Singkaban crown girl, PE, then the other sets. Sets with no
    /// portrait and no model yet stay out until their art lands; of the two PE entries (same portrait) only the one the player can use is listed.</summary>
    List<string> OutfitIds()
    {
        var ids = new List<string> { WardrobeSelection.MaleStudent, WardrobeSelection.FemaleUniform, WardrobeSelection.FemaleSingkaban };
        string equippedId = SkinShop.GetEquippedId();
        bool Current(SkinDefinition s) => s.skinId == draftSkin || s.skinId == equippedId;
        var sets = Skins.FindAll(s => WardrobeSelection.IsMaleSet(s) && s.skinId != WardrobeSelection.MaleStudent);
        sets.RemoveAll(s => s.icon == null && !SkinShop.IsVisualReady(s) && !Current(s));
        var street = sets.Find(s => s.setId == "street");
        var mixamo = sets.Find(s => s.setId == "pe_mixamo");
        if (street != null && mixamo != null)
        {
            var spare = SkinShop.IsOwned(mixamo) ? street : mixamo;
            if (!Current(spare)) sets.Remove(spare);
        }
        string[] order = { "pe_mixamo", "street", "presidential", "festival", "barong", "katipunero", "farmer", "heneral_luna", "officer_1899", "del_pilar" };
        sets.Sort((a, b) => Rank(order, a.setId).CompareTo(Rank(order, b.setId)));
        foreach (var s in sets) ids.Add(s.skinId);
        ids.RemoveAll(id => Find(id) == null);
        return ids;
    }

    void Grid(Transform parent, float top, float height)
    {
        // The view is wider and taller than the tiles so the gold glow and the check badge are not clipped.
        const float viewW = 672, firstX = 121.7f, firstY = 14;
        var view = MalolosUI.Rect(parent, "MaleSetGrid");
        MalolosUI.PlaceC(view, 380, top + height * .5f, viewW, height);
        view.gameObject.AddComponent<RectMask2D>();
        var hit = view.gameObject.AddComponent<Image>(); hit.color = Color.clear;
        var entries = MalolosUI.Rect(view, "Sets");
        entries.anchorMin = entries.anchorMax = new Vector2(.5f, 1); entries.pivot = new Vector2(.5f, 1);
        var ids = OutfitIds();
        int rows = (ids.Count + 2) / 3;
        entries.sizeDelta = new Vector2(viewW, firstY + rows * tileH + (rows - 1) * gapY + 10);
        var scroll = view.gameObject.AddComponent<ScrollRect>();
        scroll.viewport = view; scroll.content = entries; scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Clamped; scroll.scrollSensitivity = 30;
        float maxScroll = Mathf.Max(0, entries.sizeDelta.y - height);
        entries.anchoredPosition = new Vector2(0, Mathf.Clamp(gridScrollY, 0, maxScroll));
        gridContent = entries;
        gridView = view; tileRoots.Clear(); tilePos.Clear();
        for (int i = 0; i < ids.Count; i++)
        {
            float x = firstX + (i % 3) * TileStepX, y = firstY + tileH * .5f + (i / 3) * (tileH + gapY);
            tilePos[ids[i]] = new Vector2(x, y);
            Tile(entries, ids[i], x, y);
        }
    }

    static int Rank(string[] order, string id) { int i = Array.IndexOf(order, id); return i < 0 ? order.Length : i; }

    void Tile(Transform parent, string id, float x, float y)
    {
        var skin = Find(id);
        bool selected = id == draftSkin, owned = SkinShop.IsOwned(skin), equipped = MenuProgress.Equipped(Skins)?.skinId == id;
        var tile = MalolosUI.Rect(parent, "Set_" + (skin != null && !string.IsNullOrEmpty(skin.setId) ? skin.setId : id));
        MalolosUI.PlaceC(tile, x, y, TileW, tileH);
        var hit = tile.gameObject.AddComponent<Image>(); hit.color = Color.clear;
        var button = tile.gameObject.AddComponent<Button>();
        button.transition = Selectable.Transition.None; button.targetGraphic = hit;
        button.onClick.AddListener(() =>
        {
            AudioManager.Play(AudioManager.Sfx.ButtonConfirm);
            selectionAge = 0; popSelection = true; notice = null; if (draftSkin != id) resetYaw = true; previousDraft = draftSkin; selectionOnly = true; draftSkin = id;
            if (WardrobeSelection.IsFemale(skin)) femaleOutfit = id; else draftHair = HeadwearSelection.None;
            Draw();
        });
        tile.gameObject.AddComponent<PressPop>();
        tileRoots[id] = tile;
        if (selected && popSelection) popTile = tile;

        if (selected)
        {
            var halo = MalolosUI.Img(tile, "SelectedGlow", MalolosUI.Rounded, new Color(1f, .82f, .25f, .5f));
            Radius(halo, 22);
            MalolosUI.Stretch(halo.rectTransform, -5);
        }
        var border = MalolosUI.Img(tile, "Border", MalolosUI.Rounded, selected ? Gold : equipped ? MalolosUI.YellowLight : TileRim);
        Radius(border, 18);
        MalolosUI.Stretch(border.rectTransform);

        // The portrait art is square with its own frame: fit its width, crop that frame, keep head to chest like the mockup.
        float inset = selected ? 5 : 4, innerW = TileW - inset * 2;
        var window = MalolosUI.Img(tile, "PortraitWindow", MalolosUI.Rounded, Color.white);
        Radius(window, 18 - inset);
        MalolosUI.Stretch(window.rectTransform, inset);
        window.gameObject.AddComponent<Mask>().showMaskGraphic = false;
        var sprite = skin != null && skin.icon != null ? skin.icon : Art.runnerStudent;
        bool visible = owned && SkinShop.IsVisualReady(skin);
        // Dimmed, not blacked out: the player should still see what they are unlocking next (DON 1 Nov).
        var image = MalolosUI.Img(window.rectTransform, "Thumb", sprite, visible ? Color.white : new Color(.42f, .5f, .68f, 1));
        image.preserveAspect = false;
        float artW = innerW * 1.14f, artH = artW * sprite.rect.height / sprite.rect.width;
        MalolosUI.PlaceC(image.rectTransform, innerW * .5f, artH * .5f - artH * .06f, artW, artH);
        if (!owned)
        {
            var padlock = MalolosUI.Img(tile, "Lock", Chrome("Lock"), Color.white); padlock.preserveAspect = true;
            MalolosUI.PlaceC(padlock.rectTransform, TileW - 30, tileH - 30, 36, 36);
        }
        if (equipped)
        {
            var badge = MalolosUI.Img(tile, "EquippedBadge", Art.check, Color.white); badge.preserveAspect = true;
            MalolosUI.PlaceC(badge.rectTransform, TileW - 14, 12, 46, 46);
        }
    }

    void OnDestroy()
    {
        if (preview != null) preview.DisposePreview();
    }

    protected override void Update()
    {
        if (showDetails && Input.GetKeyDown(KeyCode.Escape)) { BackPressed(); return; }
        base.Update();
        float dt = Mathf.Min(Time.unscaledDeltaTime, .05f);
        selectionAge += dt; confirmationAge += dt;
        if (popTile != null) popTile.localScale = Vector3.one * (1 + .055f * Mathf.Sin(Mathf.Clamp01(selectionAge / .28f) * Mathf.PI));
        if (equipButton != null) equipButton.localScale = Vector3.one * (1 + .035f * Mathf.Sin(Mathf.Clamp01(confirmationAge / .35f) * Mathf.PI));
    }

    TMP_Text Label(Transform parent, string text, float size, float x, float y, float w, float h, bool bold = true, Color? color = null)
    {
        var t = MalolosUI.Text(parent, text, size, bold ? TitleFont : BodyFont, color ?? MalolosUI.Ink, TextAlignmentOptions.Center);
        t.enableAutoSizing = true; t.fontSizeMin = size * .6f; t.fontSizeMax = size;
        t.textWrappingMode = TextWrappingModes.Normal;
        MalolosUI.PlaceC(t.rectTransform, x, y, w, h);
        return t;
    }
}
