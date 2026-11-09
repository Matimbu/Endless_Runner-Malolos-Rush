using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Player-facing reel start with a loading screen (9 Nov, DON). Building a reel stage is heavy on a phone (the Casa Real
/// stage alone has about 1,500 parts), and used to freeze the screen with no feedback. The Editor tools keep the synchronous Play.</summary>
public sealed partial class HeritageReelPlayer
{
    public static HeritageReelPlayer PlayWithLoading(HeritageReelDefinition reel, Action closed = null)
    {
        if (reel == null || !reel.IsPlayable) return null;
        var go = new GameObject("HeritageReelPlayer");
        var p = go.AddComponent<HeritageReelPlayer>();
        p.def = reel; p.onClosed = closed;
        p.StartCoroutine(p.BuildWithLoading());
        return p;
    }

    IEnumerator BuildWithLoading()
    {
        var loading = loadingOverlay = ReelLoadingOverlay.Show(string.IsNullOrEmpty(def.title) ? "Heritage reel" : def.title);
        // Let the loading screen render before the heavy work starts.
        yield return null; yield return null;
        loading.SetProgress(.1f);
        ComputeShotStarts(); yield return null;
        loading.SetProgress(.2f);
        BuildStage(); yield return null;                 // loads and creates the models (the slow part)
        loading.SetProgress(.7f);
        BuildCamera(); BuildUI(); yield return null;
        loading.SetProgress(.85f);
        BuildReelMusic(); BuildMasterTimeline(); yield return null;
        loading.SetProgress(1f);
        Restart();
        ready = true;
        loading.Hide();
    }

    ReelLoadingOverlay loadingOverlay;
}

/// <summary>The game's own loading screen (same layout as SceneLoader's: dark sky, yellow MALOLOS RUSH title, subtitle, bar),
/// with the reel's own subtitle. Drawn above every other canvas.</summary>
public sealed class ReelLoadingOverlay : MonoBehaviour
{
    RectTransform fill; TMP_Text subtitle; float shown, progress, shownProgress;
    string subtitleBase;

    public static ReelLoadingOverlay Show(string reelTitle)
    {
        var go = new GameObject("ReelLoading", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(CanvasGroup), typeof(GraphicRaycaster));
        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 32600;
        var scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(760f, 1350f); scaler.matchWidthOrHeight = 0f;
        var overlay = go.AddComponent<ReelLoadingOverlay>();
        overlay.Build(go.transform, reelTitle);
        return overlay;
    }

    static Image Box(Transform parent, string name, Color color, bool rounded)
    {
        var g = new GameObject(name, typeof(RectTransform), typeof(Image)); g.transform.SetParent(parent, false);
        var img = g.GetComponent<Image>(); img.color = color;
        if (rounded) { img.sprite = MalolosUI.Rounded; img.type = Image.Type.Sliced; }
        return img;
    }

    static TextMeshProUGUI Label(Transform parent, string name, string text, float size, Color color, TMP_FontAsset font)
    {
        var g = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI)); g.transform.SetParent(parent, false);
        var t = g.GetComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.text = text; t.fontSize = size; t.color = color; t.alignment = TextAlignmentOptions.Center; t.raycastTarget = false;
        t.textWrappingMode = TextWrappingModes.Normal;
        return t;
    }

    static void Place(RectTransform r, Vector2 pos, Vector2 size)
    {
        r.anchorMin = r.anchorMax = r.pivot = new Vector2(.5f, .5f); r.anchoredPosition = pos; r.sizeDelta = size;
    }

    void Build(Transform root, string reelTitle)
    {
        var bg = Box(root, "Background", MalolosUI.SkyDark, false).rectTransform;
        bg.anchorMin = Vector2.zero; bg.anchorMax = Vector2.one; bg.offsetMin = bg.offsetMax = Vector2.zero;

        var title = Label(root, "Title", "MALOLOS RUSH", 76f, MalolosUI.Yellow, MalolosUI.TitleFont);
        Place(title.rectTransform, new Vector2(0f, 110f), new Vector2(700f, 110f));
        title.outlineWidth = 0.25f; title.outlineColor = MalolosUI.Ink;

        subtitleBase = "Binubuksan ang kasaysayan";
        subtitle = Label(root, "Subtitle", subtitleBase + "...", 34f, MalolosUI.Cream, MalolosUI.BodyFont);
        Place(subtitle.rectTransform, new Vector2(0f, 30f), new Vector2(700f, 60f));

        var track = Box(root, "BarTrack", MalolosUI.Ink, true);
        Place(track.rectTransform, new Vector2(0f, -60f), new Vector2(520f, 44f));
        var bar = Box(track.transform, "Bar", MalolosUI.Yellow, true);
        fill = bar.rectTransform;
        fill.anchorMin = new Vector2(0f, 0f); fill.anchorMax = new Vector2(0f, 1f); fill.pivot = new Vector2(0f, .5f);
        fill.offsetMin = new Vector2(6f, 6f); fill.offsetMax = new Vector2(6f, -6f);

        var name = Label(root, "ReelName", reelTitle, 28f, MalolosUI.Cream, MalolosUI.BodyFont);
        Place(name.rectTransform, new Vector2(0f, -130f), new Vector2(640f, 80f));
        SetBar(0f);
    }

    public void SetProgress(float value) { progress = Mathf.Clamp01(value); }
    public void Hide() { Destroy(gameObject); }

    void SetBar(float p) { if (fill != null) fill.sizeDelta = new Vector2(Mathf.Max(24f, 508f * Mathf.Clamp01(p)), fill.sizeDelta.y); }

    void Update()
    {
        shown += Time.unscaledDeltaTime;
        shownProgress = Mathf.MoveTowards(shownProgress, progress, Time.unscaledDeltaTime * 1.5f);
        SetBar(shownProgress);
        if (subtitle != null) subtitle.text = subtitleBase + new string('.', 1 + (int)(shown * 2f) % 3);
    }
}
