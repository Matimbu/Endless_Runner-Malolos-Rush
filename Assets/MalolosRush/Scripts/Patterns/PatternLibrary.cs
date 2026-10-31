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

    static readonly PCell O = PCell.Open, L = PCell.Low, H = PCell.High, W = PCell.Wall, P = PCell.Pit, B = PCell.Band, C = PCell.Cover;

    static List<PatternDef> all;
    public static List<PatternDef> All => all ??= Build();

    static List<PatternDef> Build() => new List<PatternDef>
    {
        // 1. one jumpable hazard in the middle, then a plain wall in one lane: pick a side
        new PatternDef { name = "Easy Choice", tier = 1, demand = 1, zoneMask = Everywhere, cooldownMeters = 260f,
            actions = "jump or dodge the centre hazard, then step round a wall",
            rows = new[] { new PRow(O, L, O, 0f), new PRow(W, O, O, 1.7f) } },

        // 2. a full-width jumpable row, then a full-width slide row: jump, land, duck
        new PatternDef { name = "Jump and Slide", tier = 2, demand = 2, zoneMask = Everywhere, cooldownMeters = 320f, mirrorable = false,
            actions = "jump across the whole road, land, then slide under",
            rows = new[] { new PRow(L, L, L, 0f, 1, true), new PRow(H, H, H, 1.6f, 1, true) } },

        // 3. walls that swap sides: two quick lane changes
        new PatternDef { name = "Zigzag", tier = 2, demand = 2, zoneMask = Everywhere, cooldownMeters = 300f, allowMoving = true,
            actions = "left lane, then right lane, then left lane again",
            rows = new[] { new PRow(O, W, W, 0f), new PRow(W, W, O, 1.2f), new PRow(O, W, W, 1.2f) } },

        // 4. a jumpable pothole tile the runner can see coming: the coin arc shows where to jump
        new PatternDef { name = "Pothole Surprise", tier = 2, demand = 1, zoneMask = Everywhere, cooldownMeters = 420f,
            actions = "jump the marked pothole (or steer round); hitting it only stumbles",
            rows = new[] { new PRow(O, P, O, 0f, 1, true), new PRow(O, O, O, 1.3f) } },

        // 5. safe middle route versus a coin trail down the left lane that asks for jump, slide, jump
        new PatternDef { name = "Relic Temptation", tier = 3, demand = 3, zoneMask = Everywhere, cooldownMeters = 700f, relicPrize = true,
            actions = "stay in the safe middle, or take the left lane: jump, slide, jump for the prize",
            rows = new[] { new PRow(L, O, O, 0f, 0, true), new PRow(H, O, W, 1.35f, 0, true), new PRow(L, W, O, 1.35f, 0, true) } },

        // 6. open lanes, a coin trail, room for a power-up
        new PatternDef { name = "Breather", tier = 1, demand = 0, breather = true, zoneMask = Everywhere, cooldownMeters = 0f,
            actions = "collect",
            rows = new[] { new PRow(O, O, O, 0f, 1), new PRow(O, O, O, 1.1f, 1), new PRow(O, O, O, 1.1f, 1) } },

        // 7. HELD (not enabled in zone 0 yet): cones and barriers with a clear exit at every row
        new PatternDef { name = "Roadworks Escape", tier = 3, demand = 3, zoneMask = Z0 | Z1 | Z2, cooldownMeters = 600f, enabled = false,
            actions = "weave through the roadworks: left, centre, right exits",
            rows = new[] { new PRow(L, W, O, 0f), new PRow(O, L, W, 1.3f), new PRow(W, O, L, 1.3f) } },

        // 8. HELD: the marching band covers two lanes; one lane is always open
        new PatternDef { name = "Fiesta Street", tier = 3, demand = 3, zoneMask = OldTown, cooldownMeters = 650f, enabled = false,
            actions = "the band blocks two lanes: switch to the open lane, then a small jump",
            rows = new[] { new PRow(B, C, O, 0f), new PRow(O, O, L, 1.6f) } },
    };
}
