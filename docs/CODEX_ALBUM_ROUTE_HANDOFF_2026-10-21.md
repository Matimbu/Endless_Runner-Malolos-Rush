# Album route installed in Unity — 21 October 2026

DON approved putting the v03 route map in Unity. Native Unity MCP installed the album map and a MY ALBUM Home shortcut. This supersedes the earlier browser-only status for **the map**, not the entire v02 UI/wardrobe prototype.

## Open it

- Runtime: MainMenu → MY ALBUM, the green book shortcut on the right.
- Editor: Malolos Rush → UI Preview → Album Route. Clear removes the temporary preview. It is not saved into a scene.
- Tap any of eight stops to change its title, thumbnail and piece count. Back returns Home. HERITAGE RELICS opens the existing catalogue.

## Changed files in C:/Users/DON/Endless_Runner

| File | Change and reason |
| --- | --- |
| `Assets/MalolosRush/Scripts/UI/AlbumRouteScreen.cs` | New responsive native map; paper card, simplified closed route, eight selectable pins, live text and progress. Uses the existing Takbo fonts, bevels and press feedback. |
| `Assets/MalolosRush/Scripts/UI/MainMenuHome.cs` | Added green MY ALBUM book shortcut. Existing school-steps art, center student idle and menu functions retained. |
| `Assets/MalolosRush/Scripts/MainMenuManager.cs` | Added `OnAlbumButtonPressed`, passing the actual global `allRelics` definitions and existing relic-screen/Home-refresh callbacks. |
| `Assets/MalolosRush/Editor/UIPreview.cs` | Added Album Route preview, including working navigation to the existing Relics screen. |
| `Assets/MalolosRush/UI/AlbumRoute_v03/Resources/AlbumRoute_v03/` | Five single-sprite PNGs: book, active/idle pins, whole route diagram, unchanged existing Barasoain model render. Alpha enabled, bilinear, no mipmaps, maximum 2048. |

The PNG route is an entire diagram, not a nine-sliced panel. Pins, labels, counts and the selected card remain native UI; they are not a flattened screenshot. Left-edge callouts are clamped inside the paper. Distances are simplified for portrait readability, with north at the top. No real game-road transforms are derived from this UI.

During final validation the source guard caught Claude's newer 21 October world-route edits: SchoolZ is now -310, with Kuatro Kantos, the parish corner and Kaluag Street on the return. Only the UI diagram and its School/Elizabeth callouts were resynced to the resulting 16 corners. Both source snapshots are preserved; Codex did not make those world edits.

## Progress and scope

The map reads the nine-bit mask `AlbumPieceMask_v1_<relicId>` without writing it. With no mask saved, it honestly shows 0/9. Existing `RelicUnlocked_` keys do not masquerade as puzzle pieces. The eight IDs are `sti_student_id`, `malolos_flyover`, `paseo_del_congreso`, `barasoain_church`, `casa_real_shrine`, `malolos_cathedral`, `bahay_paaralan`, `outer_road_transition`.

Use global `RelicDefinition` under Data/Relics. The namespaced art-kit relic definitions are different objects/types/IDs; do not mix them.

**Still pending:** earning pieces near landmarks, relic bonus balancing, 3×3 puzzle interaction, history reveal/stamps, Hat/Outfit rewards, head-bone fitting, outfit texture swaps, and the broader HUD/results/wardrobe rebuild. The existing legacy catalogue remains functional and retains its existing relic-based history behavior; it is not the new puzzle album. When the album is built, follow DON's approved rule: puzzle completion unlocks that landmark's Hat/Outfit. No shoes. No direct relic-to-clothing unlock.

The +1 relic bonus and sample progress in the HTML prototype are demonstrations, not approved balancing or real game progress. Other v02 screens remain browser proposals.

## Verification and evidence

- Unity compiled the new screen and all five resource sprites loaded.
- Actual native UI renders inspected at 1080×2340 and 1080×1920. Captured with an isolated preview-scene UI camera and fixed portrait canvas; these are not Android/device or notched-safe-area tests.
- Eight pin button callbacks each changed the selected title correctly; Back and relic-navigation callbacks passed.
- Actual MainMenuManager album entry opened and closed successfully in the Editor.
- Nineteen checked saved keys (coins, high score, equipped skin, eight relic flags, eight planned masks) were unchanged during the interaction checks.
- Native validation compared all 16 diagram corner coordinates with the current compiled MalolosRoute and passed. Current source SHA256: `b3ea0dba578f8754c603d10e88e3294db31baac76f8ce638302f7aef33e474aa`. The old draft's `f441875...` hash is superseded by Claude's route changes.
- No scene was saved. Existing world objects, Cathedral and player movement were not edited. MainMenu was initially clean; deleting the temporary catalogue via Undo-aware MCP validation raised its dirty flag. The generated test screens were removed, leaving the original six roots. That flag does not indicate a saved map change; no unrelated user changes were discarded to clear it.
- No APK, Git action, full-route Play test, Android performance claim or new reward grants.

Evidence in this delivery: `Previews/Unity_AlbumRoute_1080x2340.png` and `Previews/Unity_AlbumRoute_1080x1920.png`. Source copies are under `Unity/`. Initial installation hashes are recorded in `Unity/install_manifest.json`; the final code has a small margin/preview-callback polish after that initial snapshot.

## Backups / continuing

Exact pre-edit MainMenuHome, MainMenuManager and UIPreview are in `Backups/Unity_2026-10-21/`. BeforeLayoutPolish preserves the first installed AlbumRouteScreen and UIPreview. These backups are outside Unity Assets. Keep subsequent edits versioned, preserve DON's scene placements, and explain each change here for Claude. Do not rerun `prepare_install.py` over the installed files; its initial guards intentionally refuse that.

Next work should connect a dedicated album-progress system before implementing puzzle rewards. Keep legacy saves and the existing menu flow working. Validate actual Android safe areas, runtime touch flow and performance when that integration is ready.
