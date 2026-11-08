using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Photo-referenced, temporary STI lobby. Coordinates follow the exit, then a right turn
/// onto the existing run axis. No gameplay geometry, colliders or scene assets are modified.</summary>
public sealed class OpeningStage
{
    public const float LobbyY = 1.2f, DoorS = -40.8f, StairTop = -39.6f, TreadDepth = .48f,
        Rise = .15f, LobbyBack = -52f, Half = 4.5f;
    public const int Treads = 8;
    public const float StairEnd = StairTop + Treads * TreadDepth;
    public const float TurnEnd = -27f, TurnRadius = 3f;
    public const float TurnStart = TurnEnd - TurnRadius * Mathf.PI * .5f;
    public static string SchoolName = "STI COLLEGE MALOLOS";
    public GameObject Root { get; private set; }
    readonly Vector3 O, F, R;
    readonly float groundY;
    readonly Dictionary<Color, Material> mats = new();
    readonly List<Mesh> meshes = new();
    readonly List<(Renderer renderer,bool off)> occluders = new();
    static Shader shader;
    static readonly Color Cream = new(.88f,.86f,.79f), Concrete = new(.58f,.57f,.52f),
        Yellow = new(.96f,.79f,.13f), Blue = new(.06f,.24f,.49f), Metal = new(.43f,.46f,.47f),
        Ink = new(.09f,.11f,.13f), White = new(.93f,.92f,.86f), Glass = new(.54f,.77f,.84f,.12f);

    public OpeningStage(Vector3 origin, Vector3 forward, Vector3 right, float ground)
    { O=origin; F=forward; R=right; groundY=ground; }

    // A straight flight out of the doors, a sidewalk landing, then a real quarter-circle RIGHT turn.
    // End position and tangent equal the untouched gameplay start axis (s=0, forward=F).
    public static Vector3 Route(float s)
    {
        if(s >= TurnEnd) return new Vector3(0,0,s);
        float a = Mathf.Clamp((s-TurnStart)/TurnRadius,0,Mathf.PI*.5f);
        Vector3 p = new(TurnRadius-TurnRadius*Mathf.Sin(a),0,TurnEnd-TurnRadius*Mathf.Cos(a));
        if(s < TurnStart) p.x -= s-TurnStart;
        return p;
    }
    public static Vector3 Tangent(float s)
    {
        float a=Mathf.Clamp((s-TurnStart)/TurnRadius,0,Mathf.PI*.5f);
        return new Vector3(-Mathf.Cos(a),0,Mathf.Sin(a));
    }
    public static float FloorY(float s)
    {
        if(s <= StairTop) return LobbyY;
        float u=(s-StairTop)/TreadDepth;
        if(u >= Treads) return 0;
        int n=Mathf.FloorToInt(u);
        return LobbyY-Rise*n-Rise*Mathf.SmoothStep(0,1,Mathf.Clamp01((u-n)/.3f));
    }
    public Vector3 Forward(float s) { var t=Tangent(s); return R*t.x+F*t.z; }
    public Vector3 Right(float s) => Vector3.Cross(Vector3.up,Forward(s));
    public Vector3 W(float s,float lat,float y)
    { var p=Route(s); return O+R*p.x+F*p.z+Right(s)*lat+Vector3.up*(groundY+y); }

