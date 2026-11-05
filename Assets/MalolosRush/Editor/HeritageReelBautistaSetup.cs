#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

/// <summary>
/// Installs the reel-only Bautista House model (Blender: Town_Assets/BautistaHouse_v01_claude_version) and creates
/// Reel_BautistaHouse ("Rizal Was Here", docs/REELS_STORYBOARDS.md). The reel asset is only created when missing;
/// hand edits to an existing one are never overwritten.
/// </summary>
public static class HeritageReelBautistaSetup
{
    const string ModelRoot = "Assets/MalolosRush/Art/Reels/Resources/ReelModels/bautista_house/";
    const string HouseRes = "ReelModels/bautista_house/BautistaHouse/Prefabs/BautistaHouse";
    const string TreeRes = "ReelModels/bautista_house/BautistaPlumeria/Prefabs/BautistaPlumeria";
    const string ReelPath = "Assets/MalolosRush/UI/Resources/HeritageReels/Reel_BautistaHouse.asset";

    [MenuItem("Tools/Malolos Rush/Heritage Reels/Install Bautista House Reel")]
    static void Install()
    {
        AssetDatabase.Refresh();
        MalolosRush.EditorTools.MarketKitInstaller.InstallFrom(ModelRoot);
        var house = Resources.Load<GameObject>(HouseRes);
        if (house == null) { Debug.LogError("Bautista reel: house prefab missing at " + HouseRes); return; }

        // Which way does the imported model face, and which side are the gate and marker on?
        float yaw, gateSide;
        Measure(house, out yaw, out gateSide);

        if (AssetDatabase.LoadAssetAtPath<HeritageReelDefinition>(ReelPath) != null)
        {
            Debug.Log($"Bautista reel: prefabs installed. Reel asset already exists, left as is (measured yaw {yaw}, gate side {gateSide}).");
            return;
        }
        var d = ScriptableObject.CreateInstance<HeritageReelDefinition>();
        Fill(d, yaw, gateSide);
        AssetDatabase.CreateAsset(d, ReelPath);
        AssetDatabase.SaveAssets();
        Selection.activeObject = d;
        Debug.Log($"Bautista reel: installed and created {ReelPath} ({d.TotalDuration:0.0} s, yaw {yaw}, gate side {gateSide}).");
    }

    const string Rizal = "ReelModels/_cast/Reel_SK_Presidential_M_Player_Presidential_M";
    const string Barong = "ReelModels/_cast/Reel_SK_Barong_M_Player_Barong_M";
    const string Farmer = "ReelModels/_cast/Reel_SK_Farmer_M_SK_Farmer_Mixamo_RideSkin 1";
    const string BaroSaya = "ReelModels/_cast/Reel_BaroSaya_F_v01";   // women in baro't saya (period crowds)
    const string Street = "ReelModels/_cast/Reel_SK_Street_M_Player_Street_M";
    const string Kalesa = "ReelModels/kalesa/Reel_Main_Kalesa";

    /// <summary>Engine v2 pass (docs/REEL_ENGINE_V2_PLAN.md): real people, a kalesa arriving, candles, banderitas, birds,
    /// crane / curved / tilted cameras and varied cuts. Overwrites shots, actors and ambient of the existing reel (explicit menu).</summary>
    [MenuItem("Tools/Malolos Rush/Heritage Reels/Apply Bautista v2 Story (overwrites shots)")]
    static void ApplyV2()
    {
        var d = AssetDatabase.LoadAssetAtPath<HeritageReelDefinition>(ReelPath);
        if (d == null) { Debug.LogError("Bautista reel: run Install Bautista House Reel first."); return; }
        Undo.RecordObject(d, "Bautista v2 story");
        float s = d.props != null && d.props.Length > 0 && d.props[0].pos.x < 0 ? -1f : 1f;   // gate / tree side
        var kalesa = Resources.Load<GameObject>(Kalesa) != null ? Kalesa : FindKalesa();
        Fill(d, d.stageYaw, s);
        V2(d, s, kalesa);
        EditorUtility.SetDirty(d);
        AssetDatabase.SaveAssets();
        Debug.Log($"Bautista reel: v2 story applied ({d.TotalDuration:0.0} s, kalesa '{kalesa}').");
    }

