#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using Act = HeritageReelDefinition.ActorAction;
using Amb = HeritageReelDefinition.Ambient;
using Cut = HeritageReelDefinition.Shot.Cut;

/// <summary>
/// Casa Real v2 "The Building That Almost Became a Gas Station" (docs/REELS_LANDMARK_RESEARCH.md, engine v2).
/// Stage (ReelModels/casa_real fitted to 40 m, front +Z): building x -5.4..15.2, z -8.2..6.8, front door about (4.9, 0, 6.8),
/// front yard to the fence at z 9.5, sidewalk z 10-11. Shots 5-6 hide the building (stageShots) and show the 1965 rubble
/// and gas station props. Overwrites title, shots, cast, ambient, props and sources; stage, unlock and set ID kept.
/// 28 Oct version backed up in _Backups/2026-11-02_CasaReal_reel_v1/.
/// </summary>
public static class HeritageReelCasaRealV2
{
    const string ReelPath = "Assets/MalolosRush/UI/Resources/HeritageReels/Reel_CasaReal.asset";
    const string ExtraRoot = "Assets/MalolosRush/Art/Reels/Resources/ReelModels/casa_real_extra/";
    const string Press = "ReelModels/casa_real_extra/CR_HandPress/Prefabs/CR_HandPress";
    const string Gas = "ReelModels/casa_real_extra/CR_GasStation1965/Prefabs/CR_GasStation1965";
    const string Rubble = "ReelModels/casa_real_extra/CR_Rubble/Prefabs/CR_Rubble";
    const string Barong = "ReelModels/_cast/Reel_SK_Barong_M_Player_Barong_M";
    const string Farmer = "ReelModels/_cast/Reel_SK_Farmer_M_SK_Farmer_Mixamo_RideSkin 1";
    const string Street = "ReelModels/_cast/Reel_SK_Street_M_Player_Street_M";

    static readonly Vector3 Door = new Vector3(4.9f, 0, 6.8f);
    static readonly Vector3 PressPos = new Vector3(.5f, 0, 8.2f);

