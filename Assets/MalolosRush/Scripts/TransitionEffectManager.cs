using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Temporary placeholder "zone transition" effect: a quick full-screen flash plus a smoke-puff
/// particle burst at the trigger point, played whenever a ZoneTransitionTrigger fires. Swap for
/// real transition VFX/animation later; ZoneTransitionTrigger only needs
/// TransitionEffectManager.Instance to exist and calls PlayTransition().
///
/// Setup: Attach to an empty "TransitionEffectManager" GameObject in GamePlay.unity. Assign
/// Screen Flash (a full-screen UI Image, alpha 0 by default) and Smoke Puff (a one-shot
/// ParticleSystem, Play On Awake off) in the Inspector.
/// </summary>
public class TransitionEffectManager : MonoBehaviour
{
    public static TransitionEffectManager Instance { get; private set; }

    [Header("Screen Flash")]
    [SerializeField] private Image screenFlash;
    [SerializeField] private Color flashColor = new Color(0.85f, 0.85f, 0.85f, 1f);
    [SerializeField] private float flashInDuration = 0.15f;
    [SerializeField] private float flashHoldDuration = 0.1f;
    [SerializeField] private float flashOutDuration = 0.3f;
    [SerializeField] private float flashMaxAlpha = 0.65f;

    [Header("Smoke Puff")]
    [SerializeField] private ParticleSystem smokePuff;

    private Coroutine flashRoutine;

    [Header("Turns & Zone Changes")]
    [Tooltip("Flash + smoke puff when the player turns a corner or enters a new zone. OFF: the corners stay clear now " +
             "and the camera swing reads fine on its own - the flash only felt wrong (user, 16 Oct). The crash flash is separate.")]
    [SerializeField] private bool flashOnTransition = false;

    private void Awake()
    {
        Instance = this;
    }

    /// <summary>Call when a ZoneTransitionTrigger fires. worldPosition is where the puff spawns (e.g. the trigger's position).</summary>
    public void PlayTransition(Vector3 worldPosition)
    {
        AudioManager.Play(AudioManager.Sfx.ZoneTransition);
        if (!flashOnTransition) return;

        if (smokePuff != null)
        {
            smokePuff.transform.position = worldPosition;
            smokePuff.Play(true);
        }

        PlayFlash(flashColor, flashMaxAlpha, flashInDuration, flashHoldDuration, flashOutDuration);
    }

    /// <summary>
    /// Flash the screen any colour - the zone transition uses it, and so does the crash. Reuses the
    /// one full-screen Image rather than each effect owning its own, so they can't ever stack up.
    /// </summary>
    public void PlayFlash(Color color, float maxAlpha, float inDuration, float holdDuration, float outDuration)
    {
        if (screenFlash == null) return;

        if (flashRoutine != null) StopCoroutine(flashRoutine);
        flashRoutine = StartCoroutine(FlashRoutine(color, maxAlpha, inDuration, holdDuration, outDuration));
    }

    // Unscaled time throughout, so the crash flash still runs after Game Over sets timeScale to 0 -
    // scaled time would freeze it mid-fade and leave the screen tinted.
    private IEnumerator FlashRoutine(Color color, float maxAlpha, float inDuration,
                                     float holdDuration, float outDuration)
    {
        float t = 0f;
        while (t < inDuration)
        {
            t += Time.unscaledDeltaTime;
            SetFlash(color, Mathf.Lerp(0f, maxAlpha, t / inDuration));
            yield return null;
        }
        SetFlash(color, maxAlpha);

        float held = 0f;
        while (held < holdDuration)
        {
            held += Time.unscaledDeltaTime;
            yield return null;
        }

        t = 0f;
        while (t < outDuration)
        {
            t += Time.unscaledDeltaTime;
            SetFlash(color, Mathf.Lerp(maxAlpha, 0f, t / outDuration));
            yield return null;
        }
        SetFlash(color, 0f);
        flashRoutine = null;
    }

    private void SetFlash(Color color, float alpha)
    {
        color.a = alpha;
        screenFlash.color = color;
    }

    public void ResetForNewRun()
    {
        StopAllCoroutines(); flashRoutine = null;
        if (screenFlash != null) SetFlash(flashColor, 0);
        if (smokePuff != null) smokePuff.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
    }

}
