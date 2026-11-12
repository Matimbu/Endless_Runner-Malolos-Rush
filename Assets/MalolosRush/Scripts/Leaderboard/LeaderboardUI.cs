using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The leaderboard card (Top 5 plus Personal Best), the Game Over name entry and the revive "CONTINUE?" card,
/// in the game's chunky menu style (see MalolosUI): white card with an ink outline and paint drips, a tilted
/// sky-blue header banner, outlined titles, beveled buttons. Game Over saves under the selected account name. Built in
/// code, so no scene wiring is needed - call <see cref="ShowAfterRun"/> from Game Over or
/// <see cref="ShowBoard"/> from a menu button.
/// </summary>
public class LeaderboardUI : MonoBehaviour
{
    static Color Ink => MalolosUI.Ink;
    static readonly Color Dim = new Color(.03f, .06f, .15f, .72f);
    static readonly Color RowA = new Color32(0xEE, 0xF4, 0xFF, 0xFF);
    static readonly Color RowB = Color.white;
    // 12 Nov (DON): 2nd is a clearer metallic silver (was a pale blue-white); 4th and below are plain grey.
    static readonly Color[] Medal = { new Color32(0xFF, 0xC4, 0x30, 0xFF), new Color32(0xA7, 0xAF, 0xB9, 0xFF), new Color32(0xE0, 0x95, 0x5A, 0xFF) };
    static readonly Color RankGrey = new Color32(0x8C, 0x8F, 0x94, 0xFF);
    const float DesignWidth = 760f;

    TMP_FontAsset titleFont, bodyFont;
    RectTransform card;
    TMP_InputField nameInput;
    Action onClosed;
    int highlightId = -1;
    float shown;
    bool showingOnline;
    int onlineRun = -1;

    /// <summary>Show a saved run, or save it first when called independently of GameManager.</summary>
    public static LeaderboardUI ShowAfterRun(Canvas canvas, int score, int coins, int distance,
                                             TMP_FontAsset titleFont, TMP_FontAsset bodyFont, Action onClosed = null, ScoreEntry savedEntry = null)
    {
        var ui = Create(canvas, titleFont, bodyFont, onClosed);
        var e = savedEntry ?? ScoreDatabase.Save(PlayerAccount.Username, score, coins, distance);
        ui.highlightId = e.Id;
        ui.BuildBoard(score);
        OnlineAccounts.Instance.SyncNow();
        return ui;
    }

    /// <summary>Just the board (for a Leaderboards button in a menu).</summary>
    public static LeaderboardUI ShowBoard(Canvas canvas, TMP_FontAsset titleFont, TMP_FontAsset bodyFont, Action onClosed = null, int justScored = -1)
    {
        var ui = Create(canvas, titleFont, bodyFont, onClosed);
        ui.BuildBoard(justScored);
        return ui;
    }

    /// <summary>The on-phone Top 5, shown as a popup over the ME profile.</summary>
    public static LeaderboardUI ShowLocalBoard(Canvas canvas, TMP_FontAsset titleFont, TMP_FontAsset bodyFont, Action onClosed = null)
    {
        var ui = Create(canvas, titleFont, bodyFont, onClosed);
        ui.BuildLocalBoard(-1);
        return ui;
    }

    static LeaderboardUI Create(Canvas canvas, TMP_FontAsset titleFont, TMP_FontAsset bodyFont, Action onClosed)
    {
        var root = new GameObject("LeaderboardOverlay", typeof(RectTransform), typeof(Image));
        root.transform.SetParent(canvas.transform, false);
        var rt = (RectTransform)root.transform;
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
        root.GetComponent<Image>().color = Dim;                      // dims the game and blocks clicks behind
        root.transform.SetAsLastSibling();
        var ui = root.AddComponent<LeaderboardUI>();
        // the chunky title font (wide outline padding) when available, else what the caller passed
        ui.titleFont = MalolosUI.TitleFont != null ? MalolosUI.TitleFont : titleFont;
        ui.bodyFont = MalolosUI.BodyFont != null ? MalolosUI.BodyFont : (bodyFont != null ? bodyFont : titleFont);
        ui.onClosed = onClosed;
        OnlineAccounts.Instance.Changed += ui.RefreshOnline;
        return ui;
    }

