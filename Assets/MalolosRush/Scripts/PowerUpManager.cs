using System;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

/// <summary>Existing five stable power-up slots. Timed effects and an independent one-hit shield share one authority.</summary>
public class PowerUpManager : MonoBehaviour
{
    public static PowerUpManager Instance { get; private set; }
    [Header("References")]
    [SerializeField] private PlayerController playerController;
    [SerializeField] private GuardController guardController;
    [Header("Inipit Rush")]
    [SerializeField] private float cobraSpeedMultiplier = 1.4f;
    [SerializeField] private float cobraDuration = 6f;
    [SerializeField] private int cobraBonusScorePerCoin = 5;
    [Header("Kalesa / existing ride slot")]
    [SerializeField] private float motorcycleSpeedMultiplier = 1.6f;
    [HideInInspector, SerializeField] private float motorcycleDuration = 5f;
    public const float KalesaSpeedMultiplier = 1.85f;
    public const float KalesaBaseDuration = 6f;   // 28 Oct: was 10 s (20 s upgraded) - too long. Shop reads this so its ride time matches gameplay.
    [SerializeField] private float kalesaDuration = KalesaBaseDuration;
    [SerializeField] private MotorcycleRideController motorcycleRideController;
    [Header("Salakot Shield")]
    [HideInInspector, SerializeField] private float crowdEvasionDuration = 4f;
    [Header("Singkaban Festival (legacy Ambulance slot)")]
    [SerializeField] private float ambulanceClearRadiusAhead = 25f;
    [SerializeField] private LayerMask obstacleLayer;
    [SerializeField] private float ambulanceGuardSetback = 20f;
    [HideInInspector, SerializeField] private float ambulanceHudDisplayDuration = .1f; // old instant band; kept for the serialized scene
    public const float SingkabanBaseDuration = 8f; // Shop reads this so its parade time matches gameplay.
    [Tooltip("How long the Singkaban dancers dance beside the runner.")]
    [SerializeField] private float singkabanParadeDuration = SingkabanBaseDuration;
    [Tooltip("Keep clearing traffic ahead while the dancers are out, so nothing drives through them. Off = one clear on pickup only (the old band).")]
    [SerializeField] private bool singkabanClearsWhileDancing = true;
    [SerializeField] private float singkabanClearInterval = .4f;
    [Header("Sticky Ensaymada")]
    [SerializeField] private float coinMagnetDuration = 6f;
    [SerializeField] private float coinMagnetRadius = 8f;
    [SerializeField] private float coinMagnetBehindRadius = 18f;
    [SerializeField] private float coinMagnetPullSpeed = 12f;
    [SerializeField] private TMP_Text activePowerUpsText;

