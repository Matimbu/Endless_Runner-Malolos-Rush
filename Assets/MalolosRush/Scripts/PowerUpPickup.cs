using UnityEngine;

/// <summary>
/// Attach to a power-up item in the world (needs a trigger Collider).
/// Set the Power Up Type in the Inspector to match which of the 5 power-ups this is.
/// Tag this prefab "PowerUp" — NOT "Obstacle" (PlayerController triggers instant
/// game-over on anything tagged "Obstacle").
/// </summary>
[RequireComponent(typeof(Collider))]
public class PowerUpPickup : MonoBehaviour
{
    [SerializeField] private PowerUpType powerUpType;

    private bool collected = false;

    private void Reset()
    {
        Collider col = GetComponent<Collider>();
        if (col != null) col.isTrigger = true;
    }

    private void OnEnable()
    {
        collected = false;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (collected) return;

        if (other.CompareTag("Player") || other.GetComponent<PlayerController>() != null)
        {
            Collect();
        }
    }

    private void Collect()
    {
        collected = true;

        if (PowerUpManager.Instance != null)
        {
            PowerUpManager.Instance.ActivatePowerUp(powerUpType);
        }
        if (GuardController.Instance != null) GuardController.Instance.PushBack();

        // Return to RoadSpawner's pool (the system that actually spawned this),
        // not the old ObjectPooler — that mismatch was causing this object to be
        // destroyed while RoadSpawner still held a reference to it, risking a
        // null-reference crash next despawn pass.
        if (RoadSpawner.Instance != null)
        {
            RoadSpawner.Instance.CollectObject(gameObject);
        }
        else
        {
            // Not spawned by RoadSpawner (e.g. hand-placed in scene for testing) —
            // nothing to return it to, so just clean it up.
            gameObject.SetActive(false);
            Destroy(gameObject);
        }
    }
}
