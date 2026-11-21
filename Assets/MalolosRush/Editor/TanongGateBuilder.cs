#if UNITY_EDITOR
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 15 Nov 2026, gameplay pack 2. Builds Prefabs/TanongGate/Obs_TanongGate.prefab: three answer signs (Board0..2, each = Face + two posts + a TextMeshPro Label)
/// over the three lanes and one wide trigger box. Menu: Tools > Malolos Rush > Gameplay Pack 2 > Build Tanong Gate Prefab. Re-running rebuilds it in place (same GUID).
/// </summary>
public static class TanongGateBuilder
{
    const string Dir = "Assets/MalolosRush/Prefabs/TanongGate";
    const string PrefabPath = Dir + "/Obs_TanongGate.prefab";
    const string FontPath = "Assets/MalolosRush/UI/Fonts/BarlowCondensedExtraBold-SDF.asset";

    [MenuItem("Tools/Malolos Rush/Gameplay Pack 2/Build Tanong Gate Prefab")]
    public static GameObject Build()
    {
        Directory.CreateDirectory(Dir);
        // 15 Nov (DON: "bigger so I can read them, and match our game theme"): cream face, navy frame, gold strip, chunky Barlow text - the same palette as the menus
        var cream = Unlit("Gate_CreamU", new Color32(250, 244, 230, 255));   // 15 Nov (DON: "zoom a little and make the cards clear and bright"): the faces are Unlit, so haze and shade never dull them
        var faces = new[] { cream, cream, cream };
        var navy = Mat("Gate_Navy", new Color32(14, 22, 34, 255));
        var gold = Mat("Gate_Gold", new Color32(244, 196, 80, 255));
        var right = Unlit("Gate_RightU", new Color(.45f, .88f, .52f));
        var wrong = Unlit("Gate_WrongU", new Color(.93f, .45f, .45f));
        var post = Mat("Gate_Post", new Color(.2f, .24f, .34f));
        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);

