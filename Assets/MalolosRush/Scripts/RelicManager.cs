using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Tracks relic collection during a run and persists unlock history across runs via
/// PlayerPrefs (same save pattern as GameManager's high score / total coins).
///
/// Attach to an empty "RelicManager" GameObject in the GamePlay scene. Assign every
/// RelicDefinition asset in the game to All Relics (used for lookups and to know what to
/// mark unlocked - individual RelicPickups only need their own single relic assigned).
/// </summary>
public class RelicManager : MonoBehaviour
{
    public static RelicManager Instance { get; private set; }

    [Tooltip("Every relic definition in the game.")]
    [SerializeField] private List<RelicDefinition> allRelics = new();

    // Shared with MainMenuManager so the Achievements panel can read unlock state
    // without needing a RelicManager instance in the Main Menu scene.
    public const string RELIC_SAVE_PREFIX = "RelicUnlocked_";

    /// <summary>Fires whenever a relic is picked up this run (even if already unlocked from a previous run).</summary>
    public event System.Action<RelicDefinition> OnRelicCollected;

    public IReadOnlyList<RelicDefinition> AllRelics => allRelics;

    private void Awake()
    {
        Instance = this;
    }

    public bool IsUnlocked(RelicDefinition relic)
    {
        if (relic == null) return false;
        return PlayerPrefs.GetInt(RELIC_SAVE_PREFIX + relic.relicId, 0) == 1;
    }

    public void CollectRelic(RelicDefinition relic)
    {
        if (relic == null || !CloudSave.CanMutate) return;

        if (!TestRun.Active)
        {
            PlayerPrefs.SetInt(RELIC_SAVE_PREFIX + relic.relicId, 1);
            PlayerPrefs.Save(); CloudSave.ProgressChanged();
        }

        AudioManager.Play(AudioManager.Sfx.RelicPickup);

        OnRelicCollected?.Invoke(relic);
    }
}
