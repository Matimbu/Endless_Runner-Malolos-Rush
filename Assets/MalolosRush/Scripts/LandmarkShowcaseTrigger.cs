using UnityEngine;

/// <summary>
/// Place one of these across the road just before a historic building. When the player runs
/// through it, LandmarkShowcaseManager eases into slow motion, turns the camera onto the building,
/// and shows a card with its history.
///
/// The landmark's content lives here rather than in the manager, so each building is authored in
/// one place and adding another is just another trigger.
///
/// Setup:
/// 1. Empty GameObject + Box Collider spanning the road, placed far enough BEFORE the building
///    that the player is still approaching it when the card appears.
/// 2. Attach this script - it auto-sets the collider to "Is Trigger".
/// 3. Leave the tag as "Untagged". Do NOT tag it "Obstacle".
/// 4. Set Focus Target to the building so the camera knows what to look at.
/// 5. Cover the same stretch with a NoSpawnZone, so the player isn't dodging traffic while the
///    camera is pointed away from the road.
/// </summary>
[RequireComponent(typeof(Collider))]
public class LandmarkShowcaseTrigger : MonoBehaviour
{
    [Header("Landmark")]
    [SerializeField] private string landmarkName = "Barasoain Church";
    [Tooltip("Keep it short enough to read while running - two sentences is about the limit for a " +
             "3 second hold.")]
    [TextArea(3, 6)]
    [SerializeField] private string history =
        "Cradle of Democracy in the East. The Malolos Congress convened here in 1898 and " +
        "proclaimed the First Philippine Republic in 1899.";

    [Tooltip("The building itself. The camera turns to frame this during the showcase. " +
             "Leave empty to keep the camera looking down the road.")]
    [SerializeField] private Transform focusTarget;

    [Tooltip("Optional fixed camera spot (position + facing) beside the road. The camera cuts there for the " +
             "showcase and watches the runner and the guard go past with the building behind them, then glides " +
             "back to the run. Leave empty for the usual swing onto the building.")]
    [SerializeField] private Transform viewPoint;

    [System.Serializable]
    public class Shot
    {
        [Tooltip("Camera spot and facing for this angle (a slow push-in runs along its forward)")]
        public Transform viewPoint;
        [Tooltip("One short trivia line, not the full history")]
        [TextArea(1, 3)] public string trivia;
        [Tooltip("0 = holds the authored framing (building), 1 = locks onto the runner")]
        [Range(0f, 1f)] public float followRunner = 0.15f;
    }

    [Header("Cinematic angles")]
    [Tooltip("3 Nov (DON): several short angles in order (gate, plaza, facade, detail). Each shows its own trivia " +
             "line and can be paused. Empty = the single view point above.")]
    [SerializeField] private Shot[] shots;

    [Header("Slow Motion")]
    [Tooltip("How far time slows. 1 = no slow motion, 0.35 = about a third of normal speed.")]
    [Range(0.1f, 1f)]
    [SerializeField] private float slowMoTimeScale = 0.35f;

    [Header("Debug")]
    [SerializeField] private bool logTriggerHits = false;

    private bool hasFired;

    private void Reset()
    {
        Collider col = GetComponent<Collider>();
        if (col != null) col.isTrigger = true;
    }

    private void OnEnable()
    {
        hasFired = false;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (hasFired) return;

        PlayerController playerController = other.GetComponent<PlayerController>();
        if (playerController == null && other.CompareTag("Player"))
            playerController = other.GetComponentInParent<PlayerController>();
        if (playerController == null) return;

        if (LandmarkShowcaseManager.Instance == null)
        {
            Debug.LogWarning($"[LandmarkShowcaseTrigger] {name} fired but no LandmarkShowcaseManager " +
                             "exists in the scene - nothing will happen.");
            return;
        }

        // refused (too soon after another showcase) = stays armed; the next trigger hit tries again
        hasFired = LandmarkShowcaseManager.Instance.Play(landmarkName, history, focusTarget, slowMoTimeScale, viewPoint, shots);
        if (!hasFired) return;

        if (logTriggerHits)
            Debug.Log($"[LandmarkShowcaseTrigger] {name} fired for '{landmarkName}'.");
    }

    // Each showcase plays once per run: after the first lap the run flows on without stopping for the same
    // landmarks again (user, 16 Oct). A new run reloads the scene, which arms every showcase again.

    private void OnDrawGizmos()
    {
        Collider col = GetComponent<Collider>();
        if (col is not BoxCollider box) return;

        // Cyan-green, distinct from the zone (blue), lane-steer (amber), turn (magenta) and
        // no-spawn (red) volumes.
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.color = new Color(0.2f, 1f, 0.7f, 0.2f);
        Gizmos.DrawCube(box.center, box.size);
        Gizmos.color = new Color(0.2f, 1f, 0.7f, 0.9f);
        Gizmos.DrawWireCube(box.center, box.size);

        // Line to whatever the camera will swing onto, so the framing is obvious in the editor.
        if (focusTarget != null)
        {
            Gizmos.matrix = Matrix4x4.identity;
            Gizmos.color = new Color(0.2f, 1f, 0.7f, 0.6f);
            Gizmos.DrawLine(transform.position, focusTarget.position);
        }
        if (viewPoint != null)
        {
            Gizmos.matrix = Matrix4x4.identity;
            Gizmos.color = new Color(1f, 1f, 1f, 0.8f);
            Gizmos.DrawWireSphere(viewPoint.position, 0.6f);
            Gizmos.DrawRay(viewPoint.position, viewPoint.forward * 4f);
        }
    }
}
