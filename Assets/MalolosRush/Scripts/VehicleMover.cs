using UnityEngine;

/// <summary>
/// Drives movement for any vehicle spawned by RoadSpawner. Same script works
/// for both lane types — configure per-prefab in the Inspector:
///   Jeepney (tall, same-direction lane)  -> Behavior: SameDirection, Is Low Vehicle: false
///   Motorcycle (low, either lane)        -> Behavior: matches its lane,  Is Low Vehicle: true
///   Oncoming bus/jeepney (incoming lane) -> Behavior: Incoming
///
/// Collision is NOT handled here — PlayerController already listens for anything
/// tagged "Obstacle" and calls TriggerGameOver(). This prefab just needs the
/// "Obstacle" tag. IsLowVehicle is read by PlayerController to allow sliding under.
/// </summary>
public class VehicleMover : MonoBehaviour
{
    public enum MovementBehavior { SameDirection, Incoming }

    [Header("Movement")]
    [Tooltip("SameDirection: moves same way as player, slower, player catches up to it. " +
             "Incoming: moves toward the player, high closing speed.")]
    [SerializeField] private MovementBehavior behavior = MovementBehavior.SameDirection;
    [SerializeField] private float speed = 4f;

    [Header("Vehicle Type")]
    [Tooltip("Low vehicles (motorcycle, tricycle) can be avoided by sliding under — " +
             "checked by PlayerController.IsAvoidedBySliding(). " +
             "Tall vehicles (jeepney, bus) can only be avoided by lane-switching.")]
    [SerializeField] private bool isLowVehicle = false;

    public bool IsLowVehicle => isLowVehicle;

    [Header("Self-Cleanup Fallback")]
    [Tooltip("Only applies to vehicles NOT spawned by RoadSpawner (e.g. hand-placed " +
             "in the scene for testing). Spawner-managed vehicles are already handled " +
             "by RoadSpawner's pooling and this is skipped for them.")]
    [SerializeField] private float selfDespawnDistanceBehindPlayer = 20f;

    [Header("Crash Pile-Up")]
    [Tooltip("When the player crashes into this vehicle it stops; cars behind it in its lane brake one after another")]
    [SerializeField] private float pileUpLookBehind = 45f;
    [Tooltip("Delay before the next car back starts braking (seconds)")]
    [SerializeField] private float pileUpDelay = 0.25f;
    [Tooltip("Braking strength of the cars behind (units/s per second)")]
    [SerializeField] private float brakeDeceleration = 22f;

    [Header("Junctions & Queues")]
    [Tooltip("Cars driving away from the player stop this far before a corner's centre (the side road starts ~8 m before it)")]
    [SerializeField] private float cornerStopBefore = 10f;
    [Tooltip("Gap kept to a stopped or slower car ahead in the same lane (bumper to bumper)")]
    [SerializeField] private float queueGap = 3f;
    [Tooltip("Braking used to stop at a junction or behind a car")]
    [SerializeField] private float stopDeceleration = 14f;

    [Header("Objects ahead (8 Nov)")]
    [Tooltip("DON: moving vehicles must never drive through the obstacles and props on the road. Both same-way and oncoming traffic look this far " +
             "ahead in their own lane and brake to a stop behind anything solid (barriers, arches, parked jeeps, stalls). Flat things are ignored.")]
    [SerializeField] private float obstacleLookAhead = 28f;
    [Tooltip("Gap kept to the object it stops behind (m)")]
    [SerializeField] private float obstacleGap = 2.5f;
    private static readonly Collider[] aheadHits = new Collider[24];
    private float obstacleRoom = float.MaxValue, nextObstacleCheck;

    // every vehicle currently on the road, so a crash can find the cars queued behind it
    private static readonly System.Collections.Generic.List<VehicleMover> active = new();
    private static PathTurnTrigger[] corners;
    private bool braking;
    private float cruiseSpeed = -1f;   // the speed it was sent off at; it returns to it once the way is clear
    private float halfLength = 2.5f;
    private Transform[] brakeLights;
    private static Material brakeGlow;
    private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

    private Transform player;
    private bool isSpawnerManaged;