    readonly Dictionary<PowerUpType,float> activeTimers = new();
    readonly Dictionary<PowerUpType,float> fullDurations = new();
    readonly List<PowerUpType> expired = new(5);
    readonly List<PowerUpType> ticking = new(5);
    bool shieldCharged;
    float nextParadeClear;
    float shieldContactGraceUntil = -1;
    int shieldContactId;
    public event Action<PowerUpType> PowerUpCollected;
    public bool HasShield => shieldCharged;
    public bool IsMotorcycleActive => activeTimers.ContainsKey(PowerUpType.Motorcycle);
    public bool IsCoinMagnetActive => activeTimers.ContainsKey(PowerUpType.CoinMagnet) || IsMotorcycleActive;
    public bool IsCobraActive => activeTimers.ContainsKey(PowerUpType.CobraEnergyDrink);
    public bool IsDoublePeraActive => activeTimers.ContainsKey(PowerUpType.DoublePera);
    public bool IsJumpBootsActive => activeTimers.ContainsKey(PowerUpType.JumpBoots);
    public bool IsSiestaActive => activeTimers.ContainsKey(PowerUpType.SiestaTime);
    public bool IsMotorbikeActive => activeTimers.ContainsKey(PowerUpType.Motorbike);
    /// <summary>Seconds left on the longest running timed power-up (the Hint Candle does not count: it waits FOR a gate). 0 = none.</summary>
    public float LongestTimedRemaining()
    {
        float best = 0f;
        foreach (var pair in activeTimers) if (pair.Key != PowerUpType.HintCandle && IsTimed(pair.Key)) best = Mathf.Max(best, pair.Value);
        return best;
    }
    public bool IsHintActive => activeTimers.ContainsKey(PowerUpType.HintCandle);
    /// <summary>The Hint Candle is used up by the next Tanong Gate it lights (or runs out by itself after 25 s).</summary>
    public void ConsumeHint() { if (activeTimers.Remove(PowerUpType.HintCandle)) { fullDurations.Remove(PowerUpType.HintCandle); UpdateHudDisplay(); } }
    [Tooltip("Motorcycle power-up (15 Nov, not the Kalesa): running speed multiplier while it lasts. It also allows ONE extra jump in mid-air")]
    [SerializeField] private float motorbikeSpeedMultiplier = 1.25f;
    [Tooltip("Siesta Time: running speed multiplier while active (0.65 = 35% slower). Inipit Rush or the Kalesa win if they are active too")]
    [SerializeField] private float siestaSpeedMultiplier = 0.65f;
    [Header("Pack 1 (15 Nov 2026)")]
    [Tooltip("Tsinelas Boots: jump height multiplier while active (1.5 = 50% higher)")]
    [SerializeField] private float jumpBootsHeightMultiplier = 1.25f;   // DON 15 Nov: 1.5 sent the runner flying too fast, so 1.25 (about 12% faster take-off, 25% higher)
    public float CoinMagnetRadius => coinMagnetRadius;
    public float CoinMagnetBehindRadius => coinMagnetBehindRadius;
    public float CoinMagnetPullSpeed => coinMagnetPullSpeed;
    public int CobraBonusScorePerCoin => cobraBonusScorePerCoin;
    public static bool IsTimed(PowerUpType type) => type != PowerUpType.CrowdEvasion;
    public bool IsActive(PowerUpType type) => type == PowerUpType.CrowdEvasion ? shieldCharged : activeTimers.ContainsKey(type);
    public float GetRemainingDuration(PowerUpType type) => activeTimers.TryGetValue(type,out float time) ? time : 0;
    public float GetFullDuration(PowerUpType type) => fullDurations.TryGetValue(type,out float time) ? time : 0;
    // 13 Nov (DON): upgradeable power-ups use the level table (3-6 s); the Singkaban parade keeps its own fixed time.
    public float GetDurationFor(PowerUpType type) => PowerUpUpgrades.IsUpgradeable(type) ? PowerUpUpgrades.GetDurationSeconds(type) : GetBaseDurationFor(type);

