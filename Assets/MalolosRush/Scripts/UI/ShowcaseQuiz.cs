using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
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
            if (k < set.photos.Length) { if (IncludeTapPhotoPuzzle) pool.Add((0, k)); pool.Add((1, k)); }
            if (k < set.quiz.Length) pool.Add((2, k));
        }
        string rotKey = "ShowcaseQuiz_" + set.key;
        int pos = Mathf.Abs(PlayerPrefs.GetInt(rotKey, 0)) % pool.Count;
        PlayerPrefs.SetInt(rotKey, (pos + 1) % pool.Count);
        var pickedQuestion = pool[pos];
        bool isPuzzle = pickedQuestion.kind == 0, isJigsaw = pickedQuestion.kind == 1;

        var dim = MalolosUI.Img(design, "Dim", null, new Color(Navy.r, Navy.g, Navy.b, 1f), true);   // fully solid: nothing of the old showcase card or the HUD may show through
        MalolosUI.PlaceC(dim.rectTransform, 380f, h * .5f, 760f + bleed * 2f + 40f, h + 400f);
        var head = MalolosUI.Text(design, "QUICK QUIZ", 44, MalolosUI.TitleFont, Cream); MalolosUI.PlaceC(head.rectTransform, 380f, 60f, 520f, 56f);
        var sub = MalolosUI.Text(design, set.landmark, 20, MalolosUI.BodyFont, Gold); MalolosUI.PlaceC(sub.rectTransform, 380f, 106f, 520f, 28f);
        var skip = MalolosUI.Img(design, "Skip", MalolosUI.Rounded, new Color32(60, 70, 92, 255), true); MalolosUI.PlaceC(skip.rectTransform, 668f, 60f, 150f, 54f);
        var sk = MalolosUI.Text(skip.transform, "SKIP", 24, MalolosUI.TitleFont, Cream); MalolosUI.PlaceC(sk.rectTransform, 75f, 27f, 140f, 40f);
        MalolosUI.Clickable(skip, () => skipped = true);

        // ---------------------------------------------------- the puzzle question (tap the photo that matches the clue)
        if (isPuzzle)
        {
        var round1 = MalolosUI.Rect(design, "Puzzle"); MalolosUI.Stretch(round1);
        int target = pickedQuestion.index;
        var clueCard = MalolosUI.Img(round1, "ClueCard", MalolosUI.Rounded, Cream); MalolosUI.PlaceC(clueCard.rectTransform, 380f, 215f, 700f, 140f);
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
            var jcard = MalolosUI.Img(round3, "ClueCard", MalolosUI.Rounded, Cream); MalolosUI.PlaceC(jcard.rectTransform, 380f, 200f, 700f, 120f);
            var jk = MalolosUI.Text(jcard.transform, "BUILD THE PHOTO IN " + Mathf.RoundToInt(JigsawSeconds) + " SECONDS", 22, MalolosUI.TitleFont, Brown); MalolosUI.PlaceC(jk.rectTransform, 350f, 34f, 660f, 30f);
            var jt = MalolosUI.Text(jcard.transform, "Tap two pieces to swap them", 27, MalolosUI.BodyFont, Ink); jt.fontStyle = FontStyles.Bold; MalolosUI.PlaceC(jt.rectTransform, 350f, 82f, 660f, 40f);
            var barBg = MalolosUI.Img(round3, "BarBg", MalolosUI.Rounded, new Color32(60, 70, 92, 255)); MalolosUI.PlaceC(barBg.rectTransform, 380f, 298f, 660f, 28f);
            var fill = MalolosUI.Img(barBg.transform, "Fill", MalolosUI.Rounded, Gold); var fr = fill.rectTransform; fr.anchorMin = Vector2.zero; fr.anchorMax = Vector2.one; fr.offsetMin = fr.offsetMax = Vector2.zero;

            Texture tex = sprite.texture; Rect sr = sprite.rect;
            float aspect = sr.width / sr.height; float boardW = aspect > 1f ? 660f : 400f, boardH = boardW / aspect;
            float tw = boardW / 3f, th = boardH / 3f, left = 380f - boardW * .5f, top = 350f + 16f;
            int[] piece = new int[9]; for (int i = 0; i < 9; i++) piece[i] = i;
            // shuffle with a few swaps of different pairs; never start solved
            var free = new List<int>(); for (int i = 0; i < 9; i++) free.Add(i);
            for (int s = 0; s < JigsawSwaps && free.Count >= 2; s++)
            {
                int a = free[Random.Range(0, free.Count)]; free.Remove(a); int b = free[Random.Range(0, free.Count)]; free.Remove(b);
                (piece[a], piece[b]) = (piece[b], piece[a]);
            }
            Rect UV(int pc) { float cw = sr.width / 3f, ch = sr.height / 3f; int c = pc % 3, r = pc / 3; return new Rect((sr.x + c * cw) / tex.width, (sr.y + (2 - r) * ch) / tex.height, cw / tex.width, ch / tex.height); }
            var tiles = new RawImage[9]; var tframes = new Image[9];
            int selected = -1; bool built = false, finished = false;
            for (int p = 0; p < 9; p++)
            {
                float cx = left + (p % 3 + .5f) * tw, cy = top + (p / 3 + .5f) * th;
                var fr2 = MalolosUI.Img(round3, "TileFrame" + p, null, new Color(Gold.r, Gold.g, Gold.b, 0f)); MalolosUI.PlaceC(fr2.rectTransform, cx, cy, tw + 2f, th + 2f); tframes[p] = fr2;
                var trt = MalolosUI.Rect(round3, "Tile" + p); MalolosUI.PlaceC(trt, cx, cy, tw - 6f, th - 6f);
                var ri = trt.gameObject.AddComponent<RawImage>(); ri.texture = tex; ri.uvRect = UV(piece[p]); tiles[p] = ri;
                int pp = p;
                MalolosUI.Clickable(ri, () =>
                {
                    if (finished) return;
                    if (selected < 0) { selected = pp; tframes[pp].color = Gold; return; }
                    if (selected == pp) { tframes[pp].color = new Color(Gold.r, Gold.g, Gold.b, 0f); selected = -1; return; }
                    (piece[selected], piece[pp]) = (piece[pp], piece[selected]);
                    tiles[selected].uvRect = UV(piece[selected]); tiles[pp].uvRect = UV(piece[pp]);
                    tframes[selected].color = new Color(Gold.r, Gold.g, Gold.b, 0f); selected = -1;
                    bool all = true; for (int i = 0; i < 9; i++) if (piece[i] != i) all = false;
                    if (all) { built = true; finished = true; }
                });
            }
            var jtoast = MalolosUI.Text(round3, "", 38, MalolosUI.TitleFont, Gold); MalolosUI.PlaceC(jtoast.rectTransform, 380f, top + boardH + 56f, 700f, 52f);
            var jfact = MalolosUI.Text(round3, "", 22, MalolosUI.BodyFont, Cream); jfact.textWrappingMode = TextWrappingModes.Normal; MalolosUI.PlaceC(jfact.rectTransform, 380f, top + boardH + 150f, 680f, 90f);
            var jsrc = MalolosUI.Text(round3, "", 14, MalolosUI.BodyFont, new Color32(170, 180, 195, 255)); jsrc.textWrappingMode = TextWrappingModes.Normal; MalolosUI.PlaceC(jsrc.rectTransform, 380f, top + boardH + 222f, 680f, 40f);

            // a short look at the shuffled photo, then the 5 seconds start
            yield return new WaitForSecondsRealtime(.5f);
            float t = 0f;
            while (!finished && !skipped && t < JigsawSeconds)
            {
                t += Time.unscaledDeltaTime;
                fr.anchorMax = new Vector2(Mathf.Clamp01(1f - t / JigsawSeconds), 1f);
                fill.color = t > JigsawSeconds * .66f ? Red : Gold;
                yield return null;
            }
            if (!skipped)
            {
                finished = true;
                for (int i = 0; i < 9; i++) { piece[i] = i; tiles[i].uvRect = UV(i); tframes[i].color = new Color(Gold.r, Gold.g, Gold.b, 0f); }
                if (built) { right++; GameManager.Instance?.AddCoins(CoinsPerJigsaw); }
                jtoast.text = built ? "Built it! +" + CoinsPerJigsaw + " coins" : "Time's up! Here it is.";
                jtoast.color = built ? Green : Red;
                jfact.text = photo.label + ": " + photo.fact; jsrc.text = "SOURCE: " + photo.source;
                yield return new WaitForSecondsRealtime(2.2f);
            }
            Object.Destroy(round3.gameObject);
        }

        // ---------------------------------------------------- the trivia question (multiple choice)
        if (!isPuzzle && !isJigsaw && !skipped)
        {
            var round2 = MalolosUI.Rect(design, "Trivia"); MalolosUI.Stretch(round2);
            var q = set.quiz[pickedQuestion.index];
            var qCard = MalolosUI.Img(round2, "QuestionCard", MalolosUI.Rounded, Cream); MalolosUI.PlaceC(qCard.rectTransform, 380f, 270f, 700f, 270f);
            var qk = MalolosUI.Text(qCard.transform, "TRIVIA", 20, MalolosUI.TitleFont, Brown); MalolosUI.PlaceC(qk.rectTransform, 350f, 30f, 660f, 28f);
            var qt = MalolosUI.Text(qCard.transform, q.question, 32, MalolosUI.BodyFont, Ink); qt.textWrappingMode = TextWrappingModes.Normal; qt.fontStyle = FontStyles.Bold;
            MalolosUI.PlaceC(qt.rectTransform, 350f, 150f, 650f, 190f);

            // the first answer in the data is the right one; shuffle the order shown
            var order = new List<int>(); for (int i = 0; i < q.answers.Length; i++) order.Add(i);
            for (int i = order.Count - 1; i > 0; i--) { int j = Random.Range(0, i + 1); (order[i], order[j]) = (order[j], order[i]); }
            var btns = new Image[order.Count];
            var res = MalolosUI.Text(round2, "", 34, MalolosUI.TitleFont, Gold); MalolosUI.PlaceC(res.rectTransform, 380f, 1010f, 700f, 50f);
            var src = MalolosUI.Text(round2, "", 16, MalolosUI.BodyFont, new Color32(170, 180, 195, 255)); src.textWrappingMode = TextWrappingModes.Normal; MalolosUI.PlaceC(src.rectTransform, 380f, 1070f, 680f, 50f);
            bool done = false;
            for (int k = 0; k < order.Count; k++)
            {
                int answerIndex = order[k], slot = k;
                var b = MalolosUI.Img(round2, "Choice" + k, MalolosUI.Rounded, Cream, true); MalolosUI.PlaceC(b.rectTransform, 380f, 520f + k * 140f, 660f, 112f); btns[k] = b;
                var bt = MalolosUI.Text(b.transform, q.answers[answerIndex], 30, MalolosUI.BodyFont, Ink); bt.textWrappingMode = TextWrappingModes.Normal; MalolosUI.PlaceC(bt.rectTransform, 330f, 56f, 600f, 100f);
                MalolosUI.Clickable(b, () =>
                {
                    if (done) return;
                    done = true;
                    bool ok = answerIndex == 0;
                    btns[slot].color = ok ? Green : Red;
                    if (!ok) for (int m = 0; m < order.Count; m++) if (order[m] == 0) btns[m].color = Green;
                    if (ok) { right++; GameManager.Instance?.AddCoins(CoinsPerRight); }
                    res.text = ok ? "Right! +" + CoinsPerRight + " coins" : "Not quite. The green one is right.";
                    res.color = ok ? Green : Red;
                    src.text = "SOURCE: " + q.source;
                });
            }
            while (!done && !skipped) yield return null;
            if (!skipped) yield return new WaitForSecondsRealtime(1.8f);
        }

        Object.Destroy(go);
    }
}
