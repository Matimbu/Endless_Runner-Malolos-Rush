using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Compact "Edit player name" popup. Independent canvas survives the retained menu/gameplay preload flow.
/// Guests save through OnlineAccounts.PlayGuest; Google-linked players go through OnlineAccounts.ChangeUsername,
/// which keeps the unique-name check. Google sign-in/out lives in Settings.</summary>
public sealed class AccountGate : MonoBehaviour
{
    const float PopupW = 640f, FieldW = 568f, ButtonH = 64f;
    // Content-driven height: the sum of the rows below (reference px), so it never depends on the screen.
    const float HelpY = 126f, FieldY = 192f, HintY = 260f, SaveY = 330f, CancelY = 422f, PopupH = 490f;
    static AccountGate current;
    /// <summary>Editor capture only: pretend the keyboard covers this fraction of the screen height.</summary>
    public static float TestKeyboardFraction;
    public static bool IsOpen => current != null;
    OnlineAccounts service;
    RectTransform content;
    TMP_InputField username;
    TMP_Text message;
    TMP_Text saveCaption;
    UnityEngine.UI.Image saveIcon;
    UnityEngine.UI.Button saveButton;
    Action closed;
    bool saving;
    bool reconnecting;

    public static void Show(Action onClosed = null)
    {
        if (current != null) return;
        var root = new GameObject("AccountScreen", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        if (Application.isPlaying) DontDestroyOnLoad(root);
        var canvas = root.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 32000;
        var scaler = root.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(760, 1400); scaler.matchWidthOrHeight = 0f;
        current = root.AddComponent<AccountGate>(); current.closed = onClosed;
        current.service = OnlineAccounts.Instance; current.service.Changed += current.Refresh;
        current.Build();
    }
    void OnDestroy() { if (service != null) service.Changed -= Refresh; if (current == this) current = null; }
    void Refresh()
    {
        RefreshSaveAction();
        if (reconnecting)
        {
            if (service.Busy) Say(service.Status, false);
            else
            {
                reconnecting = false;
                Say(service.RequiresSignIn ? service.Status : "Signed in. Tap SAVE to apply your name.", service.RequiresSignIn);
            }
        }
        else if (saving && message != null) Say(service.Status, true);
    }
    void RefreshSaveAction()
    {
        if (saveCaption == null) return;
        bool reconnect = !PlayerAccount.IsGuest && service.RequiresSignIn;
        saveCaption.text = reconnect ? "SIGN IN AGAIN" : "SAVE";
        if (saveIcon != null) saveIcon.gameObject.SetActive(!reconnect);
        MalolosUI.Fill(saveCaption, !reconnect && saveIcon != null ? 50f : 0f, 0f);
        if (saveButton != null) saveButton.interactable = !saving && !reconnecting;
    }

    void Say(string text, bool error)
    {
        if (message == null) return;
        message.text = text; message.richText = false;
        message.color = error ? MalolosUI.Red : new Color(.2f, .25f, .38f);
    }

    void Build()
    {
        // dimmed ME screen stays faintly visible; the full-screen image also blocks clicks behind the popup
        var dim = gameObject.AddComponent<Image>();
        dim.color = new Color(.02f, .05f, .12f, .78f);

        // cream panel, navy outline, thin gold edge
        content = MalolosUI.Chunky(transform, "Popup", new Color(1f, .97f, .9f), MalolosUI.Yellow, out var face, 8, 5, null, false);
        content.anchorMin = content.anchorMax = content.pivot = new Vector2(.5f, .5f);
        content.sizeDelta = new Vector2(PopupW, PopupH);

        var banner = MalolosUI.Chunky(content, "Header", new Color32(20, 52, 112, 255), MalolosUI.Yellow, out var bf, 6, 4, null, false);
        MalolosUI.PlaceC(banner, PopupW / 2f, 6f, 470f, 84f);
        var title = MalolosUI.Text(bf, "EDIT PLAYER NAME", 46, MalolosUI.TitleFont, Color.white);
        MalolosUI.Outlined(title, .2f, .6f); MalolosUI.Fill(title);
        title.enableAutoSizing = true; title.fontSizeMin = 30; title.fontSizeMax = 46;

        var help = MalolosUI.Text(face, "Choose your player name.", 27, MalolosUI.BodyFont, MalolosUI.Ink);
        MalolosUI.PlaceC(help.rectTransform, PopupW / 2f - 8f, HelpY, FieldW, 36f);

        // one large white field with a navy border and a clear button
        var outline = MalolosUI.Img(face, "FieldOutline", MalolosUI.Rounded, MalolosUI.Ink).rectTransform;
        MalolosUI.PlaceC(outline, PopupW / 2f - 8f, FieldY, FieldW, 78f);
        var box = MalolosUI.Img(outline, "Username", MalolosUI.Rounded, Color.white, true);
        MalolosUI.Stretch(box.rectTransform, 4f);
        var viewport = MalolosUI.Rect(box.transform, "Viewport"); MalolosUI.Stretch(viewport, 14);
        viewport.offsetMax = new Vector2(-64f, -6f); viewport.offsetMin = new Vector2(16f, 6f);
        viewport.gameObject.AddComponent<RectMask2D>();
        var text = MalolosUI.Text(viewport, "", 38, MalolosUI.BodyFont, MalolosUI.Ink, TextAlignmentOptions.Left);
        text.richText = false; MalolosUI.Fill(text);
        username = box.gameObject.AddComponent<TMP_InputField>();
        username.targetGraphic = box; username.textViewport = viewport; username.textComponent = text;
        username.fontAsset = MalolosUI.BodyFont; username.characterLimit = 12; username.lineType = TMP_InputField.LineType.SingleLine;
        username.keyboardType = TouchScreenKeyboardType.Default;
        username.text = PlayerAccount.ValidUsername(PlayerAccount.Username) ? PlayerAccount.Username : "Runner";
        username.onValidateInput += (s, i, c) => c < 128 && (char.IsLetterOrDigit(c) || c == '_') ? c : '\0';
        username.onValueChanged.AddListener(_ => { if (!saving) Say("3–12 characters · Letters, numbers, underscores", false); });
        var clear = MalolosUI.Chunky(box.transform, "Clear", MalolosUI.Grey, MalolosUI.GreyDark, out var cf, 4, 3, () => { username.text = ""; username.ActivateInputField(); }, false);
        clear.anchorMin = clear.anchorMax = new Vector2(1f, .5f); clear.pivot = new Vector2(.5f, .5f);
        clear.sizeDelta = new Vector2(35f, 35f); clear.anchoredPosition = new Vector2(-34f, 2f);
        MalolosUI.Fill(MalolosUI.Text(cf, "x", 28, MalolosUI.TitleFont, Color.white));

        message = MalolosUI.Text(face, "", 22, MalolosUI.BodyFont, MalolosUI.GreyDark);
        message.textWrappingMode = TextWrappingModes.Normal;
        MalolosUI.PlaceC(message.rectTransform, PopupW / 2f - 8f, HintY, FieldW, 36f);
        Say("3–12 characters · Letters, numbers, underscores", false);

        ActionButton(face, "SAVE", MalolosUI.Green, MalolosUI.GreenDark, SaveY, Save, MalolosUI.Art != null ? MalolosUI.Art.check : null);
        ActionButton(face, "CANCEL", MalolosUI.Sky, MalolosUI.SkyDark, CancelY, Close, null);
        RefreshSaveAction();
        if (!PlayerAccount.IsGuest && service.RequiresSignIn)
            Say("Sign in again to save your name. Your progress stays on this phone.", true);
        if (Application.isPlaying) username.ActivateInputField();
    }

    void ActionButton(Transform parent, string label, Color color, Color edge, float y, Action onClick, Sprite icon)
    {
        var button = MalolosUI.Chunky(parent, label, color, edge, out var face, 8, 5, onClick, false);
        MalolosUI.PlaceC(button, PopupW / 2f - 8f, y, FieldW, ButtonH);
        var text = MalolosUI.Text(face, label, 40, MalolosUI.TitleFont, Color.white);
        if (label == "SAVE") { saveCaption = text; saveButton = button.GetComponent<UnityEngine.UI.Button>(); }
        MalolosUI.Outlined(text, .24f, .7f); MalolosUI.Fill(text, icon != null ? 50f : 0f, 0f);
        if (icon != null)
        {
            var ic = MalolosUI.Img(face, "Icon", icon, Color.white).rectTransform;
            if (label == "SAVE") saveIcon = ic.GetComponent<UnityEngine.UI.Image>();
            ic.anchorMin = ic.anchorMax = new Vector2(.5f, .5f); ic.sizeDelta = new Vector2(46f, 46f);
            ic.anchoredPosition = new Vector2(-text.GetPreferredValues(label).x / 2f - 8f, 0f);
        }
    }

    void Save()
    {
        if (saving || reconnecting) return;
        if (!PlayerAccount.IsGuest && service.RequiresSignIn)
        {
            if (service.Busy) { Say("Sync is in progress. Please try again in a moment.", true); return; }
            username.DeactivateInputField();
            reconnecting = true;
            service.SignInWithGoogle();
            Refresh();
            return;
        }
        string name = (username.text ?? "").Trim();
        if (name.Length < 3 || name.Length > 12) { Say("Name must be 3–12 characters.", true); return; }
        if (!PlayerAccount.ValidUsername(name)) { Say("Only letters, numbers, and underscores.", true); return; }
        if (PlayerAccount.IsGuest) { service.PlayGuest(name); Close(); return; }   // guest: stays on this phone
        saving = true; RefreshSaveAction(); Say("Saving...", false);
        // Google account: the existing unique-name check runs online; the old name is kept if it fails.
        service.ChangeUsername(name, ok =>
        {
            saving = false;
            if (this == null) return;
            RefreshSaveAction();
            if (ok) Close(); else Say(string.IsNullOrEmpty(service.Status) ? "Could not save the name." : service.Status, true);
        });
    }

    void LateUpdate()
    {
        if (Screen.width <= 0 || Screen.height <= 0) return;
        ApplyLayout(Screen.width, Screen.height, Screen.safeArea, Mathf.Max(TouchScreenKeyboard.area.height, TestKeyboardFraction * Screen.height));
    }

    /// <summary>Centers the popup in the safe area, or in the space the keyboard leaves free. Width-fit only (never shrunk for height).
    /// Screen values are passed in so the Editor can render other phone shapes.</summary>
    public void ApplyLayout(float screenW, float screenH, Rect safe, float keyboardPx)
    {
        if (content == null) return;
        var rect = (RectTransform)transform;
        float k = rect.rect.width / screenW;
        float scale = Mathf.Min(1f, safe.width * k * .86f / PopupW);
        content.localScale = Vector3.one * scale;
        float bottom = Mathf.Max(safe.yMin, keyboardPx), top = safe.yMax;
        float y = ((bottom + top) / 2f - screenH / 2f) * k;
        float topLimit = (top - screenH / 2f) * k - PopupH * scale / 2f - 12f;
        float x = (safe.center.x - screenW / 2f) * k;
        content.anchoredPosition = new Vector2(x, Mathf.Min(y, topLimit));
    }
    void Update() { if (Input.GetKeyDown(KeyCode.Escape)) Close(); }
    void Close() { var callback = closed; Destroy(gameObject); callback?.Invoke(); }
}
