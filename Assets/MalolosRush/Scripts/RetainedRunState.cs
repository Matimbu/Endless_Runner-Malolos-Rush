using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Explicit run lifecycle for the retained authored scene. Never copies scenery or saved progress.</summary>
public sealed class RetainedRunState
{
    readonly Scene scene;
    readonly GameManager manager;
    readonly PlayerController player;
    readonly Vector3 spawn;
    readonly Quaternion rotation;
    readonly List<Home> homes = new();
    struct Home
    {
        public GameObject item; public Vector3 position; public Quaternion rotation; public bool active;
    }
    public RetainedRunState(Scene scene, GameManager manager)
    {
        this.scene = scene; this.manager = manager;
        player = Find<PlayerController>();
        if (player != null) { spawn = player.transform.position; rotation = player.transform.rotation; }
        // These are mutable authored items. Buildings, road meshes and their placement data stay untouched.
        var seen = new HashSet<GameObject>();
        foreach (var root in scene.GetRootGameObjects())
            foreach (var behaviour in root.GetComponentsInChildren<MonoBehaviour>(true))
                if (behaviour is VehicleMover || behaviour is HandPlacedItem || behaviour is CoinCollectible
                    || behaviour is RelicPickup || behaviour is PathTurnTrigger || behaviour is ZoneTransitionTrigger
                    || behaviour is LandmarkShowcaseTrigger || behaviour is StumbleHazard)
                    if (seen.Add(behaviour.gameObject)) homes.Add(new Home { item = behaviour.gameObject,
                        position = behaviour.transform.position, rotation = behaviour.transform.rotation,
                        active = behaviour.gameObject.activeSelf });
    }
    public T Find<T>() where T : Component
    {
        foreach (var root in scene.GetRootGameObjects())
        { var found = root.GetComponentInChildren<T>(true); if (found != null) return found; }
        return null;
    }
    public List<T> All<T>() where T : Component
    {
        var list = new List<T>();
        foreach (var root in scene.GetRootGameObjects()) list.AddRange(root.GetComponentsInChildren<T>(true));
        return list;
    }
    public IEnumerator Reset()
    {
        Find<PowerUpManager>()?.ClearActivePowerUps();
        Find<LandmarkShowcaseManager>()?.ResetForNewRun();
        manager.ResetForNewRun();
        HandPlacedRespawner.ResetPending();
        foreach (var ui in All<RelicToastUI>()) ui.ResetForNewRun();
        foreach (var run in All<RelicRunProgress>()) run.ResetForNewRun();
        foreach (var particle in All<ParticleSystem>()) if (!particle.main.loop) particle.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        int count = 0;
        foreach (var home in homes)
        {
            if (home.item == null) continue;
            home.item.SetActive(false);
            home.item.transform.SetPositionAndRotation(home.position, home.rotation);
            home.item.GetComponent<VehicleMover>()?.ResetForNewRun();
            home.item.GetComponent<RelicPickup>()?.ResetForNewRun();
            home.item.SetActive(home.active);
            if (++count % 32 == 0) yield return null;
        }
        player?.ResetForNewRun(spawn, rotation);
        Find<StumbleGuardCameo>()?.ResetForNewRun();
        Find<GuardController>()?.ResetForNewRun();
        Find<LandmarkZoneManager>()?.ResetForNewRun();
        Find<RoadSpawner>()?.ResetForNewRun();
        Find<CameraFollow>()?.ResetForNewRun();
        Find<TransitionEffectManager>()?.ResetForNewRun();
        foreach (var hud in All<RelicSetHUD>()) hud.ResetForNewRun();
        foreach (var toast in All<RelicToastUI>()) toast.ResetForNewRun();
        Physics.SyncTransforms();
    }
    public void Begin()
    {
        manager.BeginPreparedRun();
        Find<LandmarkZoneManager>()?.BeginRunLedger();
        Find<PlayerSkinController>()?.RefreshEquippedSkin();
        Find<CameraFollow>()?.ResetForNewRun();
        foreach (var hud in All<RelicSetHUD>()) hud.BeginPreparedRun();
    }
}
