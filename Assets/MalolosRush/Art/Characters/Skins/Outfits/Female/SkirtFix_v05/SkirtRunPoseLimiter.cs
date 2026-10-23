using UnityEngine;
using MalolosRush.Riding.SkinSwap;

/// <summary>Keeps the school skirt's running stride modest; jump, slide, caught and riding retain their poses.</summary>
[DefaultExecutionOrder(100)]
public sealed class SkirtRunPoseLimiter : MonoBehaviour
{
    [Range(0f, 1f)] public float thighStride = .20f;
    RiderSkinBinding binding;
    MotorcycleRideController ride;
    Quaternion leftRest, rightRest;

    void Awake()
    {
        binding = GetComponent<RiderSkinBinding>();
        ride = GetComponentInParent<MotorcycleRideController>();
        if (binding == null) return;
        leftRest = binding.leftThigh != null ? binding.leftThigh.localRotation : Quaternion.identity;
        rightRest = binding.rightThigh != null ? binding.rightThigh.localRotation : Quaternion.identity;
        foreach (var pose in binding.bindPose)
        {
            if (pose.bone == binding.leftThigh) leftRest = pose.rotation;
            else if (pose.bone == binding.rightThigh) rightRest = pose.rotation;
        }
    }

    void LateUpdate()
    {
        if (binding == null || binding.animator == null || !binding.animator.isActiveAndEnabled ||
            binding.leftThigh == null || binding.rightThigh == null || (ride != null && ride.IsRiding))
            return;
        if (!binding.animator.GetCurrentAnimatorStateInfo(0).IsName("Run")) return;
        binding.leftThigh.localRotation = Quaternion.Slerp(leftRest, binding.leftThigh.localRotation, thighStride);
        binding.rightThigh.localRotation = Quaternion.Slerp(rightRest, binding.rightThigh.localRotation, thighStride);
    }
}
