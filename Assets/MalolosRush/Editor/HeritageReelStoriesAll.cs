using UnityEditor;
using UnityEngine;

/// <summary>Gives every Heritage Reel except Barasoain its own short story, camera language and colour grade (28 Oct).
/// Only shots, cinematic flag, end caption and sources are rewritten; stage, actors and unlock rules stay as authored.
/// Each caption is a sourced claim; scenes are labeled game models or stand-ins and invent no dialogue.</summary>
public static class HeritageReelStoriesAll
{
    const string Dir = "Assets/MalolosRush/UI/Resources/HeritageReels/";
    static readonly Color None = new Color(0, 0, 0, 0);
    static readonly Color Amber = new Color(.62f, .40f, .14f, .22f);
    static readonly Color Paper = new Color(.55f, .42f, .22f, .24f);
    static readonly Color Gold = new Color(.95f, .72f, .25f, .24f);
    static readonly Color Dusk = new Color(.30f, .20f, .35f, .24f);
    static readonly Color Cool = new Color(.20f, .28f, .45f, .22f);
    static readonly Color Ink = new Color(.50f, .10f, .10f, .22f);
    static readonly Color Blood = new Color(.30f, .04f, .04f, .26f);
    static readonly Color Night = new Color(.06f, .28f, .26f, .26f);
    static readonly Color Bright = new Color(1f, .85f, .40f, .12f);
    static readonly Color Pink = new Color(1f, .50f, .60f, .12f);
    static readonly Color Cream = new Color(.95f, .78f, .45f, .16f);
    static readonly Color Slate = new Color(.30f, .32f, .38f, .24f);

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    static HeritageReelDefinition.Shot K(string preset, float dur, Vector3 cf, Vector3 ct, Vector3 lf, Vector3 lt, float fov, bool hist, string date, string cap, Color tint, float orbit = 0f, float sway = .03f)
        => new HeritageReelDefinition.Shot { preset = preset, duration = dur, camFrom = cf, camTo = ct, lookFrom = lf, lookTo = lt, fov = fov, historic = hist, dateCard = date, caption = cap, tint = tint, orbitDegrees = orbit, sway = sway };

    static void Apply(string asset, HeritageReelDefinition.Shot[] shots, string endCaption, string line, string[] urls, string notes)
    {
        var d = AssetDatabase.LoadAssetAtPath<HeritageReelDefinition>(Dir + asset + ".asset");
        if (d == null) { Debug.LogWarning("Story: missing " + asset); return; }
        d.cinematic = true; d.shots = shots; d.endCaption = endCaption; d.sourceLine = line; d.sourceUrls = urls;
        d.sourceNotes = "STORY (28 Oct): " + notes + " Captions are sourced claims; scenes are labeled game models or stand-ins, with no invented dialogue. NHCP / Official Gazette pages were not reachable by the fetch tool, so secondary sources were used; verify before release.";
        d.historicalReviewRequired = true;
        EditorUtility.SetDirty(d);
        Debug.Log("Story " + asset + ": " + shots.Length + " shots, " + d.TotalDuration + " s, playable=" + d.IsPlayable);
    }

    // shared camera rigs --------------------------------------------------------------
    static HeritageReelDefinition.Shot[] Outfit(bool h, string d1, Color[] t, string[] c, float orbit, string d4 = "", float orbitDur = 5f)
    {
        return new[]
        {
            K("DollyIn", 3.5f, V(0, 1.3f, 7), V(0, 1.3f, 5), V(0, 1.1f, 0), V(0, 1.1f, 0), 40, h, d1, c[0], t[0]),
            K("HeroOrbit", orbitDur, V(0, 1.5f, 3.6f), V(0, 1.5f, 3.6f), V(0, 1f, 0), V(0, 1f, 0), 42, h, "", c[1], t[1], orbit),
            K("DetailCloseUp", 4f, V(.25f, 1.75f, 1.2f), V(0, 1.65f, .95f), V(0, 1.55f, 0), V(0, 1.45f, 0), 30, h, "", c[2], t[2]),
            K("Pullback", 4.5f, V(0, 1f, 2.4f), V(0, 1.4f, 5.6f), V(0, 1.2f, 0), V(0, 1.2f, 0), 44, h, d4, c[3], t[3]),
        };
    }

