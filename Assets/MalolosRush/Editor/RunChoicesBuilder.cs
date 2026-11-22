using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 21 Nov 2026: builds Resources/Choice/Obs_Sorpresa, Obs_GateBilis and Obs_GateIngat (see RunChoices.cs).
/// Signs and box faces use unlit materials so they read bright from far away (the Tanong Gate look). Re-running keeps the GUIDs.
/// </summary>
public static class RunChoicesBuilder
{
    const string MatDir = "Assets/MalolosRush/Prefabs/Choice";
    const string Dir = "Assets/MalolosRush/Resources/Choice";

    [MenuItem("Malolos Rush/Gameplay/Build Run Choices (Sorpresa, Bilis, Ingat)")]
    public static void Build()
    {
        Directory.CreateDirectory(MatDir); Directory.CreateDirectory(Dir);
        var font = MalolosUI.TitleFont;
        var gold = Unlit("Choice_Gold", new Color(1f, .78f, .2f));
        var navy = Unlit("Choice_Navy", new Color32(20, 34, 66, 255));

        // ---- Sorpresa: a red gift box with gold ribbons, a bow and a big "?" above it
        {
            var root = new GameObject("Obs_Sorpresa");
            var vis = new GameObject("Visual").transform; vis.SetParent(root.transform, false);
            var red = Lit("Choice_GiftRed", new Color(.9f, .12f, .2f));
            var goldLit = Lit("Choice_GiftGold", new Color(1f, .8f, .2f));
            Part(vis, "Box", new Vector3(0f, 0f, 0f), new Vector3(.9f, .8f, .9f), red);
            Part(vis, "Lid", new Vector3(0f, .45f, 0f), new Vector3(1f, .16f, 1f), red);
            Part(vis, "RibbonA", Vector3.zero, new Vector3(.96f, .86f, .2f), goldLit);
            Part(vis, "RibbonB", Vector3.zero, new Vector3(.2f, .86f, .96f), goldLit);
            Part(vis, "LidRibbonA", new Vector3(0f, .45f, 0f), new Vector3(1.04f, .18f, .2f), goldLit);
            Part(vis, "LidRibbonB", new Vector3(0f, .45f, 0f), new Vector3(.2f, .18f, 1.04f), goldLit);
            Part(vis, "BowL", new Vector3(-.17f, .62f, 0f), new Vector3(.34f, .22f, .1f), goldLit, Quaternion.Euler(0f, 0f, 30f));
            Part(vis, "BowR", new Vector3(.17f, .62f, 0f), new Vector3(.34f, .22f, .1f), goldLit, Quaternion.Euler(0f, 0f, -30f));
            var q = Text(root.transform, "Question", "?", font, new Color(1f, .85f, .2f), new Vector3(0f, 1.35f, 0f), new Vector2(1.2f, 1.2f), 9f);
            Outline(q, font, .25f);
            var col = root.AddComponent<SphereCollider>(); col.isTrigger = true; col.radius = .9f;
            root.AddComponent<SorpresaBox>();
            Save(root, "Obs_Sorpresa");
        }

        // ---- the two arches: posts, a beam, a big sign facing the runner, a coloured stripe on the road
        Gate("Obs_GateBilis", ChoiceGate.Kind.Bilis, "BILIS!", "x2 COINS  10s", new Color(.95f, .32f, .12f), new Color(1f, .86f, .2f), font, gold, navy);
        Gate("Obs_GateIngat", ChoiceGate.Kind.Ingat, "INGAT", "+ SHIELD", new Color(.12f, .62f, .38f), Color.white, font, gold, navy);
        AssetDatabase.SaveAssets();
        Debug.Log("[RunChoices] built Sorpresa, Bilis and Ingat");
    }

