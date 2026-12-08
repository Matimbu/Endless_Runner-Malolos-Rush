# Redmi name-edit session recovery

Reported by DON on the connected Redmi (24117RN76G), package `com.malolosrush.capstone`, v0.4.8 / code 13.

## Confirmed failure

The on-device name popup accepted `alucard` but displayed: “Could not restore your session. Try Google sign-in again.” The failure is in `OnlineAccounts.EnsureToken`, before username reservation or profile writes. The installed release APK is not debuggable and does not expose refresh failure details; missing secure credentials versus a server-rejected refresh token cannot be distinguished from the old build. Do not claim either specific cause is proven.

The app retained its UID/name and showed “connected” even when its session could not be restored. The popup provided only SAVE/CANCEL; Settings treated the connected pill as sign-out, without direct reauthentication.

## Patch

- `OnlineAccounts`: track `RequiresSignIn` independently of saved identity, reload secure storage before declaring a session missing, distinguish credential rejection from temporary connection/server errors, validate refreshed UID/token, preserve rotated refresh credentials, and avoid reporting a busy sync as no internet.
- `AccountGate`: offer SIGN IN AGAIN in the existing popup, preserve the typed draft through Google account selection, and restore SAVE after reauthentication. Saving remains an explicit second action; reconnecting never automatically renames an account.
- `SettingsScreen`: show SIGN IN AGAIN for an unusable session instead of claiming it is connected. No sign-out/data-reset step is required.
- No Firebase rules or live account data changed by the patch or automated tests.

Backups: `docs/backups/backup_name_session_2026-11-13/`.

## Validation

Unity compilation succeeded. `NameSessionSelfTest.Run()` passed 16 assertions using fake transport, including missing credentials, expired/invalid refresh tokens, HTTP 503, mismatched UID, successful rename after refresh, rotated token preservation, reconnect UI, preserved draft, and SAVE restoration. Tests restore the original local identity keys. No backend writes were made by the tests.

Phone screenshots/logs are in `Logs/NameEdit_Redmi/`. Remote taps were rejected by the Redmi's input-injection permission; DON reproduced the failure manually. Do not change the device's debugging security settings or clear app data.

Patched release APK build started after validation. Installation and manual Google reauthentication/name-save verification are pending until recorded below. No commit/push.

## Build completed; phone unavailable (14 Nov follow-up)

Release build succeeded in 501 seconds. Saved separately as `Builds/Android/MalolosRush_v0.4.8_NameSessionFix.apk` (486,261,246 bytes), with existing app ID/version/code unchanged. Original `MalolosRush_v0.4.8_FINAL_Nov14_code13.apk` preserved. APK signature verified; it matches the original certificate SHA-256 `916f41ca407ae85b1c811a7a96d71eb1951170aad67195b28c6f59903e39cfa7`. Patched APK SHA-256: `D54AAE5CFAB05E44123195EAE5AA9003636B2A0A73C097313579F42FDC68CA7D`.

Before the build, the installed APK SHA-256 exactly matched that original code-13 APK. DON said the phone is unavailable now. The patch has **not** been installed, and real Google reauthentication / saving the new name remains unverified.

When the phone is available, install as an update without uninstalling/clearing data, open ME → pencil → SIGN IN AGAIN, choose the same account, then explicitly SAVE the desired name. Check restart persistence and existing coins/unlocks.
