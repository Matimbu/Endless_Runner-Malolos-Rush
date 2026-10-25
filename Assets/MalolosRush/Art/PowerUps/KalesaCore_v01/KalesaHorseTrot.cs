using UnityEngine;

/// <summary>Small trot bob for the Kalesa horses so the team looks alive. Visual only; no colliders or gameplay.</summary>
public class KalesaHorseTrot : MonoBehaviour
{
    [SerializeField] private float bobHeight = 0.035f;
    [SerializeField] private float nodDegrees = 2.5f;
    [SerializeField] private float stepsPerSecond = 2.4f;
    [SerializeField] private float phase;
    Vector3 basePosition;
    Quaternion baseRotation;

    void Awake() { basePosition = transform.localPosition; baseRotation = transform.localRotation; }

    void Update()
    {
        float t = (Time.time * stepsPerSecond + phase) * Mathf.PI * 2f;
        transform.localPosition = basePosition + Vector3.up * (Mathf.Abs(Mathf.Sin(t)) * bobHeight);
        transform.localRotation = baseRotation * Quaternion.Euler(Mathf.Sin(t) * nodDegrees, 0f, 0f);
    }

    void OnDisable()
    {
        transform.localPosition = basePosition; transform.localRotation = baseRotation;
    }
}
