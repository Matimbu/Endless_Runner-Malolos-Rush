using TMPro;
using UnityEngine;

/// <summary>Run HUD for Heritage Relics (3 Nov 2026): the relic count pill (built by GameplaySkin like the coin pill), a short
/// punch and a small gold "+1" that rises and fades beside it. Presentation only: the count comes from GameManager.RelicsThisRun.</summary>
public sealed class HeritageRelicHUD : MonoBehaviour
{
    GameManager manager;
    TMP_Text count, plusOne, mirror;
    float punchAge = 1, plusAge = 1;
    const float PunchTime = .22f, PlusTime = .7f;
    Vector2 plusStart;

    /// <summary>count = the pill's number; mirror = the coin number, whose visibility this HUD follows (hidden at Game Over).</summary>
    public void Init(GameManager game, TMP_Text countText, TMP_Text visibilityMirror)
    {
        manager = game; count = countText; mirror = visibilityMirror;
        plusOne = MalolosUI.Text(count.rectTransform.parent, "+1", 40, MalolosUI.TitleFont, MalolosUI.Yellow);
        plusOne.name = "HeritageRelicPlusOne";
        plusOne.raycastTarget = false;
        MalolosUI.Outlined(plusOne, .24f, .6f);
        var rt = plusOne.rectTransform;
        rt.anchorMin = rt.anchorMax = count.rectTransform.anchorMin;
        rt.pivot = new Vector2(.5f, .5f);
        rt.sizeDelta = new Vector2(90, 50);
        // Rises from just above the number, clear of the pause button on the right.
        plusStart = count.rectTransform.anchoredPosition + new Vector2(-count.rectTransform.sizeDelta.x * .5f + 40, 38);
        rt.anchoredPosition = plusStart;
        plusOne.gameObject.SetActive(false);
        if (manager != null) manager.RelicsThisRunChanged += Changed;
        Changed(manager != null ? manager.RelicsThisRun : 0);
        punchAge = plusAge = 1;
    }

    void OnDestroy() { if (manager != null) manager.RelicsThisRunChanged -= Changed; }

    void Changed(int value)
    {
        if (count == null) return;
        bool gained = value > 0 && count.text != value.ToString();
        count.text = value.ToString();
        if (!gained) return;
        punchAge = 0;
        plusAge = 0;
        plusOne.gameObject.SetActive(true);
    }

    void LateUpdate()
    {
        if (count == null) return;
        bool visible = mirror == null || mirror.gameObject.activeInHierarchy;
        if (count.gameObject.activeSelf != visible) count.gameObject.SetActive(visible);
        float dt = Mathf.Min(Time.unscaledDeltaTime, .05f);   // unscaled: the pop still finishes if a showcase slows time

        if (punchAge < PunchTime)
        {
            punchAge += dt;
            float k = Mathf.Clamp01(punchAge / PunchTime);
            count.transform.localScale = Vector3.one * (1 + .3f * Mathf.Sin(k * Mathf.PI));
        }
        else count.transform.localScale = Vector3.one;

        if (plusAge < PlusTime && visible)
        {
            plusAge += dt;
            float k = Mathf.Clamp01(plusAge / PlusTime);
            plusOne.rectTransform.anchoredPosition = plusStart + new Vector2(0, 46 * (1 - (1 - k) * (1 - k)));
            plusOne.alpha = k < .6f ? 1 : 1 - (k - .6f) / .4f;
            plusOne.transform.localScale = Vector3.one * (k < .15f ? Mathf.Lerp(.6f, 1.15f, k / .15f) : 1f);
        }
        else if (plusOne.gameObject.activeSelf) plusOne.gameObject.SetActive(false);
    }
}
