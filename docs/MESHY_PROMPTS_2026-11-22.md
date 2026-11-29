# Meshy AI prompts — civilians and fiesta structures (22 Nov 2026)

DON asked: "give me civilian models so I can make them in Meshy AI, and other structures you want, what's left to do in 3D modeling".
Copy each prompt into Meshy **Text to 3D**. Use the same settings for every model so they match the game's look.

## Settings for every model
- **Art style:** Cartoon / stylized (not realistic). Same chunky, soft look as the runner skins.
- **Polycount:** people 8k–15k triangles; props 1k–5k. Phones must run 10+ of them at once.
- **Texture:** 1024 (people), 512 (small props). PBR off or low roughness detail; flat, bright colours read best on a phone.
- **People:** symmetrical **A-pose**, arms 45° down, feet apart, facing front, no base or stand. Then use Meshy **Auto-Rig** (humanoid), so Unity can play the Cheer/Run clips (the same way the Patintero guards and the cheering crowd use the other skins).
- **Scale in Unity:** 1 unit = 1 metre. Kids are 1.2–1.4 m tall, teens 1.6 m, adults 1.6–1.75 m.
- Rule from DON: fictional brand names only on shirts or carts, and busy but never slum-like.

---

## A. Civilians (crowd, sidewalks, Patintero guards, cheering fans)

1. **Kid guard, boy (Patintero):** "Stylized cartoon Filipino boy, about 10 years old, short black hair, bright red t-shirt, navy shorts, white rubber slippers, big friendly eyes, arms open wide like playing tag, A-pose, full body, game character, clean simple colors"
2. **Kid guard, girl (Patintero):** "Stylized cartoon Filipino girl, about 9 years old, black hair in two pigtails with yellow ties, sky-blue t-shirt with a small star print, denim shorts, pink slippers, cheerful smile, A-pose, full body, game character"
3. **Fiesta vendor, taho man:** "Stylized cartoon Filipino taho vendor, adult man, white sando shirt, khaki shorts, towel on the shoulder, bamboo pole carrying two aluminum buckets on the shoulder, friendly face, A-pose, game character"
4. **Lola with a fan:** "Stylized cartoon Filipino grandmother, gray hair in a bun, floral duster dress, holding a woven buri hand fan, kind smile, slippers, A-pose, game character"
5. **Tricycle driver:** "Stylized cartoon Filipino tricycle driver, adult man, cap, faded blue polo shirt, jeans, towel around the neck, sandals, relaxed pose, A-pose, game character"
6. **Student in uniform:** "Stylized cartoon Filipino high school student, white polo uniform with a navy necktie, black pants, backpack, black shoes, A-pose, game character"
7. **Market lady (tindera):** "Stylized cartoon Filipino market vendor woman, apron with pockets, colorful blouse, hair tied back, coin purse, A-pose, game character"
8. **Fiesta band drummer:** "Stylized cartoon Filipino marching band teen, white uniform with red and gold trim, small snare drum on a strap, plumed cap, A-pose, game character"
9. **Singkaban dancer (extra):** "Stylized cartoon Filipino festival dancer, bright patadyong wrap skirt in red and yellow, white blouse, flower headband, A-pose, game character"
10. **Barangay tanod:** "Stylized cartoon Filipino barangay tanod, adult man, maroon vest that says TANOD, white shirt, cap, whistle, flashlight on the belt, A-pose, game character"

---

## B. Fiesta structures for the mini-games (they are simple shapes now; a Meshy version would look far better)

11. **Palosebo pole:** "Tall greased bamboo pole for a Filipino fiesta palosebo game, shiny dark brown, about 9 meters, a red cloth prize bag tied at the top with gold ribbon, small paper flags at the top, stylized cartoon game prop, single object"
12. **Palayok (clay pot):** "Filipino clay pot palayok for a basag-palayok fiesta game, round terracotta pot with a short neck, painted colorful stripes, tied with a rope at the neck, stylized cartoon game prop"
13. **Palayok shards:** "Set of broken terracotta clay pot shards, 6 pieces, stylized cartoon game prop" (for the smash effect)
14. **Pabitin frame:** "Filipino pabitin fiesta game, square bamboo lattice frame hanging from ropes, small wrapped gifts, candies and toys tied under it with strings, colorful, stylized cartoon game prop, top view readable"
15. **Wrapped gift and candy set:** "Set of small fiesta prizes, wrapped gift boxes with ribbons in red, blue, yellow and pink, twisted candies, small toy airplane, stylized cartoon game props"
16. **Banderitas string:** "String of triangular Filipino banderitas fiesta flags in rainbow colors on a white rope, 6 meters long, slight sag, stylized cartoon" (for arches over the road)
17. **Fiesta bamboo arch:** "Filipino fiesta welcome arch made of bamboo, decorated with palm leaves, paper flowers and banderitas, blank wooden sign board in the middle, stylized cartoon game prop, 8 meters wide"
18. **Patintero chalk court set:** "Painted white lines and small orange traffic cones for a street game of patintero, flat decal style" (optional; the lines work fine already)

## C. Bamboo bridge (shortcut) — to replace the simple shapes
19. **Bamboo walkway piece:** "Filipino bamboo footbridge section, lashed bamboo poles side by side, bamboo railings tied with rope, small colorful flags on the rail, 6 meters long, stylized cartoon game prop"
20. **Bamboo ramp:** "Bamboo ramp going up to a footbridge, lashed bamboo poles, stylized cartoon game prop, 9 meters long, 2.2 meters high"
21. **Gap warning sign:** "Wooden warning sign on a bamboo post, red and white stripes, big empty board, stylized cartoon game prop" (text TALON! is added in Unity)

