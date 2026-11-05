using System.Collections.Generic;
using UnityEngine;

/// <summary>Character and outfit choices for Profile. SkinShop remains the ownership and gameplay save layer.</summary>
public static class WardrobeSelection
{
    const string FemaleOutfitKey = "MalolosRush.FemaleOutfit";
    public const string MaleStudent = "Skin_Student";
    public const string FemaleUniform = "Skin_Student_Female";
    public const string FemaleSingkaban = "Skin_Singkaban_F_Test";

    public static bool IsFemale(string skinId) => skinId == FemaleUniform || skinId == FemaleSingkaban;

    public static bool IsFemale(SkinDefinition skin) => skin != null &&
        (skin.gender == SkinDefinition.Gender.Female ||
        (skin.gender == SkinDefinition.Gender.Unspecified && IsFemale(skin.skinId)));

    public static bool IsMaleSet(SkinDefinition skin) => skin != null && !IsFemale(skin)
        && !string.IsNullOrWhiteSpace(skin.setId);

    static SkinDefinition Find(IReadOnlyList<SkinDefinition> skins, string id)
    {
        if (skins == null) return null;
        foreach (var skin in skins)
            if (skin != null && skin.skinId == id) return skin;
        return null;
    }

    public static bool TryChooseCharacter(IReadOnlyList<SkinDefinition> skins, bool female)
    {
        if (!CloudSave.CanMutate) return false;
        string current = SkinShop.GetEquippedId();
        if (IsFemale(current))
        {
            PlayerPrefs.SetString(FemaleOutfitKey, current);
            PlayerPrefs.Save(); CloudSave.ProgressChanged();
        }
        string id = female ? PlayerPrefs.GetString(FemaleOutfitKey, FemaleUniform) : MaleStudent;
        var target = Find(skins, id);
        if (target == null && female) target = Find(skins, FemaleUniform);
        return target != null && SkinShop.TryEquip(target);
    }

    public static bool TryChooseFemaleOutfit(IReadOnlyList<SkinDefinition> skins, string id)
    {
        if (!IsFemale(SkinShop.GetEquippedId()) || !IsFemale(id)) return false;
        var target = Find(skins, id);
        if (target == null || !SkinShop.TryEquip(target)) return false;
        PlayerPrefs.SetString(FemaleOutfitKey, id);
        PlayerPrefs.Save(); CloudSave.ProgressChanged();
        return true;
    }
}
