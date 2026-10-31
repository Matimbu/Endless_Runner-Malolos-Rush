# Google accounts and offline leaderboard — Android

## Connected project (28 October 2026)

- Firebase project: `malolos-rush` (confirmed by DON).
- Android application: `com.malolosrush.game`; Firebase app ID `1:720889808324:android:db72f939572fccbe9f5091`.
- Google sign-in enabled through Firebase Auth deployment; debug SHA-1 and SHA-256 registered.
- Realtime Database: `https://malolos-rush-default-rtdb.asia-southeast1.firebasedatabase.app` (Singapore).
- `Assets/MalolosRush/Resources/OnlineServices.json` now contains the generated app API key, Google Web client ID and database URL. `backend/firebase/google-services.json` retains the generated Android SDK config for reference. These files contain public client configuration, not privileged credentials.
- Rules passed Firebase's deployment dry run and were published. Anonymous client checks passed: the bounded Top 5 query returns HTTP 200; database-root, unbounded runners, and username-reservation reads return HTTP 401.
- Re-run public access checks with `node backend/firebase/check-public-access.mjs`. Re-deploy from `backend/firebase` with `npx -y firebase-tools@latest deploy --only auth,database --project malolos-rush`.
- A physical Android phone is still needed to verify Google account selection and offline score upload after reconnecting. No phone was connected during setup. The Editor intentionally does not emulate Google authentication.
- The full online test APK built successfully at `Builds/Android/MalolosRush-Online-Debug.apk` (362,826,712 bytes, ARM64). Android signature verification passed and matched both Firebase-registered debug certificate fingerprints. See [phone test steps](ONLINE_ANDROID_TEST.md).

## Implemented locally

- A startup screen with **Continue with Google** and **Play as Guest**. A returning account can continue offline under its cached username.
- The native Google account chooser uses Android Credential Manager. Firebase exchanges the Google token and verifies the Gmail identity. No game password or Gmail password field.
- First online sign-in reserves a case-insensitive, unique username: 3–12 ASCII letters, numbers or underscores. Online renaming requires a connection. Profile > **ACCOUNT** reopens the account screen.
- SQLite saves every finished run with its owner. Guest runs stay local until **ADD GUEST SCORES TO ACCOUNT** is explicitly selected. Earlier on-device scores migrate into the device guest profile.
- Sync retains pending scores after failures/restarts. It retries every 30 seconds, on app resume, and after a run. Only the highest run needs uploading; acknowledgement clears only that owner's accepted scores. Firebase stores one best per player. ETags and rules prevent racing writes from lowering a high score.
- High Scores has separate **ON THIS PHONE** and **ONLINE HIGH SCORES** views. Downloaded online results remain visible offline, with their fetch time. Top-three rank medals remain local; the profile's existing achievement badge still says COMING SOON. No new badge progression was invented.
- Refresh tokens are encrypted with an Android Keystore AES key and written to no-backup app storage. Passwords are never collected. Local score ownership is separate from authentication and remains usable offline.

## Required once before Google login works

The project above is already connected. The steps below document how to reproduce setup for another project or replace its credentials. Empty configuration deliberately leaves guest play available and reports that online setup is pending.

