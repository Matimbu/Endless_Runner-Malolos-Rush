using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>TEMPORARY test harness (safe to delete): with PlayerPrefs "MenuLoadTest" = the seconds to wait on the
/// menu after the startup loading screen (0 = tap at once), taps Start and logs how long the startup screen was up,
/// how long until the run is playing, and the longest frozen frame.</summary>
public class MenuLoadTest : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        SceneLoader.PreloadDisabled = false;
        if (!PlayerPrefs.HasKey("MenuLoadTest")) return;
        SceneLoader.PreloadDisabled = PlayerPrefs.GetInt("MenuLoadTestOld", 0) == 1;   // before the menu's Start runs
        var go = new GameObject("MenuLoadTest (temp)");
        DontDestroyOnLoad(go);
        go.AddComponent<MenuLoadTest>();
    }

    IEnumerator Start()
    {
        float wait = PlayerPrefs.GetFloat("MenuLoadTest");
        bool old = PlayerPrefs.GetInt("MenuLoadTestOld", 0) == 1;   // the old way: plain synchronous load
        PlayerPrefs.DeleteKey("MenuLoadTest");
        PlayerPrefs.DeleteKey("MenuLoadTestOld");
        string startScene = SceneManager.GetActiveScene().name;

        // the startup loading screen (if any)
        float appStart = Time.realtimeSinceStartup;
        yield return null;
        yield return null;
        bool hadStartup = GameObject.Find("LoadingScreen") != null;
        while (GameObject.Find("LoadingScreen") != null && Time.realtimeSinceStartup - appStart < 60f) yield return null;
        float startupSecs = Time.realtimeSinceStartup - appStart;

        float menuStart = Time.realtimeSinceStartup;
        while (Time.realtimeSinceStartup - menuStart < wait) yield return null;
        var menu = FindFirstObjectByType<MainMenuManager>();
        if (menu == null) { File.WriteAllText("Logs/menu_load_test.txt", "no MainMenuManager in " + startScene); yield break; }

        float tap = Time.realtimeSinceStartup;
        if (old) SceneManager.LoadScene("GamePlay"); else menu.OnPlayButtonPressed();
        float worst = 0f, switched = -1f, ready = -1f;
        while (Time.realtimeSinceStartup - tap < 20f)
        {
            yield return null;
            worst = Mathf.Max(worst, Time.unscaledDeltaTime);
            if (switched < 0f && SceneManager.GetActiveScene().name != startScene) switched = Time.realtimeSinceStartup - tap;
            if (switched >= 0f && GameObject.Find("LoadingScreen") == null) { ready = Time.realtimeSinceStartup - tap; break; }
        }
        File.WriteAllText("Logs/menu_load_test.txt",
            $"{(old ? "OLD plain load" : "NEW loader")}: startup loading screen {(hadStartup ? $"up for {startupSecs:F2} s" : "none")}, then {wait:F1} s on the menu\n" +
            $"tap -> scene switched {switched:F2} s, tap -> playing {ready:F2} s\n" +
            $"longest frozen frame after tap {worst * 1000f:F0} ms\n");
    }
}
