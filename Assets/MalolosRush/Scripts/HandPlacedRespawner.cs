using System.Collections.Generic;
using UnityEngine;

/// <summary>Always-active helper that brings consumed HandPlacedItems back (a disabled object can't time itself).</summary>
public class HandPlacedRespawner : MonoBehaviour
{
    private static HandPlacedRespawner instance;
    private readonly List<(HandPlacedItem item, float at)> pending = new List<(HandPlacedItem, float)>();

    public static void Schedule(HandPlacedItem item, float at)
    {
        if (instance == null)
            instance = new GameObject("HandPlacedRespawner").AddComponent<HandPlacedRespawner>();
        instance.pending.Add((item, at));
    }

    private void Update()
    {
        for (int i = pending.Count - 1; i >= 0; i--)
        {
            if (Time.time < pending[i].at) continue;
            if (pending[i].item != null) pending[i].item.Restore();
            pending.RemoveAt(i);
        }
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    public static void ResetPending() { if (instance != null) instance.pending.Clear(); }

}