    // ---------------------------------------------------------------- building blocks

    /// <summary>The card: a vertical layout whose look (shadow, ink outline, edge, white face, drips) sits in
    /// layout-ignored children behind the content.</summary>
    RectTransform NewCard(string header, Color headerColor, Color headerEdge)
    {
        bool hadCard = card != null;   // a rebuild (e.g. Refresh) must not replay the pop-in
        if (card != null) Destroy(card.gameObject);
        var go = new GameObject("Card", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
        go.transform.SetParent(transform, false);
        card = (RectTransform)go.transform;
        card.anchorMin = card.anchorMax = new Vector2(.5f, .5f);
        card.sizeDelta = new Vector2(DesignWidth - 100f, 0f);
        float canvasWidth = ((RectTransform)transform).rect.width;
        if (canvasWidth > 1f) card.localScale = Vector3.one * Mathf.Min(1f, canvasWidth / DesignWidth);

        Decor("Shadow", new Color(Ink.r, Ink.g, Ink.b, .4f), -6f, -24f, 6f, -10f);
        Decor("Outline", Ink, -6f, -16f, 6f, 6f);
        Decor("Edge", new Color(.75f, .8f, .9f), 0f, -10f, 0f, 0f);
        Decor("Face", Color.white, 0f, 0f, 0f, 0f);
        MalolosUI.Drips(card, Ink, -16f, header.GetHashCode());
        foreach (Transform c in card) c.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;

        var v = go.GetComponent<VerticalLayoutGroup>();
        v.padding = new RectOffset(40, 40, 30, 40); v.spacing = 16; v.childControlWidth = true; v.childControlHeight = true;
        v.childForceExpandHeight = false; v.childForceExpandWidth = true; v.childAlignment = TextAnchor.UpperCenter;
        go.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        // tilted header banner hanging over the top edge
        var holder = new GameObject("HeaderSpace", typeof(RectTransform), typeof(LayoutElement));
        holder.transform.SetParent(card, false);
        holder.GetComponent<LayoutElement>().preferredHeight = 70f;
        var banner = MalolosUI.Chunky(holder.transform, "Header", headerColor, headerEdge, out var hf, 8f, 5f);
        banner.anchorMin = banner.anchorMax = new Vector2(.5f, 1f); banner.pivot = new Vector2(.5f, .5f);
        banner.sizeDelta = new Vector2(500f, 110f); banner.anchoredPosition = new Vector2(0f, 6f);
        banner.localEulerAngles = new Vector3(0f, 0f, -2f);
        var t = MalolosUI.Text(hf, header, 64, titleFont, Color.white);
        MalolosUI.Outlined(MalolosUI.Gradient(t, Color.white, MalolosUI.YellowLight), .28f, 1.1f);
        MalolosUI.Fill(t);
        shown = hadCard ? 1f : 0f;
        return card;
    }

    void Decor(string name, Color c, float l, float b, float r, float t)
    {
        var img = MalolosUI.Img(card, name, MalolosUI.Rounded, c);
        var rt = img.rectTransform;
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(l, b); rt.offsetMax = new Vector2(r, t);
    }

    TMP_Text Label(Transform parent, string text, float size, TMP_FontAsset font, Color color, TextAlignmentOptions align = TextAlignmentOptions.Center, float height = -1f)
    {
        var go = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI), typeof(LayoutElement));
        go.transform.SetParent(parent, false);
        var t = go.GetComponent<TextMeshProUGUI>();
        t.text = text; t.fontSize = size; t.color = color; t.alignment = align; t.textWrappingMode = TextWrappingModes.Normal;
        t.raycastTarget = false;
        if (font != null) t.font = font;
        go.GetComponent<LayoutElement>().preferredHeight = height > 0 ? height : size * 1.3f;
        return t;
    }

    TMP_Text BigNumber(Transform parent, string text, float size, Color top, Color bottom)
    {
        var t = Label(parent, text, size, titleFont, Color.white);
        MalolosUI.Outlined(MalolosUI.Gradient(t, top, bottom), .3f, 1.2f);
        return t;
    }

    Button Btn(Transform parent, string text, Color face, Color edge, Action onClick, Sprite icon = null)
    {
        var holder = new GameObject("Button_" + text, typeof(RectTransform), typeof(LayoutElement));
        holder.transform.SetParent(parent, false);
        holder.GetComponent<LayoutElement>().preferredHeight = 104f;
        var b = MalolosUI.Chunky(holder.transform, text, face, edge, out var f, 9f, 5f, onClick);
        b.anchorMin = new Vector2(0f, 1f); b.anchorMax = Vector2.one; b.pivot = new Vector2(.5f, 1f);
        b.offsetMin = new Vector2(10f, -88f); b.offsetMax = new Vector2(-10f, 0f);
        var t = MalolosUI.Text(f, text, 48, titleFont, Color.white);
        MalolosUI.Outlined(t, .26f, .8f);
        MalolosUI.Fill(t, icon != null ? 60f : 0f, 0f);
        if (icon != null)
        {
            var ic = MalolosUI.Img(f, "Icon", icon, Color.white).rectTransform;
            ic.anchorMin = ic.anchorMax = new Vector2(.5f, .5f);
            ic.sizeDelta = new Vector2(70f, 70f); ic.anchoredPosition = new Vector2(-t.GetPreferredValues(text).x / 2f - 10f, 0f);
        }
        return b.GetComponent<Button>();
    }

    // ---------------------------------------------------------------- screens

    void BuildNameEntry(int score, int coins, int distance)
    {
        var c = NewCard("NEW HIGH SCORE!", MalolosUI.Orange, MalolosUI.OrangeDark);
        BigNumber(c, score.ToString("N0"), 110, MalolosUI.YellowLight, MalolosUI.Orange);
        Label(c, "You made the Top 5! Enter your name:", 28, bodyFont, new Color(.2f, .25f, .38f));

        // input field
        var box = new GameObject("NameInput", typeof(RectTransform), typeof(Image), typeof(TMP_InputField), typeof(LayoutElement));
        box.transform.SetParent(c, false);
        var bimg = box.GetComponent<Image>(); bimg.sprite = MalolosUI.Rounded; bimg.type = Image.Type.Sliced; bimg.pixelsPerUnitMultiplier = .6f;
        bimg.color = MalolosUI.Sky;                                                    // the box is the blue outline...
        box.GetComponent<LayoutElement>().preferredHeight = 96;
        var fill = MalolosUI.Img(box.transform, "Fill", MalolosUI.Rounded, new Color(.93f, .96f, 1f));   // ...with a pale fill inside
        MalolosUI.Stretch(fill.rectTransform, 5f); fill.transform.SetAsFirstSibling();
        var area = new GameObject("TextArea", typeof(RectTransform), typeof(RectMask2D));
        area.transform.SetParent(box.transform, false);
        var art = (RectTransform)area.transform; art.anchorMin = Vector2.zero; art.anchorMax = Vector2.one; art.offsetMin = new Vector2(24, 6); art.offsetMax = new Vector2(-24, -6);
        var ph = Label(area.transform, "Your name", 44, titleFont, new Color(Ink.r, Ink.g, Ink.b, .3f));
        var tx = Label(area.transform, "", 44, titleFont, Ink);
        foreach (var t in new[] { ph, tx })
        {
            Destroy(t.GetComponent<LayoutElement>());
            var r = (RectTransform)t.transform; r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.alignment = TextAlignmentOptions.Center;
        }
        nameInput = box.GetComponent<TMP_InputField>();
        nameInput.textViewport = art; nameInput.textComponent = tx; nameInput.placeholder = ph;
        nameInput.characterLimit = ScoreDatabase.MaxNameLength;
        nameInput.lineType = TMP_InputField.LineType.SingleLine;
        if (titleFont != null) nameInput.fontAsset = titleFont;
        nameInput.text = ScoreDatabase.LastName;

        Btn(c, "SAVE", MalolosUI.Green, MalolosUI.GreenDark, () =>
        {
            string name = ScoreDatabase.CleanName(nameInput.text);
            ScoreDatabase.LastName = name;
            var e = ScoreDatabase.Save(name, score, coins, distance);
            highlightId = e.Id;
            BuildBoard(score);
        });
    }

    /// <summary>The main Top Runners card is the online board; the on-phone Top 5 lives in the ME profile (<see cref="ShowLocalBoard"/>).</summary>
    void BuildBoard(int justScored) => BuildOnlineBoard(justScored);

    void BuildLocalBoard(int justScored)
    {
        showingOnline = false;
        var c = NewCard("TOP RUNNERS", MalolosUI.Green, MalolosUI.GreenDark);
        Label(c, "Best 5 on this phone", 26, bodyFont, new Color(.35f, .4f, .52f), TextAlignmentOptions.Center, 30f);

        var top = ScoreDatabase.Top();
        if (top.Count == 0) Label(c, "No scores yet - be the first!", 32, bodyFont, Ink, TextAlignmentOptions.Center, 120f);
        for (int i = 0; i < top.Count; i++) ScoreRow(c, i, top[i].Name, top[i].Score, top[i].Id == highlightId);
        PersonalBest(c);
        if (justScored >= 0) Label(c, $"This run: <b>{justScored:N0}</b>", 30, bodyFont, Ink, TextAlignmentOptions.Center, 40f);
        Btn(c, "CONTINUE", MalolosUI.Sky, MalolosUI.SkyDark, Close);
    }

    void ScoreRow(Transform c, int i, string name, int score, bool mine)
    {
        {
            var row = new GameObject("Row" + (i + 1), typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            row.transform.SetParent(c, false);
            var img = row.GetComponent<Image>(); img.sprite = MalolosUI.Rounded; img.type = Image.Type.Sliced; img.pixelsPerUnitMultiplier = .8f;
            img.color = mine ? MalolosUI.YellowLight : (i % 2 == 0 ? RowA : RowB);
            row.GetComponent<LayoutElement>().preferredHeight = 78;
            var rr = (RectTransform)row.transform;

            // rank medal
            Color medal = i < 3 ? Medal[i] : RankGrey;
            var m = MalolosUI.Chunky(rr, "Rank", medal, Color.Lerp(medal, Ink, .35f), out var mf, 4f, 4f);
            if (i == 1)   // silver shine: a soft white band across the top of the medal
            {
                var shine = MalolosUI.Img(mf, "Shine", MalolosUI.Rounded, new Color(1f, 1f, 1f, .45f)).rectTransform;
                shine.anchorMin = new Vector2(.1f, .55f); shine.anchorMax = new Vector2(.9f, .9f); shine.offsetMin = shine.offsetMax = Vector2.zero;
                shine.GetComponent<Image>().raycastTarget = false;
            }
            int digits = (i + 1).ToString().Length;   // 2-digit ranks (10+) shrink to fit the medal
            m.anchorMin = m.anchorMax = new Vector2(0f, .5f); m.sizeDelta = new Vector2(58f, 54f); m.anchoredPosition = new Vector2(44f, 3f);
            MalolosUI.Fill(MalolosUI.Outlined(MalolosUI.Text(mf, (i + 1).ToString(), digits > 1 ? 30 : 38, titleFont, Color.white), .24f, 0f));

            var nm = MalolosUI.Text(rr, name, 40, titleFont, Ink, TextAlignmentOptions.Left);
            var nr = nm.rectTransform; nr.anchorMin = Vector2.zero; nr.anchorMax = Vector2.one; nr.offsetMin = new Vector2(96f, 0f); nr.offsetMax = new Vector2(-210f, 0f);
            var sc = MalolosUI.Text(rr, score.ToString("N0"), 42, titleFont, mine ? MalolosUI.OrangeDark : MalolosUI.SkyDark, TextAlignmentOptions.Right);
            var sr = sc.rectTransform; sr.anchorMin = Vector2.zero; sr.anchorMax = Vector2.one; sr.offsetMin = new Vector2(300f, 0f); sr.offsetMax = new Vector2(-22f, 0f);
            if (mine)
            {
                var you = MalolosUI.Chunky(rr, "You", MalolosUI.Orange, MalolosUI.OrangeDark, out var yf, 3f, 3f);
                you.anchorMin = you.anchorMax = new Vector2(1f, 1f); you.sizeDelta = new Vector2(80f, 34f); you.anchoredPosition = new Vector2(-50f, 4f);
                MalolosUI.Fill(MalolosUI.Outlined(MalolosUI.Text(yf, "YOU", 26, titleFont, Color.white), .2f, 0f));
            }
        }
    }

    const float RowH = 78f, RowGap = 8f;

    /// <summary>A vertical drag-to-scroll list inside the card, <paramref name="visibleRows"/> rows tall. Rows go in the returned content.</summary>
    Transform ScrollList(Transform c, int visibleRows)
    {
        var holder = new GameObject("BoardScroll", typeof(RectTransform), typeof(Image), typeof(ScrollRect), typeof(RectMask2D), typeof(LayoutElement));
        holder.transform.SetParent(c, false);
        holder.GetComponent<LayoutElement>().preferredHeight = visibleRows * RowH + (visibleRows - 1) * RowGap;
        holder.GetComponent<Image>().color = Color.clear;   // catches the drag between rows
        var content = new GameObject("Rows", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
        content.transform.SetParent(holder.transform, false);
        var cr = (RectTransform)content.transform;
        cr.anchorMin = new Vector2(0f, 1f); cr.anchorMax = Vector2.one; cr.pivot = new Vector2(.5f, 1f);
        cr.offsetMin = cr.offsetMax = Vector2.zero;
        var v = content.GetComponent<VerticalLayoutGroup>();
        v.spacing = RowGap; v.childControlWidth = true; v.childControlHeight = true; v.childForceExpandWidth = true; v.childForceExpandHeight = false;
        content.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        var scroll = holder.GetComponent<ScrollRect>();
        scroll.content = cr; scroll.viewport = (RectTransform)holder.transform;
        scroll.horizontal = false; scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Elastic; scroll.scrollSensitivity = 30f;
        return content.transform;
    }

    System.Collections.IEnumerator ScrollTo(Transform rows, int index)
    {
        yield return null;   // let the layout size the rows first
        if (rows == null) yield break;
        var cr = (RectTransform)rows;
        var view = (RectTransform)cr.parent;
        float y = Mathf.Max(0f, index * (RowH + RowGap) - (view.rect.height - RowH) / 2f);
        cr.anchoredPosition = new Vector2(0f, Mathf.Min(y, Mathf.Max(0f, cr.rect.height - view.rect.height)));
    }

    void PersonalBest(Transform c)
    {
        var strip = new GameObject("PersonalBest", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
        strip.transform.SetParent(c, false);
        var si = strip.GetComponent<Image>(); si.sprite = MalolosUI.Rounded; si.type = Image.Type.Sliced; si.pixelsPerUnitMultiplier = .8f; si.color = Ink;
        strip.GetComponent<LayoutElement>().preferredHeight = 84;
        int bestScore = MenuProgress.BestScore();
        var st = MalolosUI.Text(strip.transform, bestScore <= 0 ? "PERSONAL BEST  -" : $"PERSONAL BEST  <color=#FFC430>{bestScore:N0}</color>", 40, titleFont, Color.white);
        MalolosUI.Fill(st, 70f, 10f);
        var trophy = MalolosUI.Art != null ? MalolosUI.Art.trophy : null;
        if (trophy != null)
        {
            var tr = MalolosUI.Img(strip.transform, "Trophy", trophy, Color.white).rectTransform;
            tr.anchorMin = tr.anchorMax = new Vector2(0f, .5f); tr.sizeDelta = new Vector2(92f, 92f); tr.anchoredPosition = new Vector2(50f, 4f);
        }
    }

    void BuildOnlineBoard(int justScored, bool fetch = true)
    {
        showingOnline = true; onlineRun = justScored;
        var online = OnlineAccounts.Instance;
        // Always download the public board first, even for a signed-in account without a username yet; then sync the account's own score.
        if (fetch) { online.FetchBoard(); if (!PlayerAccount.IsGuest) online.SyncNow(); }
        var c = NewCard("TOP RUNNERS", MalolosUI.Green, MalolosUI.GreenDark);
        Label(c, "Online high scores" + (online.HasCachedBoard ? "  -  " + online.CachedAt.ToString("MMM d, HH:mm") : ""),
            26, bodyFont, new Color(.35f, .4f, .52f), TextAlignmentOptions.Center, 30f);
        int rank = 0, myRank = -1;
        string myKey = PlayerAccount.UsernameKey(PlayerAccount.Username);
        // 12 Nov (DON): the whole downloaded board in a scroll list (5 rows tall), so smaller scores show too.
        var list = online.CachedBoard.Count > 0 ? ScrollList(c, Mathf.Min(online.CachedBoard.Count, 5)) : null;
        foreach (var runner in online.CachedBoard)
        {
            bool mine = !PlayerAccount.IsGuest && runner.usernameKey == myKey;
            if (mine) myRank = rank;
            ScoreRow(list, rank++, runner.username, runner.score, mine);
        }
        if (myRank >= 5 && list != null) StartCoroutine(ScrollTo(list, myRank));   // jump to the player's own row
        if (rank == 0) Label(c, online.HasCachedBoard ? "No scores yet - be the first!" : "No online scores downloaded yet.", 30, bodyFont, Ink, TextAlignmentOptions.Center, 100f);
        PersonalBest(c);
        if (justScored >= 0) Label(c, $"This run: <b>{justScored:N0}</b>", 30, bodyFont, Ink, TextAlignmentOptions.Center, 40f);
        if (!string.IsNullOrEmpty(online.Status)) Label(c, online.Status, 22, bodyFont, new Color(.35f, .4f, .52f), TextAlignmentOptions.Center, 60f);
        Btn(c, PlayerAccount.IsGuest ? "REFRESH" : "SYNC NOW", MalolosUI.Green, MalolosUI.GreenDark, () => { spinUntil = Time.unscaledTime + 1.2f; BuildOnlineBoard(justScored); });
        Btn(c, "CONTINUE", MalolosUI.Sky, MalolosUI.SkyDark, Close);
        if (Time.unscaledTime < spinUntil || online.Busy) MakeSpinner();
    }

    // Small loading icon in the middle of the card: eight dots chasing each other; gone when the refresh settles.
    RectTransform spinner;
    float spinUntil;
    void MakeSpinner()
    {
        var back = MalolosUI.Img(card, "SpinnerBack", MalolosUI.Rounded, new Color(1f, 1f, 1f, .92f)).rectTransform;
        back.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
        back.anchorMin = back.anchorMax = back.pivot = new Vector2(.5f, .5f); back.sizeDelta = new Vector2(96f, 96f); back.anchoredPosition = Vector2.zero;
        spinner = MalolosUI.Rect(back, "Spinner"); spinner.anchorMin = spinner.anchorMax = spinner.pivot = new Vector2(.5f, .5f); spinner.sizeDelta = Vector2.zero;
        for (int i = 0; i < 8; i++)
        {
            float a = i * Mathf.PI / 4f;
            var dot = MalolosUI.Img(spinner, "Dot", MalolosUI.Rounded, new Color(Ink.r, Ink.g, Ink.b, .2f + .8f * i / 7f)).rectTransform;
            dot.anchorMin = dot.anchorMax = dot.pivot = new Vector2(.5f, .5f);
            dot.sizeDelta = new Vector2(14f, 14f); dot.anchoredPosition = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 28f;
        }
    }
    void RefreshOnline() { if (showingOnline) BuildOnlineBoard(onlineRun, false); }
    void OnDestroy() { if (OnlineAccounts.Existing != null) OnlineAccounts.Existing.Changed -= RefreshOnline; }

    // ---------------------------------------------------------------- revive

    float countdownLeft = -1f, countdownTotal = 1f;
    TMP_Text countdownText;
    RectTransform countdownFill;
    Action onTimeout;

    /// <summary>"CONTINUE?" card after being caught: revive for coins, or let the countdown run out / say no.</summary>
    public static LeaderboardUI ShowRevive(Canvas canvas, int cost, int coinsAvailable, float seconds,
                                           TMP_FontAsset titleFont, TMP_FontAsset bodyFont, Action onRevive, Action onDecline)
    {
        var ui = Create(canvas, titleFont, bodyFont, null);
        var c = ui.NewCard("CONTINUE?", MalolosUI.Red, MalolosUI.RedDark);
        ui.countdownText = ui.BigNumber(c, Mathf.CeilToInt(seconds).ToString(), 150, Color.white, new Color(1f, .8f, .5f));

        // countdown bar
        var barGo = new GameObject("CountdownBar", typeof(RectTransform), typeof(LayoutElement));
        barGo.transform.SetParent(c, false);
        barGo.GetComponent<LayoutElement>().preferredHeight = 34f;
        var track = MalolosUI.Stretch(MalolosUI.Img(barGo.transform, "Track", MalolosUI.Rounded, Ink).rectTransform);
        ui.countdownFill = MalolosUI.Img(track, "Fill", MalolosUI.Rounded, MalolosUI.Orange).rectTransform;
        ui.countdownFill.anchorMin = Vector2.zero; ui.countdownFill.anchorMax = Vector2.one;
        ui.countdownFill.offsetMin = new Vector2(5f, 5f); ui.countdownFill.offsetMax = new Vector2(-5f, -5f);

        ui.Label(c, $"You have <b>{coinsAvailable:N0}</b> coins", 30, ui.bodyFont, new Color(.2f, .25f, .38f), TextAlignmentOptions.Center, 44f);
        var coin = MalolosUI.Art != null ? MalolosUI.Art.coin : null;
        ui.Btn(c, $"REVIVE  {cost:N0}", MalolosUI.Green, MalolosUI.GreenDark, () => { ui.countdownLeft = -1f; Destroy(ui.gameObject); onRevive?.Invoke(); }, coin);
        ui.Btn(c, "NO THANKS", MalolosUI.Grey, MalolosUI.GreyDark, () => { ui.countdownLeft = -1f; Destroy(ui.gameObject); onDecline?.Invoke(); });
        ui.countdownLeft = seconds;
        ui.countdownTotal = Mathf.Max(.01f, seconds);
        ui.onTimeout = onDecline;
        return ui;
    }

    void Update()
    {
        // Escape closes the board only when it is a plain popup (not the timed game-over card).
        if (countdownLeft < 0f && !closed && Input.GetKeyDown(KeyCode.Escape)) { Close(); return; }
        // pop-in
        shown += Mathf.Min(Time.unscaledDeltaTime, .05f);
        if (card != null)
        {
            float k = Mathf.Clamp01(shown / .3f);
            const float c1 = 1.70158f, c3 = c1 + 1f;
            float x = k - 1f;
            float s = k >= 1f ? 1f : 1f + c3 * x * x * x + c1 * x * x;
            float baseScale = Mathf.Min(1f, ((RectTransform)transform).rect.width / DesignWidth);
            card.localScale = Vector3.one * baseScale * s;
        }

        if (spinner != null)
        {
            if (Time.unscaledTime >= spinUntil && !(showingOnline && OnlineAccounts.Instance.Busy)) { Destroy(spinner.parent.gameObject); spinner = null; }
            else spinner.localEulerAngles = new Vector3(0f, 0f, -Time.unscaledTime * 360f);
        }

        if (countdownLeft < 0f) return;
        countdownLeft -= Time.unscaledDeltaTime;          // the game is frozen behind the card
        if (countdownText != null) countdownText.text = Mathf.Max(1, Mathf.CeilToInt(countdownLeft)).ToString();
        if (countdownFill != null) countdownFill.anchorMax = new Vector2(Mathf.Clamp01(countdownLeft / countdownTotal), 1f);
        if (countdownLeft <= 0f)
        {
            countdownLeft = -1f;
            Destroy(gameObject);
            onTimeout?.Invoke();
        }
    }

    bool closed;
    void Close()
    {
        if (closed) return;
        closed = true;
        onClosed?.Invoke();
        Destroy(gameObject);
    }
}
