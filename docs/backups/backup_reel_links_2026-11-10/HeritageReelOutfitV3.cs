#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEngine;
using Amb = HeritageReelDefinition.Ambient;
using Cut = HeritageReelDefinition.Shot.Cut;
using Stamp = HeritageReelDefinition.Shot.Stamp;

/// <summary>
/// 8 Nov 2026 outfit reels v3 (docs/REELS_TOUCHUP_AND_OUTFIT_PLAN_2026-11-08.md, part C): Codex's 12 s "skin history" pack
/// rebuilt in our reel engine on real sets (Bautista, Barasoain, the Singkaban parade street), with sourced WEH lines and
/// Codex's original 12 s scores (ReelMusic/Outfits12s). Creates four new reels and points the Museum outfit cards at them;
/// the 5 Nov music-master showcases (Reel_GoldenCrown, Reel_PresidentialOutfit, Reel_SingkabanOutfit) are left as they are.
/// </summary>
public static class HeritageReelOutfitV3
{
    const string Dir = "Assets/MalolosRush/UI/Resources/HeritageReels/";
    const string Cast = "ReelModels/_cast/";
    const string Lawphil = "Proclamation No. 1374 (1975), lawphil.net";
    const string WBarong = "Wikipedia: Barong tagalog";
    const string Museo = "Museo ng Republika ng 1899 (Benjie Layug, 2015); ASEF culture360";
    const string Terno = "Inquirer, 'What you didn't know about the terno'; BusinessWorld (2023)";

    static HeritageReelDefinition.Shot S(Vector3 from, Vector3 to, Vector3 look0, Vector3 look1, float fov, string caption, string cite, Cut cut, float fovTo = 0)
        => new HeritageReelDefinition.Shot { preset = "DetailCloseUp", duration = 4f, camFrom = from, camTo = to, lookFrom = look0, lookTo = look1, fov = fov, fovTo = fovTo,
            caption = caption, cite = cite, transition = cut, sway = .01f, ease = HeritageReelDefinition.Shot.EaseKind.Smooth };

    static HeritageReelDefinition Get(string file, string id, string title)
    {
        var d = AssetDatabase.LoadAssetAtPath<HeritageReelDefinition>(Dir + file + ".asset");
        if (d == null) { d = ScriptableObject.CreateInstance<HeritageReelDefinition>(); AssetDatabase.CreateAsset(d, Dir + file + ".asset"); }
        d.reelId = id; d.setId = id; d.title = title; d.cinematic = true; d.filmGrain = false; d.actorsAlwaysVisible = true;
        d.props = new HeritageReelDefinition.Prop[0]; d.ambient = new Amb[0]; d.followUpReelIds = new string[0];
        d.musicTimeline = null; d.soundtrackDuration = 0; d.musicVolume = .4f; d.isOutfitShowcase = false; d.nearClip = 0;
        d.reconstructionNotice = "GAME OUTFIT SHOWCASE - SET IS A RECONSTRUCTION";
        d.historicalReviewRequired = true;
        return d;
    }

    static void Music(HeritageReelDefinition d, string score)
        => d.musicCues = new[] { new HeritageReelDefinition.MusicCue { shot = 1, at = 0, duration = 12f, resource = "ReelMusic/Outfits12s/" + score } };

    static HeritageReelDefinition.Actor Person(string label, string model, Vector3 pos, float yaw)
        => new HeritageReelDefinition.Actor { label = label, modelResource = Cast + model, pos = pos, yaw = yaw, shots = "" };

    static void CopyUnlock(HeritageReelDefinition d, string fromFile)
    {
        var src = AssetDatabase.LoadAssetAtPath<HeritageReelDefinition>(Dir + fromFile + ".asset");
        if (src == null) return;
        d.unlockRule = src.unlockRule; d.unlockId = src.unlockId; d.unlockHint = src.unlockHint;
    }

