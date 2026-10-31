using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>Creates the Barasoain reel asset once. Never overwrites an existing asset, so hand edits survive.</summary>
[InitializeOnLoad]
public static partial class HeritageReelAssetBuilder
{
    const string Folder = "Assets/MalolosRush/UI/Resources/HeritageReels";
    const string BarasoainPath = Folder + "/Reel_Barasoain.asset";
    const string ChurchPrefab = "Assets/MalolosRush/Art/Buildings/Landmarks/13_Barasoain_Church/Prefabs/13_Barasoain_Church.prefab";

    const string IniPrefab = "Assets/MalolosRush/Art/PowerUps/MalolosThemes_v01/Inipit_Rush_v01.fbx";
    const string HousePrefab = "Assets/MalolosRush/Art/RoadKit/OldMalolos/Old_BahayNaBato/Prefabs/Old_BahayNaBato.prefab";

    static HeritageReelAssetBuilder()
    {
        EditorApplication.delayCall += () =>
        {
            if (!File.Exists(BarasoainPath)) CreateBarasoain(false);
            CreateExtras(false);
            CreateMore(false);
            MakeReelCopies();
        };
    }

    static HeritageReelDefinition.Shot Sh(string preset, float d, Vector3 cf, Vector3 ct, Vector3 lf, Vector3 lt, float fov, string date, string cap, float orbit = 0)
        => new HeritageReelDefinition.Shot { preset = preset, duration = d, camFrom = cf, camTo = ct, lookFrom = lf, lookTo = lt, fov = fov, dateCard = date, caption = cap, orbitDegrees = orbit };

    static void Save(HeritageReelDefinition d, string path, bool overwrite)
    {
        Directory.CreateDirectory(Folder);
        if (File.Exists(path)) { if (!overwrite) return; AssetDatabase.DeleteAsset(path); }
        AssetDatabase.CreateAsset(d, path);
        AssetDatabase.SaveAssets();
        Debug.Log("Heritage Reels: created " + path + " (" + d.TotalDuration + " s)");
    }

