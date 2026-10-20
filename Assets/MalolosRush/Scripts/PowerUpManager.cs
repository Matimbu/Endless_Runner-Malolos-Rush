using System.Collections.Generic;
using UnityEngine;
using TMPro;

/// <summary>
/// Central handler for all 5 power-ups. Supports multiple power-ups active
/// simultaneously with independent timers (per capstone design).
///
/// Setup: Attach to an empty "PowerUpManager" GameObject in your GamePlay scene.
/// Assign Player, PlayerController, and GuardController references.
/// </summary>
public class PowerUpManager : MonoBehaviour
{
    public static PowerUpManager Instance { get; private set; }

    [Header("References")]
    [SerializeField] private PlayerController playerController;
    [SerializeField] private GuardController guardController;

    [Header("Cobra Energy Drink")]
    [SerializeField] private float cobraSpeedMultiplier = 1.4f;
    [SerializeField] private float cobraDuration = 6f;
    [Tooltip("Extra points per coin while active (added on top of normal coin value)")]
    [SerializeField] private int cobraBonusScorePerCoin = 5;

    [Header("Motorcycle")]
    [SerializeField] private float motorcycleSpeedMultiplier = 1.6f;
    [SerializeField] private float motorcycleDuration = 5f;
    [SerializeField] private MotorcycleRideController motorcycleRideController;

    [Header("Crowd Evasion")]
    [SerializeField] private float crowdEvasionDuration = 4f;

    [Header("Ambulance")]
    [SerializeField] private float ambulanceClearRadiusAhead = 25f;
    [SerializeField] private LayerMask obstacleLayer;
    [Tooltip("How far the Guard gets pushed back (blocked view -> delayed) when the Ambulance passes")]
    [SerializeField] private float ambulanceGuardSetback = 20f;
    [Tooltip("Ambulance's effect is instant - this just controls how long it stays listed on the HUD")]
    [SerializeField] private float ambulanceHudDisplayDuration = 0.1f;

    [Header("Coin Magnet")]
    [SerializeField] private float coinMagnetDuration = 6f;
    [Tooltip("Latch-on radius for a coin still ahead of (or level with) the player - the normal case.")]
    [SerializeField] private float coinMagnetRadius = 8f;
    [Tooltip("Latch-on radius specifically for a coin already BEHIND the player (e.g. off to one side and " +
             "slightly passed). Wider than the front radius so coins the player just ran by still get caught, " +
             "without making the magnet reach unnaturally far out in front.")]
    [SerializeField] private float coinMagnetBehindRadius = 18f;
    [SerializeField] private float coinMagnetPullSpeed = 12f;

    [Header("Optional HUD Display")]
    [SerializeField] private TMP_Text activePowerUpsText;

    // Tracks remaining duration per active power-up type
    private Dictionary<PowerUpType, float> activeTimers = new Dictionary<PowerUpType, float>();

    public bool IsMotorcycleActive => activeTimers.ContainsKey(PowerUpType.Motorcycle);
    public float GetRemainingDuration(PowerUpType type) => activeTimers.TryGetValue(type, out float seconds) ? seconds : 0f;

    public bool IsCoinMagnetActive => activeTimers.ContainsKey(PowerUpType.CoinMagnet);
    public float CoinMagnetRadius => coinMagnetRadius;
    public float CoinMagnetBehindRadius => coinMagnetBehindRadius;
    public float CoinMagnetPullSpeed => coinMagnetPullSpeed;
    public bool IsCobraActive => activeTimers.ContainsKey(PowerUpType.CobraEnergyDrink);
    public int CobraBonusScorePerCoin => cobraBonusScorePerCoin;

    private void Awake()
    {
        Instance = this;
        if (motorcycleRideController == null && playerController != null)
            motorcycleRideController = playerController.GetComponent<MotorcycleRideController>();
    }

    private void OnDisable() => ClearActivePowerUps();
    private void OnDestroy() { if (Instance == this) Instance = null; }

    public void ClearActivePowerUps()
    {
        var types = new List<PowerUpType>(activeTimers.Keys);
        activeTimers.Clear();
        foreach (var type in types) DeactivateEffect(type);
        UpdateHudDisplay();
    }

    private void Update()
    {
        if (playerController != null && playerController.IsGameOver)
        {
            if (activeTimers.Count > 0) ClearActivePowerUps();
            return;
        }
        if (activeTimers.Count == 0) return;

        List<PowerUpType> toRemove = null;

        // Copy keys since we might modify the dictionary while iterating
        List<PowerUpType> keys = new List<PowerUpType>(activeTimers.Keys);
        foreach (PowerUpType type in keys)
        {
            activeTimers[type] -= Time.deltaTime;

            if (activeTimers[type] <= 0f)
            {
                if (toRemove == null) toRemove = new List<PowerUpType>();
                toRemove.Add(type);
            }
        }

        if (toRemove != null)
        {
            foreach (PowerUpType type in toRemove)
            {
                activeTimers.Remove(type);
                DeactivateEffect(type);
            }
        }

        UpdateHudDisplay();
    }

