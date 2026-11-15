using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 15 Nov 2026: one-time "How old are you?" popup before the first run. A 4-stop slider picks an age BAND (see AgeBand): saved on the phone only,
/// never uploaded. It only gives younger players more time in the quiz rounds. Same look as ConfirmPopup (Sky header, chunky buttons).
/// </summary>
public class AgeBandPopup : MonoBehaviour
{
    Action onDone;
    RectTransform card;
    TMP_Text bandText, titleText;
    float shown;
    int value = 2;

    /// <summary>Shows the popup if no band was chosen yet; otherwise calls onDone straight away.</summary>
    public static void ShowIfNeeded(Canvas canvas, Action onDone)
    {
        if (AgeBand.IsSet || canvas == null) { onDone?.Invoke(); return; }
        var go = new GameObject("AgeBandPopup", typeof(RectTransform));
        go.transform.SetParent(canvas.rootCanvas.transform, false);
        MalolosUI.Stretch((RectTransform)go.transform);
        go.transform.SetAsLastSibling();
        var p = go.AddComponent<AgeBandPopup>();
        p.onDone = onDone;
        p.Build();
    }

    void Build()
    {
        var design = MalolosUI.DesignRoot((RectTransform)transform, "Popup", out float H);
        var dim = MalolosUI.Img(design, "Dim", null, new Color(.03f, .06f, .15f, .7f), true).rectTransform;
        dim.anchorMin = Vector2.zero; dim.anchorMax = Vector2.one; float bleed = MalolosUI.Bleed(design); dim.offsetMin = new Vector2(-40 - bleed, -40); dim.offsetMax = new Vector2(40 + bleed, 40);
        var tf = MalolosUI.TitleFont;

        card = MalolosUI.Card(design, "Card", Color.white, out var cf);
        MalolosUI.PlaceC(card, 380f, H / 2f, 620f, 700f);
        var head = MalolosUI.Chunky(cf, "Header", MalolosUI.Sky, MalolosUI.SkyDark, out var hf, 7f, 5f);
        MalolosUI.PlaceC(head, 310f, 0f, 520f, 104f).localEulerAngles = new Vector3(0, 0, -2f);
        MalolosUI.Fill(MalolosUI.Outlined(MalolosUI.Gradient(MalolosUI.Text(hf, "HOW OLD ARE YOU?", 52, tf, Color.white), Color.white, MalolosUI.YellowLight), .28f, 1f));

        var msg = MalolosUI.Text(cf, "Younger explorers get more time in the quiz rounds.\nThis stays on your phone only. It is never sent anywhere.", 26, MalolosUI.BodyFont, new Color(.2f, .25f, .38f));
        msg.textWrappingMode = TextWrappingModes.Normal;
        MalolosUI.PlaceC(msg.rectTransform, 310f, 190f, 540f, 120f);

        bandText = MalolosUI.Text(cf, "", 84, tf, MalolosUI.SkyDark); MalolosUI.PlaceC(bandText.rectTransform, 310f, 320f, 540f, 100f);
        titleText = MalolosUI.Text(cf, "", 34, MalolosUI.BodyFont, new Color(.2f, .25f, .38f)); titleText.fontStyle = FontStyles.Bold; MalolosUI.PlaceC(titleText.rectTransform, 310f, 392f, 540f, 44f);

        // the slider: 4 stops, whole numbers
        var trackImg = MalolosUI.Img(cf, "Track", MalolosUI.Rounded, MalolosUI.GreyDark, true);
        var track = trackImg.rectTransform; MalolosUI.PlaceC(track, 310f, 470f, 480f, 26f);
        var slider = track.gameObject.AddComponent<Slider>();
        var fillArea = MalolosUI.Rect(track, "FillArea"); MalolosUI.Stretch(fillArea);
        var fill = MalolosUI.Img(fillArea, "Fill", MalolosUI.Rounded, MalolosUI.Green); var fr = fill.rectTransform;
        fr.anchorMin = new Vector2(0f, 0f); fr.anchorMax = new Vector2(0f, 1f); fr.offsetMin = fr.offsetMax = Vector2.zero;
        var slideArea = MalolosUI.Rect(track, "HandleSlideArea"); MalolosUI.Stretch(slideArea); slideArea.offsetMin = new Vector2(28f, 0f); slideArea.offsetMax = new Vector2(-28f, 0f);
        var handle = MalolosUI.Img(slideArea, "Handle", MalolosUI.Rounded, Color.white, true); var hr = handle.rectTransform;
        hr.anchorMin = hr.anchorMax = new Vector2(0f, .5f); hr.sizeDelta = new Vector2(56f, 56f);
        var ring = MalolosUI.Img(hr, "Ring", MalolosUI.Rounded, MalolosUI.GreenDark); MalolosUI.Stretch(ring.rectTransform, 8f);
        handle.type = Image.Type.Simple; ring.type = Image.Type.Simple;   // a round knob, not a stretched oval
        slider.fillRect = fr; slider.handleRect = hr; slider.targetGraphic = handle; slider.direction = Slider.Direction.LeftToRight;
        slider.minValue = 0; slider.maxValue = AgeBand.Names.Length - 1; slider.wholeNumbers = true;
        slider.onValueChanged.AddListener(v => { value = Mathf.RoundToInt(v); Refresh(); });
        value = AgeBand.Index; slider.value = value;

        // tick labels under the four stops
        float step = (480f - 56f) / (AgeBand.Names.Length - 1);
        for (int i = 0; i < AgeBand.Names.Length; i++)
        {
            var t = MalolosUI.Text(cf, AgeBand.Names[i], 30, tf, new Color(.2f, .25f, .38f));
            MalolosUI.PlaceC(t.rectTransform, 310f - 240f + 28f + i * step, 530f, 120f, 40f);
        }

        var go = MalolosUI.Chunky(cf, "Go", MalolosUI.Green, MalolosUI.GreenDark, out var gf, 9f, 5f, () => Finish(true));
        MalolosUI.PlaceC(go, 310f, 610f, 340f, 92f);
        MalolosUI.Fill(MalolosUI.Outlined(MalolosUI.Text(gf, "START", 54, tf, Color.white), .26f, .8f));
        Refresh();
    }

    void Refresh()
    {
        if (bandText != null) bandText.text = AgeBand.Names[Mathf.Clamp(value, 0, AgeBand.Names.Length - 1)];
        if (titleText != null) titleText.text = AgeBand.Titles[Mathf.Clamp(value, 0, AgeBand.Titles.Length - 1)];
    }

    void Finish(bool chosen)
    {
        if (chosen) AgeBand.Set(value);
        Destroy(gameObject);
        if (chosen) onDone?.Invoke();   // back / Escape closes it without starting the run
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
