using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;

/// <summary>TEMPORARY test harness (safe to delete): runs the C1 turn and the pass under the flyover with the
/// camera duck zones off, then on, in each lane, and logs how close the camera gets to the deck and where the
/// runner sits on screen.</summary>
public class DuckCameraTest : MonoBehaviour
{
    public static string Report = "";

    IEnumerator Start()
    {
        var pc = FindFirstObjectByType<PlayerController>();
        var cam = FindFirstObjectByType<CameraFollow>();
        var view = cam.GetComponent<Camera>();
        var zones = FindObjectsByType<CameraDuckZone>(FindObjectsSortMode.None);
        pc.SetInvincible(true);
        var sb = new StringBuilder();

        foreach (bool zonesOn in new[] { false, true })
        foreach (int lane in new[] { 0, 1, 2 })
        {
            foreach (var z in zones) z.gameObject.SetActive(zonesOn);
            foreach (var t in FindObjectsByType<PathTurnTrigger>(FindObjectsSortMode.None)) { t.gameObject.SetActive(false); t.gameObject.SetActive(true); }
            pc.TeleportToPathStart(new Vector3(10.6f, 0.1f, 600f), Vector3.forward, 500f);
            cam.transform.position = pc.transform.position + new Vector3(0f, cam.offset.y, cam.offset.z);
            yield return null;
            if (lane != 1) pc.SendMessage("ChangeLane", lane - 1);

            float maxCamYUnder = float.NegativeInfinity, maxStepY = 0f, prevY = float.NaN, lowestCamY = float.PositiveInfinity, lowestDuckTime = 0f, pitchAtLowest = 0f, pitchNormal = 0f;
            float vpBefore = float.NaN, vpMin = 1f, vpMax = 0f;
            for (float t = 0f; t < 6f && pc.transform.position.x > -12f; t += Time.deltaTime)
            {
                yield return new WaitForEndOfFrame();   // after CameraFollow's LateUpdate
                Vector3 c = cam.transform.position;
                bool underDeck = Mathf.Abs(c.x) <= 4.5f && Mathf.Abs(c.z - 650f) <= 10f;
                if (underDeck) maxCamYUnder = Mathf.Max(maxCamYUnder, c.y);
                if (!float.IsNaN(prevY)) maxStepY = Mathf.Max(maxStepY, Mathf.Abs(c.y - prevY));
                prevY = c.y;
                if (c.y < cam.offset.y * 0.8f + pc.transform.position.y) lowestDuckTime += Time.deltaTime;   // time spent clearly ducked
                if (c.y < lowestCamY) { lowestCamY = c.y; pitchAtLowest = -Mathf.DeltaAngle(0f, cam.transform.eulerAngles.x); }
                if (!underDeck && pc.transform.position.z < 640f) pitchNormal = -Mathf.DeltaAngle(0f, cam.transform.eulerAngles.x);

                // runner's framing on the straight after the turn (camera settled on the new road)
                bool onPaseo = pc.ForwardDirection.x < -0.9f && pc.transform.position.x < 6f;
                if (onPaseo)
                {
                    float vp = view.WorldToViewportPoint(pc.transform.position + Vector3.up).y;
                    if (float.IsNaN(vpBefore)) vpBefore = vp;
                    vpMin = Mathf.Min(vpMin, vp); vpMax = Mathf.Max(vpMax, vp);
                }
            }
            float clearance = 4.45f - maxCamYUnder;
            sb.AppendLine($"zones {(zonesOn ? "ON " : "OFF")} lane {lane}: highest camera under deck {maxCamYUnder:F2} m (deck 4.45, clearance {clearance:F2}) " +
                          $"| lowest camera {lowestCamY:F2} m, ducked {lowestDuckTime:F2} s, pitch {pitchNormal:F0} deg normally -> {pitchAtLowest:F0} deg ducked (+ = up) | biggest camera height step {maxStepY:F3} m/frame | runner screen height {vpMin:F2}-{vpMax:F2}{(clearance < 0.3f ? "  <-- CLIPS" : "")}");
        }
        foreach (var z in zones) z.gameObject.SetActive(true);
        Report = sb.ToString();
        File.WriteAllText("Logs/duck_camera_test.txt", Report);
        Debug.Log("DUCK_TEST_DONE");
    }
}
