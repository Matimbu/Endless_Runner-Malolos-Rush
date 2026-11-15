using UnityEngine;

/// <summary>
/// 15 Nov 2026 (DON: "age slider before the first run: age BAND only, saved only on the phone, never uploaded"). A single PlayerPrefs int, 0..3.
/// It is never read by CloudSave, the leaderboard or any upload, and it holds no birth date: only which of four ranges the player picked.
/// It only changes how much time the quiz rounds give (kids get longer), so nothing else in the game depends on it.
/// </summary>
public static class AgeBand
{
    const string Key = "MalolosRush_AgeBand_LocalOnly";
    public static readonly string[] Names = { "6-9", "10-12", "13-17", "18+" };
    public static readonly string[] Titles = { "Little explorer", "Young historian", "Teen historian", "Grown-up historian" };
    // seconds to answer a Tanong Gate, and seconds for the photo jigsaw, per band
    static readonly float[] GateSeconds = { 12f, 10f, 8f, 7f };
    // 15 Nov (DON: "the puzzle timer is too short, make it fair"): 9 pieces, up to 3 swaps to undo = at most 6 taps. No published average exists for a 9-piece puzzle (searched); at about 1.5 s per swap plus 4-6 s to recognise the picture an adult needs roughly 10-12 s, children about twice that, so these give about 1.5-2x headroom
    static readonly float[] JigsawSeconds = { 30f, 25f, 20f, 18f };

    public static bool IsSet => PlayerPrefs.GetInt(Key, -1) >= 0;
    public static int Index => Mathf.Clamp(PlayerPrefs.GetInt(Key, 2), 0, Names.Length - 1);   // not chosen yet: the 13-17 timings (8 s gate, 20 s jigsaw)
    public static void Set(int index) { PlayerPrefs.SetInt(Key, Mathf.Clamp(index, 0, Names.Length - 1)); PlayerPrefs.Save(); }
    public static float GateAnswerSeconds => GateSeconds[Index];
    public static float JigsawTimeSeconds => JigsawSeconds[Index];
}
