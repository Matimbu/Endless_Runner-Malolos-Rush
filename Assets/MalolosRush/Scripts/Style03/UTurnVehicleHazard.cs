using UnityEngine;

namespace MalolosRush
{
    /// <summary>
    /// U-turning vehicle hazard for the RoadTile_UTurn slot (the paper's "U-turning vehicles" on the
    /// center path). Put it on any vehicle prefab instance placed as a child of the road tile, in the
    /// incoming lane just past the slot, facing the player. Local +Z of the parent = running direction,
    /// local X = across the road.
    ///
    /// When the player gets within triggerDistance, the vehicle swings through the center path in a
    /// half circle and ends up in the same-direction lane, then drives off ahead. While it is turning it
    /// blocks the center path, so the player has to switch lanes or wait. Self-contained: it doesn't
    /// depend on any other game script, and it resets itself when re-enabled (pool friendly).
    /// </summary>
    public class UTurnVehicleHazard : MonoBehaviour
    {
        [Tooltip("Player transform. If empty, the object tagged 'Player' is used.")]
        public Transform player;
        [Tooltip("Local X of the incoming lane (where the vehicle starts).")]
        public float incomingLaneX = -2.7f;
        [Tooltip("Local X of the same-direction lane (where it ends up).")]
        public float sameDirectionLaneX = 2.7f;
        [Tooltip("Start the turn when the player is this far behind the vehicle (metres, along the road).")]
        public float triggerDistance = 28f;
        [Tooltip("Seconds the half-circle turn takes.")]
        public float turnDuration = 2.2f;
        [Tooltip("Speed after the turn, driving away in the running direction (m/s).")]
        public float driveAwaySpeed = 6f;

        Vector3 startLocalPos;
        Quaternion startLocalRot;
        float t = -1f;          // -1 = waiting, 0..1 = turning, >1 = driving away

        void Awake()
        {
            startLocalPos = transform.localPosition;
            startLocalRot = transform.localRotation;
        }

        void OnEnable()
        {
            transform.localPosition = startLocalPos;
            transform.localRotation = startLocalRot;
            t = -1f;
            if (player == null)
            {
                var go = GameObject.FindGameObjectWithTag("Player");
                if (go != null) player = go.transform;
            }
        }

        void Update()
        {
            if (player == null) return;
            if (t < 0f)
            {
                Vector3 p = transform.parent != null ? transform.parent.InverseTransformPoint(player.position) : player.position;
                if (startLocalPos.z - p.z <= triggerDistance) t = 0f;
                return;
            }
            if (t <= 1f)
            {
                t += Time.deltaTime / Mathf.Max(.1f, turnDuration);
                float k = Mathf.Clamp01(t);
                float r = (sameDirectionLaneX - incomingLaneX) * .5f;
                float cx = incomingLaneX + r;
                float a = Mathf.PI * (1f - k);                      // 180 deg -> 0 deg
                // half circle bulging toward the player (-Z), from the incoming lane to the same-direction lane
                transform.localPosition = new Vector3(cx + r * Mathf.Cos(a), startLocalPos.y,
                                                      startLocalPos.z - Mathf.Abs(r) * Mathf.Sin(a));
                transform.localRotation = startLocalRot * Quaternion.Euler(0f, 180f * k * Mathf.Sign(r), 0f);
                return;
            }
            Vector3 fwd = transform.parent != null ? transform.parent.forward : Vector3.forward;
            transform.position += fwd * driveAwaySpeed * Time.deltaTime;
        }
    }
}
