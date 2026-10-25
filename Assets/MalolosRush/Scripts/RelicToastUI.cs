using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>One non-blocking queue for legacy relics, taught facts, laps and power-ups.</summary>
public class RelicToastUI : MonoBehaviour
{
    // Retained for existing scene serialization; the shared Takbo card owns the visible message.
    [SerializeField] private GameObject toastRoot;
    [SerializeField] private TMP_Text toastText;
    [SerializeField] private Image toastIcon;
    [SerializeField] private float displayDuration = 2.5f;
    sealed class Message
    {
        public string title, body; public float duration; public int factIndex; public Sprite icon;
        public Action presented;
    }
    readonly Queue<Message> pending = new();
    Message current;
    float remaining;
    Canvas canvas;
    RectTransform card;
    TMP_Text heading, body;
    Image icon;
    PlayerController player;
    RelicManager legacy;
    bool paused;
    public string CurrentText => current != null ? current.body : "";
    public int CurrentFactIndex => current != null ? current.factIndex : -1;
    public bool IsVisible => card != null && card.gameObject.activeInHierarchy;
    public int PendingCount => pending.Count;

    public static RelicToastUI GetOrCreate(Canvas canvas)
    {
        foreach (var existing in FindObjectsByType<RelicToastUI>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (existing.gameObject.scene == canvas.gameObject.scene && existing.GetComponentInParent<Canvas>(true) == canvas)
            {
                existing.gameObject.SetActive(true); existing.enabled = true; existing.Initialize(canvas); return existing;
            }
        var service = canvas.gameObject.AddComponent<RelicToastUI>(); service.Initialize(canvas); return service;
    }
    void Start()
    {
        if (canvas == null) Initialize(GetComponentInParent<Canvas>());
        legacy = RelicManager.Instance;
        if (legacy != null) legacy.OnRelicCollected += ShowToast;
    }
    void OnDestroy() { if (legacy != null) legacy.OnRelicCollected -= ShowToast; }
    void OnApplicationPause(bool value) => paused = value;
    void Initialize(Canvas owner)
    {
        if (card != null || owner == null || MalolosUI.Art == null) return;
        canvas = owner; player = FindFirstObjectByType<PlayerController>();
        if (toastRoot != null && toastRoot != gameObject) toastRoot.SetActive(false);
        if (toastText != null) toastText.enabled = false;
        if (toastIcon != null) toastIcon.enabled = false;
        var design = MalolosUI.DesignRoot((RectTransform)canvas.transform, "DiscoveryToast", out float height);
        design.parent.SetAsFirstSibling();
        var group = design.parent.gameObject.AddComponent<CanvasGroup>(); group.blocksRaycasts = false; group.interactable = false;
        float top = Screen.height > 0 ? (Screen.height - Screen.safeArea.yMax) / Screen.height * height : 0;
        // DON 25 Oct mockup: cream banner with the found item's icon, under the landmark card.
        card = MalolosUI.Chunky(design, "ToastQueue", MalolosUI.Cream, MalolosUI.YellowDark, out var paper, 6, 4, null, false);
        MalolosUI.PlaceC(card, 380, top + 420, 640, 104);
        foreach (int side in new[] { -1, 1 })
            for (int i = -1; i <= 1; i++)
            {
                var tick = MalolosUI.Img(card, "Spark", MalolosUI.Rounded, MalolosUI.Yellow).rectTransform;
                MalolosUI.PlaceC(tick, side < 0 ? -24 : 664, 52 + i * 30, 26, 9);
                tick.localEulerAngles = new Vector3(0, 0, side * i * 30);
            }
        icon = MalolosUI.Img(paper, "Icon", null, Color.white); icon.preserveAspect = true;
        MalolosUI.PlaceC(icon.rectTransform, 64, 52, 92, 92);
        heading = MalolosUI.Text(paper, "", 28, MalolosUI.TitleFont, MalolosUI.SkyDark);
        MalolosUI.PlaceC(heading.rectTransform, 376, 32, 500, 38); heading.alignment = TextAlignmentOptions.Left;
        heading.enableAutoSizing = true; heading.fontSizeMin = 18; heading.fontSizeMax = 28;
        body = MalolosUI.Text(paper, "", 20, MalolosUI.BodyFont, MalolosUI.Ink);
        MalolosUI.PlaceC(body.rectTransform, 376, 72, 500, 50); body.alignment = TextAlignmentOptions.Left;
        body.enableAutoSizing = true; body.fontSizeMin = 15; body.fontSizeMax = 20;
        foreach (var graphic in design.GetComponentsInChildren<Graphic>()) graphic.raycastTarget = false;
        card.gameObject.SetActive(false);
    }
    public void Enqueue(string title, string text, float seconds = 2.5f, Action presented = null, int factIndex = -1, Sprite iconSprite = null)
    {
        pending.Enqueue(new Message { title = title, body = text, duration = Mathf.Max(1, seconds), presented = presented, factIndex = factIndex, icon = iconSprite });
        if (current == null) ShowNext();
    }
    void ShowToast(RelicDefinition relic)
    {
        if (relic != null) Enqueue("RELIC FOUND!", relic.relicName, displayDuration, null, -1, relic.icon);
    }
    void ShowNext()
    {
        if (pending.Count == 0 || card == null) return;
        current = pending.Dequeue(); remaining = current.duration;
        heading.text = current.title; body.text = current.body;
        var sprite = current.icon != null ? current.icon : MalolosUI.Art.relic;
        icon.sprite = sprite; icon.enabled = sprite != null;
        card.gameObject.SetActive(true);
    }
    void Update()
    {
        if (card == null) return;
        var game = GameManager.Instance;
        bool readable = !paused && canvas.isActiveAndEnabled && Time.timeScale > 0
            && (game == null || (!game.IsPaused && !game.IsGameOver)) && (player == null || !player.IsGameOver)
            && (LandmarkShowcaseManager.Instance == null || !LandmarkShowcaseManager.Instance.IsShowcasing);
        card.gameObject.SetActive(readable && current != null);
        if (!readable) return;
        if (current == null) { ShowNext(); return; }
        remaining -= Mathf.Min(Time.unscaledDeltaTime, .1f);
        if (remaining > 0) return;
        // Mark facts only after the full foreground interval, never when queued or hidden by a crash.
        var finished = current; current = null;
        if (Application.isPlaying) finished.presented?.Invoke();
        card.gameObject.SetActive(false); ShowNext();
    }
}
