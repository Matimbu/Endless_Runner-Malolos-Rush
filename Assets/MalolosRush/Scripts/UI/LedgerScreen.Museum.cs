using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>Museum attendance and stamp views. Unlocks use the museum catalog, never a second save.</summary>
public sealed partial class LedgerScreen
{
    static readonly Color PassPaper = new Color32(240, 245, 218, 255);
    static readonly Color PassInk = new Color32(38, 48, 61, 255);
    static readonly Color StampInk = new Color32(73, 77, 192, 255);
    static readonly Color PassTeal = new Color32(78, 140, 155, 255);
    static readonly Color PassRule = new Color32(182, 194, 173, 255);
    static Sprite stampDisc, stampRing, stampDashed;
    RectTransform museumPage;
    int ledgerTab;
    readonly List<HeritageMuseumCatalog.Entry> museumEntries = new List<HeritageMuseumCatalog.Entry>();
    HeritageMuseumCatalog.Entry selectedStamp;
    int openStamps, readyStamps;

    void BuildMuseumLedger()
    {
        if (museumPage != null) { museumPage.gameObject.SetActive(false); if (Application.isPlaying) Destroy(museumPage.gameObject); else DestroyImmediate(museumPage.gameObject); }
        museumPage = MalolosUI.Rect(Content, "MuseumLedger");
        MalolosUI.Stretch(museumPage);
        string[] names = { "ATTENDANCE", "STAMP CARD", "RUN RECORDS" };
        for (int i = 0; i < names.Length; i++)
        {
            int tab = i;
            var b = MalolosUI.Chunky(museumPage, "LedgerTab" + i, i == ledgerTab ? PassPaper : MalolosUI.SkyDark,
                MalolosUI.Ink, out var f, 4, 3, () => { ledgerTab = tab; BuildMuseumLedger(); }, false);
            MalolosUI.PlaceC(b, 117 + i * 233, 32, 222, 58);
            PassText(f, names[i], 25, 111, 29, 208, 42, i == ledgerTab ? PassInk : Color.white);
        }
        if (ledgerTab == 2) { BuildRecords(museumPage, 80, ContentH - 80); return; }
        museumEntries.Clear(); openStamps = readyStamps = 0;
        var catalog = HeritageMuseumCatalog.Load();
        HeritageMuseumCatalog.Entry next = null;
        if (catalog != null && catalog.entries != null) foreach (var e in catalog.entries)
        {
            if (e == null) continue;
            museumEntries.Add(e);
            if (e.IsUnlocked) openStamps++;
            else if (e.CanBuy)
            {
                if (RelicWallet.Balance >= e.RelicCost) readyStamps++;
                if (next == null || e.RelicCost < next.RelicCost) next = e;
            }
        }
        if (selectedStamp == null) selectedStamp = next ?? (museumEntries.Count > 0 ? museumEntries[0] : null);
        float paperH = ContentH - 96;
        var shadow = MalolosUI.Img(museumPage, "PaperShadow", MalolosUI.Rounded, PassInk).rectTransform;
        MalolosUI.PlaceC(shadow, 350, 90 + paperH / 2 + 9, 698, paperH);
        var rim = MalolosUI.Img(museumPage, "PaperOutline", MalolosUI.Rounded, PassInk).rectTransform;
        MalolosUI.PlaceC(rim, 350, 90 + paperH / 2, 698, paperH);
        var paper = MalolosUI.Img(rim, "StudentPass", MalolosUI.Rounded, PassPaper).rectTransform;
        MalolosUI.Stretch(paper, 5);
        for (float y = 70; y < paperH - 20; y += 49) Rule(paper, 344, y, 666, new Color(.58f, .7f, .55f, .1f));
        if (ledgerTab == 0) DrawAttendance(paper, paperH, next);
        else DrawStampCard(paper, paperH);
    }

