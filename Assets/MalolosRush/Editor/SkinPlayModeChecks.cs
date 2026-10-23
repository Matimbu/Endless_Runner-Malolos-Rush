using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Optional, explicit editor smoke test. Never runs during ordinary play.</summary>
[InitializeOnLoad]
public static class SkinPlayModeChecks
{
    const string Key = "Codex.SkinSmoke.";
    const string Output = "C:/Users/DON/Blender Projects/ChatGPT/Skin_FutureProofing_v01_codex_version/Checks";
    static int phase, index;
    static double since;
    static string trigger;
    static StringBuilder log = new();
    static SkinDefinition testDefinition;
    static string[] ids = { "Skin_Student", "Skin_Student_Female" };
    static string[] triggers = { "Jump", "Slide", "Caught", "Restart" };
    static string[] states = { "Jump", "Slide", "Caught", "Run" };
    static int triggerIndex;
    static GameObject pickup;
    static PlayerSkinController skins;
    static PlayerController player;
    static GuardController guard;

    static SkinPlayModeChecks()
    {
        EditorApplication.playModeStateChanged += Changed;
        EditorApplication.update += Tick;
    }

    [MenuItem("Malolos Rush/Skins/Run Play Mode Smoke Check")]
    public static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play Mode first.");
        if (SceneManager.GetActiveScene().isDirty) throw new InvalidOperationException("Save your scene before this explicit check.");
        Directory.CreateDirectory(Output);
        SessionState.SetString(Key + "OriginalScene", SceneManager.GetActiveScene().path);
        foreach (string k in new[] { "HighScore", "TotalCoins" })
        {
            SessionState.SetBool(Key + k + "Exists", PlayerPrefs.HasKey(k));
            SessionState.SetInt(Key + k, PlayerPrefs.GetInt(k));
        }
        SessionState.SetBool(Key + "Run", true);
        EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity");
        EditorApplication.EnterPlaymode();
    }

    static void Changed(PlayModeStateChange state)
    {
        if (!SessionState.GetBool(Key + "Run", false)) return;
        if (state == PlayModeStateChange.EnteredPlayMode)
        {
            phase = index = 0; since = EditorApplication.timeSinceStartup;
            log = new StringBuilder("Skin smoke check\n");
            Application.logMessageReceived += OnLog;
        }
        if (state == PlayModeStateChange.ExitingPlayMode)
        {
            RestoreSave();
            Application.logMessageReceived -= OnLog;
            File.WriteAllText(Output + "/PlayMode.txt", log.ToString());
        }
        if (state == PlayModeStateChange.EnteredEditMode)
        {
            SessionState.SetBool(Key + "Run", false);
            string path = SessionState.GetString(Key + "OriginalScene", "");
            if (!string.IsNullOrEmpty(path)) EditorSceneManager.OpenScene(path);
            Debug.Log("Skin smoke check finished. Read " + Output + "/PlayMode.txt");
        }
    }

    static void RestoreSave()
    {
        foreach (string k in new[] { "HighScore", "TotalCoins" })
        {
            if (SessionState.GetBool(Key + k + "Exists", false)) PlayerPrefs.SetInt(k, SessionState.GetInt(Key + k, 0));
            else PlayerPrefs.DeleteKey(k);
        }
        PlayerPrefs.Save();
    }

    static void OnLog(string msg, string stack, LogType type)
    {
        if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) log.AppendLine("UNITY ERROR: " + msg);
    }

    static void Next(int next) { phase = next; since = EditorApplication.timeSinceStartup; }
    static bool Loading() => UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None).Any(c => c.name == "LoadingScreen");
    static void Require(bool ok, string message) { if (!ok) throw new InvalidOperationException(message); log.AppendLine("PASS " + message); }

    static void Tick()
    {
        if (!SessionState.GetBool(Key + "Run", false) || !EditorApplication.isPlaying) return;
        double dt = EditorApplication.timeSinceStartup - since;
        try
        {
            if (dt > 120) throw new TimeoutException("Phase " + phase + " timed out.");
            if (phase == 0)
            {
                var menu = UnityEngine.Object.FindFirstObjectByType<MainMenuManager>();
                if (menu == null || dt < 2 || Loading()) return;
                var catalog = AssetDatabase.LoadAssetAtPath<SkinCatalog>(SkinCatalogValidation.CatalogPath);
                Require(menu.CatalogSkins.SequenceEqual(catalog.skins), "Menu reads complete catalog in order");
                menu.OnPlayButtonPressed(); Next(1);
            }
            else if (phase == 1)
            {
                if (SceneManager.GetActiveScene().name != "GamePlay" || Loading()) return;
                skins = UnityEngine.Object.FindFirstObjectByType<PlayerSkinController>();
                if (skins == null || skins.CurrentBinding == null || dt < 1) return;
                player = skins.GetComponent<PlayerController>(); guard = UnityEngine.Object.FindFirstObjectByType<GuardController>();
                Require(skins.CatalogSkins.SequenceEqual(skins.skinCatalog.skins), "Gameplay reads complete catalog in order");
                player.SetInvincible(true); player.enabled = false; guard.enabled = false;
                var definition = skins.CatalogSkins.First(s => s.skinId == ids[index]);
                // A transient test copy avoids buying, equipping or changing saved ownership.
                testDefinition = UnityEngine.Object.Instantiate(definition); testDefinition.ownedByDefault = true;
                Require(skins.TryApplySkin(testDefinition), ids[index] + " runtime apply: " + skins.LastError);
                triggerIndex = 0; Next(2);
            }
            else if (phase == 2)
            {
                var a = skins.CurrentBinding.animator;
                a.Play("Base Layer.Run", 0, 0); a.Update(0);
                foreach (string t in triggers) a.ResetTrigger(t);
                trigger = triggers[triggerIndex];
                if (trigger == "Restart") { a.Play("Base Layer.Caught", 0, .9f); a.Update(0); }
                a.SetTrigger(trigger); Next(3);
            }
            else if (phase == 3 && dt > .3)
            {
                var a = skins.CurrentBinding.animator;
                Require(a.GetCurrentAnimatorStateInfo(0).IsName(states[triggerIndex]) || a.GetNextAnimatorStateInfo(0).IsName(states[triggerIndex]), ids[index] + " responds to " + trigger);
                if (++triggerIndex < triggers.Length) Next(2);
                else { player.ResumeRunAnimation(); Capture("Run"); Next(4); }
            }
            else if (phase == 4 && dt > .3)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/MalolosRush/Prefabs/PowerUps/PowerUp_Motorcycle.prefab");
                pickup = UnityEngine.Object.Instantiate(prefab, player.transform.position + Vector3.up * .5f, Quaternion.identity);
                Physics.SyncTransforms(); Next(5);
            }
            else if (phase == 5)
            {
                var ride = player.GetComponent<MotorcycleRideController>();
                if (!ride.IsRiding)
                {
                    if (dt > 3) throw new InvalidOperationException("Physical bike pickup did not activate for " + ids[index]);
                    return;
                }
                Require(ride.IsRiding, ids[index] + " physical motorcycle pickup");
                Require(ride.bikeRig.MaxContactError < .02f, ids[index] + " bike contact < 2cm: " + ride.bikeRig.MaxContactError);
                Capture("Bike"); Next(6);
            }
            else if (phase == 6 && dt > .4)
            {
                PowerUpManager.Instance.ClearActivePowerUps();
                player.SetInvincible(false); guard.enabled = true;
                guard.transform.position = player.transform.position - player.ForwardDirection * .6f;
                Physics.SyncTransforms(); Next(7);
            }
            else if (phase == 7)
            {
                if (!player.IsGameOver)
                {
                    if (dt > 3) throw new InvalidOperationException("Physical guard catch did not occur for " + ids[index]);
                    return;
                }
                Require(player.IsGameOver, ids[index] + " physical guard catch"); Next(8);
            }
            else if (phase == 8 && dt > .65)
            {
                Capture("Caught"); Next(9);
            }
            else if (phase == 9 && dt > .4)
            {
                if (testDefinition) UnityEngine.Object.Destroy(testDefinition);
                if (++index < ids.Length) { GameManager.Instance.OnRetryButtonPressed(); Next(1); }
                else { log.AppendLine("COMPLETE. Targeted checks only; not a full-route clothing approval."); RestoreSave(); EditorApplication.ExitPlaymode(); phase = 99; }
            }
        }
        catch (Exception e)
        {
            log.AppendLine("FAIL phase=" + phase + " " + e);
            RestoreSave(); phase = 99; EditorApplication.ExitPlaymode();
        }
    }

    static void Capture(string label)
    {
        ScreenCapture.CaptureScreenshot(Output + "/" + ids[index] + "_" + label + ".png");
        log.AppendLine("CAPTURE " + ids[index] + " " + label);
    }
}
