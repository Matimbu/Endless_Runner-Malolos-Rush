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
        MalolosUI.PlaceC(items, 350, 520 * fit, 700, 1040);
        items.localScale = Vector3.one * fit;
        var identity = MenuPresentation.Paper(items, "Identity", out var face);
        MalolosUI.PlaceC(identity, 166, 248, 332, 464);
        identity.localEulerAngles = new Vector3(0, 0, 1.2f);
        MenuPresentation.Tape(identity, 166, 2);
        string name = ScoreDatabase.CleanName(ScoreDatabase.LastName);
        initialLabel = null;
        var photo = MalolosUI.Img(face, "SchoolPhotoWindow", MalolosUI.Rounded, Color.white);
        MalolosUI.PlaceC(photo.rectTransform, 166, 158, 300, 280);
        photo.gameObject.AddComponent<Mask>().showMaskGraphic = false;
        if (MenuPresentation.Art != null && MenuPresentation.Art.schoolPhoto != null)
        {
            var school = MalolosUI.Img(photo.transform, "School", MenuPresentation.Art.schoolPhoto, Color.white);
            float scale = Mathf.Max(300f / school.sprite.rect.width, 280f / school.sprite.rect.height);
            MalolosUI.PlaceC(school.rectTransform, 150, 140, school.sprite.rect.width * scale, school.sprite.rect.height * scale);
            school.preserveAspect = false;
        }
        var portrait = MalolosUI.Img(photo.transform, "RunnerPhoto", MenuPresentation.CurrentPhoto, Color.white);
        MalolosUI.Stretch(portrait.rectTransform); portrait.preserveAspect = true;
        playerNameLabel = Text(face, name.ToUpperInvariant(), 38, 166, 333, 300, 56, true, MalolosUI.Ink);
        var edit = MalolosUI.Chunky(face, "EditName", MalolosUI.Sky, MalolosUI.SkyDark, out var editFace,
            5, 3, OpenNameEditor, false);
        MalolosUI.PlaceC(edit, 166, 412, 270, 84);
        MalolosUI.Fill(MalolosUI.Outlined(MalolosUI.Text(editFace, "EDIT NAME", 29, TitleFont, Color.white), .2f, .4f));
        editNameButton = edit.GetComponent<Button>();

        var best = MenuPresentation.Paper(items, "BestScore", out var bf);
        MalolosUI.PlaceC(best, 528, 127, 344, 222);
        Text(bf, "PERSONAL BEST", 30, 172, 33, 310, 42, true, MalolosUI.Ink);
        MalolosUI.PlaceC(MalolosUI.Img(bf, "Trophy", Art.trophy, Color.white).rectTransform, 172, 96, 88, 88);
        Text(bf, MenuProgress.BestScore().ToString("N0"), 58, 172, 178, 310, 72, true, MalolosUI.Ink);
        var coins = MenuPresentation.Paper(items, "CoinBalance", out var coinFace);
        MalolosUI.PlaceC(coins, 528, 371, 344, 218);
        Text(coinFace, "RUNNER COINS", 30, 172, 36, 310, 44, true, MalolosUI.Ink);
        MalolosUI.PlaceC(MalolosUI.Img(coinFace, "Coin", Art.coin, Color.white).rectTransform, 69, 119, 82, 82);
        Text(coinFace, SkinShop.GetCoins().ToString("N0"), 54, 226, 119, 200, 80, true, MalolosUI.Ink);
        Text(coinFace, "AVAILABLE TO SPEND", 21, 172, 183, 310, 32, true, MalolosUI.GreyDark);

        BuildRelicSheet(items);

        var customize = MalolosUI.Chunky(items, "Customize", MalolosUI.Yellow, MalolosUI.YellowDark, out var cf,
            9, 5, OpenCustomize, false);
        MalolosUI.PlaceC(customize, 350, 804, 700, 112);
        MalolosUI.Fill(MalolosUI.Text(cf, "CUSTOMIZE YOUR RUNNER  >", 43, TitleFont, MalolosUI.Ink));
        Text(items, EquippedSummary(), 23, 350, 895, 680, 48, false, Color.white);
        ActionButton(items, "Scores", "HIGH SCORES", 170, OnScores);
        ActionButton(items, "ChangeSkin", "RUNNER SHOP", 530, OnShop);
    }

    void BuildRelicSheet(Transform items)
    {
        var sheet = MenuPresentation.Paper(items, "RelicProgress", out var face);
        MalolosUI.PlaceC(sheet, 350, 615, 700, 214);
        var list = MenuPresentation.Art != null ? MenuPresentation.Art.relics : null;
        int total = list != null && list.Count > 0 ? list.Count : RelicsTotal;
        int found = 0;
        if (list != null && list.Count > 0)
        {
            foreach (var relic in list) if (relic != null && PlayerPrefs.GetInt(RelicManager.RELIC_SAVE_PREFIX + relic.relicId, 0) == 1) found++;
        }
        else found = RelicsFound;
        Text(face, "HERITAGE RELICS", 30, 240, 33, 420, 42, true, MalolosUI.Ink, TextAlignmentOptions.Left);
        Text(face, found + " / " + total, 31, 617, 33, 130, 42, true, MalolosUI.Ink);
        if (list != null)
        {
            int count = Mathf.Min(list.Count, 8);
            for (int i = 0; i < count; i++)
            {
                var relic = list[i];
                bool got = relic != null && PlayerPrefs.GetInt(RelicManager.RELIC_SAVE_PREFIX + relic.relicId, 0) == 1;
                var tile = MalolosUI.Chunky(face, "Relic_" + (relic != null ? relic.relicId : i.ToString()),
                    got ? MalolosUI.SkyDark : new Color(.78f, .73f, .65f), got ? MalolosUI.Ink : new Color(.62f, .56f, .48f), out var tf, 3, 2, null, false);
                MalolosUI.PlaceC(tile, 56 + i * 84, 112, 72, 88);
                var icon = MalolosUI.Img(tf, "Icon", got && relic != null && relic.icon != null ? relic.icon : Art.lockIcon, Color.white);
                MalolosUI.PlaceC(icon.rectTransform, 36, 44, 60, 68);
            }
        }
        var progress = MalolosUI.Progress(face, "Found", total > 0 ? (float)found / total : 0, "", MalolosUI.Orange);
        MalolosUI.PlaceC((RectTransform)progress.transform.parent, 350, 184, 648, 20);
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

    void ActionButton(Transform parent, string name, string label, float x, Action action)
    {
        var button = MalolosUI.Chunky(parent, name, MalolosUI.Sky, MalolosUI.SkyDark, out var face, 7, 4,
            () => { Close(); action?.Invoke(); }, false);
        MalolosUI.PlaceC(button, x, 979, 340, 86);
        MalolosUI.Fill(MalolosUI.Outlined(MalolosUI.Text(face, label, 37, TitleFont, Color.white), .22f, .6f));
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
