#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// 15 Nov 2026 (DON: "a button that I start near every landmark: Barasoain, Casa Real, Cathedral, you know what I mean").
/// One click = open GamePlay, switch on the matching "Start before ..." session preview (BarasoainSessionStart / StiSessionStart) and press Play.
/// Menu: Malolos Rush > Play Near Landmark > ...   Window: Malolos Rush > Play Near Landmark > Open Window (big buttons + quiz picker).
/// Nothing here edits the scene or builds; the session preview clears itself when Unity closes (or use "Normal start").
/// </summary>
public static class PlayNearLandmark
{
    const string GamePlayScene = "Assets/Scenes/GamePlay.unity";
    const string StiKey = "MalolosRush.Session.StartBeforeSTI";

    static void ClearAll() { BarasoainSessionStart.Disable(); SessionState.EraseBool(StiKey); }

    static void Go(System.Action enable, string label)
    {
        if (!EditorApplication.isPlaying && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;   // asks before leaving an unsaved scene
        ClearAll(); enable();
        Debug.Log("[PlayNearLandmark] Starting near " + label);
        if (EditorApplication.isPlaying) { EditorApplication.isPlaying = false; EditorApplication.update += WaitThenPlay; }
        else Begin();
    }

    static void WaitThenPlay() { if (EditorApplication.isPlaying) return; EditorApplication.update -= WaitThenPlay; Begin(); }

    static void Begin()
    {
        if (EditorSceneManager.GetActiveScene().path != GamePlayScene) EditorSceneManager.OpenScene(GamePlayScene, OpenSceneMode.Single);
        EditorApplication.isPlaying = true;
    }

    [MenuItem("Malolos Rush/Play Near Landmark/STI College (start of the run)", false, 10)] public static void Sti() => Go(StiSessionStart.Enable, "STI College");
    [MenuItem("Malolos Rush/Play Near Landmark/Barasoain Church", false, 11)] public static void Barasoain() => Go(BarasoainSessionStart.Enable, "Barasoain Church");
    [MenuItem("Malolos Rush/Play Near Landmark/Casa Real", false, 12)] public static void CasaReal() => Go(BarasoainSessionStart.EnableCasa, "Casa Real");
    [MenuItem("Malolos Rush/Play Near Landmark/Malolos Cathedral", false, 13)] public static void Cathedral() => Go(BarasoainSessionStart.EnableCathedral, "Malolos Cathedral");
    [MenuItem("Malolos Rush/Play Near Landmark/Bahay Paaralan ng Kababaihan", false, 14)] public static void Women() => Go(BarasoainSessionStart.EnableWomen, "Bahay Paaralan");
    [MenuItem("Malolos Rush/Play Near Landmark/Bautista House", false, 15)] public static void Bautista() => Go(BarasoainSessionStart.EnableBautista, "Bautista House");
    [MenuItem("Malolos Rush/Play Near Landmark/Normal start (from the beginning)", false, 30)] public static void Normal() => Go(() => { }, "the normal start");

    // ---- which showcase quiz question comes next (Barasoain has them so far) ----
    const string QuizKey = "ShowcaseQuiz_barasoain";   // position in the rotation: 0 = jigsaw, 1 = trivia, 2 = next photo's jigsaw, ... looping (the tap-the-photo question was removed)
    [MenuItem("Malolos Rush/Showcase Quiz/Next question = Jigsaw (9 pieces, 5 s)", false, 51)] public static void QuizJigsaw() => SetQuiz(0, "jigsaw");
    [MenuItem("Malolos Rush/Showcase Quiz/Next question = Trivia", false, 52)] public static void QuizTrivia() => SetQuiz(1, "trivia");
    [MenuItem("Malolos Rush/Showcase Quiz/Reset the rotation", false, 60)] public static void QuizReset() { PlayerPrefs.DeleteKey(QuizKey); PlayerPrefs.Save(); Debug.Log("[Showcase Quiz] Rotation reset: the next showcase asks the first question."); }
    static void SetQuiz(int position, string name) { PlayerPrefs.SetInt(QuizKey, position); PlayerPrefs.Save(); Debug.Log("[Showcase Quiz] The next Barasoain showcase asks: " + name + " (then it carries on through the rotation)."); }

    [MenuItem("Malolos Rush/Play Near Landmark/Open Window (big buttons)", false, 0)]
    public static void OpenWindow() => PlayNearWindow.Open();
}

public class PlayNearWindow : EditorWindow
{
    public static void Open() { var w = GetWindow<PlayNearWindow>("Play Near"); w.minSize = new Vector2(260, 420); w.Show(); }

    void OnGUI()
    {
        GUILayout.Space(6);
        GUILayout.Label("PLAY NEAR A LANDMARK", EditorStyles.boldLabel);
        GUILayout.Label("One click opens GamePlay, jumps to about 35 m before the showcase, and presses Play.", EditorStyles.wordWrappedMiniLabel);
        GUILayout.Space(6);
        Big("STI College (start of the run)", PlayNearLandmark.Sti);
        Big("Barasoain Church", PlayNearLandmark.Barasoain);
        Big("Casa Real", PlayNearLandmark.CasaReal);
        Big("Malolos Cathedral", PlayNearLandmark.Cathedral);
        Big("Bahay Paaralan ng Kababaihan", PlayNearLandmark.Women);
        Big("Bautista House", PlayNearLandmark.Bautista);
        GUILayout.Space(4);
        if (GUILayout.Button("Normal start (from the beginning)", GUILayout.Height(26))) PlayNearLandmark.Normal();
        GUILayout.Space(10);
        GUILayout.Label("NEXT SHOWCASE QUIZ QUESTION (Barasoain)", EditorStyles.boldLabel);
        using (new GUILayout.HorizontalScope())
        {
            if (GUILayout.Button("Jigsaw", GUILayout.Height(26))) PlayNearLandmark.QuizJigsaw();
            if (GUILayout.Button("Trivia", GUILayout.Height(26))) PlayNearLandmark.QuizTrivia();
        }
        if (GUILayout.Button("Reset the rotation", GUILayout.Height(22))) PlayNearLandmark.QuizReset();
        GUILayout.Space(6);
        GUILayout.Label("Only Barasoain has the photo quiz so far; the other landmarks play the normal showcase.", EditorStyles.wordWrappedMiniLabel);
    }

    static void Big(string label, System.Action go) { if (GUILayout.Button(label, GUILayout.Height(34))) go(); }
}
#endif
