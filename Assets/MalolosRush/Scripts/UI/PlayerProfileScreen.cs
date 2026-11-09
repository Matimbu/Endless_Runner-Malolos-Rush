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
    public Action OnScores, OnShop, OnReopen;
    protected override string Title => "ME";
    const float PortraitZoom = 1.6f, PortraitTop = 0f;
    protected override bool CompactFrame => true;
    protected override bool ShowCoins => false;   // 9 Nov: no coin pill on the ME screen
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
        float fit = Mathf.Min(1, ContentH / 1060f);
        // Top-anchored under the header; extra height on tall phones stays below the content.
        MalolosUI.PlaceC(items, 350, 530 * fit + 12f, 700, 1060);
        items.localScale = Vector3.one * fit;

        // DON 26 Oct mockup: photo + name card, Personal Best, Achievement Badge (soon), Edit Name,
        // four tiles and a wide Malolos Map button. Coordinates are the mockup scaled to 700 wide.
        var navy = new Color32(14, 38, 92, 255);
        var card = MalolosUI.Chunky(items, "ProfileCard", navy, MalolosUI.YellowDark, out var face, 10, 5, null, false);
        Ring(face, MalolosUI.Yellow, navy, 8f, 14f);
        MalolosUI.PlaceC(card, 350, 206, 676, 410);
        string name = ScoreDatabase.CleanName(ScoreDatabase.LastName);
        initialLabel = null;

        MalolosUI.PlaceC(MalolosUI.Img(face, "PhotoInk", MalolosUI.Rounded, MalolosUI.Ink).rectTransform, 183, 170, 322, 314);
        MalolosUI.PlaceC(MalolosUI.Img(face, "PhotoGold", MalolosUI.Rounded, MalolosUI.Yellow).rectTransform, 183, 170, 316, 308);
        var photo = MalolosUI.Img(face, "SchoolPhotoWindow", MalolosUI.Rounded, Color.white);
        MalolosUI.PlaceC(photo.rectTransform, 183, 170, 306, 298);
        photo.gameObject.AddComponent<Mask>().showMaskGraphic = false;
        if (MenuPresentation.Art != null && MenuPresentation.Art.schoolPhoto != null)
        {
            var school = MalolosUI.Img(photo.transform, "School", MenuPresentation.Art.schoolPhoto, Color.white);
            float scale = Mathf.Max(306f / school.sprite.rect.width, 298f / school.sprite.rect.height);
            MalolosUI.PlaceC(school.rectTransform, 153, 149, school.sprite.rect.width * scale, school.sprite.rect.height * scale);
            school.preserveAspect = false;
        }
        var portrait = MalolosUI.Img(photo.transform, "RunnerPhoto", MenuPresentation.CurrentPhoto, Color.white);
        // Chest-up crop for every skin: the photo is scaled up from the top, the window mask trims the rest.
        var pr = portrait.rectTransform; pr.anchorMin = pr.anchorMax = new Vector2(.5f, 1f); pr.pivot = new Vector2(.5f, 1f);
        pr.sizeDelta = new Vector2(306f * PortraitZoom, 298f * PortraitZoom); pr.anchoredPosition = new Vector2(0f, PortraitTop); portrait.preserveAspect = true;

        var tag = MenuPresentation.Paper(face, "SchoolTag", out var tagFace);
        MalolosUI.PlaceC(tag, 76, 52, 88, 48).localEulerAngles = new Vector3(0, 0, 8);
        Text(tagFace, "STI\nMalolos", 14, 42, 23, 76, 40, false, MalolosUI.GreyDark);
        MalolosUI.PlaceC(MalolosUI.Img(face, "NamePlateInk", MalolosUI.Rounded, MalolosUI.Ink).rectTransform, 183, 358, 322, 62);
        MalolosUI.PlaceC(MalolosUI.Img(face, "NamePlate", MalolosUI.Rounded, new Color(1f, .97f, .9f)).rectTransform, 183, 358, 316, 56);
        playerNameLabel = Text(face, name.ToUpperInvariant(), 36, 185, 358, 230, 48, true, MalolosUI.Ink);
        var pencil = MalolosUI.Img(face, "NamePencil", Icon("Icon_Pencil"), Color.white, true);
        MalolosUI.PlaceC(pencil.rectTransform, 294, 358, 34, 34);
        MalolosUI.Clickable(pencil, OpenNameEditor);

        // 3 Nov: right column fills the card beside the photo (ACCOUNT button removed - sign-in lives in Settings).
        var best = MalolosUI.Card(face, "BestScore", new Color(1f, .97f, .9f), out var bestFace);
        MalolosUI.PlaceC(best, 502, 92, 296, 146);
        MalolosUI.PlaceC(MalolosUI.Img(bestFace, "Trophy", Art.trophy, Color.white).rectTransform, 62, 75, 82, 82);
        Text(bestFace, "PERSONAL BEST", 24, 190, 46, 200, 32, true, MalolosUI.Ink);
        Text(bestFace, MenuProgress.BestScore().ToString("N0"), 46, 190, 98, 200, 60, true, MalolosUI.Ink);

        // 8 Nov: Achievement Badges - the four gold items from the Heritage loading art, earned by outfits.
        var badge = MalolosUI.Chunky(face, "AchievementBadge", new Color32(20, 52, 112, 255), new Color32(40, 110, 220, 255), out var badgeFace, 6, 4, null, false);
        MalolosUI.PlaceC(badge, 502, 290, 296, 170);
        badgeFace.Find("Gloss").gameObject.SetActive(false);
        Ring(badgeFace, new Color32(60, 140, 255, 255), new Color32(20, 52, 112, 255), 0f, 5f);
        var badgeTitle = Text(badgeFace, "ACHIEVEMENT BADGES", 22, 148, 30, 270, 34, true, Color.white);
        MalolosUI.Outlined(badgeTitle, .18f, .4f);
        var badges = AchievementBadges.All;
        for (int i = 0; i < badges.Length; i++)
            BadgeIcon(badgeFace, badges[i], 43f + i * 70f, 88f, 58f);
        Text(badgeFace, AchievementBadges.EarnedCount(Skins) + " / " + badges.Length + " EARNED", 19, 148, 146, 260, 26, true, new Color(.85f, .92f, 1f));

        // Exactly three feature buttons: PROFILE & CUSTOMIZE full width, POWER-UPS and LEADERBOARDS side by side.
        Tile(items, "Customize", "PROFILE & CUSTOMIZE", Resources.Load<Sprite>("HeritageMuseum_v01/Chrome/Icon_Outfits_Hanger") ?? Icon("Icon_Swap"), MalolosUI.Yellow, MalolosUI.YellowDark, true, 350, 546, 676, 166, OpenCustomize);
        Tile(items, "PowerUps", "POWER-UPS", Art.PowerUp(PowerUpType.CoinMagnet), MalolosUI.Red, MalolosUI.RedDark, false, 350, 748, 676, 166, () => Leave(OnShop));
        Tile(items, "HighScores", "LEADERBOARDS", Art.trophy, MalolosUI.Green, MalolosUI.GreenDark, false, 350, 950, 676, 166, () => OnScores?.Invoke());   // popup: the profile stays open behind it
    }

    /// <summary>Round badge: gold rim when earned, dark silhouette with a lock when not.</summary>
    RectTransform BadgeIcon(Transform parent, AchievementBadges.Badge b, float x, float y, float size)
    {
        bool earned = AchievementBadges.StateOf(b, Skins) == AchievementBadges.State.Earned;
        var sprite = b.Sprite;
        var rim = MalolosUI.Img(parent, "Badge_" + b.id, sprite, earned ? MalolosUI.Yellow : new Color(.35f, .45f, .65f), true).rectTransform;
        MalolosUI.PlaceC(rim, x, y, size + 6f, size + 6f);
        rim.gameObject.AddComponent<BadgeHold>().Init(this, b);   // tap and hold: how to unlock / unlocked by
        var art = MalolosUI.Img(rim, "Art", sprite, earned ? Color.white : new Color(.22f, .25f, .36f));
        MalolosUI.PlaceC(art.rectTransform, (size + 6f) / 2f, (size + 6f) / 2f, size, size);
        if (!earned)
        {
            var lockIcon = Resources.Load<Sprite>("HeritageMuseum_v01/Chrome/Icon_Lock_White");
            if (lockIcon != null) MalolosUI.PlaceC(MalolosUI.Img(rim, "Lock", lockIcon, new Color(1f, 1f, 1f, .85f)).rectTransform, (size + 6f) / 2f, (size + 6f) / 2f, size * .42f, size * .42f);
            else Text(rim, "?", size * .5f, (size + 6f) / 2f, (size + 6f) / 2f, size, size, true, new Color(1f, 1f, 1f, .8f));
        }
        return rim;
    }

    RectTransform badgeTip;

    public void ShowBadgeTip(AchievementBadges.Badge b, RectTransform at)
    {
        HideBadgeTip();
        var state = AchievementBadges.StateOf(b, Skins);
        Vector3 local = Design.InverseTransformPoint(at.position);
        float x = local.x + Design.rect.width / 2f, y = Design.rect.height / 2f - local.y;
        var navy = new Color32(14, 38, 92, 255);
        badgeTip = MalolosUI.Chunky(Design, "BadgeTip", navy, MalolosUI.YellowDark, out var f, 6, 4, null, false);
        MalolosUI.PlaceC(badgeTip, Mathf.Clamp(x, 220f, 540f), Mathf.Min(y + 125f, H - 110f), 420f, 150f);
        f.Find("Gloss")?.gameObject.SetActive(false);
        Ring(f, MalolosUI.Yellow, navy, 0f, 4f);
        Text(f, b.title.ToUpperInvariant(), 28, 210, 30, 380, 36, true, MalolosUI.Yellow);
        string line = state == AchievementBadges.State.Earned ? "UNLOCKED BY: " + b.Achieved
            : state == AchievementBadges.State.Locked ? "TO UNLOCK: " + b.Requirement
            : b.outfitName + " outfit is coming soon";
        Text(f, line, 22, 210, 90, 380, 70, false, Color.white);
        foreach (var g in badgeTip.GetComponentsInChildren<Graphic>(true)) g.raycastTarget = false;
    }

    public void HideBadgeTip()
    {
        if (badgeTip == null) return;
        if (Application.isPlaying) Destroy(badgeTip.gameObject); else DestroyImmediate(badgeTip.gameObject);
        badgeTip = null;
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
        Action reopen = OnReopen, scores = OnScores, shop = OnShop, closed = OnClosed;
        toWardrobe = true;
        Close();
        MenuScreen.Open<WardrobeScreen>(canvas, s => { s.Skins = skins; s.Catalog = catalog; }, () =>
        {
            if (reopen != null) reopen();
            else MenuScreen.Open<PlayerProfileScreen>(canvas, s =>
            {
                s.Skins = skins; s.Catalog = catalog; s.RelicsFound = found; s.RelicsTotal = total;
                s.OnScores = scores; s.OnShop = shop;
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

/// <summary>Tap and hold on an achievement badge shows its unlock info; letting go hides it.</summary>
public sealed class BadgeHold : MonoBehaviour, UnityEngine.EventSystems.IPointerDownHandler, UnityEngine.EventSystems.IPointerUpHandler, UnityEngine.EventSystems.IPointerExitHandler
{
    const float HoldSeconds = .3f;
    PlayerProfileScreen owner;
    AchievementBadges.Badge badge;
    float down = -1f;
    bool shown;

    public void Init(PlayerProfileScreen screen, AchievementBadges.Badge b) { owner = screen; badge = b; }
    public void OnPointerDown(UnityEngine.EventSystems.PointerEventData e) { down = Time.unscaledTime; shown = false; }
    public void OnPointerUp(UnityEngine.EventSystems.PointerEventData e) { Release(); }
    public void OnPointerExit(UnityEngine.EventSystems.PointerEventData e) { Release(); }
    void Release() { down = -1f; if (shown && owner != null) owner.HideBadgeTip(); shown = false; }
    void Update()
    {
        if (down < 0f || shown || owner == null || Time.unscaledTime - down < HoldSeconds) return;
        shown = true; owner.ShowBadgeTip(badge, (RectTransform)transform);
    }
}
