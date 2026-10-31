using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Tracks which of the 8 named Malolos landmark zones the player is currently in.
///
/// Zones advance two ways:
///   1. ZoneTransitionTrigger - the player physically runs through a placed trigger at a
///      landmark transition (e.g. the flyover underpass). This is the intended "BOOM,
///      new landmark" moment.
///   2. Distance fallback - zones also tick over at their Start Distance, so zones with
///      no trigger placed yet still progress. Can be turned off entirely.
/// Either way zones only ever move FORWARD, so the two can't fight each other.
///
/// Currently drives the HUD zone label. Per-zone visual theming and adjusted obstacle
/// behavior (the fuller capstone-paper zone system) are not built yet - subscribe to
/// OnZoneChanged to add them without modifying this script.
/// </summary>
public class LandmarkZoneManager : MonoBehaviour
{
    public static LandmarkZoneManager Instance { get; private set; }

    [System.Serializable]
    public class LandmarkZone
    {
        public string zoneName;
        [Tooltip("Total distance traveled at which this zone begins.")]
        public float startDistance;

        [Tooltip("This zone's own spawn pools and pacing. Leave EMPTY to run on RoadSpawner's " +
                 "defaults - which is how retuning one landmark stays isolated from the others.")]
        public ZoneProfile profile;

        [Tooltip("Container for this zone's art in the hierarchy. Purely organizational - nothing " +
                 "enables or disables it - so each zone's assets can be edited without hunting " +
                 "through every other zone's pieces.")]
        public Transform environmentRoot;

        [Tooltip("Empty GameObject at this zone's start, pointed the way the road runs there. " +
                 "Only used by Debug Start At Zone, to drop the player straight into this zone " +
                 "for testing instead of running the whole route to reach it.")]
        public Transform testStartAnchor;
    }

    [Header("References")]
    [SerializeField] private Transform player;
    private PlayerController playerController;

    [Header("Zones (must stay ordered by ascending Start Distance)")]
    [SerializeField]
    private List<LandmarkZone> zones = new List<LandmarkZone>
    {
        new LandmarkZone { zoneName = "STI College Malolos", startDistance = 0f },
        new LandmarkZone { zoneName = "Malolos Flyover", startDistance = 400f },
        new LandmarkZone { zoneName = "Paseo del Congreso", startDistance = 800f },
        new LandmarkZone { zoneName = "Barasoain Church / First Philippine Republic Zone", startDistance = 1200f },
        new LandmarkZone { zoneName = "Casa Real Shrine", startDistance = 1600f },
        new LandmarkZone { zoneName = "Malolos Cathedral", startDistance = 2000f },
        new LandmarkZone { zoneName = "Bahay Paaralan ng Kababaihan ng Malolos", startDistance = 2400f },
        new LandmarkZone { zoneName = "Outer Road Transition", startDistance = 2800f },
    };

    [Header("Distance Fallback")]
    [Tooltip("When on, zones also advance on their own once the player passes each zone's " +
             "Start Distance. Leave on so zones with no ZoneTransitionTrigger placed yet still " +
             "progress. Turn off to make zone changes happen ONLY at placed triggers.")]
    [SerializeField] private bool useDistanceFallback = true;
    [Tooltip("Distance from the lap-start trigger to where the player spawns, so the first lap's Start Distances " +
             "line up with every later lap (Start Distances are measured from the lap start). Set by the Route tool.")]
    [SerializeField] private float firstLapOffset = 0f;

    // Total distance at which the current lap began (negative on the first lap: the player spawns past the lap start).
    private float lapStartDistance;
    private float lastLapCrossingDistance;
    private bool debugPartialLap;
    public int CompletedLaps { get; private set; }
    public int CurrentLap => CompletedLaps + 1;
    public event System.Action<int> OnLapCompleted;
    private void OnDestroy() { if (Instance == this) Instance = null; }

    [Header("Debug")]
    [SerializeField] private bool logZoneChanges = false;
    [Tooltip("Set to a zone index to START the run inside that zone, so it can be tested without " +
             "surviving every zone before it. That zone needs a Test Start Anchor assigned. " +
             "-1 = normal start. LEAVE AT -1 FOR BUILDS.")]
    [SerializeField] private int debugStartAtZone = -1;

