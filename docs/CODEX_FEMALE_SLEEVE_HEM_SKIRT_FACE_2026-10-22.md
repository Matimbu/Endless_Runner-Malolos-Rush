# Female character: sleeves, hem, pencil skirt and new face (22 October 2026)

Read `docs/NEXT_SESSION.md` and `CLAUDE.md` first. DON's red marks are the spec. Change only what is listed here.

**Reference images** (in `docs/refs/female_fix_2026-10-22/`):
- `marks_side_sleeve.png`: the Singkaban dress from the side. Red box = upper arm and puff sleeve.
- `marks_back_sleeves_hem.png`: the dress from behind. Red marks = both sleeves, and the shoes at the skirt hem.
- `reference_sheet_face_pencilskirt.webp`: the target look for the face, eyes, head shape, hair and the uniform's pencil skirt.

**Before you start:** finish or write up your current `Singkaban_SeamFix_v05` work first. If it already fixes part of task 1, say so and build on it. Never redo it from v04.

## 1. Dress sleeves: arm shows at the sleeve opening (Singkaban)
In every pose, including the profile screen's idle, the upper arm shows at the puff sleeve opening, and you can see a gap between arm and sleeve. The material already renders both sides (`_Cull 0`), so this is geometry, not a material setting.

**Do:**
- Make the puff sleeve slightly wider and longer so it covers the top of the upper arm.
- Close or tuck the inner sleeve opening so you can't see into it from behind or from the side.
- Copy the arm's skin weights onto the sleeve (Data Transfer from the body), so the sleeve moves with `LeftArm`/`RightArm` and doesn't separate from the arm.
- Hide or delete the body's upper-arm faces that sit fully inside the sleeve, so they can't poke through.

**Done when:** no arm skin or gap is visible at the sleeves in idle (profile screen), run, jump, slide and caught, from both the side and the back view.

## 2. Dress hem: shoes poking through (Singkaban)
The shoes poke through the long skirt at the back, and the lace hem edge looks jagged and broken.

**Do:**
- Flare the lower skirt slightly outward and back so the feet and heels stay inside it in idle and run.
- Clean up the hem: a smooth, closed edge with the lace and gold trim on the texture, not jagged geometry.
- Weight the lower skirt mostly to the hips/upper legs (blended), so it doesn't follow the feet.

**Done when:** no shoe pokes through the skirt in idle, run, jump, slide and caught, and the hem reads clean in the profile screen from the back.

## 3. Uniform skirt: change to a pencil skirt (Student Female)
DON confirmed that the uniform should have the **fitted navy pencil skirt** from the reference sheet: knee length, straight, with a small slit at the back, replacing the current A-line `SkirtFix_v05`.

**Do:**
- Build a fitted pencil-skirt mesh with the slit at the centre back for leg movement.
- Weight it to the hips and both upper legs, and check run and slide stride carefully. A tight skirt clips easily on the inner thighs.
- Keep the blouse, vest, tie and lanyard unchanged.

**Done when:** the skirt matches the reference silhouette, with no leg poke-through in run, jump, slide, caught and the bike pose.

## 4. New face, eyes and head shape (both outfits)
Match the reference sheet:
- softer V-shaped jaw and chin, a more mature and feminine face
- almond eyes with winged eyeliner, natural brows
- fuller lips, small gold hoop earrings
- long dark wavy hair as shown

**Tone:** she's a student character, so keep it tasteful, at the reference sheet's level. Nothing sexualised.

**Do:**
- Regenerate or rework **only the head** (face shape and face texture). Keep the body, rig, skeleton, bone names and body UVs.
- Use **the same head on both** the uniform skin and the Singkaban dress, so she's the same person in both.
- Keep the neck seam clean (no gap or colour step), and keep the Singkaban headwear fitting.
- Update both portraits (`Portrait_Default_F.png`, `Portrait_Singkaban_F_Test.png`) after the face is approved.

**Done when:** front, 3/4 and side renders of the head next to the reference are approved by DON, before anything replaces the in-game skins.

## Rules
- Make new versioned folders (for example `Singkaban_v06`, `SkirtFix_v06`, `Head_v01`). Don't overwrite the existing versions, and keep the Blender backups.
- Point the skin assets at the new prefabs only after DON approves the screenshots.
- Use real Play Mode screenshots at final size (profile screen, plus a gameplay camera from behind), for each task, before and after.
- Don't touch other skins, the boy, the scenes beyond the skin reference swap, or anything outside these tasks.
- No commits. Write a short handoff doc when you finish: what changed, what you checked, what's still open.
