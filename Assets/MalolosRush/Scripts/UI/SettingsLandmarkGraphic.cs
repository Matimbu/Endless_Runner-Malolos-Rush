using UnityEngine;

/// <summary>A small native UI silhouette inspired by Barasoain's bell tower and church facade.</summary>
[RequireComponent(typeof(CanvasRenderer))]
public sealed class SettingsLandmarkGraphic : UnityEngine.UI.MaskableGraphic
{
    protected override void OnPopulateMesh(UnityEngine.UI.VertexHelper vh)
    {
        vh.Clear();
        // Bell tower, tiered cap, church nave and triangular pediment.
        Box(vh, 8, 8, 27, 64); Box(vh, 5, 6, 31, 11);
        Box(vh, 6, 37, 29, 41); Box(vh, 6, 57, 29, 61);
        Triangle(vh, new Vector2(6,64), new Vector2(17.5f,78), new Vector2(29,64));
        Box(vh, 32, 8, 106, 42);
        Triangle(vh, new Vector2(29,42), new Vector2(67,66), new Vector2(109,42));
        Box(vh, 32, 39, 106, 44); Box(vh, 29, 6, 110, 11);
        Box(vh, 65, 63, 69, 77); Box(vh, 61, 70, 73, 73);
        Box(vh, 34, 8, 38, 43); Box(vh, 99, 8, 103, 43);
        // Negative-space bell openings and doors use the header's colour.
        Box(vh, 13, 46, 22, 55, MalolosUI.Slate);
        Box(vh, 13, 24, 22, 33, MalolosUI.Slate);
        Box(vh, 62, 8, 74, 27, MalolosUI.Slate);
        Box(vh, 43, 13, 51, 25, MalolosUI.Slate);
        Box(vh, 84, 13, 92, 25, MalolosUI.Slate);
    }
    Vector2 Point(Vector2 p) => new Vector2(rectTransform.rect.xMin + p.x / 116 * rectTransform.rect.width,
        rectTransform.rect.yMin + p.y / 80 * rectTransform.rect.height);
    void Box(UnityEngine.UI.VertexHelper vh, float left, float bottom, float right, float top, Color? tint = null)
    {
        int i = vh.currentVertCount; Color c = tint ?? color;
        vh.AddVert(Point(new Vector2(left,bottom)), c, Vector2.zero);
        vh.AddVert(Point(new Vector2(left,top)), c, Vector2.zero);
        vh.AddVert(Point(new Vector2(right,top)), c, Vector2.zero);
        vh.AddVert(Point(new Vector2(right,bottom)), c, Vector2.zero);
        vh.AddTriangle(i,i+1,i+2); vh.AddTriangle(i,i+2,i+3);
    }
    void Triangle(UnityEngine.UI.VertexHelper vh, Vector2 a, Vector2 b, Vector2 c)
    {
        int i = vh.currentVertCount;
        vh.AddVert(Point(a),color,Vector2.zero); vh.AddVert(Point(b),color,Vector2.zero); vh.AddVert(Point(c),color,Vector2.zero);
        vh.AddTriangle(i,i+1,i+2);
    }
}
