// Temporary Editor-only measurement harness. Does not ship in the player.
using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Microsoft.Win32;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditorInternal;
using UnityEngine.Profiling;

[InitializeOnLoad]
public static class CodexPerformanceProbe
{
    const string Out = "C:/Users/DON/Blender Projects/ChatGPT/Performance_Fix_v01_codex_version/Checks/Pass02_NormalStart";
    const string Armed = "CodexPerformanceProbe.Armed";
    const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    [Serializable] public class Pref { public string key, kind, text; public int integer; public float number; }
    [Serializable] public class Backup { public List<Pref> prefs = new(); public string scene; public bool profiler; public bool profileEditor; public bool cpu; public bool driver; public string[] files; }
    static Backup backup;
    static string phase = "startup";
    static double began, phaseStart, nextInventory;
    static int stage, lastFrame = -1;
    static bool initialized, exiting;
    static PlayerController protectedPlayer;
    static readonly List<string> rows = new();
    static readonly List<string> spikes = new();
    static readonly List<string> inventories = new();
    static readonly Dictionary<string,List<double>> timings = new();
    static readonly Dictionary<string, List<double>> cpuTimes = new();
    static int errors;

    static CodexPerformanceProbe()
    {
        EditorApplication.playModeStateChanged += State;
        EditorApplication.update += Tick;
        SceneManager.sceneLoaded += ConfigureNormalStart;
    }

    static void ConfigureNormalStart(Scene scene, LoadSceneMode mode)
    {
        if (!Application.isPlaying || !SessionState.GetBool(Armed,false) || scene.name != "GamePlay") return;
        foreach(var root in scene.GetRootGameObjects()) {
            var zones=root.GetComponentInChildren<LandmarkZoneManager>(true);
            if(zones!=null)typeof(LandmarkZoneManager).GetField("debugStartAtZone",Private).SetValue(zones,-1);
        }
    }
    static string[] Keys()
    {
        string path = "Software\\Unity\\UnityEditor\\"+PlayerSettings.companyName+"\\"+PlayerSettings.productName;
        using(var k=Registry.CurrentUser.OpenSubKey(path))
            return k == null ? Array.Empty<string>() : k.GetValueNames().Select(n=> {
                int suffix=n.LastIndexOf("_h",StringComparison.Ordinal); return suffix<0?n:n.Substring(0,suffix);
            }).Where(PlayerPrefs.HasKey).Distinct().ToArray();
    }