    static void Gate(string name, ChoiceGate.Kind kind, string title, string sub, Color face, Color text, TMP_FontAsset font, Material gold, Material navy)
    {
        var root = new GameObject(name);
        const float Up = 2.2f;   // 22 Nov: the sign sits above the follow camera (at 3 m the camera went through it and it filled the screen)
        var faceMat = Unlit("Choice_" + kind + "Face", face);
        var stripe = Unlit("Choice_" + kind + "Stripe", Color.Lerp(face, Color.white, .15f));
        foreach (float x in new[] { -1.3f, 1.3f })
        {
            Part(root.transform, "Post", new Vector3(x, (3.6f + Up) * .5f, 0f), new Vector3(.22f, 3.6f + Up, .22f), navy);
            Part(root.transform, "PostCap", new Vector3(x, 3.72f + Up, 0f), new Vector3(.34f, .2f, .34f), gold);
            Part(root.transform, "PostFoot", new Vector3(x, .1f, 0f), new Vector3(.36f, .2f, .36f), gold);
        }
        Part(root.transform, "Beam", new Vector3(0f, 3.6f + Up, 0f), new Vector3(2.8f, .2f, .22f), gold);
        Part(root.transform, "SignBack", new Vector3(0f, 3.0f + Up, 0f), new Vector3(2.5f, 1.2f, .08f), gold);
        Part(root.transform, "Sign", new Vector3(0f, 3.0f + Up, -.03f), new Vector3(2.36f, 1.06f, .06f), faceMat);
        var t = Text(root.transform, "Title", title, font, text, new Vector3(0f, 3.14f + Up, -.08f), new Vector2(2.2f, .7f), 6f);
        Outline(t, font, .2f);
        Text(root.transform, "Sub", sub, font, Color.white, new Vector3(0f, 2.68f + Up, -.08f), new Vector2(2.2f, .34f), 2.6f);
        Part(root.transform, "Stripe", new Vector3(0f, .03f, -2f), new Vector3(2.2f, .02f, 6f), stripe);
        var col = root.AddComponent<BoxCollider>(); col.isTrigger = true; col.center = new Vector3(0f, 1.4f, 0f); col.size = new Vector3(2.2f, 2.8f, 1.2f);
        root.AddComponent<ChoiceGate>().kind = kind;
        Save(root, name);
    }

    static TextMeshPro Text(Transform parent, string name, string s, TMP_FontAsset font, Color c, Vector3 pos, Vector2 size, float fontSize)
    {
        var g = new GameObject(name); g.transform.SetParent(parent, false); g.transform.localPosition = pos;
        var t = g.AddComponent<TextMeshPro>();
        if (font != null) t.font = font;
        t.text = s; t.color = c; t.alignment = TextAlignmentOptions.Center; t.fontStyle = FontStyles.Bold;
        t.enableAutoSizing = true; t.fontSizeMin = 1f; t.fontSizeMax = fontSize; t.textWrappingMode = TextWrappingModes.NoWrap;
        t.rectTransform.sizeDelta = size;
        return t;
    }

    /// <summary>A saved outline material (setting outlineWidth on a TextMeshPro in edit mode makes an unsaved copy that a prefab cannot keep).</summary>
    static void Outline(TextMeshPro t, TMP_FontAsset font, float width)
    {
        if (font == null) return;
        string path = MatDir + "/Choice_TextOutline" + Mathf.RoundToInt(width * 100f) + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(font.material); AssetDatabase.CreateAsset(m, path); }
        m.SetFloat(ShaderUtilities.ID_OutlineWidth, width);
        m.SetColor(ShaderUtilities.ID_OutlineColor, new Color32(20, 34, 66, 255));
        m.EnableKeyword(ShaderUtilities.Keyword_Outline);
        EditorUtility.SetDirty(m);
        t.fontSharedMaterial = m;
    }

    static void Part(Transform parent, string name, Vector3 pos, Vector3 scale, Material m, Quaternion? rot = null)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Cube); g.name = name;
        Object.DestroyImmediate(g.GetComponent<Collider>());
        g.transform.SetParent(parent, false); g.transform.localPosition = pos; g.transform.localScale = scale;
        if (rot.HasValue) g.transform.localRotation = rot.Value;
        var r = g.GetComponent<Renderer>(); r.sharedMaterial = m;
    }

    static void Save(GameObject root, string name)
    {
        PrefabUtility.SaveAsPrefabAsset(root, Dir + "/" + name + ".prefab");
        Object.DestroyImmediate(root);
    }

    static Material Unlit(string name, Color c) => MakeMat(name, c, "Universal Render Pipeline/Unlit");
    static Material Lit(string name, Color c) => MakeMat(name, c, "Universal Render Pipeline/Lit");

    static Material MakeMat(string name, Color c, string shader)
    {
        string path = MatDir + "/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(Shader.Find(shader)); AssetDatabase.CreateAsset(m, path); }
        m.SetColor("_BaseColor", c);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", .35f);
        EditorUtility.SetDirty(m);
        return m;
    }
}
