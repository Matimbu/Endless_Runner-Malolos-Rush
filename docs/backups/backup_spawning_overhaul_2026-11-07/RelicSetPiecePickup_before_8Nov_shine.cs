using UnityEngine;

/// <summary>Collects one distinct educational piece; never calls the legacy unlock path.</summary>
[RequireComponent(typeof(SphereCollider))]
public sealed class RelicSetPiecePickup : MonoBehaviour
{
    [SerializeField] private RelicRunProgress progress;
    [SerializeField] private RelicSetDefinition definition;
    [SerializeField, Range(0, RelicSetDefinition.PieceCount - 1)] private int pieceIndex;

    public int PieceIndex => pieceIndex;
    public RelicRunProgress Progress => progress;

    public void Configure(RelicRunProgress run, int index)
    {
        progress = run; definition = run.Definition; pieceIndex = index;
    }
    private void Reset() => GetComponent<SphereCollider>().isTrigger = true;

    private void OnTriggerEnter(Collider other)
    {
        var player = other.GetComponentInParent<PlayerController>();
        if (player != null) TryCollect(player);
    }

    public bool TryCollect(PlayerController player)
    {
        if (!isActiveAndEnabled || player == null || player.IsGameOver
            || player.gameObject.scene != gameObject.scene || progress == null) return false;
        var game = GameManager.Instance;
        if (game != null && (game.IsGameOver || game.IsPaused)) return false;
        if (!progress.TryCollect(definition, pieceIndex)) return false;

        AudioManager.PlayRelicProgress(progress.CollectedCount);
        if (GetComponent<PooledObject>() != null && RoadSpawner.Instance != null) RoadSpawner.Instance.CollectObject(gameObject);
        else gameObject.SetActive(false);
        return true;
    }
}
