using UnityEngine;

/// <summary>Menu access to the same set assets used by gameplay; no duplicate learning data.</summary>
[CreateAssetMenu(fileName = "RelicAlbumCatalog", menuName = "Malolos Rush/Relic Album Catalog")]
public sealed class RelicAlbumCatalog : ScriptableObject
{
    public SkinUnlockRequirements completionRequirements;
    public int DiscoveredCount => completionRequirements != null ? completionRequirements.CompletedLandmarks : CountUnlocked();
    int CountUnlocked() { int count = 0; foreach (var set in sets) if (set != null && RelicAlbumProgress.IsUnlocked(set)) count++; return count; }
    public RelicSetDefinition[] sets = new RelicSetDefinition[0];
    public static RelicAlbumCatalog Load() => Resources.Load<RelicAlbumCatalog>("RelicAlbumCatalog");
    public RelicSetDefinition Find(string relicId)
    {
        foreach (var set in sets)
            if (set != null && set.albumRelicId == relicId) return set;
        return null;
    }
}
