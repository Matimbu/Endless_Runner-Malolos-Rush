> **Latest installed checkpoint — 24 October 2026:** Read [CODEX_CORE_CHECKPOINT_2026-10-24.md](CODEX_CORE_CHECKPOINT_2026-10-24.md) before continuing. Guard-off/economy, all-completed-set quizzes, Goal HUD/toasts, laps/Ledger/missions, five placed collection sets, seven-entry Album, supplied Kalesa/themes, simplified wardrobe and settings are installed. Photo puzzles and two world placements remain deferred. Last full core run: 230 passing checks; final shield/lifecycle regression and APK build are still pending. The checkpoint lists a known Kalesa shop-duration mismatch and preserves the dirty MainMenu state. Older planning-only/two-quiz-limit notes below are superseded.

# Claude handoff — confirmed Update 3 plan

24 October 2026. Latest human decisions supersede earlier photo-puzzle and guard plans. **This document is a confirmed design and implementation plan, not a claim that Update 3 gameplay/HUD/model changes are installed.** Preserve hand edits and work one implementation chunk at a time after its file/risk plan and go.

## What is already done

- DON explicitly requested a coin reset. Unity MCP reset only the saved `TotalCoins` bank: **8,733 -> 0**. Relic tokens, skin ownership/equipped choice, upgrades, Album data, scores and other progress were not reset. Subsequent save-restoring tests snapshotted/restored zero; MCP verified the saved balance is still zero.
- Presidential/Album compatibility correction is installed. A matching old **9/9** completion or a real new quiz pass counts for that required landmark. Photo puzzles are no longer a Presidential requirement. Old completion does not create a quiz-pass key or award score/tokens. See `../Presidential_Legacy9_Correction_v01_codex_version/CLAUDE_HANDOFF.md`.
- Existing Barasoain teaching/quiz/+500/token/Album loop remains. Robinzons remains an optional Album cameo outside educational completion requirements.

## Confirmed decisions from DON

### 1. Guard off by default; retain the system

- Add `guardEnabled = false` in the existing GameManager/config authority. Keep the GuardController files, prefab, art and compatibility code; no deletion.
- With the flag off, no active/spawned guard, chase meter, guard catch game over, guard bonus score or guard setback from power-ups/pickups/revive/showcases.
- Runs end through obstacle crashes, with the existing revive -> eligible quiz -> final score save -> Game Over flow retained. Pothole/side-bump behavior must be audited so a hidden guard cannot kill the player after a second stumble.
- Reuse an appropriate existing simple stumble/fall animation. An internal legacy animation parameter named `Caught` can remain if needed for existing controllers; visible messaging must describe an obstacle fall, not being caught by a guard. Do not break female animation controllers or rider bindings.
- Remove guard instructions from tutorial/mission/game-over copy where they actually exist. Current MissionsScreen has no guard wording in the audit; do not edit unrelated content merely to create a diff.
- A deliberate future `guardEnabled=true` should restore the retained mode safely. Mode-specific scoring, HUD and callbacks must agree with the flag.

### 2. Five Malolos power-up identities

Keep **both enum identifiers and integer values**. Upgrade saves currently use enum names (`PowerUpLevel_` + type), so preserving only numeric order while renaming enum members would lose saved upgrade associations. Change player-facing names/models/icons/effects as described below; preserve stable IDs and serialized prefab references.

| Existing enum slot | Player-facing identity | Confirmed behavior |
| --- | --- | --- |
| CobraEnergyDrink = 0 | Inipit Rush | Existing speed boost and bonus score per coin; correct the unintended spendable-coin inflation |
| CoinMagnet = 1 | Ensaymada Magnet | Existing coin attraction |
| Motorcycle = 2 | Kalesa | Speed/invincibility carriage identity; locate and validate the actual Kalesa source/rig before model replacement |
| CrowdEvasion = 3 | Salakot Shield | **Stays until one hit. No expiry timer.** One charge, ends when consumed; show **1 HIT** |
| Ambulance = 4 | Fiesta Marching Band | Clears traffic ahead; no guard pushback while guard is disabled; instant effect, no fake countdown |

The later Shield decision supersedes Salakot Disguise/blinding and any earlier timed-shield proposal. Latest re-theme replaces the older separate Ensaymada hit-shield / Inipit double-jump proposal; do not silently combine every historical power-up idea.

An untimed one-hit shield has no useful duration upgrade. Stop offering duration upgrades for that slot, show its honest one-hit behavior in Shop/HUD, and retain old upgrade save keys without charging for an ineffective purchase. No new interchangeable hat/headwear inventory: the shield is a temporary power-up; existing female Singkaban Flowers remains as-is.

Existing running scene values observed during audit (before upgrades): Cobra/Inipit 2 s at 1.4x speed, motorcycle slot 4 s at 1.6x, old Crowd Evasion 2 s, coin magnet 8 s, Ambulance immediate with a 0.1 s display. These are observations, not approved new tuning. Earlier Kalesa 10 s/once-per-lap targets need reconciliation during its own implementation plan; never hard-code a 10 s toast when the actual effect differs. No Kalesa gameplay model was found in the inspected Unity Art folder; only a Skin_Kalesa definition was found. DON says a Kalesa model exists, so locate its real source before claiming it is integrated.

