#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using Amb = HeritageReelDefinition.Ambient;
using Cut = HeritageReelDefinition.Shot.Cut;
using Prop = HeritageReelDefinition.Prop;

/// <summary>
/// Ensaymada de Malolos v3 "The Malolos Twist" (docs/REELS_ENSAYMADA_STORYBOARD.md, engine v3 cooking pieces).
/// A TikTok-style cooking reel: flat-lay, knead, roll, coil, pugon bake, slow-motion toppings, shelf reveal, with trivia
/// chips that carry their own sources. Set: reel-only kitchen kit (ReelModels/ensaymada/Kitchen, Blender source in
/// Town_Assets/EnsaymadaKitchen_v01_claude_version), front +Z, counter top at y 0.91, work spot W, pugon mouth near P.
/// The bakery name on the sign is fictional. Overwrites title, shots, props and ambient; unlock rule and set ID kept.
/// Old v1 asset backed up in _Backups/2026-11-03_Ensaymada_reel_v1/.
/// </summary>
public static class HeritageReelEnsaymadaV2
{
    const string ReelPath = "Assets/MalolosRush/UI/Resources/HeritageReels/Reel_Ensaymada.asset";
    const string K = "ReelModels/ensaymada/Kitchen/Reel_EK_";

    static readonly Vector3 W = new Vector3(0, .91f, .05f);        // work spot on the counter
    static readonly Vector3 P = new Vector3(2.6f, 0, -.3f);         // pugon base
    static readonly Vector3 S0 = new Vector3(-3.4f, 0, 1.2f);     // bakeshop stall (front +Z after yaw 180)
    static readonly Vector3 B = new Vector3(2.6f, .97f, .86f);      // bun on the peel at the pugon mouth

    static readonly Color Raw = new Color(.97f, .9f, .74f), Golden = new Color(.86f, .55f, .22f);
    const string FEATR = "Recipe: FEATR, Eurobake-style ensaymada (TikTok, 2025)";
    const string Wiki = "WikiMalolos: Ensaymada de Malolos";

    [MenuItem("Tools/Malolos Rush/Heritage Reels/Apply Ensaymada v3 Story (overwrites shots)")]
    static void Apply()
    {
        var d = AssetDatabase.LoadAssetAtPath<HeritageReelDefinition>(ReelPath);
        if (d == null) { Debug.LogError("Ensaymada reel asset missing: " + ReelPath); return; }
        Undo.RecordObject(d, "Ensaymada v3 story");
        Fill(d);
        EditorUtility.SetDirty(d);
        AssetDatabase.SaveAssets();
        Debug.Log($"Ensaymada reel: v3 story applied ({d.TotalDuration:0.0} s, {d.shots.Length} shots, {d.ambient.Length} cooking pieces).");
    }

    static HeritageReelDefinition.Shot S(float dur, Vector3 from, Vector3 to, Vector3 look0, Vector3 look1, float fov, string caption, string cite, Cut cut)
        => new HeritageReelDefinition.Shot { preset = "DetailCloseUp", duration = dur, camFrom = from, camTo = to, lookFrom = look0, lookTo = look1,
            fov = fov, caption = caption, cite = cite, transition = cut, sway = .004f, ease = HeritageReelDefinition.Shot.EaseKind.Smooth };

    static Amb Pop(string piece, Vector3 pos, float delay, float yaw = 0, string shots = "2-4")
        => new Amb { kind = Amb.Kind.PopIn, resource = K + piece, pos = pos, delay = delay, yaw = yaw, size = 0, shots = shots };

