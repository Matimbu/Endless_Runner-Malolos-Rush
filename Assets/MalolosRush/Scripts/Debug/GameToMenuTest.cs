using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>TEMPORARY test harness (safe to delete): with PlayerPrefs "GameToMenuTest" = 1 (old plain load) or 2 (new
/// loader), waits 3 s in the game, presses "Main Menu" and logs the longest frozen frame, how long until the menu is up,
/// and whether the next background preload started.</summary>
public class GameToMenuTest : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (!PlayerPrefs.HasKey("GameToMenuTest")) return;
        var go = new GameObject("GameToMenuTest (temp)");
        DontDestroyOnLoad(go);
        go.AddComponent<GameToMenuTest>();
    }

    IEnumerator Start()
    {
        int mode = PlayerPrefs.GetInt("GameToMenuTest");
        PlayerPrefs.DeleteKey("GameToMenuTest");
        var pc = FindFirstObjectByType<PlayerController>();
        if (pc != null) pc.SetInvincible(true);
        yield return new WaitForSecondsRealtime(3f);

        string from = SceneManager.GetActiveScene().name;
        float tap = Time.realtimeSinceStartup;
        if (mode == 1) { Time.timeScale = 1f; SceneManager.LoadScene("MainMenu"); }
        else GameManager.Instance.OnMenuButtonPressed();

        float worst = 0f, menuUp = -1f, ready = -1f;
        bool screenSeen = false;
        while (Time.realtimeSinceStartup - tap < 20f)
        {
            yield return null;
            worst = Mathf.Max(worst, Time.unscaledDeltaTime);
            if (GameObject.Find("LoadingScreen") != null) screenSeen = true;
            if (menuUp < 0f && SceneManager.GetActiveScene().name != from) menuUp = Time.realtimeSinceStartup - tap;
            if (menuUp >= 0f && GameObject.Find("LoadingScreen") == null) { ready = Time.realtimeSinceStartup - tap; break; }
        }
        yield return new WaitForSecondsRealtime(1f);
        var opField = typeof(SceneLoader).GetField("op", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        var loader = FindFirstObjectByType<SceneLoader>();
        bool preloading = loader != null && opField != null && opField.GetValue(loader) != null;
        File.WriteAllText("Logs/game_to_menu_test.txt",
            $"{(mode == 1 ? "OLD plain load" : "NEW loader")}: loading screen shown {screenSeen}\n" +
            $"tap -> menu scene {menuUp:F2} s, tap -> menu usable {ready:F2} s, longest frozen frame {worst * 1000f:F0} ms\n" +
            $"next game preload running on the menu: {preloading}\n");
    }
}
