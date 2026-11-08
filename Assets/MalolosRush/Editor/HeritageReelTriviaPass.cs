#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

/// <summary>
/// 8 Nov 2026 WOW trivia pass (docs/REELS_WOW_TRIVIA_PLAN_2026-11-08.md): gives the plain reels a sourced WEH line and a
/// DID YOU KNOW? chip. It patches captions, cites and chips only (no cameras, stage, cast or music), so run it after any
/// reel's own setup script. Captions map onto the captioned shots in order; a null entry keeps the existing line.
/// Assets backed up in _Backups/2026-11-08_TriviaPass/ on first run.
/// </summary>
public static class HeritageReelTriviaPass
{
    const string Dir = "Assets/MalolosRush/UI/Resources/HeritageReels/";
    const string Backup = "_Backups/2026-11-08_TriviaPass/";

    sealed class Patch
    {
        public string file; public string[] captions, cites;
        public int chipShot; public string chip, chipCite;   // chipShot is 1-based over all shots
    }

    const string WKalesa = "Wikipedia: Kalesa";
    const string Museo = "Museo ng Republika ng 1899 (Benjie Layug, 2015); ASEF culture360";
    const string WInipit = "Wikipedia: Inipit";
    const string WLuna = "Wikipedia: Antonio Luna";
    const string WNinay = "Wikipedia: Ninay; E. Matibag, Humanities Diliman";
    const string WPaterno = "Wikipedia: Pedro Paterno";
    const string WCongress = "Wikipedia: Malolos Congress (citing T. Agoncillo)";
    const string WRepublic = "Wikipedia: First Philippine Republic";
    const string WAguinaldo = "Wikipedia: Emilio Aguinaldo (born 22 March 1869)";
    const string WDelPilar = "Wikipedia: Marcelo H. del Pilar";
    const string Plaridel = "Philstar, 'Plaridel: shining example...' (2008); Wikipedia: Plaridel, Bulacan";
    const string WBahay = "Wikipedia: Bahay na bato";
    const string WCapiz = "Wikipedia: Capiz shell window; Windowpane oyster";

