# Malolos Rush Capstone Firebase migration

## Connected configuration
- Project: malolos-rush-capstone (Spark; billing disabled).
- Database: https://malolos-rush-capstone-default-rtdb.asia-southeast1.firebasedatabase.app
- Android package approved by the user: com.malolosrush.capstone
- Android Firebase app: 1:1065179974764:android:724eb2d41c422600c09c49
- Debug SHA-1 and SHA-256 registered successfully.
- Google Auth configuration and restricted database rules deployed.
- Unity OnlineServices.json and Android application identifier switched to the new project/package.
- New SDK config: backend/firebase-capstone/google-services.json.
- Separate build output: Builds/Android/MalolosRush-Capstone-Debug.apk.
- The old malolos-rush backend, OAuth clients, app package and existing APK were not replaced.

A preliminary registration in the new project for com.malolosrush.game could not accept the old signing certificate (Google HTTP 409, duplicate package/certificate pair). It is unused. The approved capstone package has its own valid registration.

## Account isolation
Android installs this as a separate app, with separate local storage. Sign in and choose a new username in Settings.
The client also fingerprints its database URL + Google Web client ID. If that backend changes in an existing installation, it clears cached board/session credentials and returns to guest identity while preserving local score rows and their original ownership.
Guest score import remains explicit; old account scores are not silently assigned to a new identity.

## Score-sync failures fixed
- SyncNow now queues requests received while another online operation is busy instead of discarding them.
- Conditional-write HTTP 412 conflicts refetch and retry up to two times.
- Failed profile reads and score uploads report HTTP status while preserving pending local scores.
- A successful score upload with a failed board refresh reports the refresh as pending.

Validation:
- OnlineScoreSyncSelfTest.Run passed: busy request retained, new best uploaded/acknowledged, conflict retried, rejected score retained, later retry acknowledged.
- Tests use fake transport and temporary SQLite and restore preferences/database state.
- New database live anonymous checks passed: bounded leaderboard HTTP 200; root, unbounded runner listing and username reservations HTTP 401.
- Configuration verified against the approved package and new backend before building.

## Device acceptance still needed
Install the separate capstone APK. Sign in with Google and save a username.
Finish a run, check the online high score, then finish a higher-scoring run and check it again (also from a second phone if available).
Disconnect, finish another best, reconnect, and confirm it uploads while the app is open.
The phone-specific reported failure has not yet been reproduced against a real Google session here; inspect the new HTTP status if it persists.
