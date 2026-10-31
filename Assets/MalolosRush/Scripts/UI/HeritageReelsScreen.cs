using TMPro;
using UnityEngine;

/// <summary>Museum shelf of Heritage Reels. Reels play only from here and from a landmark's Album card; watching saves nothing and costs nothing.</summary>
public sealed class HeritageReelsScreen : MenuScreen
{
    protected override string Title => "HERITAGE REELS";
    protected override string Subtitle => "Short 3D stories from our Museum";
    HeritageReelPlayer active;

    protected override void BuildContent()
    {
        var items = ScrollArea(Content, 0, ContentH);
        var reels = HeritageReelLibrary.All();
        const float cardH = 240f, gap = 26f;
        float y = 10f;
        foreach (var reel in reels) { AddCard(items, reel, y, cardH); y += cardH + gap; }
        if (reels.Count == 0) Label(items, "No reels yet", 350, 120, 600, 60, 40, MalolosUI.Slate);
        SetScrollHeight(items, Mathf.Max(y + 20f, 200f));
    }

    void AddCard(RectTransform items, HeritageReelDefinition reel, float y, float h)
    {
        bool unlocked = HeritageReelLibrary.IsUnlocked(reel);
        var card = MalolosUI.Card(items, "Reel_" + reel.reelId, MalolosUI.Cream, out var face);
        MalolosUI.PlaceC(card, 350, y + h * .5f, 690, h);
        Label(face, reel.title.ToUpperInvariant(), 345, 52, 630, 66, 40, MalolosUI.Ink);
        Label(face, string.IsNullOrEmpty(reel.era) ? "" : reel.era, 345, 108, 630, 36, 25, MalolosUI.SkyDark);
        Label(face, unlocked ? $"{Mathf.RoundToInt(reel.TotalDuration)} second story" : (string.IsNullOrEmpty(reel.unlockHint) ? "Keep exploring to unlock" : reel.unlockHint), 190, 190, 340, 40, 24, MalolosUI.Slate);
        var btn = MalolosUI.Chunky(face, "Watch", unlocked ? MalolosUI.Green : MalolosUI.Grey, unlocked ? MalolosUI.GreenDark : MalolosUI.GreyDark,
            out var bf, 6, 4, unlocked ? () => Watch(reel) : (System.Action)null, false);
        MalolosUI.PlaceC(btn, 545, 190, 250, 62);
        if (unlocked) MalolosUI.Stretch(MalolosUI.Img(btn, "TapArea", null, new Color(0, 0, 0, 0), true).rectTransform, -10f);
        var l = MalolosUI.Text(bf, unlocked ? "WATCH STORY" : "LOCKED", 30, TitleFont, Color.white);
        MalolosUI.Outlined(l, .22f, .5f); MalolosUI.PlaceC(l.rectTransform, 125, 31, 240, 52);
    }

    void Watch(HeritageReelDefinition reel)
    {
        if (active != null) return;
        active = HeritageReelPlayer.Play(reel, () => active = null);
    }

    static void Label(Transform parent, string text, float x, float y, float w, float h, float size, Color color)
    {
        var label = MalolosUI.Text(parent, text, size, TitleFont, color);
        MalolosUI.PlaceC(label.rectTransform, x, y, w, h);
        label.enableAutoSizing = true; label.fontSizeMin = size - 8; label.fontSizeMax = size;
    }
}
