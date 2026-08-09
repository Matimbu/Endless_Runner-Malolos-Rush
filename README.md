# Endless_Runner — Malolos Rush 🏃‍♂️

A 3D low-poly endless runner set in Malolos, Bulacan — built as a capstone project by Martin, Tongol, DeGuzman, Camua.

Players run through Malolos-inspired streets, dodging traffic, collecting coins, and evading a chasing guard, while passing through key historical landmarks (Barasoain Church, Casa Real, and more).

---

## 🛠️ Requirements

- **Unity Version:** `6000.3.16f1` (Unity 6 LTS) — use this exact version or close to it to avoid compatibility issues
- **Git** installed on your machine
- A GitHub account added as a collaborator on this repo

---

## 📥 Getting Started (first-time setup)

1. **Clone the repo** (don't download ZIP — use proper Git clone so you can push/pull updates):
   ```
   git clone https://github.com/Matimbu/Endless_Runner-Malolos-Rush.git
   ```

2. **Open Unity Hub** → **Add** → select the cloned folder.

3. Unity will import the project (this takes a few minutes the first time — it's rebuilding the `Library/` folder locally, which is normal and expected).

4. Once open, go to the **Project window** → `Assets/Scenes` → double-click **`MainMenu`** to open the starting scene.

5. Press **Play** from the `MainMenu` scene to test the full game loop.

---

## 🎮 Scene Overview

| Scene | Purpose |
|---|---|
| `MainMenu` | Start here. Play / Settings / High Score / Exit |
| `GamePlay` | Main endless runner gameplay |

---

## 📂 Key Scripts (in `Assets/Scripts`)

| Script | What it does |
|---|---|
| `PlayerController.cs` | Player movement, lanes, jump, slide, obstacle collision |
| `CameraFollow.cs` | Chase camera behind the player |
| `GameManager.cs` | Game Over logic, score calculation, high score saving, coin tracking |
| `MainMenuManager.cs` | Main Menu navigation (all panels/buttons) |
| `HUDManager.cs` | Live in-game score/coin display |
| `GuardController.cs` | Guard chase AI, proximity states, catch detection |
| `CoinCollectible.cs` | Coin pickup logic |
| `CoinSpawner.cs` | Spawns coins ahead of the player using object pooling |
| `ObjectPooler.cs` | Generic object pool (used by coins, will extend to obstacles) |

---

## ⚠️ Git Workflow — Please Read Before Committing

Unity scene files (`.unity`) and prefabs **do not merge well** if two people edit them at the same time. To avoid losing each other's work:

1. **Always `git pull` before you start working**, every time.
2. **Tell the group in chat** if you're about to edit `GamePlay.unity` or `MainMenu.unity` — avoid two people in the same scene simultaneously if possible.
3. **Commit and push in small, frequent chunks** — not one giant dump at the end of a session.
4. If you get a merge conflict on a `.unity` or `.prefab` file, **stop and ask before resolving it yourself** — these can silently break the scene if merged incorrectly.
5. Scripts (`.cs` files) merge fine like normal code — feel free to work on separate scripts in parallel.

### Basic commands
```bash
git pull                          # get latest changes before starting
git add .
git commit -m "short description of what you changed"
git push
```

---

## ✅ Current Status

- Main Menu ↔ Gameplay loop: **working**
- Player movement (lanes, jump, slide): **working**
- Obstacle collision → Game Over → Retry/Menu: **working**
- Coin collection + scoring (Distance + Coin Score): **working**
- Guard chase system: **working**, tuning in progress
- Object pooling for coins: **working**
- Obstacle spawner, zone transitions, power-ups: **in progress / planned**

See the project planner doc for the full roadmap.

---

## 👥 Team
- **Camua, Charles Vincent M.** — 3D Environment Artist
- **De Guzman, Oneil C.** — Quality Assurance, Documentation Officer
- **Martin, Raywel Francis T.** — Project Manager, Technical Writer
- **Tongol, Daniel Josef T.** — Lead Game Dev, Database Engineer




