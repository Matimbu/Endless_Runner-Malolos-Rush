#if UNITY_EDITOR
using System.Linq;
using UnityEditor;

public static class HeritageReelWomenHouseCard
{
    [MenuItem("Tools/Malolos Rush/Heritage Reels/Apply Women of Malolos House card")]
    public static void Apply()
    {
        var catalog = HeritageMuseumCatalog.Load();
        var house = catalog.entries.Single(e => e.id == "heritage_house");
        Undo.RecordObject(catalog, "Update Women of Malolos House card");
        house.displayName = "Bahay Paaralan ng Kababaihan";
        house.reelId = "women_of_malolos";
        catalog.entries = catalog.entries.Where(e => e != null && e.id != "women_of_malolos" && e.id != "congress_delegates").ToArray();
        EditorUtility.SetDirty(catalog);
        AssetDatabase.SaveAssets();
    }
}
#endif
