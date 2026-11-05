using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>ME profile hub. Customization opens a separate draft-based dressing page.</summary>
public sealed class PlayerProfileScreen : MenuScreen
{
    public List<SkinDefinition> Skins = new();
    public SkinCatalog Catalog;
    public int RelicsFound, RelicsTotal;
    public Action OnScores, OnShop, OnMissions, OnAlbum, OnReopen;
    protected override string Title => "ME";
    const float PortraitZoom = 1.6f, PortraitTop = 0f;
    protected override bool CompactFrame => true;
    TMP_Text playerNameLabel, initialLabel, nameValidation;
    RectTransform nameModal, nameCard;
    TMP_InputField nameInput;
    Button saveNameButton, editNameButton;
    CanvasGroup nameBackgroundGroup;

    bool toWardrobe;
    // The outfit previews stay loaded between runs (no reload after Game Over); only the big preview texture is freed.
    void OnDestroy() { if (!toWardrobe) ProfileCharacterPreview.ReleaseSharedTexture(); }

    protected override void BuildContent()
    {
        if (MenuPresentation.Art != null) MenuPresentation.Backdrop(Design, MenuPresentation.Art.meBackdrop);
        var items = MalolosUI.Rect(Content, "ProfileContent");
        float fit = Mathf.Min(1, ContentH / 1000f);
        // Top-anchored under the header; extra height on tall phones stays below the content.
        MalolosUI.PlaceC(items, 350, 500 * fit + 12f, 700, 1000);
        items.localScale = Vector3.one * fit;

        // DON 26 Oct mockup: photo + name card, Personal Best, Achievement Badge (soon), Edit Name,
        // four tiles and a wide Malolos Map button. Coordinates are the mockup scaled to 700 wide.
        var navy = new Color32(14, 38, 92, 255);
        var card = MalolosUI.Chunky(items, "ProfileCard", navy, MalolosUI.YellowDark, out var face, 10, 5, null, false);
        Ring(face, MalolosUI.Yellow, navy, 8f, 14f);
        MalolosUI.PlaceC(card, 350, 228, 656, 455);
        string name = ScoreDatabase.CleanName(ScoreDatabase.LastName);
        initialLabel = null;

        MalolosUI.PlaceC(MalolosUI.Img(face, "PhotoInk", MalolosUI.Rounded, MalolosUI.Ink).rectTransform, 173, 184, 322, 340);
        MalolosUI.PlaceC(MalolosUI.Img(face, "PhotoGold", MalolosUI.Rounded, MalolosUI.Yellow).rectTransform, 173, 184, 316, 334);
        var photo = MalolosUI.Img(face, "SchoolPhotoWindow", MalolosUI.Rounded, Color.white);
        MalolosUI.PlaceC(photo.rectTransform, 173, 184, 306, 324);
        photo.gameObject.AddComponent<Mask>().showMaskGraphic = false;
        if (MenuPresentation.Art != null && MenuPresentation.Art.schoolPhoto != null)
        {
            var school = MalolosUI.Img(photo.transform, "School", MenuPresentation.Art.schoolPhoto, Color.white);
            float scale = Mathf.Max(306f / school.sprite.rect.width, 324f / school.sprite.rect.height);
            MalolosUI.PlaceC(school.rectTransform, 153, 162, school.sprite.rect.width * scale, school.sprite.rect.height * scale);
            school.preserveAspect = false;
        }
        var portrait = MalolosUI.Img(photo.transform, "RunnerPhoto", MenuPresentation.CurrentPhoto, Color.white);
        // Chest-up crop for every skin: the photo is scaled up from the top, the window mask trims the rest.
        var pr = portrait.rectTransform; pr.anchorMin = pr.anchorMax = new Vector2(.5f, 1f); pr.pivot = new Vector2(.5f, 1f);
        pr.sizeDelta = new Vector2(306f * PortraitZoom, 324f * PortraitZoom); pr.anchoredPosition = new Vector2(0f, PortraitTop); portrait.preserveAspect = true;

        var tag = MenuPresentation.Paper(face, "SchoolTag", out var tagFace);
        MalolosUI.PlaceC(tag, 66, 52, 88, 48).localEulerAngles = new Vector3(0, 0, 8);
        Text(tagFace, "STI\nMalolos", 14, 42, 23, 76, 40, false, MalolosUI.GreyDark);
        MalolosUI.PlaceC(MalolosUI.Img(face, "NamePlateInk", MalolosUI.Rounded, MalolosUI.Ink).rectTransform, 173, 398, 322, 62);
        MalolosUI.PlaceC(MalolosUI.Img(face, "NamePlate", MalolosUI.Rounded, new Color(1f, .97f, .9f)).rectTransform, 173, 398, 316, 56);
        playerNameLabel = Text(face, name.ToUpperInvariant(), 36, 175, 398, 230, 48, true, MalolosUI.Ink);
        var pencil = MalolosUI.Img(face, "NamePencil", Icon("Icon_Pencil"), Color.white, true);
        MalolosUI.PlaceC(pencil.rectTransform, 284, 398, 34, 34);
        MalolosUI.Clickable(pencil, OpenNameEditor);

        // 3 Nov: right column fills the card beside the photo (ACCOUNT button removed - sign-in lives in Settings).
        var best = MalolosUI.Card(face, "BestScore", new Color(1f, .97f, .9f), out var bestFace);
        MalolosUI.PlaceC(best, 492, 117, 296, 190);
        MalolosUI.PlaceC(MalolosUI.Img(bestFace, "Trophy", Art.trophy, Color.white).rectTransform, 62, 95, 90, 90);
        Text(bestFace, "PERSONAL BEST", 24, 190, 62, 200, 32, true, MalolosUI.Ink);
        Text(bestFace, MenuProgress.BestScore().ToString("N0"), 48, 190, 122, 200, 64, true, MalolosUI.Ink);

        var badge = MalolosUI.Chunky(face, "AchievementBadge", new Color32(20, 52, 112, 255), new Color32(40, 110, 220, 255), out var badgeFace, 6, 4, null, false);
        MalolosUI.PlaceC(badge, 492, 328, 296, 204);
        badgeFace.Find("Gloss").gameObject.SetActive(false);
        Ring(badgeFace, new Color32(60, 140, 255, 255), new Color32(20, 52, 112, 255), 0f, 5f);
        MalolosUI.PlaceC(MalolosUI.Img(badgeFace, "Medal", Art.star, Color.white).rectTransform, 62, 102, 92, 92);
        var badgeTitle = Text(badgeFace, "ACHIEVEMENT\nBADGE", 24, 196, 76, 160, 60, true, Color.white);
        MalolosUI.Outlined(badgeTitle, .18f, .4f);
        var soon = MalolosUI.Img(badgeFace, "Soon", MalolosUI.Rounded, new Color(1, 1, 1, .2f)).rectTransform;
        MalolosUI.PlaceC(soon, 196, 140, 130, 30);
        Text(soon, "COMING SOON", 15, 65, 15, 124, 26, true, new Color(.85f, .92f, 1f));

        // Exactly three feature buttons: PROFILE & CUSTOMIZE full width, POWER-UPS and LEADERBOARDS side by side.
        Tile(items, "Customize", "PROFILE & CUSTOMIZE", Resources.Load<Sprite>("HeritageMuseum_v01/Chrome/Icon_Outfits_Hanger") ?? Icon("Icon_Swap"), MalolosUI.Yellow, MalolosUI.YellowDark, true, 350, 565, 656, 170, OpenCustomize);
        Tile(items, "PowerUps", "POWER-UPS", Art.PowerUp(PowerUpType.CoinMagnet), MalolosUI.Red, MalolosUI.RedDark, false, 183, 757, 321, 180, () => Leave(OnShop));
        Tile(items, "HighScores", "LEADER-\nBOARDS", Art.trophy, MalolosUI.Green, MalolosUI.GreenDark, false, 517, 757, 321, 180, () => OnScores?.Invoke());   // popup: the profile stays open behind it
        MuseumPass(items, 947f);
    }

