using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;

/// <summary>TEMPORARY test harness (safe to delete): triggers the pothole jolt once and logs how the runner's body
/// and the camera move over the next 0.6 s.</summary>
public class PotholeJoltTest : MonoBehaviour
{
    IEnumerator Start()
    {
        var pc = FindFirstObjectByType<PlayerController>();
        pc.SetInvincible(false);
        var model = pc.GetComponentInChildren<Animator>().transform;
        var cam = Camera.main.transform;
        yield return new WaitForSeconds(1f);
        float restY = model.localPosition.y;
        float camRel0 = cam.position.y - pc.transform.position.y;
        pc.SendMessage("PlayPotholeJolt");
        var sb = new StringBuilder();
        float minBody = 0f, maxBody = 0f, minCam = 0f, maxCam = 0f;
        for (float t = 0f; t < 0.6f; t += Time.deltaTime)
        {
            yield return new WaitForEndOfFrame();
            float body = model.localPosition.y - restY;
            float camOff = cam.position.y - pc.transform.position.y - camRel0;
            minBody = Mathf.Min(minBody, body); maxBody = Mathf.Max(maxBody, body);
            minCam = Mathf.Min(minCam, camOff); maxCam = Mathf.Max(maxCam, camOff);
            sb.AppendLine($"t {t:F2}s body {body:+0.000;-0.000} m  camera {camOff:+0.000;-0.000} m");
        }
        yield return new WaitForSeconds(0.2f);
        sb.AppendLine($"body dip {minBody:F3} / bounce {maxBody:F3}; camera dip {minCam:F3} / bounce {maxCam:F3}; " +
                      $"body back at rest {Mathf.Abs(model.localPosition.y - restY) < 0.001f}");
        File.WriteAllText("Logs/pothole_jolt_test.txt", sb.ToString());
    }
}
