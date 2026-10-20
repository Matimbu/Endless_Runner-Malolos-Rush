using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Marks a coin, obstacle or parked vehicle that was placed by hand in the level (not spawned by RoadSpawner),
/// e.g. the fixed obstacle run on the flyover stretch.
///
/// When the player collects it (coin) or smashes it with the motorcycle (obstacle), RoadSpawner.CollectObject
/// hands it here instead of destroying it: it is switched off and comes back, at its original spot, after
/// respawnDelay seconds - so the next lap of the loop finds the stretch dressed exactly the same again.
/// Re-enabling also re-runs each component's OnEnable, which resets coins and potholes.
/// </summary>
public class HandPlacedItem : MonoBehaviour
{
    [Tooltip("Seconds before a collected/smashed item reappears. Keep it longer than it takes to leave the stretch.")]
    [SerializeField] private float respawnDelay = 30f;

    private Vector3 homePosition;
    private Quaternion homeRotation;
    private bool homeSaved;

    private void Awake() => SaveHome();

    private void SaveHome()
    {
        if (homeSaved) return;
        homePosition = transform.position;
        homeRotation = transform.rotation;
        homeSaved = true;
    }

    /// <summary>Called by RoadSpawner.CollectObject in place of pooling/destroying.</summary>
    public void Consume()
    {
        SaveHome();
        gameObject.SetActive(false);
        HandPlacedRespawner.Schedule(this, Time.time + respawnDelay);
    }

    internal void Restore()
    {
        transform.SetPositionAndRotation(homePosition, homeRotation);   // a magnet-pulled coin goes home
        gameObject.SetActive(true);
    }
}
