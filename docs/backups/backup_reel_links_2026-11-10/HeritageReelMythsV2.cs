#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Act = HeritageReelDefinition.ActorAction;
using Amb = HeritageReelDefinition.Ambient;
using Cut = HeritageReelDefinition.Shot.Cut;
using Stamp = HeritageReelDefinition.Shot.Stamp;

/// <summary>
/// "Myth vs Fact" reels (docs/REELS_STORYBOARDS.md, research myths list). Each reel: the myth played straight -> glitch +
/// MYTH? stamp -> rewind -> FACT stamp with the real story -> one more surprising detail -> today (Malolos anchor).
/// Stages are borrowed from the landmark reels (Barasoain + 1898 session hall, Cathedral + Kalayaan tree, Casa Real + 1965 props).
/// Menu creates the assets if missing and rewrites their content (they are generated, not hand-edited).
/// </summary>
public static class HeritageReelMythsV2
{
    const string Dir = "Assets/MalolosRush/UI/Resources/HeritageReels/";
    const string Presidential = "ReelModels/_cast/Reel_SK_Presidential_M_Player_Presidential_M";
    const string Barong = "ReelModels/_cast/Mixamo_20261104/bautista/Reel_bautista";
    const string Farmer = "ReelModels/_cast/Mixamo_20261104/pedro/Reel_pedro";
    const string Street = "ReelModels/_cast/Mixamo_20261104/bautista/Reel_bautista";
    const string Katipunero = "ReelModels/_cast/Reel_Skin_Katipunero_SK_Katipunero_Mixamo_RideSkin 1";
    const string BaroSaya = "ReelModels/_cast/Reel_BaroSaya_F_v01";
    const string Interior = "ReelModels/barasoain_interior/BarasoainInterior1898/Prefabs/BarasoainInterior1898";
    const string Tree = "ReelModels/malolos_cathedral_extra/KalayaanTree/Prefabs/KalayaanTree";
    const string Gas = "ReelModels/casa_real_extra/CR_GasStation1965/Prefabs/CR_GasStation1965";
    const string Rubble = "ReelModels/casa_real_extra/CR_Rubble/Prefabs/CR_Rubble";

    static readonly Vector3 BarDoor = new Vector3(7, 0, 2.5f);
    static readonly Vector3 H = new Vector3(0, 0, -150);
    static Vector3 In(float x, float y, float z) => H + new Vector3(-x, z, -y);
    static readonly Vector3 T = new Vector3(-5.5f, 0, 5.5f);
    static readonly Vector3 CrDoor = new Vector3(4.9f, 0, 6.8f);
    static readonly Color None = new Color(0, 0, 0, 0), Warm = new Color(.62f, .42f, .16f, .22f), Cool = new Color(.3f, .35f, .45f, .25f);

    [MenuItem("Tools/Malolos Rush/Heritage Reels/Create or Update Myth vs Fact Reels")]
    static void Build()
    {
        Make("Reel_Myth_FirstRepublic", "Reel_Barasoain", FirstRepublic);
        Make("Reel_Myth_KalayaanTree", "Reel_MalolosCathedral", KalayaanTree);
        Make("Reel_Myth_BarasNgSuwail", "Reel_Barasoain", BarasNgSuwail);
        Make("Reel_Myth_ChurchStateVote", "Reel_Barasoain", ChurchStateVote);
        Make("Reel_Myth_HeritageSafe", "Reel_CasaReal", HeritageSafe);
        AssetDatabase.SaveAssets();
        Debug.Log("Myth vs Fact: 5 reels created/updated.");
    }

    static void Make(string file, string stageFrom, System.Action<HeritageReelDefinition> fill)
    {
        string path = Dir + file + ".asset";
        var d = AssetDatabase.LoadAssetAtPath<HeritageReelDefinition>(path);
        if (d == null) { d = ScriptableObject.CreateInstance<HeritageReelDefinition>(); AssetDatabase.CreateAsset(d, path); }
        var src = AssetDatabase.LoadAssetAtPath<HeritageReelDefinition>(Dir + stageFrom + ".asset");
        d.stageResource = src.stageResource; d.fitSize = src.fitSize; d.stageYaw = src.stageYaw; d.stageOffset = src.stageOffset;
        d.groundColor = src.groundColor; d.backdrop = src.backdrop; d.bigGround = src.bigGround;
        d.setId = ""; d.unlockRule = HeritageReelDefinition.UnlockRule.Open; d.unlockHint = "";
        d.cinematic = true; d.filmGrain = true; d.actorsAlwaysVisible = false; d.stageShots = "";
        d.props = new HeritageReelDefinition.Prop[0]; d.ambient = new Amb[0]; d.actors = new HeritageReelDefinition.Actor[0];
        d.era = "MYTH vs FACT";
        d.historicalReviewRequired = true;
        d.reconstructionNotice = "STAND-IN FIGURES - HISTORICAL RECONSTRUCTION";
        fill(d);
        EditorUtility.SetDirty(d);
    }

