#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>Final evidence layer over older story builders. Does not rebuild models, music or camera paths.</summary>
public static class HeritageReelEvidencePass
{
    public const string DirectoryPath = "Assets/MalolosRush/UI/Resources/HeritageReels/";
    const string Registry = "https://philhistoricsites.nhcp.gov.ph/registry_database/";
    const string Church = "NHCP: Church of Barasoain marker (1940)";
    const string Vote = "F. V. Aguilar Jr., Southeast Asian Studies 4(2), 2015";
    const string VoteUrl = "https://englishkyoto-seas.org/2015/08/vol-4-no-2-aguilar/";
    const string Women = "NHCP: Women of Malolos schoolhouse marker (1961)";
    const string WomenUrl = Registry + "site-of-the-schoolhouse-of-the-women-of-malolos/";
    const string Diocese = "Diocese of Malolos: cathedral history, R. V. Dela Vega";
    const string DioceseUrl = "https://dioceseofmalolos.ph/patroness/";
    const string Food = "Provincial Government of Bulacan: Tatak Bulakenyo Products";
    const string FoodUrl = "https://bulacan.gov.ph/tatak-bulakenyo-products/";
    const string CityUrl = "https://maloloscity.gov.ph/aboutus/";
    const string MuseumUrl = "https://bulacan.gov.ph/vp-robredo-opens-political-history-museum-in-bulacan/";
    const string EO = "Executive Order No. 173, 4 October 1965";
    const string EOUrl = "https://www.lawphil.net/executive/execord/eo1965/eo_173_1965.html";
    const string House = "Museo del Ejercito: E. Rodriguez Lopez (7 Feb 2023)";
    const string HouseUrl = "https://ejercito.defensa.gob.es/museo/comun/EL_MUSEO_DEL_EJERCITO_ES_NOTICIA/piezas/2023.02.07_Las_Casas_de_Nipa_del_Museo_del_Ejercito.html";
    const string Capiz = "DTI-CITEM, FAME+: Capiz (2021)";
    const string CapizUrl = "https://fameplus.com/touchpoint/capiz";
    const string Pina = "UNESCO: Aklan pina handloom weaving (2023), file 01564";
    const string PinaUrl = "https://ich.unesco.org/en/RL/aklan-pina-handloom-weaving-01564";
    const string Aguinaldo = "NHCP: Emilio Aguinaldo y Famy, Malolos marker (2012)";
    const string AguinaldoUrl = Registry + "emilio-aguinaldo-y-famy-malolos/";
    const string Inauguration = "Republic Act No. 11014 (2018), section 1";
    const string InaugurationUrl = "https://lawphil.net/statutes/repacts/ra2018/ra_11014_2018.html";

    public static bool IsWiki(string value) => !string.IsNullOrEmpty(value) && value.IndexOf("wiki", StringComparison.OrdinalIgnoreCase) >= 0;

    static void Line(HeritageReelDefinition d, int index, string caption, string cite)
    {
        if (index >= d.shots.Length) return;
        if (caption != null) d.shots[index].caption = caption;
        d.shots[index].cite = cite;
    }
    static void Chip(HeritageReelDefinition d, int index, string text, string cite)
    {
        if (index >= d.shots.Length) return;
        d.shots[index].chip = text; d.shots[index].chipCite = cite;
    }
    static void Sources(HeritageReelDefinition d, string line, params string[] urls)
    {
        d.sourceLine = "Sources: " + line;
        d.sourceUrls = urls.Distinct().ToArray();
    }
    static void Text(HeritageReelDefinition d, string cite, params string[] captions)
    {
        for (int i = 0; i < captions.Length; i++) Line(d, i, captions[i], cite);
    }

