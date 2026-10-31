# Malolos Rush: collectibles session (power-ups, relics, coins, new ideas)

Paste this into a new Claude Code session:

> **Collectibles session. Read `docs/COLLECTIBLES_SESSION.md` only.**

**Scope:**
- **In scope:** everything you can pick up on the road:
  - Power-ups.
  - Relics.
  - Coins and coin trails.
  - Pickup looks (Blender models, auras, hover).
  - Their Shop/Relics screen entries.
  - DON's new collectible ideas.
- **Out of scope:**
  - Map/road layout (see `MAP_SESSION.md`).
  - Menus other than the Shop and Relics entries.
  - APK builds and Git commits, unless DON asks.
- **Don't read** other docs unless DON points to them.

---

## 1. What exists now

### Power-ups (5, from the capstone paper: "pwede dagdag, bawal bawasan", so we can add but never remove)

| Type (`PowerUpType`) | Effect | Base duration | Upgradeable |
|---|---|---|---|
| `CoinMagnet` | Pulls nearby coins in | 6 s | Yes, levels 1–4 (+35% duration per level) |
| `CobraEnergyDrink` | Speed boost, coins worth more | 6 s | Yes |
| `Motorcycle` | Rides through obstacles, invincible | 5 s | Yes |
| `CrowdEvasion` | The guard can't close in | 4 s | Yes |
| `Ambulance` | Clears the road ahead once | Instant | No |

- **Upgrade cost:** 200 × level (200 / 400 / 600), from `PowerUpUpgrades.cs`.
- **Base durations:** set on `PowerUpManager` in GamePlay, mirrored in `MainMenuManager.powerUpBaseDurations` (keep both in step).

### Relics (8, one per landmark; cards are free, and collecting one unlocks its story)

1. Student ID (STI College)
2. Flyover Sign
3. Congress Medal (Paseo del Congreso)
4. Malolos Constitution Scroll (Barasoain)
5. Printing Block (Casa Real)
6. Cathedral Bell
7. Kababaihan Petition (Bahay Paaralan)
8. Heritage Key (outer road / Saint Elizabeth, unverified)

- **Data:** `RelicDefinition` assets have `relicId`, `relicName`, `landmark`, `description`, `icon` and `landmarkZoneIndex`. All 8 have icons and descriptions.
- **Saving:** PlayerPrefs `RelicUnlocked_<relicId>`.
- **Story rules:**
  - Don't give a headcount for the Women of Malolos petition.
  - Keep the petition separate from Rizal's letter.

### Coins

- Each coin is worth **10 points** in the final score.
- Coins are banked for the Shop and spent on **revive** (100 / 200 / 400 per run).
- Trails are laid by `RoadSpawner` (`PlanCoinsUpTo`). Rules:
  - Coins never hide obstacles (18 m sight clearance).
  - No coins past turns or in no-spawn zones.
  - Curves match the lane-change timing (`laneChangeDuration` 0.22 s).

---

## 2. Where things are

| What | Path |
|---|---|
| Power-up logic | `Assets/MalolosRush/Scripts/PowerUpManager.cs`, `PowerUpPickup.cs`, `PowerUpType.cs`, `PowerUpUpgrades.cs` |
| Relic logic | `Scripts/RelicManager.cs`, `RelicPickup.cs`, `RelicDefinition.cs`, `RelicToastUI.cs` |
| Coins | `Scripts/CoinCollectible.cs`, `CoinSpin.cs`; spawning in `RoadSpawner.cs` |
| Pickup look | `Scripts/PickupAura.cs` (halo/beam/bounce), `Scripts/Style03/RoundedPickupMotion.cs` |
| Power-up art | `Assets/MalolosRush/Art/PowerUps/` (LocalizedPickups, Pickups, Motorcycle*) |
| Relic art | `Assets/MalolosRush/Art/Relics/` (icons + models) |
| Placing pickups on the route | `Assets/MalolosRush/Editor/PickupSetup.cs` (Tools > Malolos Rush > Setup Pickups) |
| Shop / Relics screens | `Scripts/UI/ShopScreen.cs` (`Blurb` texts), `RelicsScreen.cs`; sprites in `UI/Resources/MalolosUIArt.asset` |
| How to Play text | `Scripts/UI/HowToPlayScreen.cs` (update it when power-ups change) |
| Blender sources | `C:/Users/DON/Blender Projects/ChatGPT/` (`Power_Ups_Style03`, `Malolos_Relics_*`, `Malolos_PowerUps_*`) |

