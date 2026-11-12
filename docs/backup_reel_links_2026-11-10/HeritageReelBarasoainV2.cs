#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using Act = HeritageReelDefinition.ActorAction;
using Amb = HeritageReelDefinition.Ambient;
using Cut = HeritageReelDefinition.Shot.Cut;

/// <summary>
/// Barasoain v2 "Born by One Vote" (docs/REELS_STORYBOARDS.md, docs/REEL_ENGINE_V2_PLAN.md), outside-shots version.
/// Stage (ReelModels/barasoain, front +Z): church door about (7, 0, 2.5), plaza to z 34, convent arcade x -3..-30 at z 1.7,
/// bell tower about (21.5, 0, -1). The two vote beats stay outside (closed doors, bell tower) until the interior set exists.
/// Overwrites title, shots, cast, ambient and sources of Reel_Barasoain; stage, unlock and set ID are kept.
/// The 28 Oct version is backed up in _Backups/2026-11-02_Barasoain_reel_v1/.
/// </summary>
public static class HeritageReelBarasoainV2
{
    const string ReelPath = "Assets/MalolosRush/UI/Resources/HeritageReels/Reel_Barasoain.asset";
    const string Presidential = "ReelModels/_cast/Reel_SK_Presidential_M_Player_Presidential_M";
    const string Barong = "ReelModels/_cast/Reel_SK_Barong_M_Player_Barong_M";
    const string Farmer = "ReelModels/_cast/Reel_SK_Farmer_M_SK_Farmer_Mixamo_RideSkin 1";
    const string BaroSaya = "ReelModels/_cast/Reel_BaroSaya_F_v01";   // women in baro't saya (period crowds)
    const string Street = "ReelModels/_cast/Reel_SK_Street_M_Player_Street_M";
    const string Katipunero = "ReelModels/_cast/Reel_Skin_Katipunero_SK_Katipunero_Mixamo_RideSkin 1";
    const string Kalesa = "ReelModels/kalesa/Reel_Main_Kalesa_Visual_v01";

    const string InteriorRoot = "Assets/MalolosRush/Art/Reels/Resources/ReelModels/barasoain_interior/";
    const string Interior = "ReelModels/barasoain_interior/BarasoainInterior1898/Prefabs/BarasoainInterior1898";
    // The 1898 session hall sits away from the church in the same stage: entrance at H, altar 34 m toward -Z.
    static readonly Vector3 H = new Vector3(0, 0, -150);
    /// <summary>Interior point from the Blender layout (x across, y from the entrance toward the altar).</summary>
    static Vector3 In(float x, float y, float z) => H + new Vector3(-x, z, -y);

