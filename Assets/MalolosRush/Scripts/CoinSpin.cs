using UnityEngine;

/// <summary>
/// Makes a coin (or any object) spin continuously for visual polish.
/// Attach directly to your coin prefab.
/// </summary>
public class CoinSpin : MonoBehaviour
{
    [Tooltip("Degrees per second the coin rotates")]
    [SerializeField] private float rotationSpeed = 180f;

    [Tooltip("Which local axis to spin around (usually Y for a coin standing upright, or Z/X depending on how your model is oriented)")]
    [SerializeField] private Vector3 rotationAxis = Vector3.up;

    [Header("Optional bob effect")]
    [SerializeField] private bool enableBob = true;
    [SerializeField] private float bobHeight = 0.15f;
    [SerializeField] private float bobSpeed = 2f;

    private Vector3 startLocalPos;

    private void OnEnable()
    {
        // Record starting position each time this coin is reused from the pool,
        // so the bob effect doesn't drift after multiple reuses.
        startLocalPos = transform.localPosition;

        // Spawned together, a whole trail would otherwise spin in step and turn edge-on at the same
        // moment, which reads as a thin yellow streak. A random start angle keeps some coins face-on.
        transform.Rotate(rotationAxis, Random.Range(0f, 360f), Space.Self);
    }

    private void Update()
    {
        transform.Rotate(rotationAxis, rotationSpeed * Time.deltaTime, Space.Self);

        if (enableBob)
        {
            // Only touch Y here - overwriting X/Z would fight anything else moving this
            // coin's position (e.g. Coin Magnet pulling it toward the player).
            Vector3 currentPos = transform.localPosition;
            float newY = startLocalPos.y + Mathf.Sin(Time.time * bobSpeed) * bobHeight;
            transform.localPosition = new Vector3(currentPos.x, newY, currentPos.z);
        }
    }
}
