using UnityEngine;

/// <summary>
/// 15 Nov 2026, gameplay pack 1: a road jump pad. Stepping on it launches the runner high into the air (default 3.2 m, almost double a normal
/// jump), over an arc of "air coins" that RoadSpawner keeps clear of hazards. Spawned by RoadSpawner.JumpPadStep from a pooled prefab built by
/// Editor/JumpPadBuilder.cs. Not tagged Obstacle, so touching it never ends a run.
/// Air coins are ordinary CoinCollectible children, re-placed for the current running speed every time the pad is (re)activated.
/// Rooftop run: when RoadSpawner placed a stopped jeepney (and sometimes a taller vehicle beside it) at the landing spot, it calls
/// ConfigureRoof and up to 6 "RoofCoin" clones (made once from AirCoin0, so the prefab needs no change) sit on those roofs.
/// </summary>
[RequireComponent(typeof(BoxCollider))]
public class JumpPad : MonoBehaviour
{
    [Tooltip("Peak height of the launch above the road, in metres (a normal jump is 1.7)")]
    public float launchHeight = 3.2f;
    [Tooltip("Where the runner usually triggers the pad, metres ahead of the pad centre. Air coins are measured from here")]
    public float launchPointZ = .8f;

    public const int CoinCount = 6;
    const int RoofCoinCount = 6;
    bool used;
    static PlayerController cachedPlayer;
    Transform[] roofCoins;

    /// <summary>How far the runner travels while launched at this speed. RoadSpawner uses the same formula to keep the landing clear.</summary>
    public static float FlightDistance(PlayerController player, float height)
    {
        if (player == null) return 22f;
        float speed = Mathf.Max(14f, player.CurrentForwardSpeed * player.ActiveSpeedMultiplier);
        return speed * player.PadAirTime(height);
    }

    void Awake()
    {
        // roof coins are clones of the first air coin, made once per pooled pad
        var template = transform.Find("AirCoin0");
        roofCoins = new Transform[RoofCoinCount];
        if (template == null) return;
        for (int i = 0; i < RoofCoinCount; i++)
        {
            var c = Instantiate(template.gameObject, transform, false);
            c.name = "RoofCoin" + i;
            c.SetActive(false);
            roofCoins[i] = c.transform;
        }
    }

    void OnEnable()
    {
        used = false;
        if (cachedPlayer == null) cachedPlayer = FindFirstObjectByType<PlayerController>();
        HideRoofCoins();
        ArrangeAirCoins();
    }

    void HideRoofCoins()
    {
        if (roofCoins == null) return;
        foreach (var c in roofCoins) if (c != null) c.gameObject.SetActive(false);
    }

    void ArrangeAirCoins()
    {
        float flight = FlightDistance(cachedPlayer, launchHeight);
        int i = 0;
        foreach (Transform child in transform)
        {
            if (!child.name.StartsWith("AirCoin")) continue;
            float t = Mathf.Lerp(.14f, .86f, i / (float)(CoinCount - 1));
            float y = 4f * launchHeight * t * (1f - t) + .95f;   // chest height above the road: feet on the parabola + ~0.9 m
            child.localPosition = new Vector3(0f, y, launchPointZ + flight * t);
            // CoinSpin remembers its start position when it enables, so switch it off and on to pick up the new place
            child.gameObject.SetActive(false);
            child.gameObject.SetActive(true);
            i++;
        }
    }

    /// <summary>Called by RoadSpawner right after it spawns the pad. jeepZ / busZ are the roof centres in the pad's own space (metres ahead);
    /// busSide is -1/+1 for the lane beside the jeepney the taller vehicle is in, 0 = none. busRoofY is that vehicle's roof height.</summary>
    public void ConfigureRoof(float jeepZ, float jeepRoofY, float busZ, float busRoofY, int busSide)
    {
        if (roofCoins == null || roofCoins[0] == null) return;
        float lane = cachedPlayer != null ? cachedPlayer.LaneDistance : 2.4f;
        Place(0, 0f, jeepRoofY, jeepZ - 1.4f); Place(1, 0f, jeepRoofY, jeepZ + .4f); Place(2, 0f, jeepRoofY, jeepZ + 2.2f);
        if (busSide != 0)
        {
            Place(3, busSide * lane, busRoofY, busZ - 1.5f); Place(4, busSide * lane, busRoofY, busZ + 1.5f); Place(5, busSide * lane, busRoofY, busZ + 4.5f);
        }
    }

    void Place(int i, float x, float roofY, float z)
    {
        var c = roofCoins[i]; if (c == null) return;
        c.localPosition = new Vector3(x, roofY + .95f, z);   // standing height: roof + chest
        c.gameObject.SetActive(false); c.gameObject.SetActive(true);
    }

    void OnTriggerEnter(Collider other) => TryLaunch(other);
    void OnTriggerStay(Collider other) => TryLaunch(other);

    void TryLaunch(Collider other)
    {
        if (used || other == null || Time.timeScale <= 0f || SceneLoader.IsGameplaySuspended) return;
        var player = other.GetComponentInParent<PlayerController>();
        if (player == null || player.IsGameOver) return;
        used = true;
        cachedPlayer = player;
        player.LaunchFromPad(launchHeight);
        JumpPadFx.Launch(transform.position + transform.forward * 1.3f, player);   // 23 Nov (DON's VFX sheet): gold flash at the lip, sparkles, a light trail
        RunGoals.Add(RunGoals.Kind.Pad);   // 15 Nov: run goals
        RunFx.PadLaunch(transform.position);   // 21 Nov: "ASTIG!", flash and confetti
    }
}
