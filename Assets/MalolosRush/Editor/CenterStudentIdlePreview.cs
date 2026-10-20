#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;

[InitializeOnLoad]
static class CenterStudentIdlePreview
{
    static double next;
    static CenterStudentIdlePreview() { EditorApplication.update += Tick; }
    static void Tick()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.timeSinceStartup < next) return;
        next = EditorApplication.timeSinceStartup + 1.0 / 30.0;
        bool changed = false;
        foreach (var graphic in Resources.FindObjectsOfTypeAll<CenterStudentIdleGraphic>())
        {
            if (graphic == null || !graphic.isActiveAndEnabled || !graphic.gameObject.scene.IsValid()) continue;
            graphic.Evaluate((float)EditorApplication.timeSinceStartup);
            changed = true;
        }
        if (changed)
            foreach (var window in Resources.FindObjectsOfTypeAll<EditorWindow>())
                if (window.GetType().Name == "GameView") window.Repaint();
    }
}
#endif
