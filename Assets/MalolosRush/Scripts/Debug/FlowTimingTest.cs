using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>TEMPORARY test harness (safe to delete): with PlayerPrefs "FlowTimingTest" set, plays the loop
/// menu -> Play -> game -> Main Menu -> menu -> Play -> game -> Retry -> game, logging every frame over 60 ms with
/// what phase it was in, and how long each switch took until the loading screen was gone.</summary>
public class FlowTimingTest : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (!PlayerPrefs.HasKey("FlowTimingTest")) return;
        PlayerPrefs.DeleteKey("FlowTimingTest");
        var go = new GameObject("FlowTimingTest (temp)");
        DontDestroyOnLoad(go);
        go.AddComponent<FlowTimingTest>();
    }

    readonly StringBuilder sb = new StringBuilder();
    string phase = "startup";
    float t0;

    int noCameraFrames;

    void Update()
    {
        if (Camera.allCamerasCount == 0) noCameraFrames++;
        if (Time.unscaledDeltaTime > 0.06f)
            sb.AppendLine($"  [{phase}] t {Time.realtimeSinceStartup - t0,6:F2}s  frame {Time.frameCount}  {Time.unscaledDeltaTime * 1000f:F0} ms");
    }

    int errors;

    IEnumerator Start()
    {
        Application.logMessageReceived += (msg, stack, type) =>
        {
            if (type != LogType.Error && type != LogType.Exception && type != LogType.Assert) return;
            if (++errors <= 8) sb.AppendLine($"  ERROR [{phase}] {msg.Split('\n')[0]}");
        };
        t0 = Time.realtimeSinceStartup;
        yield return WaitNoLoadingScreen(30f);
        yield return Phase("menu idle", 3f);

        yield return Switch("PLAY from menu", () => FindFirstObjectByType<MainMenuManager>().OnPlayButtonPressed());
        Invincible();
        yield return Phase("game", 3f);

        yield return Switch("MAIN MENU from game", () => GameManager.Instance.OnMenuButtonPressed());
        yield return Phase("menu after return", 4f);

        yield return Switch("PLAY again", () => FindFirstObjectByType<MainMenuManager>().OnPlayButtonPressed());
        Invincible();
        yield return Phase("game 2", 3f);

        yield return Switch("RETRY", () => GameManager.Instance.OnRetryButtonPressed());
        Invincible();
        yield return Phase("game 3", 2f);

        var pcEnd = FindFirstObjectByType<PlayerController>();
        sb.AppendLine($"END: frames with no camera {noCameraFrames}; errors {errors};scenes loaded {SceneManager.sceneCount} (active {SceneManager.GetActiveScene().name}); " +
                      $"GameManager ok {(GameManager.Instance != null && GameManager.Instance.gameObject.scene == SceneManager.GetActiveScene())}; " +
                      $"player moving {(pcEnd != null && pcEnd.CurrentForwardSpeed > 0f)}; cameras {Camera.allCamerasCount}; timeScale {Time.timeScale}");
        File.WriteAllText("Logs/flow_timing_test.txt", sb.ToString());
    }

    static void Invincible() { var pc = FindFirstObjectByType<PlayerController>(); if (pc != null) pc.SetInvincible(true); }

    IEnumerator Phase(string name, float secs)
    {
        phase = name;
        float s = Time.realtimeSinceStartup;
        while (Time.realtimeSinceStartup - s < secs) yield return null;
    }

    IEnumerator Switch(string name, System.Action press)
    {
        phase = name;
        string from = SceneManager.GetActiveScene().name;
        int fromHandle = SceneManager.GetActiveScene().handle;
        float tap = Time.realtimeSinceStartup;
        sb.AppendLine($"{name}: tapped at t {tap - t0:F2}s (frame {Time.frameCount})");
        press();
        yield return null;
        float switched = -1f;
        while (Time.realtimeSinceStartup - tap < 20f)
        {
            if (switched < 0f && SceneManager.GetActiveScene().handle != fromHandle) switched = Time.realtimeSinceStartup - tap;
            if (switched >= 0f && GameObject.Find("LoadingScreen") == null) break;
            yield return null;
        }
        sb.AppendLine($"{name}: scene switched after {switched:F2} s, loading screen gone after {Time.realtimeSinceStartup - tap:F2} s");
    }

    static IEnumerator WaitNoLoadingScreen(float max)
    {
        float s = Time.realtimeSinceStartup;
        yield return null; yield return null;
        while (GameObject.Find("LoadingScreen") != null && Time.realtimeSinceStartup - s < max) yield return null;
    }
}