    void Awake()
    {
        Instance = this;
        if (motorcycleRideController == null && playerController != null)
            motorcycleRideController = playerController.GetComponent<MotorcycleRideController>();
    }
    void OnDisable() => ClearActivePowerUps();
    void OnDestroy() { if (Instance == this) Instance = null; }
    public void ClearActivePowerUps()
    {
        bool hadRide = IsMotorcycleActive || IsMotorbikeActive;
        activeTimers.Clear(); fullDurations.Clear(); shieldCharged = false; shieldContactGraceUntil = -1; tapRideShield = false; tapRideSafeUntil = -1f;
        if (hadRide && motorcycleRideController != null) motorcycleRideController.EndRide();
        SingkabanParade.Stop(true);
        if (playerController != null) { playerController.SetInvincible(false); playerController.SetSpeedMultiplier(1); playerController.SetJumpHeightBoost(1f); playerController.SetAirJumpEnabled(false); }
        UpdateHudDisplay();
    }
    void Update()
    {
        if (playerController != null && playerController.IsGameOver) { ClearActivePowerUps(); return; }
        expired.Clear(); ticking.Clear();
        foreach (var pair in activeTimers) ticking.Add(pair.Key);
        foreach (var type in ticking)
        {
            activeTimers[type] -= Time.deltaTime;
            if (activeTimers[type] <= 0) expired.Add(type);
        }
        foreach (var type in expired)
        {
            activeTimers.Remove(type); fullDurations.Remove(type);
            if (type == PowerUpType.JumpBoots && playerController != null) playerController.SetJumpHeightBoost(1f);
            if (type == PowerUpType.Motorbike)
            {
                tapRideShield = false;
                if (playerController != null) playerController.SetAirJumpEnabled(false);
                if (!IsMotorcycleActive && motorcycleRideController != null) motorcycleRideController.EndRide();   // the real motorcycle goes away (a Kalesa ride keeps going)
            }
            if (type == PowerUpType.Ambulance) SingkabanParade.Stop(false);
            if (type == PowerUpType.Motorcycle)
            {
                if (playerController != null) playerController.SetInvincible(false);
                if (motorcycleRideController != null) motorcycleRideController.EndRide();
            }
        }
        if (expired.Count > 0) RecalculateSpeedMultiplier();
        if (singkabanClearsWhileDancing && activeTimers.ContainsKey(PowerUpType.Ambulance) && Time.time >= nextParadeClear)
        {
            nextParadeClear = Time.time + singkabanClearInterval;
            ClearObstaclesAhead();
        }
        UpdateHudDisplay();
    }
    // ---- 21 Nov 2026 (DON: "double tap the screen to have the motorcycle"): a ride from the player's own stock (BikeRides), started by DoubleTapRide.
    // Same bike as the Motorcycle power-up (speed + one air jump) for TapRideSeconds, and a crash breaks the bike instead of ending the run.
    public const float TapRideSeconds = 10f;
    bool tapRideShield; float tapRideSafeUntil = -1f;
    public bool IsTapRideActive => tapRideShield && IsMotorbikeActive;
    public bool CanStartTapRide => playerController != null && !playerController.IsGameOver && !IsMotorbikeActive && !IsMotorcycleActive
                                   && !(playerController.IsMotorcycleRiding);
    public bool StartTapRide()
    {
        if (!CanStartTapRide) return false;
        activeTimers[PowerUpType.Motorbike] = TapRideSeconds; fullDurations[PowerUpType.Motorbike] = TapRideSeconds;
        tapRideShield = true;
        RecalculateSpeedMultiplier();
        playerController.SetAirJumpEnabled(true);
        if (motorcycleRideController != null) motorcycleRideController.BeginRide(true);
        AudioManager.Play(AudioManager.Sfx.PowerUp);
        PowerUpCollected?.Invoke(PowerUpType.Motorbike);
        UpdateHudDisplay();
        return true;
    }
    void BreakTapRide()
    {
        tapRideShield = false; tapRideSafeUntil = Time.time + 1f;
        activeTimers.Remove(PowerUpType.Motorbike); fullDurations.Remove(PowerUpType.Motorbike);
        if (playerController != null) playerController.SetAirJumpEnabled(false);
        if (!IsMotorcycleActive && motorcycleRideController != null) motorcycleRideController.EndRide();
        RecalculateSpeedMultiplier();
        RunFx.Shout("BIKE SAVED YOU!", new Color(1f, .55f, .3f));
        UpdateHudDisplay();
    }