    static HeritageReelDefinition.Shot S(string preset, float dur, Vector3 from, Vector3 to, Vector3 look0, Vector3 look1, float fov,
        bool historic, Color tint, string date, string caption, Cut cut, Stamp stamp = Stamp.None, int rewindOf = 0)
        => new HeritageReelDefinition.Shot { preset = preset, duration = dur, camFrom = from, camTo = to, lookFrom = look0, lookTo = look1, fov = fov,
            historic = historic, tint = tint, dateCard = date, caption = caption, transition = cut, stamp = stamp, rewindOf = rewindOf };

    /// <summary>The rewind shot: shot 1's camera path backwards, fast, with a grey tint.</summary>
    static HeritageReelDefinition.Shot Rewind(HeritageReelDefinition.Shot s1)
    {
        var r = S(s1.preset, 1.3f, s1.camTo, s1.camFrom, s1.lookTo, s1.lookFrom, s1.fov, s1.historic, new Color(.45f, .45f, .5f, .3f), "<< REWIND", "", Cut.Hard, Stamp.None, 1);
        r.curved = s1.curved; r.camMid = s1.camMid; r.ease = HeritageReelDefinition.Shot.EaseKind.Linear; r.rollFrom = 3; r.rollTo = -3;
        return r;
    }

    static Act A(Act.Kind k, int shot, float at, float dur, Vector3 target = default) => new Act { kind = k, shot = shot, at = at, duration = dur, target = target };
    static HeritageReelDefinition.Actor P(string label, string model, string shots, Vector3 pos, float yaw, params Act[] acts)
        => new HeritageReelDefinition.Actor { label = label, modelResource = model, shots = shots, pos = pos, yaw = yaw, actions = acts };

