# Reel draft: "Ensaymada de Malolos" (3 Nov 2026), waiting for DON's go

**Style:** a TikTok cooking reel inside the reel engine. Overhead "recipe cam", macro shots, and toppings dropping in slow motion. **Trivia chips** pop in beside the action while it cooks.
**Length:** about 28 s. **Malolos anchor:** Malolos bakeries still sell the salted-egg ensaymada today.
**Set:** a reel-only bakery kitchen counter with a fictional bakery name ("Panaderia Kalayaan"). No Eurobake logo.

## Beats

| # | s | Camera (new for this reel) | Action | Caption / trivia chip | Cite |
|---|---|---|---|---|---|
| 1 | 3 | Overhead flat-lay, slow spin | Ingredients appear one by one: flour, eggs, butter, sugar, cheese, salted eggs | "Malolos has its own ensaymada." | WikiMalolos, *Ensaymada de Malolos* |
| 2 | 4 | Macro push-in on dough | Dough kneads and puffs (scale pulse) | CHIP: "It began as Mallorca's ensaïmada. *Saïm* means lard in Catalan." | Wikipedia, *Ensaïmada* (Mallorca PGI) |
| 3 | 4 | Low side angle at counter level | Rolling pin flattens; butter spreads; log rolls up | CHIP: "Spain brought it here. Filipinos swapped lard for butter." | SBS Food (2023) |
| 4 | 4 | Top-down spiral follow | The log **coils into a spiral**, drawn live | "Then it gets coiled like a snail." | recipe: FEATR (TikTok, 2025), credited |
| 5 | 3 | Oven-door POV, glow, time-lapse | The bun rises and turns golden | CHIP: "Bake around 170 °C, 25–30 min." | FEATR recipe, credited |
| 6 | 5 | **Slow motion**, macro tilt-down | Butter brush, then a **cheese snowfall**, a sugar shower, and **salted duck egg slices** dropping on | **WEH:** "The Malolos twist: salted duck egg on a sweet bun." | WikiMalolos; Pinas Muna blog (2014), credited |
| 7 | 5 | 360° turntable, pull back to a street-side bakery shelf | Finished ensaymada on a plate | CHIP (bonus history): "The Malolos Congress banquet menu of 29 Sept 1898 was printed in French, folded like the Philippine flag." | Ambeth Ocampo, *Menus as historical sources*, Inquirer, 24 Jan 2024 |

**Cut on purpose:**
- "Pre-WWII Malolos invention": only one blog says it.
- "Original recipe lost forever": one blog, no source.
- Any claim that ensaymada was served at the 1898 Congress: there's no proof.

The TikToks are references only. They're credited in `sourceNotes` and never shipped.

## What the engine needs (new)

1. **TriviaChip**: a side card that slides in during a shot and stays 2–3 s. It has its own small SOURCE line. This is a new shot field `chip` + `chipCite`.
2. **Recipe props, reel-only (Blender):** counter, bowl, dough ball, rolling pin, dough log, spiral bun (raw / baked / topped states), oven front, salted egg slice, plate.
3. **Procedural actions:**
   - Coil: the spiral grows along a curve.
   - Rise: a scale pulse plus a colour lerp from raw to golden.
   - Sprinkle: particles for cheese shreds and sugar.
   - Drop: egg slices falling with a little bounce.
4. **Slow-mo shot flag** (time scale for that shot's actions).
5. **Step counter** ("STEP 3/6") in the corner, TikTok-style.
6. Optional: a pair of baker's hands, or a baro't saya baker shown from the waist down. Recommended: hands only, faster and cleaner.

Estimate: engine pieces about 1 session; props plus reel plus capture check about 1 session.

## Sources
- https://wikimalolos.com/wikimalolos/index.php/Ensaymada_de_Malolos
- https://en.wikipedia.org/wiki/Ensa%C3%AFmada
- https://www.sbs.com.au/food/article/fall-in-love-with-this-sweet-soft-spiral-shaped-filipino-pastry/3p77alw6i
- https://www.pinasmuna.com/2014/05/eurobake-ensaymada-of-malolos-bulacan.html
- https://opinion.inquirer.net/170249/menus-as-historical-sources
- References only: TikTok @euniceloisss 7541044989950807304, @featrmedia 7553227442974919944, @bagongpagasabakery 7470487579024952592
