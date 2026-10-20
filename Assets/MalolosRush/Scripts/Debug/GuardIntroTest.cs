using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;

/// <summary>TEMPORARY test harness (safe to delete): a run from Play with no invincibility and no traffic, with
/// scripted fails, logging the guard's gap, whether he's on screen and whether the run ends.</summary>
public class GuardIntroTest : MonoBehaviour
{
    // PlayerPrefs "GuardTestRealRun" = 1: traffic on, no scripted fails - a plain run as the player gets it
    static bool RealRun;

    IEnumerator Start()
    {
        RealRun = PlayerPrefs.GetInt("GuardTestRealRun", 0) == 1;
        var pc = FindFirstObjectByType<PlayerController>();
        var guard = GuardController.Instance;
        var cam = Camera.main;
        var spawner = FindFirstObjectByType<RoadSpawner>();
        if (spawner != null && !RealRun) spawner.enabled = false;   // scripted fails only
        var sb = new StringBuilder();
        Application.logMessageReceived += (msg, stack, type) =>
        {
            if (msg.Contains("Game Over") || msg.Contains("caught") || msg.Contains("Caught") || type == LogType.Exception || type == LogType.Error)
                sb.AppendLine($"LOG [{type}] {msg}\n{stack}");
        };
        float t = 0f, next = 0f, minGap = 99f;
        (float at, string label)[] fails = { (6f, "fail"), (6.8f, "fail inside breather"), (13f, "fail after window"), (15f, "fail inside window") };
        int fi = 0;
        while (t < 18f && !pc.IsGameOver)
        {
            yield return new WaitForEndOfFrame();
            t += Time.deltaTime;
            string ev = "";
            if (!RealRun && fi < fails.Length && t >= fails[fi].at) { pc.SendMessage("Stumble"); ev = "  <- " + fails[fi].label; fi++; }
            float gap = Vector3.Dot(pc.transform.position - guard.transform.position, pc.ForwardDirection);
            minGap = Mathf.Min(minGap, gap);
            if (t < 1f) sb.AppendLine($"  f{Time.frameCount} dt {Time.deltaTime:F3} gap {gap:F2} player {pc.transform.position:F2} guard {guard.transform.position:F2}");
            if (t < next && ev == "") continue;
            if (ev == "") next += 0.5f;
            Vector3 vp = cam.WorldToViewportPoint(guard.transform.position + Vector3.up * 1.8f);
            bool inShot = vp.z > 0f && vp.y > 0f && vp.y < 1f && vp.x > 0f && vp.x < 1f;
            sb.AppendLine($"t {t,5:F1}s  gap {gap,5:F2} m  head y {vp.y,5:F2}  {(inShot ? "IN SHOT" : "hidden ")}{ev}");
        }
        sb.AppendLine($"END t {t:F1}s  caught/game over {pc.IsGameOver}  closest gap {minGap:F2} m");
        File.WriteAllText("Logs/guard_intro_test.txt", sb.ToString());
    }
}