    [MenuItem("Tools/Malolos Rush/Heritage Reels/Apply Barasoain v2 Story (overwrites shots)")]
    static void Apply()
    {
        if (Resources.Load<GameObject>(Interior) == null) MalolosRush.EditorTools.MarketKitInstaller.InstallFrom(InteriorRoot);
        var d = AssetDatabase.LoadAssetAtPath<HeritageReelDefinition>(ReelPath);
        if (d == null) { Debug.LogError("Barasoain reel asset missing: " + ReelPath); return; }
        Undo.RecordObject(d, "Barasoain v2 story");
        Fill(d);
        EditorUtility.SetDirty(d);
        AssetDatabase.SaveAssets();
        Debug.Log($"Barasoain reel: v2 story applied ({d.TotalDuration:0.0} s, {d.shots.Length} shots, {d.actors.Length} people).");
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
        d.title = "Born by One Vote";
        d.era = "Barasoain Church, 1898-1899";
        d.cinematic = true;
        d.filmGrain = true;
        d.followUpReelIds = new[] { "myth_first_republic", "myth_church_state_vote", "myth_baras_ng_suwail" };   // Myth vs Fact plays straight after
        d.actorsAlwaysVisible = false;

        var none = new Color(0, 0, 0, 0);
        var warm = new Color(.62f, .42f, .16f, .22f);
        var door = new Vector3(7, 0, 2.5f);

        // 1: bird's-eye drop from high over the plaza down to the facade
        var s1 = S("WideEstablish", 3.0f, new Vector3(7, 40, 30), new Vector3(6, 4, 24), new Vector3(7, 0, 14), new Vector3(7, 6, 2), 50,
            false, none, "TODAY - MALOLOS", "You've seen this church. It's on the 200-peso bill.", Cut.Auto);
        s1.curved = true; s1.camMid = new Vector3(7, 22, 31);
        s1.cite = "Wikipedia: Barasoain Church";
        var s2 = S("DollyIn", 2.5f, new Vector3(7, 1.8f, 26), new Vector3(7, 2.4f, 13), new Vector3(7, 4, 2), new Vector3(7, 3.4f, 2), 48,
            true, warm, "1898", "But what happened here?", Cut.TimeShift);
        s2.rollFrom = -6; s2.rollTo = 0;
        // 3: side tracking shot that rides along with a delegate walking to the door
        var s3 = S("SideTracking", 4.0f, new Vector3(-2.5f, 1.6f, 23), new Vector3(-2.0f, 1.8f, 23), new Vector3(2, 1.4f, 20), new Vector3(2, 1.4f, 20), 46,
            true, new Color(.7f, .48f, .2f, .2f), "SEPT 15, 1898", "Filipino delegates met here to write the country's constitution.", Cut.Hard);
        s3.follow = "DELEGATE A";
        s3.cite = "Wikipedia: Malolos Congress (Kalaw, 1927)";
        // 4: over Aguinaldo's shoulder to Mabini in his chair
        var s4 = S("OverShoulder", 3.5f, new Vector3(-5.87f, 1.85f, 3.51f), new Vector3(-6.1f, 1.8f, 3.75f), new Vector3(-10.5f, 1.15f, 7), new Vector3(-10.5f, 1.15f, 7), 40,
            true, new Color(.35f, .4f, .5f, .22f), "", "Plot twist: Aguinaldo's own adviser, Apolinario Mabini, said Congress had no right to write one.", Cut.Whip);
        s4.cite = "Wikipedia: Malolos Constitution; Philippine History";
        // 5: inside the session hall (1898 photo): crane down from the choir loft over the seated delegates, Dutch tilt; each side votes
        var s5 = S("DollyIn", 4.5f, In(0, 1.5f, 7.2f), In(-3.6f, 17.5f, 2.6f), In(0, 21, 1.0f), In(0, 21.5f, 1.3f), 46,
            true, new Color(.6f, .08f, .06f, .3f), "LATE 1898", "Inside, the hardest question: should church and state be separate? The vote... was a tie.", Cut.Whip);
        s5.curved = true; s5.camMid = In(-2.0f, 7.5f, 6.0f); s5.rollFrom = 0; s5.rollTo = -9;
        s5.cite = "Aguilar (2015), Southeast Asian Studies, Kyoto Univ.";
        // 6: from in front of the delegates (by the dais), low, back toward the rows: the last hand goes up
        var s6 = S("DetailCloseUp", 3.0f, In(2.4f, 25.4f, .9f), In(1.9f, 25.0f, 1.0f), In(.9f, 23f, 1.2f), In(.9f, 23f, 1.6f), 42,
            true, new Color(1f, .82f, .35f, .25f), "", "They voted again. Separation won by ONE vote.", Cut.Flash);
        s6.cite = "Aguilar (2015), Southeast Asian Studies, Kyoto Univ.";
        // 7: arc from the church to the convent, students walk in
        var s7 = S("WideEstablish", 3.0f, new Vector3(4, 2.5f, 16), new Vector3(-14, 2.2f, 13), new Vector3(2, 4, 3), new Vector3(-14, 2.4f, 2), 48,
            true, warm, "OCT 19, 1898", "And the convent next door? It became a Filipino-run university.", Cut.InkWipe);
        s7.curved = true; s7.camMid = new Vector3(-6, 3.2f, 18);
        s7.cite = "Barasoain Church parish; Wikipedia: Universidad Literaria";
        // 8: low and behind, the camera trails Aguinaldo's procession toward the church
        var s8 = S("LowAngleTableau", 4.0f, new Vector3(9.6f, 1.0f, 29.5f), new Vector3(9.2f, 1.1f, 29f), new Vector3(7, 2.0f, 21), new Vector3(7, 2.0f, 20.5f), 46,
            true, new Color(1f, .78f, .3f, .22f), "JAN 23, 1899", "Aguinaldo came in procession from the Cathedral and took his oath here. The First Philippine Republic was born.", Cut.Dissolve);
        s8.follow = "AGUINALDO"; s8.orbitDegrees = 18;
        s8.cite = "NHCP; Wikipedia: First Philippine Republic";
        // 9: back to today, a low slide along the whole front of the church
        var s9 = S("SideTracking", 2.4f, new Vector3(-10, .9f, 12), new Vector3(20, .9f, 12), new Vector3(-4, 4, 2), new Vector3(16, 6, 1), 40,
            false, none, "TODAY", "Not Asia's first republic, but its first constitutional one. Still standing in Malolos.", Cut.TimeShift);
        s9.cite = "Manila Bulletin, 'Asia's first republic' (2022)";
        d.shots = new[] { s1, s2, s3, s4, s5, s6, s7, s8, s9 };

        d.props = new[]
        {
            new HeritageReelDefinition.Prop { resource = Interior, pos = H, shots = "5-6" },
            // 4 Nov: DON's Meshy Mabini, seated in his wheelchair (static, no rig needed), replaces the seated Barong stand-in
            new HeritageReelDefinition.Prop { resource = "ReelModels/_cast/Mabini_Wheelchair_v01/Reel_Mabini_Wheelchair_v01", pos = new Vector3(-10.5f, 0, 7), yaw = 135, fitSize = 1.35f, shots = "4" },
        };

        // the session: delegates seated facing the presiding table; left half votes first, then the right half (a tie);
        // in shot 6 they vote again and one last hand (front right) goes up slowly
        var delegates = new System.Collections.Generic.List<HeritageReelDefinition.Actor>();
        float[] xs = { -1.9f, -.9f, .9f, 1.9f };
        float[] ys = { 19f, 21f, 23f };
        int n = 0;
        foreach (var y in ys)
            foreach (var x in xs)
            {
                bool leftSide = x < 0, last = y == 23f && x == .9f;
                var acts = new System.Collections.Generic.List<Act>
                {
                    A(Act.Kind.RaiseHand, 5, leftSide ? 1.3f : 2.7f, 1.5f),
                };
                if (last) acts.Add(A(Act.Kind.RaiseHand, 6, 1.1f, 1.9f));
                else if (leftSide || n % 3 == 0) acts.Add(A(Act.Kind.RaiseHand, 6, .15f, 2.8f));
                delegates.Add(new HeritageReelDefinition.Actor { label = last ? "LAST VOTE" : "DELEGATE " + (++n), modelResource = Barong, shots = "5-6",
                    pos = In(x, y, 0), yaw = 180, seated = true, actions = acts.ToArray() });
            }
        delegates.Add(P("PATERNO", Barong, "5-6", In(0, 30.95f, .45f), 0, A(Act.Kind.Talk, 5, 0f, 4.5f)));
        delegates.Add(P("SECRETARY", Barong, "5-6", In(-1.4f, 30.95f, .45f), 10, A(Act.Kind.Turn, 5, 2.6f, .5f, In(1.9f, 21, 0))));

        d.actors = new[]
        {
            // shot 3: delegates walk up the plaza to the door, guards at the door
            P("DELEGATE A", Barong, "3", new Vector3(2, 0, 20), 160, A(Act.Kind.Walk, 3, 0f, 3.8f, door + new Vector3(-.8f, 0, 1.5f))),
            P("DELEGATE B", Barong, "3", new Vector3(8.5f, 0, 22.5f), 180, A(Act.Kind.Walk, 3, .3f, 3.7f, door + new Vector3(.6f, 0, 2.2f))),
            P("DELEGATE C", Barong, "3", new Vector3(11.5f, 0, 17), 200, A(Act.Kind.Walk, 3, .6f, 3.2f, door + new Vector3(1.4f, 0, 3.0f))),
            P("GUARD", Katipunero, "3,8", new Vector3(4.6f, 0, 4.4f), 0),
            P("GUARD 2", Katipunero, "3,8", new Vector3(9.4f, 0, 4.4f), 0),
            // shot 4: Aguinaldo and Mabini by the convent; shot 8: Aguinaldo's procession (jumps to the plaza unseen in shot 7)
            P("AGUINALDO", Presidential, "4,8", new Vector3(-8, 0, 4.5f), -45,
                A(Act.Kind.Walk, 7, .1f, .05f, new Vector3(7, 0, 24)),
                A(Act.Kind.Turn, 7, .2f, .05f, new Vector3(7, 0, 0)),
                A(Act.Kind.Walk, 8, .2f, 3.6f, new Vector3(7, 0, 9))),
            // shot 7: students walk into the convent arcade
            P("STUDENT", Barong, "7", new Vector3(-9, 0, 15), 200, A(Act.Kind.Walk, 7, 0f, 3f, new Vector3(-11, 0, 3))),
            P("STUDENT 2", Farmer, "7", new Vector3(-12.5f, 0, 14), 190, A(Act.Kind.Walk, 7, .4f, 2.6f, new Vector3(-14, 0, 3))),
            // shot 8: townspeople cheer along the path
            P("TOWNSPERSON", Farmer, "8", new Vector3(3.8f, 0, 14), 90, A(Act.Kind.Cheer, 8, .8f, 3.0f)),
            P("TOWNSWOMAN", BaroSaya, "8", new Vector3(12.4f, 0, 16.5f), -100, A(Act.Kind.Clap, 8, .5f, 3.3f)),
            P("TOWNSPERSON 3", Katipunero, "8", new Vector3(3.6f, 0, 11), 80, A(Act.Kind.Cheer, 8, 1.2f, 2.6f)),
            P("TOWNSPERSON 4", Farmer, "8", new Vector3(10.6f, 0, 11.5f), -100, A(Act.Kind.Clap, 8, 1.0f, 2.8f)),
        };
        var all = new System.Collections.Generic.List<HeritageReelDefinition.Actor>(d.actors);
        all.AddRange(delegates);
        d.actors = all.ToArray();

        d.ambient = new[]
        {
            new Amb { kind = Amb.Kind.Crowd, pos = new Vector3(4, 0, 24), size = 11, count = 6, resource = Street + "," + Farmer, shots = "1,9" },
            new Amb { kind = Amb.Kind.Birds, pos = new Vector3(21.5f, 0, -1), size = 5, count = 8, shots = "1,9" },
            new Amb { kind = Amb.Kind.Dust, pos = In(0, 18, 0), size = 6, count = 40, shots = "5-6" },
            new Amb { kind = Amb.Kind.Flag, pos = new Vector3(13, 0, 8), size = 7, shots = "2-8" },
            new Amb { kind = Amb.Kind.PassingProp, resource = Kalesa, pos = new Vector3(-30, 0, 25), to = new Vector3(28, 0, 25), size = 4.2f, travelTime = 2.5f, shots = "2" },
            new Amb { kind = Amb.Kind.Crowd, pos = new Vector3(7, 0, 27), size = 9, count = 8, resource = Farmer + "," + BaroSaya + "," + Barong + "," + BaroSaya + "," + Katipunero, shots = "3,8" },
        };

        d.endTitle = "BORN BY ONE VOTE";
        d.endCaption = "Barasoain Church, Malolos: seat of the Malolos Congress and of the First Philippine Republic.";
        d.sourceLine = "Sources: Aguilar (2015) Southeast Asian Studies, Kyoto Univ.; Barasoain Church parish history; NHCP; Wikipedia";
        d.sourceUrls = new[]
        {
            "https://englishkyoto-seas.org/2015/08/vol-4-no-2-aguilar",
            "https://barasoainchurch.org/about-us/history",
            "https://barasoainchurch.org/about-us/malolos-congress",
            "https://en.wikipedia.org/wiki/Malolos_Congress",
            "https://en.wikipedia.org/wiki/First_Philippine_Republic",
            "https://en.wikipedia.org/wiki/Universidad_Literaria_y_Cientifica_de_Filipinas",
            "https://mb.com.ph/2022/01/23/asias-first-republic-2",
            "https://philhistoricsites.nhcp.gov.ph/registry_database/church-of-barasoain/",
        };
        d.sourceNotes = "STORY v2 (2 Nov 2026, docs/REELS_STORYBOARDS.md 'Born by One Vote'); v1 (28 Oct) backed up in " +
            "_Backups/2026-11-02_Barasoain_reel_v1. Facts: Congress convened 15 Sep 1898 (Kalaw 1927 via Wikipedia); Mabini questioned the " +
            "Congress's power to write a constitution (several sources); church-state separation: tie, then passed by one vote (Aguilar 2015; " +
            "exact count left out); Universidad Literaria de Filipinas created 19 Oct 1898, housed in the Barasoain convent (parish history, " +
            "Wikipedia); 23 Jan 1899 procession from Malolos Cathedral and oath, First Republic inaugurated (Wikipedia, NHCP); 'first " +
            "constitutional republic in Asia' wording because Lanfang (1777) and Formosa (1895) were earlier republics (Manila Bulletin 2022). " +
            "Staging: Mabini (who could not walk) is shown seated outside the convent. Shots 5-6 use the reel-only 1898 session-hall set " +
            "(Blender Town_Assets/BarasoainInterior_v01_claude_version), modelled from these reference photos (not shipped, cited only): " +
            "1898 Malolos Congress session photo and 1929 interior (Antigua Bulacan / T.A. Cruz Collections comparison image); 8 Dec 1929 " +
            "photo of Aguinaldo with delegates of the first assembly at Barasoain (Alamy image 745317646); interior and ceiling photos " +
            "(husayno.com); NHCP restoration render; old 'Malolos Church' facade photo ((c) John Tewell collection). Stand-in figures use " +
            "runner skins; women in baro't saya.";
        d.historicalReviewRequired = true;
        d.reconstructionNotice = "STAND-IN FIGURES - HISTORICAL RECONSTRUCTION";
    }
}
#endif
