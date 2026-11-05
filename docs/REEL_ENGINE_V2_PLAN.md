# Heritage Reels - engine v2 plan ("make it alive") - 2 Nov 2026, Claude, DRAFT for DON

DON's choices (2 Nov): reels stay real-time in Unity; borrow the shot method from Tim's AI Film Pipeline (each shot =
camera type + action + camera movement + environment); people = reused runner skins; all four motion types wanted.
Tim's pipeline itself is NOT installed: it writes photoreal prompts for Luma/Seedance, which would clash with Rounded
Style 03, cost credits, bloat the APK, and could invent wrong history.

## Today (what the player can do)
Camera: straight line from camFrom to camTo, look point slides, optional orbit, FOV change, handheld sway, ease.
People: capsule stand-ins, one fixed group for every historic shot, straight-line walk with a bob, breathing idle.
Look: per-shot colour tint, letterbox. Transitions: hard cuts only.

## v2 features (all optional per shot, old reels keep working)
### 1. Camera variety
- `camMid`: curved path (bezier) -> crane arcs, swoops over the plaza, curved tracking.
- `rollFrom/rollTo`: Dutch tilt for tense beats (the tied vote).
- `follow`: camera keeps an actor in frame while he walks (true tracking shot).
- `transition`: Cut / Whip pan / Flash / Dissolve / TimeShift / InkWipe into the shot.
- `speedCurve`: slow-motion feel at the end of a move (for the "ONE vote" beat).

### 2. People acting per shot
- Actor `skin`: runner skin as the person (SK_Presidential_M = Aguinaldo, SK_Barong_M / SK_DelPilar_M = delegates,
  Skin_Katipunero / SK_Officer = guards, SK_Farmer_M = crowd), playing the standing idle.
- Actor `shots`: which shots the person is in (different cast per scene; fixes Rizal standing there in 1877).
- Actor `action` with a start time: Walk to a point, Turn to face someone, RaiseHand (vote / oath), Point, Cheer, Bow.
  Done procedurally on the humanoid bones, so no new animation files are needed. A real walk cycle needs a Mixamo
  "Walking" clip (see question 2).

