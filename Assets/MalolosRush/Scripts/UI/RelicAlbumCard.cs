using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>A quiz-earned story, using the existing Takbo kit and real sourced photography.</summary>
public sealed class RelicAlbumCard : MonoBehaviour
{
    private Action onClosed;
    private bool closing;
    public bool IsUnlocked { get; private set; }
    public RelicSetDefinition Definition { get; private set; }
    public bool IsLegacyUnlock { get; private set; }

    public static RelicAlbumCard Open(Canvas canvas, RelicSetDefinition set, Action closed = null)
        => Create(canvas, set, RelicAlbumProgress.IsUnlocked(set),
            set != null && !RelicAlbumProgress.HasPassedQuiz(set) && RelicAlbumProgress.IsLegacyComplete(set.albumRelicId), closed);

#if UNITY_EDITOR
    // Visual state only: Editor previews never call the persistence helper.
    public static RelicAlbumCard Preview(Canvas canvas, RelicSetDefinition set, bool unlocked, bool legacy = false)
        => Create(canvas, set, unlocked, legacy, null);
#endif

    private static RelicAlbumCard Create(Canvas canvas, RelicSetDefinition set, bool unlocked, bool legacy, Action closed)
    {
        if (canvas == null || set == null) return null;
        var root = new GameObject("RelicAlbumCard", typeof(RectTransform), typeof(Image));
        root.transform.SetParent(canvas.rootCanvas.transform, false);
        MalolosUI.Stretch((RectTransform)root.transform);
        root.GetComponent<Image>().color = MalolosUI.Ink;
        root.GetComponent<Image>().raycastTarget = true;
        root.transform.SetAsLastSibling();
        var screen = root.AddComponent<RelicAlbumCard>();
        screen.Definition = set;
        screen.IsUnlocked = unlocked;
        screen.IsLegacyUnlock = unlocked && legacy;
        screen.onClosed = closed;
        screen.Build();
        return screen;
    }

    public void Close()
    {
        if (closing) return;
        closing = true;
        onClosed?.Invoke();
        if (Application.isPlaying) Destroy(gameObject); else DestroyImmediate(gameObject);
    }

    private HeritageReelPlayer activeReel;

    private void Update() { if (activeReel == null && Input.GetKeyDown(KeyCode.Escape)) Close(); }

    // Heritage Reel: shown only when this set has a playable reel; watching changes no save, currency or run state.
    private void WatchStory()
    {
        if (activeReel != null) return;
        var reel = HeritageReelLibrary.ForSet(Definition.setId);
        if (reel != null) activeReel = HeritageReelPlayer.PlayWithLoading(reel, () => activeReel = null);
    }

