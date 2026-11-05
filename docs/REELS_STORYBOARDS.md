# Heritage Reels - storyboards (2 Nov 2026, Claude)

Facts come from REELS_LANDMARK_RESEARCH.md (only OK facts in captions). Shots use the existing reel format
(`HeritageReelDefinition`: preset, duration, dateCard, caption, historic, tint; max 30 s). Presets available today:
WideEstablish, DollyIn, Pullback, DetailCloseUp, HeroOrbit.

---

## Reel 1: Bautista House - "Rizal Was Here"  (reelId `bautista_house`, ~27.5 s, cinematic ON)

Mood: warm documentary -> candle-lit night -> sudden cold red -> back to bright today.
Malolos anchor: shot 9 (still standing in Kamestisuhan) + shot 8 (Republic office).
Note: not called "secret visit". No source says the meeting was secret.

| # | Preset | Time | Era | Picture | Date card | Caption | Tint |
|---|---|---|---|---|---|---|---|
| 1 | WideEstablish | 3.0 s | Today | Street level like DON's Street View: tricycle parked, wires, the long facade. | TODAY - MALOLOS | "You've probably walked past this house." | none |
| 2 | DetailCloseUp (tilt up) | 3.0 s | Today | Slow tilt up to one caryatid face between the windows. | | "Look up. Those women are holding up the roof." | none |
| 3 | DollyIn | 3.0 s | historic | Same facade, fresh paint, masons on bamboo scaffold setting a caryatid. | 1877 | "They're called caryatids. Very rare on a Filipino colonial house." | warm sepia .25 |
| 4 | DetailCloseUp (cutaway) | 3.5 s | historic | Front wall goes see-through: thick bent hardwood posts (haligi) carry the upper floor. | | "Plot twist: the stone walls don't hold the house up. Hardwood posts do." | sepia .25 |
| 5 | DollyIn | 3.0 s | historic | Night. A kalesa stops at the arched door; one figure in a dark coat steps out. | JUNE 1892 | "One night in June 1892, a guest arrived." | blue night .35 |
| 6 | HeroOrbit (25 deg) | 4.0 s | historic | Candle-lit caida. Men around a table, papers. Stand-in labeled RIZAL. | | "Jose Rizal. He came to talk about his new group, La Liga Filipina." | candle amber .3 |
| 7 | DetailCloseUp | 2.5 s | historic | Hard cut. Caryatid face in shadow, red light. | JULY 1892 | "Days later, Rizal was arrested and exiled to Dapitan." | dark red .45 |
| 8 | WideEstablish | 2.5 s | historic | Daytime, clerks with ledgers going in and out. Upper floor plainer, like the old photo on the marker. | 1898 - 1899 | "Then the Republic ran a whole department from here: the Secretaria de Fomento." | sepia .2 |
| 9 | Pullback | 3.0 s | Today | Start tight on the city marker under the kalachuchi tree, pull back to the house and street. | TODAY | "It's still here. Kamestisuhan, Malolos. Read the marker." | none |

End title: **RIZAL WAS HERE**
End caption: "Don Jose Bautista House, Kamestisuhan, Malolos. Still a family house-museum."
Source line: "Sources: City of Malolos marker 'Secretaria de Fomento' (2014); Bluprint (Bautista & Santos houses); Inquirer Lifestyle."
Model: `Blender Projects/Malolos Rush Assets/Town_Assets/BautistaHouse_v01_claude_version` (house + separate kalachuchi tree; marker,
urn pier, gate, pavilion, red-baluster wall included). Not in Unity yet.
historicalReviewRequired: ON until checked with the Bautista family / NHCP marker.

**What we need**
- Reel-only Bautista House model (Rounded Style 03), facade with 4 caryatids. A cutaway version for shot 4 (front wall
  fades to 20% alpha, posts visible).
- Props: kalesa (we have one), bamboo scaffold, table + candles + papers, ledgers.
- Stand-ins: masons, Rizal (dark coat), 2-3 Bulakeno hosts, clerks.
- Photos from DON: caryatid close-up, the caida painting of the 1892 meeting, ground floor posts if visible, the
  front door at night if possible.

**Captions we chose NOT to use (CHECK only):** "only house in the country with caryatids", "27 June 1892", "party
house of the 1890s", "talked to the 21 women here".

---

## New reel type: MYTH vs FACT ("Mandela Effect" reels)

The idea: the reel plays the version everybody "remembers" with full confidence, then the picture **glitches**,
rewinds, and replays the true version. The player feels the same jolt as a Mandela Effect: "wait, I was taught that!"

### Format (15-20 s)
1. **The myth (5-6 s).** Played straight and confident, normal colours. Caption: the myth as people say it.
2. **Glitch (1 s).** Screen tear + VHS rewind, a red **MYTH?** stamp slams on.
3. **Rewind (1 s).** The last shots play backwards fast.
4. **The fact (6-8 s).** Same place, corrected scene. Green **FACT** stamp.
5. **Malolos anchor + source card (2-3 s).**

