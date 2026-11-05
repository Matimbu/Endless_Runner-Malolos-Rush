#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using Act = HeritageReelDefinition.ActorAction;
using Amb = HeritageReelDefinition.Ambient;
using Cut = HeritageReelDefinition.Shot.Cut;

/// <summary>
/// Women of Malolos v2 "Twenty Women Said Yes" (docs/REELS_LANDMARK_RESEARCH.md, engine v2).
/// Stage (ReelModels/women_of_malolos fitted to 30 m, front +Z): house x -8..7.3, z -11.3..0.7 with its door near D,
/// garden with a fountain near F, fence at z 14, gate near G. Women are stand-ins: Woman (one constant, swap it for a
/// baro't saya skin when one exists). Overwrites title, shots, cast, ambient and sources; stage, unlock and set ID kept.
/// 28 Oct version backed up in _Backups/2026-11-02_WomenOfMalolos_reel_v1/.
/// </summary>
public static class HeritageReelWomenV2
{
    const string ReelPath = "Assets/MalolosRush/UI/Resources/HeritageReels/Reel_WomenOfMalolos.asset";
    const string Woman = "ReelModels/_cast/Reel_BaroSaya_F_v01";   // baro't saya reel cast (Outfits/Female/BaroSaya_v01)
    const string Street = "ReelModels/_cast/Reel_SK_Street_M_Player_Street_M";
    const string Farmer = "ReelModels/_cast/Reel_SK_Farmer_M_SK_Farmer_Mixamo_RideSkin 1";

    static readonly Vector3 D = new Vector3(3, 0, .8f);
    static readonly Vector3 F = new Vector3(2, 0, 6);
    static readonly Vector3 G = new Vector3(10, 0, 13.5f);

    [MenuItem("Tools/Malolos Rush/Heritage Reels/Apply Women of Malolos v2 Story (overwrites shots)")]
    static void Apply()
    {
        var d = AssetDatabase.LoadAssetAtPath<HeritageReelDefinition>(ReelPath);
        if (d == null) { Debug.LogError("Women of Malolos reel asset missing: " + ReelPath); return; }
        Undo.RecordObject(d, "Women of Malolos v2 story");
        Fill(d);
        EditorUtility.SetDirty(d);
        AssetDatabase.SaveAssets();
        Debug.Log($"Women of Malolos reel: v2 story applied ({d.TotalDuration:0.0} s, {d.shots.Length} shots, {d.actors.Length} people).");
    }

    static HeritageReelDefinition.Shot S(string preset, float dur, Vector3 from, Vector3 to, Vector3 look0, Vector3 look1, float fov,
        bool historic, Color tint, string date, string caption, Cut cut)
        => new HeritageReelDefinition.Shot { preset = preset, duration = dur, camFrom = from, camTo = to, lookFrom = look0, lookTo = look1,
            fov = fov, historic = historic, tint = tint, dateCard = date, caption = caption, transition = cut };

    static Act A(Act.Kind k, int shot, float at, float dur, Vector3 target = default) => new Act { kind = k, shot = shot, at = at, duration = dur, target = target };

    static HeritageReelDefinition.Actor W(string label, string shots, Vector3 pos, float yaw, params Act[] acts)
        => new HeritageReelDefinition.Actor { label = label, modelResource = Woman, shots = shots, pos = pos, yaw = yaw, actions = acts };

