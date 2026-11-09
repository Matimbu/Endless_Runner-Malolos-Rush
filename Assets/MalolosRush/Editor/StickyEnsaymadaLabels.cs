using UnityEditor;
using UnityEngine;

/// <summary>Updates display labels while retaining existing save IDs, sources and shot content.</summary>
public static class StickyEnsaymadaLabels
{
    [MenuItem("Tools/Malolos Rush/Heritage Reels/Apply Sticky Ensaymada name")]
    public static void Apply()
    {
        var reel = AssetDatabase.LoadAssetAtPath<HeritageReelDefinition>("Assets/MalolosRush/UI/Resources/HeritageReels/Reel_Ensaymada.asset");
        if (reel == null) throw new System.InvalidOperationException("Ensaymada reel is missing");
        Undo.RecordObject(reel, "Rename Sticky Ensaymada");
        reel.title = "Sticky Ensaymada";
        reel.endTitle = "STICKY ENSAYMADA";
        reel.unlockHint = "Collect the Sticky Ensaymada power-up in a run";
        foreach (var shot in reel.shots)
            if (shot.dateCard == "ENSAYMADA DE MALOLOS" || shot.dateCard == "ENSAYMADA")
                shot.dateCard = "STICKY ENSAYMADA";
        EditorUtility.SetDirty(reel);
        var catalog = HeritageMuseumCatalog.Load();
        if (catalog == null) throw new System.InvalidOperationException("Museum catalog is missing");
        Undo.RecordObject(catalog, "Rename Sticky Ensaymada Museum card");
        foreach (var entry in catalog.entries)
            if (entry.id == "ensaymada") entry.displayName = "Sticky Ensaymada";
        EditorUtility.SetDirty(catalog);
        AssetDatabase.SaveAssets();
        Debug.Log("Sticky Ensaymada: reel title, opening/end cards, unlock hint and Museum label updated; existing IDs preserved.");
    }
}
