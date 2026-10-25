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
    protected override bool CompactFrame => true;
    TMP_Text playerNameLabel, initialLabel, nameValidation;
    RectTransform nameModal, nameCard;
    TMP_InputField nameInput;
    Button saveNameButton, editNameButton;
    CanvasGroup nameBackgroundGroup;

    protected override void BuildContent()
    {
        if (MenuPresentation.Art != null) MenuPresentation.Backdrop(Design, MenuPresentation.Art.meBackdrop);
        var items = MalolosUI.Rect(Content, "ProfileContent");
        float fit = Mathf.Min(1, ContentH / 1040f);
        // Centre the block on tall phones instead of leaving an empty band at the bottom.
        MalolosUI.PlaceC(items, 350, Mathf.Max(520 * fit, ContentH * .5f), 700, 1040);
        items.localScale = Vector3.one * fit;
        // DON 25 Oct mockup: big school photo frame, blue coins card, relic grid, icon buttons.
        var identity = MenuPresentation.Paper(items, "Identity", out var face);
        MalolosUI.PlaceC(identity, 186, 252, 372, 492);
        identity.localEulerAngles = new Vector3(0, 0, 1.2f);
        MenuPresentation.Tape(identity, 186, 2);
        string name = ScoreDatabase.CleanName(ScoreDatabase.LastName);
        initialLabel = null;
        var photo = MalolosUI.Img(face, "SchoolPhotoWindow", MalolosUI.Rounded, Color.white);
        MalolosUI.PlaceC(photo.rectTransform, 186, 186, 336, 340);
        photo.gameObject.AddComponent<Mask>().showMaskGraphic = false;
        if (MenuPresentation.Art != null && MenuPresentation.Art.schoolPhoto != null)
        {
            var school = MalolosUI.Img(photo.transform, "School", MenuPresentation.Art.schoolPhoto, Color.white);
            float scale = Mathf.Max(336f / school.sprite.rect.width, 340f / school.sprite.rect.height);
            MalolosUI.PlaceC(school.rectTransform, 168, 170, school.sprite.rect.width * scale, school.sprite.rect.height * scale);
            school.preserveAspect = false;
        }
        var portrait = MalolosUI.Img(photo.transform, "RunnerPhoto", MenuPresentation.CurrentPhoto, Color.white);
        MalolosUI.Stretch(portrait.rectTransform); portrait.preserveAspect = true;
        var tag = MenuPresentation.Paper(face, "SchoolTag", out var tagFace);
        MalolosUI.PlaceC(tag, 62, 428, 104, 58).localEulerAngles = new Vector3(0, 0, 6);
        Text(tagFace, "STI\nMalolos", 17, 52, 29, 92, 50, false, MalolosUI.GreyDark);
        playerNameLabel = Text(face, name.ToUpperInvariant(), 38, 186, 428, 150, 54, true, MalolosUI.Ink);
        var pencil = MalolosUI.Img(face, "NamePencil", Icon("Icon_Pencil"), Color.white, true);
        MalolosUI.PlaceC(pencil.rectTransform, 276, 428, 32, 32);
        MalolosUI.Clickable(pencil, OpenNameEditor);
        var swap = MalolosUI.Chunky(face, "SwapRunner", MalolosUI.Yellow, MalolosUI.YellowDark, out var swapFace, 6, 4, OpenCustomize, false);
        MalolosUI.PlaceC(swap, 320, 318, 92, 92);
        MalolosUI.PlaceC(MalolosUI.Img(swapFace, "Icon", Icon("Icon_Swap"), Color.white).rectTransform, 48, 48, 66, 66);
        Text(face, "SWAP\nRUNNER", 18, 320, 396, 100, 42, true, MalolosUI.Ink);

        var best = MenuPresentation.Paper(items, "BestScore", out var bf);
        MalolosUI.PlaceC(best, 548, 112, 304, 210);
        Text(bf, "PERSONAL BEST", 28, 152, 30, 280, 40, true, MalolosUI.Ink);
        MalolosUI.PlaceC(MalolosUI.Img(bf, "Trophy", Art.trophy, Color.white).rectTransform, 152, 92, 84, 84);
        Text(bf, MenuProgress.BestScore().ToString("N0"), 54, 152, 168, 290, 66, true, MalolosUI.Ink);
        var coins = MalolosUI.Chunky(items, "CoinBalance", MalolosUI.SkyDark, MalolosUI.Ink, out var coinFace, 6, 4, null, false);
        MalolosUI.PlaceC(coins, 548, 330, 304, 190);
        coinFace.Find("Gloss").gameObject.SetActive(false);
        Text(coinFace, "RUNNER COINS", 27, 152, 30, 280, 40, true, Color.white);
        MalolosUI.PlaceC(MalolosUI.Img(coinFace, "Coin", Art.coin, Color.white).rectTransform, 70, 100, 84, 84);
        var well = MalolosUI.Img(coinFace, "CoinWell", MalolosUI.Rounded, new Color(.05f, .16f, .36f, 1)).rectTransform;
        MalolosUI.PlaceC(well, 200, 100, 150, 70);
        Text(well, SkinShop.GetCoins().ToString("N0"), 48, 75, 35, 140, 64, true, Color.white);
        Text(coinFace, "AVAILABLE TO SPEND", 18, 152, 160, 280, 28, true, new Color(.8f, .9f, 1f));
        var edit = MalolosUI.Chunky(items, "EditName", MalolosUI.Yellow, MalolosUI.YellowDark, out var editFace, 6, 4, OpenNameEditor, false);
        MalolosUI.PlaceC(edit, 548, 474, 304, 76);
        MalolosUI.PlaceC(MalolosUI.Img(editFace, "Icon", Icon("Icon_Pencil"), Color.white).rectTransform, 42, 38, 50, 50);
        Text(editFace, "EDIT NAME", 32, 158, 38, 170, 50, true, MalolosUI.Ink);
        Text(editFace, ">", 34, 270, 38, 30, 50, true, MalolosUI.Ink);
        editNameButton = edit.GetComponent<Button>();

        BuildRelicSheet(items);
        ActionButton(items, "Scores", "HIGH SCORES", Art.trophy, false, 176, OnScores);
        ActionButton(items, "ChangeSkin", "RUNNER SHOP", Art.shop, true, 524, OnShop);
    }

    static Sprite Icon(string name) => Resources.Load<Sprite>("HUD_v02/" + name);

    void BuildRelicSheet(Transform items)
    {
        var sheet = MalolosUI.Chunky(items, "RelicProgress", new Color32(20, 52, 112, 255), MalolosUI.Ink, out var face, 6, 4, null, false);
        MalolosUI.PlaceC(sheet, 350, 722, 700, 334);
        face.Find("Gloss").gameObject.SetActive(false);
        var list = MenuPresentation.Art != null ? MenuPresentation.Art.relics : null;
        int total = list != null && list.Count > 0 ? list.Count : RelicsTotal;
        int found = 0;
        if (list != null && list.Count > 0)
        {
            foreach (var relic in list) if (relic != null && PlayerPrefs.GetInt(RelicManager.RELIC_SAVE_PREFIX + relic.relicId, 0) == 1) found++;
        }
        else found = RelicsFound;
        var title = Text(face, "HERITAGE RELICS", 34, 230, 36, 400, 48, true, Color.white, TextAlignmentOptions.Left);
        MalolosUI.Outlined(title, .18f, .4f);
        Text(face, found + "/" + total, 32, 580, 36, 100, 40, true, MalolosUI.Yellow);
        var info = MalolosUI.Img(face, "Info", MalolosUI.Rounded, new Color(1, 1, 1, .15f)).rectTransform;
        MalolosUI.PlaceC(info, 648, 26, 34, 34);
        Text(info, "i", 24, 17, 17, 30, 30, true, Color.white);
        if (list != null)
        {
            int count = Mathf.Min(list.Count, 8);
            for (int i = 0; i < count; i++)
            {
                var relic = list[i];
                bool got = relic != null && PlayerPrefs.GetInt(RelicManager.RELIC_SAVE_PREFIX + relic.relicId, 0) == 1;
                var tile = MalolosUI.Img(face, "Relic_" + (relic != null ? relic.relicId : i.ToString()), MalolosUI.Rounded,
                    got ? new Color32(12, 34, 78, 255) : new Color32(30, 44, 70, 255)).rectTransform;
                MalolosUI.PlaceC(tile, 92 + (i % 4) * 172, 132 + (i / 4) * 108, 160, 98);
                var icon = MalolosUI.Img(tile, "Icon", got && relic != null && relic.icon != null ? relic.icon : Art.lockIcon,
                    got ? Color.white : new Color(1, 1, 1, .45f));
                icon.preserveAspect = true;
                MalolosUI.PlaceC(icon.rectTransform, 80, 36, 56, 56);
                Text(tile, got && relic != null ? relic.relicName.ToUpperInvariant() : "???", 15, 80, 80, 148, 30, true,
                    got ? Color.white : new Color(.7f, .76f, .86f));
            }
        }
        var progress = MalolosUI.Progress(face, "Found", total > 0 ? (float)found / total : 0, "", MalolosUI.Yellow);
        MalolosUI.PlaceC((RectTransform)progress.transform.parent, 350, 310, 648, 18);
    }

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
