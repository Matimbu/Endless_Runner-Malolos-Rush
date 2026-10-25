# Malolos Rush: Capstone Tracker

**Feature complete: Nov 7 · Testing: Nov 7-13 · Defense: Nov 14**

**Goal:** loop around Malolos → collect relics and photo pieces → learn the facts → pass the quiz → unlock real history. Score is a bonus, not the goal.

Legend: ✅ done · 🔨 in progress · ⬜ to do · ❓ needs decision · ✂️ cut

Update this file when something changes. Keep it short.

---

## 1. Core learning loop
- ✅ Barasoain 3-relic set, resets each run, HUD 0/3-3/3
- ✅ Fact popup on each pickup (~2s); quiz recaps unseen facts
- ✅ Quiz flow: crash → revive → decline → quiz → +500 → save score → Game Over
- ✅ 3 choices, 15s timer, Relaxed mode setting
- ✅ Barasoain Album unlock (game render, real photo, history, credits)
- ✅ Relic token reward (no duplicates)
- ✅ Game Over shows distance, relic progress, quiz status, Album button
- ⬜ Max 2 quizzes when 2 sets are done in one run
- ⬜ Knowledge Streak (x1/x2/x3, wrong answer resets)

## 2. Landmarks (7)
| Landmark | Content | Facts checked | Photo | Playable |
|---|---|---|---|---|
| Barasoain Church | ✅ | ⬜ VERIFY | ✅ | ✅ |
| Casa Real Shrine | ✅ draft | ⬜ VERIFY | ⬜ | ⬜ |
| Malolos Cathedral | ✅ draft | ⬜ | ⬜ | ⬜ |
| Bahay Paaralan ng mga Kababaihan (Women of Malolos) | ✅ draft | ⬜ | ⬜ | ⬜ |
| Marcelo H. del Pilar (the writer, "Plaridel") | ✅ draft | ⬜ | ⬜ | ⬜ |
| Santa Isabel Church | ❓ need marker/plaque info | ⬜ | ⬜ | ⬜ |
| STI Malolos (real name, adviser approved) | 🔨 need opening year | ⬜ | ⬜ | ⬜ |

- ✅ Robinzons: optional fun Album extra (not required)
- ✂️ Scrapped: Ejercito house, Santos-Uy house, Bridge of San Juan, Kalayaan Tree, Eurobake
- ⬜ Team: take your OWN photos of the 7 sites (Google images are copyrighted)
- Rule: never invent facts. Anything not checked stays marked VERIFY.

## 3. Gameplay
- ⬜ Disable guard chase (flag off, do not delete files). Obstacles end the run; replace "Caught" with a stumble
- ⬜ Zone spawners: varied vehicles, fair obstacle patterns, relics near their landmark
- ❓ Photo puzzles (x/9): Barasoain only, or cut?
- ⬜ Lap counter + "LAP 2 COMPLETE" banner

## 4. Power-ups (keep effects, re-theme; do NOT change PowerUpType enum int values)
| Old | New | Status |
|---|---|---|
| Motorcycle | Kalesa (model ✅, seated rider pose ⬜, horse bob + wheel spin in code ⬜) | 🔨 |
| Cobra Energy Drink | Inipit Rush (speed + bonus score) | ⬜ |
| Coin Magnet | Ensaymada Magnet | ⬜ |
| Crowd Evasion | Salakot Shield (blocks 1 hit) | ⬜ |
| Ambulance | Fiesta Marching Band (clears traffic ahead) | ⬜ |

- ⬜ Pickup models (Meshy/Tripo): inipit, ensaymada, salakot, trumpet (under 2k tris each)
- ✅ Coins stay the shop/revive currency; delicacies are separate

## 5. HUD and UI
- ⬜ Goal panel: landmark, relics x/3, photo x/9, "Next:" hint
- ⬜ Power-up stack with timer bars (flash last 2s)
- ⬜ Toast queue: relic found (+fact), photo piece, set complete, lap, power-up
- ⬜ "Collection x/7" counter + run-start goal banner
- ⬜ Heritage Map / fog view on existing AlbumRouteScreen
- ⬜ Ledger (lifetime distance, laps, quiz accuracy, collections, title)
- ⬜ Missions + How to Play update (remove guard text)
- ✂️ Only if time: drag-the-stamp quiz, Rewards Tree, Pabalat wrappers

## 6. Skins (one full set per skin, no separate hats; Singkaban Flowers kept as-is)
Hero suits are worn by OUR runner (own face, no moustache, no weapons), not the real person.

| Male skin | Concept | FBX | In game | Unlock |
|---|---|---|---|---|
| STI Default | ✅ | ✅ | ✅ | Start |
| Barong | ⬜ | ? | ⬜ | Barasoain |
| Festival | ✅ | ✅ | ⬜ | Casa Real |
| Presidential | ✅ | ✅ | ⬜ | Malolos Cathedral |
| Farmer | ✅ | ✅ | ⬜ | Women of Malolos |
| Katipunero | ✅ | ✅ | ⬜ | STI Malolos |
| Street | ⬜ | ? | ⬜ | Santa Isabel |
| Del Pilar Writer's Suit | ⬜ | ⬜ | ⬜ | Del Pilar set |
| Heneral Luna Uniform (khaki) | ⬜ | ⬜ | ⬜ | 3 landmarks passed OR 5 streak |
| Paterno Congress Suit | ⬜ | ⬜ | ⬜ | Barasoain + Casa Real + Cathedral |
| 1899 Officer Suit | ❓ adviser | ⬜ | ⬜ | All landmarks |

- ✅ Placeholder entries in code; missing models cannot be equipped
- ⬜ Import, rig (Mixamo), fit run/jump/slide/Kalesa pose, check clipping, set token prices
- ⬜ Female versions (after male)

## 7. Build and testing
- ✅ Unity validation passed (81 checks)
- ⬜ Build APK now and test on phone every few days
- ⬜ Final test: saving, revive, touch, layouts (16:9 and 20:9), performance
- ⬜ Nov 7-13: alpha/beta testing with testers

## 8. Open decisions
1. ❓ Photo puzzles: Barasoain only, or cut?
2. ❓ 1899 Officer Suit: adviser OK?
3. ❓ Santa Isabel church info
4. ❓ STI Malolos opening year
5. ❓ Update docs/SKINS_README.md (no hat slot, new deadline)
6. ⬜ Push Codex checkpoint/handoff files to GitHub

---

**Next 3 actions:** build APK + test → disable guard + Goal HUD → zone spawners.