    /// <summary>
    /// Called by PowerUpPickup when the player collects a power-up item.
    /// </summary>
    public void ActivatePowerUp(PowerUpType type)
    {
        if (playerController != null && playerController.IsGameOver) return;
        float duration = GetDurationFor(type);
        activeTimers[type] = duration; // resets timer if already active (re-collecting refreshes it)

        AudioManager.Play(AudioManager.Sfx.PowerUp);

        ApplyEffect(type);
        UpdateHudDisplay();
    }

    private float GetDurationFor(PowerUpType type)
    {
        float baseDuration = GetBaseDurationFor(type);

        // Shop upgrades extend duration, applied here so the upgraded value can never disagree with
        // the one actually used. At level 1 the multiplier is exactly 1, so an un-upgraded game runs
        // identically to before upgrades existed.
        return baseDuration * PowerUpUpgrades.GetDurationMultiplier(type);
    }

    /// <summary>Duration before any shop upgrade - the value tuned in the Inspector.</summary>
    public float GetBaseDurationFor(PowerUpType type)
    {
        switch (type)
        {
            case PowerUpType.CobraEnergyDrink: return cobraDuration;
            case PowerUpType.Motorcycle: return motorcycleDuration;
            case PowerUpType.CrowdEvasion: return crowdEvasionDuration;
            case PowerUpType.CoinMagnet: return coinMagnetDuration;
            case PowerUpType.Ambulance: return ambulanceHudDisplayDuration; // instant effect, not timed
            default: return 5f;
        }
    }

    private void ApplyEffect(PowerUpType type)
    {
        switch (type)
        {
            case PowerUpType.CobraEnergyDrink:
                RecalculateSpeedMultiplier();
                break;

            case PowerUpType.Motorcycle:
                RecalculateSpeedMultiplier();
                if (playerController != null) playerController.SetInvincible(true);
                if (motorcycleRideController != null) motorcycleRideController.BeginRide();
                break;

            case PowerUpType.CrowdEvasion:
                if (guardController != null) guardController.SetBlinded(true);
                break;

            case PowerUpType.Ambulance:
                ClearObstaclesAhead();
                if (guardController != null) guardController.ApplySetback(ambulanceGuardSetback);
                break;

            case PowerUpType.CoinMagnet:
                // Handled passively via IsCoinMagnetActive, checked by CoinCollectible/spawner each frame
                break;
        }
    }

    private void DeactivateEffect(PowerUpType type)
    {
        switch (type)
        {
            case PowerUpType.CobraEnergyDrink:
                RecalculateSpeedMultiplier();
                break;

            case PowerUpType.Motorcycle:
                RecalculateSpeedMultiplier();
                if (playerController != null) playerController.SetInvincible(false);
                if (motorcycleRideController != null) motorcycleRideController.EndRide();
                break;

            case PowerUpType.CrowdEvasion:
                if (guardController != null) guardController.SetBlinded(false);
                break;

            // Ambulance and CoinMagnet need no cleanup - Ambulance was instant,
            // CoinMagnet just stops being checked once its timer entry is removed.
        }
    }

    // Cobra and Motorcycle both grant speed boosts. Re-collecting a power-up (the same
    // one or the other speed type) only refreshes its duration - the speed effect itself
    // never compounds, so the strongest active multiplier applies rather than multiplying.
    private void RecalculateSpeedMultiplier()
    {
        float multiplier = 1f;

        if (activeTimers.ContainsKey(PowerUpType.CobraEnergyDrink))
            multiplier = Mathf.Max(multiplier, cobraSpeedMultiplier);

        if (activeTimers.ContainsKey(PowerUpType.Motorcycle))
            multiplier = Mathf.Max(multiplier, motorcycleSpeedMultiplier);

        if (playerController != null)
            playerController.SetSpeedMultiplier(multiplier);
    }

    private void ClearObstaclesAhead()
    {
        if (playerController == null) return;

        Vector3 center = playerController.transform.position
                         + playerController.ForwardDirection * (ambulanceClearRadiusAhead / 2f);
        Collider[] hits = Physics.OverlapSphere(center, ambulanceClearRadiusAhead, obstacleLayer);

        foreach (Collider hit in hits)
        {
            hit.gameObject.SetActive(false);
        }
    }

    private void UpdateHudDisplay()
    {
        if (activePowerUpsText == null) return;

        if (activeTimers.Count == 0)
        {
            activePowerUpsText.text = "";
            return;
        }

        string display = "";
        foreach (var kvp in activeTimers)
        {
            display += kvp.Key + ": " + Mathf.CeilToInt(kvp.Value) + "s  ";
        }
        activePowerUpsText.text = display;
    }
}