    /// <summary>Luna (9 s), Inipit (7 s), Old Malolos heritage house (12 s). Existing assets are never overwritten unless asked.</summary>
    public static void CreateExtras(bool overwrite)
    {
        if (overwrite || !File.Exists(Folder + "/Reel_HeneralLuna.asset"))
        {
            var d = ScriptableObject.CreateInstance<HeritageReelDefinition>();
            d.reelId = "heneral_luna"; d.unlockRule = HeritageReelDefinition.UnlockRule.SkinOwned; d.unlockId = "SK_HeneralLuna_M"; d.unlockHint = "Unlock the Heneral Luna outfit"; d.title = "Heneral Luna"; d.era = "Philippine-American War";
            d.actorsAlwaysVisible = true; d.bigGround = false; d.groundColor = new Color(.62f, .55f, .46f); d.backdrop = new Color(.98f, .91f, .8f);
            d.reconstructionNotice = "STAND-IN FIGURE - HENERAL LUNA MODEL PENDING";
            d.endTitle = "HENERAL LUNA"; d.endCaption = "Antonio Luna was a Filipino general in the Philippine-American War.";
            d.sourceLine = "Source: Wikipedia (NHCP citation pending)";
            d.sourceUrls = new[] { "https://en.wikipedia.org/wiki/Antonio_Luna" };
            d.sourceNotes = "REVIEW: only a secondary source (Wikipedia, citing Jose 1972, Beede 2013) was found; replace with an NHCP / Official Gazette citation. Luna was Chief of War Operations from 26 Sep 1898 and commanding general of the army from 28 Mar 1899 per that source. Caption stays generic. Stand-in figure only: no likeness, no invented speech or action.";
            d.actors = new[] { new HeritageReelDefinition.Actor { label = "Luna_StandIn", pos = Vector3.zero, yaw = 0, scale = 1f, coat = new Color(.16f, .22f, .42f), accent = new Color(.93f, .72f, .28f) } };
            d.shots = new[]
            {
                Sh("DollyIn", 2, new Vector3(0, 1.3f, 7), new Vector3(0, 1.3f, 5), new Vector3(0, 1.1f, 0), new Vector3(0, 1.1f, 0), 40, "", "HENERAL LUNA"),
                Sh("HeroOrbit", 3, new Vector3(0, 1.5f, 3.6f), new Vector3(0, 1.5f, 3.6f), new Vector3(0, 1.0f, 0), new Vector3(0, 1.0f, 0), 42, "", "Uniform preview (model pending)", 140),
                Sh("DetailCloseUp", 2, new Vector3(.25f, 1.75f, 1.2f), new Vector3(0, 1.65f, .95f), new Vector3(0, 1.55f, 0), new Vector3(0, 1.45f, 0), 30, "", "Detail preview (model pending)"),
                Sh("Pullback", 2, new Vector3(0, 1.0f, 2.4f), new Vector3(0, 1.4f, 4.6f), new Vector3(0, 1.2f, 0), new Vector3(0, 1.2f, 0), 44, "", "Antonio Luna: a Filipino general in the Philippine-American War"),
            };
            Save(d, Folder + "/Reel_HeneralLuna.asset", overwrite);
        }
        var ini = AssetDatabase.LoadAssetAtPath<GameObject>(IniPrefab);
        if (ini != null && (overwrite || !File.Exists(Folder + "/Reel_Inipit.asset")))
        {
            var d = ScriptableObject.CreateInstance<HeritageReelDefinition>();
            d.reelId = "inipit"; d.unlockRule = HeritageReelDefinition.UnlockRule.PowerUpCollected; d.unlockId = "CobraEnergyDrink"; d.unlockHint = "Collect the Inipit Rush power-up in a run"; d.title = "Inipit"; d.era = "Bulacan delicacy";
            d.stagePrefab = ini; d.fitSize = .4f; d.stageTilt = 90f; d.spinDegPerSec = 30f; d.actorsAlwaysVisible = true; d.bigGround = false;
            d.groundColor = new Color(.42f, .27f, .18f); d.backdrop = new Color(.99f, .93f, .82f);
            d.reconstructionNotice = "GAME MODEL OF INIPIT";
            d.endTitle = "INIPIT"; d.endCaption = "Inipit: sponge cake sandwiched around a sweet filling. The name means \"pressed in between\"; Malolos, Bulacan is closely tied to it.";
            d.sourceLine = "Sources: Wikipedia; Eurobake feature (Pinas Muna)";
            d.sourceUrls = new[] { "https://en.wikipedia.org/wiki/Inipit", "https://www.pinasmuna.com/2014/05/eurobake-original-inipit-of-malolos-bulacan.html" };
            d.sourceNotes = "REVIEW: secondary sources only. Origin and recipe deliberately not stated; no bakery is credited. Replace with an NCCA / Bulacan tourism citation.";
            d.actors = new[] { new HeritageReelDefinition.Actor { label = "Plate", pos = Vector3.zero, plate = true } };
            d.shots = new[]
            {
                Sh("DetailCloseUp", 2, new Vector3(.45f, .35f, 1.0f), new Vector3(.35f, .3f, .8f), new Vector3(0, .1f, 0), new Vector3(0, .1f, 0), 30, "", "INIPIT"),
                Sh("HeroOrbit", 3, new Vector3(0, .55f, 1.5f), new Vector3(0, .55f, 1.5f), new Vector3(0, .12f, 0), new Vector3(0, .12f, 0), 38, "", "Soft sponge sandwiched around a sweet filling", 120),
                Sh("Pullback", 2, new Vector3(0, .7f, 2.0f), new Vector3(0, .8f, 2.6f), new Vector3(0, .1f, 0), new Vector3(0, .1f, 0), 40, "", "A Bulacan pasalubong favorite"),
            };
            Save(d, Folder + "/Reel_Inipit.asset", overwrite);
        }
        var house = AssetDatabase.LoadAssetAtPath<GameObject>(HousePrefab);
        if (house != null && (overwrite || !File.Exists(Folder + "/Reel_OldMalolosHouse.asset")))
        {
            var d = ScriptableObject.CreateInstance<HeritageReelDefinition>();
            d.reelId = "old_malolos_house"; d.unlockRule = HeritageReelDefinition.UnlockRule.StopVisited; d.unlockId = "Outer Road"; d.unlockHint = "Reach the Outer Road (Old Malolos) on a run"; d.title = "Old Malolos Heritage House"; d.era = "Bahay na bato style";
            d.stagePrefab = house; d.fitSize = 14f; d.actorsAlwaysVisible = true; d.bigGround = false;
            d.groundColor = new Color(.74f, .66f, .52f); d.backdrop = new Color(.6f, .8f, .95f);
            d.reconstructionNotice = "REPRESENTATIVE HOUSE STYLE - NOT A NAMED HISTORIC HOME";
            d.endTitle = "OLD MALOLOS"; d.endCaption = "A representative heritage house style from old Malolos - not a specific historic residence.";
            d.sourceLine = "Source: Wikipedia - Bahay na bato";
            d.sourceUrls = new[] { "https://en.wikipedia.org/wiki/Bahay_na_bato" };
            d.sourceNotes = "REVIEW: Generic game house; do not claim capiz or ventanillas unless modelled. Style facts (stone/brick lower floor, timber upper floor) are from a secondary source; add an NHCP or heritage-conservation citation. Architectural claims (materials, windows) must be checked against the model and cited before captions are expanded.";
            d.actors = new HeritageReelDefinition.Actor[0];
            d.shots = new[]
            {
                Sh("WideEstablish", 3, new Vector3(-18, 2.4f, 32), new Vector3(-10, 2.4f, 26), new Vector3(0, 3, 0), new Vector3(0, 3, 0), 50, "OLD MALOLOS", "Old Malolos heritage house style"),
                Sh("DollyIn", 3, new Vector3(0, 2.2f, 22), new Vector3(0, 2.2f, 13), new Vector3(0, 3.5f, 0), new Vector3(0, 3.5f, 0), 48, "", "Stone ground floor, timber upper floor"),
                Sh("DetailCloseUp", 3, new Vector3(6, 3.6f, 10), new Vector3(-6, 3.6f, 10), new Vector3(0, 4, 0), new Vector3(0, 4, 0), 36, "", "Large upper-floor windows"),
                Sh("Pullback", 3, new Vector3(0, 4, 15), new Vector3(10, 9, 34), new Vector3(0, 4, 0), new Vector3(0, 4, 0), 48, "", "A representative heritage house style"),
            };
            Save(d, Folder + "/Reel_OldMalolosHouse.asset", overwrite);
        }
    }