    static string FindKalesa()
    {
        foreach (var g in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/MalolosRush/Art/Reels/Resources/ReelModels/kalesa" }))
        {
            var p = AssetDatabase.GUIDToAssetPath(g);
            return p.Substring(p.IndexOf("/Resources/") + "/Resources/".Length).Replace(".prefab", "");
        }
        return "";
    }

    static HeritageReelDefinition.ActorAction Act(HeritageReelDefinition.ActorAction.Kind k, int shot, float at, float dur, Vector3 target = default, bool left = false)
        => new HeritageReelDefinition.ActorAction { kind = k, shot = shot, at = at, duration = dur, target = target, left = left };

    static void V2(HeritageReelDefinition d, float s, string kalesa)
    {
        var K = HeritageReelDefinition.Shot.Cut.Hard;
        var sh = d.shots;
        // 1 crane up from the street to the facade
        sh[0].curved = true; sh[0].camFrom = new Vector3(-s * 7, 1.1f, 15); sh[0].camMid = new Vector3(-s * 3, 2.2f, 12.5f); sh[0].camTo = new Vector3(-s * 1, 4.2f, 13);
        sh[0].lookFrom = new Vector3(-s * 2, 2.2f, 0); sh[0].lookTo = new Vector3(0, 4.6f, 0);
        sh[1].transition = K;
        // 3 1877: time shift, slight tilt settling
        sh[2].transition = HeritageReelDefinition.Shot.Cut.TimeShift; sh[2].rollFrom = -6; sh[2].rollTo = 0;
        // 4 whip to the ground-floor detail
        sh[3].transition = HeritageReelDefinition.Shot.Cut.Whip;
        // 5 night: follow Rizal from the kalesa to the door
        sh[4].transition = HeritageReelDefinition.Shot.Cut.Dissolve; sh[4].follow = "RIZAL";
        sh[4].camFrom = new Vector3(-1.8f, 1.7f, 9.5f); sh[4].camTo = new Vector3(-1.2f, 1.7f, 8.6f);
        sh[4].lookFrom = new Vector3(3.6f, 1.3f, 4.4f); sh[4].lookTo = new Vector3(3.2f, 1.3f, 4.2f);
        // 6 orbit the meeting at the door
        sh[5].transition = K;
        // 7 hard red cut with a Dutch tilt
        sh[6].transition = HeritageReelDefinition.Shot.Cut.Flash; sh[6].rollFrom = 8; sh[6].rollTo = 14;
        // 8 1898-99: ink wipe, low curved track past the clerks
        sh[7].transition = HeritageReelDefinition.Shot.Cut.InkWipe; sh[7].curved = true;
        sh[7].camFrom = new Vector3(s * 6, .9f, 9); sh[7].camMid = new Vector3(s * 2, 1.2f, 7.5f); sh[7].camTo = new Vector3(-s * 2, 1.6f, 9);
        sh[7].lookFrom = new Vector3(s * 1.5f, 1.8f, 1); sh[7].lookTo = new Vector3(-s * .5f, 2.6f, 0);
        // 9 back to today: from the marker, swing up and around
        sh[8].transition = HeritageReelDefinition.Shot.Cut.TimeShift; sh[8].curved = true; sh[8].camMid = new Vector3(s * 7, 3.5f, 10);
        // on-screen source credits (DON: every claim needs a concrete source)
        sh[4].caption = "In June 1892, a guest arrived.";   // no source says the visit was at night; the night look is only a mood
        sh[2].cite = "Bluprint; Wikipedia: Malolos Historic Town Center";
        sh[3].cite = "Bluprint; Inquirer";
        sh[5].cite = "Bluprint; Traveler on Foot (2011)";
        sh[6].cite = "Wikipedia: La Liga Filipina";
        sh[7].cite = "City of Malolos historical marker 'Secretaria de Fomento' (2014)";

        // the kalesa comes in from the right (away from the camera) and stops past the door; Rizal steps down and walks over
        var kalesaStop = new Vector3(5.6f, 0, 5.4f);
        d.actors = new[]
        {
            new HeritageReelDefinition.Actor { label = "RIZAL", modelResource = Rizal, shots = "5-6", pos = new Vector3(4.4f, 0, 4.4f), yaw = -120,
                actions = new[] { Act(HeritageReelDefinition.ActorAction.Kind.Walk, 5, 1.2f, 1.6f, new Vector3(.7f, 0, 1.9f)),
                                  Act(HeritageReelDefinition.ActorAction.Kind.Turn, 5, 2.75f, .25f, new Vector3(-.5f, 0, 1.0f)),
                                  Act(HeritageReelDefinition.ActorAction.Kind.Talk, 6, .2f, 3.6f) } },
            new HeritageReelDefinition.Actor { label = "DON JOSE BAUTISTA", modelResource = Barong, shots = "5-6", pos = new Vector3(-.5f, 0, 1.0f), yaw = 40,
                actions = new[] { Act(HeritageReelDefinition.ActorAction.Kind.Bow, 5, 2.3f, .7f),
                                  Act(HeritageReelDefinition.ActorAction.Kind.Point, 6, 1.6f, 1.6f, new Vector3(0, 2.0f, -.5f), true) } },
            new HeritageReelDefinition.Actor { label = "BULAKENO", modelResource = Farmer, shots = "5-6", pos = new Vector3(-1.4f, 0, 1.7f), yaw = 70,
                actions = new[] { Act(HeritageReelDefinition.ActorAction.Kind.Turn, 6, .5f, .8f, new Vector3(.7f, 0, 1.9f)) } },
            new HeritageReelDefinition.Actor { label = "CLERK", modelResource = Barong, shots = "8", pos = new Vector3(s * 4.5f, 0, 3.2f), yaw = -s * 90,
                actions = new[] { Act(HeritageReelDefinition.ActorAction.Kind.Walk, 8, 0f, 2.4f, new Vector3(s * .3f, 0, .7f)) } },
            new HeritageReelDefinition.Actor { label = "CLERK 2", modelResource = Barong, shots = "8", pos = new Vector3(-s * .4f, 0, .8f), yaw = -s * 120,
                actions = new[] { Act(HeritageReelDefinition.ActorAction.Kind.Walk, 8, .2f, 2.2f, new Vector3(-s * 3.6f, 0, 3.8f)) } },
        };
        var A = new System.Collections.Generic.List<HeritageReelDefinition.Ambient>
        {
            new HeritageReelDefinition.Ambient { kind = HeritageReelDefinition.Ambient.Kind.Banderitas, pos = new Vector3(-12, 6.2f, 5), to = new Vector3(12, 6.6f, 6), count = 26, shots = "1-2,9" },
            new HeritageReelDefinition.Ambient { kind = HeritageReelDefinition.Ambient.Kind.Banderitas, pos = new Vector3(-12, 5.4f, 8), to = new Vector3(12, 5.8f, 7.5f), count = 26, shots = "1-2,9" },
            new HeritageReelDefinition.Ambient { kind = HeritageReelDefinition.Ambient.Kind.Birds, pos = new Vector3(0, 0, 3), size = 14, count = 6, shots = "1-3,9" },
            new HeritageReelDefinition.Ambient { kind = HeritageReelDefinition.Ambient.Kind.Crowd, pos = new Vector3(0, 0, 8.5f), size = 9, count = 5, resource = Street + "," + Farmer, shots = "1,9" },
            new HeritageReelDefinition.Ambient { kind = HeritageReelDefinition.Ambient.Kind.Crowd, pos = new Vector3(0, 0, 9f), size = 9, count = 6, resource = Farmer + "," + BaroSaya + "," + Barong + "," + BaroSaya, shots = "3,8" },
            new HeritageReelDefinition.Ambient { kind = HeritageReelDefinition.Ambient.Kind.Candle, pos = new Vector3(-2.6f, 2.0f, .45f), size = 4, shots = "5-6" },
            new HeritageReelDefinition.Ambient { kind = HeritageReelDefinition.Ambient.Kind.Candle, pos = new Vector3(2.6f, 2.0f, .45f), size = 4, shots = "5-6" },
            new HeritageReelDefinition.Ambient { kind = HeritageReelDefinition.Ambient.Kind.Candle, pos = new Vector3(.2f, 1.1f, 1.4f), size = 3, shots = "6" },
        };
        if (!string.IsNullOrEmpty(kalesa))
            A.Add(new HeritageReelDefinition.Ambient { kind = HeritageReelDefinition.Ambient.Kind.PassingProp, resource = kalesa, pos = new Vector3(18, 0, 5.4f), to = kalesaStop, size = 4.2f, travelTime = 1.3f, shots = "5" });
        d.ambient = A.ToArray();
        d.filmGrain = true;
    }

    static void Measure(GameObject prefab, out float yaw, out float gateSide)
    {
        var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        try
        {
            var lod0 = inst.transform.Find("Visual/LOD0");
            var mesh = lod0.GetComponent<MeshFilter>().sharedMesh;
            float doorZ = 0f, minX = 0f, maxX = 0f; int n = 0;
            foreach (var v in mesh.vertices)
            {
                var w = lod0.TransformPoint(v);
                minX = Mathf.Min(minX, w.x); maxX = Mathf.Max(maxX, w.x);
                // door, lintel and gold pilasters stand proud of the ground wall at |x| < 2
                if (Mathf.Abs(w.x) < 2f && w.y > .5f && w.y < 3f && Mathf.Abs(w.z) < .4f) { doorZ += w.z; n++; }
            }
            // the reel camera looks at the facade from +Z, so the front must face +Z
            yaw = n > 0 && doorZ / n < 0f ? 180f : 0f;
            // the gate wall reaches about 15.6 m out, the baluster wall only 13.6 m
            float side = -minX > maxX ? -1f : 1f;
            gateSide = yaw == 180f ? -side : side;
        }
        finally { Object.DestroyImmediate(inst); }
    }

    static HeritageReelDefinition.Shot S(string preset, float dur, Vector3 from, Vector3 to, Vector3 look0, Vector3 look1,
        float fov, bool historic, Color tint, string date, string caption, float fovTo = 0f, float orbit = 0f)
    {
        return new HeritageReelDefinition.Shot
        {
            preset = preset, duration = dur, camFrom = from, camTo = to, lookFrom = look0, lookTo = look1, fov = fov,
            fovTo = fovTo, orbitDegrees = orbit, historic = historic, tint = tint, dateCard = date, caption = caption
        };
    }

    static void Fill(HeritageReelDefinition d, float yaw, float s)
    {
        d.reelId = "bautista_house";
        d.title = "Rizal Was Here";
        d.era = "Bautista House, Kamestisuhan - 1877 to today";
        d.stageResource = HouseRes;
        d.fitSize = 0f;
        d.stageYaw = yaw;
        d.groundColor = new Color(.7f, .7f, .68f);
        d.backdrop = new Color(.6f, .8f, .95f);
        d.bigGround = false;
        d.actorsAlwaysVisible = false;
        d.unlockRule = HeritageReelDefinition.UnlockRule.Open;
        d.cinematic = true;
        d.props = new[] { new HeritageReelDefinition.Prop { resource = TreeRes, pos = new Vector3(s * 9.3f, 0, 1.3f), fitSize = 7.5f } };

        var none = new Color(0, 0, 0, 0);
        var sepia = new Color(.62f, .42f, .16f, .25f);
        float cy = -s * 2.65f, ce = -s * 7.95f;     // caryatids away from the tree
        d.shots = new[]
        {
            S("WideEstablish", 3f, new Vector3(-s * 6, 1.7f, 16), new Vector3(-s * 4, 1.7f, 14), new Vector3(0, 4, 0), new Vector3(0, 4, 0),
              50, false, none, "TODAY - MALOLOS", "You've probably walked past this house."),
            S("DetailCloseUp", 3f, new Vector3(cy, 2.0f, 6), new Vector3(cy, 3.2f, 5), new Vector3(cy, 4.2f, .9f), new Vector3(cy, 5.9f, .9f),
              40, false, none, "", "Look up. Those women are holding up the roof.", 34),
            S("DollyIn", 3f, new Vector3(0, 2, 18), new Vector3(0, 3, 11), new Vector3(0, 5, 0), new Vector3(0, 5, 0),
              48, true, sepia, "1877", "They're called caryatids. Very rare on a Filipino colonial house."),
            S("DetailCloseUp", 3f, new Vector3(-s * 4.2f, 1.3f, 4.5f), new Vector3(-s * 3.6f, 1.6f, 3.8f), new Vector3(-s * 3.6f, 2.6f, .2f), new Vector3(-s * 3.6f, 2.6f, .2f),
              40, true, sepia, "", "Plot twist: the stone walls don't hold the house up. Hardwood posts do."),
            S("DollyIn", 3f, new Vector3(2, 1.7f, 12), new Vector3(.8f, 1.7f, 6), new Vector3(0, 1.6f, 0), new Vector3(0, 1.6f, 0),
              46, true, new Color(.1f, .18f, .45f, .45f), "JUNE 1892", "One night in June 1892, a guest arrived."),
            S("HeroOrbit", 4f, new Vector3(3, 1.8f, 5.5f), new Vector3(3, 1.8f, 5.5f), new Vector3(0, 1.4f, 1.4f), new Vector3(0, 1.4f, 1.4f),
              44, true, new Color(1f, .6f, .2f, .3f), "", "Jose Rizal. He came to talk about his new group, La Liga Filipina.", 0, 25),
            S("DetailCloseUp", 2.5f, new Vector3(ce + s * .6f, 6.0f, 3.0f), new Vector3(ce + s * .3f, 6.1f, 2.2f), new Vector3(ce, 6.25f, .9f), new Vector3(ce, 6.25f, .9f),
              36, true, new Color(.6f, .05f, .05f, .5f), "JULY 1892", "Days later, Rizal was arrested and exiled to Dapitan."),
            S("WideEstablish", 2.5f, new Vector3(s * 4, 2, 15), new Vector3(s * 2, 2, 13), new Vector3(0, 3, 0), new Vector3(0, 3, 0),
              50, true, new Color(.62f, .42f, .16f, .2f), "1898 - 1899", "Then the Republic ran a whole department from here: the Secretaria de Fomento."),
            S("Pullback", 3f, new Vector3(s * 10.8f, 1.6f, 3.2f), new Vector3(-s * 2, 4, 20), new Vector3(s * 10.8f, 1.6f, .75f), new Vector3(0, 4, 0),
              40, false, none, "TODAY", "It's still here. Kamestisuhan, Malolos. Read the marker.", 50),
        };
        d.actors = new[]
        {
            new HeritageReelDefinition.Actor { label = "RIZAL", pos = new Vector3(.6f, 0, 2.2f), yaw = 180, coat = new Color(.15f, .15f, .18f), accent = new Color(.85f, .85f, .85f) },
            new HeritageReelDefinition.Actor { label = "DON JOSE BAUTISTA", pos = new Vector3(-.5f, 0, 1.0f), yaw = 20, coat = new Color(.86f, .83f, .75f) },
            new HeritageReelDefinition.Actor { label = "BULAKENO", pos = new Vector3(-1.4f, 0, 1.7f), yaw = 40, coat = new Color(.32f, .26f, .2f) },
        };
        d.endTitle = "RIZAL WAS HERE";
        d.endCaption = "Don Jose Bautista House, Kamestisuhan, Malolos. Still standing, with the city's marker in front.";
        d.sourceLine = "Sources: City of Malolos marker 'Secretaria de Fomento' (2014); Bluprint (Bautista & Santos houses); Inquirer Lifestyle.";
        d.sourceUrls = new[]
        {
            "https://bluprint-onemega.com/bautista-santos-ancestral-houses-malolos/",
            "https://traveleronfoot.wordpress.com/2011/10/19/jose-bautista-house-of-malolos/",
            "https://lifestyle.inquirer.net/?p=230187",
            "https://en.wikipedia.org/wiki/Malolos_Historic_Town_Center",
        };
        d.sourceNotes = "STORY (2 Nov 2026): docs/REELS_STORYBOARDS.md + REELS_LANDMARK_RESEARCH.md. Primary source: City of Malolos " +
            "marker 'Secretaria de Fomento' (unveiled 14 Sep 2014): Fomento here under Felipe Buencamino Sr. (1898) and Gracio Gonzaga " +
            "(1899); Antonio S. Bautista, Aguinaldo's aide-de-camp, born here. Caryatids added 1877 (several sources). Rizal's June 1892 " +
            "La Liga meeting here (painting in the caida; Bluprint, Traveler on Foot). Rizal arrested 6-7 July 1892. Kept out on purpose " +
            "(CHECK only): 'only house in PH with caryatids', exact day 27 June, 'talked to the 21 women here'. Shot 4 needs the cutaway " +
            "model (posts visible) - for now it shows the ground floor. Stand-in figures are shown in every historic shot.";
        d.historicalReviewRequired = true;
        d.reconstructionNotice = "STAND-IN FIGURES - HISTORICAL RECONSTRUCTION";
    }
}
#endif
