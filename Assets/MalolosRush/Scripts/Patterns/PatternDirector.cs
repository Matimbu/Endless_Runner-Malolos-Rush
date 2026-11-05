using System;
using System.Collections.Generic;

/// <summary>
/// Picks and sequences obstacle patterns (28 Oct 2026). No Unity types, so it can be simulated for thousands of metres in the Editor.
/// One call to Next() = one row for RoadSpawner to place; the row says how long (seconds) until the next call.
/// Rules: tier follows distance; never the same pattern twice running; per-pattern cooldown in metres; heavy patterns are followed by a breather;
/// every gap is widened until PatternValidator proves the runner can get from the previous row to the next from any lane.
/// </summary>
public sealed class PatternDirector
{
    public struct Palette
    {
        public bool low, high, wall, pit, band, vehicles, parked;
        public bool Has(PCell k) => k == PCell.Open || k == PCell.Cover
            || (k == PCell.Low && (low || pit)) || (k == PCell.High && high) || (k == PCell.Wall && wall)
            || (k == PCell.Pit && pit) || (k == PCell.Band && band)
            || (k == PCell.Column && parked) || (k == PCell.Traffic && vehicles);
    }

    public struct Row
    {
        public PRow cells;
        public float gapAfterSec;      // time until the next row
        public bool moving;            // side-lane Walls may be vehicles in this row
        public bool relicPrize;        // last row of a relic-prize pattern
        public string pattern;         // null on rest rows
        public bool last;
    }

    public static readonly float[] TierFromMeters = { 0f, 150f, 400f, 800f, 1400f };   // tier 1..5

    readonly System.Random rng;
    readonly List<PatternDef> library;
    readonly PatternValidator.Timings tm;
    readonly Queue<Row> queue = new Queue<Row>();
    readonly Dictionary<string, float> lastUsedAt = new Dictionary<string, float>();
    PRow? lastObstacle;                // the last row that held anything
    float sinceObstacle = 99f;         // seconds since that row
    string lastPattern;
    int lastDemand;

    /// <summary>3 Nov (Public Market): multiplies the rest between encounters (and the pull of breathers). 1 = as before; below 1 = a busier road.</summary>
    public float RestScale = 1f;
    public int EncountersStarted { get; private set; }
    public string CurrentPattern { get; private set; }
    public readonly Dictionary<string, int> Counts = new Dictionary<string, int>();

    public PatternDirector(int seed, PatternValidator.Timings timings, List<PatternDef> patterns = null)
    {
        rng = new System.Random(seed); tm = timings; library = patterns ?? PatternLibrary.All;
    }

    public static int TierFor(float runMeters)
    {
        int t = 1;
        for (int i = 1; i < TierFromMeters.Length; i++) if (runMeters >= TierFromMeters[i]) t = i + 1;
        return t;
    }

    static float RestSeconds(int tier) => tier <= 1 ? 2.8f : tier == 2 ? 2.4f : tier == 3 ? 2.1f : tier == 4 ? 1.8f : 1.6f;
    // 3 Nov (DON's spawning guide, MacArthur first): reaction windows 1.8-2.3 / 1.5-1.9 / 1.2-1.6 / 1.0-1.4 s once the +-12% jitter is applied
    static float RestSeconds(int tier, int zone) => PatternLibrary.IsMacArthur(zone)
        ? (tier <= 1 ? 2.05f : tier == 2 ? 1.7f : tier == 3 ? 1.4f : tier == 4 ? 1.2f : 1.1f)
        : PatternLibrary.IsTown(zone)   // Phase 2: a little calmer than the highway, room to see the heritage street
        ? (tier <= 1 ? 2.3f : tier == 2 ? 1.9f : tier == 3 ? 1.6f : tier == 4 ? 1.4f : 1.25f)
        : RestSeconds(tier);

    /// <summary>The row after the one Next() just returned, when it is already planned (a pattern's next row). False = a rest row comes next.</summary>
    public bool PeekNext(out Row row)
    {
        if (queue.Count > 0) { row = queue.Peek(); return true; }
        row = default; return false;
    }
    static float Closure(float speed, bool moving) => moving ? speed / (speed + 8f) : 1f;

    /// <summary>After a corner, a zone change or a revive: forget the encounter in progress (the new road starts clear).</summary>
    public void AbortEncounter() { queue.Clear(); lastObstacle = null; sinceObstacle = 99f; }

    public Row Next(float runMeters, float speed, int zone, Palette palette)
    {
        if (queue.Count == 0) Fill(runMeters, speed, zone, palette);
        var row = queue.Dequeue();
        if (!row.cells.IsEmpty) { lastObstacle = row.cells; sinceObstacle = row.gapAfterSec; }
        else sinceObstacle += row.gapAfterSec;
        return row;
    }

