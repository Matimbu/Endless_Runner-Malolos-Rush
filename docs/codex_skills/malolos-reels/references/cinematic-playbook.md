# Cinematic playbook: how the Malolos reels are directed

Everything here is already built and approved by DON (2-4 Nov 2026). Learn the pattern, then invent new combinations. Don't copy a reel.

## 1. Story structure (every landmark reel, ≤ 30 s, 8-9 shots of 2.5-4 s)
1. **Hook today** (shot 1, present day, `historic=false`): a familiar sight plus a question. Examples: "You've seen this church. It's on the 200-peso bill." / "Would you believe a President lived here?" / "In 1965 it was torn down. So why is it still here?"
2. **Time jump** (TimeShift or Flash into `historic=true`, with a date card like "SEPT 15, 1898"): set up the event.
3. **Build** (1-2 shots): people moving, a procession, a petition, delegates arriving.
4. **Plot twist** (the WEH beat, with a cool tint, a Whip cut and a Dutch tilt): the sourced surprise. Examples: Mabini opposed the Congress writing a constitution; the church-state vote was a tie; the priest blocked the women's school; retreating Filipino forces burned the palace.
5. **Climax** (a Flash cut and a warm gold tint): the resolution. Examples: "Separation won by ONE vote."; "They didn't give up."; the tree survived.
6. **Consequence** (InkWipe for documents and printing; Dissolve for time passing).
7. **Back to today** (TimeShift out): the **Malolos anchor**, a place you can visit. End line: "Still standing in Malolos." / "Go see it."
8. **Myth vs Fact** follows automatically (`followUpReelIds`): "People say..." → **MYTH?** stamp (Glitch cut) → evidence → **FACT** stamp → today.

Captions: one idea each, under ~110 characters, plain English, present tense for drama. Put the twist word up front ("Plot twist:", "But", "That same year"). Every factual caption gets `cite`.

## 2. Drama toolkit
- **Tint as mood** (`shot.tint`, RGBA, low alpha): warm amber `(.62,.42,.16,.22)` for the past; a cold blue-grey `(.35,.4,.5,.22)` for conflict and rejection; dark red `(.6,.08,.06,.3)` for a crisis vote; gold `(.95-1,.75-.82,.3-.35,.2-.25)` for victory; night `(.1,.12,.25,.45)` for the fire; a 1960s faded green-grey for Casa Real 1965.
- **Dutch tilt** (`rollFrom/rollTo` about ±7-12°) only on tension shots.
- **Film grain** (`filmGrain=true`) shows in historic shots and on TimeShift bursts.
- **Stamps** (`stamp = Myth/Fact`) slam in 0.25 s after the cut.
- **Rewind** (`rewindOf`): the people of an earlier shot play backwards. Used in myths ("did that really happen?").
- **Date cards** only when the era changes; a blank card keeps the pace.
- **Letterbox + vignette** (`cinematic=true`) on every v2 reel.
- **Stand-in notice**: "STAND-IN FIGURES - HISTORICAL RECONSTRUCTION" shows in historic shots. It covers costumes, stand-ins and stage dressing, but never invented facts.

## 3. Camera moves already used (don't repeat a reel's opener or ending)
| Reel | Opener | Signature moves | Ending |
|---|---|---|---|
| Bautista "Rizal Was Here" | crane up from street to facade | time-shift settle; whip to a ground-floor detail; night **follow** of Rizal from the kalesa to the door; orbit of the meeting; hard red cut with a Dutch tilt; InkWipe + low curved track past the clerks | from the marker, swing up and around |
| Barasoain "Born by One Vote" | **bird's-eye drop** from high over the plaza | side-tracking with a delegate; over Aguinaldo's shoulder to Mabini; crane down from the choir loft inside the hall (Dutch tilt); low reverse from the dais as the last hand rises; arc church→convent; low trailing procession | low slide along the facade |
| Cathedral "The President Lived in a Church" | **canopy pull-out** from inside the Kalayaan tree's leaves | trail Aguinaldo across the plaza; low orbit round the siar tree; whip into the burning palace (night, Dutch); crane up over the smoke; close on the scorched trunk; orbit the rebuilt church | **door POV** from inside the cathedral looking out at the tree |
| Casa Real "Torn Down, Then Saved" | **side-scroll** along the fence | printing press over the printer's shoulder; InkWipe for La Independencia; 1965 rubble + gas station; Flash to 1980 rebuild | straight up into a **god's-eye** view |
| Women "Twenty Women Said Yes" | **sky tilt-down** onto the house | dolly to the porch petition; fixed cam as the women walk toward it; stopped at the gate (Whip, roll); hero orbit at the fountain (Flash); ink wipe to night as Rizal's letter is read | rise straight up over the fountain to a **bird's-eye** |
| Ensaymada (cooking, v3) | wide on the in-game **bakeshop stall**, then a lens push onto the tray | overhead flat-lay spin; macro push on the dough; counter-level low side; **top-down roll** that turns with the spiral; pugon-mouth time-lapse; **slow-mo macro tilt-down** for the toppings | curved swing round the plate, then pull back to the shelf and sign |
| Myths | reuse **none** of their landmark's shots | worm's-eye, telephoto, map view, dolly zoom, snap zoom, floor level, reverse angle | the today shot of a different spot from the landmark ending |

