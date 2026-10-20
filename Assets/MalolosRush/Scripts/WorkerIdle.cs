using UnityEngine;

/// <summary>
/// Tiny idle motion for the maintenance-worker obstacles: the shovel worker sways, the jackhammer shakes, the
/// MAY GINAGAWA sign waves. Moves only this transform (the animated part), never the collider on the obstacle root.
/// </summary>
public class WorkerIdle : MonoBehaviour
{
    public enum Mode { Sway, Shake, Wave }

    [SerializeField] private Mode mode = Mode.Sway;
    [Tooltip("Rotation pivot in this object's local space (Wave / Sway).")]
    [SerializeField] private Vector3 pivot = Vector3.zero;
    [SerializeField] private float amount = 6f;     // degrees (Sway/Wave) or centimetres (Shake)
    [SerializeField] private float speed = 2f;

    private Vector3 basePos;
    private Quaternion baseRot;
    private float phase;

    private void Awake()
    {
        basePos = transform.localPosition;
        baseRot = transform.localRotation;
    }

    private void OnEnable() => phase = Random.value * 10f;   // pooled copies don't move in lockstep

    private void Update()
    {
        float t = Time.time * speed + phase;
        if (mode == Mode.Shake)
        {
            transform.localPosition = basePos + new Vector3(Mathf.Sin(t * 37f), Mathf.Abs(Mathf.Sin(t * 53f)), Mathf.Sin(t * 29f)) * (amount * .01f);
            return;
        }
        float angle = Mathf.Sin(t) * amount;
        Quaternion q = Quaternion.AngleAxis(angle, mode == Mode.Wave ? Vector3.forward : Vector3.right);
        transform.localRotation = baseRot * q;
        // keep the pivot point still while rotating about it
        transform.localPosition = basePos + baseRot * (pivot - q * pivot);
    }
}
