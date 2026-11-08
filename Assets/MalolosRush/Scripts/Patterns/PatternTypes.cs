using System;

/// <summary>
/// Obstacle pattern vocabulary (DON, 28 Oct 2026). A pattern is a short authored choreography of rows across the three lanes.
/// Cells say what a lane holds in that row, never a specific prefab: RoadSpawner maps each kind to what the current zone really
/// has (low jumpable, slide-under, tall, trip hazard, band), and a pattern is skipped where the zone lacks a kind it needs.
/// </summary>
public enum PCell : byte
{
    Open,   // nothing
    Low,    // jump it (or steer round)
    High,   // slide under it (or steer round)
    Wall,   // tall: steer round (a vehicle in the side lanes when moving traffic is allowed)
    Pit,    // a marked trip hazard (pothole tile, barricade): jump it. Hit = stumble, not a crash
    Band,   // the two-lane marching band: spawned in this side lane, its body also covers the centre lane
    Cover,  // blocked by a neighbouring Band; nothing is spawned here
    // 3 Nov 2026 (MacArthur Phase 1)
    Column, // stopped vehicles in this lane. Consecutive Column rows in one lane are one jam column (random gaps) reaching from the first to the last
    Traffic,// a moving vehicle: oncoming in the left lane (always the incoming lane), same-way in the right. Never authored in the centre
}

[Serializable]
public struct PRow
{
    public PCell l, c, r;
    /// <summary>Designed time since the previous row (seconds). The director widens it where the validator needs more.</summary>
    public float gapSec;
    /// <summary>-1 none, else the lane (0 left, 1 centre, 2 right) that carries a coin line from this row to the next.</summary>
    public sbyte coinLane;
    /// <summary>The coin line arcs over a Low/Pit and runs under a High in that lane.</summary>
    public bool coinArc;

    public PRow(PCell l, PCell c, PCell r, float gapSec, int coinLane = -1, bool coinArc = false)
    { this.l = l; this.c = c; this.r = r; this.gapSec = gapSec; this.coinLane = (sbyte)coinLane; this.coinArc = coinArc; }

    public PCell this[int lane] => lane == 0 ? l : lane == 1 ? c : r;
    public bool IsEmpty => l == PCell.Open && c == PCell.Open && r == PCell.Open;
    public PRow Mirrored() => new PRow(r, c, l, gapSec, coinLane < 0 ? -1 : 2 - coinLane, coinArc);
}

public sealed class PatternDef
{
    public string name;
    public int tier = 1;               // 1 easiest .. 5
    public int demand = 1;             // 0 breather, 1 light .. 4 heavy; a demand of 3+ is always followed by a breather
    public uint zoneMask;              // bit n = zone index n
    public bool enabled = true;        // false = built and validated, but held back until the zone is signed off
    public bool mirrorable = true;
    public float cooldownMeters = 300f;
    public bool allowMoving;           // side-lane Walls may become oncoming / same-way vehicles
    public bool relicPrize;            // ends with the rare prize (a relic piece if a set is open here, else a coin burst)
    public bool breather;
    public string actions;             // intended player actions, for the report
    public PRow[] rows;
    /// <summary>7 Nov: a road-works stretch. Only these patterns may use construction hazards (scaffolding, excavation, worker props).</summary>
    public bool construction;
    /// <summary>8 Nov: selection weight (1 = normal). DON wants busy roads, so the two-lane patterns are favoured over single-obstacle ones.</summary>
    public float weight = 1f;
    /// <summary>8 Nov: DON's Old Malolos "Duck and Weave" style: a row may hold walls beside a slide-under or jump (the walls box you in,
    /// the centre is the way through). Without it the spawner drops jump/slide items that stand beside a wall.</summary>
    public bool mixedWallRow;

    public bool Needs(PCell kind)
    {
        foreach (var row in rows) for (int i = 0; i < 3; i++) if (row[i] == kind) return true;
        return false;
    }

    /// <summary>7 Nov: a row with something in all three lanes (a three-lane challenge: the way through is a jump or a slide).</summary>
    public static bool IsFullRow(PRow r) => r.l != PCell.Open && r.c != PCell.Open && r.r != PCell.Open;
    public bool HasFullRow
    {
        get { foreach (var row in rows) if (IsFullRow(row)) return true; return false; }
    }
}
