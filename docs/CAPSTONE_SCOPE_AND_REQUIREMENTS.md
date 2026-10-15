# Malolos Rush: Capstone Scope and Requirements (reference copy)

This is the user's own capstone paper text, pasted in chat on 14 Oct 2026. It's kept here so the scope and requirement IDs (REQ001–REQ113) can be checked against the game.

## Scope (summary of the paper's 8 components)

1. **Core software and architecture.**
   - Unity 3D + C#, 3D low-poly.
   - Android APK, Android 8.0+.
   - Single-player, offline, swipe controls.
   - Data: PlayerPrefs for simple values, SQLite for structured gameplay records.
2. **Environment and progression.** The route starts at STI College Malolos and goes through 8 sequential zones:
   1. STI College Malolos
   2. Malolos Flyover
   3. Paseo del Congreso
   4. Malolos Cathedral
   5. Casa Real Shrine
   6. Bahay Paaralan ng Kababaihan ng Malolos
   7. Barasoain Church / First Philippine Republic Zone
   8. Outer Road Transition

   The zone changes at the required distance. Each new zone gets a brief slow-motion awareness sequence (landmark name + visual details), then normal speed. Each zone has a stylized low-poly visual theme.
3. **Movement and road.** Incoming lane, same-direction lane and a runnable center line path. Left/right, jump (low obstacles), slide (high obstacles). The center path carries hazards, collectibles and power-ups.
4. **Obstacles, spawning, NPCs.**
   - Core obstacles: cars, jeepneys, motorcycles, traffic cones, potholes, construction barriers, pedestrian crossings.
   - Extended obstacles: buses, trucks, tricycles, maintenance workers, U-turning vehicles.
   - Rule-based spawning.
   - Guard chase that increases with survival time, later zones and mistakes, with visual and warning cues and proximity feedback.
5. **Power-ups and progression.**
   - Five power-ups: Cobra Energy Drink, Coin Magnet, Motorcycle, Crowd Evasion, Ambulance. They're timed and can stack.
   - Score: distance, coins, survival time, zones reached, total.
   - Session metrics.
   - Relics (one per zone):
     1. Student ID Card (STI)
     2. Traffic Sign (Flyover)
     3. Malolos Congress Seal / Medal (Paseo)
     4. Barasoain Church Scroll
     5. Printing Press / Ink Block (Casa Real)
     6. Kababaihan Petition Letter (Bahay Paaralan)
     7. Cathedral Bell (Malolos Cathedral)
     8. Cathedral Cross / Key (Saint Elizabeth of Hungary Parish)
   - A full set unlocks skins and achievement points. Relics, skins and achievements are stored in SQLite.
6. **Data and UI.**
   - Stored data: high score, total coins, audio settings, score records, distance, landmark reached, play date, unlockables.
   - UI: Main Menu, Settings, High Score, Game Over, Retry.
   - HUD: score, coins, active power-up, current zone, guard proximity.
   - Game Over screen: score, distance, coins, zone reached, high score.
   - Audio: music volume, SFX volume, mute.
7. **Evaluation.** Likert-scale questionnaire with STI College Malolos students (Tham et al., 2025), covering engagement, immersion, cultural relatability, tourism awareness and satisfaction.
8. **Game flow.**
   - Main Menu: Play, High Score, Settings, Exit, Achievements.
   - Run: auto-run, guard behind.
   - Loop: HUD with relic progress.
   - Zone change: slow-mo.
   - Game Over (major obstacle or caught): score, distance, coins, zone, survival time, high score. Retry or Main Menu.

## Requirements

**1.0 Functional**
- REQ001–004: move left and right, jump over low obstacles, slide under high obstacles.
- REQ005–007: incoming lane, same-direction lane, runnable center line path.
- REQ008–010: generate locally themed vehicles, pedestrian obstacles and road hazards.
- REQ011–013: collect coins and power-ups; each localized power-up has a distinct effect.
- REQ014–015: guard chase all run, getting harder as the player progresses.
- REQ016–019: track score; distance score; coin score; progression from completed landmark zones.
- REQ020: change the gameplay environment at the required distance for a new zone.
- REQ021–023: slow-motion sequence on entering a new zone, emphasis on landmark details, return to normal speed.
- REQ024–025: store total coins and audio settings locally.
- REQ026–027: store the high score (PlayerPrefs) and show it on Game Over.
- REQ028–033: view the previous run's score, distance, coins, landmark reached, survival time and play date.
- REQ034–036: end the run on collision with a major obstacle or a guard catch; show a Game Over screen.
- REQ037–041: main menu with Play, Exit, Settings and High Score.
- REQ042–046: HUD with score, coins, active power-up, current landmark zone and guard proximity indicator.
- REQ047–048: Retry and Main Menu from Game Over.
- REQ049–051: settings for music volume, SFX volume and mute.
- REQ052: show the local high score record in the interface.

**2.0 Non-functional**
- REQ053: at least 30 FPS on supported Android devices.
- REQ054: loads within 5 s of launch.
- REQ055: stable performance as difficulty rises.
- REQ056: optimized for mid-range Android.

**3.0 Operational**
- REQ057: Android compatible.
- REQ058: fully offline.
- REQ059–061: PlayerPrefs for audio settings, coin balance and high score.
- REQ062–066: SQLite for run logs, score records, unlockable status, play dates and distance records.

**4.0 Security**
- REQ067: no personal user information.
- REQ068–072: only gameplay data, all stored locally (score, coins, settings, unlocked items).
- REQ073: runs safely.

**5.0 Political and cultural representation**
- REQ074–076: traffic shown as fictional obstacles; real road users never insulted or discriminated against.
- REQ077–081: landmarks respectful and stylized; never mocking, damaging or misusing their cultural or historical identity.
- REQ082–084: no content targeting real political individuals, parties or symbols.
- REQ085–088: school-inspired elements fictional and respectful; no negative portrayal of real schools or organizations.
- REQ089–091: government landmarks respectful; no negative portrayal of government offices or institutions.
- REQ092–094: fictional characters, fictional events and stylized scenarios.
- REQ095–098: no offensive, discriminatory, vulgar or harmful content.
- REQ099–100: humour lighthearted and appropriate.
- REQ101–102: school rule violations never shown as acceptable; school incidents shown as fictional story consequences.
- REQ103: no encouraging unsafe behaviour.
- REQ104: no promoting misuse of emergency devices.
- REQ105: no encouraging disrespect toward authority figures.
- REQ106–109: familiar Filipino environments, vehicles and road elements; relatable local surroundings.
- REQ110–113: promote awareness of selected Malolos cultural and historical elements through landmark zones, visual themes and stylized environmental design.
