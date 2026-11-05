using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Teach-first, three-choice Takbo quiz. Saving and rewards remain in GameManager.</summary>
public sealed class RelicQuizCard : MonoBehaviour
{
    public const float QuestionDuration = 15f;
    private RelicRunProgress progress;
    private RectTransform card, continueRoot, timerRoot, timerFill;
    private TMP_Text heading, prompt, feedback, explanation, timerLabel;
    private readonly Button[] buttons = new Button[RelicSetDefinition.QuizChoiceCount];
    private readonly Image[] faces = new Image[RelicSetDefinition.QuizChoiceCount];
    private readonly Image[] edges = new Image[RelicSetDefinition.QuizChoiceCount];
    private float recapRemaining;
    private int teachingFact = -1, displayedSeconds = -1;
    private bool applicationPaused, applicationFocused = true, skipNextTick;
    private string correctionFacts;

    public RelicSetDefinition.QuizQuestion Question { get; private set; }
    public bool IsTeaching { get; private set; }
    public bool IsAnswered { get; private set; }
    public bool IsCorrect { get; private set; }
    public bool IsFinished { get; private set; }
    public bool TimedOut { get; private set; }
    public bool IsRelaxed { get; private set; }
    public float TimeRemaining { get; private set; } = QuestionDuration;
    public int SelectedChoice { get; private set; } = -1;
    public int TeachingFactIndex => teachingFact;

    public static RelicQuizCard Show(Canvas canvas, RelicRunProgress run) => Create(canvas, run, QuizSettings.Relaxed);

#if UNITY_EDITOR
    // Display-only previews never write preferences or grant rewards.
    public static RelicQuizCard Preview(Canvas canvas, RelicRunProgress run, bool relaxed)
        => Create(canvas, run, relaxed);
    public void PreviewTimeout() { if (!IsTeaching && !IsAnswered) ResolveAnswer(-1, true); }
#endif

    private static RelicQuizCard Create(Canvas canvas, RelicRunProgress run, bool relaxed)
    {
        if (canvas == null || run == null || !run.IsComplete || run.QuizResolved || run.Definition == null) return null;
        var eligible = new List<RelicSetDefinition.QuizQuestion>();
        foreach (var q in run.Definition.quizQuestions ?? new RelicSetDefinition.QuizQuestion[0])
            if (q != null && q.IsConfigured(run.Definition)) eligible.Add(q);
        if (eligible.Count == 0)
        {
            Debug.LogWarning("[RelicQuiz] Completed set has no valid question; finish without quiz bonus.");
            return null;
        }
        var root = new GameObject("RelicQuizOverlay", typeof(RectTransform), typeof(Image));
        root.transform.SetParent(canvas.rootCanvas.transform, false);
        MalolosUI.Stretch((RectTransform)root.transform);
        root.GetComponent<Image>().color = new Color(.03f, .06f, .15f, .78f);
        root.GetComponent<Image>().raycastTarget = true;
        root.transform.SetAsLastSibling();
        var ui = root.AddComponent<RelicQuizCard>();
        ui.progress = run;
        ui.Question = eligible[Random.Range(0, eligible.Count)];
        ui.IsRelaxed = relaxed;
        var facts = new StringBuilder();
        for (int i = 0; i < RelicSetDefinition.PieceCount; i++)
            if (ui.Question.RequiresFact(i))
            {
                if (facts.Length > 0) facts.Append('\n');
                facts.Append(run.Definition.GetFact(i).text);
            }
        ui.correctionFacts = facts.ToString();
        ui.Build();
        ui.TeachNextFactOrShowQuestion();
        return ui;
    }

    private bool AllFactsPresented()
    {
        for (int i = 0; i < RelicSetDefinition.PieceCount; i++)
            if (Question.RequiresFact(i) && !progress.HasSeenFact(i)) return false;
        return true;
    }

