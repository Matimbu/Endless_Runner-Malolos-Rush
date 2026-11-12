using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>Remaining Heritage Reels (first pass, unpolished). Each one reuses the same player; only data differs. Never overwrites existing assets unless asked.</summary>
public static partial class HeritageReelAssetBuilder
{
    static T Load<T>(string path) where T : UnityEngine.Object => AssetDatabase.LoadAssetAtPath<T>(path);

    static string SetIdFor(string nameContains)
    {
        foreach (var g in AssetDatabase.FindAssets("t:RelicSetDefinition"))
        {
            var set = Load<RelicSetDefinition>(AssetDatabase.GUIDToAssetPath(g));
            if (set != null && set.landmarkName != null && set.landmarkName.ToLowerInvariant().Contains(nameContains.ToLowerInvariant())) return set.setId;
        }
        return null;
    }

    static HeritageReelDefinition NewReel(string id, string title, string era, string end, string endCap, string sourceLine, string[] urls, string notes)
    {
        var d = ScriptableObject.CreateInstance<HeritageReelDefinition>();
        d.reelId = id; d.title = title; d.era = era; d.endTitle = end; d.endCaption = endCap;
        d.sourceLine = sourceLine; d.sourceUrls = urls; d.sourceNotes = "REVIEW: " + notes; d.historicalReviewRequired = true;
        d.actorsAlwaysVisible = true; d.bigGround = false; d.groundColor = new Color(.66f, .6f, .5f); d.backdrop = new Color(.98f, .92f, .82f);
        return d;
    }

    static void Rule(HeritageReelDefinition d, HeritageReelDefinition.UnlockRule rule, string id, string hint)
    { d.unlockRule = rule; d.unlockId = id; d.unlockHint = hint; }

    static HeritageReelDefinition.Shot[] SkinShots(float t, string c1, string c2, string c3, string c4) => new[]
    {
        Sh("DollyIn", t, new Vector3(0, 1.3f, 7), new Vector3(0, 1.3f, 5), new Vector3(0, 1.1f, 0), new Vector3(0, 1.1f, 0), 40, "", c1),
        Sh("HeroOrbit", t + 1, new Vector3(0, 1.5f, 3.6f), new Vector3(0, 1.5f, 3.6f), new Vector3(0, 1.0f, 0), new Vector3(0, 1.0f, 0), 42, "", c2, 140),
        Sh("DetailCloseUp", t, new Vector3(.25f, 1.75f, 1.2f), new Vector3(0, 1.65f, .95f), new Vector3(0, 1.55f, 0), new Vector3(0, 1.45f, 0), 30, "", c3),
        Sh("Pullback", t, new Vector3(0, 1.0f, 2.4f), new Vector3(0, 1.4f, 4.6f), new Vector3(0, 1.2f, 0), new Vector3(0, 1.2f, 0), 44, "", c4),
    };

    static HeritageReelDefinition.Shot[] LandmarkShots(float S, string date, string c1, string c2, string c3, string c4) => new[]
    {
        Sh("WideEstablish", 4, new Vector3(S * .2f, S * .12f, S * 1.6f), new Vector3(S * .1f, S * .14f, S * 1.2f), new Vector3(0, S * .2f, 0), new Vector3(0, S * .2f, 0), 50, date, c1),
        Sh("DollyIn", 4, new Vector3(0, S * .1f, S * 1.0f), new Vector3(0, S * .06f, S * .65f), new Vector3(0, S * .2f, 0), new Vector3(0, S * .15f, 0), 48, "", c2),
        Sh("DetailCloseUp", 3, new Vector3(-S * .2f, S * .06f, S * .5f), new Vector3(S * .2f, S * .06f, S * .5f), new Vector3(0, S * .12f, 0), new Vector3(0, S * .12f, 0), 40, "", c3),
        Sh("Pullback", 3, new Vector3(0, S * .12f, S * .8f), new Vector3(0, S * .35f, S * 1.9f), new Vector3(0, S * .15f, 0), new Vector3(0, S * .15f, 0), 50, "", c4),
    };

