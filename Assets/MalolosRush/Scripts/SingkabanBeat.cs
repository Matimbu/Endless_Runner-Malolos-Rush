using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 15 Nov 2026 (DON: build the Singkaban Beat): a rhythm-tap game that plays while the Singkaban Festival power-up (the band parade) is active.
/// Colourful bubbles appear on screen, a ring shrinks onto each one, and you tap it when the ring meets it: PERFECT (+3 coins) or GOOD (+2), doubled from a
/// 3-in-a-row combo. A miss or an early tap breaks the combo (nothing is taken away). Each bubble is a UI Button on its own overlay canvas, so only the bubble
/// takes the touch and swipes anywhere else still steer the runner. Nothing is saved or uploaded. Created once by RelicSetHUD (SingkabanBeat.Ensure()).
/// </summary>
public class SingkabanBeat : MonoBehaviour
{
    static SingkabanBeat inst;
    public static int Hits { get; private set; }
    public static int Earned { get; private set; }
    public static int Misses { get; private set; }

    const float Approach = 1.0f, GoodWindow = .34f, PerfectWindow = .16f, MissAfter = Approach + GoodWindow;
    static readonly Color32[] Party =
    {
        new Color32(237, 28, 36, 255), new Color32(255, 201, 14, 255), new Color32(0, 162, 232, 255),
        new Color32(34, 177, 76, 255), new Color32(255, 105, 180, 255), new Color32(255, 127, 39, 255),
    };

    sealed class Beat { public RectTransform root, ring; public Image face, ringImg; public Button button; public float age; public bool done; public float fade; }
    readonly List<Beat> beats = new List<Beat>();
    RectTransform area; bool running; float nextBeatAt, runTime; int combo; static Sprite circle, ringSprite;

    public static void Ensure()
    {
        if (inst != null) return;
        var go = new GameObject("SingkabanBeat");
        inst = go.AddComponent<SingkabanBeat>();
        var cv = ShowcaseQuiz.MakeCanvas(go); cv.sortingOrder = 210;
        var area = MalolosUI.Rect(go.transform, "Area"); MalolosUI.Stretch(area);
        inst.area = area;
    }

    /// <summary>For tests: taps the oldest bubble that is still waiting. Returns false when there is none.</summary>
    public static bool TapOldest() { if (inst == null) return false; foreach (var b in inst.beats) if (!b.done) { inst.Tap(b); return true; } return false; }
    /// <summary>For tests: taps the oldest waiting bubble only when its ring is right on it (a perfect tap).</summary>
    public static bool TapIfPerfect() { if (inst == null) return false; foreach (var b in inst.beats) if (!b.done) { if (Mathf.Abs(b.age - Approach) < .06f) { inst.Tap(b); return true; } return false; } return false; }
    public static int Waiting { get { int n = 0; if (inst != null) foreach (var b in inst.beats) if (!b.done) n++; return n; } }
    public static bool Running => inst != null && inst.running;

    void Update()
    {
        bool want = SingkabanParade.IsActive && Time.timeScale > 0f;
        if (want && !running) Begin();
        else if (!want && running && Time.timeScale > 0f) End();
        if (!running) return;

        float dt = Time.deltaTime; runTime += dt;
        float remaining = PowerUpManager.Instance != null ? PowerUpManager.Instance.GetRemainingDuration(PowerUpType.Ambulance) : 4f;
        if (runTime >= nextBeatAt && remaining > Approach + .2f) { Spawn(); nextBeatAt = runTime + Random.Range(.7f, .95f); }
        for (int i = beats.Count - 1; i >= 0; i--)
        {
            var b = beats[i]; b.age += dt;
            if (!b.done)
            {
                float k = Mathf.Clamp01(b.age / Approach);
                float s = Mathf.Lerp(2.6f, 1f, k); if (b.age > Approach) s = Mathf.Max(.85f, 1f - (b.age - Approach) * .4f);
                b.ring.localScale = Vector3.one * s;
                var rc = b.ringImg.color; rc.a = Mathf.Lerp(.25f, .9f, k); b.ringImg.color = rc;
                float pulse = 1f + .05f * Mathf.Sin(b.age * 14f); b.face.rectTransform.localScale = Vector3.one * pulse;
                if (b.age > MissAfter) { b.done = true; b.fade = 1f; combo = 0; Misses++; b.face.color = new Color(.6f, .6f, .65f, .8f); b.button.interactable = false; }
            }
            else
            {
                b.fade -= dt / .35f;
                b.root.localScale = Vector3.one * (1f + (1f - Mathf.Clamp01(b.fade)) * .35f);
                var c = b.face.color; c.a = Mathf.Clamp01(b.fade); b.face.color = c;
                var r2 = b.ringImg.color; r2.a = 0f; b.ringImg.color = r2;
                if (b.fade <= 0f) { Destroy(b.root.gameObject); beats.RemoveAt(i); }
            }
        }
    }

    void Begin() { running = true; runTime = 0f; nextBeatAt = .6f; combo = 0; Hits = 0; Earned = 0; Misses = 0; }

    void End()
    {
        running = false;
        foreach (var b in beats) if (b.root != null) Destroy(b.root.gameObject);
        beats.Clear();
        if (Hits >= 4)
        {
            var player = FindFirstObjectByType<PlayerController>();
            if (player != null) TanongHud.Celebrate(Earned, 1, player.transform.position + Vector3.up * .35f + player.ForwardDirection * 1.3f);
        }
    }