    [MenuItem("Tools/Malolos Rush/Heritage Reels/Rebuild Barasoain Reel (overwrites)")]
    static void Rebuild() { if (EditorUtility.DisplayDialog("Overwrite Barasoain reel?", "Replaces Reel_Barasoain.asset with the default.", "Overwrite", "Cancel")) CreateBarasoain(true); }

    static HeritageReelDefinition.Shot S(string preset, float d, Vector3 cf, Vector3 ct, Vector3 lf, Vector3 lt, float fov, bool hist, string date, string cap)
        => new HeritageReelDefinition.Shot { preset = preset, duration = d, camFrom = cf, camTo = ct, lookFrom = lf, lookTo = lt, fov = fov, historic = hist, dateCard = date, caption = cap };

    public static void CreateBarasoain(bool overwrite)
    {
        string setId = null;
        foreach (var g in AssetDatabase.FindAssets("t:RelicSetDefinition"))
        {
            var set = AssetDatabase.LoadAssetAtPath<RelicSetDefinition>(AssetDatabase.GUIDToAssetPath(g));
            if (set != null && set.landmarkName != null && set.landmarkName.ToLowerInvariant().Contains("barasoain")) { setId = set.setId; break; }
        }
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ChurchPrefab);
        if (setId == null || prefab == null) { Debug.LogWarning("Heritage Reels: Barasoain set or prefab not found; reel not created."); return; }
        Directory.CreateDirectory(Folder);

