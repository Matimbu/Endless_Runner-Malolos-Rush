# ME name editing — 22 October 2026 (v06 add-on)

Current page structure remains the v05 profile hub -> separate Customize page. Read CODEX_ME_PROFILE_CUSTOMIZE_2026-10-22.md for that flow.
User requested: players should be able to enter/change their name on ME.

## Installed
Only Assets/MalolosRush/Scripts/UI/PlayerProfileScreen.cs changed.
ME identity card now has an 84-unit EDIT NAME button under the name.
It opens a Takbo modal with prefilled current name, input field, character count, CANCEL and SAVE NAME.
The background becomes non-interactive while the modal is open. Escape closes the modal before closing ME.
Blank/whitespace-only names cannot save; Save greys out. Typed/pasted names use the existing 12-character ScoreDatabase.MaxNameLength limit. Control characters are rejected by input validation. Save trims surrounding whitespace using ScoreDatabase.CleanName.
Save updates ScoreDatabase.LastName (existing LeaderboardLastName preference), the visible profile name and initial badge immediately. Cancel writes nothing. The field retains the entered name's case in storage; the profile heading follows the existing uppercase styling.
Keyboard Submit uses the same Save handler. In Play, opening activates the text field, and reported mobile keyboard area moves the modal upward to keep controls visible.
Historical SQLite score rows are not renamed. The saved name applies to the profile and future score entries through the existing score system.
No ScoreDatabase, leaderboard, wardrobe, Settings, Album, gameplay or scene edits; no new save keys.

## Backups / delivery
C:/Users/DON/Blender Projects/ChatGPT/UI_ME_v06_codex_version/Backups_20261022:
PlayerProfileScreen.cs immediately before name editing, plus NEXT_SESSION.md before the new entry.
Current source, README, CHANGELOG and native captures are in UI_ME_v06_codex_version.
me_profile_1920/2160.png show EDIT NAME; edit_name_1920/2160.png show the modal.
As in v05, preview fixture uses 3/8 relics solely to exercise the progress bar, not to represent or change actual inventory.
Preserve current user names/coins; do not restore old screenshot values from earlier handoffs.

## Verification
Unity compilation and console error query passed (zero errors).
Editor tests on an isolated temporary canvas checked:
- Correct prefill, tap-enabled input and 12-character setting.
- Underlying Customize disabled while modal controls stay interactable; background restored on Cancel.
- Cancel does not save; whitespace-only input is rejected without closing.
- Save trims and persists, immediately refreshes profile text, and survives rebuilding/reopening ME.
- Long pasted/programmatic text is clamped to 12 as well as the input's normal typing limit.
- Control-character rejection and keyboard Submit callback saving/closing.
- Existing top-score row IDs/names/scores, coins, equipped skin and hair remained unchanged.
Original LeaderboardLastName value and existence restored in finally after tests; coins stayed 7071.
Actual Unity profile/modal images inspected at 1080x1920 and captures also made at 1080x2160.
This is Editor callback/layout verification, not physical keyboard or mobile IME testing; keyboard area behavior needs an actual phone check.
No scene switch, scene save, commit or build.