    static void Fill(HeritageReelDefinition d)
    {
        d.title = "Sticky Ensaymada";
        d.unlockHint = "Collect the Sticky Ensaymada power-up in a run";
        d.era = "Malolos, today";
        d.cinematic = true;
        d.filmGrain = false;
        d.actorsAlwaysVisible = false;
        d.actors = new HeritageReelDefinition.Actor[0];
        d.stagePrefab = null; d.stageResource = ""; d.stageShots = ""; d.fitSize = 0; d.stageOffset = Vector3.zero;
        d.stageYaw = 0; d.stageTilt = 0; d.spinDegPerSec = 0;
        d.bigGround = false;
        d.groundColor = new Color(.74f, .6f, .46f);
        d.backdrop = new Color(.96f, .89f, .76f);
        d.nearClip = .02f;
        d.reconstructionNotice = "RECIPE RECONSTRUCTION - FICTIONAL BAKERY NAME";

        d.props = new[]
        {
            new Prop { resource = K + "KitchenSet", pos = Vector3.zero },
            new Prop { resource = K + "Pugon", pos = P },
            new Prop { resource = K + "BakeTray", pos = new Vector3(B.x, B.y - .015f, B.z), shots = "6" },
            new Prop { resource = K + "Plate", pos = W, shots = "7-8" },
            new Prop { resource = K + "BakeshopStall", pos = S0, yaw = 180, shots = "1" },
        };

        var amb = new System.Collections.Generic.List<Amb>
        {
            // 1 flat-lay: the ingredients pop in one by one around the work spot
            Pop("Flour", W + new Vector3(-.3f, 0, -.12f), .15f),
            Pop("Milk", W + new Vector3(-.45f, 0, .18f), .5f),
            Pop("Eggs", W + new Vector3(-.13f, 0, .3f), .85f),
            Pop("Sugar", W + new Vector3(.17f, 0, .3f), 1.2f),
            Pop("Butter", W + new Vector3(.38f, 0, .12f), 1.55f, 20),
            Pop("Cheese", W + new Vector3(.36f, 0, -.2f), 1.9f, -15),
            Pop("SaltedEggs", W + new Vector3(.04f, 0, -.34f), 2.25f),
            // 2 knead, 3 roll out + butter, 4 coil
            new Amb { kind = Amb.Kind.Knead, pos = W, size = .16f, rise = .35f, travelTime = 3.0f, color = Raw, shots = "3" },
            new Amb { kind = Amb.Kind.RollOut, pos = W, size = .5f, travelTime = 1.8f, riseTime = .9f, delay = .2f, color = Raw, color2 = new Color(.99f, .86f, .48f), shots = "4" },
            new Amb { kind = Amb.Kind.Coil, pos = W, size = .15f, count = 3, travelTime = 3.2f, riseTime = 1f, rise = 0, color = Raw, color2 = Raw, delay = .2f, shots = "5" },
            // 5 pugon: rises and browns (time-lapse), fire glow in the mouth behind it
            new Amb { kind = Amb.Kind.Coil, pos = B, size = .15f, count = 3, travelTime = 0, rise = .3f, riseTime = 3.0f, delay = .4f, color = Raw, color2 = Golden, shots = "6" },
            new Amb { kind = Amb.Kind.Fire, pos = new Vector3(B.x, .99f, .64f), size = .22f, count = 7, shots = "6" },
            // 6-7 baked bun on the plate; slow-motion cheese snow, sugar shower, salted egg slices
            new Amb { kind = Amb.Kind.Coil, pos = W + new Vector3(0, .016f, 0), size = .15f, count = 3, travelTime = 0, rise = .3f, riseTime = .01f, delay = -20f, color = Golden, color2 = Golden, shots = "7-8" },
            new Amb { kind = Amb.Kind.Sprinkle, pos = W + new Vector3(0, .062f, 0), size = .14f, rise = .03f, count = 90, to = new Vector3(.03f, .006f, .006f), color = new Color(.99f, .86f, .42f), delay = .3f, travelTime = 2.3f, shots = "7-8" },
            new Amb { kind = Amb.Kind.Sprinkle, pos = W + new Vector3(0, .066f, 0), size = .14f, rise = .03f, count = 110, to = new Vector3(.007f, .007f, .007f), color = Color.white, delay = 2.1f, travelTime = 1.5f, shots = "7-8" },
            new Amb { kind = Amb.Kind.Drop, pos = W + new Vector3(0, .07f, 0), size = .13f, rise = .03f, count = 7, to = new Vector3(.028f, 0, 0), delay = 3.0f, travelTime = 1.5f, shots = "7-8" },
        };
        // 7 shelf reveal: cup ensaymadas pop onto the display trays
        for (int row = 0; row < 2; row++)
            for (int i = 0; i < 5; i++)
                amb.Add(Pop("EnsaymadaCup", new Vector3(-.8f + i * .4f, row == 0 ? 1.1f : 1.5f, -1.8f), .6f + i * .12f + row * .3f, i * 17f, "8"));
        d.ambient = amb.ToArray();

        var up = Vector3.up;
        // 0 the in-game bakeshop stall (reel copy): wide, then a cinematic push onto the ensaymada tray, inipit beside it
        var s0 = S(3.5f, S0 + new Vector3(-.6f, 1.7f, 4.2f), S0 + new Vector3(.35f, 1.2f, 1.05f), S0 + new Vector3(0, 1.0f, 0), S0 + new Vector3(.5f, 1.0f, 0), 46,
            "Two Bulacan pasalubong favourites, side by side: ensaymada and inipit.", "Pinoy Adventurista (2014): Eurobake ensaymada and inipit, Malolos", Cut.Auto);
        s0.fovTo = 30; s0.ease = HeritageReelDefinition.Shot.EaseKind.EaseIn; s0.sway = .01f;
        s0.dateCard = "STICKY ENSAYMADA";
        // 1 overhead flat-lay that slowly spins
        var s1 = S(2.5f, W + new Vector3(0, 1.35f, .08f), W + new Vector3(0, 1.2f, .07f), W, W, 48,
            "Malolos has its own ensaymada: butter, cheese and a slice of salted duck egg on top.", Wiki, Cut.Whip);
        s1.rollFrom = 0; s1.rollTo = 25; s1.step = "STEP 1/6";
        // 2 macro push-in on the dough
        var s2 = S(3.5f, W + new Vector3(0, .32f, .5f), W + new Vector3(0, .17f, .28f), W + up * .06f, W + up * .07f, 40,
            "Knead a soft, rich dough: flour, milk, eggs, sugar and butter.", FEATR, Cut.Whip);
        s2.step = "STEP 2/6";
        s2.chip = "It began as Mallorca's ensaïmada. 'Saïm' means lard in Catalan.";
        s2.chipCite = "Wikipedia: Ensaïmada (Mallorca)";
        // 3 low side angle at counter level
        var s3 = S(4.0f, W + new Vector3(.75f, .1f, .4f), W + new Vector3(.58f, .08f, .5f), W + up * .03f, W + new Vector3(0, .03f, -.1f), 38,
            "Roll it thin, spread butter and cheese, then roll it up into a log.", FEATR, Cut.Hard);
        s3.step = "STEP 3/6";
        s3.chip = "Spain brought it here. Filipino bakers swapped the lard for butter.";
        s3.chipCite = "SBS Food (2023)";
        // 4 top-down: the camera turns with the spiral as it is drawn
        var s4 = S(4.0f, W + new Vector3(0, .55f, .02f), W + new Vector3(0, .42f, .015f), W, W, 44,
            "Coil the log into a big snail-shaped spiral.", FEATR, Cut.Dissolve);
        s4.rollFrom = 0; s4.rollTo = -110; s4.step = "STEP 4/6";
        // 5 at the pugon mouth: time-lapse rise and bake
        var s5 = S(4.0f, B + new Vector3(0, .17f, .62f), B + new Vector3(0, .12f, .38f), B + up * .03f, B + up * .04f, 40,
            "Bake until it puffs up and turns golden.", FEATR, Cut.Whip);
        s5.step = "STEP 5/6";
        s5.chip = "About 170 °C for 25-30 minutes.";
        s5.chipCite = FEATR;
        // 6 slow-motion macro tilt-down: the toppings fall
        var s6 = S(4.5f, W + new Vector3(0, .32f, .4f), W + new Vector3(0, .24f, .26f), W + up * .07f, W + up * .05f, 36,
            "The Malolos twist: grated cheese, sugar, and slices of salted duck egg on a sweet bun.", Wiki + "; Pinas Muna (2014)", Cut.Flash);
        s6.step = "STEP 6/6"; s6.dateCard = "SLOW-MO";
        s6.ease = HeritageReelDefinition.Shot.EaseKind.Linear;
        // 7 turntable around the plate, then pull back to the shelf and the bakery sign
        var s7 = S(4.0f, W + new Vector3(0, .22f, .42f), new Vector3(.3f, 1.55f, 2.3f), W + up * .05f, new Vector3(0, 1.45f, -1.7f), 44,
            "Malolos bakeries still bake and sell their own ensaymada today.", Wiki, Cut.Hard);
        s7.curved = true; s7.camMid = W + new Vector3(.55f, .3f, .55f);   // swing round the plate, then pull back to the shelf and sign
        s7.ease = HeritageReelDefinition.Shot.EaseKind.EaseOut;
        s7.chip = "BONUS: The Malolos Congress banquet menu of 29 Sept 1898 was printed in French and folded like the Philippine flag.";
        s7.chipCite = "Ambeth R. Ocampo, 'Menus as historical sources', Inquirer, 24 Jan 2024";
        s7.chipAt = .8f;
        d.shots = new[] { s0, s1, s2, s3, s4, s5, s6, s7 };

        d.endTitle = "STICKY ENSAYMADA";
        d.endCaption = "A Mallorcan bun, made Filipino with butter and cheese, and made Malolos with salted duck egg.";
        d.sourceLine = "Sources: WikiMalolos; Wikipedia (Ensaïmada); SBS Food; Pinas Muna; A. Ocampo (Inquirer 2024); FEATR recipe";
        d.sourceUrls = new[]
        {
            "https://wikimalolos.com/wikimalolos/index.php/Ensaymada_de_Malolos",
            "https://en.wikipedia.org/wiki/Ensa%C3%AFmada",
            "https://www.sbs.com.au/food/article/fall-in-love-with-this-sweet-soft-spiral-shaped-filipino-pastry/3p77alw6i",
            "https://www.pinasmuna.com/2014/05/eurobake-ensaymada-of-malolos-bulacan.html",
            "https://opinion.inquirer.net/170249/menus-as-historical-sources",
            "https://www.tiktok.com/@featrmedia/video/7553227442974919944",
            "https://www.pinoyadventurista.com/2014/05/ensaymada-and-inipit-from-eurobake-bulacan.html",
        };
        d.sourceNotes = "Cooking steps follow the FEATR Eurobake-style recipe (TikTok 2025, credited). DON's TikTok links (@euniceloisss 7541044989950807304, "
            + "@featrmedia 7553227442974919944, @bagongpagasabakery 7470487579024952592) are references only, never shipped. Cut for lack of proof: "
            + "'invented in Malolos before WWII' and 'original recipe lost' (single blogs); any claim that ensaymada was served at the 1898 Congress. "
            + "Bakery name 'Panaderia Kalayaan' is fictional; no real bakery logo.";
        d.historicalReviewRequired = true;
    }
}
#endif

