# Heritage Relic economy — 3 Nov 2026 (Claude Code)

## DON's request
One universal spendable currency, the blue-and-gold **Heritage Key** (Subway-Surfers-key style): collect on runs → bank at Run Over → spend on Runner Outfits and Heritage Museum exhibits → permanent unlock. Coins stay separate (power-ups only). Keep it simple: no rarity, crafting, gacha. Female Singkaban = 85 relics. Light mobile VFX: warm-gold sparkles (not white/rainbow), a few particles, never cluttering the road. DON's advice: prove one purchase (Barasoain Church, 20 relics) end to end first; everything else reuses the same purchase call.

## Save system (inspected, not assumed)
- All progress (coins, skins, museum/album unlocks, relic tokens) is **local PlayerPrefs**. Firebase (REST, `OnlineAccounts.cs`) only stores leaderboard rows (username/score/coins/distance) under flat-field server rules.
- So the wallet lives in PlayerPrefs, like coins. **No cloud sync of relics/unlocks exists**, and none was invented. Guest and Google players use the same local store on that phone; signing in does not move or overwrite it. Real server-authoritative purchases would need new Firebase rules + a Cloud Function; not done.

## Installed
- `Scripts/RelicWallet.cs` — the one wallet. Key is the old `RelicTokens_v1`, so earlier quiz tokens carry over. `TryAwardRun(runId, n)` banks once per run (`HeritageRelicRunAwarded_v1` saved in the same write). `TryBuy(ownedKey, cost)` checks owned → balance → writes new balance + unlock flag in one `PlayerPrefs.Save()`; owned/unaffordable/0 price changes nothing (double tap, retry, already owned). `Changed` event. Balance never reads negative.
- `Scripts/HeritageRelicPrices.cs` + **`Data/Economy/Resources/HeritageRelicPrices.asset`** — the only place prices live (edit in Inspector). Outfits by `skinId`, Museum by catalog `Entry.id`. Defaults in code if the asset is missing.
  - Outfits: SK_Street_M / SK_PE_Mixamo_M 15, SK_Farmer_M 20, Skin_Katipunero 25, SK_Barong_M 30, SK_Officer1899_M 35, SK_DelPilar_M 40, SK_Festival_M (male Singkaban) 45, SK_HeneralLuna_M 65, Skin_Singkaban_F_Test 85. SK_Presidential_M 55 is listed but **not sold**: its "complete all landmarks" rule is kept (brief: preserve special requirements).
  - Museum: casa_real 15, barasoain_church 20, malolos_cathedral 20, bautista_house 25, bahay_na_bato 20, heritage_house 20, silver_karatig 15, ensaymada 15, kalesa 15. Outfit cards unlock with their outfit; cards without a reel (municipal_building, golden_crown, barong_tagalog) are not sold.
