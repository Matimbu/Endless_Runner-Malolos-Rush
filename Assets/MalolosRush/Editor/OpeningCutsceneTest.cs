#if UNITY_EDITOR
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MalolosRush.EditorTools
{
    /// <summary>
    /// Automated Play-Mode checks for the opening cutscene (Tools > Malolos Rush > Opening Cutscene). Each entry enters Play Mode, waits for the
    /// retained gameplay scene to be ready, runs one scenario, appends a result line to Logs/OpeningCutsceneTest.log and leaves Play Mode.
    /// Clears the "intro seen" key before and after, so the real first-play behaviour is unchanged for the player.
    /// </summary>
    [InitializeOnLoad]
    public static class OpeningCutsceneTest
    {
        const string ModeKey = "OCT_mode", StageKey = "OCT_stage";
        static string Logs => Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Logs");
        static string LogPath => Path.Combine(Logs, "OpeningCutsceneTest.log");
        static string ShotPath => Path.Combine(Logs, "OpeningCutsceneSheet.png");

        static OpeningCutsceneTest()
        {
            EditorApplication.update += Tick;
            EditorApplication.playModeStateChanged += state =>
            {
                if (state != PlayModeStateChange.EnteredEditMode) return;
                string queue = SessionState.GetString(QueueKey, "");
                if (queue == "") return;
                int comma = queue.IndexOf(',');
                string next = comma < 0 ? queue : queue.Substring(0, comma);
                SessionState.SetString(QueueKey, comma < 0 ? "" : queue.Substring(comma + 1));
                PlayerPrefs.DeleteKey(OpeningCutscene.SeenKey);
                SessionState.SetString(ModeKey, next); SessionState.SetInt(StageKey, 0);
                EditorApplication.delayCall += () => EditorApplication.isPlaying = true;
            };
        }
        const string QueueKey = "OCT_queue";
        /// <summary>Runs several scenarios back to back, e.g. "sheet,natural,skip:4,replay".</summary>
        public static void BeginQueue(string commaSeparated)
        {
            int comma = commaSeparated.IndexOf(',');
            SessionState.SetString(QueueKey, comma < 0 ? "" : commaSeparated.Substring(comma + 1));
            Begin(comma < 0 ? commaSeparated : commaSeparated.Substring(0, comma));
        }

        [MenuItem("Tools/Malolos Rush/Opening Cutscene/Test: Contact Sheet")] static void Sheet() => Begin("sheet");
        [MenuItem("Tools/Malolos Rush/Opening Cutscene/Test: Natural Run + Handoff")] static void Natural() => Begin("natural");
        [MenuItem("Tools/Malolos Rush/Opening Cutscene/Test: Skip at 0s")] static void Skip0() => Begin("skip:0");
        [MenuItem("Tools/Malolos Rush/Opening Cutscene/Test: Skip at 4s")] static void Skip4() => Begin("skip:4");
        [MenuItem("Tools/Malolos Rush/Opening Cutscene/Test: Skip at 9s")] static void Skip9() => Begin("skip:9");
        [MenuItem("Tools/Malolos Rush/Opening Cutscene/Test: Skip at 11.9s")] static void Skip12() => Begin("skip:11.9");
        [MenuItem("Tools/Malolos Rush/Opening Cutscene/Test: Replay Intro")] static void Replay() => Begin("replay");
        [MenuItem("Tools/Malolos Rush/Opening Cutscene/Test: Second Play Bypasses Intro")] static void Second() => Begin("second");
        [MenuItem("Tools/Malolos Rush/Opening Cutscene/Reset intro-seen flag")] static void ResetSeen() { PlayerPrefs.DeleteKey(OpeningCutscene.SeenKey); Debug.Log("Opening intro will play on the next Play."); }

        public static void Begin(string mode)
        {
            PlayerPrefs.DeleteKey(OpeningCutscene.SeenKey);
            SessionState.SetString(ModeKey, mode); SessionState.SetInt(StageKey, 0);
            if (EditorApplication.isPlaying) EditorApplication.isPlaying = false;
            EditorApplication.delayCall += () => EditorApplication.isPlaying = true;
        }

        static string coinsBefore = "";
        static double stageTime;
        static OpeningCutscene cut;

        static void Tick()
        {
            string mode = SessionState.GetString(ModeKey, "");
            if (mode == "" || !EditorApplication.isPlaying) return;
            int stage = SessionState.GetInt(StageKey, 0);
            double now = Time.realtimeSinceStartupAsDouble;
            switch (stage)
            {
                case 0:   // wait for the preload
                    if (!SceneLoader.IsReady) return;
                    coinsBefore = SkinShop.GetCoins().ToString();
                    stageTime = now;
                    if (mode == "second" || mode == "replay") OpeningCutscene.Seen = true;
                    if (mode == "replay") SceneLoader.ReplayIntro("GamePlay");
                    else { if (mode == "sheet" || mode == "probe") OpeningCutscene.DebugHold = 0f; SceneLoader.Go("GamePlay"); }
                    SessionState.SetInt(StageKey, 1); break;
                case 1:   // wait for the intro to appear (or not, for the bypass case)
                    cut = Object.FindFirstObjectByType<OpeningCutscene>();
                    if (mode == "second")
                    {
                        if (now - stageTime < 3.0) return;
                        Report(mode, $"introPresent={(cut != null)} Active={OpeningCutscene.Active} | " + Describe());
                        return;
                    }
                    if (cut == null) { if (now - stageTime > 20) Report(mode, "FAIL: intro never started"); return; }
                    stageTime = now; SessionState.SetInt(StageKey, 2); break;
                case 2:
                    if (mode == "sheet") { RenderSheet(cut); Report(mode, "sheet written: " + ShotPath); return; }
                    if (mode == "probe")
                    {
                        for (int k = 0; k < 3; k++) cut.EvaluateAt(4.8f);
                        var g = GameObject.Find("Intro_Guard"); var a = g.GetComponentInChildren<Animator>();
                        string P(HumanBodyBones b) { var t = a.GetBoneTransform(b); return t != null ? t.position.ToString("F2") : "null"; }
                        var pass = GameObject.Find("Intro_StudentPass");
                        Debug.Log($"[OpeningCutsceneTest] probe 4.8: root={g.transform.position:F2} scale={g.transform.lossyScale} head={P(HumanBodyBones.Head)} rUpper={P(HumanBodyBones.RightUpperArm)} rLower={P(HumanBodyBones.RightLowerArm)} rHand={P(HumanBodyBones.RightHand)} lHand={P(HumanBodyBones.LeftHand)} hips={P(HumanBodyBones.Hips)} pass={(pass != null ? pass.transform.position.ToString("F2") : "none")}");
                        SessionState.SetString(ModeKey, ""); return;
                    }
                    if (mode.StartsWith("skip:"))
                    {
                        float at = float.Parse(mode.Substring(5), System.Globalization.CultureInfo.InvariantCulture);
                        if (cut != null && !cut.Done && cut.Clock >= at)
                        { cut.RequestSkip(); cut.RequestSkip(); SessionState.SetInt(StageKey, 3); stageTime = now; }
                        return;
                    }
                    SessionState.SetInt(StageKey, 3); break;
                case 3:   // wait for the finish
                    if (OpeningCutscene.Active || cut != null && !cut.Done) { if (now - stageTime > 25) Report(mode, "FAIL: intro never finished"); return; }
                    SessionState.SetInt(StageKey, 4); stageTime = now; break;
                case 4:   // let the hand-off settle, then inspect
                    if (now - stageTime < 1.5) return;
                    Report(mode, Describe()); break;
            }
        }

        static string Describe()
        {
            var sb = new StringBuilder();
            sb.Append($"outcome={OpeningCutscene.LastOutcome} measuredSeconds={OpeningCutscene.LastMeasuredSeconds:F2} started={OpeningCutscene.StartedCount} seen={OpeningCutscene.Seen}");
            var gm = GameManager.Instance;
            sb.Append($" | activeScene={SceneManager.GetActiveScene().name} runStarted={(gm != null && gm.HasRunStarted)} suspended={SceneLoader.IsGameplaySuspended}");
            int players = 0; PlayerController pc = null;
            foreach (var p in Object.FindObjectsByType<PlayerController>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) { players++; pc = p; }
            int listeners = 0; foreach (var l in Object.FindObjectsByType<AudioListener>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) if (l.enabled) listeners++;
            int cams = 0; foreach (var c in Camera.allCameras) if (c.enabled && c.targetTexture == null) cams++;
            bool leftovers = GameObject.Find("Intro_Student") != null || GameObject.Find("Intro_Guard") != null || GameObject.Find("Intro_StudentPass") != null || GameObject.Find("Intro_Stage") != null || GameObject.Find("Intro_Staff") != null || Object.FindFirstObjectByType<OpeningCutscene>() != null;
            sb.Append($" | activePlayers={players} audioListeners={listeners} screenCameras={cams} introObjectsLeft={leftovers}");
            if (pc != null) sb.Append($" | playerPos={pc.transform.position} fwdSpeed={pc.CurrentForwardSpeed:F1} gameOver={pc.IsGameOver}");
            var follow = Object.FindFirstObjectByType<CameraFollow>();
            if (follow != null) sb.Append($" | followEnabled={follow.enabled} fov={follow.GetComponent<Camera>().fieldOfView:F1}");
            sb.Append($" | coins before={coinsBefore} after={SkinShop.GetCoins()} timeScale={Time.timeScale}");
            return sb.ToString();
        }

        static void RenderSheet(OpeningCutscene c)
        {
            var cam = Object.FindFirstObjectByType<CameraFollow>().GetComponent<Camera>();
            float[] times = { 0.6f, 1.2f, 2.0f, 2.9f, 3.9f, 5.0f, 5.9f, 6.9f, 8.0f, 8.8f, 10.2f, 11.99f };
            int w = 360, h = 640, cols = 4, rows = 3;
            var sheet = new Texture2D(w * cols, h * rows, TextureFormat.RGB24, false);
            var rt = new RenderTexture(w, h, 24); var old = cam.targetTexture; cam.targetTexture = rt;
            for (int i = 0; i < times.Length; i++)
            {
                for (int k = 0; k < 3; k++) c.EvaluateAt(times[i]);
                cam.Render(); RenderTexture.active = rt;
                var tex = new Texture2D(w, h, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply();
                sheet.SetPixels((i % cols) * w, (rows - 1 - i / cols) * h, w, h, tex.GetPixels()); Object.Destroy(tex);
            }
            cam.targetTexture = old; RenderTexture.active = null; rt.Release();
            File.WriteAllBytes(ShotPath, sheet.EncodeToPNG());
        }

        static void Report(string mode, string text)
        {
            Directory.CreateDirectory(Logs);
            File.AppendAllText(LogPath, $"[{System.DateTime.Now:HH:mm:ss}] {mode}: {text}\n");
            Debug.Log($"[OpeningCutsceneTest] {mode}: {text}");
            SessionState.SetString(ModeKey, "");
            PlayerPrefs.DeleteKey(OpeningCutscene.SeenKey);
            EditorApplication.isPlaying = false;
        }
    }
}
#endif
