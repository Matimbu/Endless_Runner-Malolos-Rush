using TMPro;
using UnityEngine;

/// <summary>One scrolling settings sheet: connection first, then consistently spaced icon rows.</summary>
public class SettingsScreen : MenuScreen
{
    protected override string Title => "SETTINGS";
    protected override bool FullHeightContent => true;
    protected override bool ShowCoins => false;
    protected override bool CompactFrame => true;

    static readonly Color Sheet = new Color32(218, 231, 249, 255);
    static readonly Color BlueText = new Color32(49, 81, 143, 255);
    float music = 1f, sfx = 1f;
    bool muted, shadows, pauseShowcase, refreshAccount;
    RectTransform rows;
    UnityEngine.UI.ScrollRect scroll;
    OnlineAccounts accounts;
    TMP_Text accountStatus;
    UnityEngine.UI.Button googleButton;
    string renderedIdentity;

    protected override void BuildContent()
    {
        var landmark = MalolosUI.Rect(Design, "BarasoainSilhouette");
        MalolosUI.PlaceC(landmark, 666, Top + 54, 116, 76);
        var silhouette = landmark.gameObject.AddComponent<SettingsLandmarkGraphic>();
        silhouette.color = new Color(.72f, .84f, 1f, .8f);
        silhouette.raycastTarget = false;
        var audio = AudioManager.Instance;
        if (audio != null) { music = audio.MusicVolume; sfx = audio.SfxVolume; muted = audio.IsMuted; }
        shadows = LearningSettings.Shadows;
        pauseShowcase = LearningSettings.PauseShowcase;
        if (Application.isPlaying)
        {
            accounts = OnlineAccounts.Instance;
            accounts.Changed += AccountChanged;
        }
        var panel = MalolosUI.Img(Content, "SettingsSheet", MalolosUI.Rounded, Sheet, true);
        MalolosUI.Stretch(panel.rectTransform);
        var root = MalolosUI.Rect(panel.transform, "SettingsScroll");
        MalolosUI.Stretch(root, 8);
        var viewport = MalolosUI.Img(root, "Viewport", MalolosUI.Rounded, Color.white, true).rectTransform;
        MalolosUI.Stretch(viewport);
        viewport.gameObject.AddComponent<UnityEngine.UI.Mask>().showMaskGraphic = false;
        rows = MalolosUI.Rect(viewport, "Rows");
        rows.anchorMin = new Vector2(0, 1); rows.anchorMax = Vector2.one; rows.pivot = new Vector2(.5f, 1);
        rows.sizeDelta = Vector2.zero; rows.anchoredPosition = Vector2.zero;
        var layout = rows.gameObject.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
        layout.padding = new RectOffset(16, 16, 20, 28);
        layout.spacing = 18;
        layout.childControlWidth = layout.childControlHeight = true;
        layout.childForceExpandWidth = true; layout.childForceExpandHeight = false;
        var fitter = rows.gameObject.AddComponent<UnityEngine.UI.ContentSizeFitter>();
        fitter.verticalFit = UnityEngine.UI.ContentSizeFitter.FitMode.PreferredSize;
        scroll = root.gameObject.AddComponent<UnityEngine.UI.ScrollRect>();
        scroll.viewport = viewport; scroll.content = rows; scroll.horizontal = false;
        scroll.movementType = UnityEngine.UI.ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 40;
        Rebuild();
    }

