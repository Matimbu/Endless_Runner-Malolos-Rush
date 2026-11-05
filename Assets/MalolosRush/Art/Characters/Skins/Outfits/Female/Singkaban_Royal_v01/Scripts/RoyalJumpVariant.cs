using UnityEngine;

/// <summary>DON (3 Nov): her jumps alternate - normal, festival spin, normal, spin. Switches only after a jump ends, so a jump never changes mid-air.</summary>
[RequireComponent(typeof(Animator))]
public sealed class RoyalJumpVariant : MonoBehaviour
{
    [Tooltip("Editor testing: -1 alternate, 0 always normal, 1 always spin")]
    public int force = -1;
    static readonly int Param = Animator.StringToHash("JumpVariant");
    static readonly int Jump = Animator.StringToHash("Base Layer.Jump"), Spin = Animator.StringToHash("Base Layer.JumpSpin");
    Animator animator;
    RuntimeAnimatorController checkedController;
    bool hasParam, wasJumping, nextSpin;

    void Awake() => animator = GetComponent<Animator>();

    bool InJump(AnimatorStateInfo s) => s.fullPathHash == Jump || s.fullPathHash == Spin;

    void Update()
    {
        // PlayerSkinController assigns her controller after Instantiate, so Awake would see the prefab's, not the one with JumpVariant
        if (animator.runtimeAnimatorController != checkedController)
        {
            checkedController = animator.runtimeAnimatorController;
            hasParam = false;
            foreach (var p in animator.parameters) if (p.nameHash == Param) hasParam = true;
        }
        if (!hasParam) return;
        bool jumping = InJump(animator.GetCurrentAnimatorStateInfo(0)) || (animator.IsInTransition(0) && InJump(animator.GetNextAnimatorStateInfo(0)));
        if (wasJumping && !jumping) nextSpin = !nextSpin;
        wasJumping = jumping;
        // every frame, not only on a change: the run reset calls Animator.Rebind(), which puts JumpVariant back to 0
        if (!jumping) Set();
    }

    void Set()
    {
        if (hasParam) animator.SetInteger(Param, force >= 0 ? force : nextSpin ? 1 : 0);
    }
}
