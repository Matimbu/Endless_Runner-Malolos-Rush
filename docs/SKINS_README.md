# Malolos Rush: Character Skins Rules (for the team)

Read this before making or adding any skin. If you follow these rules, your skin drops into the game without breaking the running or motorcycle animations.

Deadline: everything is in by **Sat Oct 24** (feature freeze Oct 25, survey Oct 26-28).

---

## 1. How skins work in the game

The wardrobe has **two slots**, chosen separately:

| Slot | What it is | Example |
|---|---|---|
| **Hat** | One small 3D object stuck to the character's head | salakot, straw hat, cap, headband, bandana |
| **Outfit Set** | Top + bottom + shoes as **one full character** | STI uniform, Barong, Farmer, Festival, Warrior, Street |

- The player picks **Male or Female**. Each outfit set has a male and a female version.
- Each hat and each outfit set is **unlocked by a relic / landmark puzzle**.
- **No hats inside outfit models.** If a design has a hat (Farmer, Street), the hat is a separate Hat item.

### Outfit sets we are making
| Set | Male | Female | Priority |
|---|---|---|---|
| Default (STI uniform) | polo, navy pants, ID | blouse, navy skirt, ID | **MUST** |
| Barong Tagalog / Filipiniana | barong + black slacks | Filipiniana, red skirt | **MUST** |
| Farmer | white shirt, red neckerchief, brown shorts, sandals | same top, brown skirt | High |
| Festival | red/gold top, festive pants | colorful festival dress | High |
| Traditional Warrior | embroidered top, red/black pants | warrior top + wrap skirt | Medium |
| Modern Street | hoodie, cargo pants, sneakers | crop jacket, cargo pants, sneakers | Medium |

Finish the **MUST** sets first. Only start Medium after the High sets are in the game and working.

---

## 2. Outfit set rules (full character)

1. **Rig: Mixamo humanoid skeleton.** Use the standard Mixamo bone names (`Hips`, `Spine`, `Spine2`, `Neck`, `Head`, `LeftArm`, `LeftForeArm`, `LeftHand`, `LeftUpLeg`, `LeftLeg`, `LeftFoot`, fingers...). The `mixamorig:` prefix is fine. **Don't rename bones.** The game and the motorcycle fitting find bones by these names.
2. **Same proportions as `School_Boy`.** Same height, arm length and leg length. Different proportions make the running and motorcycle poses look wrong (floating hands, feet off the pedals).
3. **T-pose, facing +Z (forward), feet on the ground at Y = 0, scale 1 unit = 1 meter.**
4. **Reuse the base body when you can.** If only the clothes' colors/patterns change (most male sets), **use the same mesh and make a new texture**. Only make a new mesh when the shape changes (skirts, gowns, baggy cargo pants).
5. **Style:** match the existing chibi/stylized look (big head, simple shapes, clean colors), like the reference sheet.
6. **Budget:** about **10k triangles max** per character, **one material**, **one 1024x1024 texture** (2048 only for detailed patterns like the barong or festival dress).
7. **Skirts and loose clothing:** must not stick through the legs during run, jump, slide and the motorcycle pose. Test it (section 5).
8. **No real brand logos.** Fictional names only (the same rule as the rest of the game). The STI uniform is allowed because it's our school.

## 3. Hat rules

1. A **static mesh, no bones**. The game attaches it to the `Head` bone.
2. Model it **sitting on the School_Boy head** at the right size, then export it with its origin (pivot) at the **center of the head top**.
3. About **2k triangles max**, one material, a **512x512** texture.
4. **One hat must fit both male and female heads.** If it clips through the female hair, tell DON. We'll add an offset; don't make a second model.
5. Keep it from blocking the camera view. No huge brims.

---

## 4. Files and naming

Export as **FBX**. Put files here (create the folder if it's missing):

```
Assets/MalolosRush/Art/Characters/Skins/
    Outfits/<SetName>/Male/     SK_<SetName>_M.fbx, T_<SetName>_M.png, M_<SetName>_M.mat
    Outfits/<SetName>/Female/   SK_<SetName>_F.fbx, T_<SetName>_F.png, M_<SetName>_F.mat
    Hats/<HatName>/             HAT_<HatName>.fbx, T_HAT_<HatName>.png, M_HAT_<HatName>.mat
```

Examples: `SK_Barong_M.fbx`, `SK_Filipiniana_F.fbx`, `HAT_Salakot.fbx`.
Names in **PascalCase**, no spaces, no `final_v3_REAL`.

**Unity import settings for outfits:** Rig > Animation Type = **Humanoid**, Avatar = Create From This Model. Check that the avatar shows all green bones.

---

## 5. Test before you say "done"

In Unity, swap your skin onto the player and check:
- [ ] Runs, jumps, slides, and the "Caught" fall all look right
- [ ] Motorcycle power-up: hands on the handlebars, feet on the pegs (the skin needs a baked `RiderSkinBinding`; ask DON if you've never done it)
- [ ] No clothes or hair clipping through the body
- [ ] The hat stays on the head in every animation, for both male and female
- [ ] No pink (missing) materials
- [ ] The Console shows no new red errors

Send DON **a screenshot or a short clip** of it running and on the motorcycle.

---

## 6. Git rules (important, we share one repo)

- **Pull before you start** and **before you push**: `git pull`
- Only add **your own skin files**. **Don't commit changes to scenes, other people's prefabs or scripts** unless DON asked you to.
- **Don't touch:** the Cathedral, `09_Cement_Mixer`, the Robinzons logo, or anyone's hand-made level edits.
- Always commit the **`.meta` files** together with your assets, or the links break for everyone else.
- One skin per commit, with a clear message: `Skins: add Barong male outfit`
- Big source files (`.blend`, `.psd`) stay **out of the repo**. Keep them on our shared drive.
- If git shows a conflict on a scene or prefab, **stop and message DON**. Don't force it.

---

## 7. Who to ask
- Code / setup / anything broken: **DON**
- Unsure if a design looks right: post the screenshot in the group chat **before** spending hours on it

Changing a skin later is quick (swap the model or texture in its data file), so **get a working version in first, then polish.**
