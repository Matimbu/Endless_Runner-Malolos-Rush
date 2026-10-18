using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;

/// <summary>TEMPORARY test harness (safe to delete): for every corner, start in the centre lane, swipe at
/// different distances before the turn, and log where the runner ends up on the new road.</summary>
public class CornerTurnTest : MonoBehaviour
{
    public static string Report = "";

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
                yield return new WaitForSeconds(1.2f);
                float off = Vector3.Dot(pc.transform.position - pc.SegmentOrigin, pc.RightDirection);
                float want = (pc.CurrentLaneIndex - 1) * 2.7f;
                bool onRoad = Physics.Raycast(pc.transform.position + Vector3.up * 3f, Vector3.down, out var h, 10f, ~0, QueryTriggerInteraction.Ignore)
                              && (h.collider.name.StartsWith("Road") || (h.collider.transform.parent && h.collider.transform.parent.name.StartsWith("Leg_")));
                string flag = Mathf.Abs(off - want) > .3f || !onRoad ? "  <-- BAD" : "";
                sb.AppendLine($"{t.name} swipe {(dir < 0 ? "L" : "R")} {d}m before: lane {pc.CurrentLaneIndex} offset {off:F2} (want {want:F2}) onRoad {onRoad}{flag}");
            }
        }
        Report = sb.ToString();
        File.WriteAllText("Logs/corner_turn_test.txt", Report);
        Debug.Log("CORNER_TEST_DONE");
    }
}