    public string CurrentZoneName { get; private set; } = "";
    public int CurrentZoneIndex { get; private set; } = 0;
    /// <summary>Distance run into the current lap (what each zone's startDistance is measured against).</summary>
    public float LapDistance => playerController != null ? playerController.CurrentDistance - lapStartDistance : 0f;
    public int ZoneCount => zones.Count;
    public string ZoneNameAt(int i) => i >= 0 && i < zones.Count ? zones[i].zoneName : "";
    public float DistanceToNextZone => CurrentZoneIndex + 1 < zones.Count && playerController != null
        ? zones[CurrentZoneIndex + 1].startDistance - (playerController.CurrentDistance - lapStartDistance) : float.PositiveInfinity;
    public bool IsInsideStraightZoneSpan(Vector3 position)
    {
        if (CurrentZoneIndex + 1 >= zones.Count) return true;
        var start = zones[CurrentZoneIndex].testStartAnchor;
        var end = zones[CurrentZoneIndex + 1].testStartAnchor;
        if (start == null || end == null) return true;
        Vector3 span = end.position - start.position; span.y = 0;
        Vector3 forward = start.forward; forward.y = 0; forward.Normalize();
        // Bent zones keep their existing turn/NoSpawn logic; a short straight may not spill past its end.
        if (span.sqrMagnitude < 1 || Vector3.Dot(span.normalized, forward) < .98f) return true;
        float along = Vector3.Dot(position - start.position, forward);
        return along >= 0 && along <= Vector3.Dot(span, forward) - 8;
    }

    /// <summary>This zone's per-zone settings, or null when it runs on RoadSpawner's defaults.</summary>
    public ZoneProfile GetProfile(int zoneIndex)
    {
        if (zoneIndex < 0 || zoneIndex >= zones.Count) return null;
        return zones[zoneIndex].profile;
    }

    /// <summary>Fires whenever the zone changes (index, name). Hook per-zone visual theming
    /// or obstacle-behavior changes here later without touching this script.</summary>
    public event System.Action<int, string> OnZoneChanged;

    private void Awake()
    {
        Instance = this;
    }

    private void Start()
    {
        if (player == null)
        {
            Debug.LogWarning("LandmarkZoneManager: Player reference not assigned.");
        }
        else
        {
            playerController = player.GetComponent<PlayerController>();
        }

        if (zones.Count == 0) return;

        CurrentZoneIndex = 0;
        CurrentZoneName = zones[0].zoneName;
        lapStartDistance = -firstLapOffset;

        // Ledger exploration map: every stop the runner reaches is remembered across runs.
        if (Application.isPlaying)
        {
            var stops = new string[zones.Count];
            for (int i = 0; i < zones.Count; i++) stops[i] = zones[i].zoneName;
            if (!SceneLoader.IsGameplaySuspended) RunLedger.BeginRun(stops);
            OnZoneChanged += (index, _) => { if (!SceneLoader.IsGameplaySuspended) RunLedger.MarkExplored(index); };
        }

        if (debugStartAtZone > 0) JumpToZoneForTesting(debugStartAtZone);

        OnZoneChanged?.Invoke(CurrentZoneIndex, CurrentZoneName);
    }

    /// <summary>
    /// Drops the player straight into a zone so it can be tested on its own. Uses that zone's
    /// Test Start Anchor for both position and path direction - the anchor's forward is the way the
    /// road runs there, which matters because zones after a corner no longer face world +Z.
    /// </summary>
    private void JumpToZoneForTesting(int zoneIndex)
    {
        zoneIndex = Mathf.Clamp(zoneIndex, 0, zones.Count - 1);
        LandmarkZone zone = zones[zoneIndex];

        if (zone.testStartAnchor == null)
        {
            Debug.LogWarning($"[LandmarkZoneManager] Debug Start At Zone is {zoneIndex} " +
                             $"({zone.zoneName}) but that zone has no Test Start Anchor assigned - " +
                             "starting normally instead.");
            return;
        }

        var playerController = player != null ? player.GetComponent<PlayerController>() : null;
        if (playerController == null)
        {
            Debug.LogWarning("[LandmarkZoneManager] Debug Start At Zone needs the Player reference " +
                             "to have a PlayerController - starting normally instead.");
            return;
        }

        // Credit the distance this zone starts at, so score, difficulty ramps and the Guard's leash
        // all behave as if the player really had run here rather than resetting to zero.
        playerController.TeleportToPathStart(
            zone.testStartAnchor.position,
            zone.testStartAnchor.forward,
            zone.startDistance);

        CurrentZoneIndex = zoneIndex;
        CurrentZoneName = zone.zoneName;
        debugPartialLap = true;
        lapStartDistance = 0f;   // the credited distance is already measured from the lap start

        Debug.Log($"[LandmarkZoneManager] DEBUG START in zone {zoneIndex}: {CurrentZoneName} " +
                  $"at {zone.testStartAnchor.position:F1}, facing {zone.testStartAnchor.forward:F1}.");
    }

