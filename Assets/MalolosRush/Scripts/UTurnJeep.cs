using UnityEngine;

/// <summary>
/// A jeep that U-turns across the road (DON, 26 Oct 2026). Spawned by RoadSpawner as an authored obstacle in the left or the right
/// lane, facing the player. When the player gets within Trigger Distance it swings in a half circle through the middle lane and ends
/// up facing away, then drives off slowly - so for a moment it blocks that side lane AND the middle lane, and the player has to be
/// in the far lane (or jump... it is tall, so no).
///
/// Works in the road's own frame: the spawner places the prefab with the path rotation, so this object's forward is the way the road
/// runs and its right is across the road, also round a corner. The visual child faces the player (rotated 180 on the prefab).
/// Turn Toward: +1 = swing to the right (jeep starts in the left lane), -1 = swing to the left (starts in the right lane).
/// Resets on enable, so it is pool friendly. Collision is handled by PlayerController through the "Obstacle" tag, like any obstacle.
/// </summary>
public class UTurnJeep : MonoBehaviour
{
    [Tooltip("+1: starts in the left lane, swings right through the middle lane. -1: starts in the right lane, swings left.")]
    [SerializeField] private float turnToward = 1f;
    [Tooltip("Across-road distance travelled by the turn (lane spacing).")]
    [SerializeField] private float turnWidth = 2.7f;
    [Tooltip("How far the turn bulges toward the player (a jeep needs more room than a half circle of the lane gap).")]
    [SerializeField] private float turnBulge = 4.2f;
    [Tooltip("Start turning when the player is this far behind it (metres along the road). Needs enough warning to switch lane.")]
    [SerializeField] private float triggerDistance = 55f;
    [SerializeField] private float turnDuration = 3f;
    [Tooltip("Speed after the turn, driving away along the road (m/s).")]
    [SerializeField] private float driveAwaySpeed = 5f;

    private Transform player;
    private Vector3 start, fwd, right;
    private Quaternion startRot;
    private float t = -1f;   // -1 waiting, 0..1 turning, >1 driving away

    private void OnEnable()
    {
        start = transform.position; startRot = transform.rotation;
        fwd = transform.forward; fwd.y = 0f; fwd.Normalize();
        right = transform.right; right.y = 0f; right.Normalize();
        t = -1f;
        if (player == null)
        {
            var go = GameObject.FindGameObjectWithTag("Player");
            if (go != null) player = go.transform;
        }
    }

    private void Update()
    {
        if (player == null) return;
        if (t < 0f)
        {
            if (Vector3.Dot(start - player.position, fwd) <= triggerDistance) t = 0f;
            return;
        }
        if (t <= 1f)
        {
            t += Time.deltaTime / Mathf.Max(.1f, turnDuration);
            float k = Mathf.Clamp01(t);
            float across = turnToward * turnWidth * .5f * (1f - Mathf.Cos(Mathf.PI * k));
            float back = -turnBulge * Mathf.Sin(Mathf.PI * k);   // toward the player
            Vector3 p = start + right * across + fwd * back;
            transform.SetPositionAndRotation(p, startRot * Quaternion.Euler(0f, -180f * k * turnToward, 0f));
            return;
        }
        transform.position += fwd * driveAwaySpeed * Time.deltaTime;
    }
}