    public static void ApplyTo(HeritageReelDefinition d)
    {
        switch (d.name)
        {
            case "Reel_Barasoain":
                Line(d, 0, "You've seen Barasoain. But did you know what Congress debated inside?", Church);
                Line(d, 2, null, Church);
                Line(d, 3, "Plot twist: Mabini originally wanted Congress to advise the government, not write a constitution.", Vote);
                Line(d, 4, null, Vote); Line(d, 5, null, Vote);
                Line(d, 6, "The constitution was drafted chiefly by Felipe Calderon. Congress debated its articles here.", Church);
                Line(d, 7, "On 23 January 1899, the First Philippine Republic was inaugurated here.", Inauguration);
                Line(d, 8, "A constitution, a republic, and a debate decided by one vote. Barasoain, Malolos.", Vote);
                d.endCaption = "The Malolos Congress wrote a constitution here. Separation of church and state won by one vote.";
                Sources(d, "NHCP Barasoain marker (1940); Aguilar (2015), Southeast Asian Studies 4(2); Republic Act 11014 (2018)", Registry + "church-of-barasoain/", VoteUrl, InaugurationUrl);
                break;
            case "Reel_BautistaHouse":
                Line(d, 2, null, "R. Canete, BluPrint, 20 March 2020");
                Line(d, 6, "That visit is remembered in a painting inside the house.", "R. Canete, BluPrint, 20 March 2020");
                d.sourceUrls = d.sourceUrls.Where(u => !IsWiki(u)).Append("https://bluprint-onemega.com/architecture/heritage/bautista-santos-ancestral-houses-malolos/").Distinct().ToArray();
                break;
            case "Reel_CasaReal":
                Line(d, 0, "Casa Real, Malolos. A printing house, a shrine, and now a museum.", EO);
                Line(d, 4, "In 1965, Casa Real was demolished. Its story did not end there.", "NHCP / Museo ng Kasaysayang Pampulitika: 4 Oct historical note");
                Line(d, 5, "On 4 October 1965, Executive Order 173 declared Casa Real a National Shrine.", EO);
                Line(d, 6, "Casa Real was reconstructed in 1980.", "NHCP / Museo ng Kasaysayang Pampulitika: 4 Oct historical note");
                Line(d, 7, "Today Casa Real houses the Museum of Philippine Political History.", "Provincial Government of Bulacan, 12 October 2016");
                d.endCaption = "Casa Real: the Republic's printing press, declared a National Shrine in 1965, now a political history museum.";
                Sources(d, "Executive Order 173 (1965); NHCP museum historical note; Provincial Government of Bulacan (2016)", EOUrl, MuseumUrl);
                break;
            case "Reel_CongressDelegates":
                Text(d, Church, "Barasoain Church: seat of the Revolutionary Congress in 1898-1899.",
                    "Pedro Paterno presided over the Congress here.",
                    "Plot twist: Congress went beyond Mabini's original plan for an advisory body.",
                    "The delegates debated whether church and state should be separate.",
                    "Congress passed the Malolos Constitution, drafted chiefly by Felipe Calderon.");
                Line(d, 2, null, Vote); Line(d, 3, null, Vote);
                Chip(d, 2, "Church-state separation won by just one vote.", Vote);
                d.shots[3].dateCard = "THE CONSTITUTION DEBATE";
                Sources(d, "NHCP Barasoain marker (1940); Aguilar (2015), Southeast Asian Studies 4(2)", Registry + "church-of-barasoain/", VoteUrl);
                break;
            case "Reel_Ensaymada":
                Line(d, 0, "Two Bulacan specialities, side by side: ensaymada and inipit.", Food);
                Line(d, 1, "A soft, buttery spiral, topped with sugar and cheese: Bulacan's ensaymada.", Food);
                Chip(d, 2, "Mallorca's protected ensaimada recipe uses pork lard in its spiral dough.", "Spain MAPA: Ensaimada de Mallorca PGI specification, pp. 1-4");
                Chip(d, 3, "Bulacan's official food list describes ensaymada as buttery, milky and rich.", Food);
                Line(d, 6, "Finish this recipe with grated cheese, sugar and salted duck egg.", "Recipe: FEATR, Eurobake-style ensaymada (2025)");
                Line(d, 7, "Ensaymada remains one of Bulacan's well-known bakery products.", "Provincial Government of Bulacan: Major Industries");
                Sources(d, "Bulacan Provincial Government; Spain MAPA PGI specification; FEATR recipe (2025); A. Ocampo (2024)", FoodUrl, "https://bulacan.gov.ph/major-industries/", "https://www.caib.es/sites/qualitatagroalimentaria/es/ensaimada_de_mallorca-46243/", "https://www.tiktok.com/@featrmedia/video/7553227442974919944", "https://opinion.inquirer.net/170249/menus-as-historical-sources");
                break;
            case "Reel_Inipit":
                Text(d, Food, "'Inipit' means pressed: a chiffon sandwich with sweet custard in between.",
                    "Bulacan lists inipit among its signature local products.",
                    "WEH: it is the custard filling that makes this simple sandwich special.",
                    "Look for inipit on your next Malolos pasalubong stop.");
                Chip(d, 1, "Bulacan's product record lists eggs, milk, sugar and butter in the chiffon sandwich.", Food);
                d.endCaption = "Inipit: Bulacan's custard-filled chiffon sandwich.";
                Sources(d, "Provincial Government of Bulacan, Tatak Bulakenyo Products", FoodUrl);
                break;
            case "Reel_Kalesa":
                Text(d, "Renacimiento Manila: Angela AP, 26 July 2020", "The kalesa: a horse-drawn coach introduced during the Spanish colonial period.",
                    "Its driver is called a kutsero. The driver sits at the front to guide the horse.",
                    "WEH: Aguinaldo's carriage is preserved at the Barasoain museum.",
                    "From a daily ride to a museum object: transport carries memories too.");
                Line(d, 2, null, "ASEF culture360: Museo ng Republika ng 1899");
                Sources(d, "Renacimiento Manila (Angela AP, 2020); ASEF culture360 museum record", "https://renacimientomanila.org/2020/07/26/trivia-no-13-mass-transit-in-the-philippines-during-the-spanish-era/", "https://culture360.asef.org/resources/museum-of-the-republic-of-1899-the-philippines/");
                break;
            case "Reel_MalolosCathedral":
                Line(d, 1, null, "NHCP: Philippine Republic 1898-1901 marker (1956)");
                Line(d, 2, "The NHCP marker records Aguinaldo's office here from 10 September 1898 to 29 March 1899.", "NHCP: Philippine Republic 1898-1901 marker (1956)");
                Line(d, 4, "31 March 1899: retreating Filipino soldiers burned the church as American forces approached.", Diocese);
                Line(d, 5, "Arthur MacArthur's army then used the church as its headquarters.", Diocese);
                Line(d, 6, "The siar tree in this courtyard is commemorated as a witness to the Republic.", Diocese);
                Line(d, 7, "Rebuilt after the war. Elevated to a minor basilica on 9 April 1999.", Diocese);
                d.shots[7].dateCard = "REBUILT - 1999 BASILICA";
                Sources(d, "NHCP presidency marker (1956); Diocese of Malolos cathedral history; City Government of Malolos", Registry + "philippine-republic-1898-1901/", DioceseUrl, CityUrl);
                break;
            case "Reel_WomenOfMalolos":
                Line(d, 0, "In 1888, young women of Malolos asked to open a school at night.", Women);
                Line(d, 1, null, Women);
                Line(d, 2, "They asked to study Spanish, paying for the school themselves.", Women);
                Line(d, 3, "The friars opposed them. Yet they personally presented their petition to Weyler.", "PIA / NHCP curator Ruel Paguiligan, 17 December 2025");
                Line(d, 4, "Their courage became part of Malolos history: women demanding an education.", Women);
                Line(d, 5, null, Women);
                Line(d, 6, "Alberta Uitangcoy led the women as they pressed their request.", Diocese);
                Line(d, 7, null, "City Government of Malolos: Instituto Mujeres");
                Sources(d, "NHCP schoolhouse marker (1961); Diocese of Malolos; PIA (2025); City Government of Malolos", WomenUrl, DioceseUrl, "https://pia.gov.ph/news/nhcp-edukasyon-ng-mga-kababaihan-utang-sa-mga-kadalagahan-ng-Malolos/", CityUrl);
                break;
            case "Reel_OldMalolosHouse":
            case "Reel_OldMalolosStoneHouse":
                Text(d, House, "Stone below, timber above: the bahay na bato.",
                    "Its materials bring stonework and wooden construction together.",
                    "WEH: traditional window panels can be made from translucent capiz shells.",
                    "Look for these house features in Malolos's heritage district.");
                Line(d, 2, null, Capiz); Line(d, 3, null, "R. Canete, BluPrint, 20 March 2020");
                Chip(d, 2, "Capiz is the shell of the windowpane oyster, used as a substitute for glass.", Capiz);
                d.endCaption = "Stone, timber and capiz: look closer at Malolos's heritage houses.";
                Sources(d, "Museo del Ejercito (E. Rodriguez Lopez, 2023); DTI-CITEM FAME+ (2021); R. Canete, BluPrint (2020)", HouseUrl, CapizUrl, "https://bluprint-onemega.com/architecture/heritage/bautista-santos-ancestral-houses-malolos/");
                break;
            case "Reel_PedroPaterno":
                Text(d, Church, "Pedro Paterno presided over the Revolutionary Congress at Barasoain.",
                    "This church served as its seat from September 1898 to February 1899.",
                    "WEH: Congress went beyond the advisory role Mabini originally imagined.",
                    "Its debates included the difficult question of church-state separation.",
                    "The Congress passed a constitution drafted chiefly by Felipe Calderon.");
                Line(d, 2, null, Vote); Line(d, 3, null, Vote);
                Chip(d, 1, "The NHCP marker names Paterno as president of this Congress.", Church);
                foreach (var s in d.shots) s.dateCard = "MALOLOS CONGRESS, 1898-1899";
                d.endCaption = "Pedro Paterno presided over the Malolos Congress at Barasoain.";
                Sources(d, "NHCP Barasoain marker (1940); Aguilar (2015), Southeast Asian Studies 4(2)", Registry + "church-of-barasoain/", VoteUrl);
                break;
            case "Reel_PresidentialOutfit":
            case "Reel_Outfit_Presidential_v3":
                Line(d, 0, "23 January 1899: the First Philippine Republic was inaugurated at Barasoain, Malolos.", Inauguration);
                Line(d, 1, "WEH: Aguinaldo was 29 when the First Philippine Republic was inaugurated.", "NHCP Aguinaldo marker; PNA / NHCP (2019); RA 11014 (2018)");
                Line(d, 2, "A game outfit inspired by the formal wear of the First Republic.", "Game costume interpretation");
                if (d.shots.Length > 3) Line(d, 3, "Aguinaldo's life spanned 1869 to 1964.", Aguinaldo);
                Sources(d, "NHCP Aguinaldo marker; Republic Act 11014 (2018); PNA / NHCP (2019); museum record", AguinaldoUrl, InaugurationUrl, "https://www.pna.gov.ph/articles/1062869", "https://culture360.asef.org/resources/museum-of-the-republic-of-1899-the-philippines/");
                break;
            case "Reel_Outfit_Barong_v3":
                Line(d, 1, "People say: every barong must be made from pineapple fibre.", "SFO Museum: From Pineapple to Pina exhibition");
                Line(d, 2, "Fact: barongs can use pina OR other natural fibres. The embroidery is part of the craft.", "SFO Museum: From Pineapple to Pina exhibition");
                Chip(d, 0, "Aklan pina handloom weaving uses pineapple-leaf fibres. UNESCO listed it in 2023.", Pina);
                Sources(d, "Proclamation 1374 (1975); UNESCO file 01564 (2023); SFO Museum", "https://lawphil.net/executive/proc/proc1975/proc_1374_1975.html", PinaUrl, "https://www.sfomuseum.org/exhibitions/pineapple-pina-philippine-textile/gallery");
                break;
            case "Reel_Myth_FirstRepublic":
                Line(d, 3, "Even Bulacan had earlier republics: Kakarong in 1896 and Biak-na-Bato in 1897.", "Provincial Government of Bulacan, 12 October 2016");
                Line(d, 4, "The 1899 Republic was inaugurated at Barasoain under the Malolos Constitution.", Inauguration);
                Line(d, 5, "What matters here: a congress, a constitution and a republic. Barasoain, Malolos.", Church);
                d.endCaption = "Barasoain hosted the inauguration of the First Philippine Republic on 23 January 1899.";
                Sources(d, "Provincial Government of Bulacan (2016); Republic Act 11014 (2018); NHCP Barasoain marker", MuseumUrl, InaugurationUrl, Registry + "church-of-barasoain/");
                break;
            case "Reel_Myth_BarasNgSuwail":
                Line(d, 0, "Does 'Barasoain' mean 'dungeon of the defiant'? A memorable story needs evidence.", "Etymology question; not an established historical claim");
                Line(d, 3, "The NHCP church marker does not explain the name. It cannot prove that story.", Church);
                d.shots[3].stamp = HeritageReelDefinition.Shot.Stamp.None;
                Line(d, 4, "What it DOES record: Barasoain hosted the Revolutionary Congress led by Pedro Paterno.", Church);
                Line(d, 5, "Ask for evidence behind a good story. Read the historical marker at Barasoain.", Church);
                d.endCaption = "The NHCP marker documents the church and Congress, but gives no etymology. The name story remains unverified here.";
                Sources(d, "NHCP Church of Barasoain historical marker (1940); etymology left unverified", Registry + "church-of-barasoain/");
                break;
            case "Reel_Myth_ChurchStateVote":
                Sources(d, "Aguilar (2015), Southeast Asian Studies 4(2), Kyoto University", VoteUrl);
                break;
            case "Reel_Myth_HeritageSafe":
                Line(d, 3, "In 1965, most of Casa Real was demolished.", "NHCP / Museo ng Kasaysayang Pampulitika: 4 Oct historical note");
                Line(d, 4, "Declared a National Shrine in 1965, Casa Real was reconstructed in 1980.", EO + "; NHCP museum historical note");
                Sources(d, "Executive Order 173 (1965); NHCP museum historical note; Provincial Government of Bulacan (2016)", EOUrl, MuseumUrl);
                break;
            case "Reel_Myth_KalayaanTree":
                Line(d, 3, "The city's history credits meetings under the tree. It does not identify who planted it.", "City Government of Malolos: The Kalayaan Tree");
                d.shots[3].stamp = HeritageReelDefinition.Shot.Stamp.None;
                Line(d, 4, "What IS recorded: Aguinaldo and his officials held important meetings under it.", "City Government of Malolos: The Kalayaan Tree");
                d.endCaption = "The city records meetings under the Kalayaan Tree; it does not name its planter.";
                Sources(d, "City Government of Malolos, The Kalayaan Tree; Diocese of Malolos", CityUrl, DioceseUrl);
                break;
        }

        // Named-connection reels already have dedicated sources; remove stale empty-chip credits and old link lists.
        if (d.name == "Reel_HeneralLuna")
            Sources(d, "NHCP Antonio Luna historical marker (2016)", Registry + "antonio-luna-1866-1899/");
        if (d.name == "Reel_Katipunero")
            Sources(d, "NHCP Heneral Isidoro D. Torres historical marker", Registry + "heneral-isidoro-d-torres/");
        if (d.name == "Reel_MarceloStatue")
            d.sourceUrls = d.sourceUrls.Where(u => !IsWiki(u)).Append(WomenUrl).Distinct().ToArray();

        foreach (var s in d.shots)
        {
            if (string.IsNullOrWhiteSpace(s.chip)) s.chipCite = "";
            // Every reading beat gets a frame hold, after caption/chip entrance and before their exit fades.
            bool reading = !string.IsNullOrWhiteSpace(s.caption) || !string.IsNullOrWhiteSpace(s.chip);
            s.showcaseAt = reading ? Mathf.Max(.45f, s.duration - .45f) : -1f;
            if (!string.IsNullOrEmpty(s.chip) && s.showcaseAt >= 0f)
                s.chipAt = Mathf.Min(s.chipAt, Mathf.Max(0f, s.showcaseAt - .4f));
        }
        d.sourceUrls = (d.sourceUrls ?? Array.Empty<string>()).Where(u => !IsWiki(u)).Distinct().ToArray();
        // Old narrative notes remain in the backup; the current evidence record replaces outdated source claims.
        if (IsWiki(d.sourceNotes))
            d.sourceNotes = "Evidence revision 11 Nov 2026. See docs/REELS_SOURCE_AUDIT_2026-11-11.md and source links. " +
                "Original production notes, reference-only photographs and previous story versions are preserved in _Backups/2026-11-11_ReelSourcesShowcase/Reels. " +
                "Visuals are stylized reconstructions; game costumes do not identify historical eyewitnesses.";
    }

