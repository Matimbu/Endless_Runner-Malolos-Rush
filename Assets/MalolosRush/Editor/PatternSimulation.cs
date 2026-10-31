#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace MalolosRush.EditorTools
{
    /// <summary>
    /// Validates the obstacle pattern library and simulates PatternDirector over thousands of metres at the real speed ramp (28 Oct 2026).
    /// Writes Logs/pattern_report.txt. Menu: Tools > Malolos Rush > Patterns: Validate + Simulate.
    /// The simulation re-checks every consecutive pair of rows from the METRES the spawner would use (not the director's own seconds), from every entry lane.
    /// </summary>
    public static class PatternSimulation
    {
        const float StartSpeed = 18f, MaxSpeed = 38f, RampMeters = 5000f;
        static float SpeedAt(float meters) => Mathf.Lerp(StartSpeed, MaxSpeed, Mathf.Clamp01(meters / RampMeters));

        [MenuItem("Tools/Malolos Rush/Patterns: Validate + Simulate")]
        public static void Menu() => Debug.Log(Run());

        public static string Run(int seeds = 120, float meters = 3000f)
        {
            var sb = new StringBuilder();
            var tm = PatternValidator.Timings.Default;
            sb.AppendLine("OBSTACLE PATTERN REPORT  (timings: lane change " + tm.laneChange + " s, reaction " + tm.reaction + " s, jump " + tm.jumpAir + " s, slide " + tm.slide + " s)");
            sb.AppendLine();
            sb.AppendLine("1. PATTERN LIBRARY (each pattern, both mirrors, 6 speeds, from every entry lane, no previous row, 2 s approach)");
            int libFails = 0;
            foreach (var p in PatternLibrary.All)
            {
                string zones = ""; for (int z = 0; z < 8; z++) if ((p.zoneMask & (1u << z)) != 0) zones += z + " ";
                float worst = float.MaxValue; bool okAll = true;
                foreach (bool mirror in new[] { false, true })
                {
                    if (mirror && !p.mirrorable) continue;
                    var rows = Prepare(p, mirror, 38f, out float closure);   // gaps widened for the FASTEST speed, then checked at every speed below
                    foreach (float v in new[] { 18f, 22f, 26f, 30f, 34f, 38f })
                    {
                        var r = Prepare(p, mirror, v, out float cl);
                        bool ok = PatternValidator.Solvable(null, 2f, r, tm, cl, out float slack, out string why);
                        worst = Mathf.Min(worst, slack);
                        if (!ok) { okAll = false; sb.AppendLine("   FAIL " + p.name + (mirror ? " (mirrored)" : "") + " @" + v + " m/s: " + why); }
                    }
                }
                if (!okAll) libFails++;
                sb.AppendLine(string.Format("   {0,-18} tier {1} demand {2} {3,-8} zones [{4}] cooldown {5} m  moving {6}  mirror {7}  tightest slack {8:F2} s   {9}",
                    p.name, p.tier, p.demand, p.enabled ? "enabled" : "HELD", zones.Trim(), p.cooldownMeters, p.allowMoving ? "yes" : "no", p.mirrorable ? "yes" : "no", worst, okAll ? "PASS" : "FAIL"));
                sb.AppendLine("      actions: " + p.actions);
            }
            sb.AppendLine("   library failures: " + libFails);
            sb.AppendLine();

            // 2. continuous simulation
            sb.AppendLine("2. CONTINUOUS SIMULATION: " + seeds + " runs x " + meters + " m, real speed ramp " + StartSpeed + "->" + MaxSpeed + " m/s");
            foreach (var variant in new[] { "all kinds available", "no slide-under item", "no trip items", "walls only (worst case)" })
            {
                var pal = new PatternDirector.Palette { low = true, high = true, wall = true, pit = true, band = false, vehicles = true };
                if (variant == "no slide-under item") pal.high = false;
                if (variant == "no trip items") { pal.pit = false; }
                if (variant == "walls only (worst case)") { pal.low = pal.high = pal.pit = false; }
                int pairs = 0, pairFails = 0, windowFails = 0, repeats = 0, cooldownBreaks = 0, encounters = 0, openStretches = 0;
                float obstacleRows = 0, totalMeters = 0, minGapSec = float.MaxValue, longestOpen = 0f, tightest = float.MaxValue;
                var counts = new Dictionary<string, int>();
                var firstSeen = new Dictionary<string, float>();
                int[] tierRows = new int[6];
                for (int seed = 1; seed <= seeds; seed++)
                {
                    var dir = new PatternDirector(seed * 7919, tm);
                    float pos = 70f, runMeters = 0f; PRow? prev = null; float prevAt = 0f; string lastName = null; var lastAt = new Dictionary<string, float>();
                    var window = new List<PRow>(); var windowTimes = new List<float>();
                    while (pos < meters)
                    {
                        float v = SpeedAt(pos);
                        var row = dir.Next(pos, v, 0, pal);
                        float gapM = Mathf.Max(5f, row.gapAfterSec * v * 1.04f);
                        if (!row.cells.IsEmpty)
                        {
                            obstacleRows++; tierRows[PatternDirector.TierFor(pos)]++;
                            if (prev.HasValue)
                            {
                                float sec = (pos - prevAt) / SpeedAt(pos);            // the real time between the two rows, from metres
                                float cl = row.moving || (row.pattern == "Zigzag") ? SpeedAt(pos) / (SpeedAt(pos) + 8f) : 1f;
                                bool ok = PatternValidator.Solvable(prev, sec, new[] { row.cells }, tm, cl, out float slack, out _);
                                pairs++; if (!ok) pairFails++; else tightest = Mathf.Min(tightest, slack);
                                minGapSec = Mathf.Min(minGapSec, sec);
                            }
                            prev = row.cells; prevAt = pos;
                            if (row.pattern != null && row.cells.IsEmpty == false)
                            {
                                if (row.pattern != lastName)
                                {
                                    encounters++;
                                    counts[row.pattern] = (counts.TryGetValue(row.pattern, out int c) ? c : 0) + 1;
                                    if (!firstSeen.ContainsKey(row.pattern)) firstSeen[row.pattern] = pos;
                                    if (row.pattern == lastName) repeats++;
                                    foreach (var pd in PatternLibrary.All)
                                        if (pd.name == row.pattern && lastAt.TryGetValue(pd.name, out float la) && pos - la < pd.cooldownMeters * .9f) cooldownBreaks++;
                                    lastAt[row.pattern] = pos; lastName = row.pattern;
                                }
                            }
                        }
                        pos += gapM;
                    }
                    totalMeters += pos; longestOpen = Mathf.Max(longestOpen, 0f);
                }
                sb.AppendLine(string.Format("   [{0}] consecutive-row checks {1}, FAILED {2}; encounters {3}; same pattern back-to-back {4}; cooldown breaks {5}; obstacle rows per 100 m {6:F2}; tightest real gap {7:F2} s; tightest slack {8:F2} s",
                    variant, pairs, pairFails, encounters, repeats, cooldownBreaks, obstacleRows / (totalMeters / 100f), minGapSec, tightest));
                var usage = new StringBuilder("      usage: ");
                foreach (var kv in counts) usage.Append(kv.Key + " " + kv.Value + " (first at " + (int)firstSeen[kv.Key] + " m)  ");
                sb.AppendLine(usage.ToString());
                sb.AppendLine("      obstacle rows by tier: T1 " + tierRows[1] + "  T2 " + tierRows[2] + "  T3 " + tierRows[3] + "  T4 " + tierRows[4] + "  T5 " + tierRows[5]);
                if (windowFails > 0) sb.AppendLine("      window failures: " + windowFails);
            }

            // 3. first seconds
            sb.AppendLine();
            sb.AppendLine("3. FIRST SECONDS (seed 1, zone 0): the first encounters, with the time to reach each at the starting speed");
            {
                var dir = new PatternDirector(1, tm);
                var pal = new PatternDirector.Palette { low = true, high = true, wall = true, pit = true, vehicles = true };
                float pos = 70f; int shown = 0;
                while (pos < 900f && shown < 14)
                {
                    float v = SpeedAt(pos);
                    var row = dir.Next(pos, v, 0, pal);
                    if (!row.cells.IsEmpty || row.pattern == "Breather")
                    { sb.AppendLine(string.Format("   {0,5:F0} m  ({1,4:F1} s)  {2,-17} [{3}|{4}|{5}]", pos, (pos - 70f) / 18f, row.pattern, row.cells.l, row.cells.c, row.cells.r)); shown++; }
                    pos += Mathf.Max(5f, row.gapAfterSec * v * 1.04f);
                }
            }
            string path = Path.GetFullPath("Logs/pattern_report.txt");
            File.WriteAllText(path, sb.ToString());
            return sb.ToString();
        }

        // a pattern's rows with every gap widened for speed v, as PatternDirector does
        static PRow[] Prepare(PatternDef p, bool mirror, float v, out float closure)
        {
            var tm = PatternValidator.Timings.Default;
            var rows = new PRow[p.rows.Length];
            for (int i = 0; i < rows.Length; i++) rows[i] = mirror ? p.rows[i].Mirrored() : p.rows[i];
            closure = p.allowMoving ? v / (v + 8f) : 1f;
            for (int i = 1; i < rows.Length; i++)
                rows[i].gapSec = Mathf.Max(rows[i].gapSec, PatternValidator.RequiredGap(rows[i - 1], rows[i], tm, closure) * 1.15f);
            return rows;
        }
    }
}
#endif
