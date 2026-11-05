# Reel engine and asset pipeline

## Code (all under `Assets/MalolosRush/`)
- `Scripts/HeritageReels/HeritageReelDefinition.cs`: the ScriptableObject. Shot fields: preset, duration, cam/look from-to, fov/fovTo, orbitDegrees, roll, ease, sway, curved+camMid, follow, transition, stamp, rewindOf, historic, tint, dateCard, caption, cite, chip, chipCite, chipAt, step. Reel fields: stageResource, fitSize, stageShots, props[] (resource, pos, yaw, fitSize, shots), actors[], ambient[], filmGrain, nearClip, followUpReelIds, sourceUrls, sourceNotes, sourceLine, endTitle/endCaption, unlockRule. `MaxDuration = 30`.
- `HeritageReelPlayer.cs`: stage build, camera, UI, playback, Seek (also ticks ambients).
- `HeritageReelPlayerV2.cs`: actors and Mixamo Playables (stride-synced walk), cameras, transitions, myth stamps, ambient life.
- `HeritageReelPlayerCooking.cs`: v3 trivia chip, step counter and cooking ambients. Every cooking effect is a pure function of reel time (Seek and Replay match). It starts at the first of its `shots` plus `delay`.
  - PopIn: resource scales in.
  - Knead: a dough ball squashes and rises.
  - RollOut: sheet + rolling pin, then the butter colour (`color2`), then it rolls into a log.
  - Coil: a spiral drawn over `travelTime`, then it rises by `rise` and lerps `color`→`color2` over `riseTime`.
  - Sprinkle: `count` shreds of size `to` fall onto a dome (`size`, `rise`).
  - Drop: salted-egg slices bounce in.
- **Gotcha:** Codex's world-bend preview swaps a renderer's material for a "(bend preview)" copy when the object activates. To change a colour at runtime, write to `renderer.sharedMaterial` (`Tint()`), not a cached Material.
- `HeritageReelCapture.cs`: the editor-only frame capture (see SKILL.md).
- Story scripts: `Editor/HeritageReelBautistaSetup.cs`, `HeritageReelBarasoainV2.cs`, `HeritageReelCathedralV2.cs`, `HeritageReelCasaRealV2.cs`, `HeritageReelWomenV2.cs`, `HeritageReelMythsV2.cs`, `HeritageReelEnsaymadaV2.cs`, `HeritageReelAssetBuilderCast.cs` (cast copies).
- Unlocks and Museum: `HeritageReelLibrary.cs` (order), `UI/Resources/HeritageMuseum_v01/HeritageMuseumCatalog.asset` (cards).

## Stage coordinates (stage space, front +Z)
- **Bautista**: front z 0, door (0, 0, 0.8), marker near (10.8, 1.6, 0.75).
- **Barasoain**: door (7, 0, 2.5), plaza to z 34, convent x -3..-30, bell tower (21.5, 0, -1). Hall interior prop at H = (0, 0, -150), with `In(x,y,z) = H + (-x, z, -y)` from Blender (entrance y 0, delegates y 19-23, table y 29-31). Mabini prop at (-10.5, 0, 7), yaw 135, shot 4.
- **Cathedral** (fit 40): facade z 0, door x≈-3, convent door (5.8, 0, 1), Kalayaan tree T = (-5.5, 0, 5.5).
- **Casa Real** (fit 40): door (4.9, 0, 6.8), fence z 9.5, 1965 rubble (4.9, 0, -0.7) fit 20, gas station (8.5, 0, 5).
- **Women** (fit 30): door D (3, 0, 0.8), fountain F (2, 0, 6), gate G (10, 0, 13.5).
- **Ensaymada kitchen** (real scale, metres): counter top y 0.91, work spot W (0, 0.91, 0.05), pugon base (2.6, 0, -0.3), bun at the mouth B (2.6, 0.97, 0.86), shelf z -1.8, sign y 2.45, stall S0 (-3.4, 0, 1.2) yaw 180.

