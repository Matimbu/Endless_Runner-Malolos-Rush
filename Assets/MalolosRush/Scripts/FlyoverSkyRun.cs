using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 23 Nov 2026 (DON's red marks on the MacArthur flyover approach: "a jump pad with buses and the big truck trailer and jeepney with coins on top
/// so the player can enjoy flying"). The flyover straight (z 546-652) is a no-spawn zone, so this is a fixed set piece, laid out at runtime
/// (no scene change):
///  - three strong jump pads across the lanes at z PadZ (5.5 m launch; the normal pad is 3.2 m) so the runner clears the first roofs;
///  - v2 (DON: "facing towards the traffic, make more of the traffic to connect them, make the gap jumpable for parkour, remove the potholes"):
///    the left and right lanes are ROOF CHAINS that run on into his hand-placed jam (FlyoverJam_Permanent_v01): new parked vehicles fill the
///    road up to the jam's own vehicles, which are parked too, so the runner can go roof to roof with jumpable gaps (a higher next roof needs a
///    jump; a coin arc over the gap shows it). The centre lane is the container hauler, then the clean ground way through.
///    Every chain vehicle faces the way the traffic goes (its back to the runner). Ground items that would sit under a roof or in a landing spot,
///    and all potholes, are hidden (SetActive false at runtime; the scene is untouched).
///  - coins: a ramp up from each pad, a line along every roof, an arc over every step-up gap.
/// Coins and new vehicles carry HandPlacedItem (they come back); pads re-arm whenever the runner approaches again.
/// Prefabs come from Resources/SkyRun/SkyRunSet. Created once per run scene by RelicSetHUD (FlyoverSkyRun.Ensure()).
/// </summary>
public sealed class FlyoverSkyRun : MonoBehaviour
{
    static FlyoverSkyRun inst;
    public static void Ensure()
    {
        if (inst != null) return;
        inst = new GameObject("FlyoverSkyRun").AddComponent<FlyoverSkyRun>();
    }

    public const float PadZ = 550f, VehicleZ = 560.5f, LaunchHeight = 5.5f, Gap = 1f, JumpGap = 3f, TightGap = .3f;   // 1 m between my roofs (run across); the step-up into the jam needs a jump (coin arc)
    const string JamHolder = "FlyoverJam_Permanent_v01", FixedHolder = "FlyoverStretch_Fixed";
    float cx = 10.6f, lane = 2.7f;
    // the arcs are drawn for a lap-1 runner (about 22 m/s): gravity 35 m/s2 (a 1.7 m jump in 0.62 s), pad launch 5.5 m, normal jump 1.7 m
    const float ArcSpeed = 22f, Gravity = 35f;
    static readonly float PadV0 = Mathf.Sqrt(2f * Gravity * LaunchHeight), JumpV0 = Mathf.Sqrt(2f * Gravity * 1.7f);
    readonly List<GameObject> pads = new List<GameObject>();
    readonly List<VehicleMover> movers = new List<VehicleMover>();
    readonly List<Bounds> footprints = new List<Bounds>();
    PlayerController player; bool built, armed;
    SkyRunSet set; Transform root;

    void OnDestroy() { if (inst == this) inst = null; }

    void Start() { Build(); }

    struct Roof { public float from, to, top; }

    void Build()
    {
        if (built) return;
        built = true;
        set = Resources.Load<SkyRunSet>("SkyRun/SkyRunSet");
        if (set == null || set.pad == null || set.coin == null) return;
        var zone = GameObject.Find("NoSpawn_FlyoverRampSplit");
        var zc = zone != null ? zone.GetComponent<Collider>() : null;
        if (zc != null) cx = zc.bounds.center.x;
        player = FindFirstObjectByType<PlayerController>();
        if (player != null) lane = player.LaneDistance;
        root = new GameObject("FlyoverSkyRun_Set").transform;
        var jam = GameObject.Find(JamHolder);
        // the new vehicles in each lane, in order; the chain then joins the jam's own vehicles in that lane
        var chains = new[]
        {
            new[] { set.rightVehicle, set.leftVehicle, set.ejeepA, set.ejeepB, set.ejeepA },   // left: transit, bus, 3 e-jeeps -> jump up onto the jam Biliwak
            new[] { set.centreVehicle },                                                // centre: the container hauler, then the ground way
            new[] { set.rightVehicle, set.ejeepB, set.commuter, set.dyamante },          // right: transit, e-jeep, commuter, Dyamante -> jump up onto the jam e-jeep, Karatig, (jump) e-jeep, Karatig
        };
        for (int l = 0; l < 3; l++)
        {
            float x = cx + (l - 1) * lane;
            var pad = Spawn(set.pad, new Vector3(x, 0f, PadZ), Quaternion.identity, root, false);
            var jp = pad.GetComponent<JumpPad>(); if (jp != null) jp.launchHeight = LaunchHeight;
            Rearm(pad);
            pads.Add(pad);
            var roofs = new List<Roof>();
            // 23 Nov test: small step-UPS between roofs were flaky (a crash 1 run in 2), so each chain only steps DOWN or stays level (tallest
            // first), and the gaps are spread so the chain ends JumpGap before the jam's first vehicle in that lane: that one step-up is a jump.
            float jamStart = float.MaxValue;
            if (jam != null && l != 1)
                foreach (Transform c in jam.transform)
                    if (Mathf.Abs(c.position.x - x) < 1f && c.GetComponent<VehicleMover>() != null) jamStart = Mathf.Min(jamStart, WorldBounds(c.gameObject).min.z);
            float total = 0f; int n = 0;
            foreach (var prefab in chains[l]) if (prefab != null) { total += Bounds(prefab).size.z; n++; }
            // 23 Nov (DON: "make it closer if some don't need a jump"): roofs that need no jump sit almost bumper to bumper (TightGap), and the
            // chain is slid so it still ends JumpGap before the jam's vehicle - the one real jump, shown by a rainbow coin arc.
            float gap = TightGap;
            float z = jamStart < float.MaxValue ? Mathf.Max(VehicleZ, jamStart - JumpGap - total - (n - 1) * TightGap) : VehicleZ;
            float chainStart = z;
            foreach (var prefab in chains[l])
            {
                if (prefab == null) continue;
                var b = Bounds(prefab);
                var v = Spawn(prefab, new Vector3(x, 0f, z + b.size.z * .5f + b.center.z), Quaternion.identity, root, true);   // yaw 0: these models face +Z, the way the traffic goes
                var m = v.GetComponent<VehicleMover>();
                if (m != null) { m.Park(Vector3.forward); movers.Add(m); }
                roofs.Add(new Roof { from = z, to = z + b.size.z, top = b.max.y });
                footprints.Add(new Bounds(new Vector3(x, 1f, z + b.size.z * .5f), new Vector3(2.4f, 4f, b.size.z + .6f)));
                z += b.size.z + gap;
            }
            // the jam's own vehicles in this lane become part of the chain: parked (so their roofs can be landed on) and facing the traffic
            if (jam != null && l != 1)
                foreach (Transform c in jam.transform)
                {
                    if (Mathf.Abs(c.position.x - x) > 1f) continue;
                    var m = c.GetComponent<VehicleMover>();
                    if (m == null) continue;
                    c.rotation = Quaternion.identity;   // every model here is authored facing +Z: yaw 0 = its back to the runner, going with the traffic (checked in screenshots)
                    m.enabled = true; m.Park(Vector3.forward); movers.Add(m);
                    var b = WorldBounds(c.gameObject);
                    roofs.Add(new Roof { from = b.min.z, to = b.max.z, top = b.max.y });
                    footprints.Add(new Bounds(new Vector3(x, 1f, b.center.z), new Vector3(2.4f, 4f, b.size.z + .6f)));
                }
            roofs.Sort((a, b2) => a.from.CompareTo(b2.from));
            // coins (23 Nov, DON: "give the coins a jump trail, the rainbow arc"): a rainbow arc that follows the pad launch onto the first roof,
            // a line along every roof, and a rainbow arc over every jump gap
            float firstTop = roofs.Count > 0 ? roofs[0].top : 3.5f, firstFrom = roofs.Count > 0 ? roofs[0].from : chainStart;
            for (float d = 1.5f; PadZ + d < firstFrom + 1f; d += 2.2f)
            {
                float t = d / ArcSpeed, feet = PadV0 * t - .5f * Gravity * t * t;
                Spawn(set.coin, new Vector3(x, Mathf.Max(1f, feet + 1f), PadZ + d), Quaternion.identity, root, true);
            }
            for (int i = 0; i < roofs.Count; i++)
            {
                var r = roofs[i];
                bool jumpGap = i + 1 < roofs.Count && roofs[i + 1].from - r.to > 1f && (roofs[i + 1].top > r.top + .3f || roofs[i + 1].from - r.to > 2.5f);
                float lineFrom = i > 0 && roofs[i].from - roofs[i - 1].to > 1f ? r.from + 2.5f : r.from + 1.2f;   // the arc before it already lands here
                for (float cz = lineFrom; cz < r.to - (jumpGap ? 2f : .8f); cz += 2.4f) Spawn(set.coin, new Vector3(x, r.top + 1f, cz), Quaternion.identity, root, true);
                if (jumpGap)
                {
                    // the jump a runner makes from 1 m before the edge: a rainbow of coins over the gap, landing on the next roof
                    float take = r.to - 1f, next = roofs[i + 1].from;
                    for (float d = 0f; d <= 13f; d += 1.8f)
                    {
                        float t = d / ArcSpeed, feet = r.top + JumpV0 * t - .5f * Gravity * t * t, cz = take + d;
                        if (cz > next) feet = Mathf.Max(feet, roofs[i + 1].top);
                        if (cz > next + 2f && feet <= roofs[i + 1].top + .05f) break;
                        Spawn(set.coin, new Vector3(x, feet + 1f, cz), Quaternion.identity, root, true);
                    }
                }
            }
            // the landing spot after the last roof: nothing on the ground there (the runner drops off a 3-4 m roof)
            if (roofs.Count > 0) footprints.Add(new Bounds(new Vector3(x, 1f, roofs[roofs.Count - 1].to + 7f), new Vector3(2.4f, 4f, 14f)));
        }
        HideUnderRoofs(jam);
        HideUnderRoofs(GameObject.Find(FixedHolder));
    }

    /// <summary>Hides (SetActive false, scene untouched) potholes and the ground items that a roof or a landing spot now covers.</summary>
    void HideUnderRoofs(GameObject holder)
    {
        if (holder == null) return;
        foreach (Transform c in holder.transform)
        {
            if (c.GetComponent<VehicleMover>() != null && movers.Contains(c.GetComponent<VehicleMover>())) continue;   // part of a chain
            bool hide = c.name.Contains("Pothole");
            Vector3 p = c.position;
            foreach (var f in footprints) if (Mathf.Abs(p.x - f.center.x) < 1.2f && p.z > f.min.z && p.z < f.max.z) hide = true;
            if (hide) c.gameObject.SetActive(false);
        }
    }

    static GameObject Spawn(GameObject prefab, Vector3 pos, Quaternion rot, Transform parent, bool handPlaced)
    {
        var go = Instantiate(prefab, pos, rot, parent);
        go.SetActive(false);
        if (go.GetComponent<PooledObject>() == null) go.AddComponent<PooledObject>();   // the runtime world-bend hook (sourcePrefab stays empty: never pooled)
        if (handPlaced && go.GetComponent<HandPlacedItem>() == null) go.AddComponent<HandPlacedItem>();
        go.SetActive(true);
        return go;
    }

    static Bounds Bounds(GameObject prefab)
    {
        var rs = prefab.GetComponentsInChildren<Renderer>(true);
        if (rs.Length == 0) return new Bounds(Vector3.up * 1.75f, new Vector3(3f, 3.5f, 12f));
        var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
        return b;
    }

    static Bounds WorldBounds(GameObject go)
    {
        var rs = go.GetComponentsInChildren<Renderer>();
        if (rs.Length == 0) return new Bounds(go.transform.position + Vector3.up * 1.5f, new Vector3(2.5f, 3f, 7f));
        var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
        return b;
    }

    static void Rearm(GameObject pad)
    {
        pad.SetActive(false); pad.SetActive(true);   // JumpPad.OnEnable: ready to launch again
        foreach (Transform c in pad.transform) if (c.name.StartsWith("AirCoin") || c.name.StartsWith("RoofCoin")) c.gameObject.SetActive(false);
    }

    void LateUpdate()
    {
        foreach (var m in movers) if (m != null && m.isActiveAndEnabled && !m.IsParked) m.Park(Vector3.forward);   // a respawned (re-enabled) vehicle stays parked
        if (player == null) { player = FindFirstObjectByType<PlayerController>(); if (player == null) return; }
        Vector3 p = player.transform.position;
        bool onRoad = Mathf.Abs(p.x - cx) < 10f;
        if (onRoad && p.z > PadZ + 40f) armed = true;   // used this lap
        if (armed && onRoad && p.z < PadZ - 60f && p.z > PadZ - 300f)
        {
            armed = false;
            foreach (var pad in pads) if (pad != null) Rearm(pad);
        }
    }
}