    void Rebuild()
    {
        float offset = rows.anchoredPosition.y;
        // Deactivate immediately so deferred destruction cannot enter this frame's layout/raycast pass.
        foreach (Transform child in rows) child.gameObject.SetActive(false);
        ClearChildren(rows);
        ConnectSection();
        SliderRow("MUSIC", "M", music, v => { music = v; Apply(); });
        SliderRow("SOUND EFFECTS", "FX", sfx, v => { sfx = v; Apply(); });
        ToggleRow("MUTE ALL", "Music and sound effects", "FX", muted, () => { muted = !muted; Apply(); Rebuild(); }, "MUTED", "SOUND ON");
        ToggleRow("VIBRATION & HAPTICS", "Feedback on bumps and crashes", "!", GameHaptics.Enabled,
            () => { GameHaptics.Enabled = !GameHaptics.Enabled; if (GameHaptics.Enabled) GameHaptics.Pulse(); Rebuild(); });
        Divider();
        FrameRateRow();
        GraphicsRow();
        ToggleRow("SHADOWS", "Lighting detail", "", shadows, () => { shadows = !shadows; if (Application.isPlaying) LearningSettings.SetShadows(shadows); Rebuild(); }, icon: Art.sun);
        ToggleRow("OPENING STORY", "Play story when you tap Play", "", OpeningCutscene.PlayOnMenuPlay,
            () => { OpeningCutscene.PlayOnMenuPlay = !OpeningCutscene.PlayOnMenuPlay; Rebuild(); }, icon: Art.swipe);
        ToggleRow("PAUSE AT LANDMARKS", "Tap showcase to pause and read", "", pauseShowcase, () => { pauseShowcase = !pauseShowcase; if (Application.isPlaying) LearningSettings.SetPauseShowcase(pauseShowcase); Rebuild(); }, icon: Art.relic);
        Divider();
        bool admin = HeritageReelLibrary.AdminUnlockAll;
        var adminRow = Row("DEVELOPER MODE", admin ? "All reels unlocked for testing" : "Enter code to unlock all reels", "", Art.lockIcon);
        ActionButton(adminRow, "AdminToggle", admin ? "ON" : "UNLOCK", 550, 62, 160,
            admin ? MalolosUI.Orange : MalolosUI.Sky, admin ? MalolosUI.OrangeDark : MalolosUI.SkyDark, () =>
            {
                if (HeritageReelLibrary.AdminUnlockAll) { HeritageReelLibrary.AdminUnlockAll = false; Rebuild(); }
                else AdminPinPopup.Show(GetComponentInParent<Canvas>(), () => { HeritageReelLibrary.AdminUnlockAll = true; Rebuild(); });
            });
        Divider();
        if (!string.IsNullOrEmpty(BugReport.Recipient))
        {
            var report = Row("REPORT A BUG", "Opens your email app", "", Art.help);
            ActionButton(report, "ReportBug", "EMAIL", 550, 62, 160, MalolosUI.Sky, MalolosUI.SkyDark, BugReport.OpenEmail);
        }
        var credits = Section("Credits", 230);
        Label(credits, "MALOLOS RUSH", 40, 326, 30, 600, 54);
        Label(credits, "Developed by\nRaywel Francis Martin\nDaniel Josef Tongol\nOnei De Guzman\nCharles Vincent Camua", 25, 326, 140, 600, 160, body: true);
        Canvas.ForceUpdateCanvases();
        UnityEngine.UI.LayoutRebuilder.ForceRebuildLayoutImmediate(rows);
        rows.anchoredPosition = new Vector2(0, Mathf.Clamp(offset, 0, Mathf.Max(0, rows.rect.height - scroll.viewport.rect.height)));
        scroll.StopMovement();
    }

    RectTransform Section(string name, float height)
    {
        var rect = MalolosUI.Rect(rows, name);
        var size = rect.gameObject.AddComponent<UnityEngine.UI.LayoutElement>();
        size.preferredHeight = size.minHeight = height;
        return rect;
    }

