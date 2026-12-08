using TMPro;
using UnityEngine;

/// <summary>The runner's mission log: what the last run added, how much of Malolos has been explored,
/// then the lifetime records. Read-only, separate from the coin bank.</summary>
public sealed class LedgerScreen : MenuScreen
{
    /// <summary>Home menu only. From a run or Game Over the Ledger stays the plain run log.</summary>
    public bool ShowMuseumPass;
    protected override string Title => "MY LEDGER";
    protected override string Subtitle => "Your mission: explore all of Malolos.";
    protected override void BuildContent()
    {
        var r = RunLedger.Load();
        var items = ScrollArea(Content, 0, ContentH);
        float y = 10;
        if (ShowMuseumPass) y = MuseumPass(items, y) + 20;
        y = RunReport(items, r.lastRun, y);
        y = ExplorationMap(items, r, y + 20);
        y += 20;

        string accuracy = r.quizAttempts > 0 ? (100f * r.quizCorrect / r.quizAttempts).ToString("0") + "% (" + r.quizCorrect + "/" + r.quizAttempts + ")" : "No quizzes yet";
        string[] labels = { "RUNS", "TOTAL DISTANCE", "AVERAGE RUN", "BEST DISTANCE", "QUIZ ACCURACY", "KNOWLEDGE STREAK", "BEST RELIC RUN", "DELICACIES" };
        string[] values = { r.runs.ToString("N0"), r.distance.ToString("N0") + " m", (r.runs > 0 ? r.distance / r.runs : 0f).ToString("N0") + " m", r.bestDistance.ToString("N0") + " m", accuracy,
            r.correctStreak + " correct | best " + r.bestStreak, r.bestRelicRun + " pieces", "Coming later" };
        var header = MalolosUI.Text(items, "LIFETIME RECORDS", 32, TitleFont, Color.white);
        MalolosUI.PlaceC(header.rectTransform, 350, y + 22, 650, 44);
        y += 56;
        for (int i = 0; i < labels.Length; i++)
        {
            var card = MalolosUI.Card(items, "Record" + i, Color.white, out var face);
            MalolosUI.PlaceC(card, 350, y + 61 + i * 140, 690, 122);
            var title = MalolosUI.Text(face, labels[i], 32, TitleFont, MalolosUI.SkyDark);
            MalolosUI.PlaceC(title.rectTransform, 345, 30, 650, 40);
            var value = Body(face, values[i], 30, MalolosUI.Ink);
            MalolosUI.PlaceC(value.rectTransform, 345, 80, 650, 50);
        }
        y += labels.Length * 140;
        var note = Body(items, "Records begin with this update. Old 9/9 Album completion is preserved; it does not invent quiz attempts or streaks.", 24, Color.white);
        MalolosUI.PlaceC(note.rectTransform, 350, y + 50, 650, 100);
        SetScrollHeight(items, y + 110);
    }

    /// <summary>Student Museum Pass: every Museum card and its real unlock state, plus the spendable Relic balance. Nothing is stored here;
    /// a tap opens that card in the Museum.</summary>
    float MuseumPass(Transform parent, float top)
    {
        var catalog = HeritageMuseumCatalog.Load();
        if (catalog == null) return top;
        var entries = new System.Collections.Generic.List<HeritageMuseumCatalog.Entry>();
        int unlocked = 0;
        foreach (var e in catalog.entries)
        {
            if (e == null) continue;
            entries.Add(e);
            if (e.IsUnlocked) unlocked++;
        }
        const float rowH = 66;
        float h = 150 + entries.Count * rowH;
        var face = MalolosUI.Img(parent, "MuseumPass", MalolosUI.Rounded, MalolosUI.YellowLight).rectTransform;
        MalolosUI.PlaceC(face, 350, top + h * .5f, 690, h);
        var title = MalolosUI.Text(face, "STUDENT MUSEUM PASS", 36, TitleFont, MalolosUI.Ink, TextAlignmentOptions.Left);
        MalolosUI.PlaceC(title.rectTransform, 250, 40, 440, 48);
        var count = MalolosUI.Text(face, unlocked + "/" + entries.Count, 34, TitleFont, MalolosUI.Ink, TextAlignmentOptions.Right);
        MalolosUI.PlaceC(count.rectTransform, 540, 40, 240, 48);
        var relics = Body(face, "Relics to spend: " + RelicWallet.Balance.ToString("N0"), 26, MalolosUI.Ink);
        MalolosUI.PlaceC(relics.rectTransform, 345, 94, 630, 40);
        for (int i = 0; i < entries.Count; i++) PassRow(face, entries[i], 130 + i * rowH + rowH * .5f, rowH - 8);
        return top + h;
    }

    void PassRow(Transform parent, HeritageMuseumCatalog.Entry entry, float y, float h)
    {
        bool open = entry.IsUnlocked;
        var row = MalolosUI.Chunky(parent, "Pass_" + entry.id, open ? MalolosUI.Sky : new Color32(120, 134, 158, 255), open ? MalolosUI.SkyDark : MalolosUI.Slate, out var rowFace, 4, 2,
            () => Open<HeritageReelsScreen>(GetComponentInParent<Canvas>(), s => s.StartSelected = entry.id), false);
        MalolosUI.PlaceC(row, 345, y, 640, h);
        var name = MalolosUI.Text(rowFace, entry.displayName, 28, TitleFont, Color.white, TextAlignmentOptions.Left);
        name.enableAutoSizing = true; name.fontSizeMin = 18; name.fontSizeMax = 28;
        MalolosUI.PlaceC(name.rectTransform, 250, h * .5f, 470, h - 8);
        var state = MalolosUI.Text(rowFace, open ? "UNLOCKED" : "LOCKED", 22, TitleFont, open ? MalolosUI.YellowLight : Color.white, TextAlignmentOptions.Right);
        MalolosUI.PlaceC(state.rectTransform, 555, h * .5f, 150, h - 8);
    }

