using TMPro;
using UnityEngine;

/// <summary>
/// How to Play: one big card per rule with a picture panel, a STEP n OF N pill and a scrolling body, swiped through
/// with BACK / NEXT (or a swipe on the card). The last card offers "LET'S RUN!"; SKIP TUTORIAL closes the screen.
/// Covers controls, coins (shop, score, revive), relics, power-ups and pausing, matching the current game rules.
/// </summary>
public class HowToPlayScreen : MenuScreen
{
    public System.Action OnPlay;
    int page;
    Vector2 dragStart;
    bool dragging;

    protected override string Title => "HOW TO PLAY";
    protected override string Subtitle => "Learn the basics in " + Pages.Length + " quick steps";

    struct Page { public string title, body; public System.Func<Sprite> icon; public bool powerUps, revive; }

    static Page[] Pages => new[]
    {
        new Page { title = "SWIPE TO MOVE", icon = () => Art.swipe,
            body = "Swipe <b>left</b> or <b>right</b> to change lanes, <b>up</b> to jump, <b>down</b> to slide under barriers. You can keep your finger down and chain swipes.\n\nKeyboard: A / D, W or Space, S." },
        new Page { title = "GRAB THE COINS", icon = () => Art.coin, revive = true,
            body = "Every coin adds <b>10 points</b> to your score and is saved for the <b>Shop</b>: new runners and longer power-ups." },
        new Page { title = "FIND THE RELICS", icon = () => Art.relic,
            body = "Collect <b>3 different pieces of one landmark in a single run</b>. Each pickup teaches a fact. After the run, the set unlocks its Album story, earns <b>+500 points</b> and <b>1 Heritage Relic</b> (first time).\n\nPartial sets reset next run. Coins and Heritage Relics are separate." },
        new Page { title = "USE POWER-UPS", powerUps = true,
            body = "<b>Ensaymada Magnet</b> attracts coins. <b>Inipit Rush</b> boosts speed and score. <b>Kalesa</b> rides through obstacles. <b>Salakot Shield</b> blocks one hit. <b>Singkaban Festival</b> dancers clear traffic." },
        new Page { title = "RUN AND DISCOVER", icon = () => Art.relic,
            body = "Dodge obstacles and collect three relic pieces near a landmark. After the run, the story is added to your Album. Pieces reset next run.\n\nCheck the <b>Ledger</b> for lifetime progress and the <b>Album</b> for discoveries. Photo puzzles are coming later.\n\nTap <b>II</b> any time to pause." },
    };

    protected override void BuildContent()
    {
        page = 0;
        Rebuild();
    }

