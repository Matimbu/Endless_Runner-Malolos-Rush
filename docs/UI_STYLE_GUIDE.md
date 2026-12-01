# Malolos Rush — UI Direction ("Takbo" style)

**Agreed 18 October 2026.** This is the shared UI handoff for Claude Code and Codex, the companion to `ART_DIRECTION.md` (3D art). Read it before drawing, rendering or changing any menu, HUD, icon or popup. Later explicit instructions from the user take precedence.

**Status:** the earlier Codex UI drafts (cream/navy cards, `Malolos_HUD_UI_Draft`, `Malolos_Shop_UI_Draft`, `Malolos_Relics_UI_Draft`) are **superseded**. The user rejected them as too plain and asked for something "creative and saucy". The new reference is the *Subway Surfers UI/UX revamp* by Jesus Vera Vera (Behance 188445103; sheets saved in `UI_References/Subway_Surfers_UIUX_Behance_188445103` in the shared art workspace). We learn its **principles**, then give them a Malolos identity. We do **not** copy its art, logo, characters or layouts.

![Home screen](ui/01_home.png)

---

## 1. What was built (18 October 2026, Claude Code)

| Screen | What it is now | Code |
|---|---|---|
| **Home** | The menu *is* the game world: a render of our student running toward the camera with the guard chasing, on the road to Malolos Cathedral. **Tap anywhere to run.** Coin and best-score pills (green **+** opens the Shop), settings gear, the logo over a turning Philippine sun, the tagline ribbon "TAKBO NA, MALOLENYO!", HOW TO PLAY and EXIT on the left, and a RELICS / SHOP / RANKS bottom bar | `Assets/MalolosRush/Scripts/UI/MainMenuHome.cs` |
| **Shop** | Tabs: **RUNNERS** (big preview card plus a grid of runner cards: green ring and tick = equipped, grey with a lock and price = not owned) and **POWER-UPS** (rows with level pips, duration and an UPGRADE button) | `ShopScreen.cs` |
| **Heritage Relics** | Progress bar "x / 8 FOUND", a grid of relic stickers (found = colour and tick, missing = dark silhouette and "?"), and a story card for the selected relic | `RelicsScreen.cs` |
| **Settings** | Music and sound-effect sliders, a mute switch, 30/60 FPS. Saved on close | `SettingsScreen.cs` |
| **How to Play** | Five swipeable cards (move, coins + revive, relics, power-ups, guard + pause) ending with "LET'S RUN!" | `HowToPlayScreen.cs` |
| **Ranks / name entry / revive** | Popup cards with a tilted colour header: TOP RUNNERS (Top 5 + Personal Best), NEW HIGH SCORE! (name entry), CONTINUE? (revive countdown) | `Leaderboard/LeaderboardUI.cs` |
| **Exit** | "LEAVING ALREADY?" popup: STAY / EXIT | `ConfirmPopup.cs` |
| **In-game HUD** | Score and coin pills, chunky pause button, outlined zone name, guard bar with a guard portrait, landmark "A MOMENT IN HISTORY" card | `GameplaySkin.cs` |
| **Pause / Game Over** | PAUSED card (sliders, RESUME, MAIN MENU); "HULI KA!" card (score, coins, best, RUN AGAIN, MENU) | `GameplaySkin.cs` (`PauseCard`, `GameOverCard`) |

The shared style kit is `Assets/MalolosRush/Scripts/UI/MalolosUI.cs`. All sprites and fonts are in one asset, `Assets/MalolosRush/UI/Resources/MalolosUIArt.asset`. Art files live in `Assets/MalolosRush/UI/Menu` and `Assets/MalolosRush/UI/Screens`.

| | | | |
|---|---|---|---|
| ![Shop runners](ui/02_shop_runners.png) | ![Shop power-ups](ui/03_shop_powerups.png) | ![Relics](ui/04_relics.png) | ![Settings](ui/05_settings.png) |
| ![How to play](ui/06_how_to_play.png) | ![Ranks](ui/07_ranks_popup.png) | ![In game](ui/09_ingame_hud_revive.png) | ![Game over](ui/10_game_over.png) |

**Nothing was removed.** Every button still calls the original `MainMenuManager` / `GameManager` handler, so the capstone menu flowchart (Play, Settings, High Score, Exit and so on) is unchanged ("pwede dagdag, bawal bawasan"). The old scene panels are hidden, not deleted. If the art asset is ever missing, the game falls back to them.

---

## 2. Why it looks like this (the reasoning)

