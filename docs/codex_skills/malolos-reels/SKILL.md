---
name: malolos-reels
description: Use for Malolos Rush Heritage Reels, the Museum's short cinematic history reels (max 30 s) and their Myth vs Fact endings, plus cooking/trivia reels like Ensaymada. Covers writing reel stories with on-screen sources, planning camera shots and transitions, cast and animation, reel-only models (Blender to Unity), the reel player engine (HeritageReelPlayer*), and checking reels in Play mode. Use when DON says reels, cinematic, myth vs fact, RRL facts, Museum reel, or names a landmark or food story. Not for the run map, menus or runner skins.
---

# Malolos Rush Heritage Reels (Codex)

Handed over from Claude Code on 4 Nov 2026. Project: `C:/Users/DON/Endless_Runner` (Unity 6, URP, Android).
DON is a thesis student. He defends every fact in these reels at his defense, and calls the reels the turning point of his educational game. Treat facts as sacred and cinematics as the hook.

## Read first (in this order)
1. `docs/HERITAGE_REELS_STATUS.md`. Newest notes are at the **bottom** and win over older ones.
2. `references/cinematic-playbook.md` (next to this file) before you plan or change any shot. It covers story structure, drama, the camera moves used per reel, transitions and animation.
3. `references/engine.md` before you touch the player code, add a field, or build a model.
4. Only if needed: `docs/REELS_LANDMARK_RESEARCH.md` (sources, confidence tags, myths), `docs/REELS_STORYBOARDS.md`, `docs/REELS_ENSAYMADA_STORYBOARD.md`, `docs/REEL_ENGINE_V2_PLAN.md`.

## DON's rules (non-negotiable)
- **Every factual caption shows a concrete source on screen**: `shot.cite` shows as "SOURCE: ..." under the caption, and `shot.chipCite` sits under trivia chips. Prefer primary or official sources (NHCP markers, lawphil Executive Orders, City of Malolos, scholars such as Ambeth Ocampo). Use blogs and TikToks only with a visible credit, and never present them as settled. **If a fact has no source, cut it.** Never invent mood facts ("one stormy night").
- **The "WEH" factor.** Each reel should make a student think "ay meron ganun? / weh? / bakit hindi tinuro?" Put one surprising, sourced twist in the middle.
- **Malolos anchor.** Every reel ends on something you can still see in Malolos today (a marker, the tree, the building, a bakery).
- **Myth vs Fact reels play at the END of their landmark reel** (`followUpReelIds`), with a "PLOT TWIST: MYTH vs FACT" bumper. They don't go on the Museum shelf. Barasoain keeps all 3 of its myths.
- **Unique camera language per reel.** No reel repeats another's opener or ending, and a myth never reuses its landmark's shots. Check the move table in the playbook before you pick.
- **Period accuracy.** Women in 1880s-1890s scenes wear the baro't saya cast; no modern backpacks before 1950; the 1898 flag is used for the First Republic.
- **No real brand logos.** Use fictional names: "Panaderia Kalayaan", a blank shield on the gas station.
- **DON's photos and TikToks are references only.** Never ship them. Cite them in `sourceNotes`.
- **Reel-only copies.** Never edit in-game prefabs, materials or textures. Copy them into `Assets/MalolosRush/Art/Reels/Resources/ReelModels/...` and strip scripts, colliders and hint FX.
- Never move the Cathedral; never touch `09_Cement_Mixer` or the original Robinzons logo.
- **No git commit or push unless DON says so.** Keep versions and backups, and preserve Claude Code's work.
- Reply in short, mostly English (~90%). DON's red marks on screenshots are the spec: change only what's marked. Confirm your reading of the marks before big changes.

## Workflow
1. **Story first.** Write the beats as a table (shot, seconds, camera move, action, caption, source) and show DON before any big build. Give him one recommendation, not a menu.
2. **Back up.** Copy the reel asset to `_Backups/<date>_<reel>/` and any script you'll bulk-edit. Edit scripts with exact-string replacements only. **Never use greedy multi-line regex on reel scripts**: it once deleted half of two scripts.
3. **Data lives in editor scripts.** Each `Assets/MalolosRush/Editor/HeritageReel*V2.cs` file fills a `Reel_*.asset` via a menu under **Tools > Malolos Rush > Heritage Reels**. Edit the script, run the menu, and never hand-edit the asset.
4. **Check in Play mode.** Enter Play, run `HeritageReelCapture.RunMany(new[]{"Reel_X"}, new[]{new[]{t1,t2,...}}, new[]{"prefix"})`, poll `HeritageReelCapture.LastResult` until it says "batch done", then exit Play. Frames go to `Logs/ReelCapture/`. Make a labelled contact sheet (PIL) and **look at every frame**.
   - Look for: a camera inside walls, trees or bushes; actors seen only from behind; actors missing from a shot (their `shots` range); period mistakes; caption and chip overlap; a model facing the wrong way (try yaw ±180).
   - The thin grey line on the left edge comes from the capture camera, not the game.
5. **Hand off.** Add a dated note to the bottom of `HERITAGE_REELS_STATUS.md`: what is now true, which files changed, what was checked and what wasn't, "No commit".

## Unity MCP gotchas
- Entering Play mode can revoke the MCP link ("Connection revoked"). Ask DON once to re-approve it in Project Settings > AI > Unity MCP, then wait.
- RunCommand often reports "UNEXPECTED_ERROR" because of import warnings even though the code ran. Check the console.
- Captures are asynchronous; never start a second capture before the first says done.
- Another agent may have broken compilation (it has happened in `ShopScreen.cs`). Read console errors before you blame your own change.

## Codex tools that help here
- **Web search**: find and verify sources (NHCP, lawphil, Inquirer/Ambeth Ocampo, the City of Malolos site). Always open the page and quote it; don't rely on search snippets.
- **imagegen** (system skill): storyboard thumbnails for DON and Museum card art (`UI/Resources/HeritageMuseum_v01/`). Never make fake "historical photos".
- **game-ui-design / ui-ugui** (your skills): the Museum screen and the reel UI (captions, chips, step counter).
- **skill-creator / skill-installer**: update this skill when DON sets a new rule.
- **Blender 5.1 headless**: `"C:/Program Files/Blender Foundation/Blender 5.1/blender.exe" -b -P script.py`. Use it for reel-only models and for prepping Meshy characters (see engine.md).

## Open items (4 Nov 2026)
- Mixamo rigs for DON's Meshy cast (Rizal plus 5 others in `Blender Projects/Malolos Rush Assets/Characters/`); then swap the stand-ins. Mabini (wheelchair) is already in as a static prop.
- Inipit reel: rebuild it like the Ensaymada one, using the bakeshop stall opener (`Reel_EK_BakeshopStall`) and zooming onto the inipit tray. Research and cite first.
- Bautista: the cutaway isn't built, and the lanterns overlap their brackets.
- REVIEW: Casa Real's blog-credited beats; the Kalayaan "1898 photo" (Bulakenyo blog).
- Not checked: phone frame rate and layout for the reels, and the Museum card art for new reels. The 4 Nov team APK is built but untested on a phone.
