using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>The UI Preview tool switches the real "Canvas" off while a preview is showing. If the scene is saved at that moment the canvas
/// is stored disabled (HUD / menu then vanish in Play; this happened to MainMenu and GamePlay on 30 Oct 2026). This re-enables a
/// root overlay "Canvas" in MainMenu / GamePlay just before saving.</summary>
[InitializeOnLoad]
public static class SceneSaveCanvasGuard
{
    static SceneSaveCanvasGuard()
    {
        EditorSceneManager.sceneSaving += (scene, path) =>
        {
            if (scene.name != "GamePlay" && scene.name != "MainMenu") return;
            foreach (var root in scene.GetRootGameObjects())
            {
                if (root.name != "Canvas") continue;
                var canvas = root.GetComponent<Canvas>();
                if (canvas != null && !canvas.enabled) { canvas.enabled = true; Debug.Log("SceneSaveCanvasGuard: re-enabled the disabled root Canvas in " + scene.name + " before saving."); }
            }
        };
    }
}
