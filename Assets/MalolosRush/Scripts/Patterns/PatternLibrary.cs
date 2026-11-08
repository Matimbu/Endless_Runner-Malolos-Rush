using System.Collections.Generic;

/// <summary>
/// The authored obstacle patterns (28 Oct 2026). Each one is a short choreography, not a random mix: what the runner does, in which lane,
/// how long between rows. Gaps here are the DESIGNED gaps; PatternDirector widens any gap the validator says is too tight for the speed.
/// Highway zones are 0 (STI College) .. 2 (Paseo); 3..6 are the old-town heritage zones; 7 (Old Malolos) keeps its own hand-authored props.
/// </summary>
public static class PatternLibrary
{
    const uint Z0 = 1u << 0, Z1 = 1u << 1, Z2 = 1u << 2, OldTown = (1u << 3) | (1u << 4) | (1u << 5) | (1u << 6);
    const uint Everywhere = Z0 | Z1 | Z2 | OldTown;
    /// <summary>3 Nov: MacArthur Highway = zone 0 (STI College) and zone 1 (Malolos Flyover approach). Phase 1 of DON's spawning guide is here only.</summary>
    public const uint MacArthur = Z0 | Z1;
    public static bool IsMacArthur(int zone) => zone >= 0 && zone < 32 && (MacArthur & (1u << zone)) != 0;
    /// <summary>3 Nov, Phase 2: Casa Real (4), Cathedral (5), Bahay Paaralan (6). DON: Paseo (2) into Barasoain (3) is perfect and Old Malolos (7) is his - none touched.</summary>
    // 8 Nov (DON: "still too empty"): Paseo del Congreso (2) joins the town pattern set; Barasoain (3) keeps its showcase stretch as it was
    // 8 Nov: Barasoain (3) too (DON: "yes Barasoain too"); its showcase NoSpawn strip still stays clear
    // 8 Nov: the outer road (zone 7, after the Old Malolos street hands back to the town profile) had no patterns at all, so it ran empty for 600 m.
    // Old Malolos street itself still uses its own authored sets (legacy picker), which never read this mask.
    public const uint Town = (1u << 2) | (1u << 3) | (1u << 4) | (1u << 5) | (1u << 6) | (1u << 7);
    public static bool IsTown(int zone) => zone >= 0 && zone < 32 && (Town & (1u << zone)) != 0;

    /// <summary>3 Nov (Public Market): a virtual zone id (8) the market profile hands to the director (ZoneProfile.directorZoneOverride). Only the market patterns carry this bit.</summary>
    public const uint Market = 1u << 8;

    static readonly PCell O = PCell.Open, L = PCell.Low, H = PCell.High, W = PCell.Wall, P = PCell.Pit, B = PCell.Band, C = PCell.Cover,
        K = PCell.Column, T = PCell.Traffic;

    static List<PatternDef> all;
    public static List<PatternDef> All => all ??= Build();

