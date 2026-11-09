#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEngine;

// Reapply after story builders. Absolute blocking keeps repeated application stable.
public static class HeritageReelClearanceSetup
{
    static Vector3 V(float x, float y, float z) => new Vector3(x,y,z);
    static HeritageReelDefinition Load(string name) => Resources.Load<HeritageReelDefinition>("HeritageReels/Reel_"+name);
    static void Frame(HeritageReelDefinition d,int shot,Vector3 from,Vector3 to,Vector3 look,float fov)
    {
        var s=d.shots[shot-1];s.camFrom=from;s.camTo=to;s.lookFrom=s.lookTo=look;
        s.fov=fov;s.follow="";s.orbitDegrees=0;s.curved=false;
    }
    [MenuItem("Tools/Malolos Rush/Heritage Reels/Apply character and vehicle clearance")]
    public static void Apply()
    {
        var c=Load("CasaReal");
        Undo.RecordObject(c,"Reel clearance");
        c.props.First(p=>p.resource.Contains("CR_HandPress")).pos=V(.5f,0,13.2f);
        foreach(var a in c.actors)
        {
            if(a.label.Trim()=="PRINTER")a.pos=V(-1.1f,0,13.6f);
            if(a.label=="HELPER")a.pos=V(2.2f,0,13.5f);
            if(a.label=="RUNNER")
            {
                a.pos=V(2.7f,0,15.7f);
                foreach(var act in a.actions.Where(x=>x.kind==HeritageReelDefinition.ActorAction.Kind.Walk))act.target=V(-1.4f,0,15.7f);
            }
            foreach(var act in a.actions)
                if(act.kind==HeritageReelDefinition.ActorAction.Kind.Point)
                {
                    if(a.label=="HELPER")act.target=V(.5f,1.1f,13.2f);
                    if(a.label.Trim()=="PRINTER")act.target=V(-1.4f,1.3f,15.7f);
                }
        }
        Frame(c,3,V(-3.2f,2.5f,17.8f),V(-2.7f,2.25f,17.3f),V(.4f,1.1f,13.4f),48);
        Frame(c,4,V(3.6f,2,21),V(.8f,1.9f,20.2f),V(.5f,1.1f,15),48);
        EditorUtility.SetDirty(c);

        var w=Load("WomenOfMalolos");Undo.RecordObject(w,"Reel clearance");
        var group=new[]{V(-4,0,14.6f),V(-2,0,14.6f),V(-4.2f,0,16.6f),V(-2.2f,0,16.6f)};
        var gate=new[]{V(7,0,14.4f),V(8.8f,0,14.4f),V(6.5f,0,16.3f),V(8.5f,0,16.3f)};
        int gi=0,pi=0,li=0;
        foreach(var a in w.actors)
        {
            if(a.shots=="2-3"){a.pos=group[pi++];a.yaw=35;}
            if(a.shots=="4"){a.pos=gate[gi++];a.yaw=20;}
            if(a.label=="READER"){a.pos=V(-3,0,14.7f);a.yaw=25;}
            if(a.label.StartsWith("LISTENER")){a.pos=V(-4+li*2f,0,17);a.yaw=180;li++;a.seated=false;}
            if(a.shots=="7"){a.pos=V(7,0,4.5f);a.yaw=25;}
            foreach(var act in a.actions)
                if(act.kind==HeritageReelDefinition.ActorAction.Kind.Point)act.target=V(-4,1.1f,14.6f);
        }
        Frame(w,2,V(3,2.4f,23),V(2.4f,2.2f,22.5f),V(-3,1.1f,15.5f),48);
        Frame(w,3,V(2.2f,2,21),V(1.5f,2,21.2f),V(-3,1.1f,15.5f),48);
        Frame(w,4,V(12,2.2f,21),V(11.5f,2,20),V(7.8f,1.1f,15.3f),50);
        Frame(w,6,V(3,2.4f,20),V(2.6f,2.3f,19.7f),V(-2.2f,1.1f,15.8f),50);
        Frame(w,7,V(8.7f,1.65f,8.5f),V(8.3f,1.6f,8.1f),V(7,1.35f,4.5f),38);
        EditorUtility.SetDirty(w);
        var b=Load("BautistaHouse");Undo.RecordObject(b,"Doorway clearance");
        foreach(var a in b.actors)
        {
            if(a.label=="DON JOSE BAUTISTA")a.pos=V(-.5f,0,2.3f);
            if(a.label=="BULAKENO")a.pos=V(-2.2f,0,3);
            if(a.label=="CLERK 2")a.pos=V(-.4f,0,2.3f);
            foreach(var act in a.actions)
            {
                if(a.label=="RIZAL"&&act.kind==HeritageReelDefinition.ActorAction.Kind.Walk)act.target=V(1.2f,0,3);
                if(a.label=="RIZAL"&&act.kind==HeritageReelDefinition.ActorAction.Kind.Turn)act.target=V(-.5f,0,2.3f);
                if(a.label=="CLERK"&&act.kind==HeritageReelDefinition.ActorAction.Kind.Walk)act.target=V(.3f,0,2.3f);
            }
        }
        EditorUtility.SetDirty(b);
        var vote=Load("Myth_ChurchStateVote");Undo.RecordObject(vote,"Voting camera clearance");
        Frame(vote,2,V(-3.8f,2.5f,-176),V(-3.5f,2.4f,-175.7f),V(-.9f,1.1f,-173),44);
        Frame(vote,5,V(-4,2.5f,-176),V(-3.7f,2.4f,-175.7f),V(-.6f,1.1f,-171),50);
        EditorUtility.SetDirty(vote);
        // Fixed legs must never be lowered into a chair by the seated-body offset.
        foreach(var d in Resources.LoadAll<HeritageReelDefinition>("HeritageReels"))
            foreach(var a in d.actors)
                if(a.upperBodyOnly&&a.seated){a.seated=false;EditorUtility.SetDirty(d);}
        const string path="Assets/MalolosRush/Art/Reels/Resources/ReelModels/karatig_release_v01/Reel_Game_Karatig_Forward.prefab";
        var vehicle=PrefabUtility.LoadPrefabContents(path);
        vehicle.transform.GetChild(0).localRotation=Quaternion.identity;
        PrefabUtility.SaveAsPrefabAsset(vehicle,path);PrefabUtility.UnloadPrefabContents(vehicle);
        AssetDatabase.SaveAssets();
    }
}
#endif