        var d = ScriptableObject.CreateInstance<HeritageReelDefinition>();
        d.reelId = "barasoain"; d.setId = setId; d.unlockRule = HeritageReelDefinition.UnlockRule.AlbumStory; d.unlockHint = "Complete the Barasoain set and quiz to unlock"; d.title = "The Birth of the First Philippine Republic"; d.era = "1898-1899";
        d.stagePrefab = prefab;
        d.endTitle = "BARASOAIN CHURCH";
        d.endCaption = "Historic site of the Malolos Congress and the inauguration of the First Philippine Republic.";
        d.sourceNotes = "REVIEW: sources disagree on the Constitution date - Official Gazette (Proclamation 533 s.2013) says promulgated 21 Jan 1899 at Barasoain; an NHCP article says approved 20 Jan, sanctioned 21 Jan, promulgated 22 Jan. Reel uses the 21 Jan date from the Official Gazette. The convento office detail is NOT confirmed and is not claimed. Chronology: Sept 15 1898 Malolos Congress convened; Jan 21 1899 Malolos Constitution promulgated by Aguinaldo; Jan 23 1899 First Philippine Republic inaugurated. Sources to cite: Official Gazette of the Philippines; National Historical Commission of the Philippines. Dramatised scenes use stand-in figures, not documented actions.";
        d.historicalReviewRequired = true;
        d.sourceLine = "Sources: NHCP; Official Gazette of the Philippines";
        d.sourceUrls = new[] { "https://philhistoricsites.nhcp.gov.ph/registry_database/church-of-barasoain/", "https://nhcp.gov.ph/the-first-philippine-republic/", "https://www.officialgazette.gov.ph/2013/01/09/proclamation-no-533-s-2013/", "https://nhcp.gov.ph/articles/la-primera-the-1899-philippine-constitution/", "https://nhcp.gov.ph/articles/asias-first-remembering-the-inauguration-of-the-first-philippine-republic/" };
        d.shots = new[]
        {
            S("WideEstablish", 3, new Vector3(14, 6, 72), new Vector3(14, 7, 54), new Vector3(14, 5, 0), new Vector3(14, 5, 0), 50, false, "TODAY", "Barasoain Church, Malolos, Bulacan"),
            S("DollyIn", 2, new Vector3(14, 5, 54), new Vector3(8, 3, 34), new Vector3(14, 5, 0), new Vector3(8, 5, 4), 50, true, "1898", "Travel back in time..."),
            S("SideTracking", 4, new Vector3(-16, 1.8f, 26), new Vector3(14, 1.8f, 26), new Vector3(-10, 1.6f, 12), new Vector3(12, 1.6f, 12), 46, true, "SEPTEMBER 15, 1898", "The Malolos Congress convened at Barasoain Church."),
            S("OverShoulder", 4, new Vector3(20, 2.4f, 13), new Vector3(18.5f, 1.9f, 11.5f), new Vector3(16, 1.3f, 9), new Vector3(16, 1.2f, 9), 38, true, "JANUARY 21, 1899", "The Malolos Constitution was promulgated by Emilio Aguinaldo."),
            S("LowAngleTableau", 4, new Vector3(0, .7f, 30), new Vector3(0, 1.1f, 25), new Vector3(0, 2.6f, 12), new Vector3(0, 3.2f, 12), 50, true, "JANUARY 23, 1899", "The First Philippine Republic was inaugurated at Barasoain."),
            S("Pullback", 3, new Vector3(0, 6, 40), new Vector3(0, 22, 100), new Vector3(0, 9, 4), new Vector3(0, -3, 0), 50, true, "", "A historically informed reconstruction."),
        };
        var acts = new System.Collections.Generic.List<HeritageReelDefinition.Actor>();
        for (int i = 0; i < 9; i++)
            acts.Add(new HeritageReelDefinition.Actor { label = "Delegate_" + i, pos = new Vector3(-16 + i * 1.7f, 0, 12 + (i % 2) * 1.2f), yaw = 0, walk = new Vector3(1.1f, 0, 0),
                coat = i % 3 == 0 ? new Color(.2f, .22f, .28f) : i % 3 == 1 ? new Color(.78f, .74f, .66f) : new Color(.3f, .26f, .2f), accent = new Color(.15f, .13f, .12f) });
        acts.Add(new HeritageReelDefinition.Actor { label = "Desk_Office", pos = new Vector3(16, 0, 9), yaw = 0, desk = true });
        acts.Add(new HeritageReelDefinition.Actor { label = "Aguinaldo_StandIn", pos = new Vector3(16, 0, 7.6f), yaw = 180, scale = 1.04f, coat = new Color(.88f, .85f, .78f), accent = new Color(.93f, .72f, .28f) });
        for (int i = 0; i < 7; i++)
        {
            float a = Mathf.Lerp(-70f, 70f, i / 6f) * Mathf.Deg2Rad;
            acts.Add(new HeritageReelDefinition.Actor { label = "Tableau_" + i, pos = new Vector3(Mathf.Sin(a) * 8f, 0, 17 - Mathf.Cos(a) * 2.5f), yaw = 180 + Mathf.Sin(a) * 25f,
                coat = i % 2 == 0 ? new Color(.2f, .22f, .28f) : new Color(.78f, .74f, .66f), accent = new Color(.15f, .13f, .12f) });
        }
        acts.Add(new HeritageReelDefinition.Actor { label = "Aguinaldo_Tableau_StandIn", pos = new Vector3(0, 0, 12.5f), yaw = 180, scale = 1.05f, coat = new Color(.88f, .85f, .78f), accent = new Color(.93f, .72f, .28f) });
        d.actors = acts.ToArray();

        if (overwrite && File.Exists(BarasoainPath)) AssetDatabase.DeleteAsset(BarasoainPath);
        AssetDatabase.CreateAsset(d, BarasoainPath);
        AssetDatabase.SaveAssets();
        Debug.Log("Heritage Reels: created " + BarasoainPath + " (" + d.TotalDuration + " s, set " + setId + ")");
    }
}
