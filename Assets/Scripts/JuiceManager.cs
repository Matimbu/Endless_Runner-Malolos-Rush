using UnityEngine;

/// <summary>
/// The small reactions that make actions feel like they landed: a burst when a coin is taken, a
/// shake and a red flash on a crash.
///
/// Everything here is optional. Each call checks what it has and skips what it doesn't, so the game
/// plays identically with none of it wired up - the feedback is polish layered on top, never
/// something the gameplay depends on.
/// </summary>
public class JuiceManager : MonoBehaviour
{
    public static JuiceManager Instance { get; private set; }

    [Header("Coin Pickup")]
    [Tooltip("One shared burst system. Particles are emitted at the coin's position rather than by " +
             "moving this object, so several coins collected at once don't drag one burst around.")]
    [SerializeField] private ParticleSystem coinBurst;
    [SerializeField] private int coinBurstParticles = 12;

    [Header("Crash")]
    [SerializeField] private CameraFollow cameraFollow;
    [SerializeField] private float crashShakeDuration = 0.45f;
    [SerializeField] private float crashShakeMagnitude = 0.55f;
    [SerializeField] private Color crashFlashColor = new Color(0.85f, 0.1f, 0.1f);
    [Range(0f, 1f)][SerializeField] private float crashFlashAlpha = 0.5f;

    [Header("Survived Hit (Motorcycle shield)")]
    [Tooltip("Lighter version for a hit the player survived - it should read as a knock, not a crash.")]
    [SerializeField] private float hitShakeDuration = 0.25f;
    [SerializeField] private float hitShakeMagnitude = 0.25f;

    private void Awake()
    {
        Instance = this;
        if (cameraFollow == null) cameraFollow = FindFirstObjectByType<CameraFollow>();
    }

    /// <summary>Burst of particles where a coin was picked up.</summary>
    public void CoinPickup(Vector3 worldPosition)
    {
        if (coinBurst == null) return;

        // Emit at a position instead of repositioning the system: coins often arrive in quick
        // succession under the magnet, and moving one system would yank the previous burst along.
        var p = new ParticleSystem.EmitParams { position = worldPosition, applyShapeToPosition = true };
        coinBurst.Emit(p, coinBurstParticles);
    }

    /// <summary>Shake plus a red flash - the run is over.</summary>
    public void Crash()
    {
        if (cameraFollow != null) cameraFollow.AddShake(crashShakeDuration, crashShakeMagnitude);

        if (TransitionEffectManager.Instance != null)
            TransitionEffectManager.Instance.PlayFlash(crashFlashColor, crashFlashAlpha, 0.05f, 0.06f, 0.5f);
    }

    /// <summary>A hit the Motorcycle absorbed - a knock, no flash.</summary>
    public void SurvivedHit()
    {
        if (cameraFollow != null) cameraFollow.AddShake(hitShakeDuration, hitShakeMagnitude);
    }

    // Static shorthands so call sites don't need null checks on Instance.
    public static void PlayCoinPickup(Vector3 pos) { if (Instance != null) Instance.CoinPickup(pos); }
    public static void PlayCrash() { if (Instance != null) Instance.Crash(); }
    public static void PlaySurvivedHit() { if (Instance != null) Instance.SurvivedHit(); }
}
