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

    private void Awake()
    {
        Instance = this;
    }

    /// <summary>Call when a ZoneTransitionTrigger fires. worldPosition is where the puff spawns (e.g. the trigger's position).</summary>
    public void PlayTransition(Vector3 worldPosition)
    {
        AudioManager.Play(AudioManager.Sfx.ZoneTransition);

        if (smokePuff != null)
        {
            smokePuff.transform.position = worldPosition;
            smokePuff.Play(true);
        }

        if (flashRoutine != null) StopCoroutine(flashRoutine);
        flashRoutine = StartCoroutine(FlashRoutine());
    }

    private IEnumerator FlashRoutine()
    {
        if (screenFlash == null) yield break;

        float t = 0f;
        while (t < flashInDuration)
        {
            t += Time.deltaTime;
            SetFlashAlpha(Mathf.Lerp(0f, flashMaxAlpha, t / flashInDuration));
            yield return null;
        }
        SetFlashAlpha(flashMaxAlpha);

        yield return new WaitForSeconds(flashHoldDuration);

        t = 0f;
        while (t < flashOutDuration)
        {
            t += Time.deltaTime;
            SetFlashAlpha(Mathf.Lerp(flashMaxAlpha, 0f, t / flashOutDuration));
            yield return null;
        }
        SetFlashAlpha(0f);
        flashRoutine = null;
    }

    private void SetFlashAlpha(float alpha)
    {
        Color c = flashColor;
        c.a = alpha;
        screenFlash.color = c;
    }
}
