using System.Collections.Generic;
using UnityEngine;

/// <summary>Looks reels up by the existing Album set ID. Unlock state is derived from RelicAlbumProgress; nothing is saved.</summary>
public static class HeritageReelLibrary
{
    static HeritageReelDefinition[] all;

    static readonly string[] Order = { "barasoain", "malolos_congress_delegates", "pedro_paterno", "casa_real", "malolos_cathedral", "bautista_house", "women_of_malolos", "heneral_luna", "presidential_outfit", "katipunero", "singkaban_outfit", "singkaban_powerup", "karatig", "kalesa", "inipit", "ensaymada", "old_malolos_house", "old_malolos_stone_house" };

    /// <summary>Every playable reel, in Museum shelf order (unknown IDs follow alphabetically).</summary>
    public static List<HeritageReelDefinition> All()
    {
        if (all == null) all = Resources.LoadAll<HeritageReelDefinition>("HeritageReels");
        var list = new List<HeritageReelDefinition>();
        foreach (var r in all) if (r != null && r.IsPlayable) list.Add(r);
        list.Sort((a, b) =>
        {
            int ia = System.Array.IndexOf(Order, a.reelId), ib = System.Array.IndexOf(Order, b.reelId);
            if (ia < 0) ia = 99; if (ib < 0) ib = 99;
            return ia != ib ? ia.CompareTo(ib) : string.Compare(a.reelId, b.reelId, System.StringComparison.Ordinal);
        });
        return list;
    }

    public const string AdminKey = AdminMode.Key;
    /// <summary>Testing switch (Settings, PIN protected): shows every reel as unlocked. Changes no progress or save data.</summary>
    public static bool AdminUnlockAll
    {
        get => AdminMode.UnlockAll;
        set => AdminMode.UnlockAll = value;
    }

    const string PowerUpKey = "HeritageReel_PowerUpCollected_";

    /// <summary>Called when a power-up is activated in a run. One boolean flag; old players who upgraded it count too (see IsUnlocked).</summary>
    public static void MarkPowerUpCollected(string powerUpName)
    {
        if (!CloudSave.CanMutate) return;
        if (string.IsNullOrEmpty(powerUpName) || PlayerPrefs.GetInt(PowerUpKey + powerUpName, 0) == 1) return;
        PlayerPrefs.SetInt(PowerUpKey + powerUpName, 1);
        PlayerPrefs.Save(); CloudSave.ProgressChanged();
    }

    /// <summary>Derived from real progress or a Museum relic purchase. Nothing here spends currency or writes progress except the power-up flag above.</summary>
    public static bool IsUnlocked(HeritageReelDefinition reel)
    {
        if (reel == null) return false;
        if (AdminUnlockAll) return true;
        if (HeritageMuseumCatalog.IsReelBought(reel.reelId)) return true;   // bought in the Museum with Heritage Relics
        switch (reel.unlockRule)
        {
            case HeritageReelDefinition.UnlockRule.Open: return true;
            case HeritageReelDefinition.UnlockRule.AlbumStory:
            {
                if (string.IsNullOrEmpty(reel.setId)) return true;
                var catalog = RelicAlbumCatalog.Load();
                if (catalog == null) return false;
                foreach (var set in catalog.sets) if (set != null && set.setId == reel.setId) return RelicAlbumProgress.IsUnlocked(set);
                return false;
            }
            case HeritageReelDefinition.UnlockRule.SkinOwned:
                return !string.IsNullOrEmpty(reel.unlockId) && PlayerPrefs.GetInt("SkinOwned_" + reel.unlockId, 0) == 1;
            case HeritageReelDefinition.UnlockRule.PowerUpCollected:
                return !string.IsNullOrEmpty(reel.unlockId)
                    && (PlayerPrefs.GetInt(PowerUpKey + reel.unlockId, 0) == 1
                        || PlayerPrefs.GetInt("PowerUpLevel_" + reel.unlockId, 1) > 1);   // an upgraded power-up was certainly collected
            case HeritageReelDefinition.UnlockRule.StopVisited:
            {
                if (string.IsNullOrEmpty(reel.unlockId)) return false;
                var r = RunLedger.Load();
                if (r == null || r.routeStops == null) return false;
                for (int i = 0; i < r.routeStops.Length && i < 31; i++)
                    if (r.routeStops[i] != null && r.routeStops[i].IndexOf(reel.unlockId, System.StringComparison.OrdinalIgnoreCase) >= 0
                        && (r.exploredMask & (1 << i)) != 0) return true;
                return false;
            }
        }
        return false;
    }

    public static HeritageReelDefinition ById(string reelId)
    {
        if (string.IsNullOrWhiteSpace(reelId)) return null;
        if (all == null) all = Resources.LoadAll<HeritageReelDefinition>("HeritageReels");
        foreach (var r in all) if (r != null && r.reelId == reelId && r.IsPlayable) return r;
        return null;
    }

    public static HeritageReelDefinition ForSet(string setId)
    {
        if (string.IsNullOrWhiteSpace(setId)) return null;
        if (all == null) all = Resources.LoadAll<HeritageReelDefinition>("HeritageReels");
        foreach (var r in all) if (r != null && r.setId == setId && r.IsPlayable) return r;
        return null;
    }
}