- `SkinShop.cs` — `RelicCost/UsesRelics`; relic outfits buy through `RelicWallet.TryBuy("SkinOwned_<id>")`. Coin-priced skins unchanged.
- `UI/WardrobeScreen.cs` — locked: "x / 85 RELICS", "Need 60 more relics.", button NEED n RELICS (disabled); affordable: UNLOCK - n RELICS → ConfirmPopup → unlock only; EQUIP is a separate tap.
- `HeritageReels/HeritageMuseumCatalog.cs` — `RelicCost`, `IsBought`, `CanBuy`, `TryBuy`; save key `MuseumUnlocked_v1_<entry id>`. `HeritageReelLibrary.IsUnlocked` also accepts a bought card, so the reel plays from the Album card too. Existing free routes (passed quiz, old 9/9, skin owned, power-up, stop visited) still unlock; nothing becomes locked.
- `UI/HeritageReelsScreen.cs` — header pill now shows relics (was coins). Feature card: "Need 20 Relics to Unlock" / UNLOCK - 20 RELICS → confirm → buy once; watching is free.
- `UI/LedgerScreen.cs` Student Museum Pass — "Relics: N  Museum: x / y Unlocked", "Next: <cheapest card for sale>  Required: n Relics (m more)", rows show price.
- `GameManager.cs` — `RelicsThisRun`, `AddHeritageRelic()` (ignored after Game Over), `LastRunRelics`, `RelicsThisRunChanged`, per-run GUID; banked in `FinalizeScoreAndShowGameOver`. Quiz relic now paid **only on a set's first pass** (`TryUnlock` returned true) — brief's anti-farming rule.
- `UI/GameplaySkin.cs` — HUD pill (top right, under the Knowledge pill when the quiz is on) + `UI/HeritageRelicHUD.cs` (punch + rising gold "+1"). Run Over card: new row "HERITAGE RELICS +N"; Coins/Best rows moved up slightly, landmark card renamed LANDMARK PIECES and shortened 18 units.
- Wording: Shop "HERITAGE RELICS: N", How To Play, quiz card; Ledger no longer prints "+N Relic Tokens".
- Pickup: `Scripts/HeritageRelicArt.cs` builds the pooled template at runtime (no hand-written prefab): `HeritageRelic` (SphereCollider trigger r .62 + `HeritageKeyPickup`) > `VisualRoot` (KeyMesh, GoldAura, GoldSparkles ≤8 particles, OrbitTrail0/1) + `PickupEffect` (14-sparkle world-space burst). `Scripts/HeritageKeyPickup.cs`: float .15 m @ 1 Hz, spin 55°/s, collect once (flag + collider off before anything), +1, sound `RelicPiece3`, guard push-back, pop to 1.15 then shrink/rise (.4 s), returns to pool at .55 s. Low quality: 2 sparkles/s, no trails; Mid: 4/s, one trail; High: 5/s, two trails. No realtime lights, shared materials only.
- Art: `Art/Relics/HeritageKey_v01/Resources/HeritageRelic/` — `HeritageKey_v01.fbx` (DON's Tripo GLB, 2,886 tris, converted in Blender), `HeritageKey_BaseColor.png` 512, `HeritageKey_Icon.png` 256 (Blender render, transparent), `M_HeritageKey.mat` (URP Lit, metallic .45, smoothness .72, emission = base map × .32 so it glows without bloom), `M_HeritageKey_Sparkle.mat` / `M_HeritageKey_Glow.mat` (copies of existing additive particle mats, warm gold). Source GLB kept at `docs/HeritageKey_source_tripo.glb.bak`.
- Spawning: `RoadSpawner.TrySpawnHeritageRelic` replaces one ground-height, lane-centred coin (free trail or pattern line) with a key — never slide/arc coins, so always on a reachable, already-checked spot. Inspector: `heritageRelics`, spacing 280–420 m, first key 140–240 m. Keys skip the showcase/revive obstacle clears like coins.
- `Editor/RelicEconomySelfTest.cs` — **Tools > Malolos Rush > Relic Economy Self-Test**: bank once / no double bank / 12 can't buy 20 / buy Barasoain 22→2 / no double charge / reel unlocked / Female Singkaban 84 fails, 100→15 / coins untouched / not auto-equipped / negative reads 0. Backs up and restores every touched key.

## VFX round 2 (DON's reference image, same day)
DON sent a key VFX reference (soft halo, crisp 4-point gold stars, tiny dots, sweeping gold arcs, ground glow). Now installed in `HeritageRelicArt` / `HeritageKeyPickup`:
GoldAura (2.1 m, warm gold .65, sits .25 m behind the key from the camera), GroundGlow (flat warm pool on the road, one raycast per spawn), GoldStars (≤6 alive, twinkle in place, 4/s; Low 2/s), GoldDots (≤7 tiny drifting specks; off on Low), two OrbitTrail arcs on a rising/falling spiral (time .5 s, tapered both ends; Mid 1, Low 0). `M_HeritageKey_Sparkle` base colour raised to HDR (1.45, 1.25, .8) so stars stay bright on light backgrounds. Key height now 1.1 m (was .95). Pickup pop spins about the parent's up (it used to tip the key over).
HUD: number brought in front of its glass pill (it was faded), pill ends left of the pause button (x 452–632), "+1" rises above the pill. Museum and Runner Outfits header pills use the key icon (were the old bell icon).

## Old-town fallback (DON's go, same evening)
`RoadSpawner.HeritageRelicFallback` (checked every .25 s from `Update`): once a key is `heritageRelicFallbackOverdue` (60 m) late, the nearest active hand-placed ground coin (`HandPlacedItem`, .6–1.35 m above the runner) 30–80 m ahead and within 4.5 m sideways is hidden through `CollectObject` (it returns after 30 s like a collected coin) and a key takes its spot. The scene has 123 hand-placed coins (103 at ground height). Play: zones 4–6, about 900 m → 2 keys, both on hand-placed lines and collected by a straight runner (was 1 per 945 m). No console errors; saves restored afterwards.

## Backups
`docs/backups/backup_heritage_relic_economy_2026-11-03/` (all edited scripts as they were).

## Checked (Unity MCP back, same evening)
- Unity import: model, 3 materials (URP Lit / Particles Unlit), textures, icon and price asset all load; 0 console errors.
- **Relic Economy Self-Test: 21 passed, 0 failed** (bank once, no double bank, 12 can't buy 20, Barasoain 22→2, no double charge, reel unlocked, unlock flag saved, Female Singkaban 84 fails / 100→15, coins untouched, not auto-equipped, negative reads 0). Saves restored.
- Play (GamePlay, 720x1280): a natural key spawned and was collected; at Game Over the wallet went 25→26 once and the Run Over card showed "HERITAGE RELICS +1" with the key icon. Two trigger callbacks in one frame counted once. HUD pill + "+1" seen after the fixes.
- Spawn rate measured: zone 7 (outer road) 2 keys / 621 m (on target); zone 6 old town only 1 / 945 m, because its no-spawn boxes leave few spawner coins (keys only replace spawner coins, not hand-placed coin trails).
- Close-up and road renders vs DON's reference: `docs/heritage_relic_checks_2026-11-03/`.
- Museum (12 vs 25 relics) and Runner Outfits (25 vs 90) captured at 720x1280: NEED / UNLOCK states, "Need 20 Relics to Unlock", "Need 60 more relics.".
- Offline Roslyn: runtime + Editor 0 errors.
- Saves after testing: relics 25, coins 624, Ledger runs 439 / distance 615,947, no award key (all restored). **Not restorable:** the Ledger "last run" card now shows a test run (the original was overwritten by the first test); power-up "collected" flags from test runs were not compared.

## NOT checked
- Tapping UNLOCK in the real menus (logic is self-tested; the confirm popup and buttons were not clicked), Student Museum Pass screen, app restart, phone, Low/Mid quality look, the pickup-pop spin after its fix, a whole run started from the menu (counts from STI).
- Google/guest cloud sync: none exists for any progress; not tested.

## Open questions for DON
- Landmark 3-piece sets + quiz were kept as the learning feature (their HUD says "x/3"). The brief says no fragment counts; confirm keeping them.
- Presidential stays "complete all landmarks" (not 55 relics) unless DON says otherwise.

## Preserve
Codex's world bend/LOD/fog, cutscene files, the pattern director, DON's saves (`RelicTokens_v1` balance carried over unchanged).
