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
    /// <summary>Only DON's marked vacant parcel across from the Cathedral bell tower.</summary>
    public static class MCronaldsCathedralBuilder
    {
        const string Folder = "Assets/MalolosRush/Art/Buildings/Rebranded/MCronalds_Cathedral_v01";
        const string RootName = "MCronalds_Cathedral_v01";
        const string Shots = "docs/images/MCronalds_Cathedral_v01";

        [MenuItem("Tools/Malolos Rush/MCronalds/Install Cathedral Corner")]
        public static void Install()
        {
            var scene = SceneManager.GetSceneByPath("Assets/Scenes/GamePlay.unity");
            if (!scene.isLoaded || EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("GamePlay must be open in Edit Mode.");
            var all = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).ToArray();
            if (all.Any(t => t.name == RootName)) throw new InvalidOperationException("MCronald's already installed; preserve its current placement.");
            var backup = "_Backups/MCronalds_Cathedral_v01_20261029";
            Directory.CreateDirectory(backup);
            File.Copy(scene.path, backup + "/GamePlay_disk_before_" + DateTime.UtcNow.Ticks + ".unity");
            EditorSceneManager.SaveScene(scene, backup + "/GamePlay_live_before_" + DateTime.UtcNow.Ticks + ".unity", true);
            AssetDatabase.Refresh();
            var ti = (TextureImporter)AssetImporter.GetAtPath(Folder + "/Textures/MCronaldsPalette.png");
            ti.sRGBTexture = true; ti.mipmapEnabled = false; ti.filterMode = FilterMode.Point;
            ti.textureCompression = TextureImporterCompression.Uncompressed; ti.wrapMode = TextureWrapMode.Clamp; ti.SaveAndReimport();
            var mat = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "M_MCronalds_Palette" };
            mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + "/Textures/MCronaldsPalette.png"));
            mat.SetColor("_BaseColor", Color.white); mat.SetFloat("_Smoothness", .12f); mat.SetFloat("_Metallic", 0);
            AssetDatabase.CreateAsset(mat, Folder + "/M_MCronalds_Palette.mat");
            var root = new GameObject(RootName);
            SceneManager.MoveGameObjectToScene(root, scene);
            var group = root.AddComponent<LODGroup>();
            var lods = new LOD[3];
            for (int i = 0; i < 3; i++)
            {
                string path = Folder + "/Models/MCronalds_LOD" + i + ".fbx";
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
            group.SetLODs(lods); group.RecalculateBounds(); root.isStatic = true;
            Directory.CreateDirectory(Folder + "/Prefabs"); AssetDatabase.Refresh();
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, Folder + "/Prefabs/MCronalds_Cathedral_v01.prefab");
            UnityEngine.Object.DestroyImmediate(root);
            root = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            Undo.RegisterCreatedObjectUndo(root, "Place MCronald's in marked Cathedral corner");
            root.transform.SetParent(all.First(t => t.name == "_Environment"), false);
            root.transform.SetPositionAndRotation(new Vector3(-909.8f, 0, 465.23f), Quaternion.identity);
            Physics.SyncTransforms(); AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
            Selection.activeGameObject = root;
            var view = SceneView.lastActiveSceneView;
            if (view != null) { view.LookAt(root.transform.position + Vector3.up * 5, Quaternion.Euler(25, -35, 0), 28); view.Repaint(); }
            Debug.Log("MCRONALDS_INSTALLED at " + root.transform.position + "; Cathedral and neighboring houses preserved.");
        }

        [MenuItem("Tools/Malolos Rush/MCronalds/Capture Cathedral Corner")]
        public static void Capture()
        {
            var scene = SceneManager.GetSceneByPath("Assets/Scenes/GamePlay.unity");
            var root = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).First(t => t.name == RootName).gameObject;
            Directory.CreateDirectory(Shots);
            var go = new GameObject("MCronalds_TemporaryCapture") { hideFlags = HideFlags.HideAndDontSave };
            var cam = go.AddComponent<Camera>();
            cam.fieldOfView = 53; cam.nearClipPlane = .1f; cam.farClipPlane = 230;
            cam.backgroundColor = new Color(.67f, .77f, .82f); cam.clearFlags = CameraClearFlags.Skybox;
            var extraLights = Resources.FindObjectsOfTypeAll<Light>()
                .Where(l => l.gameObject.scene.IsValid() && l.gameObject.scene != scene && l.enabled && l.gameObject.activeInHierarchy).ToArray();
            root.GetComponent<LODGroup>().ForceLOD(0);
            try
            {
                foreach (var light in extraLights) light.enabled = false;
                var center = root.transform.position;
                Shot(cam, center + new Vector3(27, 6, 29), center + new Vector3(0, 6.2f, 1), Shots + "/MCronalds_from_road.png");
                Shot(cam, new Vector3(-957, 46, 535), new Vector3(-896, 4, 487), Shots + "/MCronalds_context.png");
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
            var rt = new RenderTexture(1400, 1000, 24) { antiAliasing = 4 };
            var tex = new Texture2D(1400, 1000, TextureFormat.RGB24, false);
            try
            {
                cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, 1400, 1000), 0, 0); tex.Apply(); File.WriteAllBytes(path, tex.EncodeToPNG());
            }
            finally { RenderTexture.active = old; cam.targetTexture = null; rt.Release(); UnityEngine.Object.DestroyImmediate(rt); UnityEngine.Object.DestroyImmediate(tex); }
        }
    }
}
#endif
