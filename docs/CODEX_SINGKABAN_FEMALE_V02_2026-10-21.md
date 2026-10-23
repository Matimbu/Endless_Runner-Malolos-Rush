# Singkaban female v02 — gold fabric and higher neckline

DON requested removal of the white fabric and a higher outfit neckline because the exposed neck looked too long. The cream blouse/skirt are now warm golden orange; lace is gold. The collar top was raised from source Z 0.733 to 0.761 (about 4.2 cm at the Unity 1.5 import scale). Residual white school-collar faces near the neck were removed from this outfit copy. No head, neck-bone or face proportions were changed.

Version v01 remains intact. `Backups/Singkaban_before_color_neckline.blend` also preserves it. New editable source, outfit FBX, separate headwear FBX, and 1024 atlas are under `Models/`. Front/back and a synthetic running-pose image are under `Previews/`. `Source/build_singkaban.py` reproduces this version; the JSON records actual geometry counts.

Unity preview is `Assets/MalolosRush/Art/Characters/Skins/Outfits/Female/Singkaban_v02/Player_Singkaban_F_Gold_Preview.prefab`. Valid Humanoid avatar, root scale 1, importer Scale Factor 1.5, existing shared controller, zero missing headwear bone references. Headwear remains an independently removable child using the character skeleton. v01 and the school-uniform assets stay available.

This remains an art preview, with the v01 limits: deep-slide shoe clipping, cuff seams, motorcycle seat/wheel fit, stronger-pose skirt deformation and optimization remain open. No catalog, price, unlock, scene/map/camera edits, commits or builds. The higher collar is visually checked in the new standing render; a full animation/physical gameplay pass is still needed before playable integration.
