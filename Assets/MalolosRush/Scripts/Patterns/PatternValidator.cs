using System;

/// <summary>
/// Reachability checks for obstacle patterns. Pure maths on the runner's real timings (lane change, reaction, jump, slide), so it runs in the
/// Editor without playing. Same fairness model as RoadSpawner.IsRowReachable (half a jump or slide still counts as busy after the obstacle),
/// extended to whole patterns, every entry lane, and a tighter rule for acting twice in a row.
/// </summary>
public static class PatternValidator
{
    public struct Timings
    {
        public float laneChange, reaction, jumpAir, slide;
        public static Timings Default => new Timings { laneChange = .22f, reaction = .3f, jumpAir = .62f, slide = 1f };
    }

    public static bool Passable(PCell c) => c == PCell.Open || c == PCell.Low || c == PCell.Pit || c == PCell.High;

    static float Busy(PCell c, Timings t) => (c == PCell.Low || c == PCell.Pit) ? t.jumpAir * .5f : c == PCell.High ? t.slide * .5f : 0f;

    // time a runner who has just passed `prev` in lane a needs before passing `next` in lane b
    static float Need(PCell prev, int a, PCell next, int b, Timings tm)
    {
        float need = Busy(prev, tm) + Busy(next, tm);
        if (a != b) need += Math.Abs(a - b) * tm.laneChange + tm.reaction;
        else if (Busy(next, tm) > 0f) need += tm.reaction * .5f;
        return need;
    }

    /// <summary>
    /// Can the pattern be passed from every lane a runner could be in after `previous`? rows[i].gapSec is the time since row i-1,
    /// rows[0] uses entryGapSec. closure below 1 shortens every gap that has a Wall or Band on the left (an oncoming vehicle arrives
    /// sooner). slack = spare seconds at the tightest step of the worst entry lane.
    /// </summary>
    public static bool Solvable(PRow? previous, float entryGapSec, PRow[] rows, Timings tm, float closure, out float slack, out string why)
    {
        slack = float.MaxValue; why = null;
        bool anyEntry = false;
        for (int a0 = 0; a0 < 3; a0++)
        {
            if (previous.HasValue && !Passable(previous.Value[a0])) continue;      // nobody can be standing in a wall
            anyEntry = true;
            var state = new float[3];
            for (int i = 0; i < 3; i++) state[i] = float.NegativeInfinity;
            state[a0] = float.MaxValue;
            for (int ri = 0; ri < rows.Length; ri++)
            {
                float t = ri == 0 ? entryGapSec : rows[ri].gapSec;
                if (rows[ri].l == PCell.Wall || rows[ri].l == PCell.Band || rows[ri].l == PCell.Traffic) t *= closure;
                var next = new float[3];
                for (int i = 0; i < 3; i++) next[i] = float.NegativeInfinity;
                for (int b = 0; b < 3; b++)
                {
                    if (!Passable(rows[ri][b])) continue;
                    for (int a = 0; a < 3; a++)
                    {
                        if (float.IsNegativeInfinity(state[a])) continue;
                        PCell prevCell = ri == 0 ? (previous.HasValue ? previous.Value[a] : PCell.Open) : rows[ri - 1][a];
                        float s = Math.Min(state[a], t - Need(prevCell, a, rows[ri][b], b, tm));
                        if (s > next[b]) next[b] = s;
                    }
                    if (next[b] < 0f) next[b] = float.NegativeInfinity;
                }
                state = next;
            }
            float fin = float.NegativeInfinity;
            for (int i = 0; i < 3; i++) fin = Math.Max(fin, state[i]);
            if (float.IsNegativeInfinity(fin)) { why = "a runner entering in lane " + a0 + " is trapped"; slack = -1f; return false; }
            slack = Math.Min(slack, fin);
        }
        if (!anyEntry) { why = "no passable entry lane"; slack = -1f; return false; }
        return true;
    }

    /// <summary>
    /// 7 Nov: the brief's static rules for one pattern. Returns null when it passes, else what is wrong.
    /// Solvability itself is checked separately (Solvable, at real speeds, after the director's gap widening).
    /// </summary>
    public static string RuleProblem(PatternDef p, bool macArthur)
    {
        if (p.rows == null || p.rows.Length == 0) return "no rows";
        foreach (var r in p.rows)
        {
            if (r.c == PCell.Traffic) return "moving traffic in the centre lane";
            if (macArthur && r.c == PCell.Column) return "parked vehicles in the MacArthur centre lane";
            if (r.l == PCell.Band || r.r == PCell.Band) { if (p.enabled) return "marching band is excluded"; }
            if (PatternDef.IsFullRow(r))
            {
                if (p.tier < PatternDirector.MidTier) return "three-lane row below MID difficulty";
                bool through = false;
                for (int i = 0; i < 3; i++) if (Passable(r[i])) through = true;
                if (!through) return "three-lane row with no jump or slide way through";
            }
        }
        if (p.mirrorable && p.Needs(PCell.Traffic)) return "mirrorable pattern with moving traffic (would reverse traffic directions)";
        return null;
    }

    /// <summary>Smallest time between two rows so that a runner in any passable lane of prev can pass next (0.05 s steps; 6 if impossible).</summary>
    public static float RequiredGap(PRow? prev, PRow next, Timings tm, float closure)
    {
        for (float t = 0.1f; t <= 6f; t += 0.05f)
            if (Solvable(prev, t, new[] { next }, tm, closure, out _, out _)) return t;
        return 6f;
    }
}
