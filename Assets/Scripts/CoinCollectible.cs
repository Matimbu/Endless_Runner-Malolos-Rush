using UnityEngine;

/// <summary>
/// Attach to a coin GameObject (needs a Collider set to "Is Trigger").
/// Works for individual coins (coinValue = 1) or a fused multi-coin mesh (coinValue = 5, etc).
/// On pickup: adds to the player's coin total via GameManager, plays optional effects, destroys itself.
/// </summary>
[RequireComponent(typeof(Collider))]
public class CoinCollectible : MonoBehaviour
{
    [Tooltip("How many coins this pickup is worth. Use 1 for individual coins, or more if this is a fused/grouped mesh.")]
    [SerializeField] private int coinValue = 1;

    [Header("Pooling")]
    [Tooltip("Must match the Pool 'tag' set on the ObjectPooler for this coin type")]
    [SerializeField] private string poolTag = "Coin";

    private bool collected = false;

    private void Reset()
    {
        // Auto-configure the collider as a trigger when this script is first added
        Collider col = GetComponent<Collider>();
        if (col != null) col.isTrigger = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (collected) return;

        // Assumes your Player object (or its CharacterController) is tagged "Player"
        // If not tagged yet, this checks for PlayerController component instead as a fallback
        if (other.CompareTag("Player") || other.GetComponent<PlayerController>() != null)
        {
            Collect();
        }
    }

    private void Collect()
    {
        collected = true;

        if (GameManager.Instance != null)
        {
            GameManager.Instance.AddCoins(coinValue);
        }

        // Return to the pool instead of destroying, so it can be reused later (mobile performance)
        collected = false; // reset for next reuse
        gameObject.SetActive(false);

        if (ObjectPooler.Instance != null)
        {
            ObjectPooler.Instance.ReturnToPool(poolTag, gameObject);
        }
        else
        {
            // Fallback if no pooler exists in the scene (e.g. testing a coin standalone)
            Destroy(gameObject);
        }
    }

    // Called automatically by ObjectPooler / OnEnable each time this coin is reused from the pool
    private void OnEnable()
    {
        collected = false;
    }
}