    [MenuItem("Tools/Malolos Rush/Heritage Reels/Apply Outfit Reels v3 (Barong, Presidential, Singkaban Festival Traje de Mestiza, Blue Royal)")]
    public static void Apply()
    {
        var up = Vector3.up;
        System.IO.Directory.CreateDirectory("_Backups/2026-11-08_OutfitReels_v3");

        // ---------------------------------------------------------------- Barong Tagalog at the Bautista House
        {
            var d = Get("Reel_Outfit_Barong_v3", "outfit_barong_v3", "The Barong Tagalog");
            d.era = "Filipino formalwear"; d.stageResource = "ReelModels/bautista_house/BautistaHouse/Prefabs/BautistaHouse"; d.fitSize = 0;
            d.backdrop = new Color(.6f, .78f, .95f); d.groundColor = new Color(.62f, .6f, .55f); d.bigGround = true;
            var B = new Vector3(3f, 0, 4.5f);
            d.actors = new[] { Person("BARONG", "Reel_SK_Barong_M_Player_Barong_M", B, 0) };
            var s1 = S(B + new Vector3(0, .3f, 2.2f), B + new Vector3(0, 1.2f, 2.0f), B + up * .4f, B + up * 1.5f, 40,
                "The barong tagalog: officially the men's national attire since 1975.", Lawphil, Cut.Auto, 32);
            s1.dateCard = "BARONG TAGALOG";
            var s2 = S(B + new Vector3(2.4f, 1.4f, 2.4f), B + new Vector3(2.4f, 1.4f, 2.4f), B + up * 1.2f, B + up * 1.2f, 38,
                "People say: the Spanish made barongs see-through so Filipinos couldn't hide weapons.", "Popular story; see " + WBarong, Cut.Whip);
            s2.orbitDegrees = -110; s2.stamp = Stamp.Myth;
            var s3 = S(B + new Vector3(0, 1.4f, 5f), B + new Vector3(0, 1.45f, 1.5f), B + up * 1.4f, B + up * 1.45f, 45,
                "The real story: no record of that Spanish rule exists. The sheer cloth suits our hot weather and shows off the embroidery.", WBarong + "; FilipiKnow (credited)", Cut.Glitch, 28);   // 9 Nov (DON): FACT now stamps the true statement, not 'no proof'
            s3.stamp = Stamp.Fact;
            s1.chip = "The finest barongs use piña: pineapple-leaf fibre woven in Aklan, UNESCO heritage since 2023.";
            s1.chipCite = "Philstar (2007); " + WBarong; s1.chipAt = .8f;
            d.shots = new[] { s1, s2, s3 };
            d.endTitle = "BARONG TAGALOG"; d.endCaption = "Sheer, embroidered, and made for the tropics.";
            d.sourceLine = "Sources: Proclamation No. 1374 (1975); Wikipedia: Barong tagalog; FilipiKnow; Philstar (2007)";
            d.sourceUrls = new[] { "https://lawphil.net/executive/proc/proc1975/proc_1374_1975.html", "https://en.wikipedia.org/wiki/Barong_tagalog", "https://filipiknow.net/barong-tagalog-history/" };
            d.sourceNotes = "Weapons story is shown as a myth: sources call it an unproven popular explanation. Score: Codex 12 s original (Skin_History_Reels_12s_v01).";
            Music(d, "BarongTagalog_Score_12s");
            d.unlockRule = HeritageReelDefinition.UnlockRule.SkinOwned; d.unlockId = "SK_Barong_M"; d.unlockHint = "Unlock the Barong outfit";
            EditorUtility.SetDirty(d);
        }

        // ---------------------------------------------------------------- Presidential at Barasoain
        {
            var d = Get("Reel_Outfit_Presidential_v3", "outfit_presidential_v3", "Emilio Aguinaldo 1899");
            d.era = "Barasoain, 1899"; d.stageResource = "ReelModels/barasoain/Reel_Main_13_Barasoain_Church"; d.fitSize = 0;
            d.backdrop = new Color(.6f, .78f, .95f); d.groundColor = new Color(.55f, .6f, .45f); d.bigGround = true;
            var P = new Vector3(7f, 0, 9f);
            d.actors = new[] { Person("PRESIDENT", "Reel_SK_Presidential_M_Player_Presidential_M", P, 0) };
            d.ambient = new[] { new Amb { kind = Amb.Kind.Flag, pos = new Vector3(10f, 0, 7f), size = 6f } };
            var s1 = S(new Vector3(7, 1.6f, 27), new Vector3(7, 1.6f, 25), P + up * 1.3f, P + up * 1.4f, 14,
                "23 January 1899, Barasoain: the First Philippine Republic was inaugurated.", "Wikipedia: First Philippine Republic", Cut.Auto, 11);
            s1.dateCard = "JANUARY 23, 1899";
            var s2 = S(P + new Vector3(2.4f, .7f, 1.6f), P + new Vector3(2.4f, .7f, 1.6f), P + up * 1.4f, P + up * 1.4f, 42,
                "WEH: Emilio Aguinaldo was only 29 when he took his oath.", "Wikipedia: Emilio Aguinaldo (born 22 March 1869)", Cut.Whip);
            s2.orbitDegrees = -100;
            var s3 = S(P + new Vector3(0, 1.6f, 2.4f), P + new Vector3(0, 7f, 14f), P + up * 1.3f, new Vector3(7, 5, 2), 44,
                "A game outfit inspired by the formal wear of the First Republic.", "Game outfit", Cut.Dissolve);
            s3.chip = "Aguinaldo's carriage from the Congress opening is still at the Barasoain museum."; s3.chipCite = Museo;
            d.shots = new[] { s1, s2, s3 };
            d.endTitle = "EMILIO AGUINALDO 1899"; d.endCaption = "Worn for a republic born in Malolos.";
            d.sourceLine = "Sources: Wikipedia (First Philippine Republic; Emilio Aguinaldo); Museo ng Republika ng 1899";
            d.sourceUrls = new[] { "https://en.wikipedia.org/wiki/First_Philippine_Republic", "https://en.wikipedia.org/wiki/Emilio_Aguinaldo" };
            d.sourceNotes = "Outfit is a game design, not a replica. Score: Codex 12 s original.";
            Music(d, "Presidential_Score_12s"); CopyUnlock(d, "Reel_PresidentialOutfit");
            EditorUtility.SetDirty(d);
        }

        // ---------------------------------------------------------------- Singkaban Festival Traje de Mestiza on the Singkaban parade street
        {
            var d = Get("Reel_Outfit_GoldenCrown_v3", "outfit_golden_crown_v3", "Singkaban Festival Traje de Mestiza");
            d.era = "Singkaban festival Filipiniana gown"; d.stageResource = "ReelModels/singkaban_release_v02/Reel_Singkaban_Release_v02"; d.fitSize = 0;
            d.backdrop = new Color(.98f, .86f, .6f); d.groundColor = new Color(.6f, .55f, .48f); d.bigGround = false;
            var G = new Vector3(0, 0, 2f);
            // 9 Nov (DON): the fixed, posed model from the outfit preview (Skin_Singkaban_F_Test.previewResourcePath), not the cast copy
            d.actors = new HeritageReelDefinition.Actor[0];
            d.props = new[] { new HeritageReelDefinition.Prop { resource = "SingkabanSkinPreview_v01/Singkaban_SkinPreview_Static", pos = G, yaw = 0, fitSize = 1.75f } };
            var s1 = S(G + new Vector3(0, 1.5f, 2.2f), G + new Vector3(0, 1.5f, 4.6f), G + up * 1.45f, G + up * 1.4f, 30,
                "Traje de Mestiza: a Filipiniana gown for Bulacan's Singkaban fiesta.", "Game outfit inspired by the traje de mestiza", Cut.Auto, 48);
            s1.dateCard = "TRAJE DE MESTIZA";
            var s2 = S(G + new Vector3(2.2f, 1.2f, 1.5f), G + new Vector3(2.2f, 1.2f, 1.5f), G + up * 1.1f, G + up * 1.2f, 40,
                "Its big sleeves echo the terno's famous butterfly sleeves.", Terno, Cut.Dissolve);
            s2.orbitDegrees = -120;
            var s3 = S(G + new Vector3(0, 1.5f, 2.5f), new Vector3(0, 7, 9), G + up * 1.2f, new Vector3(0, 1, -4), 44,
                "WEH: Ramon Valera didn't invent the butterfly sleeve. It already existed; he made it famous.", "Inquirer, 'What you didn't know about the terno'", Cut.Whip);
            s3.chip = "Ramon Valera was named National Artist for Fashion Design in 2006."; s3.chipCite = "NCCA";
            d.shots = new[] { s1, s2, s3 };
            d.endTitle = "SINGKABAN FESTIVAL TRAJE DE MESTIZA"; d.endCaption = "A Filipiniana gown with a real sleeve story.";
            d.sourceLine = "Sources: Inquirer (terno history); BusinessWorld (2023); NCCA (Ramon Valera)";
            d.sourceUrls = new[] { "https://lifestyle.inquirer.net/211948/what-you-didnt-know-about-the-terno/", "https://www.bworldonline.com/arts-and-leisure/2023/10/16/551623/the-terno-keeps-its-relevance-through-the-centuries", "https://ncca.gov.ph/?p=6753" };
            d.sourceNotes = "Singkaban Festival Traje de Mestiza is a game outfit inspired by the Filipiniana traje de mestiza, not a replica. Score: Codex 12 s original.";
            Music(d, "Singkaban_Female_BGM_12s");   // 8 Nov: DON's Singkaban BGM (cut to 12 s) + parade dance
            CopyUnlock(d, "Reel_GoldenCrown");
            EditorUtility.SetDirty(d);
        }

        // ---------------------------------------------------------------- Singkaban Festival Barong on the Singkaban parade street
        {
            var d = Get("Reel_Outfit_BlueRoyal_v3", "outfit_blue_royal_v3", "Singkaban Festival Barong");
            d.era = "Singkaban festival barong"; d.stageResource = "ReelModels/singkaban_release_v02/Reel_Singkaban_Release_v02"; d.fitSize = 0;
            d.backdrop = new Color(.6f, .8f, .98f); d.groundColor = new Color(.6f, .55f, .48f); d.bigGround = false;
            var F = new Vector3(0, 0, 2f);
            d.actors = new[] { Person("SINGKABAN BARONG", "MusicMaster/Reel_Festival_MusicMaster", F, 0) };
            var s1 = S(new Vector3(0, 6, 6.5f), F + new Vector3(0, 1.8f, 3f), new Vector3(0, 4, -3), F + up * 1.3f, 50,
                "Singkaban Festival Barong: a barong-style outfit for Bulacan's Singkaban fiesta.", "Game outfit", Cut.Auto, 36);
            s1.dateCard = "SINGKABAN";
            var s2 = S(F + new Vector3(-3f, 1.3f, 1.4f), F + new Vector3(3f, 1.3f, 1.4f), F + up * 1.2f, F + up * 1.2f, 40,
                "A singkaban arch is made by shaving bamboo into curls called kayas.", "Inquirer (2015); kayas detail: Ronda Balita blog (2022)", Cut.Whip);
            var s3 = S(F + new Vector3(.6f, .25f, 1.6f), F + new Vector3(.3f, .3f, 1.9f), F + up * 1.7f, F + up * 1.7f, 50,
                "WEH: Bulacan's Singkaban won Most Outstanding Festival in 2023.", "Provincial Government of Bulacan (2023)", Cut.Flash);
            d.shots = new[] { s1, s2, s3 };
            d.endTitle = "SINGKABAN FESTIVAL BARONG"; d.endCaption = "Dressed for Bulacan's biggest fiesta.";
            d.sourceLine = "Sources: Provincial Government of Bulacan (2023); Inquirer (2015)";
            d.sourceUrls = new[] { "https://bulacan.gov.ph/bulacans-singkaban-festival-2023-bags-most-outstanding-festival", "https://newsinfo.inquirer.net/721130/singkaban-bulacans-way-of-celebrating-history-art" };
            d.sourceNotes = "Singkaban Festival Barong is a game outfit, not a replica. Score: Codex 12 s original.";
            Music(d, "BlueRoyalFestival_Score_12s"); CopyUnlock(d, "Reel_SingkabanOutfit");
            EditorUtility.SetDirty(d);
        }

        // Museum cards: point the outfit cards at the new reels
        var cat = HeritageMuseumCatalog.Load();
        if (cat != null)
        {
            string cp = AssetDatabase.GetAssetPath(cat);
            if (!System.IO.File.Exists("_Backups/2026-11-08_OutfitReels_v3/HeritageMuseumCatalog.asset")) System.IO.File.Copy(cp, "_Backups/2026-11-08_OutfitReels_v3/HeritageMuseumCatalog.asset");
            void Link(string id, string reel) { var e = cat.entries.FirstOrDefault(x => x.id == id); if (e != null) e.reelId = reel; }
            Link("barong_tagalog", "outfit_barong_v3"); Link("presidential_suit", "outfit_presidential_v3");
            Link("golden_crown", "outfit_golden_crown_v3"); Link("singkaban_suit", "outfit_blue_royal_v3");
            EditorUtility.SetDirty(cat);
        }
        AssetDatabase.SaveAssets();
        Debug.Log("Outfit reels v3 applied (4 reels, 12 s each).");
    }
}
#endif