    /// <summary>Small secondary strip: real museum progress from the relic catalogue (no invented numbers).</summary>
    void MuseumPass(Transform parent, float y)
    {
        var navy = new Color32(14, 38, 92, 255);
        var strip = MalolosUI.Chunky(parent, "MuseumPass", navy, new Color32(40, 110, 220, 255), out var sf, 6, 4, null, false);
        MalolosUI.PlaceC(strip, 350, y, 656, 112);
        sf.Find("Gloss").gameObject.SetActive(false);
        Ring(sf, new Color32(60, 140, 255, 255), navy, 0f, 4f);
        Text(sf, "STUDENT MUSEUM PASS", 20, 328, 20, 400, 28, true, MalolosUI.Yellow);

        var catalog = RelicAlbumCatalog.Load();
        int unlocked = catalog != null ? catalog.DiscoveredCount : 0, landmarks = catalog != null && catalog.sets != null ? catalog.sets.Length : 0;
        string next = "All unlocked";
        if (catalog != null && catalog.sets != null)
            foreach (var set in catalog.sets)
                if (set != null && !RelicAlbumProgress.IsUnlocked(set)) { next = set.landmarkName; break; }
        string[] labels = { "RELICS", "COLLECTIONS", "NEXT UNLOCK" };
        string[] values = { RelicsFound + "/" + RelicsTotal, landmarks > 0 ? unlocked + "/" + landmarks : unlocked.ToString(), next };
        float[] xs = { 110f, 300f, 506f }, ws = { 160f, 170f, 230f };
        for (int i = 0; i < 3; i++)
        {
            Text(sf, labels[i], 15, xs[i], 52, ws[i], 20, true, new Color(.7f, .82f, 1f));
            Text(sf, values[i], 26, xs[i], 78, ws[i], 34, true, Color.white);
        }
        var track = MalolosUI.Img(sf, "Track", MalolosUI.Rounded, new Color(1f, 1f, 1f, .18f)).rectTransform;
        MalolosUI.PlaceC(track, 328, 100, 600, 8);
        float ratio = RelicsTotal > 0 ? Mathf.Clamp01((float)RelicsFound / RelicsTotal) : 0f;
        var fill = MalolosUI.Img(track, "Fill", MalolosUI.Rounded, MalolosUI.Yellow).rectTransform;
        fill.anchorMin = Vector2.zero; fill.anchorMax = new Vector2(ratio, 1f); fill.offsetMin = fill.offsetMax = Vector2.zero;
        fill.gameObject.SetActive(ratio > .01f);
    }

