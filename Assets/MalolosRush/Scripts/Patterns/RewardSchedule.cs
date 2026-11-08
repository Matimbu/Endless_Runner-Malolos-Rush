using System;

/// <summary>
/// 7 Nov 2026 (DON's brief): when Heritage Keys and power-ups are due, in metres of TOTAL run distance. Pure C# so the offline
/// simulation tests the same code the game runs. RoadSpawner decides WHERE (a safe lane, a coin spot); this decides WHEN.
/// - Keys: the first between FirstKeyMin-Max, then every KeyGapMin-Max. A key that could not be placed stays pending; a placed key
///   that is missed is not replaced (the next one follows the normal spacing).
/// - Power-ups: one opportunity every PowerUpGapMin-Max, pending through corners, showcases, NoSpawn strips, unsafe rows and a Kalesa ride.
/// - Both due: the key goes first (the power-up waits up to KeyPriorityWindow metres). Never two rewards closer than Separation.
/// - Everything belongs to the current run: Reset() at every new run.
/// </summary>
public sealed class RewardSchedule
{
    public float FirstKeyMin = 240f, FirstKeyMax = 360f, KeyGapMin = 480f, KeyGapMax = 700f;
    public float PowerUpGapMin = 250f, PowerUpGapMax = 400f;
    public float KeyPriorityWindow = 150f, Separation = 20f;
    public bool KeysEnabled = true;

    public float NextKeyAt { get; private set; } = -1f;
    public float NextPowerUpAt { get; private set; } = -1f;
    public float LastKeyAt { get; private set; } = -99999f;
    public float LastPowerUpAt { get; private set; } = -99999f;
    public int KeysPlaced { get; private set; }
    public int PowerUpsPlaced { get; private set; }

    readonly Random rng;
    public RewardSchedule(int seed) { rng = new Random(seed); }

    float Range(float a, float b) => a + (float)rng.NextDouble() * Math.Max(0f, b - a);

    public void Reset()
    {
        NextKeyAt = Range(FirstKeyMin, FirstKeyMax);
        NextPowerUpAt = Range(PowerUpGapMin, PowerUpGapMax);
        LastKeyAt = LastPowerUpAt = -99999f;
        KeysPlaced = PowerUpsPlaced = 0;
    }

    void EnsureStarted() { if (NextKeyAt < 0f || NextPowerUpAt < 0f) Reset(); }

    /// <summary>May a key be placed at this run distance? (due, and not on top of a power-up)</summary>
    public bool KeyDue(float run)
    {
        EnsureStarted();
        return KeysEnabled && run >= NextKeyAt && Math.Abs(run - LastPowerUpAt) >= Separation;
    }

    public void KeyPlaced(float run)
    {
        LastKeyAt = run; KeysPlaced++;
        NextKeyAt = run + Range(KeyGapMin, KeyGapMax);   // a missed key is not replaced
    }

    /// <summary>May a power-up be placed at this run distance? False keeps it pending.</summary>
    public bool PowerUpDue(float run, bool rideActive)
    {
        EnsureStarted();
        if (run < NextPowerUpAt || rideActive) return false;
        if (KeysEnabled && run >= NextKeyAt && run < NextKeyAt + KeyPriorityWindow) return false;   // the key goes first
        if (Math.Abs(run - LastKeyAt) < Separation) return false;
        return true;
    }

    public void PowerUpPlaced(float run)
    {
        LastPowerUpAt = run; PowerUpsPlaced++;
        NextPowerUpAt = run + Range(PowerUpGapMin, PowerUpGapMax);   // a missed power-up is not replaced
    }

    /// <summary>A planned power-up was thrown away before it was ever built (corner, zone change): it is owed again from here.</summary>
    public void PowerUpLost(float run)
    {
        if (PowerUpsPlaced > 0) PowerUpsPlaced--;
        NextPowerUpAt = Math.Min(NextPowerUpAt, run);
    }
}
