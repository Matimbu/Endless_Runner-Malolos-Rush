using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 15 Nov 2026 (DON liked the idea): "run goals", small missions inside every run, one at a time, like Subway Surfers. A goal card sits bottom-right (RelicSetHUD).
/// Finishing a goal pays coins (not counted towards the next coin goal), pops confetti, and the next goal starts. Goals are shuffled each run and never the same
/// kind twice in a row. They exist to point kids at the new features: coins, Tanong Gate, power-ups, jump pad, jumping, distance.
/// Gameplay code only calls RunGoals.Add(kind); nothing here touches saves or the cloud.
/// </summary>
public static class RunGoals
{
    public enum Kind { Coins, Gate, PowerUp, Pad, Jump, Distance }
    public struct Goal { public Kind kind; public int target, reward; public string text; }

    static readonly Goal[] Pool =
    {
        new Goal { kind = Kind.Coins, target = 30, reward = 15, text = "Collect 30 coins" },
        new Goal { kind = Kind.Coins, target = 60, reward = 30, text = "Collect 60 coins" },
        new Goal { kind = Kind.Gate, target = 1, reward = 25, text = "Answer a Tanong Gate right" },
        new Goal { kind = Kind.Gate, target = 2, reward = 50, text = "Answer 2 Tanong Gates right" },
        new Goal { kind = Kind.PowerUp, target = 2, reward = 25, text = "Pick up 2 power-ups" },
        new Goal { kind = Kind.Pad, target = 1, reward = 25, text = "Jump off a jump pad" },
        new Goal { kind = Kind.Jump, target = 8, reward = 15, text = "Jump 8 times" },
        new Goal { kind = Kind.Jump, target = 15, reward = 25, text = "Jump 15 times" },
        new Goal { kind = Kind.Distance, target = 400, reward = 20, text = "Run 400 metres" },
        new Goal { kind = Kind.Distance, target = 800, reward = 40, text = "Run 800 metres" },
    };

    static readonly List<Goal> queue = new List<Goal>();
    static int index;
    static float goalStartDistance, lastDistance;
    public static bool Rewarding { get; private set; }

    public static Goal Current => queue.Count > 0 ? queue[Mathf.Min(index, queue.Count - 1)] : default;
    public static int Progress { get; private set; }
    public static bool HasGoal => queue.Count > 0;
    /// <summary>goal, reward: raised when a goal is finished (the coins are already paid).</summary>
    public static event Action<Goal> Completed;

    /// <summary>A new run: a fresh shuffled list. 'distance' is the player's distance right now.</summary>
    public static void Reset(float distance)
    {
        queue.Clear();
        var bag = new List<Goal>(Pool);
        for (int i = bag.Count - 1; i > 0; i--) { int j = UnityEngine.Random.Range(0, i + 1); (bag[i], bag[j]) = (bag[j], bag[i]); }
        // never the same kind twice in a row
        Kind? last = null;
        while (bag.Count > 0)
        {
            int pick = bag.FindIndex(g => last == null || g.kind != last.Value);
            if (pick < 0) pick = 0;
            queue.Add(bag[pick]); last = bag[pick].kind; bag.RemoveAt(pick);
        }
        index = 0; Progress = 0; goalStartDistance = lastDistance = distance;
    }

    public static void Add(Kind kind, int amount = 1)
    {
        if (queue.Count == 0 || amount <= 0 || Rewarding) return;   // coins paid as a reward do not count towards the next coin goal
        var g = queue[index];
        if (g.kind != kind || g.kind == Kind.Distance) return;
        Progress += amount;
        if (Progress >= g.target) Finish(g);
    }

    /// <summary>Called every frame by the HUD with the player's distance; drives the "Run N metres" goals.</summary>
    public static void SetDistance(float distance)
    {
        lastDistance = distance;
        if (queue.Count == 0) return;
        var g = queue[index];
        if (g.kind != Kind.Distance) return;
        Progress = Mathf.Max(0, Mathf.RoundToInt(distance - goalStartDistance));
        if (Progress >= g.target) Finish(g);
    }

    static void Finish(Goal g)
    {
        Rewarding = true;
        var gm = GameManager.Instance;
        if (gm != null) gm.AddCoins(g.reward);
        Rewarding = false;
        Completed?.Invoke(g);
        index++; Progress = 0; goalStartDistance = lastDistance;
        if (index >= queue.Count) Reset(lastDistance);   // all done: another shuffled round
    }
}
