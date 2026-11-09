using System;
using UnityEngine;

/// <summary>Museum card table: artwork, category and the reel each card opens. Unlock state always comes from the reel's own rule
/// (HeritageReelLibrary) or the real skin save; nothing here stores or fakes progress. Art is listed as Resources paths so it loads only on this screen.</summary>
[CreateAssetMenu(fileName = "HeritageMuseumCatalog", menuName = "Malolos Rush/Heritage Museum Catalog")]
public sealed class HeritageMuseumCatalog : ScriptableObject
{
    public const string Folder = "HeritageMuseum_v01/";
    public enum Category { Landmarks, Culture, Outfits }

    [Serializable]
    public class Entry
    {
        public string id;
        public string displayName;
        public Category category;
        [Tooltip("Date/context line on the feature card. Empty = the reel's era.")]
        public string teaser;
        [Tooltip("Square card on the All tab. Empty = not in the 3 x 3 collection.")]
        public string gridArt;
        [Tooltip("Wide card on the Landmarks / Culture / Outfits tab. Empty = All tab only.")]
        public string wideArt;
        [Tooltip("Picture on the feature card. Empty = grid art, then wide art.")]
        public string featureArt;
        [Tooltip("Medallion on the wide card. Empty = the category icon.")]
        public string badgeArt;
        [Tooltip("HeritageReelDefinition.reelId. Empty = no reel made yet.")]
        public string reelId;
        [Tooltip("Only for cards without a reel: the skin that counts as unlocking this card.")]
        public string ownedSkinId;
        [Tooltip("Requirement text for cards without a reel. Cards with a reel use its unlockHint.")]
        public string requirement;
        [Tooltip("Existing reels with no pack art yet: listed under MORE REELS on the All tab.")]
        public bool moreShelf;

        public HeritageReelDefinition Reel => HeritageReelLibrary.ById(reelId);

        /// <summary>Heritage Relic price (HeritageRelicPrices). 0 = not sold; the card keeps only its own unlock rule.</summary>
        public int RelicCost => HeritageRelicPrices.Museum(id);
        public bool IsBought => !string.IsNullOrEmpty(id) && PlayerPrefs.GetInt(BoughtPrefix + id, 0) == 1;
        /// <summary>Locked, sold for relics, and has a reel to open once bought.</summary>
        public bool CanBuy => !IsUnlocked && RelicCost > 0 && Reel != null;
        /// <summary>One purchase through the shared wallet: deducts once and saves the unlock in the same write.</summary>
        public bool TryBuy() => CanBuy && RelicWallet.TryBuy(BoughtPrefix + id, RelicCost);

        public bool IsUnlocked
        {
            get
            {
                if (AdminMode.UnlockAll) return true;   // Developer Mode always wins, including exhibits that cost Heritage Keys (AdminMode rule 2)
                if (IsBought) return true;   // bought with relics: permanent
                if (RelicCost > 0) return false; // Museum exhibits require their own key purchase.
                var reel = Reel;
                if (reel != null) return HeritageReelLibrary.IsUnlocked(reel);
                if (string.IsNullOrEmpty(ownedSkinId)) return false;
                return HeritageReelLibrary.AdminUnlockAll || PlayerPrefs.GetInt("SkinOwned_" + ownedSkinId, 0) == 1;
            }
        }

        public string Teaser
        {
            get
            {
                if (!string.IsNullOrEmpty(teaser)) return teaser;
                var reel = Reel;
                return reel != null ? reel.era : "";
            }
        }

        public string Requirement
        {
            get
            {
                var reel = Reel;
                if (reel != null && !string.IsNullOrEmpty(reel.unlockHint)) return reel.unlockHint;
                return string.IsNullOrEmpty(requirement) ? "Keep exploring to unlock" : requirement;
            }
        }
    }

    public Entry[] entries = new Entry[0];

    /// <summary>Save key prefix for a Museum card bought with Heritage Relics (+ Entry.id).</summary>
    public const string BoughtPrefix = "MuseumUnlocked_v1_";

    /// <summary>True when a card that opens this reel was bought, so the reel also plays from the landmark's Album card.</summary>
    public static bool IsReelBought(string reelId)
    {
        var catalog = Load();
        if (catalog == null || string.IsNullOrEmpty(reelId)) return false;
        foreach (var e in catalog.entries) if (e != null && e.reelId == reelId && e.IsBought) return true;
        return false;
    }

    public static HeritageMuseumCatalog Load() => Resources.Load<HeritageMuseumCatalog>(Folder + "HeritageMuseumCatalog");
    public static Sprite Art(string path) => string.IsNullOrEmpty(path) ? null : Resources.Load<Sprite>(Folder + path);
}
