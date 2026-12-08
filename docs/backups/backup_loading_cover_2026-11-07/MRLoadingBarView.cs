using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>Visual-only loading-bar view. Real loading progress must come from SceneLoader.</summary>
public sealed class MRLoadingBarView : MonoBehaviour
{
    [SerializeField] RectTransform trackRect;         // 1200x200 art, scaled to desired game-UI size
    [SerializeField] RectTransform fillViewport;      // Child of track: RectMask2D; anchored left
    [SerializeField] RectTransform fullWidthYellowArt; // Child of viewport: yellow Image
    [SerializeField] TMP_Text percentText;


    const float LEFT_INSET = 28f / 1200f;
    const float RIGHT_INSET = 28f / 1200f;
    const float FILL_HEIGHT = 116f / 200f;
    float progress;

    public void Configure(RectTransform track, RectTransform viewport, RectTransform yellow, TMP_Text label)
    {
        trackRect = track; fillViewport = viewport; fullWidthYellowArt = yellow; percentText = label;
        Apply();
    }

    void Awake() { SetProgress(0f); }
    void OnRectTransformDimensionsChange() {
        if (trackRect != null && isActiveAndEnabled) Apply();
    }
    public void SetProgress(float normalized) {
        progress = Mathf.Clamp01(normalized);
        Apply();
    }
    void Apply() {
        if (!trackRect || !fillViewport || !fullWidthYellowArt) return;
        float w = trackRect.rect.width;
        float h = trackRect.rect.height;
        if (w <= 0 || h <= 0) return;
        float contentW = w * (1f - LEFT_INSET - RIGHT_INSET);
        float contentH = h * FILL_HEIGHT;
        float leftX = -w * .5f + w * LEFT_INSET;
        fillViewport.anchorMin = fillViewport.anchorMax = new Vector2(.5f, .5f);
        fillViewport.pivot = new Vector2(0f,.5f);
        fillViewport.anchoredPosition = new Vector2(leftX, -h*.065f);
        fillViewport.sizeDelta = new Vector2(contentW * progress, contentH);
        // IMPORTANT: yellow art stays full-size and is revealed by clipping the viewport.
        fullWidthYellowArt.anchorMin = fullWidthYellowArt.anchorMax = new Vector2(0f,.5f);
        fullWidthYellowArt.pivot = new Vector2(0f,.5f);
        fullWidthYellowArt.anchoredPosition = Vector2.zero;
        fullWidthYellowArt.sizeDelta = new Vector2(contentW, contentH);
        if(percentText) percentText.text = Mathf.RoundToInt(progress * 100f) + "%";
    }
}
