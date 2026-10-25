using UnityEngine;

/// <summary>Read-only lifetime learning and running records, separate from the coin bank.</summary>
public sealed class LedgerScreen : MenuScreen
{
    protected override string Title => "MY LEDGER";
    protected override string Subtitle => "Every run adds to your Malolos story.";
    protected override void BuildContent()
    {
        var r = RunLedger.Load();
        var items = ScrollArea(Content, 0, ContentH);
        string accuracy = r.quizAttempts > 0 ? (100f * r.quizCorrect / r.quizAttempts).ToString("0") + "% (" + r.quizCorrect + "/" + r.quizAttempts + ")" : "No quizzes yet";
        string[] labels = { "RUNS", "TOTAL DISTANCE", "TOTAL LAPS", "BEST DISTANCE", "QUIZ ACCURACY", "KNOWLEDGE STREAK", "BEST RELIC RUN", "DELICACIES" };
        string[] values = { r.runs.ToString("N0"), r.distance.ToString("N0") + " m", r.laps.ToString("N0"), r.bestDistance.ToString("N0") + " m", accuracy,
            r.correctStreak + " correct | best " + r.bestStreak, r.bestRelicRun + " pieces", "Coming later" };
        for (int i = 0; i < labels.Length; i++)
        {
            var card = MalolosUI.Card(items, "Record" + i, Color.white, out var face);
            MalolosUI.PlaceC(card, 350, 66 + i * 140, 690, 122);
            var title = MalolosUI.Text(face, labels[i], 32, TitleFont, MalolosUI.SkyDark);
            MalolosUI.PlaceC(title.rectTransform, 345, 30, 650, 40);
            var value = Body(face, values[i], 30, MalolosUI.Ink);
            MalolosUI.PlaceC(value.rectTransform, 345, 80, 650, 50);
        }
        var note = Body(items, "Records begin with this update. Old 9/9 Album completion is preserved; it does not invent quiz attempts or streaks.", 24, Color.white);
        MalolosUI.PlaceC(note.rectTransform, 350, 1190, 650, 100);
        SetScrollHeight(items, 1270);
    }
}
