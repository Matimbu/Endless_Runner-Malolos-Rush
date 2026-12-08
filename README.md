<p align="center">
  <img src="docs/images/logo/MalolosRush_Logo.png" width="420" alt="Malolos Rush: Heritage Runner logo">
</p>

# 🏃‍♂️ Malolos Rush

### A 3D Low-Poly Endless Runner • Malolos, Bulacan 🇵🇭

> **Run. Dodge. Survive the chase. Experience Malolos.**

**Malolos Rush** is a 3D low-poly endless runner created as a capstone project. Players run through Malolos-inspired streets, dodge traffic and obstacles, collect coins, power-ups and Heritage Keys, and escape a pursuing guard while passing recognizable local landmarks. The Keys unlock a **Heritage Museum** of short cinematic reels about Malolos history, each with its sources shown on screen.

The game combines **fast-paced endless-runner gameplay** with a stylized interpretation of **Malolos' streets, landmarks, vehicles, food, festivals and history**.

> 🎓 **Capstone final — version 0.4.8 (November 2026).** This is the version presented at the final oral defense on **14 November 2026**. See [Final state](#-final-state-capstone-v048) for what is in it and what was tested.
>
> 🎉 **After the defense (15 Nov – 7 Dec 2026):** the panel asked for more challenge, so the game gained new power-ups, a jump pad and rooftop run, the Tanong Gate lane quiz, themed road events and Filipino laro ng lahi mini-games. See [Post-defense update](#-post-defense-update-15-nov--7-dec-2026), with screenshots.

<p align="center">
  <img src="docs/images/demo_2026-12-01/01_karatig_shout.png" width="190" alt="Karatig Jeepney Rush road event">
  <img src="docs/images/jumppad_meshy_trail_2026-11-23.png" width="190" alt="Rooftop run after a jump pad">
  <img src="docs/images/demo_2026-12-01/10_palosebo_play.png" width="190" alt="Palosebo mini-game">
  <img src="docs/images/demo_2026-12-01/16_kalesa_play.png" width="190" alt="Kalesa Ride mini-game">
</p>

---

## 🎮 Game Features

**Running**
- 🏃 **3-Lane Endless Running** — eased lane changes, a designed jump with an air drop, and an animated slide.
- 🗺️ **A Real Malolos Loop** — a ~2.7 km route following the real street order, from STI College past the flyover, Barasoain, Casa Real, the Cathedral and the Bahay Paaralan ng Kababaihan, on a gently curved "world bend" road.
- 🚗 **Living Traffic** — vehicles stop and queue at junctions with brake lights, and pile up after a crash.
- 🎯 **Decision-Making Lanes** — curated row patterns force a choice of lane instead of random clutter, with one clean coin line per stretch.
- 👮 **Guard Chase** — the guard closes in when you stumble on a pothole; stumble twice and you are caught.
- 🏛️ **Landmark Showcases** — slow-motion moments that turn the camera onto Malolos landmarks, with an optional reading pause.
- 💚 **Revive** — spend coins to continue when a run ends.

**Local power-ups** (each one is Malolos food, transport or culture)

| Power-up | Effect |
|---|---|
| 🥐 **Sticky Ensaymada** | Pulls nearby coins |
| 🍰 **Inipit Rush** | Speed + bonus points |
| 🐴 **Kalesa** | Safe ride + coin magnet |
| 👒 **Salakot Shield** | Blocks one hit |
| 🎉 **Singkaban Festival** | Dancers clear traffic |
| 🩴 **Tsinelas Boots** *(new)* | Higher, longer jumps |
| 💰 **Double Pera** *(new)* | Every coin counts ×2 |
| 🕯️ **Hint Candle** *(new)* | Next Tanong Gate shows the answer |
| 🏍️ **Motorbike** *(new)* | Fast ride + double jump onto roofs |

**Heritage and progress**
- 🗝️ **Heritage Keys** — picked up during runs, banked at Game Over, spent in the Museum and on outfits.
- 🎬 **Heritage Museum & Reels** — cinematic reels about Barasoain, the Cathedral, Casa Real, Bautista House, the Women of Malolos, local food, the kalesa and the Singkaban festival. Five **Myth vs Fact** reels play after their landmark. Every factual caption shows its source (NHCP markers, laws, official city and province records, scholarly articles).
- 👕 **Runner Outfits** — the STI uniforms plus heritage sets (Barong Tagalog, Katipunero, Farmer, Del Pilar, Singkaban Festival Barong and Traje de Mestiza, Emilio Aguinaldo 1899).
- 📒 **My Ledger, Album & Stamp Book** — run records, explored zones and landmark stamps.
- 🏆 **Online Leaderboard** — sign in with a Gmail account; a scrollable board of up to 50 runners, with gold, silver and bronze medals.
- ☁️ **Cloud Save** — coins, Keys, outfits and unlocks follow the Google account to another phone. Guest play works fully offline.

**Phone-friendly**
- ⚙️ **Low / Medium / High graphics** — weaker phones start on Low automatically.
- ♻️ **Object pooling, LODs and fog** keep the run smooth on mid-range Android phones (measured ~59 fps on a Helio G99 phone, Release build, Low).

---

## 📲 Download

| Build | Date | Download |
|---|---|---|
| **v0.4.8 — Capstone final (defense build)** | November 11, 2026 | Shared by the team directly (APK file `MalolosRush_v0.4.8_FinalDefense_Nov14.apk`, ~490 MB, ARMv7 + ARM64). Details in [`docs/APK_BUILDS.md`](docs/APK_BUILDS.md). |
| v0.4.7 — Release build for testing and survey | November 10, 2026 | See [`docs/APK_BUILDS.md`](docs/APK_BUILDS.md) |
| v0.4.6 — Test build (release-signed) | October 30, 2026 | [Download APK](https://github.com/Matimbu/Endless_Runner-Malolos-Rush/releases/tag/v0.4.6) |
| v0.4.5-dev — World bend + mobile LOD/fog check | October 30, 2026 | [Download APK](https://github.com/Matimbu/Endless_Runner-Malolos-Rush/releases/tag/v0.4.5-dev) |
| v0.4.4-dev — World bend + mobile LOD/fog check | October 30, 2026 | [Download APK](https://github.com/Matimbu/Endless_Runner-Malolos-Rush/releases/tag/v0.4.4-dev) |
| v0.4.3-dev — World bend on Android | October 30, 2026 | [Download APK](https://github.com/Matimbu/Endless_Runner-Malolos-Rush/releases/tag/v0.4.3-dev) |
| Core Test v01 — Core gameplay checkpoint | October 25, 2026 | [Download APK](https://github.com/Matimbu/Endless_Runner-Malolos-Rush/releases/tag/core-test-v01) |
| v0.4.2-dev — Corner turns and guard chase | October 20, 2026 | [Download APK](https://github.com/Matimbu/Endless_Runner-Malolos-Rush/releases/tag/v0.4.2-dev) |
| v0.4.1-dev | October 19, 2026 | [Download APK](https://github.com/Matimbu/Endless_Runner-Malolos-Rush/releases/tag/v0.4.1-dev) |
| v0.4.0-dev | October 18, 2026 | [Download APK](https://github.com/Matimbu/Endless_Runner-Malolos-Rush/releases/tag/v0.4.0-dev) |
| v0.3.0-dev | October 15, 2026 | [Download APK](https://github.com/Matimbu/Endless_Runner-Malolos-Rush/releases/tag/v0.3.0-dev) |
| v0.2.0-dev — Malolos route development build | October 16, 2026 | [Download APK](https://github.com/Matimbu/Endless_Runner-Malolos-Rush/releases/tag/v0.2.0-dev) |
| v0.1.0 — First playable build | August 20, 2026 | [Download APK](https://github.com/Matimbu/Endless_Runner-Malolos-Rush/releases/tag/v0.1.0) |

### Why each build was released

APKs are large (130–500 MB), so they are attached to GitHub Releases instead of the repository. Each build exists so the team can test a specific change on a real phone, because the Unity Editor does not show Android performance or look.

- **v0.1.0** — first playable build, to confirm the core run, dodge and collect loop works on a phone.
- **v0.2.0-dev** — adds the real Malolos route, so testers can check the street order and landmarks.
- **v0.3.0-dev / v0.4.0-dev / v0.4.1-dev** — incremental test builds for menu, HUD, skins and gameplay fixes between route milestones.
- **v0.4.2-dev** — per-lane corner turns, guard chase fix, camera duck and landmark showcase viewpoints. Fixes the guard starting at a random distance and rushing in too close after a stumble (see `docs/BUGS_AND_FIXES.md`).
- **Core Test v01** — checkpoint of the core gameplay (see `docs/CODEX_CORE_CHECKPOINT_2026-10-24.md`) so the adviser and testers could try the whole loop.
- **v0.4.3-dev to v0.4.5-dev** — Android tests of the curved world bend, farther LOD and lighter fog, which had only been seen in the Editor (see `docs/ANDROID_WORLD_BEND_AND_CONSOLE_2026-10-30.md`). Checks that the bend looks right and the game still runs smoothly on a phone.
- **v0.4.6** — build with those fixes, signed as a release build.
- **v0.4.7** — Release build for the user survey: How To Play, Heritage Reels, Museum art, phone performance, online and cloud-save fixes.
- **v0.4.8** — capstone final for the oral defense: outfit renames, verified reel sources, sound preload, and 32-bit phone support after a Samsung rejected the 64-bit-only APK.

> The first few rows of this list are filled in from file dates and project notes. Details for the builds marked "incremental" should be corrected by whoever released them.

**→ [All releases](https://github.com/Matimbu/Endless_Runner-Malolos-Rush/releases)**

To install: open the APK on an Android phone and allow installing from unknown sources when asked. Requires Android 7.1 or newer; v0.4.8 runs on both 32-bit and 64-bit phones (earlier builds are 64-bit only). Step-by-step help: [`docs/INSTALL_GUIDE.md`](docs/INSTALL_GUIDE.md). The repository is private, so GitHub downloads work only for collaborators.

---

## 🛠️ Requirements

| Requirement | Version / Notes |
|---|---|
| **Unity** | `6000.3.27f2` — Unity 6 LTS (upgraded from `6000.3.21f1` on 31 Oct 2026, see below) |
| **Git** | Required for cloning and contributing |
| **GitHub** | Collaborator access required for pushing changes |

> **Recommendation:** Use the project's Unity version, or something very close to it, to avoid unnecessary compatibility issues.

### ⬆️ Unity upgrade (31 October 2026)

The project was upgraded from Unity `6000.3.21f1` to **`6000.3.27f2`** as a security and maintenance update: it keeps the project on a patched release of the Unity 6.3 LTS line. The Unity packages (AI Navigation, Timeline, Collab Proxy, Rider integration) were updated to their latest compatible versions at the same time, and the unused XR module reference was removed.

**What every teammate must do:**
1. Install **Unity `6000.3.27f2`** (Android Build Support included) from Unity Hub, then open the project with that exact version.
2. Let Unity re-import on the first open — it rebuilds `Library/` and updates package files. This is normal and can take several minutes.
3. **Do not open the project with the older `6000.3.21f1` and do not downgrade.** Opening it with an older editor can revert `ProjectSettings/ProjectVersion.txt` and the package files, which causes noisy diffs and merge conflicts.
4. If your editor reports "Unity version mismatch", choose the project's version rather than **Upgrade/Downgrade** against it.

APK builds, the game code and the scenes were not changed by the upgrade. After upgrading, check that **Play Mode** and an **Android build** still work before pushing your work.

---

## 📥 Getting Started

### 1. Clone the repository

Do **not** download the project as a ZIP if you plan to contribute.

```bash
git clone https://github.com/Matimbu/Endless_Runner-Malolos-Rush.git
```

### 2. Open the project

Open **Unity Hub** → **Add** → select the cloned project folder.
Unity will import the project and rebuild the local `Library/` folder if necessary — this is normal and expected on first open.

### 3. Open the starting scene

```text
Assets/
└── Scenes/
    └── MainMenu
```

Open `MainMenu`.

### 4. Run the game

Press **Play** from the `MainMenu` scene to test the full game loop.

---

## 🗺️ Scenes

| Scene | Purpose |
|---|---|
| `MainMenu` | Main menu, settings, high score, and game start |
| `GamePlay` | Main endless-runner gameplay |

---

## 🧩 Core Architecture

The project uses a centralized architecture so gameplay systems are extended rather than duplicated.

| Script | Responsibility |
|---|---|
| `PlayerController.cs` | Lane switching, jumping, sliding, forward movement, and player speed |
| `RoadSpawner.cs` | Central authority for road-spawned obstacles, vehicles, coins, and power-ups |
| `GuardController.cs` | Guard chase behavior, proximity states, and physical catch detection |
| `PowerUpManager.cs` | Manages all five power-ups and their duration-based effects |
| `GameManager.cs` | Game-over flow, HUD state, score, and high score |
| `CameraFollow.cs` | Camera movement behind the player |
| `MainMenuManager.cs` | Main menu navigation and UI panels |
| `HUDManager.cs` | In-game score and coin display |
| `CoinCollectible.cs` | Coin collection behavior |
| `VehicleMover.cs` | Vehicle driving, junction stops, queues, crash pile-ups, brake lights |
| `StumbleHazard.cs` | Potholes: a stumble instead of a crash |
| `PickupAura.cs` | Glow, ripple ring and bounce on power-ups and relics |
| `RoutePlacement.cs` | Keeps hand adjustments to landmarks across map rebuilds |
| `Editor/MalolosRoute.cs` | **The single map layout** read by every map tool |
| `Editor/RouteBuilder.cs` and companions | Map build tools under **Tools → Malolos Rush** |
| `LandmarkShowcaseManager.cs` | Slow-motion landmark camera moments during a run |
| `RelicWallet.cs` | The one Heritage Key wallet: award at Game Over, purchases, never negative |
| `SkinShop.cs` / `UI/WardrobeScreen.cs` | Outfit ownership, prices and the Runner Outfits screen |
| `HeritageReels/HeritageReelPlayer.cs` | Plays the Museum reels (camera shots, cast, captions with sources, music) |
| `HeritageReels/HeritageMuseumCatalog.cs` | Museum cards, their reels and Key prices |
| `Leaderboard/OnlineAccounts.cs` | Google (Gmail) sign-in, usernames and the online leaderboard (Firebase) |
| `Leaderboard/CloudSave.cs` | Cross-device cloud save with conflict and offline handling |
| `Leaderboard/ScoreDatabase.cs` | Local SQLite score history on the phone |
| `GraphicsQuality.cs` | Low / Medium / High graphics and the automatic Low default for weaker phones |
| `UI/MalolosUI.cs` + `UI/*Screen.cs` | Every menu screen, built in code from one style kit |

### Road Spawning

`RoadSpawner.cs` is the **single authority for gameplay objects spawned on the road**. It uses:

- Rows planned 55 m before they appear, so coin trails can see what is coming
- Object pooling
- Curated obstacle patterns with distance-based unlocking
- Weighted item selection, with potholes kept at least 300 m apart
- Continuous coin trails that steer around blockers and keep obstacles in clear view
- No-spawn volumes around corners, showcases and the flyover stretch
- Debug information through its existing `Show Debug Info` overlay

The goal is **controlled randomness** rather than fully random lane generation.

---

## 🗓️ Progress Timeline

A dated record of the whole project from August to December 2026, with screenshots for each phase — programming, Blender and 3D asset work, design decisions, debugging and releases — written for the capstone adviser:

**→ [`docs/PROGRESS_TIMELINE.md`](docs/PROGRESS_TIMELINE.md)**

---

## 📓 Development Log

The full record of the October 2026 sprint — the map rebuild, the flyover and corner strategy, every bug found and how it was fixed, and the rules for using the map tools — is in:

**→ [`docs/DEVELOPMENT_LOG.md`](docs/DEVELOPMENT_LOG.md)**

Screenshots of every landmark and of the route from the runner's view, together with the **Rounded Style 03** art rules, are in:

**→ [`docs/VISUAL_REFERENCE.md`](docs/VISUAL_REFERENCE.md)**

The prioritized list of 3D assets still needed for the town streets and the flyover construction zone is in **[`docs/TOWN_ASSET_PLAN.md`](docs/TOWN_ASSET_PLAN.md)**.

> ⚠️ Read its **"Working with the editor tools"** section before rebuilding the map. In short: save the scene before running any tool, change the map only in `MalolosRoute.cs`, and move landmarks by hand in the scene.

---

## 🎓 Final State (Capstone v0.4.8)

Development for the capstone ended with **v0.4.8** (built 11 Nov 2026) and the tester fixes of **12 Nov 2026**:

- **Gameplay** — the full Malolos loop with corners, traffic, guard chase, five local power-ups, Heritage Keys, revive and distance-based difficulty.
- **Heritage content** — the Heritage Museum with its reels and five Myth vs Fact reels. On 11 Nov every reel source was re-checked and blog-only claims were removed (see [`docs/REELS_SOURCE_AUDIT_2026-11-11.md`](docs/REELS_SOURCE_AUDIT_2026-11-11.md)).
- **Online** — Gmail sign-in, unique usernames, cloud save and an online leaderboard of up to 50 runners on Firebase. The Firebase rules are in `backend/firebase-capstone/` and were last deployed 12 Nov 2026.
- **12 Nov tester fixes** (after v0.4.8) — Museum reels play straight through (tap to pause), the leaderboard refreshes after syncing, guest scores upload when a Gmail account is linked, Keys and coins update on every screen right after a purchase, a silver/grey medal pass, and How To Play icon polish. These are in commit `5c3d9c3` and later; they are **not in the v0.4.8 APK**.

**Tested:** v0.4.8 and earlier release builds on real phones (Redmi with Helio G99 at ~59 fps on Low; Realme P4 Lite reported smooth). Menu buttons were checked in the Editor with `ButtonAuditTool`. **Not tested:** the 12 Nov fixes on a phone, and older 2 GB RAM phones.

**Ideas after the capstone:** a dark-suit Rizal for the reels, models for Heneral Luna and the 1899 Officer, the Saint Elizabeth church as a seventh landmark, and more shops on Lucero and School Rd.

### Progression Direction

```text
PLAYER DISTANCE
       ↓
   DIFFICULTY
       ↓
 ┌─────┼─────────┐
 ↓     ↓         ↓
Player Vehicles RoadSpawner
Speed   Speed    Patterns
              ↓
        Harder Templates
           Unlock
              ↓
         Guard Pressure
```

As distance increases:
- Player speed gradually increases *(distance-based curve)*.
- More difficult road patterns become available.
- Coin formations can become more challenging.
- Guard pressure increases via periodic **Zone Transition** speed step-ups, on top of the existing survival-time ramp.
- The game remains playable by maintaining reasonable escape routes.

### Spawning Philosophy

The game uses **designed patterns + controlled randomness** instead of rolling each lane independently:

```text
Row Template
      ↓
Complete 3-lane layout
      ↓
Spawn safely
```

This makes the road feel more intentional and readable.

---

## 🎉 Post-Defense Update (15 Nov – 7 Dec 2026)

After the defense the panel asked for **more power-ups and more challenge** in the run. The work below was added for a re-demo. Screenshots are from Unity Play mode (portrait phone view). The **DEMO** button seen in some shots appears only in Developer Mode.

### Run decisions and new moves

| | |
|---|---|
| <img src="docs/images/demo_2026-12-01/04_market_memory.png" width="240"> | **🚪 Tanong Gate** — a quiz arch over the road. Run into the lane with the right answer. 39 sourced questions, a short slow-mo to read, confetti when right. An optional **age band** (stored only on the phone) picks easier or harder questions. |
| <img src="docs/images/choices_gates_ahead_2026-11-22.png" width="240"> | **⚖️ Run choices** — *Bilis* (fast, risky) and *Ingat* (safe) gates, risky lanes with ×3 gold coins, the **Sorpresa** box, and a bamboo-bridge shortcut with a gap you must jump. |
| <img src="docs/images/jumppad_meshy_trail_2026-11-23.png" width="240"> | **🦘 Jump pad and rooftop run** — pads launch the runner onto parked jeepney, bus and truck roofs with a coin arc. Swipe to hop from roof to roof. The **Lakas** combo meter (top right) grows with clean play. |
| <img src="docs/images/demo2_2026-12-01/05_baka_ahead.png" width="240"> | **🐐 Luksong Baka** — kids crouch in each lane (small, medium, tall). Pick the jump you can clear; the gold *baka* gives double coins and a Key. Coin **streaks** are counted on the left. |

**New power-ups** (added to the five from the capstone): 🩴 **Tsinelas Boots** (higher jumps), 💰 **Double Pera** (coins ×2), 🕯️ **Hint Candle** (the next Tanong Gate lights the right answer) and 🏍️ **Motorbike** (fast ride with a double jump onto vehicle roofs). *Siesta Time* is built but switched off.

Also added: run goals (one mission at a time, shown in the pause menu), close-call slow-mo on tight dodges, the **Baha** flood on later laps, fireworks and cheering crowds, and juicier effects (coin fly-in, power-up burst, squash and stretch, shield shatter).

### Themed road events

Earned after 1,200 m, one at a time, each tied to a place on the route. Each ends with a Heritage Key.

<img src="docs/images/minigames_2026-11-30/1_themed_events.png" width="100%" alt="Karatig, Kalesa, Singkaban, Market, Band and Photo road events">

| Event | What you do |
|---|---|
| 🚌 **Karatig Jeepney Rush** | Follow the jeepney's gold coin trail (24 coins). |
| 🐴 **Kalesa Escort** | Stay behind the kalesa and collect its trail. |
| 🎊 **Singkaban** | Pass the festival dancers in the right colour lane. |
| 🥐 **Market Order** | Remember the order of the pastries, then collect them in that order. |
| 🥁 **Marching Band** | Hit the drum pads beside the marching band. |
| 📷 **Heritage Photo** | A photo stop at a landmark, then a quick quiz or jigsaw. |

A perfect mini-game can start a **Pista Bonanza**: gold coins on the lane lines with one gold path. Traffic lights, market carts and a festival parade were added as road mechanics.

| | | |
|---|---|---|
| <img src="docs/images/demo2_2026-12-01/04_traffic_lights.png" width="230"><br>Traffic lights and a coin line | <img src="docs/images/minigames_2026-11-30/2_road_bonanza_fever.png" width="230"><br>Bonanza and Relic Fever | <img src="docs/images/festival_parade_2026-11-29.png" width="230"><br>Festival parade |

### Pista mini-games (screen games)

Short full-screen games with hand-drawn backdrops and animated kids. Each lasts a few seconds, gives coins, and returns you to the run with a short breather.

| | | | |
|---|---|---|---|
| <img src="docs/images/demo_2026-12-01/10_palosebo_play.png" width="180"> | <img src="docs/images/demo_2026-12-01/14_palayok_play.png" width="180"> | <img src="docs/images/demo_2026-12-01/06_preso_play.png" width="180"> | <img src="docs/images/demo_2026-12-01/16_kalesa_play.png" width="180"> |
| **Palosebo** — tap fast to climb the greased pole | **Basag-Palayok** — swing when the pot meets the ring | **Tumbang Preso** — flick the tsinelas at the can, watch the *taya* | **Kalesa Ride** — tap as each horseshoe enters the ring |

Also included: **Sipa** (tilt to keep the sipa up), **Pabitin** (jump for the prizes under the parol lanterns) and **Patintero** (dodge the guards on the court).

| | |
|---|---|
| <img src="docs/images/demo_2026-12-01/18_quiz_full.png" width="240"> | <img src="docs/images/jigsaw_polish_2026-11-29.png" width="480"> |
| **Showcase quiz** — 8-second trivia over a landmark photo, fast answer = bonus | **Photo jigsaw** — drag the pieces to build the Barasoain photo; each finished photo shows a fact with its source |

### World look and HUD

<img src="docs/images/world_look_before_after_2026-11-30.png" width="100%" alt="World look before (top) and after (bottom)">

*Top: before. Bottom: after — painted sky with clouds and the original warm light.* Also new: street-life props with crosswalks and kerb paint, the **Norte Transit** and **City Link** buses, the Paseo del Congreso bayan corner, the School Rd crossing, a Malolos-arch zone banner and jeepney-style street font for the shouts. The HUD rows stay clear of event banners and road signs.

### Checked and not checked

- **Checked:** every feature above in Unity Play mode, with scripted runs and the screenshots shown here. The latest bug pass (7 Dec) covered mini-game timing, the band, carts and kid animations, and the HUD layout.
- **Not checked:** a new APK on a real phone. The last phone-tested build is still **v0.4.8**. Full-run balance (how often events and gates appear) still needs a play test.

Details for developers: [`docs/GAMEPLAY_PACK1_2026-11-15.md`](docs/GAMEPLAY_PACK1_2026-11-15.md) (power-ups, jump pad, Tanong Gate, mini-games) and [`docs/ART_DIRECTION_MINIGAMES_2026-12-01.md`](docs/ART_DIRECTION_MINIGAMES_2026-12-01.md).

---

## 🪙 Coins & ⚡ Power-Ups

### Coins

Coins are laid as **continuous trails**: straight lines that curve into a free lane before a blocker, and weaving trails that move from lane to lane. Each lane-change curve is sized from the runner's real lane-change time at the current speed, so a well-timed swipe collects every coin.

A coin is never placed where it would hide an obstacle from the camera (18 m in front of it, or just behind it).

### Power-Ups

The five power-ups are Malolos food, transport and culture. Their code names come from the early prototype:

| In the game | Code name (`PowerUpType`) | Effect |
|---|---|---|
| Sticky Ensaymada | `CoinMagnet` | Pulls nearby coins |
| Inipit Rush | `CobraEnergyDrink` | Speed + bonus points |
| Kalesa | `Motorcycle` | Safe ride + coin magnet |
| Salakot Shield | `CrowdEvasion` | Blocks one hit |
| Singkaban Festival | `Ambulance` | Dancers clear traffic |

Power-ups are intentionally less common than coins so collecting one feels meaningful. Their durations can be upgraded with coins in the Shop.

### Heritage Keys

Keys are picked up during a run and **banked once at Game Over**. They unlock Museum exhibits and heritage outfits. Coins and Keys are separate: coins buy revives and power-up upgrades.

---

## 🎨 Visual Identity

Malolos Rush uses a **stylized low-poly 3D aesthetic**, combining:

**Fast + Modern + Playful** with **Malolos + Filipino + Local Identity**

The game uses landmarks, roads, vehicles, and environmental elements inspired by Malolos while keeping the world stylized rather than attempting an exact geographic recreation.

### A Town That Feels Alive

Our approach is to make Malolos **come to life** around the runner. The streets should feel busy and lived-in, never like a still diorama:

- Machines at work at the flyover worksite: a blinking arrow board, a dump truck backing and filling, the boom-truck crane swinging its rebar load, and an excavator digging.
- Real roadside life: tricycles, jeepneys, greeting tarps, sari-sari stores and road workers.
- **Performance comes first.** Every motion is a plain transform or glow change (no Animator, no physics), and it only runs while it is on screen. The target is smooth play on a mid-range Android phone (test device: Redmi Note 14 4G, Android 15).
- Every motion can be switched off at once: **Tools > Malolos Rush > Worksite Life > Off** (script: `WorksiteLife.cs`).

### Typography

| Use | Font |
|---|---|
| Primary / Game Font (title, HUD, score, distance, coins, zones, buttons) | Barlow Condensed ExtraBold |
| Supporting Font (tutorials, settings, descriptions, landmark info, longer UI text) | Montserrat Medium |

---

## 🖥️ UI Asset Direction

**Current UI style (18 Oct 2026): the chunky "Takbo" style.** It takes the principles of the Subway Surfers UI/UX revamp and gives them a Malolos identity: thick ink outlines, beveled sticker buttons, jeepney colours, the Philippine sun, and a home screen that *is* the game world (tap anywhere to run). Every screen is built in code from one style kit (`Assets/MalolosRush/Scripts/UI/MalolosUI.cs`).

**→ [`docs/UI_STYLE_GUIDE.md`](docs/UI_STYLE_GUIDE.md)** covers the screens, the reasoning, the palette and type rules, and the asset specs for Codex.

<img src="docs/ui/01_home.png" width="220"> <img src="docs/ui/02_shop_runners.png" width="220"> <img src="docs/ui/04_relics.png" width="220">

UI buttons are designed as reusable 2D assets for Unity Canvas.

```text
UI Artwork
    ↓
PNG with transparent background
    ↓
Assets/MalolosRush/UI/
    ↓
Import as Sprite (2D and UI)
    ↓
Unity Button Image
    ↓
TextMeshPro Label
```

Button artwork should **not** contain baked-in text, so the same asset can be reused for START, SETTINGS, SHOP, RESUME, PLAY AGAIN, EXIT, etc.

---

## 📐 3D Asset Specifications

Roads, vehicles, obstacles, and landmark environments have **hard measurements the gameplay code depends on**. Assets that ignore them look fine on their own but break in play — the player falls through the road, gets hit while dodging correctly, or vehicles drive sideways.

**→ [`docs/ART_ASSET_SPECS.md`](docs/ART_ASSET_SPECS.md)**

The essentials:

| Constraint | Value |
|---|---|
| Scale | 1 Unity unit ≈ 1 metre — model at real-world scale |
| Minimum drivable road width | **6 units** of clear asphalt |
| Road segment tiling step | 30 units |
| Maximum vehicle width | **~2.0 units** at current lane spacing |
| Maximum jump-over obstacle height | 1.0 unit |
| Road collision | MeshCollider **with its Mesh field assigned**, applied to the prefab |

> ⚠️ The road-collider point has already caused a bug: a MeshCollider with an empty Mesh field gives a prefab **no collision at all**, and the player sinks straight through any fresh copy.

---

## ⚠️ Git Workflow

Unity scene files (`.unity`) and prefabs can be difficult to merge if multiple people edit them simultaneously.

**Before working:**
```bash
git pull
```
Always get the latest changes before starting work.

**Scene files:** If you're about to edit `GamePlay.unity` or `MainMenu.unity`, tell the group first and avoid having multiple people edit the same scene at the same time.

**Commit often, in small chunks:**
```bash
git add .
git commit -m "short description of what changed"
git push
```

**Merge conflicts:** If a `.unity` or `.prefab` merge conflict occurs, **stop before resolving it manually** — scene and prefab conflicts can silently break Unity objects and references.

C# scripts merge easily and can be developed in parallel.

---

## 📊 Project Status

| System | Status |
|---|---|
| Main Menu ↔ Gameplay | 🟢 Working |
| Player movement | 🟢 Working |
| Lane switching (eased) | 🟢 Working |
| Jump / Air drop / Slide (animated) | 🟢 Working |
| Coin trails | 🟢 Working |
| Score / High Score | 🟢 Working |
| Malolos route and corners | 🟢 Working |
| Traffic (junction stops, queues, pile-ups) | 🟢 Working |
| Pothole stumble + guard | 🟢 Working |
| Power-up and relic visuals | 🟢 Working |
| Android build (tested on Android 15) | 🟢 Working |
| Distance-based difficulty | 🟢 Working |
| Five local power-ups + Shop upgrades | 🟢 Working |
| Landmark showcases | 🟢 Working |
| Menus, settings, How To Play, audio | 🟢 Working |
| Heritage Keys, Museum and reels (with sources) | 🟢 Working |
| Runner Outfits | 🟢 Working (Heneral Luna and 1899 Officer models pending) |
| Gmail sign-in, cloud save, online leaderboard | 🟢 Working |
| SQLite local score history | 🟢 Working |
| Graphics quality (Low / Medium / High) | 🟢 Working |
| 12 Nov tester fixes on a real phone | 🟡 Not yet tested |
| New power-ups, jump pad, rooftop run (Nov–Dec) | 🟢 Working in Unity · 🟡 phone not tested |
| Tanong Gate lane quiz, run choices, run goals | 🟢 Working in Unity · 🟡 phone not tested |
| Themed road events + Pista Bonanza | 🟢 Working in Unity · 🟡 phone not tested |
| Pista mini-games (7) and showcase quiz / jigsaw | 🟢 Working in Unity · 🟡 phone not tested |
| New APK with the post-defense work | ⚪ Not built yet |
| Saint Elizabeth church (Lucero St) — seventh landmark | ⚪ After the capstone |
| Lucero and School Rd shops | ⚪ After the capstone |

> Status updated 8 December 2026 (capstone rows as of 12 November 2026).

---

## 👥 Team

| Member | Role |
|---|---|
| **Camua, Charles Vincent M.** | 3D Modeler |
| **De Guzman, Oneil C.** | Quality Assurance, Documentation Officer |
| **Martin, Raywel Francis T.** | Project Manager, Technical Writer, 3D Environment Artist |
| **Tongol, Daniel Josef T.** | Lead Game Developer, Database Engineer |

---

## 🇵🇭 About the Project

**Malolos Rush** was developed as a capstone project at **STI College Malolos** with the goal of combining an engaging endless-runner experience with a stylized representation of Malolos, Bulacan.

The project makes local landmarks, food, festivals and history part of the gameplay rather than background scenery, and backs every historical claim in the Museum with a source the player can see.

Brand names in the game are fictional (except STI College Malolos), and real logos are not used.

## Codex handoff — 16 October 2026

For Claude Code and other developers: read [docs/archive/README_CODEX_CHANGES.md](docs/archive/README_CODEX_CHANGES.md) for the installed flyover construction, swipe-control changes, backups, validation results and remaining checks.
