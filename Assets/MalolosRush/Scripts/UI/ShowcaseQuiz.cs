using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 15 Nov 2026 (DON: "in the same showcase, after the top-down, show the quiz straight away; right or wrong, continue and go back to running").
/// A quick two-question quiz that plays INSIDE the landmark showcase, right after its last camera angle, with the camera still on that angle behind it:
///   1. PUZZLE: a clue ("the round window, up close"); tap the matching photo of the landmark.
///   2. TRIVIA: one multiple-choice question from the landmark's sourced facts.
/// Each right answer gives 5 coins. A wrong answer shows the right one, then moves on; SKIP leaves at once. The showcase holds the game frozen while
/// it runs (LandmarkShowcaseManager sets ReadingPaused), then carries on exactly as before: the camera returns and the run continues.
/// Data lives in ShowcasePhotoLibrary (clue per photo, quiz list per landmark). Built in code in the shared 760-wide menu design units.
/// </summary>
public static class ShowcaseQuiz
{
    public const int CoinsPerRight = 5;
    /// <summary>OFF by DON's decision (15 Nov). The tap-the-photo question stays in the code but is never asked.</summary>
    static readonly bool IncludeTapPhotoPuzzle = false;
    /// <summary>DON (15 Nov): the jigsaw round. 9 pieces, 5 seconds. Tap two pieces to swap them. Shuffled with this many swaps (each puts 2 pieces out of place).</summary>
    public static float JigsawSeconds => AgeBand.JigsawTimeSeconds;   // 5 s for 13-17 (DON), longer for younger bands
    public const int JigsawSwaps = 3, CoinsPerJigsaw = 10;
    /// <summary>29 Nov: dragging 9 pieces from the tray takes longer than tapping swaps, so the drag jigsaw gets this many extra seconds.</summary>
    public const float DragExtraSeconds = 8f;

