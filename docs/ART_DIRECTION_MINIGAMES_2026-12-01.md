# Mini-game screens + zone banner: art review and direction (1 Dec 2026, Claude Code)

DON: "use all design skills" for the mini-game art and the arch banner. Reviewed with the creative-director and character-appeal
skills on true portrait captures (1080x1920) of Palosebo, Basag-Palayok, Sipa, Tumbang Preso, Kalesa Ride and the HUD zone banner.
Nothing below is installed yet except the two Kalesa Ride fixes at the end. Each phase needs DON's go.

## What works
- Clear staging: the title stamp, one big action in the middle, the score pill at the bottom. The eye knows where to go.
- Festival palette (gold / cream / navy / red) is consistent across every screen and matches the HUD.
- Sipa's painted riverside is the quality bar: depth, light, texture.
- Kalesa Ride: the kalesa, the wheel and the rolling old town read well; the fact card sits cleanly in the sky.
- Zone banner: readable, sits clear of the HUD pills.

## Problems (most important first)
1. **Two art styles.** Sipa is a painted illustration; the other four are flat code shapes. Side by side, the flat ones look unfinished.
2. **Three screens share one template.** Palosebo, Palayok and Tumbang Preso all use the same sun-ray burst, banderitas, crowd strip
   and sky. They feel like one screen with a different prop.
3. **Kids feel generic** (character appeal): one face for every kid, symmetric T-poses (the taya stands with arms straight out),
   no personal habit or reaction. The thrower and climber are small and partly covered by pills.
4. **Small instruction text.** The sub-line under the stamp is about 30 px on a 760-wide design: hard to read on a phone at arm's length.
5. **No "how to" anticipation.** The new flick throw has no hand hint, so a first-time player may tap instead of swipe.
6. **Kalesa Ride** had an empty bottom 40% and dark horseshoes (both fixed, below).
7. **Banner** is small (74% scale) next to the coin/star pills; the title is readable but the arch detail is lost on a phone.

## Proposed direction: "painted fiesta storybook"
- **Painted backdrop per game** at Sipa's quality (each its own place): Palosebo = town plaza at a fiesta; Palayok = barrio yard;
  Tumbang Preso = barrio street with a sari-sari store; Kalesa = old-town street strip that tiles sideways. Made by Codex or SpriteCook
  from one shared style prompt, then imported as one texture per screen (Sipa already works this way: `Resources/SipaArt/Riverside`).
- **Game pieces stay code-drawn** (pole, pots, lata, tsinelas, horseshoes, kids) with the ink outline, so they stay sharp and animate.
- **Kids get personality:** three face variants (grin, determined, surprised), asymmetric poses, a habit each (the taya bounces on his
  toes and taunts, the thrower winds up before the throw, the climber wipes sweat), and they react to wins and misses.
- **Bigger text:** sub-line 38 px with a cream pill behind it; key words in gold.
- **Hint hands:** a ghost hand shows the gesture for the first second (tap, swipe up, tilt, rhythm tap).
- **Banner:** 85-90% scale, a short slide-down with a little bounce, and a bigger city-name plate.

## Phases (each needs DON's go)
1. Hint hands + bigger text + kid poses and reactions (code only, quick).
2. Painted backdrops for Palosebo, Palayok, Tumbang Preso and Kalesa (prompts for Codex/SpriteCook; I import and wire them).
3. Banner scale, motion and name plate.

## Installed now (1 Dec)
- Kalesa Ride: the street fills to the bottom edge (cobble rows, lane lines), the beat track sits lower, and the horseshoes are thick
  bright gold with a glow so they read on the navy track. Compiled; not re-captured yet.

## UPDATE (1 Dec, later): Codex's painted art + the theme restyle (DON: "match our game theme colors", "you take over")
- Codex had already replaced the code backdrops with painted art (`UI/Resources/FiestaArt/`) and added a HUD kit
  (`PistaGames.Hud.cs`). DON told Claude Code to take over. Codex's version is backed up in `docs/backups/backup_minigame_ui_2026-12-01/codex_version/`.
- Claude Code restyled that kit to the Takbo style (UI_STYLE_GUIDE): sticker plates (ink outline, darker bevel, gloss, shadow);
  a Sky header with a yellow-gradient Chunky title and the instruction on a white card; an Ink action bar with a Green "do it now"
  button that pulses (Slate while waiting); timer fill Yellow, then Orange, then Red; round notices on white cards (misses in Red,
  wins in Yellow/Green); recap = white card, Sky title band, yellow coin sticker, sourced fact, green TAP TO CONTINUE. Pop-in motion
  (BackOut 0.3 s) via `PistaPopIn`.
- Sipa moved onto the same kit (header, timer, action bar, recap) so all 5 screen games match.
- Gesture hints (`GestureHint` + `PistaHint`): a white glove shows tap (Palosebo, Palayok, Kalesa), swipe up (Tumbang Preso) or
  tilt (Sipa) after GO!, and fades at the first touch or after 3.2 s.
- Checked: all 5 games captured in portrait (play + result) in Editor Play; no errors; saves restored.
- Not checked: a real phone, tablet or tall-phone shapes, safe-area notches on a device. The Kalesa hint hand overlaps the
  action bar's "HITS" label until the first tap.

## UPDATE (1 Dec, spacing pass; DON: "be consistent - the spacing, the text alignment"; ui-ux-pro-max rules)
- One layout grid in `PistaGames.Hud.cs`: full-width plates 640 (header, action bar, Kalesa beat track), 40 from the safe area
  top and bottom, 18 between stacked plates, 14 inner padding everywhere.
- One type scale: 60 titles, 40 buttons and coins, 32 labels, 28 main body, 24 secondary body, 18 source lines (was 14 sizes).
- Action bar: a fixed status slot on the left (changing numbers never move the layout) and equal padding at both ends
  (was 17 left / 10 right). The header instruction card has the same padding as the plate.
- Result card: equal top and side insets, the same rhythm in every game, and the TAP TO CONTINUE button now sits about 28 units
  above the bottom edge (was 7).
- Checked in Editor Play, portrait, all 5 games (play + result). Round notices were captured mid pop-in, so they look small in
  the test pictures. Not checked on a phone.

## UPDATE (1 Dec, loading-screen elements, subtle bottom strip, puzzle ring timer)
- DON: "consistent like the loading screen bar": every plate gets the loading bar's cream ring; the mini-game timer under the
  header and the Kalesa beat track are the loading screen's capsule (LoadingBarPack art, MRLoadingBarView), not new art.
- DON: "the bottom bar - people may think it's a button": the action bar is now a quiet glass strip (Ink 55%, no bevel, no fill,
  no ring): status on the left, a thin divider, the cue words on the right (light yellow when it is time to act, muted while waiting).
- DON: "make the timer around the question for the puzzle": the landmark showcase quiz's trivia timer is now a ring hugging the
  question card (`PistaGames.BorderTimer` / `SetBorderTimer`), draining from the top centre, yellow then orange then red. The old
  bar under the card is hidden (its tick sounds still play). The mini-games keep the loading-bar timer.
- Checked in Editor Play, portrait. Not on a phone. Backups in docs/backups/backup_minigame_ui_2026-12-01/.
