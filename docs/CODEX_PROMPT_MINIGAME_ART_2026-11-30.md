# Codex prompt: mini-game art (30 Nov 2026)

DON: "don't use the Sipa characters on other mini-games". The Sipa outfit pictures stay Sipa-only. Palosebo, Basag-Palayok and Tumbang Preso need their own art. Copy everything below the line into Codex.

---

Make NEW illustrated 2D art for three Malolos Rush mini-game screens. Do not reuse, trace or recolour the pictures in `Assets/MalolosRush/UI/Resources/SipaArt/`. Use them only as a style reference, together with `SipaArt/Riverside.png`.

**Style (match SipaArt / Riverside):** bold clean dark outlines, flat cel shading with one shadow tone, bright warm fiesta colours, friendly cartoon proportions. Filipino kids aged 8-12 in everyday barrio clothes (shorts, sando or t-shirt, tsinelas), different from the runner outfits. Kid-friendly, joyful, never poor or slum-like. No text, logos, brands or watermarks in any picture.

**Format:** PNG with a transparent background (backdrops excepted), sRGB, the character's feet at the bottom edge with about 4% empty margin. Save everything in `Assets/MalolosRush/UI/Resources/PistaArt/` with the exact file names below. Add only the PNGs. Do not change any C# or scenes. Claude Code wires them in afterwards.

### Palosebo (tap fast to climb a greased bamboo pole)
- `Palosebo_ClimbA.png` and `Palosebo_ClimbB.png` (about 600 x 900): a kid climbing a vertical pole seen from the front-side. Arms hug the pole above the head, legs wrapped around it, determined face. In A the right arm reaches up; in B the left arm does. Leave a vertical gap through the middle of the body where the pole goes (the pole is drawn by the game).
- `Palosebo_Slip.png` (same size): the same kid sliding down, surprised face, legs loose.
- `Palosebo_Prize.png` (512 x 512): a red cloth prize sack tied with gold cord at a gathered top, a few coins peeking out, small sparkles.
- `Palosebo_Backdrop.png` (1080 x 1920, no transparency): a town plaza fiesta at golden hour with banderitas, a church bell tower and bahay na bato in the distance. Keep the middle vertical third calm and empty for the pole, and the bottom 15% simple grass for the crowd.

### Basag-Palayok (tap when the swinging pot is over the ring)
- `Palayok_HitterReady.png` and `Palayok_HitterSwing.png` (about 700 x 900): a kid with a red cloth blindfold over the eyes (knot tails behind the head), holding a long bamboo stick with both hands. Ready = stick raised high behind the head; Swing = stick brought down in front, a little motion blur on the stick.
- `Palayok_Pot.png` (512 x 512): a round clay palayok with a painted band, colourful paper fringe at the neck and a rope tied at the top.
- `Palayok_PotBreak.png` (768 x 768): the same pot bursting into shards, with wrapped candies, coins and confetti flying out.
- `Palayok_Backdrop.png` (1080 x 1920): a barrio fiesta yard with a bamboo frame across the top (the pot hangs from it), nipa houses and coconut trees, bright sky. Bottom 15% simple grass.

### Tumbang Preso (tap when the arrow points at the can)
- `Preso_ThrowerReady.png` and `Preso_ThrowerThrow.png` (about 700 x 900): a kid seen from behind and to the side, holding a tsinelas ready to throw (Ready), then in the follow-through with the arm forward and the hand empty (Throw).
- `Preso_Taya.png` (about 600 x 800): the "taya" guard kid crouched next to the can, hands on knees, alert and ready to grab it, facing left.
- `Preso_TayaRun.png` (same size): the taya running left to fetch the can, arms pumping.
- `Preso_Lata.png` (384 x 512): a slightly dented tin can with a red label and a star, standing upright.
- `Preso_Tsinelas.png` (384 x 512): one blue rubber tsinelas with a red strap, seen from above at an angle.
- `Preso_Backdrop.png` (1080 x 1920): a quiet barrio street in the afternoon with a sari-sari store, fences with bougainvillea and a basketball ring on a post. Keep a clear dirt patch in the middle for the chalk circle. Bottom 15% simple grass.

### Shared crowd for the three screens
- `Crowd_Strip.png` (2048 x 560, transparent): one row of 9-10 cheering kids and parents seen from the waist up, waving, clapping, a few holding banderitas or a fan. Mixed fiesta clothes (none in the runner outfits), varied hair and skin tones. It must tile left-to-right without a visible seam.

When finished, list every file you created with its pixel size.
