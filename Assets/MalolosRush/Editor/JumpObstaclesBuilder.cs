// 27 Nov 2026 (Claude Code, DON: "build cars so they jump over and run over it on the roads, and give me more they can jump over").
// Builds five pooled obstacles and adds them to the MacArthur zone profiles (STI College, Flyover), next to the cargo spill:
//  - Obs_ParkedSedan_Game, Obs_ParkedSUV_Game: stopped cars (VehicleMover, parked by RoadSpawner, hazard lights on) that the runner
//    dodges or jumps onto and runs across (CarRoofHop lifts a jump onto the roof; PlayerController's rooftop run does the rest).
//    They are "walls" to the spawner (side lanes only, as DON's MacArthur rule says), so a row is never unfair.
//  - Obs_BambooFall_Game, Obs_SackStack_Game, Obs_FruitCrates_Game: jump-over obstacles (top 0.95-1.05 m, under the 1.25 m the
//    runner clears) with the yellow jump chevrons, like the cargo spill.
// Safe to run again: rebuilds the prefabs in place (same GUIDs), never doubles profile entries.
using TMPro;
using UnityEditor;
using UnityEngine;

namespace MalolosRush.EditorTools
{
    public static class JumpObstaclesBuilder
    {
        const string Dir = "Assets/MalolosRush/Prefabs/Obstacles/Static/";
        const string ArtDir = "Assets/MalolosRush/Art/Obstacles/JumpObstacles_v01";
        const string CarArt = "Assets/MalolosRush/Art/PaseoBayan_v01/";
        static readonly string[] Profiles = { "ZoneProfile_STICollege", "ZoneProfile_MalolosFlyover" };

        static TMP_FontAsset font; static Material chevY;

        [MenuItem("Tools/Malolos Rush/Obstacles: Build Jump Cars + Jump Obstacles (27 Nov)")]
        public static void BuildMenu() => Debug.Log(Build());

        public static string Build()
        {
            if (!AssetDatabase.IsValidFolder(ArtDir)) AssetDatabase.CreateFolder("Assets/MalolosRush/Art/Obstacles", "JumpObstacles_v01");
            chevY = AssetDatabase.LoadAssetAtPath<Material>("Assets/MalolosRush/Art/Obstacles/Heritage_v01/FX/FX_Chevron_Yellow.mat");
            font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/MalolosRush/UI/Fonts/BarlowCondensedExtraBold-Chunky SDF.asset");
            string log = "";
            log += Add(Car("Obs_ParkedSedan_Game", "Parked_Sedan", Lit("M_Car_White", new Color(.93f, .93f, .94f), .6f)), 1.0f);
            log += Add(Car("Obs_ParkedSUV_Game", "Parked_SUV", Lit("M_Car_Red", new Color(.78f, .12f, .1f), .6f)), .8f);
            log += Add(Bamboo(), 1.0f);
            log += Add(Sacks(), 1.0f);
            log += Add(Crates(), 1.0f);
            AssetDatabase.SaveAssets();
            return "Jump cars + obstacles built;" + log;
        }

