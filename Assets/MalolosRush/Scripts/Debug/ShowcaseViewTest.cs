using System.Collections;
using System.IO;
using UnityEngine;

/// <summary>TEMPORARY test harness (safe to delete): runs through the SKI College showcase and logs whether the
/// view point camera keeps the runner and guard in shot, how long the showcase lasts, and what's left on the road
/// ahead when the camera comes back.</summary>
public class ShowcaseViewTest : MonoBehaviour
{
    public static string Report = "";

    IEnumerator Start()
    {
        var pc = FindFirstObjectByType<PlayerController>();
        var cam = FindFirstObjectByType<CameraFollow>();
        var view = cam.GetComponent<Camera>();
        var guard = GuardController.Instance;
        pc.SetInvincible(true);
        pc.TeleportToPathStart(new Vector3(0f, 0.1f, -70f), Vector3.forward, 300f);
        var mgr = LandmarkShowcaseManager.Instance;

        float waitStart = Time.realtimeSinceStartup;
        while (!mgr.IsShowcasing && Time.realtimeSinceStartup - waitStart < 10f) yield return null;
        if (!mgr.IsShowcasing) { Write("Showcase never started"); yield break; }

        var nameField = typeof(LandmarkShowcaseManager).GetField("landmarkNameText", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        var vpField = typeof(CameraFollow).GetField("viewPoint", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        var label = nameField?.GetValue(mgr) as TMPro.TMP_Text;
        string fired = label != null ? label.text : "?";
        int vpSetFrames = 0;
        Vector3 vpWorld = Vector3.zero, camWhileSet = Vector3.zero;
        Vector3 playerAtStart = pc.transform.position;
        float start = Time.realtimeSinceStartup;
        int frames = 0, atSpot = 0, runnerInShot = 0, guardInShot = 0, guardFrames = 0;
        float runnerMinX = 1f, runnerMaxX = 0f;
        bool cleared = false; int hazardsAhead = -1;
        while (mgr.IsShowcasing)
        {
            yield return new WaitForEndOfFrame();
            var vpNow = vpField?.GetValue(cam) as Transform;
            if (vpNow != null) { vpSetFrames++; vpWorld = vpNow.position; camWhileSet = cam.transform.position; }
            bool viewMode = vpNow != null && Vector3.Distance(cam.transform.position, vpNow.position) < 0.05f;
            if (!viewMode && !cleared && frames > 5)
            {
                cleared = true;   // camera just handed back: count hazards in the next 45 m
                hazardsAhead = 0;
                foreach (var c in Physics.OverlapBox(pc.transform.position + pc.ForwardDirection * 23f, new Vector3(6f, 3f, 22f),
                             Quaternion.LookRotation(pc.ForwardDirection)))
                    if (c.CompareTag("Obstacle")) hazardsAhead++;
            }
            frames++;
            if (!viewMode) continue;
            atSpot++;
            Vector3 vp = view.WorldToViewportPoint(pc.transform.position + Vector3.up);
            if (vp.z > 0 && vp.x > 0 && vp.x < 1 && vp.y > 0 && vp.y < 1) { runnerInShot++; runnerMinX = Mathf.Min(runnerMinX, vp.x); runnerMaxX = Mathf.Max(runnerMaxX, vp.x); }
            if (guard != null && guard.gameObject.activeInHierarchy)
            {
                guardFrames++;
                Vector3 g = view.WorldToViewportPoint(guard.transform.position + Vector3.up);
                if (g.z > 0 && g.x > 0 && g.x < 1 && g.y > 0 && g.y < 1) guardInShot++;
            }
        }
        float total = Time.realtimeSinceStartup - start;
        Write($"fired: '{fired}' with player at {playerAtStart:F1}; camera view point set on {vpSetFrames} frames, camera ended at {cam.transform.position:F1}\n" +
              $"view point world pos {vpWorld:F1}, camera while set {camWhileSet:F1}\n" +
              $"showcase lasted {total:F2} s real time\n" +
              $"camera at the view point for {atSpot} of {frames} frames\n" +
              $"runner in shot {runnerInShot}/{atSpot} view-point frames, moving across screen x {runnerMinX:F2} -> {runnerMaxX:F2}\n" +
              $"guard in shot {guardInShot}/{guardFrames} frames it was active\n" +
              $"obstacles in the 45 m ahead when the camera came back: {hazardsAhead}");
    }

    static void Write(string s) { Report = s; File.WriteAllText("Logs/showcase_view_test.txt", s); Debug.Log("SHOWCASE_TEST_DONE"); }
}
