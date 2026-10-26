using UnityEngine;
using UnityEditor;

/// <summary>
/// Installs the Singkaban Festival power-up art (Blender kits: Power_Ups/SingkabanParade_v01/v02_claude_version):
/// one palette material per piece, Resources prefabs for SingkabanParade / PowerUpPickup, the confetti material
/// and the UI icon. v01 holds the pickup and icon; v02 holds the restyled dancers. The old Fiesta Band pickup
/// (PowerUpThemes_v01/4) and icon stay on disk untouched.
/// </summary>
public static class SingkabanParadeSetup
{
    const string V01 = "Assets/MalolosRush/Art/PowerUps/SingkabanParade_v01/";
    const string V02 = "Assets/MalolosRush/Art/PowerUps/SingkabanParade_v02/";
    const string Template = "Assets/MalolosRush/Art/RoadKit/MabiniCorner/Fest_DancerGroup/Materials/M_Fest_DancerGroup_Rounded.mat";
    static readonly string[] Dancers = { "Parade_DancerF", "Parade_DancerF_Yellow", "Parade_DancerM", "Parade_ArmUp",
                                         "Parade_ArmRibbon", "Parade_FlowerArch", "Parade_SunPole" };

    [MenuItem("Tools/Malolos Rush/Power-ups/Install Singkaban Festival Art")]
    public static void Install()
    {
        InstallPiece(V01, "SingkabanParade_v01", "Singkaban_Pickup");
        foreach (var key in Dancers) InstallPiece(V02, "SingkabanParade_v02", key);
        string confettiPath = V02 + "Resources/SingkabanParade_v02/M_Confetti.mat";
        if (AssetDatabase.LoadAssetAtPath<Material>(confettiPath) == null)
        {
            var confetti = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
            confetti.SetColor("_BaseColor", Color.white);
            AssetDatabase.CreateAsset(confetti, confettiPath);
        }
        string iconPath = V01 + "Singkaban_Festival_Icon_v01.png";
        var importer = (TextureImporter)AssetImporter.GetAtPath(iconPath);
        importer.textureType = TextureImporterType.Sprite; importer.spriteImportMode = SpriteImportMode.Single;
        importer.maxTextureSize = 512; importer.mipmapEnabled = false; importer.alphaIsTransparency = true; importer.SaveAndReimport();
        Undo.RecordObject(MalolosUI.Art, "Singkaban Festival icon");
        MalolosUI.Art.puAmbulance = AssetDatabase.LoadAssetAtPath<Sprite>(iconPath);
        EditorUtility.SetDirty(MalolosUI.Art);
        AssetDatabase.SaveAssets();
        Debug.Log("Singkaban Festival: parade prefabs, confetti and the power-up icon installed.");
    }

    static void InstallPiece(string folder, string resources, string key)
    {
        System.IO.Directory.CreateDirectory(folder + "Materials");
        System.IO.Directory.CreateDirectory(folder + "Resources/" + resources);
        AssetDatabase.Refresh();
        string matPath = folder + "Materials/M_" + key + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        if (material == null)
        {
            var template = AssetDatabase.LoadAssetAtPath<Material>(Template);
            material = template != null ? new Material(template) : new Material(Shader.Find("Universal Render Pipeline/Lit"));
            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(folder + "Textures/" + key + "_BaseColor.png"));
            material.SetTexture("_MetallicGlossMap", AssetDatabase.LoadAssetAtPath<Texture2D>(folder + "Textures/" + key + "_MetallicSmoothness.png"));
            material.SetTexture("_EmissionMap", null);
            material.DisableKeyword("_EMISSION");
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
            AssetDatabase.CreateAsset(material, matPath);
        }
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(folder + "Models/" + key + ".fbx");
        var root = new GameObject(key);
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(model);
        instance.transform.SetParent(root.transform, false);
        if (key == "Singkaban_Pickup")
        {   // the mesh is centred; scale it to the other pickups' ~1.35 m and stand it on the ground
            instance.transform.localScale = Vector3.one * .65f;
            instance.transform.localPosition = new Vector3(0, 1.04f * .65f, 0);
        }
        foreach (var renderer in instance.GetComponentsInChildren<Renderer>()) renderer.sharedMaterial = material;
        PrefabUtility.SaveAsPrefabAsset(root, folder + "Resources/" + resources + "/" + key + ".prefab");
        Object.DestroyImmediate(root);
    }
}
