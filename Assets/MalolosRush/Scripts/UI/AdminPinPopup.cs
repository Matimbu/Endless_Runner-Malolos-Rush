using System;
using TMPro;
using UnityEngine;

/// <summary>
/// Small PIN keypad for the Settings "ADMIN REELS" testing switch. The code is stored in the client, so this is a
/// tester convenience, not security - remove the Settings row before a public release.
/// </summary>
public sealed class AdminPinPopup : MonoBehaviour
{
    const string Pin = "1234";
    Action onSuccess;
    string entry = "";
    TMP_Text display, message;
    bool closing;

    public static AdminPinPopup Show(Canvas canvas, Action success)
    {
        var go = new GameObject("AdminPinPopup", typeof(RectTransform));
        go.transform.SetParent(canvas.rootCanvas.transform, false);
        MalolosUI.Stretch((RectTransform)go.transform);
        go.transform.SetAsLastSibling();
        var p = go.AddComponent<AdminPinPopup>();
        p.onSuccess = success;
        p.Build();
        return p;
    }

    void Build()
    {
        var design = MalolosUI.DesignRoot((RectTransform)transform, "Pin", out float H);
        var dim = MalolosUI.Img(design, "Dim", null, new Color(.03f, .06f, .15f, .78f), true).rectTransform;
        dim.anchorMin = Vector2.zero; dim.anchorMax = Vector2.one; float bleed = MalolosUI.Bleed(design);
        dim.offsetMin = new Vector2(-40 - bleed, -40); dim.offsetMax = new Vector2(40 + bleed, 40);

        var card = MalolosUI.Card(design, "Card", Color.white, out var cf);
        MalolosUI.PlaceC(card, 380f, H / 2f, 600f, 860f);
        Label(cf, "ADMIN CODE", 300, 56, 520, 70, 54, MalolosUI.Ink);
        display = Label(cf, "", 300, 150, 520, 80, 66, MalolosUI.SkyDark);
        message = Label(cf, "Enter the 4-digit code", 300, 224, 520, 44, 28, MalolosUI.Slate);

        string[] keys = { "1", "2", "3", "4", "5", "6", "7", "8", "9", "CLR", "0", "OK" };
        for (int i = 0; i < keys.Length; i++)
        {
            string k = keys[i];
            Color face = k == "OK" ? MalolosUI.Green : k == "CLR" ? MalolosUI.Orange : MalolosUI.Sky;
            Color edge = k == "OK" ? MalolosUI.GreenDark : k == "CLR" ? MalolosUI.OrangeDark : MalolosUI.SkyDark;
            var b = MalolosUI.Chunky(cf, "Key" + k, face, edge, out var f, 7, 4, () => Press(k), false);
            MalolosUI.PlaceC(b, 130 + (i % 3) * 170, 330 + (i / 3) * 105, 150, 84);
            MalolosUI.Fill(MalolosUI.Outlined(MalolosUI.Text(f, k, k.Length > 1 ? 36 : 46, MalolosUI.TitleFont, Color.white), .24f, .8f));
        }
        var cancel = MalolosUI.Chunky(cf, "Cancel", MalolosUI.Red, MalolosUI.RedDark, out var cfc, 7, 4, Close, false);
        MalolosUI.PlaceC(cancel, 300, 770, 300, 78);
        MalolosUI.Fill(MalolosUI.Outlined(MalolosUI.Text(cfc, "CANCEL", 38, MalolosUI.TitleFont, Color.white), .24f, .8f));
        Refresh();
    }

    void Press(string k)
    {
        if (k == "CLR") entry = "";
        else if (k == "OK") { Submit(); return; }
        else if (entry.Length < 4) entry += k;
        message.text = "Enter the 4-digit code"; message.color = MalolosUI.Slate;
        Refresh();
        if (entry.Length == 4) Submit();
    }

    void Submit()
    {
        if (entry == Pin) { var ok = onSuccess; Close(); ok?.Invoke(); return; }
        entry = ""; message.text = "Wrong code"; message.color = MalolosUI.Red; Refresh();
    }

    void Refresh() { display.text = new string('*', entry.Length).PadRight(4, '-'); }

    void Close() { if (closing) return; closing = true; Destroy(gameObject); }

    static TMP_Text Label(Transform parent, string text, float x, float y, float w, float h, float size, Color color)
    {
        var t = MalolosUI.Text(parent, text, size, MalolosUI.TitleFont, color);
        MalolosUI.PlaceC(t.rectTransform, x, y, w, h);
        t.enableAutoSizing = true; t.fontSizeMin = size - 10; t.fontSizeMax = size;
        return t;
    }
}
