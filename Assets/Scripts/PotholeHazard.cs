using UnityEngine;

/// <summary>
/// Pothole obstacle — instant-fail hazard.
/// Unlike barriers/cones (which the player can jump/slide past), a pothole
/// triggers a "fall" reaction and ends the run immediately.
///
/// Setup:
/// 1. Attach to the pothole prefab (placeholder: flattened/dark cube works fine).
/// 2. Collider on this GameObject MUST be set to "Is Trigger" = true.
/// 3. Tag this GameObject "Obstacle" and set its Layer to "Obstacle"
///    (matches the convention used by your other obstacles).
/// 4. Optional: assign an Animator if you want a "Fall" trigger to play
///    before Game Over fires — leave empty to skip straight to Game Over.
/// </summary>
[RequireComponent(typeof(Collider))]
public class PotholeHazard : MonoBehaviour
{
    [Header("Fall Behavior")]
    [Tooltip("Optional: Animator on the Player to trigger a fall animation. Leave empty to skip.")]
    [SerializeField] private Animator playerAnimator;

    [Tooltip("Name of the Animator trigger parameter to fire on fall (only used if Player Animator is assigned).")]
    [SerializeField] private string fallTriggerName = "Fall";

    [Tooltip("Delay (seconds) between triggering the fall and actually calling Game Over. " +
             "Set to 0 for an instant Game Over with no animation buffer.")]
    [SerializeField] private float fallToGameOverDelay = 0.6f;

    [Header("Safety")]
    [Tooltip("Prevents this hazard from firing more than once (matters if it's pooled/reused).")]
    private bool hasTriggered = false;

    // Cached so EndGame() (called later via Invoke) can still compute the distance score
    // from where the player was when they fell in.
    private Transform playerTransformAtFall;

    private void OnEnable()
    {
        // Reset state each time this hazard is (re)activated from the pool,
        // so a reused pothole doesn't skip its own trigger next time.
        hasTriggered = false;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (hasTriggered) return;

        bool isPlayer = other.CompareTag("Player") || other.GetComponent<PlayerController>() != null;
        if (!isPlayer) return;

        hasTriggered = true;
        TriggerFall(other);
    }

    private void TriggerFall(Collider playerCollider)
    {
        playerTransformAtFall = playerCollider.transform;

        // Lock out player control immediately so they can't dodge/react after falling in.
        PlayerController pc = playerCollider.GetComponent<PlayerController>();
        if (pc != null)
        {
            pc.enabled = false; // stop further movement/lane input
        }

        // Play a fall animation if one's hooked up; otherwise this block is skipped
        // entirely and we go straight to the delay/Game Over below.
        if (playerAnimator != null && !string.IsNullOrEmpty(fallTriggerName))
        {
            playerAnimator.SetTrigger(fallTriggerName);
        }

        if (fallToGameOverDelay > 0f)
        {
            Invoke(nameof(EndGame), fallToGameOverDelay);
        }
        else
        {
            EndGame();
        }
    }

    private void EndGame()
    {
        if (GameManager.Instance != null)
        {
            // Same distance-score convention as PlayerController/GuardController's Game Over calls.
            int finalScore = playerTransformAtFall != null
                ? Mathf.RoundToInt(playerTransformAtFall.position.z)
                : 0;
            GameManager.Instance.EndGame(finalScore);
        }
        else
        {
            Debug.LogWarning("[PotholeHazard] GameManager.Instance not found — cannot end game.");
        }
    }
}
