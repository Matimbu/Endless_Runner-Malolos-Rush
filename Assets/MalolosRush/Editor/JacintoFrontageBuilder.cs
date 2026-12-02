#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace MalolosRush.EditorTools
{
    public static partial class JacintoFrontageBuilder
    {
        const string ScenePath = "Assets/Scenes/GamePlay.unity";
        const string Folder = "Assets/MalolosRush/Art/Buildings/JacintoFrontage";
        const string RootName = "Jacinto_Street_View_Frontage";
        static readonly string[] Palette =
        {
            "F1EBDD", "C4B5A0", "77746D", "A34C46", "365748", "617449",
            "33494F", "3F5560", "B47C54", "DBA952", "693E36", "9E9990",
            "252D33", "4E693A", "BEB7A7", "852E33", "62818B", "D3AC8B"
        };

        enum Paint { Ivory, Cream, Stone, Brick, Green, Olive, Glass, Steel, Timber, Gold,
            Rust, Cement, Iron, Leaf, Trim, Red, Blue, Peach }

        [MenuItem("Tools/Malolos Rush/Map/Install Jacinto Street View Frontage")]
        public static void Install()
        {
            var scene = SceneManager.GetSceneByPath(ScenePath);
            if (!scene.isLoaded || scene.isDirty || EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Open the saved GamePlay scene in Edit Mode.");
            var all = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Transform>(true)).ToArray();
            if (all.Any(t => t.name == RootName)) throw new InvalidOperationException("The Jacinto frontage is already installed.");
            var environment = all.Single(t => t.name == "_Environment");
            var homes = all.Single(t => t.name == "Cathedral_Roadside_Homes_v01");
            var backdrop = all.Single(t => t.name == "Backdrop_Block_D" && Vector3.Distance(t.position, new Vector3(-950.4f, 0, 551.9f)) < 1f);
            var hallLot = all.Single(t => t.name == "Backdrop_Block_A" && Vector3.Distance(t.position, new Vector3(-841.48f, 0, 599.99f)) < 1f);

            const string backup = "_Backups/JacintoFrontage_20261130";
            Directory.CreateDirectory(backup);
            File.Copy(ScenePath, backup + "/GamePlay_before_" + DateTime.UtcNow.Ticks + ".unity");

            Directory.CreateDirectory(Folder);
            AssetDatabase.Refresh();
            var material = GetMaterial();
            var root = new GameObject(RootName);
            Undo.RegisterCreatedObjectUndo(root, "Install Jacinto frontage");
            root.transform.SetParent(environment, false);

            using (var batch = new FacadeBatch(material))
            {
                batch.Place(root.transform, "01_Jacinto_Shutter_Shops", new Vector3(-992, 0, 556), 0, Shops);
                batch.Place(root.transform, "02_Jacinto_Red_Column_Arcade", new Vector3(-971, 0, 556), 0, Arcade);
                batch.Place(root.transform, "03_Jacinto_Curved_Balcony_Facade", new Vector3(-948, 0, 556), 0, OldBalconies);
                batch.Place(root.transform, "04_Jacinto_White_House", new Vector3(-926, 0, 556), 0, WhiteHouse);
                batch.Place(root.transform, "05_Jacinto_Corner_Food_Shop", new Vector3(-907, 0, 556), 0, FoodShop);
                batch.Place(root.transform, "06_Casa_Blanca_de_Malolos", new Vector3(-884, 0, 556), 0, CasaBlanca);
                batch.Place(root.transform, "07_Pariancillo_Covered_Forecourt", new Vector3(-855, 0, 556), 0, CoveredCorner);
                batch.Place(root.transform, "08_Old_Municipal_Hall_1940", new Vector3(-848, 0, 600), -90, TownHall);
            }
            Validate(root);
            foreach (Transform home in homes)
                if (home.position.z > 549f && home.position.x >= -1004f && home.position.x < -835f)
                    Hide(home.gameObject);
            Hide(backdrop.gameObject);
            Hide(hallLot.gameObject);

            AssetDatabase.SaveAssets();
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("GamePlay could not be saved.");
            Selection.activeGameObject = root;
            SceneView.lastActiveSceneView?.LookAt(new Vector3(-925, 3, 551), Quaternion.Euler(29, 0, 0), 110);
            Debug.Log("Installed eight Jacinto/Bank of Commerce facades. Scene saved.");
        }

        static void Hide(GameObject obj)
        {
            Undo.RecordObject(obj, "Hide replaced roadside filler");
            obj.SetActive(false);
            PrefabUtility.RecordPrefabInstancePropertyModifications(obj);
        }

        static void Validate(GameObject root)
        {
            for (int i = 0; i < root.transform.childCount; i++)
            {
                var part = root.transform.GetChild(i);
                var bounds = part.GetComponent<MeshRenderer>().bounds;
                bool clear = i == 7 ? bounds.max.x <= -838f : bounds.min.z >= 548f;
                if (!clear || bounds.min.y < -.02f) throw new InvalidOperationException(part.name + " crosses its lot boundary.");
                if (i > 0 && i < 7 && root.transform.GetChild(i - 1).GetComponent<MeshRenderer>().bounds.max.x > bounds.min.x)
                    throw new InvalidOperationException("Overlapping Jacinto lots at " + part.name);
            }
        }

        static Material GetMaterial()
        {
            const string path = Folder + "/M_JacintoFacade.mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null) return existing;
            var tex = new Texture2D(32, 1, TextureFormat.RGBA32, false)
            {
                name = "Facade Colors", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp
            };
            for (int i = 0; i < Palette.Length; i++)
            {
                ColorUtility.TryParseHtmlString("#" + Palette[i], out var color);
                tex.SetPixel(i, 0, color);
            }
            tex.Apply(false, true);
            var mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            mat.SetFloat("_Smoothness", .12f);
            AssetDatabase.CreateAsset(mat, path);
            AssetDatabase.AddObjectToAsset(tex, mat);
            mat.SetTexture("_BaseMap", tex);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        sealed class FacadeBatch : IDisposable
        {
            readonly Material material;
            readonly Dictionary<(PrimitiveType, Paint), Mesh> source = new();
            readonly List<CombineInstance> parts = new();
            readonly List<Mesh> temporary = new();

            public FacadeBatch(Material material) => this.material = material;

            public void Place(Transform parent, string name, Vector3 pos, float yaw, Action<FacadeBatch> draw)
            {
                draw(this);
                var lot = new GameObject(name);
                lot.transform.SetParent(parent, false);
                lot.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));
                string path = Folder + "/" + name + ".asset";
                var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                bool createAsset = mesh == null;
                if (createAsset) mesh = new Mesh { name = name };
                else mesh.Clear();
                mesh.CombineMeshes(parts.ToArray());
                mesh.RecalculateBounds();
                parts.Clear();
                if (createAsset) AssetDatabase.CreateAsset(mesh, path);
                else EditorUtility.SetDirty(mesh);
                lot.AddComponent<MeshFilter>().sharedMesh = mesh;
                lot.AddComponent<MeshRenderer>().sharedMaterial = material;
            }

            Mesh Shape(PrimitiveType type, Paint paint)
            {
                if (source.TryGetValue((type, paint), out var mesh)) return mesh;
                var temp = GameObject.CreatePrimitive(type);
                mesh = Object.Instantiate(temp.GetComponent<MeshFilter>().sharedMesh);
                Object.DestroyImmediate(temp);
                mesh.uv = Enumerable.Repeat(new Vector2(((int)paint + .5f) / 32f, .5f), mesh.vertexCount).ToArray();
                source.Add((type, paint), mesh);
                return mesh;
            }

            void Part(PrimitiveType type, float x, float y, float z, float w, float h, float d, Paint color, Quaternion rotation)
            {
                parts.Add(new CombineInstance
                {
                    mesh = Shape(type, color),
                    transform = Matrix4x4.TRS(new Vector3(x, y, z), rotation, new Vector3(w, h, d))
                });
            }

            public void Box(float x, float y, float z, float w, float h, float d, Paint c, float pitch = 0) =>
                Part(PrimitiveType.Cube, x, y, z, w, h, d, c, Quaternion.Euler(pitch, 0, 0));

            public void Disc(float x, float y, float z, float w, float h, float d, Paint c) =>
                Part(PrimitiveType.Cylinder, x, y, z, w, d * .5f, h, c, Quaternion.Euler(90, 0, 0));

            public void Window(float x, float y, float z, float w, float h, Paint frame = Paint.Ivory)
            {
                Box(x, y, z, w + .20f, h + .21f, .15f, frame);
                Box(x, y, z - .09f, w, h, .08f, Paint.Glass);
                Box(x, y, z - .15f, .08f, h, .09f, frame);
                Box(x, y - h * .49f, z - .16f, w + .29f, .12f, .25f, frame);
            }

            public void Fence(float x, float z, float width, float height, Paint color, float baseY = 0)
            {
                Box(x, baseY + height * .26f, z, width, .08f, .09f, color);
                Box(x, baseY + height * .90f, z, width, .09f, .09f, color);
                int count = Mathf.CeilToInt(width / .54f);
                for (int i = 0; i <= count; i++)
                    Box(x - width * .5f + i * width / count, baseY + height * .5f, z, .055f, height, .06f, color);
            }

            public void Awning(float x, float y, float z, float width, Paint color)
            {
                Box(x, y, z, width, .17f, 1.55f, color, -12);
                Box(x, y - .16f, z - .76f, width, .18f, .16f, color);
            }

            public void Beam(Vector3 from, Vector3 to, float width, float depth, Paint paint)
            {
                Vector3 axis = to - from;
                var center = (from + to) * .5f;
                Part(PrimitiveType.Cube, center.x, center.y, center.z, width, axis.magnitude, depth,
                    paint, Quaternion.FromToRotation(Vector3.up, axis));
            }

            public void Wheel(float x, float y, float z, float diameter, float thickness, Paint paint) =>
                Part(PrimitiveType.Cylinder, x, y, z, diameter, thickness * .5f, diameter, paint,
                    Quaternion.Euler(0f, 0f, 90f));

            public void Greenery(Vector3 center, Vector3 size, Paint paint) =>
                Part(PrimitiveType.Sphere, center.x, center.y, center.z, size.x, size.y, size.z,
                    paint, Quaternion.identity);

            public void SetBackFrontage(float depthScale, float setback)
            {
                var correction = Matrix4x4.TRS(new Vector3(0f, 0f, setback), Quaternion.identity,
                    new Vector3(1f, 1f, depthScale));
                for (int i = 0; i < parts.Count; i++)
                {
                    var part = parts[i];
                    part.transform = correction * part.transform;
                    parts[i] = part;
                }
            }

            public void PalmFrond(Vector3 crown, Vector3 direction, float length, float swell, Paint paint)
            {
                var side = Vector3.Cross(direction, Vector3.up);
                var points = new List<Vector3>();
                for (int i = 0; i <= 5; i++)
                {
                    float t = i / 5f;
                    float taper = Mathf.Sin(Mathf.PI * t);
                    float drop = length * (.31f * taper - .31f * t * t);
                    Vector3 spine = crown + direction * (length * t) + Vector3.up * drop;
                    float halfWidth = (.02f + swell * taper) * (1f - .28f * t);
                    points.Add(spine + side * halfWidth - Vector3.up * (.055f * taper));
                    points.Add(spine + Vector3.up * (.045f * taper));
                    points.Add(spine - side * halfWidth - Vector3.up * (.055f * taper));
                }
                var faces = new List<int>();
                for (int i = 0; i < 5; i++)
                {
                    for (int edge = 0; edge < 2; edge++)
                    {
                        int a = i * 3 + edge, b = a + 3;
                        faces.AddRange(new[] { a, b, a + 1, a + 1, b, b + 1, a + 1, b, a, b + 1, b, a + 1 });
                    }
                }
                var frond = new Mesh { name = "Faceted palm frond" };
                frond.SetVertices(points);
                frond.SetTriangles(faces, 0);
                frond.uv = Enumerable.Repeat(new Vector2(((int)paint + .5f) / 32f, .5f), points.Count).ToArray();
                // Use a shared upward normal for the daylight-facing leaf surfaces.
                frond.normals = Enumerable.Repeat(Vector3.up, points.Count).ToArray();
                frond.RecalculateBounds();
                parts.Add(new CombineInstance { mesh = frond, transform = Matrix4x4.identity });
                temporary.Add(frond);
            }

            public void CurvedCrown(float width, float bottom, float shoulder, float rise, float front, float back, Paint paint)
            {
                var vertices = new List<Vector3>();
                var triangles = new List<int>();
                void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
                {
                    int i = vertices.Count;
                    vertices.AddRange(new[] { a, b, c, d });
                    triangles.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
                }
                const int sections = 18;
                for (int i = 0; i < sections; i++)
                {
                    float a = i * 2f / sections - 1f, z = (i + 1) * 2f / sections - 1f;
                    float x0 = a * width * .5f, x1 = z * width * .5f;
                    float y0 = shoulder + rise * (1f - a * a), y1 = shoulder + rise * (1f - z * z);
                    var f0 = new Vector3(x0, y0, front); var f1 = new Vector3(x1, y1, front);
                    var b0 = new Vector3(x0, y0, back); var b1 = new Vector3(x1, y1, back);
                    var e0 = new Vector3(x0, bottom, front); var e1 = new Vector3(x1, bottom, front);
                    var d0 = new Vector3(x0, bottom, back); var d1 = new Vector3(x1, bottom, back);
                    Quad(e0, f0, f1, e1);
                    Quad(d0, d1, b1, b0);
                    Quad(f0, b0, b1, f1);
                    Quad(e0, e1, d1, d0);
                    if (i == 0) Quad(e0, d0, b0, f0);
                    if (i == sections - 1) Quad(e1, f1, b1, d1);
                }
                var crown = new Mesh { name = "Curved facade crown" };
                crown.SetVertices(vertices);
                crown.SetTriangles(triangles, 0);
                crown.uv = Enumerable.Repeat(new Vector2(((int)paint + .5f) / 32f, .5f), vertices.Count).ToArray();
                crown.RecalculateNormals();
                crown.RecalculateBounds();
                parts.Add(new CombineInstance { mesh = crown, transform = Matrix4x4.identity });
                temporary.Add(crown);
            }

            public void Dispose()
            {
                foreach (var mesh in source.Values) Object.DestroyImmediate(mesh);
                foreach (var mesh in temporary) Object.DestroyImmediate(mesh);
            }
        }

        static void Shops(FacadeBatch b)
        {
            for (int i = 0; i < 3; i++)
            {
                float x = (i - 1) * 6.5f;
                Paint wall = i == 0 ? Paint.Peach : i == 1 ? Paint.Olive : Paint.Cream;
                Paint roof = i == 0 ? Paint.Brick : i == 1 ? Paint.Green : Paint.Olive;
                b.Box(x, 1.7f, .1f, 6.4f, 3.4f, 9f, wall);
                b.Box(x, 3.53f, .1f, 6.5f, .28f, 9.5f, roof, -4);
                b.Box(x, 1.5f, -4.47f, 4.75f, 2.6f, .12f, i == 2 ? Paint.Glass : Paint.Steel);
                for (int slat = 0; slat < 9 && i < 2; slat++)
                    b.Box(x, .33f + slat * .29f, -4.56f, 4.75f, .045f, .04f, Paint.Iron);
                b.Awning(x, 2.96f, -4.96f, 5.8f, roof);
                b.Box(x, 3.15f, -4.67f, 2.9f, .32f, .14f, Paint.Trim);
            }
        }

        static void Arcade(FacadeBatch b)
        {
            b.Box(0, 3.9f, 0, 21f, 7.8f, 9.6f, Paint.Stone);
            b.Box(0, 8.05f, -.2f, 20.9f, .52f, 9.9f, Paint.Cement);
            b.Box(0, 8.44f, -4.68f, 5.65f, .50f, .43f, Paint.Stone);
            b.Disc(0, 8.51f, -4.94f, 1.10f, 1.10f, .16f, Paint.Trim);
            b.Disc(0, 8.51f, -5.05f, .84f, .84f, .10f, Paint.Stone);
            for (int i = 0; i < 4; i++)
            {
                float x = (i - 1.5f) * 5.0f;
                b.Window(x, 1.72f, -4.86f, 3.55f, 2.75f, Paint.Timber);
                b.Window(x, 5.59f, -4.86f, 3.55f, 2.12f, Paint.Trim);
                b.Awning(x, 6.92f, -5.3f, 4.45f, Paint.Rust);
            }
            for (int i = -2; i <= 2; i++) b.Box(i * 5f, 4.0f, -4.98f, .5f, 8f, .42f, Paint.Brick);
            b.Box(0, 3.75f, -5.25f, 21.15f, .3f, 1.25f, Paint.Ivory);
            b.Fence(0, -5.86f, 20.8f, .81f, Paint.Ivory, 3.86f);
        }

        static void OldBalconies(FacadeBatch b)
        {
            b.Box(0, 4.75f, 0, 20.4f, 9.5f, 9.2f, Paint.Cement);
            b.Box(0, 9.56f, -.2f, 20.7f, .28f, 9.6f, Paint.Stone);
            for (int i = -1; i <= 1; i++)
            {
                float x = i * 6.15f;
                b.Disc(x, 7.48f, -4.65f, 2.63f, 1.84f, .19f, Paint.Stone);
                b.Box(x, 6.70f, -4.68f, 2.62f, 1.10f, .17f, Paint.Stone);
                b.Disc(x, 4.47f, -4.70f, 3.55f, 1.24f, 1.11f, Paint.Stone);
                for (int j = 0; j < 9; j++)
                {
                    float a = Mathf.PI * j / 8f;
                    b.Box(x + 1.68f * Mathf.Cos(a), 5.16f, -4.78f - 1.12f * Mathf.Sin(a), .08f, 1.05f, .08f, Paint.Iron);
                }
                for (int j = 0; j < 8; j++)
                {
                    float a = Mathf.PI * (j + .5f) / 8f;
                    b.Disc(x + 1.66f * Mathf.Cos(a), 5.65f, -4.78f - 1.12f * Mathf.Sin(a), .38f, .10f, .12f, Paint.Iron);
                }
            }
            for (int i = 0; i < 8; i++)
                b.Box(2.6f + i % 3 * 1.69f, .95f + i / 3 * .77f, -4.66f, 1.44f, .61f, .13f, Paint.Stone);
        }

        static void WhiteHouse(FacadeBatch b)
        {
            b.Box(0, 2.78f, 0, 16.9f, 5.56f, 9.12f, Paint.Ivory);
            b.Box(3.0f, 5.85f, -.20f, 12.7f, .30f, 10.1f, Paint.Ivory);
            b.Box(-4.55f, 5.33f, -.1f, 8.65f, .23f, 9.6f, Paint.Cream);
            b.Box(-3.2f, 3.36f, -4.68f, 4.6f, .99f, .24f, Paint.Ivory);
            b.Window(-5.3f, 4.21f, -4.64f, 1.75f, 2.0f);
            b.Window(0, 4.21f, -4.64f, 2.6f, 2.0f);
            b.Window(5.06f, 4.22f, -4.64f, 1.85f, 2.1f);
            b.Box(0, .72f, -7.10f, 18.5f, 1.43f, .39f, Paint.Ivory);
            b.Box(0, 1.79f, -6.77f, 17.93f, .97f, .97f, Paint.Leaf);
            b.Fence(0, -7.16f, 18.22f, .60f, Paint.Iron, 1.45f);
        }

        static void FoodShop(FacadeBatch b)
        {
            b.Box(-2.5f, 1.69f, -.45f, 10.3f, 3.38f, 8.9f, Paint.Rust);
            b.Window(-2.5f, 1.63f, -4.95f, 5.45f, 2.2f, Paint.Brick);
            b.Awning(-2.5f, 2.98f, -5.4f, 10.7f, Paint.Rust);
            b.Box(-2.5f, 3.58f, -4.95f, 8.4f, 1.03f, .24f, Paint.Iron);
            b.Box(-2.5f, 3.59f, -5.11f, 7.95f, .67f, .08f, Paint.Red);
            for (int i = 0; i < 5; i++) b.Disc(-5.02f + i * 1.25f, 3.60f, -5.19f, .41f, .41f, .09f, Paint.Gold);
            b.Box(6.0f, .065f, -.2f, 5.2f, .13f, 12.25f, Paint.Cement);
        }

        static void CasaBlanca(FacadeBatch b)
        {
            b.Box(-4.05f, 3.22f, 0, 12.3f, 6.44f, 9.4f, Paint.Ivory);
            b.Box(5.9f, 2.92f, .15f, 8.8f, 5.84f, 9.1f, Paint.Trim);
            b.Box(-4.34f, 6.62f, -.25f, 12.8f, .34f, 10.5f, Paint.Ivory);
            b.Box(5.84f, 5.95f, -.20f, 9.3f, .25f, 9.7f, Paint.Ivory);
            b.Window(-5.28f, 4.9f, -4.76f, 2.81f, 1.9f);
            b.Window(.15f, 4.86f, -4.76f, 3.1f, 1.95f);
            b.Box(-2.9f, 3.45f, -4.88f, 6.1f, .43f, .29f, Paint.Ivory);
            b.Fence(-4.2f, -6.36f, 8.2f, 1.48f, Paint.Iron);
            for (int i = -1; i <= 1; i += 2)
                b.Box(5.3f + i * 2.43f, 1.63f, -6.23f, .75f, 3.26f, 1.17f, Paint.Ivory);
            for (int i = 0; i < 13; i++)
            {
                float a = Mathf.PI * i / 12f;
                b.Box(5.3f + 2.23f * Mathf.Cos(a), 2.57f + 1.17f * Mathf.Sin(a), -6.24f, .57f, .62f, 1.02f, Paint.Ivory);
            }
            b.Disc(5.3f, 3.83f, -6.81f, .54f, .66f, .15f, Paint.Trim);
            b.Box(5.3f, 1.34f, -5.80f, 3.76f, 2.59f, .20f, Paint.Timber);
        }

        static void CoveredCorner(FacadeBatch b)
        {
            b.Box(-5.27f, 2.09f, .7f, 9.85f, 4.18f, 9.56f, Paint.Ivory);
            b.Window(-5.25f, 1.51f, -4.14f, 7.59f, 2.72f, Paint.Timber);
            for (int i = 0; i < 3; i++)
                b.Box(-5.25f, 3.39f + i * .24f, -4.29f, 9.87f, .17f, .16f,
                    i == 0 ? Paint.Red : i == 1 ? Paint.Green : Paint.Peach);
            b.Box(4.6f, .11f, -.72f, 9.31f, .22f, 11.45f, Paint.Timber);
            b.Box(4.61f, 3.29f, -.76f, 9.35f, .19f, 10.95f, Paint.Trim, -4);
            for (int i = 0; i < 3; i++)
            {
                float z = -5.46f + i * 4.55f;
                b.Box(8.8f, 1.55f, z, .16f, 3.1f, .16f, Paint.Iron);
            }
            b.Box(1.7f, .78f, .1f, 1.75f, 1.33f, 1.15f, Paint.Rust);
        }

        static void TownHall(FacadeBatch b)
        {
            b.Box(0, 4.6f, .72f, 27.8f, 9.2f, 10.7f, Paint.Ivory);
            b.Box(0, 5.0f, -3.29f, 13.1f, 10f, 3.05f, Paint.Ivory);
            b.Box(0, 10.17f, -3.52f, 13.44f, .36f, 2.85f, Paint.Trim);
            b.Box(0, 6.87f, -4.90f, 12.9f, 1.15f, .58f, Paint.Cream);
            for (int i = -2; i <= 2; i++) b.Window(i * 2.15f, 8.92f, -4.9f, 1.78f, 1.52f);
            for (int i = -1; i <= 1; i += 2)
            {
                b.Box(i * 5.4f, 3.4f, -5.03f, .95f, 6.36f, 1.05f, Paint.Ivory);
                b.Box(i * 5.4f, .36f, -5.12f, 1.39f, .50f, 1.27f, Paint.Trim);
                for (int j = 0; j < 3; j++) b.Window(i * (7.54f + j * 2.29f), 6.9f, -4.69f, 1.45f, 1.73f);
                b.Window(i * 10.28f, 2.2f, -4.69f, 3.10f, 2.13f);
            }
            b.Box(0, 1.89f, -4.92f, 4.26f, 3.42f, .10f, Paint.Glass);
            for (int i = 0; i < 3; i++)
                b.Box(0, .09f + i * .12f, -5.09f + i * .28f, 10.6f, .18f + i * .15f, 1.78f, Paint.Trim);
            b.Box(-9.42f, 1.05f, -7.2f, 1.08f, 2.1f, 1.08f, Paint.Brick);
            b.Box(-9.42f, 2.11f, -7.2f, 1.38f, .24f, 1.42f, Paint.Cream);
            b.Box(-9.42f, 2.49f, -7.19f, .79f, .54f, .52f, Paint.Green);
            b.Disc(-9.42f, 2.96f, -7.29f, .47f, .59f, .46f, Paint.Green);
        }
    }
}
#endif