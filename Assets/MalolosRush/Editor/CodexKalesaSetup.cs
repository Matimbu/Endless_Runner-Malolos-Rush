using UnityEngine;
using UnityEditor;
using MalolosRush.Riding.SkinSwap;
public static class CodexKalesaSetup
{
    const string Folder = "Assets/MalolosRush/Art/PowerUps/KalesaCore_v01/";
    public static void Install()
    {
        System.IO.Directory.CreateDirectory(Folder + "Resources/KalesaCore");
        AssetDatabase.Refresh();
        string visualPath = Folder + "Resources/KalesaCore/Kalesa_Visual_v01.prefab";
        if (AssetDatabase.LoadAssetAtPath<GameObject>(visualPath) != null) { Debug.Log("Existing Kalesa kept; no overwrite."); return; }
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(Folder + "Kalesa_Rounded_Mobile_v01.fbx");
        if (model == null) throw new System.InvalidOperationException("Import prepared Kalesa model first.");
        var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + "Kalesa_BaseColor_2048.png");
        var mat = new Material(Shader.Find("Universal Render Pipeline/Lit")); mat.name = "Kalesa_Matte_v01";
        mat.SetTexture("_BaseMap",texture);mat.SetFloat("_Smoothness",.12f);AssetDatabase.CreateAsset(mat,Folder+"Kalesa_Matte_v01.mat");
        var root = new GameObject("Kalesa_Visual_v01");
        var mesh = (GameObject)PrefabUtility.InstantiatePrefab(model);mesh.transform.SetParent(root.transform,false);
        foreach(var renderer in mesh.GetComponentsInChildren<Renderer>()) renderer.sharedMaterial=mat;
        PrefabUtility.SaveAsPrefabAsset(root,visualPath);
        var rig=root.AddComponent<BikeRiderRig>();
        rig.riderMount=Target(root,"RiderMount",Vector3.zero);
        rig.seat=Target(root,"Seat",new Vector3(0,1.02f,-.25f));
        rig.leftGrip=Target(root,"LeftRein",new Vector3(-.19f,1.36f,.18f));rig.rightGrip=Target(root,"RightRein",new Vector3(.19f,1.36f,.18f));
        rig.leftPeg=Target(root,"LeftFootrest",new Vector3(-.20f,.34f,.10f));rig.rightPeg=Target(root,"RightFootrest",new Vector3(.20f,.34f,.10f));
        rig.leftKnee=Target(root,"LeftKnee",new Vector3(-.25f,.78f,.40f));rig.rightKnee=Target(root,"RightKnee",new Vector3(.25f,.78f,.40f));
        rig.leftElbow=Target(root,"LeftElbow",new Vector3(-.50f,1.22f,-.12f));rig.rightElbow=Target(root,"RightElbow",new Vector3(.50f,1.22f,-.12f));
        rig.profile=AssetDatabase.LoadAssetAtPath<RideFitProfile>("Assets/MalolosRush/Art/PowerUps/MotorcycleSkins/Profiles/SchoolBoy_Default.asset");
        root.name="Kalesa_Ride_v01";PrefabUtility.SaveAsPrefabAsset(root,Folder+"Resources/KalesaCore/Kalesa_Ride_v01.prefab");
        Object.DestroyImmediate(root);AssetDatabase.SaveAssets();Debug.Log("Kalesa visual and reusable seated rig created. Originals untouched.");
    }
    static Transform Target(GameObject root,string name,Vector3 position)
    { var target=new GameObject(name).transform;target.SetParent(root.transform,false);target.localPosition=position;return target; }
}