    private void Build()
    {
        var design = MalolosUI.DesignRoot((RectTransform)transform, "Quiz", out float height);
        card = MalolosUI.Card(design, "QuestionCard", MalolosUI.Cream, out var paper);
        MalolosUI.PlaceC(card, 380, height / 2, 650, 1240);
        float safeHeight = Screen.height > 0 ? Screen.safeArea.height / Screen.height * height : height;
        card.localScale = Vector3.one * Mathf.Clamp((safeHeight - 100) / 1300, .25f, 1f);

        var tag = MalolosUI.Chunky(card, "Header", MalolosUI.Red, MalolosUI.RedDark, out var tagFace);
        MalolosUI.PlaceC(tag, 325, 0, 598, 90).localEulerAngles = new Vector3(0, 0, -1.5f);
        heading = MalolosUI.Outlined(MalolosUI.Text(tagFace, "RELIC SET COMPLETE!", 50, MalolosUI.TitleFont, Color.white), .25f, .8f);
        MalolosUI.Fill(heading);
        Label(paper, progress.Definition.landmarkName, 325, 85, 580, 48, 36, MalolosUI.TitleFont, MalolosUI.Ink);
        bool verify = Question.reviewStatus == RelicSetDefinition.ReviewStatus.Verify;
        for (int i = 0; i < RelicSetDefinition.PieceCount; i++)
            if (Question.RequiresFact(i) && progress.Definition.GetFact(i).reviewStatus == RelicSetDefinition.ReviewStatus.Verify) verify = true;
        Label(paper, verify ? "VERIFY - TEST CONTENT" : "MALOLOS HISTORY", 325, 130, 580, 34, 24, MalolosUI.TitleFont, MalolosUI.OrangeDark);
        prompt = Label(paper, "", 325, 245, 572, 166, 42, MalolosUI.TitleFont, MalolosUI.Ink);
        prompt.enableAutoSizing = true; prompt.fontSizeMin = 33; prompt.fontSizeMax = 42;

        timerRoot = MalolosUI.Rect(paper, "QuizTimer");
        MalolosUI.PlaceC(timerRoot, 325, 360, 560, 64);
        timerLabel = Label(timerRoot, "", 280, 15, 550, 34, 28, MalolosUI.TitleFont, MalolosUI.SkyDark);
        var track = MalolosUI.Img(timerRoot, "Track", MalolosUI.Rounded, MalolosUI.Slate).rectTransform;
        MalolosUI.PlaceC(track, 280, 50, 548, 16);
        timerFill = MalolosUI.Img(track, "Fill", MalolosUI.Rounded, MalolosUI.Yellow).rectTransform;
        MalolosUI.Stretch(timerFill);
        track.gameObject.SetActive(!IsRelaxed);

        for (int i = 0; i < buttons.Length; i++)
        {
            int index = i;
            var choice = MalolosUI.Chunky(paper, "Choice_" + i, MalolosUI.Sky, MalolosUI.SkyDark,
                out var face, 7, 4, () => TryAnswer(index), false);
            MalolosUI.PlaceC(choice, 325, 460 + 148 * i, 568, 122);
            buttons[i] = choice.GetComponent<Button>();
            faces[i] = face.GetComponent<Image>();
            edges[i] = choice.Find("Edge").GetComponent<Image>();
            var text = MalolosUI.Outlined(MalolosUI.Text(face, ((char)('A' + i)) + ".  " + Question.choices[i],
                37, MalolosUI.TitleFont, Color.white), .22f, .6f);
            MalolosUI.Fill(text, 16, 16);
            text.textWrappingMode = TextWrappingModes.Normal;
            text.enableAutoSizing = true; text.fontSizeMin = 27; text.fontSizeMax = 37;
        }
        feedback = Label(paper, "CHOOSE YOUR ANSWER", 325, 870, 578, 86, 37, MalolosUI.TitleFont, MalolosUI.SkyDark);
        feedback.enableAutoSizing = true; feedback.fontSizeMin = 30; feedback.fontSizeMax = 37;
        explanation = Label(paper, "", 325, 1002, 572, 170, 28, MalolosUI.BodyFont, MalolosUI.Ink);
        explanation.enableAutoSizing = true; explanation.fontSizeMin = 24; explanation.fontSizeMax = 28;
        continueRoot = MalolosUI.Chunky(paper, "Continue", MalolosUI.Green, MalolosUI.GreenDark,
            out var continueFace, 8, 4, () => ContinueAfterAnswer());
        MalolosUI.PlaceC(continueRoot, 325, 1175, 470, 90);
        MalolosUI.Fill(MalolosUI.Outlined(MalolosUI.Text(continueFace, "CONTINUE", 44, MalolosUI.TitleFont, Color.white), .24f, .7f));
        continueRoot.gameObject.SetActive(false);
    }

    private static TMP_Text Label(Transform parent, string text, float x, float y, float width, float height,
        float size, TMP_FontAsset font, Color color)
    {
        var t = MalolosUI.Text(parent, text, size, font, color);
        MalolosUI.PlaceC(t.rectTransform, x, y, width, height);
        t.textWrappingMode = TextWrappingModes.Normal;
        return t;
    }

