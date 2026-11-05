# Codex master prompt: Heritage Reels generic cast (2 Nov 2026)

Paste everything below the line into Codex. It's self-contained.

---

You are making **reel-only background characters** for *Malolos Rush*, a Unity URP mobile game about Malolos, Bulacan. The characters appear in short history reels set in 1888–1899 and 1965. They must look like they belong with our existing runner skins.

## Read first (do not edit these)
- `C:/Users/DON/Endless_Runner/docs/SKINS_README.md`: skin import rules.
- `C:/Users/DON/Blender Projects/ChatGPT/ART_DIRECTION.md`: **Rounded Style 03**.
- Look-alike reference: `C:/Users/DON/Blender Projects/Malolos Rush Assets/Characters/BaroSaya_v01_claude_version/` (README + build script). Match its proportions and finish.
- In Unity, look at the existing cast in `Assets/MalolosRush/Art/Reels/Resources/ReelModels/_cast/` (Presidential, Barong, Farmer, Katipunero, BaroSaya).

## Attached base models (use these as the template)
- `Male_Barong_Reference_v01.zip` and `Male_Farmer_Style03_v01.zip` hold the approved Style 03 male skins: about 7–10k triangles, one 1024 albedo, and a shared 65-bone `mixamorig:` rig with identical rest matrices. Read their `README.md` and `Reports/`.
- **Preferred:** build every adult male on this body and proportions, and skin him to the **same `mixamorig:` skeleton** (same bone names, parenting and rest pose). Then no Mixamo upload is needed. In that case, ignore the "No armature" line below.
- Women and children: same style; scale the proportions from the BaroSaya reference. Use the same `mixamorig:` bone names.
- Deliver a zip per character, laid out like the attached zips (`Game/...`, `Preview/`, `Reports/`, `README.md`).

## Art style (must match)
- Rounded stylized miniature, slightly chibi: head about 1/5 of height, soft rounded forms, bevelled edges, **no voxel or blocky look, no realism, no anime shine**.
- Matte painted colours, flat or soft-gradient base colour only. No PBR detail maps.
- Palette: warm and earthy, cream `#FBEBD2`, warm browns, muted indigo, off-white piña cloth, black suits as charcoal (not pure black). Filipino skin tones (warm tan to morena), dark hair.
- Simple friendly faces: painted eyes and brows, small nose, no open-mouth grins. Respectful, never caricature.
- Period-accurate clothes. No modern items (no backpacks, sneakers, logos, watches, glasses unless the role needs them). **No real brand logos.**

## Technical spec (every character)
- About **10k triangles** (8–12k). One mesh, or a few meshes; no hidden inner geometry.
- **T-pose**, arms straight out, fingers together, legs slightly apart. Hands open; merged fingers are fine.
- Blender: front facing **-Y**, height **1.8 m** for adults (children 1.2–1.3 m), **feet at Z = 0**, origin at the feet, scale applied, 1 unit = 1 m.
- **No armature** (Mixamo rigs it). No shape keys, no modifiers left unapplied.
- One material, **one embedded 1K base-colour texture** (1024 px PNG), clean UVs, no overlaps that break painting.
- Hats, sashes and bags are part of the mesh but must not cross the arms or legs (Mixamo skinning). Skirts end above the ankle so the legs stay separable.
- Export **FBX** with embedded media (Path Mode Copy + Embed Textures), Forward -Z / Up Y defaults for Unity.

## Characters to make (filename prefix `Reel_<Name>_v01`)
1. `Delegate_A` / `Delegate_B` / `Delegate_C`: 1898 Malolos Congress delegates. Dark frock or sack suit, white high-collar shirt, bow tie or cravat, moustache varies; one slightly older and heavier, one young and slim.
2. `Ilustrado_White`: white *americana cerrada* (closed-collar white jacket), white trousers, dark shoes.
3. `BaroSaya_Older` and `BaroSaya_Young`: Filipinas in baro't saya: sheer piña baro, *pañuelo* on the shoulders, long striped or plain saya with *tapis*, hair in a bun. Different colours from the existing BaroSaya.
4. `Child_Boy` and `Child_Girl`: 1890s village children. The boy wears a camisa de chino and short trousers, barefoot or in tsinelas; the girl a small baro't saya.
5. `Rayadillo_Soldier`: Philippine Revolutionary Army soldier in blue-white striped rayadillo uniform, buri straw hat with the brim pinned up, belt. Hands empty (no gun mesh).
6. `Printer_Apron`: 1890s print-shop worker: rolled sleeves, apron with ink stains, cap.
7. `Kutsero`: kalesa driver: camisa de chino, salakot or buri hat, trousers rolled, a towel on the shoulder.
8. `Friar`: Augustinian friar in a black habit with a hood down and a cincture belt (respectful, neutral face).
9. `US_Soldier_1899`: American volunteer in a blue flannel shirt, khaki trousers, campaign hat. **No unit insignia or flags.**
10. `Townsfolk_1965_M` and `Townsfolk_1965_F`: 1960s Malolos townspeople. Short-sleeve polo and slacks; a modest dress with a cardigan or a simple blouse and skirt.
11. Optional named figures (only if time allows; generic, not likeness-claiming): `Rizal_Suit` (dark three-piece suit, overcoat), `Mabini` (seated-friendly, simple dark suit), `Paterno` (formal frock), `DonJose_Bautista` (older gentleman in a dark suit), `Alberta` (young woman in baro't saya).

## Deliver
Put each character in its own folder:

```
C:/Users/DON/Blender Projects/Malolos Rush Assets/Characters/ReelCast_codex_version/<Name>_v01/
  <Name>_v01.blend
  <Name>_v01.fbx              (Mixamo-ready, no rig)
  <Name>_BaseColor_1K.png
  <Name>_front.png, <Name>_side.png   (preview renders)
  README.md                    (triangle count, height, what's period-accurate, any defects)
```

## Check before you say "done"
- Re-import each FBX into an empty Blender scene. Check: faces -Y, 1.8 m (children 1.2–1.3 m), feet at 0, about 10k triangles, texture shows, no armature.
- Render the front and side previews and look at them. Hands and face are readable and nothing pokes through clothes.
- List what you did NOT check (Mixamo upload, Unity import).
- **Do not touch anything in `C:/Users/DON/Endless_Runner/Assets`.** Don't git commit or push.

---

## After Codex delivers (Claude or DON)
1. Upload each FBX to Mixamo (auto-rig), then download it as FBX for Unity with skin and the T-pose.
2. Import to `Assets/MalolosRush/Art/Reels/Resources/ReelModels/_cast/<Name>/`. Set Rig to Humanoid, then Create From This Model, and check that all bones are green.
3. Make the reel cast prefab with `Reel_<Name>_v01` naming (see `HeritageReelAssetBuilderCast.cs`). Then swap the stand-ins in the reel scripts and capture-check.