    void DrawAttendance(RectTransform paper, float h, HeritageMuseumCatalog.Entry next)
    {
        PassText(paper, "MUSEUM ATTENDANCE PASS", 40, 280, 46, 506, 56, PassInk, true);
        PassText(paper, "STUDENT MUSEUM PASS  /  SEASON 1", 20, 285, 85, 516, 32, PassTeal, true);
        var seal = MalolosUI.Rect(paper, "MuseumSeal");
        MalolosUI.PlaceC(seal, 610, 90, 112, 112); seal.localRotation = Quaternion.Euler(0, 0, 12);
        Disc(seal, 56, 56, 110, StampInk, true); Disc(seal, 56, 56, 94, StampInk, true);
        PassText(seal, "MALOLOS\nMUSEUM\n2026", 20, 56, 56, 84, 76, StampInk);
        string player = ScoreDatabase.CleanName(ScoreDatabase.LastName).ToUpperInvariant();
        InfoLine(paper, "NAME", player, 150);
        InfoLine(paper, "PASS", "HERITAGE EXPLORER", 190);
        InfoLine(paper, "PROGRAM", "Malolos Rush / Museum", 230);
        Summary(paper, 318, next == null ? (openStamps == museumEntries.Count ? "COMPLETE" : "KEEP EXPLORING") : next.displayName);
        var header = MalolosUI.Img(paper, "TableHeader", MalolosUI.Rounded, new Color32(177, 216, 222, 255)).rectTransform;
        MalolosUI.PlaceC(header, 344, 417, 634, 54);
        PassText(header, "EXHIBIT", 24, 165, 27, 308, 38, PassInk);
        PassText(header, "WING", 24, 380, 27, 105, 38, PassInk);
        PassText(header, "CURATOR'S STAMP", 23, 530, 27, 198, 38, PassInk);
        float listH = Mathf.Max(150, h - 520);
        var items = PassScroll(paper, "AttendanceRows", 27, 444, 634, listH, out var scroll);
        for (int i = 0; i < museumEntries.Count; i++)
        {
            var e = museumEntries[i]; bool open = e.IsUnlocked, ready = e.CanBuy && RelicWallet.Balance >= e.RelicCost;
            var row = MalolosUI.Img(items, "Exhibit_" + e.id, null, ready ? new Color32(255, 245, 203, 255) : new Color(1, 1, 1, i % 2 == 0 ? .8f : .5f), true);
            MalolosUI.PlaceC(row.rectTransform, 317, i * 74 + 37, 634, 74);
            MalolosUI.Clickable(row, () => OpenMuseumEntry(e));
            PassText(row.transform, e.displayName, 25, 166, 37, 305, 62, PassInk, true, false);
            PassText(row.transform, Wing(e), 22, 380, 37, 108, 50, PassTeal);
            var state = MalolosUI.Img(row.transform, "State", MalolosUI.Rounded,
                open ? new Color(.9f, .93f, 1) : ready ? MalolosUI.Green : PassPaper).rectTransform;
            MalolosUI.PlaceC(state, 530, 37, 178, 52);
            if (open)
            {
                state.localRotation = Quaternion.Euler(0, 0, 7);
                var icon = MalolosUI.Img(state, "StampIcon", MuseumStampArt.For(e), Color.white);
                MalolosUI.PlaceC(icon.rectTransform, 27, 26, 40, 40);
                PassText(state, "OPEN", 26, 112, 26, 100, 40, StampInk);
            }
            else PassText(state, ready ? "UNLOCK  " + e.RelicCost : e.CanBuy ? e.RelicCost + " RELICS" : "LOCKED", 25, 89, 26, 166, 40, ready ? PassInk : MalolosUI.GreyDark);
            Rule(row.transform, 317, 73, 634, PassRule);
            Line(row.transform, 324, 37, 1, 74, PassRule); Line(row.transform, 434, 37, 1, 74, PassRule);
        }
        items.sizeDelta = new Vector2(634, museumEntries.Count * 74);
        scroll.vertical = items.sizeDelta.y > listH;
        Rule(paper, 344, h - 59, 634, PassRule);
        PassText(paper, museumEntries.Count + " EXHIBITS  /  TAP TO VISIT", 22, 260, h - 31, 465, 34, PassTeal, true);
        PassText(paper, "SCROLL", 23, 606, h - 31, 110, 34, PassInk);
    }

