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
        Mission(items, 18, "FIRST SPRINT", "Reach 1,000 points in one run.", BestScore, 1000, Art.trophy);
        Mission(items, 218, "FIRST DISCOVERY", "Collect your first landmark relic.", RelicsFound, 1, Art.relic);
        Mission(items, 418, "HERITAGE EXPLORER", "Find a relic at every landmark zone.", RelicsFound, RelicsTotal, Art.star);
        var button = MalolosUI.Chunky(items, "ViewRelics", MalolosUI.Yellow, MalolosUI.YellowDark,
            out var face, 9, 5, () => { Close(); OnRelics?.Invoke(); });
        MalolosUI.PlaceC(button, 350, 680, 620, 88);
        MalolosUI.Fill(MalolosUI.Outlined(MalolosUI.Text(face, "VIEW HERITAGE RELICS", 44, TitleFont, Color.white), .26f, .8f));
        SetScrollHeight(items, 760);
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
