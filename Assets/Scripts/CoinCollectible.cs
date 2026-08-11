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

    private bool collected = false;
    private Transform playerTransform; // cached for Coin Magnet pull-toward logic

    private void Reset()
    {
        // Auto-configure the collider as a trigger when this script is first added
        Collider col = GetComponent<Collider>();
        if (col != null) col.isTrigger = true;
    }

    private void Update()
    {
        // Coin Magnet: if active and player is within range, pull this coin toward them
        if (collected) return;
        if (PowerUpManager.Instance == null || !PowerUpManager.Instance.IsCoinMagnetActive) return;

        if (playerTransform == null)
        {
            GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj != null) playerTransform = playerObj.transform;
            else return;
        }

        float distance = Vector3.Distance(transform.position, playerTransform.position);
        if (distance <= PowerUpManager.Instance.CoinMagnetRadius)
        {
            transform.position = Vector3.MoveTowards(
                transform.position,
                playerTransform.position,
                PowerUpManager.Instance.CoinMagnetPullSpeed * Time.deltaTime
            );
        }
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

        int totalValue = coinValue;

        // Cobra Energy Drink: bonus points per coin while active
        if (PowerUpManager.Instance != null && PowerUpManager.Instance.IsCobraActive)
        {
            totalValue += PowerUpManager.Instance.CobraBonusScorePerCoin;
        }

        if (GameManager.Instance != null)
        {
            GameManager.Instance.AddCoins(totalValue);
        }

        // Return to RoadSpawner's pool (the system that actually spawned this coin),
        // so it can be reused later (mobile performance) instead of destroyed.
        collected = false; // reset for next reuse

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

    // Called automatically by RoadSpawner / OnEnable each time this coin is reused from the pool
    private void OnEnable()
    {
        collected = false;
    }
}