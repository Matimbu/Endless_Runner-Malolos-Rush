# MALOLOS RUSH — LIVE YELLOW LOADING BAR

This is a real UI sprite pack, not a single static bar. No Blender is required.

Files:
- LoadingBar_Track.png: empty navy/blue capsule with cream/navy rim (1200×200, transparent outside).
- LoadingBar_YellowFill.png: full bright yellow fill (1144×116, transparent outside), designed to reveal from LEFT via masking.
- LoadingBar_FrameOverlay.png: transparent CENTER and rim ONLY (1200×200), above the track/fill.
- LoadingBar_Preview_62percent.png: static appearance preview ONLY; DO NOT use for a functional bar.
- MRLoadingBarView.cs: optional Unity UI helper; connect real SceneLoader progress.

## Unity setup
1. Copy three sprite PNGs to Assets/MalolosRush/UI/LoadingBar. Texture Type = Sprite (2D and UI), Alpha Is Transparency = true, Compression None or High Quality. Use bilinear filtering; no mipmaps.
2. Inside the existing **loading Canvas**, create `LoadingBar` (RectTransform; width e.g. 520–600 scaled UI units, height 80–100; anchor bottom center in Screen.safeArea, but above safe bottom).
3. Children in visual draw order:
   - `Track` (Image with LoadingBar_Track, stretch full bar; Raycast Target OFF)
   - `FillViewport` (RectTransform, *RectMask2D*; width managed by MRLoadingBarView)
       - `YellowFill` (Image with LoadingBar_YellowFill; full width, never scale width with progress; Raycast Target OFF)
   - `FrameOverlay` (Image with LoadingBar_FrameOverlay; stretch full bar; Raycast Target OFF)
   - `PercentText` (TextMeshPro; white/cream bold, navy outline, centered on bar; no baked percentage)
4. Put MRLoadingBarView on LoadingBar. Set trackRect to the LoadingBar parent transform itself, and assign FillViewport, YellowFill and PercentText.
5. IMPORTANT: the fillViewport needs RectMask2D (not Mask). The full-width yellow bar is revealed within FillViewport as the viewport grows, keeping the same yellow gradient regardless of percentage.
6. In SceneLoader's existing progress callback, call `barView.SetProgress(p);` where p is the REAL normalized loading progress. Do not fake 62%.
7. Keep the 9:16 / 19.5:9 / 20:9 artwork selection separate. This bar is resolution-independent and should NOT be baked into background images. Hide or remove the static baked bar from backgrounds ONLY when matching clean artwork is available; do not paint over artwork without user approval.

If using image type Simple, ensure all PNG Images are stretched to the same intended RectTransform bounds; resizing should preserve the long horizontal aspect and avoid vertical distortion. Test 0%, 1%, 62%, 99%, 100% after startup and gameplay scene switches. Make a test capture on narrow tall phones and ensure the bar does not overlap tips or navigation area.

Recommended: keep progress text on a separate TMP element, not on PNG.
