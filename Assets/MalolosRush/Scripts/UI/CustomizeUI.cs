using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Local blue/gold dressing-room surfaces and replaceable placeholder symbols.</summary>
public static class CustomizeUI
{
    static readonly Dictionary<string, Sprite> icons = new();
    public static RectTransform Button(Transform parent, string name, bool gold, out RectTransform face, Action action)
    {
        var root = MalolosUI.Chunky(parent, name, gold ? new Color32(255,235,106,255) : new Color32(73,173,247,255),
            gold ? MalolosUI.YellowDark : new Color32(13,61,119,255), out var rim, 7, 4, action, false);
        rim.Find("Gloss").gameObject.SetActive(false);
        face = MalolosUI.Img(rim, "Inset", MalolosUI.Rounded,
            gold ? MalolosUI.Yellow : new Color32(20,91,177,255)).rectTransform;
        MalolosUI.Stretch(face, 5);
        var shine = MalolosUI.Img(face, "Shine", MalolosUI.Rounded, new Color(1,1,1,.12f)).rectTransform;
        shine.anchorMin = new Vector2(0,.58f); shine.anchorMax = Vector2.one;
        shine.offsetMin = new Vector2(4,0); shine.offsetMax = new Vector2(-4,-4);
        return root;
    }
    public static void Symbol(Transform parent, string kind, float x, float y, float size, Color color)
    {
        var img = MalolosUI.Img(parent, "Icon_"+kind, Icon(kind), color);
        img.type = Image.Type.Simple;
        MalolosUI.PlaceC(img.rectTransform, x, y, size, size);
    }
    public static Sprite Icon(string kind)
    {
        if (icons.TryGetValue(kind, out var existing)) return existing;
        const int n=128; var mask=new bool[n*n];
        Action<float,float,float,float,float> line=(x1,y1,x2,y2,w)=>{
            var a=new Vector2(x1,y1);var b=new Vector2(x2,y2);var ab=b-a;
            for(int y=0;y<n;y++)for(int x=0;x<n;x++){
                var p=new Vector2(x,y);float t=Mathf.Clamp01(Vector2.Dot(p-a,ab)/Mathf.Max(.01f,ab.sqrMagnitude));
                if(Vector2.Distance(p,a+ab*t)<=w)mask[(127-y)*n+x]=true;
            }
        };
        Action<float[]> poly=points=>{
            for(int y=0;y<n;y++)for(int x=0;x<n;x++){
                bool inside=false;int count=points.Length/2;
                for(int i=0,j=count-1;i<count;j=i++){
                    float xi=points[i*2],yi=points[i*2+1],xj=points[j*2],yj=points[j*2+1];
                    if((yi>y)!=(yj>y)&&x<(xj-xi)*(y-yi)/(yj-yi)+xi)inside=!inside;
                }
                if(inside)mask[(127-y)*n+x]=true;
            }
        };
        switch(kind){
        case "shirt":poly(new float[]{43,23,54,29,74,29,85,23,114,43,99,65,85,57,85,108,43,108,43,57,29,65,14,43});break;
        case "hair":poly(new float[]{25,108,22,55,30,30,48,17,77,17,99,35,106,63,102,109,84,105,87,57,72,43,67,62,57,46,42,62,42,105});break;
        case "cap":poly(new float[]{22,75,29,43,47,27,73,26,93,43,96,73,116,83,114,97,91,98,62,84,24,86,13,82});break;
        case "shoe":poly(new float[]{23,36,46,45,61,69,91,76,110,91,108,106,17,106,15,81});line(54,62,42,74,3);line(65,71,53,82,3);break;
        case "bag":line(45,36,45,20,5);line(45,20,81,20,5);line(81,20,81,36,5);poly(new float[]{32,35,94,35,101,50,101,110,25,110,25,50});break;
        case "hanger":line(57,35,63,26,4);line(63,26,75,30,4);line(75,30,76,42,4);line(76,42,64,51,4);line(64,51,64,61,4);line(64,61,15,96,4);line(15,96,113,96,4);line(113,96,64,61,4);break;
        case "save":poly(new float[]{24,20,94,20,107,34,107,109,22,109,22,20});break;
        case "shuffle":line(20,36,42,36,5);line(42,36,82,91,5);line(82,91,108,91,5);line(20,91,42,91,5);line(42,91,82,36,5);line(82,36,108,36,5);poly(new float[]{94,21,113,36,94,51});poly(new float[]{94,76,113,91,94,106});break;
        case "list":for(int i=0;i<3;i++)line(26,34+i*29,104,34+i*29,6);break;
        case "person":line(64,32,64,35,18);poly(new float[]{42,64,84,64,104,85,104,108,24,108,24,85});break;
        case "back":line(82,24,41,64,8);line(41,64,82,104,8);break;
        default:line(28,64,100,64,6);break;
        }
        var pixels=new Color32[n*n];
        for(int y=0;y<n;y++)for(int x=0;x<n;x++){
            bool edge=false;for(int dy=-3;dy<=3&&!edge;dy++)for(int dx=-3;dx<=3;dx++)if(x+dx>=0&&x+dx<n&&y+dy>=0&&y+dy<n&&mask[(y+dy)*n+x+dx]){edge=true;break;}
            pixels[y*n+x]=mask[y*n+x]?new Color32(235,247,255,255):edge?new Color32(10,37,77,255):new Color32(0,0,0,0);
        }
        if(kind=="save")for(int y=0;y<n;y++)for(int x=0;x<n;x++)if((x>42&&x<83&&y>80&&y<108)||(x>39&&x<90&&y>21&&y<56))pixels[y*n+x]=new Color32(10,37,77,255);
        var tex=new Texture2D(n,n,TextureFormat.RGBA32,false){name="Customize placeholder "+kind,hideFlags=HideFlags.DontSave,filterMode=FilterMode.Bilinear};
        tex.SetPixels32(pixels);tex.Apply();var sprite=Sprite.Create(tex,new Rect(0,0,n,n),new Vector2(.5f,.5f),128);
        sprite.name="Placeholder_"+kind;sprite.hideFlags=HideFlags.DontSave;icons[kind]=sprite;return sprite;
    }
}
