using UnityEngine;
using MalolosRush.Riding.SkinSwap;

/// <summary>Subtle female run refinement; only active in Run, never while riding.</summary>
[DefaultExecutionOrder(105)]
public sealed class FemaleRunPose : MonoBehaviour
{
    [Range(0f, 1f)] public float thighStride = .55f;
    [Range(0f, 1f)] public float torsoMotion = .70f;
    [Range(0f, 4f)] public float hipSwayDegrees = 1.5f;
    RiderSkinBinding binding;
    MotorcycleRideController ride;
    Quaternion leftRest, rightRest, spineRest, chestRest;

    void Awake()
    {
        binding = GetComponent<RiderSkinBinding>();
        ride = GetComponentInParent<MotorcycleRideController>();
        if (binding == null) return;
        leftRest = Rest(binding.leftThigh);
        rightRest = Rest(binding.rightThigh);
        spineRest = Rest(binding.spine);
        chestRest = Rest(binding.chest);
    }

    Quaternion Rest(Transform bone)
    {
        if (bone == null) return Quaternion.identity;
        foreach (var pose in binding.bindPose)
            if (pose.bone == bone) return pose.rotation;
        return bone.localRotation;
    }

    void LateUpdate()
    {
        if (binding == null || binding.animator == null || !binding.animator.isActiveAndEnabled ||
            (ride != null && ride.IsRiding)) return;
        var state = binding.animator.GetCurrentAnimatorStateInfo(0);
        if (!state.IsName("Run")) return;
        // The imported run raises the knees through a narrow uniform skirt.
        // Shorter leg swing keeps both knees covered and reads as a softer jog.
        if (binding.leftThigh != null)
            binding.leftThigh.localRotation = Quaternion.Slerp(leftRest, binding.leftThigh.localRotation, thighStride);
        if (binding.rightThigh != null)
            binding.rightThigh.localRotation = Quaternion.Slerp(rightRest, binding.rightThigh.localRotation, thighStride);
        if (binding.spine != null)
            binding.spine.localRotation = Quaternion.Slerp(spineRest, binding.spine.localRotation, torsoMotion);
        if (binding.chest != null)
            binding.chest.localRotation = Quaternion.Slerp(chestRest, binding.chest.localRotation, torsoMotion);
        if (binding.hips != null)
        {
            float phase = state.normalizedTime * Mathf.PI * 2f;
            binding.hips.localRotation = Quaternion.AngleAxis(Mathf.Sin(phase) * hipSwayDegrees, Vector3.forward)
                * binding.hips.localRotation;
        }
    }
}
