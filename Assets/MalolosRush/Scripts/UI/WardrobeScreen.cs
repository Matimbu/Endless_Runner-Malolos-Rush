using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Runner Outfits: local draft choices are committed only by EQUIP.
/// Layout follows DON's 25 Oct mockup: stage with name plate, glass selection panel, About card.</summary>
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
    string draftSkin, femaleOutfit, draftHair;
    bool showDetails;
    RectTransform page, gridContent;
    float gridScrollY;
    string notice;
    ProfileCharacterPreview preview;
    float viewingYaw;
    RectTransform gridView;                       // the outfit grid is kept between taps; only the two affected tiles are redrawn
    bool selectionOnly;
    string previousDraft;
    readonly Dictionary<string, RectTransform> tileRoots = new();
    readonly Dictionary<string, Vector2> tilePos = new();
    bool resetYaw;
    RectTransform popTile, equipButton;
    float selectionAge = 1, confirmationAge = 1;
    bool popSelection;
    Texture2D floorTexture;
    Sprite floorSprite;
    const string OutfitKey = "MalolosRush.FemaleOutfit";
    static readonly Color GlassPanel = new Color(.07f, .13f, .29f, .97f);
    static readonly Color GlassPlate = new Color(.09f, .17f, .35f, .93f);

    protected override void BuildContent()
    {
        // DON 25 Oct mockup: the classroom behind the runner (cream studio if the art is missing).
        if (MenuPresentation.Art != null && MenuPresentation.Art.classroomBackdrop != null)
            MenuPresentation.Backdrop(Design, MenuPresentation.Art.classroomBackdrop);
        else
        {
            var backdrop = Design.Find("Backdrop").GetComponent<Image>();
            backdrop.sprite = null; backdrop.color = new Color32(247, 246, 238, 255);
        }
        ConfigureChrome();
        if (Application.isPlaying) SkinShop.ClaimEligibleCollections(Skins);
        ReadEquipped();
        // First open (or after leaving ME): the HD outfit models are not loaded yet. Show a quick loading cover, load them
        // properly, then build the page, so the player sees a calm screen instead of a frozen one.
        if (Application.isPlaying && !SkinPreviewPreload.Warm) StartCoroutine(OpenWithVeil());
        else { Draw(); if (Application.isPlaying) SkinPreviewPreload.Begin(Skins); }
    }

    System.Collections.IEnumerator OpenWithVeil()
    {
        var veil = MalolosUI.Img(Content, "LoadVeil", null, new Color32(247, 246, 238, 255), true).rectTransform;
        MalolosUI.Stretch(veil);
        var label = MalolosUI.Text(veil, "GETTING OUTFITS READY...", 40, TitleFont, MalolosUI.Ink);
        MalolosUI.PlaceC(label.rectTransform, 350f, ContentH * .45f, 640f, 70f);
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

    void Draw()
    {
        bool reuseGrid = selectionOnly && !showDetails && gridView != null;
        selectionOnly = false;
        if (reuseGrid) gridView.SetParent(Content, false);   // keep it out of the page that is about to be destroyed
        if (preview != null) { viewingYaw = resetYaw ? 0f : preview.Yaw; preview.DisposePreview(); }
        resetYaw = false;   // a newly picked outfit always starts facing front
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
        float totalHeight = ContentH + 108;
        float panelH = 360, dockH = 104;
        float panelTop = totalHeight - dockH - panelH - 18;
        var items = MalolosUI.Rect(page, "WardrobeContent");
        MalolosUI.PlaceC(items, 350, totalHeight * .5f, 700, totalHeight);
        var draft = Find(draftSkin);
        bool ready = SkinShop.IsVisualReady(draft);

        var plate = MalolosUI.Img(items, "SubtitlePlate", MalolosUI.Rounded, GlassPlate).rectTransform;
        MalolosUI.PlaceC(plate, 350, 22, 420, 40);
        Label(plate, "Change Your Runner's Style", 21, 210, 20, 400, 34, false, Color.white);

        // Stage: character on a round stand, outfit name plate below it.
        float stageTop = 50, stageHeight = panelTop - stageTop - 8;
        var stage = MalolosUI.Rect(items, "DressingRoom");
        MalolosUI.PlaceC(stage, 350, stageTop + stageHeight * .5f, 520, stageHeight);
        float floorY = stageHeight - 42;
        Oval(stage, "PlatformEdge", 260, floorY + 12, 380, 48, new Color32(18, 40, 72, 255));
        Oval(stage, "PlatformGoldRim", 260, floorY + 4, 376, 38, MalolosUI.YellowDark);
        Oval(stage, "PlatformTop", 260, floorY, 346, 32, new Color32(240, 243, 247, 255));
        var raw = new GameObject("CharacterPreview", typeof(RectTransform), typeof(RawImage));
        raw.transform.SetParent(stage, false);
        MalolosUI.PlaceC(raw.GetComponent<RectTransform>(), 260, (stageHeight - 30) * .5f, 520, stageHeight - 30);
        preview = raw.AddComponent<ProfileCharacterPreview>();
        preview.Initialize(draft, Catalog, draftHair == HeadwearSelection.SingkabanFlowers, viewingYaw);
        if (draft != null && draft.UsesSetRewards && !ready)
        {
            var silhouette = MalolosUI.Img(stage, "PendingSetSilhouette", Art.runnerStudent, new Color(.04f, .12f, .24f, .8f));
            MalolosUI.PlaceC(silhouette.rectTransform, 260, stageHeight * .42f, 260, Mathf.Max(100, stageHeight - 160));
            Label(stage, "MODEL PENDING", 26, 260, stageHeight * .2f, 400, 40, true, MalolosUI.Yellow);
        }
        var name = MalolosUI.Img(stage, "OutfitNamePlate", MalolosUI.Rounded, GlassPlate).rectTransform;
        MalolosUI.PlaceC(name, 260, stageHeight - 118, 330, 76);
        Label(name, "OUTFIT: " + DisplayName(draftSkin).ToUpperInvariant(), 28, 165, 24, 312, 36, true, Color.white);
        Label(name, ShortDescription(draft), 18, 165, 56, 312, 26, false, new Color(.85f, .92f, 1f));
        Label(stage, "DRAG TO ROTATE", 18, 260, floorY + 4, 200, 30, true, MalolosUI.Ink);
        TurnButton(stage, "TurnLeft", "<", 54, floorY, -45);
        TurnButton(stage, "TurnRight", ">", 466, floorY, 45);
        var reset = CustomizeUI.Button(items, "ResetDraft", false, out var rf, () => { ReadEquipped(); notice = "Draft reset"; Draw(); });
        MalolosUI.PlaceC(reset, 646, 82, 98, 50);
        Label(rf, "RESET", 22, 44, 19, 90, 33, true, Color.white);
        reset.GetComponent<Button>().interactable = Pending;
        if (Female)
        {
            // The female Flowers exception stays as a toggle on the stage.
            bool on = draftHair == HeadwearSelection.SingkabanFlowers;
            var flowers = CustomizeUI.Button(items, "Flowers", on, out var ff, () =>
            { draftHair = on ? HeadwearSelection.None : HeadwearSelection.SingkabanFlowers; notice = null; Draw(); });
            MalolosUI.PlaceC(flowers, 66, 96, 112, 100);
            CustomizeUI.Symbol(ff, "hair", 50, 34, 50, on ? MalolosUI.Ink : Color.white);
            Label(ff, on ? "FLOWERS ON" : "FLOWERS", 15, 50, 76, 100, 28, true, on ? MalolosUI.Ink : Color.white);
        }

        // Glass selection panel: 3-wide grid on the left, About card on the right.
        var panel = MalolosUI.Img(items, "SelectionPanel", MalolosUI.Rounded, GlassPanel).rectTransform;
        MalolosUI.PlaceC(panel, 350, panelTop + panelH * .5f, 716, panelH);
        Label(items, "OUTFIT SELECTION", 26, 170, panelTop + 30, 300, 36, true, Color.white);
        Label(items, $"RELIC TOKENS: {RelicWallet.Balance}", 22, 560, panelTop + 30, 260, 34, true, MalolosUI.Yellow);
        if (reuseGrid)
        {
            gridView.SetParent(items, false);
            gridContent = gridView.Find("Sets") as RectTransform;
            foreach (var id in previousDraft == draftSkin ? new[] { draftSkin } : new[] { previousDraft, draftSkin })
                if (id != null && tileRoots.TryGetValue(id, out var old) && tilePos.TryGetValue(id, out var pos))
                { Destroy(old.gameObject); Tile(gridContent, id, pos.x, pos.y); }
        }
        else Grid(items, panelTop + 56, panelH - 70);
        var about = MalolosUI.Img(items, "AboutOutfit", MalolosUI.Rounded, new Color(.12f, .2f, .38f, .95f)).rectTransform;
        MalolosUI.PlaceC(about, 590, panelTop + 56 + (panelH - 70) * .5f, 212, panelH - 74);
        Label(about, "ABOUT THIS OUTFIT:", 19, 106, 24, 196, 30, true, MalolosUI.Yellow);
        string aboutText = (draft != null && !string.IsNullOrEmpty(draft.description) ? draft.description : "Your STI Malolos runner.")
            + "\n\n" + Status(draft);
        var body = MalolosUI.Text(about, aboutText, 18, BodyFont, Color.white, TextAlignmentOptions.TopLeft);
        body.enableAutoSizing = true; body.fontSizeMin = 13; body.fontSizeMax = 18; body.textWrappingMode = TextWrappingModes.Normal;
        MalolosUI.PlaceC(body.rectTransform, 106, 44 + (panelH - 120) * .5f, 190, panelH - 120);
        popSelection = false;

        // Dock: EQUIP OUTFIT and DETAILS / CODEX.
        var equip = CustomizeUI.Button(page, "Equip", true, out var ef, Equip);
        equipButton = equip;
        MalolosUI.PlaceC(equip, 236, totalHeight - 52, 452, 88);
        CustomizeUI.Symbol(ef, "hanger", 60, 38, 60, MalolosUI.Ink);
        bool buy = draft != null && !SkinShop.IsOwned(draft);
        Label(ef, !ready ? "MODEL PENDING" : buy ? SkinShop.ActionLabel(draft) : Pending ? "EQUIP OUTFIT" : "EQUIPPED", 38, 250, 38, 320, 64);
        equip.GetComponent<Button>().interactable = Pending && (SkinShop.CanEquip(draft) || (buy && SkinShop.CanAfford(draft)));
        var details = CustomizeUI.Button(page, "Details", false, out var df, () => { showDetails = !showDetails; Draw(); });
        MalolosUI.PlaceC(details, 590, totalHeight - 52, 232, 88);
        CustomizeUI.Symbol(df, "list", 32, 38, 40, Color.white);
        Label(df, "DETAILS / CODEX", 22, 126, 38, 150, 60, true, Color.white);
        if (notice != null) Label(page, notice, 19, 350, totalHeight - 110, 680, 28, false, MalolosUI.SkyDark);
    }

    /// <summary>Dedicated Details window: close-up model, its story, and one BACK to the outfit selection.</summary>
    void DrawDetails()
    {
        float totalHeight = ContentH + 108;
        var draft = Find(draftSkin);
        var items = MalolosUI.Rect(page, "DetailsContent");
        MalolosUI.PlaceC(items, 350, totalHeight * .5f, 700, totalHeight);
        float infoH = 250, dockH = 104;
        float stageH = totalHeight - dockH - infoH - 30;

        var raw = new GameObject("CharacterCloseUp", typeof(RectTransform), typeof(RawImage));
        raw.transform.SetParent(items, false);
        MalolosUI.PlaceC(raw.GetComponent<RectTransform>(), 350, 10 + stageH * .5f, 680, stageH);
        preview = raw.AddComponent<ProfileCharacterPreview>();
        preview.CloseUp = true;
        preview.Initialize(draft, Catalog, draftHair == HeadwearSelection.SingkabanFlowers, viewingYaw);
        if (draft != null && draft.UsesSetRewards && !SkinShop.IsVisualReady(draft))
            Label(items, "MODEL PENDING", 30, 350, stageH * .5f, 400, 44, true, MalolosUI.Yellow);
        Label(items, "DRAG TO ROTATE", 18, 350, stageH - 6, 220, 30, true, MalolosUI.Ink);

        var card = MalolosUI.Img(items, "OutfitInfo", MalolosUI.Rounded, GlassPanel).rectTransform;
        MalolosUI.PlaceC(card, 350, stageH + 20 + infoH * .5f, 680, infoH);
        Label(card, DisplayName(draftSkin).ToUpperInvariant(), 34, 340, 34, 640, 46, true, MalolosUI.Yellow);
        string about = (draft != null && !string.IsNullOrEmpty(draft.description) ? draft.description : "Your STI Malolos runner.")
            + "\n\n" + Status(draft);
        var body = MalolosUI.Text(card, about, 21, BodyFont, Color.white, TextAlignmentOptions.TopLeft);
        body.enableAutoSizing = true; body.fontSizeMin = 14; body.fontSizeMax = 21; body.textWrappingMode = TextWrappingModes.Normal;
        MalolosUI.PlaceC(body.rectTransform, 340, 66 + (infoH - 86) * .5f, 630, infoH - 86);

        var back = CustomizeUI.Button(page, "DetailsBack", true, out var bf, () => { showDetails = false; Draw(); });
        MalolosUI.PlaceC(back, 350, totalHeight - 52, 452, 88);
        Label(bf, "BACK TO OUTFITS", 34, 226, 38, 420, 64);
    }

    void ConfigureChrome()
    {
        Design.Find("TopBar").GetComponent<Image>().color = MalolosUI.SkyDark;
        Design.Find("BottomBar").gameObject.SetActive(false);
        // "RUNNER OUTFITS" is longer than the old title; let it shrink before the coin pill.
        foreach (var t in Design.GetComponentsInChildren<TMP_Text>(true))
            if (t.text == Title) { t.fontSizeMin = 26; t.rectTransform.sizeDelta = new Vector2(290, t.rectTransform.sizeDelta.y); }
    }

    string DisplayName(string id)
    {
        if (id == WardrobeSelection.MaleStudent) return "Student (M)";
        if (id == WardrobeSelection.FemaleUniform) return "Student (F)";
        if (id == WardrobeSelection.FemaleSingkaban) return "Singkaban (F)";
        var skin = Find(id);
        return skin != null ? skin.displayName : "Student";
    }

    static string ShortDescription(SkinDefinition skin)
    {
        if (skin == null || string.IsNullOrEmpty(skin.description)) return "";
        string d = skin.description; int cut = d.IndexOfAny(new[] { '.', ',' });
        return cut > 0 ? d.Substring(0, cut) : d;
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
        // The Shop is power-ups only now, so locked outfits are bought right here.
        if (!SkinShop.IsOwned(target)) SkinShop.TryPurchase(target);
        if (!SkinShop.TryEquip(target)) { notice = "Not unlocked yet: " + SkinShop.RequirementLabel(target); Draw(); return; }
        if (SkinShop.IsOwned(Find(femaleOutfit))) PlayerPrefs.SetString(OutfitKey, femaleOutfit);
        HeadwearSelection.Equip(draftHair);
        PlayerPrefs.Save();
        notice = "Look equipped!";
        confirmationAge = 0;
        Draw();
    }

    void Grid(Transform parent, float top, float height)
    {
        var view = MalolosUI.Rect(parent, "MaleSetGrid");
        MalolosUI.PlaceC(view, 240, top + height * .5f, 470, height);
        view.gameObject.AddComponent<RectMask2D>();
        var hit = view.gameObject.AddComponent<Image>(); hit.color = Color.clear;
        var entries = MalolosUI.Rect(view, "Sets");
        entries.anchorMin = entries.anchorMax = new Vector2(.5f, 1); entries.pivot = new Vector2(.5f, 1);
        // Student M and F first, then the female Singkaban and every full male set.
        var ids = new List<string> { WardrobeSelection.MaleStudent, WardrobeSelection.FemaleUniform, WardrobeSelection.FemaleSingkaban };
        var sets = Skins.FindAll(s => WardrobeSelection.IsMaleSet(s) && s.skinId != WardrobeSelection.MaleStudent);
        string[] order = { "street", "presidential", "heneral_luna", "officer_1899", "del_pilar", "festival", "farmer", "katipunero", "barong" };
        sets.Sort((a, b) => Rank(order, a.setId).CompareTo(Rank(order, b.setId)));
        foreach (var s in sets) ids.Add(s.skinId);
        ids.RemoveAll(id => Find(id) == null);
        entries.sizeDelta = new Vector2(456, ((ids.Count + 2) / 3) * 162 + 8);
        var scroll = view.gameObject.AddComponent<ScrollRect>();
        scroll.viewport = view; scroll.content = entries; scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Clamped; scroll.scrollSensitivity = 30;
        float maxScroll = Mathf.Max(0, entries.sizeDelta.y - height);
        entries.anchoredPosition = new Vector2(0, Mathf.Clamp(gridScrollY, 0, maxScroll));
        gridContent = entries;
        gridView = view; tileRoots.Clear(); tilePos.Clear();
        for (int i = 0; i < ids.Count; i++) { float x = 76 + (i % 3) * 152, y = 78 + (i / 3) * 162; tilePos[ids[i]] = new Vector2(x, y); Tile(entries, ids[i], x, y); }
    }

    static int Rank(string[] order, string id) { int i = Array.IndexOf(order, id); return i < 0 ? order.Length : i; }

    void Tile(Transform parent, string id, float x, float y)
    {
        var skin = Find(id);
        bool selected = id == draftSkin, owned = SkinShop.IsOwned(skin), equipped = SkinShop.GetEquippedId() == id;
        var tile = CustomizeUI.Button(parent, "Set_" + (skin != null && !string.IsNullOrEmpty(skin.setId) ? skin.setId : id), selected, out var face,
            () =>
            {
                selectionAge = 0; popSelection = true; notice = null; if (draftSkin != id) resetYaw = true; previousDraft = draftSkin; selectionOnly = true; draftSkin = id;
                if (WardrobeSelection.IsFemale(skin)) femaleOutfit = id; else draftHair = HeadwearSelection.None;
                Draw();
            });
        MalolosUI.PlaceC(tile, x, y, 142, 150);
        tileRoots[id] = tile;
        if (selected && popSelection) popTile = tile;
        Label(face, DisplayName(id).ToUpperInvariant(), 17, 66, 18, 124, 28, true, selected ? MalolosUI.Ink : Color.white);
        bool visible = owned && SkinShop.IsVisualReady(skin);
        var thumb = skin != null && skin.icon != null ? skin.icon : Art.runnerStudent;
        var img = MalolosUI.Img(face, "Thumb", thumb, visible || skin == null || skin.icon != null ? Color.white : new Color(.03f, .09f, .2f, 1));
        img.preserveAspect = true;
        MalolosUI.PlaceC(img.rectTransform, 66, 72, 96, 80);
        if (!owned) MalolosUI.PlaceC(MalolosUI.Img(face, "Lock", Art.lockIcon, Color.white).rectTransform, 116, 120, 28, 28);
        string state = skin != null && skin.ownedByDefault && !WardrobeSelection.IsFemale(skin) ? "STARTING SET" : !owned ? "" : equipped ? "" : "OWNED";
        if (equipped) state = (state.Length > 0 ? state + "\n" : "") + "[EQUIPPED]";
        if (state.Length > 0) Label(face, state, 13, 66, 124, 124, 34, true, selected ? MalolosUI.Ink : MalolosUI.YellowLight);
    }

    void TurnButton(Transform parent, string name, string label, float x, float y, float angle)
    {
        var button = CustomizeUI.Button(parent, name, false, out var face, () => preview.Turn(angle));
        MalolosUI.PlaceC(button, x, y, 60, 60);
        MalolosUI.Fill(MalolosUI.Outlined(MalolosUI.Text(face, label, 40, TitleFont, Color.white), .2f, 0));
    }

    void OnDestroy()
    {
        if (preview != null) preview.DisposePreview();
        if (floorSprite != null) { if (Application.isPlaying) Destroy(floorSprite); else DestroyImmediate(floorSprite); }
        if (floorTexture != null) { if (Application.isPlaying) Destroy(floorTexture); else DestroyImmediate(floorTexture); }
    }

    void Oval(Transform parent, string name, float x, float y, float w, float h, Color color)
    {
        if (floorSprite == null)
        {
            floorTexture = new Texture2D(64, 64, TextureFormat.RGBA32, false);
            floorTexture.name = "ME floor ellipse"; floorTexture.hideFlags = HideFlags.DontSave;
            floorTexture.wrapMode = TextureWrapMode.Clamp;
            var pixels = new Color[64 * 64];
            for (int py = 0; py < 64; py++)
                for (int px = 0; px < 64; px++)
                {
                    float radius = new Vector2(px - 31.5f, py - 31.5f).magnitude;
                    pixels[py * 64 + px] = new Color(1, 1, 1, Mathf.Clamp01(31.5f - radius));
                }
            floorTexture.SetPixels(pixels); floorTexture.Apply();
            floorSprite = Sprite.Create(floorTexture, new Rect(0, 0, 64, 64), new Vector2(.5f, .5f), 64);
            floorSprite.hideFlags = HideFlags.DontSave;
        }
        var img = MalolosUI.Img(parent, name, floorSprite, color);
        img.type = Image.Type.Simple; img.preserveAspect = false;
        MalolosUI.PlaceC(img.rectTransform, x, y, w, h);
    }

    protected override void Update()
    {
        base.Update();
        float dt = Mathf.Min(Time.unscaledDeltaTime, .05f);
        selectionAge += dt; confirmationAge += dt;
        if (popTile != null) popTile.localScale = Vector3.one * (1 + .055f * Mathf.Sin(Mathf.Clamp01(selectionAge / .28f) * Mathf.PI));
        if (equipButton != null) equipButton.localScale = Vector3.one * (1 + .035f * Mathf.Sin(Mathf.Clamp01(confirmationAge / .35f) * Mathf.PI));
    }

    void Label(Transform parent, string text, float size, float x, float y, float w, float h, bool bold = true, Color? color = null)
    {
        var t = MalolosUI.Text(parent, text, size, bold ? TitleFont : BodyFont, color ?? MalolosUI.Ink, TextAlignmentOptions.Center);
        t.enableAutoSizing = true; t.fontSizeMin = size * .75f; t.fontSizeMax = size;
        t.textWrappingMode = TextWrappingModes.Normal;
        MalolosUI.PlaceC(t.rectTransform, x, y, w, h);
    }
}
