#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace MalolosRush.EditorTools
{
    /// <summary>
    /// Builds game-ready prefabs from the Rebranded vehicles (same tag, layer and VehicleMover settings as the
    /// MalolosFleetMobile prefab they replace, a box collider fitted to the body) and swaps them into
    /// GamePlay's RoadSpawner lists. Extra rebranded vehicles are added as new list entries copied from a
    /// neighbour in the same lane. Old prefabs are not deleted. Menu: Tools/Malolos Rush/Swap Rebranded Vehicles.
    /// The rebranded meshes face +Z: incoming vehicles get a 180 degree root turn so they face the player.
    /// </summary>
    public static class RebrandedVehicleSwap
    {
        const string Old = "Assets/MalolosFleetMobile/Vehicles/";
        const string New = "Assets/MalolosRush/RoundedStyle03/Rebranded/Vehicles/";
        const string Out = "Assets/MalolosRush/RoundedStyle03/Rebranded/GamePrefabs/";

        // old mobile prefab -> rebranded stem
        static readonly (string old, string stem)[] Swaps =
        {
            ("01_Silaya_EJeep/Prefabs/01_Silaya_EJeep_Mobile.prefab", "01_Saraya_EJeep"),
            ("02_Kalaya_White/Prefabs/02_Kalaya_White_Mobile.prefab", "02_Kalayaan_White"),
            ("03_Kalaya_Blue/Prefabs/03_Kalaya_Blue_Mobile.prefab", "03_Kismi_EJeep"),
            ("04_Golden_Grace_Coach/Prefabs/04_Golden_Grace_Coach_Mobile.prefab", "04_PiTUPI_G_Bus"),
        };
        // extra vehicles: stem, lane list, template stem (already swapped) for VehicleMover/spawn settings
        static readonly (string stem, string list, string template)[] Extras =
        {
            ("08_Biliwak_Transit", "incomingLaneVehicles", "02_Kalayaan_White"),
            ("10_Malolos_Dyamante", "incomingLaneVehicles", "02_Kalayaan_White"),
            ("06_Container_Hauler", "incomingLaneVehicles", "02_Kalayaan_White"),
            ("11_Green_Commuter", "sameDirectionVehicles", "04_PiTUPI_G_Bus"),
            ("12_Blue_Roof_Jeepney", "sameDirectionVehicles", "04_PiTUPI_G_Bus"),
        };

        [MenuItem("Tools/Malolos Rush/Swap Rebranded Vehicles")]
        public static void Menu() => Swap(false);
        public static void Run() => Swap(true);

        static void Swap(bool batch)
        {
            Directory.CreateDirectory(Out);
            var log = new StringBuilder();
            var made = new Dictionary<string, GameObject>();
            var oldOf = new Dictionary<string, GameObject>();
            foreach (var (old, stem) in Swaps)
            {
                var oldPf = AssetDatabase.LoadAssetAtPath<GameObject>(Old + old);
                oldOf[stem] = oldPf;
                made[stem] = Build(stem, oldPf.GetComponent<VehicleMover>(), oldPf);
                log.AppendLine($"{old} -> {stem}");
            }
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/GamePlay.unity", OpenSceneMode.Single);
            var spawner = Object.FindFirstObjectByType<RoadSpawner>();
            var so = new SerializedObject(spawner);
            foreach (var list in new[] { "incomingLaneVehicles", "sameDirectionVehicles" })
            {
                var arr = so.FindProperty(list);
                for (int i = 0; i < arr.arraySize; i++)
                {
                    var p = arr.GetArrayElementAtIndex(i).FindPropertyRelative("prefab");
                    var hit = oldOf.FirstOrDefault(kv => kv.Value == p.objectReferenceValue);
                    if (hit.Key != null) p.objectReferenceValue = made[hit.Key];
                }
            }
            foreach (var (stem, list, template) in Extras)
            {
                var tplMover = made[template].GetComponent<VehicleMover>();
                var go = Build(stem, tplMover, made[template]);
                var arr = so.FindProperty(list);
                // skip if already present (re-runs)
                bool present = Enumerable.Range(0, arr.arraySize).Any(i =>
                    arr.GetArrayElementAtIndex(i).FindPropertyRelative("prefab").objectReferenceValue == go);
                if (present) continue;
                int src = Enumerable.Range(0, arr.arraySize).FirstOrDefault(i =>
                    arr.GetArrayElementAtIndex(i).FindPropertyRelative("prefab").objectReferenceValue == made[template]);
                arr.InsertArrayElementAtIndex(src);                 // duplicate the template entry...
                arr.MoveArrayElement(src, arr.arraySize - 1);
                arr.GetArrayElementAtIndex(arr.arraySize - 1).FindPropertyRelative("prefab").objectReferenceValue = go;
                log.AppendLine($"added {stem} to {list}");
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Directory.CreateDirectory("Logs");
            File.WriteAllText("Logs/rebranded_vehicle_swap.txt", log.ToString());
            Debug.Log("REBRANDED_SWAP_DONE");
            if (batch) EditorApplication.Exit(0);
        }

        /// <summary>Game prefab: root (tag, layer, VehicleMover copied, collider) holding the rebranded LOD prefab.</summary>
        static GameObject Build(string stem, VehicleMover moverSrc, GameObject tagSrc)
        {
            var visualPf = AssetDatabase.LoadAssetAtPath<GameObject>($"{New}{stem}/Prefabs/{stem}.prefab");
            var root = new GameObject(stem + "_Game") { tag = tagSrc.tag, layer = tagSrc.layer };
            var vis = (GameObject)PrefabUtility.InstantiatePrefab(visualPf, root.transform);
            foreach (var c in vis.GetComponents<Collider>()) Object.DestroyImmediate(c);   // the root owns the collider
            var mover = root.AddComponent<VehicleMover>();
            EditorUtility.CopySerialized(moverSrc, mover);
            bool incoming = new SerializedObject(mover).FindProperty("behavior").enumValueIndex == 1;
            root.transform.rotation = incoming ? Quaternion.Euler(0, 180, 0) : Quaternion.identity;
            var rs = vis.GetComponentsInChildren<Renderer>();
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            var bc = root.AddComponent<BoxCollider>();
            var lc = root.transform.InverseTransformPoint(b.center);
            bc.center = lc;
            bc.size = new Vector3(b.size.x * .82f, b.size.y, b.size.z * .97f);         // body, not the mirrors
            string path = $"{Out}{stem}_Game.prefab";
            var saved = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return saved;
        }
    }
}
#endif
