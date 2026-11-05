using System;
using System.Collections.Generic;
using UnityEngine;

// Samples only exported skirt Transform curves after the Humanoid Animator.
// Does not add rotation offsets twice or touch the human bones/root trajectory.
[DefaultExecutionOrder(1000)]
[RequireComponent(typeof(Animator))]
public sealed class RoyalSkirtPlayer : MonoBehaviour
{
    public RoyalSkirtMotion[] motions;
    public int animatorLayer;
    Animator animator;
    Transform[] bones;
    PoseData[] rest, first, second;
    struct PoseData { public Vector3 position, scale; public Quaternion rotation; }

    void Awake()
    {
        animator = GetComponent<Animator>();
        var list = new List<Transform>();
        foreach (var t in GetComponentsInChildren<Transform>(true))
            if (t.name.StartsWith("Skirt_", StringComparison.Ordinal)) list.Add(t);
        bones = list.ToArray();
        rest = new PoseData[bones.Length]; first = new PoseData[bones.Length]; second = new PoseData[bones.Length];
        Capture(rest);
        if (bones.Length != 8) { Debug.LogError("Expected eight exposed skirt bones. Disable Optimize Game Objects or expose the helpers.", this); enabled = false; }
        if (motions == null) return;
        foreach (var motion in motions)
        {
            if (!motion || !motion.auxiliaryClip || motion.requiredTransformPaths == null) continue;
            foreach (var path in motion.requiredTransformPaths)
                if (!transform.Find(path)) { Debug.LogError("Skirt clip path does not match this model root: " + path, this); enabled = false; }
        }
    }
    RoyalSkirtMotion Find(AnimatorStateInfo state)
    {
        if (motions != null) foreach (var m in motions) if (m && state.IsName(m.animatorState)) return m;
        return null;
    }
    void Capture(PoseData[] poses)
    {
        for (int i = 0; i < bones.Length; i++) poses[i] = new PoseData { position = bones[i].localPosition, rotation = bones[i].localRotation, scale = bones[i].localScale };
    }
    void Apply(PoseData[] poses)
    {
        for (int i = 0; i < bones.Length; i++) { bones[i].localPosition = poses[i].position; bones[i].localRotation = poses[i].rotation; bones[i].localScale = poses[i].scale; }
    }
    void Sample(AnimatorStateInfo state, PoseData[] result)
    {
        Apply(rest);
        var motion = Find(state);
        if (motion && motion.auxiliaryClip)
        {
            float phase = motion.loop ? Mathf.Repeat(state.normalizedTime, 1f) : Mathf.Clamp01(state.normalizedTime);
            motion.auxiliaryClip.SampleAnimation(gameObject, phase * motion.auxiliaryClip.length);
        }
        Capture(result);
    }
    // Seated on the Kalesa: upper skirt helpers are shortened so the hem rests on the cart floor, not the road.
    // Measured: hem 0.56 m above the road, the Kalesa footrest is at 0.53 m.
    const float seatedLength = .28f, seatedWidth = 1.15f;

    // The ride rig turns the Animator off and poses the bones itself; it parents the model under its RiderMount.
    bool Seated() => transform.parent && transform.parent.GetComponentInParent<MalolosRush.Riding.SkinSwap.BikeRiderRig>() != null;

    void ApplySeated()
    {
        Apply(rest);
        foreach (var b in bones)
        {
            if (!b.name.EndsWith("_Upper", StringComparison.Ordinal) || b.childCount == 0) continue;
            var d = b.GetChild(0).localPosition;
            int axis = Mathf.Abs(d.x) > Mathf.Abs(d.y) && Mathf.Abs(d.x) > Mathf.Abs(d.z) ? 0 : Mathf.Abs(d.y) > Mathf.Abs(d.z) ? 1 : 2;
            var s = b.localScale;
            for (int a = 0; a < 3; a++) s[a] *= a == axis ? seatedLength : seatedWidth;
            b.localScale = s;
        }
    }

    void LateUpdate()
    {
        if (bones != null && Seated()) { ApplySeated(); return; }
        if (!animator || !animator.isActiveAndEnabled || animatorLayer < 0 || animatorLayer >= animator.layerCount) return;
        Sample(animator.GetCurrentAnimatorStateInfo(animatorLayer), first);
        if (!animator.IsInTransition(animatorLayer)) { Apply(first); return; }
        Sample(animator.GetNextAnimatorStateInfo(animatorLayer), second);
        float blend = Mathf.Clamp01(animator.GetAnimatorTransitionInfo(animatorLayer).normalizedTime);
        for (int i = 0; i < bones.Length; i++)
        {
            bones[i].localPosition = Vector3.Lerp(first[i].position, second[i].position, blend);
            bones[i].localRotation = Quaternion.Slerp(first[i].rotation, second[i].rotation, blend);
            bones[i].localScale = Vector3.Lerp(first[i].scale, second[i].scale, blend);
        }
    }
}