Unused and available: rack-focus feel (fov change on a static cam), match cut (same framing across eras), crash zoom, through-the-window, silhouette against the sky, a top-down "map" with a moving marker, a handheld chase (sway 0.05+), a 360° orbit with a time-lapse sky.

Camera math tips:
- Stage space has the front facing +Z.
- `camFrom/camTo` and `lookFrom/lookTo` are stage-space points; `curved` uses `camMid` as a bezier control; `follow = "LABEL"` adds an actor's travel to the camera.
- `orbitDegrees` swings around the look point. Watch it: an orbit at the end of a pull-back swung into the pugon, so curve instead.
- Never point straight down (LookRotation breaks): offset z by ~0.01-0.08.
- Macro food needs `nearClip = .02` and small `sway` (.004); people shots use sway .03.

## 4. Transitions (`shot.transition`)
- **Hard**: same era, quick beat.
- **Whip**: energy, a change of subject, the twist.
- **Flash**: victory, or a sudden reveal.
- **Dissolve**: time passing gently, or a process step.
- **TimeShift**: in or out of the past (with a grain burst).
- **InkWipe**: documents, letters, printing.
- **Glitch**: myths only (MYTH? reveal).

## 5. People and animation
- Actors: `label`, `modelResource` (a `ReelModels/_cast/...` copy of a runner skin or reel cast), `shots` ("3-6,8"), `pos`, `yaw`, `seated`, `actions`.
- Actions by shot and time: Walk (to target), Turn, RaiseHand, Point, Cheer, Bow, Talk, Clap, Sit. Talk, Cheer and Clap use Mixamo clips in `Art/Reels/Resources/ReelClips/`; the others are posed by code.
- Walking: clip time is driven by the **distance walked** (stride sync, always loops). Women in baro't saya automatically use `ReelClips/Jog` (DON's in-place Mixamo jogging). Men use `Walk_A`.
- Crowds: `Ambient Crowd` with `resource = "a,b,c"` cast paths; they stroll back and forth.
- Blocking rules learned from DON's reviews:
  - Faces toward camera, never only backs.
  - Never put the camera inside bushes, fences or a printer's head.
  - Keep cast inside its shot range.
  - Use a static prop for a seated or posed figure that has no rig (Mabini's wheelchair model).
- Ambient life: Banderitas, the Flag (1898), Birds, Dust, Crowd, PassingProp (the black kalesa), Candle, Fire. Cooking kinds are PopIn, Knead, RollOut, Coil, Sprinkle and Drop (see engine.md).

## 6. Cooking / trivia reels (new format, Ensaymada)
- TikTok rhythm: about 3.5 s per step, a **STEP n/6** counter, and a **DID YOU KNOW?** chip (`chip`, `chipCite`, `chipAt`) beside the action.
- Order:
  1. Open on something familiar from the game (the bakeshop stall obstacle).
  2. Flat-lay of the ingredients.
  3. The process steps.
  4. A slow-mo hero moment.
  5. A reveal of where to buy it in Malolos.
- Food facts need sources too. Recipe steps credit the recipe source.
- Cut unsourced lore. For example, "invented in Malolos before WWII" and "original recipe lost" were cut because only one blog said them.

## 7. DON's review style
He sends screenshots with red marks and reference photos (the Aguinaldo black carriage, the Socony station). Change only what is marked. "Meh" means replace it. He loves "WEH" facts, moving cameras and concrete proof. If he's unsure, build both options with a switch and let him choose.
