using TMPro;
using UnityEngine;

/// <summary>
/// How to Play: one big card per rule with an icon, swiped through with NEXT / BACK (or a swipe on the card).
/// The last card offers "LET'S RUN!". Covers controls, coins (shop, score, revive), relics, power-ups, the guard
/// and pausing - everything a first-time player needs, matching the current game rules.
/// </summary>
public class HowToPlayScreen : MenuScreen
{
    public System.Action OnPlay;
    int page;
    Vector2 dragStart;
    bool dragging;

    protected override string Title => "HOW TO PLAY";

    struct Page { public string title, body; public System.Func<Sprite> icon; public bool powerUps; }

    static Page[] Pages => new[]
    {
        new Page { title = "SWIPE TO MOVE", icon = () => Art.swipe,
            body = "Swipe <b>left</b> or <b>right</b> to change lanes, <b>up</b> to jump, <b>down</b> to slide under barriers. You can keep your finger down and chain swipes.\n\nKeyboard: A / D, W or Space, S." },
        new Page { title = "GRAB THE COINS", icon = () => Art.coin,
            body = "Every coin is worth <b>10 points</b> on your final score and is saved for the <b>Shop</b> - new runners and longer power-ups.\n\nHit an obstacle? Spend coins to <b>revive</b>: 100, 200, 500, 1,000, then +1,000 each time." },
        new Page { title = "FIND THE RELICS", icon = () => Art.relic,
            body = "Collect <b>3 different pieces of one landmark in a single run</b>. Each pickup teaches a fact. After the revive offer, pass its quiz to unlock the Album story, earn <b>+500 points</b> and <b>1 Relic Token</b>.\n\nPartial sets reset next run. Coins and tokens are separate." },
        new Page { title = "USE POWER-UPS", powerUps = true,
            body = "<b>Ensaymada Magnet</b> attracts coins. <b>Inipit Rush</b> boosts speed and score. <b>Kalesa</b> rides through obstacles. <b>Salakot Shield</b> blocks one hit. <b>Singkaban Festival</b> dancers clear traffic." },
        new Page { title = "RUN AND DISCOVER", icon = () => Art.relic,
            body = "Dodge obstacles and collect three relic pieces near a landmark. After the run, pass its quiz to reveal its history. Pieces reset next run.\n\nComplete the route for a lap. Check the <b>Ledger</b> for lifetime progress and the <b>Album</b> for discoveries. Photo puzzles are coming later.\n\nTap <b>II</b> any time to pause." },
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
        float cardH = Mathf.Min(ContentH - 130f, 900f);

        var card = MalolosUI.Card(Content, "Card", Color.white, out var cf);
        MalolosUI.PlaceC(card, 350f, cardH / 2f + 10f, 700f, cardH);

        // icon on a sky disc
        float iconY = cardH * .27f;
        var disc = MalolosUI.Chunky(cf, "Disc", MalolosUI.Sky, MalolosUI.SkyDark, out var df, 8f, 5f);
        MalolosUI.PlaceC(disc, 350f, iconY, 300f, 300f * .78f);
        var rays = MalolosUI.Img(df, "Sun", Art.sun, new Color(1f, 1f, 1f, .35f)).rectTransform;
        MalolosUI.PlaceC(rays, 150f, 117f, 380f, 380f);
        df.gameObject.AddComponent<UnityEngine.UI.RectMask2D>();
        if (p.powerUps)
        {
            var types = new[] { PowerUpType.CoinMagnet, PowerUpType.CobraEnergyDrink, PowerUpType.Motorcycle, PowerUpType.CrowdEvasion, PowerUpType.Ambulance };
            for (int i = 0; i < types.Length; i++)
            {
                var ic = MalolosUI.Img(cf, "PU", Art.PowerUp(types[i]), Color.white).rectTransform;
                float x = 350f + (i - 2) * 128f, y = iconY + (i % 2 == 0 ? -20f : 30f);
                MalolosUI.PlaceC(ic, x, y, 150f, 150f);
            }
        }
        else
        {
            var ic = MalolosUI.Img(cf, "Icon", p.icon(), Color.white).rectTransform;
            MalolosUI.PlaceC(ic, 350f, iconY - 10f, 270f, 270f);
        }

        var title = MalolosUI.Text(cf, p.title, 66, TitleFont, MalolosUI.Ink);
        MalolosUI.PlaceC(title.rectTransform, 350f, cardH * .52f, 660f, 80f);
        var body = Body(cf, p.body, 28, new Color(.2f, .25f, .38f), TextAlignmentOptions.Top);
        body.lineSpacing = 6f;
        MalolosUI.PlaceC(body.rectTransform, 350f, cardH * .56f + (cardH * .44f - 40f) / 2f + 20f, 620f, cardH * .44f - 40f);
        body.enableAutoSizing = true; body.fontSizeMin = 20; body.fontSizeMax = 28;

        // page dots
        for (int i = 0; i < pages.Length; i++)
        {
            var dot = MalolosUI.Img(Content, "Dot", MalolosUI.Rounded, i == page ? MalolosUI.Yellow : new Color(1f, 1f, 1f, .55f)).rectTransform;
            dot.GetComponent<UnityEngine.UI.Image>().pixelsPerUnitMultiplier = 2f;
            MalolosUI.PlaceC(dot, 350f + (i - (pages.Length - 1) / 2f) * 40f, cardH + 46f, i == page ? 30f : 20f, i == page ? 30f : 20f);
        }

        // nav buttons
        float by = cardH + 46f;
        if (page > 0) NavButton("PREVIOUS", 115f, by, 220f, MalolosUI.Sky, MalolosUI.SkyDark, () => { page--; Rebuild(); });
        bool last = page == pages.Length - 1;
        NavButton(last ? "LET'S RUN!" : "NEXT", last ? 560f : 610f, by, last ? 270f : 170f, MalolosUI.Green, MalolosUI.GreenDark, () =>
        {
            if (!last) { page++; Rebuild(); }
            else { var play = OnPlay; Close(); play?.Invoke(); }
        });
    }

    void NavButton(string label, float cx, float cy, float w, Color face, Color edge, System.Action onClick)
    {
        var b = MalolosUI.Chunky(Content, label, face, edge, out var f, 8f, 5f, onClick);
        MalolosUI.PlaceC(b, cx, cy, w, 78f);
        MalolosUI.Fill(MalolosUI.Outlined(MalolosUI.Text(f, label, 42, TitleFont, Color.white), .26f, .8f));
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
