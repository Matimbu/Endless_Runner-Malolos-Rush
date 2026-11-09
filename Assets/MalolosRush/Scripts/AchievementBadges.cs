using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// ME Profile achievement badges (DON, 8 Nov 2026; coin and ink rules changed 10 Nov). Art is cut from the gold items in the Heritage
/// loading screen. Nothing is saved per badge: each one follows data the game already keeps.
///   Book  (Noli Scholar)    - owning the Jose Rizal outfit (not in the game yet: "coming soon").
///   Scroll (Sealed Oath)    - owning the Katipunero outfit.
///   Coin  (First Republic)  - every Heritage Museum reel unlocked.
///   Ink   (Pen of the 20)   - the Women of Malolos House (Bahay Paaralan) reel unlocked.
/// To change a requirement, edit <see cref="All"/>.
/// </summary>
public static class AchievementBadges
{
    public enum Rule { Outfit, AllReels, MuseumEntry }

    public sealed class Badge
    {
        public string id, title, icon, skinId, outfitName, museumEntryId, museumName;
        public Rule rule = Rule.Outfit;
        public Sprite Sprite => Resources.Load<Sprite>("Badges_v01/" + icon);
        /// <summary>Short phrase for "UNLOCKED BY: ..." / "TO UNLOCK: ...".</summary>
        /// <summary>The same rule as a finished deed, for "UNLOCKED BY: ...".</summary>
        public string Achieved => rule == Rule.AllReels ? "unlocking every Heritage Museum reel"
            : rule == Rule.MuseumEntry ? "unlocking the " + museumName + " reel"
            : "owning the " + outfitName + " outfit";
        public string Requirement => rule == Rule.AllReels ? "unlock every Heritage Museum reel"
            : rule == Rule.MuseumEntry ? "unlock the " + museumName + " reel"
            : "own the " + outfitName + " outfit";
    }

    public enum State { Earned, Locked, OutfitComingSoon }

    public static readonly Badge[] All =
    {
        new Badge { id = "rizal",      title = "Noli Scholar",   icon = "Badge_Book",   skinId = "SK_Rizal_M",      outfitName = "Jose Rizal" },
        new Badge { id = "katipunero", title = "Sealed Oath",    icon = "Badge_Scroll", skinId = "Skin_Katipunero", outfitName = "Katipunero" },
        new Badge { id = "aguinaldo",  title = "First Republic", icon = "Badge_Coin",   rule = Rule.AllReels },
        new Badge { id = "women",      title = "Pen of the 20",  icon = "Badge_Ink",    rule = Rule.MuseumEntry, museumEntryId = "heritage_house", museumName = "Women of Malolos House (Bahay Paaralan)" },
    };

    public static State StateOf(Badge badge, IReadOnlyList<SkinDefinition> skins)
    {
        switch (badge.rule)
        {
            case Rule.AllReels: return AllReelsUnlocked() ? State.Earned : State.Locked;
            case Rule.MuseumEntry: return EntryUnlocked(badge.museumEntryId) ? State.Earned : State.Locked;
        }
        var skin = Find(badge.skinId, skins);
        if (skin == null) return State.OutfitComingSoon;
        return SkinShop.IsOwned(skin) ? State.Earned : State.Locked;
    }

    public static int EarnedCount(IReadOnlyList<SkinDefinition> skins)
    {
        int n = 0;
        foreach (var b in All) if (StateOf(b, skins) == State.Earned) n++;
        return n;
    }

    static bool AllReelsUnlocked()
    {
        var catalog = HeritageMuseumCatalog.Load();
        if (catalog == null || catalog.entries == null) return false;
        int reels = 0;
        foreach (var e in catalog.entries)
        {
            if (e == null || e.Reel == null) continue;
            reels++;
            if (!e.IsUnlocked) return false;
        }
        return reels > 0;
    }

    static bool EntryUnlocked(string id)
    {
        var catalog = HeritageMuseumCatalog.Load();
        if (catalog == null || catalog.entries == null) return false;
        foreach (var e in catalog.entries) if (e != null && e.id == id) return e.IsUnlocked;
        return false;
    }

    static SkinDefinition Find(string skinId, IReadOnlyList<SkinDefinition> skins)
    {
        if (skins == null) return null;
        foreach (var s in skins) if (s != null && s.skinId == skinId) return s;
        return null;
    }
}
