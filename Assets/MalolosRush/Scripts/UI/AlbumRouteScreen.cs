using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>The approved v03 album route, with live labels and selectable landmark pins.
/// This menu does not rebuild the game world or grant puzzle/clothing rewards.</summary>
public sealed class AlbumRouteScreen : MonoBehaviour
{
    public const string ResourceFolder = "AlbumRoute_v03/";
    public const string PieceMaskPrefix = "AlbumPieceMask_v1_";
    static readonly string[] Ids = { "sti_student_id", "malolos_flyover", "paseo_del_congreso", "barasoain_church",
        "casa_real_shrine", "malolos_cathedral", "bahay_paaralan", "outer_road_transition" };
    static readonly string[] Names = { "School start", "Malolos Flyover", "Paseo del Congreso", "Barasoain Church",
        "Casa Real Shrine", "Malolos Cathedral", "Bahay Paaralan", "Saint Elizabeth transition" };
    static readonly string[] ShortNames = { "SCHOOL START", "FLYOVER", "PASEO", "BARASOAIN", "CASA REAL", "CATHEDRAL", "KABABAIHAN", "ST. ELIZABETH" };
    // Same north-up display projection as the approved browser map. Distances are simplified.
    static readonly Vector2[] PinPoints = { new(278,270), new(277,115), new(237,46), new(151,46),
        new(59,46), new(104,125), new(36,143), new(210,316) };
    static readonly Vector2[] RouteAnchors = { new(287.3f,289.11f), new(290,84.53f), new(239.05f,46), new(144.79f,46),
        new(75.86f,46), new(64.39f,103.2f), new(30,116.2f), new(215.97f,315.96f) };
    static readonly Color Backdrop = new Color32(38,78,101,255), Paper = new Color32(244,227,190,255);
    static readonly Color Brown = new Color32(105,85,57,255), Muted = new Color32(137,117,77,255);
    RectTransform design, map, pins;
    TMP_Text selectedTitle, selectedCount;
    Image selectedImage, selectedFill;
    IReadOnlyList<RelicDefinition> relics;
    Action onRelics, onClosed;
    float height;
    int selected = 3;
    bool closing;

    public static AlbumRouteScreen Open(Canvas canvas, IReadOnlyList<RelicDefinition> definitions,
        Action viewRelics = null, Action closed = null)
    {
        var root = new GameObject("AlbumRouteScreen", typeof(RectTransform));
        root.transform.SetParent(canvas.rootCanvas.transform, false);
        MalolosUI.Stretch((RectTransform)root.transform);
        root.transform.SetAsLastSibling();
        var screen = root.AddComponent<AlbumRouteScreen>();
        screen.relics = definitions;
        screen.onRelics = viewRelics;
        screen.onClosed = closed;
        screen.Build();
        return screen;
    }

    // Read-only adapter for the planned album system. No sample 6/9 progress and no save writes.
    // Collectible spawning/bonus grants and wardrobe integration are a separate feature step.
    public static int Pieces(string relicId)
    {
        int mask = PlayerPrefs.GetInt(PieceMaskPrefix + relicId, 0) & 511;
        int count = 0;
        for (int bit = 0; bit < 9; bit++) if ((mask & (1 << bit)) != 0) count++;
        return count;
    }

    public void Close()
    {
        if (closing) return;
        closing = true;
        onClosed?.Invoke();
        if (Application.isPlaying) Destroy(gameObject); else DestroyImmediate(gameObject);
    }

    void Update() { if (Input.GetKeyDown(KeyCode.Escape)) Close(); }

    static Sprite Art(string name) => Resources.Load<Sprite>(ResourceFolder + name);

