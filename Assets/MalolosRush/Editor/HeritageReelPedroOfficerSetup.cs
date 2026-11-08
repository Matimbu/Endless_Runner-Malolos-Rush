#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEngine;

public static class HeritageReelPedroOfficerSetup
{
    [MenuItem("Tools/Malolos Rush/Heritage Reels/Apply Pedro Paterno Officer card")]
    public static void Apply()
    {
        var catalog = HeritageMuseumCatalog.Load();
        var entry = catalog.entries.First(e => e.id == "officer_1899");
        var reel = AssetDatabase.LoadAssetAtPath<HeritageReelDefinition>("Assets/MalolosRush/UI/Resources/HeritageReels/Reel_PedroPaterno.asset");
        if (reel == null || !reel.IsPlayable) throw new System.Exception("Pedro Paterno reel is missing or unplayable.");
        Undo.RecordObjects(new Object[] { catalog, reel }, "Connect Pedro Paterno Officer card");
        catalog.entries = catalog.entries.Where(e => e != null && e.id != "pedro_paterno" && e.id != "khaki_revolutionary" && e.id != "municipal_building").ToArray();
        entry.displayName = "Pedro Paterno";
        entry.teaser = "President of the Malolos Congress";
        entry.reelId = "pedro_paterno";
        entry.requirement = "Unlock the 1899 Officer outfit";
        reel.unlockRule = HeritageReelDefinition.UnlockRule.SkinOwned;
        reel.unlockId = "SK_Officer1899_M";
        reel.unlockHint = "Unlock the 1899 Officer outfit";
        EditorUtility.SetDirty(catalog);
        EditorUtility.SetDirty(reel);
        AssetDatabase.SaveAssets();
        Debug.Log("Pedro Paterno reel connected to the 1899 Officer card.");
    }
}
#endif
