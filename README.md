# 🏃‍♂️ Malolos Rush

### A 3D Low-Poly Endless Runner • Malolos, Bulacan 🇵🇭

> **Run. Dodge. Survive the chase. Experience Malolos.**

**Malolos Rush** is a 3D low-poly endless runner created as a capstone
project. Players run through Malolos-inspired streets, dodge traffic and
obstacles, collect coins and power-ups, and escape a pursuing guard
while progressing through recognizable local landmarks.

The game combines **fast-paced endless-runner gameplay** with a stylized
interpretation of **Malolos' streets, landmarks, vehicles, and local
identity**.

------------------------------------------------------------------------

## 🎮 Game Features

-   🏃 **3-Lane Endless Running** --- move between lanes, jump, and
    slide.
-   🚗 **Dynamic Road Traffic** --- vehicles and obstacles are spawned
    using controlled patterns.
-   🪙 **Coin Collection** --- collect coins while following readable
    coin formations.
-   ⚡ **Power-Ups** --- five gameplay power-ups with duration-based
    effects.
-   👮 **Guard Chase** --- a physical chase system that creates pressure
    throughout the run.
-   🏛️ **Malolos Landmarks** --- progress through Malolos-inspired
    locations and environments.
-   📈 **Distance-Based Difficulty** --- the longer the run, the faster
    and more challenging the game becomes.
-   ♻️ **Object Pooling** --- road content is reused for better runtime
    performance.
-   🎯 **Pattern-Based Spawning** --- obstacles, vehicles, coins, and
    power-ups are arranged through curated row patterns rather than
    uncontrolled lane randomness.

------------------------------------------------------------------------

## 🛠️ Requirements

  Requirement   Version / Notes
  ------------- --------------------------------------------------
  **Unity**     `6000.3.16f1` --- Unity 6 LTS
  **Git**       Required for cloning and contributing
  **GitHub**    Collaborator access required for pushing changes

> **Recommendation:** Use the project's Unity version or a compatible
> version to avoid unnecessary compatibility issues.

------------------------------------------------------------------------

## 📥 Getting Started

### 1. Clone the repository

Do **not** download the project as a ZIP if you plan to contribute.

``` bash
git clone https://github.com/Matimbu/Endless_Runner-Malolos-Rush.git
```

### 2. Open the project

Open **Unity Hub** → **Add** → select the cloned project folder.

Unity will import the project and rebuild the local `Library/` folder if
necessary. This is normal.

### 3. Open the starting scene

In the Unity Project window:

``` text
Assets/
└── Scenes/
    └── MainMenu
```

Open `MainMenu`.

### 4. Run the game

Press **Play** from the `MainMenu` scene to test the game flow.

------------------------------------------------------------------------

## 🗺️ Scenes

  Scene        Purpose
  ------------ -------------------------------------------------
  `MainMenu`   Main menu, settings, high score, and game start
  `GamePlay`   Main endless-runner gameplay

------------------------------------------------------------------------

## 🧩 Core Architecture

The project uses a centralized architecture so gameplay systems are
extended rather than duplicated.

  -----------------------------------------------------------------------
  Script                              Responsibility
  ----------------------------------- -----------------------------------
  `PlayerController.cs`               Lane switching, jumping, sliding,
                                      forward movement, and player speed

  `RoadSpawner.cs`                    Central authority for road-spawned
                                      obstacles, vehicles, coins, and
                                      power-ups

  `GuardController.cs`                Guard chase behavior, proximity
                                      states, and physical catch
                                      detection

  `PowerUpManager.cs`                 Manages all five power-ups and
                                      their duration-based effects

  `GameManager.cs`                    Game-over flow, HUD state, score,
                                      and high score

  `CameraFollow.cs`                   Camera movement behind the player

  `MainMenuManager.cs`                Main menu navigation and UI panels

  `HUDManager.cs`                     In-game score and coin display

  `CoinCollectible.cs`                Coin collection behavior
  -----------------------------------------------------------------------

### Road Spawning

`RoadSpawner.cs` is the **single authority for gameplay objects spawned
on the road**.

It uses:

-   Row-by-row spawning
-   Object pooling
-   Curated `RowTemplate` patterns
-   Distance-based template unlocking
-   Weighted item selection
-   Debug information through its existing `Show Debug Info` overlay

The goal is **controlled randomness** rather than completely random lane
generation.

------------------------------------------------------------------------

## 📈 Current Development

The current development focus is the game's **distance-based difficulty
progression**.

### Progression Direction

