using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// ME Profile achievement badges (DON, 8 Nov 2026). Art is cut from the gold items in the Heritage
/// loading screen. A badge is earned by owning its outfit, so it needs no save key of its own:
/// it follows SkinShop ownership (and Cloud Save) automatically.
/// To change a requirement, edit the skinId / outfit name in <see cref="All"/>.
/// </summary>
public static class AchievementBadges
{
    public sealed class Badge
    {
        public string id, title, icon, skinId, outfitName;
        public Sprite Sprite => Resources.Load<Sprite>("Badges_v01/" + icon);
    }

    public enum State { Earned, Locked, OutfitComingSoon }

    // Book = Jose Rizal, Scroll = Katipunero, Coin = Emilio Aguinaldo (Presidential), Ink = Women of Malolos.
    // SK_Rizal_M and Skin_WomenOfMalolos_F are not in the game yet: those badges stay "coming soon"
    // until an outfit with that exact skinId is added to the catalogue.
    public static readonly Badge[] All =
    {
        new Badge { id = "rizal",      title = "Noli Scholar",  icon = "Badge_Book",   skinId = "SK_Rizal_M",            outfitName = "Jose Rizal" },
        new Badge { id = "katipunero", title = "Sealed Oath",   icon = "Badge_Scroll", skinId = "Skin_Katipunero",       outfitName = "Katipunero" },
        new Badge { id = "aguinaldo",  title = "First Republic", icon = "Badge_Coin",  skinId = "SK_Presidential_M",     outfitName = "Emilio Aguinaldo (Presidential)" },
        new Badge { id = "women",      title = "Pen of the 20", icon = "Badge_Ink",    skinId = "Skin_WomenOfMalolos_F", outfitName = "Women of Malolos" },
    };

    public static State StateOf(Badge badge, IReadOnlyList<SkinDefinition> skins)
    {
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

    static SkinDefinition Find(string skinId, IReadOnlyList<SkinDefinition> skins)
    {
        if (skins == null) return null;
        foreach (var s in skins) if (s != null && s.skinId == skinId) return s;
        return null;
    }
}