    static readonly Patch[] Patches =
    {
        new Patch { file = "Reel_Kalesa", chipShot = 2,
            captions = new[] {
                "The kalesa came with the Spanish in the 1700s. For two centuries it was how Filipinos got around.",
                "Small ones are karomata. Big six-seaters are karitela. In Cebu: tartanilla.",
                "WEH: Aguinaldo's own carriage from the Malolos Congress opening is still on display at the Barasoain museum.",
                "After World War II, cars took over. Today kalesas mostly carry tourists." },
            cites = new[] { WKalesa, WKalesa, Museo, WKalesa },
            chip = "Look for Aguinaldo's carriage at the Museo ng Republika ng 1899, Barasoain, Malolos.", chipCite = Museo },
        new Patch { file = "Reel_Inipit", chipShot = 2,
            captions = new[] {
                "'Inipit' means 'pressed in between': two soft sponge layers with a sweet filling.",
                "Malolos and Guiguinto, Bulacan, are known for it.",
                "WEH: the first mass-produced inipit came from a Bulacan brand, Lemon Square of Meycauayan.",
                "A Bulacan pasalubong you can still buy in Malolos today." },
            cites = new[] { WInipit, WInipit + "; Malolos City Government", WInipit, "Malolos City Government (maloloscity.gov.ph)" },
            chip = "Inipit is made of flour, milk, lard and sugar, with the filling pressed in between.", chipCite = WInipit },
        new Patch { file = "Reel_HeneralLuna", chipShot = 4,
            captions = new[] {
                "Antonio Luna was born in Binondo, Manila, in October 1866.",
                "Before the war he was a pharmacist and chemist, writing for La Solidaridad.",
                "WEH: in October 1898 he set up the Academia Militar in Malolos, the ancestor of today's PMA.",
                "He was killed in Cabanatuan on 5 June 1899.",
                "Historians still debate who was behind it." },
            cites = new[] { WLuna, WLuna, WLuna + "; A. Ocampo, 'PMA Foundation Day', Inquirer", WLuna, WLuna },
            chip = "He founded the newspaper La Independencia. First issue: 3 September 1898.", chipCite = WLuna },
        new Patch { file = "Reel_PedroPaterno", chipShot = 2,
            captions = new[] {
                "WEH: in 1885 Pedro Paterno wrote Ninay, the first novel by a Filipino, two years before Rizal's Noli.",
                "In 1897 he was the go-between for Aguinaldo and the Spanish: the Pact of Biak-na-Bato.",
                "In 1898 he became president of the Malolos Congress at Barasoain.",
                "He administered Aguinaldo's oath as President.",
                "Later he served as the Republic's prime minister." },
            cites = new[] { WNinay, WPaterno, WCongress, WRepublic, WPaterno },
            chip = "Ninay first came out in Spanish, in Madrid. English and Tagalog versions followed in 1907-08.", chipCite = "Wikipedia: Ninay" },
        new Patch { file = "Reel_PresidentialOutfit", chipShot = 3,
            captions = new[] {
                "23 January 1899: the First Philippine Republic was inaugurated at Barasoain, Malolos.",
                "WEH: Emilio Aguinaldo was only 29 when he took his oath.",
                "Pedro Paterno, president of the Congress, administered the oath.",
                "Aguinaldo lived until 1964, long enough to see independence in 1946." },
            cites = new[] { WRepublic, WAguinaldo, WRepublic, WAguinaldo },
            chip = "His carriage from the Congress opening is still at the Barasoain museum.", chipCite = Museo },
        new Patch { file = "Reel_CongressDelegates", chipShot = 3,
            captions = new[] {
                "Barasoain Church, Malolos, 15 September 1898.",
                "Aguinaldo opened the Revolutionary Congress here. Pedro Paterno became its president.",
                "Plot twist: most delegates weren't elected. War made voting impossible, so Aguinaldo appointed many.",
                "On 29 September 1898 it ratified the Declaration of Independence proclaimed in Kawit.",
                "Then it wrote the Malolos Constitution." },
            cites = new[] { WCongress, WCongress, WCongress, WCongress, WCongress },
            chip = "Only about 50 delegates came to the opening session.", chipCite = "Wikipedia: 1898 Philippine legislative election" },
        new Patch { file = "Reel_MarceloStatue", chipShot = 3,
            captions = new[] {
                "Look closer: Marcelo H. del Pilar, born in Bulakan, Bulacan.",
                "The scroll: he fought with a pen. His pen name was Plaridel.",
                "WEH: 'Plaridel' is an anagram of del Pilar, and a Bulacan town is named after it.",
                null, null },
            cites = new[] { WDelPilar, Plaridel, Plaridel, null, null },
            chip = "He co-founded Diariong Tagalog (1882), the first bilingual newspaper in the Philippines.", chipCite = WDelPilar },
        new Patch { file = "Reel_OldMalolosHouse", chipShot = 3,
            captions = new[] {
                "Stone below, timber above: the bahay na bato.",
                "The ground floor held storage and shops. The family lived upstairs.",
                "WEH: those windows aren't glass. They're shells of the windowpane oyster: capiz!",
                "Writers called it 'arquitectura mestiza': mixed architecture, half stone, half wood." },
            cites = new[] { WBahay, WBahay, WCapiz, WBahay },
            chip = "The shell is named after Capiz province, where it is abundant.", chipCite = "Wikipedia: Windowpane oyster" },
        // music-master showcases (Codex): title captions stay, a chip carries the trivia
        new Patch { file = "Reel_Katipunero", chipShot = 3,
            chip = "Before Malolos, Bulacan had another republic: Biak-na-Bato (Nov 1897, San Miguel). Its constitution was copied from Cuba's.",
            chipCite = "Wikipedia: Republic of Biak-na-Bato" },
        new Patch { file = "Reel_SingkabanOutfit", chipShot = 3,
            chip = "A singkaban arch is made by shaving bamboo into curls called kayas.",
            chipCite = "Inquirer (2015); kayas detail: Ronda Balita blog (2022)" },
        new Patch { file = "Reel_SingkabanPowerUp", chipShot = 2,
            chip = "Bulacan's Singkaban won Most Outstanding Festival in 2023.",
            chipCite = "Provincial Government of Bulacan (2023)" },
    };

