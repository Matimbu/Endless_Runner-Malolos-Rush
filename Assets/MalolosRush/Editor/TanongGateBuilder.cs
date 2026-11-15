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

        var root = new GameObject("Obs_TanongGate");
        for (int i = 0; i < 3; i++)
        {
            var board = new GameObject("Board" + i).transform;
            board.SetParent(root.transform, false);
            board.localPosition = new Vector3((i - 1) * 2.4f, 0f, 0f);   // moved to the real lane distance at runtime
            const float cy = 3.25f;   // board centre height: bottom edge 2.3 m, clear of the runner's head
            Part(board, "Frame", new Vector3(0f, cy, .03f), new Vector3(2.34f, 2.0f, .1f), navy);
            Part(board, "Face", new Vector3(0f, cy, -.03f), new Vector3(2.14f, 1.8f, .08f), faces[i]);
            Part(board, "Strip", new Vector3(0f, cy + .78f, -.08f), new Vector3(2.14f, .24f, .04f), gold);
            Part(board, "PostL", new Vector3(-1.0f, 1.15f, .03f), new Vector3(.14f, 2.3f, .14f), post);
            Part(board, "PostR", new Vector3(1.0f, 1.15f, .03f), new Vector3(.14f, 2.3f, .14f), post);
            var lab = new GameObject("Label"); lab.transform.SetParent(board, false);
            lab.transform.localPosition = new Vector3(0f, cy - .1f, -.11f);
            var t = lab.AddComponent<TextMeshPro>();
            if (font != null) t.font = font;
            t.text = "Answer"; t.alignment = TextAlignmentOptions.Center; t.color = new Color32(40, 40, 40, 255); t.fontStyle = FontStyles.Bold;
            t.enableAutoSizing = true; t.fontSizeMin = 2.5f; t.fontSizeMax = 7f; t.textWrappingMode = TextWrappingModes.Normal;
            t.rectTransform.sizeDelta = new Vector2(2.0f, 1.35f);
        }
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

    static Transform Part(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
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