    void Build()
    {
        design = MalolosUI.DesignRoot((RectTransform)transform, "AlbumRoute", out height);
        float top = Screen.height > 0 ? (Screen.height - Screen.safeArea.yMax) / Screen.height * height : 0;
        float bottom = Screen.height > 0 ? Screen.safeArea.yMin / Screen.height * height : 0;
        MalolosUI.Stretch(MalolosUI.Img(design, "Backdrop", null, Backdrop, true).rectTransform);
        var dots = MalolosUI.Img(design, "Dots", MalolosUI.Art.halftone, new Color(1,1,1,.055f));
        dots.type = Image.Type.Tiled; dots.preserveAspect = false; MalolosUI.Stretch(dots.rectTransform);

        MenuNavigation.Back(design, top, Close);
        Label(design, "THE PLACES WE DISCOVER", 427, top+77, 548, 32, 24, new Color(.8f,.87f,.85f), false, TextAlignmentOptions.Left);
        Label(design, "MY MALOLOS ALBUM", 427, top+124, 548, 68, 55, Color.white, true, TextAlignmentOptions.Left);

        int total = 0, complete = 0;
        foreach (var id in Ids) { int found=Pieces(id); total+=found; if(found==9)complete++; }
        MalolosUI.PlaceC(MalolosUI.Img(design,"Book",Art("Album_Book"),Color.white).rectTransform,75,top+233,64,64);
        Label(design,$"{total} / 72 PIECES",373,top+220,500,55,43,Color.white,false,TextAlignmentOptions.Left);
        Label(design,"8 landmark stories to complete",373,top+260,500,34,25,new Color(.75f,.83f,.82f),false,TextAlignmentOptions.Left);
        var chapter = MalolosUI.Img(design,"CompleteStories",MalolosUI.Rounded,new Color32(22,53,77,255)).rectTransform;
        MalolosUI.PlaceC(chapter,666,top+234,114,62);
        Label(chapter,$"{complete} / 8",57,31,110,52,34,Color.white);

        float mapY=top+310, mapH=Mathf.Max(360,height-top-bottom-654);
        var outer = MalolosUI.Img(design,"MapOutline",MalolosUI.Rounded,MalolosUI.Ink).rectTransform;
        MalolosUI.PlaceC(outer,380,mapY+mapH/2,694,mapH);
        map = MalolosUI.Img(outer,"MapPaper",MalolosUI.Rounded,Paper).rectTransform;
        MalolosUI.Stretch(map,7);
        float w=680, h=mapH-14;
        // Soft folds are just UI decoration; no invented river or city streets.
        var fold=MalolosUI.Img(map,"PaperFold",null,new Color(.65f,.51f,.29f,.045f)).rectTransform;
        MalolosUI.PlaceC(fold,w*.5f,h*.5f,13,h-20);
        var fold2=MalolosUI.Img(map,"PaperFoldAcross",null,new Color(.65f,.51f,.29f,.04f)).rectTransform;
        MalolosUI.PlaceC(fold2,w*.5f,h*.5f,w-20,10);
        var trail=MalolosUI.Img(map,"ClosedRoute",Art("Route_Trail_Loop"),Color.white);
        trail.preserveAspect=false;MalolosUI.Stretch(trail.rectTransform);
        for(int i=0;i<PinPoints.Length;i++) Line(map,"Leader"+i,
            new Vector2(RouteAnchors[i].x/330*w,RouteAnchors[i].y/420*h),
            new Vector2(Mathf.Clamp(PinPoints[i].x/330*w,92,w-92),PinPoints[i].y/420*h));
        Arrow(map,w*288/330,h*240/420,0);Arrow(map,w*205/330,h*46/420,90);
        Arrow(map,w*131/330,h*247/420,180);Arrow(map,w*250/330,h*379/420,270);
        Label(map,"N",w*.63f,h*.53f,50,28,22,new Color(.6f,.51f,.35f,.6f));
        Label(map,"+",w*.63f,h*.58f,75,75,70,new Color(.6f,.51f,.35f,.45f));
        Label(map,"A LANDMARK COLLECTION TRAIL",w*.45f,h-31,w*.86f,35,19,Muted,false,TextAlignmentOptions.Left);
        pins=MalolosUI.Rect(map,"LandmarkPins");MalolosUI.Stretch(pins);

        float cardY=height-bottom-217;
        var card=MalolosUI.Card(design,"SelectedLandmark",MalolosUI.Cream,out var face);
        MalolosUI.PlaceC(card,380,cardY,684,184);
        selectedImage=MalolosUI.Img(face,"LandmarkImage",null,Color.white);
        MalolosUI.PlaceC(selectedImage.rectTransform,87,92,134,134);
        Label(face,"SELECTED LANDMARK",400,34,452,28,17,Muted,false,TextAlignmentOptions.Left);
        selectedTitle=Label(face,"",400,77,452,51,39,MalolosUI.Ink,false,TextAlignmentOptions.Left);
        selectedTitle.enableAutoSizing=true;selectedTitle.fontSizeMin=23;selectedTitle.fontSizeMax=39;
        var track=MalolosUI.Img(face,"ProgressTrack",MalolosUI.Rounded,new Color32(194,178,140,255)).rectTransform;
        MalolosUI.PlaceC(track,405,117,450,13);
        selectedFill=MalolosUI.Img(track,"ProgressFill",MalolosUI.Rounded,new Color32(74,135,104,255));
        selectedFill.preserveAspect=false;
        selectedCount=Label(face,"",400,152,452,30,20,Muted,false,TextAlignmentOptions.Left);

        // The existing, functional relic catalogue stays available until puzzle earning is implemented.
        Button(design,"ViewRelics","HERITAGE RELICS",380,height-bottom-70,470,82,MalolosUI.Yellow,MalolosUI.YellowDark,
            ()=>{Close();onRelics?.Invoke();},37);
        RenderPins(w,h);
        RefreshSelection();
    }