    /// <summary>Singkaban parade street (ReelModels/singkaban_release_v02): performers dance fast (~140 bpm), heroes twirl
    /// every 4 beats, spectators bounce along. Shared with the v3 outfit reels on the same set.</summary>
    public static HeritageReelDefinition.Ambient[] ParadeDance() => new[]
    {
        new HeritageReelDefinition.Ambient { kind = HeritageReelDefinition.Ambient.Kind.Dance, resource = "HERO_Female_Performer,HERO_Male_Performer", travelTime = .43f, size = 1.1f, count = 4 },
        new HeritageReelDefinition.Ambient { kind = HeritageReelDefinition.Ambient.Kind.Dance, resource = "Parade_Female,Parade_Male", travelTime = .43f, size = 1f, count = 8 },
        new HeritageReelDefinition.Ambient { kind = HeritageReelDefinition.Ambient.Kind.Dance, resource = "Spectator", travelTime = .43f, size = .35f, count = 0 },
    };

    [MenuItem("Tools/Malolos Rush/Heritage Reels/Apply WOW Trivia Pass (captions + chips)")]
    public static void Apply()
    {
        System.IO.Directory.CreateDirectory(Backup);
        var log = new System.Text.StringBuilder();
        foreach (var p in Patches)
        {
            string path = Dir + p.file + ".asset";
            var d = AssetDatabase.LoadAssetAtPath<HeritageReelDefinition>(path);
            if (d == null) { log.AppendLine("MISSING " + p.file); continue; }
            if (!System.IO.File.Exists(Backup + p.file + ".asset")) System.IO.File.Copy(path, Backup + p.file + ".asset");
            Undo.RecordObject(d, "WOW trivia pass");
            int k = 0, changed = 0;
            if (p.captions != null)
                foreach (var s in d.shots)
                {
                    if (s == null || string.IsNullOrEmpty(s.caption)) continue;
                    if (k < p.captions.Length && p.captions[k] != null) { s.caption = p.captions[k]; s.cite = p.cites[k]; changed++; }
                    k++;
                }
            if (p.file == "Reel_PedroPaterno" && d.shots.Length > 0) d.shots[0].dateCard = "1885";   // matches the Ninay line
            if (p.file == "Reel_SingkabanPowerUp")   // 8 Nov: DON's Singkaban BGM (cut to 12.95 s) + a happy parade dance
            {
                d.musicTimeline = null; d.soundtrackDuration = 0; d.musicVolume = .45f;
                d.musicCues = new[] { new HeritageReelDefinition.MusicCue { shot = 1, at = 0, resource = "ReelMusic/Outfits12s/Singkaban_BGM_PowerUp_12_95s" } };
                d.ambient = new HeritageReelDefinition.Ambient[0];   // the set's own troupe dances (HeritageReelSingkabanDance)
            }
            if (p.file == "Reel_Inipit")   // 8 Nov: DON's "Inipit Bakery Waltz" (16 s, loops under the 17 s reel)
            {
                d.musicCues = new[] { new HeritageReelDefinition.MusicCue { shot = 1, at = 0, resource = "ReelMusic/Inipit/Inipit_Bakery_Waltz_16s" } };
                d.musicVolume = .4f;
            }
            if (p.file == "Reel_HeneralLuna" && d.shots.Length > 2) d.shots[2].dateCard = "OCTOBER 1898";   // Academia Militar line
            if (p.captions != null && k != p.captions.Length) log.AppendLine($"NOTE {p.file}: {k} captioned shots, plan had {p.captions.Length}");
            if (!string.IsNullOrEmpty(p.chip) && p.chipShot >= 1 && p.chipShot <= d.shots.Length)
            {
                var cs = d.shots[p.chipShot - 1];
                cs.chip = p.chip; cs.chipCite = p.chipCite; cs.chipAt = Mathf.Min(.6f, cs.duration * .2f);
            }
            EditorUtility.SetDirty(d);
            log.AppendLine($"{p.file}: {changed} captions, chip on shot {p.chipShot}");
        }
        AssetDatabase.SaveAssets();
        Debug.Log("WOW trivia pass applied:\n" + log);
    }
}
#endif
