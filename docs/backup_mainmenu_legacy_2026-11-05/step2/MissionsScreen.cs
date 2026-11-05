using System;
using UnityEngine;

/// <summary>Starter milestones derived from saved best score and heritage collection. No reward economy.</summary>
public sealed class MissionsScreen : MenuScreen
{
    public int BestScore, RelicsFound, RelicsTotal;
    public Action OnRelics;
    protected override string Title => "MISSIONS";
    protected override string Subtitle => "Small goals. More of Malolos to discover.";

    protected override void BuildContent()
    {
        var items = ScrollArea(Content, 0, ContentH);
        var ledger = RunLedger.Load();
        var catalog = RelicAlbumCatalog.Load();
        Mission(items, 18, "A LEARNING RUN", "Run 500 m and collect a relic in the same run.", ledger.ran500WithRelic ? 1 : 0, 1, Art.swipe);
        Mission(items, 218, "COMPLETE A SET", "Collect all 3 pieces in a single run.", ledger.completedSet ? 1 : 0, 1, Art.relic);
        if (QuizSettings.Enabled) Mission(items, 418, "SHOW WHAT YOU LEARNED", "Pass a landmark quiz.", ledger.quizCorrect, 1, Art.star);
        else Mission(items, 418, "SHOW WHAT YOU LEARNED", "Unlock a landmark story.", Mathf.Min(1, catalog != null ? catalog.DiscoveredCount : 0), 1, Art.star);
        Mission(items, 618, "HERITAGE EXPLORER", "Unlock 3 Album entries.", catalog != null ? catalog.DiscoveredCount : 0, 3, Art.trophy);
        var ledgerButton = MalolosUI.Chunky(items, "Ledger", MalolosUI.Sky, MalolosUI.SkyDark, out var ledgerFace, 9, 5,
            () => Open<LedgerScreen>(GetComponentInParent<Canvas>()));
        MalolosUI.PlaceC(ledgerButton, 350, 870, 620, 88);
        MalolosUI.Fill(MalolosUI.Outlined(MalolosUI.Text(ledgerFace, "MY LEDGER", 44, TitleFont, Color.white), .26f, .8f));
        var button = MalolosUI.Chunky(items, "ViewRelics", MalolosUI.Yellow, MalolosUI.YellowDark,
            out var face, 9, 5, () => { Close(); OnRelics?.Invoke(); });
        MalolosUI.PlaceC(button, 350, 980, 620, 88);
        MalolosUI.Fill(MalolosUI.Outlined(MalolosUI.Text(face, "VIEW HERITAGE RELICS", 44, TitleFont, Color.white), .26f, .8f));
        SetScrollHeight(items, 1060);
    }

    void Mission(Transform parent, float y, string title, string description, int current, int target, Sprite icon)
    {
        bool complete = target > 0 && current >= target;
        var card = MalolosUI.Card(parent, title, complete ? new Color(.91f, 1f, .86f) : Color.white, out var face);
        MalolosUI.PlaceC(card, 350, y + 88, 700, 176);
        MalolosUI.PlaceC(MalolosUI.Img(face, "Icon", icon, Color.white).rectTransform, 68, 72, 100, 100);
        var heading = MalolosUI.Text(face, title, 42, TitleFont, MalolosUI.Ink, TMPro.TextAlignmentOptions.Left);
        MalolosUI.PlaceC(heading.rectTransform, 386, 33, 488, 52);
        heading.enableAutoSizing = true; heading.fontSizeMin = 30; heading.fontSizeMax = 42;
        MalolosUI.PlaceC(Body(face, description, 24, MalolosUI.Ink).rectTransform, 398, 82, 510, 58);
        string label = complete ? "COMPLETE" : target > 0 ? $"{Mathf.Clamp(current, 0, target):N0} / {target:N0}" : "NO RELICS AVAILABLE";
        var progress = MalolosUI.Progress(face, "Progress", target > 0 ? Mathf.Clamp01((float)current / target) : 0,
            label, complete ? MalolosUI.Green : MalolosUI.Sky).rectTransform.parent as RectTransform;
        MalolosUI.PlaceC(progress, 350, 141, 620, 56);
        if (complete) MalolosUI.PlaceC(MalolosUI.Img(card, "Complete", Art.check, Color.white).rectTransform, 676, 8, 56, 56);
    }
}