    /// <summary>Coloured border all round a panel: outer ring, then the inner fill, behind everything else.</summary>
    static void Ring(RectTransform face, Color border, Color fill, float inset, float inner)
    {
        var outer = MalolosUI.Img(face, "Ring", MalolosUI.Rounded, border).rectTransform; MalolosUI.Stretch(outer, inset);
        var inside = MalolosUI.Img(face, "RingFill", MalolosUI.Rounded, fill).rectTransform; MalolosUI.Stretch(inside, inner);
        inside.SetAsFirstSibling(); outer.SetAsFirstSibling();
    }

    void Leave(Action action) { Close(); action?.Invoke(); }

    // Coloured tile: dark round icon well on the left, big outlined label, chevron on the right.
    void Tile(Transform parent, string name, string label, Sprite icon, Color faceC, Color edgeC, bool darkText,
        float x, float y, float w, float h, Action action)
    {
        var button = MalolosUI.Chunky(parent, name, faceC, edgeC, out var face, 7, 4, action, false);
        MalolosUI.PlaceC(button, x, y, w, h);
        var gloss = face.Find("Gloss"); if (gloss != null) gloss.GetComponent<Image>().color = new Color(1f, 1f, 1f, .34f);
        var shade = MalolosUI.Img(face, "Shade", MalolosUI.Rounded, new Color(0f, 0f, 0f, .14f)).rectTransform;
        shade.anchorMin = Vector2.zero; shade.anchorMax = new Vector2(1f, .36f); shade.offsetMin = new Vector2(7f, 5f); shade.offsetMax = new Vector2(-7f, 0f);
        shade.SetSiblingIndex(1);
        float well = Mathf.Min(h - 30, w < 400 ? 92 : 112);
        var ring = MalolosUI.Img(face, "IconWell", MalolosUI.Rounded, new Color(MalolosUI.Ink.r, MalolosUI.Ink.g, MalolosUI.Ink.b, .55f)).rectTransform;
        MalolosUI.PlaceC(ring, 20 + well / 2, h / 2, well, well);
        if (icon != null) MalolosUI.PlaceC(MalolosUI.Img(face, "Icon", icon, Color.white).rectTransform, 20 + well / 2, h / 2, well - 22, well - 22);
        float tx = 20 + well + 12, tw = w - tx - 40;
        var t = Text(face, label, 34, tx + tw / 2, h / 2, tw, 100, true, darkText ? MalolosUI.Ink : Color.white, TextAlignmentOptions.Left); if (!label.Contains('\n')) t.textWrappingMode = TextWrappingModes.NoWrap;
        if (!darkText) MalolosUI.Outlined(t, .22f, .6f);
        Text(face, ">", 34, w - 24, h / 2, 30, 50, true, darkText ? MalolosUI.Ink : Color.white);
    }

