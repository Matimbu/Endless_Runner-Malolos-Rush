using TMPro;
using UnityEngine;

/// <summary>Optional local-life Easter eggs, independent of the educational completion checklist.</summary>
public sealed class BonusAlbumScreen : MenuScreen
{
    protected override string Title => "AROUND MALOLOS";
    protected override string Subtitle => "A little spotlight for the places along our run";
    protected override void BuildContent()
    {
        var items = ScrollArea(Content, 0, ContentH);
        var card = MalolosUI.Card(items, "RobinzonsBonusStop", MalolosUI.Cream, out var face);
        MalolosUI.PlaceC(card, 350, 520, 690, 1000);
        Label(face, "BONUS STOP", 345, 45, 620, 55, 35, MalolosUI.OrangeDark);
        Label(face, "ROBINZONS", 345, 114, 630, 80, 67, MalolosUI.Ink);
        var glow = MalolosUI.Img(face, "Spotlight", Art.glow, new Color(1,.8f,.2f,.45f));
        MalolosUI.PlaceC(glow.rectTransform, 345, 350, 630, 460);
        var image = MalolosUI.Img(face, "OurGameMall", Resources.Load<Sprite>("AlbumBonus_v01/Robinzons_GameArt"), Color.white);
        MalolosUI.PlaceC(image.rectTransform, 345, 350, 630, 394);
        Label(face, "FROM OUR GAME WORLD", 345, 584, 620, 44, 27, MalolosUI.SkyDark);
        Label(face, "Takbo muna. Gala later!", 345, 661, 620, 80, 42, MalolosUI.Ink);
        var copy = MalolosUI.Text(face, "A familiar stop along your run gets its own Album cameo.\n\nSpot the mall, enjoy the view, then keep the chase going!", 28, BodyFont, MalolosUI.Ink);
        MalolosUI.PlaceC(copy.rectTransform, 345, 810, 598, 205);
        copy.textWrappingMode = TextWrappingModes.Normal;
        Label(face, "JUST FOR FUN - OPTIONAL ALBUM EXTRA", 345, 955, 630, 48, 25, MalolosUI.Slate);
        SetScrollHeight(items, 1050);
    }
    static void Label(Transform parent, string text, float x, float y, float w, float h, float size, Color color)
    {
        var label = MalolosUI.Text(parent, text, size, TitleFont, color);
        MalolosUI.PlaceC(label.rectTransform, x, y, w, h);
        label.enableAutoSizing = true; label.fontSizeMin = size - 4; label.fontSizeMax = size;
    }
}
