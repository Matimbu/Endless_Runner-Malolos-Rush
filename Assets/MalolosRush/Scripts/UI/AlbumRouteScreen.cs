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
    public const string PieceMaskPrefix = RelicAlbumProgress.LegacyPieceMaskPrefix;
    static readonly string[] Ids = { "sti_student_id", "barasoain_church", "casa_real_shrine", "malolos_cathedral", "bahay_paaralan", "marcelo_del_pilar", "santa_isabel" };
    static readonly string[] Names = { "STI Malolos", "Barasoain Church", "Casa Real Shrine", "Malolos Cathedral", "Bahay Paaralan ng Kababaihan", "Marcelo H. del Pilar", "Santa Isabel Church" };
    static readonly string[] ShortNames = { "STI MALOLOS", "BARASOAIN", "CASA REAL", "CATHEDRAL", "BAHAY PAARALAN", "MARCELO / PENDING", "STA. ISABEL / PENDING" };
    // Existing trail is an illustrative collection map. Pending stops are an inset, not invented world locations.
    static readonly Vector2[] PinPoints = { new(278,270), new(151,46), new(59,46), new(104,125), new(36,166), new(112,284), new(112,364) };
    static readonly Vector2[] RouteAnchors = { new(287.3f,289.11f), new(144.79f,46), new(75.86f,46), new(64.39f,103.2f), new(30,116.2f), new(112,284), new(112,364) };
    static readonly Color Backdrop = new Color32(38,78,101,255), Paper = new Color32(244,227,190,255);
    static readonly Color Brown = new Color32(105,85,57,255), Muted = new Color32(137,117,77,255);
    RectTransform design, map, pins;
    TMP_Text selectedTitle, selectedCount;
    Image selectedImage, selectedFill;
    IReadOnlyList<RelicDefinition> relics;
    Action onRelics, onClosed;
    float height;
    int selected = 1;
    bool closing;
    RelicAlbumCatalog stories;
    RectTransform storyButton;
    RelicAlbumCard activeStory;
    MenuScreen activeBonus;   // Bonus or Stamp Book, whichever is open on top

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
    public static int Pieces(string relicId) => RelicAlbumProgress.LegacyPieceCount(relicId);

    public void Close()
    {
        if (closing) return;
        closing = true;
        onClosed?.Invoke();
        if (Application.isPlaying) Destroy(gameObject); else DestroyImmediate(gameObject);
    }

    void Update() { if (activeStory == null && activeBonus == null && transform.GetSiblingIndex() == transform.parent.childCount - 1 && Input.GetKeyDown(KeyCode.Escape)) Close(); }

    RelicSetDefinition Story(int index) => stories != null ? stories.Find(Ids[index]) : null;
    int StoryPieces(int index) => RelicAlbumProgress.IsUnlocked(Story(index))
        || RelicAlbumProgress.IsLegacyComplete(Ids[index]) ? RelicSetDefinition.PieceCount : 0;

    void OpenStory()
    {
        var set = Story(selected);
        if (set == null || activeStory != null) return;
        activeStory = RelicAlbumCard.Open(GetComponentInParent<Canvas>(), set, () => activeStory = null);
    }

    void OpenBonus()
    {
        if (activeBonus != null || activeStory != null) return;
        activeBonus = MenuScreen.Open<BonusAlbumScreen>(GetComponentInParent<Canvas>(), null, () => activeBonus = null);
    }

    void OpenReels()
    {
        if (activeBonus != null || activeStory != null) return;
        activeBonus = MenuScreen.Open<HeritageReelsScreen>(GetComponentInParent<Canvas>(), null, () => activeBonus = null);
    }

    void OpenStampBook()
    {
        if (activeBonus != null || activeStory != null) return;
        activeBonus = MenuScreen.Open<StampBookScreen>(GetComponentInParent<Canvas>(), null, () => activeBonus = null);
    }

    static Sprite Art(string name) => Resources.Load<Sprite>(ResourceFolder + name);

    void Build()
    {
        stories = RelicAlbumCatalog.Load();
        design = MalolosUI.DesignRoot((RectTransform)transform, "AlbumRoute", out height);
        float top = Screen.height > 0 ? (Screen.height - Screen.safeArea.yMax) / Screen.height * height : 0;
        float bottom = Screen.height > 0 ? Screen.safeArea.yMin / Screen.height * height : 0;
        float bleed = MalolosUI.Bleed(design);
        var backdrop = MalolosUI.Stretch(MalolosUI.Img(design, "Backdrop", null, Backdrop, true).rectTransform);
        backdrop.offsetMin = new Vector2(-bleed, 0); backdrop.offsetMax = new Vector2(bleed, 0);
        var dots = MalolosUI.Img(design, "Dots", MalolosUI.Art.halftone, new Color(1,1,1,.055f));
        dots.type = Image.Type.Tiled; dots.preserveAspect = false; MalolosUI.Stretch(dots.rectTransform);
        dots.rectTransform.offsetMin = new Vector2(-bleed, 0); dots.rectTransform.offsetMax = new Vector2(bleed, 0);

        MenuNavigation.Back(design, top, Close);
        Label(design, "THE PLACES WE DISCOVER", 427, top+77, 548, 32, 24, new Color(.8f,.87f,.85f), false, TextAlignmentOptions.Left);
        Label(design, "MY MALOLOS ALBUM", 427, top+124, 548, 68, 55, Color.white, true, TextAlignmentOptions.Left);

        int complete = 0;
        for (int i = 0; i < Ids.Length; i++) if (StoryPieces(i) == RelicSetDefinition.PieceCount) complete++;
        MalolosUI.PlaceC(MalolosUI.Img(design,"Book",Art("Album_Book"),Color.white).rectTransform,75,top+233,64,64);
        Label(design,$"{complete} / 7 DISCOVERED",373,top+220,500,55,43,Color.white,false,TextAlignmentOptions.Left);
        Label(design,"Story unlocks + old 9/9 completions",373,top+260,500,34,25,new Color(.75f,.83f,.82f),false,TextAlignmentOptions.Left);
        var chapter = MalolosUI.Img(design,"CompleteStories",MalolosUI.Rounded,new Color32(22,53,77,255)).rectTransform;
        MalolosUI.PlaceC(chapter,666,top+234,114,62);
        Label(chapter,$"{complete} / 7",57,31,110,52,34,Color.white);

        float mapY=top+310, mapH=Mathf.Max(360,height-top-bottom-740);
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

        Button(design,"StampBook","STAMP BOOK",130,height-bottom-352,240,68,
            MalolosUI.Yellow,MalolosUI.YellowDark,OpenStampBook,26);
        Button(design,"HeritageReels","REELS",380,height-bottom-352,220,68,
            MalolosUI.Green,MalolosUI.GreenDark,OpenReels,28);
        Button(design,"AroundMalolos","BONUS",630,height-bottom-352,240,68,
            MalolosUI.Orange,MalolosUI.OrangeDark,OpenBonus,26);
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

        storyButton = MalolosUI.Chunky(face,"OpenStory",MalolosUI.Sky,MalolosUI.SkyDark,out var storyFace,5,4,OpenStory,false);
        MalolosUI.PlaceC(storyButton,573,150,178,48);
        var storyLabel=MalolosUI.Outlined(MalolosUI.Text(storyFace,"VIEW CARD",24,MalolosUI.TitleFont,Color.white),.22f,.5f);
        MalolosUI.Fill(storyLabel);
        MalolosUI.Stretch(MalolosUI.Img(storyButton,"TapArea",null,new Color(0,0,0,0),true).rectTransform,-18f);
        MalolosUI.PlaceC(selectedCount.rectTransform,325,152,292,30);

        // Keep the original catalogue and its independent unlock behavior available.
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
            bool discovered=StoryPieces(i)==3;
            float x=Mathf.Clamp(PinPoints[i].x/330*w,92,w-92),y=PinPoints[i].y/420*h;
            var root=MalolosUI.Rect(pins,"Pin_"+Ids[i]);
            MalolosUI.PlaceC(root,x,y,144,132);
            if(!discovered)
            {
                var fog=MalolosUI.Img(root,"UndiscoveredFog",MalolosUI.Rounded,new Color(.47f,.52f,.56f,.56f)).rectTransform;
                MalolosUI.PlaceC(fog,72,75,176,134);
            }
            var hit=root.gameObject.AddComponent<Image>();hit.color=Color.clear;
            var button=root.gameObject.AddComponent<UnityEngine.UI.Button>();button.targetGraphic=hit;button.transition=Selectable.Transition.None;
            button.onClick.AddListener(()=>{AudioManager.Play(AudioManager.Sfx.ButtonConfirm);selected=index;RenderPins(w,h);RefreshSelection();});
            root.gameObject.AddComponent<PressPop>();
            var marker=MalolosUI.Img(root,"Marker",Art(active?"Map_Pin_Active":"Map_Pin_Idle"),discovered?Color.white:new Color(.44f,.49f,.55f,1)).rectTransform;
            MalolosUI.PlaceC(marker,72,66,active?96:76,active?112:92);
            if(!discovered) Label(root,"?",72,50,50,54,39,Color.white,true);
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
                Label(badge,$"{StoryPieces(i)}/3",31,19,60,36,25,Brown);
            }
        }
    }

    void RefreshSelection()
    {
        RelicDefinition relic=null;
        if(relics!=null)foreach(var r in relics)if(r!=null&&r.relicId==Ids[selected]){relic=r;break;}
        selectedTitle.text=Names[selected].ToUpperInvariant();
        selectedImage.sprite=selected==1?Art("Barasoain_Render"):(relic!=null?relic.icon:MalolosUI.Art.relic);
        var story=Story(selected);
        int count=StoryPieces(selected);
        selectedCount.text=RelicAlbumProgress.IsLegacyComplete(Ids[selected]) && !RelicAlbumProgress.HasPassedQuiz(story)
            ? "OLD ALBUM COMPLETE: 9/9" : story==null?"STORY COMING NEXT":count==3?"3/3 - STORY UNLOCKED":"0/3 - COLLECT 3 TO UNLOCK";
        if (story != null && story.roadZoneIndex < 0) selectedCount.text="WORLD PICKUPS PENDING";
        storyButton.gameObject.SetActive(story!=null);
        var fill=selectedFill.rectTransform;
        fill.anchorMin=Vector2.zero;fill.anchorMax=new Vector2(count/(float)RelicSetDefinition.PieceCount,1);fill.offsetMin=fill.offsetMax=Vector2.zero;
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



