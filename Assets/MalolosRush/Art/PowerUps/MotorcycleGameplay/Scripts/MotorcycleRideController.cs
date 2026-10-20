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

    public bool BeginRide()
    {
        if (IsRiding) return true; // another pickup only refreshes the existing effect timer
        if (bikeRig == null || skins == null || skins.CurrentBinding == null || player == null) return false;
        bikeRig.gameObject.SetActive(true);
        bikeRig.returnMount = skins.visualMount;
        var profile = skins.CurrentDefinition != null ? skins.CurrentDefinition.motorcycleFit : bikeRig.profile;
        if (!bikeRig.AttachSkin(skins.CurrentBinding, profile))
        { Debug.LogWarning(LastError, this); bikeRig.gameObject.SetActive(false); return false; }
        player.SetMotorcycleRiding(true);
        player.SetCharacterAnimator(skins.CurrentBinding.animator);
        previousPosition = transform.position;
        return true;
    }

    public bool TryAttachSkin(RiderSkinBinding skin, RideFitProfile profile)
    {
        if (bikeRig == null || !bikeRig.AttachSkin(skin, profile)) return false;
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