    void ConnectSection()
    {
        bool guest = PlayerAccount.IsGuest;
        renderedIdentity = PlayerAccount.OwnerId + ":" + PlayerAccount.Username;
        var section = Section("Connect", guest ? 330 : 430);
        var card = MalolosUI.Img(section, "ConnectionCard", MalolosUI.Rounded, new Color(1, 1, 1, .48f));
        MalolosUI.Stretch(card.rectTransform);
        Label(section, "CONNECT", 48, 326, 38, 600, 58);
        Label(section, "Connect with Google for online high scores.", 24, 326, 87, 610, 50, body: true);
        // Google's approved artwork includes the full-colour mark and Google Sans typography.
        // Keep its native aspect ratio instead of stretching the logo or substituting the game font.
        var artwork = Resources.Load<Texture2D>("GoogleIdentity/SignInWithGoogle");
        var button = MalolosUI.Rect(section, "GoogleSignIn");
        // Same 76 px height as the other action buttons; width follows the artwork's native aspect.
        MalolosUI.PlaceC(button, 326, 180, 76f * artwork.width / artwork.height, 76);
        var image = button.gameObject.AddComponent<UnityEngine.UI.RawImage>();
        image.texture = artwork; image.raycastTarget = true;
        googleButton = button.gameObject.AddComponent<UnityEngine.UI.Button>();
        googleButton.targetGraphic = image;
        googleButton.onClick.AddListener(() => { if (accounts != null) accounts.SignInWithGoogle(); });
        if (!guest)
            ActionButton(section, "ManageAccount", "ACCOUNT / USERNAME", 326, 306, 588, MalolosUI.Sky, MalolosUI.SkyDark,
                () => AccountGate.Show(() => { refreshAccount = true; }));
        accountStatus = Label(section, "", 23, 326, guest ? 286 : 390, 600, 64, body: true);
        accountStatus.richText = false;
        RefreshAccountStatus();
    }

    void AccountChanged() { refreshAccount = true; }
    void RefreshAccountStatus()
    {
        if (googleButton != null) googleButton.interactable = accounts == null || !accounts.Busy;
        if (accountStatus == null) return;
        accountStatus.text = accounts != null && (accounts.Busy || accounts.Status != "Play offline, or sign in to sync your best score.")
            ? accounts.Status : PlayerAccount.IsGuest ? "Playing as guest. Sign-in is optional." : "Connected as " + PlayerAccount.Username;
    }

    RectTransform Row(string title, string hint, string glyph, Sprite icon = null, float height = 124)
    {
        var row = Section(title, height);
        var well = MalolosUI.Chunky(row, "IconTile", MalolosUI.Sky, MalolosUI.SkyDark, out var face, 5, 3, null, false);
        well.GetComponent<UnityEngine.UI.Image>().raycastTarget = false;
        MalolosUI.PlaceC(well, 60, 60, 82, 82);
        if (icon != null)
            MalolosUI.PlaceC(MalolosUI.Img(face, "Icon", icon, Color.white).rectTransform, 41, 41, 62, 62);
        else if (glyph == "M") MusicIcon(face);
        else if (glyph == "FX") SpeakerIcon(face);
        else MalolosUI.Fill(MalolosUI.Outlined(MalolosUI.Text(face, glyph, 44, TitleFont, Color.white), .18f, .4f));
        Label(row, title, 36, 280, 36, 316, 54, TextAlignmentOptions.Left);
        if (!string.IsNullOrEmpty(hint))
            Label(row, hint, 23, 280, 83, 316, 58, TextAlignmentOptions.TopLeft, body: true);
        return row;
    }

