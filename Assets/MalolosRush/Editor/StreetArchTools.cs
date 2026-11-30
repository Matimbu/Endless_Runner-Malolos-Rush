using System.Collections.Generic;
using MalolosRush.EditorTools;
using UnityEditor;
using UnityEngine;

/// <summary>30 Nov 2026 (Claude Code; a panelist: "an arch or something so the player knows where we are when running, be fancy").
/// Writes Resources/StreetArch_Layout.json: one gateway 26 m into each named street of the route (centre line + direction).
/// Scripts/StreetArch.cs builds the gateway at runtime as the runner comes up to it.</summary>
static class StreetArchTools
{
    [System.Serializable] class Gate { public float x, z, dx, dz; public string title, sub; }
    [System.Serializable] class Layout { public List<Gate> gates = new List<Gate>(); }

    static readonly Dictionary<string, (string title, string sub)> Streets = new Dictionary<string, (string, string)>
    {
        ["Paseo"] = ("PASEO DEL CONGRESO", "MALOLOS, BULACAN"),
        ["Jacinto"] = ("JACINTO STREET", "LUMANG BAYAN NG MALOLOS"),
        ["SouthStreet"] = ("SOUTH STREET", "PATUNGONG KATEDRAL"),
        ["LuceroMarket"] = ("LUCERO STREET", "PAMILIHANG BAYAN"),
        ["MacArthur"] = ("MACARTHUR HIGHWAY", "MALOLOS, BULACAN"),
    };

    [MenuItem("Tools/Malolos Rush/Street Arches: Place")]
    public static void Place()
    {
        var layout = new Layout(); var C = MalolosRoute.Corners;
        for (int i = 0; i < C.Length; i++)
        {
            if (!Streets.TryGetValue(MalolosRoute.LegNames[i], out var n)) continue;
            Vector3 dir = MalolosRoute.LegDir(i); var p = C[i].p + dir * 26f;
            layout.gates.Add(new Gate { x = p.x, z = p.z, dx = dir.x, dz = dir.z, title = n.title, sub = n.sub });
        }
        const string path = "Assets/MalolosRush/Art/StreetLife_v01/Resources/StreetArch_Layout.json";
        System.IO.File.WriteAllText(path, JsonUtility.ToJson(layout));
        AssetDatabase.ImportAsset(path);
        Debug.Log("[StreetArch] " + layout.gates.Count + " gateways");
    }
}