    /// <summary>29 Nov: a jigsaw piece mask (white, alpha = inside) w x h pixels with an m-pixel knob margin; sides top/right/bottom/left:
    /// +1 knob out, -1 hole in, 0 flat. outline = only a 3 px band along the cut (the cardboard rim / the board outline).</summary>
    static Texture2D PieceMask(int w, int h, float m, int top, int right, int bottom, int left, bool outline)
    {
        var tx = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        float cx = w * .5f, cy = h * .5f, hw = w * .5f - m, hh = h * .5f - m, r = Mathf.Min(hw, hh) * .36f, off = r * .72f;
        var px = new Color32[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float fx = x + .5f, fy = y + .5f;
                float d = Mathf.Max(Mathf.Abs(fx - cx) - hw, Mathf.Abs(fy - cy) - hh);
                void Knob(int side, float nx, float ny, float ex, float ey)
                {   // ex,ey = the side's midpoint; nx,ny = its outward normal
                    if (side == 0) return;
                    float kx = ex + nx * off * side, ky = ey + ny * off * side, dc = Mathf.Sqrt((fx - kx) * (fx - kx) + (fy - ky) * (fy - ky)) - r;
                    d = side > 0 ? Mathf.Min(d, dc) : Mathf.Max(d, -dc);
                }
                Knob(top, 0f, 1f, cx, cy + hh); Knob(bottom, 0f, -1f, cx, cy - hh); Knob(right, 1f, 0f, cx + hw, cy); Knob(left, -1f, 0f, cx - hw, cy);
                float a = outline ? Mathf.Clamp01(1.6f - Mathf.Abs(d + 1.6f)) : Mathf.Clamp01(.5f - d);
                px[y * w + x] = new Color32(255, 255, 255, (byte)(a * 255f));
            }
        tx.SetPixels32(px); tx.Apply(false, true);
        return tx;
    }
    static IEnumerator Sparkle(RectTransform parent, Vector2 at)
    {   // 8 little gold and cream diamonds fly out of a snapped piece and fade
        var bits = new List<Image>(); var dirs = new List<Vector2>();
        for (int i = 0; i < 8; i++)
        {
            var im = MalolosUI.Img(parent, "Spark", null, i % 2 == 0 ? (Color)Gold : (Color)Cream); im.raycastTarget = false;
            MalolosUI.PlaceC(im.rectTransform, at.x, at.y, 16f, 16f); im.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            float ang = i * Mathf.PI / 4f + Random.Range(-.2f, .2f); bits.Add(im); dirs.Add(new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)));
        }
        for (float t = 0f; t < .45f; t += Time.unscaledDeltaTime)
        {
            float k = t / .45f;
            for (int i = 0; i < bits.Count; i++)
            {
                if (bits[i] == null) continue;
                bits[i].rectTransform.anchoredPosition = new Vector2(at.x, -at.y) + dirs[i] * (20f + 70f * k);
                bits[i].rectTransform.localScale = Vector3.one * (1.2f - k); var c = bits[i].color; c.a = 1f - k; bits[i].color = c;
            }
            yield return null;
        }
        foreach (var b in bits) if (b != null) Object.Destroy(b.gameObject);
    }
    static IEnumerator Pop(RectTransform rt)
    {
        for (float t = 0f; t < .22f && rt != null; t += Time.unscaledDeltaTime) { rt.localScale = Vector3.one * (1f + .12f * Mathf.Sin(t / .22f * Mathf.PI)); yield return null; }
        if (rt != null) rt.localScale = Vector3.one;
    }
    static IEnumerator FlyHome(RectTransform rt, Vector2 home, float scale)
    {
        Vector2 from = rt.anchoredPosition, to = new Vector2(home.x, -home.y); float s0 = rt.localScale.x;
        for (float t = 0f; t < .2f && rt != null; t += Time.unscaledDeltaTime)
        { float k = Mathf.SmoothStep(0f, 1f, t / .2f); rt.anchoredPosition = Vector2.Lerp(from, to, k); rt.localScale = Vector3.one * Mathf.Lerp(s0, scale, k); yield return null; }
        if (rt != null) { rt.anchoredPosition = to; rt.localScale = Vector3.one * scale; }
    }
    /// <summary>22 Nov (DON: "the quick quiz have a timer too, a quick one like 8 seconds"): the Tanong Gate time, 8 s for 13-17, longer for kids.</summary>
    public static float TriviaSeconds => AgeBand.GateAnswerSeconds;
    /// <summary>Right in the first half of the time = "BILIS SAGOT!" and this many extra coins.</summary>
    public const int SpeedBonus = 5;
    static readonly Color Cream = new Color32(250, 244, 230, 255), Gold = new Color32(244, 196, 80, 255), Navy = new Color32(14, 22, 34, 255);
    static readonly Color Ink = new Color32(40, 40, 40, 255), Brown = new Color32(150, 100, 20, 255);
    static readonly Color Green = new Color32(96, 190, 110, 255), Red = new Color32(222, 92, 92, 255);

    public static Canvas MakeCanvas(GameObject go)
    {
        var cv = go.AddComponent<Canvas>(); cv.renderMode = RenderMode.ScreenSpaceOverlay; cv.sortingOrder = 480;
        if (ShowcaseAlbum.DebugCamera != null) { cv.renderMode = RenderMode.ScreenSpaceCamera; cv.worldCamera = ShowcaseAlbum.DebugCamera; cv.planeDistance = 1f; }
        var cs = go.AddComponent<CanvasScaler>(); cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; cs.referenceResolution = new Vector2(1080, 1920); cs.matchWidthOrHeight = 0f;
        go.AddComponent<GraphicRaycaster>();
        return cv;
    }

    public static bool Available(string landmark) => ShowcasePhotoLibrary.TryGet(landmark, out var s) && s.quiz != null && s.quiz.Length > 0 && s.photos != null && s.photos.Length >= 3;

    /// <summary>Yield this from the showcase coroutine. Returns when the player has answered both questions (or skipped).</summary>
    public static IEnumerator Run(string landmark)
    {
        if (!ShowcasePhotoLibrary.TryGet(landmark, out var set) || !Available(landmark)) yield break;
        var go = new GameObject("ShowcaseQuizUI");
        var canvas = MakeCanvas(go);
        float h; var design = MalolosUI.DesignRoot(canvas.transform as RectTransform, "Design", out h, 1340f);
        float bleed = MalolosUI.Bleed(design);
        bool skipped = false; int right = 0;

        // DON (15 Nov): ONE question per showcase. The questions rotate through everything the landmark has (puzzles and trivia alternating) and
        // loop when they run out; the position is remembered per landmark (a tiny PlayerPrefs counter), so the next run asks the next one.
        // kind 0 = tap the photo, 1 = jigsaw (DON: "next showcase, puzzle pieces, 9 pieces, 5 seconds"), 2 = trivia
        var pool = new List<(int kind, int index)>();
        for (int k = 0; k < Mathf.Max(set.photos.Length, set.quiz.Length); k++)
        {
            // DON (15 Nov, seeing the screen): "the question is wtf" - the tap-the-photo clue fits several near-identical photos, so it is OUT of the rotation.
            // The code stays (switch below) in case better, clearly different photos make it worth bringing back.
            if (k < set.photos.Length)
            {
                if (IncludeTapPhotoPuzzle) pool.Add((0, k));
                pool.Add((1, set.jigsawPhotoIndex ?? k));
            }
            if (k < set.quiz.Length) pool.Add((2, k));
        }
        string rotKey = "ShowcaseQuiz_" + set.key;
        int pos = Mathf.Abs(PlayerPrefs.GetInt(rotKey, 0)) % pool.Count;
        PlayerPrefs.SetInt(rotKey, (pos + 1) % pool.Count);
        var pickedQuestion = pool[pos];
        bool isPuzzle = pickedQuestion.kind == 0, isJigsaw = pickedQuestion.kind == 1;

        // 22 Nov (DON: "not just black... an art design like in the heritage reels"): the landmark photo fills the screen behind the quiz with a slow
        // drift, under a navy wash and a film vignette. Still fully covered, so nothing of the old showcase card or the HUD shows through (15 Nov rule).
        // The jigsaw's own photo is never the backdrop (it would give the answer away).
        Texture2D vignette = Backdrop(canvas.transform as RectTransform, set, isJigsaw ? (pickedQuestion.index + 1) % set.photos.Length : 0);
        // the header: a tilted cream stamp with a red ink border, like the reels' MYTH? / FACT stamp
        var stamp = MalolosUI.Img(design, "QuizStamp", MalolosUI.Rounded, Cream); MalolosUI.PlaceC(stamp.rectTransform, 300f, 52f, 310f, 70f);
        stamp.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 4f);
        var sol = stamp.gameObject.AddComponent<Outline>(); sol.effectColor = Red; sol.effectDistance = new Vector2(5f, -5f);
        var ssh = stamp.gameObject.AddComponent<Shadow>(); ssh.effectColor = new Color(0f, 0f, 0f, .45f); ssh.effectDistance = new Vector2(6f, -10f);
        var head = MalolosUI.Text(stamp.transform, "QUICK QUIZ", 46, MalolosUI.TitleFont, new Color32(198, 40, 40, 255)); MalolosUI.PlaceC(head.rectTransform, 155f, 35f, 290f, 60f);
        var sub = MalolosUI.Text(design, set.landmark.ToUpperInvariant(), 20, MalolosUI.TitleFont, Gold); MalolosUI.PlaceC(sub.rectTransform, 300f, 113f, 420f, 24f); sub.fontSize = 18;
        sub.characterSpacing = 6f;
        var skip = MalolosUI.Img(design, "Skip", MalolosUI.Rounded, new Color32(60, 70, 92, 255), true); MalolosUI.PlaceC(skip.rectTransform, 668f, 60f, 150f, 54f);
        var sk = MalolosUI.Text(skip.transform, "SKIP", 24, MalolosUI.TitleFont, Cream); MalolosUI.PlaceC(sk.rectTransform, 75f, 27f, 140f, 40f);
        MalolosUI.Clickable(skip, () => skipped = true);

        // ---------------------------------------------------- the puzzle question (tap the photo that matches the clue)
        if (isPuzzle)
        {
        var round1 = MalolosUI.Rect(design, "Puzzle"); MalolosUI.Stretch(round1);
        int target = pickedQuestion.index;
        var clueCard = MalolosUI.Img(round1, "ClueCard", MalolosUI.Rounded, Cream); MalolosUI.PlaceC(clueCard.rectTransform, 380f, 215f, 700f, 140f); CardLook(clueCard);
        var ck = MalolosUI.Text(clueCard.transform, "TAP THE PHOTO OF", 20, MalolosUI.TitleFont, Brown); MalolosUI.PlaceC(ck.rectTransform, 350f, 28f, 660f, 28f);
        var ct = MalolosUI.Text(clueCard.transform, set.photos[target].clue, 28, MalolosUI.BodyFont, Ink); ct.textWrappingMode = TextWrappingModes.Normal; ct.fontStyle = FontStyles.Bold;
        MalolosUI.PlaceC(ct.rectTransform, 350f, 86f, 660f, 80f);
        var toast = MalolosUI.Text(round1, "", 36, MalolosUI.TitleFont, Gold); MalolosUI.PlaceC(toast.rectTransform, 380f, 1130f, 700f, 50f);

        bool answered = false; var frames = new Image[set.photos.Length];
        for (int i = 0; i < set.photos.Length; i++)
        {
            var sprite = set.Load(i); if (sprite == null) continue;
            float cx = i % 2 == 0 ? 200f : 560f, cy = 440f + (i / 2) * 262f;
            var frame = MalolosUI.Img(round1, "Photo" + i, MalolosUI.Rounded, Cream, true); MalolosUI.PlaceC(frame.rectTransform, cx, cy, 336f, 232f); frames[i] = frame;
            var pic = MalolosUI.Img(frame.transform, "Pic", sprite, Color.white); MalolosUI.PlaceC(pic.rectTransform, 168f, 116f, 318f, 214f); pic.preserveAspect = true;
            int idx = i;
            MalolosUI.Clickable(frame, () =>
            {
                if (answered) return;
                answered = true;
                bool ok = idx == target;
                frames[idx].color = ok ? Green : Red; if (!ok) frames[target].color = Green;
                if (ok) { right++; GameManager.Instance?.AddCoins(CoinsPerRight); }
                toast.text = ok ? "Right! +" + CoinsPerRight + " coins" : "Not quite. That one is the green photo.";
                toast.color = ok ? Green : Red;
            });
        }
        while (!answered && !skipped) yield return null;
        if (!skipped) yield return new WaitForSecondsRealtime(1.3f);
        Object.Destroy(round1.gameObject);
        }

        // ---------------------------------------------------- the jigsaw: 9 pieces, 5 seconds, tap two pieces to swap them
        if (isJigsaw && !skipped)
        {
            var photo = set.photos[pickedQuestion.index]; var sprite = set.Load(pickedQuestion.index);
            var round3 = MalolosUI.Rect(design, "Jigsaw"); MalolosUI.Stretch(round3);
            var jcard = MalolosUI.Img(round3, "ClueCard", MalolosUI.Rounded, Cream); MalolosUI.PlaceC(jcard.rectTransform, 380f, 200f, 700f, 120f); CardLook(jcard);
            float jigSeconds = JigsawSeconds + DragExtraSeconds;
            var jk = MalolosUI.Text(jcard.transform, "BUILD THE PHOTO IN " + Mathf.RoundToInt(jigSeconds) + " SECONDS", 22, MalolosUI.TitleFont, Brown); MalolosUI.PlaceC(jk.rectTransform, 350f, 34f, 660f, 30f);
            var jt = MalolosUI.Text(jcard.transform, "Drag each piece onto the board", 27, MalolosUI.BodyFont, Ink); jt.fontStyle = FontStyles.Bold; MalolosUI.PlaceC(jt.rectTransform, 350f, 82f, 660f, 40f);
            var barBg = MalolosUI.Img(round3, "BarBg", MalolosUI.Rounded, new Color32(60, 70, 92, 255)); MalolosUI.PlaceC(barBg.rectTransform, 380f, 298f, 660f, 28f);
            string jcredit = set.Credit(pickedQuestion.index);
            if (jcredit != null) { var jc = MalolosUI.Text(round3, jcredit, 13, MalolosUI.BodyFont, Cream); MalolosUI.PlaceC(jc.rectTransform, 380f, 321f, 680f, 16f); }
            var fill = MalolosUI.Img(barBg.transform, "Fill", MalolosUI.Rounded, Gold); var fr = fill.rectTransform; fr.anchorMin = Vector2.zero; fr.anchorMax = Vector2.one; fr.offsetMin = fr.offsetMax = Vector2.zero;

            Texture tex = sprite.texture; Rect sr = sprite.rect;
            float aspect = sr.width / sr.height;
            float boardW = Mathf.Min(aspect > 1f ? 660f : 400f, 600f * aspect);
            float boardH = boardW / aspect;
            float tw = boardW / 3f, th = boardH / 3f, left = 380f - boardW * .5f, top = 350f + 16f;
            // 29 Nov (DON: "drag ... from the below, a section table ... 9 grid at the center"; then "polish it more so it doesn't look too plain"):
            // real jigsaw pieces (knobs and holes, cut by PieceMask) on a wooden mesa under the postcard board. The board shows a faint ghost of the
            // photo and the piece outlines. Drag a piece onto its place: snap + pop + gold sparkle; anywhere else it flies back to the mesa.
            float cwU = sr.width / 3f / tex.width, chU = sr.height / 3f / tex.height;
            float m = Mathf.Min(tw, th) * .26f;                              // the knob margin around each piece, in design units
            float mxU = m / tw * cwU, myU = m / th * chU;
            Rect UVx(int pc) { int c = pc % 3, r = pc / 3; return new Rect(sr.x / tex.width + c * cwU - mxU, sr.y / tex.height + (2 - r) * chU - myU, cwU + 2f * mxU, chU + 2f * myU); }
            // knobs: +1 out, -1 in, 0 flat (border). sides = top, right, bottom, left
            var hTab = new int[3, 2]; var vTab = new int[2, 3];
            for (int r = 0; r < 3; r++) for (int c = 0; c < 2; c++) hTab[r, c] = Random.value < .5f ? 1 : -1;
            for (int r = 0; r < 2; r++) for (int c = 0; c < 3; c++) vTab[r, c] = Random.value < .5f ? 1 : -1;
            var temp = new List<Object>();
            Sprite MaskFor(int pc, bool outline)
            {
                int c = pc % 3, r = pc / 3;
                int top = r == 0 ? 0 : -vTab[r - 1, c], bottom = r == 2 ? 0 : vTab[r, c], leftS = c == 0 ? 0 : -hTab[r, c - 1], rightS = c == 2 ? 0 : hTab[r, c];
                var tx = PieceMask(Mathf.RoundToInt((tw + 2f * m) * 1.1f), Mathf.RoundToInt((th + 2f * m) * 1.1f), m * 1.1f, top, rightS, bottom, leftS, outline);
                var sp = Sprite.Create(tx, new Rect(0, 0, tx.width, tx.height), new Vector2(.5f, .5f), 100f); temp.Add(tx); temp.Add(sp); return sp;
            }
            bool built = false, finished = false; int placedCount = 0;
            const float Pad = 20f, CapH = 46f;
            float boardCy = top + boardH * .5f, cardCy = boardCy + CapH * .5f, cardW = boardW + Pad * 2f, cardH = boardH + Pad * 2f + CapH;
            var cardShadow = MalolosUI.Img(round3, "PostcardShadow", MalolosUI.Rounded, new Color(0f, 0f, 0f, .45f)); MalolosUI.PlaceC(cardShadow.rectTransform, 386f, cardCy + 12f, cardW, cardH);
            var post = MalolosUI.Img(round3, "Postcard", MalolosUI.Rounded, Cream); MalolosUI.PlaceC(post.rectTransform, 380f, cardCy, cardW, cardH);
            // banderitas hanging over the postcard's top edge
            float cardTop = cardCy - cardH * .5f;
            var str = MalolosUI.Img(round3, "BanderitaString", null, new Color32(120, 84, 40, 255)); MalolosUI.PlaceC(str.rectTransform, 380f, cardTop + 2f, cardW - 30f, 3f);
            Color[] flagCols = { new Color32(232, 43, 58, 255), new Color32(246, 201, 60, 255), new Color32(47, 127, 216, 255), new Color32(61, 190, 90, 255), new Color32(243, 120, 170, 255) };
            int nFlags = Mathf.RoundToInt((cardW - 40f) / 34f);
            for (int k = 0; k < nFlags; k++)
            {
                var fl = MalolosUI.Img(round3, "Banderita" + k, null, flagCols[k % flagCols.Length]); MalolosUI.PlaceC(fl.rectTransform, 380f - (cardW - 40f) * .5f + (k + .5f) * (cardW - 40f) / nFlags, cardTop + 4f, 20f, 20f);
                fl.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f); fl.raycastTarget = false;
            }
            var goldLine = MalolosUI.Img(round3, "GoldLine", null, Gold); MalolosUI.PlaceC(goldLine.rectTransform, 380f, boardCy, boardW + 8f, boardH + 8f);
            var grout = MalolosUI.Img(round3, "Board", null, new Color32(34, 46, 76, 255)); MalolosUI.PlaceC(grout.rectTransform, 380f, boardCy, boardW, boardH);
            var ghostGo = new GameObject("Ghost", typeof(RectTransform), typeof(RawImage)); ghostGo.transform.SetParent(round3, false);
            var ghost = ghostGo.GetComponent<RawImage>(); ghost.texture = tex; ghost.uvRect = new Rect(sr.x / tex.width, sr.y / tex.height, sr.width / tex.width, sr.height / tex.height);
            ghost.color = new Color(1f, 1f, 1f, .14f); ghost.raycastTarget = false; MalolosUI.PlaceC(ghost.rectTransform, 380f, boardCy, boardW, boardH);
            var cap = MalolosUI.Text(round3, set.landmark.ToUpperInvariant() + "  ·  MALOLOS, BULACAN", 19, MalolosUI.TitleFont, Brown); MalolosUI.PlaceC(cap.rectTransform, 380f, top + boardH + Pad + CapH * .5f - 6f, boardW, 30f);
            cap.characterSpacing = 4f;
            Color warm = new Color32(255, 244, 226, 255);
            var slotCentre = new Vector2[9]; var maskSp = new Sprite[9]; var lineSp = new Sprite[9]; var outlines = new Image[9];
            for (int p = 0; p < 9; p++)
            {   // the piece outlines drawn on the board
                slotCentre[p] = new Vector2(left + (p % 3 + .5f) * tw, top + (p / 3 + .5f) * th);
                maskSp[p] = MaskFor(p, false); lineSp[p] = MaskFor(p, true);
                var ol = MalolosUI.Img(round3, "Outline" + p, lineSp[p], new Color(1f, .96f, .86f, .38f)); ol.preserveAspect = false; ol.raycastTarget = false;
                MalolosUI.PlaceC(ol.rectTransform, slotCentre[p].x, slotCentre[p].y, tw + 2f * m, th + 2f * m); outlines[p] = ol;
            }
            // the mesa (the table under the board): wooden planks, a lip, a pieces counter
            float below = top + boardH + Pad + CapH;
            const float TrayScale = .58f;
            float pw = (tw + 2f * m) * TrayScale, ph = (th + 2f * m) * TrayScale;
            int perRow = pw * 5f + 4f * 6f <= 690f ? 5 : 4; int rows = Mathf.CeilToInt(9f / perRow);
            float trayTop = below + 34f, trayH = rows * (ph + 8f) + 34f;
            var trayShadow = MalolosUI.Img(round3, "TrayShadow", MalolosUI.Rounded, new Color(0f, 0f, 0f, .4f)); MalolosUI.PlaceC(trayShadow.rectTransform, 384f, trayTop + trayH * .5f + 10f, 724f, trayH);
            var tray = MalolosUI.Img(round3, "Tray", MalolosUI.Rounded, new Color32(176, 124, 72, 255)); MalolosUI.PlaceC(tray.rectTransform, 380f, trayTop + trayH * .5f, 724f, trayH);
            var trayDeco = new List<GameObject> { tray.gameObject, trayShadow.gameObject };
            for (int k = 1; k <= 3; k++)
            {
                var plank = MalolosUI.Img(round3, "Plank" + k, null, new Color32(150, 102, 56, 255)); MalolosUI.PlaceC(plank.rectTransform, 380f, trayTop + k * trayH / 4f, 700f, 3f); plank.raycastTarget = false; trayDeco.Add(plank.gameObject);
            }
            var lipTop = MalolosUI.Img(round3, "TrayLipTop", MalolosUI.Rounded, new Color32(222, 172, 110, 255)); MalolosUI.PlaceC(lipTop.rectTransform, 380f, trayTop + 6f, 704f, 10f); trayDeco.Add(lipTop.gameObject);
            var lipFront = MalolosUI.Img(round3, "TrayLipFront", MalolosUI.Rounded, new Color32(128, 84, 44, 255)); MalolosUI.PlaceC(lipFront.rectTransform, 380f, trayTop + trayH - 8f, 704f, 14f); trayDeco.Add(lipFront.gameObject);
            var chip = MalolosUI.Img(round3, "PiecesChip", MalolosUI.Rounded, new Color32(22, 33, 64, 255)); MalolosUI.PlaceC(chip.rectTransform, 380f + 724f * .5f - 100f, trayTop - 6f, 180f, 42f);
            var chipT = MalolosUI.Text(chip.transform, "PIECES 0/9", 24, MalolosUI.TitleFont, Gold); MalolosUI.Stretch(chipT.rectTransform); trayDeco.Add(chip.gameObject);
            var order = new List<int>(); for (int i = 0; i < 9; i++) order.Add(i);
            for (int i = 8; i > 0; i--) { int j = Random.Range(0, i + 1); (order[i], order[j]) = (order[j], order[i]); }
            var home = new Vector2[9]; var pieces = new RectTransform[9]; var placed = new bool[9];
            for (int k = 0; k < 9; k++)
            {
                int pc = order[k], row = k / perRow, col = k % perRow, inRow = Mathf.Min(perRow, 9 - row * perRow);
                float rowW = inRow * pw + (inRow - 1) * 6f;
                home[pc] = new Vector2(380f - rowW * .5f + pw * .5f + col * (pw + 6f), trayTop + 20f + ph * .5f + row * (ph + 8f));
                // the piece: an invisible grab area, its shadow, the cut photo (masked to the jigsaw shape) and a cardboard rim
                var root = MalolosUI.Img(round3, "Piece" + pc, null, new Color(1f, 1f, 1f, 0f), true); MalolosUI.PlaceC(root.rectTransform, home[pc].x, home[pc].y, tw + 2f * m, th + 2f * m);
                root.rectTransform.localScale = Vector3.one * TrayScale;
                var shad = MalolosUI.Img(root.transform, "Shadow", maskSp[pc], new Color(0f, 0f, 0f, .5f)); shad.preserveAspect = false; MalolosUI.Stretch(shad.rectTransform); shad.rectTransform.anchoredPosition = new Vector2(5f, -8f);
                var hold = MalolosUI.Img(root.transform, "Cut", maskSp[pc], Color.white); hold.preserveAspect = false; MalolosUI.Stretch(hold.rectTransform);
                hold.gameObject.AddComponent<Mask>().showMaskGraphic = false;
                var pic = new GameObject("Pic", typeof(RectTransform), typeof(RawImage)); pic.transform.SetParent(hold.transform, false); MalolosUI.Stretch((RectTransform)pic.transform);
                var ri = pic.GetComponent<RawImage>(); ri.texture = tex; ri.uvRect = UVx(pc); ri.color = warm; ri.raycastTarget = false;
                var rim = MalolosUI.Img(root.transform, "Rim", lineSp[pc], new Color32(255, 248, 230, 230)); rim.preserveAspect = false; MalolosUI.Stretch(rim.rectTransform);
                shad.raycastTarget = hold.raycastTarget = rim.raycastTarget = false;
                pieces[pc] = root.rectTransform;
                var drag = root.gameObject.AddComponent<JigsawDrag>(); drag.area = round3; int me = pc;
                drag.onBegin = () => { if (finished || placed[me]) return false; pieces[me].SetAsLastSibling(); pieces[me].localScale = Vector3.one * 1.04f; AudioManager.PlayAccent(1.2f, .25f); return true; };
                drag.onEnd = () =>
                {
                    if (finished || placed[me]) return;
                    var at = new Vector2(pieces[me].anchoredPosition.x, -pieces[me].anchoredPosition.y);
                    if (Vector2.Distance(at, slotCentre[me]) < Mathf.Min(tw, th) * .55f)
                    {   // right place: snap in with a pop and a gold sparkle
                        placed[me] = true; placedCount++;
                        pieces[me].anchoredPosition = new Vector2(slotCentre[me].x, -slotCentre[me].y);
                        pieces[me].GetComponent<Image>().raycastTarget = false;
                        var sh2 = pieces[me].Find("Shadow"); if (sh2 != null) sh2.gameObject.SetActive(false);
                        drag.StartCoroutine(Pop(pieces[me]));
                        drag.StartCoroutine(Sparkle(round3, slotCentre[me]));
                        chipT.text = "PIECES " + placedCount + "/9";
                        AudioManager.Play(AudioManager.Sfx.Coin); AudioManager.PlayAccent(1f + placedCount * .07f, .5f);
                        if (placedCount >= 9) { built = true; finished = true; }
                    }
                    else drag.StartCoroutine(FlyHome(pieces[me], home[me], TrayScale));   // wrong place: back to the mesa
                };
            }

            // the postmark: a small tilted red-ink stamp on the card's top right corner
            var pm = MalolosUI.Img(round3, "Postmark", MalolosUI.Rounded, new Color(Cream.r, Cream.g, Cream.b, .92f)); MalolosUI.PlaceC(pm.rectTransform, 380f + boardW * .5f - 70f, top - 6f, 150f, 42f);
            pm.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -8f); pm.raycastTarget = false;
            var pmo = pm.gameObject.AddComponent<Outline>(); pmo.effectColor = Red; pmo.effectDistance = new Vector2(3f, -3f);
            var pmt = MalolosUI.Text(pm.transform, "MALOLOS", 22, MalolosUI.TitleFont, new Color32(198, 40, 40, 255)); MalolosUI.PlaceC(pmt.rectTransform, 75f, 21f, 140f, 36f); pmt.raycastTarget = false;
            var jtoast = MalolosUI.Text(round3, "", 38, MalolosUI.TitleFont, Gold); MalolosUI.PlaceC(jtoast.rectTransform, 380f, below + 44f, 700f, 52f);
            var jfact = MalolosUI.Text(round3, "", 22, MalolosUI.BodyFont, Cream); jfact.textWrappingMode = TextWrappingModes.Normal; MalolosUI.PlaceC(jfact.rectTransform, 380f, below + 132f, 680f, 90f);
            var jsrc = MalolosUI.Text(round3, "", 14, MalolosUI.BodyFont, new Color32(190, 198, 210, 255)); jsrc.textWrappingMode = TextWrappingModes.Normal; MalolosUI.PlaceC(jsrc.rectTransform, 380f, below + 200f, 680f, 40f);

            yield return new WaitForSecondsRealtime(.5f);
            float t = 0f;
            while (!finished && !skipped && t < jigSeconds)
            {
                t += Time.unscaledDeltaTime;
                fr.anchorMax = new Vector2(Mathf.Clamp01(1f - t / jigSeconds), 1f);
                fill.color = t > jigSeconds * .66f ? Red : Gold;
                yield return null;
            }
            if (!skipped)
            {
                finished = true;
                // the pieces join into one whole photo
                foreach (var pr in pieces) pr.gameObject.SetActive(false);
                foreach (var ol in outlines) ol.enabled = false;
                foreach (var g in trayDeco) g.SetActive(false);
                ghost.color = Color.white; grout.enabled = false;
                if (built) { right++; GameManager.Instance?.AddCoins(CoinsPerJigsaw); }
                jtoast.text = built ? "Built it! +" + CoinsPerJigsaw + " coins" : "Time's up! Here it is.";
                jtoast.color = built ? Green : Red;
                jfact.text = photo.label + ": " + photo.fact; jsrc.text = "SOURCE: " + photo.source;
                yield return new WaitForSecondsRealtime(2.2f);
            }
            foreach (var o in temp) if (o != null) Object.Destroy(o);
            Object.Destroy(round3.gameObject);
        }

        // ---------------------------------------------------- the trivia question (multiple choice)
        if (!isPuzzle && !isJigsaw && !skipped)
        {
            var round2 = MalolosUI.Rect(design, "Trivia"); MalolosUI.Stretch(round2);
            var q = set.quiz[pickedQuestion.index];
            var qCard = MalolosUI.Img(round2, "QuestionCard", MalolosUI.Rounded, Cream); MalolosUI.PlaceC(qCard.rectTransform, 380f, 270f, 700f, 270f); CardLook(qCard);
            var qk = MalolosUI.Text(qCard.transform, "TRIVIA", 20, MalolosUI.TitleFont, Brown); MalolosUI.PlaceC(qk.rectTransform, 350f, 30f, 660f, 28f);
            // the timer bar under the question card, like the jigsaw's, with the seconds left on it
            var tBg = MalolosUI.Img(round2, "TimerBg", MalolosUI.Rounded, new Color32(24, 32, 50, 235)); MalolosUI.PlaceC(tBg.rectTransform, 380f, 432f, 660f, 28f);
            var tOl = tBg.gameObject.AddComponent<Outline>(); tOl.effectColor = new Color(Cream.r, Cream.g, Cream.b, .35f); tOl.effectDistance = new Vector2(2f, -2f);
            var tFill = MalolosUI.Img(tBg.transform, "Fill", MalolosUI.Rounded, Gold); var tfr = tFill.rectTransform; tfr.anchorMin = Vector2.zero; tfr.anchorMax = Vector2.one; tfr.offsetMin = tfr.offsetMax = Vector2.zero;
            var tNum = MalolosUI.Text(tBg.transform, Mathf.CeilToInt(TriviaSeconds).ToString(), 22, MalolosUI.TitleFont, Cream); MalolosUI.PlaceC(tNum.rectTransform, 330f, 14f, 120f, 28f);
            // 1 Dec (DON: "make the loading bar around the question for the puzzle"): the timer is now the question card's own border
            // (a yellow ring draining around it, orange then red); the old bar stays hidden so the tick and shake code keeps working.
            tBg.gameObject.SetActive(false);
            // the ring replaces the card's own gold outline and drop shadow (two borders looked uneven); one soft shadow under the whole thing
            foreach (var fx in qCard.GetComponents<UnityEngine.UI.Shadow>()) Object.Destroy(fx);   // Outline is a Shadow too
            var qShadow = MalolosUI.Img(round2, "QuestionShadow", MalolosUI.Rounded, new Color(0f, 0f, 0f, .35f)); MalolosUI.PlaceC(qShadow.rectTransform, 380f, 280f, 724f, 294f);
            qShadow.transform.SetSiblingIndex(qCard.transform.GetSiblingIndex());
            var ring = PistaGames.BorderTimer(round2, 380f, 270f, 700f, 270f);
                        var qt = MalolosUI.Text(qCard.transform, q.question, 32, MalolosUI.BodyFont, Ink); qt.textWrappingMode = TextWrappingModes.Normal; qt.fontStyle = FontStyles.Bold;
            MalolosUI.PlaceC(qt.rectTransform, 350f, 150f, 650f, 190f);

            // the first answer in the data is the right one; shuffle the order shown
            var order = new List<int>(); for (int i = 0; i < q.answers.Length; i++) order.Add(i);
            for (int i = order.Count - 1; i > 0; i--) { int j = Random.Range(0, i + 1); (order[i], order[j]) = (order[j], order[i]); }
            var btns = new Image[order.Count];
            var res = MalolosUI.Text(round2, "", 34, MalolosUI.TitleFont, Gold); MalolosUI.PlaceC(res.rectTransform, 380f, 1010f, 700f, 50f);
            var src = MalolosUI.Text(round2, "", 16, MalolosUI.BodyFont, new Color32(170, 180, 195, 255)); src.textWrappingMode = TextWrappingModes.Normal; MalolosUI.PlaceC(src.rectTransform, 380f, 1070f, 680f, 50f);
            bool done = false, gotIt = false; int pickedSlot = -1; float tt = 0f;
            for (int k = 0; k < order.Count; k++)
            {
                int answerIndex = order[k], slot = k;
                var b = MalolosUI.Img(round2, "Choice" + k, MalolosUI.Rounded, Cream, true); MalolosUI.PlaceC(b.rectTransform, 380f, 520f + k * 140f, 660f, 112f); btns[k] = b; CardLook(b, false);
                // a navy letter badge on the left, like an answer sheet
                var badge = MalolosUI.Img(b.transform, "Letter", MalolosUI.Rounded, Navy); MalolosUI.PlaceC(badge.rectTransform, 62f, 56f, 68f, 68f); badge.raycastTarget = false;
                var bl = MalolosUI.Text(badge.transform, ((char)('A' + k)).ToString(), 34, MalolosUI.TitleFont, Gold); MalolosUI.PlaceC(bl.rectTransform, 34f, 34f, 60f, 60f); bl.raycastTarget = false;
                var bt = MalolosUI.Text(b.transform, q.answers[answerIndex], 30, MalolosUI.BodyFont, Ink); bt.textWrappingMode = TextWrappingModes.Normal; MalolosUI.PlaceC(bt.rectTransform, 362f, 56f, 540f, 100f);
                MalolosUI.Clickable(b, () =>
                {
                    if (done) return;
                    done = true; pickedSlot = slot;
                    bool ok = answerIndex == 0; gotIt = ok;
                    btns[slot].color = ok ? Green : Red;
                    if (!ok) for (int m = 0; m < order.Count; m++) if (order[m] == 0) btns[m].color = Green;
                    bool fast = ok && tt <= TriviaSeconds * .5f;
                    if (ok) { right++; GameManager.Instance?.AddCoins(CoinsPerRight + (fast ? SpeedBonus : 0)); }
                    res.text = fast ? "BILIS SAGOT! +" + (CoinsPerRight + SpeedBonus) + " coins" : ok ? "Right! +" + CoinsPerRight + " coins" : "Not quite. The green one is right.";
                    res.color = ok ? Green : Red;
                    src.text = "SOURCE: " + q.source;
                });
            }
            // a fast-answer hint, gone at half time
            var hint = MalolosUI.Text(round2, "FAST ANSWER = +" + SpeedBonus + " BONUS", 20, MalolosUI.TitleFont, Brown); MalolosUI.PlaceC(hint.rectTransform, 380f, 382f, 660f, 26f);   // inside the bottom of the question card
            var bgPos = tBg.rectTransform.anchoredPosition; int lastTick = -1;
            while (!done && !skipped)
            {
                tt += Time.unscaledDeltaTime;
                float left = Mathf.Max(0f, TriviaSeconds - tt);
                tfr.anchorMax = new Vector2(Mathf.Clamp01(left / TriviaSeconds), 1f);
                PistaGames.SetBorderTimer(ring, left / TriviaSeconds);
                bool hurry = left < 3f;
                tFill.color = hurry ? Red : left < TriviaSeconds * .5f ? new Color32(250, 150, 60, 255) : Gold;
                int secs = Mathf.CeilToInt(left);
                tNum.text = secs.ToString(); tNum.color = left > TriviaSeconds * .5f ? Navy : Cream;   // readable on the gold bar, then on the empty dark part
                hint.gameObject.SetActive(tt <= TriviaSeconds * .5f);
                // the last 3 seconds: a tick each second, the number throbs and the bar shakes
                if (hurry && secs != lastTick && secs > 0) { lastTick = secs; AudioManager.PlayAccent(1.5f + (3 - secs) * .15f, .35f); }
                float throb = hurry ? 1f + .3f * Mathf.Abs(Mathf.Sin(tt * Mathf.PI * 2f)) : 1f;
                tNum.rectTransform.localScale = Vector3.one * throb;
                tBg.rectTransform.anchoredPosition = bgPos + (hurry ? new Vector2(Random.Range(-3f, 3f), Random.Range(-2f, 2f)) : Vector2.zero);
                if (left <= 0f)
                {
                    // time's up: no coins, show the right answer (never a punishment beyond that)
                    done = true;
                    for (int m = 0; m < order.Count; m++) if (order[m] == 0) btns[m].color = Green;
                    res.text = "Time's up! The green one is right."; res.color = Red;
                    src.text = "SOURCE: " + q.source;
                }
                yield return null;
            }
            tBg.rectTransform.anchoredPosition = bgPos; hint.gameObject.SetActive(false);
            if (!skipped) yield return Celebrate(round2, pickedSlot >= 0 ? btns[pickedSlot] : null, gotIt, 1.8f);
        }

        Object.Destroy(go);
        if (vignette != null) Object.Destroy(vignette);
    }

    /// <summary>The cinematic backdrop: the landmark photo (cover-fit, drifting), a navy wash, a soft dark vignette. Returns the vignette texture to free.</summary>
    static Texture2D Backdrop(RectTransform canvas, ShowcasePhotoLibrary.Set set, int photo)
    {
        var holder = MalolosUI.Rect(canvas, "Backdrop"); MalolosUI.Stretch(holder); holder.SetAsFirstSibling();
        var solid = MalolosUI.Img(holder, "Base", null, Navy, true); MalolosUI.Stretch(solid.rectTransform);   // blocks taps to the game, and shows if the photo is missing
        var sprite = set.Load(Mathf.Clamp(photo, 0, set.photos.Length - 1));
        if (sprite != null)
        {
            var pic = MalolosUI.Img(holder, "Photo", sprite, Color.white); pic.raycastTarget = false;
            var fit = pic.gameObject.AddComponent<AspectRatioFitter>(); fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent; fit.aspectRatio = sprite.rect.width / sprite.rect.height;
            pic.gameObject.AddComponent<QuizBackdropDrift>();
        }
        var wash = MalolosUI.Img(holder, "Wash", null, new Color(Navy.r, Navy.g, Navy.b, .58f)); wash.raycastTarget = false; MalolosUI.Stretch(wash.rectTransform);
        const int n = 64;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
        {
            float dx = (x + .5f) / n * 2f - 1f, dy = (y + .5f) / n * 2f - 1f;
            float r = Mathf.Sqrt(dx * dx + dy * dy) / 1.414f;
            tex.SetPixel(x, y, new Color(Navy.r * .4f, Navy.g * .4f, Navy.b * .4f, Mathf.Clamp01((r - .3f) / .7f) * .8f));
        }
        tex.Apply();
        var vgo = new GameObject("Vignette", typeof(RectTransform), typeof(RawImage)); vgo.transform.SetParent(holder, false);
        MalolosUI.Stretch((RectTransform)vgo.transform);
        var vr = vgo.GetComponent<RawImage>(); vr.texture = tex; vr.raycastTarget = false;
        return tex;
    }

    /// <summary>A soft drop shadow and a thin gold edge for the cream cards, so they sit on the photo like printed cards.</summary>
    static void CardLook(Graphic g, bool gold = true)
    {
        var sh = g.gameObject.AddComponent<Shadow>(); sh.effectColor = new Color(0f, 0f, 0f, .5f); sh.effectDistance = new Vector2(0f, -9f);
        if (gold) { var ol = g.gameObject.AddComponent<Outline>(); ol.effectColor = Gold; ol.effectDistance = new Vector2(3f, -3f); }
    }

    /// <summary>22 Nov: the picked answer pops; a right one also throws festival confetti from it. Unscaled time (the game is frozen).</summary>
    static IEnumerator Celebrate(RectTransform parent, Image picked, bool right, float seconds)
    {
        var bits = new List<(RectTransform rt, Vector2 v, float spin)>();
        if (picked != null && right)
        {
            Color[] festival = { Gold, Red, Green, new Color32(80, 150, 240, 255), Cream };
            Vector2 at = picked.rectTransform.anchoredPosition;
            for (int i = 0; i < 26; i++)
            {
                var b = MalolosUI.Img(parent, "Confetti", null, festival[i % festival.Length]);
                b.raycastTarget = false;
                b.rectTransform.anchorMin = b.rectTransform.anchorMax = picked.rectTransform.anchorMin; b.rectTransform.pivot = new Vector2(.5f, .5f);
                b.rectTransform.sizeDelta = new Vector2(Random.Range(10f, 18f), Random.Range(16f, 26f));
                b.rectTransform.anchoredPosition = at + new Vector2(Random.Range(-260f, 260f), Random.Range(-20f, 20f));
                bits.Add((b.rectTransform, new Vector2(Random.Range(-220f, 220f), Random.Range(380f, 760f)), Random.Range(-540f, 540f)));
            }
        }
        float t = 0f;
        while (t < seconds)
        {
            float dt = Time.unscaledDeltaTime; t += dt;
            if (picked != null)
            {
                float u = Mathf.Clamp01(t / .35f);
                picked.rectTransform.localScale = Vector3.one * (right ? 1f + .12f * Mathf.Sin(u * Mathf.PI) : 1f);
                if (!right && t < .4f) picked.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 4f * Mathf.Sin(t * 60f) * (1f - t / .4f));   // a little "no" shake
                else picked.rectTransform.localRotation = Quaternion.identity;
            }
            for (int i = 0; i < bits.Count; i++)
            {
                var (rt, v, spin) = bits[i];
                v.y -= 1400f * dt;
                rt.anchoredPosition += v * dt;
                rt.localRotation = Quaternion.Euler(0f, 0f, rt.localEulerAngles.z + spin * dt);
                bits[i] = (rt, v, spin);
            }
            yield return null;
        }
    }
}