    void SliderRow(string title, string glyph, float value, System.Action<float> changed)
    {
        var row = Row(title, null, glyph, height: 132);
        var pct = Label(row, Mathf.RoundToInt(value * 100) + "%", 28, 592, 34, 90, 42, TextAlignmentOptions.Right);
        var slider = MalolosUI.SliderBar(row, title + "Slider", value, v => {
            if (AudioManager.Instance != null) AudioManager.Instance.SetChannelMuted(glyph == "M", false);
            changed(v); UpdateAudioMarks();
        });
        MalolosUI.PlaceC((RectTransform)slider.transform, 384, 91, 500, 64);
        slider.GetComponentInChildren<UnityEngine.UI.Image>().raycastTarget = true;
        var tile = row.Find("IconTile").gameObject;
        tile.GetComponent<UnityEngine.UI.Image>().raycastTarget = true;
        var muteButton = tile.AddComponent<UnityEngine.UI.Button>();
        muteButton.transition = UnityEngine.UI.Selectable.Transition.None;
        muteButton.onClick.AddListener(() => {
            var audio = AudioManager.Instance;
            if (audio == null) return;
            if (slider.value <= .001f && !muted) { slider.value = .5f; return; }
            bool channelMuted = glyph == "M" ? audio.MusicMuted : audio.SfxMuted;
            if (muted) { muted = false; Apply(); audio.SetChannelMuted(glyph == "M", false); Rebuild(); return; }
            audio.SetChannelMuted(glyph == "M", !channelMuted);
            UpdateAudioMarks();
        });
        UpdateMuteMark(row, glyph, value);
        slider.onValueChanged.AddListener(v => pct.text = Mathf.RoundToInt(v * 100) + "%");
    }

    void UpdateAudioMarks()
    {
        var m = rows.Find("MUSIC") as RectTransform;
        var fx = rows.Find("SOUND EFFECTS") as RectTransform;
        if (m != null) UpdateMuteMark(m, "M", music);
        if (fx != null) UpdateMuteMark(fx, "FX", sfx);
    }
    void UpdateMuteMark(RectTransform row, string glyph, float value)
    {
        var face = row.Find("IconTile/Face");
        var slash = face.Find("MutedSlash");
        if (slash == null)
        {
            var image = MalolosUI.Img(face, "MutedSlash", null, MalolosUI.Red);
            MalolosUI.PlaceC(image.rectTransform, 41, 41, 86, 9);
            image.rectTransform.localEulerAngles = new Vector3(0, 0, -48);
            slash = image.transform;
        }
        var audio = AudioManager.Instance;
        bool channelMuted = audio != null && (glyph == "M" ? audio.MusicMuted : audio.SfxMuted);
        slash.gameObject.SetActive(muted || channelMuted || value <= .001f);
    }

    void ToggleRow(string title, string hint, string glyph, bool value, System.Action action,
        string on = "ON", string off = "OFF", Sprite icon = null)
    {
        var row = Row(title, hint, glyph, icon);
        ActionButton(row, "Toggle", value ? on : off, 550, 62, 160,
            value ? MalolosUI.Green : MalolosUI.Sky, value ? MalolosUI.GreenDark : MalolosUI.SkyDark, action);
    }

    void FrameRateRow()
    {
        var row = Row("FRAME RATE", "30 FPS saves battery", "60");
        int[] options = { DisplaySettings.Fps30, DisplaySettings.Fps60 };
        for (int i = 0; i < options.Length; i++)
        {
            int fps = options[i]; bool on = DisplaySettings.TargetFrameRate == fps;
            ActionButton(row, "Fps" + fps, fps.ToString(), 500 + i * 92, 62, 80,
                on ? MalolosUI.Sky : Color.white, on ? MalolosUI.SkyDark : MalolosUI.Grey,
                () => { DisplaySettings.SetTargetFrameRate(fps); Rebuild(); }, on ? Color.white : BlueText);
        }
    }

    void GraphicsRow()
    {
        var row = Row("GRAPHICS", "Choose LOW if the game lags", "G");
        for (int i = 0; i < 3; i++)
        {
            int level = i; bool on = GraphicsQuality.Level == level;
            ActionButton(row, "Gfx" + level, GraphicsQuality.Name(level), 458 + i * 92, 62, 80,
                on ? MalolosUI.Sky : Color.white, on ? MalolosUI.SkyDark : MalolosUI.Grey,
                () => { GraphicsQuality.Level = level; Rebuild(); }, on ? Color.white : BlueText);
        }
    }