    [MenuItem("Tools/Malolos Rush/Heritage Reels/Apply Casa Real v2 Story (overwrites shots)")]
    static void Apply()
    {
        if (Resources.Load<GameObject>(Press) == null || Resources.Load<GameObject>(Gas) == null || Resources.Load<GameObject>(Rubble) == null)
            MalolosRush.EditorTools.MarketKitInstaller.InstallFrom(ExtraRoot);
        var d = AssetDatabase.LoadAssetAtPath<HeritageReelDefinition>(ReelPath);
        if (d == null) { Debug.LogError("Casa Real reel asset missing: " + ReelPath); return; }
        Undo.RecordObject(d, "Casa Real v2 story");
        Fill(d);
        EditorUtility.SetDirty(d);
        AssetDatabase.SaveAssets();
        Debug.Log($"Casa Real reel: v2 story applied ({d.TotalDuration:0.0} s, {d.shots.Length} shots).");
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
        d.title = "Torn Down, Then Saved";
        d.era = "Casa Real, 1898 - today";
        d.cinematic = true;
        d.filmGrain = true;
        d.followUpReelIds = new[] { "myth_heritage_safe" };   // Myth vs Fact plays straight after
        d.actorsAlwaysVisible = false;
        d.stageShots = "1-4,7-9";
        d.props = new[]
        {
            new HeritageReelDefinition.Prop { resource = Press, pos = PressPos, shots = "3-4" },
            new HeritageReelDefinition.Prop { resource = Rubble, pos = new Vector3(4.9f, 0, -.7f), fitSize = 20f, shots = "5-6" },
            new HeritageReelDefinition.Prop { resource = Gas, pos = new Vector3(8.5f, 0, 5.0f), shots = "5-6" },
        };

        var none = new Color(0, 0, 0, 0);
        var warm = new Color(.62f, .42f, .16f, .22f);
        var sixties = new Color(.25f, .5f, .55f, .22f);

        // 1 today: side-scroll along the street fence, the building slides into view
        var s1 = S("SideTracking", 3.0f, new Vector3(-14, 1.5f, 13), new Vector3(12, 1.5f, 13), new Vector3(-10, 3, 7), Door + new Vector3(5, 4, 0), 44,
            false, none, "TODAY - MALOLOS", "Casa Real, Malolos. In 1965 it was torn down. So why is it still here?", Cut.Auto);
        var s2 = S("DollyIn", 2.5f, Door + new Vector3(0, 1.8f, 9.2f), Door + new Vector3(0, 2.4f, 4.2f), Door + new Vector3(0, 3, 0), Door + new Vector3(0, 3, 0), 48,
            true, warm, "1898", "But first: the First Philippine Republic's first printing press worked right here.", Cut.TimeShift);
        s2.rollFrom = -5; s2.rollTo = 0;
        s2.cite = "Executive Order No. 173 (1965)";
        // inside the front yard on the garden side, over the printer's shoulder, looking down onto the press
        var s3 = S("DetailCloseUp", 3.5f, PressPos + new Vector3(-3.4f, 2.5f, .9f), PressPos + new Vector3(-2.8f, 2.2f, .8f), PressPos + new Vector3(0, 1.1f, 0), PressPos + new Vector3(.2f, 1.0f, 0), 40,
            true, warm, "", "It printed revolutionary papers like La Independencia.", Cut.InkWipe);
        s3.cite = "Executive Order No. 173 (1965)";
        var s4 = S("SideTracking", 3.5f, new Vector3(2.6f, 1.6f, 13.2f), new Vector3(2.4f, 1.7f, 13.0f), new Vector3(1.8f, 1.3f, 8.9f), new Vector3(1.8f, 1.3f, 8.9f), 46,
            true, warm, "EARLY 1900s", "In the early American years, it became the seat of the town government.", Cut.Hard);
        s4.follow = "RUNNER";
        s4.cite = "Executive Order No. 173 (1965)";
        var s5 = S("WideEstablish", 3.5f, new Vector3(-4, 2.2f, 17), new Vector3(-2, 2.6f, 15), new Vector3(5, 1.5f, 1), new Vector3(5.5f, 1.5f, 1), 50,
            true, sixties, "1965", "1965: most of Casa Real was demolished, to make room for a gas station on part of the lot.", Cut.TimeShift);
        s5.cite = "NHCP; Akyat-Bahay Gangster heritage blog (2016)";
        var s6 = S("LowAngleTableau", 3.0f, new Vector3(.5f, .8f, 15.5f), new Vector3(1.0f, .9f, 14.5f), new Vector3(1, 1.6f, 10.5f), new Vector3(1.2f, 1.7f, 10.5f), 46,
            true, sixties, "", "That same year, the President declared it a National Shrine. Concerned citizens took the case to court, and won.", Cut.Hard);
        s6.rollFrom = 4; s6.rollTo = -2;
        s6.cite = "Executive Order No. 173 (1965); Akyat-Bahay Gangster heritage blog (2016)";
        var s7 = S("Pullback", 3.0f, new Vector3(-3, 1.5f, 16), new Vector3(2, 8, 18), Door + new Vector3(0, 3, 0), Door + new Vector3(0, 5, 0), 48,
            true, new Color(.6f, .5f, .3f, .18f), "1980", "In 1980 it was reconstructed from its surviving pillars and beams, with old photos as the guide.", Cut.Flash);
        s7.cite = "NHCP; Akyat-Bahay Gangster heritage blog (2016)";
        var s8 = S("HeroOrbit", 3.0f, new Vector3(12, 3, 16), new Vector3(12, 3, 16), Door + new Vector3(0, 4, 0), Door + new Vector3(0, 4.5f, 0), 48,
            false, none, "TODAY", "Today it houses the Museum of Philippine Political History, with a printing press of the Malolos Republic on display.", Cut.TimeShift);
        s8.orbitDegrees = -25;
        s8.cite = "Wikipedia: Museum of Philippine Political History";
        // 9: straight up into a god's-eye view of the saved building
        var s9 = S("Pullback", 2.5f, Door + new Vector3(0, 6, 5), Door + new Vector3(0, 40, .8f), Door + new Vector3(0, 0, -6), Door + new Vector3(0, 0, -7.5f), 48,
            false, none, "", "Torn down, declared a shrine, and rebuilt. Casa Real, Malolos.", Cut.Hard);
        d.shots = new[] { s1, s2, s3, s4, s5, s6, s7, s8, s9 };

        d.actors = new[]
        {
            P("PRINTER", Barong, "3", PressPos + new Vector3(-.9f, 0, .7f), 110, A(Act.Kind.Talk, 3, .3f, 3.0f)),
            P("HELPER", Farmer, "3", PressPos + new Vector3(1.1f, 0, -.8f), -20, A(Act.Kind.Point, 3, 1.0f, 1.6f, PressPos + new Vector3(0, 1.0f, 0))),
            P("RUNNER", Farmer, "4", new Vector3(1.8f, 0, 8.9f), -90, A(Act.Kind.Walk, 4, .2f, 3.3f, new Vector3(-6.5f, 0, 9.0f))),
            P("PRINTER ", Barong, "4", PressPos + new Vector3(-.9f, 0, .7f), 70, A(Act.Kind.Point, 4, .6f, 1.5f, new Vector3(-6.5f, 1.3f, 9.0f))),
            P("CITIZEN", Street, "6", new Vector3(-.6f, 0, 11.0f), 180, A(Act.Kind.Point, 6, .3f, 2.4f, new Vector3(5, 1, 1))),
            P("CITIZEN 2", Barong, "6", new Vector3(.9f, 0, 10.6f), 170, A(Act.Kind.Talk, 6, .1f, 2.8f)),
            P("CITIZEN 3", Farmer, "6", new Vector3(2.3f, 0, 11.2f), 200, A(Act.Kind.Cheer, 6, 1.4f, 1.5f)),
            P("CITIZEN 4", Street, "6", new Vector3(-1.9f, 0, 10.8f), 160, A(Act.Kind.Clap, 6, 1.6f, 1.3f)),
        };

        d.ambient = new[]
        {
            new Amb { kind = Amb.Kind.Crowd, pos = new Vector3(0, 0, 11.6f), size = 7, count = 5, resource = Street + "," + Farmer, shots = "1,8,9" },
            new Amb { kind = Amb.Kind.Birds, pos = new Vector3(5, 0, 0), size = 7, count = 6, shots = "1,8,9" },
            new Amb { kind = Amb.Kind.Dust, pos = PressPos + new Vector3(0, -.3f, 0), size = 2, count = 20, shots = "3" },
            new Amb { kind = Amb.Kind.Dust, pos = new Vector3(5, 0, 1), size = 7, count = 30, shots = "5" },
        };

        d.endTitle = "TORN DOWN, THEN SAVED";
        d.endCaption = "Casa Real, Malolos: printing office of the First Republic, now the Museum of Philippine Political History.";
        d.sourceLine = "Sources: Executive Order No. 173 (1965); NHCP / Museo ng Kasaysayang Pampulitika ng Pilipinas; Wikipedia (Museum of Philippine Political History)";
        d.sourceUrls = new[]
        {
            "https://www.lawphil.net/executive/execord/eo1965/eo_173_1965.html",
            "https://akyat-bahay-gangster.blogspot.com/2016/05/cxi-heritage-structure-saved-casa-real.html",
            "https://en.wikipedia.org/wiki/Museum_of_Philippine_Political_History",
        };
        d.sourceNotes = "STORY v2 (2 Nov 2026, source audit); v1 (28 Oct) backed up in _Backups/2026-11-02_CasaReal_reel_v1. " +
            "Executive Order No. 173 (4 Oct 1965, President Diosdado Macapagal; lawphil.net): Casa Real housed the first printing press of the " +
            "First Philippine Republic (organs Kalayaan and La Independencia) and was the seat of government of Malolos in the early American " +
            "regime; declared a National Shrine. NHCP / Museo ng Kasaysayang Pampulitika ng Pilipinas post 'Today in Philippine Political " +
            "History, 04 October 1965': demolished 1965, reconstructed 1980. Akyat-Bahay Gangster heritage blog (23 May 2016), credited on " +
            "screen: demolition made room for a gas station on part of the property; concerned citizens sued and won a court order; 1980 " +
            "rebuild from surviving structural members using archival photos. Museum since 12 Oct 2016 with a Malolos Republic press (Wikipedia). " +
            "Gas station is unbranded; DON's c1930 Socony photo (Antigua Bulacan) is NOT evidence for the 1965 station and is not used as a claim.";
        d.historicalReviewRequired = true;
        d.reconstructionNotice = "STAND-IN FIGURES - HISTORICAL RECONSTRUCTION";
    }
}
#endif
