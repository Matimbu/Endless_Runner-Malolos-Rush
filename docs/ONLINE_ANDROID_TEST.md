# Install and test the online Android build

APK: `Builds/Android/MalolosRush-Online-Debug.apk`.

Build verified on 28 October 2026: **362,826,712 bytes** (about 363 MB), package `com.malolosrush.game`, version `0.4.2` / code `6`, **ARM64**, minimum Android API 25 (Android 7.1), target API 36. APK signature verification passed; its SHA-1 and SHA-256 match the certificates registered in Firebase.

APK SHA-256: `639c59ac7309364e4a43941cf7e3de290e688d20cf5ab32179e846cefb6d287f`.

This is a debug-signed test build for sideloading. Its signing certificate is registered with the Firebase project `malolos-rush`. The build keeps the project's IL2CPP backend and existing gameplay scenes.

1. Copy the APK to your Android phone, open it, and follow Android's installation prompt.
2. Start Malolos Rush with internet available. Tap **Continue with Google**, select your Gmail account, and finish Google's account prompt.
3. Choose a unique username with 3–12 letters, numbers or underscores, tap **SAVE USERNAME**, then **CONTINUE / PLAY OFFLINE**.
4. Finish a run. Open Profile > **HIGH SCORES** > **ONLINE HIGH SCORES** and tap **REFRESH**. The run's score should appear under your username. A second phone/account can verify the shared board.
5. Turn off internet, finish a higher-scoring run, close and reopen the game offline, and choose **CONTINUE / PLAY OFFLINE**. Reconnect and leave the app open for about 30 seconds. Refresh the online board; it should show the new best.
6. To publish earlier guest runs, open Profile > **ACCOUNT** after signing in and tap **ADD GUEST SCORES TO ACCOUNT**. Guest scores are not automatically assigned to a Google account.

If Google sign-in fails, record the message and phone model. Check internet access, Google Play Services, and that the APK was signed with the registered debug certificate. If the app is later built with a release/Play signing key, register that key's SHA-1/SHA-256 in Firebase too.

Cloud setup and public-read protections have been checked. Google account selection and score synchronization on an actual Android device remain the final acceptance tests.
