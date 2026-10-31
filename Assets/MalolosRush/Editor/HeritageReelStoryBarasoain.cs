using UnityEditor;
using UnityEngine;

/// <summary>Rewrites only the shots, captions, sources and cinematic flags of Reel_Barasoain (actors and stage stay as authored).</summary>
public static class HeritageReelStoryBarasoain
{
    const string Path = "Assets/MalolosRush/UI/Resources/HeritageReels/Reel_Barasoain.asset";

    static HeritageReelDefinition.Shot S(string preset, float d, Vector3 cf, Vector3 ct, Vector3 lf, Vector3 lt, float fov, bool hist, string date, string cap, Color tint)
        => new HeritageReelDefinition.Shot { preset = preset, duration = d, camFrom = cf, camTo = ct, lookFrom = lf, lookTo = lt, fov = fov, historic = hist, dateCard = date, caption = cap, tint = tint };

    [MenuItem("Tools/Malolos Rush/Heritage Reels/Apply Barasoain Story (5 acts)")]
    public static void Apply()
    {
        var d = AssetDatabase.LoadAssetAtPath<HeritageReelDefinition>(Path);
        if (d == null) { Debug.LogWarning("Barasoain reel asset not found."); return; }
        var none = new Color(0, 0, 0, 0);
        var amber = new Color(.62f, .40f, .14f, .22f);   // Act 1: morning-gold congress
        var cool = new Color(.20f, .28f, .45f, .22f);    // Act 2: late-night drafting
        var paper = new Color(.55f, .42f, .22f, .26f);   // Act 3: the document
        var gold = new Color(.95f, .72f, .25f, .24f);    // Act 4: the inauguration
        var dusk = new Color(.30f, .20f, .35f, .24f);    // legacy
        d.cinematic = true;
        d.title = "The Birth of the First Philippine Republic";
        d.shots = new[]
        {
            S("WideEstablish", 3f,   new Vector3(14, 6, 72), new Vector3(14, 7, 54), new Vector3(14, 5, 0), new Vector3(14, 5, 0), 50, false, "TODAY", "Barasoain Church, Malolos, Bulacan", none),
            S("DollyIn",       2.5f, new Vector3(14, 5, 54), new Vector3(8, 3, 34),  new Vector3(14, 5, 0), new Vector3(8, 5, 4),  50, true,  "1898", "Travel back in time...", amber),
            S("SideTracking",  5f,   new Vector3(-16, 1.8f, 26), new Vector3(14, 1.8f, 26), new Vector3(-10, 1.6f, 12), new Vector3(12, 1.6f, 12), 46, true, "SEPTEMBER 15, 1898", "The Malolos Congress convened at Barasoain Church.", amber),
            S("SideTracking",  4.5f, new Vector3(14, 1.6f, 22), new Vector3(-10, 1.9f, 20), new Vector3(10, 1.5f, 12), new Vector3(-12, 1.6f, 12), 40, true, "DECEMBER 1898", "Felipe Calderón's draft of the Constitution was approved by Congress.", cool),
            S("OverShoulder",  4.5f, new Vector3(20, 2.4f, 13), new Vector3(18.5f, 1.9f, 11.5f), new Vector3(16, 1.3f, 9), new Vector3(16, 1.2f, 9), 38, true, "JANUARY 21, 1899", "Emilio Aguinaldo promulgated the Malolos Constitution.", paper),
            S("LowAngleTableau", 6f, new Vector3(0, .7f, 30), new Vector3(0, 1.3f, 24), new Vector3(0, 2.6f, 12), new Vector3(0, 3.4f, 12), 50, true, "JANUARY 23, 1899", "Pedro Paterno administered the oath. Aguinaldo became President of the First Philippine Republic.", gold),
            S("Pullback",      4f,   new Vector3(0, 6, 40), new Vector3(0, 22, 100), new Vector3(0, 9, 4), new Vector3(0, -3, 0), 50, true, "", "Often called the first constitutional republic in Asia.", dusk),
        };
        d.endCaption = "Historic site of the Malolos Congress and the inauguration of the First Philippine Republic.";
        d.sourceLine = "Sources: NHCP; Official Gazette of the Philippines; Wikipedia";
        d.reconstructionNotice = "STAND-IN FIGURES - HISTORICAL RECONSTRUCTION";
        d.sourceNotes =
            "STORY (28 Oct): 5 acts, 29.5 s. Every caption is a factual claim with a source; the scenes are dramatised with stand-in figures and invent no dialogue or action.\n" +
            "- Sept 15, 1898: Revolutionary (Malolos) Congress convened at Barasoain, Aguinaldo presided over the opening (Wikipedia 'Malolos Congress', citing Kalaw 1927).\n" +
            "- Dec 1898: Felipe Calderon chiefly wrote the draft Constitution, Congress approved the draft in Dec 1898 (Wikipedia 'First Philippine Republic', citing Guevara 1972 and Tucker 2009).\n" +
            "- Jan 21, 1899: Aguinaldo promulgated the Constitution; Congress approved the final text on Jan 20 (same article). Official Gazette Proclamation 533 s.2013 also gives Jan 21. NHCP gives Jan 22 - CONFLICT, kept at Jan 21; needs NHCP review.\n" +
            "- Jan 23, 1899: Congress elected Aguinaldo unanimously; he was escorted in procession from Malolos Cathedral to Barasoain; Congress president Pedro Paterno administered the oath (Wikipedia 'First Philippine Republic').\n" +
            "- 'First constitutional republic in Asia' is a characterisation, not a settled fact (the article lists earlier Asian republics), so the caption says 'Often called'.\n" +
            "NHCP and Official Gazette pages could not be opened by the tool (HTTP 403); secondary sources (Wikipedia, which cites Kalaw/Guevara/Tucker) were used. Verify against the primary pages before release (historicalReviewRequired stays on).";
        d.sourceUrls = new[]
        {
            "https://en.wikipedia.org/wiki/Malolos_Congress",
            "https://en.wikipedia.org/wiki/First_Philippine_Republic",
            "https://www.officialgazette.gov.ph/2013/01/09/proclamation-no-533-s-2013/",
            "https://nhcp.gov.ph/articles/la-primera-the-1899-philippine-constitution/",
            "https://nhcp.gov.ph/articles/asias-first-remembering-the-inauguration-of-the-first-philippine-republic/",
            "https://philhistoricsites.nhcp.gov.ph/registry_database/church-of-barasoain/",
        };
        d.historicalReviewRequired = true;
        EditorUtility.SetDirty(d);
        AssetDatabase.SaveAssets();
        Debug.Log("Barasoain story applied: " + d.shots.Length + " shots, " + d.TotalDuration + " s, playable=" + d.IsPlayable);
    }
}