    // ------------------------------------------------------------------ M1
    static void FirstRepublic(HeritageReelDefinition d)
    {
        d.reelId = "myth_first_republic";
        d.title = "Myth vs Fact: The First Republic in Asia?";
        // low fast arc through the cheering fans
        var s1 = S("SideTracking", 3.0f, new Vector3(-2, 1.2f, 22), new Vector3(12, 1.3f, 22), new Vector3(3, 1.4f, 18.5f), new Vector3(8, 1.5f, 18.5f), 46,
            false, None, "", "People say: Malolos was the very first republic in Asia.", Cut.Auto);
        s1.curved = true; s1.camMid = new Vector3(5, 1.1f, 23.5f);
        // tilted extreme close-up on a cheering fan
        var s2 = S("DetailCloseUp", 2.2f, new Vector3(8.6f, 1.7f, 20.4f), new Vector3(8.5f, 1.65f, 20.0f), new Vector3(8.5f, 1.5f, 18.5f), new Vector3(8.5f, 1.55f, 18.5f), 30,
            false, Cool, "", "Wait... is that true?", Cut.Glitch, Stamp.Myth);
        s2.rollFrom = 12; s2.rollTo = 18;
        var s3 = Rewind(s1);
        // map view: high overhead, slowly sinking
        var s4 = S("Pullback", 3.5f, new Vector3(7, 46, 17), new Vector3(7, 38, 12), new Vector3(7, 0, 9), new Vector3(7, 0, 8), 48,
            true, Warm, "1777 / 1895", "Older republics existed in Asia: the Lanfang Republic in Borneo (1777) and the Republic of Formosa (1895).", Cut.Glitch, Stamp.Fact);
        s4.cite = "Manila Bulletin (2022); Wikipedia";
        // reverse angle: from the presiding table back toward the entrance
        var s5 = S("DollyIn", 3.5f, In(0, 29.5f, 3.6f), In(0, 24, 3.0f), In(0, 2, 3), In(0, 4, 2.8f), 46,
            true, Warm, "1899", "What made Malolos special: its constitution was approved by a congress, meeting right here in Barasoain.", Cut.Dissolve);
        s5.cite = "Manila Bulletin, 'Asia's first republic' (2022)";
        // today: ground-level track along the plaza fence
        var s6 = S("SideTracking", 2.8f, new Vector3(-20, 1.4f, 38), new Vector3(-4, 1.4f, 38), new Vector3(0, 3, 10), BarDoor + new Vector3(0, 5, 0), 44,
            false, None, "TODAY", "Not Asia's first republic, but its first CONSTITUTIONAL one. Barasoain, Malolos.", Cut.TimeShift);
        d.shots = new[] { s1, s2, s3, s4, s5, s6 };
        d.props = new[] { new HeritageReelDefinition.Prop { resource = Interior, pos = H, shots = "5" } };
        d.actors = new[]
        {
            P("FAN", Street, "1-3", new Vector3(2, 0, 18), 20, A(Act.Kind.Cheer, 1, .4f, 2.5f)),
            P("FAN 2", Farmer, "1-3", new Vector3(5, 0, 19), -10, A(Act.Kind.Clap, 1, .2f, 2.7f)),
            P("FAN 3", BaroSaya, "1-3", new Vector3(8.5f, 0, 18.5f), -30, A(Act.Kind.Cheer, 1, .8f, 2.1f)),
        };
        d.ambient = new[] { new Amb { kind = Amb.Kind.Flag, pos = new Vector3(13, 0, 8), size = 7, shots = "4" } };
        d.endTitle = "MYTH vs FACT";
        d.endCaption = "Malolos: the first CONSTITUTIONAL republic in Asia, not the first republic.";
        d.sourceLine = "Sources: Manila Bulletin 'Asia's first republic' (2022); Wikipedia (First Philippine Republic, Lanfang Republic, Republic of Formosa)";
        d.sourceUrls = new[] { "https://mb.com.ph/2022/01/23/asias-first-republic-2", "https://en.wikipedia.org/wiki/First_Philippine_Republic", "https://en.wikipedia.org/wiki/Lanfang_Republic", "https://en.wikipedia.org/wiki/Republic_of_Formosa" };
        d.sourceNotes = "Myth vs Fact M1 (2 Nov 2026). Lanfang 1777 and Formosa 1895 predate the 1899 republic; Malolos's distinction is a constitution approved by a national congress (Manila Bulletin 2022 editorial). Interior is the 1898 session-hall set.";
    }