    static List<PatternDef> Build() => new List<PatternDef>
    {
        // 1. one jumpable hazard in the middle, then a plain wall in one lane: pick a side
        new PatternDef { name = "Easy Choice", tier = 1, demand = 1, zoneMask = Everywhere, cooldownMeters = 260f, weight = .5f,
            actions = "jump or dodge the centre hazard, then step round a wall",
            rows = new[] { new PRow(O, L, O, 0f), new PRow(W, O, O, 1.7f) } },

        // 2. a full-width jumpable row, then a full-width slide row: jump, land, duck
        new PatternDef { name = "Jump and Slide", tier = 3, demand = 2, zoneMask = Everywhere, cooldownMeters = 320f, mirrorable = false,
            actions = "jump across the whole road, land, then slide under",
            rows = new[] { new PRow(L, L, L, 0f, 1, true), new PRow(H, H, H, 1.6f, 1, true) } },

        // 3. walls that swap sides: two quick lane changes
        new PatternDef { name = "Zigzag", tier = 2, demand = 2, zoneMask = Everywhere, cooldownMeters = 300f, allowMoving = true,
            actions = "left lane, then right lane, then left lane again",
            rows = new[] { new PRow(O, W, W, 0f), new PRow(W, W, O, 1.2f), new PRow(O, W, W, 1.2f) } },

        // 4. a jumpable pothole tile the runner can see coming: the coin arc shows where to jump
        new PatternDef { name = "Pothole Surprise", tier = 2, demand = 1, zoneMask = Everywhere, cooldownMeters = 1500f,   // 7 Nov: potholes are rare
            actions = "jump the marked pothole (or steer round); hitting it only stumbles",
            rows = new[] { new PRow(O, P, O, 0f, 1, true), new PRow(O, O, O, 1.3f) } },

        // 5. safe middle route versus a coin trail down the left lane that asks for jump, slide, jump
        new PatternDef { name = "Relic Temptation", tier = 3, demand = 3, zoneMask = Everywhere, cooldownMeters = 700f, relicPrize = true,
            actions = "stay in the open middle, or take the left lane: jump, slide, jump for the prize",
            rows = new[] { new PRow(L, O, O, 0f, 0, true), new PRow(H, O, O, 1.35f, 0, true), new PRow(L, O, O, 1.35f, 0, true) } },

        // 6. open lanes, a coin trail, room for a power-up
        new PatternDef { name = "Breather", tier = 1, demand = 0, breather = true, zoneMask = Everywhere & ~MacArthur & ~Town, cooldownMeters = 0f,
            actions = "collect",
            rows = new[] { new PRow(O, O, O, 0f, 1), new PRow(O, O, O, 1.1f, 1), new PRow(O, O, O, 1.1f, 1) } },

        // 7. HELD (not enabled in zone 0 yet): cones and barriers with a clear exit at every row
        new PatternDef { name = "Roadworks Escape", tier = 3, demand = 3, zoneMask = MacArthur, cooldownMeters = 600f, construction = true,
            actions = "weave through the roadworks: left, centre, right exits",
            rows = new[] { new PRow(L, W, O, 0f), new PRow(O, L, W, 1.3f), new PRow(W, O, L, 1.3f) } },

        // 8. EXCLUDED (DON 7 Nov): the marching band is never a gameplay hazard. Kept here, disabled, for the record
        new PatternDef { name = "Fiesta Street", tier = 3, demand = 3, zoneMask = OldTown, cooldownMeters = 650f, enabled = false,
            actions = "the band blocks two lanes: switch to the open lane, then a small jump",
            rows = new[] { new PRow(B, C, O, 0f), new PRow(O, O, L, 1.6f) } },

        // ---- MacArthur Highway, Phase 1 (3 Nov 2026, DON's spawning guide). Left lane = oncoming traffic, so T only ever sits on the left
        // (patterns using T are not mirrorable). K = a jam column of stopped jeepneys / e-jeeps / rare bus.

        // 9. a jam column on one side, a cone barrier to hop in the middle: read the queue, jump for the arc
        new PatternDef { name = "Jeepney Queue", tier = 1, demand = 1, zoneMask = MacArthur, cooldownMeters = 260f, weight = .5f,
            actions = "run beside the stopped jeepneys, jump the centre barrier for the coin arc (or take the open side)",
            rows = new[] { new PRow(K, O, O, 0f, 1), new PRow(K, L, O, 1.1f, 1, true), new PRow(K, O, O, 1.1f, 2) } },

        // 10. cones move the open lane across the road; the coin line curves through each gap
        new PatternDef { name = "Cone Weave", tier = 1, demand = 2, zoneMask = MacArthur, cooldownMeters = 300f,
            actions = "follow the gap: left, centre, right (or hop the cones)",
            rows = new[] { new PRow(O, L, L, 0f, 0), new PRow(L, O, L, 1.1f, 1), new PRow(L, L, O, 1.1f, 2) } },

        // 11. a run of barriers down the middle at jump rhythm, each with its coin arc
        new PatternDef { name = "Jump Rhythm", tier = 2, demand = 2, zoneMask = MacArthur, cooldownMeters = 360f, mirrorable = false,
            actions = "jump, jump, jump down the centre (sides stay open)",
            rows = new[] { new PRow(O, L, O, 0f, 1, true), new PRow(O, L, O, 1.0f, 1, true), new PRow(O, L, O, 1.0f, 1, true) } },

        // 12. slide the scaffolding, then step across before a wall
        new PatternDef { name = "Scaffold Slide", tier = 2, demand = 2, zoneMask = MacArthur, cooldownMeters = 420f, construction = true,
            actions = "slide under the scaffolding, then move left",
            rows = new[] { new PRow(O, H, O, 0f, 1, true), new PRow(O, O, W, 1.3f, 0) } },

        // 13. oncoming e-jeep on the left, stopped queue on the right: the centre is the read, with a hop in it
        new PatternDef { name = "Oncoming Squeeze", tier = 1, demand = 2, zoneMask = MacArthur, cooldownMeters = 380f, mirrorable = false, allowMoving = true,
            actions = "stay in the centre between the oncoming e-jeep and the queue, jump the barrier",
            rows = new[] { new PRow(T, O, K, 0f, 1), new PRow(O, L, K, 1.4f, 1, true), new PRow(O, O, K, 1.1f, 1) } },

        // 14. safe centre with a few coins, or the risky side: jump, slide, jump for the long trail
        new PatternDef { name = "Bus Stop Choice", tier = 2, demand = 2, zoneMask = MacArthur, cooldownMeters = 520f, construction = true,
            actions = "safe: the open centre. Bold: the right lane, jump, slide, jump for more coins",
            rows = new[] { new PRow(K, O, L, 0f, 2, true), new PRow(K, O, H, 1.3f, 2, true), new PRow(K, O, L, 1.3f, 2, true) } },

        // 15. jump, switch, slide
        new PatternDef { name = "Mixed Action", tier = 3, demand = 3, zoneMask = MacArthur, cooldownMeters = 480f, construction = true,
            actions = "jump the centre barrier, move left, slide under (or step back to the centre)",
            rows = new[] { new PRow(O, L, O, 0f, 1, true), new PRow(O, W, W, 1.3f, 0), new PRow(H, O, O, 1.3f, 0, true) } },

        // 16. MacArthur's breather: a parked queue at the side as scenery, a coin curve across the open road
        new PatternDef { name = "Highway Recovery", tier = 1, demand = 0, breather = true, zoneMask = MacArthur, cooldownMeters = 0f,
            actions = "collect",
            rows = new[] { new PRow(K, O, O, 0f, 1), new PRow(K, O, O, 1.0f, 2) } },

        // ---- Town streets, Phase 2 (3 Nov 2026): Casa Real, Cathedral, Bahay Paaralan. Karatigs and tricycles; left lane oncoming.

        // 17. stopped Karatigs along one side, a hop in the middle
        new PatternDef { name = "Karatig Queue", tier = 1, demand = 1, zoneMask = Town, cooldownMeters = 650f, weight = .5f,   // DON 3 Nov: fewer Karatigs
            actions = "run beside the waiting Karatigs, hop the centre obstacle for the arc",
            rows = new[] { new PRow(K, O, O, 0f, 1), new PRow(K, L, O, 1.2f, 1, true), new PRow(K, O, O, 1.2f, 2) } },

        // 18. stalls and barriers move the open lane across the street, coins curve through
        new PatternDef { name = "Fiesta Stalls", tier = 1, demand = 2, zoneMask = Town, cooldownMeters = 320f,
            actions = "follow the gap between the stalls: right, centre, left (or hop them)",
            rows = new[] { new PRow(L, L, O, 0f, 2), new PRow(L, O, L, 1.2f, 1), new PRow(O, L, L, 1.2f, 0) } },

        // 19. slide under the arch or scaffolding, then step aside
        new PatternDef { name = "Arch Slide", tier = 2, demand = 2, zoneMask = Town, cooldownMeters = 900f,   // 7 Nov: the Singkaban arch is a rare encounter
            actions = "slide under the arch, then move right",
            rows = new[] { new PRow(O, H, O, 0f, 1, true), new PRow(W, O, O, 1.4f, 2) } },

        // 20. an oncoming tricycle or Karatig on the left, waiting Karatigs on the right: the centre, with a hop
        new PatternDef { name = "Tricycle Squeeze", tier = 1, demand = 2, zoneMask = Town, cooldownMeters = 650f, mirrorable = false, allowMoving = true,
            actions = "hold the centre between the oncoming tricycle and the queue, hop the obstacle",
            rows = new[] { new PRow(T, O, K, 0f, 1), new PRow(O, L, K, 1.5f, 1, true), new PRow(O, O, K, 1.2f, 1) } },

        // 21. the town breather: open street and a coin curve (no parked Karatig: DON wants fewer)
        new PatternDef { name = "Town Recovery", tier = 1, demand = 0, breather = true, zoneMask = Town, cooldownMeters = 0f,
            actions = "collect, look at the street",
            rows = new[] { new PRow(O, O, O, 0f, 1), new PRow(O, O, O, 1.1f, 2), new PRow(O, O, O, 1.1f, 2) } },
        // ---- Public Market (3 Nov 2026, DON's market brief). Static obstacles only: no moving traffic yet. A wall row never holds a jump or slide item.
        // Rows are separate encounters, each with a recovery gap the validator widens for the speed. Coins: arcs over crates, low trails under slides,
        // a guide trail through the open lane, and a recovery line after each demanding row.

        // PM_P01 a stall on one side, then a crate ahead in the middle; reward the clear lane, then a short jump arc
        new PatternDef { name = "Stall Alley", tier = 1, demand = 1, zoneMask = Market, cooldownMeters = 90f,
            actions = "pass the stall on the open side, hop the crate for the coin arc",
            rows = new[] { new PRow(W, O, O, 0f, 2), new PRow(O, L, O, 1.2f, 1, true), new PRow(O, O, O, 1.0f, 1) } },

        // PM_P02 the signature: slide under a full-width clothes rack, collect, then jump a crate
        new PatternDef { name = "Clothes Line", tier = 3, demand = 2, zoneMask = Market, cooldownMeters = 110f, mirrorable = false,
            actions = "slide under the clothes, collect the recovery coins, jump the crate",
            rows = new[] { new PRow(H, H, H, 0f, 1, true), new PRow(O, O, O, 1.3f, 1), new PRow(O, L, O, 1.5f, 1, true) } },

        // PM_P03 umbrellas over two lanes (slide, or take the open lane); a tricycle comes in a later, separate row
        new PatternDef { name = "Umbrella Squeeze", tier = 2, demand = 2, zoneMask = Market, cooldownMeters = 130f,
            actions = "slide under the umbrellas or use the open lane, then dodge the tricycle",
            rows = new[] { new PRow(H, H, O, 0f, 1, true), new PRow(O, O, O, 1.3f, 1), new PRow(O, O, W, 1.4f, 0) } },

        // PM_P04 carts on alternating sides, then a bamboo-pole jump; the coins curve through the open lane
        new PatternDef { name = "Cart Zigzag", tier = 2, demand = 3, zoneMask = Market, cooldownMeters = 170f,
            actions = "left cart, right cart, then hop the poles",
            rows = new[] { new PRow(W, O, O, 0f, 2), new PRow(O, O, W, 1.2f, 0), new PRow(O, L, O, 1.2f, 1, true), new PRow(O, O, O, 1.0f, 1) } },

        // PM_P05 loose produce on an otherwise easy line: a light breather
        new PatternDef { name = "Fruit Spill", tier = 1, demand = 1, zoneMask = Market, cooldownMeters = 100f, enabled = false,   // 7 Nov: produce trip hazards are excluded
            actions = "jump the spilled produce (or steer round); a hit only stumbles",
            rows = new[] { new PRow(O, P, O, 0f, 1, true), new PRow(O, O, O, 1.3f, 1) } },

        // PM_P07 crates one after the other with arcs and a recovery between
        new PatternDef { name = "Crate Rewards", tier = 2, demand = 2, zoneMask = Market, cooldownMeters = 120f,
            actions = "hop the middle crates for the arc, then the one on the side",
            rows = new[] { new PRow(O, L, O, 0f, 1, true), new PRow(O, O, O, 1.2f, 0), new PRow(L, O, O, 1.3f, 0, true) } },

        // 3 Nov (DON: "after an obstacle another one is coming - it's a busy public market"): longer chains. Every gap is widened by the validator for the speed.
        new PatternDef { name = "Busy Stalls", tier = 2, demand = 3, zoneMask = Market, cooldownMeters = 150f,
            actions = "stall, crate, cart, duck: one after another, each with a lane to take",
            rows = new[] { new PRow(W, O, O, 0f, 2), new PRow(O, L, O, 1.0f, 1, true), new PRow(O, O, W, 1.0f, 0), new PRow(O, H, O, 1.0f, 1, true), new PRow(L, O, O, 1.0f, 0, true) } },

        new PatternDef { name = "Crate Run", tier = 1, demand = 2, zoneMask = Market, cooldownMeters = 130f,
            actions = "hop the crates as they come, left, middle, right",
            rows = new[] { new PRow(L, O, O, 0f, 0, true), new PRow(O, L, O, 1.0f, 1, true), new PRow(O, O, L, 1.0f, 2, true), new PRow(O, L, O, 1.0f, 1, true) } },

        new PatternDef { name = "Racks And Carts", tier = 3, demand = 3, zoneMask = Market, cooldownMeters = 170f, mirrorable = false,
            actions = "slide the clothes rack, step round the cart, hop the crate",
            rows = new[] { new PRow(H, H, H, 0f, 1, true), new PRow(W, O, O, 1.0f, 2), new PRow(O, O, O, 0.9f, 1), new PRow(O, L, O, 1.0f, 1, true), new PRow(O, O, W, 1.0f, 0) } },

        // PM_P08 clear market run: no hazards, a gently curving coin line, vendors beside the road
        new PatternDef { name = "Clear Market Run", tier = 1, demand = 0, breather = true, zoneMask = Market, cooldownMeters = 0f,
            actions = "collect, look at the stalls",
            rows = new[] { new PRow(O, O, O, 0f, 1), new PRow(O, O, O, 1.1f, 2), new PRow(O, O, O, 1.1f, 1) } },

        // ---- 7 Nov 2026 overhaul (DON's master brief). MacArthur: left = oncoming, right = slower same-way traffic, centre never holds a vehicle.
        // None of these is mirrorable (a mirror would reverse the traffic directions).

        // a. same-way jeepney ahead on the right: overtake it from the centre
        new PatternDef { name = "Overtake", tier = 1, demand = 1, zoneMask = MacArthur, cooldownMeters = 300f, mirrorable = false, allowMoving = true,
            actions = "pass the slow jeepney on the right, stay centre for the coins",
            rows = new[] { new PRow(O, O, T, 0f, 1), new PRow(O, O, O, 1.2f, 1) } },

        // b. the brief's highway challenge: oncoming left, a hop in the centre, same-way traffic right
        new PatternDef { name = "Highway Stagger", tier = 2, demand = 2, zoneMask = MacArthur, cooldownMeters = 380f, mirrorable = false, allowMoving = true,
            actions = "dodge the oncoming jeep, hop the centre barrier, keep clear of the jeep on the right",
            rows = new[] { new PRow(T, O, O, 0f, 1), new PRow(O, L, O, 1.2f, 1, true), new PRow(O, O, T, 1.2f, 1) } },

        // c. three-lane challenge (mid difficulty and up, spaced 250-450 m): traffic both sides, the way through is the centre jump
        new PatternDef { name = "Traffic Gauntlet", tier = 3, demand = 3, zoneMask = MacArthur, cooldownMeters = 450f, mirrorable = false, allowMoving = true,
            actions = "traffic on both sides: jump the centre barrier between them",
            rows = new[] { new PRow(O, O, O, 0f, 1), new PRow(T, L, T, 1.1f, 1, true), new PRow(O, O, O, 1.3f, 1) } },

        // d. heritage streets: an oncoming Karatig, then a same-way one, staggered (Karatigs and tricycles only)
        new PatternDef { name = "Karatig Stagger", tier = 1, demand = 1, zoneMask = Town, cooldownMeters = 420f, mirrorable = false, allowMoving = true,
            actions = "step off the left for the oncoming Karatig, then pass the slow one on the right",
            rows = new[] { new PRow(T, O, O, 0f, 1), new PRow(O, O, T, 1.4f, 1), new PRow(O, O, O, 1.2f, 1) } },

        // ---- 8 Nov 2026 (DON played it twice: "too empty, too easy to dodge"). Busy patterns: most rows take two lanes, traffic and barriers together.
        // Favoured by weight 2.2; the single-obstacle openers drop to 0.5. Every row still has a way through and the validator widens any tight gap.

        // e. oncoming on the left, parked on the right, barriers to hop in the centre: a corridor
        new PatternDef { name = "Rush Hour", tier = 1, demand = 2, zoneMask = MacArthur, cooldownMeters = 220f, mirrorable = false, allowMoving = true, weight = 2.2f,
            actions = "oncoming jeep left, parked jeeps right: hop the centre barriers",
            rows = new[] { new PRow(T, O, K, 0f, 1), new PRow(O, L, K, 1.1f, 1, true), new PRow(T, O, K, 1.1f, 1), new PRow(O, L, K, 1.1f, 1, true) } },

        // f. traffic both sides with the centre open, then a barrier there: jump or squeeze
        new PatternDef { name = "Double Traffic", tier = 1, demand = 2, zoneMask = MacArthur, cooldownMeters = 240f, mirrorable = false, allowMoving = true, weight = 2.2f,
            actions = "stay centre between the oncoming and the slow jeep, then hop the barrier",
            rows = new[] { new PRow(T, O, T, 0f, 1), new PRow(O, L, O, 1.1f, 1, true), new PRow(T, O, T, 1.2f, 1) } },

        // g. two barriers per row, the gap moves: follow the coins
        new PatternDef { name = "Barrier Slalom", tier = 1, demand = 2, zoneMask = MacArthur | Town, cooldownMeters = 220f, weight = 2.2f,
            actions = "two lanes barred each row: switch to the open lane (or jump)",
            rows = new[] { new PRow(L, L, O, 0f, 2), new PRow(O, L, L, 1.1f, 0), new PRow(L, O, L, 1.1f, 1), new PRow(L, L, O, 1.1f, 2) } },

        // h. traffic weaving: oncoming, then a same-way jeep with a barrier beside it, twice
        new PatternDef { name = "Traffic Weave", tier = 2, demand = 3, zoneMask = MacArthur, cooldownMeters = 300f, mirrorable = false, allowMoving = true, weight = 2.2f,
            actions = "dodge the oncoming jeep, hop the barrier beside the slow jeep, again",
            rows = new[] { new PRow(T, O, O, 0f, 1), new PRow(O, L, T, 1.0f, 1, true), new PRow(T, O, O, 1.0f, 1), new PRow(O, L, T, 1.0f, 1, true) } },

        // i. parked queue on the left, slow traffic on the right, barriers in the middle
        new PatternDef { name = "Jeepney Wall", tier = 2, demand = 2, zoneMask = MacArthur, cooldownMeters = 300f, mirrorable = false, allowMoving = true, weight = 2.2f,
            actions = "parked jeeps left, slow jeep right: hop down the centre",
            rows = new[] { new PRow(K, L, O, 0f, 1, true), new PRow(K, O, T, 1.1f, 1), new PRow(K, L, O, 1.1f, 1, true) } },

        // j. heritage streets: oncoming Karatig, waiting Karatigs, barriers
        new PatternDef { name = "Karatig Rush", tier = 1, demand = 2, zoneMask = Town, cooldownMeters = 260f, mirrorable = false, allowMoving = true, weight = 2.2f,
            actions = "oncoming Karatig left, waiting Karatigs right: hop the centre barriers",
            rows = new[] { new PRow(T, O, K, 0f, 1), new PRow(O, L, K, 1.2f, 1, true), new PRow(T, O, K, 1.2f, 1) } },

        new PatternDef { name = "Karatig Squeeze", tier = 2, demand = 2, zoneMask = Town, cooldownMeters = 300f, mirrorable = false, allowMoving = true, weight = 2.2f,
            actions = "Karatigs both ways, the centre is yours, hop the barrier",
            rows = new[] { new PRow(T, O, T, 0f, 1), new PRow(O, L, O, 1.2f, 1, true), new PRow(T, O, T, 1.2f, 1) } },

        // ---- 8 Nov 2026: DON's Old Malolos wave sets (26 Oct, OldMalolosObstacleBuilder), rebuilt for every zone from that zone's OWN obstacles:
        // walls = parked jeeps / Karatigs / market carts and stalls, slide = scaffolding / Singkaban arch / clothes racks, jump = barriers / Pabalat / crates.
        // "Duck and Weave" is DON's favourite: boxed in by walls, slide under the middle, hop, then dodge.

        new PatternDef { name = "Duck and Weave", tier = 3, demand = 3, zoneMask = Town | Market, cooldownMeters = 260f, mixedWallRow = true, weight = 2.5f,
            actions = "walls both sides: slide under the middle, hop the next one, then dodge the block in the centre",
            rows = new[] { new PRow(W, H, W, 0f, 1, true), new PRow(O, L, O, 1.2f, 1, true), new PRow(O, W, O, 1.2f, 0) } },

        new PatternDef { name = "Duck and Weave Roadworks", tier = 3, demand = 3, zoneMask = MacArthur, cooldownMeters = 300f, mixedWallRow = true, construction = true, weight = 2.5f,
            actions = "parked jeeps both sides: slide under the scaffolding, hop the barrier, then step round the centre block",
            rows = new[] { new PRow(K, H, K, 0f, 1, true), new PRow(O, L, O, 1.2f, 1, true), new PRow(O, W, O, 1.2f, 0) } },

        new PatternDef { name = "Pinch", tier = 1, demand = 2, zoneMask = MacArthur | Town | Market, cooldownMeters = 200f, weight = 2f,
            actions = "blocked on both sides: keep to the middle, then hop the centre obstacle",
            rows = new[] { new PRow(W, O, W, 0f, 1), new PRow(O, L, O, 1.4f, 1, true) } },

        new PatternDef { name = "Wall Choice", tier = 2, demand = 2, zoneMask = MacArthur | Town | Market, cooldownMeters = 240f, weight = 1.6f,
            actions = "two lanes walled: take the open side, then cross to the other",
            rows = new[] { new PRow(W, W, O, 0f, 2), new PRow(O, W, W, 1.3f, 0) } },

        new PatternDef { name = "High-Low Gate", tier = 3, demand = 3, zoneMask = Town | Market, cooldownMeters = 320f, weight = 2f, mirrorable = false,
            actions = "a jump-slide-jump gate, then a slide-jump-slide gate: read each lane",
            rows = new[] { new PRow(L, H, L, 0f, 1, true), new PRow(H, L, H, 1.5f, 1, true) } },

        new PatternDef { name = "Zig-Zag Sweep", tier = 1, demand = 2, zoneMask = MacArthur | Town | Market, cooldownMeters = 220f, weight = 1.6f,
            actions = "one block per row, sweeping across: left, centre, right",
            rows = new[] { new PRow(W, O, O, 0f, 1), new PRow(O, W, O, 1.0f, 2), new PRow(O, O, W, 1.0f, 1) } },

        // ---- 8 Nov 2026 (DON: "boring to look at, make it fun"): MacArthur had no slide obstacle outside road works. DON's Singkaban arch
        // (Obs_OB_SingkabanArch_Game; "Malolos has a festival month to month") is the slide there now. Every row asks for something in the centre.

        new PatternDef { name = "Singkaban Duck", tier = 1, demand = 2, zoneMask = MacArthur, cooldownMeters = 240f, mirrorable = false, allowMoving = true, weight = 2.5f,
            actions = "oncoming jeep left: slide under the Singkaban arch in the centre, then hop the barrier",
            rows = new[] { new PRow(T, H, O, 0f, 1, true), new PRow(O, L, O, 1.2f, 1, true) } },

        new PatternDef { name = "Singkaban Street", tier = 2, demand = 2, zoneMask = MacArthur, cooldownMeters = 280f, mirrorable = false, allowMoving = true, weight = 2.5f,
            actions = "slide the arch beside the slow jeep, dodge the oncoming one, slide again past the parked jeeps",
            rows = new[] { new PRow(O, H, T, 0f, 1, true), new PRow(T, O, O, 1.1f, 1), new PRow(O, H, K, 1.1f, 1, true) } },

        new PatternDef { name = "Duck and Weave Highway", tier = 3, demand = 3, zoneMask = MacArthur, cooldownMeters = 300f, mixedWallRow = true, mirrorable = false,
            allowMoving = true, weight = 2.5f,
            actions = "parked jeeps both sides: slide under the Singkaban arch, hop the barrier, then hold the centre between the jeeps",
            rows = new[] { new PRow(K, H, K, 0f, 1, true), new PRow(O, L, O, 1.2f, 1, true), new PRow(T, O, T, 1.2f, 1) } },

    };
}
