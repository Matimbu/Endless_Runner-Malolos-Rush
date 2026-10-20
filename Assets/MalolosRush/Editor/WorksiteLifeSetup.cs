#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace MalolosRush.EditorTools
{
    /// <summary>
    /// Puts WorksiteLife motion on the flyover worksite (DON, 19 Oct: make the game feel alive, but no lag on the
    /// Redmi Note 14). Moving pieces lose their static flag so they can move; everything else stays batched.
    /// Menus: Tools/Malolos Rush/Worksite Life/On and /Off (Off removes every WorksiteLife in the scene).
    /// </summary>
    public static class WorksiteLifeSetup
    {
        [MenuItem("Tools/Malolos Rush/Worksite Life/On")]
        public static void On()
        {
            var ws = GameObject.Find("Worksite_v05");
            if (ws == null) { Debug.LogError("Worksite_v05 not found"); return; }
            int n = 0;
            foreach (Transform c in ws.transform)
            {
                if (c.name.StartsWith("Con_ArrowBoard")) { Add(c, WorksiteLife.Mode.Blink, 1.1f, Vector3.zero, 0, 0); n++; }
                // backs and fills on the far service road, never near the runner's lane; stops 3 m short of the cement mixer
                // machines with a moving part: their single mesh is swapped for body + part (Blender split, same look)
                else if (c.name == "Con_BoomTruck") { Split(c, "Con_BoomTruck_Base", "Con_BoomTruck_Boom", new Vector3(0, 0, -3.2f), WorksiteLife.Mode.Swing, 16f, 22f); n++; }
                else if (c.name == "Con_Excavator") { Split(c, "Con_Excavator_Base", "Con_Excavator_Arm", new Vector3(-.3f, 1.6f, -.9f), WorksiteLife.Mode.Nod, 6f, 9f); n++; }
                else if (c.name.StartsWith("Con_DumpTruck")) { Add(c, WorksiteLife.Mode.Shuttle, 0, new Vector3(0, 0, -10f), 1.6f, 5f); n++; }
            }
            EditorSceneManager.MarkSceneDirty(ws.scene);
            EditorSceneManager.SaveScene(ws.scene);
            Debug.Log($"WORKSITE_LIFE on: {n} pieces");
        }

        [MenuItem("Tools/Malolos Rush/Worksite Life/Off")]
        public static void Off()
        {
            int n = 0;
            foreach (var l in Object.FindObjectsByType<WorksiteLife>(FindObjectsSortMode.None)) { if (l != null) Object.DestroyImmediate(l); n++; }
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))   // undo the machine splits
                if (t != null && t.name == "Life_Split")
                {
                    var vis = t.parent.Find("Visual");
                    if (vis != null) vis.gameObject.SetActive(true);
                    Object.DestroyImmediate(t.gameObject);
                }
            EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
            Debug.Log($"WORKSITE_LIFE off: removed {n} (static flags left cleared)");
        }

        /// <summary>Hide the machine's own mesh and put its body + moving part (pivot at the joint) under Life_Split.</summary>
        static void Split(Transform machine, string baseKey, string partKey, Vector3 joint, WorksiteLife.Mode mode, float period, float degrees)
        {
            var old = machine.Find("Life_Split");
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var holder = new GameObject("Life_Split").transform;
            holder.SetParent(machine, false);
            Transform Make(string key, Vector3 at)
            {
                var pf = AssetDatabase.LoadAssetAtPath<GameObject>($"{WorksiteDresser.Root}{key}/Prefabs/{key}.prefab");
                var go = (GameObject)PrefabUtility.InstantiatePrefab(pf, holder);
                go.transform.localPosition = at;
                go.transform.localRotation = Quaternion.identity;
                return go.transform;
            }
            Make(baseKey, Vector3.zero);
            var part = Make(partKey, joint);
            var vis = machine.Find("Visual");
            if (vis != null) vis.gameObject.SetActive(false);
            foreach (var x in machine.GetComponentsInChildren<Transform>(true)) x.gameObject.isStatic = false;
            Add(part, mode, period, Vector3.zero, degrees, 0);
        }

        static void Add(Transform t, WorksiteLife.Mode mode, float period, Vector3 travel, float amount, float pause)
        {
            foreach (var x in t.GetComponentsInChildren<Transform>()) x.gameObject.isStatic = false;
            var l = t.GetComponent<WorksiteLife>();
            if (l == null) l = t.gameObject.AddComponent<WorksiteLife>();
            var so = new SerializedObject(l);
            so.FindProperty("mode").enumValueIndex = (int)mode;
            if (period > 0) so.FindProperty("period").floatValue = period;
            so.FindProperty("travel").vector3Value = travel;
            if (amount > 0) so.FindProperty("amount").floatValue = amount;
            so.FindProperty("pause").floatValue = pause;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
#endif
