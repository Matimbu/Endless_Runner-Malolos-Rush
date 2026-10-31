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
        public int priority;
        public string key;
    }
    readonly List<Message> pending = new();
    readonly Dictionary<string, float> recent = new();
    public enum Priority { Routine, Discovery, Milestone }
    CanvasGroup visibility;
    Vector2 restingPosition;
    float gap, age;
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
        // Quiet card attached to the HUD, above the road's focal area.
        card = MalolosUI.Chunky(design, "ToastQueue", MalolosUI.Cream, MalolosUI.SkyDark, out var paper, 2, 2, null, false);
        MalolosUI.PlaceC(card, 380, top + 408, 560, 88);
        restingPosition = card.anchoredPosition;
        visibility = card.gameObject.AddComponent<CanvasGroup>();
        visibility.blocksRaycasts = false; visibility.interactable = false;
        icon = MalolosUI.Img(paper, "Icon", null, Color.white); icon.preserveAspect = true;
        MalolosUI.PlaceC(icon.rectTransform, 38, 42, 48, 48);
        heading = MalolosUI.Text(paper, "", 24, MalolosUI.TitleFont, MalolosUI.SkyDark);
        MalolosUI.PlaceC(heading.rectTransform, 306, 24, 464, 32); heading.alignment = TextAlignmentOptions.Left;
        heading.enableAutoSizing = true; heading.fontSizeMin = 20; heading.fontSizeMax = 24;
        heading.overflowMode = TextOverflowModes.Ellipsis;
        body = MalolosUI.Text(paper, "", 20, MalolosUI.BodyFont, MalolosUI.Ink);
        MalolosUI.PlaceC(body.rectTransform, 306, 60, 464, 40); body.alignment = TextAlignmentOptions.TopLeft;
        body.textWrappingMode = TextWrappingModes.Normal;
        foreach (var graphic in design.GetComponentsInChildren<Graphic>()) graphic.raycastTarget = false;
        card.gameObject.SetActive(false);
    }
    public bool Enqueue(string title, string text, float seconds = 2.5f, Action presented = null, int factIndex = -1, Sprite iconSprite = null, Priority priority = Priority.Routine)
    {
        string key = title + "\n" + text;
        if ((current != null && current.key == key) || pending.Exists(m => m.key == key)) return false;
        if (presented == null && recent.TryGetValue(key, out float last) && Time.unscaledTime - last < 8) return false;
        // Facts have completion callbacks: never evict or mark them read on admission.
        int rank = factIndex >= 0 ? (int)Priority.Discovery : (int)priority;
        if (pending.Count >= 24 || (presented == null && pending.FindAll(m => m.presented == null).Count >= 3))
        {
            int replace = pending.FindLastIndex(m => m.presented == null && m.priority < rank);
            if (replace < 0) return false;
            pending.RemoveAt(replace);
        }
        var message = new Message { title = title, body = text, duration = factIndex >= 0 ? Mathf.Max(2.5f, seconds, (text ?? "").Length / 28f) : Mathf.Clamp(seconds, 1.2f, 2.2f), presented = presented, factIndex = factIndex, icon = iconSprite, priority = rank, key = key };
        int slot = pending.FindIndex(m => m.priority < rank);
        if (slot < 0) pending.Add(message); else pending.Insert(slot, message);
        if (current == null && gap <= 0) ShowNext();
        return true;
    }
    void ShowToast(RelicDefinition relic)
    {
        if (relic != null) Enqueue("RELIC FOUND!", relic.relicName, displayDuration, null, -1, relic.icon);
    }
    void ShowNext()
    {
        if (pending.Count == 0 || card == null) return;
        current = pending[0]; pending.RemoveAt(0); remaining = current.duration + .2f; age = 0;
        heading.text = current.title; body.text = current.body;
        var sprite = current.icon != null ? current.icon : MalolosUI.Art.relic;
        icon.sprite = sprite; icon.enabled = sprite != null;
        float contentHeight = Mathf.Max(32, body.GetPreferredValues(current.body, 464, 0).y);
        body.rectTransform.sizeDelta = new Vector2(464, contentHeight);
        body.rectTransform.anchoredPosition = new Vector2(306, -(44 + contentHeight / 2));
        card.sizeDelta = new Vector2(560, 56 + contentHeight);
        card.anchoredPosition = restingPosition + Vector2.up * (44 - card.sizeDelta.y / 2);
        heading.color = current.priority == (int)Priority.Milestone ? MalolosUI.YellowDark : MalolosUI.SkyDark;
        visibility.alpha = 0;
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
        float delta = Mathf.Min(Time.unscaledDeltaTime, .1f);
        if (current == null) { gap -= delta; if (gap <= 0) ShowNext(); return; }
        age += delta;
        visibility.alpha = Mathf.Min(Mathf.SmoothStep(0, 1, age / .2f), Mathf.Clamp01(remaining / .2f));
        card.anchoredPosition = restingPosition + Vector2.up * (44 - card.sizeDelta.y / 2 + 6 * (1 - Mathf.SmoothStep(0, 1, age / .2f)));
        // Fade intervals do not count toward the fact's readable foreground time.
        if (age >= .2f) remaining -= delta;
        if (remaining > 0) return;
        // Mark facts only after the full foreground interval, never when queued or hidden by a crash.
        var finished = current; current = null;
        if (recent.Count >= 64) recent.Clear();
        recent[finished.key] = Time.unscaledTime;
        if (Application.isPlaying) finished.presented?.Invoke();
        card.gameObject.SetActive(false); gap = .65f;
    }

    public void ResetForNewRun()
    {
        pending.Clear(); recent.Clear(); current = null; remaining = 0; gap = 0; age = 0; paused = false;
        if (card != null) card.gameObject.SetActive(false);
    }

}
