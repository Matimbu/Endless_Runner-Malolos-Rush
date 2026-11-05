using UnityEngine;

/// <summary>Retired. Developer Mode no longer starts a special run: it plays exactly like normal mode (same coins, same saving)
/// and only adds the FPS overlay and unlock-all. Kept as an always-off switch so the old test-run branches stay dormant.</summary>
public static class TestRun
{
    public static bool Enabled => false;
    public static bool Active => false;
}
