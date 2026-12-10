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

    enum Act { Karatig, Kalesa, Singkaban, Market, Band, Photo, Traffic, Carts, Parade, Bonanza, Fever, Palosebo, Pabitin, Palayok, Patintero, LuksongBaka, Sipa, TumbangPreso }
    static readonly string[] Names = { "KARATIG", "KALESA", "SINGKABAN", "MARKET", "BAND", "PHOTO", "TRAFFIC", "CARTS", "PARADE", "BONANZA", "FEVER", "PALOSEBO", "PABITIN", "PALAYOK", "PATINTERO", "LUKSONG BAKA", "SIPA", "TUMBANG PRESO" };

    Canvas canvas; RectTransform button, panel, invincibleBtn; TMP_Text invincibleLabel;
    /// <summary>9 Dec (DON: "add invincible button"): the runner smashes through everything (obstacles are knocked away) so demos and
    /// phone tests never end early. Developer Mode only, not saved: off again when the app restarts.</summary>
    public static bool Invincible;
    TMP_InputField coinsIn, keysIn; TMP_Text walletText;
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
        // 2 Dec (DON): Developer Mode off = no DEMO button and no panel at all (and an open panel closes and the run resumes)
        if (!AdminMode.UnlockAll)
        {
            if (Invincible) SetInvincible(false);
            if (open) Close();
            pending = -1;
            if (canvas != null && canvas.gameObject.activeSelf) canvas.gameObject.SetActive(false);
            return;
        }
        if (canvas != null && !canvas.gameObject.activeSelf) canvas.gameObject.SetActive(true);
        if (Invincible && p != null && !p.IsGameOver && !p.IsInvincible) p.SetInvincible(true);   // a new run or a ride ending clears it: put it back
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
        pending = i; pendingUntil = Time.unscaledTime + 60f;   // 10 Dec: a minute, so a running event can finish first nextTry = 0f;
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
                var pl = Object.FindFirstObjectByType<PlayerController>();
                if (ThemedEvents.Busy || RunMechanics.Busy || PistaGames.Busy || RunMechanics.BonanzaSoon) why = "another event is on";
                else if (pl != null && TanongGate.AnyAhead(pl.transform.position, pl.ForwardDirection, -15f, 150f)) why = "Tanong gate ahead";
                else ThemedEvents.Instance.DebugStartPhoto();
                break;
            case Act.Bonanza:
                RunMechanics.Ensure();
                RoadSpawner.DemoClearRoad();   // 10 Dec: plays right away, a running event ends
                if (ThemedEvents.Busy || RunMechanics.Busy || RunMechanics.BonanzaSoon) why = "another event is on";
                else RunMechanics.Instance.StartBonanza(.3f);
                break;
            case Act.Palosebo: case Act.Pabitin: case Act.Palayok: case Act.Patintero: case Act.LuksongBaka: case Act.Sipa: case Act.TumbangPreso:
            {
                var pk = PistaKind.Palosebo + (i - (int)Act.Palosebo);
                PistaGames.Ensure();
                // 10 Dec (DON's adviser demo): the screen games open right away; the road games (Pabitin, Patintero, Luksong Baka) are built ahead
                if (PistaGames.IsOverlay(pk)) why = PistaGames.Instance != null ? PistaGames.Instance.DemoOpenNow(pk) : "no road";
                else why = rs != null ? rs.DemoPista(pk) : "no road";
                break;
            }
            case Act.Fever:
                RunMechanics.Ensure();
                if (RunMechanics.FeverActive) why = "already on";
                else RunMechanics.Instance.DemoFever();
                break;
        }
        if (why == null) { pending = -1; return; }
        lastWhy = why;
        if (why == "no run" || why == "no road" || why == "already on") { pending = -1; RunFx.Say("DEMO: " + why, MalolosUI.Cream); return; }
        if (first && why != "wait") RunFx.Say(why == "corner" ? "DEMO: AFTER THE TURN..." : "DEMO: WAITING...", MalolosUI.Cream);
    }

    void OpenPanel()
    {
        if (open || !RunLive() || !GameManager.Instance.BeginOverlayPause()) return;   // the game's own freeze (no pause menu)
        open = true;
        ShowWallet();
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
        card.anchorMin = card.anchorMax = new Vector2(.5f, .5f); card.sizeDelta = new Vector2(900f, 1300f);   // fits a 4:3 tablet too card.anchoredPosition = Vector2.zero;
        var title = MalolosUI.Text(card, "DEMO: START NOW", 58, MalolosUI.TitleFont, MalolosUI.Yellow); MalolosUI.Outlined(title, .2f, .5f);
        MalolosUI.PlaceC(title.rectTransform, 450f, 80f, 860f, 90f);
        for (int i = 0, slot = 0; i < Names.Length; i++)
        {
            if (i == (int)Act.Photo) continue;   // 10 Dec (DON): Heritage Photo removed from the game
            int k = i, at = slot++;
            bool mech = i >= (int)Act.Traffic && i <= (int)Act.Parade, pista = i >= (int)Act.Palosebo, bonus = !pista && i >= (int)Act.Bonanza;
            var fill = pista ? new Color(.16f, .6f, .32f) : bonus ? new Color(.95f, .72f, .1f) : mech ? new Color(.2f, .42f, .78f) : new Color(.85f, .25f, .22f);
            var b = Btn(card, Names[i], Names[i].Length > 10 ? 32 : 38, fill, MalolosUI.Cream, () => Pick(k));
            MalolosUI.PlaceC(b, 160f + (at % 3) * 290f, 180f + (at / 3) * 118f, 274f, 104f);   // 10 Dec: 3 columns so the 7 Pista games fit
        }
        var close = Btn(card, "CLOSE", 46, new Color(.3f, .3f, .34f), MalolosUI.Cream, Close);
        MalolosUI.PlaceC(close, 740f, 180f + 6 * 118f, 274f, 104f);
        invincibleBtn = Btn(card, "INVINCIBLE: OFF", 46, new Color(.45f, .2f, .62f), MalolosUI.Cream, () => SetInvincible(!Invincible));
        MalolosUI.PlaceC(invincibleBtn, 305f, 180f + 6 * 118f, 564f, 104f);
        invincibleLabel = invincibleBtn.GetComponentInChildren<TMP_Text>(); ShowInvincible();
        // 2 Dec (DON): add or take saved coins and Heritage Keys - type a number, then + ADD or - TAKE
        var line = MalolosUI.Img(card, "Divider", null, new Color(1f, 1f, 1f, .18f)); MalolosUI.PlaceC(line.rectTransform, 450f, 962f, 820f, 3f);
        walletText = MalolosUI.Text(card, "", 34, MalolosUI.TitleFont, MalolosUI.Cream); MalolosUI.PlaceC(walletText.rectTransform, 450f, 1000f, 840f, 50f);
        coinsIn = WalletRow(card, "COINS", 1084f, d => { GameManager.DevAdjustBank(d); ShowWallet(); });
        keysIn = WalletRow(card, "KEYS", 1200f, d => { RelicWallet.DevAdjust(d); ShowWallet(); });
        panel.gameObject.SetActive(false);
    }

    void SetInvincible(bool on)
    {
        Invincible = on;
        var p = FindPlayer();
        if (p != null && !on && !(PowerUpManager.Instance != null && PowerUpManager.Instance.IsMotorcycleActive)) p.SetInvincible(false);
        if (p != null && on) p.SetInvincible(true);
        ShowInvincible();
    }
    void ShowInvincible()
    {
        if (invincibleLabel != null) invincibleLabel.text = Invincible ? "INVINCIBLE: ON" : "INVINCIBLE: OFF";
        if (invincibleBtn != null) invincibleBtn.GetComponent<Image>().color = Invincible ? new Color(.2f, .62f, .32f) : new Color(.45f, .2f, .62f);
    }
    public void DebugInvincible(bool on) => SetInvincible(on);

    void ShowWallet()
    {
        if (walletText != null) walletText.text = "SAVED:  " + PlayerPrefs.GetInt(GameManager.TOTAL_COINS_KEY, 0).ToString("N0") + " COINS   ·   " + RelicWallet.Balance + " KEYS";
    }

    /// <summary>One row: label, a number box (number keypad on a phone), + ADD and - TAKE. The box keeps its number for repeat taps.</summary>
    TMP_InputField WalletRow(RectTransform card, string label, float y, System.Action<int> apply)
    {
        var l = MalolosUI.Text(card, label, 40, MalolosUI.TitleFont, MalolosUI.Yellow); MalolosUI.Outlined(l, .2f, .4f); MalolosUI.PlaceC(l.rectTransform, 110f, y, 170f, 70f);
        var box = MalolosUI.Img(card, label + "Input", MalolosUI.Rounded, MalolosUI.Cream, true); MalolosUI.PlaceC(box.rectTransform, 330f, y, 250f, 96f);
        box.gameObject.SetActive(false);   // wire the field before it wakes up
        var area = MalolosUI.Rect(box.transform, "Text Area"); MalolosUI.Stretch(area, 14f); area.gameObject.AddComponent<RectMask2D>();
        var ph = MalolosUI.Text(area, "100", 44, MalolosUI.TitleFont, new Color(.45f, .5f, .6f)); MalolosUI.Stretch(ph.rectTransform);
        var txt = MalolosUI.Text(area, "", 44, MalolosUI.TitleFont, MalolosUI.Ink); MalolosUI.Stretch(txt.rectTransform);
        var input = box.gameObject.AddComponent<TMP_InputField>();
        input.textViewport = area; input.textComponent = txt; input.placeholder = ph; input.targetGraphic = box;
        input.contentType = TMP_InputField.ContentType.IntegerNumber; input.characterLimit = 7; input.text = "100";
        box.gameObject.SetActive(true);
        int Amount() { int.TryParse(input.text, out int n); return Mathf.Abs(n); }
        var add = Btn(card, "+ ADD", 40, new Color(.18f, .62f, .3f), MalolosUI.Cream, () => apply(Amount()));
        MalolosUI.PlaceC(add, 595f, y, 200f, 96f);
        var take = Btn(card, "- TAKE", 40, new Color(.75f, .22f, .2f), MalolosUI.Cream, () => apply(-Amount()));
        MalolosUI.PlaceC(take, 790f, y, 170f, 96f);
        return input;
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
    public void DebugClose() => Close();
    public void DebugWallet(string coins, string keys, bool add)
    {
        if (coinsIn == null) return;
        coinsIn.text = coins; keysIn.text = keys;
        int c = int.Parse(coins), k = int.Parse(keys);
        GameManager.DevAdjustBank(add ? c : -c); RelicWallet.DevAdjust(add ? k : -k); ShowWallet();
    }
    public string DebugWalletText => walletText != null ? walletText.text : "";
    public bool DebugButtonVisible => canvas != null && canvas.gameObject.activeInHierarchy && button.gameObject.activeInHierarchy;
}
