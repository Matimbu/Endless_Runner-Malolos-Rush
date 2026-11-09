using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Centred popup with a scrolling text body and one CLOSE button (privacy notice, what's new). Escape closes it.
/// Text lives in Resources/InfoPages so it can be edited without code.</summary>
public class InfoPopup : MonoBehaviour
{
    RectTransform card;
    float shown;

    public static InfoPopup Show(Canvas canvas, string title, string body)
    {
        var go = new GameObject("InfoPopup", typeof(RectTransform));
        go.transform.SetParent(canvas.rootCanvas.transform, false);
        MalolosUI.Stretch((RectTransform)go.transform);
        go.transform.SetAsLastSibling();
        var p = go.AddComponent<InfoPopup>();
        p.Build(title, body);
        return p;
    }

    public static string Page(string name, string fallback)
    {
        var asset = Resources.Load<TextAsset>("InfoPages/" + name);
        return asset != null ? asset.text : fallback;
    }

    void Build(string title, string body)
    {
        var design = MalolosUI.DesignRoot((RectTransform)transform, "Popup", out float H);
        var dim = MalolosUI.Img(design, "Dim", null, new Color(.03f, .06f, .15f, .7f), true).rectTransform;
        dim.anchorMin = Vector2.zero; dim.anchorMax = Vector2.one; float bleed = MalolosUI.Bleed(design);
        dim.offsetMin = new Vector2(-40 - bleed, -40); dim.offsetMax = new Vector2(40 + bleed, 40);

        float ch = Mathf.Clamp(H - 200f, 520f, 960f);
        card = MalolosUI.Card(design, "Card", Color.white, out var cf);
        MalolosUI.PlaceC(card, 380f, H / 2f, 620f, ch);

        var head = MalolosUI.Chunky(cf, "Header", MalolosUI.Sky, MalolosUI.SkyDark, out var hf, 7f, 5f);
        MalolosUI.PlaceC(head, 310f, 0f, 520f, 104f).localEulerAngles = new Vector3(0, 0, -2f);
        MalolosUI.Fill(MalolosUI.Outlined(MalolosUI.Gradient(MalolosUI.Text(hf, title, 54, MalolosUI.TitleFont, Color.white), Color.white, MalolosUI.YellowLight), .28f, 1f));

        var view = MalolosUI.Rect(cf, "Scroll");
        MalolosUI.PlaceC(view, 310f, ch / 2f, 560f, ch - 270f);
        view.gameObject.AddComponent<RectMask2D>();
        var hit = view.gameObject.AddComponent<Image>(); hit.color = new Color(0, 0, 0, 0);
        var text = MalolosUI.Text(view, body, 28, MalolosUI.BodyFont, new Color(.2f, .25f, .38f), TextAlignmentOptions.TopLeft);
        text.textWrappingMode = TextWrappingModes.Normal;
        var tr = text.rectTransform;
        tr.anchorMin = new Vector2(0f, 1f); tr.anchorMax = new Vector2(1f, 1f); tr.pivot = new Vector2(.5f, 1f);
        tr.offsetMin = new Vector2(8f, 0f); tr.offsetMax = new Vector2(-8f, 0f);
        text.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        var scroll = view.gameObject.AddComponent<ScrollRect>();
        scroll.horizontal = false; scroll.viewport = view; scroll.content = tr;
        scroll.movementType = ScrollRect.MovementType.Clamped; scroll.scrollSensitivity = 30f;

        var close = MalolosUI.Chunky(cf, "Close", MalolosUI.Green, MalolosUI.GreenDark, out var f, 9f, 5f, Close);
        MalolosUI.PlaceC(close, 310f, ch - 70f, 300f, 92f);
        MalolosUI.Fill(MalolosUI.Outlined(MalolosUI.Text(f, "CLOSE", 48, MalolosUI.TitleFont, Color.white), .26f, .8f));
    }

    void Close() { Destroy(gameObject); }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape)) { Close(); return; }
        shown += Mathf.Min(Time.unscaledDeltaTime, .05f);
        float k = Mathf.Clamp01(shown / .3f);
        const float c1 = 1.70158f, c3 = c1 + 1f;
        float x = k - 1f;
        card.localScale = Vector3.one * (k >= 1f ? 1f : 1f + c3 * x * x * x + c1 * x * x);
    }
}