    private void Build()
    {
        var design = MalolosUI.DesignRoot((RectTransform)transform, "AlbumStory", out float height);
        float top = Screen.height > 0 ? (Screen.height - Screen.safeArea.yMax) / Screen.height * height : 0;
        float bottom = Screen.height > 0 ? Screen.safeArea.yMin / Screen.height * height : 0;
        MenuNavigation.Back(design, top, Close);
        bool hasReel = IsUnlocked && HeritageReelLibrary.ForSet(Definition.setId) != null;
        Label(design, "MALOLOS ALBUM", hasReel ? 320 : 425, top + 59, hasReel ? 400 : 540, 62, 49, MalolosUI.TitleFont, Color.white, true);
        if (hasReel)
        {
            var watch = MalolosUI.Chunky(design, "WatchStory", MalolosUI.Green, MalolosUI.GreenDark, out var wf, 6, 4, WatchStory, false);
            MalolosUI.PlaceC(watch, 620, top + 56, 210, 64);
            MalolosUI.Stretch(MalolosUI.Img(watch, "TapArea", null, new Color(0, 0, 0, 0), true).rectTransform, -10f);
            Label(wf, "WATCH STORY", 105, 32, 200, 54, 28, MalolosUI.TitleFont, Color.white, true);
        }

        // One scaled sheet keeps the paired images and complete story together on short phones.
        var sheet = MalolosUI.Card(design, "StorySheet", MalolosUI.Cream, out var paper);
        float scale = Mathf.Clamp((height - top - bottom - 175) / 1060, .3f, 1f);
        MalolosUI.PlaceC(sheet, 380, top + 128 + 530 * scale, 690, 1060);
        sheet.localScale = Vector3.one * scale;
        Label(paper, Definition.landmarkName.ToUpperInvariant(), 345, 58, 630, 65, 51, MalolosUI.TitleFont, MalolosUI.Ink);
        Label(paper, IsUnlocked ? IsLegacyUnlock ? "STORY UNLOCKED  -  OLD ALBUM 9/9" : "STORY UNLOCKED  -  3/3" : (QuizSettings.Enabled ? "COLLECT 3 PIECES + PASS THE QUIZ" : "COLLECT ALL 3 PIECES"), 345, 115, 620, 42,
            29, MalolosUI.TitleFont, IsUnlocked ? MalolosUI.GreenDark : MalolosUI.SkyDark);

        Photo(paper, "GameModel", Definition.albumGameRender != null ? Definition.albumGameRender : Definition.icon,
            180, "IN OUR GAME", true);
        Photo(paper, "RealPhoto", IsUnlocked ? Definition.albumRealPhoto : null, 510,
            Definition.albumRealPhoto != null ? "REAL MALOLOS" : "PHOTO PENDING", IsUnlocked);

        if (!IsUnlocked)
        {
            Label(paper, "A STORY WAITING FOR YOU", 345, 515, 620, 70, 43, MalolosUI.TitleFont, MalolosUI.SkyDark);
            Label(paper, (QuizSettings.Enabled ? "Collect all 3 pieces in one run, then pass the quiz.\nUnlock the real photo and story for your Album." : "Collect all 3 pieces in one run.\nUnlock the real photo and story for your Album."),
                345, 655, 590, 230, 30, MalolosUI.BodyFont, MalolosUI.Ink);
            Label(paper, "Relic pieces reset when you start a new run.", 345, 860, 590, 85, 28, MalolosUI.BodyFont, MalolosUI.Slate);
            return;
        }

        Label(paper, Definition.albumReviewStatus == RelicSetDefinition.ReviewStatus.Verify
            ? "VERIFY - HISTORY FOR TEAM REVIEW" : "A MOMENT IN HISTORY", 345, 493, 620, 46, 29,
            MalolosUI.TitleFont, MalolosUI.OrangeDark);
        Label(paper, Definition.albumHistory, 345, 601, 594, 178, 28, MalolosUI.BodyFont, MalolosUI.Ink);
        var fact = MalolosUI.Card(paper, "FunFact", MalolosUI.YellowLight, out var factFace);
        MalolosUI.PlaceC(fact, 345, 783, 614, 172);
        Label(factFace, "DID YOU KNOW?", 307, 32, 560, 38, 31, MalolosUI.TitleFont, MalolosUI.Ink);
        Label(factFace, Definition.albumFunFact, 307, 105, 558, 90, 27, MalolosUI.BodyFont, MalolosUI.Ink);
        Label(paper, Definition.albumPhotoCredit, 345, 912, 602, 58, 21, MalolosUI.BodyFont, MalolosUI.Slate);
        Link(paper, "HistorySource", "HISTORY SOURCE", 179, Definition.albumHistorySourceUrl);
        Link(paper, "PhotoSource", "PHOTO SOURCE", 511, Definition.albumPhotoSourceUrl);
    }

    private static void Photo(Transform parent, string name, Sprite sprite, float x, string caption, bool revealed)
    {
        var border = MalolosUI.Card(parent, name, Color.white, out var face);
        MalolosUI.PlaceC(border, x, 304, 306, 302);
        var image = MalolosUI.Img(face, "Image", sprite, Color.white);
        MalolosUI.PlaceC(image.rectTransform, 153, 128, 282, 234);
        image.enabled = sprite != null;
        if (revealed && sprite == null) Label(face, "SOURCE PHOTO\nCOMING LATER", 153, 129, 270, 180, 30, MalolosUI.TitleFont, MalolosUI.GreyDark);
        if (!revealed) Label(face, "?", 153, 129, 270, 220, 155, MalolosUI.TitleFont, MalolosUI.SkyDark);
        Label(face, caption, 153, 270, 286, 40, 28, MalolosUI.TitleFont, MalolosUI.Ink);
    }

    private static void Link(Transform parent, string name, string caption, float x, string url)
    {
        var button = MalolosUI.Chunky(parent, name, MalolosUI.Sky, MalolosUI.SkyDark, out var face, 6, 4,
            () => { if (Uri.TryCreate(url, UriKind.Absolute, out var uri) && uri.Scheme == "https") Application.OpenURL(url); }, false);
        MalolosUI.PlaceC(button, x, 1000, 292, 70);
        MalolosUI.Stretch(MalolosUI.Img(button,"TapArea",null,new Color(0,0,0,0),true).rectTransform,-9f);
        Label(face, caption, 146, 35, 278, 60, 29, MalolosUI.TitleFont, Color.white, true);
    }

    private static TMP_Text Label(Transform parent, string text, float x, float y, float width, float height,
        float size, TMP_FontAsset font, Color color, bool outline = false)
    {
        var t = MalolosUI.Text(parent, text, size, font, color);
        MalolosUI.PlaceC(t.rectTransform, x, y, width, height);
        t.enableAutoSizing = true;
        t.fontSizeMin = size - 3;
        t.fontSizeMax = size;
        t.textWrappingMode = TextWrappingModes.Normal;
        if (outline) MalolosUI.Outlined(t, .23f, .7f);
        return t;
    }
}


