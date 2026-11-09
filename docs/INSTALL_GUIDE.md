# Malolos Rush: how to install the test APK

For testers and the capstone defense. The game is not on the Play Store: it is a test build you install yourself.

## What you need
- An Android phone, Android 7.1 (API 25) or newer. 64-bit (ARM64) phones only.
- About 1.5 GB of free space (the APK is about 0.5 GB and the phone unpacks it on install).
- Internet is optional: you can play offline. Google sign-in, the online leaderboard and the cloud save need internet.

## Install on the phone (no PC)
1. Copy `MalolosRush-Capstone-Debug.apk` to the phone (cable, Google Drive or a USB stick).
2. Open the file in the phone's Files app and tap it.
3. If Android says "for your security your phone is not allowed to install unknown apps", tap Settings, allow your Files app to install apps, then go back and tap the file again.
4. Tap Install, then Open.

## Install from a PC with a USB cable
1. On the phone: Settings > About phone > tap Build number 7 times, then Settings > Developer options > turn on USB debugging.
2. Plug the phone in and tap Allow on "Allow USB debugging?".
3. In a terminal on the PC: `adb install -r MalolosRush-Capstone-Debug.apk`
   (`-r` updates an existing install and keeps its data.)

## First launch
- Play as a guest straight away, or open Settings and sign in with Google (a verified `@gmail.com` account) to use the leaderboard and cloud save.
- Permissions used: internet, network state, vibration. The game asks for nothing else.

## Remove it
Settings > Apps > Malolos Rush > Uninstall. Local progress is deleted with the app. A signed-in account's progress stays in the cloud save.

## Notes for the paper
- This is a development (debug) build signed with a debug key, so Play Protect may show a warning; choose "Install anyway".
- A release build (smaller, signed for the Play Store) has not been made yet.