### 3. Ambient life
- Banderitas strung across the plaza, fluttering (like DON's Kamestisuhan photos).
- Flag on a pole waving (Philippine flag only where historically right, e.g. 1898-99 scenes).
- Birds: a small flock crossing the sky / settling on the roof.
- Dust motes in light beams (inside the church), drifting leaves outside.
- Crowd extras milling in the background; a kalesa rolling past.
- Candle / lamp flicker for night scenes.
- `todayOnly` / `periodOnly` props: tricycles, cars and wires in TODAY shots; kalesas, carts, banderitas in 1898.

### 4. Time-shift effects
- TODAY -> 1898: colour drains to sepia, film grain + scratches fade in, modern props fade out and period props fade in.
- Ink wipe for "documents" beats; flash for big reveals.

Mobile cost: everything is a few small meshes or particles, loaded only while a reel plays. Checked on the phone after.

## Barasoain v2 "Born by One Vote" in the shot method
| # | Time | Camera (type + move) | Action on screen | Environment / transition | Caption |
|---|---|---|---|---|---|
| 1 | 3.0 | Low tracking shot along the street, then crane up to the facade | Tricycles pass, people walk by | TODAY, birds lift off the roof | "You've seen this church. It's on the 200-peso bill." |
| 2 | 2.5 | Push in to the door, slight Dutch tilt straightening | Modern props fade, kalesa rolls in | TimeShift transition, banderitas appear | "But what happened inside?" |
| 3 | 4.0 | Side tracking that follows a delegate walking in | Delegates arrive, greet, enter | Crowd extras, flag waving, kalesa passing | SEPT 15, 1898 - "Filipino delegates met here to write the country's constitution." |
| 4 | 3.5 | Over-the-shoulder from Aguinaldo to Mabini, slow push | Mabini turns and gestures (point) | Dust in light beams | "Plot twist: Aguinaldo's own adviser, Apolinario Mabini, said Congress had no right to write one." |
| 5 | 4.5 | Overhead crane down into the hall, Dutch tilt | Delegates split in two groups, half raise hands | Whip transition, tense red grade | LATE 1898 - "Should church and state be separate? The vote... was a tie." |
| 6 | 3.0 | Close-up, slow motion, one hand rising | One delegate raises his hand last | Flash on the hand | "They voted again. Separation won by ONE vote." |
| 7 | 3.0 | Curved arc from the church to the convent | Students carrying books walk in | Ink wipe, warm grade | OCT 19, 1898 - "And the convent next door? It became a Filipino-run university." |
| 8 | 4.0 | Low angle, slow orbit | Aguinaldo raises his right hand (oath), crowd cheers | Flags wave, banderitas, gold grade | JAN 23, 1899 - "Here, Aguinaldo took his oath. The First Philippine Republic was born." |
| 9 | 2.4 | Pullback + crane up over the plaza | Crowd fades to today's street | TimeShift back to TODAY | "Not Asia's first republic, but its first constitutional one. Still standing in Malolos." |

Actors: Aguinaldo (SK_Presidential_M), Mabini (seated figure, see question 3), Calderon + 6-8 delegates (Barong /
DelPilar), guards (Katipunero), crowd (Farmer, Street). All labeled stand-ins in the reconstruction notice.

## Build order
1. Player v2: per-shot cast, skins, actions, camera curves/roll/follow, transitions.
2. Ambient pack: banderitas, flag, birds, dust, crowd, kalesa pass, todayOnly/periodOnly props.
3. Barasoain v2 assets + story; preview sheet like the Bautista one.
4. Retrofit Bautista ("Rizal Was Here") with the same tools (kalesa arriving at night, candle flicker, per-shot cast).
5. Phone check (frame rate, phone layout).

## Status 2 Nov 2026 (Claude): Phase 1 built and checked in Play mode
- Code: `Scripts/HeritageReels/HeritageReelPlayerV2.cs` (new partial), small hooks in `HeritageReelPlayer.cs`, new optional fields in
  `HeritageReelDefinition.cs` (Shot: curved/camMid, rollFrom/rollTo, follow, transition; Actor: modelResource, shots, seated,
  idleClip/walkClip, actions[]; Prop: shots; reel: ambient[], filmGrain). Old reels unchanged (all new fields default off).
- Cast: menu Tools > Malolos Rush > Heritage Reels > Make Reel Cast Copies -> `ReelModels/_cast/` (Presidential, Barong, Street,
  Farmer, Katipunero). DelPilar, Officer1899, HeneralLuna have no visualPrefab, so not copied.
- Test reel: Bautista "Rizal Was Here" v2 (menu Apply Bautista v2 Story). Frames: `Logs/ReelCapture/bautista_sheet.png`.
- Check tool: `HeritageReelCapture.Run(reel, times, prefix)` in Play mode (editor only) saves frames to Logs/ReelCapture/.
- Without Mixamo clips the people are posed by code (walk legs, bow, point, talk, raise hand, cheer, seated). Drop clips in
  `Art/Reels/Mixamo/`, set them Humanoid, then fill Actor idleClip/walkClip (Resources path) to use them.
- Known: Rizal uses the Presidential skin (blue/gold uniform) - wrong look for Rizal (dark Western suit). Needs a suit skin.
- Known: capture frames show a thin grey line at the left - it's the capture UI camera seeing the game scene, not in the real reel.
- 2 Nov later: DON's Mixamo clips imported as Humanoid, in place, looping: `Art/Reels/Resources/ReelClips/` (Idle, Walk_A, Walk_B,
  WalkStart, Talk_A-D, Clap, Cheer). Every cast person now uses Idle + Walk_A by default; Talk (varied per person), Clap and
  Cheer actions play their clip; Bow / Point / RaiseHand / Sit are still posed by code on top. Action field `clip` overrides.
- Bautista shot 5 re-routed (kalesa arrives from the right, camera from the left) - applied and re-captured OK (Logs/ReelCapture/bautista_s5_sheet.png). Small: Rizal is already standing by the road before the kalesa stops.