    static HeritageReelDefinition.Shot[] Food(string d1, string[] c, Color[] t, float orbit)
    {
        return new[]
        {
            K("DetailCloseUp", 3.5f, V(.45f, .35f, 1f), V(.35f, .3f, .8f), V(0, .1f, 0), V(0, .1f, 0), 30, false, d1, c[0], t[0]),
            K("HeroOrbit", 5f, V(0, .55f, 1.5f), V(0, .55f, 1.5f), V(0, .12f, 0), V(0, .12f, 0), 38, false, "", c[1], t[1], orbit),
            K("DollyIn", 4.5f, V(0, .45f, 2.4f), V(0, .25f, 1.3f), V(0, .1f, 0), V(0, .1f, 0), 34, false, "", c[2], t[2]),
            K("Pullback", 4f, V(0, .7f, 2f), V(0, .9f, 3f), V(0, .1f, 0), V(0, .1f, 0), 40, false, "", c[3], t[3]),
        };
    }

    [MenuItem("Tools/Malolos Rush/Heritage Reels/Apply Stories To All Other Reels")]
    public static void ApplyAll()
    {
        // ---------------------------------------------------------------- Congress delegates: tense, hopeful
        Apply("Reel_CongressDelegates", new[]
        {
            K("WideEstablish", 3f, V(14, 6, 70), V(14, 7, 54), V(14, 5, 0), V(14, 5, 0), 50, false, "", "Barasoain Church, Malolos", None),
            K("SideTracking", 5f, V(-16, 1.8f, 26), V(14, 1.8f, 26), V(-10, 1.6f, 12), V(12, 1.6f, 12), 46, true, "SEPTEMBER 15, 1898", "The Revolutionary Congress opened at Barasoain, with Aguinaldo presiding over the first session.", Amber),
            K("DetailCloseUp", 5f, V(10, 1.8f, 20), V(2, 1.8f, 20), V(2, 1.5f, 11), V(-6, 1.5f, 11), 34, true, "", "Some delegates were elected in provincial assemblies; others were appointed by the president.", Cool),
            K("LowAngleTableau", 4.5f, V(0, .7f, 30), V(0, 1.3f, 24), V(0, 2.6f, 12), V(0, 3.4f, 12), 50, true, "SEPTEMBER 29, 1898", "The Congress ratified the Declaration of Independence proclaimed on June 12.", Gold),
            K("Pullback", 4f, V(0, 6, 40), V(0, 22, 100), V(0, 9, 4), V(0, -3, 0), 50, true, "", "Then it began to draft a constitution.", Dusk),
        }, "The Malolos Congress met at Barasoain Church from September 1898.", "Sources: Wikipedia (Malolos Congress; Kalaw 1927); NHCP marker",
        new[] { "https://en.wikipedia.org/wiki/Malolos_Congress", "https://philhistoricsites.nhcp.gov.ph/registry_database/church-of-barasoain/" },
        "Tense and hopeful. Convened Sept 15 1898, Aguinaldo presided over opening; elected and appointed delegates; Declaration ratified Sept 29 1898 (Wikipedia citing Kalaw 1927). Delegate counts differ (136 / 193) so none is stated.");

        // ---------------------------------------------------------------- Pedro Paterno: diplomat's portrait
        Apply("Reel_PedroPaterno", new[]
        {
            K("DollyIn", 4f, V(14, 2f, 34), V(14, 2f, 26), V(14, 2f, 10), V(14, 2f, 10), 44, true, "1897", "Pedro Paterno acted as go-between for Aguinaldo and the Spanish governor-general.", Amber),
            K("HeroOrbit", 5f, V(14, 2.2f, 21), V(14, 2.2f, 21), V(14, 1.2f, 14), V(14, 1.2f, 14), 40, true, "DECEMBER 1897", "The Pact of Biak-na-Bato was finalized.", Paper, 120),
            K("DetailCloseUp", 4.5f, V(16, 2.2f, 19), V(15, 1.9f, 17.5f), V(14, 1.2f, 12.5f), V(14, 1.1f, 12), 32, true, "SEPTEMBER 1898", "He became president of the Malolos Congress.", Cool),
            K("DollyIn", 4.5f, V(14, 1.6f, 26), V(14, 1.5f, 19), V(14, 1.5f, 14), V(14, 1.5f, 14), 36, true, "JANUARY 23, 1899", "He administered the oath to President Aguinaldo.", Gold),
            K("Pullback", 4.5f, V(14, 3, 24), V(14, 12, 60), V(14, 1.5f, 12), V(8, 3, 0), 48, true, "1899", "Later he served as prime minister of the Republic.", Dusk),
        }, "Pedro Paterno: peace go-between in 1897, president of the Malolos Congress, later prime minister.", "Sources: Wikipedia (Pedro Paterno; Malolos Congress)",
        new[] { "https://en.wikipedia.org/wiki/Pedro_Paterno", "https://en.wikipedia.org/wiki/Malolos_Congress", "https://en.wikipedia.org/wiki/First_Philippine_Republic" },
        "A diplomat's portrait. Biak-na-Bato mediator, pact finalized Dec 1897 (sources say Dec 14 or 15, so the month only); Congress president from Sept 1898; administered the oath Jan 23 1899. Prime-minister start differs (May 7 vs 8), so only the year. Stand-in figure; no likeness.");

        // ---------------------------------------------------------------- Women of Malolos: quiet, defiant
        const float W = 30f;
        Apply("Reel_WomenOfMalolos", new[]
        {
            K("WideEstablish", 5f, V(W * .2f, W * .12f, W * 1.6f), V(W * .1f, W * .14f, W * 1.2f), V(0, W * .2f, 0), V(0, W * .2f, 0), 50, true, "DECEMBER 1888", "Women of Malolos petitioned Governor-General Weyler for a night school to study Spanish.", Paper),
            K("DollyIn", 4.5f, V(0, W * .1f, W * 1f), V(0, W * .06f, W * .65f), V(0, W * .2f, 0), V(0, W * .15f, 0), 48, true, "1889", "Permission came with conditions: they paid for it, and classes were held in the daytime.", Amber),
            K("DetailCloseUp", 4.5f, V(-W * .2f, W * .06f, W * .5f), V(W * .2f, W * .06f, W * .5f), V(0, W * .12f, 0), V(0, W * .12f, 0), 40, true, "FEBRUARY 1889", "Jose Rizal wrote a letter praising their courage.", Gold),
            K("Pullback", 4.5f, V(0, W * .12f, W * .8f), V(0, W * .35f, W * 1.9f), V(0, W * .15f, 0), V(0, W * .15f, 0), 50, true, "", "The school reportedly ran for only about three months.", Dusk),
        }, "In 1888 the women of Malolos asked to open a night school to learn Spanish; Rizal praised them in a letter in 1889.", "Sources: Wikipedia; Filipinas Heritage Library; community history pages",
        new[] { "https://en.wikipedia.org/wiki/Alberta_Uitangcoy-Santos", "https://fma.ph/today-herstory-women-malolos", "https://news2.abs-cbn.com/ancx/culture/spotlight/03/29/21/why-rizals-letter-to-the-women-of-malolos-remains-relevant-to-filipino-feminists-of-today" },
        "Quiet defiance. Petition Dec 1888 (one source says Dec 20), permission early 1889 with conditions, Rizal letter Feb 17 1889, school reportedly 3 months. Petitioner count and Rizal's writing place (Barcelona vs London) conflict, so neither is stated. Sources are blogs and community pages - HIGH priority to verify against NHCP.");

        // ---------------------------------------------------------------- Casa Real: urgent, printed word
        const float C = 40f;
        Apply("Reel_CasaReal", new[]
        {
            K("WideEstablish", 4f, V(C * .2f, C * .12f, C * 1.6f), V(C * .1f, C * .14f, C * 1.2f), V(0, C * .2f, 0), V(0, C * .2f, 0), 50, false, "TODAY", "Casa Real Shrine, Malolos", None),
            K("DollyIn", 4.5f, V(0, C * .1f, C * 1f), V(0, C * .06f, C * .65f), V(0, C * .2f, 0), V(0, C * .15f, 0), 48, true, "1898-1899", "Its press printed the Republic's papers, Kalayaan and La Independencia.", Ink),
            K("HeroOrbit", 5f, V(0, C * .15f, C * .85f), V(0, C * .15f, C * .85f), V(0, C * .15f, 0), V(0, C * .15f, 0), 44, false, "OCTOBER 4, 1965", "Executive Order 173 declared it a national shrine.", Gold, 70),
            K("Pullback", 4f, V(0, C * .12f, C * .8f), V(0, C * .4f, C * 1.9f), V(0, C * .15f, 0), V(0, C * .15f, 0), 50, false, "", "Today it stands on Paseo del Congreso in Malolos.", None),
        }, "The Casa Real housed the First Republic's printing press and has been a national shrine since 1965.", "Sources: Executive Order 173 (1965); Wikipedia",
        new[] { "https://www.lawphil.net/executive/execord/eo1965/eo_173_1965.html", "https://en.wikipedia.org/wiki/Museum_of_Philippine_Political_History", "https://jur.ph/law/declaring-the-casa-real-at-malolos-bulacan-a-national-shrine" },
        "Urgent, ink-and-paper. EO 173 (Oct 4 1965) text: houses first printing press of the Republic that published Kalayaan and La Independencia. Building date disputed (1580 vs 1812) so none shown. Whether Congress sat here is NOT claimed (it met at Barasoain).");

        // ---------------------------------------------------------------- Malolos Cathedral: solemn, reverent
        Apply("Reel_MalolosCathedral", new[]
        {
            K("WideEstablish", 4.5f, V(0, C * .08f, C * 1.4f), V(0, C * .12f, C * 1.15f), V(0, C * .25f, 0), V(0, C * .25f, 0), 50, true, "1580", "Augustinian friars began the Malolos parish under Our Lady of the Immaculate Conception.", Amber),
            K("DollyIn", 4.5f, V(0, C * .05f, C * 1f), V(0, C * .04f, C * .6f), V(0, C * .3f, 0), V(0, C * .35f, 0), 52, true, "1863", "The earthquake of June 3, 1863 severely damaged the church.", Slate),
            K("DetailCloseUp", 4f, V(-C * .22f, C * .07f, C * .55f), V(C * .22f, C * .07f, C * .55f), V(0, C * .2f, 0), V(0, C * .2f, 0), 36, false, "APRIL 9, 1999", "Pope John Paul II raised it to a minor basilica.", Gold),
            K("Pullback", 4.5f, V(0, C * .15f, C * .85f), V(0, C * .55f, C * 2f), V(0, C * .2f, 0), V(0, C * .2f, 0), 50, false, "TODAY", "The Cathedral Basilica of the Immaculate Conception.", None),
        }, "The cathedral parish dates to 1580 and became a minor basilica in 1999.", "Sources: Wikipedia (Malolos Cathedral); Diocese of Malolos",
        new[] { "https://en.wikipedia.org/wiki/Malolos_Cathedral", "https://dioceseofmalolos.ph/patroness/", "https://gcatholic.org/churches/asia/1395.htm" },
        "Solemn. Parish 1580 (Augustinians), June 3 1863 earthquake, minor basilica Apr 9 1999 (an infobox lists a different 1962 date for the diocese). First-church date (1591) and restoration details conflict, so omitted. The 1899 Aguinaldo procession is NOT claimed - no source found.");

        // ---------------------------------------------------------------- Heneral Luna: fierce, tragic
        Apply("Reel_HeneralLuna", new[]
        {
            K("DollyIn", 3.5f, V(0, 1.3f, 7), V(0, 1.3f, 5), V(0, 1.1f, 0), V(0, 1.1f, 0), 40, true, "1866", "Antonio Luna was born in Binondo, Manila, in October 1866.", Paper),
            K("HeroOrbit", 5f, V(0, 1.5f, 3.6f), V(0, 1.5f, 3.6f), V(0, 1f, 0), V(0, 1f, 0), 42, true, "", "A pharmacist and chemist, he wrote for La Solidaridad.", Cool, -110),
            K("DetailCloseUp", 4f, V(.25f, 1.75f, 1.2f), V(0, 1.65f, .95f), V(0, 1.55f, 0), V(0, 1.45f, 0), 30, true, "FEBRUARY 1899", "He became head of the Republic's army.", Ink),
            K("LowAngleTableau", 4.5f, V(0, .5f, 4f), V(0, .9f, 2.8f), V(0, 1.5f, 0), V(0, 1.7f, 0), 46, true, "JUNE 5, 1899", "He was killed in Cabanatuan, Nueva Ecija.", Blood),
            K("Pullback", 4.5f, V(0, 1f, 2.4f), V(0, 1.4f, 6f), V(0, 1.2f, 0), V(0, 1.2f, 0), 44, true, "", "Historians still debate the circumstances of his death.", Dusk),
        }, "Antonio Luna: pharmacist, writer, general of the Republic's army, killed June 5, 1899.", "Sources: Wikipedia (Antonio Luna); Inquirer",
        new[] { "https://en.wikipedia.org/wiki/Antonio_Luna", "https://newsinfo.inquirer.net/?p=1182804" },
        "Fierce, then tragic (dark red grade, low angle). Born Oct 29 1866 Binondo; pharmacist/chemist; La Solidaridad writer; chief commander of the army Feb 1899; killed June 5 1899 Cabanatuan. The circumstances are debated, so none are claimed. NOT Kawit. Stand-in only until the Luna model exists.");

        // ---------------------------------------------------------------- Katipunero: secret, intense
        Apply("Reel_Katipunero", Outfit(true, "JULY 7, 1892",
            new[] { Night, Night, Ink, Dusk },
            new[] { "The Katipunan was founded in Manila.", "Its name means the Highest and Most Respected Society of the Children of the Nation.", "Members sealed their oath with a blood compact, the sanduguan.", "On August 19, 1896, the Spanish discovered the society." }, 100, "AUGUST 19, 1896"),
        "The Katipunan was a secret society founded in Manila on July 7, 1892.", "Sources: Wikipedia (Katipunan); Proclamation 884 (1992)",
        new[] { "https://en.wikipedia.org/wiki/Katipunan", "https://lawphil.net/executive/proc/proc1992/proc_884_1992.html" },
        "Secret and intense (night-green grade, red for the oath). Founded July 7 1892; location disputed so only 'Manila'; exact founder list differs so none named; discovered Aug 19 1896. Generic outfit, not claimed as a specific person.");

        // ---------------------------------------------------------------- Presidential outfit: triumphant
        Apply("Reel_PresidentialOutfit", Outfit(true, "JANUARY 23, 1899",
            new[] { Gold, Gold, Cream, Gold },
            new[] { "The First Philippine Republic was inaugurated at Barasoain.", "Congress elected Emilio Aguinaldo president, unanimously.", "Pedro Paterno administered his oath.", "He took office as President of the First Philippine Republic." }, 140),
        "Emilio Aguinaldo took office as President of the First Philippine Republic on January 23, 1899.", "Sources: Wikipedia (First Philippine Republic); NHCP",
        new[] { "https://en.wikipedia.org/wiki/First_Philippine_Republic", "https://en.wikipedia.org/wiki/Malolos_Congress" },
        "Triumphant (gold). Jan 23 1899; Congress elected him unanimously, Paterno administered the oath (Wikipedia). Generic game outfit - not claimed as his real dress.");

        // ---------------------------------------------------------------- Singkaban outfit: festive, bright
        Apply("Reel_SingkabanOutfit", Outfit(false, "EVERY SEPTEMBER",
            new[] { Bright, Pink, Gold, Bright },
            new[] { "Every September, Bulacan celebrates Singkaban.", "The name blends sining and kalinangan: arts and culture.", "It marks the opening of the Malolos Congress on September 15, 1898.", "Often called the mother of all fiestas in Bulacan." }, 220),
        "Singkaban is Bulacan's festival of arts and culture, held in the second week of September.", "Sources: Provincial Government of Bulacan; Inquirer; Philstar",
        new[] { "https://bulacan.gov.ph/bulacans-singkaban-festival-2023-bags-most-outstanding-festival", "https://newsinfo.inquirer.net/?p=1163105", "https://www.philstar.com/other-sections/supplements/2024/10/14/2392471/smart-supports-singkaban-festival-2024" },
        "Festive and bright. Second week of September; name from sining + kalinangan (Bulacan gov); commemorates the Congress opening Sept 15 1898; 'mother of all fiestas' is a 2024 Philstar description.");

        // ---------------------------------------------------------------- Singkaban power-up: playful parade
        Apply("Reel_SingkabanPowerUp", new[]
        {
            K("DollyIn", 3f, V(0, 1.6f, 9), V(0, 1.6f, 7), V(0, 2, 0), V(0, 2, 0), 42, false, "", "In the game, the parade clears traffic ahead.", Bright),
            K("HeroOrbit", 5f, V(0, 2f, 6.5f), V(0, 2f, 6.5f), V(0, 1.8f, 0), V(0, 1.8f, 0), 44, false, "REAL LIFE", "A singkaban is a decorated bamboo arch.", Gold, 150),
            K("SideTracking", 4f, V(-7, 1.4f, 5), V(7, 1.4f, 5), V(0, 1.8f, 0), V(0, 1.8f, 0), 44, false, "", "Bamboo craft is strongest in the old towns of Hagonoy and Malolos.", Pink),
            K("Pullback", 4f, V(0, 2.4f, 7), V(0, 3.2f, 11), V(0, 1.8f, 0), V(0, 1.8f, 0), 46, false, "", "A fiesta decoration said to have originated in Bulacan.", Bright),
        }, "In the game the parade clears traffic. In real life, a singkaban is a decorated bamboo arch from Bulacan fiestas.", "Sources: Provincial Government of Bulacan; Philstar (2006)",
        new[] { "https://bulacan.gov.ph/bulacans-singkaban-festival-2023-bags-most-outstanding-festival", "https://www.philstar.com/opinion/2006/09/09/357124/bulacan-150-then-and-now" },
        "Playful. Gameplay line and real-life line kept separate. 'Originated in Bulacan' is the governor's claim quoted by Philstar 2006, hence 'said to'. The arch shown is the game's flower arch, not a bamboo one.");

        // ---------------------------------------------------------------- Inipit: warm, cosy
        Apply("Reel_Inipit", Food("MALOLOS, BULACAN",
            new[] { "Inipit means pressed in between.", "Soft sponge sandwiching a sweet custard.", "Malolos is most often credited as its birthplace.", "A beloved Bulacan pasalubong." },
            new[] { Cream, Amber, Cream, Gold }, 140),
        "Inipit: a sandwiched sponge pastry that Malolos is most often credited with.", "Sources: Wikipedia (Inipit); Pinas Muna (Eurobake)",
        new[] { "https://en.wikipedia.org/wiki/Inipit", "https://www.pinasmuna.com/2014/05/eurobake-original-inipit-of-malolos-bulacan.html" },
        "Warm and cosy macro. Origin credit differs (Eurobake of Malolos vs Salome de Ramos of Pulilan), so the reel says 'most often credited', not who. Sponge/custard filling per Wikipedia.");

        // ---------------------------------------------------------------- Ensaymada: elegant
        Apply("Reel_Ensaymada", Food("MALLORCA, SPAIN",
            new[] { "It comes from the Mallorcan ensaimada.", "Spanish rule brought it to the Philippines, spelled ensaymada.", "Filipino bakers use butter and top it with cheese and sugar.", "A soft, sweet Filipino favorite." },
            new[] { Cream, Gold, Cream, Bright }, 120),
        "Ensaymada: a Filipino take on Mallorca's ensaimada. No Malolos claim is made.", "Sources: Mallorca pastry history pages; Bite My Bun",
        new[] { "https://www.bitemybun.com/ensaimada/", "https://zafirohotels.com/en/bezafiro/mallorcan-ensaimadas-a-traditional-recipe-with-a-lot-of-history" },
        "Elegant. Mallorcan origin and Philippine adoption under Spanish rule. 17th vs 18th century dates conflict, so none given; the Jewish-origin legend is unproven and not used. Sources are food blogs/hotel pages - find an NCCA or scholarly source.");

        // ---------------------------------------------------------------- Kalesa: nostalgic travelogue
        Apply("Reel_Kalesa", new[]
        {
            K("DetailCloseUp", 3.5f, V(1.2f, .9f, 2.6f), V(.8f, .8f, 2.1f), V(0, 1f, 0), V(0, 1f, 0), 34, true, "SPANISH ERA", "The kalesa, a two-wheeled horse-drawn carriage, was brought by the Spanish.", Amber),
            K("HeroOrbit", 5f, V(0, 1.6f, 5.2f), V(0, 1.6f, 5.2f), V(0, 1f, 0), V(0, 1f, 0), 42, true, "", "Under Spain and then America, it was a main way to travel.", Gold, 150),
            K("SideTracking", 4f, V(-6, 1.4f, 5), V(6, 1.4f, 5), V(0, 1f, 0), V(0, 1f, 0), 42, true, "", "Motor vehicles pushed it off the roads.", Dusk),
            K("Pullback", 4.5f, V(4.5f, 2f, 5), V(7, 2.6f, 8), V(0, 1f, 0), V(0, 1f, 0), 46, false, "TODAY", "Visitors still ride kalesas in Vigan.", None),
        }, "The kalesa is a horse-drawn carriage from the Spanish era that is still ridden by visitors in places like Vigan.", "Sources: Wikipedia (Kalesa); Renacimiento Manila",
        new[] { "https://en.wikipedia.org/wiki/Kalesa", "https://renacimientomanila.org/2020/07/26/trivia-no-13-mass-transit-in-the-philippines-during-the-spanish-era/" },
        "Nostalgic travelogue. Spanish-introduced two-wheeled carriage; main transport in Spanish and American periods; replaced by motor vehicles; tourist rides in Vigan. Decline dates differ so none given; 18th-century introduction is from one source and is not shown.");

        // ---------------------------------------------------------------- Karatig: everyday bustle
        Apply("Reel_Karatig", new[]
        {
            K("DetailCloseUp", 3.5f, V(4.2f, 1.5f, 5.2f), V(3.2f, 1.3f, 4.2f), V(0, .9f, 0), V(0, .9f, 0), 36, false, "", "Karatig means nearby places.", Bright),
            K("SideTracking", 4.5f, V(6, 1.3f, -3), V(6, 1.3f, 3), V(0, 1f, -2), V(0, 1f, 2), 40, false, "", "Small jeepneys serve trips inside Malolos.", Cream),
            K("HeroOrbit", 5f, V(0, 2f, 7f), V(0, 2f, 7f), V(0, 1f, 0), V(0, 1f, 0), 42, false, "", "About 3 m long, they seat around 8 to 10 passengers at the back.", Bright, 120),
            K("Pullback", 4f, V(7, 2.5f, 8), V(11, 3.5f, 13), V(0, 1f, 0), V(0, 1f, 0), 46, false, "", "Travel guides list two Karatig routes around Malolos.", Pink),
        }, "Karatig jeepneys are small jeepneys for travel within Malolos.", "Sources: Wikivoyage; Sygic travel guide",
        new[] { "https://guides.travel.sygic.com/production/en/Malolos", "https://kwx.liehendr.com/content/wikivoyage_en_all_maxi_2025-02/A/Malolos" },
        "Everyday bustle, bright. Size and route count are from travel guides only and can change; find LTFRB/city-government data.");

        // ---------------------------------------------------------------- Old Malolos house: light and air
        Apply("Reel_OldMalolosHouse", new[]
        {
            K("WideEstablish", 4f, V(-18, 2.4f, 32), V(-10, 2.4f, 26), V(0, 3, 0), V(0, 3, 0), 50, true, "BAHAY NA BATO", "Stone below, timber above: the bahay na bato.", Amber),
            K("DollyIn", 4f, V(0, 2.2f, 22), V(0, 2.2f, 13), V(0, 3.5f, 0), V(0, 3.5f, 0), 48, true, "", "The ground floor held storage and shops.", Paper),
            K("DetailCloseUp", 4.5f, V(6, 3.6f, 10), V(-6, 3.6f, 10), V(0, 4, 0), V(0, 4, 0), 36, true, "", "Upstairs, sliding capiz-shell windows let in the light.", Gold),
            K("Pullback", 4f, V(0, 4, 15), V(10, 9, 34), V(0, 4, 0), V(0, 4, 0), 48, true, "", "Louvered ventanillas below them kept the air moving.", Cream),
        }, "A representative bahay na bato: a heavy ground floor with a light timber upper floor.", "Sources: Wikipedia (Jose P. Laurel Ancestral House); heritage architecture pages",
        new[] { "https://en.wikipedia.org/wiki/Jose_P._Laurel_Ancestral_House_(Manila)", "https://bluprint-onemega.com/modern-bahay-na-bato-architecture-300-years-in-the-making/" },
        "Light and air, documentary. General bahay na bato features only; not a named Malolos house. Sources are general-architecture pages - find an NHCP/Bulacan heritage source.");

        // ---------------------------------------------------------------- Old Malolos stone house: built to last
        Apply("Reel_OldMalolosStoneHouse", new[]
        {
            K("WideEstablish", 4f, V(-18, 2.4f, 32), V(-10, 2.4f, 26), V(0, 3, 0), V(0, 3, 0), 50, true, "OLD MALOLOS", "A heavy stone base carries the whole house.", Paper),
            K("DollyIn", 4f, V(0, 2.2f, 22), V(0, 2.2f, 13), V(0, 3.5f, 0), V(0, 3.5f, 0), 48, true, "", "Its weight sits low, which helps it stand through earthquakes.", Slate),
            K("DetailCloseUp", 4f, V(6, 3.6f, 10), V(-6, 3.6f, 10), V(0, 4, 0), V(0, 4, 0), 36, true, "", "Wooden posts stand behind the stone.", Amber),
            K("Pullback", 4f, V(0, 4, 15), V(10, 9, 34), V(0, 4, 0), V(0, 4, 0), 48, true, "", "Built for a land of storms and earthquakes.", Dusk),
        }, "A representative stone heritage house style from old Malolos - not a specific historic residence.", "Sources: Wikipedia (Jose P. Laurel Ancestral House); heritage architecture pages",
        new[] { "https://en.wikipedia.org/wiki/Jose_P._Laurel_Ancestral_House_(Manila)", "https://bluprint-onemega.com/modern-bahay-na-bato-architecture-300-years-in-the-making/" },
        "Built to last, weighty. Low centre of gravity and posts behind the stone come from general bahay na bato sources, not a Malolos survey.");

        AssetDatabase.SaveAssets();
    }
}
