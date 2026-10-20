using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;

/// <summary>TEMPORARY test harness (safe to delete): for every corner, start in the centre lane, swipe at
/// different distances before the turn, and log where the runner ends up on the new road.</summary>
public class CornerTurnTest : MonoBehaviour
{
    public static string Report = "";
    public static string OnlyCorner = "";   // name filter, empty = every corner

    IEnumerator Start()
    {
        var pc = FindFirstObjectByType<PlayerController>();
        pc.SetInvincible(true);
        var sb = new StringBuilder();
        var triggers = FindObjectsByType<PathTurnTrigger>(FindObjectsSortMode.None);
        float[] swipeBefore = { 8f, 5f, 3f, 1.5f, 0f };
        int[] dirs = { -1, 1 };
        foreach (var t in triggers)
        {
            if (OnlyCorner != "" && !t.name.Contains(OnlyCorner)) continue;
            // the run-up starts ~34 m back, which can be behind a neighbouring corner (J1 is 31 m before J2) - test this one alone
            foreach (var other in triggers) if (other != t) other.gameObject.SetActive(false);
            var box = t.GetComponent<BoxCollider>();
            Vector3 fwd = t.transform.forward; fwd.y = 0; fwd.Normalize();
            Vector3 corner = t.transform.TransformPoint(box.center) - fwd * box.size.z * .5f; corner.y = 0;
            foreach (int dir in dirs)
            foreach (float d in swipeBefore)
            {
                t.gameObject.SetActive(false); t.gameObject.SetActive(true);   // re-arm the turn trigger
                // start 30 m before the trigger's near face, centre lane
                Vector3 nearFace = corner - fwd * box.size.z;
                pc.TeleportToPathStart(nearFace - fwd * 30f + Vector3.up * .1f, fwd, 500f);
                yield return null;
                bool swiped = false;
                float timeout = 6f;
                Vector3 startFwd = pc.ForwardDirection;
                while (timeout > 0f && pc.ForwardDirection == startFwd)
                {
                    float toFace = Vector3.Dot(nearFace - pc.transform.position, fwd) - .5f;
                    if (!swiped && toFace <= d) { pc.SendMessage("ChangeLane", dir); swiped = true; }
                    timeout -= Time.deltaTime;
                    yield return null;
                }
                if (!swiped) pc.SendMessage("ChangeLane", dir);   // trigger fired before the swipe point
                // the pop: biggest sideways move in a single frame after the turn (a swipe peaks ~0.6 m/frame at 60 fps)
                float laneW = pc.LaneDistance;
                float firstGap = Mathf.Abs(Vector3.Dot(pc.transform.position - pc.SegmentOrigin, pc.RightDirection) - (pc.CurrentLaneIndex - 1) * laneW);
                float maxStep = 0f, prevOff = float.NaN;
                for (float el = 0f; el < 1.2f; el += Time.deltaTime)
                {
                    float o = Vector3.Dot(pc.transform.position - pc.SegmentOrigin, pc.RightDirection);
                    if (!float.IsNaN(prevOff)) maxStep = Mathf.Max(maxStep, Mathf.Abs(o - prevOff));
                    prevOff = o;
                    yield return null;
                }
                float off = Vector3.Dot(pc.transform.position - pc.SegmentOrigin, pc.RightDirection);
                float want = (pc.CurrentLaneIndex - 1) * laneW;
                // nearest hit below that isn't the runner's own capsule (the ray starts above its head)
                RaycastHit h = default; float best = float.MaxValue;
                foreach (var hit in Physics.RaycastAll(pc.transform.position + Vector3.up * 3f, Vector3.down, 10f, ~0, QueryTriggerInteraction.Ignore))
                    if (!hit.collider.transform.IsChildOf(pc.transform) && hit.distance < best) { best = hit.distance; h = hit; }
                bool onRoad = h.collider != null
                              && (h.collider.name.StartsWith("Road") || (h.collider.transform.parent && h.collider.transform.parent.name.StartsWith("Leg_")));
                string flag = Mathf.Abs(off - want) > .3f || !onRoad || maxStep > 1f ? "  <-- BAD" : "";
                sb.AppendLine($"{t.name} swipe {(dir < 0 ? "L" : "R")} {d}m before: lane {pc.CurrentLaneIndex} offset {off:F2} (want {want:F2}) " +
                              $"gapAtTurn {firstGap:F2} maxFrameJump {maxStep:F2} onRoad {onRoad}{flag}");
            }
            foreach (var other in triggers) other.gameObject.SetActive(true);
        }
        Report = sb.ToString();
        File.WriteAllText("Logs/corner_turn_test.txt", Report);
        Debug.Log("CORNER_TEST_DONE");
    }
}