    // ------------------------------------------------------------------ M2
    static void KalayaanTree(HeritageReelDefinition d)
    {
        d.reelId = "myth_kalayaan_tree";
        d.title = "Myth vs Fact: Who Planted the Kalayaan Tree?";
        d.props = new[] { new HeritageReelDefinition.Prop { resource = Tree, pos = T, fitSize = 8f } };
        // over Aguinaldo's shoulder as he kneels at the tree
        var s1 = S("OverShoulder", 3.0f, T + new Vector3(2.3f, 1.7f, 2.4f), T + new Vector3(2.0f, 1.6f, 2.1f), T + new Vector3(0, 1.0f, 0), T + new Vector3(0, .9f, 0), 42,
            true, Warm, "", "People say: General Aguinaldo planted the Kalayaan Tree himself.", Cut.Auto);
        // dolly zoom ('vertigo') on the trunk
        var s2 = S("DetailCloseUp", 2.2f, T + new Vector3(1.2f, 1.3f, 1.6f), T + new Vector3(3.5f, 1.3f, 4.6f), T + new Vector3(0, 1.4f, 0), T + new Vector3(0, 1.4f, 0), 60,
            true, Cool, "", "Wait... is that true?", Cut.Glitch, Stamp.Myth);
        s2.fovTo = 26;
        var s3 = Rewind(s1);
        // bird's-eye over the canopy, like an old aerial photo
        var s4 = S("Pullback", 3.5f, T + new Vector3(0, 22, 3), T + new Vector3(0, 17, 1.5f), T, T + new Vector3(0, 0, -.5f), 48,
            true, new Color(.55f, .5f, .4f, .3f), "SEPT 1898", "Old photos of the cathedral patio from 1898 already show the tree standing there.", Cut.Glitch, Stamp.Fact);
        s4.cite = "Bulakenyo.ph (2020), citing old photos";
        // reverse angle from the facade side, looking out over the meeting to the plaza
        var s5 = S("DollyIn", 3.5f, T + new Vector3(-1.8f, 1.3f, -2.6f), T + new Vector3(-1.3f, 1.3f, -1.9f), T + new Vector3(.3f, 1.4f, 1.5f), T + new Vector3(.4f, 1.4f, 1.6f), 44,
            true, Warm, "", "But this part is true: Aguinaldo and his officials held meetings under it.", Cut.InkWipe);
        s5.cite = "City Government of Malolos";
        // today: telephoto from across the plaza
        var s6 = S("WideEstablish", 2.8f, new Vector3(10, 1.5f, 19), new Vector3(9.4f, 1.5f, 18.4f), T + new Vector3(0, 3, 0), T + new Vector3(0, 3.4f, 0), 24,
            false, None, "TODAY", "The Kalayaan Tree is still alive in the Malolos Cathedral yard. Go see it.", Cut.TimeShift);
        d.shots = new[] { s1, s2, s3, s4, s5, s6 };
        d.actors = new[]
        {
            P("AGUINALDO", Presidential, "1,3", T + new Vector3(.9f, 0, 1.0f), -135, A(Act.Kind.Bow, 1, .5f, 2.3f)),
            P("AGUINALDO ", Presidential, "5", T + new Vector3(1.2f, 0, 1.0f), -130, A(Act.Kind.Talk, 5, .2f, 3.2f)),
            P("OFFICIAL", Barong, "5", T + new Vector3(-1.1f, 0, 1.3f), 120, A(Act.Kind.Point, 5, 1.2f, 1.4f, T + new Vector3(1.2f, 1.5f, 1.0f))),
            P("OFFICIAL 2", Barong, "5", T + new Vector3(.1f, 0, 2.3f), 180, A(Act.Kind.Talk, 5, .9f, 2.5f)),
        };
        d.endTitle = "MYTH vs FACT";
        d.endCaption = "Aguinaldo didn't plant the Kalayaan Tree, but he held meetings under it.";
        d.sourceLine = "Sources: City Government of Malolos; Bulakenyo.ph (2020, old photos); Inquirer";
        d.sourceUrls = new[] { "https://maloloscity.gov.ph/aboutus/", "https://www.bulakenyo.ph/kalayaan-tree-of-malolos-the-legendary-tree/", "https://newsinfo.inquirer.net/?p=228607" };
        d.sourceNotes = "Myth vs Fact M2 (2 Nov 2026). 'Aguinaldo planted it' called a misconception; old 1898 patio photos show the tree (Bulakenyo.ph - supporting source, REVIEW: find the photo itself). Meetings under the tree: City Government of Malolos.";
    }