``` text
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

-   Player speed gradually increases.
-   Vehicle speed gradually increases.
-   More difficult road patterns become available.
-   Coin formations can become more challenging.
-   Guard pressure increases.
-   The game remains playable by maintaining reasonable escape routes.

### Spawning Philosophy

The game is moving toward **designed patterns + controlled randomness**.

Instead of independently rolling for every lane:

``` text
Lane 1 → random
Lane 2 → random
Lane 3 → random
```

the spawner selects a complete pattern:

``` text
Row Template
      ↓
Complete 3-lane layout
      ↓
Spawn safely
```

This makes the road feel more intentional and readable.

------------------------------------------------------------------------

## 🪙 Coins & ⚡ Power-Ups

### Coins

Coins are designed around formations such as:

-   Straight lines
-   Center lines
-   Left/right lines
-   Zigzags
-   Two-lane formations

Coin patterns should guide movement while remaining reachable.

### Power-Ups

The game currently uses five power-ups:

-   🧲 Coin Magnet
-   🥤 Cobra Energy Drink
-   🏍️ Motorcycle
-   👥 Crowd Evasion
-   🚑 Ambulance

Power-ups are intentionally less common than coins so collecting one
feels meaningful.

------------------------------------------------------------------------

## 🎨 Visual Identity

Malolos Rush uses a **stylized low-poly 3D aesthetic**.

The visual direction combines:

**Fast + Modern + Playful**

with:

**Malolos + Filipino + Local Identity**

The game uses landmarks, roads, vehicles, and environmental elements
inspired by Malolos while keeping the world stylized rather than
attempting an exact geographic recreation.

### Typography

**Primary / Game Font** \> Barlow Condensed ExtraBold

Used for: - `MALOLOS RUSH` - Buttons - Score - Distance - Coins -
Zones - Main HUD

**Supporting Font** \> Montserrat Medium

Used for: - Tutorials - Settings - Descriptions - Landmark information -
Longer UI text

------------------------------------------------------------------------

## 🖥️ UI Asset Direction

UI buttons are designed as reusable 2D assets for Unity Canvas.

Recommended workflow:

``` text
UI Artwork
    ↓
PNG with transparent background
    ↓
Assets/UI/Buttons/
    ↓
Import as Sprite (2D and UI)
    ↓
Unity Button Image
    ↓
TextMeshPro Label
```

Button artwork should **not** contain baked-in text so the same asset
can be reused for:

-   START
-   SETTINGS
-   SHOP
-   RESUME
-   PLAY AGAIN
-   EXIT

------------------------------------------------------------------------

## ⚠️ Git Workflow

Unity scene files (`.unity`) and prefabs can be difficult to merge if
multiple people edit them simultaneously.

### Before working

``` bash
git pull
```

Always get the latest changes before starting work.

### Scene files

If you are about to edit:

-   `GamePlay.unity`
-   `MainMenu.unity`

tell the group first and avoid having multiple people edit the same
scene at the same time.

### Commit often

Keep commits small and focused.

``` bash
git add .
git commit -m "short description of what changed"
git push
```

### Merge conflicts

If a `.unity` or `.prefab` merge conflict occurs:

> **Stop before resolving it manually.**

Scene and prefab conflicts can silently break Unity objects and
references.

C# scripts are generally easier to merge and can be developed in
parallel.

------------------------------------------------------------------------

## 📊 Project Status

  System                             Status
  ---------------------------------- -------------------------
  Main Menu ↔ Gameplay               🟢 Working
  Player movement                    🟢 Working
  Lane switching                     🟢 Working
  Jump / Slide                       🟢 Working
  Coin collection                    🟢 Working
  Score / High Score                 🟢 Working
  Guard chase                        🟡 Tuning / development
  RoadSpawner                        🟡 Active development
  Pattern-based spawning             🟡 Active development
  Distance-based difficulty          🟡 Active development
  Vehicle progression                🟡 Active development
  Coin patterns                      🟡 Active development
  Power-up balancing                 🟡 Active development
  Landmark/environment development   🟡 Active development

> **Status changes as development progresses.** The README is a project
> overview, not a replacement for the team's detailed project planner.

------------------------------------------------------------------------

## 👥 Team

  Member                          Role
  ------------------------------- ------------------------------------------
  **Camua, Charles Vincent M.**   3D Environment Artist
  **De Guzman, Oneil C.**         Quality Assurance, Documentation Officer
  **Martin, Raywel Francis T.**   Project Manager, Technical Writer
  **Tongol, Daniel Josef T.**     Lead Game Developer, Database Engineer

------------------------------------------------------------------------

## 🇵🇭 About the Project

**Malolos Rush** is being developed as a capstone project with the goal
of combining an engaging endless-runner experience with a stylized
representation of Malolos, Bulacan.

The project aims to make local landmarks and surroundings part of the
gameplay experience rather than simply presenting them as background
scenery.
