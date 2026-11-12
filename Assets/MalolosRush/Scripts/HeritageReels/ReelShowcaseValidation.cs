#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Playables;
using UnityEngine.UI;

public sealed class ReelShowcaseValidation : MonoBehaviour
{
    public static string LastResult = "Not run";
    static readonly BindingFlags Flags = BindingFlags.Instance | BindingFlags.NonPublic;
    static object Field(HeritageReelPlayer p, string name) => typeof(HeritageReelPlayer).GetField(name, Flags).GetValue(p);
    static float Clock(HeritageReelPlayer p) => (float)Field(p, "t");
    static void Check(bool ok, string label, StringBuilder report)
    {
        report.AppendLine((ok ? "PASS " : "FAIL ") + label);
        if (!ok) Debug.LogError("Showcase validation: " + label);
    }
    public static void Run() => new GameObject("ReelShowcaseValidation").AddComponent<ReelShowcaseValidation>().StartCoroutine(CheckReels());

    static IEnumerator CheckReels()
    {
        LastResult = "running";
        var report = new StringBuilder();
        Directory.CreateDirectory("Logs/ReelCapture/Showcase_20261111");
        string[] names = { "Reel_Outfit_Barong_v3", "Reel_Inipit", "Reel_Barasoain", "Reel_HeneralLuna", "Reel_Ensaymada" };
        foreach (string name in names)
        {
            var d = Resources.Load<HeritageReelDefinition>("HeritageReels/" + name);
            var target = new RenderTexture(720, 1280, 24);
            HeritageReelPlayer.TestSize = new Vector2Int(720, 1280);
            HeritageReelPlayer.TestTarget = target;
            var p = HeritageReelPlayer.Play(d);
            // Start just before a real hold, then let the player's Update cross it naturally.
            p.Paused = true;
            float hold = d.shots[0].showcaseAt;
            p.Seek(hold - .15f);
            p.TogglePlayback();
            float deadline = Time.realtimeSinceStartup + 8f;
            while (!p.Paused && Time.realtimeSinceStartup < deadline) yield return null;
            Check(p.Paused && Mathf.Abs(Clock(p) - hold) < .002f, name + " automatic hold at authored frame", report);
            var hint = (TMP_Text)Field(p, "playbackHint");
            Check(hint.text == "TAP TO CONTINUE", name + " continue prompt", report);
            var cam = (Camera)Field(p, "cam");
            var position = cam.transform.position; var rotation = cam.transform.rotation;
            float frozenTime = Clock(p);
            var director = p.GetComponent<PlayableDirector>();
            double directorTime = director != null ? director.time : 0;
            yield return new WaitForSecondsRealtime(.5f);
            Check(Clock(p) == frozenTime && Vector3.Distance(position, cam.transform.position) < .0001f && Quaternion.Angle(rotation, cam.transform.rotation) < .001f, name + " camera and reel clock remain frozen", report);
            if (director != null) Check(System.Math.Abs(director.time - directorTime) < .002, name + " soundtrack timeline frozen", report);
            var audio = p.GetComponent<AudioSource>();
            Check(audio == null || !audio.isPlaying, name + " audio paused", report);
            Check(((CanvasGroup)Field(p, "captionGroup")).alpha >= .99f, name + " caption fully visible", report);
            yield return new WaitForEndOfFrame();
            Save(target, name + "_paused.png");
            // Exercise the actual view button callback, then verify it advances without re-holding this frame.
            var view = p.GetComponentsInChildren<Button>().First(b => b.gameObject.name == "View");
            view.onClick.Invoke();
            yield return new WaitForSecondsRealtime(.12f);
            Check(!p.Paused && Clock(p) > frozenTime && hint.text == "TAP TO PAUSE", name + " tap continues once", report);
            if (name == "Reel_Outfit_Barong_v3") { yield return new WaitForEndOfFrame(); Save(target, name + "_resumed.png"); }
            view.onClick.Invoke();
            Check(p.Paused, name + " manual tap pauses", report);
            // Seek backwards re-arms the hold, and continuing reaches it again.
            p.Seek(hold - .05f); view.onClick.Invoke();
            deadline = Time.realtimeSinceStartup + 5f;
            while (!p.Paused && Time.realtimeSinceStartup < deadline) yield return null;
            Check(p.Paused && Mathf.Abs(Clock(p) - hold) < .002f, name + " backward seek re-arms hold", report);
            // Replay must clear the paused state and consumed markers.
            typeof(HeritageReelPlayer).GetMethod("Restart", Flags).Invoke(p, null);
            Check(!p.Paused && Clock(p) == 0f, name + " replay resets playback", report);
            p.Paused = true;
            p.Seek(d.TotalDuration - .02f); view.onClick.Invoke();
            deadline = Time.realtimeSinceStartup + 5f;
            while (!(bool)Field(p, "done") && Time.realtimeSinceStartup < deadline) yield return null;
            Check((bool)Field(p, "done") && !hint.gameObject.activeSelf, name + " continues into end card", report);
            typeof(HeritageReelPlayer).GetMethod("Restart", Flags).Invoke(p, null);
            p.Paused = true;
            typeof(HeritageReelPlayer).GetMethod("Skip", Flags).Invoke(p, null);
            Check((bool)Field(p, "done"), name + " skip works while paused", report);
            p.Close(); yield return null;
            HeritageReelPlayer.TestTarget = null; HeritageReelPlayer.TestSize = Vector2Int.zero;
            target.Release(); Destroy(target);
            yield return null;
        }
        LastResult = report.ToString().Contains("FAIL") ? "FAILED" : "PASSED";
        File.WriteAllText("Logs/ReelCapture/Showcase_20261111/validation.txt", report.ToString());
        Debug.Log("Showcase validation " + LastResult);
        EditorApplication.isPlaying = false;
    }

    static void Save(RenderTexture target, string file)
    {
        var old = RenderTexture.active; RenderTexture.active = target;
        var texture = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
        texture.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0); texture.Apply();
        File.WriteAllBytes("Logs/ReelCapture/Showcase_20261111/" + file, texture.EncodeToPNG());
        RenderTexture.active = old; Destroy(texture);
    }
}
#endif
