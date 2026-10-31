using UnityEngine;

/// <summary>
/// Attach to a relic pickup placed near a specific landmark in GamePlay.unity (needs a
/// Collider set to "Is Trigger" - auto-configured below). One of these per landmark,
/// referencing that landmark's RelicDefinition asset. Collecting it permanently saves the
/// unlock via RelicManager and shows the pickup toast (RelicToastUI).
///
/// Add CoinSpin.cs alongside this for a spin/bob visual, same as coins use.
/// </summary>
[RequireComponent(typeof(Collider))]
public class RelicPickup : MonoBehaviour
{
    [SerializeField] private RelicDefinition relicData;

    private bool collected;

    /// <summary>28 Oct: DON asked for the relics that were placed by hand in the map to go. Landmark pieces now come only from the road spawner.
    /// Set true to bring the placed ones back.</summary>
    public static bool PlacedRelicsEnabled = false;

    private void OnEnable() { if (!PlacedRelicsEnabled) gameObject.SetActive(false); }

    private void Reset()
    {
        Collider col = GetComponent<Collider>();
        if (col != null) col.isTrigger = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (collected) return;
        if (!other.CompareTag("Player") && other.GetComponent<PlayerController>() == null) return;

        collected = true;

        if (RelicManager.Instance != null)
            RelicManager.Instance.CollectRelic(relicData);
        else
            Debug.LogWarning("RelicPickup: no RelicManager found in the scene - relic will not be saved.");
        if (GameManager.IsGuardModeEnabled && GuardController.Instance != null) GuardController.Instance.PushBack();

        gameObject.SetActive(false);
    }

    public void ResetForNewRun() => collected = false;

}