    void Fill(float runMeters, float speed, int zone, Palette palette)
    {
        int tier = TierFor(runMeters);
        bool needBreather = lastDemand >= 3;
        var candidates = new List<PatternDef>();
        foreach (var p in library)
        {
            if (!p.enabled || (p.zoneMask & (1u << zone)) == 0 || p.tier > tier) continue;
            if (needBreather != p.breather && needBreather) continue;
            if (EncountersStarted == 0 && p.breather) continue;      // the very first thing in a run is a hazard to read, never an empty stretch
            if (p.name == lastPattern) continue;
            if (lastUsedAt.TryGetValue(p.name, out float at) && runMeters - at < p.cooldownMeters) continue;
            bool ok = true;
            foreach (var row in p.rows) for (int i = 0; i < 3 && ok; i++) if (!palette.Has(row[i])) ok = false;
            if (ok) candidates.Add(p);
        }
        if (candidates.Count == 0) candidates.Add(BreatherFallback(zone));

        // weights: newest tier a little more likely; breather only when asked for or nothing else is free
        PatternDef pick = null; double total = 0;
        var w = new double[candidates.Count];
        for (int i = 0; i < candidates.Count; i++) { w[i] = candidates[i].breather ? .8 * RestScale : (candidates[i].tier == tier ? 1.6 : 1.0); total += w[i]; }
        double roll = rng.NextDouble() * total;
        for (int i = 0; i < candidates.Count; i++) { roll -= w[i]; if (roll <= 0) { pick = candidates[i]; break; } }
        pick = pick ?? candidates[candidates.Count - 1];

        bool mirror = pick.mirrorable && rng.Next(2) == 0;
        var rows = new PRow[pick.rows.Length];
        for (int i = 0; i < rows.Length; i++) rows[i] = mirror ? pick.rows[i].Mirrored() : pick.rows[i];
        // MacArthur: the left lane is always live oncoming traffic, so moving vehicles come in from tier 2 (DON 3 Nov)
        bool moving = pick.allowMoving && tier >= (PatternLibrary.IsMacArthur(zone) ? 2 : 4) && palette.vehicles;
        float v = Math.Max(8f, speed) * 1.08f;                 // a margin: speed keeps rising while rows are still planned
        float closure = Closure(v, moving || pick.allowMoving && palette.vehicles);

        // widen every internal gap to what the runner needs (never below the designed gap)
        for (int i = 1; i < rows.Length; i++)
            rows[i].gapSec = Math.Max(rows[i].gapSec, PatternValidator.RequiredGap(rows[i - 1], rows[i], tm, closure) * 1.15f);

        // the rest between encounters: designed rest, widened until the first row is passable from wherever the last one left the runner
        float rest = RestSeconds(tier, zone) * RestScale * (.88f + (float)rng.NextDouble() * .24f);
        if (pick.breather) rest = Math.Max(rest, 1.2f);
        if (lastObstacle.HasValue)
        {
            float need = PatternValidator.RequiredGap(lastObstacle, rows[0], tm, closure) * 1.15f;
            rest = Math.Max(rest, need - sinceObstacle - .6f);
        }
        rest = Math.Max(rest, .8f * Math.Min(1f, RestScale / .55f));   // a busy road (market) may rest a little less; the validator gap above still holds
        if (EncountersStarted == 0) rest = .8f;                  // the spawner already leaves a long runway at the start of a run
        const float tail = .6f;     // last pattern row -> the rest row

        // belt and braces: prove the whole thing, else fall back to a breather
        if (!PatternValidator.Solvable(lastObstacle, sinceObstacle + rest, rows, tm, closure, out _, out _))
        {
            pick = BreatherFallback(zone); rows = (PRow[])pick.rows.Clone();
        }

        // queue: one empty rest row, then the pattern rows. gapAfter of a row = the next row's gap
        queue.Enqueue(new Row { cells = new PRow(PCell.Open, PCell.Open, PCell.Open, 0f), gapAfterSec = rest, pattern = null });
        for (int i = 0; i < rows.Length; i++)
        {
            bool last = i == rows.Length - 1;
            queue.Enqueue(new Row
            {
                cells = rows[i], gapAfterSec = last ? tail : rows[i + 1].gapSec, moving = moving, pattern = pick.name,
                last = last, relicPrize = last && pick.relicPrize,
            });
        }
        lastPattern = pick.name; lastDemand = pick.demand; lastUsedAt[pick.name] = runMeters;
        EncountersStarted++; CurrentPattern = pick.name;
        Counts[pick.name] = (Counts.TryGetValue(pick.name, out int n) ? n : 0) + 1;
    }

    PatternDef BreatherFallback(int zone)
    {
        foreach (var p in library) if (p.breather && p.enabled && (p.zoneMask & (1u << zone)) != 0) return p;
        foreach (var p in library) if (p.breather) return p;
        return new PatternDef { name = "Breather", breather = true, rows = new[] { new PRow(PCell.Open, PCell.Open, PCell.Open, 0f, 1), new PRow(PCell.Open, PCell.Open, PCell.Open, 1.1f, 1) } };
    }
}
