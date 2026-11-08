// 8 Nov 2026 (Claude Code, DON: "too many barriers, this road isn't construction" + "yes, add a jump obstacle"): builds Obs_CargoSpill_Game,
// a jump obstacle for MacArthur that is not road works: balikbayan boxes and a rice sack fallen off a jeepney roof. Adds it to the MacArthur
// profiles (STI College, Flyover) and takes the cone / jersey barriers out of them. Safe to run again (rebuilds the prefab, never doubles entries).
using TMPro;
using UnityEditor;
using UnityEngine;

namespace MalolosRush.EditorTools
{
    public static class CargoSpillBuilder
    {
        const string PrefabPath = "Assets/MalolosRush/Prefabs/Obstacles/Static/Obs_CargoSpill_Game.prefab";
        const string ArtDir = "Assets/MalolosRush/Art/Obstacles/CargoSpill_v01";
        static readonly string[] Profiles = { "ZoneProfile_STICollege", "ZoneProfile_MalolosFlyover" };
        static readonly string[] RemoveFromProfiles = { "Obs_ConeBarrier_Game", "Obs_JerseyBarrier_Game" };

        [MenuItem("Tools/Malolos Rush/Obstacles: Build Cargo Spill (8 Nov)")]
        public static void BuildMenu() => Debug.Log(Build());

        public static string Build()
        {
            if (!AssetDatabase.IsValidFolder(ArtDir)) AssetDatabase.CreateFolder("Assets/MalolosRush/Art/Obstacles", "CargoSpill_v01");
            var cardboard = Lit("M_Cardboard", new Color(.72f, .52f, .3f), .15f);
            var cardboardDark = Lit("M_CardboardDark", new Color(.6f, .42f, .24f), .15f);
            var tape = Lit("M_PackingTape", new Color(.15f, .4f, .85f), .5f);
            var sack = Lit("M_RiceSack", new Color(.93f, .92f, .86f), .1f);
            var sackPrint = Lit("M_RiceSackPrint", new Color(.15f, .55f, .25f), .1f);
            var rope = Lit("M_Rope", new Color(.85f, .75f, .45f), .1f);
            var chevY = AssetDatabase.LoadAssetAtPath<Material>("Assets/MalolosRush/Art/Obstacles/Heritage_v01/FX/FX_Chevron_Yellow.mat");
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/MalolosRush/UI/Fonts/BarlowCondensedExtraBold-Chunky SDF.asset");

            var root = new GameObject("Obs_CargoSpill_Game");
            try
            {
                root.tag = "Obstacle";
                int layer = LayerMask.NameToLayer("Obstacle");
                if (layer >= 0) root.layer = layer;
                // one solid collider over the pile: 0 - 0.95 m, a clean jump (the runner clears about 1.25 m)
                var col = root.AddComponent<BoxCollider>();
                col.center = new Vector3(0f, .47f, 0f); col.size = new Vector3(2.2f, .95f, .85f);

                var vis = new GameObject("Visual").transform; vis.SetParent(root.transform, false);
                // three balikbayan boxes, slightly turned so the pile looks dropped, not placed
                float[] xs = { -.74f, 0f, .74f }; float[] yaw = { -7f, 4f, 9f }; float[] h = { .62f, .7f, .58f };
                for (int i = 0; i < 3; i++)
                {
                    var b = new GameObject("Box" + i).transform; b.SetParent(vis, false);
                    b.localPosition = new Vector3(xs[i], 0f, (i == 1 ? .05f : -.03f)); b.localRotation = Quaternion.Euler(0f, yaw[i], 0f);
                    Cube(b, "Body", new Vector3(0f, h[i] * .5f, 0f), new Vector3(.7f, h[i], .62f), i == 1 ? cardboardDark : cardboard);
                    Cube(b, "TapeTop", new Vector3(0f, h[i] + .003f, 0f), new Vector3(.12f, .01f, .63f), tape);
                    Cube(b, "TapeFront", new Vector3(0f, h[i] * .5f, -.312f), new Vector3(.12f, h[i], .01f), tape);
                    Cube(b, "TapeBand", new Vector3(0f, h[i] * .62f, -.313f), new Vector3(.71f, .07f, .01f), tape);
                    Text(b, "Label", new Vector3(-.18f, h[i] * .35f, -.316f), .3f, .16f, 1.2f, "BALIKBAYAN", new Color(.25f, .15f, .08f), font);
                }
                // a rice sack lying across the middle box (top at about 0.95 m)
                var s = new GameObject("RiceSack").transform; s.SetParent(vis, false);
                s.localPosition = new Vector3(.1f, .7f, -.02f); s.localRotation = Quaternion.Euler(0f, 0f, 6f);
                var body = Sphere(s, "Body", new Vector3(0f, .12f, 0f), new Vector3(.9f, .26f, .5f), sack);
                Cube(s, "Print", new Vector3(0f, .13f, -.235f), new Vector3(.36f, .12f, .02f), sackPrint);
                Text(s, "Bigas", new Vector3(0f, .13f, -.25f), .34f, .1f, 1.1f, "BIGAS", Color.white, font);
                foreach (float x in new[] { -.42f, .42f }) Cube(s, "Tie", new Vector3(x, .12f, 0f), new Vector3(.05f, .2f, .3f), rope);

                // yellow jump chevrons on the road in front (the same cue as the other jump obstacles)
                var fx = new GameObject("FX").transform; fx.SetParent(root.transform, false);
                var chevrons = new Renderer[3];
                for (int i = 0; i < 3; i++)
                {
                    var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
                    Object.DestroyImmediate(q.GetComponent<Collider>());
                    q.name = "Chevron" + i; q.transform.SetParent(fx, false);
                    q.transform.localPosition = new Vector3(0f, .06f, -1.3f - (2 - i) * 1.0f);
                    q.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                    q.transform.localScale = new Vector3(1.5f, .75f, 1f);
                    var r = q.GetComponent<MeshRenderer>(); r.sharedMaterial = chevY;
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
                    chevrons[i] = r;
                }
                var hfx = fx.gameObject.AddComponent<HeritageFx>();
                var so = new SerializedObject(hfx);
                var ch = so.FindProperty("chevrons"); ch.arraySize = 3;
                for (int i = 0; i < 3; i++) ch.GetArrayElementAtIndex(i).objectReferenceValue = chevrons[i];
                so.FindProperty("chevronColor").colorValue = new Color(1f, .85f, .2f);
                so.FindProperty("chevronSpeed").floatValue = 3.2f;
                so.ApplyModifiedPropertiesWithoutUndo();

                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            }
            finally { Object.DestroyImmediate(root); }

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            string log = "";
            foreach (var name in Profiles)
            {
                var prof = AssetDatabase.LoadAssetAtPath<ZoneProfile>("Assets/MalolosRush/Data/ZoneProfiles/" + name + ".asset");
                if (prof == null) continue;
                var so = new SerializedObject(prof);
                var list = so.FindProperty("centerLaneObstacles");
                bool has = false;
                for (int i = list.arraySize - 1; i >= 0; i--)
                {
                    var p = list.GetArrayElementAtIndex(i).FindPropertyRelative("prefab").objectReferenceValue as GameObject;
                    if (p == prefab) has = true;
                    else if (p != null && System.Array.IndexOf(RemoveFromProfiles, p.name) >= 0) { list.DeleteArrayElementAtIndex(i); log += " -" + p.name; }
                }
                if (!has)
                {
                    list.arraySize++;
                    var e = list.GetArrayElementAtIndex(list.arraySize - 1);
                    e.FindPropertyRelative("prefab").objectReferenceValue = prefab;
                    e.FindPropertyRelative("category").enumValueIndex = 0;
                    e.FindPropertyRelative("allowedLane").enumValueIndex = 3;
                    e.FindPropertyRelative("weight").floatValue = 1.5f;
                    e.FindPropertyRelative("minDistanceToUnlock").floatValue = 0f;
                    e.FindPropertyRelative("baseSpeed").floatValue = 0f;
                    e.FindPropertyRelative("heightOffset").floatValue = 0f;
                    log += " +" + name;
                }
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(prof);
            }
            AssetDatabase.SaveAssets();
            return "Cargo spill built at " + PrefabPath + ";" + log;
        }

