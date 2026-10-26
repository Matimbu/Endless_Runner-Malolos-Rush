#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace MalolosRush.EditorTools
{
    /// <summary>
    /// New pothole (DON's Tripo model, 26 Oct 2026): a repair patch with cones, a barricade and a warning sign. Cobblestones are
    /// recoloured to the road's asphalt tone. A trip hazard again (DON, 27 Oct): StumbleHazard + a trigger over the pit and barricade. Jump it to avoid the trip. Replaces Obs_Pothole_Game in the zone profiles and the spawner's default list.
    /// </summary>
    public static class PotholeTileBuilder
    {
        const string Dir = "Assets/MalolosRush/Art/Obstacles/Pothole_v01/";
        public const string PrefabPath = "Assets/MalolosRush/Prefabs/Obstacles/Static/Obs_OB_PotholeTile_Game.prefab";

        [MenuItem("Tools/Malolos Rush/Pothole Tile: Build")]
        public static void BuildMenu() => Debug.Log(Build());

        public static string Build()
        {
            string png = Dir + "PotholeTile_BaseColor.png";
            if (AssetImporter.GetAtPath(png) is TextureImporter ti) { ti.sRGBTexture = true; ti.mipmapEnabled = true; ti.filterMode = FilterMode.Bilinear; ti.wrapMode = TextureWrapMode.Clamp; ti.maxTextureSize = 1024; ti.SaveAndReimport(); }
            string mp = Dir + "M_PotholeTile.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(mp);
            if (mat == null) { mat = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(mat, mp); }
            mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(png)); mat.SetFloat("_Smoothness", .1f); mat.SetFloat("_Metallic", 0f);
            EditorUtility.SetDirty(mat);
            string fbx = Dir + "OB_PotholeTile.fbx";
            if (AssetImporter.GetAtPath(fbx) is ModelImporter mi) { mi.materialImportMode = ModelImporterMaterialImportMode.None; mi.importCameras = mi.importLights = mi.importAnimation = false; mi.SaveAndReimport(); }
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
            var root = new GameObject("Obs_OB_PotholeTile_Game");
            root.tag = "Obstacle"; root.layer = LayerMask.NameToLayer("Obstacle");
            var vis = (GameObject)PrefabUtility.InstantiatePrefab(model, root.transform);
            vis.name = "Visual"; vis.transform.localPosition = Vector3.zero; vis.transform.localRotation = Quaternion.Euler(0, 180, 0);
            foreach (var r in vis.GetComponentsInChildren<Renderer>()) { r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On; }
            var rs = vis.GetComponentsInChildren<Renderer>(); var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
            // a TRIGGER, not a wall: the runner trips (stumble clip + slow-down + guard closes in) and runs through the barricade.
            // It starts at the front edge of the pit (the red line in DON's screenshot) and wraps the pit and barricade behind it.
            var bc = root.AddComponent<BoxCollider>();
            bc.isTrigger = true;
            float zFront = b.center.z - b.size.z * .24f, zBack = b.max.z - b.size.z * .06f;
            bc.size = new Vector3(b.size.x * .92f, .9f, zBack - zFront);
            bc.center = new Vector3(b.center.x, .5f, (zFront + zBack) / 2f);
            root.AddComponent<StumbleHazard>();
            var boxSize = bc.size;
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath); Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
            return $"pothole tile: visual {b.size:F2}, box {boxSize:F2}";
        }
    }
}
#endif
