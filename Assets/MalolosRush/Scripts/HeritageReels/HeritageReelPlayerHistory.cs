using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 9 Nov 2026: READ HISTORY on the reel's end card (it used to just close the reel). Shows a scrolling history card built
/// from the reel's own data: title and era, every captioned fact and trivia chip with its on-screen source, the end
/// caption, and the source links (tap to open in the browser). BACK returns to the end card.
/// </summary>
public sealed partial class HeritageReelPlayer
{
    RectTransform historyPanel;

    void ShowHistory(RectTransform design, float top, float bottom, float height)
    {
        if (historyPanel == null) historyPanel = BuildHistory(design, top, bottom, height);
        historyPanel.gameObject.SetActive(true);
        endPanel.gameObject.SetActive(false);
    }

    void HideHistory()
    {
        if (historyPanel != null) historyPanel.gameObject.SetActive(false);
        endPanel.gameObject.SetActive(true);
    }

    string HistoryText()
    {
        var sb = new StringBuilder();
        if (!string.IsNullOrEmpty(def.era)) sb.Append("<b>").Append(def.era).Append("</b>\n\n");
        string lastDate = null;
        foreach (var s in def.shots)
        {
            if (s == null) continue;
            if (!string.IsNullOrEmpty(s.dateCard) && s.dateCard != lastDate) { lastDate = s.dateCard; sb.Append("<color=#C0661A><b>").Append(s.dateCard).Append("</b></color>\n"); }
            if (!string.IsNullOrEmpty(s.caption))
            {
                string tag = s.stamp == HeritageReelDefinition.Shot.Stamp.Myth ? "<color=#C62828><b>MYTH?</b></color> "
                           : s.stamp == HeritageReelDefinition.Shot.Stamp.Fact ? "<color=#2E7D32><b>FACT</b></color> " : "";
                sb.Append("• ").Append(tag).Append(s.caption).Append('\n');
                if (!string.IsNullOrEmpty(s.cite)) sb.Append("<size=75%><i><color=#6B5E50>Source: ").Append(s.cite).Append("</color></i></size>\n");
                sb.Append('\n');
            }
            if (!string.IsNullOrEmpty(s.chip))
            {
                sb.Append("<color=#E07B00><b>DID YOU KNOW?</b></color> ").Append(s.chip).Append('\n');
                if (!string.IsNullOrEmpty(s.chipCite)) sb.Append("<size=75%><i><color=#6B5E50>Source: ").Append(s.chipCite).Append("</color></i></size>\n");
                sb.Append('\n');
            }
        }
        if (!string.IsNullOrEmpty(def.endCaption)) sb.Append("<b>").Append(def.endCaption).Append("</b>\n\n");
        if (!string.IsNullOrEmpty(def.sourceLine)) sb.Append("<size=80%>").Append(def.sourceLine).Append("</size>\n");
        return sb.ToString();
    }

    RectTransform BuildHistory(RectTransform design, float top, float bottom, float height)
    {
        var panel = MalolosUI.Rect(design, "History");
        MalolosUI.Stretch(panel);
        var shade = MalolosUI.Img(panel, "Shade", null, new Color(.06f, .09f, .18f, .9f), true);
        MalolosUI.Stretch(shade.rectTransform, -400f);

        float cardTop = top + 120f, cardBottom = height - bottom - 120f, cardH = cardBottom - cardTop;
        var card = MalolosUI.Card(panel, "HistoryCard", MalolosUI.Cream, out var face);
        MalolosUI.PlaceC(card, 380, cardTop + cardH * .5f, 700, cardH);

        var title = MalolosUI.Text(face, (def.title ?? "").ToUpperInvariant(), 40, MalolosUI.TitleFont, MalolosUI.Ink);
        MalolosUI.PlaceC(title.rectTransform, 350, 48, 640, 60);
        title.enableAutoSizing = true; title.fontSizeMin = 24; title.fontSizeMax = 40; title.alignment = TextAlignmentOptions.Center;

        // scrolling body
        int links = def.sourceUrls != null ? Mathf.Min(4, def.sourceUrls.Length) : 0;
        float linksH = links * 58f + (links > 0 ? 16f : 0f);
        var view = MalolosUI.Rect(face, "View");
        MalolosUI.PlaceC(view, 350, 90 + (cardH - 90 - 40 - linksH) * .5f, 640, cardH - 90 - 40 - linksH);
        view.gameObject.AddComponent<RectMask2D>();
        var viewImg = view.gameObject.AddComponent<Image>(); viewImg.color = new Color(0, 0, 0, 0);
        var content = MalolosUI.Rect(view, "Content");
        content.anchorMin = new Vector2(0, 1); content.anchorMax = new Vector2(1, 1); content.pivot = new Vector2(.5f, 1); content.anchoredPosition = Vector2.zero;
        var body = MalolosUI.Text(content, HistoryText(), 25, MalolosUI.BodyFont, MalolosUI.Ink);
        body.richText = true; body.textWrappingMode = TextWrappingModes.Normal; body.alignment = TextAlignmentOptions.TopLeft;
        var br = body.rectTransform; br.anchorMin = new Vector2(0, 1); br.anchorMax = new Vector2(1, 1); br.pivot = new Vector2(.5f, 1);
        br.offsetMin = new Vector2(8, 0); br.offsetMax = new Vector2(-8, 0);
        body.ForceMeshUpdate();
        float textH = body.GetPreferredValues(624, 0).y + 20f;
        br.sizeDelta = new Vector2(br.sizeDelta.x, textH);
        content.sizeDelta = new Vector2(0, textH);
        var scroll = view.gameObject.AddComponent<ScrollRect>();
        scroll.content = content; scroll.viewport = view; scroll.horizontal = false; scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Clamped; scroll.scrollSensitivity = 30f;

        // source links: each opens the page in the browser
        for (int i = 0; i < links; i++)
        {
            string url = def.sourceUrls[i];
            var b = MalolosUI.Chunky(face, "Source" + i, MalolosUI.Sky, MalolosUI.SkyDark, out var bf, 5, 3, () => Application.OpenURL(url), false);
            MalolosUI.PlaceC(b, 350, cardH - 40 - linksH + 8 + i * 58f + 25f, 620, 50);
            MalolosUI.Stretch(MalolosUI.Img(b, "TapArea", null, new Color(0, 0, 0, 0), true).rectTransform, -6f);
            string host = url; int k = host.IndexOf("://"); if (k >= 0) host = host.Substring(k + 3); int sl = host.IndexOf('/'); if (sl > 0) host = host.Substring(0, sl);
            var lt = Lbl(bf, "OPEN SOURCE: " + host.Replace("www.", ""), 310, 24, 600, 44, 22, true);
            lt.enableAutoSizing = true; lt.fontSizeMin = 14;
        }

        // back to the end card
        var back = MalolosUI.Chunky(panel, "HistoryBack", MalolosUI.Orange, MalolosUI.OrangeDark, out var backFace, 6, 4, HideHistory, false);
        MalolosUI.PlaceC(back, 380, cardBottom + 60f, 300, 70);
        MalolosUI.Stretch(MalolosUI.Img(back, "TapArea", null, new Color(0, 0, 0, 0), true).rectTransform, -10f);
        Lbl(backFace, "BACK", 150, 35, 280, 60, 34, true);
        return panel;
    }
}
