using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 10 Nov 2026 (tester report #15: "a death animation plays, but not for every obstacle"). Play-mode check, GamePlay scene:
/// every obstacle/vehicle prefab in every ZoneProfile is spawned in front of the runner (through RoadSpawner.SpawnItem, so it
/// is placed exactly like a real spawn) while running, jumping and sliding. For each case it records what happened (crash,
/// stumble, side bump, cleared) and whether the Caught fall is really showing 0.35 s after the crash.
/// Saves are not touched: GameManager is marked game-over for the whole test so EndGame returns at once (no revive card,
/// no Game Over, no coins); the runner is revived by PlayerController.Revive between cases.
/// Start: Malolos Rush > Tests > Crash Animation Check (in Play). Results: Logs/crash_animation_check.txt
/// </summary>
public static class CrashAnimationCheck
{
    const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    public static string Status = "idle";
    static readonly List<string> lines = new();
    static List<(RoadSpawner.SpawnableItem item, string name)> items;
    static int index, mode, phase;
    static double phaseStart;
    static GameObject testObject;
    static bool crashSeen; static double crashAt; static float hipsAtCrash;
    static string outcome;
    static readonly string[] Modes = { "run", "jump", "slide" };
    static PlayerController pc; static RoadSpawner rs; static GameManager gm;

    [MenuItem("Malolos Rush/Tests/Crash Animation Check")]
    public static void Start()
    {
        if (!EditorApplication.isPlaying) { Debug.LogWarning("CrashAnimationCheck: enter Play in GamePlay first."); return; }
        pc = Object.FindFirstObjectByType<PlayerController>();
        rs = RoadSpawner.Instance;
        gm = GameManager.Instance;
        if (pc == null || rs == null || gm == null) { Status = "missing player/spawner/manager"; return; }
        items = new List<(RoadSpawner.SpawnableItem, string)>();
        var seen = new HashSet<GameObject>();
        foreach (var guid in AssetDatabase.FindAssets("t:ZoneProfile"))
        {
            var zp = AssetDatabase.LoadAssetAtPath<ZoneProfile>(AssetDatabase.GUIDToAssetPath(guid));
            foreach (var list in new[] { zp.centerLaneObstacles, zp.incomingLaneVehicles, zp.sameDirectionVehicles })
                foreach (var it in list)
                    if (it != null && it.prefab != null && seen.Add(it.prefab)) items.Add((it, it.prefab.name));
        }
        lines.Clear();
        lines.Add("Crash animation check " + System.DateTime.Now + "  skin: " + (pc.GetComponentInChildren<Animator>() != null ? pc.GetComponentInChildren<Animator>().runtimeAnimatorController.name : "?") + "  items: " + items.Count);
        typeof(GameManager).GetField("isGameOver", Any).SetValue(gm, true);   // EndGame returns at once: no revive card, no save
        typeof(GameManager).GetField("offeringRevive", Any).SetValue(gm, false);   // a crash before the test started: drop its revive offer
        gm.StopAllCoroutines();
        Time.timeScale = 1f;
        foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            if (c.name.Contains("Revive")) c.gameObject.SetActive(false);
        index = 0; mode = 0; phase = 0;
        EditorApplication.update -= Tick; EditorApplication.update += Tick;
        Status = "running";
    }

    static float Hips()
    {
        var a = pc.GetComponentInChildren<Animator>();
        var h = a != null && a.isHuman ? a.GetBoneTransform(HumanBodyBones.Hips) : null;
        return h != null ? h.position.y - pc.transform.position.y : float.NaN;
    }

    static void Clear()
    {
        rs.ClearAroundPlayer(400f);
        var planned = typeof(RoadSpawner).GetField("plannedSpawns", Any).GetValue(rs);
        planned.GetType().GetMethod("Clear").Invoke(planned, null);
        foreach (var name in new[] { "plannedCoins", "patternCoins" })
        {
            var f = typeof(RoadSpawner).GetField(name, Any); var v = f?.GetValue(rs);
            v?.GetType().GetMethod("Clear")?.Invoke(v, null);
        }
    }

    static void HoldSpawner() => typeof(RoadSpawner).GetField("nextSpawnDistance", Any).SetValue(rs, pc.SegmentDistance + 100000f);

    static void Tick()
    {
        if (!EditorApplication.isPlaying) { Finish("Play stopped"); return; }
        if (pc == null || rs == null) { Finish("lost references"); return; }
        HoldSpawner();
        double now = EditorApplication.timeSinceStartup;
        if (index >= items.Count) { Finish("done"); return; }
        var (item, name) = items[index];
        switch (phase)
        {
            case 0: // reset: revive, clear road, choose lane
                if (pc.IsGameOver) pc.Revive(.6f);
                if (testObject != null && testObject.activeInHierarchy) { rs.CollectObject(testObject); }
                testObject = null;
                Clear();
                phase = 1; phaseStart = now;
                break;
            case 1: // wait out the revive grace on a clear road
                Clear();
                if (now - phaseStart < .7) break;
                int lane = item.allowedLane == RoadSpawner.LaneType.Incoming ? 0 : item.allowedLane == RoadSpawner.LaneType.SameDirection ? 2 : 1;
                pc.ForceLane(lane);
                phase = 2; phaseStart = now;
                break;
            case 2: // settle into the lane, then spawn the obstacle ahead in it
                if (now - phaseStart < .3) break;
                Clear();
                var laneType = pc.CurrentLaneIndex == 0 ? RoadSpawner.LaneType.Incoming : pc.CurrentLaneIndex == 2 ? RoadSpawner.LaneType.SameDirection : RoadSpawner.LaneType.Center;
                var active = (List<GameObject>)typeof(RoadSpawner).GetField("activeObjects", Any).GetValue(rs);
                int before = active.Count;
                float ahead = item.category == RoadSpawner.SpawnCategory.Vehicle && laneType == RoadSpawner.LaneType.Incoming ? 40f : 22f;
                typeof(RoadSpawner).GetMethod("SpawnItem", Any).Invoke(rs, new object[] { item, laneType, pc.SegmentDistance + ahead, true });
                testObject = active.Count > before ? active[active.Count - 1] : null;
                if (testObject == null) { lines.Add($"{name,-34} {Modes[mode],-5} NOT SPAWNED"); Next(); break; }
                crashSeen = false; outcome = "cleared (no hit)";
                phase = 3; phaseStart = now;
                break;
            case 3: // run at it; act when it is close
                if (testObject == null || !testObject.activeInHierarchy)
                {
                    if (!pc.IsGameOver) { outcome = "obstacle vanished (absorbed/smashed?)"; Record(); break; }
                }
                Vector3 off = testObject != null ? testObject.transform.position - pc.transform.position : Vector3.zero;
                float d = Vector3.Dot(off, pc.ForwardDirection);
                var col = testObject != null ? testObject.GetComponentInChildren<Collider>() : null;
                float near = col != null ? Vector3.Dot(col.bounds.ClosestPoint(pc.transform.position + Vector3.up) - pc.transform.position, pc.ForwardDirection) : d;
                if (mode == 1 && near < 3.2f && near > 0f) typeof(PlayerController).GetMethod("Jump", Any).Invoke(pc, null);
                if (mode == 2 && near < 4.5f && near > 0f) typeof(PlayerController).GetMethod("Slide", Any).Invoke(pc, null);
                if (pc.IsGameOver && !crashSeen) { crashSeen = true; crashAt = now; hipsAtCrash = Hips(); }
                if (crashSeen && now - crashAt >= .35) { Record(); break; }
                if (!crashSeen && (d < -12f || now - phaseStart > 4.0))
                {
                    float stumble = (float)typeof(PlayerController).GetField("stumbleTimer", Any).GetValue(pc);
                    if (stumble > 0f) outcome = "stumble/bump (no crash by design)";
                    Record();
                }
                break;
        }
    }

    static void Record()
    {
        var (item, name) = items[index];
        string anim = "";
        if (crashSeen)
        {
            var a = pc.GetComponentInChildren<Animator>();
            bool caught = a != null && (a.GetCurrentAnimatorStateInfo(0).IsName("Caught") || a.GetNextAnimatorStateInfo(0).IsName("Caught"));
            float lane = a != null && a.layerCount > 1 ? a.GetLayerWeight(1) : 0f;
            string laneState = a != null && a.layerCount > 1 ? (a.GetCurrentAnimatorStateInfo(1).IsName("None") ? "none" : "STRAFE") : "-";
            outcome = "CRASH";
            anim = $"caught={(caught ? "yes" : "NO")} hips {hipsAtCrash:0.00}->{Hips():0.00} laneLayer={laneState}/{lane:0.0} animEnabled={(a != null && a.enabled)}";
        }
        lines.Add($"{name,-34} {Modes[mode],-5} {item.category,-8} {item.allowedLane,-13} {outcome,-36} {anim}");
        Directory.CreateDirectory("Logs"); File.WriteAllLines("Logs/crash_animation_check.txt", lines);
        Next();
    }

    static void Next()
    {
        mode++;
        if (mode >= Modes.Length) { mode = 0; index++; }
        phase = 0;
        Status = $"running {index}/{items.Count}";
    }

    static void Finish(string why)
    {
        EditorApplication.update -= Tick;
        if (gm != null) typeof(GameManager).GetField("isGameOver", Any).SetValue(gm, false);
        if (pc != null && pc.IsGameOver && EditorApplication.isPlaying) pc.Revive(1f);
        lines.Add("finished: " + why);
        Directory.CreateDirectory("Logs");
        File.WriteAllLines("Logs/crash_animation_check.txt", lines);
        Status = "finished: " + why;
        Debug.Log("CrashAnimationCheck " + Status + " -> Logs/crash_animation_check.txt");
    }
}
