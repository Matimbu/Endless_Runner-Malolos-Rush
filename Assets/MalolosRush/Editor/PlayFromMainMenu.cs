using UnityEditor;
using UnityEditor.SceneManagement;

/// <summary>Pressing Play in the Editor always starts at MainMenu, so the menu/game flow works even with GamePlay open.
/// Toggle: Malolos Rush > Always Play From Main Menu (uncheck to play whichever scene is open).</summary>
[InitializeOnLoad]
public static class PlayFromMainMenu
{
    const string Pref = "MR_PlayFromMainMenu", MenuScene = "Assets/Scenes/MainMenu.unity", Item = "Malolos Rush/Always Play From Main Menu";

    static PlayFromMainMenu()
    {
        EditorApplication.delayCall += Apply;
        EditorApplication.playModeStateChanged += state =>
        {
            if (state == PlayModeStateChange.EnteredEditMode || state == PlayModeStateChange.ExitingEditMode) Apply();
        };
    }

    static bool Enabled => EditorPrefs.GetBool(Pref, true);

    static void Apply()
    {
        if (EditorApplication.isPlaying) return;
        // The bend test flow (BentTestPlay) sets its own start scene; leave it alone.
        if (SessionState.GetBool("MR_BendTestPlay", false)) return;
        EditorSceneManager.playModeStartScene = Enabled ? AssetDatabase.LoadAssetAtPath<SceneAsset>(MenuScene) : null;
    }

    [MenuItem(Item)] static void Toggle() { EditorPrefs.SetBool(Pref, !Enabled); Apply(); }
    [MenuItem(Item, true)] static bool ToggleCheck() { Menu.SetChecked(Item, Enabled); return true; }
}
