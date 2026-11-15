using UnityEngine;
using MalolosRush.Riding.SkinSwap;

[DefaultExecutionOrder(50)]
public class MotorcycleRideController : MonoBehaviour
{
    public BikeRiderRig bikeRig;
    public PlayerSkinController skins;
    public PlayerController player;
    public float fullLeanLateralSpeed = 8f;
    public bool IsRiding => bikeRig != null && bikeRig.IsRiding;
    public string LastError => bikeRig != null ? bikeRig.LastError : "Bike rig is missing.";
    Vector3 previousPosition;
    bool kalesaReady;
    // 15 Nov 2026 (DON: "the Kalesa and the motorcycle are different"): the scene's own motorcycle rig is kept as motorcycleRig, the Kalesa gets
    // its runtime copy as kalesaRig, and each ride picks one: BeginRide() = Kalesa (as before), BeginRide(true) = the real motorcycle (PowerUpType.Motorbike).
    BikeRiderRig motorcycleRig, kalesaRig;
    bool useKalesa;
    RideFitProfile kalesaFit;
    RideFitProfile originalFit;
    void Awake()
    {
        motorcycleRig = bikeRig;
        var prefab = Resources.Load<GameObject>("KalesaCore/Kalesa_Ride_v01");
        if (prefab == null) { useKalesa = false; return; }
        if (bikeRig != null) bikeRig.gameObject.SetActive(false);
        var instance = Instantiate(prefab, transform, false); instance.name = "Kalesa_Ride_Runtime";
        bikeRig = instance.GetComponent<BikeRiderRig>();
        kalesaRig = bikeRig;
        kalesaReady = bikeRig != null; instance.SetActive(false); useKalesa = kalesaReady;
    }
    RideFitProfile ResolveFit(RideFitProfile source)
    {
        if (!kalesaReady || !useKalesa || source == null) return source;
        if (kalesaFit == null || originalFit != source)
        {
            if (kalesaFit != null) Destroy(kalesaFit);
            kalesaFit = Instantiate(source); originalFit = source;
            kalesaFit.name = "Kalesa_Runtime_" + source.name;
            kalesaFit.torsoLean = 4; kalesaFit.autoLean = false;
        }
        return kalesaFit;
    }
    void OnDestroy() { if (kalesaFit != null) Destroy(kalesaFit); }

    [Tooltip("Kalesa only: highest the head bone may sit above the seat, so tall outfits stay under the roof.")]
    public float kalesaMaxHeadAboveSeat = .75f;

    bool Attach(RiderSkinBinding binding, RideFitProfile profile)
    {
        var fit = ResolveFit(profile);
        if (!bikeRig.AttachSkin(binding, fit)) return false;
        if (kalesaReady && useKalesa && binding.head != null && bikeRig.seat != null)
        {
            // Riders sit inside the cabin; shrink a tall outfit until its head clears the roof.
            float head = Vector3.Dot(binding.head.position - bikeRig.seat.position, bikeRig.seat.parent.up);
            if (head > kalesaMaxHeadAboveSeat)
            {
                fit.scaleMultiplier *= kalesaMaxHeadAboveSeat / head;
                bikeRig.ReFit();
            }
        }
        return true;
    }

    /// <summary>motorcycle = true: the real motorcycle (Motorcycle power-up). false: the Kalesa, as before.</summary>
    public bool BeginRide(bool motorcycle = false)
    {
        if (IsRiding) return true; // another pickup only refreshes the existing effect timer
        if (motorcycle && motorcycleRig != null) { bikeRig = motorcycleRig; useKalesa = false; }
        else if (kalesaRig != null) { bikeRig = kalesaRig; useKalesa = kalesaReady; }
        if (bikeRig == null || skins == null || skins.CurrentBinding == null || player == null) return false;
        bikeRig.gameObject.SetActive(true);
        bikeRig.returnMount = skins.visualMount;
        var profile = skins.CurrentDefinition != null ? skins.CurrentDefinition.motorcycleFit : bikeRig.profile;
        if (!Attach(skins.CurrentBinding, profile))
        { Debug.LogWarning(LastError, this); bikeRig.gameObject.SetActive(false); return false; }
        player.SetMotorcycleRiding(true);
        player.SetCharacterAnimator(skins.CurrentBinding.animator);
        previousPosition = transform.position;
        return true;
    }

    public bool TryAttachSkin(RiderSkinBinding skin, RideFitProfile profile)
    {
        if (bikeRig == null || !Attach(skin, profile)) return false;
        bikeRig.returnMount = skins.visualMount;
        return true;
    }

    public void EndRide()
    {
        if (bikeRig != null)
        {
            bikeRig.ExitRide();
            bikeRig.gameObject.SetActive(false);
        }
        if (player != null)
        {
            player.SetMotorcycleRiding(false);
            if (skins != null && skins.CurrentBinding != null)
                player.SetCharacterAnimator(skins.CurrentBinding.animator);
            player.ResumeRunAnimation();
        }
    }

    void LateUpdate()
    {
        if (!IsRiding) return;
        if (player.IsGameOver) { EndRide(); return; }
        float dt = Time.deltaTime;
        if (dt > .000001f)
        {
            float lateral = Vector3.Dot(transform.position - previousPosition, player.RightDirection) / dt;
            var lean = bikeRig.GetComponent<RiderVisualLean>();
            if (lean != null) lean.SetSteer(Mathf.Clamp(lateral / Mathf.Max(.1f, fullLeanLateralSpeed), -1f, 1f));
        }
        previousPosition = transform.position;
    }

    void OnDisable() => EndRide();
}
