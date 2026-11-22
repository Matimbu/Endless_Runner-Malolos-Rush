using UnityEngine;

/// <summary>
/// 22 Nov 2026 (DON: the Quick Quiz "not just black... an art design like in the heritage reels"): a slow, unscaled-time zoom and pan on the
/// landmark photo behind the quiz, the reels' cinematic drift. The game is frozen while the quiz is up, so it uses unscaled time.
/// </summary>
public sealed class QuizBackdropDrift : MonoBehaviour
{
    RectTransform rt; float t;

    void Awake() { rt = (RectTransform)transform; }

    void Update()
    {
        t += Time.unscaledDeltaTime;
        float u = Mathf.Min(1f, t / 14f);
        rt.localScale = Vector3.one * Mathf.Lerp(1.06f, 1.16f, u);
        rt.anchoredPosition = new Vector2(Mathf.Lerp(-18f, 18f, u), Mathf.Lerp(8f, -8f, u));
    }
}
