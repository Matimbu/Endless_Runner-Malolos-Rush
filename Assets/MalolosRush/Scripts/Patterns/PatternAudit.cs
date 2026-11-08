using System;
using System.Collections.Generic;
using System.Text;

/// <summary>
/// 7 Nov 2026: the overhaul's safety audit (DON's brief, phases 4, 6, 7, 10, 11 and 14A). Pure C#: the Unity menu
/// (Tools > Malolos Rush > Patterns: Overhaul Audit) and the offline .NET harness run exactly this code.
/// It checks the library rules, then drives the real PatternDirector and RewardSchedule over long runs (several laps) per road type,
/// at the runner's real speed ramp, with a revive in the middle, and counts every rule break.
/// </summary>
public static class PatternAudit
{
    public sealed class Settings
    {
        public PatternValidator.Timings timings = PatternValidator.Timings.Default;
        public float startSpeed = 18f * 1.08f, maxSpeed = 38f * 1.08f, rampMeters = 5000f;   // PlayerController scene values x forwardPaceMultiplier
        public int seeds = 200;
        public float runMeters = 8000f;              // several laps of the route: difficulty must keep following total distance
        public float oncomingSpeed = 8f;
    }

    struct Road { public string name; public int zone; public PatternDirector.Palette pal; public float restScale; }

    public static int Failures { get; private set; }

    public static string Run(Settings st = null)
    {
        st = st ?? new Settings();
        var tm = st.timings;
        Failures = 0;
        var sb = new StringBuilder();
        sb.AppendLine("OVERHAUL AUDIT (7 Nov 2026)  lane change " + tm.laneChange + " s, reaction " + tm.reaction + " s, jump " + tm.jumpAir
            + " s, slide " + tm.slide + " s; speed " + st.startSpeed.ToString("F1") + " -> " + st.maxSpeed.ToString("F1") + " m/s over " + st.rampMeters + " m");
        sb.AppendLine("Difficulty tiers by TOTAL run metres: " + string.Join(", ", PatternDirector.TierFromMeters) + "  (EARLY tiers 1-2, MID 3-4, LATE 5)");
        sb.AppendLine();

        // ---- 1. library
        sb.AppendLine("1. LIBRARY RULES + SOLVABILITY (every enabled pattern, every allowed mirror, 8 speeds, every entry lane)");
        int libFail = 0;
        foreach (var p in PatternLibrary.All)
        {
            bool mac = (p.zoneMask & PatternLibrary.MacArthur) != 0;
            string rule = PatternValidator.RuleProblem(p, mac);
            string solve = null; float worst = float.MaxValue;
            foreach (bool mirror in new[] { false, true })
            {
                if (mirror && (!p.mirrorable || p.Needs(PCell.Traffic))) continue;
                for (int k = 0; k < 8; k++)
                {
                    float v = st.startSpeed + (st.maxSpeed - st.startSpeed) * k / 7f;
                    var rows = Prepare(p, mirror, v, tm, st.oncomingSpeed, out float cl);
                    if (!PatternValidator.Solvable(null, 2f, rows, tm, cl, out float slack, out string why)) solve = (mirror ? "mirrored " : "") + "@" + v.ToString("F0") + " m/s: " + why;
                    else worst = Math.Min(worst, slack);
                }
            }
            bool bad = p.enabled && (rule != null || solve != null);
            if (bad) libFail++;
            sb.AppendLine(string.Format("   {0,-18} {1,-8} tier {2} demand {3} {4}{5}{6}  slack {7:F2}s  {8}{9}",
                p.name, p.enabled ? "enabled" : "held", p.tier, p.demand, p.HasFullRow ? "3-LANE " : "", p.construction ? "CONSTRUCTION " : "",
                p.Needs(PCell.Traffic) ? "TRAFFIC " : "", worst == float.MaxValue ? 0 : worst, bad ? "FAIL " : "ok ", rule ?? solve ?? ""));
        }
        sb.AppendLine("   library failures (enabled patterns): " + libFail);
        Failures += libFail;
        sb.AppendLine();

        // ---- 2. continuous runs per road
        var roads = new[]
        {
            new Road { name = "MacArthur / STI (zone 0)", zone = 0, restScale = .8f,   // 8 Nov: busy road (profile patternRestScale .8)
           
                pal = new PatternDirector.Palette { low = true, high = true, wall = true, pit = true, vehicles = true, parked = true, construction = true } },   // 8 Nov: Singkaban arch = slide
            new Road { name = "MacArthur / Flyover (zone 1)", zone = 1, restScale = .8f,
           
                pal = new PatternDirector.Palette { low = true, high = true, wall = true, pit = true, vehicles = true, parked = true, construction = true } },   // 8 Nov: Singkaban arch = slide
            new Road { name = "Paseo del Congreso (zone 2)", zone = 2, restScale = .8f,   // 8 Nov: busy road
                pal = new PatternDirector.Palette { low = true, high = true, pit = true, vehicles = true, construction = true } },   // 8 Nov: Singkaban arch
            new Road { name = "Heritage street (zone 6)", zone = 6, restScale = .75f,
                pal = new PatternDirector.Palette { low = true, high = true, wall = true, pit = true, vehicles = true, parked = true, construction = true } },
            new Road { name = "Outer road (zone 7, town profile)", zone = 7, restScale = .75f,
                pal = new PatternDirector.Palette { low = true, high = true, wall = true, pit = true, vehicles = true, parked = true, construction = true } },
            new Road { name = "Public Market (zone 8)", zone = 8, restScale = .35f,
                pal = new PatternDirector.Palette { low = true, high = true, wall = true } },
        };
        sb.AppendLine("2. CONTINUOUS RUNS: " + st.seeds + " runs x " + st.runMeters + " m per road (revive at a random point 1,500-6,000 m)");
        foreach (var road in roads) Failures += SimulateRoad(road, st, sb);
        sb.AppendLine();

        // ---- 3. rewards
        Failures += SimulateRewards(st, sb);
        sb.AppendLine();
        sb.AppendLine("TOTAL RULE FAILURES: " + Failures);
        return sb.ToString();
    }

