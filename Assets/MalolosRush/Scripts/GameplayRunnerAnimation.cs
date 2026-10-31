using UnityEngine;
using MalolosRush.Riding.SkinSwap;

/// <summary>Gameplay-only fitting and cadence; never changes shared animation assets or cutscene actors.</summary>
[DisallowMultipleComponent]
public sealed class GameplayRunnerAnimation : MonoBehaviour
{
    static readonly int RunCadence = Animator.StringToHash("RunCadence");
    // Original 1.5-scale Mixamo student, measured in Unity. Shorter-legged skins need quicker steps.
    const float ReferenceHumanScale = .769026f;
    const float ReferenceForwardSpeed = 18f;
    PlayerController player;
    Animator animator;
    bool hasCadence, hasSlideSpeed;
    float strideScale = 1f;

    public static float FitVisual(RiderSkinBinding skin, SkinDefinition definition)
    {
        // Humanoid animation is retargeted along +Z. The riding bind-pose facing vector
        // can point sideways on the original student and is only appropriate for riding.
        skin.transform.localRotation = skin.animator.isHuman ? Quaternion.identity
            : Quaternion.FromToRotation(skin.modelForward, Vector3.forward);
        if (definition != null)
        {
            skin.transform.localScale *= Mathf.Max(.01f, definition.runningScaleMultiplier);
            skin.transform.localPosition += Vector3.up * definition.runningGroundOffset;
        }
        return skin.animator.isHuman ? skin.animator.humanScale * skin.animator.transform.lossyScale.y : ReferenceHumanScale;
    }

    public void Configure(RiderSkinBinding skin, float fittedHumanScale)
    {
        if (skin == null || skin.animator == null) return;
        if (player == null) player = GetComponent<PlayerController>();
        animator = skin.animator;
        strideScale = ReferenceHumanScale / Mathf.Max(.1f, fittedHumanScale);
        hasCadence = false; hasSlideSpeed = false; hasLaneParams = false;
        if (animator.runtimeAnimatorController == null) return;
        bool left = false, right = false;
        foreach (var parameter in animator.parameters)
        {
            if (parameter.type == AnimatorControllerParameterType.Trigger)
            {
                if (parameter.nameHash == LaneLeftParam) left = true;
                else if (parameter.nameHash == LaneRightParam) right = true;
                continue;
            }
            if (parameter.type != AnimatorControllerParameterType.Float) continue;
            if (parameter.nameHash == RunCadence) hasCadence = true;
            else if (parameter.nameHash == SlideSpeedParam) hasSlideSpeed = true;
        }
        hasLaneParams = left && right;
        UpdateCadence();
    }

    void Update()
    {
        if (player == null || player.IsGameOver || player.IsMotorcycleRiding || SceneLoader.IsGameplaySuspended) return;
        UpdateCadence();
        UpdateSlide();
    }

    // ---- lane change: a short sidestep lean, only while running on the ground ----
    static readonly int LaneLeftParam = Animator.StringToHash("LaneLeft");
    static readonly int LaneRightParam = Animator.StringToHash("LaneRight");
    bool hasLaneParams;

    /// <summary>Called by PlayerController when a swipe really moves the runner to another lane.</summary>
    public void LaneChange(int direction)
    {
        if (!hasLaneParams || animator == null || !animator.isActiveAndEnabled || player == null) return;
        if (player.IsAirborne || player.IsSliding || player.IsStumbling || player.IsGameOver || player.IsMotorcycleRiding) return;
        animator.ResetTrigger(direction < 0 ? LaneRightParam : LaneLeftParam);
        animator.SetTrigger(direction < 0 ? LaneLeftParam : LaneRightParam);
    }

    // ---- slide: hold the low pose for most of the slide, and kick up dust, so it reads as a slide from behind ----
    static readonly int SlideSpeedParam = Animator.StringToHash("SlideSpeed");
    const float SlideEnterSpeed = 1.6f;     // the original Slide state speed: drop into the pose quickly
    const float SlideHoldSpeed = .25f;      // almost frozen while low
    const float SlideRecoverSpeed = 2.6f;   // stand up quickly at the end
    const float SlideEnterUntil = .30f;     // normalized clip time where the low pose starts
    const float SlideRecoverTime = .30f;    // seconds before the slide ends that the stand-up starts
    const float DustInterval = .07f;
    float slideStart = -9f, nextDust;

    void UpdateSlide()
    {
        bool sliding = player.IsSliding;
        // SlideStartedAt changes on every new slide, including one that starts the instant the last one ends
        if (sliding && !Mathf.Approximately(slideStart, player.SlideStartedAt)) { slideStart = player.SlideStartedAt; nextDust = Time.time + .05f; }

        if (hasSlideSpeed && animator != null && animator.isActiveAndEnabled)
        {
            float speed = SlideEnterSpeed;
            var info = animator.GetCurrentAnimatorStateInfo(0);
            if (sliding && info.normalizedTime >= SlideEnterUntil)
            {
                float remaining = player.SlideDuration - (Time.time - slideStart);
                // while something is overhead the slide is extended: stay down until it clears
                speed = remaining > SlideRecoverTime || remaining < 0f ? SlideHoldSpeed : SlideRecoverSpeed;
                if (remaining < 0f && info.normalizedTime >= .6f) speed = 0f;
            }
            else if (!sliding && info.normalizedTime >= SlideEnterUntil) speed = SlideRecoverSpeed;
            animator.SetFloat(SlideSpeedParam, speed);
        }

        if (sliding && Time.time >= nextDust)
        {
            nextDust = Time.time + DustInterval;
            Vector3 p = player.transform.position - player.ForwardDirection * .25f + player.RightDirection * Random.Range(-.18f, .18f) + Vector3.up * .05f;
            PoofFx.Dust(p, .4f);
        }
    }

    void UpdateCadence()
    {
        if (!hasCadence || animator == null || !animator.isActiveAndEnabled || player == null) return;
        float pace = player.EffectiveForwardSpeed / ReferenceForwardSpeed;
        // Only the Run state uses this parameter. Jump, slide, catch and stumble keep their timing.
        // Cap the exaggerated runner speeds so short-legged outfits do not turn into a frantic shuffle.
        animator.SetFloat(RunCadence, Mathf.Clamp(1.1f * pace * strideScale, .65f, 2.2f));
    }
}