    // ------------------------------------------------------------------ M3
    static void BarasNgSuwail(HeritageReelDefinition d)
    {
        d.reelId = "myth_baras_ng_suwail";
        d.title = "Myth vs Fact: Where Does 'Barasoain' Come From?";
        // worm's-eye from the church steps up at the 'defiant' crowd
        var s1 = S("LowAngleTableau", 3.0f, BarDoor + new Vector3(0, .3f, 4.5f), BarDoor + new Vector3(.6f, .35f, 5.0f), BarDoor + new Vector3(0, 1.7f, 8), BarDoor + new Vector3(.3f, 1.9f, 8), 52,
            true, Warm, "", "Some people say 'Barasoain' comes from 'baras ng suwail', the dungeon of the defiant.", Cut.Auto);
        s1.cite = "Barasoain Church parish history";
        // dolly zoom out from the facade
        var s2 = S("Pullback", 2.2f, BarDoor + new Vector3(0, 3, 8), BarDoor + new Vector3(0, 3, 20), BarDoor + new Vector3(0, 4.5f, 0), BarDoor + new Vector3(0, 4.5f, 0), 58,
            true, Cool, "", "Wait... is that true?", Cut.Glitch, Stamp.Myth);
        s2.fovTo = 22;
        var s3 = Rewind(s1);
        // crane straight up the side of the bell tower
        var s4 = S("Pullback", 3.5f, new Vector3(12, 2, 15), new Vector3(12, 15, 15), new Vector3(21.5f, 4, -1), new Vector3(21.5f, 17, -1), 46,
            true, Warm, "", "The name comes from Barasoain, a town in Navarre, Spain.", Cut.Glitch, Stamp.Fact);
        s4.cite = "Barasoain Church parish history (J. P. W. Tantoco); Wikipedia";
        // long telephoto on the tower top from far away
        var s5 = S("WideEstablish", 3.5f, new Vector3(-30, 10, 60), new Vector3(-28, 10.5f, 58), new Vector3(21.5f, 18.5f, -1), new Vector3(21.5f, 19.5f, -1), 12,
            true, Warm, "", "Bulacan historian Jose P. W. Tantoco: the missionaries named it after a town of the same name back home.", Cut.InkWipe);
        s5.cite = "Barasoain Church parish history";
        // today: from the plaza corner by the convent, past its arcade
        var s6 = S("DollyIn", 2.8f, new Vector3(-7, 1.6f, 9), new Vector3(-4.5f, 1.7f, 8), BarDoor + new Vector3(0, 4, 0), BarDoor + new Vector3(0, 4.5f, 0), 46,
            false, None, "TODAY", "A Spanish town's name, on the most famous church in Malolos.", Cut.TimeShift);
        d.shots = new[] { s1, s2, s3, s4, s5, s6 };
        d.actors = new[]
        {
            P("REBEL", Katipunero, "1,3", BarDoor + new Vector3(-1.2f, 0, 7), 0, A(Act.Kind.Cheer, 1, .4f, 2.4f)),
            P("REBEL 2", Katipunero, "1,3", BarDoor + new Vector3(.4f, 0, 7.5f), 10, A(Act.Kind.RaiseHand, 1, .2f, 2.6f)),
            P("REBEL 3", Farmer, "1,3", BarDoor + new Vector3(1.8f, 0, 7), -10, A(Act.Kind.Cheer, 1, .7f, 2.1f)),
        };
        d.ambient = new[] { new Amb { kind = Amb.Kind.Birds, pos = new Vector3(21.5f, 0, -1), size = 5, count = 8, shots = "5,6" } };
        d.endTitle = "MYTH vs FACT";
        d.endCaption = "Barasoain is named after a town in Navarre, Spain - not 'baras ng suwail'.";
        d.sourceLine = "Sources: Barasoain Church parish history (J. P. W. Tantoco); Wikipedia (Barasoain Church)";
        d.sourceUrls = new[] { "https://en.wikipedia.org/wiki/Barasoain_Church", "https://barasoainchurch.org/about-us/history" };
        d.sourceNotes = "Myth vs Fact M3 (2 Nov 2026, source audit). The parish history page records both readings: some link the name to 'Baras ng Suwail' (dungeon of the defiant); Jose P. W. Tantoco, former president of Bulacan Historical, Inc., says the missionaries named it after Barasoain in Navarre, Spain. Wikipedia agrees with Navarre. Aranguren hometown detail removed (Wikipedia only).";
    }