    [MenuItem("Tools/Malolos Rush/Heritage Reels/Apply verified sources and reading holds")]
    public static void Apply()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        int changed = 0;
        foreach (string path in Directory.GetFiles(DirectoryPath, "Reel_*.asset"))
        {
            var d = AssetDatabase.LoadAssetAtPath<HeritageReelDefinition>(path);
            if (d == null) continue;
            string before = EditorJsonUtility.ToJson(d);
            ApplyTo(d);
            if (before == EditorJsonUtility.ToJson(d)) continue;
            EditorUtility.SetDirty(d); changed++;
        }
        if (changed > 0) AssetDatabase.SaveAssets();
        Debug.Log("Reel evidence and reading holds: " + changed + " updated.");
    }
}

/// <summary>Reapply the final evidence layer when any older story menu regenerates reel assets.</summary>
sealed class HeritageReelEvidenceImports : AssetPostprocessor
{
    static bool queued;
    [InitializeOnLoadMethod] static void OnReload() => Queue();
    static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] oldPaths)
    {
        if (imported.Any(p => p.StartsWith(HeritageReelEvidencePass.DirectoryPath, StringComparison.Ordinal) && p.EndsWith(".asset"))) Queue();
    }
    static void Queue()
    {
        if (queued) return;
        queued = true;
        EditorApplication.delayCall += () => { queued = false; HeritageReelEvidencePass.Apply(); };
    }
}
#endif
