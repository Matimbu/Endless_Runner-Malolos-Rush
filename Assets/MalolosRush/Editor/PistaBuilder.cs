// 22 Nov 2026 (DON: "more interesting engaging interactive features, mini games"): the two base materials for the Pista mini-games' world props
// (Scripts/PistaGames.cs). BentLit, like the Baha water, so the props curve with the world and no new shader is needed in a build.
// PistaGames tints runtime copies of these. Re-running keeps the assets (and their GUIDs).
using UnityEditor;
using UnityEngine;

public static class PistaBuilder
{
    const string Folder = "Assets/MalolosRush/Resources/Pista";

    [MenuItem("Malolos Rush/Build Pista Mini-game Materials")]
    public static void Build()
    {
        if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/MalolosRush/Resources", "Pista");
        Make("M_PistaBase", false);
        Make("M_PistaGlow", true);
        AssetDatabase.SaveAssets();
        Debug.Log("[PistaBuilder] materials ready in " + Folder);
    }

    static void Make(string name, bool glow)
    {
        var shader = Shader.Find("MalolosRush/BentLit");
        if (shader == null) shader = Shader.Find("Universal Render Pipeline/Lit");
        string path = Folder + "/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        bool fresh = m == null;
        if (fresh) m = new Material(shader); else m.shader = shader;
        m.SetColor("_BaseColor", Color.white);
        m.SetFloat("_Smoothness", .35f);
        m.SetFloat("_Metallic", 0f);
        m.SetFloat("_Surface", 0f);
        if (glow) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", new Color(.6f, .45f, .1f)); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive; }
        else m.DisableKeyword("_EMISSION");
        if (fresh) AssetDatabase.CreateAsset(m, path); else EditorUtility.SetDirty(m);
    }
}