    // ------------------------------------------------------------------ M4
    static void ChurchStateVote(HeritageReelDefinition d)
    {
        d.reelId = "myth_church_state_vote";
        d.title = "Myth vs Fact: Did Everyone Agree?";
        d.props = new[] { new HeritageReelDefinition.Prop { resource = Interior, pos = H, shots = "1-5" } };
        // over Paterno's shoulder at the presiding table, looking at the delegates
        var s1 = S("OverShoulder", 3.0f, In(-.7f, 31.8f, 2.0f), In(-.5f, 31.4f, 2.1f), In(0, 21, 1.2f), In(0, 21.5f, 1.3f), 44,
            true, Warm, "1898", "People think: the Malolos Congress all agreed to separate church and state.", Cut.Auto);
        // floor level between the chairs
        var s2 = S("DetailCloseUp", 2.2f, In(0, 20.0f, .35f), In(0, 20.6f, .4f), In(.9f, 23, 1.2f), In(.9f, 23, 1.3f), 50,
            true, Cool, "", "Wait... is that true?", Cut.Glitch, Stamp.Myth);
        var s3 = Rewind(s1);
        // straight down from the ceiling: the hall splits in two
        var s4 = S("Pullback", 3.5f, In(0, 21.4f, 8.2f), In(0, 21.6f, 7.4f), In(0, 21, 0), In(0, 21.1f, 0), 52,
            true, new Color(.6f, .08f, .06f, .3f), "", "The first vote was a TIE.", Cut.Glitch, Stamp.Fact);
        s4.cite = "Aguilar (2015), Southeast Asian Studies, Kyoto Univ.";
        // side profile sliding along the front row to the last hand
        var s5 = S("SideTracking", 3.5f, In(4.2f, 19.5f, 1.3f), In(4.2f, 23, 1.3f), In(.9f, 19.5f, 1.4f), In(.9f, 23, 1.6f), 42,
            true, new Color(1f, .82f, .35f, .25f), "", "They voted again. Separation won by just ONE vote.", Cut.Flash);
        s5.cite = "Aguilar (2015), Southeast Asian Studies, Kyoto Univ.";
        // today: from bell-tower height down over the plaza
        var s6 = S("Pullback", 2.8f, new Vector3(19, 16, 4), new Vector3(17, 15, 9), new Vector3(7, 2, 14), new Vector3(6, 1, 18), 48,
            false, None, "TODAY", "One vote, inside Barasoain Church, Malolos.", Cut.TimeShift);
        d.shots = new[] { s1, s2, s3, s4, s5, s6 };
        var cast = new List<HeritageReelDefinition.Actor>();
        float[] xs = { -1.9f, -.9f, .9f, 1.9f };
        float[] ys = { 19f, 21f, 23f };
        int n = 0;
        foreach (var y in ys)
            foreach (var x in xs)
            {
                bool left = x < 0, last = y == 23f && x == .9f;
                var acts = new List<Act>
                {
                    A(Act.Kind.RaiseHand, 1, .8f, 2.0f),                 // the myth: everyone at once
                    A(Act.Kind.RaiseHand, 4, left ? .6f : 1.9f, 1.4f),    // the fact: one side, then the other
                };
                if (last) acts.Add(A(Act.Kind.RaiseHand, 5, 1.2f, 2.2f));
                else if (left || n % 3 == 0) acts.Add(A(Act.Kind.RaiseHand, 5, .15f, 3.2f));
                cast.Add(new HeritageReelDefinition.Actor { label = last ? "LAST VOTE" : "DELEGATE " + (++n), modelResource = Barong, shots = "1-5", pos = In(x, y, 0), yaw = 180, seated = true, actions = acts.ToArray() });
            }
        cast.Add(P("PATERNO", Barong, "1-5", In(0, 30.95f, .45f), 0, A(Act.Kind.Talk, 1, 0f, 3f), A(Act.Kind.Talk, 4, 0f, 3.5f)));
        d.actors = cast.ToArray();
        d.ambient = new[] { new Amb { kind = Amb.Kind.Dust, pos = In(0, 18, 0), size = 6, count = 40, shots = "1-5" } };
        d.endTitle = "MYTH vs FACT";
        d.endCaption = "Church and state were separated by a single vote.";
        d.sourceLine = "Sources: Aguilar (2015) Southeast Asian Studies, Kyoto Univ.";
        d.sourceUrls = new[] { "https://englishkyoto-seas.org/2015/08/vol-4-no-2-aguilar", "https://en.wikipedia.org/wiki/Malolos_Congress" };
        d.sourceNotes = "Myth vs Fact M4 (2 Nov 2026). Tie on the first vote, then separation passed by one vote (Aguilar 2015). Exact count (e.g. 26-25) left out. 1898 session-hall set.";
    }

