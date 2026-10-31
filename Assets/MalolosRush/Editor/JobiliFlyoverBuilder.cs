#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

namespace MalolosRush.EditorTools
{
    /// <summary>Installs only DON's marked flyover restaurant lot. Never rebuilds the route.</summary>
    public static class JobiliFlyoverBuilder
    {
        const string Folder = "Assets/MalolosRush/Art/Buildings/Rebranded/Jobili_Flyover_v01";
        const string RootName = "Jobili_Flyover_v01";
        const string Shots = "docs/images/Jobili_Flyover_v01";

        [MenuItem("Tools/Malolos Rush/Jobili/Install Flyover Restaurant")]
        public static void Install()
        {
            var scene = SceneManager.GetSceneByPath("Assets/Scenes/GamePlay.unity");
            if (!scene.isLoaded || EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("GamePlay must be open in Edit Mode.");
            var all = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).ToArray();
            if (all.Any(t => t.name == RootName)) throw new InvalidOperationException("Jobili already installed; preserve the existing placement.");
            var old = all.First(t => t.name == "Shop_BotikaNiAlingNena" && t.gameObject.activeInHierarchy && t.position.z > 580 && t.position.z < 596);
            var backup = "_Backups/Jobili_Flyover_v01_20261029";
            Directory.CreateDirectory(backup);
            File.Copy(scene.path, backup + "/GamePlay_disk_before_" + DateTime.UtcNow.Ticks + ".unity");
            EditorSceneManager.SaveScene(scene, backup + "/GamePlay_live_before_" + DateTime.UtcNow.Ticks + ".unity", true);

            var ti = (TextureImporter)AssetImporter.GetAtPath(Folder + "/Textures/JobiliPalette.png");
            ti.sRGBTexture = true; ti.mipmapEnabled = false; ti.filterMode = FilterMode.Point;
            ti.textureCompression = TextureImporterCompression.Uncompressed; ti.wrapMode = TextureWrapMode.Clamp; ti.SaveAndReimport();
            var mat = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "M_Jobili_Palette" };
            mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + "/Textures/JobiliPalette.png"));
            mat.SetColor("_BaseColor", Color.white); mat.SetFloat("_Smoothness", .12f); mat.SetFloat("_Metallic", 0);
            AssetDatabase.CreateAsset(mat, Folder + "/M_Jobili_Palette.mat");
            var root = new GameObject(RootName);
            SceneManager.MoveGameObjectToScene(root, scene);
            var group = root.AddComponent<LODGroup>();
            var lods = new LOD[3];
            for (int i = 0; i < 3; i++)
            {
                string path = Folder + "/Models/Jobili_LOD" + i + ".fbx";
                var importer = (ModelImporter)AssetImporter.GetAtPath(path);
                importer.materialImportMode = ModelImporterMaterialImportMode.None;
                importer.importAnimation = false; importer.importCameras = false; importer.importLights = false;
                importer.isReadable = false; importer.SaveAndReimport();
                var child = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path), root.transform);
                child.name = "LOD" + i;
                var renderers = child.GetComponentsInChildren<Renderer>();
                foreach (var r in renderers) { r.sharedMaterials = new[] { mat }; r.gameObject.isStatic = true; }
                lods[i] = new LOD(i == 0 ? .20f : i == 1 ? .08f : .008f, renderers);
            }
            group.SetLODs(lods); group.RecalculateBounds();
            root.isStatic = true;
            Directory.CreateDirectory(Folder + "/Prefabs"); AssetDatabase.Refresh();
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, Folder + "/Prefabs/Jobili_Flyover_v01.prefab");
            UnityEngine.Object.DestroyImmediate(root);
            root = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            Undo.RegisterCreatedObjectUndo(root, "Place Jobili on marked flyover lot");
            // Keep authored scenery outside the disposable RoadKit_Shops holder.
            // ShopRowPlacer already treats scenery outside Roads as a blocker.
            root.transform.SetParent(all.First(t => t.name == "_Environment"), false);
            root.transform.SetPositionAndRotation(new Vector3(29.5f, 0, 589.1f), Quaternion.Euler(0, 270, 0));
            Undo.RecordObject(old.gameObject, "Replace marked pharmacy placeholder with Jobili");
            old.gameObject.SetActive(false);
            Selection.activeGameObject = root;
            Physics.SyncTransforms();
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
            Debug.Log("JOBILI_INSTALLED: " + root.transform.position + "; original pharmacy preserved inactive: " + old.position);
            var view = SceneView.lastActiveSceneView;
            if (view != null) { view.LookAt(new Vector3(30, 3, 588.8f), Quaternion.Euler(24, 55, 0), 20); view.Repaint(); }
        }

        [MenuItem("Tools/Malolos Rush/Jobili/Capture Installed Restaurant")]
        public static void Capture()
        {
            var scene = SceneManager.GetSceneByPath("Assets/Scenes/GamePlay.unity");
            var root = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).First(t => t.name == RootName).gameObject;
            Directory.CreateDirectory(Shots);
            var go = new GameObject("Jobili_TemporaryCapture") { hideFlags = HideFlags.HideAndDontSave };
            var cam = go.AddComponent<Camera>();
            cam.fieldOfView = 53; cam.nearClipPlane = .1f; cam.farClipPlane = 230;
            cam.backgroundColor = new Color(.67f, .77f, .82f); cam.clearFlags = CameraClearFlags.Skybox;
            var extraLights = Resources.FindObjectsOfTypeAll<Light>()
                .Where(l => l.gameObject.scene.IsValid() && l.gameObject.scene != scene && l.enabled && l.gameObject.activeInHierarchy).ToArray();
            root.GetComponent<LODGroup>().ForceLOD(0);
            try
            {
                foreach (var light in extraLights) light.enabled = false;
                Shot(cam, new Vector3(5, 5.1f, 568), new Vector3(29, 3.7f, 589), Shots + "/Jobili_from_road.png");
                Shot(cam, new Vector3(7, 24, 558), new Vector3(28, 1.7f, 590), Shots + "/Jobili_context.png");
            }
            finally
            {
                foreach (var light in extraLights) if (light != null) light.enabled = true;
                root.GetComponent<LODGroup>().ForceLOD(-1); UnityEngine.Object.DestroyImmediate(go);
            }
        }
        static void Shot(Camera cam, Vector3 from, Vector3 target, string path)
        {
            cam.transform.position = from; cam.transform.LookAt(target);
            var old = RenderTexture.active;
            var rt = new RenderTexture(1400, 900, 24) { antiAliasing = 4 };
            var tex = new Texture2D(1400, 900, TextureFormat.RGB24, false);
            try
            {
                cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, 1400, 900), 0, 0); tex.Apply();
                File.WriteAllBytes(path, tex.EncodeToPNG());
            }
            finally { RenderTexture.active = old; cam.targetTexture = null; rt.Release(); UnityEngine.Object.DestroyImmediate(rt); UnityEngine.Object.DestroyImmediate(tex); }
        }
    }
}
#endif