    void Rebuild()
    {
        ClearChildren(Content);
        var pages = Pages;
        var p = pages[page];
        float cardH = Mathf.Min(ContentH - 190f, 900f);
        var ink = MalolosUI.Ink;

        var card = MalolosUI.Card(Content, "Card", Color.white, out var cf);
        MalolosUI.PlaceC(card, 350f, cardH / 2f + 10f, 700f, cardH);

        // STEP n OF N pill
        var pillEdge = MalolosUI.Img(cf, "StepEdge", MalolosUI.Rounded, MalolosUI.SkyDark).rectTransform;
        MalolosUI.PlaceC(pillEdge, 350f, 42f, 190f, 40f);
        var pill = MalolosUI.Img(cf, "Step", MalolosUI.Rounded, Color.white).rectTransform;
        MalolosUI.PlaceC(pill, 350f, 42f, 182f, 32f);
        MalolosUI.Fill(MalolosUI.Text(pill, "STEP " + (page + 1) + " OF " + pages.Length, 20, TitleFont, MalolosUI.SkyDark));

        // picture panel with rays and sparkles
        float iconY = 232f;
        var disc = MalolosUI.Chunky(cf, "Disc", MalolosUI.Sky, MalolosUI.SkyDark, out var df, 8f, 5f);
        MalolosUI.PlaceC(disc, 350f, iconY, 450f, 300f);
        var rays = MalolosUI.Img(df, "Sun", Art.sun, new Color(1f, 1f, 1f, .35f)).rectTransform;
        MalolosUI.PlaceC(rays, 225f, 150f, 560f, 560f);
        df.gameObject.AddComponent<UnityEngine.UI.RectMask2D>();
        foreach (var sp in new[] { new Vector2(60, 60), new Vector2(380, 230), new Vector2(110, 240) })
        {
            var spark = MalolosUI.Img(df, "Spark", MalolosUI.Rounded, Color.white).rectTransform;
            MalolosUI.PlaceC(spark, sp.x, sp.y, 14f, 14f); spark.localEulerAngles = new Vector3(0, 0, 45f);
        }
        if (p.powerUps)
        {
            var types = new[] { PowerUpType.CoinMagnet, PowerUpType.CobraEnergyDrink, PowerUpType.Motorcycle, PowerUpType.CrowdEvasion, PowerUpType.Ambulance };
            for (int i = 0; i < types.Length; i++)
            {
                var ic = MalolosUI.Img(cf, "PU", Art.PowerUp(types[i]), Color.white).rectTransform;
                MalolosUI.PlaceC(ic, 350f + (i - 2) * 86f, iconY + (i % 2 == 0 ? 20f : -20f), 104f, 104f);
            }
        }
        else
        {
            var ic = MalolosUI.Img(cf, "Icon", p.icon(), Color.white).rectTransform;
            MalolosUI.PlaceC(ic, 350f, iconY, 240f, 240f);
        }
        if (p.revive)
        {
            var tagEdge = MalolosUI.Img(cf, "TagEdge", MalolosUI.Rounded, ink).rectTransform; MalolosUI.PlaceC(tagEdge, 548f, 118f, 80f, 44f);
            var tag = MalolosUI.Img(cf, "Tag", MalolosUI.Rounded, Color.white).rectTransform; MalolosUI.PlaceC(tag, 548f, 118f, 72f, 36f);
            MalolosUI.Fill(MalolosUI.Text(tag, "+10", 26, TitleFont, ink));
        }

        var title = MalolosUI.Text(cf, p.title, 60, TitleFont, ink);
        MalolosUI.PlaceC(title.rectTransform, 350f, 432f, 660f, 76f);

        // body scrolls inside the card, so long pages never run under the buttons
        float top = 478f, viewH = cardH - top - 24f;
        var items = ScrollArea(cf, top, viewH);
        var view = (RectTransform)items.parent; view.sizeDelta = new Vector2(640f, viewH);
        items.offsetMin = Vector2.zero; items.offsetMax = Vector2.zero;
        var body = Body(items, p.body, 28, new Color(.2f, .25f, .38f), TextAlignmentOptions.Top);
        body.lineSpacing = 6f; body.raycastTarget = false;
        float bh = body.GetPreferredValues(p.body, 620f, 0f).y + 10f;
        MalolosUI.PlaceC(body.rectTransform, 320f, bh / 2f, 620f, bh);
        float y = bh + 12f;
        if (p.revive)
        {
            var box = MalolosUI.Img(items, "ReviveBox", MalolosUI.Rounded, new Color(.93f, .95f, .98f)).rectTransform;
            MalolosUI.PlaceC(box, 320f, y + 62f, 620f, 124f);
            var head = MalolosUI.Text(box, "HIT AN OBSTACLE? <color=#E53935>REVIVE</color> WITH COINS", 22, TitleFont, new Color(.4f, .45f, .55f));
            MalolosUI.PlaceC(head.rectTransform, 310f, 30f, 600f, 32f);
            string[] costs = { "100", "200", "500", "1,000", "+1,000" };
            float[] ws = { 66f, 66f, 66f, 84f, 94f };
            float x = 310f - (66f * 3 + 84f + 94f + 4 * 26f) / 2f;
            for (int i = 0; i < costs.Length; i++)
            {
                var ce = MalolosUI.Img(box, "ChipEdge", MalolosUI.Rounded, ink).rectTransform; MalolosUI.PlaceC(ce, x + ws[i] / 2f, 84f, ws[i] + 6f, 36f);
                var cc = MalolosUI.Img(box, "Chip", MalolosUI.Rounded, Color.white).rectTransform; MalolosUI.PlaceC(cc, x + ws[i] / 2f, 84f, ws[i], 30f);
                MalolosUI.Fill(MalolosUI.Text(cc, costs[i], 20, TitleFont, ink));
                x += ws[i];
                if (i < costs.Length - 1) { var ar = MalolosUI.Text(box, ">", 22, TitleFont, ink); MalolosUI.PlaceC(ar.rectTransform, x + 13f, 84f, 26f, 30f); x += 26f; }
            }
            y += 136f;
        }
        SetScrollHeight(items, y + 8f);

        // nav row: BACK, page dots, NEXT
        float by = cardH + 66f;
        bool first = page == 0, last = page == pages.Length - 1;
        NavButton("< BACK", 110f, by, 200f, first ? MalolosUI.Grey : MalolosUI.Sky, first ? MalolosUI.GreyDark : MalolosUI.SkyDark, first ? (System.Action)null : () => { page--; Rebuild(); });
        for (int i = 0; i < pages.Length; i++)
        {
            bool on = i == page;
            var dot = MalolosUI.Img(Content, "Dot", MalolosUI.Rounded, on ? MalolosUI.Yellow : new Color(1f, 1f, 1f, .75f)).rectTransform;
            MalolosUI.PlaceC(dot, 350f + (i - (pages.Length - 1) / 2f) * 32f + (on ? 0f : (i < page ? -10f : 10f)), by, on ? 40f : 16f, 16f);
        }
        NavButton(last ? "LET'S RUN!" : "NEXT >", last ? 540f : 590f, by, last ? 290f : 200f, MalolosUI.Green, MalolosUI.GreenDark, () =>
        {
            if (!last) { page++; Rebuild(); }
            else { var play = OnPlay; Close(); play?.Invoke(); }
        });
        if (!last)
        {
            var skip = MalolosUI.Text(Content, "SKIP TUTORIAL", 24, TitleFont, Color.white);
            skip.fontStyle = FontStyles.Underline; skip.raycastTarget = true;
            MalolosUI.PlaceC(skip.rectTransform, 350f, by + 78f, 300f, 44f);
            skip.gameObject.AddComponent<UnityEngine.UI.Button>().onClick.AddListener(() => Close());
        }
    }

    void NavButton(string label, float cx, float cy, float w, Color face, Color edge, System.Action onClick)
    {
        var b = MalolosUI.Chunky(Content, label, face, edge, out var f, 8f, 5f, onClick);
        MalolosUI.PlaceC(b, cx, cy, w, 78f);
        MalolosUI.Fill(MalolosUI.Outlined(MalolosUI.Text(f, label, 40, TitleFont, Color.white), .26f, .8f));
    }

    protected override void Update()
    {
        base.Update();
        if (this == null) return;
        // swipe the card left/right to change page
        if (Input.GetMouseButtonDown(0)) { dragStart = Input.mousePosition; dragging = true; }
        if (dragging && Input.GetMouseButtonUp(0))
        {
            dragging = false;
            float dx = Input.mousePosition.x - dragStart.x;
            if (Mathf.Abs(dx) > Screen.width * .15f)
            {
                int next = Mathf.Clamp(page + (dx < 0 ? 1 : -1), 0, Pages.Length - 1);
                if (next != page) { page = next; Rebuild(); }
            }
        }
    }
}
