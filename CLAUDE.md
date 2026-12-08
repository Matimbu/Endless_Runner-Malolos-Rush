> **World bend / LOD / fog — 29 Oct 2026:** DON requested saving this work and informing Claude. Read [Codex's handoff](docs/CODEX_WORLD_BEND_HANDOFF_2026-10-29.md). Gentle radial bend preview, reversible ON/OFF, desktop tessellation, farther LOD and 110–240 m lighter fog are saved. PooledObject has an optional Editor-only activation hook to avoid delayed material drop-in. Latest LOD/event/fog code passed offline compilation; live testing remains blocked by Unity MCP “Connection revoked”. No Android implementation/build, scene save or commit. Preserve this work and unrelated cutscene edits.

> **DON's request — 29 Oct 2026:** Speed up **forward movement** a little (clarified explicitly; Codex installed +8%). Gameplay runner sizing, facing, foot clearance and speed-dependent cadence are installed; nine-skin isolated Editor checks pass. Claude Code is working on the cutscene concurrently: shared source clips, `School_Boy.controller`, cutscene scripts, and scene authoring were preserved. Gameplay uses `Resources/GameplayRunner.controller`. Full gameplay feel check remains pending. Details: `docs/CODEX_RUNNER_ANIMATION_2026-10-29.md`.

> **Performance debugging — 27 October 2026:** Before loading/spawning/run-reset work, read [PERFORMANCE_DEBUGGING_HISTORY.md](PERFORMANCE_DEBUGGING_HISTORY.md). It records the measured Editor asset-lock stall, separate transition/first-use costs, unresolved hypotheses, evidence and save-preservation checks. No fix is installed. Append future experiments/results so Codex, Claude Code and other developers retain the history.

> **24 Oct 2026: continue from [Codex core checkpoint](docs/CODEX_CORE_CHECKPOINT_2026-10-24.md). Installed changes, protected work, test evidence and exact unfinished steps are documented there. Final regression and testing APK are pending; do not treat older planning-only status as current.

# Malolos Rush: read before any change

**Find any doc or folder:** [docs/INDEX.md](docs/INDEX.md). New backups go in `docs/backups/backup_<topic>_<date>/`. Loose source files (Mixamo, Blender, icons) go in `_Workspace/`, not the project root.

**Claude Code: use the matching skill first, without being asked:**
- Roads, layout, buildings, props or world screenshots: `malolos-map`
- Menus, screens, HUD, popups or UI mockups: `malolos-ui-screen`
- Saving progress, handoffs or updating docs: `malolos-handoff`
- Lag, freezes, slow loading, FPS or memory: `malolos-performance`
- Characters, outfits, rigging, Mixamo or runner animations: `malolos-skin`
- Heritage Reels, Myth vs Fact, reel stories, captions/sources, reel cameras or reel models: `malolos-reels`
- In-run gameplay features (power-ups, jump pad and its coins, roof run, Tanong Gate quiz, showcase photo quiz, slow-mo, confetti, new RoadSpawner features): `malolos-gameplay`

When a skill matches, follow what it says to read instead of reading all of `NEXT_SESSION.md`. For any other edit to Malolos Rush (and always for Codex), read `C:/Users/DON/Endless_Runner/docs/NEXT_SESSION.md` in full. It holds the current state, the next steps, the project rules and how DON works. Follow it.

Short version:
- DON's red marks on screenshots are the spec. Change only what is marked.
- Never undo his hand edits or bring back things he deleted.
- Confirm your reading of his marks before big changes.
- Match his real Malolos photos, with fictional brand names. Busy, never slum-like.
- Never move the Cathedral. Never touch 09_Cement_Mixer or the original Robinzons logo.
- No git commit or push unless DON asks.
- DON's newest direction replaces older notes. Each new phase needs its own go.
- Keep versions and backups. Protect saves, and preserve Codex's unrelated work.
- Report what was and wasn't tested. Reply in short, mostly English.
