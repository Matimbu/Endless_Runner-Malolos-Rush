/// <summary>
/// 9 Dec 2026 (DON: the Run Over "LANDMARK PIECES: 0 pieces | 0 complete sets" box is irrelevant, show other information): small per-run
/// highlights for the THIS RUN box - mini-games played, Tanong Gates answered right, best coin streak and the last street or landmark
/// reached. Reset when a run begins (GameManager.BeginPreparedRun). Nothing is saved.
/// </summary>
public static class RunHighlights
{
    public static int MiniGames, GatesRight, GatesTotal, BestStreak;
    public static string Place = "";
    public static void Reset() { MiniGames = GatesRight = GatesTotal = BestStreak = 0; Place = ""; }
    public static void MiniGame() => MiniGames++;
    public static void Gate(bool right) { GatesTotal++; if (right) GatesRight++; }
    public static void Streak(int streak) { if (streak > BestStreak) BestStreak = streak; }
    public static void Reached(string name) { if (!string.IsNullOrEmpty(name)) Place = name; }
}