    static HeritageReelDefinition.Shot[] SmallShots(string c1, string c2, string c3) => new[]
    {
        Sh("DetailCloseUp", 2, new Vector3(.45f, .35f, 1.0f), new Vector3(.35f, .3f, .8f), new Vector3(0, .1f, 0), new Vector3(0, .1f, 0), 30, "", c1),
        Sh("HeroOrbit", 3, new Vector3(0, .55f, 1.5f), new Vector3(0, .55f, 1.5f), new Vector3(0, .12f, 0), new Vector3(0, .12f, 0), 38, "", c2, 120),
        Sh("Pullback", 2, new Vector3(0, .7f, 2.0f), new Vector3(0, .8f, 2.6f), new Vector3(0, .1f, 0), new Vector3(0, .1f, 0), 40, "", c3),
    };

    static void SkinReel(string path, bool overwrite, string skinId, string reelId, string title, string era, float t, string c1, string c2, string c3, string c4,
        string endTitle, string endCap, string src, string[] urls, string notes)
    {
        if (!overwrite && File.Exists(path)) return;
        var skin = Load<SkinDefinition>("Assets/MalolosRush/Data/Skins/" + skinId + ".asset");
        var catalog = Load<SkinCatalog>("Assets/MalolosRush/Data/Skins/SkinCatalog.asset");
        if (skin == null || skin.visualPrefab == null) { Debug.LogWarning("Heritage Reels: skin " + skinId + " has no visual prefab; reel skipped."); return; }
        var d = NewReel(reelId, title, era, endTitle, endCap, src, urls, notes);
        d.stagePrefab = skin.visualPrefab; d.stripScripts = true;
        d.animatorController = skin.animatorController != null ? skin.animatorController : (catalog != null ? catalog.defaultAnimatorController : null);
        d.reconstructionNotice = "OUTFIT PREVIEW FROM THE GAME";
        d.shots = SkinShots(t, c1, c2, c3, c4);
        if (skin.ownedByDefault) Rule(d, HeritageReelDefinition.UnlockRule.Open, "", "");
        else Rule(d, HeritageReelDefinition.UnlockRule.SkinOwned, skinId, "Unlock the " + skin.displayName + " outfit");
        Save(d, path, overwrite);
    }

    static void LandmarkReel(string path, bool overwrite, string nameContains, string prefabPath, string reelId, string title, string era, float fit, string date,
        string c1, string c2, string c3, string c4, string endTitle, string endCap, string src, string[] urls, string notes)
    {
        if (!overwrite && File.Exists(path)) return;
        var prefab = Load<GameObject>(prefabPath); var setId = SetIdFor(nameContains);
        if (prefab == null || setId == null) { Debug.LogWarning("Heritage Reels: " + reelId + " missing prefab or Album set; skipped."); return; }
        var d = NewReel(reelId, title, era, endTitle, endCap, src, urls, notes);
        d.setId = setId; d.stagePrefab = prefab; d.fitSize = fit; d.bigGround = true; d.groundColor = new Color(.52f, .62f, .38f); d.backdrop = new Color(.55f, .78f, .95f);
        d.actorsAlwaysVisible = false; d.reconstructionNotice = "GAME MODEL OF THE LANDMARK";
        d.shots = LandmarkShots(fit, date, c1, c2, c3, c4);
        Rule(d, HeritageReelDefinition.UnlockRule.AlbumStory, "", "Complete this landmark's set and quiz to unlock");
        Save(d, path, overwrite);
    }

