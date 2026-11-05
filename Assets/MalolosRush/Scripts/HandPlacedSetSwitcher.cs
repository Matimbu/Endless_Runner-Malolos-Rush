using UnityEngine;

/// <summary>
/// 3 Nov 2026 (DON): hand-placed obstacle layouts for old-town streets the random spawner can't use (NoSpawn route strips).
/// Each child is one complete set. One set is shown per pass: a new one is picked at the start and every time the runner
/// enters rerollZone (Paseo, well before the old town and out of sight of it).
/// </summary>
public class HandPlacedSetSwitcher : MonoBehaviour
{
    [Tooltip("Zone index where the next set is picked (2 = Paseo del Congreso, before the old town)")]
    [SerializeField] private int rerollZone = 2;

    private void Start()
    {
        Pick();
        if (LandmarkZoneManager.Instance != null) LandmarkZoneManager.Instance.OnZoneChanged += OnZoneChanged;
    }

    private void OnDestroy()
    {
        if (LandmarkZoneManager.Instance != null) LandmarkZoneManager.Instance.OnZoneChanged -= OnZoneChanged;
    }

    private void OnZoneChanged(int zoneIndex, string zoneName)
    {
        if (zoneIndex == rerollZone) Pick();
    }

    /// <summary>Shows one random set and hides the others.</summary>
    public void Pick()
    {
        int n = transform.childCount;
        if (n == 0) return;
        int keep = Random.Range(0, n);
        for (int i = 0; i < n; i++) transform.GetChild(i).gameObject.SetActive(i == keep);
    }
}
