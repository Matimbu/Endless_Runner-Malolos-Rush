using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Small centred popup (e.g. "Leaving already?"): dimmed background, white card with a coloured header,
/// a message and two chunky buttons. The back button or the close splat counts as "no".
/// </summary>
public class ConfirmPopup : MonoBehaviour
{
    Action onYes, onNo;
    RectTransform card;
    float shown;

    public static ConfirmPopup Show(Canvas canvas, string title, string message, string yes, string no, Action onYes, Action onNo,
                                    bool yesIsDanger = true)
    {
        var go = new GameObject("ConfirmPopup", typeof(RectTransform));
        go.transform.SetParent(canvas.rootCanvas.transform, false);
        MalolosUI.Stretch((RectTransform)go.transform);
        go.transform.SetAsLastSibling();
        var p = go.AddComponent<ConfirmPopup>();
        p.onYes = onYes; p.onNo = onNo;
        p.Build(title, message, yes, no, yesIsDanger);
        return p;
    }

    void Build(string title, string message, string yes, string no, bool danger)
    {
        var design = MalolosUI.DesignRoot((RectTransform)transform, "Popup", out float H);
        var dim = MalolosUI.Img(design, "Dim", null, new Color(.03f, .06f, .15f, .7f), true).rectTransform;
        dim.anchorMin = Vector2.zero; dim.anchorMax = Vector2.one; float bleed = MalolosUI.Bleed(design); dim.offsetMin = new Vector2(-40 - bleed, -40); dim.offsetMax = new Vector2(40 + bleed, 40);
        var tf = MalolosUI.TitleFont;

        card = MalolosUI.Card(design, "Card", Color.white, out var cf);
        MalolosUI.PlaceC(card, 380f, H / 2f, 620f, 470f);

        var head = MalolosUI.Chunky(cf, "Header", MalolosUI.Sky, MalolosUI.SkyDark, out var hf, 7f, 5f);
        MalolosUI.PlaceC(head, 310f, 0f, 520f, 104f).localEulerAngles = new Vector3(0, 0, -2f);
        MalolosUI.Fill(MalolosUI.Outlined(MalolosUI.Gradient(MalolosUI.Text(hf, title, 60, tf, Color.white), Color.white, MalolosUI.YellowLight), .28f, 1f));

        var msg = MalolosUI.Text(cf, message, 32, MalolosUI.BodyFont, new Color(.2f, .25f, .38f));
        msg.textWrappingMode = TextWrappingModes.Normal;
        MalolosUI.PlaceC(msg.rectTransform, 310f, 200f, 540f, 150f);

        Button(cf, no, 160f, MalolosUI.Green, MalolosUI.GreenDark, () => Finish(false));
        Button(cf, yes, 460f, danger ? MalolosUI.Red : MalolosUI.Sky, danger ? MalolosUI.RedDark : MalolosUI.SkyDark, () => Finish(true));
    }

    void Button(Transform parent, string label, float cx, Color face, Color edge, Action onClick)
    {
        var b = MalolosUI.Chunky(parent, label, face, edge, out var f, 9f, 5f, onClick);
        MalolosUI.PlaceC(b, cx, 380f, 250f, 92f);
        MalolosUI.Fill(MalolosUI.Outlined(MalolosUI.Text(f, label, 48, MalolosUI.TitleFont, Color.white), .26f, .8f));
    }

    void Finish(bool yes)
    {
        Destroy(gameObject);
        (yes ? onYes : onNo)?.Invoke();
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape)) { Finish(false); return; }
        shown += Mathf.Min(Time.unscaledDeltaTime, .05f);
        float k = Mathf.Clamp01(shown / .3f);
        const float c1 = 1.70158f, c3 = c1 + 1f;
        float x = k - 1f;
        card.localScale = Vector3.one * (k >= 1f ? 1f : 1f + c3 * x * x * x + c1 * x * x);
    }
}