1. **Our players are Senior High School students on mid-range phones.** They decide in seconds whether a game feels "real". The reference games set that expectation: bold colour, thick outlines, buttons that feel pressable.
2. **The menu is the game world.** Showing the runner and the guard on a real Malolos street sells the premise (escape the guard, run through history) before any text is read. "Tap anywhere to run" makes starting a run **one tap**.
3. **Thick ink outlines and outlined text** stay readable over any background, whether a bright sky, a dark road or a busy landmark. Thin text and flat cards (the old drafts) disappear over 3D scenes.
4. **Beveled "sticker" buttons with a squash on press** give touch feedback without sound or vibration. Players feel the tap registered.
5. **Paint drips, the halftone bottom bar and the red ✕ on a paint splat** are the reference's signature. On our side they read as **jeepney paint**: hand-painted, bright, a little messy. This identity comes from the street, not from a corporate app.
6. **Filipino identity, not just a skin:** jeepney colours (red, yellow, blue), the Philippine flag's **sun** behind the logo, Filipino copy ("TAKBO NA, MALOLENYO!", "HULI KA!"), the sari-sari store as the Shop icon, the cathedral bell for Relics.
7. **One consistent layout everywhere**, so nothing has to be relearned:
   - Currencies sit top-left.
   - Settings sit top-right.
   - The screen title is big and centred.
   - Content sits in the middle.
   - Close (or navigation) sits at the bottom, where the thumb is.
8. **Built in code from one kit.** Every screen uses the same helpers, so a colour or outline change happens in one place. Shapes are generated at runtime, which keeps texture memory and APK size small. The only bitmaps are icons and the home render.
9. **Honest UI.** Runners without a 3D model say "3D MODEL COMING SOON". Relics without a story get a short factual fallback. The shop never pretends.

---

## 3. Visual rules

### Palette (sRGB)

| Role | Hex | Use |
|---|---|---|
| Ink | `#162140` | All outlines, dark text, bottom bars, drips |
| Sky | `#2E8BEA` / dark `#185CB4` | Primary buttons, tabs, headers |
| Green | `#4CC43C` / dark `#288C28` | Go / buy / resume / selected |
| Yellow | `#FFC430` / light `#FFE88C` / dark `#D68416` | Coins, prices, logo, highlights |
| Red | `#E63946` / dark `#A01E2D` | Close, exit, danger, "HULI KA!" |
| Orange | `#FF9620` / dark `#C86210` | Progress fills, tags, new high score |
| Slate | `#3E4466` | Top bars |
| Grey | `#B8BECC` / dark `#848B9E` | Disabled / can't afford |
| Card white | `#FFFFFF` | Cards (with an ink outline) |
| Glass | Ink at 72% alpha | Resource pills over the world |

Every coloured surface has a **darker edge colour** (its bottom bevel). Never use a colour alone without its outline.

### Type

- **Titles, numbers, buttons:** Barlow Condensed ExtraBold, always UPPERCASE, white or yellow face, **ink outline 0.22–0.30** plus a hard ink drop shadow. Use the *Chunky* SDF asset (`BarlowCondensedExtraBold-Chunky SDF`, atlas padding 20), or thick outlines clip.
- **Body text:** Montserrat Medium, sentence case, ink at about 80% (`#33405F`), no outline.
- **Street accent (1 Dec 2026, DON):** Jeepney Brush (`UI/Fonts/JeepneyBrush.ttf`, `MalolosUI.SignFont`), for street flavour only:
  jeepney route boards (baked PNGs, `Editor/JeepneySignBuilder.cs`), the Karatig Jeepney Rush shout and pill, road-event shouts
  (`RunFx.StreetShout`). Never for menus, HUD numbers, instructions or quiz text. License: Freeware, Non-Commercial (school project
  only; see `UI/Fonts/JeepneyBrush_LICENSE.txt`). For a commercial release swap to an OFL font such as "Barya lang po sa Umaga".
- Big titles may use a vertical gradient (white → pale blue, yellow-light → yellow, peach → red).

### Shapes

- **Rounded rectangles** everywhere (corner radius about 33 design units). No sharp corners.
- **Sticker button** = shadow, then ink outline (5), then darker edge (7–10 below), then face, then gloss on the top half (white at 22%).
- **Drips:** 1–2 ink drips under buttons and the slate top bar. **Never under cards or text.** Too many drips look like legs.
- **Icons:** full-colour objects with a **thick ink outline and a drop shadow**, like stickers (see the icon kit below).

![Icon kit](ui/icon_kit.png)

### Motion

| Element | Motion |
|---|---|
| Popups and cards | Pop in with BackOut ease, 0.3 s |
| Screen content | Slides up 80 units and fades in, 0.35 s |
| Home buttons | Spring in from the edges, staggered 0–0.22 s |
| Any button | Squashes to 90% on press, springs back |
| Logo | Gentle breathing scale; the sun behind it turns slowly |
| "TAP TO RUN!" | Pulses |

All motion uses unscaled time, so it also works while the game is paused.

### Layout