/// <summary>29 Nov 2026: drag one jigsaw piece with a finger or the mouse inside 'area' (the jigsaw round). onBegin returns false to refuse.</summary>
public sealed class JigsawDrag : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerDownHandler
{
    public RectTransform area; public System.Func<bool> onBegin; public System.Action onEnd;
    bool dragging; Vector2 grab;
    RectTransform Rt => (RectTransform)transform;
    bool Local(PointerEventData e, out Vector2 ap)
    {   // the pointer in the area's top-left anchored space (what MalolosUI.PlaceC uses)
        ap = default;
        if (area == null || !RectTransformUtility.ScreenPointToLocalPointInRectangle(area, e.position, e.pressEventCamera, out var local)) return false;
        var r = area.rect; ap = new Vector2(local.x - r.xMin, local.y - r.yMax); return true;
    }
    public void OnPointerDown(PointerEventData e) { }
    public void OnBeginDrag(PointerEventData e)
    {
        dragging = onBegin == null || onBegin();
        if (dragging && Local(e, out var ap)) grab = Rt.anchoredPosition - ap;
    }
    public void OnDrag(PointerEventData e) { if (dragging && Local(e, out var ap)) Rt.anchoredPosition = ap + grab * .3f; }   // the piece sits a little under the finger, centred
    public void OnEndDrag(PointerEventData e) { if (!dragging) return; dragging = false; onEnd?.Invoke(); }
}