    // Which way "down the road" is, in world space. Set by RoadSpawner at spawn time so it survives
    // a corner turn. NOT transform.forward: these prefabs bake in corrective rotations (the jeepneys
    // sit at Y 90/270 to face the right way), so their own forward axis is not the travel direction.
    private Vector3 pathForward = Vector3.forward;

    /// <summary>Called by RoadSpawner right after spawning, so the vehicle drives along the road's
    /// current direction rather than assuming world +Z.</summary>
    public void SetPathDirection(Vector3 forward)
    {
        forward.y = 0f;
        if (forward.sqrMagnitude < 0.001f) return;
        pathForward = forward.normalized;
        MeasureAndBuildBrakeLights();   // now it is placed and facing down the road
        SetBrakeLights(false);
    }

    // 3 Nov (DON): a stopped jeep in the lane as an obstacle - it doesn't move and blinks its hazard lights.
    private bool parked;
    private Transform[] hazardLights;
    public bool IsParked => parked;
    /// <summary>True when the model, as authored, faces the runner (oncoming traffic).</summary>
    public bool FacesPlayer => behavior == MovementBehavior.Incoming;

    /// <summary>Called by RoadSpawner (after placing it) for a vehicle used as a static obstacle. Not SetPathDirection: a vehicle
    /// turned round to face the runner would build its tail lights on its nose and keep them there when reused as traffic.</summary>
    public void Park(Vector3 roadForward)
    {
        roadForward.y = 0f;
        if (roadForward.sqrMagnitude > .001f) pathForward = roadForward.normalized;
        parked = true;
        speed = 0f; cruiseSpeed = 0f;
        BuildHazardLights();   // re-placed every time: a pooled vehicle may come back turned the other way
    }

    private void BuildHazardLights()
    {
        if (hazardLights != null) foreach (var l in hazardLights) if (l != null) Destroy(l.gameObject);
        hazardLights = null;
        var rs = GetComponentsInChildren<Renderer>();
        Bounds b = default; bool any = false;
        foreach (var r in rs)
        {
            if (r is ParticleSystemRenderer || r.name.StartsWith("BrakeLight") || r.name.StartsWith("Hazard")) continue;
            if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
        }
        if (!any) return;
        if (brakeGlow == null) brakeGlow = Resources.Load<Material>("M_BrakeGlow");
        if (brakeGlow == null) return;
        // the end facing the runner (they come from behind along pathForward)
        Vector3 side = Vector3.Cross(Vector3.up, pathForward).normalized;
        float half = Mathf.Abs(Vector3.Dot(b.extents, new Vector3(Mathf.Abs(pathForward.x), 0f, Mathf.Abs(pathForward.z))));
        float halfWidth = Mathf.Abs(Vector3.Dot(b.extents, new Vector3(Mathf.Abs(side.x), 0f, Mathf.Abs(side.z))));
        hazardLights = new Transform[2];
        var mpb = new MaterialPropertyBlock();
        mpb.SetColor(BaseColor, new Color(1f, .55f, .05f, 1f));
        for (int i = 0; i < 2; i++)
        {
            var g = new GameObject("HazardLight" + i);
            g.AddComponent<MeshFilter>().sharedMesh = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
            var mr = g.AddComponent<MeshRenderer>();
            mr.sharedMaterial = brakeGlow;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.SetPropertyBlock(mpb);
            g.transform.SetParent(transform, true);
            g.transform.position = b.center - pathForward * (half + .06f) + side * (i == 0 ? -1f : 1f) * halfWidth * .8f
                                   + Vector3.up * (b.min.y + b.size.y * .35f - b.center.y);
            g.transform.rotation = Quaternion.LookRotation(pathForward);
            float s = Mathf.Clamp(halfWidth * .45f, .4f, .9f);
            g.transform.localScale = Vector3.one;
            g.transform.localScale = new Vector3(s / transform.lossyScale.x, s / transform.lossyScale.y, 1f / transform.lossyScale.z);
            hazardLights[i] = g.transform;
            WorldBendRuntimeMaterials.Prepare(g);   // 10 Dec: built after the vehicle was converted - bend the light too
        }
    }

    private void SetHazardLights(bool on)
    {
        if (hazardLights == null) return;
        foreach (var l in hazardLights) if (l != null && l.gameObject.activeSelf != on) l.gameObject.SetActive(on);
    }

