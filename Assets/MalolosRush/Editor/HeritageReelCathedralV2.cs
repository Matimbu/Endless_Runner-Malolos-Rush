#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using Act = HeritageReelDefinition.ActorAction;
using Amb = HeritageReelDefinition.Ambient;
using Cut = HeritageReelDefinition.Shot.Cut;

/// <summary>
/// Malolos Cathedral v2 "The President Lived in a Church" (docs/REELS_LANDMARK_RESEARCH.md, engine v2).
/// Stage (ReelModels/malolos_cathedral fitted to 40 m, front +Z): facade at z 0 with the door near x -3, bell tower at x -9,
/// convent (Presidential Palace) at x 1.3..10.2 with its door near (5.8, 0, 0.8), plaza z 0..19, x -10.5..10.5.
/// Adds the reel-only Kalayaan (siar) tree at T. Overwrites title, shots, cast, ambient and sources; stage, unlock and set ID kept.
/// 28 Oct version backed up in _Backups/2026-11-02_Cathedral_reel_v1/.
/// </summary>
public static class HeritageReelCathedralV2
{
    const string ReelPath = "Assets/MalolosRush/UI/Resources/HeritageReels/Reel_MalolosCathedral.asset";
    const string ExtraRoot = "Assets/MalolosRush/Art/Reels/Resources/ReelModels/malolos_cathedral_extra/";
    const string Tree = "ReelModels/malolos_cathedral_extra/KalayaanTree/Prefabs/KalayaanTree";
    const string Presidential = "ReelModels/_cast/Reel_SK_Presidential_M_Player_Presidential_M";
    const string Barong = "ReelModels/_cast/Reel_SK_Barong_M_Player_Barong_M";
    const string Farmer = "ReelModels/_cast/Reel_SK_Farmer_M_SK_Farmer_Mixamo_RideSkin 1";
    const string BaroSaya = "ReelModels/_cast/Reel_BaroSaya_F_v01";   // women in baro't saya (period crowds)
    const string Street = "ReelModels/_cast/Reel_SK_Street_M_Player_Street_M";
    const string Katipunero = "ReelModels/_cast/Reel_Skin_Katipunero_SK_Katipunero_Mixamo_RideSkin 1";

    static readonly Vector3 T = new Vector3(-5.5f, 0, 5.5f);       // Kalayaan tree trunk (left of the facade, clear of the palace)
    static readonly Vector3 ConventDoor = new Vector3(5.8f, 0, 1.0f);

    [MenuItem("Tools/Malolos Rush/Heritage Reels/Apply Cathedral v2 Story (overwrites shots)")]
    static void Apply()
    {
        if (Resources.Load<GameObject>(Tree) == null) MalolosRush.EditorTools.MarketKitInstaller.InstallFrom(ExtraRoot);
        var d = AssetDatabase.LoadAssetAtPath<HeritageReelDefinition>(ReelPath);
        if (d == null) { Debug.LogError("Cathedral reel asset missing: " + ReelPath); return; }
        Undo.RecordObject(d, "Cathedral v2 story");
        Fill(d);
        EditorUtility.SetDirty(d);
        AssetDatabase.SaveAssets();
        Debug.Log($"Cathedral reel: v2 story applied ({d.TotalDuration:0.0} s, {d.shots.Length} shots, {d.actors.Length} people).");
    }

    static HeritageReelDefinition.Shot S(string preset, float dur, Vector3 from, Vector3 to, Vector3 look0, Vector3 look1, float fov,
        bool historic, Color tint, string date, string caption, Cut cut)
        => new HeritageReelDefinition.Shot { preset = preset, duration = dur, camFrom = from, camTo = to, lookFrom = look0, lookTo = look1,
            fov = fov, historic = historic, tint = tint, dateCard = date, caption = caption, transition = cut };

    static Act A(Act.Kind k, int shot, float at, float dur, Vector3 target = default) => new Act { kind = k, shot = shot, at = at, duration = dur, target = target };

