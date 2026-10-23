using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Heritage relic collection: progress bar, a grid of relic cards (found = full-colour sticker with a tick,
/// not found = dark silhouette with a "?"), and a story card for the selected relic. Relic cards are free -
/// collecting the relic on the road unlocks its story (adviser decision, 18 Oct 2026).
/// </summary>
public class RelicsScreen : MenuScreen
{
    public List<RelicDefinition> Relics = new();
    RelicDefinition selected;

    protected override string Title => "HERITAGE RELICS";
    protected override string Subtitle => "One hidden at every Malolos landmark";

    static bool Found(RelicDefinition r) => r != null && PlayerPrefs.GetInt(RelicManager.RELIC_SAVE_PREFIX + r.relicId, 0) == 1;

    /// <summary>"Barasoain Church Relic" -> "Barasoain Church".</summary>
    static string Landmark(RelicDefinition r)
    {
        if (!string.IsNullOrEmpty(r.landmark)) return r.landmark;
        string n = r.relicName ?? "";
        return n.EndsWith(" Relic") ? n.Substring(0, n.Length - 6) : n;
    }

    protected override void BuildContent()
    {
        selected = null;
        foreach (var r in Relics) if (Found(r)) { selected = r; break; }
        if (selected == null && Relics.Count > 0) selected = Relics[0];
        Rebuild();
    }

    void Rebuild()
    {
        ClearChildren(Content);
        int found = 0; foreach (var r in Relics) if (Found(r)) found++;
        var bar = MalolosUI.Progress(Content, "Progress", Relics.Count > 0 ? (float)found / Relics.Count : 0f,
                                     $"{found} / {Relics.Count} FOUND", MalolosUI.Orange).rectTransform.parent as RectTransform;
        MalolosUI.PlaceC(bar, 350f, 34f, 640f, 64f);
        MalolosUI.PlaceC(MalolosUI.Img(Content, "Bell", Art.relic, Color.white).rectTransform, 30f, 30f, 96f, 96f);

        float storyH = 300f;
        float gridH = ContentH - 100f - storyH - 30f;
        var items = ScrollArea(Content, 90f, Mathf.Max(220f, gridH));
        float cw = 160f, ch = 196f, gap = 20f;
        for (int i = 0; i < Relics.Count; i++)
        {
            var r = Relics[i];
            if (r == null) continue;
            RelicCard(items, r, (i % 4) * (cw + gap) + cw / 2f, 16f + (i / 4) * (ch + gap + 12f) + ch / 2f, cw, ch);
        }
        SetScrollHeight(items, 16f + ((Relics.Count + 3) / 4) * (ch + gap + 12f) + 10f);

        Story(ContentH - storyH / 2f - 6f, storyH);
    }

    void RelicCard(Transform parent, RelicDefinition r, float cx, float cy, float w, float h)
    {
        bool got = Found(r), sel = r == selected;
        var card = MalolosUI.Card(parent, "Relic_" + r.relicId, got ? Color.white : new Color(.8f, .83f, .9f), out var cf,
                                  () => { selected = r; Rebuild(); });
        MalolosUI.PlaceC(card, cx, cy, w, h);
        if (sel)
        {
            var ring = MalolosUI.Img(card, "Ring", MalolosUI.Rounded, MalolosUI.Yellow).rectTransform;
            MalolosUI.Stretch(ring, -10f); ring.SetSiblingIndex(1);
        }
        if (r.icon != null)
        {
            var ic = MalolosUI.Img(cf, "Icon", r.icon, got ? Color.white : new Color(.1f, .14f, .28f, .55f)).rectTransform;
            MalolosUI.PlaceC(ic, w / 2f, h / 2f - 18f, w * .82f, w * .82f);
        }
        var label = MalolosUI.Text(cf, got ? Short(Landmark(r)) : "???", 24, TitleFont, got ? MalolosUI.Ink : MalolosUI.GreyDark);
        MalolosUI.PlaceC(label.rectTransform, w / 2f, h - 24f, w - 10f, 30f);
        label.enableAutoSizing = true; label.fontSizeMin = 16; label.fontSizeMax = 24;
        var badge = MalolosUI.Img(card, "Badge", got ? Art.check : Art.help, Color.white).rectTransform;
        MalolosUI.PlaceC(badge, w - 16f, 14f, 54f, 54f);
    }

    static string Short(string s) => s.Replace("Malolos ", "").ToUpper();

    void Story(float cy, float h)
    {
        if (selected == null) return;
        bool got = Found(selected);
        var card = MalolosUI.Card(Content, "Story", MalolosUI.Ink, out var sf);
        MalolosUI.PlaceC(card, 350f, cy, 700f, h);
        var halftone = MalolosUI.Img(sf, "Dots", Art.halftone, new Color(1f, 1f, 1f, .06f)); halftone.type = Image.Type.Tiled; halftone.preserveAspect = false;
        MalolosUI.Stretch(halftone.rectTransform, 6f);

        var tile = MalolosUI.Chunky(sf, "Tile", got ? new Color(.95f, .9f, .78f) : new Color(.35f, .4f, .55f), got ? MalolosUI.YellowDark : MalolosUI.Slate, out var tf, 6f, 4f);
        MalolosUI.PlaceC(tile, 120f, h / 2f, 190f, 190f);
        if (selected.icon != null)
            MalolosUI.Stretch(MalolosUI.Img(tf, "Icon", selected.icon, got ? Color.white : new Color(.1f, .14f, .28f, .7f)).rectTransform, 10f);

        var tag = MalolosUI.Chunky(sf, "Tag", got ? MalolosUI.Yellow : MalolosUI.GreyDark, got ? MalolosUI.YellowDark : MalolosUI.Slate, out var gf, 4f, 3f);
        MalolosUI.PlaceC(tag, 340f, 44f, 180f, 38f);
        MalolosUI.Fill(MalolosUI.Outlined(MalolosUI.Text(gf, got ? "COLLECTED" : "NOT FOUND YET", 24, TitleFont, Color.white), .2f, 0f));

        var title = MalolosUI.Text(sf, got ? selected.relicName.ToUpper() : "UNDISCOVERED RELIC", 46, TitleFont, Color.white, TextAlignmentOptions.Left);
        MalolosUI.Outlined(title, .2f, 0f);
        MalolosUI.PlaceC(title.rectTransform, 470f, 100f, 420f, 54f);
        title.enableAutoSizing = true; title.fontSizeMin = 28; title.fontSizeMax = 46;

        var where = MalolosUI.Text(sf, "Landmark: " + Landmark(selected), 24, BodyFont, MalolosUI.Yellow, TextAlignmentOptions.Left);
        MalolosUI.PlaceC(where.rectTransform, 470f, 142f, 420f, 30f);

        string story = got
            ? (string.IsNullOrEmpty(selected.description) ? $"A keepsake from {Landmark(selected)}, one of the places that made Malolos the birthplace of the First Philippine Republic." : selected.description)
            : $"Keep running! This relic is hidden near {Landmark(selected)}. Grab it on the road to read its story.";
        var body = Body(sf, story, 27, new Color(.88f, .92f, 1f));
        MalolosUI.PlaceC(body.rectTransform, 470f, 222f, 420f, 120f);
    }
}
