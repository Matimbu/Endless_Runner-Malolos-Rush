using UnityEngine;

/// <summary>Resolution-independent settings symbols, drawn in a consistent 64-unit square.</summary>
[RequireComponent(typeof(CanvasRenderer))]
public sealed class SettingsIconGraphic : UnityEngine.UI.MaskableGraphic
{
    public string symbol;
    protected override void OnPopulateMesh(UnityEngine.UI.VertexHelper vh)
    {
        vh.Clear();
        switch (symbol)
        {
            case "M": case "ALL":
                Line(vh, 25, 19, 25, 48, 5); Line(vh, 45, 23, 45, 53, 5);
                Poly(vh, Color.white, new Vector2(23,45), new Vector2(47,50), new Vector2(47,57), new Vector2(23,52));
                Disc(vh, 19, 18, 9, 6); Disc(vh, 39, 22, 9, 6); break;
            case "FX":
                Poly(vh, Color.white, new Vector2(12,25), new Vector2(21,25), new Vector2(33,15), new Vector2(33,49), new Vector2(21,39), new Vector2(12,39));
                Arc(vh, 30, 32, 15, -52, 52, 4); Arc(vh, 30, 32, 25, -52, 52, 4); break;
            case "HAPTICS":
                Line(vh, 23,12,41,12,4); Line(vh,41,12,41,52,4); Line(vh,41,52,23,52,4); Line(vh,23,52,23,12,4);
                Line(vh,28,46,36,46,3); Disc(vh,32,18,2,2);
                Line(vh,16,20,12,27,3); Line(vh,12,27,16,34,3); Line(vh,16,34,12,42,3);
                Line(vh,48,20,52,27,3); Line(vh,52,27,48,34,3); Line(vh,48,34,52,42,3); break;
            case "G":
                // monitor
                Line(vh,6,22,46,22,4); Line(vh,46,22,46,50,4); Line(vh,46,50,6,50,4); Line(vh,6,50,6,22,4);
                Line(vh,26,22,26,13,4); Line(vh,16,12,36,12,4);
                // gear (bottom-right, overlapping the monitor corner)
                for (int t = 0; t < 8; t++) { float ang = t * Mathf.PI / 4f; Line(vh, 47 + Mathf.Cos(ang) * 6.5f, 17 + Mathf.Sin(ang) * 6.5f, 47 + Mathf.Cos(ang) * 10.5f, 17 + Mathf.Sin(ang) * 10.5f, 4.5f); }
                Disc(vh, 47, 17, 8, 8); Disc(vh, 47, 17, 3, 3, new Color32(21,77,126,255)); break;
            case "CUBE":
                Poly(vh,new Color32(21,77,126,255),new Vector2(23,9),new Vector2(40,6),new Vector2(55,12),new Vector2(37,17));
                Poly(vh,Color.white,new Vector2(14,43),new Vector2(32,53),new Vector2(50,43),new Vector2(32,33));
                Poly(vh,new Color32(193,222,253,255),new Vector2(14,43),new Vector2(32,33),new Vector2(32,12),new Vector2(14,22));
                Poly(vh,new Color32(100,156,219,255),new Vector2(32,33),new Vector2(50,43),new Vector2(50,22),new Vector2(32,12)); break;
            case "TEST":   // flask
                Line(vh,24,52,40,52,4); Line(vh,24,52,31,34,4); Line(vh,40,52,33,34,4); Line(vh,31,34,31,14,4); Line(vh,33,34,33,14,4); Line(vh,26,12,38,12,4);
                Poly(vh,Color.white,new Vector2(26,45),new Vector2(38,45),new Vector2(40,51),new Vector2(24,51)); Disc(vh,36,27,3,3); Disc(vh,29,22,2,2); break;
            case "BOOK":
                Poly(vh,Color.white,new Vector2(8,16),new Vector2(8,48),new Vector2(20,50),new Vector2(30,45),new Vector2(30,13),new Vector2(20,18));
                Poly(vh,Color.white,new Vector2(34,13),new Vector2(34,45),new Vector2(44,50),new Vector2(56,48),new Vector2(56,16),new Vector2(44,18)); break;
        }
    }
    Vector2 P(Vector2 p) => rectTransform.rect.min + Vector2.Scale(p / 64f, rectTransform.rect.size);
    void Poly(UnityEngine.UI.VertexHelper vh, Color tint, params Vector2[] points)
    {
        int start = vh.currentVertCount;
        foreach (var p in points) vh.AddVert(P(p), tint * color, Vector2.zero);
        for (int i=1;i<points.Length-1;i++) vh.AddTriangle(start,start+i,start+i+1);
    }
    void Line(UnityEngine.UI.VertexHelper vh,float x,float y,float x2,float y2,float width)
    {
        var a=new Vector2(x,y); var b=new Vector2(x2,y2); var d=b-a;
        var n=new Vector2(-d.y,d.x).normalized*width*.5f;
        Poly(vh,Color.white,a-n,a+n,b+n,b-n);
    }
    void Disc(UnityEngine.UI.VertexHelper vh,float x,float y,float rx,float ry,Color? tint=null)
    {
        for(int i=0;i<24;i++) { float a=i*Mathf.PI/12,b=(i+1)*Mathf.PI/12;
            Poly(vh,tint??Color.white,new Vector2(x,y),new Vector2(x+Mathf.Cos(a)*rx,y+Mathf.Sin(a)*ry),new Vector2(x+Mathf.Cos(b)*rx,y+Mathf.Sin(b)*ry)); }
    }
    void Arc(UnityEngine.UI.VertexHelper vh,float x,float y,float radius,float from,float to,float width)
    {
        for(int i=0;i<16;i++) { float a=Mathf.Lerp(from,to,i/16f)*Mathf.Deg2Rad,b=Mathf.Lerp(from,to,(i+1)/16f)*Mathf.Deg2Rad;
            Line(vh,x+Mathf.Cos(a)*radius,y+Mathf.Sin(a)*radius,x+Mathf.Cos(b)*radius,y+Mathf.Sin(b)*radius,width); }
    }
}