    public static void CreateMore(bool overwrite)
    {
        string F(string n) => Folder + "/" + n + ".asset";

        // --- outfits (skins in Data/Skins that have a visual prefab)
        SkinReel(F("Reel_PresidentialOutfit"), overwrite, "SK_Presidential_M", "presidential_outfit", "Emilio Aguinaldo 1899", "1899 inspired", 2,
            "EMILIO AGUINALDO 1899", "Formal wear preview", "Detail preview", "Emilio Aguinaldo: first President of the First Philippine Republic",
            "PRESIDENTIAL", "Emilio Aguinaldo was proclaimed President of the First Philippine Republic in 1899.",
            "Source: NHCP", new[] { "https://nhcp.gov.ph/the-first-philippine-republic/" },
            "Generic game outfit - not claimed as Aguinaldo's historical dress. Confirm what the Presidential outfit is meant to depict before adding costume captions.");
        SkinReel(F("Reel_Katipunero"), overwrite, "Skin_Katipunero", "katipunero", "Katipunero Outfit", "1892 onward", 2,
            "KATIPUNERO", "Outfit preview", "Headband detail preview", "The Katipunan was a secret society founded in Manila in 1892",
            "KATIPUNERO", "The Katipunan was founded in Manila in 1892. (Not connected to Barasoain.)",
            "Source: Wikipedia (NHCP pending)", new[] { "https://en.wikipedia.org/wiki/Katipunan" },
            "Founding date 7 July 1892 per secondary sources; some research suggests earlier organising. Founder lists differ, so none are named. Replace with an NHCP citation.");
        SkinReel(F("Reel_SingkabanOutfit"), overwrite, "Skin_Singkaban_F_Test", "singkaban_outfit", "Singkaban Outfit", "Bulacan festival", 2,
            "SINGKABAN OUTFIT", "Festival outfit preview", "Floral detail preview", "A festival look for Bulacan's Singkaban celebration",
            "SINGKABAN", "Singkaban is a Bulacan festival of arts and culture.",
            "Source: Provincial Government of Bulacan", new[] { "https://bulacan.gov.ph/bulacans-singkaban-festival-2023-bags-most-outstanding-festival" },
            "Test-skin entry in the game. Sources disagree on the word's meaning; no etymology is claimed.");

        // --- Singkaban power-up (arch + dancers from the parade kit)
        if (overwrite || !File.Exists(F("Reel_SingkabanPowerUp")))
        {
            string parade = "Assets/MalolosRush/Art/PowerUps/SingkabanParade_v02/Resources/SingkabanParade_v02/";
            var arch = Load<GameObject>(parade + "Parade_FlowerArch.prefab"); var dm = Load<GameObject>(parade + "Parade_DancerM.prefab"); var df = Load<GameObject>(parade + "Parade_DancerF.prefab");
            if (arch != null)
            {
                var d = NewReel("singkaban_powerup", "Singkaban Festival Power-up", "Bulacan festival", "SINGKABAN", "In the game, the festival parade clears traffic ahead. In real life, Singkaban celebrates Bulacan's arts and culture.",
                    "Source: Provincial Government of Bulacan", new[] { "https://bulacan.gov.ph/bulacans-singkaban-festival-2023-bags-most-outstanding-festival", "https://newsinfo.inquirer.net/?p=1163105" },
                    "Gameplay effect and heritage fact are shown separately on purpose. The reel shows a decorated arch from the game, not an authentic bamboo singkaban.");
                d.stripScripts = true; d.reconstructionNotice = "GAME POWER-UP VISUAL";
                d.props = new[]
                {
                    new HeritageReelDefinition.Prop { prefab = arch, pos = new Vector3(0, 0, 0), fitSize = 5f },
                    new HeritageReelDefinition.Prop { prefab = dm, pos = new Vector3(-1.4f, 0, 2.2f), yaw = 20, fitSize = 1.9f },
                    new HeritageReelDefinition.Prop { prefab = df, pos = new Vector3(1.4f, 0, 2.2f), yaw = -20, fitSize = 1.9f },
                };
                d.shots = new[]
                {
                    Sh("DollyIn", 2, new Vector3(0, 1.6f, 9), new Vector3(0, 1.6f, 7), new Vector3(0, 2, 0), new Vector3(0, 2, 0), 42, "", "SINGKABAN FESTIVAL"),
                    Sh("HeroOrbit", 3, new Vector3(0, 2f, 6.5f), new Vector3(0, 2f, 6.5f), new Vector3(0, 1.8f, 0), new Vector3(0, 1.8f, 0), 44, "", "Game power-up: the parade clears traffic ahead", 110),
                    Sh("Pullback", 2, new Vector3(0, 2.4f, 7), new Vector3(0, 3.2f, 11), new Vector3(0, 1.8f, 0), new Vector3(0, 1.8f, 0), 46, "", "Real Singkaban: a Bulacan festival of arts and culture"),
                };
                Rule(d, HeritageReelDefinition.UnlockRule.PowerUpCollected, "Ambulance", "Collect the Singkaban parade power-up in a run");
                Save(d, F("Reel_SingkabanPowerUp"), overwrite);
            }
        }

        // --- food
        var ensay = Load<GameObject>("Assets/MalolosRush/Art/PowerUps/MalolosThemes_v01/Ensaymada_Magnet_v01.fbx");
        if (ensay != null && (overwrite || !File.Exists(F("Reel_Ensaymada"))))
        {
            var d = NewReel("ensaymada", "Sticky Ensaymada", "Filipino pastry", "STICKY ENSAYMADA", "Ensaymada: a soft, sweet pastry. (Malolos connection to be confirmed.)",
                "Source: needed", new string[0], "No source found for an Ensaymada de Malolos claim - the reel makes no origin or place claim. Add a cited food fact (NCCA / Bulacan tourism).");
            d.stagePrefab = ensay; d.fitSize = .35f; d.stageTilt = 90f; d.spinDegPerSec = 30f; d.groundColor = new Color(.42f, .27f, .18f); d.backdrop = new Color(.99f, .93f, .82f);
            d.reconstructionNotice = "GAME MODEL OF ENSAYMADA";
            d.actors = new[] { new HeritageReelDefinition.Actor { label = "Plate", plate = true } };
            d.shots = SmallShots("STICKY ENSAYMADA", "A soft, sweet pastry", "A Filipino favorite");
            Rule(d, HeritageReelDefinition.UnlockRule.PowerUpCollected, "CoinMagnet", "Collect the Sticky Ensaymada power-up in a run");
            Save(d, F("Reel_Ensaymada"), overwrite);
        }

        // --- Karatig
        var kar = Load<GameObject>("Assets/MalolosRush/Art/Vehicles/GamePrefabs/05_Malolos_Karatig_Incoming_Game_v01.prefab");
        if (kar != null && (overwrite || !File.Exists(F("Reel_Karatig"))))
        {
            var d = NewReel("karatig", "Karatig Jeepney", "Malolos transport", "KARATIG", "Karatig jeepneys are small jeepneys used for travel within Malolos. The name comes from a word meaning nearby places.",
                "Source: Wikivoyage / travel guides", new[] { "https://guides.travel.sygic.com/production/en/Malolos", "https://kwx.liehendr.com/content/wikivoyage_en_all_maxi_2025-02/A/Malolos" },
                "Travel-guide sources only; routes and sizes can change. Not shown as an 1899 vehicle. Opens for everyone: the game has no 'seen a Karatig' data.");
            d.stagePrefab = kar; d.fitSize = 4.5f; d.stripScripts = true; d.groundColor = new Color(.45f, .45f, .47f); d.backdrop = new Color(.6f, .8f, .95f);
            d.reconstructionNotice = "GAME MODEL - TODAY'S MALOLOS";
            d.shots = new[]
            {
                Sh("DetailCloseUp", 3, new Vector3(1.4f, .8f, 3.4f), new Vector3(.8f, .7f, 2.8f), new Vector3(0, .8f, 0), new Vector3(0, .8f, 0), 34, "", "KARATIG"),
                Sh("SideTracking", 3, new Vector3(6, 1.3f, -3), new Vector3(6, 1.3f, 3), new Vector3(0, 1f, -2), new Vector3(0, 1f, 2), 40, "", "Small jeepneys for travel within Malolos"),
                Sh("Pullback", 3, new Vector3(7, 2.5f, 8), new Vector3(11, 3.5f, 13), new Vector3(0, 1f, 0), new Vector3(0, 1f, 0), 46, "", "\"Karatig\" means nearby places"),
            };
            Rule(d, HeritageReelDefinition.UnlockRule.Open, "", "");
            Save(d, F("Reel_Karatig"), overwrite);
        }

        // --- Kalesa (the Kalesa ride visual from the power-up kit)
        var kal = Load<GameObject>("Assets/MalolosRush/Art/PowerUps/KalesaCore_v01/Resources/KalesaCore/Kalesa_Visual_v01.prefab");
        if (kal != null && (overwrite || !File.Exists(F("Reel_Kalesa"))))
        {
            var d = NewReel("kalesa", "Kalesa", "Spanish era to today", "KALESA", "The kalesa is a horse-drawn carriage brought to the Philippines by the Spanish. It was a main form of land transport until the early 20th century.",
                "Source: Wikipedia - Kalesa", new[] { "https://en.wikipedia.org/wiki/Kalesa", "https://renacimientomanila.org/2020/07/26/trivia-no-13-mass-transit-in-the-philippines-during-the-spanish-era/" },
                "Secondary sources; decline dates differ (mid-20th century vs 1980s) so none is shown. Game model shows the carriage only - horse animation not done. Not tied to any 1899 scene.");
            d.stagePrefab = kal; d.fitSize = 4.2f; d.stripScripts = true; d.groundColor = new Color(.62f, .55f, .45f); d.backdrop = new Color(.98f, .92f, .82f);
            d.reconstructionNotice = "GAME MODEL OF THE KALESA POWER-UP";
            d.shots = new[]
            {
                Sh("DetailCloseUp", 2, new Vector3(1.2f, .9f, 2.6f), new Vector3(.8f, .8f, 2.1f), new Vector3(0, 1f, 0), new Vector3(0, 1f, 0), 34, "", "KALESA"),
                Sh("HeroOrbit", 4, new Vector3(0, 1.6f, 5.2f), new Vector3(0, 1.6f, 5.2f), new Vector3(0, 1.0f, 0), new Vector3(0, 1.0f, 0), 42, "", "A horse-drawn carriage from the Spanish era", 150),
                Sh("Pullback", 3, new Vector3(4.5f, 2.0f, 5), new Vector3(7, 2.6f, 8), new Vector3(0, 1.0f, 0), new Vector3(0, 1.0f, 0), 46, "", "A main way to travel until the early 1900s"),
            };
            Rule(d, HeritageReelDefinition.UnlockRule.PowerUpCollected, "Motorcycle", "Collect the Kalesa power-up in a run");
            Save(d, F("Reel_Kalesa"), overwrite);
        }

        // --- history topics told on the Barasoain stage (stand-in figures, unlocked by the Barasoain story)
        var church = Load<GameObject>(ChurchPrefab); var barSet = SetIdFor("barasoain");
        if (church != null && barSet != null)
        {
            if (overwrite || !File.Exists(F("Reel_PedroPaterno")))
            {
                var d = NewReel("pedro_paterno", "Pedro Paterno", "1898-1899", "PEDRO PATERNO", "Pedro Paterno was president of the Malolos Congress and later prime minister of the First Philippine Republic.",
                    "Sources: NHCP marker; Wikipedia", new[] { "https://philhistoricsites.nhcp.gov.ph/registry_database/church-of-barasoain/", "https://en.wikipedia.org/wiki/Pedro_Paterno" },
                    "Start of his prime ministership differs between sources (May vs June 1899), so no date is shown. No likeness: stand-in figure only.");
                d.setId = barSet; d.stagePrefab = church; d.actorsAlwaysVisible = false; d.bigGround = true; d.groundColor = new Color(.52f, .62f, .38f); d.backdrop = new Color(.55f, .78f, .95f);
                d.reconstructionNotice = "STAND-IN FIGURES - HISTORICAL RECONSTRUCTION";
                d.actors = new[]
                {
                    new HeritageReelDefinition.Actor { label = "Paterno_StandIn", pos = new Vector3(14, 0, 14), yaw = 180, scale = 1.05f, coat = new Color(.2f, .22f, .3f), accent = new Color(.75f, .6f, .25f) },
                    new HeritageReelDefinition.Actor { label = "Delegate_A", pos = new Vector3(10.5f, 0, 15), yaw = 160, coat = new Color(.78f, .74f, .66f), accent = new Color(.15f, .13f, .12f) },
                    new HeritageReelDefinition.Actor { label = "Delegate_B", pos = new Vector3(17.5f, 0, 15), yaw = 200, coat = new Color(.3f, .26f, .2f), accent = new Color(.15f, .13f, .12f) },
                    new HeritageReelDefinition.Actor { label = "Desk", pos = new Vector3(14, 0, 11.5f), yaw = 0, desk = true },
                };
                d.shots = new[]
                {
                    Sh("DollyIn", 3, new Vector3(14, 2f, 34), new Vector3(14, 2f, 26), new Vector3(14, 2f, 10), new Vector3(14, 2f, 10), 44, "", "PEDRO PATERNO"),
                    Sh("HeroOrbit", 3, new Vector3(14, 2.2f, 21), new Vector3(14, 2.2f, 21), new Vector3(14, 1.2f, 14), new Vector3(14, 1.2f, 14), 40, "SEPTEMBER 15, 1898", "President of the Malolos Congress", 120),
                    Sh("DetailCloseUp", 2, new Vector3(16, 2.2f, 19), new Vector3(15, 1.9f, 17.5f), new Vector3(14, 1.2f, 12.5f), new Vector3(14, 1.1f, 12), 32, "", "Congress documents"),
                    Sh("Pullback", 2, new Vector3(14, 3, 24), new Vector3(14, 12, 60), new Vector3(14, 1.5f, 12), new Vector3(8, 3, 0), 48, "", "Later prime minister of the Republic"),
                };
                Rule(d, HeritageReelDefinition.UnlockRule.AlbumStory, "", "Complete the Barasoain set and quiz to unlock");
                Save(d, F("Reel_PedroPaterno"), overwrite);
            }
            if (overwrite || !File.Exists(F("Reel_CongressDelegates")))
            {
                var d = NewReel("malolos_congress_delegates", "Delegates of the Malolos Congress", "1898-1899", "MALOLOS CONGRESS", "The Malolos Congress met at Barasoain Church from mid-September 1898 to draft a constitution.",
                    "Sources: NHCP marker; Wikipedia", new[] { "https://philhistoricsites.nhcp.gov.ph/registry_database/church-of-barasoain/", "https://en.wikipedia.org/wiki/Malolos_Congress" },
                    "Delegate counts differ between sources (50 vs 193), so no number is stated. Stand-in figures only.");
                d.setId = barSet; d.stagePrefab = church; d.actorsAlwaysVisible = false; d.bigGround = true; d.groundColor = new Color(.52f, .62f, .38f); d.backdrop = new Color(.55f, .78f, .95f);
                var acts = new System.Collections.Generic.List<HeritageReelDefinition.Actor>();
                for (int i = 0; i < 10; i++)
                    acts.Add(new HeritageReelDefinition.Actor { label = "Delegate_" + i, pos = new Vector3(-12 + i * 2.6f, 0, 11 + (i % 2) * 1.5f), yaw = 0, walk = new Vector3(.9f, 0, 0),
                        coat = i % 3 == 0 ? new Color(.2f, .22f, .28f) : i % 3 == 1 ? new Color(.78f, .74f, .66f) : new Color(.3f, .26f, .2f), accent = new Color(.15f, .13f, .12f) });
                d.actors = acts.ToArray();
                d.shots = new[]
                {
                    Sh("WideEstablish", 3, new Vector3(14, 6, 70), new Vector3(14, 7, 54), new Vector3(14, 5, 0), new Vector3(14, 5, 0), 50, "", "BARASOAIN CHURCH, MALOLOS"),
                    Sh("SideTracking", 4, new Vector3(-16, 1.8f, 26), new Vector3(14, 1.8f, 26), new Vector3(-10, 1.6f, 12), new Vector3(12, 1.6f, 12), 46, "SEPTEMBER 15, 1898", "Delegates gathered to open the Congress"),
                    Sh("DetailCloseUp", 3, new Vector3(10, 1.8f, 20), new Vector3(2, 1.8f, 20), new Vector3(2, 1.5f, 11), new Vector3(-6, 1.5f, 11), 34, "", "They met to draft a constitution"),
                    Sh("Pullback", 2, new Vector3(0, 6, 40), new Vector3(0, 22, 100), new Vector3(0, 9, 4), new Vector3(0, -3, 0), 50, "", "The Malolos Congress"),
                };
                Rule(d, HeritageReelDefinition.UnlockRule.AlbumStory, "", "Complete the Barasoain set and quiz to unlock");
                Save(d, F("Reel_CongressDelegates"), overwrite);
            }
        }

        // --- other landmarks (Album-story unlock; game models, review flagged)
        LandmarkReel(F("Reel_CasaReal"), overwrite, "casa real", "Assets/MalolosRush/Art/Buildings/Landmarks/15_Casa_Real_Shrine/Prefabs/15_Casa_Real_Shrine.prefab",
            "casa_real", "Casa Real Shrine", "Revolution era", 40, "", "CASA REAL SHRINE", "A national shrine in Malolos", "Home of the revolutionary printing press", "Today: a shrine and museum of political history",
            "CASA REAL SHRINE", "A national shrine since 1965; during the revolution it housed the printing press that published Kalayaan and La Independencia.",
            "Sources: Executive Order 173 (1965); Wikipedia", new[] { "https://www.lawphil.net/executive/execord/eo1965/eo_173_1965.html", "https://en.wikipedia.org/wiki/Malolos_Historic_Town_Center" },
            "Sources disagree on the original building date (1580 vs 1812); no building date is shown. Printing-press claim is from a secondary source - verify with NHCP.");
        LandmarkReel(F("Reel_MalolosCathedral"), overwrite, "cathedral", "Assets/MalolosRush/Art/Buildings/Landmarks/14_Malolos_Cathedral/Prefabs/14_Malolos_Cathedral.prefab",
            "malolos_cathedral", "Malolos Cathedral", "Malolos town center", 40, "", "MALOLOS CATHEDRAL", "A landmark of the Malolos town center", "Look at the facade and tower", "A place of worship in the heart of Malolos",
            "MALOLOS CATHEDRAL", "A landmark in the Malolos historic town center.",
            "Source: Wikipedia (Malolos Historic Town Center)", new[] { "https://en.wikipedia.org/wiki/Malolos_Historic_Town_Center" },
            "No dated or architectural facts found yet - captions are descriptive only. Needs a cited history (NHCP / church records).");
        LandmarkReel(F("Reel_WomenOfMalolos"), overwrite, "women", "Assets/MalolosRush/Art/Buildings/Landmarks/16_Bahay_Paaralan_Kababaihan/Prefabs/16_Bahay_Paaralan_Kababaihan.prefab",
            "women_of_malolos", "Women of Malolos", "Late 1880s", 30, "", "WOMEN OF MALOLOS", "They asked to open a night school", "Learning Spanish", "Jose Rizal praised their courage",
            "WOMEN OF MALOLOS", "The women of Malolos sought permission to open a night school to learn Spanish. Rizal wrote to them from London in 1889.",
            "Source: game content (VERIFY); Filipinas Heritage Library", new[] { "https://www.filipinaslibrary.org.ph/biblio/17790" },
            "Petitioner count conflicts across markers, so it is never stated. Rizal letter year (1889) comes from the game's existing VERIFY text - confirm with NHCP.");

        // --- second Old Malolos house
        var stone = Load<GameObject>("Assets/MalolosRush/Art/RoadKit/OldMalolos/Old_BahayStone/Prefabs/Old_BahayStone.prefab");
        if (stone != null && (overwrite || !File.Exists(F("Reel_OldMalolosStoneHouse"))))
        {
            var d = NewReel("old_malolos_stone_house", "Old Malolos Stone House", "Bahay na bato style", "OLD MALOLOS", "A representative heritage house style from old Malolos - not a specific historic residence.",
                "Source: Wikipedia - Bahay na bato", new[] { "https://en.wikipedia.org/wiki/Bahay_na_bato" }, "Generic game house; verify what the model shows before expanding captions.");
            d.stagePrefab = stone; d.fitSize = 14f; d.groundColor = new Color(.74f, .66f, .52f); d.backdrop = new Color(.6f, .8f, .95f);
            d.reconstructionNotice = "REPRESENTATIVE HOUSE STYLE - NOT A NAMED HISTORIC HOME";
            d.shots = new[]
            {
                Sh("WideEstablish", 3, new Vector3(-18, 2.4f, 32), new Vector3(-10, 2.4f, 26), new Vector3(0, 3, 0), new Vector3(0, 3, 0), 50, "OLD MALOLOS", "A stone heritage house style"),
                Sh("DollyIn", 3, new Vector3(0, 2.2f, 22), new Vector3(0, 2.2f, 13), new Vector3(0, 3.5f, 0), new Vector3(0, 3.5f, 0), 48, "", "Solid walls and a tiled roof"),
                Sh("DetailCloseUp", 2, new Vector3(6, 3.6f, 10), new Vector3(-6, 3.6f, 10), new Vector3(0, 4, 0), new Vector3(0, 4, 0), 36, "", "Windows and doorway"),
                Sh("Pullback", 2, new Vector3(0, 4, 15), new Vector3(10, 9, 34), new Vector3(0, 4, 0), new Vector3(0, 4, 0), 48, "", "A representative heritage house style"),
            };
            Rule(d, HeritageReelDefinition.UnlockRule.StopVisited, "Outer Road", "Reach the Outer Road (Old Malolos) on a run");
            Save(d, F("Reel_OldMalolosStoneHouse"), overwrite);
        }
    }
}

