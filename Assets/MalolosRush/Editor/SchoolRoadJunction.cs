#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace MalolosRush.EditorTools
{
    public static partial class JacintoFrontageBuilder
    {
        const string SchoolJunctionName = "School_Road_Underpass_Junction";
        const string SchoolJunctionAssets = "_Backups/SchoolRoadJunction_20261202";

        [MenuItem("Tools/Malolos Rush/Map/Install School Road Junction")]
        public static void InstallSchoolRoadJunction()
        {
            var scene = SceneManager.GetActiveScene();
            if (scene.path != ScenePath || scene.isDirty || EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Open the saved GamePlay scene in Edit Mode.");
            var environment = scene.GetRootGameObjects().Single(g => g.name == "_Environment").transform;
            if (environment.Find(SchoolJunctionName) != null) return;
            var school = scene.GetRootGameObjects().Single(g => g.name == "Zone_SchoolRd");
            var fence = school.GetComponentsInChildren<Transform>(true).Single(t => t.name == "SiteFence");
            var sports = school.transform.Find("SportsComplex");

            Directory.CreateDirectory(SchoolJunctionAssets);
            File.Copy(ScenePath, $"{SchoolJunctionAssets}/GamePlay_before_{DateTime.UtcNow.Ticks}.unity");
            Undo.IncrementCurrentGroup();
            int undoGroup = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Dress School Road Junction");
            var root = new GameObject(SchoolJunctionName);
            root.transform.SetParent(environment, false);
            try
            {
                using var batch = new FacadeBatch(SchoolJunctionMaterial());
                Place("School_Junction_Tricycle_Bay", -27.6f, -299.15f, 0, b => DrawPlatform(b, false),
                    bounds => bounds.min.z >= -301.7f);
                Place("School_Junction_Parked_Tricycles", -30.3f, -300.53f, -90, DrawTricycleQueue,
                    bounds => bounds.min.z >= -301.7f);
                Place("School_Junction_Vine_Fence", -35.2f, -321.0f, 0, b => DrawPlatform(b, true),
                    bounds => bounds.max.z <= -318.3f);
                Place("School_Junction_Roadside_Cart", -14.8f, -319.8f, 0, DrawRoadsideCart,
                    bounds => bounds.max.z <= -318.3f);
                Place("School_Junction_Cross_Street", 0f, -335.9f, 0, DrawSouthStub,
                    bounds => bounds.max.z <= -318.3f);
                Place("School_Junction_Ochre_Frontage", 12.32f, -322.4f, 90, DrawOchreFrontage,
                    bounds => bounds.min.x >= 11.7f && bounds.max.z < -304.9f);
                Place("School_Junction_Low_Shops", 11.5f, -300.2f, 90, DrawLowShops,
                    bounds => bounds.min.x > 8.3f && bounds.min.z > -305f && bounds.max.z < -295.1f);
                Place("School_Junction_Covered_Stair", 10.42f, -329.2f, 90, DrawCoveredStair,
                    bounds => bounds.min.x > 8.3f && bounds.max.x < 12f);
                Place("School_Junction_Sign_And_Markings", -35.2f, -311.68f, -90, DrawApproachMarkings,
                    bounds => bounds.max.x < -8.3f);
                Place("School_Junction_Signal_Near", -8.8f, -319.2f, 90, DrawSignal,
                    bounds => bounds.max.z < -318.3f);
                Place("School_Junction_Signal_Far", 8.9f, -301.8f, 90, DrawSignal,
                    bounds => bounds.min.x > 8.30f);

                long triangles = root.GetComponentsInChildren<MeshFilter>().Sum(m => (long)m.sharedMesh.GetIndexCount(0) / 3L);
                if (triangles > 14500 || root.GetComponentsInChildren<Collider>().Length != 0)
                    throw new InvalidOperationException($"The junction scenery contains {triangles:N0} triangles or has an unexpected collider.");
                Undo.RegisterCreatedObjectUndo(root, "Add School Road scenery");
                Hide(fence.gameObject);
                foreach (var renderer in sports.GetComponentsInChildren<Renderer>())
                {
                    var name = renderer.gameObject.name;
                    var center = renderer.bounds.center;
                    if (center.x >= -58.01f && center.x <= -32f &&
                        center.z > -319.7f && center.z < -319.3f &&
                        (name == "Wall" || name == "WallBase" || name == "Post" || name == "PostBase"))
                    {
                        Undo.RecordObject(renderer, "Replace the visible roadside wall with corrugated fencing");
                        renderer.enabled = false;
                    }
                }
                var treeClump = environment.Find("Backdrop").Cast<Transform>()
                    .FirstOrDefault(t => t.name == "Backdrop_TreeClump_Mango" &&
                                         t.position.x > -20f && t.position.x < 0f &&
                                         t.position.z < -317f && t.position.z > -328f);
                if (treeClump != null)
                {
                    Undo.RecordObject(treeClump, "Move the trees behind the approach fence");
                    treeClump.position += new Vector3(-13f, 0f, -4f);
                }
                AssetDatabase.SaveAssets();
                if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save GamePlay.");
                Undo.CollapseUndoOperations(undoGroup);
                Debug.Log($"Saved School Road junction scenery with {triangles:N0} triangles.");

                void Place(string name, float x, float z, float yaw, Action<FacadeBatch> draw, Func<Bounds, bool> fits)
                {
                    batch.Place(root.transform, name, new Vector3(x, 0f, z), yaw, draw);
                    var renderer = root.transform.GetChild(root.transform.childCount - 1).GetComponent<MeshRenderer>();
                    if (!fits(renderer.bounds)) throw new InvalidOperationException(name + " crosses its lot boundary.");
                    renderer.shadowCastingMode = ShadowCastingMode.Off;
                }
            }
            catch
            {
                Undo.RevertAllDownToGroup(undoGroup);
                if (root != null) UnityEngine.Object.DestroyImmediate(root);
                throw;
            }
        }

        static Material SchoolJunctionMaterial()
        {
            const string path = Folder + "/M_SchoolJunctionFacade.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) return material;
            var colors = (string[])Palette.Clone();
            colors[(int)Paint.Steel] = "1C365C";
            colors[(int)Paint.Blue] = "365984";
            colors[(int)Paint.Gold] = "EBB52B";
            colors[(int)Paint.Timber] = "CBA36F";
            colors[(int)Paint.Peach] = "DDAD76";
            colors[(int)Paint.Green] = "487354";
            colors[(int)Paint.Glass] = "42606B";
            colors[(int)Paint.Red] = "B93128";
            var palette = new Texture2D(32, 1, TextureFormat.RGBA32, false)
            { name = "School Road Colors", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            for (int i = 0; i < colors.Length; i++)
            {
                ColorUtility.TryParseHtmlString("#" + colors[i], out var color);
                palette.SetPixel(i, 0, color);
            }
            palette.Apply(false, true);
            material = new Material(GetMaterial()) { name = "School Junction Facades" };
            AssetDatabase.CreateAsset(material, path);
            AssetDatabase.AddObjectToAsset(palette, material);
            material.SetTexture("_BaseMap", palette);
            EditorUtility.SetDirty(material);
            return material;
        }

        static void DrawPlatform(FacadeBatch b, bool south)
        {
            float fenceZ = south ? -1.15f : 1.92f;
            float face = south ? 1f : -1f;
            float length = south ? 47f : 29f;
            b.Box(0f, .03f, south ? -.42f : -.23f, length, .06f, south ? 3.78f : 4.44f, Paint.Cement);
            b.Box(0f, 1.28f, fenceZ, length, 2.56f, .14f, Paint.Steel);
            b.Box(0f, 2.56f, fenceZ, length, .075f, .20f, Paint.Blue);
            for (float x = -length * .5f + .14f; x < length * .5f; x += .38f)
                b.Box(x, 1.28f, fenceZ + face * .077f, .072f, 2.55f, .064f, Paint.Blue);
            for (float x = -length * .5f + .24f; x < length * .5f; x += 3.6f)
                b.Box(x, 1.31f, fenceZ - face * .03f, .12f, 2.66f, .19f, Paint.Iron);

            if (!south) return;
            foreach (float x in new[] { -19.4f, -14.5f, -8.1f, -4.6f, 1.1f, 6.9f, 12.0f, 16.1f })
            {
                for (int row = 0; row < 8; row++)
                {
                    float bend = Mathf.Sin(row * .85f + x) * .24f;
                    float y = 2.58f - .286f * row;
                    float width = .70f - .045f * row;
                    b.Box(x + bend, y, fenceZ + .13f, width, .32f, .27f, Paint.Green, row % 2 == 0 ? 25f : -25f);
                    b.Box(x + bend + width * .56f, y + .08f, fenceZ + .20f, width * .77f, .25f, .25f, row % 3 == 0 ? Paint.Olive : Paint.Leaf, -23f);
                }
                b.Box(x + .24f, .15f, fenceZ + .38f, 1.46f, .25f, .62f, Paint.Leaf);
            }
        }

        static void DrawTricycleQueue(FacadeBatch b)
        {
            ParkedTricycle(b, -.17f, 4.45f, Paint.Red);
            ParkedTricycle(b, -.12f, .90f, Paint.Brick);
            ParkedTricycle(b, -.08f, -2.65f, Paint.Red);
            ParkedTricycle(b, -.04f, -6.20f, Paint.Brick);
        }

        static void DrawRoadsideCart(FacadeBatch b)
        {
            b.Box(0, .57f, 0, 2.06f, .70f, .93f, Paint.Timber);
            b.Box(0, 1.01f, -.02f, 2.21f, .11f, 1.05f, Paint.Ivory);
            foreach (float x in new[] { -.89f, .89f })
            {
                b.Box(x, 1.21f, -.35f, .078f, 2.25f, .08f, Paint.Iron);
                b.Box(x, 1.21f, .35f, .078f, 2.25f, .08f, Paint.Iron);
                b.Disc(x, .30f, .50f, .55f, .55f, .18f, Paint.Iron);
                b.Disc(x, .30f, .60f, .27f, .27f, .04f, Paint.Trim);
            }
            b.Box(0, 2.27f, 0, 2.80f, .13f, 1.70f, Paint.Iron, -8f);
            for (int i = 0; i < 6; i++)
                b.Box(-.78f + i * .30f, 1.18f, .14f, .15f, .23f, .22f, i % 2 == 0 ? Paint.Gold : Paint.Green);
        }

        static void DrawSouthStub(FacadeBatch b)
        {
            b.Box(0f, -.036f, 0f, 13.24f, .12f, 35.14f, Paint.Stone);
            foreach (int side in new[] { -1, 1 })
            {
                b.Box(side * 7.45f, .051f, 0f, 1.66f, .165f, 35.14f, Paint.Cement);
                b.Box(side * 6.59f, .054f, 0f, .12f, .168f, 35.14f, Paint.Trim);
            }
            for (int i = -2; i <= 2; i++)
                b.Box(0f, .026f, i * 6.15f, .11f, .008f, 2.10f, Paint.Trim);
            for (int i = -3; i <= 3; i++)
                b.Box(i * 1.56f, .027f, 14.9f, .55f, .009f, 1.30f, Paint.Trim);
        }

        static void DrawLowShops(FacadeBatch b)
        {
            for (int bay = 0; bay < 3; bay++)
            {
                float x = (bay - 1) * 3.09f, h = 3.7f + (bay == 0 ? 1.65f : .35f * bay);
                var plaster = bay == 0 ? Paint.Cement : bay == 1 ? Paint.Peach : Paint.Cream;
                b.Box(x, h * .5f, 3.31f, 3.03f, h, 5.98f, plaster);
                b.Box(x, h, 3.16f, 3.21f, .15f, 6.53f, bay == 1 ? Paint.Rust : Paint.Brick, -7f);
                b.Window(x, 1.38f, .34f, 2.40f, 2.43f, Paint.Timber);
                b.Box(x, 2.84f, .16f, 2.91f, .42f, .26f, bay == 0 ? Paint.Red : Paint.Ivory);
                b.Box(x, 2.60f, .16f, 3.04f, .13f, .54f, Paint.Iron, -8f);
                b.Window(x, h - .76f, .35f, 1.19f, .82f, Paint.Trim);
            }
        }

        static void DrawOchreFrontage(FacadeBatch b)
        {
            const float frontage = 33.5f;
            b.Box(0, 6.51f, 6.50f, frontage, 13.02f, 12.82f, Paint.Timber);
            b.Box(0, 10.89f, .40f, frontage, 4.16f, .61f, Paint.Cream);
            b.Box(0, 13.08f, 6.50f, 34.6f, .27f, 13.87f, Paint.Green, -4f);
            for (int floor = 0; floor < 4; floor++)
            {
                float y = 1.63f + floor * 3.09f;
                for (int bay = -3; bay <= 3; bay++)
                {
                    float x = bay * 4.68f;
                    b.Window(x, y, .09f, floor == 0 ? 3.74f : 3.27f, floor == 0 ? 2.76f : 1.95f, floor > 2 ? Paint.Ivory : Paint.Trim);
                    for (int mullion = -1; mullion <= 1; mullion++)
                        b.Box(x + mullion * .82f, y, -.05f, .054f, floor == 0 ? 2.64f : 1.84f, .075f, Paint.Trim);
                    if (floor > 0)
                    {
                        b.Box(x, y - .90f, -.252f, 3.75f, .13f, .37f, Paint.Peach);
                        b.Box(x, y - .47f, -.38f, 3.46f, .055f, .05f, Paint.Olive);
                        for (int post = -1; post <= 1; post++)
                            b.Box(x + post * 1.68f, y - .64f, -.38f, .052f, .34f, .052f, Paint.Olive);
                    }
                }
                b.Box(0, y + 1.54f, .13f, frontage + .12f, .23f, .79f, floor > 1 ? Paint.Cream : Paint.Peach);
            }
            for (int i = -3; i <= 3; i++)
                b.Box(i * 4.69f + 2.31f, 6.09f, .13f, .28f, 12.17f, .51f, Paint.Cream);
            for (int i = -2; i <= 2; i++)
                b.Box(i * 5.70f, 3.15f, -.11f, 4.48f, .35f, .31f, i % 2 == 0 ? Paint.Ivory : Paint.Rust);
        }

        static void DrawCoveredStair(FacadeBatch b)
        {
            const float rise = .22f, tread = .405f;
            const int count = 21;
            const float start = -10.29f;
            float top = rise * count;
            for (int step = 0; step < count; step++)
            {
                float x = start + step * tread, y = rise * (step + 1);
                b.Box(x, y - .09f, 0, tread + .065f, .18f, 2.34f, Paint.Trim);
                if (step % 3 != 0) continue;
                foreach (float z in new[] { -1.08f, 1.08f })
                    b.Box(x, y + .5f, z, .065f, 1.0f, .061f, Paint.Green);
            }
            foreach (float z in new[] { -1.08f, 1.08f })
            {
                b.Beam(new Vector3(start, .92f, z), new Vector3(-2f, top + 1f, z), .077f, .075f, Paint.Green);
                b.Beam(new Vector3(start, .17f, z), new Vector3(-2f, top, z), .17f, .17f, Paint.Trim);
                b.Box(1.71f, 3.63f, z, .58f, 7.26f, .40f, Paint.Ivory);
                b.Box(-1.68f, 3.63f, z, .53f, 7.26f, .40f, Paint.Ivory);
                b.Fence(0, z, 3.60f, .87f, Paint.Green, top + .092f);
            }
            b.Box(0, top, 0, 4.10f, .31f, 2.69f, Paint.Cement);
            b.Box(.02f, 7.27f, 0, 4.02f, .16f, 2.88f, Paint.Green);
            b.CurvedCrown(4.14f, 7.30f, 7.38f, .75f, -1.45f, 1.45f, Paint.Green);
        }

        static void DrawApproachMarkings(FacadeBatch b)
        {
            // Narrow paint-line divider between lane centers, clear of the running lanes.
            foreach (float z in new[] { 1.8f, -1.3f })
            {
                b.Box(0, .108f, z, .35f, .21f, 2.98f, Paint.Gold);
                b.Box(0, .31f, z, .23f, .29f, 2.94f, Paint.Gold);
                for (int i = -2; i <= 2; i++)
                    foreach (float side in new[] { -.127f, .127f })
                        b.Box(side, .28f, z + i * .49f, .025f, .28f, .29f, Paint.Iron, 22f);
            }
            b.Box(0, .90f, -3.05f, .075f, 1.79f, .075f, Paint.Cement);
            b.Box(0, 1.33f, -3.06f, .94f, .98f, .07f, Paint.Trim);
            b.Box(0, 1.33f, -3.01f, .81f, .85f, .025f, Paint.Cement);
            foreach (float x in new[] { -2.18f, 4.10f })
            {
                const float z = -18.1f;
                b.Box(x, .014f, z + .7f, .116f, .007f, 2.22f, Paint.Trim);
                MarkingArm(x, -.40f); MarkingArm(x, .40f);
                void MarkingArm(float startX, float offset) => b.Beam(new Vector3(startX, .016f, z - .70f),
                    new Vector3(startX + offset, .016f, z + .11f), .13f, .009f, Paint.Trim);
            }
        }

        static void DrawSignal(FacadeBatch b)
        {
            b.Box(0f, 2.34f, .14f, .135f, 4.68f, .14f, Paint.Iron);
            b.Box(0f, 4.30f, .12f, .39f, .98f, .20f, Paint.Iron);
            for (int i = 0; i < 3; i++)
                b.Disc(0f, 4.62f - i * .31f, .006f, .215f, .215f, .06f, i == 0 ? Paint.Red : Paint.Stone);
        }
    }
}
#endif
