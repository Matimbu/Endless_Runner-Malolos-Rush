using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Passport-style Album: one page per landmark. A passed quiz (or old 9/9) inks its stamp
/// and opens the three facts learned; locked pages show an empty stamp outline. Read-only.</summary>
public sealed class StampBookScreen : MenuScreen
{
    public int StartPage;
    protected override string Title => "STAMP BOOK";
    protected override string Subtitle => "Every landmark you discover gets a stamp.";
    int pageIndex;
    RectTransform page;
    RelicAlbumCatalog catalog;
    static Sprite circleSprite;
    static readonly Color Ink = new Color32(176, 38, 42, 255);
    static readonly Color Paper = new Color32(250, 243, 222, 255);
    static readonly Color Faded = new Color32(196, 184, 160, 255);

    protected override void BuildContent()
    {
        catalog = RelicAlbumCatalog.Load();
        pageIndex = Mathf.Clamp(StartPage, 0, Mathf.Max(0, Count - 1));
        Draw();
    }

    int Count => catalog != null && catalog.sets != null ? catalog.sets.Length : 0;

    void Draw()
    {
        if (page != null) { if (Application.isPlaying) Destroy(page.gameObject); else DestroyImmediate(page.gameObject); }
        page = MalolosUI.Rect(Content, "StampPage");
        MalolosUI.Stretch(page);
        if (Count == 0) { Label(page, "No landmarks yet.", 30, 350, 200, 600, 60, false, Color.white); return; }

        var set = catalog.sets[pageIndex];
        bool stamped = RelicAlbumProgress.IsUnlocked(set);
        float paperH = ContentH - 120;
        var paper = MalolosUI.Img(page, "Paper", MalolosUI.Rounded, Paper).rectTransform;
        MalolosUI.PlaceC(paper, 350, paperH * .5f, 690, paperH);

        int done = 0;
        foreach (var s in catalog.sets) if (RelicAlbumProgress.IsUnlocked(s)) done++;
        Label(paper, $"PAGE {pageIndex + 1} / {Count}   |   {done}/{Count} STAMPED", 20, 345, 34, 640, 30, false, Faded);
        Label(paper, set != null ? set.landmarkName.ToUpperInvariant() : "?", 40, 345, 82, 640, 56, true, MalolosUI.Ink);

        // The stamp: a slightly rotated ink ring with the landmark art inside.
        var stamp = MalolosUI.Rect(paper, "Stamp");
        MalolosUI.PlaceC(stamp, 345, 290, 320, 320);
        stamp.localRotation = Quaternion.Euler(0, 0, stamped ? -8 : 0);
        Circle(stamp, "Ring", 320, stamped ? Ink : Faded);
        Circle(stamp, "Inner", 296, Paper);
        Circle(stamp, "InnerRing", 268, stamped ? Ink : Faded);
        Circle(stamp, "Field", 252, Paper);
        if (stamped)
        {
            var art = set.albumGameRender != null ? set.albumGameRender : set.icon;
            if (art != null)
            {
                var img = MalolosUI.Img(stamp, "Art", art, Color.white);
                img.preserveAspect = true;
                MalolosUI.PlaceC(img.rectTransform, 160, 150, 170, 150);
            }
            Label(stamp, "DISCOVERED", 26, 160, 236, 200, 34, true, Ink);
        }
        else
        {
            Label(stamp, "?", 120, 160, 140, 200, 150, true, Faded);
            Label(stamp, "NOT YET STAMPED", 20, 160, 248, 220, 30, true, Faded);
        }

        string status = stamped
            ? (RelicAlbumProgress.HasPassedQuiz(set) ? "QUIZ PASSED  -  STAMP EARNED" : "STAMP EARNED (OLD 9/9 ALBUM)")
            : set != null && set.roadZoneIndex < 0 ? "COMING TO THE ROUTE SOON"
            : "Collect all 3 relics, then pass the quiz";
        Label(paper, status, 24, 345, 486, 640, 34, stamped, stamped ? MalolosUI.GreenDark : MalolosUI.GreyDark);

        Label(paper, "WHAT I LEARNED", 30, 345, 540, 640, 40, true, MalolosUI.SkyDark);
        float factTop = 570, factH = Mathf.Max(80, (paperH - factTop - 20) / RelicSetDefinition.PieceCount);
        for (int i = 0; i < RelicSetDefinition.PieceCount; i++)
        {
            var fact = set != null ? set.GetFact(i) : null;
            string relic = set != null && set.relicNames != null && i < set.relicNames.Length ? set.relicNames[i] : "";
            string text = stamped && fact != null && !string.IsNullOrEmpty(fact.text)
                ? (string.IsNullOrEmpty(relic) ? "" : "<b>" + relic + ":</b> ") + fact.text
                : "???  Find relic " + (i + 1) + " to learn this.";
            var line = MalolosUI.Img(paper, "Fact" + i, MalolosUI.Rounded, stamped ? new Color(1, 1, 1, .75f) : new Color(1, 1, 1, .35f)).rectTransform;
            MalolosUI.PlaceC(line, 345, factTop + factH * (i + .5f), 640, factH - 12);
            var body = MalolosUI.Text(line, text, 22, BodyFont, stamped ? MalolosUI.Ink : MalolosUI.GreyDark, TextAlignmentOptions.Left);
            body.richText = true; body.enableAutoSizing = true; body.fontSizeMin = 14; body.fontSizeMax = 22;
            body.textWrappingMode = TextWrappingModes.Normal;
            MalolosUI.Fill(body, 18, 18);
        }

        // Page turning
        float navY = ContentH - 52;
        PageButton("PrevPage", "<", 90, navY, pageIndex > 0, -1);
        PageButton("NextPage", ">", 610, navY, pageIndex < Count - 1, 1);
        float dotsW = Count * 30;
        for (int i = 0; i < Count; i++)
        {
            bool lit = RelicAlbumProgress.IsUnlocked(catalog.sets[i]);
            var dot = Circle(page, "Dot" + i, i == pageIndex ? 24 : 16, i == pageIndex ? MalolosUI.Yellow : lit ? Ink : new Color(1, 1, 1, .5f));
            MalolosUI.PlaceC(dot.rectTransform, 350 - dotsW * .5f + 15 + i * 30, navY, i == pageIndex ? 24 : 16, i == pageIndex ? 24 : 16);
        }
    }

