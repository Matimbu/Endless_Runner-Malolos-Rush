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

    // 8 Nov (DON: "visualize the effect on every pickup"): a gold sunburst and a collect flash
    static readonly Color PieceGold = new Color(1f, .78f, .35f);
    private void Awake() => PickupShine.Attach(gameObject, PieceGold, null, 2.6f);
    private void OnEnable() { var shine = GetComponent<PickupShine>(); if (shine != null) shine.enabled = true; }   // pooled: the sunburst comes back with the next spawn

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
        var shine = GetComponent<PickupShine>(); if (shine != null) shine.enabled = false;   // 15 Nov (DON): the sunburst vanishes the moment it is taken
        PickupShine.Burst(transform.position, PieceGold);
        if (GetComponent<PooledObject>() != null && RoadSpawner.Instance != null) RoadSpawner.Instance.CollectObject(gameObject);
        else gameObject.SetActive(false);
        return true;
    }
}