    static Sprite Icon(string name) => Resources.Load<Sprite>("HUD_v02/" + name);

    string EquippedSummary()
    {
        var skin = MenuProgress.Equipped(Skins);
        if (skin == null) return "Equipped: Male Student / Uniform";
        string runner = WardrobeSelection.IsFemale(skin.skinId) ? "Female Student / " +
            (skin.skinId == WardrobeSelection.FemaleSingkaban ? "Singkaban" : "Uniform") : skin.displayName;
        return "Equipped: " + runner;
    }

    void OpenNameEditor()
    {
        AccountGate.Show(() =>
        {
            if (playerNameLabel != null) playerNameLabel.text = ScoreDatabase.CleanName(PlayerAccount.Username).ToUpperInvariant();
        });
    }

    void OpenLegacyNameEditor()
    {
        if (nameModal != null) return;
        nameBackgroundGroup = Design.GetComponent<CanvasGroup>();
        if (nameBackgroundGroup == null) nameBackgroundGroup = Design.gameObject.AddComponent<CanvasGroup>();
        nameBackgroundGroup.interactable = false;
        nameModal = MalolosUI.Img(Design, "EditNameModal", null,
            new Color(MalolosUI.Ink.r, MalolosUI.Ink.g, MalolosUI.Ink.b, .78f), true).rectTransform;
        MalolosUI.Stretch(nameModal);
        var modalGroup = nameModal.gameObject.AddComponent<CanvasGroup>();
        modalGroup.ignoreParentGroups = true;
        nameCard = MalolosUI.Card(nameModal, "NameCard", Color.white, out var f);
        MalolosUI.PlaceC(nameCard, 380, H * .5f, 680, 476);
        Text(f, "YOUR NAME", 52, 340, 56, 610, 70, true, MalolosUI.Ink);
        Text(f, "For your profile and future scores", 23, 340, 116, 610, 40, false, MalolosUI.Ink);
        var field = MalolosUI.Card(f, "PlayerNameInput", new Color(.93f, .96f, 1), out var inputFace);
        MalolosUI.PlaceC(field, 340, 205, 580, 90);
        var viewport = MalolosUI.Rect(inputFace, "TextArea");
        MalolosUI.Stretch(viewport, 18);
        viewport.gameObject.AddComponent<RectMask2D>();
        var placeholder = MalolosUI.Text(viewport, "Enter your name", 36, BodyFont, MalolosUI.GreyDark, TextAlignmentOptions.Left);
        var value = MalolosUI.Text(viewport, "", 38, BodyFont, MalolosUI.Ink, TextAlignmentOptions.Left);
        MalolosUI.Fill(placeholder); MalolosUI.Fill(value);
        nameInput = inputFace.gameObject.AddComponent<TMP_InputField>();
        nameInput.targetGraphic = inputFace.GetComponent<Image>();
        inputFace.GetComponent<Image>().raycastTarget = true;
        nameInput.textViewport = viewport; nameInput.textComponent = value; nameInput.placeholder = placeholder;
        nameInput.fontAsset = BodyFont;
        nameInput.characterLimit = ScoreDatabase.MaxNameLength;
        nameInput.lineType = TMP_InputField.LineType.SingleLine;
        nameInput.keyboardType = TouchScreenKeyboardType.Default;
        nameInput.customCaretColor = true; nameInput.caretColor = MalolosUI.Ink;
        nameInput.selectionColor = new Color(.18f, .55f, .92f, .28f);
        nameInput.onValidateInput += (text, index, character) => char.IsControl(character) ? '\0' : character;
        nameInput.text = ScoreDatabase.CleanName(ScoreDatabase.LastName);
        nameValidation = Text(f, "", 23, 340, 281, 610, 42, false, MalolosUI.GreyDark);
        var cancel = MalolosUI.Chunky(f, "CancelName", MalolosUI.Sky, MalolosUI.SkyDark, out var cancelFace,
            7, 4, CloseNameEditor, false);
        MalolosUI.PlaceC(cancel, 186, 380, 268, 86);
        MalolosUI.Fill(MalolosUI.Outlined(MalolosUI.Text(cancelFace, "CANCEL", 37, TitleFont, Color.white), .22f, .5f));
        var save = MalolosUI.Chunky(f, "SaveName", MalolosUI.Green, MalolosUI.GreenDark, out var saveFace,
            7, 4, SaveEditedName, false);
        MalolosUI.PlaceC(save, 494, 380, 268, 86);
        MalolosUI.Fill(MalolosUI.Outlined(MalolosUI.Text(saveFace, "SAVE NAME", 37, TitleFont, Color.white), .22f, .5f));
        saveNameButton = save.GetComponent<Button>();
        nameInput.onValueChanged.AddListener(_ => ValidateName());
        nameInput.onSubmit.AddListener(_ => SaveEditedName());
        ValidateName();
        if (Application.isPlaying) nameInput.ActivateInputField();
    }

