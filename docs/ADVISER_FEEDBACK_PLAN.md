# Adviser Feedback — Implementation Plan

**Received:** October 2026 · **Current progress (adviser's estimate):** 6/10
**Rule from the adviser:** *"Pwede dagdag, bawal bawasan"* — new features may be added, but nothing listed in the project paper may be removed.
**Target users:** Senior High School students in Malolos.

## Decisions (team Q&A, 18 October 2026)

| Topic | Decision |
|---|---|
| **Purpose of coins** | (1) Shop currency for skins and power-up upgrades; (2) added to the final score — **1 coin = 10 points**; (3) **revive** after being caught — price **doubles each use** in a run (100 → 200 → 400 coins) |
| **Relic history cards** | Free — unlocked by collecting the relic |
| **Leaderboard storage** | On the phone with **SQLite** now (meets the paper); online leaderboard later if time allows |
| **Leaderboard screen** | **Top 5** scores plus a **Personal Best** section |
| **Name entry** | Asked at Game Over **only when the score makes the Top 5 or beats the Personal Best**; remembers the last name |
| **Pause** | Works **everywhere**, including during landmark showcases; resuming continues where it stopped |
| **UI style** | ~~Codex's UI drafts~~ replaced (18 Oct) by a **chunky mobile-runner style** inspired by the Subway Surfers UI/UX revamp: the menu is the game world (tap anywhere to run), beveled sticker buttons with thick navy outlines, outlined titles, resource pills, big bottom bar - with Malolos flavour (jeepney sign colours, Philippine sun behind the logo, "Takbo na, Malolenyo!") |
| **Guard event** ("guard gives up her spot") | When the runner is caught, the guard **taunts**: a Mixamo laugh/taunt animation (team downloads), a Style 03 **batuta** in his hand, and a speech bubble ("Huli ka!") |
| **Government buildings** | **Hall of Justice** first; others to follow when the team sends which ones and photos |

## Build order

1. Game Over name entry + SQLite leaderboard (Top 5 + Personal Best)
2. Pause works everywhere, including showcases
3. Coin rules: coins in the final score, revive with doubling price
4. Main menu and overall UI redesign (Codex draft style), clearer menu flow
5. Tutorial / How to Play — test and validate every screen
6. Guard taunt (animation, batuta, speech bubble)
7. Hall of Justice and clearer environment signage
8. Catalogue every collectible and power-up (document + in-game info), with relic collection validation

## Status

| # | Item | Status |
|---|---|---|
| 1 | Name entry + SQLite leaderboard | **Done** (18 Oct) — SQLite (sqlite-net 1.3.3) on the phone; name entry on a Top 5 / Personal Best score; Top 5 + Personal Best card at Game Over and from the main menu LEADERBOARD button; online upload hook ready (`IScoreUploader`) |
| 2 | Pause everywhere | **Done** (18 Oct) — pausing during a landmark showcase freezes it instead of cancelling it; Resume returns to the showcase slow motion and the showcase finishes normally; the pause button stays tappable over the showcase card |
| 3 | Coin rules | **Done** (18 Oct) — coins add 10 points each to the final score; **revive**: after being caught or crashing, a "CONTINUE?" card (5 s countdown) offers a revive for 100 coins, doubling each use in a run (100 → 200 → 400); reviving clears nearby obstacles, drops the guard back and gives 2 s of invincibility; declining or timing out leads to Game Over and the leaderboard |
| 4 | UI redesign | **Done** (18 Oct): every screen restyled in the chunky "Takbo" style (see [UI_STYLE_GUIDE.md](UI_STYLE_GUIDE.md)). Covers Home (world render, tap to run), Shop (runners + power-ups tabs), Heritage Relics (grid + story card, icons assigned to all 8 relics), Settings, How to Play (5 cards with the current rules), Ranks, Exit, in-game HUD, Pause, Revive and Game Over. All original buttons and handlers kept |
| 5 | Tutorial validation | **Partly done**: How to Play rewritten to match the current rules (swipes incl. hold-and-chain, coins = 10 points + shop + revive, relics, all 5 power-ups, stumble vs crash, pause). Still to do: test each card on a phone with a first-time player |
| 6 | Guard taunt | Planned — needs the Mixamo animation from the team |
| 7 | Hall of Justice, signage | Planned — needs photos |
| 8 | Collectibles catalogue, relic validation | Planned |
