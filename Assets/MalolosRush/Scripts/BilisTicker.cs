using UnityEngine;

/// <summary>Ends the Bilis boost on time (the speed is recalculated) and clears it when a new run starts.</summary>
public sealed class BilisTicker : MonoBehaviour
{
    static BilisTicker inst;
    PlayerController player; bool was; float lastDistance;

    public static void Ensure()
    {
        if (inst != null) return;
        inst = new GameObject("BilisTicker").AddComponent<BilisTicker>();
    }

    void OnDestroy() { if (inst == this) inst = null; }

    void Update()
    {
        if (player == null) player = FindFirstObjectByType<PlayerController>();
        if (player != null)
        {
            if (player.CurrentDistance + 5f < lastDistance) Bilis.Clear();   // a new run
            lastDistance = player.CurrentDistance;
        }
        bool a = Bilis.Active;
        if (was && !a) { PowerUpManager.Instance?.RefreshSpeed(); RunFx.Say("TAPOS ANG BILIS", new Color(.85f, .9f, 1f)); }
        was = a;
    }
}
