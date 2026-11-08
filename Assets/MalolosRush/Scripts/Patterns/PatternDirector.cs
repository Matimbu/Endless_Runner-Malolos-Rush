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
        /// <summary>7 Nov: the zone has construction hazards (only construction patterns may use them).</summary>
        public bool construction;
        // 7 Nov: a Low cell needs a real jump obstacle. Before, it fell back to a pothole, so heritage streets without crates filled up with potholes.
        public bool Has(PCell k) => k == PCell.Open || k == PCell.Cover
            || (k == PCell.Low && low) || (k == PCell.High && high) || (k == PCell.Wall && wall)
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
        public bool construction;      // 7 Nov: this row belongs to a road-works pattern
        public bool mixedWallRow;      // 8 Nov: walls may stand beside this row's jump/slide items (Duck and Weave)
    }

    // 7 Nov (DON's brief): EARLY 0-1,000 m = tiers 1-2, MID 1,000-3,000 m = tiers 3-4, LATE 3,000 m+ = tier 5. Total run distance, never reset by a lap.
    public static readonly float[] TierFromMeters = { 0f, 500f, 1000f, 2000f, 3000f };   // tier 1..5
    public const int MidTier = 3;
    /// <summary>Three-lane challenges are spaced 250-450 m apart (an eligibility cooldown, not a promise).</summary>
    public const float ThreeLaneGapMin = 250f, ThreeLaneGapMax = 450f;
    /// <summary>Seconds of clear running after a demanding pattern (demand 3 or a three-lane row).</summary>
    public const float RecoveryMin = 1.5f, RecoveryMax = 2.0f;

    readonly System.Random rng;
    readonly List<PatternDef> library;
    readonly PatternValidator.Timings tm;
    readonly Queue<Row> queue = new Queue<Row>();
    readonly Dictionary<string, float> lastUsedAt = new Dictionary<string, float>();
    PRow? lastObstacle;                // the last row that held anything
    float sinceObstacle = 99f;         // seconds since that row
    string lastPattern;
    int lastDemand;
    bool lastWasHard;
    float nextThreeLaneAt = -1f;
    readonly List<string> recent = new List<string>();   // the last few patterns: avoided while something else is free
    const int RecentMemory = 3;
    bool easyNext = true;               // a run (and a revive) opens with an easy pattern

    /// <summary>3 Nov (Public Market): multiplies the rest between encounters (and the pull of breathers). 1 = as before; below 1 = a busier road.</summary>
    public float RestScale = 1f;
    public int EncountersStarted { get; private set; }
    public int AmbientTraffic { get; private set; }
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
    // 8 Nov (DON played it: "the gap of everything is too big, too boring"): shorter rests on MacArthur and the heritage streets.
    // Every gap is still widened until the validator proves it passable, and hard chunks still get their 1.5-2 s recovery.
    static float RestSeconds(int tier, int zone) => PatternLibrary.IsMacArthur(zone)
        ? (tier <= 1 ? 1.35f : tier == 2 ? 1.15f : tier == 3 ? 1.0f : tier == 4 ? .9f : .85f)
        : PatternLibrary.IsTown(zone)
        ? (tier <= 1 ? 1.5f : tier == 2 ? 1.3f : tier == 3 ? 1.15f : tier == 4 ? 1.0f : .95f)
        : RestSeconds(tier);

    /// <summary>8 Nov (DON: "at least have moving cars or Karatigs incoming to me"): share of the rests between patterns that carry an
    /// oncoming vehicle in the left lane (jeepneys on MacArthur, Karatigs and tricycles in town). Each one is validated with the pattern after it.</summary>
    public float AmbientOncomingChance = .85f;

    /// <summary>The row after the one Next() just returned, when it is already planned (a pattern's next row). False = a rest row comes next.</summary>
    public bool PeekNext(out Row row)
    {
        if (queue.Count > 0) { row = queue.Peek(); return true; }
        row = default; return false;
    }

    /// <summary>8 Nov: a row further ahead in the queue (0 = the same as PeekNext). False when it is not planned yet.</summary>
    public bool PeekNext(int ahead, out Row row)
    {
        int i = 0;
        foreach (var r in queue) { if (i == ahead) { row = r; return true; } i++; }
        row = default; return false;
    }
    static float Closure(float speed, bool moving) => moving ? speed / (speed + 8f) : 1f;

    /// <summary>After a corner, a zone change or a revive: forget the encounter in progress (the new road starts clear).</summary>
    public void AbortEncounter() { queue.Clear(); lastObstacle = null; sinceObstacle = 99f; }

    /// <summary>7 Nov: after a revive. The road ahead is cleared by the spawner; the next pattern is an easy one, then the tier for the
    /// total distance returns (the run distance is never reset).</summary>
    /// <summary>8 Nov: after a corner into a short street (Casa Real, Jacinto): the next encounter starts after a short rest.</summary>
    public void QuickStart() { quickNext = true; }
    bool quickNext;
    const float QuickStartRest = .35f;

    public void RecoverAfterRevive() { AbortEncounter(); easyNext = true; lastDemand = 0; lastWasHard = false; }

    /// <summary>True while the next encounter will be an easy opener (start of a run or after a revive).</summary>
    public bool EasyNext => easyNext;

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
        // 8 Nov (DON: "fix zone 6 more"): on the busy roads (town streets and the market, RestScale < 1) a demanding pattern is followed by
        // its 1.5-2 s recovery rest only, not ALSO a whole empty breather pattern (that left ~110 m without an obstacle in the market).
        // Breathers are not picked at random there either; BreatherFallback still covers "nothing else fits".
        bool busyRoad = RestScale < .99f;
        bool needBreather = lastDemand >= 3 && !busyRoad;
        var candidates = new List<PatternDef>();
        foreach (var p in library)
        {
            if (!p.enabled || (p.zoneMask & (1u << zone)) == 0 || p.tier > tier) continue;
            if (needBreather != p.breather && needBreather) continue;
            if (busyRoad && p.breather) continue;
            if (EncountersStarted == 0 && p.breather) continue;      // the very first thing in a run is a hazard to read, never an empty stretch
            if (p.name == lastPattern && !easyNext) continue;   // an opener may repeat the only easy pattern (right after a revive)
            // an opener (run start, revive) ignores cooldowns: an easy pattern must be available right then
            if (!easyNext && lastUsedAt.TryGetValue(p.name, out float at) && runMeters - at < p.cooldownMeters) continue;
            // 7 Nov: three-lane rows only from MID difficulty, and spaced 250-450 m apart
            if (p.HasFullRow && (tier < MidTier || runMeters < nextThreeLaneAt)) continue;
            if (p.construction && !palette.construction) continue;
            if (easyNext && (p.breather || p.tier > 1 || p.demand > 1 || p.HasFullRow)) continue;   // opener: one easy hazard to read
            bool ok = true;
            // 8 Nov: a road-works pattern also has the zone's construction items (scaffolding to slide, excavation, road-work barriers)
            var pp = palette;
            if (p.construction && palette.construction) { pp.high = true; pp.low = true; pp.pit = true; }
            foreach (var row in p.rows) for (int i = 0; i < 3 && ok; i++) if (!pp.Has(row[i])) ok = false;
            if (ok) candidates.Add(p);
        }
        // a zone with no easy opener (some market/town palettes): drop the opener rule rather than run breathers forever
        if (candidates.Count == 0 && easyNext) { easyNext = false; Fill(runMeters, speed, zone, palette); return; }
        // 7 Nov: anti-repetition beyond "not twice running": skip the last few patterns while anything else is free
        if (candidates.Count > 1)
        {
            var fresh = candidates.FindAll(c => !recent.Contains(c.name));
            if (fresh.Count > 0) candidates = fresh;
        }
        if (candidates.Count == 0) candidates.Add(BreatherFallback(zone));

        // weights: newest tier a little more likely; breather only when asked for or nothing else is free
        PatternDef pick = null; double total = 0;
        var w = new double[candidates.Count];
        for (int i = 0; i < candidates.Count; i++)
        {
            w[i] = (candidates[i].breather ? .8 * RestScale : (candidates[i].tier == tier ? 1.6 : 1.0)) * Math.Max(.05f, candidates[i].weight);
            // 8 Nov (DON: "boring to look at"): a pattern that never puts anything in the centre lets the runner just hold the middle.
            // Those stay possible (traffic-only overtakes), but much rarer.
            if (!candidates[i].breather && !TouchesCentre(candidates[i])) w[i] *= CentreFreeWeight;
            // 8 Nov (DON: "this road isn't construction"): road-works patterns stay possible on MacArthur but rare
            if (candidates[i].construction && PatternLibrary.IsMacArthur(zone)) w[i] *= RoadworksWeight;
            // 8 Nov (DON: "our priority is a decision-making lane, not empty open lanes"): patterns whose rows block two lanes (one way
            // through, or a jump / slide / dodge choice) are favoured; rows that leave two lanes wide open are picked less
            if (!candidates[i].breather) w[i] *= DecisionWeight(candidates[i]);
            total += w[i];
        }
        double roll = rng.NextDouble() * total;
        for (int i = 0; i < candidates.Count; i++) { roll -= w[i]; if (roll <= 0) { pick = candidates[i]; break; } }
        pick = pick ?? candidates[candidates.Count - 1];

        // 7 Nov: never mirror moving traffic (left = oncoming, right = same-way; a mirror would reverse them)
        bool mirror = pick.mirrorable && !pick.Needs(PCell.Traffic) && rng.Next(2) == 0;
        var rows = new PRow[pick.rows.Length];
        for (int i = 0; i < rows.Length; i++) rows[i] = mirror ? pick.rows[i].Mirrored() : pick.rows[i];
        // MacArthur: the left lane is always live oncoming traffic, so moving vehicles come in from tier 2 (DON 3 Nov)
        bool moving = pick.allowMoving && palette.vehicles;   // 8 Nov: moving traffic from the first metre (was tier 2 on MacArthur, tier 4 in town)
        float v = Math.Max(8f, speed) * 1.08f;                 // a margin: speed keeps rising while rows are still planned
        bool dressed = DressMacArthur(rows, zone, palette, pick, v);
        bool injected = InjectOncoming(rows, zone, palette, pick, v) || dressed;
        float closure = Closure(v, moving || injected || pick.allowMoving && palette.vehicles);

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
        // 7 Nov: 1.5-2 s of clear running after a hard chunk (scales with speed because it is in seconds)
        if (lastWasHard) rest = Math.Max(rest, RecoveryMin + (float)rng.NextDouble() * (RecoveryMax - RecoveryMin));
        // short street: no long empty start (the 20 m corner runway came first; nothing behind the runner after a corner, so the validator
        // has no earlier row to separate from). 8 Nov zone 6 pass: .8 -> .35 s, the loop streets are only 60-120 m long
        if (quickNext) { rest = Math.Min(rest, QuickStartRest); quickNext = false; }
        const float tail = .6f;     // last pattern row -> the rest row

        // belt and braces: prove the whole thing, else fall back to a breather
        if (!PatternValidator.Solvable(lastObstacle, sinceObstacle + rest, rows, tm, closure, out _, out _))
        {
            pick = BreatherFallback(zone); rows = (PRow[])pick.rows.Clone();
        }

        // queue: one empty rest row, then the pattern rows. gapAfter of a row = the next row's gap
        // 8 Nov: an oncoming vehicle in the rest before the pattern (half-way through it), kept only when the validator proves the whole
        // thing passable from wherever the last pattern left the runner, at the closing speed of the oncoming vehicle
        // 8 Nov (DON, second play: "still too empty"): oncoming on the left, a slow same-way vehicle on the right, or from tier 2 both at once
        // (the centre stays open). Tried in random order; the first that validates is used.
        PRow? ambientRow = null;
        if (palette.vehicles && EncountersStarted > 0 && !pick.breather && rest >= .9f && rng.NextDouble() < AmbientOncomingChance)
        {
            // 8 Nov (DON: "a decision-making lane, not empty open lanes"): two-lane traffic is tried first (oncoming left + slow jeep right, or on
            // MacArthur oncoming left + a parked jeep at the curb: hold the centre), single vehicles only when no pair validates
            var pairs = new List<PRow> { new PRow(PCell.Traffic, PCell.Open, PCell.Traffic, 0f) };
            if (PatternLibrary.IsMacArthur(zone) && palette.parked) pairs.Add(new PRow(PCell.Traffic, PCell.Open, PCell.Column, 0f));
            var singles = new List<PRow> { new PRow(PCell.Traffic, PCell.Open, PCell.Open, 0f), new PRow(PCell.Open, PCell.Open, PCell.Traffic, 0f) };
            Shuffle(pairs); Shuffle(singles);
            var options = new List<PRow>(pairs); options.AddRange(singles);
            float cl = Closure(v, true);
            foreach (var opt in options)
            {
                if ((opt.l == PCell.Traffic && rows[0].l == PCell.Traffic) || (opt.r == PCell.Traffic && rows[0].r == PCell.Traffic)) continue;
                if (opt.r == PCell.Column && rows[0].r == PCell.Column) continue;   // never joined onto a parked column
                var chain = new PRow[rows.Length + 1];
                chain[0] = opt;
                for (int i = 0; i < rows.Length; i++) chain[i + 1] = rows[i];
                chain[1].gapSec = rest * .5f;
                // the chain, and the pattern's first row from EVERY lane the traffic leaves open (no need to guess the right lane early)
                if (PatternValidator.Solvable(lastObstacle, sinceObstacle + rest * .5f, chain, tm, cl, out _, out _)
                    && PatternValidator.Solvable(opt, rest * .5f / 1.15f, new[] { rows[0] }, tm, cl, out _, out _)) { ambientRow = opt; break; }
            }
        }
        if (ambientRow.HasValue)
        {
            queue.Enqueue(new Row { cells = new PRow(PCell.Open, PCell.Open, PCell.Open, 0f), gapAfterSec = rest * .5f, pattern = null });
            queue.Enqueue(new Row { cells = ambientRow.Value, gapAfterSec = rest * .5f, pattern = null, moving = true });
            AmbientTraffic++;
        }
        else
            queue.Enqueue(new Row { cells = new PRow(PCell.Open, PCell.Open, PCell.Open, 0f), gapAfterSec = rest, pattern = null });
        for (int i = 0; i < rows.Length; i++)
        {
            bool last = i == rows.Length - 1;
            queue.Enqueue(new Row
            {
                cells = rows[i], gapAfterSec = last ? tail : rows[i + 1].gapSec, moving = moving, pattern = pick.name,
                last = last, relicPrize = last && pick.relicPrize, construction = pick.construction, mixedWallRow = pick.mixedWallRow,
            });
        }
        lastPattern = pick.name; lastDemand = pick.demand; lastUsedAt[pick.name] = runMeters;
        lastWasHard = pick.demand >= 3 || pick.HasFullRow;
        if (pick.HasFullRow)
        {
            // 8 Nov: counted from the END of this pattern (its full row may be its last), not from where it starts. Without the busy-road
            // breathers in between, two three-lane challenges could otherwise land 218 m apart in the market (rule: 250 m)
            float span = rest; for (int i = 1; i < rows.Length; i++) span += rows[i].gapSec;
            nextThreeLaneAt = runMeters + span * v + ThreeLaneGapMin + (float)rng.NextDouble() * (ThreeLaneGapMax - ThreeLaneGapMin);
        }
        if (!pick.breather) { easyNext = false; recent.Add(pick.name); if (recent.Count > RecentMemory) recent.RemoveAt(0); }
        EncountersStarted++; CurrentPattern = pick.name;
        Counts[pick.name] = (Counts.TryGetValue(pick.name, out int n) ? n : 0) + 1;
    }

    // ---- 8 Nov (DON: "I don't like too many barriers, this road isn't construction, just put parked vehicles") ----
    public int DressedPatterns { get; private set; }

    /// <summary>MacArthur only, outside road-works patterns: a barrier (Low) in the right lane becomes a parked jeepney at the curb, one in the
    /// left lane an oncoming jeepney (parked if it cannot drive there), one in the centre DON's Singkaban arch (no vehicles in the MacArthur
    /// centre). A lane carrying the row's coin line is left alone (coins never lead into a vehicle), and a parked jeepney is never joined onto
    /// another parked column. The result must validate with gaps 15% tighter than real (a jeepney is longer than a barrier); otherwise a
    /// lighter version (centre and right only), else the pattern as authored.</summary>
    bool DressMacArthur(PRow[] rows, int zone, Palette palette, PatternDef pick, float v)
    {
        if (!PatternLibrary.IsMacArthur(zone) || pick.construction || pick.breather) return false;
        var authored = (PRow[])rows.Clone();
        for (int pass = 0; pass < 2; pass++)
        {
            bool sides = pass == 0, any = false;
            for (int i = 0; i < rows.Length; i++)
            {
                var r = rows[i];
                bool prevK(int lane) => i > 0 && rows[i - 1][lane] == PCell.Column;
                bool nextK(int lane) => i + 1 < rows.Length && rows[i + 1][lane] == PCell.Column;
                // 8 Nov, later: the cargo spill (a real jump, not road works) now stands in the centre half the time, the arch the other half
                if (r.c == PCell.Low && palette.high && rng.NextDouble() < CentreArchShare) { rows[i].c = PCell.High; any = true; }
                if (r.r == PCell.Low && palette.parked && r.coinLane != 2 && !(i > 0 && rows[i - 1].coinLane == 2) && !prevK(2) && !nextK(2))
                { rows[i].r = PCell.Column; any = true; }
                if (sides && r.l == PCell.Low && r.coinLane != 0 && !(i > 0 && rows[i - 1].coinLane == 0))
                {
                    bool canDrive = palette.vehicles && (i == 0 || rows[i - 1].l == PCell.Open);
                    if (canDrive) { rows[i].l = PCell.Traffic; any = true; }
                    else if (palette.parked && !prevK(0) && !nextK(0)) { rows[i].l = PCell.Column; any = true; }
                }
            }
            if (!any) return false;
            float cl = Closure(v, true);
            var check = (PRow[])rows.Clone();
            for (int i = 1; i < check.Length; i++)
                check[i].gapSec = Math.Max(check[i].gapSec, PatternValidator.RequiredGap(check[i - 1], check[i], tm, cl) * 1.15f) * .85f;
            if (PatternValidator.Solvable(null, 3f * .85f, check, tm, cl, out _, out _)) { DressedPatterns++; return true; }
            Array.Copy(authored, rows, rows.Length);   // try the lighter version, then give up
        }
        return false;
    }

    /// <summary>8 Nov (DON: "fix traffic"): share of MacArthur pattern rows with an empty left lane that get an oncoming vehicle there.</summary>
    public float InjectOncomingChance = .35f;
    public int InjectedOncoming { get; private set; }

    /// <summary>8 Nov: MacArthur's left lane is live oncoming traffic (DON, 3 Nov). Adds Traffic to some empty left cells of the picked pattern
    /// when: the row keeps an open lane (never a new three-lane block), no coin line runs in the left lane into or out of it, the row before
    /// leaves the left lane open (the vehicle drives through there), and the whole pattern still validates with oncoming closing speed.
    /// Otherwise the rows are left exactly as authored. True when anything was added.</summary>
    bool InjectOncoming(PRow[] rows, int zone, Palette palette, PatternDef pick, float v)
    {
        if (!PatternLibrary.IsMacArthur(zone) || !palette.vehicles || pick.breather || easyNext || InjectOncomingChance <= 0f) return false;
        var before = (PRow[])rows.Clone();
        bool any = false;
        for (int i = 0; i < rows.Length; i++)
        {
            var r = rows[i];
            if (r.l != PCell.Open || r.coinLane == 0) continue;
            if (r.c != PCell.Open && r.r != PCell.Open) continue;                       // would become a three-lane row
            if (i > 0 && (rows[i - 1].l != PCell.Open || rows[i - 1].coinLane == 0)) continue;
            if (i > 0 && rows[i - 1].l == PCell.Traffic) continue;                      // one oncoming at a time
            if (rng.NextDouble() >= InjectOncomingChance) continue;
            rows[i].l = PCell.Traffic; any = true;
        }
        if (!any) return false;
        float cl = Closure(v, true);
        var check = (PRow[])rows.Clone();
        for (int i = 1; i < check.Length; i++)
            check[i].gapSec = Math.Max(check[i].gapSec, PatternValidator.RequiredGap(check[i - 1], check[i], tm, cl) * 1.15f);
        if (!PatternValidator.Solvable(null, 3f, check, tm, cl, out _, out _)) { Array.Copy(before, rows, rows.Length); return false; }
        InjectedOncoming++;
        return true;
    }

    void Shuffle(List<PRow> list)
    {
        for (int i = list.Count - 1; i > 0; i--) { int j = rng.Next(i + 1); var t = list[i]; list[i] = list[j]; list[j] = t; }
    }

    /// <summary>8 Nov: selection weight factor for a pattern with nothing in the centre lane.</summary>
    public const float CentreFreeWeight = .35f;
    /// <summary>8 Nov: share of MacArthur centre barriers that become the Singkaban arch (the rest stay a jump: the cargo spill).</summary>
    public const float CentreArchShare = .5f;
    /// <summary>8 Nov: weight from the average number of blocked lanes per row (1 = one blocked lane per row, 2 = two).</summary>
    static double DecisionWeight(PatternDef p)
    {
        int blocked = 0, rows = 0;
        foreach (var r in p.rows)
        {
            int n = (r.l != PCell.Open ? 1 : 0) + (r.c != PCell.Open && r.c != PCell.Cover ? 1 : 0) + (r.r != PCell.Open ? 1 : 0);
            if (n == 0) continue;   // a spacer row inside a pattern is not a choice either way
            blocked += n; rows++;
        }
        float avg = rows > 0 ? (float)blocked / rows : 0f;
        return avg >= 2f ? 1.4 : avg >= 1.5f ? 1.0 : .55;
    }
    /// <summary>8 Nov: selection weight factor for road-works patterns on MacArthur.</summary>
    public const float RoadworksWeight = .2f;
    static bool TouchesCentre(PatternDef p)
    {
        foreach (var r in p.rows) if (r.c != PCell.Open && r.c != PCell.Cover) return true;
        return false;
    }

    PatternDef BreatherFallback(int zone)
    {
        foreach (var p in library) if (p.breather && p.enabled && (p.zoneMask & (1u << zone)) != 0) return p;
        foreach (var p in library) if (p.breather) return p;
        return new PatternDef { name = "Breather", breather = true, rows = new[] { new PRow(PCell.Open, PCell.Open, PCell.Open, 0f, 1), new PRow(PCell.Open, PCell.Open, PCell.Open, 1.1f, 1) } };
    }
}
