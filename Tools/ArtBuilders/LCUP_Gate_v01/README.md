# Barasoain LCUP frontage — 31 October 2026

DON requested palms and leafy trees beside Barasoain, the blue LCUP pedestrian gate, the short capped stone pillars from his second photo, and the neighboring Philtrust building rebranded **PILFUST BANK**.

Source: `build_gate.py`, `LCUP_Gate_v01.blend`, `Pilfust_Bank_v01.blend`. Run with Blender 5.1 from the project. The blue arched gate has white infill and LCUP lettering with a simple original book-and-torch crest; it is a stylized interpretation of the supplied reference. The two-story bank uses cream framing, red-brown panels, blue signage and gold window grilles. Seven gray stone bollards have square shafts and pyramidal caps.

Unity output: `Assets/MalolosRush/Art/Buildings/Landmarks/Barasoain_LCUP_v01/`. Gate and bank each have three LODs and one shared opaque palette material. Imported meshes and new prefab assets are included. The pillar is a shared single-mesh model. Trees reuse existing `Old2_TreePalm`, `Old2_TreeMango`, and `Old2_TreeMangoB` assets.

Installer: `Assets/MalolosRush/Editor/BarasoainLCUPBuilder.cs`; Tools > Malolos Rush > Barasoain > Add LCUP Trees Pillars And Pilfust. It refuses to replace an existing installation. Preserve live hand edits instead of rerunning.

Installed in `Assets/Scenes/GamePlay.unity` under `_Environment/Barasoain_LCUP_Frontage_v01`:

- Gate: (-519.6, 0, 657.3), yaw 180.
- Bank: (-506.7, 0, 666.5), yaw 180.
- Pillars: seven, x -542.5 to -526.3, z656.45.
- Trees: four palms behind the front fence and two broadleaf trees farther back at the right side of the church yard; main church entrance kept clear.

Original church placement and mesh were preserved. No existing poles or route geometry were moved. Pre-install live scene backup: `_Backups/BarasoainLCUP_20261031/`. Inspected road-level capture: `docs/images/BarasoainLCUP/Frontage.png`. Import and compilation completed; separate FBX LOD naming warnings are harmless. No gameplay lap/device performance test, APK build, commit or push.