    void Spawn()
    {
        EnsureSprites();
        var root = MalolosUI.Rect(area, "Beat"); root.anchorMin = root.anchorMax = new Vector2(.5f, .5f); root.pivot = new Vector2(.5f, .5f);
        root.sizeDelta = new Vector2(150f, 150f);
        root.anchoredPosition = new Vector2(Random.Range(-330f, 330f), Random.Range(180f, 620f));
        var ring = MalolosUI.Rect(root, "Ring"); ring.anchorMin = ring.anchorMax = new Vector2(.5f, .5f); ring.sizeDelta = new Vector2(150f, 150f);
        var ringImg = ring.gameObject.AddComponent<Image>(); ringImg.sprite = ringSprite; ringImg.raycastTarget = false; ringImg.color = new Color(1f, 1f, 1f, .3f);
        var face = MalolosUI.Rect(root, "Face"); face.anchorMin = face.anchorMax = new Vector2(.5f, .5f); face.sizeDelta = new Vector2(120f, 120f);
        var faceImg = face.gameObject.AddComponent<Image>(); faceImg.sprite = circle; faceImg.color = Party[Random.Range(0, Party.Length)];
        var label = MalolosUI.Text(face, "TAP", 40, MalolosUI.TitleFont, Color.white); MalolosUI.Stretch(label.rectTransform); label.raycastTarget = false; MalolosUI.Outlined(label, .22f, .6f);
        var btn = face.gameObject.AddComponent<Button>(); btn.targetGraphic = faceImg; btn.transition = Selectable.Transition.None;
        var beat = new Beat { root = root, ring = ring, face = faceImg, ringImg = ringImg, button = btn };
        btn.onClick.AddListener(() => Tap(beat));
        beats.Add(beat);
    }

    void Tap(Beat b)
    {
        if (b.done || !running) return;
        float off = Mathf.Abs(b.age - Approach);
        string word; int coins = 0;
        if (off <= PerfectWindow) { word = "PERFECT"; coins = 3; }
        else if (off <= GoodWindow) { word = "GOOD"; coins = 2; }
        else { word = b.age < Approach ? "TOO EARLY" : "MISS"; }
        b.done = true; b.fade = 1f; b.button.interactable = false;
        if (coins > 0)
        {
            combo++; Hits++;
            if (combo >= 3) coins *= 2;
            Earned += coins;
            var gm = GameManager.Instance; if (gm != null) gm.AddCoins(coins);
            if (word == "PERFECT") AudioManager.Play(AudioManager.Sfx.PowerUp);
            Float(b.root.anchoredPosition, word + (combo >= 3 ? "  x2" : "") + "  +" + coins, new Color32(255, 201, 14, 255));
        }
        else { combo = 0; Misses++; Float(b.root.anchoredPosition, word, new Color32(222, 92, 92, 255)); b.face.color = new Color(.6f, .6f, .65f, .9f); }
    }

    void Float(Vector2 at, string text, Color color)
    {
        var rt = MalolosUI.Rect(area, "BeatLabel"); rt.anchorMin = rt.anchorMax = new Vector2(.5f, .5f); rt.sizeDelta = new Vector2(520f, 80f); rt.anchoredPosition = at + new Vector2(0f, 110f);
        var t = MalolosUI.Text(rt, text, 52, MalolosUI.TitleFont, color); MalolosUI.Stretch(t.rectTransform); t.raycastTarget = false; MalolosUI.Outlined(t, .28f, .8f);
        rt.gameObject.AddComponent<FloatUp>();
    }

    sealed class FloatUp : MonoBehaviour
    {
        float age;
        void Update()
        {
            age += Time.unscaledDeltaTime;
            var rt = (RectTransform)transform; rt.anchoredPosition += new Vector2(0f, 150f * Time.unscaledDeltaTime);
            var t = GetComponentInChildren<TMP_Text>(); if (t != null) t.alpha = Mathf.Clamp01(1f - (age - .35f) / .45f);
            if (age > .8f) Destroy(gameObject);
        }
    }

    // two soft white sprites made once at runtime (a disc and a ring), so no art file or built-in resource is needed in a build
    static void EnsureSprites()
    {
        if (circle != null && ringSprite != null) return;
        const int n = 128; var disc = new Texture2D(n, n, TextureFormat.RGBA32, false); var ring = new Texture2D(n, n, TextureFormat.RGBA32, false);
        disc.wrapMode = ring.wrapMode = TextureWrapMode.Clamp;
        float c = (n - 1) * .5f, r = n * .5f - 1f;
        for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
        {
            float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c));
            float a = Mathf.Clamp01(r - d);                                   // 1 px soft edge
            disc.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            float ra = Mathf.Clamp01(Mathf.Min(r - d, d - (r - 9f)));          // a 9 px wide band
            ring.SetPixel(x, y, new Color(1f, 1f, 1f, ra));
        }
        disc.Apply(); ring.Apply();
        circle = Sprite.Create(disc, new Rect(0, 0, n, n), new Vector2(.5f, .5f), 100f);
        ringSprite = Sprite.Create(ring, new Rect(0, 0, n, n), new Vector2(.5f, .5f), 100f);
    }
}
