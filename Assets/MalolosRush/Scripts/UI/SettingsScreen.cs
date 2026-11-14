using TMPro;
using UnityEngine;

/// <summary>One scrolling settings sheet: connection first, then consistently spaced icon rows.</summary>
public class SettingsScreen : MenuScreen
{
    public System.Action OnExitRequested;
    protected override string Title => "SETTINGS";
    protected override bool FullHeightContent => true;
    protected override bool ShowCoins => false;
    protected override bool CompactFrame => true;

    static readonly Color Sheet = new Color32(218, 231, 249, 255);
    static readonly Color BlueText = new Color32(22, 33, 64, 255);
    float music = 1f, sfx = 1f;
    bool muted, shadows, pauseShowcase, refreshAccount;
    RectTransform rows;
    UnityEngine.UI.ScrollRect scroll;
    OnlineAccounts accounts;
    TMP_Text accountStatus, cloudStatus;
    string renderedCloud;
    UnityEngine.UI.Button googleButton;
    UnityEngine.UI.Image syncedTick;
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
            CloudSave.Changed += AccountChanged;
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
        layout.spacing = 12;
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
        Heading("AUDIO & HAPTICS", false);
        SliderRow("MUSIC", "M", music, v => { music = v; Apply(); });
        SliderRow("SOUND EFFECTS", "FX", sfx, v => { sfx = v; Apply(); });
        ToggleRow("MUTE ALL", "Music and sound effects", "ALL", muted, () => { muted = !muted; Apply(); UpdateAudioMarks(); }, "SOUND ON", "OFF", onColor: MalolosUI.Green, offColor: MalolosUI.Red);
        ToggleRow("VIBRATION & HAPTICS", "Feedback on bumps and crashes", "HAPTICS", GameHaptics.Enabled,
            () => { GameHaptics.Enabled = !GameHaptics.Enabled; if (GameHaptics.Enabled) GameHaptics.Pulse(); }, onColor: MalolosUI.Green);
        Heading("PERFORMANCE", true);
        FrameRateRow();
        GraphicsRow();
        ToggleRow("SHADOWS", ShadowDescription(), "CUBE", shadows, () => { shadows = !shadows; if (Application.isPlaying) LearningSettings.SetShadows(shadows); });
        ToggleRow("OPENING STORY", "Play story when you tap Play", "BOOK", OpeningCutscene.PlayOnMenuPlay,
            () => { OpeningCutscene.PlayOnMenuPlay = !OpeningCutscene.PlayOnMenuPlay; });
        ToggleRow("PAUSE AT LANDMARKS", "Tap showcase to pause and read", "", pauseShowcase, () => { pauseShowcase = !pauseShowcase; if (Application.isPlaying) LearningSettings.SetPauseShowcase(pauseShowcase); }, icon: Art.relic);
        Divider();
        bool admin = HeritageReelLibrary.AdminUnlockAll;
        var adminRow = Row("DEVELOPER MODE", admin ? "FPS shown, everything unlocked" : "Enter code: FPS and unlock everything", "", Art.lockIcon);
        ActionButton(adminRow, "AdminToggle", admin ? "ON" : "UNLOCK", 550, 62, 160,
            admin ? MalolosUI.Orange : MalolosUI.Sky, admin ? MalolosUI.OrangeDark : MalolosUI.SkyDark, () =>
            {
                if (HeritageReelLibrary.AdminUnlockAll) { HeritageReelLibrary.AdminUnlockAll = false; Rebuild(); }
                else AdminPinPopup.Show(GetComponentInParent<Canvas>(), () => { HeritageReelLibrary.AdminUnlockAll = true; Rebuild(); });
            });
        if (admin)
            ToggleRow("DEV HUD", "FPS counter and test status bar", "FPS", !DevFpsOverlay.Hidden,
                () => { DevFpsOverlay.Hidden = !DevFpsOverlay.Hidden; }, onColor: MalolosUI.Green);
        Divider();
        if (!string.IsNullOrEmpty(BugReport.Recipient))
        {
            var report = Row("REPORT A BUG", "Opens your email app", "", Art.help);
            ActionButton(report, "ReportBug", "EMAIL", 550, 62, 160, MalolosUI.Sky, MalolosUI.SkyDark, BugReport.OpenEmail);
        }
        var privacy = Row("PRIVACY NOTICE", "What we keep and why", "", Art.lockIcon);
        ActionButton(privacy, "PrivacyNotice", "READ", 550, 62, 160, MalolosUI.Sky, MalolosUI.SkyDark,
            () => InfoPopup.Show(GetComponentInParent<Canvas>(), "PRIVACY", InfoPopup.Page("Privacy", "Privacy notice not found.")));
        var version = Row("VERSION", "Malolos Rush " + Application.version, "", Art.help);
        ActionButton(version, "WhatsNew", "NEWS", 550, 62, 160, MalolosUI.Sky, MalolosUI.SkyDark,
            () => InfoPopup.Show(GetComponentInParent<Canvas>(), "WHAT'S NEW", InfoPopup.Page("Changelog", "No release notes yet.")));
        if (OnExitRequested != null)
        {
            var exit = Row("EXIT GAME", "Close Malolos Rush", "", Art.power);
            ActionButton(exit, "ExitGame", "EXIT", 550, 62, 160, MalolosUI.Red, MalolosUI.RedDark, OnExitRequested);
        }
        var credits = Section("Credits", 330);
        Label(credits, "MALOLOS RUSH", 40, 326, 30, 600, 54);
        Label(credits, "Developed by\nRaywel Francis Martin\nDaniel Josef Tongol\nOneil De Guzman\nCharles Vincent Camua", 25, 326, 140, 600, 160, body: true);
        Label(credits, "Menu music: \"Biyahe sa Malolos\"\nmade with Suno (herogaming444)", 22, 326, 268, 600, 70, body: true);   // docs/MUSIC_CREDITS.md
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
        bool reconnect = !guest && accounts != null && accounts.RequiresSignIn;
        renderedIdentity = PlayerAccount.OwnerId + ":" + PlayerAccount.Username + ":" + reconnect;
        var section = Section("Connect", guest ? 350 : 550);
        var card = MalolosUI.Img(section, "ConnectionCard", MalolosUI.Rounded, new Color(1, 1, 1, .48f));
        MalolosUI.Stretch(card.rectTransform);
        Label(section, "CONNECT", 54, 326, 40, 600, 62);
        Label(section, "Connect with Google for progress and high scores.", 26, 326, 90, 620, 50, body: true);
        // DON's 1 Nov design: white icon block + SIGN IN WITH GOOGLE; once linked, tapping the green account pill offers sign-out.
        var button = MalolosUI.Chunky(section, guest ? "GoogleSignIn" : "Connected", MalolosUI.Green, MalolosUI.GreenDark, out var face, 8, 4,
            guest || reconnect ? (System.Action)(() => { if (accounts != null) accounts.SignInWithGoogle(); }) : ConfirmSignOut, false);
        MalolosUI.PlaceC(button, 326, 186, 620, 96);
        if (guest)
        {
            googleButton = button.GetComponent<UnityEngine.UI.Button>();
            MalolosUI.PlaceC(MalolosUI.Img(face, "IconBlock", MalolosUI.Rounded, Color.white).rectTransform, 60, 48, 120, 96);
            MalolosUI.PlaceC(MalolosUI.Img(face, "IconBlockEdge", null, Color.white).rectTransform, 90, 48, 60, 96);
        }
        var pad = MalolosUI.Img(face, "Gamepad", SignOutPopup.Icon("Gamepad"), guest ? MalolosUI.Green : Color.white);
        pad.preserveAspect = true;
        MalolosUI.PlaceC(pad.rectTransform, 60, 48, 76, 76);
        var caption = MalolosUI.Text(face, guest ? "SIGN IN WITH GOOGLE" : reconnect ? "SIGN IN AGAIN" : "CONNECTED AS " + PlayerAccount.Username.ToUpperInvariant(), 46, TitleFont, Color.white);
        caption.enableAutoSizing = true; caption.fontSizeMin = 26; caption.fontSizeMax = 46;
        MalolosUI.Outlined(caption, .2f, .5f);
        MalolosUI.PlaceC(caption.rectTransform, 372, 48, 470, 70);
        if (guest)
        {
            var globe = MalolosUI.Img(section, "Globe", SignOutPopup.Icon("Globe"), new Color(.45f, .52f, .64f));
            MalolosUI.PlaceC(globe.rectTransform, 62, 286, 36, 36);
            accountStatus = Label(section, "", 25, 346, 286, 520, 64, TextAlignmentOptions.MidlineLeft, body: true);
        }
        else
        {
            accountStatus = Label(section, "", 25, 326, 274, 600, 64, body: true);
            syncedTick = MalolosUI.Img(section, "SyncedTick", SignOutPopup.Icon("Tick"), MalolosUI.GreenDark);
            MalolosUI.PlaceC(syncedTick.rectTransform, 326, 274, 30, 30);
        }
        accountStatus.richText = false;
        if (!guest) BuildCloudControls(section);
        RefreshAccountStatus();
    }

    string CloudControlsKey()
    {
        var cloud = CloudSave.Existing;
        return cloud == null ? "editor" : cloud.NeedsAttention + ":" + cloud.CanImportGuest;
    }
    void BuildCloudControls(RectTransform section)
    {
        renderedCloud = CloudControlsKey();
        var cloud = CloudSave.Existing;
        cloudStatus = Label(section, cloud != null ? cloud.Status : "Saved on This Device — Editor cloud sync disabled", 24, 326, 356, 600, 72, body: true);
        cloudStatus.richText = false;
        if (cloud == null) return;
        var canvas = GetComponentInParent<Canvas>();
        if (cloud.NeedsAttention == CloudSave.Attention.NewAccount)
        {
            ActionButton(section, "AssociateLocal", "USE LOCAL", 170, 450, 270, MalolosUI.Sky, MalolosUI.SkyDark, () =>
                ConfirmPopup.Show(canvas, "SAVE TO ACCOUNT?", "Save local progress to this account once? Guest score history needs separate approval.",
                    "SAVE", "CANCEL", () => { cloud.ApproveInitialProgress(true); refreshAccount = true; }, null, false));
            ActionButton(section, "FreshAccount", "START FRESH", 474, 450, 270, MalolosUI.Green, MalolosUI.GreenDark, () =>
                ConfirmPopup.Show(canvas, "NEW ACCOUNT SAVE?", "Start fresh? Your local progress stays in a recovery copy on this device.",
                    "CREATE", "CANCEL", () => { cloud.ApproveInitialProgress(false); refreshAccount = true; }, null, false));
        }
        else if (cloud.NeedsAttention == CloudSave.Attention.AnotherDevice || cloud.NeedsAttention == CloudSave.Attention.RevisionConflict)
            ActionButton(section, "Reactivate", "USE THIS DEVICE", 326, 450, 550, MalolosUI.Sky, MalolosUI.SkyDark, () =>
                ConfirmPopup.Show(canvas, "RESTORE CLOUD SAVE?", "Restore cloud progress and activate this device? Unconfirmed local purchases, balances and progress stay in recovery for review.",
                    "RESTORE", "CANCEL", () => { cloud.ApproveReactivation(); refreshAccount = true; }, null, false));
        else
        {
            ActionButton(section, "CloudRetry", "SYNC", 170, 450, 270, MalolosUI.Sky, MalolosUI.SkyDark, () => cloud.Retry());
            if (cloud.CanImportGuest)
                ActionButton(section, "GuestProgress", "IMPORT GUEST", 474, 450, 270, MalolosUI.Green, MalolosUI.GreenDark, () =>
                    ConfirmPopup.Show(canvas, "IMPORT GUEST?", "Import unlocks, upgrades and best score once? Account currency and Ledger stay. Guest currency stays in the guest save.",
                        "IMPORT", "CANCEL", () => { cloud.ApproveGuestImport(); refreshAccount = true; }, null, false));
        }
    }

    void ConfirmSignOut()
    {
        SignOutPopup.Show(GetComponentInParent<Canvas>(), PlayerAccount.Username, () =>
        {
            if (accounts != null) accounts.PlayGuest(PlayerAccount.Username);
            refreshAccount = true;
        });
    }

    void AccountChanged() { refreshAccount = true; }
    void RefreshAccountStatus()
    {
        if (cloudStatus != null && CloudSave.Existing != null)
        {
            cloudStatus.text = CloudSave.Existing.Status;
            cloudStatus.color = CloudSave.Existing.IsSynced ? MalolosUI.GreenDark : CloudSave.Existing.NeedsAttention != CloudSave.Attention.None ? MalolosUI.OrangeDark : BlueText;
        }
        if (googleButton != null) googleButton.interactable = accounts == null || !accounts.Busy;
        if (accountStatus == null) return;
        accountStatus.text = accounts != null && (accounts.Busy || accounts.Status != "Play offline, or sign in to sync your best score.")
            ? accounts.Status : PlayerAccount.IsGuest ? "Sign in to join the online leaderboards." : "High scores sync automatically.";
        if (syncedTick == null) return;
        // The tick only appears after a real sync.
        bool synced = accountStatus.text.StartsWith("High scores synced");
        if (synced) accountStatus.text = "High scores synced";
        syncedTick.gameObject.SetActive(synced);
        if (synced) syncedTick.rectTransform.anchoredPosition = new Vector2(326 + accountStatus.GetPreferredValues(accountStatus.text).x * .5f + 26, -274);
    }

    RectTransform Row(string title, string hint, string glyph, Sprite icon = null, float height = 124)
    {
        var row = Section(title, height);
        var well = MalolosUI.Chunky(row, "IconTile", MalolosUI.Sky, MalolosUI.SkyDark, out var face, 5, 3, null, false);
        well.GetComponent<UnityEngine.UI.Image>().raycastTarget = false;
        MalolosUI.PlaceC(well, 60, 60, 82, 82);
        if (icon != null)
            MalolosUI.PlaceC(MalolosUI.Img(face, "Icon", icon, Color.white).rectTransform, 41, 41, 62, 62);
        else if (glyph != "" && glyph != "FPS")
        {
            var rect = MalolosUI.Rect(face, "SettingsSymbol");
            MalolosUI.PlaceC(rect, 41, 41, 66, 66);
            var graphic = rect.gameObject.AddComponent<SettingsIconGraphic>();
            graphic.symbol = glyph; graphic.color = Color.white; graphic.raycastTarget = false;
        }
        else MalolosUI.Fill(MalolosUI.Outlined(MalolosUI.Text(face, glyph, 44, TitleFont, Color.white), .18f, .4f));
        // A row with only a title centres it on the icon; slider rows keep the title above their slider.
        // Keep labels out of the controls' hit areas (graphics starts at x=366,
        // switches at x=430). Long labels wrap inside their own column.
        bool graphics = title == "GRAPHICS";
        Label(row, title, 36, graphics ? 234 : 268, string.IsNullOrEmpty(hint) && height == 124 ? 60 : 36, graphics ? 224 : 292, 50, TextAlignmentOptions.Left);
        if (!string.IsNullOrEmpty(hint))
            Label(row, hint, 22, graphics ? 234 : 268, 81,
                graphics ? 224 : 292, 56, TextAlignmentOptions.TopLeft, body: true);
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
        string on = "ON", string off = "OFF", Sprite icon = null, Color? onColor = null, Color? offColor = null)
    {
        var row = Row(title, hint, glyph, icon);
        if (title == "SHADOWS") { foreach (var text in row.GetComponentsInChildren<TMP_Text>(true)) if (text.text == hint) { shadowHint = text; break; } }
        Switch(row, value, on, off, onColor ?? MalolosUI.Sky, offColor ?? MalolosUI.GreyDark, action);
    }

    const float ToggleWidth = 112, ToggleHeight = 56, ToggleInset = 7, KnobSize = 42, SegmentInset = 6, ControlDuration = .18f;
    static Sprite knobSprite;
    TMP_Text shadowHint;
    static Sprite KnobSprite()
    {
        if (knobSprite != null) return knobSprite;
        const int n = 128; var tex = new Texture2D(n,n,TextureFormat.RGBA32,false) { hideFlags=HideFlags.HideAndDontSave, wrapMode=TextureWrapMode.Clamp };
        var pixels = new Color32[n*n];
        for (int y=0;y<n;y++) for (int x=0;x<n;x++) { float d=Vector2.Distance(new Vector2(x,y),new Vector2(63.5f,63.5f)); pixels[y*n+x]=new Color(1,1,1,Mathf.Clamp01(63.5f-d)); }
        tex.SetPixels32(pixels); tex.Apply(false,true); knobSprite=Sprite.Create(tex,new Rect(0,0,n,n),new Vector2(.5f,.5f)); return knobSprite;
    }
    void Switch(RectTransform row, bool value, string on, string off, Color onColor, Color offColor, System.Action action)
    {
        var hit = row.gameObject.AddComponent<UnityEngine.UI.Image>(); hit.color=Color.clear; hit.raycastTarget=true;
        var button = row.gameObject.AddComponent<UnityEngine.UI.Button>(); button.targetGraphic=hit; button.transition=UnityEngine.UI.Selectable.Transition.None;
        var rim=MalolosUI.Img(row,"Toggle",MalolosUI.Rounded,MalolosUI.Ink).rectTransform;
        MalolosUI.PlaceC(rim,590,62,ToggleWidth,ToggleHeight);
        var track=MalolosUI.Img(rim,"Track",MalolosUI.Rounded,value?MalolosUI.Sky:MalolosUI.GreyDark); MalolosUI.Stretch(track.rectTransform,2);
        float left=ToggleInset+KnobSize*.5f, right=ToggleWidth-ToggleInset-KnobSize*.5f;
        var shadow=MalolosUI.Img(rim,"KnobShadow",KnobSprite(),new Color(0,0,0,.18f)); MalolosUI.PlaceC(shadow.rectTransform,value?right:left,30,KnobSize,KnobSize);
        var knob=MalolosUI.Img(rim,"Knob",KnobSprite(),Color.white); MalolosUI.PlaceC(knob.rectTransform,value?right:left,28,KnobSize,KnobSize);
        Coroutine anim=null;
        button.onClick.AddListener(()=>{ value=!value; action(); AudioManager.Play(AudioManager.Sfx.ButtonConfirm); if(anim!=null)StopCoroutine(anim); float target=value?right:left; if(Application.isPlaying)anim=StartCoroutine(MoveControl(knob.rectTransform,shadow.rectTransform,track,target,value?MalolosUI.Sky:MalolosUI.GreyDark)); else { knob.rectTransform.anchoredPosition=new Vector2(target,knob.rectTransform.anchoredPosition.y); shadow.rectTransform.anchoredPosition=new Vector2(target,shadow.rectTransform.anchoredPosition.y); track.color=value?MalolosUI.Sky:MalolosUI.GreyDark; } });
    }
    System.Collections.IEnumerator MoveControl(RectTransform moving, RectTransform shadow, UnityEngine.UI.Image track, float target, Color color)
    {
        float from=moving.anchoredPosition.x; Color initial=track!=null?track.color:Color.white;
        for(float t=0;t<ControlDuration;t+=Time.unscaledDeltaTime) { float e=1-Mathf.Pow(1-Mathf.Clamp01(t/ControlDuration),3); float x=Mathf.Lerp(from,target,e); moving.anchoredPosition=new Vector2(x,moving.anchoredPosition.y); if(shadow!=null)shadow.anchoredPosition=new Vector2(x,shadow.anchoredPosition.y); if(track!=null)track.color=Color.Lerp(initial,color,e); yield return null; }
        moving.anchoredPosition=new Vector2(target,moving.anchoredPosition.y); if(shadow!=null)shadow.anchoredPosition=new Vector2(target,shadow.anchoredPosition.y); if(track!=null)track.color=color;
    }
    void Segments(RectTransform row,string[] labels,int active,System.Action<int> select)
    {
        float width=labels.Length==3?266:210, h=64, cell=(width-2*SegmentInset)/labels.Length;
        var rim=MalolosUI.Img(row,"Selector",MalolosUI.Rounded,MalolosUI.Ink).rectTransform; MalolosUI.PlaceC(rim,646-width/2,62,width,h);
        var track=MalolosUI.Img(rim,"Track",MalolosUI.Rounded,new Color32(153,174,197,255)).rectTransform; MalolosUI.Stretch(track,3);
        var selected=MalolosUI.Img(rim,"Selected",MalolosUI.Rounded,MalolosUI.Yellow).rectTransform; MalolosUI.PlaceC(selected,SegmentInset+cell*(active+.5f),h/2,cell,h-2*SegmentInset);
        Coroutine anim=null;
        for(int i=0;i<labels.Length;i++) { int index=i; var button=MalolosUI.Img(rim,"Option"+i,null,Color.clear,true); MalolosUI.PlaceC(button.rectTransform,SegmentInset+cell*(i+.5f),h/2,cell,h); MalolosUI.Clickable(button,()=>{if(index==active)return;active=index;select(index);if(anim!=null)StopCoroutine(anim);float x=SegmentInset+cell*(index+.5f);if(Application.isPlaying)anim=StartCoroutine(MoveControl(selected,null,null,x,Color.white));else selected.anchoredPosition=new Vector2(x,selected.anchoredPosition.y);}); var text=MalolosUI.Text(button.transform,labels[i],28,TitleFont,MalolosUI.Ink);text.enableAutoSizing=true;text.fontSizeMin=20;text.fontSizeMax=28;MalolosUI.Fill(text,4,4); }
    }
    void FrameRateRow()
    {
        var row=Row("FRAME RATE",null,"FPS");
        Segments(row,new[]{"30 FPS","60 FPS"},DisplaySettings.TargetFrameRate==DisplaySettings.Fps30?0:1,i=>DisplaySettings.SetTargetFrameRate(i==0?DisplaySettings.Fps30:DisplaySettings.Fps60));
    }
    void GraphicsRow()
    {
        var row=Row("GRAPHICS",null,"G");
        Segments(row,new[]{"LOW","MID","HIGH"},GraphicsQuality.Level,i=>{GraphicsQuality.Level=i; if(shadowHint!=null)shadowHint.text=ShadowDescription();});
    }
    static string ShadowDescription() => GraphicsQuality.Level == 0 ? "Unavailable on Low; preference saved" : "Show environment shadows";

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

    void Heading(string title, bool dashes)
    {
        var section = Section(title + "Heading", 62);
        Label(section, title, 44, 326, 31, 400, 56, color: MalolosUI.Ink);
        if (!dashes) return;
        for (int i = 0; i < 4; i++)
            foreach (float start in new[] { 12f, 500f })
                MalolosUI.PlaceC(MalolosUI.Img(section, "Dash", MalolosUI.Rounded, new Color(.36f, .52f, .78f, .6f)).rectTransform,
                    start + i * 36 + 9, 31, 22, 4);
    }

    void Divider()
    {
        var section = Section("Divider", 16);
        for (int i = 0; i < 20; i++)
            MalolosUI.PlaceC(MalolosUI.Img(section, "Dash", MalolosUI.Rounded, new Color(.36f, .52f, .78f, .6f)).rectTransform,
                16 + i * 32, 8, 18, 4);
    }

    protected override void Update()
    {
        // Account editor owns Back while it is above Settings.
        if (AccountGate.IsOpen || SignOutPopup.IsOpen || GetComponentInParent<Canvas>().GetComponentInChildren<ConfirmPopup>() != null) return;
        base.Update();
        if (!refreshAccount) return;
        refreshAccount = false;
        string identity = PlayerAccount.OwnerId + ":" + PlayerAccount.Username + ":" + (!PlayerAccount.IsGuest && accounts != null && accounts.RequiresSignIn);
        bool identityChanged = identity != renderedIdentity;
        if (identityChanged || renderedCloud != CloudControlsKey()) Rebuild(); else RefreshAccountStatus();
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
        CloudSave.Changed -= AccountChanged;
        if (AudioManager.Instance != null) AudioManager.Instance.SaveSettings();
    }
}

