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
            if (k < set.photos.Length) { if (IncludeTapPhotoPuzzle) pool.Add((0, k)); pool.Add((1, k)); }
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
            var tiles = new RawImage[9]; var tframes = new Image[9]; var holders = new RectTransform[9]; var tshadows = new Image[9];
            int selected = -1; bool built = false, finished = false;
            // 22 Nov (DON: "can the puzzle image be better design than the in-game one"): the board is a framed postcard, not a raw screenshot grid:
            // a cream card with a shadow, a gold line around the photo, a navy "cut" between rounded pieces with their own shadows, a warm print tone,
            // a small MALOLOS postmark and a caption. The picked piece lifts. When it is built the cuts close and the photo becomes whole.
            const float Pad = 20f, CapH = 46f, Gap = 6f;
            float boardCy = top + boardH * .5f, cardCy = boardCy + CapH * .5f, cardW = boardW + Pad * 2f, cardH = boardH + Pad * 2f + CapH;
            var cardShadow = MalolosUI.Img(round3, "PostcardShadow", MalolosUI.Rounded, new Color(0f, 0f, 0f, .45f)); MalolosUI.PlaceC(cardShadow.rectTransform, 386f, cardCy + 12f, cardW, cardH);
            var post = MalolosUI.Img(round3, "Postcard", MalolosUI.Rounded, Cream); MalolosUI.PlaceC(post.rectTransform, 380f, cardCy, cardW, cardH);
            var goldLine = MalolosUI.Img(round3, "GoldLine", null, Gold); MalolosUI.PlaceC(goldLine.rectTransform, 380f, boardCy, boardW + 8f, boardH + 8f);
            var grout = MalolosUI.Img(round3, "Cuts", null, Navy); MalolosUI.PlaceC(grout.rectTransform, 380f, boardCy, boardW + 2f, boardH + 2f);
            var cap = MalolosUI.Text(round3, set.landmark.ToUpperInvariant() + "  ·  MALOLOS, BULACAN", 19, MalolosUI.TitleFont, Brown); MalolosUI.PlaceC(cap.rectTransform, 380f, top + boardH + Pad + CapH * .5f - 6f, boardW, 30f);
            cap.characterSpacing = 4f;
            Color warm = new Color32(255, 244, 226, 255);
            for (int p = 0; p < 9; p++)
            {
                float cx = left + (p % 3 + .5f) * tw, cy = top + (p / 3 + .5f) * th;
                var fr2 = MalolosUI.Img(round3, "TileFrame" + p, MalolosUI.Rounded, new Color(Gold.r, Gold.g, Gold.b, 0f)); MalolosUI.PlaceC(fr2.rectTransform, cx, cy, tw + 8f, th + 8f); tframes[p] = fr2;
                var tsh = MalolosUI.Img(round3, "TileShadow" + p, MalolosUI.Rounded, new Color(0f, 0f, 0f, .5f)); MalolosUI.PlaceC(tsh.rectTransform, cx, cy + 4f, tw - Gap, th - Gap); tshadows[p] = tsh;
                var hold = MalolosUI.Img(round3, "Tile" + p, MalolosUI.Rounded, Color.white); MalolosUI.PlaceC(hold.rectTransform, cx, cy, tw - Gap, th - Gap);
                hold.gameObject.AddComponent<Mask>().showMaskGraphic = false; holders[p] = hold.rectTransform;
                var pic = new GameObject("Pic", typeof(RectTransform), typeof(RawImage)); pic.transform.SetParent(hold.transform, false); MalolosUI.Stretch((RectTransform)pic.transform);
                var ri = pic.GetComponent<RawImage>(); ri.texture = tex; ri.uvRect = UV(piece[p]); ri.color = warm; tiles[p] = ri;
                int pp = p;
                MalolosUI.Clickable(ri, () =>
                {
                    if (finished) return;
                    if (selected < 0) { selected = pp; Lift(pp, true); return; }
                    if (selected == pp) { Lift(pp, false); selected = -1; return; }
                    (piece[selected], piece[pp]) = (piece[pp], piece[selected]);
                    tiles[selected].uvRect = UV(piece[selected]); tiles[pp].uvRect = UV(piece[pp]);
                    Lift(selected, false); selected = -1;
                    bool all = true; for (int i = 0; i < 9; i++) if (piece[i] != i) all = false;
                    if (all) { built = true; finished = true; }
                });
            }
            void Lift(int i, bool on)
            {
                tframes[i].color = new Color(Gold.r, Gold.g, Gold.b, on ? 1f : 0f);
                holders[i].localScale = tframes[i].rectTransform.localScale = Vector3.one * (on ? 1.07f : 1f);
                tshadows[i].rectTransform.anchoredPosition += new Vector2(0f, on ? -6f : 6f);
            }
            // the postmark: a small tilted red-ink stamp on the card's top right corner
            var pm = MalolosUI.Img(round3, "Postmark", MalolosUI.Rounded, new Color(Cream.r, Cream.g, Cream.b, .92f)); MalolosUI.PlaceC(pm.rectTransform, 380f + boardW * .5f - 70f, top - 6f, 150f, 42f);
            pm.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -8f); pm.raycastTarget = false;
            var pmo = pm.gameObject.AddComponent<Outline>(); pmo.effectColor = Red; pmo.effectDistance = new Vector2(3f, -3f);
            var pmt = MalolosUI.Text(pm.transform, "MALOLOS", 22, MalolosUI.TitleFont, new Color32(198, 40, 40, 255)); MalolosUI.PlaceC(pmt.rectTransform, 75f, 21f, 140f, 36f); pmt.raycastTarget = false;
            float below = top + boardH + Pad + CapH;
            var jtoast = MalolosUI.Text(round3, "", 38, MalolosUI.TitleFont, Gold); MalolosUI.PlaceC(jtoast.rectTransform, 380f, below + 44f, 700f, 52f);
            var jfact = MalolosUI.Text(round3, "", 22, MalolosUI.BodyFont, Cream); jfact.textWrappingMode = TextWrappingModes.Normal; MalolosUI.PlaceC(jfact.rectTransform, 380f, below + 132f, 680f, 90f);
            var jsrc = MalolosUI.Text(round3, "", 14, MalolosUI.BodyFont, new Color32(190, 198, 210, 255)); jsrc.textWrappingMode = TextWrappingModes.Normal; MalolosUI.PlaceC(jsrc.rectTransform, 380f, below + 200f, 680f, 40f);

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
                for (int i = 0; i < 9; i++)
                {
                    piece[i] = i; tiles[i].uvRect = UV(i); tframes[i].color = new Color(Gold.r, Gold.g, Gold.b, 0f);
                    // the cuts close: whole photo, square pieces, no shadows
                    holders[i].localScale = Vector3.one; holders[i].sizeDelta = new Vector2(tw, th); holders[i].GetComponent<Image>().sprite = null; tshadows[i].enabled = false;
                }
                grout.enabled = false;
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
            var qCard = MalolosUI.Img(round2, "QuestionCard", MalolosUI.Rounded, Cream); MalolosUI.PlaceC(qCard.rectTransform, 380f, 270f, 700f, 270f); CardLook(qCard);
            var qk = MalolosUI.Text(qCard.transform, "TRIVIA", 20, MalolosUI.TitleFont, Brown); MalolosUI.PlaceC(qk.rectTransform, 350f, 30f, 660f, 28f);
            // the timer bar under the question card, like the jigsaw's, with the seconds left on it
            var tBg = MalolosUI.Img(round2, "TimerBg", MalolosUI.Rounded, new Color32(24, 32, 50, 235)); MalolosUI.PlaceC(tBg.rectTransform, 380f, 432f, 660f, 28f);
            var tOl = tBg.gameObject.AddComponent<Outline>(); tOl.effectColor = new Color(Cream.r, Cream.g, Cream.b, .35f); tOl.effectDistance = new Vector2(2f, -2f);
            var tFill = MalolosUI.Img(tBg.transform, "Fill", MalolosUI.Rounded, Gold); var tfr = tFill.rectTransform; tfr.anchorMin = Vector2.zero; tfr.anchorMax = Vector2.one; tfr.offsetMin = tfr.offsetMax = Vector2.zero;
            var tNum = MalolosUI.Text(tBg.transform, Mathf.CeilToInt(TriviaSeconds).ToString(), 22, MalolosUI.TitleFont, Cream); MalolosUI.PlaceC(tNum.rectTransform, 330f, 14f, 120f, 28f);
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