    void RenderPins(float w,float h)
    {
        for(int childIndex=pins.childCount-1;childIndex>=0;childIndex--)
        { var child=pins.GetChild(childIndex);if(Application.isPlaying)Destroy(child.gameObject);else DestroyImmediate(child.gameObject); }
        for(int i=0;i<Ids.Length;i++)
        {
            int index=i;bool active=i==selected;
            float x=Mathf.Clamp(PinPoints[i].x/330*w,92,w-92),y=PinPoints[i].y/420*h;
            var root=MalolosUI.Rect(pins,"Pin_"+Ids[i]);
            MalolosUI.PlaceC(root,x,y,144,132);
            var hit=root.gameObject.AddComponent<Image>();hit.color=Color.clear;
            var button=root.gameObject.AddComponent<UnityEngine.UI.Button>();button.targetGraphic=hit;button.transition=Selectable.Transition.None;
            button.onClick.AddListener(()=>{AudioManager.Play(AudioManager.Sfx.ButtonConfirm);selected=index;RenderPins(w,h);RefreshSelection();});
            root.gameObject.AddComponent<PressPop>();
            var marker=MalolosUI.Img(root,"Marker",Art(active?"Map_Pin_Active":"Map_Pin_Idle"),Color.white).rectTransform;
            MalolosUI.PlaceC(marker,72,66,active?96:76,active?112:92);
            if(active)MalolosUI.PlaceC(MalolosUI.Img(root,"SelectedBook",Art("Album_Book"),Color.white).rectTransform,72,54,39,39);
            else MalolosUI.PlaceC(MalolosUI.Img(root,"MarkerDot",MalolosUI.Rounded,Brown).rectTransform,72,52,15,15);
            var label=Label(root,ShortNames[i],72,active?138:125,164,38,active?27:23,active?Color.white:Brown);
            label.enableAutoSizing=true;label.fontSizeMin=16;label.fontSizeMax=active?27:23;
            var plate=MalolosUI.Img(root,"LabelPlate",MalolosUI.Rounded,active?MalolosUI.Ink:Paper).rectTransform;
            MalolosUI.PlaceC(plate,72,active?138:125,active?170:164,38);plate.SetSiblingIndex(label.transform.GetSiblingIndex());
            if(active)
            {
                var badge=MalolosUI.Img(root,"PieceBadge",MalolosUI.Rounded,MalolosUI.Yellow).rectTransform;
                MalolosUI.PlaceC(badge,127,18,62,38);
                Label(badge,$"{Pieces(Ids[i])}/9",31,19,60,36,25,Brown);
            }
        }
    }

    void RefreshSelection()
    {
        RelicDefinition relic=null;
        if(relics!=null)foreach(var r in relics)if(r!=null&&r.relicId==Ids[selected]){relic=r;break;}
        selectedTitle.text=Names[selected].ToUpperInvariant();
        selectedImage.sprite=selected==3?Art("Barasoain_Render"):(relic!=null?relic.icon:MalolosUI.Art.relic);
        int count=Pieces(Ids[selected]);selectedCount.text=$"{count} / 9 pieces";
        var fill=selectedFill.rectTransform;
        fill.anchorMin=Vector2.zero;fill.anchorMax=new Vector2(count/9f,1);fill.offsetMin=fill.offsetMax=Vector2.zero;
        selectedFill.enabled=count>0;
    }

    static TMP_Text Label(Transform parent,string text,float x,float y,float w,float h,float size,Color color,
        bool outline=false,TextAlignmentOptions align=TextAlignmentOptions.Center)
    {
        var t=MalolosUI.Text(parent,text,size,size<=22?MalolosUI.BodyFont:MalolosUI.TitleFont,color,align);
        MalolosUI.PlaceC(t.rectTransform,x,y,w,h);if(outline)MalolosUI.Outlined(t,.23f,.7f);return t;
    }

    static void Button(Transform parent,string name,string text,float x,float y,float w,float h,Color color,Color edge,Action click,float size)
    {
        var rt=MalolosUI.Chunky(parent,name,color,edge,out var face,7,4,click,false);
        MalolosUI.PlaceC(rt,x,y,w,h);
        var label=MalolosUI.Text(face,text,size,MalolosUI.TitleFont,w>200?Color.white:MalolosUI.Ink);
        MalolosUI.Stretch(label.rectTransform,3);if(w>200)MalolosUI.Outlined(label,.23f,.7f);
    }

    static void Line(Transform parent,string name,Vector2 a,Vector2 b)
    {
        var delta=b-a;
        var rt=MalolosUI.Img(parent,name,null,new Color(.55f,.45f,.28f,.45f)).rectTransform;
        MalolosUI.PlaceC(rt,(a.x+b.x)/2,(a.y+b.y)/2,delta.magnitude,1.7f);
        rt.localEulerAngles=new Vector3(0,0,-Mathf.Atan2(delta.y,delta.x)*Mathf.Rad2Deg);
    }

    static void Arrow(Transform parent,float x,float y,float degrees)
    {
        var arrow=Label(parent,"^",x,y,28,34,38,new Color32(168,141,88,255));
        arrow.rectTransform.localEulerAngles=new Vector3(0,0,degrees);
    }
}
