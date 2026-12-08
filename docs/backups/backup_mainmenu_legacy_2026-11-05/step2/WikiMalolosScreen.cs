using TMPro;
using UnityEngine;

/// <summary>Home "WIKI MALOLOS" page. Placeholder until DON's museum blog entries (short text plus a
/// "read full article" link to a real source) are supplied; it replaces the old Album page.</summary>
public sealed class WikiMalolosScreen : MenuScreen
{
    protected override string Title => "WIKI MALOLOS";
    protected override string Subtitle => "Stories from our museum";

    protected override void BuildContent()
    {
        var card = MalolosUI.Card(Content, "ComingSoon", Color.white, out var face);
        MalolosUI.PlaceC(card, 350f, 260f, 640f, 340f);
        var head = MalolosUI.Text(face, "COMING SOON", 56, TitleFont, MalolosUI.SkyDark);
        MalolosUI.PlaceC(head.rectTransform, 320f, 90f, 580f, 80f);
        var body = Body(face, "Short stories about Malolos landmarks and history will be added here, each with a link to read the full article.",
            30, MalolosUI.Ink, TextAlignmentOptions.Center);
        MalolosUI.PlaceC(body.rectTransform, 320f, 220f, 560f, 160f);
    }
}