    /// <summary>"THIS RUN" card: every line is something the run added.</summary>
    float RunReport(Transform parent, RunLedger.LastRun run, float top)
    {
        var lines = new System.Collections.Generic.List<string>();
        if (run == null || !run.valid) lines.Add("Play a run to see your report here.");
        else
        {
            lines.Add("<b>" + run.distance.ToString("N0") + " m</b> run" 
                + (run.newBestDistance ? "  <color=#E0A800><b>NEW BEST!</b></color>" : ""));
            if (run.score > 0) lines.Add("Score <b>" + run.score.ToString("N0") + "</b>" + (run.newHighScore ? "  <color=#E0A800><b>NEW HIGH SCORE!</b></color>" : ""));
            lines.Add(run.newStops > 0 ? "<color=#1E8C4E><b>+" + run.newStops + " new " + (run.newStops == 1 ? "stop" : "stops") + " explored!</b></color>"
                : "Reached " + run.stopsReached + (run.stopsReached == 1 ? " stop" : " stops") + " - no new ones");
            lines.Add(run.pieces > 0 ? "Relics: " + run.sets : "No relic pieces this run");
            if (run.quizzesTaken > 0)
                lines.Add("Quizzes passed " + run.quizzesPassed + "/" + run.quizzesTaken
                    + (run.quizzesPassed > 0 ? "  |  +" + run.quizzesPassed + (run.quizzesPassed == 1 ? " Relic Token" : " Relic Tokens") : ""));
        }
        float h = 84 + lines.Count * 40;
        var card = MalolosUI.Card(parent, "RunReport", MalolosUI.YellowLight, out var face);
        MalolosUI.PlaceC(card, 350, top + h * .5f, 690, h);
        var title = MalolosUI.Text(face, "THIS RUN", 38, TitleFont, MalolosUI.Ink);
        MalolosUI.PlaceC(title.rectTransform, 345, 38, 650, 48);
        var body = Body(face, string.Join("\n", lines), 28, MalolosUI.Ink);
        body.richText = true; body.lineSpacing = 12;
        MalolosUI.PlaceC(body.rectTransform, 345, 70 + lines.Count * 20, 630, lines.Count * 40 + 10);
        return top + h;
    }

    /// <summary>Route trail: reached stops lit with their names, the rest still in fog.</summary>
    float ExplorationMap(Transform parent, RunLedger.Records r, float top)
    {
        var stops = r.routeStops ?? new string[0];
        int explored = RunLedger.ExploredCount(r);
        float rowH = 66, h = 110 + Mathf.Max(1, stops.Length) * rowH;
        // plain rounded panel: the Card's gloss band reads as a grey stripe on this dark colour
        var face = MalolosUI.Img(parent, "ExplorationMap", MalolosUI.Rounded, new Color32(9, 39, 79, 255)).rectTransform;
        MalolosUI.PlaceC(face, 350, top + h * .5f, 690, h);
        var title = MalolosUI.Text(face, "EXPLORE MALOLOS", 36, TitleFont, MalolosUI.Yellow);
        title.alignment = TextAlignmentOptions.Left;
        MalolosUI.PlaceC(title.rectTransform, 250, 40, 440, 48);
        var count = MalolosUI.Text(face, stops.Length > 0 ? explored + "/" + stops.Length + " STOPS" : "", 30, TitleFont, Color.white);
        count.alignment = TextAlignmentOptions.Right;
        MalolosUI.PlaceC(count.rectTransform, 520, 40, 280, 48);
        if (stops.Length == 0)
        {
            var hint = Body(face, "Start running to put stops on your map.", 26, Color.white);
            MalolosUI.PlaceC(hint.rectTransform, 345, 130, 620, 50);
            return top + h;
        }
        for (int i = 0; i < stops.Length; i++)
        {
            bool lit = (r.exploredMask & (1 << i)) != 0;
            float cy = 100 + i * rowH + rowH * .5f;
            if (i < stops.Length - 1)
            {
                bool nextLit = (r.exploredMask & (1 << (i + 1))) != 0;
                var line = MalolosUI.Img(face, "Trail" + i, null, lit && nextLit ? MalolosUI.Yellow : new Color(1, 1, 1, .18f));
                MalolosUI.PlaceC(line.rectTransform, 70, cy + rowH * .5f, 8, rowH);
            }
            var dot = MalolosUI.Img(face, "Stop" + i, MalolosUI.Rounded, lit ? MalolosUI.Yellow : new Color(.35f, .42f, .55f, 1));
            MalolosUI.PlaceC(dot.rectTransform, 70, cy, 38, 38);
            var num = MalolosUI.Text(dot.transform, (i + 1).ToString(), 22, TitleFont, lit ? MalolosUI.Ink : Color.white);
            MalolosUI.Fill(num);
            var name = MalolosUI.Text(face, lit ? ShortName(stops[i]) : "???  (keep running)", 28, lit ? TitleFont : BodyFont,
                lit ? Color.white : new Color(1, 1, 1, .45f));
            name.alignment = TextAlignmentOptions.Left; name.enableAutoSizing = true; name.fontSizeMin = 20; name.fontSizeMax = 28;
            MalolosUI.PlaceC(name.rectTransform, 375, cy, 560, rowH - 6);
        }
        return top + h;
    }

    static string ShortName(string zone)
    {
        if (string.IsNullOrEmpty(zone)) return "?";
        int cut = zone.IndexOf(" / ");
        return (cut > 0 ? zone.Substring(0, cut) : zone).ToUpperInvariant();
    }
}