## Reel-only models
- Blender sources go in `C:/Users/DON/Blender Projects/Malolos Rush Assets/Town_Assets/<Name>_vNN_claude_version/` (or `_codex_version` for yours), with a `source/build_*.py` per kit. Style: **Rounded Style 03**. Read `Blender Projects/Malolos Rush Assets/ART_DIRECTION.md`: rounded, matte, warm palette, cream `FBEBD2`, no voxel look.
- Install under `Art/Reels/Resources/ReelModels/<reel>/...`. Either use `MalolosRush.EditorTools.MarketKitInstaller.InstallFrom(root, piece)` (atlas + LODs), or for simple kits import the FBX (globalScale 1) and assign URP/Lit materials, as with `ReelModels/ensaymada/Kitchen`.
- Reel copies of game objects: copy only the visual children, and strip MonoBehaviours, colliders, chevrons and hint icons. Example: `Reel_EK_BakeshopStall` from `Obs_OB_BakeshopStall_Game`.
- Kalesa reel copy is black lacquer with brass (`Kalesa_Black_Reel.mat`), from DON's photo of Aguinaldo's carriage.

## Characters (Meshy → Mixamo → reel cast)
- DON's Meshy models are about 400k triangles and unrigged. To prep one, use Blender headless (Claude's script: `prep_fix.py` logic). Steps:
  1. Decimate to 10k triangles.
  2. Scale to 1.8 m.
  3. Put the feet at 0, facing -Y.
  4. Keep the **base colour only**, taken from Meshy's `*_texture.png` and resized to 1K with PIL. Don't read it from Blender image nodes: that once saved the normal map instead.
  5. Export the FBX with no armature.
- Outputs: `Characters/Rizal_v01_claude_version/` and `Characters/ReelCast_v01_claude_version/<Name>/`.
- Then:
  1. DON uploads each FBX to Mixamo and downloads "FBX for Unity, With Skin, T-pose".
  2. Import with Rig > Humanoid > Create From This Model, and check that all bones are green.
  3. Make the cast prefab in `ReelModels/_cast/`.
  4. Swap the stand-ins in the story script.
- Candidate mapping (confirm with DON):
  - Victorian priest → Rizal (frock coat).
  - Elegant_Resolve → Mabini (wheelchair, static prop, installed).
  - Elder in Barong → Don José Bautista.
  - Golden Bloom doll → Alberta or a woman in baro't saya.
  - Distinguished Gentleman → Paterno or a delegate (posed arms; Mixamo may warp them).
  - Victor Montclair → a delegate or del Pilar.
  - Naval Admiral → an officer.
- Generic cast still to come: see `docs/CODEX_REEL_CAST_MASTER_PROMPT.md`. The preferred path is the shared 65-bone `mixamorig` skeleton from `Male_Barong_Reference_v01.zip`.

## Build for the team
Tools > Malolos Rush > **Build Online Test APK** (`Editor/OnlineDefenseBuild.cs`). Output: `Builds/Android/MalolosRush-Capstone-Debug.apk`; status is in `capstone-build-status.json`. Before building:
- Stop Play mode.
- Make sure `debugStartAtZone` is -1 in GamePlay.
- Keep a dated copy of the previous APK.

## 5 Nov 2026: returned cast integration
- Run Tools > Malolos Rush > Heritage Reels > Apply DON's own character clips and shared BGM after regenerating story assets. HeritageReelOwnCastSetup extracts each returned FBX clip into ReelClips/Cast and applies named cast replacements. Generic walk fallback now comes from DON's Pedro FBX. Female upperBodyOnly freezes the lower body, with stationary blocking.
- Mabini reel prefab requires an identity parent; keep the mesh's original import rotation on ImportedMesh. BuildStage replaces prefab ROOT rotation with shot yaw.
- Shared_Epic is the quiet music fallback for playable reels without existing cues. Labeled music/myth cues take precedence. musicVolume=.16.
