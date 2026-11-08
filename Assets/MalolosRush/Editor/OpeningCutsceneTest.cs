#if UNITY_EDITOR
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using System;
using System.Linq;
using Microsoft.Win32;
using Object = UnityEngine.Object;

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
                if (queue == "") { RestorePrefs(); return; }
                int comma = queue.IndexOf(',');
                string next = comma < 0 ? queue : queue.Substring(0, comma);
                SessionState.SetString(QueueKey, comma < 0 ? "" : queue.Substring(comma + 1));
                PlayerPrefs.DeleteKey(OpeningCutscene.SeenKey);
                SessionState.SetString(ModeKey, next); SessionState.SetInt(StageKey, 0);
                SessionState.SetBool("OCT_next",true);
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
        [MenuItem("Tools/Malolos Rush/Opening Cutscene/Test: Skip at 7.9s")] static void Skip12() => Begin("skip:7.9");
        [MenuItem("Tools/Malolos Rush/Opening Cutscene/Test: Replay Intro")] static void Replay() => Begin("replay");
        [MenuItem("Tools/Malolos Rush/Opening Cutscene/Test: Story Setting Off Bypasses Intro")] static void Second() => Begin("second");
        [MenuItem("Tools/Malolos Rush/Opening Cutscene/Reset intro-seen flag")] static void ResetSeen() { PlayerPrefs.DeleteKey(OpeningCutscene.SeenKey); Debug.Log("Opening intro will play on the next Play."); }

        public static void Begin(string mode)
        {
            BackupPrefs();
            PlayerPrefs.DeleteKey(OpeningCutscene.SeenKey);
            SessionState.SetString(ModeKey, mode); SessionState.SetInt(StageKey, 0);
            if (EditorApplication.isPlaying) EditorApplication.isPlaying = false;
            SessionState.SetBool("OCT_next",true);
        }

        static string coinsBefore = "";
        static double stageTime;
        static OpeningCutscene cut;

        static void Tick()
        {
            string mode = SessionState.GetString(ModeKey, "");
            if(!EditorApplication.isPlaying && !EditorApplication.isPlayingOrWillChangePlaymode && mode!="" && SessionState.GetBool("OCT_next",false))
            {SessionState.SetBool("OCT_next",false);EditorApplication.isPlaying=true;return;}
            if (mode == "" || !EditorApplication.isPlaying) return;
            int stage = SessionState.GetInt(StageKey, 0);
            double now = Time.realtimeSinceStartupAsDouble;
            switch (stage)
            {
                case 0:   // wait for the preload
                    if (!SceneLoader.IsReady) return;
                    coinsBefore = SkinShop.GetCoins().ToString();
                    OpeningCutscene.PlayOnMenuPlay = mode != "second";
                    stageTime = now;
                    if (mode == "second" || mode == "replay") OpeningCutscene.Seen = true;
                    if (mode == "replay") SceneLoader.ReplayIntro("GamePlay");
                    else { if (mode == "sheet" || mode == "probe") OpeningCutscene.DebugHold = 0f; SceneLoader.PlayFromMenu("GamePlay"); }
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
                    if (mode == "sheet") { if(RenderSheetStep(cut)) Report(mode, "sheet written: " + ShotPath); return; }
                    if (mode == "probe")
                    {
                        for (int k = 0; k < 3; k++) cut.EvaluateAt(2.0f);
                        var pc = Object.FindFirstObjectByType<PlayerController>();
                        var sb = new System.Text.StringBuilder("probe visible renderers near the start: equipped=" + SkinShop.GetEquippedId() + "\n");
                        foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                        {
                            if (!r.enabled || r.forceRenderingOff || !r.gameObject.activeInHierarchy) continue;
                            if (Vector3.Distance(r.bounds.center, pc.transform.position) > 8f) continue;
                            var root = r.transform.root.name; if (root.StartsWith("Intro_")) continue;
                            string path = r.name; for (var t = r.transform.parent; t != null && t != r.transform.root; t = t.parent) path = t.name + "/" + path;
                            sb.AppendLine("  " + root + " / " + path);
                        }
                        File.AppendAllText(LogPath, sb.ToString());
                        SessionState.SetString(ModeKey, ""); return;
                    }
                    if (mode.StartsWith("skip:"))
                    {
                        float at = float.Parse(mode.Substring(5), System.Globalization.CultureInfo.InvariantCulture);
                        if (cut != null && !cut.Done && cut.Clock >= at)
                        {
                            var button=GameObject.Find("IntroUI/Skip");
                            if(button==null)button=cut.GetComponentsInChildren<UnityEngine.UI.Button>().FirstOrDefault(b=>b.name=="Skip")?.gameObject;
                            if(button==null){Report(mode,"FAIL: Skip button missing");return;}
                            button.GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
                            cut.RequestSkip(); // duplicate requests must remain idempotent
                            SessionState.SetInt(StageKey, 3); stageTime = now;
                        }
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

        static readonly float[] SheetTimes={.6f,1.6f,2.1f,2.7f,3.4f,4.3f,5.0f,5.55f,5.7f,6.4f,7.2f,8f};
        static Texture2D sheet; static RenderTexture sheetRt; static RenderTexture oldRt;
        static int sheetIndex,waitFrame;
        static bool RenderSheetStep(OpeningCutscene c)
        {
            var cam=Object.FindFirstObjectByType<CameraFollow>().GetComponent<Camera>();
            const int w=360,h=640;
            if(sheet==null)
            {
                sheet=new Texture2D(w*4,h*3,TextureFormat.RGB24,false);sheetRt=new RenderTexture(w,h,24);
                oldRt=cam.targetTexture;cam.targetTexture=sheetRt;sheetIndex=0;
                OpeningCutscene.DebugHold=SheetTimes[0];waitFrame=Time.frameCount+3;return false;
            }
            // GPU skinning must see actual player-loop frames after every seek. Rendering twelve
            // poses inside one editor callback reuses stale skinning matrices and gives false QA.
            if(Time.frameCount<waitFrame)return false;
            cam.Render();RenderTexture.active=sheetRt;
            var tex=new Texture2D(w,h,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,w,h),0,0);tex.Apply();
            sheet.SetPixels(sheetIndex%4*w,(2-sheetIndex/4)*h,w,h,tex.GetPixels());
            File.WriteAllBytes(Path.Combine(Logs,"OpeningLobby_"+sheetIndex.ToString("D2")+".png"),tex.EncodeToPNG());Object.Destroy(tex);
            RenderTexture.active=null;sheetIndex++;
            if(sheetIndex<SheetTimes.Length)
            {OpeningCutscene.DebugHold=SheetTimes[sheetIndex];waitFrame=Time.frameCount+3;return false;}
            cam.targetTexture=oldRt;sheetRt.Release();Object.Destroy(sheetRt);
            File.WriteAllBytes(ShotPath,sheet.EncodeToPNG());Object.Destroy(sheet);sheet=null;
            ValidateContinuity(c,cam);return true;
        }
        static void ValidateContinuity(OpeningCutscene c,Camera cam)
        {
            c.EvaluateAt(OpeningCutscene.Duration);
            var pc=Object.FindFirstObjectByType<PlayerController>(); var follow=cam.GetComponent<CameraFollow>();
            Vector3 end=cam.transform.position; Quaternion rot=cam.transform.rotation;
            follow.ResetForNewRun();
            File.AppendAllText(LogPath,$"handoff: positionError={Vector3.Distance(end,cam.transform.position):F6} angleError={Quaternion.Angle(rot,cam.transform.rotation):F6} studentError={Vector3.Distance(GameObject.Find("Intro_Student").transform.position,pc.transform.position):F6}\n");
            foreach(float boundary in new[]{1.5f,3.4f,4.4f})
            {
                c.EvaluateAt(boundary-.0001f);Vector3 a=cam.transform.position;Quaternion ar=cam.transform.rotation;Vector3 actor=GameObject.Find("Intro_Guard").transform.position;
                c.EvaluateAt(boundary+.0001f);
                File.AppendAllText(LogPath,$"boundary {boundary}: cameraDelta={Vector3.Distance(a,cam.transform.position):F6} angleDelta={Quaternion.Angle(ar,cam.transform.rotation):F6} guardDelta={Vector3.Distance(actor,GameObject.Find("Intro_Guard").transform.position):F6}\n");
            }
            var stage=GameObject.Find("Intro_Stage");
            File.AppendAllText(LogPath,$"stage: renderers={stage.GetComponentsInChildren<Renderer>().Length} triangles={stage.GetComponentsInChildren<MeshFilter>().Sum(m=>m.sharedMesh.triangles.Length/3)} colliders={stage.GetComponentsInChildren<Collider>().Length}\n");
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

        [Serializable] class Pref { public string key,kind,text; public int integer; public float number; }
        [Serializable] class Prefs { public System.Collections.Generic.List<Pref> values=new(); }
        const string BackupPath="Library/OpeningValidation/prefs.json";
        static string[] PrefKeys()
        {
            using(var key=Registry.CurrentUser.OpenSubKey("Software\\Unity\\UnityEditor\\"+PlayerSettings.companyName+"\\"+PlayerSettings.productName))
                return key==null?Array.Empty<string>():key.GetValueNames().Select(n=>{int h=n.LastIndexOf("_h",StringComparison.Ordinal);return h<0?n:n.Substring(0,h);}).Where(PlayerPrefs.HasKey).Distinct().ToArray();
        }
        static void BackupPrefs()
        {
            if(File.Exists(BackupPath))return; Directory.CreateDirectory(Path.GetDirectoryName(BackupPath));PlayerPrefs.Save();var snapshot=new Prefs();
            foreach(var key in PrefKeys())
            {
                var p=new Pref {key=key};string text=PlayerPrefs.GetString(key,"__NOT_STRING__");float f=PlayerPrefs.GetFloat(key,float.NaN);
                if(text!="__NOT_STRING__"){p.kind="string";p.text=text;}else if(!float.IsNaN(f)){p.kind="float";p.number=f;}else{p.kind="int";p.integer=PlayerPrefs.GetInt(key);}snapshot.values.Add(p);
            }
            File.WriteAllText(BackupPath,JsonUtility.ToJson(snapshot));
        }
        public static void RestorePrefs()
        {
            if(!File.Exists(BackupPath))return;var snapshot=JsonUtility.FromJson<Prefs>(File.ReadAllText(BackupPath));
            foreach(var key in PrefKeys())if(!snapshot.values.Any(p=>p.key==key))PlayerPrefs.DeleteKey(key);
            foreach(var p in snapshot.values)if(p.kind=="string")PlayerPrefs.SetString(p.key,p.text);else if(p.kind=="float")PlayerPrefs.SetFloat(p.key,p.number);else PlayerPrefs.SetInt(p.key,p.integer);
            PlayerPrefs.Save();int mismatch=snapshot.values.Count(p=>p.kind=="string"?PlayerPrefs.GetString(p.key)!=p.text:p.kind=="float"?PlayerPrefs.GetFloat(p.key)!=p.number:PlayerPrefs.GetInt(p.key)!=p.integer);
            File.AppendAllText(LogPath,$"prefs restored={snapshot.values.Count} mismatches={mismatch}\n");File.Move(BackupPath,BackupPath+"."+DateTime.Now.ToString("yyyyMMddHHmmss")+".restored");
        }
    }
}
#endif