    static void Release(Object o) { if(o==null)return; if(Application.isPlaying) Object.Destroy(o); else Object.DestroyImmediate(o); }
    Material Mat(Color c)
    {
        if(mats.TryGetValue(c,out var m)) return m;
        if(shader==null) shader=Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        m=new Material(shader) { name="IntroPalette", color=c, enableInstancing=true };
        if(m.HasProperty("_BaseColor"))m.SetColor("_BaseColor",c);
        if(m.HasProperty("_Smoothness"))m.SetFloat("_Smoothness",c==Metal?.45f:.18f);
        if(c.a<1)
        {
            m.SetFloat("_Surface",1); m.SetFloat("_SrcBlend",(float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend",(float)BlendMode.OneMinusSrcAlpha); m.SetFloat("_ZWrite",0);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.renderQueue=(int)RenderQueue.Transparent;
        }
        return mats[c]=m;
    }
    GameObject Prim(PrimitiveType type,string name,Color color)
    {
        var g=GameObject.CreatePrimitive(type); g.name=name; g.transform.SetParent(Root.transform,false);
        Release(g.GetComponent<Collider>());
        var r=g.GetComponent<Renderer>();r.sharedMaterial=Mat(color);
        r.shadowCastingMode=color.a<1?ShadowCastingMode.Off:ShadowCastingMode.On;
        return g;
    }
    GameObject Box(string name,float s0,float s1,float l0,float l1,float y0,float y1,Color color)
    {
        var g=Prim(PrimitiveType.Cube,name,color); float s=(s0+s1)*.5f;
        g.transform.SetPositionAndRotation(W(s,(l0+l1)*.5f,(y0+y1)*.5f),Quaternion.LookRotation(Forward(s)));
        g.transform.localScale=new Vector3(Mathf.Abs(l1-l0),Mathf.Abs(y1-y0),Mathf.Abs(s1-s0));return g;
    }
    void Beam(string name,Vector3 a,Vector3 b,float thick,Color color)
    {
        var g=Prim(PrimitiveType.Cube,name,color);
        g.transform.SetPositionAndRotation((a+b)*.5f,Quaternion.LookRotation(b-a));
        g.transform.localScale=new Vector3(thick,thick,Vector3.Distance(a,b));
    }
    void Label(string text,float size,Vector3 pos,Vector3 facing,float width=2,Color? color=null)
    {
        var go=new GameObject("Label_"+text,typeof(RectTransform));go.transform.SetParent(Root.transform,false);
        var t=go.AddComponent<TextMeshPro>();t.font=MalolosUI.TitleFont;t.text=text;t.fontSize=size*7.5f;
        t.color=color??Ink;t.alignment=TextAlignmentOptions.Center;t.textWrappingMode=TextWrappingModes.NoWrap;
        t.rectTransform.sizeDelta=new Vector2(width,.6f);
        go.transform.SetPositionAndRotation(pos,Quaternion.LookRotation(-facing));
    }
    void Disc(string name,float s,float lat,float y,float diameter,Color color,Vector3 normal)
    {
        var g=Prim(PrimitiveType.Cylinder,name,color);
        g.transform.SetPositionAndRotation(W(s,lat,y),Quaternion.FromToRotation(Vector3.up,normal));
        g.transform.localScale=new Vector3(diameter,.015f,diameter);
    }
    void Bench(float s,float lat)
    {
        Color wood=new(.39f,.20f,.10f);
        for(int i=0;i<3;i++)Box("BenchSlat",s-1.15f,s+1.15f,lat-.31f+i*.21f,lat-.13f+i*.21f,LobbyY+.43f,LobbyY+.49f,wood);
        foreach(float x in new[]{s-.95f,s+.95f})Box("BenchFrame",x-.04f,x+.04f,lat-.3f,lat+.3f,LobbyY,LobbyY+.43f,Ink);
    }
    void Shrub(float s,float lat)
    {
        Box("ConcretePlanter",s-.5f,s+.5f,lat-.5f,lat+.5f,0,.35f,Concrete);
        // Octahedral low-poly shrubs: 32 triangles instead of four Unity spheres.
        for(int i=0;i<4;i++)
        {
            var mesh=new Mesh { name="IntroShrub" };
            mesh.vertices=new[]{Vector3.up,Vector3.right,Vector3.forward,Vector3.left,Vector3.back,Vector3.down};
            mesh.triangles=new[]{0,2,1,0,3,2,0,4,3,0,1,4,5,1,2,5,2,3,5,3,4,5,4,1};mesh.RecalculateNormals();meshes.Add(mesh);
            var g=new GameObject("Shrub",typeof(MeshFilter),typeof(MeshRenderer));g.transform.SetParent(Root.transform,false);
            g.GetComponent<MeshFilter>().sharedMesh=mesh;g.GetComponent<MeshRenderer>().sharedMaterial=Mat(new Color(.23f,.39f,.16f));
            g.transform.position=W(s+(i%2-.5f)*.38f,lat+(i/2-.5f)*.38f,.64f);g.transform.localScale=new Vector3(.48f,.45f,.48f);
        }
    }
    public void Build()
    {
        Root=new GameObject("Intro_Stage");float top=LobbyY+7.4f;
        // This temporary set occupies the plot behind the start line. The adjacent restaurant's
        // baked exterior otherwise cuts through the cameras. Only its visuals are masked; the
        // real school, city, roads, physics and authored scene remain untouched.
        var adjacent=GameObject.Find("08_Cassys_Restaurant");
        if(adjacent!=null)foreach(var r in adjacent.GetComponentsInChildren<Renderer>(true))
        {occluders.Add((r,r.forceRenderingOff));r.forceRenderingOff=true;}
        Vector3 exit=Forward(DoorS), right=Right(DoorS);
        Box("TileFloor",LobbyBack,StairTop,-Half,Half,0,LobbyY,Cream);
        Color grout=new(.72f,.72f,.68f);
        for(float s=LobbyBack;s<DoorS;s+=1.05f)Box("TileJoint",s,s+.012f,-Half,Half,LobbyY+.002f,LobbyY+.005f,grout);
        for(float l=-Half;l<Half;l+=1.05f)Box("TileJoint",LobbyBack,DoorS,l,l+.012f,LobbyY+.002f,LobbyY+.005f,grout);
        // Photos looking OUT: yellow reception wall at right; artwork/glazed wall at left.
        Box("YellowReceptionWall",LobbyBack,DoorS,Half,Half+.18f,LobbyY,top,Yellow);
        foreach(float s in new[]{LobbyBack,DoorS-1.3f})
            Box("ConcreteColumn",s,s+.7f,Half-.02f,Half+.22f,LobbyY,top,Concrete);
        Box("MuralColumn",DoorS-4.2f,DoorS-1.5f,-Half-.2f,-Half,LobbyY,top,Concrete);
        Box("MuralInset",DoorS-3.9f,DoorS-1.8f,-Half+.01f,-Half+.04f,LobbyY+1.2f,top-.6f,Blue);
        // Abstract flowing mural built from a small vertex-coloured strip mesh, never the supplied photo.
        BuildMural(DoorS-3.85f,DoorS-1.85f,-Half+.055f,LobbyY+1.25f,top-.65f);
        Box("LeftInteriorGlass",LobbyBack,DoorS-4.25f,-Half-.08f,-Half,LobbyY,top,Glass);
        for(float s=LobbyBack;s<DoorS-4;s+=1.5f)Box("InteriorMullion",s,s+.045f,-Half-.1f,-Half+.04f,LobbyY,top,Metal);
        Box("GlassFrost",LobbyBack,DoorS-4.25f,-Half+.01f,-Half+.02f,LobbyY+1.45f,LobbyY+1.82f,new Color(.66f,.74f,.68f));
        // Visible hallway below cream mezzanine, rather than a closed yellow back wall.
        Box("HallFloor",LobbyBack-4,LobbyBack,-Half,Half,0,LobbyY,Cream);
        Box("HallBack",LobbyBack-4.1f,LobbyBack-4,-Half,Half,LobbyY,LobbyY+2.9f,Concrete);
        Box("MezzanineFascia",LobbyBack-.4f,LobbyBack,-Half,Half,LobbyY+2.8f,LobbyY+4.4f,White);
        Box("HallCeiling",LobbyBack-4,LobbyBack,-Half,Half,LobbyY+2.8f,LobbyY+2.95f,White);
        foreach(float lat in new[]{-3.5f,3.5f})Box("HallColumn",LobbyBack-.5f,LobbyBack+.15f,lat-.35f,lat+.35f,LobbyY,LobbyY+4.4f,Concrete);
        Box("HallGlazing",LobbyBack-2.3f,LobbyBack-2.25f,-3.1f,3.1f,LobbyY,LobbyY+2.65f,Glass);
        for(int i=-3;i<=3;i++)Box("HallDoorFrame",LobbyBack-2.35f,LobbyBack-2.2f,i-.02f,i+.02f,LobbyY,LobbyY+2.65f,Metal);
        // Double-height cream ceiling, panel joints and recessed fixtures.
        Box("Ceiling",LobbyBack,DoorS+.8f,-Half,Half,top,top+.15f,White);
        for(float s=LobbyBack;s<DoorS;s+=1.2f)Box("CeilingJoint",s,s+.015f,-Half,Half,top-.006f,top,grout);
        for(float l=-Half;l<Half;l+=1.2f)Box("CeilingJoint",LobbyBack,DoorS,l,l+.015f,top-.006f,top,grout);
        foreach(float s in new[]{LobbyBack+2,DoorS-3})foreach(float l in new[]{-2.5f,0f,2.5f})
            Disc("Downlight",s,l,top-.025f,.16f,White,Vector3.up);
        // Tall concrete portal and silver window grid above the navy-blue door portal.
        foreach(float l in new[]{-Half,Half})Box("EntrancePier",DoorS-.2f,DoorS+.3f,l-.25f,l+.25f,LobbyY,top,Concrete);
        Box("EntranceLintel",DoorS-.2f,DoorS+.3f,-Half,Half,top-.45f,top,Concrete);
        Box("HighEntranceGlass",DoorS,DoorS+.025f,-Half+.3f,Half-.3f,LobbyY+2.9f,top-.45f,Glass);
        for(float y=LobbyY+2.9f;y<top-.4f;y+=.8f)Box("WindowTransom",DoorS-.02f,DoorS+.06f,-Half+.3f,Half-.3f,y,y+.04f,Metal);
        foreach(float l in new[]{-Half+.3f,-1.4f,1.4f,Half-.3f})Box("WindowMullion",DoorS-.02f,DoorS+.06f,l-.025f,l+.025f,LobbyY+2.9f,top-.45f,Metal);
        Box("BlueDoorHeader",DoorS-.15f,DoorS+.15f,-2.35f,2.35f,LobbyY+2.8f,LobbyY+3.1f,Blue);
        foreach(float l in new[]{-2.2f,2.2f})Box("BlueDoorPost",DoorS-.15f,DoorS+.15f,l-.15f,l+.15f,LobbyY,LobbyY+2.8f,Blue);
        foreach(float l in new[]{-3.4f,3.4f})Box("DoorSidelight",DoorS,DoorS+.025f,l-.85f,l+.85f,LobbyY,LobbyY+2.85f,Glass);
        // Door leaves already swung outward at their hinges; centre path stays clear.
        foreach(float l in new[]{-2.02f,2.02f})
        {
            Box("OpenGlassDoor",DoorS,DoorS+1.05f,l-.012f,l+.012f,LobbyY,LobbyY+2.7f,Glass);
            Beam("DoorPull",W(DoorS+.85f,l,LobbyY+.5f),W(DoorS+.85f,l,LobbyY+2.1f),.035f,Metal);
        }
        Box("YellowExitPlate",DoorS-.07f,DoorS-.04f,-1.13f,-.47f,LobbyY+2.38f,LobbyY+2.62f,Yellow);
        Label("EXIT",.27f,W(DoorS-.08f,-.8f,LobbyY+2.5f),-exit,1,Ink);
        Label(SchoolName,.34f,W(DoorS+.17f,0,LobbyY+2.96f),exit,4,White);
        foreach(float l in new[]{-1.05f,1.05f})
            Box("RibbedEntranceMat",DoorS-1.1f,DoorS+.75f,l-.88f,l+.88f,LobbyY+.007f,LobbyY+.018f,Ink);
        // Reception: cream L top, closely spaced silver horizontal flutes, dark TV and FOUR clocks.
        float deskA=DoorS-6.8f,deskB=DoorS-2.2f;
        Box("CounterBody",deskA,deskB,Half-1.65f,Half-.28f,LobbyY,LobbyY+1.02f,Ink);
        for(int i=0;i<24;i++)Box("CounterFlute",deskA,deskB,Half-1.685f,Half-1.64f,LobbyY+.04f+i*.04f,LobbyY+.058f+i*.04f,Metal);
        Box("CounterTop",deskA-.08f,deskB+.08f,Half-1.78f,Half-.23f,LobbyY+1.02f,LobbyY+1.1f,Cream);
        Box("CounterReturn",deskB-.06f,deskB+.08f,Half-1.7f,Half,LobbyY+1.02f,LobbyY+1.1f,Cream);
        Box("WallTVFrame",deskA+1.4f,deskB-.95f,Half-.11f,Half-.02f,LobbyY+2.05f,LobbyY+2.9f,Ink);
        Box("WallTVScreen",deskA+1.44f,deskB-.99f,Half-.12f,Half-.115f,LobbyY+2.09f,LobbyY+2.86f,new Color(.055f,.08f,.10f));
        // Wall coordinates run toward the exit; screen-left to right is the reverse direction.
        string[] cities={"New York","London","Tokyo","Manila"};
        for(int i=0;i<4;i++)
        {
            float s=deskA+.85f+i*.95f;float y=LobbyY+3.4f;
            Disc("ClockRim",s,Half-.065f,y,.46f,Ink,-right);Disc("ClockFace",s,Half-.10f,y,.41f,White,-right);
            Beam("ClockHand",W(s,Half-.13f,y),W(s+.12f,Half-.13f,y+.07f),.012f,Ink);
            Beam("ClockHand",W(s,Half-.13f,y),W(s-.02f,Half-.13f,y+.16f),.012f,Ink);
            Box("ClockCityPlate",s-.4f,s+.4f,Half-.12f,Half-.10f,y-.42f,y-.25f,White);
            Label(cities[i],.13f,W(s,Half-.13f,y-.34f),-right,.9f);
        }
        foreach(float s in new[]{deskA+.65f,deskB-.55f})
        {
            Box("MonitorStand",s-.08f,s+.08f,Half-1.1f,Half-.85f,LobbyY+1.1f,LobbyY+1.3f,Ink);
            Box("Monitor",s-.35f,s+.35f,Half-1.17f,Half-1.1f,LobbyY+1.25f,LobbyY+1.73f,Ink);
            Box("LogBook",s+.25f,s+.65f,Half-1.65f,Half-1.27f,LobbyY+1.1f,LobbyY+1.13f,White);
            for(int j=0;j<7;j++)Box("LedgerLines",s+.27f,s+.63f,Half-1.63f+j*.05f,Half-1.625f+j*.05f,LobbyY+1.131f,LobbyY+1.133f,grout);
        }
        Label("MISSION",.29f,W(LobbyBack+.38f,Half-.04f,LobbyY+2.1f),-right,1.8f);
        Label("VISION",.29f,W(LobbyBack+.38f,-Half+.04f,LobbyY+2.1f),right,1.8f);
        Bench(LobbyBack+1.5f,Half-1);Bench(LobbyBack+1.5f,-Half+1);
        Box("Extinguisher",DoorS-1.45f,DoorS-1.2f,Half-.48f,Half-.2f,LobbyY,LobbyY+.65f,new Color(.63f,.08f,.06f));
        // The queue is beside the walk line, never through the student's feet.
        foreach(float s in new[]{DoorS-2,DoorS-3.9f,DoorS-5.8f})
        {
            Disc("QueueBase",s,-.9f,LobbyY+.025f,.4f,Metal,Vector3.up);
            Beam("QueuePost",W(s,-.9f,LobbyY),W(s,-.9f,LobbyY+.95f),.055f,Metal);
        }
        Beam("BlueQueueBelt",W(DoorS-5.8f,-.9f,LobbyY+.9f),W(DoorS-2,-.9f,LobbyY+.9f),.05f,Blue);
        // Exterior soffit, top landing, eight shallow steps and open stainless side rails.
        Box("EntranceSoffit",DoorS,StairTop+.4f,-Half,Half,LobbyY+3.5f,LobbyY+3.67f,Cream);
        Box("YellowSoffitBand",StairTop+.15f,StairTop+.4f,-Half,Half,LobbyY+3.4f,LobbyY+3.7f,Yellow);
        for(int n=0;n<Treads;n++)
        {
            float a=StairTop+n*TreadDepth,b=a+TreadDepth,y=LobbyY-Rise*(n+1);
            Box("StoneStep",a,b,-3.3f,3.3f,-.08f,y,Concrete);
            Box("SteelNosing",a,a+.028f,-3.3f,3.3f,y+.002f,y+.008f,Metal);
        }
        foreach(float lat in new[]{-2.65f,2.65f})
        {
            Beam("StairHandrail",W(StairTop-.35f,lat,LobbyY+.9f),W(StairEnd+.45f,lat,.9f),.055f,Metal);
            foreach(float s in new[]{StairTop-.25f,StairEnd+.35f})Beam("RailUpright",W(s,lat,FloorY(s)),W(s,lat,FloorY(s)+.9f),.065f,Metal);
            Shrub(StairTop+1,lat+Mathf.Sign(lat)*1.2f);
        }
        Box("FootLanding",StairEnd,TurnStart,-4.1f,4.1f,-.12f,0,Concrete);
        // Only camera-visible sidewalk to the turn; no duplicate gameplay road.
        for(int i=0;i<12;i++)
        {
            float a=Mathf.Lerp(TurnStart,TurnEnd,i/12f),b=Mathf.Lerp(TurnStart,TurnEnd,(i+1)/12f);
            Box("TurningSidewalk",a-.04f,b+.04f,-2.2f,2.2f,-.12f,-.01f,Concrete);
        }
        var lightGo=new GameObject("LobbyFill",typeof(Light));lightGo.transform.SetParent(Root.transform,false);
        lightGo.transform.position=W(DoorS-4,0,LobbyY+4.9f);
        var light=lightGo.GetComponent<Light>();light.type=LightType.Point;light.range=12;light.intensity=2;light.color=new Color(1,.96f,.86f);light.shadows=LightShadows.None;
        Combine();
    }
    void BuildMural(float a,float b,float lat,float y0,float y1)
    {
        Color[] colors={new(.8f,.19f,.08f),new(.99f,.6f,.08f),Yellow,new(.88f,.84f,.70f),new(.33f,.52f,.75f),Blue};
        // Six coloured ribbons follow a gentle S, echoing the photographed orange-to-blue artwork.
        for(int i=0;i<6;i++)for(int j=0;j<12;j++)
        {
            float y=Mathf.Lerp(y0,y1,j/12f),yn=Mathf.Lerp(y0,y1,(j+1)/12f);
            float wave=Mathf.Sin(j/12f*Mathf.PI*2)*.22f;
            float s=Mathf.Lerp(a,b,i/6f)+wave;
            Box("MuralRibbon",s,s+(b-a)/6+.025f,lat,lat+.008f,y,yn,colors[i]);
        }
    }
    void Combine()
    {
        // One renderer per palette material; texts remain separate. No per-frame stage scripts.
        var groups=new Dictionary<Material,List<MeshFilter>>();
        foreach(var mf in Root.GetComponentsInChildren<MeshFilter>())
        {
            if(mf.GetComponent<TextMeshPro>()!=null)continue;
            var mat=mf.GetComponent<MeshRenderer>().sharedMaterial;
            if(!groups.TryGetValue(mat,out var list))groups[mat]=list=new List<MeshFilter>();list.Add(mf);
        }
        foreach(var group in groups)
        {
            var combine=new CombineInstance[group.Value.Count];
            for(int i=0;i<combine.Length;i++)combine[i]=new CombineInstance { mesh=group.Value[i].sharedMesh,transform=Root.transform.worldToLocalMatrix*group.Value[i].transform.localToWorldMatrix };
            var mesh=new Mesh { name="IntroCombined" };mesh.CombineMeshes(combine);meshes.Add(mesh);
            var go=new GameObject("LobbyBatch",typeof(MeshFilter),typeof(MeshRenderer));go.transform.SetParent(Root.transform,false);
            go.GetComponent<MeshFilter>().sharedMesh=mesh;var r=go.GetComponent<MeshRenderer>();r.sharedMaterial=group.Key;
            if(group.Key.color.a<1)r.shadowCastingMode=ShadowCastingMode.Off;
            foreach(var mf in group.Value){mf.gameObject.SetActive(false);Release(mf.gameObject);}
        }
    }
    public void Destroy()
    {
        foreach(var item in occluders)if(item.renderer!=null)item.renderer.forceRenderingOff=item.off;
        occluders.Clear();
        Release(Root);foreach(var m in mats.Values)Release(m);mats.Clear();foreach(var mesh in meshes)Release(mesh);meshes.Clear();
    }
}