    public static void Start()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode || SessionState.GetBool(Armed,false)) throw new Exception("Already running");
        for(int i=0;i<SceneManager.sceneCount;i++) if(SceneManager.GetSceneAt(i).isDirty) throw new Exception("Unsaved scene: abort");
        Directory.CreateDirectory(Out+"/SaveBackup");
        backup=new Backup {scene=SceneManager.GetActiveScene().path, profiler=Profiler.enabled, profileEditor=ProfilerDriver.profileEditor, cpu=ProfilerDriver.IsAreaEnabled(ProfilerArea.CPU),driver=ProfilerDriver.enabled};
        PlayerPrefs.Save();
        foreach(string key in Keys())
        {
            var p=new Pref {key=key};
            string s=PlayerPrefs.GetString(key,"__CODEX_NOT_STRING__");
            float f=PlayerPrefs.GetFloat(key,float.NaN);
            if(s!="__CODEX_NOT_STRING__") {p.kind="string"; p.text=s;}
            else if(!float.IsNaN(f)) {p.kind="float";p.number=f;}
            else {p.kind="int";p.integer=PlayerPrefs.GetInt(key);}
            backup.prefs.Add(p);
        }
        backup.files=Directory.Exists(Application.persistentDataPath)?Directory.GetFiles(Application.persistentDataPath):Array.Empty<string>();
        foreach(string file in backup.files) File.Copy(file,Out+"/SaveBackup/"+Path.GetFileName(file),false);
        File.WriteAllText(Out+"/save_backup.json",JsonUtility.ToJson(backup,true));
        // Existing debug toggles must not launch competing harnesses; restored after capture.
        foreach(string key in new[]{"MenuLoadTest","MenuLoadTestOld","GameToMenuTest","FlowTimingTest"}) PlayerPrefs.DeleteKey(key);
        SessionState.SetBool(Armed,true);
        EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity",OpenSceneMode.Single);
        ProfilerDriver.profileEditor=true;
        ProfilerDriver.SetAreaEnabled(ProfilerArea.CPU,true);
        ProfilerDriver.enabled=true;
        Profiler.enabled=true;
        EditorApplication.isPlaying=true;
    }

    static void State(PlayModeStateChange state)
    {
        if(!SessionState.GetBool(Armed,false)) return;
        if(state==PlayModeStateChange.EnteredPlayMode)
        {
            began=phaseStart=EditorApplication.timeSinceStartup;
            rows.Clear(); spikes.Clear(); inventories.Clear(); timings.Clear();cpuTimes.Clear();
            rows.Add("elapsed_s,phase,profiler_frame,cpu_frame_ms");
            phase="startup"; stage=0;initialized=true;lastFrame=-1;nextInventory=0;
            ProfilerDriver.SetAreaEnabled(ProfilerArea.CPU,true);
            ProfilerDriver.enabled=true;
            Application.logMessageReceived+=Log;
        }
        if(state==PlayModeStateChange.ExitingPlayMode) {exiting=true; Flush();}
        if(state==PlayModeStateChange.EnteredEditMode) EditorApplication.delayCall+=Restore;
    }

    static void Log(string message,string stack,LogType type)
    {
        if(type==LogType.Error||type==LogType.Exception||type==LogType.Assert) {errors++;spikes.Add("ERROR "+phase+" "+message+"\n"+stack);}
    }
    static void Phase(string value)
    {
        inventories.Add($"PHASE {EditorApplication.timeSinceStartup-began:F3}s {phase} -> {value}");
        phase=value;phaseStart=EditorApplication.timeSinceStartup;
    }
    static void Tick()
    {
        if(!SessionState.GetBool(Armed,false)||!EditorApplication.isPlaying||!initialized||exiting) return;
        try
        {
            double now=EditorApplication.timeSinceStartup;
            int end=ProfilerDriver.lastFrameIndex;
            for(int frame=Math.Max(lastFrame+1,end-8);frame<=end;frame++)
            {
                if(frame<0)continue;
                using(var view=ProfilerDriver.GetRawFrameDataView(frame,0))
                {
                    if(!view.valid)continue;
                    double ms=view.frameTimeMs;
                    if(!cpuTimes.ContainsKey(phase))cpuTimes[phase]=new List<double>();
                    cpuTimes[phase].Add(ms);
                    rows.Add($"{now-began:F4},{phase},{frame},{ms:F4}");
                    if(ms>80)
                    {
                        var expensive=new List<string>();
                        for(int s=0;s<view.sampleCount;s++) if(view.GetSampleTimeMs(s)>5)
                            expensive.Add(view.GetSampleName(s)+"="+view.GetSampleTimeMs(s).ToString("F2")+"ms");
                        spikes.Add($"{now-began:F3}s [{phase}] frame={frame} frameTime={ms:F2}ms\n"+string.Join("\n",expensive.Take(100)));
                    }
                }
            }
            lastFrame=end;
            var player=UnityEngine.Object.FindFirstObjectByType<PlayerController>();
            if(player!=null && stage < 7) {player.SetInvincible(true);protectedPlayer=player;}
            if(stage==5 && RoadSpawner.Instance!=null && !spawnBudgetFailed) {
                int fresh=(int)typeof(RoadSpawner).GetField("freshInstancesThisFrame",Private).GetValue(RoadSpawner.Instance);
                if(fresh>1){spawnBudgetFailed=true;Check(false,"new-instance spawn frame budget");}
            }
            if(now>=nextInventory) {Inventory(now);nextInventory=now+3;}
            double age=now-phaseStart;
            bool loading=GameObject.Find("LoadingScreen")!=null;
            string scene=SceneManager.GetActiveScene().name;
            if(now-began>235) {Phase("timeout");EditorApplication.isPlaying=false;return;}
            if(stage==0&&!loading&&age>5) {CheckPreparedMenu(); Phase("play_short_transition");stage=1;UnityEngine.Object.FindFirstObjectByType<MainMenuManager>().OnPlayButtonPressed();}
            else if(stage==1&&scene=="GamePlay"&&!loading) {CheckReset("first Play"); Phase("short_run");stage=2;}
            else if(stage==2&&age>12) {InjectRunState(); Inventory(now);Phase("menu_after_short");stage=3;GameManager.Instance.OnPauseMainMenuButtonPressed();}
            else if(stage==3&&scene=="MainMenu"&&!loading&&age>8) {Phase("play_long_transition");stage=4;UnityEngine.Object.FindFirstObjectByType<MainMenuManager>().OnPlayButtonPressed();}
            else if(stage==4&&scene=="GamePlay"&&!loading) {CheckReset("second Play"); CompleteSet(); Phase("long_run");stage=5;}
            else if(stage==5&&age>125) { Inventory(now); player.StopForCatch(); GameManager.Instance.EndGame((int)player.CurrentDistance); Phase("game_over_quiz"); stage=7; }
            else if(stage==7) {
                var gm=GameManager.Instance;
                if(age>2&&(bool)typeof(GameManager).GetField("offeringRevive",Private).GetValue(gm)) typeof(GameManager).GetMethod("DeclineRevive",Private).Invoke(gm,null);
                var quiz=gm.ActiveQuiz;
                if(quiz!=null&&!quiz.IsTeaching) { if(!quiz.IsAnswered)quiz.TryAnswer(quiz.Question.correctChoice); else quiz.ContinueAfterAnswer(); }
                if(gm.HasFinalizedScore) { Check(gm.LastQuizBonus>=500,"quiz reward finalized");Check(!spawnBudgetFailed,"new-instance spawn frame budget");Check(player.CurrentDistance>1000,"normal-start session advanced over 1000m"); Phase("retry_transition");stage=8;gm.OnRetryButtonPressed(); }
            }
            else if(stage==8&&!loading) {CheckReset("Retry");Phase("retry_run");stage=9;}
            else if(stage==9&&age>5) {Phase("menu_after_long");stage=6;GameManager.Instance.OnPauseMainMenuButtonPressed();}
            else if(stage==6&&scene=="MainMenu"&&!loading&&age>8) {Phase("completed");Inventory(now);EditorApplication.isPlaying=false;}
        }
        catch(Exception e) {spikes.Add("PROBE_ERROR "+e);Phase("probe_error");EditorApplication.isPlaying=false;}
    }
    static int cityId, playerId; static float startDistance; static bool spawnBudgetFailed;
    static readonly List<string> validations=new();
    static void Check(bool pass,string text) { validations.Add((pass?"PASS ":"FAIL ")+text); File.WriteAllLines(Out+"/validation.txt",validations); }
    static GameObject City() { var scene=SceneManager.GetSceneByName("GamePlay"); return scene.GetRootGameObjects().First(g=>g.name=="_Environment"); }
    static void CheckPreparedMenu() {
        Check(SceneLoader.IsReady,"ready only after complete preparation");
        Check(SceneManager.sceneCount==2,"menu and city both retained");
        Check(!GameManager.Instance.HasRunStarted,"preparation did not start a run");
        Check(UnityEngine.Object.FindFirstObjectByType<PlayerController>()==null,"prepared player inactive behind menu");
        var b=JsonUtility.FromJson<Backup>(File.ReadAllText(Out+"/save_backup.json"));
        var pref=b.prefs.FirstOrDefault(p=>p.key==RunLedger.SaveKey);
        Check(pref==null?!PlayerPrefs.HasKey(RunLedger.SaveKey):PlayerPrefs.GetString(RunLedger.SaveKey)==pref.text,"preparation preserved saved ledger");
    }
    static void CheckReset(string label) {
        var pc=UnityEngine.Object.FindFirstObjectByType<PlayerController>(); var gm=GameManager.Instance;var power=PowerUpManager.Instance;
        if(cityId==0) {cityId=City().GetInstanceID();playerId=pc.GetInstanceID();startDistance=pc.CurrentDistance;}
        Check(City().GetInstanceID()==cityId,label+" retains exact city instance");
        Check(pc.GetInstanceID()==playerId,label+" retains exact player instance");
        Check(Mathf.Abs(pc.CurrentDistance-startDistance)<8,label+" restores configured start distance");
        Check(!pc.IsGameOver&&pc.CurrentLaneIndex==1,label+" resets player/lane");
        Check(gm.CoinsThisRun==0&&!gm.HasFinalizedScore&&!gm.IsGameOver&&!gm.IsPaused,label+" resets score, game over and pause");
        Check(!power.HasShield&&!power.IsMotorcycleActive&&!power.IsCobraActive&&!SingkabanParade.IsActive,label+" resets shield, ride and effects");
        Check(gm.ActiveQuiz==null,label+" removes quiz card");
        Check(UnityEngine.Object.FindObjectsByType<RelicRunProgress>(FindObjectsSortMode.None).Where(p=>p.gameObject.scene==pc.gameObject.scene).All(p=>p.CollectedCount==0&&!p.QuizResolved&&!p.TokenRewarded),label+" resets all per-run relic flags");
        Check(Camera.allCamerasCount==1,label+" one active game camera");
        Check(UnityEngine.Object.FindObjectsByType<UnityEngine.EventSystems.EventSystem>(FindObjectsSortMode.None).Length==1,label+" one active EventSystem");
    }
    static void InjectRunState() {
        GameManager.Instance.AddCoins(7);
        PowerUpManager.Instance.ActivatePowerUp(PowerUpType.CrowdEvasion);
        PowerUpManager.Instance.ActivatePowerUp(PowerUpType.Motorcycle);
        PowerUpManager.Instance.ActivatePowerUp(PowerUpType.Ambulance);
        var pc=UnityEngine.Object.FindFirstObjectByType<PlayerController>();pc.ForceLane(0);
        var progress=UnityEngine.Object.FindFirstObjectByType<RelicRunProgress>();if(progress!=null)progress.TryCollect(progress.Definition,0);
    }
    static void CompleteSet() {
        var progress=UnityEngine.Object.FindObjectsByType<RelicRunProgress>(FindObjectsSortMode.None).First(p=>p.Definition!=null&&p.Definition.IsConfigured);
        for(int i=0;i<3;i++) {progress.TryCollect(progress.Definition,i);progress.RecordFactPresented(i);}
    }
    static void Inventory(double now)
    {
        var spawner=RoadSpawner.Instance;
        string detail="";
        if(spawner!=null)
        {
            var a=(IList)typeof(RoadSpawner).GetField("activeObjects",Private).GetValue(spawner);
            var pools=(IDictionary)typeof(RoadSpawner).GetField("pools",Private).GetValue(spawner);
            int pooled=0, active=0, inactive=0, nulls=0;
            foreach(GameObject go in a) {if(go==null)nulls++;else if(go.activeInHierarchy)active++;else inactive++;}
            var counts=new List<string>();
            foreach(DictionaryEntry p in pools) {int n=(int)p.Value.GetType().GetProperty("Count").GetValue(p.Value);pooled+=n;counts.Add(((GameObject)p.Key).name+":"+n);}
            detail=$" list={a.Count} active={active} inactiveInList={inactive} nulls={nulls} poolTypes={pools.Count} pooled={pooled} queues="+string.Join(";",counts);
        }
        var player=UnityEngine.Object.FindFirstObjectByType<PlayerController>();
        inventories.Add($"{now-began:F3}s [{phase}] distance={(player!=null?player.CurrentDistance:0):F1} scene={SceneManager.GetActiveScene().name} objects={UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None).Length} allocatedMB={Profiler.GetTotalAllocatedMemoryLong()/1048576.0:F1} monoMB={Profiler.GetMonoUsedSizeLong()/1048576.0:F1}"+detail);
        Flush();
    }
    static void Flush()
    {
        File.WriteAllLines(Out+"/frames.csv",rows);
        File.WriteAllLines(Out+"/spikes.txt",spikes);
        File.WriteAllLines(Out+"/inventory.txt",inventories);
        var summary=new List<string>{"Editor CPU frame timings; profiler enabled, deep profile off. Invincible test runner. Capture overhead includes 3-second inventories; no screenshots/MCP calls inside the capture window. Errors="+errors};
        foreach(var pair in cpuTimes) {var t=pair.Value.OrderBy(x=>x).ToArray();if(t.Length==0)continue;summary.Add($"{pair.Key}: frames={t.Length} p50={t[(int)((t.Length-1)*.5)]:F2} p95={t[(int)((t.Length-1)*.95)]:F2} p99={t[(int)((t.Length-1)*.99)]:F2} max={t.Last():F2} ms over100={t.Count(v=>v>100)}");}
        File.WriteAllLines(Out+"/summary.txt",summary);
    }
    public static void Restore()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode||!SessionState.GetBool(Armed,false))return;
        backup=JsonUtility.FromJson<Backup>(File.ReadAllText(Out+"/save_backup.json"));
        ProfilerDriver.enabled=backup.driver;ProfilerDriver.SetAreaEnabled(ProfilerArea.CPU,backup.cpu);
        Profiler.enabled=backup.profiler;ProfilerDriver.profileEditor=backup.profileEditor;
        foreach(string key in Keys()) if(!backup.prefs.Any(p=>p.key==key))PlayerPrefs.DeleteKey(key);
        foreach(var p in backup.prefs) {if(p.kind=="string")PlayerPrefs.SetString(p.key,p.text);else if(p.kind=="float")PlayerPrefs.SetFloat(p.key,p.number);else PlayerPrefs.SetInt(p.key,p.integer);}
        PlayerPrefs.Save();
        int mismatch=0;
        foreach(var p in backup.prefs) {if(p.kind=="string"&&PlayerPrefs.GetString(p.key)!=p.text)mismatch++;else if(p.kind=="float"&&PlayerPrefs.GetFloat(p.key)!=p.number)mismatch++;else if(p.kind=="int"&&PlayerPrefs.GetInt(p.key)!=p.integer)mismatch++;}
        foreach(string file in backup.files)File.Copy(Out+"/SaveBackup/"+Path.GetFileName(file),file,true);
        if(!string.IsNullOrEmpty(backup.scene))EditorSceneManager.OpenScene(backup.scene,OpenSceneMode.Single);
        File.WriteAllText(Out+"/restoration.txt",$"Prefs restored={backup.prefs.Count}, mismatches={mismatch}; original save files restored={backup.files.Length}; scene={backup.scene}; profiler restored={backup.profiler}; phase={phase}; errors={errors}");
        SessionState.SetBool(Armed,false);initialized=false;exiting=false;
        Debug.Log("CODEX_PERFORMANCE_PROBE_RESTORED prefs="+backup.prefs.Count+" mismatches="+mismatch);
    }
}
