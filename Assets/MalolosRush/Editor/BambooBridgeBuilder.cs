using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 21 Nov 2026: builds Resources/Bridge/Obs_BambooBridge.prefab, the shortcut walkway (see BambooBridge.cs).
/// Bamboo poles, posts with dark nodes, rails, cross ties and banderitas are generated from primitives and combined into one mesh per
/// material (4 renderers in all); only the ramp and the two deck pieces have colliders. Re-running keeps the prefab GUID.
/// </summary>
public static class BambooBridgeBuilder
{
    const string MatDir = "Assets/MalolosRush/Prefabs/BambooBridge";
    const string PrefabDir = "Assets/MalolosRush/Resources/Bridge";
    const string PrefabPath = PrefabDir + "/Obs_BambooBridge.prefab";

    [MenuItem("Malolos Rush/Gameplay/Build Bamboo Bridge")]
    public static void Build()
    {
        Directory.CreateDirectory(MatDir); Directory.CreateDirectory(PrefabDir);
        var bamboo = Mat("Bamboo_Light", new Color(.80f, .68f, .38f), .25f);
        var dark = Mat("Bamboo_Node", new Color(.42f, .36f, .16f), .15f);
        var flagA = Mat("Bamboo_FlagRed", new Color(.93f, .16f, .18f), .3f);
        var flagB = Mat("Bamboo_FlagYellow", new Color(1f, .8f, .1f), .3f);
        var flagC = Mat("Bamboo_FlagBlue", new Color(.1f, .5f, .95f), .3f);

        var parts = new Dictionary<Material, List<CombineInstance>>();
        var temp = new GameObject("tmp").transform;
        void Add(PrimitiveType shape, Vector3 pos, Quaternion rot, Vector3 scale, Material m)
        {
            var g = GameObject.CreatePrimitive(shape); g.transform.SetParent(temp, false);
            g.transform.localPosition = pos; g.transform.localRotation = rot; g.transform.localScale = scale;
            if (!parts.TryGetValue(m, out var list)) parts[m] = list = new List<CombineInstance>();
            list.Add(new CombineInstance { mesh = g.GetComponent<MeshFilter>().sharedMesh, transform = g.transform.localToWorldMatrix });
        }
        Quaternion along = Quaternion.Euler(90f, 0f, 0f), across = Quaternion.Euler(0f, 0f, 90f);
        float H = BambooBridge.DeckHeight, R = BambooBridge.RampLength, L = BambooBridge.Length;
        float rampAngle = Mathf.Atan2(H, R) * Mathf.Rad2Deg, rampLen = Mathf.Sqrt(H * H + R * R);
        // deck: five long poles side by side (two pieces around the gap), ramp poles on the slope
        for (int i = 0; i < 5; i++)
        {
            float x = -.88f + i * .44f;
            void Pole(float z0, float z1) { float len = z1 - z0; Add(PrimitiveType.Cylinder, new Vector3(x, H - .2f, (z0 + z1) * .5f), along, new Vector3(.42f, len * .5f, .42f), bamboo); }
            Pole(R, BambooBridge.GapFrom); Pole(BambooBridge.GapTo, L);
            Add(PrimitiveType.Cylinder, new Vector3(x, H * .5f - .2f, R * .5f), Quaternion.Euler(90f - rampAngle, 0f, 0f), new Vector3(.42f, rampLen * .5f, .42f), bamboo);
        }
        // cross ties under the deck and the ramp
        for (float z = R; z <= L; z += 3f) if (z < BambooBridge.GapFrom || z > BambooBridge.GapTo) Add(PrimitiveType.Cylinder, new Vector3(0f, H - .45f, z), across, new Vector3(.26f, 1.25f, .26f), dark);
        for (float z = 1.5f; z < R; z += 2.5f) Add(PrimitiveType.Cylinder, new Vector3(0f, BambooBridge.HeightAt(z) - .45f, z), across, new Vector3(.26f, 1.25f, .26f), dark);
        // posts on both edges with dark nodes, from the ground up to the rail
        foreach (float side in new[] { -1.2f, 1.2f })
        {
            for (float z = R; z <= L + .01f; z += 6f)
            {
                Add(PrimitiveType.Cylinder, new Vector3(side, (H + 1f) * .5f, z), Quaternion.identity, new Vector3(.24f, (H + 1f) * .5f, .24f), bamboo);
                for (float y = .5f; y < H + 1f; y += .7f) Add(PrimitiveType.Cylinder, new Vector3(side, y, z), Quaternion.identity, new Vector3(.3f, .04f, .3f), dark);
            }
            // rails: one along the deck, one up the ramp
            Add(PrimitiveType.Cylinder, new Vector3(side, H + 1f, (R + L) * .5f), along, new Vector3(.16f, (L - R) * .5f, .16f), bamboo);
            Add(PrimitiveType.Cylinder, new Vector3(side, H * .5f + 1f, R * .5f), Quaternion.Euler(90f - rampAngle, 0f, 0f), new Vector3(.16f, rampLen * .5f, .16f), bamboo);
            // banderitas: little diamonds hanging under the rail, festival colours
            var flags = new[] { flagA, flagB, flagC };
            int k = 0;
            for (float z = R + .75f; z < L; z += 1.5f, k++)
                Add(PrimitiveType.Cube, new Vector3(side, H + .72f, z), Quaternion.Euler(0f, 90f, 45f), new Vector3(.34f, .34f, .02f), flags[k % 3]);
        }

        // 22 Nov (DON: "make that gap obvious that it needs a jump, and falling in = crash"): red/white warning stripes on the deck at both
        // edges of the gap, red-lit gap edges, and a striped warning post on each rail just before it (the TALON! signs are added below).
        var warnRed = Mat("Bridge_WarnRed", new Color(.95f, .12f, .12f), .4f, true);
        var warnWhite = Mat("Bridge_WarnWhite", new Color(1f, .97f, .9f), .4f, true);
        float g0 = BambooBridge.GapFrom, g1 = BambooBridge.GapTo;
        for (int i = 0; i < 4; i++)
        {
            Add(PrimitiveType.Cube, new Vector3(0f, H + .02f, g0 - .25f - i * .5f), Quaternion.identity, new Vector3(2.25f, .05f, .5f), i % 2 == 0 ? warnRed : warnWhite);
            Add(PrimitiveType.Cube, new Vector3(0f, H + .02f, g1 + .25f + i * .5f), Quaternion.identity, new Vector3(2.25f, .05f, .5f), i % 2 == 0 ? warnRed : warnWhite);
        }
        Add(PrimitiveType.Cube, new Vector3(0f, H - .2f, g0 + .04f), Quaternion.identity, new Vector3(2.25f, .42f, .08f), warnRed);   // the cut faces glow red
        Add(PrimitiveType.Cube, new Vector3(0f, H - .2f, g1 - .04f), Quaternion.identity, new Vector3(2.25f, .42f, .08f), warnRed);
        foreach (float side in new[] { -1.2f, 1.2f })
            for (int i = 0; i < 6; i++)
                Add(PrimitiveType.Cylinder, new Vector3(side, H + 1.1f + i * .2f, g0 - 1.2f), Quaternion.identity, new Vector3(.2f, .1f, .2f), i % 2 == 0 ? warnRed : warnWhite);

        // the prefab: one renderer per material, colliders on the walkable parts only
        var root = new GameObject("Obs_BambooBridge");
        foreach (var kv in parts)
        {
            var mesh = new Mesh { name = "BambooBridge_" + kv.Key.name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.CombineMeshes(kv.Value.ToArray(), true, true);
            mesh.RecalculateBounds();
            string mp = MatDir + "/" + mesh.name + ".asset";
            var old = AssetDatabase.LoadAssetAtPath<Mesh>(mp);
            if (old != null) { EditorUtility.CopySerialized(mesh, old); mesh = old; } else AssetDatabase.CreateAsset(mesh, mp);
            var g = new GameObject(kv.Key.name); g.transform.SetParent(root.transform, false);
            g.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = g.AddComponent<MeshRenderer>(); mr.sharedMaterial = kv.Key;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
        }
        Object.DestroyImmediate(temp.gameObject);
        Box(root.transform, "RampCollider", new Vector3(0f, H * .5f - .12f, R * .5f), Quaternion.Euler(-rampAngle, 0f, 0f), new Vector3(2.3f, .3f, rampLen + .2f));
        Box(root.transform, "DeckCollider1", new Vector3(0f, H - .15f, (R + BambooBridge.GapFrom) * .5f), Quaternion.identity, new Vector3(2.3f, .3f, BambooBridge.GapFrom - R + .1f));
        Box(root.transform, "DeckCollider2", new Vector3(0f, H - .15f, (BambooBridge.GapTo + L) * .5f), Quaternion.identity, new Vector3(2.3f, .3f, L - BambooBridge.GapTo));
        // the TALON! signs: on top of the striped warning posts, facing the runner (beside the deck, never over it, so the camera never hits them)
        var font = MalolosUI.TitleFont;
        var cream = Mat("Bridge_SignCream", new Color(1f, .96f, .86f), .3f, true);
        foreach (float side in new[] { -1.2f, 1.2f })
        {
            var sign = new GameObject("TalonSign"); sign.transform.SetParent(root.transform, false);
            sign.transform.localPosition = new Vector3(side * 1.08f, H + 2.75f, g0 - 1.2f);
            var back = GameObject.CreatePrimitive(PrimitiveType.Cube); Object.DestroyImmediate(back.GetComponent<Collider>());
            back.transform.SetParent(sign.transform, false); back.transform.localScale = new Vector3(1.45f, .62f, .06f); back.GetComponent<Renderer>().sharedMaterial = warnRed;
            var face = GameObject.CreatePrimitive(PrimitiveType.Cube); Object.DestroyImmediate(face.GetComponent<Collider>());
            face.transform.SetParent(sign.transform, false); face.transform.localPosition = new Vector3(0f, 0f, -.03f); face.transform.localScale = new Vector3(1.3f, .48f, .03f); face.GetComponent<Renderer>().sharedMaterial = cream;
            var tgo = new GameObject("Text"); tgo.transform.SetParent(sign.transform, false); tgo.transform.localPosition = new Vector3(0f, 0f, -.06f);
            var t = tgo.AddComponent<TMPro.TextMeshPro>();
            if (font != null) t.font = font;
            t.text = "TALON!"; t.color = new Color(.85f, .1f, .1f); t.alignment = TMPro.TextAlignmentOptions.Center;
            t.enableAutoSizing = true; t.fontSizeMin = 1f; t.fontSizeMax = 6f; t.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
            t.rectTransform.sizeDelta = new Vector2(1.2f, .44f);
        }
        root.AddComponent<BambooBridge>();
        PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        Object.DestroyImmediate(root);
        AssetDatabase.SaveAssets();
        Debug.Log("[BambooBridge] built " + PrefabPath);
    }

    static void Box(Transform parent, string name, Vector3 pos, Quaternion rot, Vector3 size)
    {
        var g = new GameObject(name); g.transform.SetParent(parent, false);
        g.transform.localPosition = pos; g.transform.localRotation = rot;
        g.AddComponent<BoxCollider>().size = size;
    }

    static Material Mat(string name, Color c, float smooth, bool glow = false)
    {
        string path = MatDir + "/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
        m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", smooth); m.SetFloat("_Metallic", 0f);
        if (glow) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", c * .45f); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive; }
        EditorUtility.SetDirty(m);
        return m;
    }
}
