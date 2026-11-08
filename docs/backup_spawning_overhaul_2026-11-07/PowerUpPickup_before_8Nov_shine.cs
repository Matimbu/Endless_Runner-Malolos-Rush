using UnityEngine;

/// <summary>
/// Attach to a power-up item in the world (needs a trigger Collider).
/// Set the Power Up Type in the Inspector to match which of the 5 power-ups this is.
/// Tag this prefab "PowerUp" â€” NOT "Obstacle" (PlayerController triggers instant
/// game-over on anything tagged "Obstacle").
/// </summary>
[RequireComponent(typeof(Collider))]
public class PowerUpPickup : MonoBehaviour
{
    [SerializeField] private PowerUpType powerUpType;

    private bool collected = false;
    public PowerUpType Type => powerUpType;
    void Awake()
    {
        string path = powerUpType == PowerUpType.Motorcycle ? "KalesaCore/Kalesa_Visual_v01"
            : powerUpType == PowerUpType.Ambulance ? "SingkabanParade_v01/Singkaban_Pickup" // old band pickup kept at PowerUpThemes_v01/4
            : "PowerUpThemes_v01/" + (int)powerUpType;
        var prefab = Resources.Load<GameObject>(path);
        if (prefab == null) return;
        foreach (var renderer in GetComponentsInChildren<Renderer>(true))
            if (renderer is MeshRenderer || renderer is SkinnedMeshRenderer) renderer.enabled = false;
        var visual = Instantiate(prefab, transform, false); visual.name = "Malolos_ThemedVisual";
        if (powerUpType == PowerUpType.Motorcycle) visual.transform.localScale = Vector3.one * .3f;
    }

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
        if (GameManager.IsGuardModeEnabled && GuardController.Instance != null) GuardController.Instance.PushBack();

        // Return to RoadSpawner's pool (the system that actually spawned this),
        // not the old ObjectPooler â€” that mismatch was causing this object to be
        // destroyed while RoadSpawner still held a reference to it, risking a
        // null-reference crash next despawn pass.
        if (RoadSpawner.Instance != null)
        {
            RoadSpawner.Instance.CollectObject(gameObject);
        }
        else
        {
            // Not spawned by RoadSpawner (e.g. hand-placed in scene for testing) â€”
            // nothing to return it to, so just clean it up.
            gameObject.SetActive(false);
            Destroy(gameObject);
        }
    }
}