    static float SpeedAt(Settings st, float m) => st.startSpeed + (st.maxSpeed - st.startSpeed) * Math.Min(1f, Math.Max(0f, m / st.rampMeters));

    static PRow[] Prepare(PatternDef p, bool mirror, float v, PatternValidator.Timings tm, float oncoming, out float closure)
    {
        var rows = new PRow[p.rows.Length];
        for (int i = 0; i < rows.Length; i++) rows[i] = mirror ? p.rows[i].Mirrored() : p.rows[i];
        closure = p.allowMoving || p.Needs(PCell.Traffic) ? v / (v + oncoming) : 1f;
        for (int i = 1; i < rows.Length; i++)
            rows[i].gapSec = Math.Max(rows[i].gapSec, PatternValidator.RequiredGap(rows[i - 1], rows[i], tm, closure) * 1.15f);
        return rows;
    }

    static PatternDef Def(string name) { foreach (var p in PatternLibrary.All) if (p.name == name) return p; return null; }

    static int SimulateRoad(Road road, Settings st, StringBuilder sb)
    {
        var tm = st.timings;
        int pairs = 0, pairFail = 0, earlyFull = 0, threeLaneTooClose = 0, recoveryShort = 0, centreTraffic = 0, macCentreParked = 0,
            badOpener = 0, badReviveOpener = 0, backToBack = 0, encounters = 0, threeLane = 0, lateTierWrong = 0;
        float shortestRecovery = float.MaxValue, longestOpen = 0f, minThreeLaneGap = float.MaxValue;
        var usage = new Dictionary<string, int>();
        bool mac = PatternLibrary.IsMacArthur(road.zone);
        var rng = new Random(road.zone * 977 + 5);
        for (int seed = 1; seed <= st.seeds; seed++)
        {
            var dir = new PatternDirector(seed * 7919 + road.zone, tm) { RestScale = road.restScale };
            float pos = 76f, prevAt = 0f, lastThreeLaneAt = -99999f, hardEndAt = -1f; PRow? prev = null;
            string current = null, lastName = null; bool firstEncounter = true, afterRevive = false, hardPending = false;
            float reviveAt = 1500f + (float)rng.NextDouble() * 4500f; bool revived = false;
            while (pos < st.runMeters)
            {
                if (!revived && pos >= reviveAt) { dir.RecoverAfterRevive(); revived = afterRevive = true; prev = null; hardPending = false; current = null; }
                float v = SpeedAt(st, pos);
                var row = dir.Next(pos, v, road.zone, road.pal);
                float gapM = Math.Max(5f, row.gapAfterSec * v * 1.04f);
                if (row.pattern != null && row.pattern != current)
                {
                    current = row.pattern;
                    var def = Def(row.pattern);
                    if (def != null && !def.breather)
                    {
                        encounters++;
                        usage[def.name] = (usage.TryGetValue(def.name, out int n) ? n : 0) + 1;
                        bool hardOpener = (def.tier > 1 || def.demand > 1) && OpenerExists(road);   // a road with no easy pattern may open with any
                        if (firstEncounter && hardOpener) badOpener++;
                        else if (afterRevive && hardOpener) badReviveOpener++;
                        firstEncounter = false; afterRevive = false;
                        if (def.name == lastName) backToBack++;
                        lastName = def.name;
                        if (def.HasFullRow)
                        {
                            threeLane++;
                            if (pos - lastThreeLaneAt < PatternDirector.ThreeLaneGapMin - 1f) threeLaneTooClose++;
                            if (lastThreeLaneAt > -9999f) minThreeLaneGap = Math.Min(minThreeLaneGap, pos - lastThreeLaneAt);
                            lastThreeLaneAt = pos;
                        }
                        if (pos >= PatternDirector.TierFromMeters[4] && PatternDirector.TierFor(pos) != 5) lateTierWrong++;
                    }
                }
                if (!row.cells.IsEmpty)
                {
                    if (row.cells.c == PCell.Traffic) centreTraffic++;
                    if (mac && row.cells.c == PCell.Column) macCentreParked++;
                    if (PatternDef.IsFullRow(row.cells) && pos < PatternDirector.TierFromMeters[2]) earlyFull++;
                    if (prev.HasValue)
                    {
                        float sec = (pos - prevAt) / v;
                        bool moving = row.moving || row.cells.l == PCell.Traffic || row.cells.r == PCell.Traffic;
                        float cl = moving ? v / (v + st.oncomingSpeed) : 1f;
                        pairs++;
                        if (!PatternValidator.Solvable(prev, sec, new[] { row.cells }, tm, cl, out _, out _)) pairFail++;
                        longestOpen = Math.Max(longestOpen, pos - prevAt);
                    }
                    if (hardPending && row.pattern != null && hardEndAt >= 0f && Def(row.pattern) != null)
                    {
                        float rec = (pos - hardEndAt) / v;
                        shortestRecovery = Math.Min(shortestRecovery, rec);
                        if (rec < PatternDirector.RecoveryMin - .05f) recoveryShort++;
                        hardPending = false;
                    }
                    prev = row.cells; prevAt = pos;
                }
                if (row.last && row.pattern != null)
                {
                    var def = Def(row.pattern);
                    if (def != null && (def.demand >= 3 || def.HasFullRow)) { hardPending = true; hardEndAt = pos; }
                }
                pos += gapM;
            }
        }
        int fails = pairFail + earlyFull + threeLaneTooClose + recoveryShort + centreTraffic + macCentreParked + badOpener + badReviveOpener + lateTierWrong;
        sb.AppendLine(string.Format("   [{0}] {1}", road.name, fails == 0 ? "PASS" : "FAIL"));
        sb.AppendLine(string.Format("      row-to-row checks {0}, unsolvable {1}; encounters {2} ({3:F1}/km); back-to-back repeats {4}", pairs, pairFail, encounters,
            encounters / (st.seeds * st.runMeters / 1000f), backToBack));
        sb.AppendLine(string.Format("      three-lane challenges {0} (closer than {1} m: {2}; closest {3}); three-lane rows before {4} m: {5}",
            threeLane, PatternDirector.ThreeLaneGapMin, threeLaneTooClose, minThreeLaneGap == float.MaxValue ? "-" : ((int)minThreeLaneGap).ToString(), PatternDirector.TierFromMeters[2], earlyFull));
        sb.AppendLine(string.Format("      recovery after hard chunks: shortest {0}, shorter than {1} s: {2}",
            shortestRecovery == float.MaxValue ? "-" : shortestRecovery.ToString("F2") + " s", PatternDirector.RecoveryMin, recoveryShort));
        sb.AppendLine(string.Format("      run openers not easy {0}; revive openers not easy {1}; centre-lane traffic {2}; MacArthur centre parked {3}; late tier wrong {4}; longest open stretch {5:F0} m",
            badOpener, badReviveOpener, centreTraffic, macCentreParked, lateTierWrong, longestOpen));
        var u = new StringBuilder("      usage: ");
        foreach (var kv in usage) u.Append(kv.Key + " " + kv.Value + "  ");
        sb.AppendLine(u.ToString());
        return fails;
    }