- Design width is **760 units**, scaled to the phone. Height follows the screen. All screens respect the safe area (notches).
- Top: currencies left, gear or pause right. Middle: title, then content. Bottom: navigation bar or the close splat.
- Touch targets at least 84 design units (about 9 mm on a phone).

---

## 4. How Codex follows this approach (same as the 3D work)

Codex's scope stays as agreed: **create assets only, no Unity scene or script edits and no Git.** Claude Code integrates the deliveries into Unity.

### What Codex can make for the UI

| Asset | Spec |
|---|---|
| **Sticker icons** (new power-ups, menu icons, badges) | 256×256 PNG, transparent, object centred filling about 84%, **ink `#162140` outline about 10–14 px at 256**, ink drop shadow below at about 60% opacity, no text baked in |
| **Runner portraits** (shop cards for Jeepney Barker, Katipunero, Kalesa Driver…) | 512×512 transparent PNG, **same pose and camera as `Runner_Student.png`** (3/4 view, running, full body, soft studio light), no background, no outline (cards add it) |
| **Relic / power-up renders** | Render in **Rounded Style 03** (see `ART_DIRECTION.md`), transparent background. **Never deliver on grey studio backgrounds**: we had to key those out by hand |
| **Home background renders** | 1080×2160, rendered from the in-game camera style; characters on a **separate transparent layer** so the menu can animate them |
| **Decorations** (splats, ribbons, frames) | White-on-transparent shapes, so Unity can tint them with the palette |

### Rules for Codex

1. **No text inside images.** All words are live text in Unity (editable, translatable, sharp).
2. **No thin outlines, realistic gradients, chrome or glass effects.** Bold, flat-shaded and outlined.
3. **No copied Subway Surfers material.** Use the reference for principles only. Never trace its icons, characters, logo or screens.
4. **Malolos first.** When choosing a symbol, prefer a local one: jeepney, sari-sari store, tricycle, cathedral bell, the Philippine sun and stars.
5. **Back up, version and preview**, exactly as for 3D:
   - Deliver in `UI_<Name>_vNN_codex_version/`, with a README and a CHANGELOG.
   - Include a preview sheet showing the asset at full size and at 48 px, on both a light and a dark background.
6. Use the generator scripts as the reference for outline, shadow and sizes: `Art_Direction/UI_Style/tools/make_icons.py` (shared art workspace) and `make_screen_art.py` (Python + Pillow, supersampled 4×). New stickers should match them side by side.

### Prompt to paste into Codex

> Read `UI_DIRECTION.md` and `ART_DIRECTION.md` first, then view `Art_Direction/UI_Style/screens/` and `Art_Direction/UI_Style/icon_kit.png`.
>
> Our UI is the chunky "Takbo" style:
> - Thick ink-navy `#162140` outlines.
> - Sticker-like full-colour icons with drop shadows.
> - Jeepney colours (sky `#2E8BEA`, green `#4CC43C`, yellow `#FFC430`, red `#E63946`).
> - The Philippine sun as a motif.
>
> Make only image assets: no Unity edits, no Git, no text baked into images. Match the size and outline specs in section 4, use transparent backgrounds (never grey studio backgrounds), and deliver in a versioned `UI_<Name>_vNN_codex_version/` folder with a README, CHANGELOG and a preview sheet at full size and at 48 px. Use the Subway Surfers sheets only as principles, never copy them.

---

## 5. Technical notes (for Claude Code / programmers)

- **Adding a screen:**
  - Subclass `MenuScreen` (the frame, title, bottom close and back button are free).
  - Fill `Content` (700 wide, `ContentH` tall), using `MalolosUI.Chunky / Card / Text / Outlined / Progress / SliderBar`.
  - Open it with `MenuScreen.Open<T>(canvas, configure, onClosed)`.
- **TextMesh Pro outline and shadow:** after changing material properties, call `UpdateMeshPadding()`. Otherwise the shadow clips into grey boxes (fixed in `MalolosUI.Outlined`).
- **Don't use `??` with Unity objects.** A destroyed or missing component isn't C# `null`. This bit us once (`CanvasGroup`).
- **Re-rendering the home background:** the camera and character poses are documented in the 18 October session log (camera at the cathedral approach road, FOV 52, runners on layer 31 rendered separately with a transparent clear). Rerender whenever the cathedral area or the character models change.
- **Previewing at phone size in the editor:** switch the canvas to Screen Space – Camera with a 1080×2340 render texture, then call `MainMenuHome.Rebuild()`. Do this only in play mode, or without saving the scene.

## 6. Open items

- Runner portraits for Jeepney Barker, Katipunero and Kalesa Driver (currently silhouettes with initials): a Codex task once their 3D models exist.
- Story text for relics whose `description` is empty (adviser item 8).
- Phone test of the new layouts on small (16:9) and tall (20:9) screens.
