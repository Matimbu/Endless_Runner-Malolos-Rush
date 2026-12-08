# Female student: Serena head swap and fixes. Handoff to Codex (23 October 2026)

Read `docs/NEXT_SESSION.md` and `CLAUDE.md` first. DON's red marks are the spec. No commits unless DON asks.
Claude did the work below. Pick up from **"Where it stopped"**.

## What was done

### 1. Singkaban dress fixes (`Outfits/Female/Singkaban_v06/`), approved by DON
- Rebuild script: `C:\Users\DON\Blender Projects\ChatGPT\Female_Fix_v06_claude_version\Source\fix_singkaban_v06.py`. It starts from your `SeamFix_v05` blend.
- **Sleeves:** filled the hole in the arm mesh as a round tube up into the sleeve, removed the armpit filler pieces, and made the gold cuff a snug ring centred on the arm, including the back.
- **Feet:** replaced the hollow shoe shells with the uniform's real lower legs and shoes. Colours were copied from the good foot, mirrored.
- `Skin_Singkaban_F_Test.asset` points at `Singkaban_v06/Player_Singkaban_F_v06.prefab`.

### 2. Uniform pencil skirt (`Outfits/Female/PencilSkirt_v06/`), approved in Play Mode by DON
- A variant of `SkirtFix_v05` with the stiff A-line shell (`School_Uniform_Skirt_v05`) switched off. This shows the body's own fitted pencil skirt. `SkirtRunPoseLimiter` is kept.

### 3. Painted face attempt (`Face_v06/`): superseded by step 4, don't build on it

### 4. Serena head swap (current work), in `Outfits/Female/SerenaHead_v07/`
DON chose the Meshy "Serena" head (face, hair, gold hoops) for both outfits, and it should be reused for future female skins.
- Blender work folder: `C:\Users\DON\Blender Projects\ChatGPT\Female_Head_Serena_v01\`. Run the scripts in `Source\` in this order:
  1. `serena_front.py`: imports the Meshy FBX from `Original\` and takes the front-view measurements.
  2. `serena_slim.py`: keeps the head and all the hair, then slims it down to about 11k triangles for the face and 12k for the hair. Meshy's UVs and texture are kept.
  3. `serena_fit.py`: scales her by 0.2229 so her eyes and chin line up with ours, and fits her onto Codex's `SK_Default_F_BackHair_v04e.blend` rig. It skins her (Head, plus Neck for the neck and Spine2 for the lower hair) and deletes the body's old head, keeping the lower neck below z 0.759. It also repaints her dark lower neck strip as skin.
  4. `build_v07.py`: exports the shared head, `SK_Head_Serena_v01.fbx`, and the headless uniform and dress bodies. It recolours body skin to Serena's tone (only on limb, hand and neck faces), keeps the uniform's longer sleeves, and refits the dress flower crown onto her hair. The output goes to `Export\`, and that folder gets copied into `SerenaHead_v07/`.
- In Unity, `SerenaHead_v07/` has `Player_Default_F_Serena_v07.prefab` (uniform) and `Player_Singkaban_F_Serena_v07.prefab` (dress). Each one:
  - has the body SMR swapped to the v07 body mesh and material,
  - has an added child `SK_Head_Serena` SMR, with its bones remapped by name onto that prefab's own rig,
  - and in the dress, the headwear SMR is repointed to the refitted crown inside `SK_Singkaban_F_Body_v07.fbx`.
- The FBX metas were copied from `SK_Default_F.fbx.meta` and `SK_Singkaban_F_v06.fbx.meta` with new GUIDs (Humanoid, globalScale 1.5). Textures are capped at 2048.

## Where it stopped
1. **Dress neck band:** I had just repainted the dress's kept neck strip as forearm skin (in `build_v07.py`, "DRESS neck faces repainted 648") and copied `Export\*` into `SerenaHead_v07/`.
   - **Next:** in Unity, force-reimport `SK_Singkaban_F_Body_v07.fbx` and `T_Singkaban_F_Body_v07.png`.
   - Render the dress face front and 3/4 in the profile arms-down pose. There's a `RelaxArm` helper you can copy from `ProfileCharacterPreview.cs`.
   - Check that the dark ragged band under her chin is gone. The uniform is already clean.
2. **Point the skins at v07 (not done yet).** After DON approves the renders:
   - `Data/Skins/Skin_Student_Female.asset` → `visualPrefab` = `SerenaHead_v07/Player_Default_F_Serena_v07.prefab`
   - `Data/Skins/Skin_Singkaban_F_Test.asset` → `visualPrefab` = `SerenaHead_v07/Player_Singkaban_F_Serena_v07.prefab`
   - Back up both assets first. A backup folder already exists at `docs/backups/FemaleFix_v06/`.
3. **Play Mode check:** run, jump, slide, caught and bike for both outfits.
   - Watch the long hair clipping through the shoulders and back. If it does, raise the Spine2 share in `serena_fit.py` (the hair weights).
   - Watch the neck seam when she turns her head.
   - Check that the profile screen portrait and close-up camera look right.
4. **Portraits:** after approval, update `Portrait_Default_F.png` and `Portrait_Singkaban_F_Test.png` with the new face.

## For future female skins (DON: "many skins to do")
- Reuse the shared head; don't make a new face per skin.
- For a new outfit body on the same Mixamo rig:
  1. Delete the body's Head-weighted verts above the neck line.
  2. Recolour its skin with `recolour_skin()` from `build_v07.py`.
  3. Export it, then build the prefab the same way: swap the body SMR mesh and add a `SK_Head_Serena` SMR child with its bones remapped by name.
- Worth turning that Unity step into a small editor menu tool, for example "Malolos Rush > Attach Serena Head".
- Headwear or hats: use the crown-refit approach in `build_v07.py`, which pushes each piece out onto the hair surface with a BVH raycast.

## Known leftovers
- A faint seam line on the left gold cuff of the dress, visible only up close.
- The upper arm on the dress is low-poly and looks slightly faceted up close.
- Meshy's normal and roughness maps are unused; only the base colour is used. They could be added to `M_Head_Serena_v01` later.

## Rules
- New versioned folders only. Don't overwrite v04, v05 or v06, or Codex's source blends.
- Fictional brands only. Keep her look tasteful, at the level of the reference sheet.
