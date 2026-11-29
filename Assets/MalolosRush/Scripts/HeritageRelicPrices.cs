using System;
using UnityEngine;

/// <summary>The one place Heritage Relic prices live (3 Nov 2026 relic economy). Edit the asset at
/// Resources/HeritageRelicPrices; if the asset is missing the defaults below are used. Skin rows use SkinDefinition.skinId,
/// Museum rows use HeritageMuseumCatalog.Entry.id. 0 or no row = not sold for relics (the item keeps its own unlock rule).</summary>
[CreateAssetMenu(fileName = "HeritageRelicPrices", menuName = "Malolos Rush/Heritage Relic Prices")]
public sealed class HeritageRelicPrices : ScriptableObject
{
    [Serializable] public struct Price { public string id; [Min(0)] public int relics; }

    [Tooltip("Runner Outfits. Free starting uniforms are ownedByDefault on the skin and need no row.")]
    public Price[] outfits = DefaultOutfits();
    [Tooltip("Heritage Museum cards. Outfit cards unlock with their outfit and need no row.")]
    public Price[] museum = DefaultMuseum();

    static Price P(string id, int relics) => new Price { id = id, relics = relics };

    static Price[] DefaultOutfits() => new[]
    {
        P("SK_Street_M", 15), P("SK_PE_Mixamo_M", 15),   // the two PE entries share one price; only one is listed at a time
        P("SK_Farmer_M", 20), P("Skin_Katipunero", 25), P("SK_Barong_M", 30), P("SK_Officer1899_M", 35),
        P("SK_DelPilar_M", 40), P("SK_Festival_M", 45),
        P("SK_Presidential_M", 55),   // listed for reference; its "complete all landmarks" rule is kept, so it is not sold
        P("SK_HeneralLuna_M", 65), P("Skin_Singkaban_F_Test", 85),
    };

    static Price[] DefaultMuseum() => new[]
    {
        P("silver_karatig", 10), P("ensaymada", 10), P("inipit", 10), P("kalesa", 10),
        P("casa_real", 20), P("heritage_house", 20), P("malolos_cathedral", 20), P("bautista_house", 25),
        P("barasoain_church", 30), P("singkaban_powerup", 30), P("barong_tagalog", 20), P("katipunero", 25),
        P("officer_1899", 35), P("del_pilar", 35), P("heneral_luna", 40), P("singkaban_suit", 40),
        P("presidential_suit", 50), P("golden_crown", 50),
    };

    static HeritageRelicPrices loaded;
    static bool triedLoad;
    static HeritageRelicPrices Table
    {
        get
        {
            if (!triedLoad) { triedLoad = true; loaded = Resources.Load<HeritageRelicPrices>("HeritageRelicPrices"); }
            if (loaded == null) loaded = CreateInstance<HeritageRelicPrices>();   // defaults
            return loaded;
        }
    }

    static int Find(Price[] list, string id)
    {
        if (list == null || string.IsNullOrEmpty(id)) return 0;
        foreach (var p in list) if (p.id == id) return Mathf.Max(0, p.relics);
        return 0;
    }

    public static int Outfit(string skinId) => Find(Table.outfits, skinId);
    /// <summary>29 Nov 2026 (DON: "the mix of coins and keys for skins"): the top outfits also cost coins, so the bigger coin income
    /// (Bonanza, Relic Fever) has a real use. Keys stay the main gate; the cheap outfits (15-25 keys) stay keys only.</summary>
    public static int OutfitCoins(string skinId)
    {
        switch (skinId)
        {
            case "SK_Barong_M": return 800;
            case "SK_Officer1899_M": return 1200;
            case "SK_DelPilar_M": return 1500;
            case "SK_Festival_M": return 2000;
            case "SK_HeneralLuna_M": return 3000;
            case "Skin_Singkaban_F_Test": return 4000;
            default: return 0;
        }
    }
    public static int Museum(string entryId) => Find(Table.museum, entryId);
}