    // ------------------------------------------------------------------ M5
    static void HeritageSafe(HeritageReelDefinition d)
    {
        d.reelId = "myth_heritage_safe";
        d.title = "Myth vs Fact: Are Old Buildings Always Safe?";
        d.stageShots = "1-3,5,6";
        d.props = new[]
        {
            new HeritageReelDefinition.Prop { resource = Rubble, pos = new Vector3(4.9f, 0, -.7f), fitSize = 20f, shots = "4" },
            new HeritageReelDefinition.Prop { resource = Gas, pos = new Vector3(8.5f, 0, 5.0f), shots = "4" },
        };
        // telephoto 'postcard' from across the street
        var s1 = S("WideEstablish", 3.0f, CrDoor + new Vector3(0, 2.2f, 38), CrDoor + new Vector3(0, 2.4f, 36), CrDoor + new Vector3(0, 4, 0), CrDoor + new Vector3(0, 4.2f, 0), 18,
            false, None, "", "People think: historic buildings like Casa Real are always protected.", Cut.Auto);
        s1.fovTo = 22;
        // snap zoom onto the museum sign
        var s2 = S("DollyIn", 2.2f, CrDoor + new Vector3(0, 3.5f, 7.5f), CrDoor + new Vector3(0, 3.5f, 7.3f), CrDoor + new Vector3(0, 4.6f, .1f), CrDoor + new Vector3(0, 4.6f, .1f), 45,
            false, Cool, "", "Wait... is that true?", Cut.Glitch, Stamp.Myth);
        s2.fovTo = 16; s2.ease = HeritageReelDefinition.Shot.EaseKind.EaseOut;
        var s3 = Rewind(s1);
        // overhead of the demolished lot
        var s4 = S("Pullback", 3.5f, new Vector3(4.9f, 30, 7), new Vector3(4.9f, 24, 5), new Vector3(4.9f, 0, -.7f), new Vector3(4.9f, 0, -.5f), 50,
            true, new Color(.25f, .5f, .55f, .22f), "1965", "In 1965, most of Casa Real was demolished, to make room for a gas station.", Cut.Glitch, Stamp.Fact);
        s4.cite = "NHCP; Akyat-Bahay Gangster heritage blog (2016)";
        // dolly zoom on the rebuilt facade
        var s5 = S("DollyIn", 3.5f, CrDoor + new Vector3(0, 3, 22), CrDoor + new Vector3(0, 3, 10), CrDoor + new Vector3(0, 3.5f, 0), CrDoor + new Vector3(0, 3.5f, 0), 24,
            true, new Color(.6f, .5f, .3f, .18f), "1980", "Citizens went to court. It became a National Shrine that same year, and was reconstructed in 1980.", Cut.Flash);
        s5.fovTo = 52;
        s5.cite = "Executive Order No. 173 (1965); NHCP; Akyat-Bahay Gangster heritage blog (2016)";
        // today: worm's-eye from the sidewalk up at the balcony and flags
        var s6 = S("LowAngleTableau", 2.8f, CrDoor + new Vector3(1.6f, .5f, 3.7f), CrDoor + new Vector3(.6f, .6f, 3.2f), CrDoor + new Vector3(0, 6.5f, 0), CrDoor + new Vector3(0, 6.8f, 0), 52,
            false, None, "TODAY", "Heritage survives when people protect it. Casa Real, Malolos.", Cut.TimeShift);
        d.shots = new[] { s1, s2, s3, s4, s5, s6 };
        d.actors = new[]
        {
            P("CITIZEN", Street, "5", new Vector3(-.6f, 0, 11.0f), 180, A(Act.Kind.Point, 5, .3f, 2.4f, CrDoor + new Vector3(0, 2, 0))),
            P("CITIZEN 2", Barong, "5", new Vector3(.9f, 0, 10.6f), 170, A(Act.Kind.Cheer, 5, .8f, 2.2f)),
            P("CITIZEN 3", BaroSaya, "5", new Vector3(2.3f, 0, 11.2f), 200, A(Act.Kind.Clap, 5, .5f, 2.6f)),
        };
        d.ambient = new[] { new Amb { kind = Amb.Kind.Dust, pos = new Vector3(5, 0, 1), size = 7, count = 30, shots = "4" } };
        d.endTitle = "MYTH vs FACT";
        d.endCaption = "Casa Real was demolished in 1965, declared a shrine that same year, and rebuilt in 1980.";
        d.sourceLine = "Sources: Executive Order No. 173 (1965); NHCP / Museo ng Kasaysayang Pampulitika ng Pilipinas";
        d.sourceUrls = new[] { "https://www.lawphil.net/executive/execord/eo1965/eo_173_1965.html", "https://en.wikipedia.org/wiki/Museum_of_Philippine_Political_History" };
        d.sourceNotes = "Myth vs Fact M5 (2 Nov 2026, source audit). Demolished 1965 and reconstructed 1980: NHCP / Museo ng Kasaysayang Pampulitika ng Pilipinas post 'Today in Philippine Political History, 04 October 1965'. Declared a National Shrine by EO 173, 4 Oct 1965 (signed by President Diosdado Macapagal). The gas-station and court-case stories were removed: no concrete source.";
    }
}
#endif



