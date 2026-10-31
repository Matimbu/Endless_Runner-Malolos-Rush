using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace MalolosRush.EditorTools
{
    /// <summary>
    /// Plays the real flow (MainMenu, loading screen, opening cutscene, Play) with the bend test scene standing
    /// in for GamePlay. Playing the test scene on its own skips the menu, so there is no cutscene, and the
    /// parked-bus preview hides itself. Everything is put back when Play stops.
    /// </summary>
    [InitializeOnLoad]
    public static class BentTestPlay
    {
        const string TestScene = "Assets/Scenes/GamePlay_TEST_Bend_Copy.unity";
        const string MenuScene = "Assets/Scenes/MainMenu.unity";
        const string Flag = "MR_BendTestPlay";

        static BentTestPlay()
        {
            EditorApplication.playModeStateChanged += state =>
            {
                if (state == PlayModeStateChange.EnteredEditMode && SessionState.GetBool(Flag, false)) Reset();
            };
        }

        [MenuItem("Malolos Rush/World Bend/Play Full Flow With Bend Test Scene")]
        static void PlayTest()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("Stop Play first."); return; }
            var menu = AssetDatabase.LoadAssetAtPath<SceneAsset>(MenuScene);
            if (menu == null || AssetDatabase.LoadAssetAtPath<SceneAsset>(TestScene) == null) { Debug.LogError("MainMenu or the bend test scene is missing."); return; }
            SessionState.SetBool(Flag, true);
            SessionState.SetString("MR_GameplayScenePath", TestScene);
            EditorSceneManager.playModeStartScene = menu;
            EditorApplication.isPlaying = true;
        }

        [MenuItem("Malolos Rush/World Bend/Reset Play Settings")]
        static void Reset()
        {
            SessionState.SetBool(Flag, false);
            SessionState.SetString("MR_GameplayScenePath", "");
            EditorSceneManager.playModeStartScene = null;
        }
    }
}