    void ValidateName()
    {
        if (nameInput == null || nameValidation == null) return;
        if (nameInput.text.Length > ScoreDatabase.MaxNameLength)
            nameInput.SetTextWithoutNotify(nameInput.text.Substring(0, ScoreDatabase.MaxNameLength));
        bool valid = !string.IsNullOrWhiteSpace(nameInput.text);
        saveNameButton.interactable = valid;
        saveNameButton.transform.Find("Face").GetComponent<Image>().color = valid ? MalolosUI.Green : MalolosUI.Grey;
        saveNameButton.transform.Find("Edge").GetComponent<Image>().color = valid ? MalolosUI.GreenDark : MalolosUI.GreyDark;
        nameValidation.text = valid ? nameInput.text.Length + " / " + ScoreDatabase.MaxNameLength + " characters" : "Enter a name to save.";
        nameValidation.color = valid ? MalolosUI.GreyDark : MalolosUI.Red;
    }

    void SaveEditedName()
    {
        if (nameInput == null || string.IsNullOrWhiteSpace(nameInput.text)) { ValidateName(); return; }
        string name = ScoreDatabase.CleanName(nameInput.text);
        ScoreDatabase.LastName = name;
        playerNameLabel.text = name.ToUpperInvariant();
        if (initialLabel != null) initialLabel.text = name.Substring(0, 1).ToUpperInvariant();
        CloseNameEditor();
    }