    private void OnEnable()
    {
        parked = false;    // pooled: the same prefab may come back as moving traffic
        SetHazardLights(false);
        braking = false;   // pooled: drive again when reused
        cruiseSpeed = -1f;
        obstacleRoom = float.MaxValue; nextObstacleCheck = 0f;   // pooled: look again from the new spot
        active.Add(this);
        SetBrakeLights(false);
    }

    private void OnDisable() => active.Remove(this);

    /// <summary>Called by PlayerController when the player runs into this vehicle: it stops dead, and the
    /// cars behind it in the same lane brake one after another, like a pile-up.</summary>
    public void CrashStop()
    {
        if (braking) return;
        braking = true;
        speed = 0f;
        SetBrakeLights(true);
        StartCoroutine(BrakeQueueBehind());
    }

    private void BrakeBehind()
    {
        if (braking) return;
        braking = true;
        StartCoroutine(BrakeQueueBehind());
    }

    private System.Collections.IEnumerator BrakeQueueBehind()
    {
        yield return new WaitForSeconds(pileUpDelay);
        // "behind" this car = opposite to the way it drives
        Vector3 travel = pathForward * (behavior == MovementBehavior.SameDirection ? 1f : -1f);
        VehicleMover next = null;
        float nearest = pileUpLookBehind;
        foreach (var v in active)
        {
            if (v == this || v.braking || v.behavior != behavior) continue;
            Vector3 d = v.transform.position - transform.position;
            float back = -Vector3.Dot(d, travel);
            float side = Vector3.Cross(travel, d).magnitude;
            if (back > 0f && back < nearest && side < 1.5f) { nearest = back; next = v; }
        }
        if (next != null) next.BrakeBehind();
    }

    /// <summary>8 Nov: oncoming traffic brakes to a stop before a solid object in its lane and pulls away again once it is gone.</summary>
    private void StopForObjectsAhead()
    {
        if (cruiseSpeed < 0f) cruiseSpeed = speed;
        float room = ObstacleRoom();
        float allowed = room <= 0f ? 0f : Mathf.Sqrt(2f * stopDeceleration * room);
        float target = Mathf.Min(cruiseSpeed, allowed);
        speed = target < speed ? Mathf.MoveTowards(speed, target, stopDeceleration * 1.5f * Time.deltaTime)
                               : Mathf.MoveTowards(speed, target, 4f * Time.deltaTime);
    }

    /// <summary>A car driving away from the player can't turn: instead of driving off the end of the road at a
    /// corner it brakes and waits before the junction, and cars behind it queue up (brake lights on).</summary>
    private void StopForJunctionsAndQueues()
    {
        if (cruiseSpeed < 0f) cruiseSpeed = speed;
        Vector3 pos = transform.position;
        float room = float.MaxValue;   // distance the front bumper may still travel

        if (corners == null || corners.Length == 0 || corners[0] == null)
            corners = FindObjectsByType<PathTurnTrigger>(FindObjectsSortMode.None);
        foreach (var c in corners)
        {
            if (c == null || !c.isActiveAndEnabled) continue;
            Vector3 d = c.transform.position - pos; d.y = 0f;
            float ahead = Vector3.Dot(d, pathForward);
            // a corner just behind the nose still counts (the car is already in the junction): stop where it is
            if (ahead <= -(halfLength + 10f) || ahead > 80f) continue;
            if (Vector3.Cross(pathForward, d).magnitude > 12f) continue;   // a corner on some other road
            room = Mathf.Min(room, ahead - cornerStopBefore - halfLength);
        }
        room = Mathf.Min(room, ObstacleRoom());   // 8 Nov: never drive through the obstacle or prop ahead
        foreach (var v in active)
        {
            if (v == this || v.behavior != behavior) continue;
            Vector3 d = v.transform.position - pos; d.y = 0f;
            float ahead = Vector3.Dot(d, pathForward);
            if (ahead <= 0f || ahead > 60f || Vector3.Cross(pathForward, d).magnitude > 1.5f) continue;
            room = Mathf.Min(room, ahead - halfLength - v.halfLength - queueGap);
        }

        // the fastest speed that can still stop in the room left
        float allowed = room <= 0f ? 0f : Mathf.Sqrt(2f * stopDeceleration * room);
        float target = Mathf.Min(cruiseSpeed, allowed);
        speed = target < speed ? Mathf.MoveTowards(speed, target, stopDeceleration * 1.5f * Time.deltaTime)
                               : Mathf.MoveTowards(speed, target, 4f * Time.deltaTime);   // pull away gently
    }

