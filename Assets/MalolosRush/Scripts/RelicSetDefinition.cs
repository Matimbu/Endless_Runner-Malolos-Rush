using System;
using UnityEngine;

/// <summary>Educational three-piece set data, separate from legacy relic/Album saves.</summary>
[CreateAssetMenu(fileName = "RelicSet_", menuName = "Malolos Rush/Three Piece Relic Set")]
public sealed class RelicSetDefinition : ScriptableObject
{
    public const int PieceCount = 3;
    public const int QuizChoiceCount = 3;
    public enum ReviewStatus { Verify, Approved }

    [Serializable]
    public class PieceFact
    {
        [TextArea] public string text;
        public string sourceUrl;
        public ReviewStatus reviewStatus = ReviewStatus.Verify;
    }

    [Serializable]
    public class QuizQuestion
    {
        public string questionId;
        [Range(0, PieceCount - 1)] public int factIndex;
        [Tooltip("Every fact tested by this question. Empty uses the original factIndex.")]
        public int[] requiredFactIndices = new int[0];
        [TextArea] public string prompt;
        public string[] choices = new string[QuizChoiceCount];
        [Range(0, QuizChoiceCount - 1)] public int correctChoice;
        public ReviewStatus reviewStatus = ReviewStatus.Verify;

        public bool RequiresFact(int index)
        {
            if (requiredFactIndices == null || requiredFactIndices.Length == 0) return index == factIndex;
            for (int i = 0; i < requiredFactIndices.Length; i++) if (requiredFactIndices[i] == index) return true;
            return false;
        }

        public bool IsConfigured(RelicSetDefinition set)
        {
            if (set == null || set.GetFact(factIndex) == null || string.IsNullOrWhiteSpace(questionId)
                || string.IsNullOrWhiteSpace(prompt) || choices == null || choices.Length != QuizChoiceCount
                || correctChoice < 0 || correctChoice >= choices.Length) return false;
            if (requiredFactIndices != null)
                for (int i = 0; i < requiredFactIndices.Length; i++)
                {
                    if (set.GetFact(requiredFactIndices[i]) == null) return false;
                    for (int j = 0; j < i; j++) if (requiredFactIndices[i] == requiredFactIndices[j]) return false;
                }
            for (int i = 0; i < choices.Length; i++)
            {
                if (string.IsNullOrWhiteSpace(choices[i])) return false;
                for (int j = 0; j < i; j++)
                    if (string.Equals(choices[i], choices[j], StringComparison.OrdinalIgnoreCase)) return false;
            }
            return true;
        }
    }

    [Tooltip("Stable ID for the new set mode. Never reuse a legacy relic save key.")]
    public string setId;
    public string landmarkName;
    [Tooltip("Existing road-zone index; -1 keeps world pickups pending until a real placement is approved.")]
    public int roadZoneIndex = -1;
    public bool hasCollectionWindow;
    public Vector3 collectionCenter;
    [Min(30)] public float collectionRadius = 120;
    public Sprite icon;
    public string[] relicNames = new string[PieceCount];
    public PieceFact[] facts = new PieceFact[PieceCount];
    public QuizQuestion[] quizQuestions = new QuizQuestion[0];

    [Header("Quiz-earned Album story (separate from legacy nine-piece saves)")]
    public string albumRelicId;
    public Sprite albumGameRender;
    public Sprite albumRealPhoto;
    [TextArea] public string albumHistory;
    [TextArea] public string albumFunFact;
    public string albumHistorySourceUrl;
    public string albumPhotoSourceUrl;
    public string albumPhotoCredit;
    public ReviewStatus albumReviewStatus = ReviewStatus.Verify;

    public PieceFact GetFact(int pieceIndex)
        => pieceIndex >= 0 && pieceIndex < PieceCount && facts != null && pieceIndex < facts.Length
            ? facts[pieceIndex] : null;

    public bool IsConfigured
    {
        get
        {
            if (string.IsNullOrWhiteSpace(setId) || facts == null || facts.Length != PieceCount) return false;
            for (int i = 0; i < PieceCount; i++)
                if (facts[i] == null || string.IsNullOrWhiteSpace(facts[i].text)) return false;
            return true;
        }
    }
}
