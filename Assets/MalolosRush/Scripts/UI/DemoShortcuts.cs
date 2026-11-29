using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 29 Nov 2026 (DON, capstone re-demo): a small DEMO button during a run, shown ONLY while Developer Mode is on (AdminMode.UnlockAll).
/// It pauses the run and opens big buttons that start any mini-game or road mechanic right away, about 40 m ahead
/// (RoadSpawner.DemoThemed / DemoMechanic: the real placement path, but skipping the earn-it-first 1,200 m rule and the zone rule),
/// plus Pista Bonanza and Relic Fever. If a corner, flood or another event is in the way it keeps trying for 30 s.
/// Nothing is saved. Rewards (keys, coins) are given as in a normal run.
/// </summary>
public sealed class DemoShortcuts : MonoBehaviour
{
    public static DemoShortcuts Instance { get; private set; }
    public static void Ensure() { if (Instance == null) Instance = new GameObject("DemoShortcuts").AddComponent<DemoShortcuts>(); }

    enum Act { Karatig, Kalesa, Singkaban, Market, Band, Photo, Traffic, Carts, Parade, Bonanza, Fever }
    static readonly string[] Names = { "KARATIG", "KALESA", "SINGKABAN", "MARKET", "BAND", "PHOTO", "TRAFFIC", "CARTS", "PARADE", "BONANZA", "FEVER" };

    Canvas canvas; RectTransform button, panel;
    bool open;
    int pending = -1; float pendingUntil, nextTry; string lastWhy;

    void Awake() { Instance = this; }
    void OnDestroy() { if (Instance == this) Instance = null; }

    bool RunLive()
    {
        var gm = GameManager.Instance;
        var p = FindPlayer();
        return AdminMode.UnlockAll && gm != null && gm.HasRunStarted && !gm.IsGameOver && !gm.IsPaused && p != null && !p.IsGameOver;
    }
    PlayerController player;
    PlayerController FindPlayer() { if (player == null) player = FindFirstObjectByType<PlayerController>(); return player; }

    void Update()
    {
        var gm = GameManager.Instance; var p = FindPlayer();
        bool inRun = AdminMode.UnlockAll && gm != null && gm.HasRunStarted && !gm.IsGameOver && p != null && !p.IsGameOver;
        if (open && !inRun) open = false;   // the run ended under the panel
        bool live = RunLive() || open;
        if (live && canvas == null) Build();
        if (canvas != null) { button.gameObject.SetActive(live && !open); panel.gameObject.SetActive(open); }
        if (pending >= 0 && !open)
        {
            if (!inRun || Time.unscaledTime > pendingUntil) { if (inRun) RunFx.Say("DEMO: " + Names[pending] + " - " + lastWhy, MalolosUI.Cream); pending = -1; }
            else if (!gm.IsPaused && Time.unscaledTime >= nextTry) { nextTry = Time.unscaledTime + .5f; TryRun(pending, false); }
        }
    }

    // ---------------------------------------------------------------- actions
    void Pick(int i)
    {
        Close();
        pending = i; pendingUntil = Time.unscaledTime + 30f; nextTry = 0f;
        TryRun(i, true);
    }

    void TryRun(int i, bool first)
    {
        var rs = RoadSpawner.Instance;
        string why = null;
        switch ((Act)i)
        {
            case Act.Karatig: why = rs != null ? rs.DemoThemed(ThemedKind.Karatig) : "no road"; break;
            case Act.Kalesa: why = rs != null ? rs.DemoThemed(ThemedKind.Kalesa) : "no road"; break;
            case Act.Singkaban: why = rs != null ? rs.DemoThemed(ThemedKind.Singkaban) : "no road"; break;
            case Act.Market: why = rs != null ? rs.DemoThemed(ThemedKind.Market) : "no road"; break;
            case Act.Band: why = rs != null ? rs.DemoThemed(ThemedKind.Band) : "no road"; break;
            case Act.Traffic: why = rs != null ? rs.DemoMechanic(MechKind.TrafficLight) : "no road"; break;
            case Act.Carts: why = rs != null ? rs.DemoMechanic(MechKind.MarketCart) : "no road"; break;
            case Act.Parade: why = rs != null ? rs.DemoMechanic(MechKind.Parade) : "no road"; break;
            case Act.Photo:
                ThemedEvents.Ensure();
                if (ThemedEvents.Busy || RunMechanics.BonanzaActive) why = "another event is on";
                else ThemedEvents.Instance.DebugStartPhoto();
                break;
            case Act.Bonanza:
                RunMechanics.Ensure();
                if (ThemedEvents.Busy || RunMechanics.Busy || RunMechanics.BonanzaActive) why = "another event is on";
                else RunMechanics.Instance.StartBonanza(.3f);
                break;
            case Act.Fever:
                RunMechanics.Ensure();
                if (RunMechanics.FeverActive) why = "already on";
                else RunMechanics.Instance.DemoFever();
                break;
        }
        if (why == null) { pending = -1; return; }
        lastWhy = why;
        if (why == "no run" || why == "no road" || why == "already on") { pending = -1; RunFx.Say("DEMO: " + why, MalolosUI.Cream); return; }
        if (first) RunFx.Say(why == "corner" ? "DEMO: AFTER THE TURN..." : "DEMO: WAITING...", MalolosUI.Cream);
    }

