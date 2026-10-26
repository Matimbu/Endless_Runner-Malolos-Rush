using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

/// <summary>
/// One runner-camera shot of the Singkaban Festival dancers in the real GamePlay scene. Same isolation as
/// CoreCompletionValidation: open scene roots are switched off (not saved), an empty additive scene runs Play,
/// GamePlay loads additively, the player is invincible. Saves touched by the run are restored afterwards.
/// </summary>
[InitializeOnLoad]
public static class SingkabanParadeCapture
{
    const string Pending = "Claude.SingkabanParadeCapture.Pending";
    const string Out = "C:/Users/DON/Blender Projects/Malolos Rush Assets/Power_Ups/SingkabanParade_v01_claude_version/Previews/";
    static readonly string[] IntKeys = { GameManager.TOTAL_COINS_KEY, "HighScore", RelicWallet.SaveKey };
    [Serializable] class Root { public int id; public bool active; }
    [Serializable] class State { public List<Root> roots = new(); public List<string> cleanScenes = new(); public string active, ledger; public List<int> ints = new(); public List<bool> hasInts = new(); }
    static float started; static int stage; static PlayerController player;

    static SingkabanParadeCapture()
    {
        EditorApplication.playModeStateChanged += change =>
        {
            if (!SessionState.GetBool(Pending, false)) return;
            if (change == PlayModeStateChange.EnteredPlayMode) EditorApplication.delayCall += Begin;
            if (change == PlayModeStateChange.EnteredEditMode) { SessionState.SetBool(Pending, false); Restore(); }
        };
    }

    [MenuItem("Tools/Malolos Rush/Power-ups/Capture Singkaban Festival")]
    public static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        for (int i = SceneManager.sceneCount - 1; i >= 0; i--)   // leftover empty test scene from a validation run
        {
            var scene = SceneManager.GetSceneAt(i);
            if (scene.path == "" && scene.rootCount == 0 && !scene.isDirty) EditorSceneManager.CloseScene(scene, true);
        }
        var state = new State { active = SceneManager.GetActiveScene().path, ledger = PlayerPrefs.GetString(RunLedger.SaveKey, null) };
        foreach (var key in IntKeys) { state.hasInts.Add(PlayerPrefs.HasKey(key)); state.ints.Add(PlayerPrefs.GetInt(key)); }
        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            var scene = SceneManager.GetSceneAt(i);
            if (!scene.isDirty) state.cleanScenes.Add(scene.path);
            foreach (var root in scene.GetRootGameObjects()) { state.roots.Add(new Root { id = root.GetInstanceID(), active = root.activeSelf }); root.SetActive(false); }
        }
        SessionState.SetString(Pending + ".State", JsonUtility.ToJson(state));
        try
        {
            var test = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(test);
            SessionState.SetBool(Pending, true);
            EditorApplication.isPlaying = true;
        }
        catch { Restore(); throw; }
    }

    static void Begin()
    {
        stage = 0; started = Time.realtimeSinceStartup; player = null;
        SceneManager.LoadSceneAsync("GamePlay", LoadSceneMode.Additive);
        EditorApplication.update += Tick;
    }

    static void Tick()
    {
        try
        {
            float t = Time.realtimeSinceStartup - started;
            if (t > 40) throw new Exception("timeout at stage " + stage);
            if (stage == 0)
            {
                var scene = SceneManager.GetSceneByName("GamePlay");
                if (!scene.isLoaded) return;
                SceneManager.SetActiveScene(scene);
                player = Object.FindFirstObjectByType<PlayerController>();
                if (player == null) return;
                player.SetInvincible(true);
                stage = 1; started = Time.realtimeSinceStartup;
            }
            else if (stage == 1 && t > 4)
            {
                PowerUpManager.Instance.ActivatePowerUp(PowerUpType.Ambulance);
                stage = 2; started = Time.realtimeSinceStartup;
            }
            else if (stage == 2 && t > 1.6f)
            {
                Check("dancers active", SingkabanParade.IsActive);
                var parade = GameObject.Find("SingkabanParade");
                Check("8 dancers + 2 sun poles + confetti spawned", parade != null && parade.transform.childCount == 11);
                Shot("ingame_runner_view.png");
                stage = 3; started = Time.realtimeSinceStartup;
            }
            else if (stage == 3 && t > 8f)
            {
                Check("parade gone after its 8 s", GameObject.Find("SingkabanParade") == null);
                Finish(null);
            }
        }
        catch (Exception e) { Finish(e); }
    }

    static readonly List<string> log = new();
    static void Check(string what, bool pass) { log.Add((pass ? "PASS " : "FAIL ") + what); if (!pass) Debug.LogWarning("Singkaban capture: FAIL " + what); }

    static void Shot(string file)
    {
        var cam = Camera.main;
        var rt = new RenderTexture(760, 1350, 24);
        var tex = new Texture2D(760, 1350, TextureFormat.RGB24, false);
        var prevTarget = cam.targetTexture; var prevActive = RenderTexture.active;
        cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt;
        tex.ReadPixels(new Rect(0, 0, 760, 1350), 0, 0); tex.Apply();
        cam.targetTexture = prevTarget; RenderTexture.active = prevActive;
        File.WriteAllBytes(Out + file, tex.EncodeToPNG());
        Object.Destroy(tex); Object.Destroy(rt);
        log.Add("SHOT " + Out + file);
    }

    static void Finish(Exception error)
    {
        EditorApplication.update -= Tick;
        log.Add(error == null ? "DONE" : "ERROR " + error);
        File.WriteAllLines(Out + "capture_log.txt", log);
        log.Clear();
        EditorApplication.isPlaying = false;
    }

    static void Restore()
    {
        var state = JsonUtility.FromJson<State>(SessionState.GetString(Pending + ".State", "{}"));
        if (state.ledger == null) PlayerPrefs.DeleteKey(RunLedger.SaveKey); else PlayerPrefs.SetString(RunLedger.SaveKey, state.ledger);
        for (int i = 0; i < IntKeys.Length && i < state.ints.Count; i++)
            if (state.hasInts[i]) PlayerPrefs.SetInt(IntKeys[i], state.ints[i]); else PlayerPrefs.DeleteKey(IntKeys[i]);
        PlayerPrefs.Save();
        foreach (var r in state.roots) { var go = EditorUtility.InstanceIDToObject(r.id) as GameObject; if (go != null) go.SetActive(r.active); }
        for (int i = SceneManager.sceneCount - 1; i >= 0; i--)
        {
            var scene = SceneManager.GetSceneAt(i);
            if (scene.path == "" && scene.rootCount == 0) EditorSceneManager.CloseScene(scene, true);
        }
        foreach (var path in state.cleanScenes)
        {
            var scene = SceneManager.GetSceneByPath(path);
            if (scene.IsValid()) typeof(EditorSceneManager).GetMethod("ClearSceneDirtiness",
                System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public)?.Invoke(null, new object[] { scene });
        }
        var active = SceneManager.GetSceneByPath(state.active);
        if (active.IsValid()) SceneManager.SetActiveScene(active);
        SessionState.EraseString(Pending + ".State");
        Debug.Log("Singkaban capture: editor and saves restored.");
    }
}
