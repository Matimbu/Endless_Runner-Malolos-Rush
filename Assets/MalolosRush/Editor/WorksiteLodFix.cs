#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace MalolosRush.EditorTools
{
    /// <summary>
    /// When a single LOD child of a worksite or market piece was moved by hand, moves the whole piece to that spot and
    /// puts every LOD back on it (so LOD0/1/2 match), then saves the scene. Menu: Tools/Malolos Rush/Match LODs And Save.
    /// </summary>
    public static class WorksiteLodFix
    {
        [MenuItem("Tools/Malolos Rush/Match LODs And Save")]
        public static void Run()
        {
            int fixedCount = 0;
            foreach (var holderName in new[] { "Worksite_v05", "Route_Market" })
            {
                var holder = GameObject.Find(holderName);
                if (holder == null) continue;
                foreach (Transform c in holder.transform.Cast<Transform>().ToList())
                {
                    var lods = c.GetComponentsInChildren<Transform>(true).Where(l => l.name.StartsWith("LOD")).ToList();
                    var moved = lods.Where(l => l.localPosition.sqrMagnitude > 1e-4f || Quaternion.Angle(l.localRotation, Quaternion.Euler(270, 0, 0)) > .5f)
                                    .OrderByDescending(l => l.localPosition.magnitude).FirstOrDefault();
                    if (moved == null) continue;
                    var wr = moved.rotation * Quaternion.Inverse(Quaternion.Euler(270, 0, 0));
                    Undo.RecordObject(c, "Match LODs");
                    c.SetPositionAndRotation(new Vector3(moved.position.x, c.position.y, moved.position.z), Quaternion.Euler(0, wr.eulerAngles.y, 0));
                    foreach (var l in lods) { Undo.RecordObject(l, "Match LODs"); l.localPosition = Vector3.zero; l.localRotation = Quaternion.Euler(270, 0, 0); }
                    fixedCount++;
                    Debug.Log($"Match LODs: {c.name} moved to {c.position:F2} (from its {moved.name})");
                }
            }
            var scene = EditorSceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"Match LODs: {fixedCount} pieces fixed, {scene.name} saved");
        }
    }
}
#endif
