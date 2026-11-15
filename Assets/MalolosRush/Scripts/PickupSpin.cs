using UnityEngine;

/// <summary>15 Nov 2026: gentle turn for a themed pickup model that has no motion of its own (the Motorcycle pickup).</summary>
public class PickupSpin : MonoBehaviour
{
    public float degreesPerSecond = 90f;
    void Update() { transform.Rotate(0f, degreesPerSecond * Time.deltaTime, 0f, Space.Self); }
}
