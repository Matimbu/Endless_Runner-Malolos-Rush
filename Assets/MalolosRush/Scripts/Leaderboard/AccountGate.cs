using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Independent canvas survives the retained menu/gameplay preload flow.</summary>
public sealed class AccountGate : MonoBehaviour
{
    static AccountGate current;
    public static bool IsOpen => current != null;
    OnlineAccounts service;
    RectTransform content;
    TMP_InputField username;
    TMP_Text status;
    Action closed;
    string renderedIdentity;

    public static void Show(Action onClosed = null)
    {
        if (current != null) return;
        var root = new GameObject("AccountScreen", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        DontDestroyOnLoad(root);
        var canvas = root.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 32000;
        var scaler = root.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(760, 1400); scaler.matchWidthOrHeight = .5f;
        current = root.AddComponent<AccountGate>(); current.closed = onClosed;
        current.service = OnlineAccounts.Instance; current.service.Changed += current.Refresh;
        current.Build();
    }
    void OnDestroy() { if (service != null) service.Changed -= Refresh; if (current == this) current = null; }
    void Refresh()
    {
        string identity = PlayerAccount.OwnerId + ":" + PlayerAccount.Username;
        if (identity != renderedIdentity) Build();
        else if (status != null) status.text = service.Status;
    }
    void Build()
    {
        renderedIdentity = PlayerAccount.OwnerId + ":" + PlayerAccount.Username;
        if (content != null) { content.gameObject.SetActive(false); Destroy(content.gameObject); }
        var background = GetComponent<Image>();
        if (background == null) background = gameObject.AddComponent<Image>();
        background.color = new Color(.04f, .09f, .19f, .98f);
        content = MalolosUI.Rect(transform, "AccountContent");
        content.anchorMin = content.anchorMax = content.pivot = new Vector2(.5f, .5f);
        content.sizeDelta = new Vector2(660, 1080);
        var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.spacing = 16; layout.padding = new RectOffset(20, 20, 20, 20);
        layout.childControlHeight = true; layout.childForceExpandHeight = false; layout.childForceExpandWidth = true;
        Text("MALOLOS RUSH", 54, 80, MalolosUI.Yellow);
        Text(PlayerAccount.IsGuest ? "YOUR PLAYER NAME" : "YOUR ACCOUNT", 32, 50, Color.white);
        Text(PlayerAccount.IsGuest ? "Choose your player name. Connect with Google in Settings to join the online high scores."
            : "Your username appears on the online leaderboard. You can keep playing when offline.", 26, 90, Color.white);
        username = InputField(PlayerAccount.ValidUsername(PlayerAccount.Username) ? PlayerAccount.Username : "Runner");
        Text("3–12 letters, numbers or underscores.\nOnline names are unique (ignoring capitals).", 22, 65, MalolosUI.Grey);
        if (!PlayerAccount.IsGuest)
        {
            Button("SAVE USERNAME", MalolosUI.Green, MalolosUI.GreenDark, () =>
                service.ChangeUsername(username.text, ok => { if (ok) Refresh(); }));
            Button("CONTINUE / PLAY OFFLINE", MalolosUI.Sky, MalolosUI.SkyDark, () =>
            {
                if (service.Busy) return;
                if (string.IsNullOrEmpty(PlayerAccount.Username)) { status.text = "Save a unique username first, or choose guest play."; return; }
                service.ContinueAccount(); Close();
            });
            Button("ADD GUEST SCORES TO ACCOUNT", MalolosUI.Orange, MalolosUI.OrangeDark, () =>
            {
                service.ImportGuestRuns();
            });
        }
        Button(PlayerAccount.IsGuest ? "PLAY AS GUEST" : "SIGN OUT / PLAY AS GUEST", MalolosUI.Grey, MalolosUI.GreyDark, () =>
        {
            if (!PlayerAccount.ValidUsername(username.text.Trim())) { status.text = "Use 3–12 letters, numbers or underscores."; return; }
            service.PlayGuest(username.text.Trim()); Close();
        });
        status = Text(service.Status, 25, 120, MalolosUI.YellowLight);
        status.richText = false;
        Text("Guest scores stay on this phone. Adding guest scores to an account uploads them when connected.", 21, 80, MalolosUI.Grey);
        Button("BACK", MalolosUI.Sky, MalolosUI.SkyDark, Close);
    }
    TMP_Text Text(string value, int size, float height, Color color)
    {
        var label = MalolosUI.Text(content, value, size, MalolosUI.BodyFont, color);
        label.textWrappingMode = TextWrappingModes.Normal;
        label.overflowMode = TextOverflowModes.Ellipsis;
        var layout = label.gameObject.AddComponent<LayoutElement>(); layout.preferredHeight = height;
        label.enableAutoSizing = true; label.fontSizeMin = size * .8f; label.fontSizeMax = size;
        return label;
    }
    TMP_InputField InputField(string value)
    {
        var box = MalolosUI.Img(content, "Username", MalolosUI.Rounded, Color.white, true);
        box.gameObject.AddComponent<LayoutElement>().preferredHeight = 86;
        var viewport = MalolosUI.Rect(box.transform, "Viewport"); MalolosUI.Stretch(viewport, 18);
        viewport.gameObject.AddComponent<RectMask2D>();
        var text = MalolosUI.Text(viewport, "", 36, MalolosUI.BodyFont, MalolosUI.Ink, TextAlignmentOptions.Left);
        text.richText = false; MalolosUI.Fill(text);
        var field = box.gameObject.AddComponent<TMP_InputField>();
        field.targetGraphic = box; field.textViewport = viewport; field.textComponent = text;
        field.fontAsset = MalolosUI.BodyFont; field.characterLimit = 12; field.lineType = TMP_InputField.LineType.SingleLine;
        field.text = value; field.onValidateInput += (s, i, c) => c < 128 && (char.IsLetterOrDigit(c) || c == '_') ? c : '\0';
        return field;
    }
    void Button(string label, Color color, Color edge, Action action, Color? textColor = null)
    {
        var button = MalolosUI.Chunky(content, label, color, edge, out var face, 7, 4, action, false);
        button.gameObject.AddComponent<LayoutElement>().preferredHeight = 78;
        var text = MalolosUI.Text(face, label, 28, MalolosUI.BodyFont, textColor ?? Color.white);
        MalolosUI.Fill(text, 12, 4);
    }
    void LateUpdate()
    {
        if (content == null) return;
        var rect = (RectTransform)transform;
        float keyboardFraction = Screen.height > 0 ? TouchScreenKeyboard.area.height / Screen.height : 0;
        float available = rect.rect.height * (1 - keyboardFraction) - 50;
        float height = LayoutUtility.GetPreferredHeight(content);
        float scale = Mathf.Min(1, Mathf.Min((rect.rect.width - 40) / 660, available / Mathf.Max(1080, height)));
        content.localScale = Vector3.one * Mathf.Max(.25f, scale);
        content.sizeDelta = new Vector2(660, Mathf.Max(1080, height));
        content.anchoredPosition = new Vector2(0, rect.rect.height * keyboardFraction * .5f);
    }
    void Update() { if (Input.GetKeyDown(KeyCode.Escape)) Close(); }
    void Close() { var callback = closed; Destroy(gameObject); callback?.Invoke(); }
}
