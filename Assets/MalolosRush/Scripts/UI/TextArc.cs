using TMPro;
using UnityEngine;

/// <summary>Bends a TMP label along the front edge of an ellipse (e.g. the side of the Details platform), so the text
/// follows the curve: the middle stays put and the ends rise, each letter tilted to the curve.</summary>
[RequireComponent(typeof(TMP_Text))]
[ExecuteAlways]
public sealed class TextArc : MonoBehaviour
{
    /// <summary>Ellipse half width and half height, in the label's local units.</summary>
    public float radiusX = 282, radiusY = 52;
    /// <summary>Horizontal offset of the ellipse centre from the label's centre.</summary>
    public float centreOffsetX;
    TMP_Text text;

    /// <summary>How far a point x units from the ellipse centre rises above the lowest point of the curve.</summary>
    public static float Rise(float x, float rx, float ry)
    {
        float k = Mathf.Clamp(x / rx, -.99f, .99f);
        return ry * (1f - Mathf.Sqrt(1f - k * k));
    }

    void OnEnable()
    {
        text = GetComponent<TMP_Text>();
        TMPro_EventManager.TEXT_CHANGED_EVENT.Add(Changed);
        Apply();
    }

    void OnDisable() => TMPro_EventManager.TEXT_CHANGED_EVENT.Remove(Changed);

    void Changed(Object changed) { if (changed == text) Apply(); }

    /// <summary>Sets the curve and bends the label straight away.</summary>
    public void Configure(float rx, float ry, float offsetX)
    {
        radiusX = rx; radiusY = ry; centreOffsetX = offsetX;
        if (text == null) text = GetComponent<TMP_Text>();
        Apply();
    }

    void Apply()
    {
        if (text == null) return;
        TMPro_EventManager.TEXT_CHANGED_EVENT.Remove(Changed);   // ForceMeshUpdate raises the event itself
        text.ForceMeshUpdate();
        var info = text.textInfo;
        for (int i = 0; i < info.characterCount; i++)
        {
            var c = info.characterInfo[i];
            if (!c.isVisible) continue;
            var verts = info.meshInfo[c.materialReferenceIndex].vertices;
            int v = c.vertexIndex;
            float mid = (verts[v].x + verts[v + 2].x) * .5f + centreOffsetX;
            float rise = Rise(mid, radiusX, radiusY);
            float slope = (Rise(mid + 1f, radiusX, radiusY) - Rise(mid - 1f, radiusX, radiusY)) * .5f;
            var pivot = new Vector3(mid - centreOffsetX, (c.baseLine + c.ascender) * .5f, 0);
            var turn = Matrix4x4.TRS(new Vector3(0, rise, 0), Quaternion.Euler(0, 0, Mathf.Atan(slope) * Mathf.Rad2Deg), Vector3.one);
            for (int j = 0; j < 4; j++) verts[v + j] = pivot + turn.MultiplyPoint3x4(verts[v + j] - pivot);
        }
        text.UpdateVertexData(TMP_VertexDataUpdateFlags.Vertices);
        TMPro_EventManager.TEXT_CHANGED_EVENT.Add(Changed);
    }
}