    static void Fill(HeritageReelDefinition d)
    {
        d.title = "Twenty Women Said Yes";
        d.era = "Malolos, 1888-1889";
        d.cinematic = true;
        d.filmGrain = true;
        d.actorsAlwaysVisible = false;
        d.props = new HeritageReelDefinition.Prop[0];

        var none = new Color(0, 0, 0, 0);
        var warm = new Color(.62f, .42f, .16f, .22f);

        // 1 today: look up at the sky, then tilt down onto the house
        var s1 = S("WideEstablish", 3.0f, G + new Vector3(-3, 1.8f, 3), G + new Vector3(-3.5f, 1.8f, 2.5f), G + new Vector3(-4, 14, -4), D + new Vector3(0, 3, 0), 50,
            false, none, "TODAY - MALOLOS", "In 1888, about 20 young women of Malolos asked for something women were not given: a school at night.", Cut.Auto);
        s1.ease = HeritageReelDefinition.Shot.EaseKind.Smooth;
        var s2 = S("DollyIn", 2.5f, D + new Vector3(1.5f, 1.6f, 8.5f), D + new Vector3(.8f, 1.6f, 5.0f), D + new Vector3(0, 1.4f, 2.5f), D + new Vector3(0, 1.4f, 2.5f), 46,
            true, warm, "DEC 12, 1888", "They wrote a petition to the Governor-General himself, Valeriano Weyler.", Cut.TimeShift);
        s2.cite = "Wikipedia: Alberta Uitangcoy-Santos";
        // fixed camera near the gate, inside the garden: the women walk toward it
        var s3 = S("SideTracking", 3.5f, G + new Vector3(-1.5f, 1.5f, -2.8f), G + new Vector3(-1.2f, 1.45f, -2.6f), D + new Vector3(0, 1.3f, 3.0f), G + new Vector3(-3.2f, 1.3f, -3.6f), 46,
            true, warm, "", "The plan: learn Spanish at night, with Teodoro Sandiko as their teacher.", Cut.Hard);
        s3.cite = "Wikipedia: Alberta Uitangcoy-Santos";
        var s4 = S("DollyIn", 3.5f, G + new Vector3(3, 1.6f, 4.5f), G + new Vector3(2, 1.5f, 3.2f), G + new Vector3(-.6f, 1.3f, -1.2f), G + new Vector3(-.6f, 1.3f, -1.2f), 44,
            true, new Color(.35f, .38f, .45f, .35f), "", "The parish priest opposed it. Their petition was turned down.", Cut.Whip);
        s4.rollFrom = 0; s4.rollTo = -7;
        s4.cite = "Wikipedia: Alberta Uitangcoy-Santos";
        var s5 = S("HeroOrbit", 3.5f, F + new Vector3(4.5f, 1.2f, 4.0f), F + new Vector3(4.5f, 1.2f, 4.0f), F + new Vector3(0, 1.3f, 0), F + new Vector3(0, 1.5f, 0), 48,
            true, new Color(.95f, .75f, .35f, .2f), "1889", "They didn't give up. In 1889 they won permission to open their school.", Cut.Flash);
        s5.orbitDegrees = 45;
        s5.cite = "Wikipedia: Alberta Uitangcoy-Santos";
        var s6 = S("DetailCloseUp", 3.5f, D + new Vector3(3.4f, 1.4f, 3.0f), D + new Vector3(2.8f, 1.3f, 3.2f), D + new Vector3(.5f, 1.0f, 3.5f), D + new Vector3(.5f, 1.1f, 3.5f), 42,
            true, new Color(.35f, .2f, .1f, .4f), "FEB 22, 1889", "From Europe, Jose Rizal wrote them a famous letter: 'To the Young Women of Malolos'.", Cut.InkWipe);
        s6.cite = "Jose Rizal, letter of 22 Feb 1889";
        var s7 = S("HeroOrbit", 3.0f, D + new Vector3(2.0f, 1.55f, 4.6f), D + new Vector3(2.0f, 1.55f, 4.6f), D + new Vector3(1.2f, 1.45f, 3.0f), D + new Vector3(1.2f, 1.5f, 3.0f), 38,
            true, warm, "", "One of their leaders, Alberta Uitangcoy-Santos. Her house still stands in Malolos.", Cut.Dissolve);
        s7.orbitDegrees = -30;
        s7.cite = "Wikipedia: Uitangcoy-Santos House";
        var s8 = S("WideEstablish", 3.0f, G + new Vector3(2, 1.4f, 5), G + new Vector3(-4, 4, 8), G + new Vector3(-3, 1.5f, -2), D + new Vector3(0, 3, 0), 50,
            false, none, "TODAY", "The site of their school is on Sto. Nino Street, Malolos. You can walk there today.", Cut.TimeShift);
        s8.cite = "City Government of Malolos";
        // 9: rise straight up over the fountain into a bird's-eye view of the garden
        var s9 = S("Pullback", 2.5f, F + new Vector3(0, 3, 1.5f), F + new Vector3(0, 22, 3), F, F + new Vector3(0, 0, -1), 48,
            false, none, "", "Malolos remembers them as the Women of Malolos.", Cut.Hard);
        d.shots = new[] { s1, s2, s3, s4, s5, s6, s7, s8, s9 };

        var cast = new System.Collections.Generic.List<HeritageReelDefinition.Actor>
        {
            // 2: signing the petition on the porch
            // facing out toward the garden (and the camera), in a loose half circle
            W("ALBERTA", "2-3", D + new Vector3(-.5f, 0, 2.6f), 20,
                A(Act.Kind.Talk, 2, .2f, 2.2f),
                A(Act.Kind.Walk, 3, .2f, 3.2f, G + new Vector3(-.8f, 0, -1.2f))),
            W("WOMAN 1", "2-3", D + new Vector3(.6f, 0, 2.2f), -30, A(Act.Kind.Point, 2, .8f, 1.3f, D + new Vector3(-.5f, 1.0f, 2.6f)),
                A(Act.Kind.Walk, 3, .5f, 3.0f, G + new Vector3(-1.6f, 0, -1.8f))),
            W("WOMAN 2", "2-3", D + new Vector3(-1.4f, 0, 1.9f), 50, A(Act.Kind.Walk, 3, .8f, 2.7f, G + new Vector3(-2.4f, 0, -2.4f))),
            W("WOMAN 3", "2-3", D + new Vector3(1.5f, 0, 3.1f), -60, A(Act.Kind.Clap, 2, 1.0f, 1.2f), A(Act.Kind.Walk, 3, 1.0f, 2.5f, G + new Vector3(-1.0f, 0, -3.0f))),
            // 4: stopped at the gate, turned away
            W("ALBERTA ", "4", G + new Vector3(-.8f, 0, -1.2f), 45, A(Act.Kind.Turn, 4, 1.2f, .8f, D)),
            W("WOMAN 1 ", "4", G + new Vector3(-1.6f, 0, -1.8f), 40, A(Act.Kind.Turn, 4, 1.6f, .8f, D)),
            W("WOMAN 2 ", "4", G + new Vector3(-2.4f, 0, -2.4f), 50, A(Act.Kind.Bow, 4, 1.0f, 2.0f)),
            W("WOMAN 3 ", "4", G + new Vector3(-1.0f, 0, -3.0f), 30, A(Act.Kind.Turn, 4, 2.0f, .7f, D)),
            // 5: they win - around the fountain
            W("ALBERTA  ", "5", F + new Vector3(1.6f, 0, 1.0f), -120, A(Act.Kind.Cheer, 5, .4f, 2.8f)),
            W("WOMAN 1  ", "5", F + new Vector3(-1.5f, 0, 1.2f), 120, A(Act.Kind.Clap, 5, .3f, 3.0f)),
            W("WOMAN 2  ", "5", F + new Vector3(.2f, 0, 2.1f), 180, A(Act.Kind.Cheer, 5, .8f, 2.5f)),
            W("WOMAN 3  ", "5", F + new Vector3(1.9f, 0, -1.1f), -60, A(Act.Kind.Clap, 5, .6f, 2.6f)),
            // 6-7: night on the porch, Rizal's letter read aloud; 7 holds on Alberta
            // reader by the porch facing the seated listeners (camera sees them side-on)
            W("READER", "6", D + new Vector3(.5f, 0, 2.3f), 0, A(Act.Kind.Talk, 6, .2f, 3.2f)),
            new HeritageReelDefinition.Actor { label = "LISTENER", modelResource = Woman, shots = "6", pos = D + new Vector3(-.5f, 0, 4.3f), yaw = 160, seated = true },
            new HeritageReelDefinition.Actor { label = "LISTENER 2", modelResource = Woman, shots = "6", pos = D + new Vector3(.5f, 0, 4.6f), yaw = 180, seated = true },
            new HeritageReelDefinition.Actor { label = "LISTENER 3", modelResource = Woman, shots = "6", pos = D + new Vector3(1.5f, 0, 4.3f), yaw = 200, seated = true },
            W("ALBERTA   ", "7", D + new Vector3(1.2f, 0, 3.0f), 15, A(Act.Kind.Talk, 7, .4f, 2.2f)),
        };
        d.actors = cast.ToArray();

        d.ambient = new[]
        {
            new Amb { kind = Amb.Kind.Crowd, pos = G + new Vector3(-4, 0, 2.5f), size = 6, count = 4, resource = Street + "," + Farmer, shots = "1,8,9" },
            new Amb { kind = Amb.Kind.Birds, pos = D, size = 6, count = 6, shots = "1,5,8,9" },
            new Amb { kind = Amb.Kind.Candle, pos = D + new Vector3(-.3f, 1.0f, 2.8f), size = 3, shots = "6" },
            new Amb { kind = Amb.Kind.Candle, pos = D + new Vector3(1.1f, 1.0f, 3.4f), size = 3, shots = "6" },
            new Amb { kind = Amb.Kind.Dust, pos = D + new Vector3(0, 0, 3), size = 2.5f, count = 20, shots = "6" },
        };

        d.endTitle = "THE WOMEN OF MALOLOS";
        d.endCaption = "About 20 young women who asked for a school in 1888 and would not take no for an answer.";
        d.sourceLine = "Sources: City Government of Malolos; Wikipedia (Alberta Uitangcoy-Santos, Uitangcoy-Santos House); Rizal's letter (22 Feb 1889)";
        d.sourceUrls = new[]
        {
            "https://maloloscity.gov.ph/aboutus/",
            "https://en.wikipedia.org/wiki/Alberta_Uitangcoy-Santos",
            "https://en.wikipedia.org/wiki/Uitangcoy-Santos_House",
            "https://en.wikipedia.org/wiki/Malolos_Historic_Town_Center",
        };
        d.sourceNotes = "STORY v2 (2 Nov 2026); v1 (28 Oct) backed up in _Backups/2026-11-02_WomenOfMalolos_reel_v1. Facts: 12 Dec 1888 petition " +
            "of about 20 young women to Gov.-Gen. Valeriano Weyler for a night school to study Spanish under Teodoro Sandiko (several sources); " +
            "the parish priest opposed and the petition was first turned down (several sources); permission came in 1889 (several sources; the " +
            "conditions and the exact date 20 Feb 1889 are single-source, left out); Rizal's letter 'To the Young Women of Malolos', 22 Feb 1889, " +
            "via Marcelo H. del Pilar (several sources); Alberta Uitangcoy-Santos a leader, her house still stands (Wikipedia); school site " +
            "(Instituto de Mujeres) on Sto. Nino St. near Calle Pariancillo (City Government of Malolos). Count said as 'about 20' (sources say " +
            "20 or 21). Stand-ins: the women use the Singkaban gown skin (its crown is part of the mesh) until a baro't saya skin exists; " +
            "the priest is not shown because no fitting costume exists.";
        d.historicalReviewRequired = true;
        d.reconstructionNotice = "STAND-IN FIGURES - HISTORICAL RECONSTRUCTION";
    }
}
#endif
