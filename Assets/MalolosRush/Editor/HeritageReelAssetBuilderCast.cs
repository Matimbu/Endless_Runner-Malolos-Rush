using UnityEditor;
using UnityEngine;

/// <summary>
/// Reel engine v2 cast: reel-only copies of runner skins under ReelModels/_cast/, used as the people in reels
/// (Actor.modelResource, Ambient Crowd resource). The skins, their prefabs and materials in the game are untouched.
/// </summary>
public static partial class HeritageReelAssetBuilder
{
    static readonly string[] CastSkins = { "SK_Presidential_M", "SK_Barong_M", "SK_DelPilar_M", "SK_Farmer_M", "SK_Street_M", "Skin_Katipunero", "SK_Officer1899_M", "SK_HeneralLuna_M", "Skin_Singkaban_F_Test", "Skin_Student_Female" };

    [MenuItem("Tools/Malolos Rush/Heritage Reels/Make Reel Cast Copies")]
    static void MakeCastMenu() { Debug.Log("Heritage Reels cast: " + MakeCast()); }

    /// <summary>Copies each cast skin's visual prefab once. Returns "skinId=resource" lines.</summary>
    public static string MakeCast()
    {
        var sb = new System.Text.StringBuilder();
        foreach (var name in CastSkins)
        {
            var skin = AssetDatabase.LoadAssetAtPath<SkinDefinition>($"Assets/MalolosRush/Data/Skins/{name}.asset");
            if (skin == null || skin.visualPrefab == null) { sb.Append(name).Append("=MISSING; "); continue; }
            string existing = $"{ReelModelRoot}/_cast/Reel_{skin.skinId}_{skin.visualPrefab.name}.prefab";
            string res = AssetDatabase.LoadAssetAtPath<GameObject>(existing) != null
                ? existing.Substring(existing.IndexOf("/Resources/") + "/Resources/".Length).Replace(".prefab", "")
                : CopyModel(skin.visualPrefab, "_cast", skin.skinId);
            sb.Append(skin.skinId).Append('=').Append(res ?? "FAILED").Append("; ");
        }
        AssetDatabase.SaveAssets();
        return sb.ToString();
    }
}
