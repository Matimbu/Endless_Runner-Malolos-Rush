using UnityEditor;
using UnityEngine;

/// <summary>Women of Malolos polish: stand-in figures walking to the school, a petition table, 5 shots. Only shots/actors/sources change.</summary>
public static class HeritageReelWomenPolish
{
    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    static HeritageReelDefinition.Shot K(string preset, float dur, Vector3 cf, Vector3 ct, Vector3 lf, Vector3 lt, float fov, string date, string cap, Color tint, float orbit = 0f)
        => new HeritageReelDefinition.Shot { preset = preset, duration = dur, camFrom = cf, camTo = ct, lookFrom = lf, lookTo = lt, fov = fov, historic = true, dateCard = date, caption = cap, tint = tint, orbitDegrees = orbit };

    [MenuItem("Tools/Malolos Rush/Heritage Reels/Polish Women of Malolos")]
    public static void Apply()
    {
        var d = AssetDatabase.LoadAssetAtPath<HeritageReelDefinition>("Assets/MalolosRush/UI/Resources/HeritageReels/Reel_WomenOfMalolos.asset");
        if (d == null) return;
        var lamp = new Color(.95f, .6f, .2f, .24f); var paper = new Color(.55f, .42f, .22f, .24f); var gold = new Color(.95f, .72f, .25f, .22f); var dusk = new Color(.30f, .20f, .35f, .24f);
        var acts = new System.Collections.Generic.List<HeritageReelDefinition.Actor>();
        Color[] skirts = { new Color(.55f, .15f, .2f), new Color(.2f, .3f, .5f), new Color(.35f, .45f, .25f), new Color(.5f, .35f, .55f), new Color(.6f, .4f, .15f) };
        for (int i = 0; i < 9; i++)
        {
            float row = i % 3, col = i / 3;
            acts.Add(new HeritageReelDefinition.Actor { label = "Woman_StandIn_" + i, pos = V(-4f + col * 3.2f + row * .6f, 0, 22f + row * 2.2f), yaw = 180, scale = .96f,
                walk = V(0, 0, -1.1f), coat = new Color(.92f, .9f, .84f), accent = skirts[i % skirts.Length], skin = new Color(.78f, .55f, .38f) });
        }
        acts.Add(new HeritageReelDefinition.Actor { label = "Petition_Table", pos = V(0, 0, 11f), yaw = 0, desk = true });
        d.actors = acts.ToArray();
        d.actorsAlwaysVisible = false;
        d.cinematic = true;
        const float W = 30f;
        d.shots = new[]
        {
            K("WideEstablish", 5f, V(8, 3.6f, 46), V(3, 4.2f, 36), V(0, 3, 10), V(0, 3, 14), 50, "DECEMBER 1888", "Women of Malolos petitioned Governor-General Weyler for a night school to study Spanish.", lamp),
            K("SideTracking", 4.5f, V(-9, 1.6f, 30), V(7, 1.6f, 30), V(-4, 1.5f, 17), V(4, 1.5f, 17), 44, "", "Alberta Uitangcoy and Basilia Tantoco were among their leaders.", paper),
            K("OverShoulder", 4.5f, V(3, 2.2f, 27), V(1.5f, 1.8f, 20), V(0, 1.4f, 12), V(0, 1.3f, 11), 38, "1889", "Permission came with conditions: they paid for it, and classes were held in the daytime.", lamp),
            K("DetailCloseUp", 4.5f, V(-3.5f, 2f, 17), V(3.5f, 2f, 17), V(0, 1.2f, 11.5f), V(0, 1.2f, 11.5f), 34, "FEBRUARY 1889", "Jose Rizal wrote a letter praising their courage.", gold),
            K("Pullback", 4.5f, V(0, W * .12f, W * .8f), V(0, W * .35f, W * 1.9f), V(0, W * .15f, 0), V(0, W * .15f, 0), 50, "", "The school reportedly ran for only about three months.", dusk),
        };
        EditorUtility.SetDirty(d); AssetDatabase.SaveAssets();
        Debug.Log("Women polish: " + d.TotalDuration + " s, playable=" + d.IsPlayable);
    }
}
