# Web demo build plan — 8 Dec 2026 (Claude Code)

**DON's request:** "can i deploy this game tru vercel? playable?" then "yes plan the web demo build".
**Status:** plan only. Nothing is installed, built or tested. Each phase below needs DON's go.

## Goal

A link anyone can open in a browser to play a short, smooth Malolos Rush demo. The Android APK stays the full game. The web demo must never change the Android build or the main project.

## What was measured (8 Dec)

- **Unity modules installed:** Android and Windows only. **WebGL Build Support is not installed** (Unity Hub > Installs > 6000.3.27f2 > Add modules).
- **Build scenes:** `MainMenu`, `GamePlay`.
- **Last APK (7 Dec, members' build):** 513 MB. Build report: user assets 621.5 MB uncompressed = textures 313.7 MB, meshes 265.8 MB, sounds 22.0 MB (see `PERFORMANCE_DEBUGGING_HISTORY.md`, 7 Dec).
- **Resources folders (always packed in a build, used or not):**

| Folder | Size on disk | Notes |
|---|---|---|
| `Art/Characters/Skins/Resources` | 222 MB | HD outfit previews: Festival 72 MB, Presidential 65 MB, PE 77 MB |
| `Art/Reels/Resources` | 165 MB | `ReelModels` 118 MB (cast 85 MB), `ReelMusic` 37 MB |
| `UI/Resources` | 164 MB | `HeritageMuseum_v01` 91 MB, `ShowcasePhotos` 19 MB, `LoadingScreens` 17 MB |

- **Web blockers found in code:**
  - Google sign-in uses an Android-only bridge (`Leaderboard/OnlineAccounts.cs`, `com.malolosrush.identity.GoogleIdentity`, behind `UNITY_ANDROID`). On the web it simply won't run: guest play only.
  - Haptics are Android-only and already guarded (`GameHaptics.cs`).
  - Sipa tilt reads `Input.acceleration` (`PistaGames.cs` ~line 1174). It already falls back to touch when there's no tilt; needs a check with a mouse.
- **Already web-friendly:** keyboard controls exist (A/D/arrows, Space/W/Up in `PlayerController.cs`); leaderboard and cloud save use plain web requests to Firebase (`UnityWebRequest`); no threads, no video player; saves are PlayerPrefs, which become browser storage.

## Approach

1. **Separate branch in its own folder** (git worktree, e.g. `web-demo`), so cuts never touch master or the Android build. Merge game fixes from master into it when needed, never the other way.
2. **One code switch:** a `WEB_DEMO` scripting define. All demo-only behaviour sits behind it, so the same scripts still build Android unchanged.
3. **Cut by moving, not deleting:** heavy folders are moved out of `Resources` in the web branch only (Unity's Move keeps GUIDs). Master keeps everything.

## Phases

### Phase 1 — Setup (needs DON: install the module)
- DON installs **WebGL Build Support** for 6000.3.27f2 in Unity Hub.
- Create the `web-demo` worktree and branch. Add the `WEB_DEMO` define in a Web build profile only.
- First "as is" web build to get a real size and see what breaks. Expect it to be too big; this is only a measurement.

### Phase 2 — Slim the content (target: under ~100 MB download, ideally ~60 MB)
| Cut | Saving (approx.) | Demo behaviour |
|---|---|---|
| HD outfit previews (Festival, Presidential, PE) | ~198 MB uncompressed | Outfit screens use the normal in-game runner models |
| Reels: keep 2 (Barasoain and Cathedral), move the rest out | most of 118 MB models | Other Museum cards show "Full version on Android" |
| Reel music: keep the 2 reels' tracks, lower quality | most of 37 MB | — |
| Museum art, showcase photos, loading screens: web max size 1024 | large share of 127 MB | Slightly softer images |
| All other textures: web max size 1024 | big | Fine at phone/laptop size |

### Phase 3 — Demo code (behind `WEB_DEMO`)
- Guest only: hide Google sign-in, linking and cloud save. Show "Sign in on the Android app".
- Leaderboard: view only (top 50). No score uploads from the web.
- Force **Low/Medium** graphics, shadows off, 60 fps cap.
- Developer Mode and the DEMO panel off.
- Optional: a "Download the Android app" button on Game Over.

### Phase 4 — Web settings
- Web texture compression: one format (ASTC for phones or DXT for laptops; pick after Phase 1 tests).
- Compression: **Brotli**, served with the right headers (below). Fallback if headers fail: "Decompression Fallback" on.
- Memory: set the web memory limits so the run fits on a mid-range phone browser.
- Custom web loading page with the Malolos Rush logo.

### Phase 5 — Hosting
**Vercel** works for a Unity web build: it's just static files. Add a `vercel.json` so the compressed files are served correctly:

```json
{
  "headers": [
    { "source": "/Build/(.*)\\.wasm\\.br", "headers": [
      { "key": "Content-Encoding", "value": "br" },
      { "key": "Content-Type", "value": "application/wasm" } ] },
    { "source": "/Build/(.*)\\.js\\.br", "headers": [
      { "key": "Content-Encoding", "value": "br" },
      { "key": "Content-Type", "value": "application/javascript" } ] },
    { "source": "/Build/(.*)\\.data\\.br", "headers": [
      { "key": "Content-Encoding", "value": "br" },
      { "key": "Content-Type", "value": "application/octet-stream" } ] }
  ]
}
```

Check Vercel's current file-size limits for the plan DON uses before deploying; the `.data` file is the large one. Alternatives if it doesn't fit: **itch.io** (made for Unity web games) or **Firebase Hosting** (the project already uses Firebase). DON signs in and deploys; Claude prepares the folder.

### Phase 6 — Test
| Where | Check |
|---|---|
| Chrome and Edge, laptop | Load time, menu, full lap with keyboard, every road event and mini-game with the mouse, the 2 reels, leaderboard view |
| Chrome on DON's Redmi | Loads without crashing, swipe controls, frame rate on Low |
| Safari on an iPhone (if anyone has one) | Loads, plays |

Report what was and wasn't tested, as usual.

## Decisions for DON

1. Host: Vercel, itch.io or Firebase Hosting?
2. Phones in scope, or laptop/desktop browsers only? (Laptop only is much safer.)
3. Which 2 reels to keep? (Suggested: Barasoain and Cathedral.)
4. Leaderboard on the web: view only, or hide it?

## Must be preserved

- Master, the Android build settings and the APK are not changed by any of this.
- DON's hand edits, Codex's work and the uncommitted scene and font changes on master are left alone.
- No commit or push unless DON asks.
