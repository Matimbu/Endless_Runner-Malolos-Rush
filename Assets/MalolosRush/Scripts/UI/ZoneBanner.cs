using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>30 Nov 2026 (Claude Code; DON: "not arch in the road, maybe just a HUD like an arch design so it displays where we are, the zone now").
/// A gateway-shaped banner slides down at the top of the screen when the runner enters a named street (StreetArch) or reaches a
/// landmark (LandmarkArrival): gold pillars, a cream arched crest with a golden sun, a red band, a navy name plate with a gold edge
/// (name + a second line) and a row of small banderitas. Holds ~2.8 s, then slides back up. Display only: no taps.</summary>
public sealed class ZoneBanner : MonoBehaviour
{
    static ZoneBanner instance;
    static Sprite circle;
    RectTransform root; CanvasGroup group; TMP_Text title, sub; Coroutine running; float topInset, shownAt;

    static readonly Color Navy = new Color32(22, 33, 64, 255), Cream = new Color32(250, 240, 214, 255), Gold = new Color32(255, 196, 48, 255),
        Red = new Color32(196, 34, 40, 255), Blue = new Color32(40, 100, 210, 255);

    const float Scale = .74f;   // fits above the streak / multiplier pills on a 9:16 phone (checked 30 Nov)
    /// <summary>1 Dec (DON): while the Karatig jeepney signboard holds the top of the HUD, the arch banner stays away.</summary>
    public static bool Suppressed;
    public static void Hide() { if (instance != null && instance.group != null) { if (instance.running != null) instance.StopCoroutine(instance.running); instance.running = null; instance.group.alpha = 0f; } }
    public static void Show(string name, string line)
    {
        if (Suppressed) return;
        if (instance == null) { var go = new GameObject("ZoneBanner"); instance = go.AddComponent<ZoneBanner>(); instance.Build(); }
        instance.Play(name, line);
    }