## D. Street life that is still missing
22. **Sari-sari store front:** "Small Filipino sari-sari store front, wooden counter window with metal grill, hanging snack packs, fictional brand posters, painted wall, stylized cartoon game building, clean and lively"
23. **Fish ball cart:** "Filipino street food fish ball cart with a small umbrella, frying pan, sauce jars, wooden wheels, stylized cartoon game prop"
24. **Fiesta food stall:** "Filipino fiesta food stall with a striped tarpaulin roof, skewers of barbecue on a grill, banana cue, stylized cartoon game prop"
25. **Jeepney stop shed:** "Small covered waiting shed for a Filipino jeepney stop, painted bench, roof with fictional ad poster, stylized cartoon game prop"

## After Meshy
- Download **FBX**. Rigged people go to `_Imports/Meshy_<date>/`. Tell Claude Code; the `malolos-skin` skill (people) or `malolos-gameplay` skill (props) has the import steps.
- People: set the rig to Humanoid in Unity. Check the height and that Cheer and Run play.
- Props: check the size against the runner (1.8 m) and keep colliders simple (a box).

## E. New palaro (23 Nov: Luksong Baka + Sipa)
26. **Crouching kid (baka):** "Stylized cartoon Filipino kid bending forward with a flat back and hands on knees, like the luksong baka game, red t-shirt, blue shorts, slippers, full body, game character" (rig it, or keep it as a static prop)
27. **Sipa:** "Filipino sipa toy, small brass washer with colorful plastic streamers tied on top, stylized cartoon game prop"
28. **Lata (Tumbang Preso):** "Dented tin can for the Filipino street game tumbang preso, silver with a faded red label, stylized cartoon game prop"
29. **Tsinelas:** "Pair of blue rubber flip-flops (Filipino tsinelas) with red straps, stylized cartoon game prop"

## F. Mini-game expansion (29 Nov): pastries and parade people
After making these, send the FBX zips; Claude Code swaps them in for the simple shapes now used in the Market Order event and the Festival Parade.
30. **Ensaymada:** "Filipino ensaymada pastry, soft round swirled brioche bun, golden brown, topped with white butter-sugar and grated yellow cheese, on a small white paper liner, stylized cartoon food prop, single object, appetizing"
31. **Inipit:** "Filipino inipit pastry from Malolos Bulacan, two square layers of soft yellow chiffon cake with a creamy custard filling in the middle, cut neatly, wrapped halfway in clear plastic, stylized cartoon food prop, single object"
32. **Parade dancer (girl):** "Stylized cartoon Filipino festival street dancer girl, colorful fiesta costume with a flower headdress, flowing skirt in red yellow and blue, holding a small fan, smiling, full body, game character, kid-friendly" (rig it; Claude Code uses a dance or idle clip)
33. **Parade dancer (boy):** "Stylized cartoon Filipino festival street dancer boy, barong-inspired colorful festival shirt, red pants, bandana, holding a small drum stick, smiling, full body, game character, kid-friendly" (rig it)
34. **Parade float:** "Small Filipino fiesta parade float on wheels, decorated with paper flowers, banderitas and a bamboo flower arch, bright pink yellow and blue, flat top platform for dancers, stylized cartoon game prop, 4 meters long"
35. **Waving spectator (any age):** "Stylized cartoon Filipino townsperson waving one hand, casual t-shirt and shorts, slippers, smiling, full body, game character" (rig it; several colour versions are fine)
Tips: one object per generation, cartoon style, keep "stylized cartoon" in every prompt so it matches the game.

## G. Luksong Baka kid (29 Nov 2026, DON: "the luksong baka people I should create in Meshy")
Pose reference (front / back / left / right): `docs/images/luksong_baka_kid_turnaround_2026-11-29.png` (single views: `docs/images/luksong_baka_kid_front|back|left|right.png`). For image-to-3D, the LEFT view shows the pose best.

36. **Luksong Baka kid (the "baka"), in the game's Rounded Style 03:** "Stylized 3D cartoon Filipino kid about 9 years old in the luksong baka pose: bending forward at the waist with the back flat and level like a little table, both hands resting on the knees, knees slightly bent, head tucked down looking at the ground. Chunky toy-like proportions, big round head, short black hair, rounded smooth shapes with soft bevels, no sharp edges, no realistic detail. Plain light grey t-shirt, navy blue shorts, white sneakers, warm tan skin. Matte painted colors, warm and bright, soft clay-like shading, clean simple surfaces, mobile game asset, low poly, full body, neutral background"
    - Negative prompt (if Meshy asks): "realistic, photorealistic, noisy texture, wrinkles, sharp polygons, blocky, voxel, logos, text, extra limbs, standing upright"
- Shirt in ONE plain color (white or light grey) so the game can recolor it per row. No logos, no text.
- Keep it under about 5k triangles if Meshy lets you pick; I will decimate and bake if needed.
- When it is ready, drop the .glb/.fbx in the project and say so: I put it in place of `EP_KidCrouch` (rows scale it so the top of the back is at 0.6 / 0.82 / 1.02 / 1.22 m).