    void OpenPanel()
    {
        if (open || !RunLive() || !GameManager.Instance.BeginOverlayPause()) return;   // the game's own freeze (no pause menu)
        open = true;
    }
    void Close()
    {
        if (!open) return;
        open = false;
        if (GameManager.Instance != null) GameManager.Instance.EndOverlayPause();   // the normal 3-2-1 countdown
    }

    // ---------------------------------------------------------------- UI
    void Build()
    {
        var go = new GameObject("DemoShortcutsUI"); go.transform.SetParent(transform, false);
        canvas = ShowcaseQuiz.MakeCanvas(go); canvas.sortingOrder = 470;
        var root = MalolosUI.Rect(go.transform, "Root"); MalolosUI.Stretch(root);

        // the small DEMO button: right edge, a little under the middle (clear of the HUD corners and power-up timers)
        button = Btn(root, "DEMO", 40, new Color(.07f, .12f, .26f, .82f), MalolosUI.Yellow, OpenPanel);
        button.anchorMin = button.anchorMax = new Vector2(1f, .5f); button.pivot = new Vector2(1f, .5f);
        button.sizeDelta = new Vector2(150f, 84f); button.anchoredPosition = new Vector2(-14f, -260f);

        panel = MalolosUI.Rect(root, "Panel"); MalolosUI.Stretch(panel);
        var dim = MalolosUI.Img(panel, "Dim", null, new Color(0f, 0f, 0f, .55f), true); MalolosUI.Stretch(dim.rectTransform);
        var card = MalolosUI.Img(panel, "Card", MalolosUI.Rounded, new Color(.07f, .12f, .26f, .96f)).rectTransform;
        card.anchorMin = card.anchorMax = new Vector2(.5f, .5f); card.sizeDelta = new Vector2(900f, 1080f); card.anchoredPosition = Vector2.zero;
        var title = MalolosUI.Text(card, "DEMO: START NOW", 58, MalolosUI.TitleFont, MalolosUI.Yellow); MalolosUI.Outlined(title, .2f, .5f);
        MalolosUI.PlaceC(title.rectTransform, 450f, 80f, 860f, 90f);
        for (int i = 0; i < Names.Length; i++)
        {
            int k = i;
            bool mech = i >= (int)Act.Traffic && i <= (int)Act.Parade, bonus = i >= (int)Act.Bonanza;
            var fill = bonus ? new Color(.95f, .72f, .1f) : mech ? new Color(.2f, .42f, .78f) : new Color(.85f, .25f, .22f);
            var b = Btn(card, Names[i], 46, fill, MalolosUI.Cream, () => Pick(k));
            MalolosUI.PlaceC(b, i % 2 == 0 ? 232f : 668f, 200f + (i / 2) * 150f, 400f, 124f);
        }
        var close = Btn(card, "CLOSE", 46, new Color(.3f, .3f, .34f), MalolosUI.Cream, Close);
        MalolosUI.PlaceC(close, 668f, 200f + 5 * 150f, 400f, 124f);
        panel.gameObject.SetActive(false);
    }

    static RectTransform Btn(Transform parent, string label, float size, Color fill, Color textColour, UnityEngine.Events.UnityAction onClick)
    {
        var img = MalolosUI.Img(parent, label, MalolosUI.Rounded, fill, true);
        var b = img.gameObject.AddComponent<Button>(); b.targetGraphic = img; b.onClick.AddListener(onClick);
        var t = MalolosUI.Text(img.transform, label, size, MalolosUI.TitleFont, textColour); MalolosUI.Outlined(t, .2f, .4f); MalolosUI.Stretch(t.rectTransform);
        return img.rectTransform;
    }

    // ---------------------------------------------------------------- tests
    public void DebugPick(int i) => Pick(i);
    public bool IsOpen => open;
    public void DebugOpen() => OpenPanel();
}
