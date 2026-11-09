using UnityEngine;

/// <summary>Long, outlined lane-change arrows that stay clear at phone size.</summary>
[RequireComponent(typeof(CanvasRenderer))]
public sealed class HowToPlayMoveArrows : UnityEngine.UI.MaskableGraphic
{
    protected override void OnPopulateMesh(UnityEngine.UI.VertexHelper vh)
    {
        vh.Clear();
        for (int side = -1; side <= 1; side += 2)
        {
            Draw(vh, side, 3, Color.white);


        }
    }

    void Draw(UnityEngine.UI.VertexHelper vh, int side, float inset, Color tint)
    {
        float sx = rectTransform.rect.width / 280f, sy = rectTransform.rect.height / 64f;
        Vector2[] points = {
            new Vector2(132-inset,0), new Vector2(96,28-inset),
            new Vector2(96,12-inset*.6f), new Vector2(12+inset,12-inset*.6f),
            new Vector2(12+inset,-12+inset*.6f), new Vector2(96,-12+inset*.6f),
            new Vector2(96,-28+inset)
        };
        int first = vh.currentVertCount;
        vh.AddVert(new Vector3(side * 92 * sx, 0), tint, Vector2.zero);
        foreach (var p in points) vh.AddVert(new Vector3(side * p.x * sx, p.y * sy), tint, Vector2.zero);
        for (int i = 0; i < points.Length; i++)
            vh.AddTriangle(first, first + 1 + i, first + 1 + (i + 1) % points.Length);
    }
}



