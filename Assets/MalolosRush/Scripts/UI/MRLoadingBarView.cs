using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>Visual-only loading-bar view. Real loading progress must come from SceneLoader.
/// The root rect is the bar's visible outer capsule; the art layers are placed around it from
/// the measured LoadingBarPack pixels, so it can be any width/height without squashing the caps.</summary>
public sealed class MRLoadingBarView : MonoBehaviour
{
    [SerializeField] RectTransform capsuleRect;       // outer capsule (what the player sees)
    [SerializeField] Image track, frame;              // 1200x200 art, sliced
    [SerializeField] RectTransform fillViewport;      // RectMask2D, anchored left, width = progress
    [SerializeField] Image yellow;                    // 1144x116 art, sliced, full width inside viewport
    [SerializeField] TMP_Text percentText;

    // LoadingBar_Track / FrameOverlay (1200x200): capsule x 4..1196, y 8..176 from top; shadow below.
    const float ArtCapsuleH = 168f, ArtPadL = 4f, ArtPadR = 4f, ArtPadTop = 8f, ArtPadBottom = 24f;
    // Inner opening inside the cream ring, relative to the capsule: tucks just under the frame.
    const float FillInsetX = 24f, FillInsetTop = 20f, FillInsetBottom = 25f;
    const float FillArtH = 116f;
    float progress;

    [SerializeField] RectTransform backing;           // optional opaque plate behind the track
    // Backing area relative to the capsule, in art pixels: corners stay inside the opaque ring.
    const float BackInsetX = 36f, BackInsetTop = 22f, BackInsetBottom = 26f;

    public void Configure(RectTransform capsule, Image trackImage, Image frameImage, RectTransform viewport, Image fill, TMP_Text label, RectTransform backingRect = null)
    {
        capsuleRect = capsule; track = trackImage; frame = frameImage; fillViewport = viewport; yellow = fill; percentText = label; backing = backingRect;
        Apply();
    }

    void Awake() { SetProgress(0f); }
    void OnRectTransformDimensionsChange() { if (capsuleRect != null && isActiveAndEnabled) Apply(); }
    public void SetProgress(float normalized) { progress = Mathf.Clamp01(normalized); Apply(); }

    void Apply()
    {
        if (!capsuleRect || !fillViewport || !yellow) return;
        float w = capsuleRect.rect.width, h = capsuleRect.rect.height;
        if (w <= 0 || h <= 0) return;
        float k = h / ArtCapsuleH;   // canvas units per art pixel
        PlaceArt(track, k); PlaceArt(frame, k);
        if (backing)
        {
            backing.anchorMin = Vector2.zero; backing.anchorMax = Vector2.one;
            backing.offsetMin = new Vector2(BackInsetX * k, BackInsetBottom * k);
            backing.offsetMax = new Vector2(-BackInsetX * k, -BackInsetTop * k);
        }

        float contentW = w - 2f * FillInsetX * k;
        float fillH = h - (FillInsetTop + FillInsetBottom) * k;
        float centerY = (FillInsetBottom - FillInsetTop) * .5f * k;   // inner opening sits slightly above centre
        fillViewport.anchorMin = fillViewport.anchorMax = new Vector2(0f, .5f);
        fillViewport.pivot = new Vector2(0f, .5f);
        fillViewport.anchoredPosition = new Vector2(FillInsetX * k, centerY);
        fillViewport.sizeDelta = new Vector2(contentW * progress, fillH);
        // The yellow art stays full-size and is revealed by clipping the viewport.
        var y = yellow.rectTransform;
        y.anchorMin = y.anchorMax = y.pivot = new Vector2(0f, .5f);
        y.anchoredPosition = Vector2.zero;
        y.sizeDelta = new Vector2(contentW, fillH);
        yellow.pixelsPerUnitMultiplier = FillArtH / Mathf.Max(1f, fillH);

        if (percentText)
        {
            var t = percentText.rectTransform;
            t.anchorMin = Vector2.zero; t.anchorMax = Vector2.one;
            t.offsetMin = new Vector2(0f, centerY); t.offsetMax = new Vector2(0f, centerY);
            percentText.fontSizeMax = Mathf.Max(16f, fillH * .8f);
            percentText.text = Mathf.RoundToInt(progress * 100f) + "%";
        }
    }

    static void PlaceArt(Image img, float k)
    {
        if (!img) return;
        var r = img.rectTransform;
        r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
        r.offsetMin = new Vector2(-ArtPadL * k, -ArtPadBottom * k);
        r.offsetMax = new Vector2(ArtPadR * k, ArtPadTop * k);
        img.pixelsPerUnitMultiplier = 1f / Mathf.Max(.0001f, k);
    }
}
