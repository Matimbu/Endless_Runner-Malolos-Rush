# HUD polish — 28 October 2026

Requested: quieter power-up feedback, compact effect indicators, subtle transitions, notification priorities and repeat suppression.

- Installed personal skills `game-ui-design` and official Unity `ui-ugui` using skill-installer.
- Edited existing RelicToastUI and RelicSetHUD builders. Backups of the pre-edit working files are in `_Backups/HUD_2026-10-28/` (these files already contained uncommitted work).
- Power-up pickups use status chips only, including parade and untimed shield. Chips are 304 × 58 design units, fade in/out over 0.18s, retain duration/1 HIT labels and progress bars. Expiry uses steady amber instead of flashing red.
- Toasts use 560-wide cream cards, wrapped body text sized to content, subtle 0.2s fades/6-unit entry motion, and a 0.65s quiet interval. Routine messages last 1.2–2.2s; facts retain at least 2.5 fully readable seconds with extra time based on text length.
- Stable priority order: milestone, fact discovery, routine. Waiting routine messages cap at three; total waiting messages cap at 24. Higher-priority messages may replace a lower-priority routine message; fact callbacks are never evicted. Duplicate current/waiting messages and routine repeats within eight seconds of completion are suppressed. Current messages finish before the next priority is selected.
- Fact callbacks still run only after the full readable foreground interval. Accepted flags prevent rejected queue entries from being marked queued by RelicSetHUD. Reset clears queue and repeat history. Existing pause/showcase suppression retained.
- No saved scenes, gameplay effect durations, currency, unlocks or PlayerPrefs changed. No commit or APK build.

Validation: Unity compiled updated scripts. Isolated preview-scene checks passed admission, duplicate suppression, routine cap, admission of a fact behind a routine backlog, callback not firing on admission, and reset. Portrait preview at 760 × 1350 visually inspected: `_Backups/HUD_2026-10-28/HUD_preview.png`. Preview uses sample chip labels, not an actual gameplay run. Initial render cleanup logged a target-texture disposal error; corrected cleanup (detach camera target before disposal) passed separately. git diff --check passed.

Still to check on device: animation feel during a real run, multiple overlapping effects, long localized text and notch safe areas. Existing unrelated dirty scene state preserved.