New player features needed (small, all in HeritageReelPlayer): per-shot `glitch` transition, `stamp` overlay
(MYTH?/FACT), `reverse` playback of the previous shot. No new screen needed. These reels sit on the same REELS shelf
with a "MYTH vs FACT" badge.

### First 5 myth reels (all from the research doc)
| # | Myth (what people say) | Twist (the fact) | Malolos anchor | Main source |
|---|---|---|---|---|
| M1 | "Malolos was the first republic in Asia." | It was the first **constitutional** republic in Asia. Lanfang (Borneo, 1777) and Formosa (1895) came earlier. | Barasoain, where the constitution was made. | Manila Bulletin "Asia's first republic" (2022); Wikipedia First Philippine Republic |
| M2 | "Aguinaldo planted the Kalayaan tree." | Sources call that a misconception. The tree was there already. It witnessed the revolutionaries and survived the 1899 fire. | Cathedral yard, still alive. | Inquirer "Century-old trees mute witnesses to history"; tree marker (1975) |
| M3 | "Barasoain means 'baras ng suwail' (place of the defiant)." | The name comes from Barasoain, a town in Navarre, Spain. | Barasoain Church. | Wikipedia Barasoain Church (citing parish history) |
| M4 | "Everyone agreed on separating church and state." | It was a tie, then it passed by just one vote. | Barasoain, Malolos Congress. | Aguilar 2015, Southeast Asian Studies (Kyoto) |
| M5 | "Heritage buildings are always protected." | Casa Real was demolished in 1965 for a gas station. Citizens sued and rebuilt it in 1980. | Casa Real, Malolos. | Casa Real heritage write-up + Filipinas Heritage Library record (add 2nd source) |

M4 and M5 bend the strict "myth" idea a little: they're common assumptions, not famous myths. They still give the
same "weh?" reaction. For the defense, frame the series as "**common misconceptions**", which is accurate for all five.

### Defense tip
Before captions go in, confirm each fact against its source and keep the citation in the reel asset (`sourceUrls`,
`sourceNotes`). If anyone challenges a "fact" reel, the citation is already in the game.

---

## Reel 2: Barasoain - "Born by One Vote"  (reelId `barasoain`, 29.9 s) - BUILT 2 Nov as outside shots (see HERITAGE_REELS_STATUS.md); interior pending

Today's reel (29.5 s) is a straight timeline: Congress -> Calderon draft -> promulgation -> oath. v2 keeps the same stage,
model (`ReelModels/barasoain`) and stand-in delegates, but rebuilds the story around the WEH hooks.
Malolos anchors: shot 1 (200-peso bill church), shot 7 (Barasoain convent = university), shot 9 (still standing).

| # | Preset | Time | Era | Picture | Date card | Caption | Tint | Fact status |
|---|---|---|---|---|---|---|---|---|
| 1 | WideEstablish | 3.0 | Today | Facade from the plaza, busy street. | TODAY - MALOLOS | "You've seen this church. It's on the 200-peso bill." | none | OK |
| 2 | DollyIn | 2.5 | historic | Push to the door, colours drain to sepia. | 1898 | "But what happened inside?" | sepia | - |
| 3 | SideTracking | 4.0 | historic | Delegates walking in. | SEPT 15, 1898 | "Filipino delegates met here to write the country's constitution." | warm | OK |
| 4 | OverShoulder | 3.5 | historic | Over Aguinaldo's stand-in toward one delegate (Mabini). | | "Plot twist: Aguinaldo's own adviser, Apolinario Mabini, said Congress had no right to write one." | cool grey | OK |
| 5 | LowAngleTableau | 4.5 | historic | Delegates split in two groups. | LATE 1898 | "The hardest question: should church and state be separate? The vote... was a tie." | tense red | OK (tie: Aguilar 2015) |
| 6 | DetailCloseUp | 3.0 | historic | Close on one delegate raising a hand. | | "They voted again. Separation won by ONE vote." | gold flash | OK (count "26-25" left out) |
| 7 | WideEstablish | 3.0 | historic | The convent beside the church. | OCT 19, 1898 | "And the convent next door? It became a Filipino-run university." | warm | OK |
| 8 | LowAngleTableau | 4.0 | historic | Oath tableau. | JAN 23, 1899 | "Here, Aguinaldo took his oath. The First Philippine Republic was born." | gold | OK |
| 9 | Pullback | 2.4 | Today | Pull back to the whole church and plaza. | TODAY | "Not Asia's first republic, but its first constitutional one. Still standing in Malolos." | none | OK (defense-safe wording) |

End title: **BORN BY ONE VOTE**
Source line: "Sources: Aguilar (2015) Southeast Asian Studies, Kyoto Univ.; Barasoain Church parish history; Wikipedia (Malolos Congress, Universidad Literaria)."
Left out (CHECK only): the 25,000-person celebration (one source), the "26 vs 25" count, "Academia Militar" in the convent.

**Questions for DON before building**
1. Replace the current Barasoain story with this one, or keep the old one and add this as a second reel?
2. Does the Barasoain reel model include the convent? If not, shot 7 needs it (photo of the convent/museum side).
3. Interior photo of the nave (the 200-peso interior view) if we want the vote shots inside instead of on the plaza.
