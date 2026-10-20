#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace MalolosRush.EditorTools
{
    /// <summary>
    /// Switches the worksite's water-filled barriers between orange and yellow (DON is choosing, 19 Oct). Every
    /// Con_WaterBarrier_* piece under Worksite_v05 is replaced in place by the other colour, then the scene is saved.
    /// Menu: Tools/Malolos Rush/Worksite Barriers/Orange or Yellow.
    /// </summary>
    public static class WorksiteBarrierColour
    {
        [MenuItem("Tools/Malolos Rush/Worksite Barriers/Orange")] static void Orange() => Set("Con_WaterBarrier_Orange");
        [MenuItem("Tools/Malolos Rush/Worksite Barriers/Yellow")] static void Yellow() => Set("Con_WaterBarrier_Yellow");

        public static int Set(string key)
        {
            var holder = GameObject.Find("Worksite_v05");
            if (holder == null) { Debug.LogWarning("Worksite_v05 not found - open GamePlay"); return 0; }
            var pf = AssetDatabase.LoadAssetAtPath<GameObject>($"{WorksiteDresser.Root}{key}/Prefabs/{key}.prefab");
            int n = 0;
            foreach (var old in holder.transform.Cast<Transform>().Where(t => t.name.StartsWith("Con_WaterBarrier")).ToList())
            {
                if (old.name == key) continue;
                var go = (GameObject)PrefabUtility.InstantiatePrefab(pf, holder.transform);
                go.name = key;
                go.transform.SetPositionAndRotation(old.position, old.rotation);
                go.transform.SetSiblingIndex(old.GetSiblingIndex());
                foreach (var t in go.GetComponentsInChildren<Transform>()) t.gameObject.isStatic = true;
                Undo.RegisterCreatedObjectUndo(go, "Barrier colour");
                Undo.DestroyObjectImmediate(old.gameObject);
                n++;
            }
            EditorSceneManager.MarkSceneDirty(holder.scene);
            EditorSceneManager.SaveScene(holder.scene);
            Debug.Log($"Worksite barriers: {n} switched to {key}, scene saved");
            return n;
        }
    }
}
#endif