### 3. Coin economy and revive prices

**Exact confirmed per-run revive price sequence:**

| Revive number in the run | In-game coins |
| --- | ---: |
| 1 | 100 |
| 2 | 200 |
| 3 | 500 |
| 4 | 1,000 |
| 5 | 2,000 |
| 6 | 3,000 |
| 7 | 4,000 |
| Later | Add 1,000 each time |

This follows DON's final clarification: **after 1,000, increment by 1,000 only**. It is not the proposed 1-2-5 repeating pattern and not doubling after 2,000. DON did not choose the proposed one-/three-revive cap; do not add that cap. Use safe integer arithmetic at extreme counts. “Pesos” in the discussion refers to the game's coin pricing; no real-money feature is being added.

Current code still starts at 100 then doubles using a left shift. **The new sequence is planned, not installed.**

Confirmed inflation bug to fix: CoinCollectible currently adds `CobraBonusScorePerCoin` (5) to the amount passed into `GameManager.AddCoins`. During the boost, a normal 1-coin pickup becomes **6 spendable coins**, and those extra coins are also multiplied by pointsPerCoin for score. Separate the intended bonus score from the spendable bank. A normal pickup should bank its base coin value; fused coin pickups should retain consistent base value/bonus treatment. Reuse GameManager/HUD scoring and preserve exactly-once collection/score saving. No second wallet, broad currency conversion, unapproved upgrade-price changes or arbitrary coin-density nerf in this patch.

Playtest real earnings per run after fixing inflation before further price changes. Existing high scores use earlier rules; preserve them unless DON separately requests a reset or a mode-specific board.

### 4. Goal HUD and truthful progress

Use existing Takbo/MalolosUI colors/fonts/art, portrait safe-area handling and input-transparent HUD elements. Keep pause and swipe areas usable.

1. **Goal panel:** always visible during active running, top-left under existing top controls. Current configured landmark, three relic slots gray->gold, x/3 and a Next hint. Use the current landmark zone when it has configured content; otherwise target the next incomplete configured landmark in forward route order. Handle no available target/all complete without inventing collectible progress. Reuse existing run progress and zone events.
2. **Photo-puzzle decision:** separate collectible photo puzzles are **deferred**. Show only a small **“Photo puzzles coming later”** label. Do **not** display an active x/9 bar, fake progress, photo pickup events or photo toasts. The old read-only 9/9 Album compatibility is a different system and stays intact.
3. **Power-up stack:** icons/names and actual shrinking bars/seconds for timed effects, flashing in the last 2 s. Show at least 2-3 simultaneous effects without inventing separate timers. Salakot Shield shows **1 HIT** with no countdown/bar/last-two-second flash. Fiesta Band uses an instant-effect toast/indicator. Never let display timers disagree with PowerUpManager/upgrades.
4. **Single toast queue:** center-top, non-blocking, normally 2.5 s, one visible at a time. Include relic found + piece name + teaching fact, set complete, lap complete and power-up pickup. No photo-piece toast while deferred. Reuse/extend RelicToastUI and the current fact queue rather than leave two overlapping presenters. Only record a fact as presented after its full readable foreground interval; pause/background interruptions must not falsely mark teaching complete.
5. **Collection counter:** bottom-right, permanent x/7 landmarks; use the explicit educational roster and accepted old-9/9/new-quiz compatibility, not the eight road-zone count or current loose pieces.
6. **Run-start banner:** 2 s, “Collect 3 relics of a landmark to unlock its history!” Coordinate it with the toast queue so banners/facts do not overlap.
7. Remove the old guard bar when guard mode is off. The numbered top-left Goal-panel placement is the intended layout; the old bottom bar's removal frees space rather than relocating the target panel to the bottom.

## Existing code inspected; proposed files/components

Under `Assets/MalolosRush/` in C:/Users/DON/Endless_Runner:

- `Scripts/GameManager.cs`: central guard flag/startup handling, zero guard score in that mode, guarded revive callback, separate boosted pickup score, exact new revive sequence, honest Game Over flow. Keep the quiz finalization order and balances.
- `Scripts/GuardController.cs`: safe inactive state, singleton/catch/method guards and opt-in reactivation, without deletion.
- `Scripts/PlayerController.cs`: route fatal obstacle hits through one shield/ride/revive protection decision; retain movement/lane/jump/slide; reuse fall visual. Audit stumbles/side bumps and prevent multiple colliders from spending a shield and killing on the same physical impact.
- `Scripts/PowerUpManager.cs`: untimed one-hit shield state, timed manager queries for HUD, no guard callbacks when off, same enum slots and effect authority. Ride/revive invincibility should absorb applicable contacts before spending the shield. Recollecting the shield refreshes one charge rather than stacking extra charges; clear on run teardown.
- `Scripts/PowerUpUpgrades.cs`: new display names and truthful upgrade eligibility for shield/instant band; preserve existing upgrade keys. Do not sell duration upgrades for an untimed shield.
- `Scripts/CoinCollectible.cs`: bank base value, route the Inipit bonus into score, retain pooling/magnet/sound behavior and duplicate collection guards.
- `Scripts/HUDManager.cs` and `Scripts/UI/GameplaySkin.cs`: hide guard UI/score, show correct score components and new HUD elements; replace guard-specific Game Over text. Keep existing actions.
- `Scripts/UI/RelicSetHUD.cs`, `Scripts/RelicToastUI.cs`: reuse per-run/zone progress, consolidate queued facts and other messages, add start/goal/collection presentation and no fake photo progress.
- `Scripts/PowerUpEntryUI.cs` is currently a **shop upgrade row**, not a runtime timer stack. Reuse visual helpers but do not force a shop component to become a competing effect manager. A small PowerUpStackHUD presenter may be added if needed; it reads existing manager state.
- `Scripts/UI/ShopScreen.cs`, `Scripts/UI/HowToPlayScreen.cs`: new power-up descriptions/names, shield/instant labels, obstacle-focused teaching and economy copy. Inspect MissionsScreen and update only affected wording/educational tasks within the approved chunk.
- Audit guard references in `CameraFollow`, `PathTurnTrigger`, `LandmarkShowcaseManager`, `LandmarkShowcaseTrigger`, `PowerUpPickup`, `RelicPickup`, `StumbleHazard` and `PotholeHazard`. Modify only active/affected call sites. Legacy PotholeHazard can end a run independently; verify actual usage and ensure any active fatal path respects protection.
- `Editor/UIPreview.cs`: disposable Guard Off/Goal HUD, 1 HIT shield and concurrent-power-up/queued-toast preview states. Preview callbacks must not spend coins, unlock milestones or save ownership.
- Existing GamePlay component bindings only where necessary, through backed-up/targeted serialization. New model/icon assets in versioned delivery folders after art approval; no unrelated scene rebuild, Cathedral move, original logo/mixer edit, female skin change or Flowers removal.

## Proposed implementation chunks (each gets its concrete file diff/risks before go)

1. **Economy correction:** fix boosted bank inflation and use the exact confirmed revive sequence; save-preserving tests and a small runtime earnings check.
2. **Guard off + one-hit shield:** central toggle, collisions, scoring, fall/copy, guard-free revive/showcase/turn behavior, honest shield/band presentation.
3. **Goal HUD + shared toast/power-up presentation:** current real progress, permanent collection counter, queued teaching, start banner, coming-later label, portrait previews.
4. **Re-themed art/vehicle integration:** locate Kalesa source; approved rounded assets/icons, fitting and clearance tests; no model-ready claims from a name/placeholder alone.

Laps, landmark spawner variation, seven-story Heritage Map/fog, Ledger, Knowledge Streak, educational missions and verified remaining content remain on the core defense checklist. Do not silently mark them implemented by updating UI labels.

## Still open

- **Two-quiz priority:** DON did not choose a rule; he asked for a clearer visual explanation later. The max-two design is still planned. Before coding selection when 3+ sets qualify, show a concrete visual example and ask. Do not assume locked-first or completion-order was approved.
- Kalesa source/rig availability and duration tuning still need the actual asset/implementation review.
- The full seven-landmark roster/content remains provisional. Santa Isabel/STI opening year/Casa Real fact checks and Barong/Street concepts are still owed. Keep historical facts VERIFY until reviewed; do not invent them.

## Required tests

- Guard off from the first gameplay frame, no chase meter/catch/guard score; optional guard-on mode still safe. No guard-null exceptions on turns, showcases, pickups, revive, Retry or Menu->Play.
- Fatal obstacle ends an unprotected run; shield absorbs one physical hit and is consumed once; a later hit ends the run. Multiple colliders on one obstacle do not bypass it. Ride/revive protection does not waste an unused shield. Shield never expires with time and shows 1 HIT; no ineffective duration purchase.
- Base coin banks one base unit, boosted pickup banks the same base amount with separate score bonus; fused coin values consistent; no duplicate collection/save. Revive costs exactly 100,200,500,1000,2000,3000,4000... per run and reset next run. Accept/decline/timeout/double input and insufficient balance work. Relic-token bank untouched.
- Current landmark/next hint updates with zones and every pickup; permanent x/7 uses correct old/new milestones. Unavailable content never pretends it is playable. Coming-later label has no active photo bar/events.
- Two fast pickups queue; no toast overlap; fact is fully readable before marked seen; pause/background safe; power-up display matches actual effect, pause and upgrade state.
- 16:9 and tall 20:9 native previews, notch/safe-area checks, minimum readable type, no blocked swipe/pause input. No new Console errors. Real-device testing and a fresh APK remain necessary.

## Status for the next Claude session

Coin reset and Presidential legacy correction are done. **Update 3 guard/economy-rule/HUD/power-up behavior and new models are not yet installed.** This confirmed plan is ready for its next implementation go. Do not start every listed chunk at once or delete the retained guard/old save data. No Git commit/push was requested.