    private void TeachNextFactOrShowQuestion()
    {
        for (int i = 0; i < RelicSetDefinition.PieceCount; i++)
        {
            if (!Question.RequiresFact(i) || progress.HasSeenFact(i)) continue;
            teachingFact = i;
            IsTeaching = true;
            recapRemaining = 2f;
            card.sizeDelta = new Vector2(650, 510);
            heading.text = "REMEMBER THIS";
            prompt.text = progress.Definition.GetFact(i).text;
            MalolosUI.PlaceC(prompt.rectTransform, 325, 270, 572, 190);
            feedback.text = "A MOMENT IN HISTORY";
            MalolosUI.PlaceC(feedback.rectTransform, 325, 445, 578, 60);
            explanation.gameObject.SetActive(false);
            timerRoot.gameObject.SetActive(false);
            foreach (var button in buttons) button.gameObject.SetActive(false);
            return;
        }
        teachingFact = -1;
        IsTeaching = false;
        card.sizeDelta = new Vector2(650, 1240);
        heading.text = "RELIC SET COMPLETE!";
        prompt.text = Question.prompt;
        MalolosUI.PlaceC(prompt.rectTransform, 325, 245, 572, 166);
        feedback.text = "CHOOSE YOUR ANSWER";
        MalolosUI.PlaceC(feedback.rectTransform, 325, 870, 578, 86);
        explanation.gameObject.SetActive(true);
        timerRoot.gameObject.SetActive(true);
        foreach (var button in buttons) button.gameObject.SetActive(true);
        UpdateTimerVisual();
        skipNextTick = true;
    }

    private void OnApplicationPause(bool paused) { applicationPaused = paused; skipNextTick = true; }
    private void OnApplicationFocus(bool focused) { applicationFocused = focused; skipNextTick = true; }

    private void Update()
    {
        if (applicationPaused || !applicationFocused || IsAnswered || IsFinished) return;
        if (skipNextTick) { skipNextTick = false; return; }
        if (IsTeaching)
        {
            recapRemaining -= Mathf.Min(Time.unscaledDeltaTime, .1f);
            if (recapRemaining > 0f) return;
            progress.RecordFactPresented(teachingFact);
            TeachNextFactOrShowQuestion();
            return;
        }
        if (IsRelaxed) return;
        TimeRemaining = Mathf.Max(0f, TimeRemaining - Time.unscaledDeltaTime);
        UpdateTimerVisual();
        if (TimeRemaining <= 0f) ResolveAnswer(-1, true);
    }

    private void UpdateTimerVisual()
    {
        timerFill.anchorMax = new Vector2(TimeRemaining / QuestionDuration, 1);
        if (IsRelaxed) { timerLabel.text = "RELAXED MODE - NO TIMER"; return; }
        int seconds = Mathf.CeilToInt(TimeRemaining);
        if (seconds == displayedSeconds) return;
        displayedSeconds = seconds;
        timerLabel.SetText("{0:0}s TO ANSWER", seconds);
        timerLabel.color = seconds <= 5 ? MalolosUI.RedDark : MalolosUI.SkyDark;
    }

    public bool TryAnswer(int choice)
    {
        if (applicationPaused || !applicationFocused || IsTeaching || IsAnswered || IsFinished
            || choice < 0 || choice >= buttons.Length || !AllFactsPresented()) return false;
        if (!IsRelaxed && TimeRemaining <= 0f) { ResolveAnswer(-1, true); return false; }
        ResolveAnswer(choice, false);
        return true;
    }

    private void ResolveAnswer(int choice, bool timeout)
    {
        if (IsTeaching || IsAnswered || IsFinished || !AllFactsPresented()) return;
        SelectedChoice = choice;
        TimedOut = timeout;
        if (timeout) { TimeRemaining = 0f; UpdateTimerVisual(); }
        IsAnswered = true;
        IsCorrect = !timeout && choice == Question.correctChoice;
        for (int i = 0; i < buttons.Length; i++)
        {
            buttons[i].interactable = false;
            Color color = i == Question.correctChoice ? MalolosUI.Green : i == choice ? MalolosUI.Red : MalolosUI.GreyDark;
            faces[i].color = color;
            edges[i].color = Color.Lerp(color, MalolosUI.Ink, .35f);
        }
        feedback.text = IsCorrect ? "ALBUM ENTRY UNLOCKED!\n+" + GameManager.QuizCorrectBonus + " SCORE  /  +1 HERITAGE RELIC (FIRST PASS)"
            : timeout ? "TIME'S UP!\nCOLLECT THE SET NEXT RUN" : "COLLECT THE SET\nAGAIN NEXT RUN!";
        feedback.color = IsCorrect ? MalolosUI.GreenDark : MalolosUI.RedDark;
        explanation.text = correctionFacts;
        continueRoot.gameObject.SetActive(true);
    }

    public bool ContinueAfterAnswer()
    {
        if (!IsAnswered || IsFinished) return false;
        IsFinished = true;
        return true;
    }
}
