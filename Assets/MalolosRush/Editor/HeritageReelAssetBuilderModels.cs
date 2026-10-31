using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Gives every reel its OWN model copy (and its own materials) under Art/Reels/Resources/ReelModels/&lt;reelId&gt;/.
/// The in-game prefabs, materials and skins are never modified. Reel assets then point at the copy by Resources path,
/// so the copy loads only while a reel plays. To use a higher-quality model, replace the copy (or change
/// Stage Resource on the reel asset) - gameplay is unaffected.
/// </summary>
public static partial class HeritageReelAssetBuilder
{
    const string ReelModelRoot = "Assets/MalolosRush/Art/Reels/Resources/ReelModels";

    [MenuItem("Tools/Malolos Rush/Heritage Reels/Make Separate Reel Model Copies")]
    static void MakeCopiesMenu() { Debug.Log("Heritage Reels: " + MakeReelCopies()); }

    /// <summary>Idempotent: reels that already have a Stage Resource are skipped. Returns a summary.</summary>
    public static string MakeReelCopies()
    {
        int made = 0, skipped = 0, failed = 0;
        foreach (var guid in AssetDatabase.FindAssets("t:HeritageReelDefinition"))
        {
            string defPath = AssetDatabase.GUIDToAssetPath(guid);
            var d = AssetDatabase.LoadAssetAtPath<HeritageReelDefinition>(defPath);
            if (d == null || string.IsNullOrEmpty(d.reelId)) continue;
            bool changed = false;
            if (string.IsNullOrEmpty(d.stageResource) && d.stagePrefab != null)
            {
                string res = CopyModel(d.stagePrefab, d.reelId, "Main");
                if (res != null) { d.stageResource = res; d.stagePrefab = null; changed = true; made++; } else failed++;
            }
            else skipped++;
            if (d.props != null)
                for (int i = 0; i < d.props.Length; i++)
                {
                    var pr = d.props[i];
                    if (pr == null || pr.prefab == null || !string.IsNullOrEmpty(pr.resource)) continue;
                    string res = CopyModel(pr.prefab, d.reelId, "Prop" + i);
                    if (res != null) { pr.resource = res; pr.prefab = null; changed = true; made++; } else failed++;
                }
            if (changed) EditorUtility.SetDirty(d);
        }
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        File.WriteAllText(Path.Combine(ReelModelRoot, "..", "README_REEL_MODELS.txt"),
            "Reel-only models.\r\n\r\nEach reel has its own copy of its model and its own materials in ReelModels/<reelId>/.\r\n" +
            "Edit or replace them freely: the in-game prefabs and materials are separate and untouched.\r\n" +
            "To use a higher-quality model: import it under ReelModels/<reelId>/, make a prefab, and set 'Stage Resource' on\r\n" +
            "Assets/MalolosRush/UI/Resources/HeritageReels/Reel_<name>.asset to its path (without Assets/.../Resources/ or extension).\r\n" +
            "Reel models are loaded only while a reel plays and released afterwards.\r\n");
        AssetDatabase.Refresh();
        return $"copied {made} model(s), skipped {skipped}, failed {failed}";
    }

    static string CopyModel(GameObject source, string reelId, string tag)
    {
        string srcPath = AssetDatabase.GetAssetPath(source);
        if (string.IsNullOrEmpty(srcPath)) return null;
        string folder = $"{ReelModelRoot}/{reelId}";
        Directory.CreateDirectory(folder);
        AssetDatabase.Refresh();
        string name = Path.GetFileNameWithoutExtension(srcPath);
        string ext = Path.GetExtension(srcPath).ToLowerInvariant();
        string dst = $"{folder}/Reel_{tag}_{name}.prefab";
        if (ext == ".prefab")
        {
            if (!AssetDatabase.CopyAsset(srcPath, dst)) { Debug.LogWarning("Heritage Reels: could not copy " + srcPath); return null; }
        }
        else
        {
            // Model files (FBX): wrap an instance in a new prefab asset.
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(source);
            PrefabUtility.SaveAsPrefabAsset(inst, dst);
            Object.DestroyImmediate(inst);
        }

        // Own materials: clone every material the copy uses so editing them never touches the game's materials.
        var root = PrefabUtility.LoadPrefabContents(dst);
        try
        {
            var map = new Dictionary<Material, Material>();
            string matFolder = folder + "/Materials";
            Directory.CreateDirectory(matFolder);
            AssetDatabase.Refresh();
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                var shared = r.sharedMaterials;
                bool any = false;
                for (int i = 0; i < shared.Length; i++)
                {
                    var m = shared[i];
                    if (m == null) continue;
                    if (!map.TryGetValue(m, out var clone))
                    {
                        clone = new Material(m) { name = m.name + "_Reel" };
                        string mp = AssetDatabase.GenerateUniqueAssetPath($"{matFolder}/{clone.name}.mat");
                        AssetDatabase.CreateAsset(clone, mp);
                        map[m] = clone;
                    }
                    shared[i] = clone; any = true;
                }
                if (any) r.sharedMaterials = shared;
            }
            PrefabUtility.SaveAsPrefabAsset(root, dst);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }

        string full = dst.Substring(dst.IndexOf("/Resources/") + "/Resources/".Length);
        return full.Substring(0, full.Length - ".prefab".Length);
    }
}
