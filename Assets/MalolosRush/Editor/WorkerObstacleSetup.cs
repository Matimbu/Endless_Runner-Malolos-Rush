#if UNITY_EDITOR
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace MalolosRush.EditorTools
{
    /// <summary>
    /// Builds the three maintenance-worker obstacle prefabs (base + animated part, trigger collider, tag/layer
    /// "Obstacle", facing the player) and adds them to RoadSpawner's pool at a LOW weight, one per path:
    ///   barricade + shovel worker -> left (incoming) path, open manhole + jackhammer -> center path,
    ///   MAY GINAGAWA sign worker -> right (same-direction) path.
    /// Unlocks after 200 m. Re-run safe (replaces its own entries). Menu: Tools/Malolos Rush/Setup Worker Obstacles.
    /// </summary>
    public static class WorkerObstacleSetup
    {
        const string Kit = "Assets/MalolosRush/RoundedStyle03/Road_Kit/";
        const string OutDir = Kit + "GamePrefabs/";
        const float Weight = .2f, Unlock = 200f;

        static readonly (string name, RoadSpawner.LaneType lane, WorkerIdle.Mode mode, Vector3 pivot, float amount, float speed)[] Workers =
        {
            ("Obs_WorkerBarricade", RoadSpawner.LaneType.Incoming, WorkerIdle.Mode.Sway, new Vector3(0, 0, 0), 4f, 2.2f),
            ("Obs_WorkerManhole", RoadSpawner.LaneType.Center, WorkerIdle.Mode.Shake, Vector3.zero, 1.5f, 1f),
            ("Obs_WorkerSign", RoadSpawner.LaneType.SameDirection, WorkerIdle.Mode.Wave, new Vector3(-.32f, 1.15f, 0), 12f, 2.5f),
        };

        [MenuItem("Tools/Malolos Rush/Setup Worker Obstacles")]
        public static void Menu() => Setup(false);
        public static void Run() => Setup(true);

        static void Setup(bool batch)
        {
            Directory.CreateDirectory(OutDir);
            int obstacleLayer = LayerMask.NameToLayer("Obstacle");
            var made = new GameObject[Workers.Length];
            for (int i = 0; i < Workers.Length; i++)
            {
                var w = Workers[i];
                var root = new GameObject(w.name + "_Game");
                root.transform.rotation = Quaternion.Euler(0, 180, 0);          // modelled facing -Y: turn to face the runner
                var basePf = AssetDatabase.LoadAssetAtPath<GameObject>($"{Kit}{w.name}_Base/Prefabs/{w.name}_Base.prefab");
                var animPf = AssetDatabase.LoadAssetAtPath<GameObject>($"{Kit}{w.name}_Anim/Prefabs/{w.name}_Anim.prefab");
                var b = (GameObject)PrefabUtility.InstantiatePrefab(basePf, root.transform);
                var a = (GameObject)PrefabUtility.InstantiatePrefab(animPf, root.transform);
                b.transform.localPosition = a.transform.localPosition = Vector3.zero;
                b.transform.localRotation = a.transform.localRotation = Quaternion.identity;
                var idle = a.AddComponent<WorkerIdle>();
                var so = new SerializedObject(idle);
                so.FindProperty("mode").enumValueIndex = (int)w.mode;
                so.FindProperty("pivot").vector3Value = w.pivot;
                so.FindProperty("amount").floatValue = w.amount;
                so.FindProperty("speed").floatValue = w.speed;
                so.ApplyModifiedPropertiesWithoutUndo();
                // one trigger box over the whole obstacle, never wider than a path
                var rs = root.GetComponentsInChildren<Renderer>();
                var wb = rs[0].bounds; foreach (var r in rs) wb.Encapsulate(r.bounds);
                var bc = root.AddComponent<BoxCollider>();
                bc.isTrigger = true;
                bc.center = root.transform.InverseTransformPoint(wb.center);
                bc.size = new Vector3(Mathf.Min(wb.size.x, 2.2f), wb.size.y, Mathf.Max(wb.size.z, .8f));
                root.tag = "Obstacle";
                foreach (var t in root.GetComponentsInChildren<Transform>()) t.gameObject.layer = obstacleLayer;
                made[i] = PrefabUtility.SaveAsPrefabAsset(root, $"{OutDir}{w.name}_Game.prefab");
                Object.DestroyImmediate(root);
            }

            var scene = EditorSceneManager.OpenScene("Assets/Scenes/GamePlay.unity", OpenSceneMode.Single);
            var spawner = Object.FindFirstObjectByType<RoadSpawner>();
            AddTo(new SerializedObject(spawner), made);
            // zone profiles that bring their own obstacle list would hide the workers - add them there too
            foreach (var guid in AssetDatabase.FindAssets("t:ZoneProfile"))
            {
                var prof = AssetDatabase.LoadAssetAtPath<ZoneProfile>(AssetDatabase.GUIDToAssetPath(guid));
                var pso = new SerializedObject(prof);
                if (pso.FindProperty("centerLaneObstacles").arraySize > 0) { AddTo(pso, made); EditorUtility.SetDirty(prof); }
            }
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("WORKERS_SETUP");
            if (batch) EditorApplication.Exit(0);
        }

        static void AddTo(SerializedObject so, GameObject[] made)
        {
            var list = so.FindProperty("centerLaneObstacles");
            for (int i = list.arraySize - 1; i >= 0; i--)                       // drop older copies of ours
            {
                var pf = list.GetArrayElementAtIndex(i).FindPropertyRelative("prefab").objectReferenceValue;
                if (pf != null && pf.name.StartsWith("Obs_Worker")) list.DeleteArrayElementAtIndex(i);
            }
            for (int i = 0; i < made.Length; i++)
            {
                list.InsertArrayElementAtIndex(list.arraySize);
                var e = list.GetArrayElementAtIndex(list.arraySize - 1);
                e.FindPropertyRelative("prefab").objectReferenceValue = made[i];
                e.FindPropertyRelative("category").enumValueIndex = (int)RoadSpawner.SpawnCategory.Obstacle;
                e.FindPropertyRelative("allowedLane").enumValueIndex = (int)Workers[i].lane;
                e.FindPropertyRelative("weight").floatValue = Weight;
                e.FindPropertyRelative("minDistanceToUnlock").floatValue = Unlock;
                e.FindPropertyRelative("baseSpeed").floatValue = 0f;
                e.FindPropertyRelative("heightOffset").floatValue = 0f;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
#endif