    static bool OpenerExists(Road road)
    {
        foreach (var p in PatternLibrary.All)
        {
            if (!p.enabled || p.breather || p.tier > 1 || p.demand > 1 || (p.zoneMask & (1u << road.zone)) == 0) continue;
            bool ok = true;
            foreach (var r in p.rows) for (int i = 0; i < 3; i++) if (!road.pal.Has(r[i])) ok = false;
            if (ok) return true;
        }
        return false;
    }

    /// <summary>The key and power-up timing over long runs: rows every 15-25 m, 30% of rows unusable (NoSpawn, corner, showcase, no coin),
    /// a Kalesa ride now and then, a planned power-up sometimes thrown away at a corner.</summary>
    static int SimulateRewards(Settings st, StringBuilder sb)
    {
        int firstKeyEarly = 0, keyGapShort = 0, powerGapShort = 0, tooClose = 0, rideSpawns = 0, keyPriorityBroken = 0, runs = 0;
        int keys = 0, powers = 0, lostRestored = 0;
        float firstKeyMin = float.MaxValue, firstKeyMax = 0f, minKeyGap = float.MaxValue, minPowerGap = float.MaxValue;
        for (int seed = 1; seed <= st.seeds; seed++)
        {
            runs++;
            var rs = new RewardSchedule(seed * 31);
            rs.Reset();
            var rng = new Random(seed * 17);
            float pos = 0f, lastKey = -1f, lastPower = -1f, rideUntil = -1f;
            while (pos < st.runMeters)
            {
                pos += 15f + (float)rng.NextDouble() * 10f;
                bool usable = rng.NextDouble() > .3;
                bool ride = pos < rideUntil;
                if (!ride && rng.NextDouble() < .004) rideUntil = pos + 150f;
                bool keyDueBefore = rs.KeysEnabled && pos >= rs.NextKeyAt;
                // key (a coin spot) first, then the power-up row, as in the game
                if (usable && rs.KeyDue(pos))
                {
                    if (lastKey < 0f) { firstKeyMin = Math.Min(firstKeyMin, pos); firstKeyMax = Math.Max(firstKeyMax, pos); if (pos < rs.FirstKeyMin) firstKeyEarly++; }
                    else { minKeyGap = Math.Min(minKeyGap, pos - lastKey); if (pos - lastKey < rs.KeyGapMin) keyGapShort++; }
                    if (lastPower >= 0f && Math.Abs(pos - lastPower) < rs.Separation) tooClose++;
                    rs.KeyPlaced(pos); lastKey = pos; keys++;
                }
                if (usable && rs.PowerUpDue(pos, ride))
                {
                    if (ride) rideSpawns++;
                    if (keyDueBefore && pos >= rs.NextKeyAt && pos < rs.NextKeyAt + rs.KeyPriorityWindow) keyPriorityBroken++;
                    if (lastPower >= 0f) { minPowerGap = Math.Min(minPowerGap, pos - lastPower); if (pos - lastPower < rs.PowerUpGapMin) powerGapShort++; }
                    if (lastKey >= 0f && Math.Abs(pos - lastKey) < rs.Separation) tooClose++;
                    rs.PowerUpPlaced(pos); lastPower = pos; powers++;
                    if (rng.NextDouble() < .08) { rs.PowerUpLost(pos + 5f); lostRestored++; lastPower = -1f; powers--; }   // dropped at a corner before it was built
                }
            }
        }
        int fails = firstKeyEarly + keyGapShort + powerGapShort + tooClose + rideSpawns + keyPriorityBroken;
        float km = runs * st.runMeters / 1000f;
        sb.AppendLine("3. REWARD SCHEDULE: " + runs + " runs x " + st.runMeters + " m, 30% of rows unusable, Kalesa rides, 8% of power-ups lost at a corner   " + (fails == 0 ? "PASS" : "FAIL"));
        sb.AppendLine(string.Format("      Heritage Keys {0:F2}/km; first key at {1:F0}-{2:F0} m (earlier than {3}: {4}); closest key gap {5:F0} m (under {6}: {7})",
            keys / km, firstKeyMin, firstKeyMax, 240, firstKeyEarly, minKeyGap, 480, keyGapShort));
        sb.AppendLine(string.Format("      power-ups {0:F2}/km; closest gap {1:F0} m (under 250: {2}); lost-and-restored {3}; placed during a Kalesa ride {4}",
            powers / km, minPowerGap, powerGapShort, lostRestored, rideSpawns));
        sb.AppendLine(string.Format("      key and power-up closer than 20 m: {0}; power-up placed while a key was due (key priority broken): {1}", tooClose, keyPriorityBroken));
        return fails;
    }
}
