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
}
