using UnityEngine;

/// <summary>
/// In-place idle for an animal obstacle (the carabao): a slow weight-shift sway about a pivot, a little bob and a faint breath.
/// Moves only this transform (the animal part), never the collider on the obstacle root, so the hit box stays still.
/// </summary>
public class AnimalIdle : MonoBehaviour
{
    [Tooltip("Rotation pivot in this object's local space (the hips); the sway keeps this point still.")]
    [SerializeField] private Vector3 pivot = Vector3.zero;
    [SerializeField] private float pitchDegrees = 2.5f;
    [SerializeField] private float rollDegrees = 1.2f;
    [SerializeField] private float bobMetres = 0.025f;
    [SerializeField] private float breath = 0.01f;
    [SerializeField] private float speed = 2.2f;

    private Vector3 basePos, baseScale;
    private Quaternion baseRot;
    private float phase;

    private void Awake()
    {
        basePos = transform.localPosition;
        baseRot = transform.localRotation;
        baseScale = transform.localScale;
    }

    private void OnEnable() => phase = Random.value * 10f;   // pooled copies don't move in lockstep

    private void Update()
    {
        float t = Time.time * speed + phase;
        Quaternion q = Quaternion.AngleAxis(Mathf.Sin(t) * pitchDegrees, Vector3.right)
                     * Quaternion.AngleAxis(Mathf.Sin(t * .5f) * rollDegrees, Vector3.forward);
        transform.localRotation = baseRot * q;
        transform.localPosition = basePos + baseRot * (pivot - q * pivot) + Vector3.up * (Mathf.Abs(Mathf.Sin(t)) * bobMetres);
        transform.localScale = baseScale * (1f + Mathf.Sin(t * 1.3f) * breath);
    }
}
