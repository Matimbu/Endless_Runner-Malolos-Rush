using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// 3 Nov (DON): authors the Cathedral's four low cinematic showcase angles (all under 1 m, plaza side only, so they
/// stay clear of the fence and the canopy). Positions are offsets from the Cathedral's FocusPoint (never moves the
/// Cathedral). The facade faces +Z, the bell tower is on the -X side, the convent on the +X side.
/// Tools > Malolos Rush > Showcase > Build Cathedral Angles. Re-running rebuilds the "ShowcaseShots" holder.
/// </summary>
public static class CathedralShowcaseShots
{
    [MenuItem("Tools/Malolos Rush/Showcase/Build Cathedral Angles")]
    static void Build()
    {
        LandmarkShowcaseTrigger trigger = null;
        foreach (var t in Object.FindObjectsByType<LandmarkShowcaseTrigger>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (new SerializedObject(t).FindProperty("landmarkName").stringValue.Contains("Cathedral")) { trigger = t; break; }
        if (trigger == null) { Debug.LogWarning("[CathedralShowcaseShots] No Cathedral trigger in the open scene."); return; }

        var so = new SerializedObject(trigger);
        var focus = so.FindProperty("focusTarget").objectReferenceValue as Transform;
        if (focus == null) { Debug.LogWarning("[CathedralShowcaseShots] Cathedral trigger has no Focus Target."); return; }
        Vector3 f = focus.position;   // about (-853.5, 19.7, 479)

        var old = trigger.transform.Find("ShowcaseShots");
        if (old != null) Object.DestroyImmediate(old.gameObject);
        var holder = new GameObject("ShowcaseShots").transform;
        holder.SetParent(trigger.transform, false);

        // (name, camera spot, look-at point, trivia, follow-runner) - spots and looks as offsets from the focus point.
        var specs = new (string name, Vector3 pos, Vector3 look, string text, float follow)[]
        {
            ("Shot1_CrossAndTower",  new Vector3(-4.5f, -19.2f, 33f),  new Vector3(-21.5f, 6.3f, 0f),
                                     "Founded in 1580, one of Bulacan's oldest churches.", 0.2f),
            ("Shot2_ConventSweep",   new Vector3(-19.5f, -19.2f, 24f), new Vector3(15.5f, 0.3f, 0f),
                                     "Its convent became the Presidential Palace in 1898.", 0.1f),
            ("Shot3_DoorwayUp",      new Vector3(-3.5f, -19.3f, 29f),  new Vector3(0.5f, -0.7f, 0f),
                                     "Emilio Aguinaldo governed the Republic from here.", 0.0f),
            ("Shot4_PlazaWide",      new Vector3(3.5f, -19.2f, 41f),   new Vector3(0.5f, 2.3f, 0f),
                                     "Still a parish church today, over 440 years on.", 0.25f),
        };

        var shots = so.FindProperty("shots");
        shots.arraySize = specs.Length;
        for (int i = 0; i < specs.Length; i++)
        {
            var go = new GameObject(specs[i].name).transform;
            go.SetParent(holder, true);
            go.position = f + specs[i].pos;
            go.rotation = Quaternion.LookRotation((f + specs[i].look) - go.position, Vector3.up);
            var e = shots.GetArrayElementAtIndex(i);
            e.FindPropertyRelative("viewPoint").objectReferenceValue = go;
            e.FindPropertyRelative("trivia").stringValue = specs[i].text;
            e.FindPropertyRelative("followRunner").floatValue = specs[i].follow;
        }
        so.ApplyModifiedProperties();
        EditorSceneManager.MarkSceneDirty(trigger.gameObject.scene);
        Debug.Log("[CathedralShowcaseShots] Built 4 low angles under " + trigger.name + "/ShowcaseShots. Save the scene to keep them.");
    }
}