    static HeritageReelDefinition.Actor P(string label, string model, string shots, Vector3 pos, float yaw, params Act[] acts)
        => new HeritageReelDefinition.Actor { label = label, modelResource = model, shots = shots, pos = pos, yaw = yaw, actions = acts };

    static void Fill(HeritageReelDefinition d)
    {
        d.title = "The President Lived in a Church";
        d.era = "Malolos Cathedral, 1898-1899";
        d.cinematic = true;
        d.filmGrain = true;
        d.followUpReelIds = new[] { "myth_kalayaan_tree" };   // Myth vs Fact plays straight after
        d.actorsAlwaysVisible = false;
        d.props = new[] { new HeritageReelDefinition.Prop { resource = Tree, pos = T, fitSize = 8f } };

        var none = new Color(0, 0, 0, 0);
        var warm = new Color(.62f, .42f, .16f, .22f);
        var night = new Color(.22f, .05f, .03f, .62f);

        // 1 today: start inside the Kalayaan tree's leaves, pull out and down to reveal the cathedral
        var s1 = S("Pullback", 3.0f, T + new Vector3(.6f, 5.2f, .9f), new Vector3(-1, 2, 14), T + new Vector3(0, 1, 2.5f), new Vector3(-3, 6, 0), 50,
            false, none, "TODAY - MALOLOS", "Malolos Cathedral. Would you believe a President lived here?", Cut.Auto);
        s1.curved = true; s1.camMid = T + new Vector3(2, 4, 6);
        // 2 time shift onto the convent
        var s2 = S("DollyIn", 2.5f, new Vector3(5.8f, 1.8f, 14), new Vector3(5.8f, 2.3f, 6.5f), new Vector3(5.8f, 3, .7f), new Vector3(5.8f, 3, .7f), 48,
            true, warm, "SEPT 1898", "Aguinaldo turned its convent into his Presidential Palace.", Cut.TimeShift);
        s2.rollFrom = -5; s2.rollTo = 0;
        s2.cite = "Wikipedia: Malolos Cathedral";
        // 3 trail Aguinaldo across the plaza to the palace door, guards salute
        var s3 = S("SideTracking", 4.0f, new Vector3(1.5f, 1.7f, 16), new Vector3(1.8f, 1.8f, 15.6f), new Vector3(-1, 1.4f, 12), new Vector3(-1, 1.4f, 12), 46,
            true, warm, "", "The President of the First Republic worked and lived here until March 1899.", Cut.Hard);
        s3.follow = "AGUINALDO";
        s3.cite = "Wikipedia: Malolos Cathedral";
        // 4 low orbit round the siar tree: the officials meet under it
        var s4 = S("HeroOrbit", 3.5f, T + new Vector3(4.2f, .8f, 4.5f), T + new Vector3(4.2f, .8f, 4.5f), T + new Vector3(0, 2.2f, 0), T + new Vector3(0, 2.6f, 0), 48,
            true, new Color(.55f, .6f, .3f, .2f), "", "Aguinaldo and his officials held meetings under this siar tree, the Kalayaan (Freedom) Tree.", Cut.InkWipe);
        s4.orbitDegrees = 40;
        s4.cite = "City Government of Malolos";
        // 5 night of 31 March 1899: whip into the burning palace, people flee, Dutch tilt
        var s5 = S("DollyIn", 4.5f, new Vector3(1.5f, 3.4f, 15), new Vector3(3.0f, 3.0f, 11.5f), new Vector3(5.8f, 3.0f, 1), new Vector3(5.8f, 3.4f, 1), 46,
            true, night, "MARCH 31, 1899", "The Americans were coming. Retreating Filipino forces set the palace on fire so nothing useful was left behind.", Cut.Whip);
        s5.rollFrom = 0; s5.rollTo = 7;
        s5.cite = "Britannica; Wikipedia: Capture of Malolos";
        // 6 crane up over the smoke
        var s6 = S("Pullback", 3.0f, new Vector3(-6, 2, 17), new Vector3(-4, 11, 22), new Vector3(3, 5, 0), new Vector3(2, 4, 0), 48,
            true, new Color(.4f, .3f, .25f, .35f), "", "The American general who took Malolos that day? Arthur MacArthur, father of Douglas MacArthur.", Cut.Hard);
        s6.curved = true; s6.camMid = new Vector3(-8, 6, 20);
        s6.cite = "Wikipedia: Capture of Malolos";
        // 7 close on the scorched trunk
        var s7 = S("DetailCloseUp", 3.0f, T + new Vector3(2.1f, .9f, 2.6f), T + new Vector3(1.7f, 1.1f, 2.1f), T + new Vector3(0, 1.2f, 0), T + new Vector3(0, 2.4f, 0), 40,
            true, new Color(.5f, .25f, .1f, .35f), "", "The siar tree was badly burned... but it survived.", Cut.Dissolve);
        s7.cite = "Inquirer; Bulakenyo.ph (2020)";
        // 8 orbit the rebuilt church
        var s8 = S("HeroOrbit", 3.5f, new Vector3(-3, 3, 16), new Vector3(-3, 3, 16), new Vector3(-2, 6, 0), new Vector3(-2, 6.5f, 0), 48,
            true, new Color(.62f, .5f, .3f, .2f), "1813 - 1999", "Burned in 1813, shaken in 1863 and 1880, burned in 1899. Rebuilt every time. A basilica since 1999.", Cut.Dissolve);
        s8.orbitDegrees = 30;
        s8.cite = "Wikipedia: Malolos Cathedral; Diocese of Malolos";
        // 9 today: from inside the cathedral door, looking out at the tree
        var s9 = S("DollyIn", 2.5f, new Vector3(-3, 1.6f, .6f), new Vector3(-3.4f, 1.8f, 3.5f), T + new Vector3(0, 3, 0), T + new Vector3(0, 3.2f, 0), 44,
            false, none, "TODAY", "The Kalayaan Tree is still alive. Find it in the cathedral yard, Malolos.", Cut.TimeShift);
        s9.cite = "City Government of Malolos";
        d.shots = new[] { s1, s2, s3, s4, s5, s6, s7, s8, s9 };

        d.actors = new[]
        {
            // shot 3: Aguinaldo and an aide cross the plaza to the palace; guards at the door
            P("AGUINALDO", Presidential, "3", new Vector3(-1, 0, 12), 130, A(Act.Kind.Walk, 3, 0f, 3.7f, ConventDoor + new Vector3(0, 0, 1.2f))),
            P("AIDE", Barong, "3", new Vector3(-1.9f, 0, 12.8f), 130, A(Act.Kind.Walk, 3, .25f, 3.6f, ConventDoor + new Vector3(-.9f, 0, 1.8f))),
            P("GUARD", Katipunero, "3,5", ConventDoor + new Vector3(-1.3f, 0, .5f), 0),
            P("GUARD 2", Katipunero, "3", ConventDoor + new Vector3(1.3f, 0, .5f), 0),
            // shot 4: officials meeting under the tree
            P("AGUINALDO ", Presidential, "4", T + new Vector3(1.2f, 0, 1.0f), -130, A(Act.Kind.Talk, 4, .2f, 3.2f)),
            P("OFFICIAL", Barong, "4", T + new Vector3(-1.1f, 0, 1.3f), 120, A(Act.Kind.Point, 4, 1.2f, 1.4f, T + new Vector3(1.2f, 1.5f, 1.0f))),
            P("OFFICIAL 2", Barong, "4", T + new Vector3(.1f, 0, 2.3f), 180, A(Act.Kind.Talk, 4, .9f, 2.5f)),
            P("REVOLUTIONARY", Katipunero, "4", T + new Vector3(-.6f, 0, -.9f), 30),
            // shot 5: people run from the fire
            P("FLEEING", Farmer, "5", ConventDoor + new Vector3(-1.5f, 0, 2.0f), 180, A(Act.Kind.Walk, 5, .3f, 3.4f, new Vector3(-2, 0, 13))),
            P("FLEEING 2", BaroSaya, "5", ConventDoor + new Vector3(.6f, 0, 2.5f), 180, A(Act.Kind.Walk, 5, .7f, 3.2f, new Vector3(1.5f, 0, 14))),
            P("FLEEING 3", Katipunero, "5", ConventDoor + new Vector3(2.0f, 0, 1.6f), 180, A(Act.Kind.Walk, 5, 1.1f, 3.0f, new Vector3(6, 0, 15))),
        };

        d.ambient = new[]
        {
            new Amb { kind = Amb.Kind.Crowd, pos = new Vector3(0, 0, 13), size = 7, count = 5, resource = Street + "," + Farmer, shots = "1,9" },
            new Amb { kind = Amb.Kind.Birds, pos = new Vector3(-9, 0, -1), size = 5, count = 7, shots = "1,9" },
            new Amb { kind = Amb.Kind.Flag, pos = new Vector3(2.5f, 0, 2.5f), size = 6, shots = "2-4" },
            new Amb { kind = Amb.Kind.Crowd, pos = new Vector3(-2, 0, 14), size = 6, count = 6, resource = Farmer + "," + BaroSaya + "," + Barong + "," + BaroSaya, shots = "3" },
            new Amb { kind = Amb.Kind.Fire, pos = new Vector3(5.8f, .2f, .9f), size = 4, count = 14, shots = "5-6" },
            new Amb { kind = Amb.Kind.Fire, pos = new Vector3(5.8f, 5.5f, -1.5f), size = 4, count = 10, shots = "5-6" },
            new Amb { kind = Amb.Kind.Fire, pos = T + new Vector3(0, .1f, .3f), size = .6f, count = 4, shots = "7" },
        };

        d.endTitle = "STILL STANDING";
        d.endCaption = "Malolos Cathedral (Basilica of the Immaculate Conception) and the Kalayaan Tree, Malolos.";
        d.sourceLine = "Sources: City Government of Malolos; Britannica; Wikipedia (Malolos Cathedral, Capture of Malolos); Inquirer; Bulakenyo.ph";
        d.sourceUrls = new[]
        {
            "https://maloloscity.gov.ph/aboutus/",
            "https://en.wikipedia.org/wiki/Malolos_Cathedral",
            "https://en.wikipedia.org/wiki/Capture_of_Malolos",
            "https://www.britannica.com/print/article/360432",
            "https://philippinediaryproject.com/1899/03/31/friday-march-31-1899/",
            "https://newsinfo.inquirer.net/?p=228607",
            "https://www.bulakenyo.ph/kalayaan-tree-of-malolos-the-legendary-tree/",
            "https://www.atlasobscura.com/places/kalayaan-freedom-tree",
            "https://dioceseofmalolos.ph/patroness/",
        };
        d.sourceNotes = "STORY v2 (2 Nov 2026); v1 (28 Oct) backed up in _Backups/2026-11-02_Cathedral_reel_v1. Facts: convent taken by " +
            "Aguinaldo as Presidential Palace Sept 1898 (10 vs 15 Sept differs, so the card says SEPT 1898); 31 Mar 1899 retreating Filipino " +
            "forces set fires as the Americans came (Britannica photo caption, Capture of Malolos, diary project) - 'Luna burned it on " +
            "Aguinaldo's order' left out (single sources); Arthur MacArthur Jr.'s division took Malolos 31 Mar 1899 (Capture of Malolos); " +
            "Kalayaan siar tree: Aguinaldo and officials held meetings under it (City Government of Malolos), badly damaged in 1899 and " +
            "survived (Bulakenyo.ph, Inquirer); 'Aguinaldo planted it' is a myth (Bulakenyo, old photos) so not used; fires 1813, " +
            "earthquakes 1863/1880, basilica 1999 (Wikipedia, diocese). Kalayaan tree is a reel-only model (Town_Assets/KalayaanTree_v01).";
        d.historicalReviewRequired = true;
        d.reconstructionNotice = "STAND-IN FIGURES - HISTORICAL RECONSTRUCTION";
    }
}
#endif
