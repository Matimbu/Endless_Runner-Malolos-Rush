#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using System.Linq;
public static class HeritageReelSingkabanRigSetup
{
    const string Dir = "Assets/MalolosRush/Art/Reels/Resources/ReelModels/singkaban_rigged/";
    [MenuItem("Tools/Malolos Rush/Heritage Reels/Install supplied Singkaban dance")]
    public static void Apply()
    {
        Install("MaleHipHop");
        Install("FemaleHipHop");
    }
    static void Install(string modelName)
    {
        string path = Dir + modelName + ".fbx";
        var importer = AssetImporter.GetAtPath(path) as ModelImporter;
        if (importer == null) throw new System.Exception("Missing " + path);
        importer.animationType = ModelImporterAnimationType.Legacy;
        importer.importAnimation = true;
        importer.importCameras = false; importer.importLights = false;
        importer.SaveAndReimport();
        var source = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        var instance = Object.Instantiate(source);
        try
        {
            foreach (var script in instance.GetComponentsInChildren<MonoBehaviour>(true)) Object.DestroyImmediate(script);
            foreach (var collider in instance.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(collider);
            foreach (var animation in instance.GetComponentsInChildren<Animation>(true)) { animation.playAutomatically = false; animation.enabled = false; }
            foreach (var renderer in instance.GetComponentsInChildren<Renderer>(true))
            {
                renderer.sharedMaterials = renderer.sharedMaterials.Select(m =>
                {
                    string name = m == null ? "" : m.name;
                    if (name.Contains("Palette")) return AssetDatabase.LoadAssetAtPath<Material>("Assets/MalolosRush/Art/Reels/Resources/ReelModels/singkaban_release_v02/Palette.mat");
                    string target = Dir + (name.Contains("skin") ? "Skin.mat" : "Sleeve.mat");
                    var material = AssetDatabase.LoadAssetAtPath<Material>(target);
                    if (material == null) { material = new Material(Shader.Find("Universal Render Pipeline/Lit")); material.color = name.Contains("skin") ? new Color(.72f,.42f,.22f) : new Color(.91f,.85f,.72f); AssetDatabase.CreateAsset(material,target); }
                    return material;
                }).ToArray();
            }
            instance.name = "Reel_Singkaban_" + modelName;
            PrefabUtility.SaveAsPrefabAsset(instance, Dir + instance.name + ".prefab");
        }
        finally { Object.DestroyImmediate(instance); }
        AssetDatabase.SaveAssets();
        Debug.Log("Installed supplied male Singkaban dance; clips=" + AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().Count(c => !c.name.StartsWith("__preview")));
    }
}
#endif
