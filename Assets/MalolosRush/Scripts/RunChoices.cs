using UnityEngine;

/// <summary>
/// 21 Nov 2026 (DON: "add more decision making features"; he picked Sorpresa box vs sure coins + Bilis or Ingat gates).
///  - SorpresaBox: a spinning gift box in one lane, a sure coin line in another (RoadSpawner.SorpresaStep). Opening it rolls:
///    35% SWERTE! +20 coins, 10% JACKPOT! +50, 25% a random power-up, 30% a funny "WALA!" (+1 coin so it never feels like a punishment).
///  - ChoiceGate: arches over the two side lanes (RoadSpawner.ChoiceGateStep). BILIS = Bilis.Seconds of x1.3 speed and double coins,
///    INGAT = a Salakot shield. The middle lane is "no choice".
/// Prefabs are built by Editor/RunChoicesBuilder into Resources/Choice/.
/// </summary>
public static class Bilis
{
    public const float Seconds = 10f, Speed = 1.3f;
    static float until = -1f;
    public static bool Active => Time.time < until;
    public static float Left => Mathf.Max(0f, until - Time.time);

    public static void Begin()
    {
        until = Time.time + Seconds;
        BilisTicker.Ensure();
        PowerUpManager.Instance?.RefreshSpeed();
    }

    public static void Clear()
    {
        if (until < 0f) return;
        until = -1f;
        PowerUpManager.Instance?.RefreshSpeed();
    }
}
