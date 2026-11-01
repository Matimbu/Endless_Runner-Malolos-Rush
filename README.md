# 🏃‍♂️ Malolos Rush

### A 3D Low-Poly Endless Runner • Malolos, Bulacan 🇵🇭

> **Run. Dodge. Survive the chase. Experience Malolos.**

**Malolos Rush** is a 3D low-poly endless runner created as a capstone project. Players run through Malolos-inspired streets, dodge traffic and obstacles, collect coins and power-ups, and escape a pursuing guard while progressing through recognizable local landmarks.

The game combines **fast-paced endless-runner gameplay** with a stylized interpretation of **Malolos' streets, landmarks, vehicles, and local identity**.

---

## 🎮 Game Features

- 🏃 **3-Lane Endless Running** — eased lane changes, a designed jump with an air drop, and an animated slide.
- 🗺️ **A Real Malolos Loop** — a ~2.7 km route following the real street order, from STI College past the flyover, Barasoain, Casa Real, the Cathedral and Bahay Paaralan.
- 🚗 **Living Traffic** — vehicles stop and queue at junctions with brake lights, and pile up after a crash.
- 🪙 **Coin Trails** — continuous coin lines that steer around obstacles and never hide them.
- ⚡ **Power-Ups & Relics** — five power-ups and eight zone relics, each with a glow so it is never mistaken for a coin.
- 👮 **Guard Chase** — the guard closes in when you stumble on a pothole; stumble twice and you are caught.
- 🏛️ **Landmark Showcases** — slow-motion moments that turn the camera onto Malolos landmarks.
- 📈 **Distance-Based Difficulty** — the longer the run, the faster and more challenging the game becomes.
- ♻️ **Object Pooling** — road content is reused for better runtime performance.
- 🎯 **Pattern-Based Spawning** — obstacles, vehicles, coins, and power-ups are arranged through curated row patterns rather than uncontrolled lane randomness.

---

## 📲 Download (Development Builds)

> ⚠️ **Malolos Rush is still in development.** These are test builds for the team and testers, not the finished game.

| Build | Date | Download |
|---|---|---|
| **v0.4.6** — Latest test build (release-signed) | October 30, 2026 | [**Download APK**](https://github.com/Matimbu/Endless_Runner-Malolos-Rush/releases/tag/v0.4.6) |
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
- **v0.4.6** — latest build with those fixes, signed as a release build.

> The first few rows of this list are filled in from file dates and project notes. Details for the builds marked "incremental" should be corrected by whoever released them.

**→ [All releases](https://github.com/Matimbu/Endless_Runner-Malolos-Rush/releases)**

To install: open the APK on an Android phone and allow installing from unknown sources when asked. Requires a 64-bit Android phone (Android 7.1 or newer). The repository is private, so downloads work only for collaborators.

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

A dated record of the whole project since August 2026 — programming, Blender and 3D asset work, design decisions, debugging and releases — written for the capstone adviser:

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

## 📈 Current Development

The current development focus is the game's **distance-based difficulty progression**, being rolled out in stages (player speed → guard speed → vehicle speed → road pattern gating), playtested between each stage.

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
- Player speed gradually increases *(distance-based curve — implemented)*.
- Vehicle speed gradually increases *(planned)*.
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

## 🪙 Coins & ⚡ Power-Ups

### Coins

Coins are laid as **continuous trails**: straight lines that curve into a free lane before a blocker, and weaving trails that move from lane to lane. Each lane-change curve is sized from the runner's real lane-change time at the current speed, so a well-timed swipe collects every coin.

A coin is never placed where it would hide an obstacle from the camera (18 m in front of it, or just behind it).

### Power-Ups

The game currently uses five power-ups:
- 🧲 Coin Magnet
- 🥤 Cobra Energy Drink
- 🏍️ Motorcycle
- 👥 Crowd Evasion
- 🚑 Ambulance

Power-ups are intentionally less common than coins so collecting one feels meaningful.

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

**Current UI style (18 Oct 2026): the chunky "Takbo" style.** It takes the principles of the Subway Surfers UI/UX revamp and gives them a Malolos identity: thick ink outlines, beveled sticker buttons, jeepney colours, the Philippine sun, and a home screen that *is* the game world (tap anywhere to run). Every screen is built in code from one style kit (`Assets/Scripts/UI/MalolosUI.cs`).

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
| Flyover construction remodel | 🟡 Planned |
| Distance-based difficulty | 🟡 Active development |
| Power-up balancing | 🟡 Active development |
| Landmark showcases | 🟡 Working, needs improvement |
| Menus, settings, shop, tutorial, audio | 🟡 Working, needs improvement |
| Saint Elizabeth church (Lucero St) — seventh landmark | 🟡 Planned |
| Lucero and School Rd shops | 🟡 Planned |
| SQLite storage / Game Over fields | ⚪ Scheduled after 3D work |

> Status changes as development progresses. This README is a project overview, not a replacement for the team's detailed project planner.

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

**Malolos Rush** is being developed as a capstone project with the goal of combining an engaging endless-runner experience with a stylized representation of Malolos, Bulacan.

The project aims to make local landmarks and surroundings part of the gameplay experience rather than simply presenting them as background scenery.

## Codex handoff — 16 October 2026

For Claude Code and other developers: read [README_CODEX_CHANGES.md](README_CODEX_CHANGES.md) for the installed flyover construction, swipe-control changes, backups, validation results and remaining checks.
