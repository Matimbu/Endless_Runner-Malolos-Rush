using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Shows a short "Relic Collected: X" popup above the screen when RelicManager fires
/// OnRelicCollected, then hides itself again after Display Duration.
///
/// Attach to a Canvas child GameObject in GamePlay.unity (e.g. "RelicToast") holding an
/// optional icon Image + a TMP_Text. Toast Root can be this same GameObject or a child
/// group - whatever gets SetActive(true/false) to show/hide the popup.
/// </summary>
public class RelicToastUI : MonoBehaviour
{
    [SerializeField] private GameObject toastRoot;
    [SerializeField] private TMP_Text toastText;
    [Tooltip("Optional - leave empty until relic icon art exists.")]
    [SerializeField] private Image toastIcon;
    [SerializeField] private float displayDuration = 3f;

    private Coroutine hideRoutine;

    private void Start()
    {
        // Subscribed in Start (not OnEnable) so RelicManager.Awake has definitely already
        // run and set Instance, regardless of script execution order.
        if (RelicManager.Instance != null)
            RelicManager.Instance.OnRelicCollected += ShowToast;
        else
            Debug.LogWarning("RelicToastUI: no RelicManager found in the scene - toast will never show.");

        if (toastRoot != null) toastRoot.SetActive(false);
    }

    private void OnDestroy()
    {
        if (RelicManager.Instance != null)
            RelicManager.Instance.OnRelicCollected -= ShowToast;
    }

    private void ShowToast(RelicDefinition relic)
    {
        if (relic == null || toastRoot == null) return;

        if (toastText != null)
            toastText.text = "Relic Collected: " + relic.relicName;

        if (toastIcon != null && relic.icon != null)
            toastIcon.sprite = relic.icon;

        toastRoot.SetActive(true);

        if (hideRoutine != null) StopCoroutine(hideRoutine);
        hideRoutine = StartCoroutine(HideAfterDelay());
    }

    private IEnumerator HideAfterDelay()
    {
        yield return new WaitForSeconds(displayDuration);
        if (toastRoot != null) toastRoot.SetActive(false);
        hideRoutine = null;
    }
}
