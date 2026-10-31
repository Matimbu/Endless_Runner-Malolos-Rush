# Heritage Reels - status (28 Oct 2026, Claude)

Real-time Museum reels, one shared player. Reels play ONLY from the Album: REELS shelf (`HeritageReelsScreen`) and the Barasoain card's WATCH STORY. Watching costs nothing and changes no progress.

Code: `Scripts/HeritageReels/` (Definition, Library, Player), `Scripts/UI/HeritageReelsScreen.cs`, `Editor/HeritageReelAssetBuilder*.cs` (create assets; never overwrite unless asked). Data: `UI/Resources/HeritageReels/Reel_*.asset` (hand-editable). Sources and REVIEW notes are stored in each asset (`sourceUrls`, `sourceNotes`).

## Reels (16) - all first-pass, stand-ins/game models, all flagged `historicalReviewRequired`
| Reel ID | Length | Unlock rule |
|---|---|---|
| barasoain | 20 s | Album story (set + quiz) |
| malolos_congress_delegates | 12 s | Barasoain story |
| pedro_paterno | 10 s | Barasoain story |
| casa_real | 14 s | Casa Real story |
| malolos_cathedral | 14 s | Cathedral story |
| women_of_malolos | 14 s | Women of Malolos story |
| heneral_luna | 9 s | Own skin SK_HeneralLuna_M (model pending, stays locked) |
| presidential_outfit | 9 s | Own SK_Presidential_M |
| katipunero | 9 s | Own Skin_Katipunero |
| singkaban_outfit | 9 s | Open (test skin is owned by default) |
| singkaban_powerup | 7 s | Collect power-up `Ambulance` (Singkaban parade) |
| karatig | 9 s | Open (no "seen Karatig" data exists) |
| inipit | 7 s | Collect `CobraEnergyDrink` (or upgraded) |
| ensaymada | 7 s | Collect `CoinMagnet` (or upgraded) |
| old_malolos_house | 12 s | Ledger stop containing "Outer Road" visited |
| old_malolos_stone_house | 10 s | same |

## Not built (no item in the registry yet)
General MacArthur (no skin; check Douglas vs Arthur Jr. first), STI College (modern campus), Marcelo H. del Pilar and Santa Isabel (no world placement), Salakot Shield / Fiesta band / Kalesa power-up reels.

## Polish list
Skins play the default (running) animation - need idle/pose; stand-in people are capsules (need Rounded Style 03 characters, approval gate); no audio; Ensaymada/Inipit need cutaway; Karatig material very chrome; landmark cameras framed by a size formula (tune per landmark); Cathedral/Ensaymada captions need real cited facts; replace Wikipedia-level sources with NHCP / Official Gazette; phone layout checked only for Barasoain.

## 28 Oct update: Barasoain story + cinematic tools
- Barasoain is now a 7-shot, 29.5 s story: TODAY -> 1898 time-shift -> Sept 15 1898 (Congress convenes) -> Dec 1898 (Calderon draft approved) -> Jan 21 1899 (Aguinaldo promulgates) -> Jan 23 1899 (Paterno administers oath; Aguinaldo President) -> "Often called the first constitutional republic in Asia."
- Sources (Wikipedia citing Kalaw 1927 / Guevara 1972 / Tucker 2009, plus the NHCP and Official Gazette links) are in the asset's sourceNotes/sourceUrls. NHCP and Official Gazette pages returned HTTP 403 to the fetch tool, so the facts are NOT yet checked against them. historicalReviewRequired stays on. Jan 21 vs 22 conflict is recorded.
- New per-reel flag `cinematic` (letterbox bars slide in, soft vignette) and per-shot `tint` (colour grade). Other reels are unchanged; set `cinematic` on them to opt in.
- Re-apply the story: Tools > Malolos Rush > Heritage Reels > Apply Barasoain Story (5 acts). Edits shots/sources only; actors and stage stay.
- Kalesa reel and the admin PIN (1234, Settings) exist; admin unlocks all reels for testing.

## 28 Oct update 2: a different story and mood per reel
All 16 other reels now have their own 16-22 s sourced story, camera language and colour grade (Tools > Malolos Rush > Heritage Reels > Apply Stories To All Other Reels; code in Editor/HeritageReelStoriesAll.cs). Moods: Congress tense/hopeful, Paterno diplomat portrait, Women of Malolos quiet defiance, Casa Real ink-red urgency, Cathedral solemn, Luna fierce then tragic (dark red), Katipunero secret night-green, Presidential triumphant gold, Singkaban festive bright (outfit and power-up), Inipit/Ensaymada warm food macro, Kalesa nostalgic, Karatig everyday bright, the two houses documentary.
Sources are secondary (Wikipedia, travel/food/heritage pages, EO 173, Diocese of Malolos); NHCP and Official Gazette were unreachable (HTTP 403). Every reel keeps historicalReviewRequired. Conflicts left out on purpose: petitioner counts, Rizal letter place, Casa Real building date, Inipit original baker, Ensaymada dates, Paterno PM start day, Luna death circumstances.