        static Material Lit(string name, Color c, float smooth)
        {
            string path = ArtDir + "/" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
            m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", smooth); m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            return m;
        }

        static void Cube(Transform parent, string name, Vector3 pos, Vector3 size, Material mat) => Prim(PrimitiveType.Cube, parent, name, pos, size, mat);
        static MeshRenderer Sphere(Transform parent, string name, Vector3 pos, Vector3 size, Material mat) => Prim(PrimitiveType.Sphere, parent, name, pos, size, mat);
        static MeshRenderer Prim(PrimitiveType type, Transform parent, string name, Vector3 pos, Vector3 size, Material mat)
        {
            var g = GameObject.CreatePrimitive(type);
            Object.DestroyImmediate(g.GetComponent<Collider>());
            g.name = name; g.transform.SetParent(parent, false);
            g.transform.localPosition = pos; g.transform.localScale = size;
            var r = g.GetComponent<MeshRenderer>(); r.sharedMaterial = mat;
            return r;
        }

        static void Text(Transform parent, string name, Vector3 pos, float w, float h, float size, string text, Color color, TMP_FontAsset font)
        {
            var g = new GameObject(name, typeof(RectTransform));
            g.transform.SetParent(parent, false); g.transform.localPosition = pos;
            var t = g.AddComponent<TextMeshPro>();
            if (font != null) t.font = font;
            t.text = text; t.color = color; t.fontSize = size; t.enableAutoSizing = true; t.fontSizeMin = .3f; t.fontSizeMax = size;
            t.alignment = TextAlignmentOptions.Center; t.rectTransform.sizeDelta = new Vector2(w, h);
            t.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }
}
