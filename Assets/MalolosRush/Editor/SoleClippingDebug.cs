using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using MalolosRush.Riding.SkinSwap;

/// <summary>Editor-only live geometry probe. Never changes road, camera, animation or model transforms.</summary>
[InitializeOnLoad]
public static class SoleClippingDebug
{
    const string Menu = "Malolos Rush/Skins/Debug/Sole and Road Overlay";
    const string Key = "MalolosRush.SoleRoadDebug";
    public struct Reading { public Vector3 left, right; public bool hasLeft, hasRight; }
    static readonly List<Vector3> leftPoints = new(), rightPoints = new();
    static readonly List<string> violations = new();
    static readonly Dictionary<SkinnedMeshRenderer, int[][]> indices = new();
    static Mesh baked;
    static int lastFrame = -1;
    static RiderSkinBinding current;
    static Reading reading;
    static Vector3 roadLeft, roadRight;
    static bool hasRoadLeft, hasRoadRight;
    static string phase;
    public static bool Enabled => SessionState.GetBool(Key, false);

    static SoleClippingDebug() { EditorApplication.update += Tick; SceneView.duringSceneGui += Draw; }
    [MenuItem(Menu)] public static void Toggle()
    {
        SessionState.SetBool(Key, !Enabled); lastFrame=-1;
        if(!Enabled) { indices.Clear(); current=null; }
        SceneView.RepaintAll();
    }
    [MenuItem(Menu, true)] static bool ValidateToggle() { UnityEditor.Menu.SetChecked(Menu, Enabled); return true; }
    [MenuItem("Malolos Rush/Skins/Debug/Export Sole Violations")]
    public static void Export()
    {
        string folder=Path.Combine(Directory.GetParent(Application.dataPath).FullName,"Logs/Codex/SoleClipping");
        Directory.CreateDirectory(folder);
        File.WriteAllLines(Path.Combine(folder,"SoleViolations.csv"),new[]{"frame,time,state,side,soleY,roadY,penetrationM"});
        File.AppendAllLines(Path.Combine(folder,"SoleViolations.csv"),violations);
        Debug.Log("Sole debug exported "+violations.Count+" below-road samples to "+folder);
    }
    static float Weight(BoneWeight w, Transform[] bones, Transform foot)
    {
        float value=0; int[] ids={w.boneIndex0,w.boneIndex1,w.boneIndex2,w.boneIndex3};
        float[] weights={w.weight0,w.weight1,w.weight2,w.weight3};
        for(int i=0;i<4;i++)if(ids[i]>=0&&ids[i]<bones.Length&&bones[ids[i]]!=null&&
            (bones[ids[i]]==foot||bones[ids[i]].IsChildOf(foot)))value+=weights[i];
        return value;
    }
    public static Reading Measure(RiderSkinBinding binding)
    {
        leftPoints.Clear();rightPoints.Clear();
        if(binding==null||binding.leftFoot==null||binding.rightFoot==null)return default;
        if(baked==null)baked=new Mesh { name="Sole debug bake",hideFlags=HideFlags.HideAndDontSave };
        foreach(var r in binding.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            if(!r.enabled||r.sharedMesh==null)continue;
            if(!indices.TryGetValue(r,out var groups))
            {
                var l=new List<int>();var rr=new List<int>();var weights=r.sharedMesh.boneWeights;
                for(int i=0;i<weights.Length;i++){
                    if(Weight(weights[i],r.bones,binding.leftFoot)>.35f)l.Add(i);
                    if(Weight(weights[i],r.bones,binding.rightFoot)>.35f)rr.Add(i);
                }
                groups=new[]{l.ToArray(),rr.ToArray()};indices[r]=groups;
            }
            if(groups[0].Length+groups[1].Length==0)continue;
            r.BakeMesh(baked,false);var vertices=baked.vertices;
            // These imported FBX rigs bake their effective rig scale into vertices.
            // Multiplying TransformPoint again applies the import scale twice.
            foreach(int i in groups[0])if(i<vertices.Length)leftPoints.Add(r.transform.position+r.transform.rotation*vertices[i]);
            foreach(int i in groups[1])if(i<vertices.Length)rightPoints.Add(r.transform.position+r.transform.rotation*vertices[i]);
        }
        return new Reading { left=Lowest(leftPoints),right=Lowest(rightPoints),hasLeft=leftPoints.Count>0,hasRight=rightPoints.Count>0 };
    }
    static Vector3 Lowest(List<Vector3> points)
    {
        Vector3 low=Vector3.zero;float min=float.PositiveInfinity;
        foreach(var p in points)if(p.y<min){min=p.y;low=p;}return low;
    }
    static bool Road(Vector3 sole, Transform actor, out Vector3 hitPoint)
    {
        hitPoint=default;float best=float.NegativeInfinity;
        foreach(var hit in Physics.RaycastAll(sole+Vector3.up*3,Vector3.down,15,~0,QueryTriggerInteraction.Ignore))
        {
            if(hit.collider.transform.IsChildOf(actor)||hit.normal.y<.65f)continue;
            // Road colliders, not a shoe, player capsule or motorcycle footrest.
            string n=hit.collider.name.ToLowerInvariant();
            if(!n.Contains("road")&&!n.Contains("ground")&&!n.Contains("lane")&&!n.Contains("floor"))continue;
            if(hit.point.y>best){best=hit.point.y;hitPoint=hit.point;}
        }
        return best>float.NegativeInfinity;
    }
    static void Tick()
    {
        if(!Enabled||!EditorApplication.isPlaying||Time.frameCount==lastFrame)return;
        lastFrame=Time.frameCount;var player=UnityEngine.Object.FindFirstObjectByType<PlayerSkinController>();
        if(player==null||player.CurrentBinding==null)return;
        if(current!=player.CurrentBinding){current=player.CurrentBinding;indices.Clear();}
        reading=Measure(current);
        var animator=current.animator;
        phase=animator!=null?animator.GetCurrentAnimatorStateInfo(0).shortNameHash+"@"+animator.GetCurrentAnimatorStateInfo(0).normalizedTime.ToString("F3"):"NoAnimator";
        if(animator!=null)foreach(string state in new[]{"Run","Jump","Slide","Caught"})if(animator.GetCurrentAnimatorStateInfo(0).IsName(state))phase=state+"@"+animator.GetCurrentAnimatorStateInfo(0).normalizedTime.ToString("F3");
        var ride=player.GetComponent<MotorcycleRideController>();if(ride!=null&&ride.IsRiding)phase="Bike/"+phase;
        hasRoadLeft=reading.hasLeft&&Road(reading.left,player.transform,out roadLeft);
        hasRoadRight=reading.hasRight&&Road(reading.right,player.transform,out roadRight);
        Record("L",reading.left,roadLeft,hasRoadLeft);Record("R",reading.right,roadRight,hasRoadRight);
        SceneView.RepaintAll();
    }
    static void Record(string side,Vector3 sole,Vector3 road,bool valid)
    {
        if(!valid||sole.y>=road.y-.01f)return;
        violations.Add(string.Format(System.Globalization.CultureInfo.InvariantCulture,"{0},{1:F4},{2},{3},{4:F5},{5:F5},{6:F5}",Time.frameCount,Time.time,phase,side,sole.y,road.y,road.y-sole.y));
        if(violations.Count>12000)violations.RemoveAt(0);
    }
    static void Draw(SceneView view)
    {
        if(!Enabled||current==null)return;
        Mark(reading.left,roadLeft,hasRoadLeft,"L");Mark(reading.right,roadRight,hasRoadRight,"R");
        Handles.color=Color.white;Handles.Label(current.transform.position+Vector3.up*1.8f,"Sole debug | "+phase+" | frame "+lastFrame+" | violations "+violations.Count);
    }
    static void Mark(Vector3 sole,Vector3 road,bool valid,string side)
    {
        Handles.color=valid&&sole.y<road.y-.01f?Color.red:Color.green;
        Handles.DrawWireDisc(sole,Vector3.up,.045f);
        if(valid){Handles.DrawLine(road-Vector3.right*.25f,road+Vector3.right*.25f);Handles.DrawLine(sole,road);}
        Handles.Label(sole+Vector3.right*.08f,side+" "+(valid?((sole.y-road.y)*100).ToString("F1")+" cm":"NO ROAD HIT"));
    }
}