    void CloseNameEditor()
    {
        if (nameInput != null) nameInput.DeactivateInputField();
        if (nameModal != null)
        {
            nameModal.gameObject.SetActive(false);
            if (Application.isPlaying) Destroy(nameModal.gameObject); else DestroyImmediate(nameModal.gameObject);
        }
        nameModal = null; nameCard = null; nameInput = null; nameValidation = null; saveNameButton = null;
        if (nameBackgroundGroup != null) nameBackgroundGroup.interactable = true;
        if (Application.isPlaying && editNameButton != null) editNameButton.Select();
    }

    protected override void Update()
    {
        if (nameModal != null && Input.GetKeyDown(KeyCode.Escape)) { CloseNameEditor(); return; }
        base.Update();
        if (nameCard != null)
        {
            float keyboard = Screen.height > 0 ? TouchScreenKeyboard.area.height / Screen.height * H : 0;
            float availableBottom = H - Bottom - keyboard - 24;
            float y = Mathf.Clamp(H * .5f, Top + 252, Mathf.Max(Top + 252, availableBottom - 238));
            MalolosUI.PlaceC(nameCard, 380, y, 680, 476);
        }
    }

    void OpenCustomize()
    {
        var canvas = GetComponentInParent<Canvas>().rootCanvas;
        var skins = Skins; var catalog = Catalog;
        int found = RelicsFound, total = RelicsTotal;
        Action reopen = OnReopen, scores = OnScores, shop = OnShop, missions = OnMissions, album = OnAlbum, closed = OnClosed;
        toWardrobe = true;
        Close();
        MenuScreen.Open<WardrobeScreen>(canvas, s => { s.Skins = skins; s.Catalog = catalog; }, () =>
        {
            if (reopen != null) reopen();
            else MenuScreen.Open<PlayerProfileScreen>(canvas, s =>
            {
                s.Skins = skins; s.Catalog = catalog; s.RelicsFound = found; s.RelicsTotal = total;
                s.OnScores = scores; s.OnShop = shop; s.OnMissions = missions; s.OnAlbum = album;
            }, closed);
        });
    }

    void StatCard(Transform parent, string name, string label, string value, float x)
    {
        var card = MalolosUI.Card(parent, name, Color.white, out var face);
        MalolosUI.PlaceC(card, x, 324, 340, 180);
        Text(face, label, 29, 170, 43, 306, 44, true, MalolosUI.GreyDark);
        Text(face, value, 64, 170, 113, 306, 84, true, MalolosUI.Ink);
    }

    void ActionButton(Transform parent, string name, string label, Sprite icon, bool gold, float x, Action action)
    {
        var button = MalolosUI.Chunky(parent, name, gold ? MalolosUI.Yellow : MalolosUI.Sky, gold ? MalolosUI.YellowDark : MalolosUI.SkyDark,
            out var face, 7, 4, () => { Close(); action?.Invoke(); }, false);
        MalolosUI.PlaceC(button, x, 968, 334, 92);
        if (icon != null) MalolosUI.PlaceC(MalolosUI.Img(face, "Icon", icon, Color.white).rectTransform, 46, 46, 60, 60);
        var t = Text(face, label, 34, 186, 46, 210, 60, true, gold ? MalolosUI.Ink : Color.white);
        if (!gold) MalolosUI.Outlined(t, .22f, .6f);
        Text(face, ">", 36, 306, 46, 30, 60, true, gold ? MalolosUI.Ink : Color.white);
    }

    static TMP_Text Text(Transform parent, string value, float size, float x, float y, float w, float h,
        bool bold, Color color, TextAlignmentOptions alignment = TextAlignmentOptions.Center)
    {
        var text = MalolosUI.Text(parent, value, size, bold ? TitleFont : BodyFont, color, alignment);
        text.enableAutoSizing = true; text.fontSizeMin = size * .65f; text.fontSizeMax = size;
        text.textWrappingMode = TextWrappingModes.Normal;
        MalolosUI.PlaceC(text.rectTransform, x, y, w, h);
        return text;
    }
}