    void DrawStampCard(RectTransform paper, float h)
    {
        PassText(paper, "MUSEUM STAMP CARD", 42, 280, 47, 506, 58, PassInk, true);
        PassText(paper, ScoreDatabase.CleanName(ScoreDatabase.LastName).ToUpperInvariant() + " / HERITAGE EXPLORER", 21, 285, 89, 516, 34, PassTeal, true);
        Disc(paper, 609, 88, 112, PassInk, true);
        var progress = Disc(paper, 609, 88, 94, MalolosUI.Green);
        progress.type = UnityEngine.UI.Image.Type.Filled; progress.fillMethod = UnityEngine.UI.Image.FillMethod.Radial360;
        progress.fillAmount = museumEntries.Count > 0 ? (float)openStamps / museumEntries.Count : 0;
        Disc(paper, 609, 88, 77, PassPaper);
        PassText(paper, openStamps + "\n/ " + museumEntries.Count, 26, 609, 88, 73, 77, PassInk);
        Summary(paper, 209, null);
        float gridTop = 290, footerTop = h - 166, gridH = Mathf.Max(180, footerTop - gridTop - 48);
        var grid = PassScroll(paper, "StampGrid", 26, gridTop, 636, gridH, out var scroll);
        const float step = 126, rowH = 122;
        for (int i = 0; i < museumEntries.Count; i++)
        {
            var e = museumEntries[i]; bool open = e.IsUnlocked, ready = e.CanBuy && RelicWallet.Balance >= e.RelicCost;
            float x = 65 + i % 5 * step, y = 58 + i / 5 * rowH;
            var hit = MalolosUI.Img(grid, "Stamp_" + e.id, stampDisc, new Color(1, 1, 1, 0), true);
            MalolosUI.PlaceC(hit.rectTransform, x, y, 112, 112);
            MalolosUI.Clickable(hit, () => { selectedStamp = e; BuildMuseumLedger(); });
            Disc(hit.rectTransform, 56, 56, 108, open ? Color.white : ready ? new Color32(255, 223, 128, 255) : PassPaper);
            Disc(hit.rectTransform, 56, 56, 106, open ? StampInk : ready ? MalolosUI.YellowDark : PassRule, true, !open && !ready);
            if (open || ready)
            {
                Disc(hit.rectTransform, 56, 56, 88, open ? StampInk : PassInk, true);
                var icon = MalolosUI.Img(hit.transform, "ExhibitIcon", MuseumStampArt.For(e), Color.white);
                MalolosUI.PlaceC(icon.rectTransform, 56, 54, 76, 76);
                if (open)
                {
                    Disc(hit.rectTransform, 91, 92, 34, MalolosUI.GreenDark);
                    var check = MalolosUI.Img(hit.transform, "Collected", Art.check, Color.white);
                    MalolosUI.PlaceC(check.rectTransform, 91, 92, 25, 25);
                }
                else PassText(hit.transform, e.RelicCost.ToString(), 22, 56, 98, 62, 28, PassInk);
            }
            else PassText(hit.transform, (i + 1).ToString(), 32, 56, 56, 70, 55, new Color32(153, 164, 151, 255));
            if (selectedStamp == e) Disc(hit.rectTransform, 56, 56, 115, MalolosUI.YellowDark, true);
        }
        grid.sizeDelta = new Vector2(636, Mathf.Ceil(museumEntries.Count / 5f) * rowH);
        scroll.vertical = grid.sizeDelta.y > gridH;
        PassText(paper, "OPEN " + openStamps + "     READY " + readyStamps + "     LOCKED " + (museumEntries.Count - openStamps - readyStamps) + (scroll.vertical ? "   /   SCROLL" : ""), 22, 344, footerTop - 23, 630, 35, PassTeal);
        Rule(paper, 344, footerTop, 634, PassRule);
        var selected = selectedStamp;
        if (selected == null) { PassText(paper, "No exhibits yet", 28, 344, footerTop + 70, 600, 90, PassInk); return; }
        var preview = MalolosUI.Img(paper, "SelectedIcon", MuseumStampArt.For(selected), Color.white);
        MalolosUI.PlaceC(preview.rectTransform, 79, footerTop + 78, 91, 91);
        PassText(paper, selected.IsUnlocked ? "COLLECTED STAMP" : "NEXT STAMP", 21, 330, footerTop + 29, 370, 32, MalolosUI.GreenDark, true);
        PassText(paper, selected.displayName, 32, 330, footerTop + 69, 370, 52, PassInk, true);
        string detail = selected.IsUnlocked ? "Open in the Museum" : selected.CanBuy ? selected.RelicCost + " needed / you have " + RelicWallet.Balance : selected.Requirement;
        PassText(paper, detail, 21, 330, footerTop + 115, 370, 54, PassTeal, true, false);
        var button = MalolosUI.Chunky(paper, "VisitStamp", MalolosUI.Green, MalolosUI.GreenDark, out var face, 5, 4, () => OpenMuseumEntry(selected), false);
        MalolosUI.PlaceC(button, 584, footerTop + 78, 157, 74);
        PassText(face, selected.IsUnlocked ? "VIEW" : selected.CanBuy ? "UNLOCK" : "DETAILS", 30, 78, 37, 145, 52, Color.white);
    }

    void OpenMuseumEntry(HeritageMuseumCatalog.Entry e)
    {
        Open<HeritageReelsScreen>(GetComponentInParent<Canvas>(), s => s.StartSelected = e.id, BuildMuseumLedger);
    }

