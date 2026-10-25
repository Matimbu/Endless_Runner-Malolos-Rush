using System;
using UnityEngine;

/// <summary>One set's in-memory run state. Never grants rewards or writes PlayerPrefs.</summary>
[DisallowMultipleComponent]
public sealed class RelicRunProgress : MonoBehaviour
{
    [SerializeField] private RelicSetDefinition definition;
    private int collectedMask;
    private static int nextCompletionOrder;
    public int CompletionOrder { get; private set; } = int.MaxValue;
    public void Configure(RelicSetDefinition set)
    {
        if (CollectedCount != 0) throw new InvalidOperationException("Cannot replace a set during collection.");
        definition = set;
    }
    private int presentedFactMask;

    public RelicSetDefinition Definition => definition;
    public bool QuizResolved { get; private set; }
    public bool QuizPassed { get; private set; }
    public bool TokenRewarded { get; private set; }
    public event Action ProgressChanged;
    public bool IsComplete => collectedMask == (1 << RelicSetDefinition.PieceCount) - 1;
    public int CollectedCount
    {
        get
        {
            int count = 0;
            for (int i = 0; i < RelicSetDefinition.PieceCount; i++) if (HasPiece(i)) count++;
            return count;
        }
    }

    // A fresh gameplay scene is a new run. Do not reset in OnEnable, on revive, or on a new lap.
    private void Awake() => ResetForNewRun();

    public void ResetForNewRun()
    {
        collectedMask = 0;
        CompletionOrder = int.MaxValue;
        presentedFactMask = 0;
        QuizResolved = false;
        QuizPassed = false;
        TokenRewarded = false;
        ProgressChanged?.Invoke();
    }

    public bool HasPiece(int pieceIndex)
        => IsValidIndex(pieceIndex) && (collectedMask & (1 << pieceIndex)) != 0;

    /// <summary>True only after the HUD presented this fact for its complete readable interval.</summary>
    public bool HasSeenFact(int pieceIndex)
        => IsValidIndex(pieceIndex) && (presentedFactMask & (1 << pieceIndex)) != 0;

    public bool TryCollect(RelicSetDefinition set, int pieceIndex)
    {
        if (!isActiveAndEnabled || set == null || set != definition || !set.IsConfigured
            || !IsValidIndex(pieceIndex) || HasPiece(pieceIndex)) return false;
        collectedMask |= 1 << pieceIndex;
        if (IsComplete) CompletionOrder = nextCompletionOrder++;
        ProgressChanged?.Invoke();
        return true;
    }

    public void RecordFactPresented(int pieceIndex)
    {
        if (HasPiece(pieceIndex)) presentedFactMask |= 1 << pieceIndex;
    }

    /// <summary>Records one answer for this run only. Album persistence belongs to Step 3.</summary>
    public bool TryRecordQuizResult(bool passed)
    {
        if (!IsComplete || QuizResolved) return false;
        QuizResolved = true;
        QuizPassed = passed;
        return true;
    }

    internal bool TryMarkTokenRewarded()
    {
        if (!isActiveAndEnabled || definition == null || !definition.IsConfigured || !IsComplete
            || !QuizResolved || !QuizPassed || TokenRewarded) return false;
        TokenRewarded = true;
        return true;
    }

    private static bool IsValidIndex(int index) => index >= 0 && index < RelicSetDefinition.PieceCount;
}