    void PageButton(string name, string label, float x, float y, bool enabled, int step)
    {
        var button = CustomizeUI.Button(page, name, true, out var face, () => { pageIndex += step; Draw(); });
        MalolosUI.PlaceC(button, x, y, 110, 80);
        MalolosUI.Fill(MalolosUI.Text(face, label, 46, TitleFont, MalolosUI.Ink));
        button.GetComponent<Button>().interactable = enabled;
        if (!enabled) button.gameObject.SetActive(false);
    }

    Image Circle(RectTransform parent, string name, float size, Color color)
    {
        if (circleSprite == null)
        {
            var tex = new Texture2D(128, 128, TextureFormat.RGBA32, false) { name = "Stamp circle", hideFlags = HideFlags.DontSave, wrapMode = TextureWrapMode.Clamp };
            var px = new Color[128 * 128];
            for (int y = 0; y < 128; y++)
                for (int x = 0; x < 128; x++)
                    px[y * 128 + x] = new Color(1, 1, 1, Mathf.Clamp01(63.5f - new Vector2(x - 63.5f, y - 63.5f).magnitude));
            tex.SetPixels(px); tex.Apply();
            circleSprite = Sprite.Create(tex, new Rect(0, 0, 128, 128), new Vector2(.5f, .5f), 128);
            circleSprite.hideFlags = HideFlags.DontSave;
        }
        var img = MalolosUI.Img(parent, name, circleSprite, color);
        img.type = Image.Type.Simple; img.preserveAspect = false;
        MalolosUI.PlaceC(img.rectTransform, parent.rect.width > 0 ? parent.rect.width * .5f : size * .5f, parent.rect.height > 0 ? parent.rect.height * .5f : size * .5f, size, size);
        return img;
    }

    void Label(Transform parent, string text, float size, float x, float y, float w, float h, bool bold, Color color)
    {
        var t = MalolosUI.Text(parent, text, size, bold ? TitleFont : BodyFont, color, TextAlignmentOptions.Center);
        t.enableAutoSizing = true; t.fontSizeMin = size * .7f; t.fontSizeMax = size;
        t.textWrappingMode = TextWrappingModes.Normal;
        MalolosUI.PlaceC(t.rectTransform, x, y, w, h);
    }
}