    /// <summary>8 Nov: road the front bumper may still travel before the nearest solid object in this vehicle's lane (float.MaxValue = clear).
    /// One overlap box a few times a second; flat hazards (potholes), pickups, coins, the runner and moving cars are ignored.</summary>
    private float ObstacleRoom()
    {
        if (Time.time < nextObstacleCheck) return obstacleRoom - speed * (Time.time - (nextObstacleCheck - .12f));
        nextObstacleCheck = Time.time + .12f;
        Vector3 travel = pathForward * (behavior == MovementBehavior.SameDirection ? 1f : -1f);
        Vector3 nose = transform.position + travel * halfLength;
        float look = Mathf.Max(obstacleLookAhead, speed * speed / (2f * stopDeceleration) + obstacleGap + 4f);
        Vector3 centre = nose + travel * (look * .5f) + Vector3.up * 1.1f;
        int n = Physics.OverlapBoxNonAlloc(centre, new Vector3(.95f, .9f, look * .5f), aheadHits, Quaternion.LookRotation(travel), ~0, QueryTriggerInteraction.Collide);
        float best = float.MaxValue, groundY = transform.position.y;
        for (int i = 0; i < n; i++)
        {
            var c = aheadHits[i];
            if (c == null || c.transform.IsChildOf(transform)) continue;
            if (!IsSolidRoadObject(c, groundY)) continue;
            Vector3 near = SafeClosestPoint(c, nose); near.y = nose.y;
            float d = Vector3.Dot(near - nose, travel);
            if (d < -1f) continue;   // already beside or behind the nose
            best = Mathf.Min(best, Mathf.Max(0f, d) - obstacleGap);
        }
        obstacleRoom = best;
        return best;
    }

    // Collider.ClosestPoint only works on box, sphere, capsule and convex mesh colliders. On any other collider Unity logs a warning
    // every call (CPU cost on phones) and returns the query point, which made the car think an obstacle sat at its nose.
    static Vector3 SafeClosestPoint(Collider c, Vector3 point)
    {
        bool supported = c is BoxCollider || c is SphereCollider || c is CapsuleCollider || (c is MeshCollider m && m.convex);
        return supported ? c.ClosestPoint(point) : c.bounds.ClosestPoint(point);
    }

    static bool IsSolidRoadObject(Collider c, float groundY)
    {
        if (c.bounds.max.y < groundY + .35f) return false;                              // flat: potholes, road paint, the road itself
        if (c.GetComponentInParent<PlayerController>() != null) return false;
        if (c.GetComponentInParent<CoinCollectible>() != null || c.GetComponentInParent<PowerUpPickup>() != null
            || c.GetComponentInParent<HeritageKeyPickup>() != null || c.GetComponentInParent<RelicSetPiecePickup>() != null) return false;
        var v = c.GetComponentInParent<VehicleMover>();
        if (v != null) return v.parked;                                                  // moving cars queue by their own rule
        if (c.CompareTag("Obstacle") || c.GetComponentInParent<StumbleHazard>() != null) return true;
        return !c.isTrigger;                                                             // hand-placed props with a solid collider
    }

