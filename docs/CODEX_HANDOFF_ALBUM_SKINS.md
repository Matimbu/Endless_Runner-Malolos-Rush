# Codex Handoff: Album + Wardrobe Skins (Malolos Rush)

Deadline: game finished by **Wed Oct 28, 2026** (survey runs after). Today: Oct 20.

## Project rules (from CLAUDE.md, follow them)
- Read `docs/NEXT_SESSION.md` in full before any change.
- DON's red marks on screenshots are the spec. Change only what is marked.
- Never undo DON's hand edits or restore things he deleted.
- Confirm your reading of his request before big changes.
- Never move the Cathedral. Never touch `09_Cement_Mixer` or the original Robinzons logo.
- No git commit/push unless DON asks. Never add AI attribution / Co-Authored-By lines to commits.

## Adviser requests
1. An educational **history album** section in the main menu, one section per Malolos landmark.
2. **Changeable skin parts** unlocked by relics/collectibles.

## Decisions made (UPDATED Oct 20: hat slot + outfit set)
- **Two wardrobe slots, chosen separately:**
  - **Hat slot:** small 3D models attached to the character's **head bone**, so they work while running and on the motorcycle. Examples: salakot, straw farmer hat, street cap, festival headband, warrior bandana. Hats from DON's reference sheet are pulled out of the sets into this slot so players can mix them with any outfit.
  - **Outfit set slot:** **top + bottom + shoes as ONE unlockable full set** (the "FULL SET" in DON's reference sheet). Each set is one whole-character skin prefab, which fits the existing `SkinDefinition.visualPrefab` + `motorcycleFit` system. Minimal new code.
- **Male / Female toggle** in the wardrobe. Each set has a male and a female version.
- Locked items show "Collect [relic] to unlock" (or "Complete [landmark] puzzle", whichever DON picks; see open questions).
- **Data-driven:** each hat and each outfit set is its own ScriptableObject (like `RelicDefinition`), holding name, icon, slot, gender, unlocking relic (dropdown/reference), and either the hat prefab plus a position/rotation/scale offset, or the outfit prefab/material. Swapping a design later must take minutes in the Inspector with no code changes.

## Outfit sets (from DON's reference sheet)
| Set | Male | Female |
|---|---|---|
| Default (STI uniform) | polo, navy pants, ID lanyard | blouse, navy pleated skirt, ID lanyard |
| Barong Tagalog / Filipiniana | barong + black slacks | Filipiniana/baro't saya, red skirt |
| Farmer | white shirt, red neckerchief, brown shorts, sandals | same top, brown skirt, sandals |
| Festival | red/gold top, festive pants | colorful layered festival dress |
| Traditional Warrior | embroidered top, red/black pants | warrior top + wrap skirt |
| Modern Street | hoodie, cargo pants, sneakers | crop jacket, cargo pants, sneakers |

**The art is the bottleneck, not the code:** 6 sets x 2 genders = 12 rigged characters, and each must run, jump, slide and ride the motorcycle without clipping. To cut it down:
- Where the body shape matches, **reuse one base mesh per gender and swap only the texture/material** (most male sets). Only skirts and gowns need their own female meshes.
- Priority: **both Default sets + 3-4 sets each** first. Add the rest after the survey if time allows.
- OPEN: where the 3D models come from (already made by the team, or still to be made). Ask DON.

## Existing code to build on
- `Assets/MalolosRush/Scripts/SkinDefinition.cs`: current skins are whole-character (`visualPrefab` + `motorcycleFit`). Keep it working and don't break existing save keys.
- `SkinShop.cs`, `SkinEntryUI.cs`, `UI/GameplaySkin.cs`, `Art/PowerUps/MotorcycleGameplay/Scripts/PlayerSkinController.cs`, `Art/PowerUps/MotorcycleSkins/Scripts/RiderSkinBinding.cs`
- Relics: `Scripts/RelicManager.cs`, `Scripts/RelicDefinition.cs`, `Scripts/RelicPickup.cs`, `Scripts/RelicToastUI.cs`, `UI/RelicsScreen.cs`. Definitions are in `Art/Relics/Definitions/`, and each already has a written story description.
- Menu: `UI/MenuScreen.cs` (base class for screens), `UI/MainMenuHome.cs`, `UI/MenuProgress.cs`, `MainMenuManager.cs`. The UI is built in code (see the "Malolos Rush > UI Preview" editor tool).

## Draft relic -> unlock mapping (OLD draft from before the outfit-set change; remap to hats + the sets above with DON)
| Relic (relicId) | Unlock | Slot |
|---|---|---|
| malolos_flyover_sign | Bull cap | Hat |
| sti_student_id | STI school uniform (polo + slacks) | Outfit |
| malolos_cathedral_bell | Salakot | Hat |
| casa_real_printing_block | Camisa de chino + dark trousers | Outfit |
| kababaihan_petition | Baro't saya-inspired colors | Outfit |
| saint_elizabeth_heritage_key | Buri hat | Hat |
| malolos_congress_medal | Barong Tagalog + black slacks | Outfit |
| barasoain_republic_scroll | Katipunan red bandana | Hat |

## Album concept (proposed, NOT yet confirmed by DON)
**"Lumang Album ng Malolos"**: a vintage scrapbook (old paper, photo corners, tape, sepia, handwritten-style labels).
- **Overview page:** a Malolos map with a pin per landmark and progress on each (e.g. "Barasoain 6/9"). Tapping a pin opens that landmark's spread.
- **Landmark spread:**
  - Left page: a **puzzle** of the landmark photo (proposed 3x3 = 9 pieces). Missing pieces show as faint outlined slots.
  - Right page: the **history**, blurred/sealed until the puzzle is complete. Then it shows the story, a date stamp (e.g. "Setyembre 15, 1898") and a fun fact. Reuse the relic descriptions.
  - On completion: pieces snap together, the photo goes from sepia to full color, a stamp animates in, and a reward banner shows (e.g. "Unlocked: Barong Tagalog!").
- **Piece sources (proposed):** puzzle pieces spawn during runs near their landmark, and collecting a relic gives a bonus piece.
- Adviser's idea: completing the puzzle (e.g. Barasoain) unlocks the skin item.

## Open questions for DON (ask before building)
1. Vintage scrapbook style OK, or a different style?
2. Pieces found during runs near each landmark, or only from relics?
3. Is 3x3 (9 pieces) per landmark OK?
4. Does completing a puzzle unlock the skin, or does the relic unlock it directly? (Pick one so the two systems don't overlap.)
5. Any changes to the mapping table?
6. DON needs to supply **landmark photos** for the puzzles (his own Malolos photos preferred).

## Schedule
- Oct 20-21: history album screen + puzzle
- Oct 22-24: hats + outfit sets + male/female toggle + wardrobe menu + unlock wiring
- Oct 25: feature freeze, bug fixing
- Oct 26-28: build + survey
