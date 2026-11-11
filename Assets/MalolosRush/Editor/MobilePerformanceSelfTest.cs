#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using LaneType = RoadSpawner.LaneType;

/// <summary>Safety regressions for mobile visibility/spawning. No Play session or player-save changes.</summary>
public static class MobilePerformanceSelfTest
{
    const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    static readonly List<string> checks = new List<string>();
    static void Check(bool ok, string message)
    {
        checks.Add((ok ? "PASS " : "FAIL ") + message);
        if (!ok) throw new Exception(message);
    }

    [MenuItem("Tools/Malolos Rush/Tests/Mobile performance safety")]
    public static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new Exception("Run in Edit mode.");
        checks.Clear();
        GameObject holder = new GameObject("Mobile safety test (temporary)");
        holder.SetActive(false);
        try
        {
            var player = holder.AddComponent<PlayerController>();
            var spawner = holder.AddComponent<RoadSpawner>();
            typeof(RoadSpawner).GetField("playerController", Private).SetValue(spawner, player);
            var speed = typeof(PlayerController).GetField("currentForwardSpeed", Private);
            var ahead = typeof(RoadSpawner).GetProperty("SpawnAhead", Private);
            var late = typeof(RoadSpawner).GetMethod("IsLateHazard", Private);
            var obstacle = new RoadSpawner.SpawnableItem { category = RoadSpawner.SpawnCategory.Obstacle };
            var incoming = new RoadSpawner.SpawnableItem { category = RoadSpawner.SpawnCategory.Vehicle, baseSpeed = 12f };
            var pickup = new RoadSpawner.SpawnableItem { category = RoadSpawner.SpawnCategory.PowerUp };
            foreach (float pace in new[] { 19f, 30f, 41f })
            {
                speed.SetValue(player, pace);
                float horizon = (float)ahead.GetValue(spawner);
                Check(horizon >= pace * 4f, "look-ahead >= 4 seconds at " + pace + "m/s (" + horizon + "m)");
                bool TooLate(RoadSpawner.SpawnableItem item, LaneType lane, float distance) =>
                    (bool)late.Invoke(spawner, new object[] { item, lane, player.SegmentDistance + distance });
                Check(TooLate(obstacle, LaneType.Center, 10f), "reject close obstacle at " + pace);
                Check(TooLate(incoming, LaneType.Incoming, pace * 2.5f + 10f), "account for oncoming closing speed at " + pace);
                Check(!TooLate(obstacle, LaneType.Center, horizon), "allow distant obstacle at " + pace);
                Check(!TooLate(incoming, LaneType.Incoming, horizon), "allow distant traffic at " + pace);
                Check(!TooLate(pickup, LaneType.Center, 1f), "preserve pickups at " + pace);
            }

            var visual = GameObject.CreatePrimitive(PrimitiveType.Cube);
            visual.transform.SetParent(holder.transform, false);
            var renderer = visual.GetComponent<Renderer>();
            foreach (var rotation in new[] { Quaternion.identity, Quaternion.Euler(90f, 31f, 0f) })
            {
                visual.transform.rotation = rotation;
                visual.transform.localScale = new Vector3(.3f, 2f, 4f);
                Bounds source = new Bounds(Vector3.zero, Vector3.one);
                Bounds bent = WorldBendRigid.BendBounds(renderer, source);
                for (int corner = 0; corner < 8; corner++)
                {
                    Vector3 point = new Vector3((corner & 1) == 0 ? -.5f : .5f, (corner & 2) == 0 ? -.5f : .5f, (corner & 4) == 0 ? -.5f : .5f);
                    Vector3 world = visual.transform.TransformPoint(point);
                    for (int step = 0; step <= 8; step++)
                    {
                        Vector3 displaced = visual.transform.InverseTransformPoint(world + Vector3.down * (step * 10f));
                        Check(bent.SqrDistance(displaced) < .0001f, "bounds contain bent corner " + corner + " step " + step + " rotation " + rotation.eulerAngles);
                    }
                }
            }

            var group = visual.AddComponent<LODGroup>();
            group.SetLODs(new[] { new LOD(.55f, new[] { renderer }), new LOD(.02f, new[] { renderer }) });
            var pooled = visual.AddComponent<PooledObject>();
            typeof(PooledObject).GetMethod("OnEnable", Private).Invoke(pooled, null);
            var lods = group.GetLODs();
            Check(lods[1].screenRelativeTransitionHeight <= .001f, "pooled low-detail mesh stays visible far ahead");
            Check(Mathf.Approximately(lods[0].screenRelativeTransitionHeight, .55f), "near-detail transition preserved");
            Check(lods[1].renderers[0] == renderer, "low-detail renderer preserved");
            var pipeline = AssetDatabase.LoadAssetAtPath<UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset>("Assets/Settings/Mobile_RPAsset.asset");
            Check(pipeline.additionalLightsRenderingMode == UnityEngine.Rendering.Universal.LightRenderingMode.PerVertex, "mobile additional lights use vertex lighting");
            Check(!pipeline.reflectionProbeBlending && !pipeline.reflectionProbeBoxProjection, "mobile reflection overhead disabled");
            Check(!pipeline.supportsHDR && !pipeline.supportsCameraDepthTexture && !pipeline.supportsCameraOpaqueTexture, "mobile pipeline stays lean");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(holder);
            Directory.CreateDirectory("Logs/MobilePerformance");
            File.WriteAllLines("Logs/MobilePerformance/safety-checks.txt", checks);
        }
        Debug.Log("Mobile performance safety: " + checks.Count + " checks passed. No phone FPS claim; validate on hardware.");
    }
}
#endif
