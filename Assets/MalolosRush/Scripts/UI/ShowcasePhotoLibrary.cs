using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 15 Nov 2026 (DON): the landmark showcase is PHOTOGRAPHY, not a reel. After a showcase, a PHOTOS button opens a polaroid album of that
/// landmark: pre-rendered stills (Resources/ShowcasePhotos/&lt;key&gt;_&lt;n&gt;.png, made by Editor/ShowcasePhotoRenderer.cs). Each polaroid FLIPS
/// on tap to show its own fact and source on the back (DON: "we need to be interactive for the photos").
/// Facts here come ONLY from docs/REELS_LANDMARK_RESEARCH.md items marked OK. Anything marked CHECK stays out until verified.
/// To add a landmark: render its photos, then add one Set below (one fact + source per photo).
/// </summary>
public static class ShowcasePhotoLibrary
{
    public struct Photo
    {
        public string label, fact, source, clue; public bool portrait;
        /// <summary>clue = how the PUZZLE describes this photo ("the round window up close"), without giving away its label.</summary>
        public Photo(string label, string fact, string source, string clue, bool portrait = false) { this.label = label; this.fact = fact; this.source = source; this.clue = clue; this.portrait = portrait; }
    }
    /// <summary>A trivia question. The first answer is always the right one in the data; the album shuffles them when it asks.</summary>
    public struct Quiz
    {
        public string question; public string[] answers; public string source;
        public Quiz(string question, string source, params string[] answers) { this.question = question; this.source = source; this.answers = answers; }
    }
    public class Set
    {
        public string landmark, key, tagline;
        public Photo[] photos;
        public int? jigsawPhotoIndex;
        public Quiz[] quiz;
        /// <summary>30 Nov 2026: photo credit per photo (real photos from Wikimedia Commons; free licences that need the author named).</summary>
        public string[] credits;
        public string Credit(int i) => credits != null && i >= 0 && i < credits.Length ? credits[i] : null;
        public Sprite Load(int i) => Resources.Load<Sprite>("ShowcasePhotos/" + key + "_" + (i + 1));
    }

    static readonly Dictionary<string, Set> sets = new Dictionary<string, Set>
    {
        ["Barasoain Church"] = new Set
        {
            landmark = "Barasoain Church", key = "barasoain", tagline = "Cradle of Democracy in the East",
            jigsawPhotoIndex = 0,
            // 30 Nov 2026 (DON: "make it more HD", real life): real photos from Wikimedia Commons, cropped (see docs/CREDITS_PHOTOS.md)
            credits = new[]
            {
                "Photo: LMP 2001 / Wikimedia Commons, CC BY-SA 4.0",
                "Photo: Patrickroque01 / Wikimedia Commons, CC BY-SA 4.0",
                "Photo (crop): LMP 2001 / Wikimedia Commons, CC BY-SA 4.0",
                "Photo: Ramon FVelasquez / Wikimedia Commons, CC BY-SA 3.0",
                "Photo: Patrickroque01 / Wikimedia Commons, CC BY-SA 4.0",
                "Photo: Ralff Nestor Nacor / Wikimedia Commons, CC BY-SA 4.0",
            },
            photos = new[]
            {
                new Photo("The facade", "This facade was once pictured on the 200-peso bill.", "Wikipedia: Barasoain Church", "the front of the church, seen straight on"),
                new Photo("From the plaza", "The Malolos Congress first met inside this church on 15 September 1898.", "barasoainchurch.org; Wikipedia: Malolos Congress", "the church seen across the wide plaza"),
                new Photo("The rose window", "A stone church (1870s) and a nipa chapel (1884) burned here before today's church went up in 1885-1888.", "Wikipedia: Barasoain Church (citing parish history)", "the round window, up close"),
                new Photo("The convent arcade", "On 19 October 1898 the Republic opened a university, run by Filipinos, in the Barasoain convent.", "Wikipedia: Universidad Literaria de Filipinas; Ongkingco 2008", "the long row of arches beside the church"),
                new Photo("From above", "On 23 January 1899, Emilio Aguinaldo took his oath as President of the First Philippine Republic here.", "Wikipedia: Barasoain Church; barasoainchurch.org", "the whole plaza, seen from the sky"),
                new Photo("The bell tower", "The name comes from Barasoain, a town in Navarre, Spain.", "Wikipedia: Barasoain Church", "the tall tower with the bells", true),
            },
            quiz = new[]
            {
                new Quiz("When did the Malolos Congress first meet at Barasoain?", "barasoainchurch.org; Wikipedia: Malolos Congress", "15 September 1898", "23 January 1899", "19 October 1898"),
                new Quiz("Who took the oath as President of the First Philippine Republic at Barasoain?", "Wikipedia: Barasoain Church; barasoainchurch.org", "Emilio Aguinaldo", "Apolinario Mabini", "Antonio Luna"),
                new Quiz("Barasoain Church is named after a town in which country?", "Wikipedia: Barasoain Church", "Spain", "Mexico", "Portugal"),
                new Quiz("What did the Republic open in the Barasoain convent on 19 October 1898?", "Wikipedia: Universidad Literaria de Filipinas", "A university", "A hospital", "A market"),
                new Quiz("Which Philippine bill once showed Barasoain's facade?", "Wikipedia: Barasoain Church", "The 200-peso bill", "The 20-peso bill", "The 1000-peso bill"),
            },
        },
    };

    public static bool TryGet(string landmark, out Set set) => sets.TryGetValue(landmark ?? "", out set) && set.Load(0) != null;
}
