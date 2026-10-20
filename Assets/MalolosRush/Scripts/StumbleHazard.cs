using UnityEngine;

/// <summary>
/// A hazard you trip on instead of crashing into (the pothole). Running into it makes the player stumble:
/// a short slow-down while the guard rushes up right behind. A second stumble while the guard is still on
/// your heels gets you caught. The Motorcycle rides straight over it.
/// Needs a collider (trigger or solid) on this object or a child; keep the "Obstacle" tag so the spawner
/// and coin spacing still treat it as an obstacle.
/// </summary>
public class StumbleHazard : MonoBehaviour
{
    private bool used;

    private void OnEnable() => used = false;   // pooled: arm again every time it is reused

    /// <summary>True the first time it is hit since it was (re)spawned, so one pothole only trips you once.</summary>
    public bool TryUse()
    {
        if (used) return false;
        used = true;
        return true;
    }
}
