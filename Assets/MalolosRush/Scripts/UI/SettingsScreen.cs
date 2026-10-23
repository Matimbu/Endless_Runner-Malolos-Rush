using TMPro;
using UnityEngine;

/// <summary>
/// Settings: music and sound-effect sliders, mute switch and the 30/60 FPS choice. Changes are heard and felt
/// straight away and saved when the screen closes ("Adjust Volume/Mute -> Save and Return to Main Menu" in the
/// capstone flowchart). Uses the same AudioManager / DisplaySettings calls as the old panel and the pause menu.
/// </summary>
public class SettingsScreen : MenuScreen
{
    protected override string Title => "SETTINGS";
    protected override string Subtitle => "Saved when you close this screen";

    float music = 1f, sfx = 1f;
    bool muted;

    protected override void BuildContent()
    {
        var audio = AudioManager.Instance;
        if (audio != null) { music = audio.MusicVolume; sfx = audio.SfxVolume; muted = audio.IsMuted; }
        Rebuild();
    }

    void Rebuild()
    {
        ClearChildren(Content);
        float y = 20f, rowH = 150f, gap = 30f;

        SliderRow("MUSIC", y, rowH, music, v => { music = v; Apply(); }); y += rowH + gap;
        SliderRow("SOUND FX", y, rowH, sfx, v => { sfx = v; Apply(); if (Random.value < .25f) AudioManager.Play(AudioManager.Sfx.Coin); }); y += rowH + gap;

        // mute switch
        var row = Row("MUTE ALL", y, rowH);
        var sw = MalolosUI.Chunky(row, "Switch", muted ? MalolosUI.Red : MalolosUI.Green, muted ? MalolosUI.RedDark : MalolosUI.GreenDark, out var sf, 8f, 5f,
                                  () => { muted = !muted; Apply(); Rebuild(); });
        MalolosUI.PlaceC(sw, 560f, rowH / 2f, 200f, 84f);
        MalolosUI.Fill(MalolosUI.Outlined(MalolosUI.Text(sf, muted ? "MUTED" : "SOUND ON", 38, TitleFont, Color.white), .24f, .8f));
        y += rowH + gap;

        // frame rate
        var fr = Row("FRAME RATE", y, rowH);
        int[] options = { DisplaySettings.Fps30, DisplaySettings.Fps60 };
        for (int i = 0; i < 2; i++)
        {
            int fps = options[i];
            bool on = DisplaySettings.TargetFrameRate == fps;
            var b = MalolosUI.Chunky(fr, "Fps" + fps, on ? MalolosUI.Sky : new Color(.86f, .9f, .96f), on ? MalolosUI.SkyDark : MalolosUI.Grey, out var bf, 8f, 5f,
                                     () => { DisplaySettings.SetTargetFrameRate(fps); Rebuild(); });
            MalolosUI.PlaceC(b, 470f + i * 140f, rowH / 2f, 124f, 84f);
            var t = MalolosUI.Text(bf, fps.ToString(), 44, TitleFont, on ? Color.white : MalolosUI.GreyDark);
            if (on) MalolosUI.Outlined(t, .24f, .8f);
            MalolosUI.Fill(t);
        }
        var hint = Body(fr, "60 is smoother, 30 saves battery", 25, new Color(.35f, .4f, .52f));
        MalolosUI.PlaceC(hint.rectTransform, 190f, rowH / 2f + 34f, 330f, 30f);
    }

    RectTransform Row(string label, float y, float h)
    {
        var card = MalolosUI.Card(Content, label, Color.white, out var f);
        MalolosUI.PlaceC(card, 350f, y + h / 2f, 700f, h);
        var t = MalolosUI.Text(f, label, 48, TitleFont, MalolosUI.Ink, TextAlignmentOptions.Left);
        MalolosUI.PlaceC(t.rectTransform, 190f, h / 2f - 12f, 330f, 56f);
        return f;
    }

    void SliderRow(string label, float y, float h, float value, System.Action<float> onChange)
    {
        var f = Row(label, y, h);
        var t = f.GetChild(f.childCount - 1) as RectTransform;
        MalolosUI.PlaceC(t, 190f, 44f, 330f, 56f);
        var s = MalolosUI.SliderBar(f, label + "Slider", value, onChange);
        MalolosUI.PlaceC((RectTransform)s.transform, 350f, 104f, 640f, 64f);
        var pct = MalolosUI.Text(f, Mathf.RoundToInt(value * 100f) + "%", 40, TitleFont, MalolosUI.Orange, TextAlignmentOptions.Right);
        MalolosUI.Outlined(pct, .22f, 0f);
        MalolosUI.PlaceC(pct.rectTransform, 560f, 44f, 220f, 50f);
        s.onValueChanged.AddListener(v => pct.text = Mathf.RoundToInt(v * 100f) + "%");
    }

    void Apply()
    {
        if (AudioManager.Instance != null) AudioManager.Instance.SetVolumes(music, sfx, muted);
    }

    void OnDestroy()
    {
        if (AudioManager.Instance != null) AudioManager.Instance.SaveSettings();
    }
}