    public void ActivatePowerUp(PowerUpType type)
    {
        if (playerController != null && playerController.IsGameOver) return;
        HeritageReelLibrary.MarkPowerUpCollected(type.ToString());   // Museum reel unlock; one tiny flag, no gameplay effect
        if (type == PowerUpType.CrowdEvasion) shieldCharged = true;
        else
        {
            float duration = GetDurationFor(type);
            activeTimers[type] = duration; fullDurations[type] = duration;
        }
        switch (type)
        {
            case PowerUpType.CobraEnergyDrink: RecalculateSpeedMultiplier(); break;
            case PowerUpType.JumpBoots: if (playerController != null) playerController.SetJumpHeightBoost(jumpBootsHeightMultiplier); break;
            case PowerUpType.SiestaTime: RecalculateSpeedMultiplier(); break;
            case PowerUpType.Motorbike:
                RecalculateSpeedMultiplier();
                if (playerController != null) playerController.SetAirJumpEnabled(true);
                if (motorcycleRideController != null) motorcycleRideController.BeginRide(true);   // 15 Nov: the real motorcycle with the runner riding it
                break;
            case PowerUpType.Motorcycle:
                RecalculateSpeedMultiplier();
                if (playerController != null) playerController.SetInvincible(true);
                if (motorcycleRideController != null) motorcycleRideController.BeginRide();
                break;
            case PowerUpType.Ambulance:
                ClearObstaclesAhead();
                SingkabanParade.Begin(playerController,singkabanParadeDuration);
                if (GameManager.IsGuardModeEnabled && guardController != null) guardController.ApplySetback(ambulanceGuardSetback);
                break;
        }
        AudioManager.Play(AudioManager.Sfx.PowerUp);
        PowerUpCollected?.Invoke(type);
        RunGoals.Add(RunGoals.Kind.PowerUp);   // 15 Nov: run goals
        UpdateHudDisplay();
    }
    /// <summary>Contact grace prevents a multi-collider impact from consuming the charge and killing in the same instant.</summary>
    public bool TryAbsorbObstacle(Collider obstacle = null)
    {
        int contactId = 0;
        if (obstacle != null)
        {
            var pooled = obstacle.GetComponentInParent<PooledObject>();
            var vehicle = obstacle.GetComponentInParent<VehicleMover>();
            var authored = obstacle.GetComponentInParent<HandPlacedItem>();
            contactId = (pooled != null ? pooled.gameObject : authored != null ? authored.gameObject : vehicle != null ? vehicle.gameObject : obstacle.gameObject).GetInstanceID();
        }
        if (Time.time < shieldContactGraceUntil && contactId == shieldContactId) return true;
        if (Time.time < tapRideSafeUntil) return true;
        if (tapRideShield && IsMotorbikeActive) { BreakTapRide(); Lakas.Break(); RunFx.Shatter(PowerUpPickup.ShineColor(PowerUpType.Motorbike)); return true; }   // 21 Nov: the double-tap bike breaks instead of the runner
        if (!shieldCharged) return false;
        Lakas.Break();
        RunFx.Shatter(PowerUpPickup.ShineColor(PowerUpType.CrowdEvasion));   // 21 Nov: the shield bursts into shards
        shieldCharged = false; shieldContactGraceUntil = Time.time + .15f; shieldContactId = contactId;
        UpdateHudDisplay();
        return true;
    }
    public float GetBaseDurationFor(PowerUpType type)
    {
        switch(type)
        {
            case PowerUpType.CobraEnergyDrink: return cobraDuration;
            case PowerUpType.Motorcycle: return KalesaBaseDuration;   // not the old serialized 10 s
            case PowerUpType.CoinMagnet: return coinMagnetDuration;
            case PowerUpType.Ambulance: return singkabanParadeDuration;
            case PowerUpType.HintCandle: return 60f;   // long enough to reach the next gate (a gate comes every ~25-48 s)
            default: return 0; // Shield has a charge, not a duration.
        }
    }
    /// <summary>21 Nov: the Baha flood asks for this when the runner starts or stops wading.</summary>
    public void RefreshSpeed() => RecalculateSpeedMultiplier();
    void RecalculateSpeedMultiplier()
    {
        float speed = 1;
        if (IsCobraActive) speed = Mathf.Max(speed,cobraSpeedMultiplier);
        if (IsMotorbikeActive) speed = Mathf.Max(speed, motorbikeSpeedMultiplier);
        if (IsMotorcycleActive) speed = Mathf.Max(speed,KalesaSpeedMultiplier);   // 28 Oct: faster than the old serialized 1.6x so the ride is a real boost
        if (Bilis.Active) speed = Mathf.Max(speed, Bilis.Speed);   // 21 Nov: the BILIS gate
        if (IsSiestaActive && speed <= 1f) speed = siestaSpeedMultiplier;   // a speed boost always beats the slow-down
        if (speed <= 1f) speed *= Baha.SpeedFactor;   // 21 Nov: wading through the baha (a ride or a boost is not slowed)
        if (playerController != null) playerController.SetSpeedMultiplier(speed);
    }
    void ClearObstaclesAhead() { ClearObstaclesAhead(Mathf.Min(ambulanceClearRadiusAhead, SingkabanParade.FrontReach)); }

