using System;
using UnityEngine;

/// <summary>Independent, free head cosmetic selection. Outfit ownership stays with SkinShop.</summary>
public static class HeadwearSelection
{
    const string Key = "MalolosRush.Headwear";
    public const string None = "None";
    public const string SingkabanFlowers = "SingkabanFlowers";
    public static event Action Changed;
    // 13 Nov 2026 (DON, defense build): the Flowers headpiece is hidden because the paper does not include it.
    // The saved choice is kept untouched; set Enabled back to true to bring the button and headpiece back.
    public const bool Enabled = false;
    public static bool IsFlowersEquipped => Enabled && PlayerPrefs.GetString(Key, None) == SingkabanFlowers;
    public static bool Supports(string skinId) => skinId == "Skin_Student_Female" || skinId == "Skin_Singkaban_F_Test";
    public static void Equip(string id)
    {
        if (!CloudSave.CanMutate) return;
        if (id != None && id != SingkabanFlowers) return;
        if (PlayerPrefs.GetString(Key, None) == id) return;
        PlayerPrefs.SetString(Key, id);
        PlayerPrefs.Save(); CloudSave.ProgressChanged();
        Changed?.Invoke();
    }
}