        // 21 Nov (DON: "make the gates fancy, match our theme, elegant, maangas"): a Singkaban-style festival arch.
        // Each card: gold back plate, navy frame with a fake bevel (light gold top / dark gold bottom), gold hairline around the cream face,
        // gold diamond studs on the corners, a diamond crest on top, navy posts on gold plinths. Over the lanes: two navy pillars with gold
        // capitals and finials, a navy beam with gold trim, a raised crest plate "TANONG GATE", and a string of banderitas (one mesh, 6 colours).
        // Every trim is Unlit (bright, no lighting surprises); the frame, posts and columns stay Lit so the arch still sits in the world's light.
        var goldU = Unlit("Gate_GoldU", new Color32(244, 196, 80, 255));
        var goldLight = Unlit("Gate_GoldLightU", new Color32(255, 228, 150, 255));
        var goldDark = Unlit("Gate_GoldDarkU", new Color32(190, 132, 38, 255));
        var navyU = Unlit("Gate_NavyU", new Color32(18, 30, 52, 255));
        var root = new GameObject("Obs_TanongGate");
        const float cy = 3.25f;   // card centre height: bottom edge 2.3 m, clear of the runner's head
        for (int i = 0; i < 3; i++)
        {
            var board = new GameObject("Board" + i).transform;
            board.SetParent(root.transform, false);
            board.localPosition = new Vector3((i - 1) * 2.4f, 0f, 0f);   // moved to the real lane distance at runtime
            Part(board, "BackPlate", new Vector3(0f, cy, .09f), new Vector3(2.52f, 2.18f, .04f), goldU);
            Part(board, "Frame", new Vector3(0f, cy, .03f), new Vector3(2.34f, 2.0f, .1f), navy);
            Part(board, "BevelTop", new Vector3(0f, cy + .985f, -.03f), new Vector3(2.34f, .05f, .03f), goldLight);
            Part(board, "BevelBottom", new Vector3(0f, cy - .985f, -.03f), new Vector3(2.34f, .05f, .03f), goldDark);
            Part(board, "Face", new Vector3(0f, cy, -.03f), new Vector3(2.14f, 1.8f, .08f), faces[i]);
            Part(board, "Strip", new Vector3(0f, cy + .78f, -.08f), new Vector3(2.14f, .24f, .04f), gold);
            // gold hairline inside the cream edge, under the gold strip
            const float hw = 1.0f, ht = .035f;
            Part(board, "LineT", new Vector3(0f, cy + .62f, -.075f), new Vector3(hw * 2f, ht, .01f), goldU);
            Part(board, "LineB", new Vector3(0f, cy - .83f, -.075f), new Vector3(hw * 2f, ht, .01f), goldU);
            Part(board, "LineL", new Vector3(-hw, cy - .105f, -.075f), new Vector3(ht, 1.45f, .01f), goldU);
            Part(board, "LineR", new Vector3(hw, cy - .105f, -.075f), new Vector3(ht, 1.45f, .01f), goldU);
            for (int c = 0; c < 4; c++)
            {
                float sx = (c & 1) == 0 ? -1.12f : 1.12f, sy = c < 2 ? .95f : -.95f;
                Diamond(board, "Stud" + c, new Vector3(sx, cy + sy, -.06f), .2f, goldLight);
            }
            Diamond(board, "Crest", new Vector3(0f, cy + 1.1f, -.02f), .46f, goldU);
            Diamond(board, "CrestInner", new Vector3(0f, cy + 1.1f, -.06f), .28f, navyU);
            Diamond(board, "CrestDot", new Vector3(0f, cy + 1.1f, -.09f), .11f, goldLight);
            Part(board, "PostL", new Vector3(-1.0f, 1.15f, .03f), new Vector3(.14f, 2.3f, .14f), post);
            Part(board, "PostR", new Vector3(1.0f, 1.15f, .03f), new Vector3(.14f, 2.3f, .14f), post);
            Part(board, "PlinthL", new Vector3(-1.0f, .11f, .03f), new Vector3(.26f, .22f, .26f), goldDark);
            Part(board, "PlinthR", new Vector3(1.0f, .11f, .03f), new Vector3(.26f, .22f, .26f), goldDark);
            Part(board, "CollarL", new Vector3(-1.0f, 2.2f, .03f), new Vector3(.2f, .08f, .2f), goldU);
            Part(board, "CollarR", new Vector3(1.0f, 2.2f, .03f), new Vector3(.2f, .08f, .2f), goldU);
            var lab = new GameObject("Label"); lab.transform.SetParent(board, false);
            lab.transform.localPosition = new Vector3(0f, cy - .1f, -.11f);
            var t = lab.AddComponent<TextMeshPro>();
            if (font != null) t.font = font;
            t.text = "Answer"; t.alignment = TextAlignmentOptions.Center; t.color = new Color32(18, 30, 52, 255); t.fontStyle = FontStyles.Bold;
            t.enableAutoSizing = true; t.fontSizeMin = 2.5f; t.fontSizeMax = 7f; t.textWrappingMode = TextWrappingModes.Normal;
            t.rectTransform.sizeDelta = new Vector2(1.9f, 1.3f);
        }

