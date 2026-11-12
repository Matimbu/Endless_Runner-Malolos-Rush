using UnityEngine;

/// <summary>Latest run and lifetime distance records, displayed on a museum ledger sheet.</summary>
public sealed partial class LedgerScreen : MenuScreen
{
    public bool ShowMuseumPass;
    protected override string Title => "MY LEDGER";
    protected override string Subtitle => null;
    protected override bool CompactFrame => true;
    protected override bool FullHeightContent => true;
    protected override bool ShowCoins => false;
    protected override bool RebuildOnReturn => true;   // 12 Nov: Keys/stamps update after buying in the Museum
    protected override void BuildContent()
    {
        var wallet = MalolosUI.Img(Design, "RelicBalance", MalolosUI.Rounded, MalolosUI.Glass).rectTransform;
        MalolosUI.PlaceC(wallet, 595, Top + 54, 260, 62);
        var icon = MalolosUI.Img(wallet, "RelicIcon", HeritageRelicArt.Icon != null ? HeritageRelicArt.Icon : Art.relic, Color.white);
        MalolosUI.PlaceC(icon.rectTransform, 35, 31, 64, 64);
        var amount = MalolosUI.Text(wallet, RelicWallet.Balance.ToString("N0"), 40, TitleFont, MalolosUI.Yellow);
        amount.enableAutoSizing = true; amount.fontSizeMin = 24; amount.fontSizeMax = 40;
        MalolosUI.PlaceC(amount.rectTransform, 157, 31, 170, 52);
        // The shared compact frame centers its title when coins are hidden.
        // Leave room for the ledger's relic wallet on the right.
        var title = Design.GetComponentsInChildren<TMPro.TMP_Text>();
        foreach (var text in title)
            if (text.transform.parent == Design && text.text == Title)
                MalolosUI.PlaceC(text.rectTransform, 283, Top + 54, 324, 78);
        if (ShowMuseumPass) { BuildMuseumLedger(); return; }
        BuildRecords(Content, 0, ContentH);
    }

    void BuildRecords(Transform parent, float top, float height)
    {
        var records = RunLedger.Load();
        var items = ScrollArea(parent, top, height);
        float paperH = Mathf.Max(960, height - 24);
        var shadow = MalolosUI.Img(items, "RecordsShadow", MalolosUI.Rounded, PassInk).rectTransform;
        MalolosUI.PlaceC(shadow, 350, paperH / 2 + 18, 690, paperH);
        var rim = MalolosUI.Img(items, "RecordsOutline", MalolosUI.Rounded, PassInk).rectTransform;
        MalolosUI.PlaceC(rim, 350, paperH / 2 + 10, 690, paperH);
        var paper = MalolosUI.Img(rim, "RecordsPaper", MalolosUI.Rounded, PassPaper).rectTransform;
        MalolosUI.Stretch(paper, 5);
        for (float y = 75; y < paperH - 25; y += 49)
            Rule(paper, 340, y, 640, new Color(.58f, .7f, .55f, .1f));
        PassText(paper, "RUN RECORDS", 44, 340, 48, 624, 60, PassInk, true);
        PassText(paper, "MALOLOS RUSH / PERSONAL RUN LEDGER", 21, 340, 92, 624, 36, PassTeal, true);
        RecordHeading(paper, "LATEST RUN", 159);
        var run = records.lastRun;
        float lifetimeTop;
        if (run == null || !run.valid)
        {
            PassText(paper, "Play a run to see your latest report here.", 28, 340, 239, 600, 90, PassTeal, false, false);
            lifetimeTop = 335;
        }
        else
        {
            RecordLine(paper, "DISTANCE", run.distance.ToString("N0") + " m", 232);
            RecordLine(paper, "SCORE", run.score.ToString("N0"), 311);
            string best = run.newBestDistance && run.newHighScore ? "NEW BEST DISTANCE & HIGH SCORE!"
                : run.newBestDistance ? "NEW BEST DISTANCE!" : run.newHighScore ? "NEW HIGH SCORE!" : "YOUR MOST RECENT RUN";
            PassText(paper, best, 23, 340, 376, 610, 42, run.newBestDistance || run.newHighScore ? MalolosUI.GreenDark : PassTeal);
            lifetimeTop = 448;
        }
        RecordHeading(paper, "LIFETIME RECORDS", lifetimeTop);
        string[] labels = { "TOTAL RUNS", "TOTAL DISTANCE", "AVERAGE RUN", "BEST DISTANCE" };
        string[] values = { records.runs.ToString("N0"), records.distance.ToString("N0") + " m",
            (records.runs > 0 ? records.distance / records.runs : 0f).ToString("N0") + " m", records.bestDistance.ToString("N0") + " m" };
        for (int i = 0; i < labels.Length; i++) RecordLine(paper, labels[i], values[i], lifetimeTop + 73 + i * 86);
        SetScrollHeight(items, paperH + 30);
    }

    static void RecordHeading(Transform parent, string title, float y)
    {
        var band = MalolosUI.Img(parent, title, MalolosUI.Rounded, new Color32(177, 216, 222, 255)).rectTransform;
        MalolosUI.PlaceC(band, 340, y, 624, 54);
        PassText(band, title, 29, 312, 27, 590, 42, PassInk);
    }

    static void RecordLine(Transform parent, string label, string value, float y)
    {
        PassText(parent, label, 27, 220, y, 370, 56, PassTeal, true);
        var number = PassText(parent, value, 38, 513, y, 240, 56, PassInk);
        number.alignment = TMPro.TextAlignmentOptions.MidlineRight;
        Rule(parent, 340, y + 37, 610, PassRule);
    }
}
