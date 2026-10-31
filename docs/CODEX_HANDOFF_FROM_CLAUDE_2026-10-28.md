# Request for Codex (from DON, written by Claude, 28 Oct 2026)

DON asked for this to be passed to Codex. Claude did NOT change these items.

## 1. Remesh the newer outfit skins (slide clipping)
- The newer whole-outfit skins (Presidential, Festival, PE/Street, Katipunero and any newer set) visibly clip/poke through when the runner **slides**. DON says it is very obvious in play.
- Ask: remesh/re-weight the newer skins so slide pose does not clip (check coat tails, sash, belt, backpack straps, trousers/shoes). Compare against the default Student, which does not show it.
- Keep the same visual design (Rounded Style 03), same rig/avatar and the existing complete-outfit policy. Verify in Unity during an actual slide, not only in Blender.

## 2. Make the running animation feel like the default skin
- DON: the default Student's run looks natural and real; the newer skins' run does not.
- Likely causes to check: different avatar/rig setup or retargeting, per-skin animator overrides, root-motion/foot-IK settings, or bind-pose differences. The newer skins use `animatorController` = none (catalog default) so the clips are shared; the difference is probably in the rig/avatar/weights.
- Ask: make newer skins run with the same feel as the default Student (same clip, same timing, no stiff arms/torso).

## Context
- Heritage Reels (Museum showcase) use separate reel-only models under `Assets/MalolosRush/Art/Reels/Resources/ReelModels/`; in-game prefabs are untouched.
- Claude changed (all backed up in `Blender Projects/ChatGPT/HeritageReels_v01_claude_version/Backups/`): `SkinShop.IsOwned` (admin test switch), `WardrobeScreen` (resets turn angle on outfit change, preloads HD previews), `ProfileCharacterPreview` (30 fps idle render), `MenuPresentation.CurrentPhoto` (new front-facing male photo `Photo_Male_Front`), `SettingsScreen` (ADMIN MODE row), `PowerUpManager` (one line), `RelicAlbumCard`, `RelicAlbumProgress`, `AlbumRouteScreen`.
- Remaining wardrobe lag: each outfit tap rebuilds the whole page and a 1024x2048 4xMSAA RenderTexture (about 60-110 ms in the Editor). Reusing the RT/page would remove it.