    private void Update()
    {
        if (!useDistanceFallback || player == null || playerController == null || zones.Count == 0) return;

        float distance = playerController.CurrentDistance - lapStartDistance;   // distance into this lap

        // Zones are ordered by ascending startDistance. Only ever look FORWARD from the
        // current zone, so a trigger that jumped us ahead is never dragged back by distance.
        int candidate = CurrentZoneIndex;
        for (int i = CurrentZoneIndex + 1; i < zones.Count; i++)
        {
            if (distance >= zones[i].startDistance) candidate = i;
            else break;
        }

        if (candidate != CurrentZoneIndex) EnterZone(candidate);
    }

    /// <summary>
    /// Moves the player into a specific zone. Called by ZoneTransitionTrigger when the
    /// player physically reaches a landmark transition (e.g. the flyover underpass), and
    /// internally by the distance fallback.
    ///
    /// Zones only ever move FORWARD - an endless runner never revisits a past landmark -
    /// so a request for the current zone or an earlier one is ignored.
    /// </summary>
    public void EnterZone(int zoneIndex)
    {
        if (zones.Count == 0) return;

        zoneIndex = Mathf.Clamp(zoneIndex, 0, zones.Count - 1);
        if (zoneIndex <= CurrentZoneIndex) return;

        CurrentZoneIndex = zoneIndex;
        CurrentZoneName = zones[zoneIndex].zoneName;

        if (logZoneChanges)
            Debug.Log($"[LandmarkZoneManager] Entered zone {zoneIndex}: {CurrentZoneName}");

        OnZoneChanged?.Invoke(CurrentZoneIndex, CurrentZoneName);
    }

    /// <summary>
    /// Called by the lap-start ZoneTransitionTrigger when the loop comes back round: zones begin again from the first
    /// one (the only time a zone index moves backward) and the distance fallback measures from here.
    /// </summary>
    public void StartNewLap()
    {
        if (zones.Count == 0) return;
        float distance = playerController != null ? playerController.CurrentDistance : 0f;
        // Entering the start trigger at spawn, or lingering in it, is not a completed circuit.
        bool crossedLoop = CurrentZoneIndex == zones.Count - 1 && distance - lastLapCrossingDistance > 50f;
        if (crossedLoop)
        {
            if (!debugPartialLap) { CompletedLaps++; OnLapCompleted?.Invoke(CompletedLaps); }
            debugPartialLap = false;
            lastLapCrossingDistance = distance;
        }
        if (playerController != null) lapStartDistance = distance;
        bool changed = CurrentZoneIndex != 0;
        CurrentZoneIndex = 0;
        CurrentZoneName = zones[0].zoneName;
        if (logZoneChanges) Debug.Log($"[LandmarkZoneManager] New lap - back to zone 0: {CurrentZoneName}");
        if (changed) OnZoneChanged?.Invoke(CurrentZoneIndex, CurrentZoneName);
    }

    /// <summary>Advances to the next zone in order. Convenience for a trigger that just means
    /// "whatever comes next" rather than naming a specific zone.</summary>
    public void AdvanceToNextZone()
    {
        EnterZone(CurrentZoneIndex + 1);
    }

    public void ResetForNewRun()
    {
        CompletedLaps = 0; lastLapCrossingDistance = 0; debugPartialLap = false;
        lapStartDistance = -firstLapOffset; CurrentZoneIndex = 0;
        CurrentZoneName = zones.Count > 0 ? zones[0].zoneName : "";
        if (debugStartAtZone > 0) JumpToZoneForTesting(debugStartAtZone);
        OnZoneChanged?.Invoke(CurrentZoneIndex, CurrentZoneName);
    }
    public void BeginRunLedger()
    {
        var stops = new string[zones.Count];
        for (int i = 0; i < zones.Count; i++) stops[i] = zones[i].zoneName;
        RunLedger.BeginRun(stops); RunLedger.MarkExplored(CurrentZoneIndex);
    }

}