    static Sprite Circle
    {
        get
        {
            if (circle != null) return circle;
            const int n = 128; var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
            { float dx = x + .5f - n * .5f, dy = y + .5f - n * .5f; tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(n * .5f - 1f - Mathf.Sqrt(dx * dx + dy * dy)))); }
            tex.Apply();
            return circle = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(.5f, .5f), 100f);
        }
    }

    Image Shape(Transform parent, string name, Sprite s, Color c, float cx, float cy, float w, float h, float rot = 0f)
    {
        var img = MalolosUI.Img(parent, name, s, c); img.preserveAspect = false; img.raycastTarget = false;
        MalolosUI.PlaceC(img.rectTransform, cx, cy, w, h);
        if (rot != 0f) img.rectTransform.localRotation = Quaternion.Euler(0f, 0f, rot);
        return img;
    }

    // 30 Nov (DON: "make the arch like this architecture design, same with our game art style" + his photos of the Malolos city arch):
    // dark stone pillars with cream arched niches, a stone beam with the name in big spaced letters and the second line on a cream band,
    // round gold seals, a golden sunburst with a little church on top, and cannons on red wagon wheels with Philippine flags on the pillars.
    static readonly Color Stone = new Color32(78, 82, 90, 255), StoneLight = new Color32(104, 109, 118, 255), StoneDark = new Color32(52, 55, 62, 255),
        Sun = new Color32(255, 214, 90, 255), Terracotta = new Color32(184, 88, 60, 255), ChurchStone = new Color32(150, 128, 110, 255), Wheel = new Color32(170, 42, 36, 255);

    void Build()
    {
        var canvas = ShowcaseQuiz.MakeCanvas(gameObject); canvas.sortingOrder = 186;
        foreach (var gr in GetComponents<GraphicRaycaster>()) Destroy(gr);   // display only, never eats a swipe
        var sa = Screen.safeArea; topInset = Screen.height > 0 ? (Screen.height - sa.yMax) / Screen.height * 1920f : 0f;
        root = MalolosUI.Rect(transform, "Gateway");
        root.anchorMin = root.anchorMax = new Vector2(.5f, 1f); root.pivot = new Vector2(.5f, 1f); root.sizeDelta = new Vector2(700f, 420f);
        group = root.gameObject.AddComponent<CanvasGroup>(); group.alpha = 0f; group.blocksRaycasts = false; group.interactable = false;

        // the golden sunburst behind the church (top half of a fan of rays, clipped)
        var burst = MalolosUI.Rect(root, "Burst"); MalolosUI.PlaceC(burst, 350f, 92f, 330f, 160f); burst.gameObject.AddComponent<RectMask2D>();
        var fan = MalolosUI.Rect(burst, "Fan"); MalolosUI.PlaceC(fan, 165f, 160f, 10f, 10f);
        for (int k = 0; k < 9; k++) Shape(fan, "Ray", MalolosUI.Rounded, k % 2 == 0 ? Gold : Sun, 5f, 5f, 340f, 30f, k * 20f + 10f);
        Shape(burst, "SunInk", Circle, StoneDark, 165f, 160f, 150f, 150f);
        Shape(burst, "SunDisc", Circle, Gold, 165f, 160f, 140f, 140f);
        // the church in front of the sun: bell tower (left) and facade with a curved gable
        Shape(root, "TowerInk", MalolosUI.Rounded, StoneDark, 318f, 120f, 40f, 92f);
        Shape(root, "Tower", MalolosUI.Rounded, Terracotta, 318f, 120f, 32f, 86f);
        Shape(root, "TowerTop", MalolosUI.Rounded, Terracotta, 318f, 72f, 20f, 22f);
        for (int k = 0; k < 2; k++) Shape(root, "TowerWin", MalolosUI.Rounded, StoneDark, 318f, 100f + k * 30f, 10f, 16f);
        Shape(root, "FacadeInk", MalolosUI.Rounded, StoneDark, 372f, 140f, 82f, 54f);
        Shape(root, "Facade", MalolosUI.Rounded, ChurchStone, 372f, 140f, 76f, 48f);
        Shape(root, "Gable", Circle, ChurchStone, 372f, 118f, 50f, 34f);
        Shape(root, "Door", MalolosUI.Rounded, StoneDark, 372f, 152f, 18f, 24f);
        Shape(root, "Rose", Circle, Sun, 372f, 126f, 12f, 12f);

        // pillars: dark stone with block lines, a cream arched niche, cream cap
        foreach (float x in new[] { 62f, 638f })
        {
            Shape(root, "PillarInk", MalolosUI.Rounded, StoneDark, x, 292f, 110f, 242f);
            Shape(root, "Pillar", MalolosUI.Rounded, Stone, x, 292f, 100f, 234f);
            for (int k = 0; k < 6; k++) Shape(root, "Block", null, StoneLight, x, 196f + k * 36f, 96f, 3f);
            Shape(root, "NicheTrim", MalolosUI.Rounded, Cream, x, 322f, 46f, 74f);
            Shape(root, "NicheTop", Circle, Cream, x, 290f, 46f, 40f);
            Shape(root, "Niche", MalolosUI.Rounded, StoneDark, x, 326f, 30f, 60f);
            Shape(root, "NicheIn", Circle, StoneDark, x, 298f, 30f, 28f);
            Shape(root, "Cap", MalolosUI.Rounded, Cream, x, 172f, 118f, 16f);
            // a cannon on a red wagon wheel, pointing outward, and a small Philippine flag
            float s = x < 350f ? -1f : 1f;
            Shape(root, "BarrelInk", MalolosUI.Rounded, StoneDark, x + s * 22f, 140f, 78f, 22f, s * -22f);
            Shape(root, "Barrel", MalolosUI.Rounded, new Color32(70, 66, 62, 255), x + s * 22f, 140f, 72f, 16f, s * -22f);
            Shape(root, "WheelInk", Circle, StoneDark, x - s * 6f, 150f, 52f, 52f);
            Shape(root, "Wheel", Circle, Wheel, x - s * 6f, 150f, 46f, 46f);
            Shape(root, "WheelIn", Circle, Stone, x - s * 6f, 150f, 30f, 30f);
            for (int k = 0; k < 4; k++) Shape(root, "Spoke", MalolosUI.Rounded, Wheel, x - s * 6f, 150f, 40f, 5f, k * 45f);
            Shape(root, "Hub", Circle, Gold, x - s * 6f, 150f, 10f, 10f);
            float fx = x - s * 36f;
            Shape(root, "Pole", MalolosUI.Rounded, StoneDark, fx, 112f, 4f, 76f);
            Shape(root, "FlagBlue", null, Blue, fx + s * -17f, 82f, 32f, 9f);
            Shape(root, "FlagRed", null, Red, fx + s * -17f, 91f, 32f, 9f);
            Shape(root, "FlagWhite", null, Cream, fx + s * -6f, 86f, 12f, 12f, 45f);
        }

        // the beam: stone with cream trims, the second line on a cream band, the name in big spaced letters, gold seals at the ends
        Shape(root, "BandInk", MalolosUI.Rounded, StoneDark, 350f, 190f, 470f, 38f);
        Shape(root, "Band", MalolosUI.Rounded, Cream, 350f, 190f, 462f, 30f);
        sub = MalolosUI.Text(root, "", 22, MalolosUI.TitleFont, StoneDark); MalolosUI.PlaceC(sub.rectTransform, 350f, 190f, 440f, 28f);
        sub.alignment = TextAlignmentOptions.Center; sub.characterSpacing = 6f; sub.raycastTarget = false;
        Shape(root, "BeamInk", MalolosUI.Rounded, StoneDark, 350f, 244f, 520f, 76f);
        Shape(root, "Beam", null, Stone, 350f, 244f, 512f, 68f);
        Shape(root, "BeamBlock", null, StoneLight, 350f, 244f, 512f, 2f);
        Shape(root, "TrimTop", null, Cream, 350f, 212f, 520f, 6f);
        Shape(root, "TrimBottom", null, Cream, 350f, 279f, 540f, 8f);
        title = MalolosUI.Text(root, "", 46, MalolosUI.TitleFont, Cream); MalolosUI.PlaceC(title.rectTransform, 350f, 246f, 370f, 56f);
        title.alignment = TextAlignmentOptions.Center; title.enableAutoSizing = true; title.fontSizeMin = 22; title.fontSizeMax = 46; title.characterSpacing = 6f; title.raycastTarget = false;
        foreach (float x in new[] { 134f, 566f })
        {
            Shape(root, "SealInk", Circle, StoneDark, x, 244f, 48f, 48f);
            Shape(root, "Seal", Circle, Cream, x, 244f, 42f, 42f);
            Shape(root, "SealRing", Circle, Blue, x, 244f, 32f, 32f);
            Shape(root, "SealSun", Circle, Gold, x, 244f, 20f, 20f);
        }
    }

    // 9 Dec (phone test: the arch sat half-faded in the HUD for 12+ s): when this object is switched off mid-fade (the retained-city loader
    // parks the gameplay objects), Unity kills the fade coroutine and the alpha freezes. Clear it when switched off, and fade out any
    // banner left showing with no fade running.
    void OnDisable() { running = null; if (group != null) group.alpha = 0f; }
    void Update()
    {
        if (group == null || group.alpha <= 0f) return;
        // a banner lasts 3.5 s at most: past that (fade killed, or restarted every frame) it fades away regardless
        if (running != null && Time.unscaledTime - shownAt > 4.5f) { StopCoroutine(running); running = null; }
        if (running == null) group.alpha = Mathf.MoveTowards(group.alpha, 0f, Time.unscaledDeltaTime * 3f);
    }

    void Play(string name, string line)
    {
        if (running != null && title.text == name) return;   // same street again while it shows: keep the one already playing
        title.text = name; sub.text = line; shownAt = Time.unscaledTime;
        if (running != null) StopCoroutine(running);
        running = StartCoroutine(Run());
    }

    IEnumerator Run()
    {
        // 7 Dec (DON: "the arch hides the coins and numbers in the HUD"): the arch comes down under the HUD rows (it sat over the right ends
        // of the coin and key bars), and under the event label / karatula when an event is on
        float shown = -ThemedEvents.HudClearTop - (ThemedEvents.Busy ? ThemedEvents.EventUiHeight : 0f) - topInset, hidden = shown + 140f;   // drops in a short way (fading), so it never sweeps across the HUD
        for (float a = 0f; a < .38f; a += Time.unscaledDeltaTime)
        {
            float k = a / .38f, e = 1f - Mathf.Pow(1f - k, 3f);
            root.anchoredPosition = new Vector2(0f, Mathf.Lerp(hidden, shown, e) - 14f * Mathf.Sin(k * Mathf.PI));
            group.alpha = Mathf.Clamp01(k * 2f); root.localScale = Vector3.one * Scale * Mathf.Lerp(.92f, 1f, e);
            yield return null;
        }
        root.anchoredPosition = new Vector2(0f, shown); group.alpha = 1f; root.localScale = Vector3.one * Scale;
        AudioManager.PlayAccent(1.25f, .35f);
        for (float a = 0f; a < 2.8f; a += Time.unscaledDeltaTime) yield return null;
        for (float a = 0f; a < .32f; a += Time.unscaledDeltaTime)
        {
            float k = a / .32f;
            root.anchoredPosition = new Vector2(0f, Mathf.Lerp(shown, hidden, k * k)); group.alpha = 1f - k;
            yield return null;
        }
        group.alpha = 0f; running = null;
    }
}