    RectTransform ActionButton(Transform parent, string name, string caption, float x, float y, float width,
        Color color, Color edge, System.Action action, Color? textColor = null, bool body = false)
    {
        var button = MalolosUI.Chunky(parent, name, color, edge, out var face, 6, 3, action, false);
        MalolosUI.PlaceC(button, x, y, width, 76);
        var text = MalolosUI.Text(face, caption, body ? 34 : 32, body ? BodyFont : TitleFont, textColor ?? Color.white);
        text.enableAutoSizing = true; text.fontSizeMin = 24; text.fontSizeMax = body ? 34 : 32;
        if (!textColor.HasValue) MalolosUI.Outlined(text, .2f, .5f);
        MalolosUI.Fill(text, body ? 66 : 8, 8);
        return button;
    }

    TMP_Text Label(Transform parent, string value, float size, float x, float y, float width, float height,
        TextAlignmentOptions align = TextAlignmentOptions.Center, bool body = false, Color? color = null)
    {
        var t = MalolosUI.Text(parent, value, size, body ? BodyFont : TitleFont, color ?? BlueText, align);
        t.enableAutoSizing = true; t.fontSizeMin = size * .8f; t.fontSizeMax = size;
        t.textWrappingMode = TextWrappingModes.Normal;
        MalolosUI.PlaceC(t.rectTransform, x, y, width, height);
        return t;
    }

    void Divider()
    {
        var section = Section("Divider", 16);
        for (int i = 0; i < 20; i++)
            MalolosUI.PlaceC(MalolosUI.Img(section, "Dash", MalolosUI.Rounded, new Color(.36f, .52f, .78f, .6f)).rectTransform,
                16 + i * 32, 8, 18, 4);
    }

    // Small native UI icons keep the audio rows readable at phone size.
    static RectTransform IconPart(Transform parent, float x, float y, float w, float h, float angle = 0)
    {
        var part = MalolosUI.Img(parent, "IconPart", MalolosUI.Rounded, Color.white).rectTransform;
        MalolosUI.PlaceC(part, x, y, w, h);
        part.localEulerAngles = new Vector3(0, 0, angle);
        return part;
    }
    static void MusicIcon(Transform parent)
    {
        IconPart(parent, 33, 40, 7, 42); IconPart(parent, 59, 35, 7, 42);
        IconPart(parent, 46, 19, 33, 10, 10);
        IconPart(parent, 25, 61, 23, 17); IconPart(parent, 51, 56, 23, 17);
    }
    static void SpeakerIcon(Transform parent)
    {
        IconPart(parent, 22, 42, 14, 25); IconPart(parent, 34, 42, 12, 43);
        IconPart(parent, 47, 34, 6, 16, 24); IconPart(parent, 47, 50, 6, 16, -24);
        IconPart(parent, 60, 28, 6, 23, 22); IconPart(parent, 60, 56, 6, 23, -22);
    }

    protected override void Update()
    {
        // Account editor owns Back while it is above Settings.
        if (AccountGate.IsOpen) return;
        base.Update();
        if (!refreshAccount) return;
        refreshAccount = false;
        string identity = PlayerAccount.OwnerId + ":" + PlayerAccount.Username;
        bool identityChanged = identity != renderedIdentity;
        if (identityChanged) Rebuild(); else RefreshAccountStatus();
        if (identityChanged && !PlayerAccount.IsGuest && string.IsNullOrEmpty(PlayerAccount.Username) && accounts != null && !accounts.Busy)
            AccountGate.Show(() => { refreshAccount = true; });
    }

    void Apply()
    {
        if (AudioManager.Instance != null) AudioManager.Instance.SetVolumes(music, sfx, muted);
    }
    void OnDestroy()
    {
        if (accounts != null) accounts.Changed -= AccountChanged;
        if (AudioManager.Instance != null) AudioManager.Instance.SaveSettings();
    }
}