        // ---------------------------------------------------------------- cars
        static GameObject Car(string name, string model, Material body)
        {
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(CarArt + model + ".fbx");
            if (src == null) { Debug.LogWarning("missing " + model); return null; }
            var root = new GameObject(name);
            try
            {
                Tag(root);
                var vis = new GameObject("Visual").transform; vis.SetParent(root.transform, false);
                var m = (GameObject)PrefabUtility.InstantiatePrefab(src, vis);
                m.transform.localRotation = src.transform.localRotation;   // as imported its nose already points +Z (the road's forward; checked in a render)
                var glass = Lit("M_Car_Glass", new Color(.08f, .1f, .13f), .8f); var tyre = Lit("M_Car_Tyre", new Color(.05f, .05f, .05f), .1f);
                var rim = Lit("M_Car_Rim", new Color(.62f, .63f, .65f), .5f); var lamp = Lit("M_Car_Lamp", new Color(1f, .96f, .82f), .4f);
                var tail = Lit("M_Car_Tail", new Color(.72f, .06f, .05f), .4f); var trim = Lit("M_Car_Trim", new Color(.12f, .12f, .13f), .3f);
                foreach (var r in m.GetComponentsInChildren<Renderer>())
                {
                    var ms = r.sharedMaterials;
                    for (int i = 0; i < ms.Length; i++)
                    {
                        string n = ms[i] != null ? ms[i].name : "Body";
                        ms[i] = n.StartsWith("Body") ? body : n.StartsWith("Glass") ? glass : n.StartsWith("Tyre") ? tyre : n.StartsWith("Rim") ? rim
                              : n.StartsWith("Light") ? lamp : n.StartsWith("Tail") ? tail : trim;
                    }
                    r.sharedMaterials = ms;
                }
                foreach (var c in m.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
                // one solid box over the whole car: a front hit is a crash, the top is the roof the runner runs on
                var rs = m.GetComponentsInChildren<Renderer>(); var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                var col = root.AddComponent<BoxCollider>(); col.center = b.center; col.size = new Vector3(b.size.x * .95f, b.size.y, b.size.z * .97f);
                var mover = root.AddComponent<VehicleMover>();
                var so = new SerializedObject(mover);
                var sp = so.FindProperty("speed"); if (sp != null) sp.floatValue = 0f;
                so.ApplyModifiedPropertiesWithoutUndo();
                root.AddComponent<CarRoofHop>();
                return Save(root, name);
            }
            finally { Object.DestroyImmediate(root); }
        }

        // ---------------------------------------------------------------- jump-over obstacles
        static GameObject Bamboo()
        {
            var root = new GameObject("Obs_BambooFall_Game");
            try
            {
                Tag(root); Solid(root, 2.3f, .98f, .7f);
                var vis = new GameObject("Visual").transform; vis.SetParent(root.transform, false);
                var wood = Lit("M_Sawhorse", new Color(.45f, .3f, .16f), .1f); var bamboo = Lit("M_Bamboo", new Color(.78f, .7f, .36f), .25f);
                var red = Lit("M_SignRed", new Color(.85f, .12f, .1f), .3f); var white = Lit("M_SignWhite", new Color(.97f, .96f, .92f), .3f);
                foreach (float x in new[] { -.95f, .95f })
                    foreach (float s in new[] { -1f, 1f })
                        Cube(vis, "Leg", new Vector3(x, .42f, s * .18f), new Vector3(.08f, .9f, .08f), wood, Quaternion.Euler(s * 14f, 0f, 0f));
                foreach (float x in new[] { -.95f, .95f }) Cube(vis, "Beam", new Vector3(x, .84f, 0f), new Vector3(.1f, .08f, .5f), wood);
                float[] ys = { .86f, .86f, .96f }; float[] zs = { -.13f, .13f, 0f };
                for (int i = 0; i < 3; i++) Cyl(vis, "Pole" + i, new Vector3(0f, ys[i], zs[i]), new Vector3(.15f, 1.2f, .15f), bamboo, Quaternion.Euler(0f, 0f, 90f));
                for (int i = 0; i < 4; i++) Cyl(vis, "Node" + i, new Vector3(-.9f + i * .6f, .86f, -.13f), new Vector3(.17f, .02f, .17f), wood, Quaternion.Euler(0f, 0f, 90f));
                // a small red and white INGAT sign hanging on the front pole
                Cube(vis, "Sign", new Vector3(0f, .55f, -.22f), new Vector3(.95f, .4f, .03f), white);
                Cube(vis, "SignBand", new Vector3(0f, .42f, -.24f), new Vector3(.97f, .1f, .01f), red);
                Text(vis, "Ingat", new Vector3(0f, .6f, -.25f), .85f, .26f, 2f, "INGAT!", red.color);
                Chevrons(root);
                return Save(root, root.name);
            }
            finally { Object.DestroyImmediate(root); }
        }

        static GameObject Sacks()
        {
            var root = new GameObject("Obs_SackStack_Game");
            try
            {
                Tag(root); Solid(root, 2.2f, 1.02f, .9f);
                var vis = new GameObject("Visual").transform; vis.SetParent(root.transform, false);
                var sack = Lit("M_SackCream", new Color(.93f, .91f, .84f), .1f); var sack2 = Lit("M_SackBrown", new Color(.74f, .6f, .4f), .1f);
                var print = Lit("M_SackPrint", new Color(.12f, .5f, .25f), .1f);
                Vector3[] at = { new Vector3(-.72f, .2f, 0f), new Vector3(0f, .2f, .04f), new Vector3(.72f, .2f, -.02f), new Vector3(-.36f, .56f, .02f), new Vector3(.38f, .56f, 0f), new Vector3(.02f, .88f, .01f) };
                for (int i = 0; i < at.Length; i++)
                {
                    var s = Sphere(vis, "Sack" + i, at[i], new Vector3(.74f, .38f, .62f), i % 3 == 1 ? sack2 : sack);
                    s.transform.localRotation = Quaternion.Euler(0f, (i * 37) % 20 - 10f, (i % 2 == 0 ? 4f : -5f));
                    if (i == 0 || i == 2 || i == 5) Cube(vis, "Print" + i, at[i] + new Vector3(0f, 0f, -.3f), new Vector3(.3f, .12f, .02f), print);
                }
                Text(vis, "Bigas", new Vector3(.02f, .88f, -.33f), .3f, .1f, 1f, "BIGAS", Color.white);
                Chevrons(root);
                return Save(root, root.name);
            }
            finally { Object.DestroyImmediate(root); }
        }

        static GameObject Crates()
        {
            var root = new GameObject("Obs_FruitCrates_Game");
            try
            {
                Tag(root); Solid(root, 2.2f, 1.0f, .75f);
                var vis = new GameObject("Visual").transform; vis.SetParent(root.transform, false);
                var crate = Lit("M_CrateWood", new Color(.66f, .47f, .26f), .1f); var slat = Lit("M_CrateSlat", new Color(.52f, .35f, .18f), .1f);
                var mango = Lit("M_Mango", new Color(1f, .78f, .12f), .45f); var mangoG = Lit("M_MangoGreen", new Color(.55f, .72f, .2f), .45f);
                float[] xs = { -.72f, 0f, .72f };
                for (int i = 0; i < 3; i++)
                {
                    float h = i == 1 ? .78f : .62f;
                    Cube(vis, "Crate" + i, new Vector3(xs[i], h * .5f, 0f), new Vector3(.68f, h, .62f), crate, Quaternion.Euler(0f, (i - 1) * 5f, 0f));
                    for (int k = 0; k < 3; k++) Cube(vis, "Slat" + i + k, new Vector3(xs[i], .12f + k * h * .33f, -.315f), new Vector3(.7f, .05f, .01f), slat);
                    // a heap of mangoes on top
                    for (int m = 0; m < 5; m++)
                        Sphere(vis, "Mango" + i + m, new Vector3(xs[i] - .2f + (m % 3) * .2f, h + .08f + (m / 3) * .1f, -.12f + (m % 2) * .22f), new Vector3(.2f, .16f, .16f), m == 3 ? mangoG : mango);
                }
                Text(vis, "Mangga", new Vector3(0f, .45f, -.33f), .5f, .14f, 1f, "MANGGA", new Color(.3f, .15f, .05f));
                Chevrons(root);
                return Save(root, root.name);
            }
            finally { Object.DestroyImmediate(root); }
        }

        // ---------------------------------------------------------------- helpers
        static void Tag(GameObject root)
        {
            root.tag = "Obstacle";
            int layer = LayerMask.NameToLayer("Obstacle"); if (layer >= 0) root.layer = layer;
        }
        static void Solid(GameObject root, float w, float h, float d)
        {
            var col = root.AddComponent<BoxCollider>(); col.center = new Vector3(0f, h * .5f, 0f); col.size = new Vector3(w, h, d);
        }
        static void Chevrons(GameObject root)
        {
            if (chevY == null) return;
            var fx = new GameObject("FX").transform; fx.SetParent(root.transform, false);
            var chevrons = new Renderer[3];
            for (int i = 0; i < 3; i++)
            {
                var q = GameObject.CreatePrimitive(PrimitiveType.Quad); Object.DestroyImmediate(q.GetComponent<Collider>());
                q.name = "Chevron" + i; q.transform.SetParent(fx, false);
                q.transform.localPosition = new Vector3(0f, .06f, -1.3f - (2 - i) * 1.0f); q.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                q.transform.localScale = new Vector3(1.5f, .75f, 1f);
                var r = q.GetComponent<MeshRenderer>(); r.sharedMaterial = chevY;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; chevrons[i] = r;
            }
            var hfx = fx.gameObject.AddComponent<HeritageFx>();
            var so = new SerializedObject(hfx);
            var ch = so.FindProperty("chevrons"); ch.arraySize = 3;
            for (int i = 0; i < 3; i++) ch.GetArrayElementAtIndex(i).objectReferenceValue = chevrons[i];
            so.FindProperty("chevronColor").colorValue = new Color(1f, .85f, .2f);
            so.FindProperty("chevronSpeed").floatValue = 3.2f;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
        static GameObject Save(GameObject root, string name)
        {
            PrefabUtility.SaveAsPrefabAsset(root, Dir + name + ".prefab");
            return AssetDatabase.LoadAssetAtPath<GameObject>(Dir + name + ".prefab");
        }
        static string Add(GameObject prefab, float weight)
        {
            if (prefab == null) return " (skipped)";
            string log = "";
            foreach (var name in Profiles)
            {
                var prof = AssetDatabase.LoadAssetAtPath<ZoneProfile>("Assets/MalolosRush/Data/ZoneProfiles/" + name + ".asset");
                if (prof == null) continue;
                var so = new SerializedObject(prof);
                var list = so.FindProperty("centerLaneObstacles");
                bool has = false;
                for (int i = 0; i < list.arraySize; i++)
                    if (list.GetArrayElementAtIndex(i).FindPropertyRelative("prefab").objectReferenceValue == prefab) has = true;
                if (has) continue;
                list.arraySize++;
                var e = list.GetArrayElementAtIndex(list.arraySize - 1);
                e.FindPropertyRelative("prefab").objectReferenceValue = prefab;
                e.FindPropertyRelative("category").enumValueIndex = 0;      // Obstacle
                e.FindPropertyRelative("allowedLane").enumValueIndex = 3;   // Any (same as the cargo spill)
                e.FindPropertyRelative("weight").floatValue = weight;
                e.FindPropertyRelative("minDistanceToUnlock").floatValue = 0f;
                e.FindPropertyRelative("baseSpeed").floatValue = 0f;
                e.FindPropertyRelative("heightOffset").floatValue = 0f;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(prof);
                log += " +" + prefab.name + "@" + name.Replace("ZoneProfile_", "");
            }
            return log;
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
        static MeshRenderer Cube(Transform p, string n, Vector3 pos, Vector3 size, Material mat, Quaternion? rot = null) => Prim(PrimitiveType.Cube, p, n, pos, size, mat, rot);
        static MeshRenderer Cyl(Transform p, string n, Vector3 pos, Vector3 size, Material mat, Quaternion rot) => Prim(PrimitiveType.Cylinder, p, n, pos, size, mat, rot);
        static MeshRenderer Sphere(Transform p, string n, Vector3 pos, Vector3 size, Material mat) => Prim(PrimitiveType.Sphere, p, n, pos, size, mat, null);
        static MeshRenderer Prim(PrimitiveType type, Transform parent, string name, Vector3 pos, Vector3 size, Material mat, Quaternion? rot)
        {
            var g = GameObject.CreatePrimitive(type); Object.DestroyImmediate(g.GetComponent<Collider>());
            g.name = name; g.transform.SetParent(parent, false);
            g.transform.localPosition = pos; g.transform.localScale = size; if (rot.HasValue) g.transform.localRotation = rot.Value;
            var r = g.GetComponent<MeshRenderer>(); r.sharedMaterial = mat;
            return r;
        }
        static void Text(Transform parent, string name, Vector3 pos, float w, float h, float size, string text, Color color)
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
