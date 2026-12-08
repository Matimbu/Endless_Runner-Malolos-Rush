# Cloud Save deployment — 6 November 2026

DON reported that Google sign-in succeeded, but tapping Play opened Settings. CloudSave.CanMutate intentionally blocks a newly signed-in account until cloud restoration/activation. Read-only inspection showed the live database lacked the saves rule, so the account could not complete restoration. DON explicitly authorized deployment and asked for the live leaderboard to work.

Firebase CLI deployed the tested database rules from backend/firebase-capstone/database.rules.json to project malolos-rush-capstone, instance malolos-rush-capstone-default-rtdb. CLI syntax validation and release succeeded. Auth provider and app configuration were not deployed. The existing runners and usernames rules were preserved.

Live read-back confirmed the saves, runners and usernames nodes are in the deployed rules. Anonymous production smoke checks: bounded leaderboard HTTP 200 (one entry returned), root HTTP 401, unbounded runners HTTP 401, username reservations HTTP 401. These are read-only checks; no production player save or score was written. The previous local emulator suite passed 108 checks.

DON should return to Settings on the phone, wait/retry sync, and if offered USE LOCAL, confirm only after checking this is the intended guest progression. START FRESH can replace active account progress and should not be chosen casually. Wait for Cloud Save Synced or Cloud Restore Complete, return Home and tap Play. If the screen reports a conflict, another device, or an error, preserve the phone data and report the exact message. An authenticated save upload, score submission, Play and two-device restoration have not yet been verified on a real phone.

NEXT_SESSION.md was backed up at docs/backups/backup_cloud_save_deployment_2026-11-06/NEXT_SESSION.before-deployment.md. No scene edit, APK build, commit or push in this deployment turn. The full implementation and rollback details are in GOOGLE_CLOUD_SAVE_2026-11-06.md; its prior no-deployment status is superseded by this document.
