using System.Collections.Generic;
using UnityEngine;

/// <summary>One small, transparent pictogram per museum entry, shared by ledger and museum badges.</summary>
public static class MuseumStampArt
{
    static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();
    public static Sprite For(HeritageMuseumCatalog.Entry entry)
    {
        if (entry == null || string.IsNullOrEmpty(entry.id)) return null;
        if (!Cache.TryGetValue(entry.id, out var sprite) || sprite == null)
        {
            sprite = Resources.Load<Sprite>("MuseumStamps_v01/" + entry.id);
            if (sprite == null) sprite = HeritageMuseumCatalog.Art(entry.gridArt) ?? HeritageMuseumCatalog.Art(entry.badgeArt);
            if (sprite != null) Cache[entry.id] = sprite;
        }
        return sprite;
    }
}