> **Heads-up:** some scripts exist twice: `PowerUpPickup`, `RelicDefinition`, `RelicPickup` and `MotorcycleWheelMotion`, once in `Scripts/` and once under `Art/…/Scripts`.
> - Before editing one, check which copy the prefabs actually use (grep the prefab for the script GUID).
> - Don't delete either without DON's OK.

---

## 3. Adding a new collectible idea: the workflow

1. **Talk it through first.** Have DON describe the idea, then reply with a one-paragraph design:
   - What it does and how long it lasts.
   - How it looks (a Malolos/Filipino object).
   - How often it spawns, and whether it's upgradeable.
   - Its Shop and How-to-Play wording.

   **Wait for his yes.**
2. **Keep it local and fair:**
   - It must read at a glance: a sticker-like icon, a distinct aura colour, and never mistakable for a coin.
   - No pay-to-win: everything is earnable with coins.
3. **Code** (a new power-up):
   1. Add it to `PowerUpType`, with its effect in `PowerUpManager`.
   2. Add a duration in both places.
   3. Add `PowerUpUpgrades.DisplayName`, the Shop `Blurb`, `MalolosUIArt.PowerUp()`, and a How to Play line.
4. **Art:**
   - Blender, **Rounded Style 03** (see `ChatGPT/ART_DIRECTION.md`, only the sections you need).
   - One mesh, one material, under about 1k triangles.
   - Versioned folder `<Name>_vNN_claude_version`, with a backup first.
   - Shop icon: a 256 px transparent sticker with a thick navy `#162140` outline (see `ChatGPT/UI_DIRECTION.md`, section 4). **No grey studio backgrounds, no text baked into images.**
5. **Spawn:**
   - Add it to the spawner pools.
   - Run Setup Pickups (save the scene first; the tool reopens the scene).
6. **Check:**
   - One runner-camera render of the pickup.
   - One Play-mode test that the effect fires and ends.
   - Show DON.

---

## 4. Rules

- **Save the scene before any editor tool. Never undo DON's hand edits** in GamePlay (pickups he placed by hand stay put).
- **Never remove** a paper feature (the 5 power-ups, relics, coins). Only add or improve.
- **Look:**
  - Real Malolos/Filipino objects, with fictional brand names (e.g. "Cobra" stays as the game's energy drink).
  - Colourful but readable.
- **Hard limits:**
  - Never touch `09_Cement_Mixer` or the original Robinzons logo.
  - The Cathedral never moves.
- **No commits** unless DON says so.
- **Replies:** mostly English (about 90%), short and clear.

## 5. Tool gotchas

**Unity MCP:**
- No Reflection, `Regex` or `HashSet`.
- Write `UnityEngine.Mesh`.
- `result.Log` takes 3 arguments at most.
- Delete assets with bash `rm` (plus the `.meta`).
- Don't use `??` with Unity objects.
- Play-mode tests: game time only moves between calls.

**Blender:**
- Run headless: `"C:/Program Files/Blender Foundation/Blender 5.1/blender.exe" -b`.
- Long scripts go in a file.

**Saving tokens:**
- `grep` for what you need instead of reading whole files.
- One check image per change.

## 6. Open items

- **Adviser item 8:** a collectibles catalogue (in-game info for every power-up and relic) and relic validation.
  - Check that every story fits the Relics screen card.
  - The Heritage Key / Saint Elizabeth relic text is unverified.
- **Codex idea list:** `ChatGPT/output/pdf/Malolos_Rush_Cultural_Game_Ideas_v01.md` has cultural collectible ideas, including a proposed Discovery Album. Implement only what DON picks.
- **DON's new ideas:** start here.
