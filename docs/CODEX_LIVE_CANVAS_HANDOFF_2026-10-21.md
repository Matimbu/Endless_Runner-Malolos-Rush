# Live Unity Canvas preview — 21 October 2026

DON's Scene view showed overlapping grey legacy panels instead of the actual game UI. The game builds its Takbo screens in code; those old panels are retained as a fallback, so selecting the original Canvas did not show the new menu. DON explicitly requested a live Canvas view in the Editor.

## Installed fix

Only `C:/Users/DON/Endless_Runner/Assets/MalolosRush/Editor/UIPreview.cs` changed. Exact pre-edit backup: `Backups/UIPreview.cs`; installed source copy: `Source/UIPreview.cs`.

- Real UI auto-previews in Edit mode on MainMenu, with the last selected preview screen remembered for the Editor session. GamePlay uses the existing HUD preview builder.
- Auto-restore after opening a scene, saving a scene, a script reload, or returning from Play, when Live in Editor is enabled.
- The original source Canvas is temporarily disabled and hidden in Scene view while the preview is shown. Its previous root enabled/hidden state is restored on Clear, saving, assembly reload and before Play. No fallback panels were deleted.
- **Malolos Rush → UI Preview → Frame Live Canvas** selects and frames the actual generated UI front-on in 2D Scene view.
- **Live in Editor** toggles automatic preview. **Clear** removes the preview and turns auto-preview off; selecting a screen or enabling Live in Editor brings it back.
- Preview objects remain DontSave. This displays native generated UI elements, not a flattened screenshot. Persistent layout edits still belong in the builders; editing temporary children is not a saved layout workflow.

## Checked

Unity compilation passed; the error-log query returned zero entries. Native Scene view capture visibly showed the real school-steps Home, Takbo controls, MY ALBUM and MISSIONS / PROFILE / SHOP instead of overlapping placeholders. Verified the source Canvas was disabled/hidden during preview; Clear removed the preview and restored its enabled/visible state. Re-enabling Live in Editor recreated the preview. Scene view was front-on. Current Game view is portrait, approximately 390×693.

No scene was saved, no world landmarks/routes were edited, no runtime gameplay or save-data code changed, and no APK/Git action occurred. MainMenu already had a dirty flag from the preceding temporary catalogue validation; it was preserved, not cleared by discarding user changes. GamePlay scene switching and a new Play-mode cycle were not performed in this pass.

This supersedes the prior album handoff's manual-preview-only behavior. Album and other runtime UI content remain otherwise unchanged; the broader puzzle/wardrobe work is still pending. Continue explaining every edit for Claude and preserve DON's manual scene placements.
