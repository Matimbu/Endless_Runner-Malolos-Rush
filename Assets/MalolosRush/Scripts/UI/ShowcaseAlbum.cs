using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 15 Nov 2026 (DON: the landmark showcase is photography, not a reel; "after the showcase there's a button, then show the polaroids";
/// "we need to be interactive for the photos"). After a showcase, <see cref="Offer"/> shows a small PHOTOS button for a few seconds. Tapping it
/// freezes the run (GameManager overlay pause) and opens a polaroid album of that landmark: six pinned photos that FLIP on tap to show their own
/// fact and source on the back; a magnifier on each photo opens it large. CONTINUE resumes the run with the usual 3-2-1 countdown.
/// (The quick quiz that plays INSIDE the showcase is ShowcaseQuiz.) Built in code, in the shared 760-wide menu design units.
/// </summary>
public class ShowcaseAlbum : MonoBehaviour
{
    static ShowcaseAlbum instance;
    Canvas canvas; RectTransform root;
    GameObject button; float buttonUntil;
    ShowcasePhotoLibrary.Set set; bool albumOpen, pausedByAlbum;
    GameObject lightbox; TMP_Text progressText; bool[] flipped; int flippedCount;
    float designHeight = 1350f;

    static readonly Color Cream = new Color32(250, 244, 230, 255), Gold = new Color32(244, 196, 80, 255), Navy = new Color32(14, 22, 34, 255);
    static readonly Color Ink = new Color32(40, 40, 40, 255), Brown = new Color32(150, 100, 20, 255);

    public static bool IsOpen => instance != null && instance.albumOpen;
    /// <summary>Test only: when set before the first Offer / quiz, screens draw through this camera (into a render texture) instead of the screen.</summary>
    public static Camera DebugCamera;

    /// <summary>Shows the PHOTOS button for this landmark (nothing happens when it has no photo set yet).</summary>
    public static void Offer(string landmark)
    {
        if (!ShowcasePhotoLibrary.TryGet(landmark, out var s)) return;
        Ensure().ShowButton(s);
    }

    public static void HideAll() { if (instance != null) instance.CloseAll(false); }

    static ShowcaseAlbum Ensure()
    {
        if (instance != null) return instance;
        var go = new GameObject("ShowcaseAlbum");
        instance = go.AddComponent<ShowcaseAlbum>();
        instance.canvas = ShowcaseQuiz.MakeCanvas(go);
        return instance;
    }

    void OnDestroy() { if (instance == this) instance = null; }

    void Update()
    {
        if (button != null)
        {
            var gm = GameManager.Instance;
            bool over = gm != null && gm.IsGameOver;
            var showcase = LandmarkShowcaseManager.Instance;
            if (over || Time.unscaledTime > buttonUntil || (showcase != null && showcase.IsShowcasing)) { Destroy(button); button = null; }
            else button.transform.localScale = Vector3.one * (1f + .05f * Mathf.Sin(Time.unscaledTime * 5f));   // a gentle pulse so it is noticed
        }
        if (albumOpen && GameManager.Instance != null && GameManager.Instance.IsGameOver) CloseAll(false);
    }

    // ------------------------------------------------------------ the button
    void ShowButton(ShowcasePhotoLibrary.Set s)
    {
        if (albumOpen) return;
        set = s;
        if (button != null) Destroy(button);
        root = root != null ? root : MakeRoot();
        var rt = MalolosUI.Rect(root, "PhotosButton");
        button = rt.gameObject;
        MalolosUI.PlaceC(rt, 760f - 118f, 560f, 210f, 92f);
        var face = MalolosUI.Img(rt, "Face", MalolosUI.Rounded, Cream, true); MalolosUI.Stretch(face.rectTransform);
        var edge = MalolosUI.Img(rt, "Edge", MalolosUI.Rounded, Gold); MalolosUI.Stretch(edge.rectTransform, -4f); edge.transform.SetAsFirstSibling();
        var ico = MalolosUI.Img(rt, "Icon", null, Color.white); MalolosUI.PlaceC(ico.rectTransform, 42f, 46f, 46f, 52f); ico.rectTransform.localEulerAngles = new Vector3(0, 0, 8f);
        var inner = MalolosUI.Img(ico.transform, "Photo", null, new Color32(90, 140, 190, 255)); MalolosUI.PlaceC(inner.rectTransform, 23f, 21f, 38f, 32f);
        var label = MalolosUI.Text(rt, "PHOTOS", 34, MalolosUI.TitleFont, Ink); MalolosUI.PlaceC(label.rectTransform, 140f, 46f, 130f, 50f);
        MalolosUI.Clickable(face, OpenAlbum);
        buttonUntil = Time.unscaledTime + 8f;
    }

    RectTransform MakeRoot()
    {
        float h;
        var design = MalolosUI.DesignRoot(canvas.transform as RectTransform, "Design", out h, 1340f);
        designHeight = h;
        return design;
    }

    // ------------------------------------------------------------ the album
    void OpenAlbum()
    {
        if (albumOpen || set == null) return;
        var gm = GameManager.Instance;
        pausedByAlbum = gm != null && gm.BeginOverlayPause();
        if (!pausedByAlbum && gm != null && !gm.IsPaused) return;   // game over or similar: do not open
        albumOpen = true;
        if (button != null) { Destroy(button); button = null; }
        flipped = new bool[set.photos.Length]; flippedCount = 0;

        var page = MalolosUI.Rect(root, "Album"); MalolosUI.Stretch(page);
        float bleed = MalolosUI.Bleed(root);
        var dim = MalolosUI.Img(page, "Dim", null, new Color(Navy.r, Navy.g, Navy.b, .97f), true);
        MalolosUI.PlaceC(dim.rectTransform, 380f, designHeight * .5f, 760f + bleed * 2f + 40f, designHeight + 400f);

        var title = MalolosUI.Text(page, set.landmark.ToUpperInvariant(), 46, MalolosUI.TitleFont, Cream); MalolosUI.PlaceC(title.rectTransform, 380f, 52f, 720f, 60f);
        var tag = MalolosUI.Text(page, set.tagline, 22, MalolosUI.BodyFont, Gold); MalolosUI.PlaceC(tag.rectTransform, 380f, 98f, 720f, 34f);

        var slots = new (float x, float y, float rot)[]
        {
            (200f, 262f, -3f), (560f, 258f, 3.5f),
            (200f, 530f, 3f),  (560f, 526f, -3f),
            (200f, 805f, -2.5f), (560f, 846f, 3f),
        };
        for (int i = 0; i < set.photos.Length && i < slots.Length; i++)
        {
            var sprite = set.Load(i); if (sprite == null) continue;
            MakePolaroid(page, i, sprite, set.photos[i], slots[i].x, slots[i].y, slots[i].rot);
        }

        var card = MalolosUI.Img(page, "ProgressCard", MalolosUI.Rounded, Cream); MalolosUI.PlaceC(card.rectTransform, 380f, 1108f, 700f, 112f);
        var kicker = MalolosUI.Text(card.transform, "TAP A POLAROID TO FLIP IT", 22, MalolosUI.TitleFont, Brown); MalolosUI.PlaceC(kicker.rectTransform, 350f, 34f, 660f, 30f);
        progressText = MalolosUI.Text(card.transform, "", 20, MalolosUI.BodyFont, Ink); MalolosUI.PlaceC(progressText.rectTransform, 350f, 78f, 660f, 28f);
        UpdateProgress();

        var cont = MalolosUI.Img(page, "Continue", MalolosUI.Rounded, Gold, true); MalolosUI.PlaceC(cont.rectTransform, 380f, 1262f, 360f, 80f);
        var ct = MalolosUI.Text(cont.transform, "CONTINUE", 36, MalolosUI.TitleFont, Ink); MalolosUI.PlaceC(ct.rectTransform, 180f, 40f, 340f, 50f);
        MalolosUI.Clickable(cont, () => CloseAll(true));
    }

    void UpdateProgress()
    {
        if (progressText == null) return;
        progressText.text = flippedCount >= set.photos.Length ? "You read every fact!" : "Facts found: " + flippedCount + " / " + set.photos.Length + "     (the + button opens a photo large)";
    }

    void MakePolaroid(RectTransform parent, int index, Sprite sprite, ShowcasePhotoLibrary.Photo photo, float cx, float cy, float rot)
    {
        float pw = photo.portrait ? 200f : 300f, ph = photo.portrait ? 300f : 200f;     // photo size
        float cardW = pw + 30f, cardH = ph + 15f + 46f;
        var holder = MalolosUI.Rect(parent, "Polaroid" + index); MalolosUI.PlaceC(holder, cx, cy, cardW, cardH); holder.localEulerAngles = new Vector3(0, 0, rot);
        var shadow = MalolosUI.Img(holder, "Shadow", null, new Color(0, 0, 0, .45f)); MalolosUI.PlaceC(shadow.rectTransform, cardW * .5f + 5f, cardH * .5f + 6f, cardW, cardH);

        // front: the photo
        var front = MalolosUI.Rect(holder, "Front"); MalolosUI.Stretch(front);
        var card = MalolosUI.Img(front, "Card", null, new Color32(252, 250, 244, 255), true); MalolosUI.PlaceC(card.rectTransform, cardW * .5f, cardH * .5f, cardW, cardH);
        var pic = MalolosUI.Img(front, "Photo", sprite, Color.white); MalolosUI.PlaceC(pic.rectTransform, cardW * .5f, 15f + ph * .5f, pw, ph); pic.preserveAspect = false;
        var lab = MalolosUI.Text(front, photo.label, 20, MalolosUI.BodyFont, new Color32(60, 60, 60, 255)); MalolosUI.PlaceC(lab.rectTransform, cardW * .5f, cardH - 24f, cardW - 20f, 30f); lab.fontStyle = FontStyles.Bold;
        // a small + to open the photo large
        var zoom = MalolosUI.Img(front, "Zoom", MalolosUI.Rounded, new Color32(40, 50, 70, 235)); MalolosUI.PlaceC(zoom.rectTransform, cardW - 40f, 15f + 28f, 40f, 40f);   // top corner of the photo, clear of the label
        var zt = MalolosUI.Text(zoom.transform, "+", 30, MalolosUI.TitleFont, Cream); MalolosUI.PlaceC(zt.rectTransform, 20f, 20f, 40f, 40f);
        MalolosUI.Clickable(zoom, () => ShowLarge(sprite, photo.label));

        // back: this photo's own fact and source
        var back = MalolosUI.Rect(holder, "Back"); MalolosUI.Stretch(back); back.gameObject.SetActive(false);
        var bcard = MalolosUI.Img(back, "Card", null, new Color32(255, 246, 214, 255), true); MalolosUI.PlaceC(bcard.rectTransform, cardW * .5f, cardH * .5f, cardW, cardH);
        var bl = MalolosUI.Text(back, photo.label.ToUpperInvariant(), 15, MalolosUI.TitleFont, Brown); MalolosUI.PlaceC(bl.rectTransform, cardW * .5f, 28f, cardW - 24f, 24f);
        var bf = MalolosUI.Text(back, photo.fact, photo.portrait ? 19 : 21, MalolosUI.BodyFont, Ink, TextAlignmentOptions.Top);
        bf.textWrappingMode = TextWrappingModes.Normal; MalolosUI.PlaceC(bf.rectTransform, cardW * .5f, cardH * .5f - 6f, cardW - 36f, cardH - 100f);
        string credit = set.Credit(index);
        var bs = MalolosUI.Text(back, "SOURCE: " + photo.source + (credit != null ? "\n" + credit : ""), 11, MalolosUI.BodyFont, new Color32(95, 85, 60, 255), TextAlignmentOptions.Bottom);
        bs.textWrappingMode = TextWrappingModes.Normal; MalolosUI.PlaceC(bs.rectTransform, cardW * .5f, cardH - 30f, cardW - 30f, 44f);

        MalolosUI.Clickable(card, () => StartCoroutine(Flip(holder, front.gameObject, back.gameObject, index)));
        MalolosUI.Clickable(bcard, () => StartCoroutine(Flip(holder, front.gameObject, back.gameObject, index)));
    }

    readonly System.Collections.Generic.HashSet<RectTransform> flipping = new System.Collections.Generic.HashSet<RectTransform>();
    IEnumerator Flip(RectTransform holder, GameObject front, GameObject back, int index)
    {
        if (holder == null || !flipping.Add(holder)) yield break;
        const float d = .13f;
        for (float t = 0; t < d; t += Time.unscaledDeltaTime) { holder.localScale = new Vector3(Mathf.Max(.02f, 1f - t / d), 1f, 1f); yield return null; }
        bool toBack = front.activeSelf;
        front.SetActive(!toBack); back.SetActive(toBack);
        if (toBack && flipped != null && index < flipped.Length && !flipped[index]) { flipped[index] = true; flippedCount++; UpdateProgress(); }
        for (float t = 0; t < d; t += Time.unscaledDeltaTime) { holder.localScale = new Vector3(Mathf.Max(.02f, t / d), 1f, 1f); yield return null; }
        holder.localScale = Vector3.one;
        flipping.Remove(holder);
    }

    void ShowLarge(Sprite sprite, string label)
    {
        if (lightbox != null) Destroy(lightbox);
        var page = MalolosUI.Rect(root, "Lightbox"); lightbox = page.gameObject; MalolosUI.Stretch(page);
        var dim = MalolosUI.Img(page, "Dim", null, new Color(0, 0, 0, .97f), true); MalolosUI.PlaceC(dim.rectTransform, 380f, designHeight * .5f, 1400f, designHeight + 400f);
        float aspect = sprite.rect.width / sprite.rect.height; float w = aspect > 1f ? 720f : 520f; float h = w / aspect;
        var pic = MalolosUI.Img(page, "Photo", sprite, Color.white); MalolosUI.PlaceC(pic.rectTransform, 380f, designHeight * .5f - 20f, w, h); pic.preserveAspect = false;
        var t = MalolosUI.Text(page, label, 30, MalolosUI.TitleFont, Cream); MalolosUI.PlaceC(t.rectTransform, 380f, designHeight * .5f + h * .5f + 10f, 700f, 44f);
        var hint = MalolosUI.Text(page, "TAP TO CLOSE", 16, MalolosUI.BodyFont, Gold); MalolosUI.PlaceC(hint.rectTransform, 380f, designHeight * .5f + h * .5f + 52f, 400f, 24f);
        MalolosUI.Clickable(dim, () => { Destroy(lightbox); lightbox = null; });
    }

    void CloseAll(bool resume)
    {
        if (button != null) { Destroy(button); button = null; }
        if (lightbox != null) { Destroy(lightbox); lightbox = null; }
        if (root != null) { foreach (Transform c in root) Destroy(c.gameObject); }
        bool wasOpen = albumOpen; albumOpen = false;
        if (wasOpen && pausedByAlbum && GameManager.Instance != null) { pausedByAlbum = false; if (resume) GameManager.Instance.EndOverlayPause(); }
    }
}
