using TMPro;
using UnityEngine;

/// <summary>
/// 8 Nov 2026 (DON: "it's boring, invent new obstacles"): the tarpaulin gate. A big printed tarpaulin on two poles across one lane,
/// the kind hung over every Filipino street for a fiesta, a graduation or a barangay notice. The runner slides under it.
/// Each time the pooled object is shown it picks a message and a colour, so a run never shows the same tarp twice in a row.
/// Messages are generic or fictional (no real brand, person or party). Built by TarpaulinGateBuilder.
/// </summary>
public class TarpaulinGate : MonoBehaviour
{
    [SerializeField] private Renderer tarp;
    [SerializeField] private Renderer stripe;
    [SerializeField] private TextMeshPro headline;
    [SerializeField] private TextMeshPro subline;

    static readonly string[] Headlines = { "MALIGAYANG PISTA!", "CONGRATS GRADS!", "WELCOME SA MALOLOS!", "LIGTAS NA BIYAHE!", "BAYANIHAN 2026", "SALAMAT PO!" };
    static readonly string[] Sublines = { "Barangay San Vicente", "Batch 2026", "Lungsod ng Malolos", "Mag-ingat po tayo", "Sama-sama tayo", "Mula sa inyong barangay" };
    static readonly Color[] Backs = { new Color(.95f, .15f, .2f), new Color(.1f, .35f, .9f), new Color(1f, .78f, .05f), new Color(.1f, .65f, .3f), new Color(.65f, .2f, .75f), new Color(1f, .45f, .05f) };

    private static int last = -1;
    private MaterialPropertyBlock mpb;
    private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

    private void OnEnable()
    {
        int i = Random.Range(0, Headlines.Length);
        if (i == last) i = (i + 1) % Headlines.Length;
        last = i;
        Color back = Backs[Random.Range(0, Backs.Length)];
        bool darkText = back.r + back.g > 1.5f;   // yellow / orange tarps take dark lettering
        if (mpb == null) mpb = new MaterialPropertyBlock();
        if (tarp != null) { tarp.GetPropertyBlock(mpb); mpb.SetColor(BaseColor, back); tarp.SetPropertyBlock(mpb); }
        if (stripe != null) { stripe.GetPropertyBlock(mpb); mpb.SetColor(BaseColor, darkText ? new Color(.12f, .12f, .15f) : Color.white); stripe.SetPropertyBlock(mpb); }
        if (headline != null) { headline.text = Headlines[i]; headline.color = darkText ? new Color(.1f, .1f, .12f) : Color.white; }
        if (subline != null) { subline.text = Sublines[i]; subline.color = darkText ? new Color(.15f, .15f, .2f) : new Color(1f, .95f, .6f); }
    }
}