1. Open the [Firebase console](https://console.firebase.google.com/) and create a project. Analytics is optional for this feature. No server functions or paid plan are required by this implementation.
2. Register the Android app with the exact package **com.malolosrush.game**. Add the SHA-1 and SHA-256 fingerprints of the key used to sign the APK. Include both the debug key and your defense/release key if both builds will be used. A Play-distributed build also needs the Play App Signing certificate fingerprints.

   This computer's existing Android debug certificate (checked 28 October 2026):
   - SHA-1: `76:B2:62:D5:D9:68:30:B8:21:CF:12:D6:13:84:AD:9A:13:72:9F:1D`
   - SHA-256: `91:6F:41:CA:40:7A:E8:5B:1C:81:1A:7A:96:D7:1E:B1:95:11:70:AA:D6:71:95:B2:8C:6F:59:90:3E:39:CF:A7`

   These are public certificate fingerprints, not signing keys. A release key needs its own fingerprints.
3. Under **Authentication > Sign-in method**, enable **Google**, select the project support email, and save. Configure the Google OAuth consent screen if requested. If OAuth is in testing mode, add your defense/test Gmail accounts as test users.
4. Find the OAuth **Web application client ID** for the same project (often `default_web_client_id` in the downloaded `google-services.json`). This is **not** the Android OAuth client ID. Find the Firebase **Web API Key** in Project Settings > General. Both are app configuration values, not service-account secrets.
5. Create **Realtime Database** (not Firestore) in locked mode. Copy the full HTTPS database URL, including its regional hostname when present. In the database **Rules** tab, paste and publish [database.rules.json](../backend/firebase/database.rules.json). Do not use public read/write test mode.
6. Fill in `Assets/MalolosRush/Resources/OnlineServices.json`:

   ```json
   {
     "firebaseApiKey": "YOUR_FIREBASE_WEB_API_KEY",
     "databaseUrl": "https://YOUR_DATABASE.REGION.firebasedatabase.app",
     "googleWebClientId": "YOUR_WEB_CLIENT_ID.apps.googleusercontent.com"
   }
   ```

   Use the exact database URL from Firebase; some projects use `firebaseio.com`. Never put a client secret, service-account JSON, database secret or private key in Unity assets. This REST integration does not require the Firebase Unity SDK or the Google Services Gradle plugin.

7. Build for Android with internet available for the first Gradle dependency download. The included `.androidlib` pins Credential Manager 1.3.0 and Google ID 1.1.1, using SDK 35 and the project's existing minimum API 25. Unity's default repositories already include Google Maven and Maven Central. `OnlineAndroidBuild` enables AndroidX in the generated project, including when a custom properties template is used.
8. Install the APK on a Google Play Services device and run the checklist below. The Unity Editor supports guest flow; the native chooser requires Android.

## Defense acceptance checklist

1. Fresh install in airplane mode: choose a guest username, play, finish a run, restart the app, and confirm the local best remains.
2. Connect, choose **Continue with Google**, and select a verified `@gmail.com` account. Choose a username. On another account/device, the same name in different capitals must be rejected.
3. Confirm guest scores do not upload by default. Tap **ADD GUEST SCORES TO ACCOUNT**, then verify the player's best appears in online high scores on a second phone.
4. Disconnect while signed in, play multiple runs, and restart offline. Choose **CONTINUE / PLAY OFFLINE**. Reconnect: within about 30 seconds the highest run should appear on both phones. Lower runs must never reduce it.
5. Sign out to guest, then sign into another Google account. Confirm it does not receive the first account's scores. Check switching back restores its own personal best.
6. Rename online and refresh the other phone's board. Try to reserve the same name simultaneously on two phones: only one should succeed. An old name is released after a successful rename; a failed cleanup can leave it reserved for its original owner until an administrator cleans it up.
7. Cancel Google login, lose connection mid-upload, and reopen the cached online board offline. Gameplay must remain available and scores must remain queued.
8. In Firebase Rules Playground/emulator, reject unauthenticated writes, non-Gmail/unverified/non-Google identities, writes to another UID, duplicate usernames, lower scores, fractional/negative scores, extra profile fields, and root/profile-list reads without the bounded leaderboard query. Allow a verified Gmail Google user to reserve their name and update their own best. Real Firebase rules/device testing is still required before presenting this as live online functionality.

## Verification and limits

`Tools > Malolos Rush > Test Offline Accounts` runs an isolated SQLite test without changing the player's real database. The checks cover account isolation, explicit guest adoption, failed uploads, persistence, acknowledgement boundaries, and leaderboard ordering.

Verified on 28 October 2026: all 12 isolated Unity checks passed; the C# runtime assembly compiled; the native Android library assembled successfully with Gradle; Firebase accepted and published the rules; and all four live public-access checks passed. The account screen, guest entry and reopening Account from Profile were also checked in Unity, including a text-wrapping fix. Live Google OAuth and score synchronization still require the Android acceptance checklist above.

This is a capstone-friendly offline leaderboard, not cheat-proof competitive ranking: a modified Android client can submit fabricated scores for its own account. Rules verify identity, ownership, shape and monotonic scores; they cannot prove offline gameplay happened. Coins, wardrobe, relics and achievement progress remain device-local; only the best run's score/coins/distance are sent to the leaderboard. Clearing app data/uninstalling removes unsynced runs and guest scores. Account deletion is not implemented here; add an in-app deletion flow before a public release requiring it.

References: [Android Google sign-in](https://developer.android.com/identity/sign-in/credential-manager-siwg-implementation), [Firebase Auth REST](https://firebase.google.com/docs/reference/rest/auth), [Firebase database REST](https://firebase.google.com/docs/reference/rest/database), [database rule reference](https://firebase.google.com/docs/reference/security/database).
