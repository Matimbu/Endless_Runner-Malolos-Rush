using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>The existing run tracker presented as a safe-area aware Takbo goal, lap and effect HUD.</summary>
[RequireComponent(typeof(Canvas))]
public sealed class RelicSetHUD : MonoBehaviour
{
    [SerializeField] private RelicRunProgress progress;
    [SerializeField, Min(1f)] private float factDuration = 2.5f;
    RectTransform design;
    TMP_Text counter, hint, streak, collection;
    RectTransform badge;
    Image picture;
    float effectBase;
    readonly List<Image> dots = new();
    readonly List<EffectRow> effects = new();
    readonly Dictionary<RelicRunProgress, int> queuedMasks = new();
    readonly List<RelicRunProgress> trackers = new();
    RelicToastUI toasts;
    LandmarkZoneManager zones;
    PowerUpManager powers;
    Canvas canvas;
    PlayerController player;
    bool built, subscribed;
    float height, top;
    sealed class EffectRow { public RectTransform root; public TMP_Text time; public Image bar; public PowerUpType type; public CanvasGroup group; public float fade; }
    public string CounterText => counter != null ? counter.text : "";
    public string CurrentFactText => toasts != null ? toasts.CurrentText : "";
    public bool IsFactVisible => toasts != null && toasts.IsVisible && toasts.CurrentFactIndex >= 0;
    public int CurrentFactIndex => toasts != null ? toasts.CurrentFactIndex : -1;
    void Start()
    {
        if (built) return;
        canvas = GetComponent<Canvas>(); player = FindFirstObjectByType<PlayerController>();
        if (progress == null) progress = FindFirstObjectByType<RelicRunProgress>();
        if (progress == null || progress.Definition == null || MalolosUI.Art == null) return;
        Build(); built = true; Subscribe();
        if (Application.isPlaying) toasts.Enqueue("LET'S DISCOVER!", "Collect relics of a landmark to unlock its history!", 2, null, -1, HeritageRelicArt.Icon);
    }
    void OnEnable() { if (built) Subscribe(); }
    void OnDisable()
    {
        Unsubscribe();
        if (design != null) design.parent.gameObject.SetActive(false);
    }
    void Subscribe()
    {
        if (subscribed) return;
        trackers.Clear();
        foreach (var run in FindObjectsByType<RelicRunProgress>(FindObjectsSortMode.None))
            if (run.gameObject.scene == gameObject.scene && run.Definition != null) trackers.Add(run);
        if (!trackers.Contains(progress)) trackers.Add(progress);
        foreach (var run in trackers) run.ProgressChanged += Refresh;
        zones = LandmarkZoneManager.Instance; powers = PowerUpManager.Instance;
        if (zones != null) { zones.OnZoneChanged += ZoneChanged; }
        subscribed = true; Refresh();
    }
    void Unsubscribe()
    {
        if (!subscribed) return;
        foreach (var run in trackers) if (run != null) run.ProgressChanged -= Refresh;
        if (zones != null) { zones.OnZoneChanged -= ZoneChanged; }
        subscribed = false;
    }
    void ZoneChanged(int index, string name) => Refresh();
    TMP_Text Text(Transform parent, string text, float x, float y, float w, float h, float size, Color color, bool title = false)
    {
        var t = MalolosUI.Text(parent, text, size, title ? MalolosUI.TitleFont : MalolosUI.BodyFont, color);
        MalolosUI.PlaceC(t.rectTransform, x, y, w, h); t.enableAutoSizing = true; t.fontSizeMin = size - 4; t.fontSizeMax = size;
        t.raycastTarget = false; return t;
    }
    TMP_Text IconPill(string name, Sprite icon, float cx, float cy, float w, out RectTransform pill, float size = 32)
    {
        pill = MalolosUI.Chunky(design, name, MalolosUI.SkyDark, MalolosUI.Ink, out var face, 4, 4, null, false);
        MalolosUI.PlaceC(pill, cx, cy, w, 60);
        if (icon != null) MalolosUI.PlaceC(MalolosUI.Img(face, "Icon", icon, Color.white).rectTransform, 34, 30, 54, 54).GetComponent<Image>().preserveAspect = true;
        var t = Text(face, "", w / 2 + 28, 30, w - 76, 46, size, Color.white, true); t.fontSizeMin = size - 10; MalolosUI.Outlined(t, .2f, .6f);
        return t;
    }
    static void Sparkles(RectTransform card, float w, float h)
    {
        // Yellow burst ticks either side of the card, like the mockup.
        foreach (int side in new[] { -1, 1 })
            for (int i = -1; i <= 1; i++)
            {
                var tick = MalolosUI.Img(card, "Spark", MalolosUI.Rounded, MalolosUI.Yellow).rectTransform;
                MalolosUI.PlaceC(tick, side < 0 ? -26 : w + 26, h / 2 + i * 34, 30, 10);
                tick.localEulerAngles = new Vector3(0, 0, side * i * 30);
            }
    }
    void Build()
    {
        design = MalolosUI.DesignRoot((RectTransform)transform, "RelicSetHUD", out height);
        design.parent.SetAsFirstSibling();
        var group = design.parent.gameObject.AddComponent<CanvasGroup>(); group.interactable = false; group.blocksRaycasts = false;
        top = Screen.height > 0 ? (Screen.height - Screen.safeArea.yMax) / Screen.height * height : 0;
        // DON 25 Oct mockup: icon pills, landmark card with its picture, power-up rows bottom-left,
        // Collection pill bottom-right. The middle of the screen stays clear for the road.
        float bottom = Screen.height > 0 ? Screen.safeArea.yMin / Screen.height * height : 0;
        // 28 Oct: no LAP pill - the run is measured in distance
        streak = IconPill("KnowledgePill", Resources.Load<Sprite>("HUD_v02/Icon_Knowledge"), 560, top + 136, 300, out var knowledgePill);
        if (!QuizSettings.Enabled) knowledgePill.gameObject.SetActive(false);   // 28 Oct: quiz is off, so its Knowledge streak has no place in the run HUD
        badge = MalolosUI.Chunky(design, "GoalPanel", MalolosUI.Sky, MalolosUI.SkyDark, out var face, 7, 4, null, false);
        MalolosUI.PlaceC(badge, 380, top + 276, 680, 164);
        Sparkles(badge, 680, 164);
        var frame = MalolosUI.Img(face, "PictureFrame", MalolosUI.Rounded, Color.white).rectTransform;
        MalolosUI.PlaceC(frame, 100, 82, 172, 136);
        picture = MalolosUI.Img(frame, "Picture", null, Color.white); MalolosUI.Stretch(picture.rectTransform, 6); picture.preserveAspect = true;
        counter = Text(face, "", 432, 40, 470, 54, 40, Color.white, true); MalolosUI.Outlined(counter, .2f, .6f);
        for (int i = 0; i < 3; i++)
        {
            var ring = MalolosUI.Img(face, "RelicSlot" + i, MalolosUI.Rounded, MalolosUI.Ink).rectTransform;
            MalolosUI.PlaceC(ring, 362 + 68 * i, 88, 50, 50);
            var fill = MalolosUI.Img(ring, "Fill", MalolosUI.Rounded, MalolosUI.GreyDark); MalolosUI.Stretch(fill.rectTransform, 5); dots.Add(fill);
        }
        hint = Text(face, "", 432, 134, 470, 36, 26, Color.white);
        collection = IconPill("CollectionPill", Resources.Load<Sprite>("AlbumRoute_v03/Map_Pin_Active"), 136, top + 204, 228, out var collectionPill, 30);
        collectionPill.gameObject.SetActive(false);   // 10 Nov: DON removed the zone counter   // 3 Nov: icon + count under the coin pill, same size
        // Power-up rows stack upward from the bottom-left corner.
        foreach (PowerUpType type in new[] { PowerUpType.CobraEnergyDrink, PowerUpType.CoinMagnet, PowerUpType.Motorcycle, PowerUpType.CrowdEvasion, PowerUpType.Ambulance })
        {
            var row = new EffectRow { type = type };
            row.root = MalolosUI.Chunky(design, "Effect" + type, MalolosUI.Cream, MalolosUI.SkyDark, out var paper, 2, 2, null, false);
            row.group = row.root.gameObject.AddComponent<CanvasGroup>(); row.group.blocksRaycasts = false; row.group.interactable = false;
            MalolosUI.PlaceC(MalolosUI.Img(paper, "Icon", MalolosUI.Art.PowerUp(type), Color.white).rectTransform, 30, 30, 44, 44);
            var name = Text(paper, PowerUpUpgrades.DisplayName(type), 144, 19, 170, 28, 21, MalolosUI.Ink, true); name.alignment = TextAlignmentOptions.Left;
            name.overflowMode = TextOverflowModes.Ellipsis;
            row.time = Text(paper, "", 259, 19, 66, 28, 22, MalolosUI.SkyDark, true); row.time.alignment = TextAlignmentOptions.Right;
            var track = MalolosUI.Img(paper, "TimerTrack", MalolosUI.Rounded, MalolosUI.GreyDark).rectTransform;
            MalolosUI.PlaceC(track, 175, 45, 230, 6);
            row.bar = MalolosUI.Img(track, "Remaining", MalolosUI.Rounded, MalolosUI.Green); MalolosUI.Stretch(row.bar.rectTransform);
            row.bar.rectTransform.pivot = new Vector2(0, .5f);
            row.root.gameObject.SetActive(false); effects.Add(row);
        }
        effectBase = height - bottom - 150;
        foreach (var graphic in design.GetComponentsInChildren<Graphic>(true)) graphic.raycastTarget = false;
        toasts = RelicToastUI.GetOrCreate(canvas);
    }
    RelicRunProgress Target()
    {
        string zone = zones != null ? zones.CurrentZoneName : "";
        foreach (var run in trackers)
            if (run != null && zones != null && run.Definition.roadZoneIndex == zones.CurrentZoneIndex) return run;
        RelicRunProgress nearest = null; int best = int.MaxValue;
        foreach (var run in trackers)
        {
            if (run == null || run.IsComplete || run.Definition.roadZoneIndex < 0) continue;
            int distance = zones != null ? (run.Definition.roadZoneIndex - zones.CurrentZoneIndex + zones.ZoneCount) % zones.ZoneCount : run.Definition.roadZoneIndex;
            if (distance < best) { best = distance; nearest = run; }
        }
        if (nearest != null) return nearest;
        return progress;
    }
    void Refresh()
    {
        if (counter == null) return;
        var target = Target();
        counter.text = target.Definition.landmarkName.ToUpperInvariant() + "  " + target.CollectedCount + "/3";
        for (int i = 0; i < 3 && i < dots.Count; i++) dots[i].color =target.HasPiece(i) ? MalolosUI.Yellow : MalolosUI.GreyDark;
        hint.text = target.IsComplete ? (QuizSettings.Enabled ? "Next: Quiz after this run" : "Next: Story unlocks after this run") : "Next: Find " + (3 - target.CollectedCount) + " more relic" + (target.CollectedCount == 2 ? "" : "s");
        var art = target.Definition.albumGameRender != null ? target.Definition.albumGameRender : target.Definition.icon;
        picture.sprite = art; picture.enabled = art != null;
        foreach (var run in trackers)
        {
            if (run == null) continue;
            queuedMasks.TryGetValue(run, out int mask);
            if (run.CollectedCount == 0) mask = 0;
            for (int i = 0; i < 3; i++)
            {
                int bit = 1 << i; if (!run.HasPiece(i) || run.HasSeenFact(i) || (mask & bit) != 0) continue;
                int index = i; var owner = run; var fact = run.Definition.GetFact(i);
                string piece = run.Definition.relicNames != null && i < run.Definition.relicNames.Length ? run.Definition.relicNames[i] : "Relic";
                bool accepted = toasts.Enqueue("Relic " + run.CollectedCount + "/3 - " + piece,
                    (fact.reviewStatus == RelicSetDefinition.ReviewStatus.Verify ? "VERIFY: " : "") + fact.text,
                    Mathf.Max(2.5f, factDuration), () => { if (owner != null) owner.RecordFactPresented(index); }, i, run.Definition.icon);
                if (accepted) mask |= bit;
            }
            if (run.IsComplete && (mask & 8) == 0 && toasts.Enqueue("Set complete", run.Definition.landmarkName + (QuizSettings.Enabled ? " - quiz after this run" : " - story unlocks after this run"), priority: RelicToastUI.Priority.Milestone)) mask |= 8;
            queuedMasks[run] = mask;
        }
    }
    void Update()
    {
        if (!built) return;
        var game = GameManager.Instance;
        bool visible = canvas.isActiveAndEnabled && Time.timeScale > 0 && (game == null || (!game.IsPaused && !game.IsGameOver)) && (player == null || !player.IsGameOver);
        design.parent.gameObject.SetActive(visible);
        if (!visible) return;
        streak.text = "KNOWLEDGE x" + RunLedger.DelicacyMultiplier;
        var catalog = RelicAlbumCatalog.Load(); collection.text = (catalog != null ? catalog.DiscoveredCount : 0) + "/7";
        // 3 Nov: DON removed the big goal card (distracting in the middle of the screen).
        badge.gameObject.SetActive(false);
        int index = 0;
        foreach (var row in effects)
        {
            bool active = powers != null && powers.IsActive(row.type);
            row.fade = Mathf.MoveTowards(row.fade, active ? 1 : 0, Time.unscaledDeltaTime / .18f);
            row.root.gameObject.SetActive(row.fade > 0); row.group.alpha = row.fade; if (row.fade <= 0) continue;
            MalolosUI.PlaceC(row.root, 174 - 5 * (1 - row.fade), effectBase - 70 * index++, 304, 58);
            if (!active) continue;
            bool timed = PowerUpManager.IsTimed(row.type); float remaining = powers.GetRemainingDuration(row.type);
                        row.time.text = timed ? Mathf.CeilToInt(remaining) + "s" : "1 HIT";
            row.bar.rectTransform.localScale = new Vector3(timed ? Mathf.Clamp01(remaining / Mathf.Max(.01f, powers.GetFullDuration(row.type))) : 1, 1, 1);
            row.bar.color = timed && remaining <= 2 ? MalolosUI.YellowDark : MalolosUI.GreenDark;
        }
    }

    public void ResetForNewRun() { queuedMasks.Clear(); foreach (var row in effects) row.fade = 0; if (built) Refresh(); }
    public void BeginPreparedRun()
    {
        if (built && toasts != null) toasts.Enqueue("LET'S DISCOVER!", "Collect relics of a landmark to unlock its history!", 2, null, -1, HeritageRelicArt.Icon);
    }

}