        // ---- the arch (TanongGate.OnEnable moves the pillars to the real lane distance and stretches the beam)
        var arch = new GameObject("Arch").transform; arch.SetParent(root.transform, false);
        const float beamY = 5.25f, pillarX = ArchPillarX;   // beam above a card zoomed to 115% (card top 4.89 m)
        for (int side = 0; side < 2; side++)
        {
            var pil = new GameObject(side == 0 ? "PillarL" : "PillarR").transform; pil.SetParent(arch, false);
            pil.localPosition = new Vector3(side == 0 ? -pillarX : pillarX, 0f, 0f);
            Part(pil, "Base", new Vector3(0f, .2f, .05f), new Vector3(.62f, .4f, .62f), goldDark);
            Part(pil, "Column", new Vector3(0f, beamY * .5f, .05f), new Vector3(.4f, beamY, .4f), navy);
            Part(pil, "RingLow", new Vector3(0f, 1.2f, .05f), new Vector3(.46f, .08f, .46f), goldU);
            Part(pil, "RingHigh", new Vector3(0f, beamY - .55f, .05f), new Vector3(.46f, .08f, .46f), goldU);
            Part(pil, "Capital", new Vector3(0f, beamY + .3f, .05f), new Vector3(.62f, .2f, .62f), goldU);
            Part(pil, "Finial", new Vector3(0f, beamY + .62f, .05f), new Vector3(.36f, .36f, .36f), goldLight, PrimitiveType.Sphere);
            Diamond(pil, "Spike", new Vector3(0f, beamY + .95f, .05f), .22f, goldU);
        }
        var beam = new GameObject("Beam").transform; beam.SetParent(arch, false);
        float beamW = pillarX * 2f;
        Part(beam, "Body", new Vector3(0f, beamY, .05f), new Vector3(beamW, .42f, .24f), navy);
        Part(beam, "TrimTop", new Vector3(0f, beamY + .23f, -.08f), new Vector3(beamW, .06f, .04f), goldLight);
        Part(beam, "TrimMid", new Vector3(0f, beamY, -.08f), new Vector3(beamW, .03f, .02f), goldU);
        Part(beam, "TrimBottom", new Vector3(0f, beamY - .23f, -.08f), new Vector3(beamW, .06f, .04f), goldDark);
        var flags = new GameObject("Banderitas"); flags.transform.SetParent(beam, false);
        flags.AddComponent<MeshFilter>().sharedMesh = Pennants(beamW, beamY - .26f);
        var fr = flags.AddComponent<MeshRenderer>(); fr.sharedMaterials = PennantMaterials();
        fr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; fr.receiveShadows = false;
        // title plate in the middle of the beam (not stretched)
        var crest = new GameObject("TitleCrest").transform; crest.SetParent(arch, false);
        crest.localPosition = new Vector3(0f, beamY + .35f, -.12f);
        Part(crest, "Gold", Vector3.zero, new Vector3(3.3f, .86f, .06f), goldU);
        Part(crest, "Navy", new Vector3(0f, 0f, -.04f), new Vector3(3.12f, .7f, .04f), navyU);
        Diamond(crest, "TipL", new Vector3(-1.72f, 0f, -.01f), .5f, goldU);
        Diamond(crest, "TipR", new Vector3(1.72f, 0f, -.01f), .5f, goldU);
        Diamond(crest, "Top", new Vector3(0f, .5f, -.01f), .36f, goldLight);
        var tl = new GameObject("Title"); tl.transform.SetParent(crest, false); tl.transform.localPosition = new Vector3(0f, -.02f, -.08f);
        var tt = tl.AddComponent<TextMeshPro>();
        if (font != null) tt.font = font;
        tt.text = "TANONG GATE"; tt.alignment = TextAlignmentOptions.Center; tt.color = new Color32(244, 196, 80, 255);
        tt.characterSpacing = 6f; tt.enableAutoSizing = true; tt.fontSizeMin = 2f; tt.fontSizeMax = 5.5f; tt.textWrappingMode = TextWrappingModes.NoWrap;
        tt.rectTransform.sizeDelta = new Vector2(2.9f, .6f);

        var box = root.AddComponent<BoxCollider>();
        box.isTrigger = true; box.center = new Vector3(0f, 2.2f, 0f); box.size = new Vector3(8.6f, 4.6f, 1.4f);
        var gate = root.AddComponent<TanongGate>();
        var so = new SerializedObject(gate);
        so.FindProperty("rightMaterial").objectReferenceValue = right;
        so.FindProperty("wrongMaterial").objectReferenceValue = wrong;
        so.ApplyModifiedPropertiesWithoutUndo();

