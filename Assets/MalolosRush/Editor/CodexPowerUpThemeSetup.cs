using UnityEngine;
using UnityEditor;
public static class CodexPowerUpThemeSetup
{
    const string Folder="Assets/MalolosRush/Art/PowerUps/MalolosThemes_v01/";
    public static void Install()
    {
        System.IO.Directory.CreateDirectory(Folder+"Resources/PowerUpThemes_v01");AssetDatabase.Refresh();
        var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+"Pickup_Palette.png");
        var material=AssetDatabase.LoadAssetAtPath<Material>(Folder+"Pickup_Palette.mat");
        if(material==null)
        {
            material=new Material(Shader.Find("Universal Render Pipeline/Lit"));material.name="Malolos_Pickup_Palette";
            material.SetTexture("_BaseMap",texture);material.SetFloat("_Smoothness",.12f);AssetDatabase.CreateAsset(material,Folder+"Pickup_Palette.mat");
        }
        string[] names={"Inipit_Rush_v01","Ensaymada_Magnet_v01","Salakot_Shield_v01","Fiesta_Band_v01"};int[] types={0,1,3,4};
        for(int i=0;i<names.Length;i++)
        {
            string path=Folder+"Resources/PowerUpThemes_v01/"+types[i]+".prefab";
            if(AssetDatabase.LoadAssetAtPath<GameObject>(path)!=null)continue;
            var source=AssetDatabase.LoadAssetAtPath<GameObject>(Folder+names[i]+".fbx");
            var root=new GameObject(names[i]);var instance=(GameObject)PrefabUtility.InstantiatePrefab(source);instance.transform.SetParent(root.transform,false);
            foreach(var renderer in instance.GetComponentsInChildren<Renderer>())renderer.sharedMaterial=material;
            PrefabUtility.SaveAsPrefabAsset(root,path);Object.DestroyImmediate(root);
        }
        Undo.RecordObject(MalolosUI.Art,"Localize power-up icons");
        MalolosUI.Art.puEnergy=Icon(names[0]);MalolosUI.Art.puMagnet=Icon(names[1]);MalolosUI.Art.puCrowd=Icon(names[2]);MalolosUI.Art.puAmbulance=Icon(names[3]);MalolosUI.Art.puMotorcycle=Icon("Kalesa_Icon_v01");
        EditorUtility.SetDirty(MalolosUI.Art);AssetDatabase.SaveAssets();Debug.Log("Five Malolos-themed icons and four rounded pickup visuals installed.");
    }
    static Sprite Icon(string name)
    {
        string path=Folder+name+".png";var importer=(TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;importer.maxTextureSize=512;importer.mipmapEnabled=false;importer.alphaIsTransparency=true;importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }
}
