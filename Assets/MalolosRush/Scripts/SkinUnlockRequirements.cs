using System;
using UnityEngine;

/// <summary>Explicit landmark milestones. A matching old 9/9 can substitute for that landmark's quiz.</summary>
[CreateAssetMenu(fileName = "SkinRequirements_", menuName = "Malolos Rush/Skin Unlock Requirements")]
public sealed class SkinUnlockRequirements : ScriptableObject
{
    public const string PhotoCompletionPrefix = "PhotoPuzzleCompleted_v1_";
    [Tooltip("Enable only when the team's full required content checklist/IDs are finalized.")]
    public bool contentChecklistApproved;
    public string[] requiredQuizSetIds = new string[0];
    [Tooltip("Parallel to requiredQuizSetIds. Empty entry means no proven legacy match. Never map one old relic to multiple landmarks.")]
    public string[] legacyAlbumRelicIds = new string[0];
    [Tooltip("Optional requirements for future extras; Presidential leaves this empty. No photo system is implemented here.")]
    public string[] requiredPhotoPuzzleIds = new string[0];

    static bool ValidIds(string[] ids)
    {
        if (ids == null || ids.Length == 0) return false;
        for (int i = 0; i < ids.Length; i++)
        {
            if (string.IsNullOrWhiteSpace(ids[i])) return false;
            for (int j = 0; j < i; j++) if (string.Equals(ids[i], ids[j], StringComparison.Ordinal)) return false;
        }
        return true;
    }
    bool ValidLegacyMapping
    {
        get
        {
            if (legacyAlbumRelicIds == null || legacyAlbumRelicIds.Length == 0) return true;
            if (requiredQuizSetIds == null || legacyAlbumRelicIds.Length != requiredQuizSetIds.Length) return false;
            for (int i = 0; i < legacyAlbumRelicIds.Length; i++)
            {
                string id = legacyAlbumRelicIds[i];
                if (string.IsNullOrEmpty(id)) continue;
                if (string.IsNullOrWhiteSpace(id)) return false;
                for (int j = 0; j < i; j++) if (string.Equals(id, legacyAlbumRelicIds[j], StringComparison.Ordinal)) return false;
            }
            return true;
        }
    }
    public bool IsConfigured => contentChecklistApproved && ValidIds(requiredQuizSetIds) && ValidLegacyMapping
        && (requiredPhotoPuzzleIds == null || requiredPhotoPuzzleIds.Length == 0 || ValidIds(requiredPhotoPuzzleIds));
    public bool IsComplete => IsConfigured && CompletedLandmarks == requiredQuizSetIds.Length
        && CompletedPhotos == (requiredPhotoPuzzleIds != null ? requiredPhotoPuzzleIds.Length : 0);
    public int CompletedLandmarks
    {
        get
        {
            int count = 0;
            if (requiredQuizSetIds == null) return 0;
            for (int i = 0; i < requiredQuizSetIds.Length; i++)
            {
                string quizId = requiredQuizSetIds[i];
                bool quiz = !string.IsNullOrWhiteSpace(quizId) && PlayerPrefs.GetInt(RelicAlbumProgress.KeyPrefix + quizId, 0) == 1;
                string legacyId = legacyAlbumRelicIds != null && i < legacyAlbumRelicIds.Length ? legacyAlbumRelicIds[i] : null;
                if (!string.IsNullOrWhiteSpace(quizId) && (quiz || RelicAlbumProgress.IsLegacyComplete(legacyId))) count++;
            }
            return count;
        }
    }
    // Accuracy/streak systems can use quiz-only counts without pretending an old puzzle was a quiz pass.
    public int CompletedQuizzes => Count(requiredQuizSetIds, RelicAlbumProgress.KeyPrefix);
    public int CompletedPhotos => Count(requiredPhotoPuzzleIds, PhotoCompletionPrefix);
    static int Count(string[] ids, string prefix)
    {
        int count = 0;
        if (ids != null) foreach (string id in ids)
            if (!string.IsNullOrWhiteSpace(id) && PlayerPrefs.GetInt(prefix + id, 0) == 1) count++;
        return count;
    }
}
