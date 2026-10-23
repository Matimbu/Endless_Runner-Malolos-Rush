# Singkaban female outfit v01 — 21 October 2026

DON approved an orange/cream Singkaban festival outfit based on the supplied street-dance photograph. This is the first modeled art preview, not a gameplay-approved skin.

## Files and appearance

- `Models/SK_Singkaban_F_v01.blend`: editable model, base skeleton, outfit and independently removable headwear.
- `Models/SK_Singkaban_F_v01.fbx`: character/outfit only; original visible face and hair retained. Hidden uniform/leg surfaces removed from this outfit copy, not the original student.
- `Models/Headwear_Singkaban_Gold_v01.fbx`: separate gold/orange floral comb, rigid Head weights.
- `Models/T_Singkaban_F.png`: 1024 atlas, retaining original face/hair imagery with V remapped into the lower 896 pixels; new outfit palette in the top strip. One material per mesh.
- New cream puff sleeves, blouse, orange neckerchief, waist sash, orange overskirt, cream scalloped trim and full cream skirt with orange hem/gold ribbon. This is a stylized interpretation; it does not reproduce the photographed dancer's hand-held raised skirt or tied-up hairstyle.
- Four additional skirt bones parented to the thighs, with a restrained blended influence. No runtime cloth simulation or sway script is installed. Extra bones currently inherit leg movement; independent animated sway remains future work.

## Unity installation

New assets only under `Assets/MalolosRush/Art/Characters/Skins/Outfits/Female/Singkaban_v01/`:

- Outfit and headwear FBXs, texture, `M_Singkaban_F.mat` (URP Lit).
- `Player_Singkaban_F_Preview.prefab`: Humanoid outfit with the existing shared student controller and root scale 1. Import Scale Factor 1.5 matches the current female workflow.
- Headwear is its own SkinnedMeshRenderer child, bound to the outfit's existing bones; no duplicate active skeleton. Toggle the child off to preview without it.
- Humanoid avatar valid=True / isHuman=True; headwear missing bone references=0.
- No SkinDefinition, catalog entry, unlock/price, RiderSkinBinding or ride profile created. Do not ship/equip this preview as a finished skin.
- No scenes saved, no existing model overwritten, no camera/fog/map changes. No commits or builds.

## Checks and remaining work

Blender front/back and a synthetic running/seated pose were rendered. Unity Editor preview PlayableGraph sampled the actual Run, Jump, Caught and School_Boy_Slide animation clips; screenshots are in `Previews/Unity_*.png`. These are isolated editor animation samples, not runtime physical pickup/catch or full-route tests.

- Geometry: outfit 18,241 triangles, headwear 1,560 triangles. This first version is heavier than the approximately 10k-triangle base student; simplify after the silhouette is approved and profile on device.
- Standing silhouette and reference color layout established. The front neck/shoulder seams and skirt bands were adjusted after visual review.
- Deep slide exposes a shoe through the skirt; hem/trim can intersect in stronger poses. The seated test is a synthetic pose, not the real motorcycle solver. Full bike fit and seat/wheel clearance remain unverified.
- Cuffs and neckline retain small rough seams from the source clothing cut; hair retains the existing base asset's limitations. Lace is simplified geometric trim, not detailed fabric.
- Before playable integration: fix all sampled clipping, examine whole clips at final scale, create/bake its own RiderSkinBinding and ride profile, validate all bike phases, optimize geometry, then obtain DON's approved skin description/unlock configuration. DON owns coin/unlock behavior.

## Preservation and reproduction

`Backups/Base_Female_v04e.blend` is the unmodified source backup. The builder always opens that backup and writes only this versioned package. The game school-uniform FBX, its importer metadata, active prefab, catalog and player save values were not changed. `Source/build_singkaban.py` builds/exports/renders the asset; `Source/check_seated_pose.py` renders the synthetic seated test. `Source/Report.json` records counts. Rebuilding the local package does not update Unity automatically; manually reimport only this new outfit after backing up any later edits.

Previous folder-cleanup follow-up: three motorcycle setup/check C# files still contain old `Outfits/Default/Male` literal paths. This outfit task did not execute those setup tools or alter them. Repair those literal paths before using the setup tools again.