    void Summary(RectTransform paper, float y, string next)
    {
        int cells = next == null ? 2 : 3;
        float w = 634f / cells;
        var rim = MalolosUI.Img(paper, "SummaryRim", MalolosUI.Rounded, PassInk).rectTransform;
        MalolosUI.PlaceC(rim, 344, y, 634, 126);
        var face = MalolosUI.Img(rim, "SummaryPaper", MalolosUI.Rounded, new Color32(253, 254, 247, 255)).rectTransform;
        MalolosUI.Stretch(face, 4);
        var bar = MalolosUI.Img(face, "Labels", MalolosUI.Rounded, new Color32(177, 216, 222, 255)).rectTransform;
        MalolosUI.PlaceC(bar, 313, 24, 626, 48);
        string[] labels = { "RELIC BALANCE", "STAMPS COLLECTED", "NEXT" };
        string[] values = { RelicWallet.Balance.ToString("N0"), openStamps + " / " + museumEntries.Count, next };
        for (int i = 0; i < cells; i++)
        {
            PassText(face, labels[i], 23, w * (i + .5f) - 4, 23, w - 12, 36, PassInk);
            PassText(face, values[i], i == 2 ? 28 : 42, w * (i + .5f) - 4, 84, w - 14, 60, PassInk);
            if (i > 0) Line(face, w * i - 4, 61, 2, 118, PassRule);
        }
    }

    void InfoLine(Transform p, string label, string value, float y)
    {
        PassText(p, label, 23, 85, y, 116, 34, MalolosUI.GreyDark, true);
        PassText(p, value, 26, 399, y, 510, 36, PassInk, true);
        Rule(p, 405, y + 20, 506, PassRule);
    }

    static string Wing(HeritageMuseumCatalog.Entry e) => e.category == HeritageMuseumCatalog.Category.Landmarks ? "PLACE" : e.category == HeritageMuseumCatalog.Category.Outfits ? "OUTFIT" : e.id == "ensaymada" || e.id == "inipit" ? "FOOD" : "CULTURE";

    static TMP_Text PassText(Transform p, string value, float size, float x, float y, float w, float h, Color color, bool left = false, bool title = true)
    {
        var t = MalolosUI.Text(p, value, size, title ? TitleFont : BodyFont, color, left ? TextAlignmentOptions.MidlineLeft : TextAlignmentOptions.Center);
        t.enableAutoSizing = true; t.fontSizeMin = size * .65f; t.fontSizeMax = size;
        t.textWrappingMode = TextWrappingModes.Normal;
        MalolosUI.PlaceC(t.rectTransform, x, y, w, h); return t;
    }
    static void Rule(Transform p, float x, float y, float w, Color color) => Line(p, x, y, w, 2, color);
    static void Line(Transform p, float x, float y, float w, float h, Color color) => MalolosUI.PlaceC(MalolosUI.Img(p, "Rule", null, color).rectTransform, x, y, w, h);

    static RectTransform PassScroll(Transform p, string name, float x, float y, float w, float h, out UnityEngine.UI.ScrollRect scroll)
    {
        var view = MalolosUI.Img(p, name, null, new Color(1, 1, 1, 0), true).rectTransform;
        MalolosUI.PlaceC(view, x + w / 2, y + h / 2, w, h);
        view.gameObject.AddComponent<UnityEngine.UI.RectMask2D>();
        var items = MalolosUI.Rect(view, "Content");
        items.anchorMin = items.anchorMax = items.pivot = new Vector2(0, 1);
        items.anchoredPosition = Vector2.zero; items.sizeDelta = new Vector2(w, h);
        scroll = view.gameObject.AddComponent<UnityEngine.UI.ScrollRect>();
        scroll.viewport = view; scroll.content = items; scroll.horizontal = false;
        scroll.movementType = UnityEngine.UI.ScrollRect.MovementType.Clamped; scroll.scrollSensitivity = 40;
        return items;
    }

    static UnityEngine.UI.Image Disc(RectTransform p, float x, float y, float size, Color color, bool ring = false, bool dashed = false)
    {
        if (stampDisc == null)
        {
            stampDisc = StampShape(0); stampRing = StampShape(1); stampDashed = StampShape(2);
        }
        var img = MalolosUI.Img(p, ring ? "StampRing" : "StampField", dashed ? stampDashed : ring ? stampRing : stampDisc, color);
        MalolosUI.PlaceC(img.rectTransform, x, y, size, size); return img;
    }
    static Sprite StampShape(int style)
    {
        const int n = 192;
        var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp };
        var colors = new Color32[n * n];
        for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
        {
            float dx = x - 95.5f, dy = y - 95.5f, d = Mathf.Sqrt(dx * dx + dy * dy);
            float a = Mathf.Clamp01(95 - d);
            if (style > 0) a *= Mathf.Clamp01(d - 88);
            if (style == 2 && Mathf.Repeat(Mathf.Atan2(dy, dx) * 18 / Mathf.PI, 2) > 1.15f) a = 0;
            colors[y * n + x] = new Color(1, 1, 1, a);
        }
        t.SetPixels32(colors); t.Apply(false, true);
        return Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(.5f, .5f), n);
    }
}