    // Clears spawned traffic/obstacles up to 'reach' metres ahead. The Singkaban troupe only reaches FrontReach, so things now
    // vanish beside the dancers instead of from far down the road.
    void ClearObstaclesAhead(float reach)
    {
        if (playerController == null) return;
        Vector3 position = playerController.transform.position, forward = playerController.ForwardDirection;
        var cleared = new HashSet<GameObject>();
        // Traffic vehicles sit on Default (tagged Obstacle), not on obstacleLayer, so they are included here, but only
        // spawned ones inside the three lanes: hand-placed scenery such as the Mabini jam is never touched.
        Vector3 right = playerController.RightDirection;
        Vector3 roadCentre = position - right * ((playerController.CurrentLaneIndex - 1) * playerController.LaneDistance);
        float laneHalfWidth = playerController.LaneDistance * 1.5f + .5f;
        int mask = obstacleLayer | (1 << 0);
        foreach (var hit in Physics.OverlapSphere(position + forward * (reach * .5f),reach,mask))
        {
            var pooled = hit.GetComponentInParent<PooledObject>();
            var vehicle = hit.GetComponentInParent<VehicleMover>();
            var root = pooled != null ? pooled.gameObject : vehicle != null ? vehicle.gameObject : hit.gameObject;
            // Festival clears hazards, never collectible items (including child
            // colliders or pickups with an inherited obstacle tag/layer).
            if (root.GetComponentInChildren<PowerUpPickup>(true) != null
                || root.GetComponentInChildren<CoinCollectible>(true) != null
                || root.GetComponentInChildren<RelicSetPiecePickup>(true) != null
                || root.GetComponentInChildren<HeritageKeyPickup>(true) != null) continue;
            float ahead = Vector3.Dot(root.transform.position-position,forward);
            if (ahead < -3 || ahead > reach || !cleared.Add(root)) continue;
            if (vehicle == null && !hit.CompareTag("Obstacle") && !root.CompareTag("Obstacle")) continue;
            if ((obstacleLayer & (1 << hit.gameObject.layer)) == 0 && (pooled == null && vehicle == null
                || hit.GetComponentInParent<HandPlacedItem>() != null
                || Mathf.Abs(Vector3.Dot(root.transform.position - roadCentre, right)) > laneHalfWidth)) continue;
            PoofFx.PlayFor(root);   // soft poof instead of a silent vanish
            if (RoadSpawner.Instance != null && pooled != null) RoadSpawner.Instance.CollectObject(root);
            else root.SetActive(false);
        }
    }
    void UpdateHudDisplay()
    {
        if (activePowerUpsText == null) return;
        string display = shieldCharged ? "SALAKOT SHIELD: 1 HIT  " : "";
        foreach (var pair in activeTimers)
            if (IsTimed(pair.Key)) display += PowerUpUpgrades.DisplayName(pair.Key) + ": " + Mathf.CeilToInt(pair.Value) + "s  ";
        activePowerUpsText.text = display;
    }
}

