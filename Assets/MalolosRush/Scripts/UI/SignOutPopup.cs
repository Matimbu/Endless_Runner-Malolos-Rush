using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Asks before signing out when the player taps their connected Google account in Settings (DON's 1 Nov design).</summary>
public sealed class SignOutPopup : MonoBehaviour
{
    static SignOutPopup current;
    public static bool IsOpen => current != null;
    Action onSignOut;
    bool closing;

    public static SignOutPopup Show(Canvas canvas, string username, Action signOut)
    {
        var go = new GameObject("SignOutPopup", typeof(RectTransform));
        go.transform.SetParent(canvas.rootCanvas.transform, false);
        MalolosUI.Stretch((RectTransform)go.transform);
        go.transform.SetAsLastSibling();
        var popup = go.AddComponent<SignOutPopup>();
        popup.onSignOut = signOut;
        current = popup;
        popup.Build(username);
        return popup;
    }

    void Build(string username)
    {
        var design = MalolosUI.DesignRoot((RectTransform)transform, "Popup", out float H);
        float bleed = MalolosUI.Bleed(design);
        var dim = MalolosUI.Img(design, "Dim", null, new Color(.03f, .06f, .15f, .72f), true);
        var dimRect = dim.rectTransform;
        dimRect.anchorMin = Vector2.zero; dimRect.anchorMax = Vector2.one;
        dimRect.offsetMin = new Vector2(-40 - bleed, -40); dimRect.offsetMax = new Vector2(40 + bleed, 40);
        var dimButton = dim.gameObject.AddComponent<Button>();
        dimButton.transition = Selectable.Transition.None;
        dimButton.onClick.AddListener(Close);

        var card = MalolosUI.Img(design, "Card", MalolosUI.Rounded, new Color32(58, 128, 210, 255), true).rectTransform;
        MalolosUI.PlaceC(card, 380, H * .5f, 620, 430);
        var sheet = MalolosUI.Stretch(MalolosUI.Img(card, "Sheet", MalolosUI.Rounded, Color.white).rectTransform, 14);

        var account = MalolosUI.Chunky(sheet, "Connected", MalolosUI.Green, MalolosUI.GreenDark, out var af, 7, 4, null, false);
        MalolosUI.PlaceC(account, 296, 76, 520, 88);
        var pad = MalolosUI.Img(af, "Gamepad", Icon("Gamepad"), Color.white); pad.preserveAspect = true;
        MalolosUI.PlaceC(pad.rectTransform, 60, 44, 68, 68);
        var name = MalolosUI.Outlined(MalolosUI.Text(af, "CONNECTED AS " + (username ?? "").ToUpperInvariant(), 38, MalolosUI.TitleFont, Color.white), .2f, .5f);
        name.enableAutoSizing = true; name.fontSizeMin = 24; name.fontSizeMax = 38;
        MalolosUI.PlaceC(name.rectTransform, 300, 44, 390, 60);

        var question = MalolosUI.Text(sheet, "Would you like to sign out of this account?", 34, MalolosUI.BodyFont, MalolosUI.Ink);
        question.textWrappingMode = TextWrappingModes.Normal;
        MalolosUI.PlaceC(question.rectTransform, 296, 194, 500, 100);

        var signOut = MalolosUI.Chunky(sheet, "SignOut", new Color32(238, 92, 42, 255), MalolosUI.RedDark, out var sf, 7, 4, SignOut, false);
        MalolosUI.PlaceC(signOut, 158, 322, 272, 90);
        var signOutText = MalolosUI.Outlined(MalolosUI.Text(sf, "SIGN OUT", 40, MalolosUI.TitleFont, Color.white), .2f, .5f);
        MalolosUI.PlaceC(signOutText.rectTransform, 112, 45, 170, 60);
        var door = MalolosUI.Img(sf, "Icon", Icon("SignOut"), Color.white); door.preserveAspect = true;
        MalolosUI.PlaceC(door.rectTransform, 226, 45, 46, 46);

        var cancel = MalolosUI.Chunky(sheet, "Cancel", MalolosUI.Sky, MalolosUI.SkyDark, out var cf, 7, 4, Close, false);
        MalolosUI.PlaceC(cancel, 436, 322, 248, 90);
        MalolosUI.Fill(MalolosUI.Outlined(MalolosUI.Text(cf, "CANCEL", 40, MalolosUI.TitleFont, Color.white), .2f, .5f));
    }

    public static Sprite Icon(string name) => Resources.Load<Sprite>("SettingsConnect_v01/Icon_" + name);

    void SignOut()
    {
        if (closing) return;
        var action = onSignOut;
        Close();
        action?.Invoke();
    }

    void Close()
    {
        if (closing) return;
        closing = true;
        current = null;
        Destroy(gameObject);
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape)) Close();
    }

    void OnDestroy()
    {
        if (current == this) current = null;
    }
}
