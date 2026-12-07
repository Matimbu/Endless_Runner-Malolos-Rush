using UnityEngine;

/// <summary>
/// 7 Dec 2026 (DON: "what other animations ... so it's not awkward"): the dancers on the Festival Parade floats were armless statues.
/// Now each gets the Singkaban parade arms and dances like the in-game Singkaban troupe (same beat): a small hop (they stand on a float),
/// hip sway, a twirl every few seconds, ribbon arms waving (girls) or fists pumping (boys).
/// </summary>
public sealed class FloatDancer : MonoBehaviour
{
    const string Folder = "SingkabanParade_v02/";
    Transform armL, armR; bool ribbon; float phase, spinEvery; Vector3 rest; Quaternion baseRot;

    /// <summary>A dancer standing at 'at' on 'parent' (facing the runner), with arms; null when the body is missing.</summary>
    public static Transform Make(Transform parent, string body, Vector3 at, float scale, int index)
    {
        var pre = Resources.Load<GameObject>(Folder + body); if (pre == null) return null;
        var root = new GameObject("FloatDancer_" + body).transform;
        root.SetParent(parent, false); root.localPosition = at; root.localRotation = Quaternion.Euler(0f, 180f, 0f); root.localScale = Vector3.one * scale;
        Instantiate(pre, root, false);
        var d = root.gameObject.AddComponent<FloatDancer>();
        d.ribbon = body.StartsWith("Parade_DancerF");
        string arm = d.ribbon ? "Parade_ArmRibbon" : "Parade_ArmUp";
        d.armL = Arm(root, -1, arm); d.armR = Arm(root, 1, arm);
        d.phase = index * 1.3f; d.spinEvery = 2.6f + (index % 3) * .7f;
        d.rest = at; d.baseRot = root.localRotation;
        return root;
    }

    static Transform Arm(Transform root, int side, string arm)
    {
        var pivot = new GameObject(side < 0 ? "ShoulderL" : "ShoulderR").transform;
        pivot.SetParent(root, false); pivot.localPosition = new Vector3(side * .18f, 1.38f, 0f);
        if (side > 0) pivot.localScale = new Vector3(-1f, 1f, 1f);
        var pre = Resources.Load<GameObject>(Folder + arm);
        return pre != null ? Instantiate(pre, pivot, false).transform : pivot;
    }

    void Update()
    {
        float beat = Time.time * 2.4f * Mathf.PI + phase, wave = Mathf.Sin(beat * 2f);
        var up = transform.parent != null ? transform.parent.InverseTransformVector(Vector3.up).normalized : Vector3.up;
        transform.localPosition = rest + up * (Mathf.Abs(Mathf.Sin(beat)) * .1f);
        float cycle = Mathf.Repeat(Time.time + phase, spinEvery), spinTime = .75f;
        float spin = cycle < spinTime ? 360f * Mathf.SmoothStep(0f, 1f, cycle / spinTime) : 0f;
        transform.localRotation = baseRot * Quaternion.Euler(0f, Mathf.Sin(beat * .5f) * 14f + spin, Mathf.Sin(beat) * 5f);
        if (ribbon)
        {
            armL.localRotation = Quaternion.Euler(0f, 0f, -(30f + 45f * wave));
            armR.localRotation = Quaternion.Euler(0f, 0f, -(30f - 45f * wave));
        }
        else
        {   // fists pumping in the air
            float pump = Mathf.Abs(Mathf.Sin(beat * 1.5f));
            armL.localRotation = Quaternion.Euler(0f, 0f, -(40f + 40f * pump));
            armR.localRotation = Quaternion.Euler(0f, 0f, -(80f - 40f * pump));
        }
    }
}