    private void MeasureAndBuildBrakeLights()
    {
        var rs = GetComponentsInChildren<Renderer>();
        if (rs.Length == 0) return;
        Bounds b = default; bool any = false;
        foreach (var r in rs)
        {
            if (r is ParticleSystemRenderer || r.name.StartsWith("BrakeLight")) continue;
            if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
        }
        if (!any) return;
        Vector3 travel = pathForward * (behavior == MovementBehavior.SameDirection ? 1f : -1f);
        halfLength = Mathf.Abs(Vector3.Dot(b.extents, new Vector3(Mathf.Abs(travel.x), 0f, Mathf.Abs(travel.z))));
        if (brakeLights != null || behavior != MovementBehavior.SameDirection) return;   // only cars you follow show tail lights

        if (brakeGlow == null) brakeGlow = Resources.Load<Material>("M_BrakeGlow");
        if (brakeGlow == null) return;
        Vector3 side = Vector3.Cross(Vector3.up, travel).normalized;
        float halfWidth = Mathf.Abs(Vector3.Dot(b.extents, new Vector3(Mathf.Abs(side.x), 0f, Mathf.Abs(side.z))));
        brakeLights = new Transform[2];
        for (int i = 0; i < 2; i++)
        {
            var g = new GameObject("BrakeLight" + i);
            g.AddComponent<MeshFilter>().sharedMesh = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
            var mr = g.AddComponent<MeshRenderer>();
            mr.sharedMaterial = brakeGlow;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var mpb = new MaterialPropertyBlock();
            mpb.SetColor(BaseColor, new Color(1f, .08f, .05f, 1f));
            mr.SetPropertyBlock(mpb);
            g.transform.SetParent(transform, true);
            g.transform.position = b.center - travel * (halfLength + .05f) + side * (i == 0 ? -1f : 1f) * halfWidth * .75f
                                   + Vector3.up * (b.min.y + b.size.y * .35f - b.center.y);
            g.transform.rotation = Quaternion.LookRotation(travel);    // the quad faces back toward the player
            float s = Mathf.Clamp(halfWidth * .55f, .45f, 1.1f);
            g.transform.localScale = Vector3.one;
            g.transform.localScale = new Vector3(s / transform.lossyScale.x, s / transform.lossyScale.y, 1f / transform.lossyScale.z);
            brakeLights[i] = g.transform;
        }
    }

    private void SetBrakeLights(bool on)
    {
        if (brakeLights == null) return;
        foreach (var l in brakeLights) if (l != null && l.gameObject.activeSelf != on) l.gameObject.SetActive(on);
    }

    float authoredSpeed;
    private void Awake() => authoredSpeed = speed;

    private void Start()
    {
        // If RoadSpawner spawned this, it already tagged it with PooledObject —
        // in that case, RoadSpawner owns despawn logic and this script backs off.
        isSpawnerManaged = GetComponent<PooledObject>() != null;

        if (!isSpawnerManaged)
        {
            var playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj != null) player = playerObj.transform;
            MeasureAndBuildBrakeLights();   // hand-placed: never gets SetPathDirection
            SetBrakeLights(false);
        }
    }

    private void Update()
    {
        if (parked) { SetHazardLights(Mathf.Repeat(Time.time, .8f) < .4f); return; }   // blink, never move
        if (braking) speed = Mathf.MoveTowards(speed, 0f, brakeDeceleration * Time.deltaTime);
        else if (behavior == MovementBehavior.SameDirection) StopForJunctionsAndQueues();
        else StopForObjectsAhead();   // 8 Nov: oncoming traffic stops before an obstacle instead of driving through it
        SetBrakeLights(braking || (cruiseSpeed > 0f && speed < cruiseSpeed - .5f));
        float direction = behavior == MovementBehavior.SameDirection ? 1f : -1f;
        transform.position += pathForward * direction * speed * Time.deltaTime;

        if (!isSpawnerManaged && player != null)
        {
            // "Behind" measured along the road's direction, so this still works after a corner turn.
            if (Vector3.Dot(transform.position - player.position, pathForward) < -selfDespawnDistanceBehindPlayer)
            {
                if (SceneLoader.IsRetainedScene(gameObject.scene)) gameObject.SetActive(false);
                else Destroy(gameObject); // standalone scene without the retained loader
            }
        }
    }

    /// <summary>
    /// Called by RoadSpawner right after spawning, so difficulty scaling can
    /// vary vehicle speed without needing a separate prefab per speed tier.
    /// </summary>
    public void SetSpeed(float newSpeed)
    {
        if (braking) return;
        speed = newSpeed;
        cruiseSpeed = newSpeed;
    }

    public void ResetForNewRun()
    {
        StopAllCoroutines(); braking = false; parked = false; SetHazardLights(false); speed = authoredSpeed; cruiseSpeed = -1; pathForward = Vector3.forward;
        obstacleRoom = float.MaxValue; nextObstacleCheck = 0f;
        SetBrakeLights(false);
    }

}