        var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        Object.DestroyImmediate(root);
        AssetDatabase.SaveAssets();
        Debug.Log("[TanongGate] Built " + PrefabPath + (font == null ? " (font missing: default used)" : ""));
        return prefab;
    }

    /// <summary>Pillar distance from the centre at the builder's 2.4 m lanes; TanongGate moves it with the real lane distance.</summary>
    public const float ArchPillarX = 2.4f + 1.5f;

    static Transform Diamond(Transform parent, string name, Vector3 pos, float size, Material mat)
    {
        var d = Part(parent, name, pos, new Vector3(size * .7071f, size * .7071f, .03f), mat);
        d.localRotation = Quaternion.Euler(0f, 0f, 45f);
        return d;
    }

    static readonly Color32[] FlagColours =
    {
        new Color32(237, 28, 36, 255), new Color32(255, 201, 14, 255), new Color32(0, 162, 232, 255),
        new Color32(34, 177, 76, 255), new Color32(255, 105, 180, 255), new Color32(250, 244, 230, 255),
    };

    static Material[] PennantMaterials()
    {
        var m = new Material[FlagColours.Length];
        for (int i = 0; i < m.Length; i++) m[i] = Unlit("Gate_Flag" + i + "U", FlagColours[i]);
        return m;
    }

    /// <summary>One mesh of triangle flags hanging under the beam, wound both ways (no culling issue), one submesh per colour.</summary>
    static Mesh Pennants(float width, float y)
    {
        string path = Dir + "/Gate_Banderitas.asset";
        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        bool isNew = mesh == null;
        if (isNew) mesh = new Mesh { name = "Gate_Banderitas" }; else mesh.Clear();
        var v = new System.Collections.Generic.List<Vector3>();
        var tris = new System.Collections.Generic.List<int>[FlagColours.Length];
        for (int i = 0; i < tris.Length; i++) tris[i] = new System.Collections.Generic.List<int>();
        const float w = .34f, h = .38f, gap = .06f;
        int n = Mathf.FloorToInt((width - .5f) / (w + gap));
        float x0 = -(n - 1) * (w + gap) * .5f;
        for (int k = 0; k < n; k++)
        {
            float x = x0 + k * (w + gap), z = -.16f;
            int b = v.Count;
            v.Add(new Vector3(x - w * .5f, y, z)); v.Add(new Vector3(x + w * .5f, y, z)); v.Add(new Vector3(x, y - h, z));
            var t = tris[k % FlagColours.Length];
            t.Add(b); t.Add(b + 1); t.Add(b + 2); t.Add(b); t.Add(b + 2); t.Add(b + 1);
        }
        mesh.SetVertices(v);
        mesh.subMeshCount = tris.Length;
        for (int i = 0; i < tris.Length; i++) mesh.SetTriangles(tris[i], i);
        mesh.RecalculateNormals(); mesh.RecalculateBounds();
        if (isNew) AssetDatabase.CreateAsset(mesh, path); else EditorUtility.SetDirty(mesh);
        return mesh;
    }

    static Transform Part(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat, PrimitiveType shape = PrimitiveType.Cube)
    {
        var go = GameObject.CreatePrimitive(shape);
        go.name = name;
        Object.DestroyImmediate(go.GetComponent<Collider>());   // nothing solid: the runner passes between the posts
        go.transform.SetParent(parent, false); go.transform.localPosition = pos; go.transform.localScale = scale;
        var r = go.GetComponent<Renderer>(); r.sharedMaterial = mat;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
        return go.transform;
    }

    static Material Unlit(string name, Color c)
    {
        string path = Dir + "/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m != null) return m;
        var shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (shader == null) return Mat(name, c);
        m = new Material(shader); m.SetColor("_BaseColor", c); m.color = c;
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    static Material Mat(string name, Color c)
    {
        string path = Dir + "/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m != null) return m;
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Universal Render Pipeline/Simple Lit");
        m = new Material(shader);
        m.SetColor("_BaseColor", c); m.color = c;
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", .15f);
        AssetDatabase.CreateAsset(m, path);
        return m;
    }
}
#endif
