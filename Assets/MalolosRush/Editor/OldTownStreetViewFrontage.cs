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
        const string OldTownFrontageRoot = "Old_Town_Street_View_Frontage";

        [MenuItem("Tools/Malolos Rush/Map/Build Old Town Street View Frontage")]
        public static void InstallOldTownStreetViewFrontage()
        {
            var scene = SceneManager.GetActiveScene();
            if (scene.path != ScenePath || scene.isDirty || EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Open the saved GamePlay scene in Edit Mode.");
            var environment = scene.GetRootGameObjects().Single(g => g.name == "_Environment").transform;
            var existingRoot = environment.Find(OldTownFrontageRoot);
            var backdrop = environment.Find("Backdrop");
            var replaced = existingRoot != null ? Array.Empty<GameObject>() : new[]
            {
                FindFiller(backdrop, "Backdrop_Block_B (2)", -1001.7f, 488.1f),
                FindFiller(backdrop, "Backdrop_Block_B (1)", -998.9f, 488.5f),
                FindFiller(backdrop, "Backdrop_Block_B", -883.1f, 392.9f),
                FindFiller(backdrop, "Backdrop_Block_C", -861.3f, 392.7f)
            };

            const string backup = "_Backups/OldTownStreetView_20261201";
            Directory.CreateDirectory(backup);
            File.Copy(ScenePath, backup + "/GamePlay_before_" + DateTime.UtcNow.Ticks + ".unity");
            Undo.IncrementCurrentGroup();
            int undoGroup = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Dress the old town streets");
            var root = existingRoot != null ? existingRoot.gameObject : new GameObject(OldTownFrontageRoot);
            var staging = root;
            if (existingRoot == null)
            {
                Undo.RegisterCreatedObjectUndo(root, "Dress the old town streets");
                root.transform.SetParent(environment, false);
            }
            else
            {
                staging = new GameObject("Old town mesh staging") { hideFlags = HideFlags.HideAndDontSave };
            }

            try
            {
                using var batch = new FacadeBatch(GetMaterial());
                // World positions follow the saved roads and the existing landmark lots.
                Place("Bahay_Masonry_Lane", -1001.38f, 509.2f, 90, DrawBahayWall, b => b.min.x > -1001.70f);
                Place("Bahay_South_Street_Houses", -980.3f, 488.7f, 0, DrawBahayHouses, b => b.min.z > 488.30f);
                Place("Canlapan_Wall_And_Lanterns", -884.30f, 448.0f, 90,
                    b => DrawChurchyardEdge(b, 33f, false), b => b.min.x > -884.70f);
                Place("Canlapan_Awning_Shops", -901.65f, 449.2f, -90, DrawCanlapanShops,
                    b => b.max.x < -901.30f && b.min.z > 440.2f && b.max.z < 456f);
                Place("Alonzo_Courtyard_Gate", -853.65f, 425.32f, 0,
                    b => DrawChurchyardEdge(b, 53f, true), b => b.min.z > 424.90f);
                Place("Alonzo_Houses_West", -869.3f, 407.95f, 180,
                    b => DrawAlonzoHouses(b, Paint.Peach, Paint.Red), b => b.max.z < 408.30f);
                Place("Alonzo_Houses_East", -840.2f, 407.95f, 180,
                    b => DrawAlonzoHouses(b, Paint.Ivory, Paint.Green), b => b.max.z < 408.30f);
                Place("Estrella_Upper_Balconies", -805.55f, 438.1f, 90,
                    b => DrawEstrellaShops(b, false), b => b.min.x > -805.90f && b.min.z > 424.90f);
                Place("Estrella_Glass_Storefronts", -805.55f, 458.8f, 90,
                    b => DrawEstrellaShops(b, true), b => b.min.x > -805.90f && b.min.z > 455.50f && b.max.z < 462.06f);
                Place("Lucero_Bakery_Frontage", -784.55f, 488.64f, 0, DrawLuceroBakery,
                    b => b.min.z > 488.30f && b.min.x > -789.20f && b.max.x < -779.80f);
                Place("Lucero_Blue_Canopy", -773.60f, 471.35f, 180, DrawLuceroCanopy,
                    b => b.max.z < 471.70f && b.min.x > -776.55f && b.max.x < -770.48f);

                foreach (var item in replaced) Hide(item);
                if (staging != root)
                {
                    UnityEngine.Object.DestroyImmediate(staging);
                    staging = root;
                }
                AssetDatabase.SaveAssets();
                if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save GamePlay.");
                Undo.CollapseUndoOperations(undoGroup);
                Selection.activeGameObject = root;

                void Place(string name, float x, float z, float yaw, Action<FacadeBatch> draw, Func<Bounds, bool> clearsRoad)
                {
                    var position = new Vector3(x, 0, z);
                    var lot = existingRoot != null ? existingRoot.Find(name) : null;
                    if (lot != null)
                    {
                        Undo.RegisterCompleteObjectUndo(lot.GetComponent<MeshFilter>().sharedMesh, "Bake old town frontage");
                        batch.Place(staging.transform, name, position, yaw, draw);
                        Undo.RecordObject(lot, "Fit old town frontage to its lot");
                        lot.SetPositionAndRotation(position, Quaternion.Euler(0, yaw, 0));
                    }
                    else
                    {
                        batch.Place(root.transform, name, position, yaw, draw);
                        lot = root.transform.GetChild(root.transform.childCount - 1);
                        if (existingRoot != null) Undo.RegisterCreatedObjectUndo(lot.gameObject, "Dress the old town streets");
                    }
                    var renderer = lot.GetComponent<MeshRenderer>();
                    var mesh = lot.GetComponent<MeshFilter>().sharedMesh;
                    if (!clearsRoad(renderer.bounds) || mesh.subMeshCount != 1 || mesh.GetIndexCount(0) > 7500)
                        throw new InvalidOperationException($"{name} crosses a lot boundary or exceeds its mesh budget.");
                    renderer.shadowCastingMode = ShadowCastingMode.Off;
                }
            }
            catch
            {
                Undo.RevertAllDownToGroup(undoGroup);
                throw;
            }
            finally
            {
                if (staging != root) UnityEngine.Object.DestroyImmediate(staging);
            }
        }

        static GameObject FindFiller(Transform backdrop, string name, float minX, float minZ)
        {
            return backdrop.Cast<Transform>().Where(t => t.name == name && t.gameObject.activeSelf).Single(t =>
            {
                var renderers = t.GetComponentsInChildren<Renderer>().Where(r => r.enabled).ToArray();
                return renderers.Length > 0 && Mathf.Abs(renderers.Min(r => r.bounds.min.x) - minX) < .15f &&
                       Mathf.Abs(renderers.Min(r => r.bounds.min.z) - minZ) < .15f;
            }).gameObject;
        }

        static void DrawBahayWall(FacadeBatch b)
        {
            const float width = 38.2f;
            b.Box(0, .28f, .42f, width, .55f, .66f, Paint.Stone);
            b.Box(0, 1.45f, .45f, width, 1.85f, .48f, Paint.Cement);
            for (int row = 0; row < 5; row++)
            {
                float y = .64f + .35f * row;
                b.Box(0, y, .202f, width, .028f, .022f, Paint.Stone);
                for (int pier = -11; pier <= 11; pier++)
                {
                    float x = pier * 1.63f + row % 2 * .815f;
                    b.Box(x, y + .175f, .205f, .029f, .346f, .018f, Paint.Stone);
                }
            }
            for (int pier = -3; pier <= 3; pier++)
                b.Box(pier * 5.5f, 1.21f, .22f, .27f, 2.42f, .30f, Paint.Trim);
            b.Box(-.15f, 2.37f, .48f, width + .24f, .18f, .93f, Paint.Stone);
            foreach (float x in new[] { -13.9f, -3f, 8.1f, 14.2f })
            {
                b.Window(x, 1.81f, .15f, .70f, .45f, Paint.Timber);
                b.Box(x, 1.82f, -.055f, .68f, .05f, .04f, Paint.Iron);
            }
            b.Box(-7f, 1.52f, 2.12f, 21.0f, 3.04f, 3.08f, Paint.Stone);
            b.Box(-7f, 2.95f, 2.18f, 21.5f, .12f, 3.85f, Paint.Iron, -8);
            b.Box(10.8f, 1.28f, .12f, 2.6f, 2.30f, .22f, Paint.Green);
            for (int i = -2; i <= 2; i++) b.Box(10.8f + i * .48f, 1.28f, 0, .04f, 2.25f, .04f, Paint.Stone);
        }

        static void DrawBahayHouses(FacadeBatch b)
        {
            DrawHouse(b, -12.7f, 10.7f, 4.7f, Paint.Ivory, Paint.Green);
            DrawHouse(b, 0, 12.25f, 6.0f, Paint.Cream, Paint.Brick);
            DrawHouse(b, 13.25f, 11.2f, 4.8f, Paint.Peach, Paint.Rust);
            b.Box(-13.5f, .86f, .26f, 4.75f, 1.72f, .35f, Paint.Brick);
            b.Box(-13.5f, 1.76f, .26f, 4.97f, .15f, .51f, Paint.Trim);
        }

        static void DrawHouse(FacadeBatch b, float x, float width, float height, Paint wall, Paint roof)
        {
            b.Box(x, height * .5f, 6.55f, width, height, 7.9f, wall);
            b.Box(x, height + .20f, 4.56f, width + .45f, .18f, 4.09f, roof, -12);
            b.Box(x, height + .20f, 8.53f, width + .45f, .18f, 4.09f, roof, 12);
            b.Box(x, .06f, 1.45f, width, .12f, 2.80f, Paint.Trim);
            b.Box(x, 1.09f, 2.54f, 1.00f, 2.16f, .16f, Paint.Timber);
            foreach (float side in new[] { -1f, 1f })
            {
                float bay = x + side * width * .29f;
                b.Window(bay, 1.63f, 2.58f, 1.78f, .97f, Paint.Ivory);
                b.Window(bay, height - 1.25f, 2.58f, 1.86f, 1.22f, Paint.Trim);
                b.Box(bay, height - .58f, 2.35f, 2.08f, .12f, .57f, roof, -10);
                b.Box(x + side * (width * .49f), .96f, .25f, .32f, 1.92f, .43f, Paint.Cream);
                b.Box(x + side * (width * .49f), 1.95f, .25f, .45f, .13f, .56f, Paint.Ivory);
                b.Fence(x + side * width * .335f, .22f, width * .28f, .89f, Paint.Iron, .70f);
                b.Box(x + side * width * .335f, .35f, .23f, width * .28f, .70f, .29f, wall);
            }
            float opening = width * .38f;
            b.Box(x, .77f, .25f, opening, 1.54f, .13f, Paint.Iron);
            b.Box(x, 1.31f, .17f, opening - .17f, .10f, .06f, Paint.Steel);
            b.Box(x, .24f, .17f, opening - .17f, .12f, .06f, Paint.Steel);
            b.Box(x, .77f, .17f, .06f, 1.50f, .055f, Paint.Steel);
        }

        static void DrawChurchyardEdge(FacadeBatch b, float width, bool gate)
        {
            int bays = gate ? 9 : 6;
            float step = width / bays;
            for (int i = 0; i < bays; i++)
            {
                float x = (i + .5f) * step - width * .5f;
                if (gate && i == bays / 2)
                {
                    b.Fence(x, .04f, step, 1.59f, Paint.Iron);
                    b.Box(x, .23f, .045f, step, .46f, .15f, Paint.Iron);
                    continue;
                }
                b.Box(x, .98f, .18f, step, 1.96f, .33f, Paint.Cream);
                b.Box(x, .23f, .14f, step, .46f, .39f, Paint.Trim);
                b.Box(x, .55f, .115f, step, .075f, .45f, Paint.Ivory);
                b.Box(x, 1.97f, .18f, step, .14f, .47f, Paint.Brick);
                for (int vent = -3; vent <= 3; vent++)
                    b.Box(x + vent * .33f, 1.65f, .008f, .23f, .12f, .02f, Paint.Stone);
            }
            for (int i = 0; i <= bays; i++)
            {
                float x = -width * .5f + i * step;
                b.Box(x, 1.08f, .13f, .33f, 2.16f, .50f, Paint.Trim);
                b.Box(x, 2.18f, .13f, .46f, .15f, .61f, Paint.Ivory);
                if (i % 3 == 1) DrawStreetLantern(b, x, -.20f);
            }
        }

        static void DrawStreetLantern(FacadeBatch b, float x, float z)
        {
            b.Box(x, .15f, z, .26f, .30f, .24f, Paint.Iron);
            b.Box(x, 1.49f, z, .081f, 2.68f, .082f, Paint.Iron);
            b.Box(x, 2.76f, z, .205f, .14f, .20f, Paint.Iron);
            b.Box(x, 2.96f, z, .16f, .27f, .155f, Paint.Ivory);
            b.Box(x, 3.13f, z, .235f, .08f, .23f, Paint.Iron);
            b.Box(x, 3.21f, z, .105f, .08f, .10f, Paint.Iron);
        }

        static void DrawAlonzoHouses(FacadeBatch b, Paint plaster, Paint roof)
        {
            DrawHouse(b, -6.9f, 13.05f, 7.8f, plaster, roof);
            DrawHouse(b, 6.9f, 13.6f, 5.3f, Paint.Cream, Paint.Brick);
        }

        static void DrawCanlapanShops(FacadeBatch b)
        {
            b.Box(0, 2.42f, 4.18f, 12.9f, 4.84f, 6.4f, Paint.Stone);
            b.Box(0, 4.83f, 4.10f, 13.28f, .19f, 6.82f, Paint.Blue);
            for (int i = -1; i <= 1; i++)
            {
                float x = i * 4.27f;
                b.Window(x, 1.21f, .92f, 3.45f, 2.09f, i == 0 ? Paint.Timber : Paint.Cream);
                b.Window(x, 3.68f, .92f, 1.6f, 1.12f, Paint.Trim);
                b.Box(x, 2.56f, .50f, 4.13f, .14f, 1.12f, i == 0 ? Paint.Gold : Paint.Blue, -9);
                b.Box(x, 2.82f, .61f, 2.55f, .35f, .14f, i == 0 ? Paint.Gold : Paint.Green);
            }
        }

        static void DrawEstrellaShops(FacadeBatch b, bool glassCorner)
        {
            float height = glassCorner ? 10.2f : 8.75f;
            float bayWidth = glassCorner ? 3f : 5f;
            int bays = glassCorner ? 2 : 4;
            float width = bayWidth * bays;
            b.Box(0, height / 2, 5.55f, width, height, 9.7f, glassCorner ? Paint.Ivory : Paint.Cream);
            b.Box(0, height, 5.55f, width + .25f, .22f, 10.02f, Paint.Trim);
            b.Box(0, .055f, .82f, width, .11f, 1.52f, Paint.Stone);
            for (int i = 0; i < bays; i++)
            {
                float x = (i - (bays - 1) * .5f) * bayWidth;
                var fascia = glassCorner ? Paint.Iron : (i == 1 ? Paint.Green : i == 2 ? Paint.Timber : Paint.Brick);
                b.Window(x, 1.44f, .66f, bayWidth - .69f, 2.64f, Paint.Ivory);
                b.Box(x, 3.03f, .53f, bayWidth - .08f, .67f, .47f, fascia);
                b.Box(x, 3.02f, .286f, bayWidth * .55f, .078f, .027f, Paint.Ivory);
                b.Box(x, 3.55f, .68f, bayWidth - .03f, .13f, .89f, Paint.Trim);
                for (int floor = 0; floor < 2; floor++)
                {
                    float y = 4.89f + floor * 2.34f;
                    b.Window(x - bayWidth * .21f, y, .67f, bayWidth * .36f, 1.65f, Paint.Trim);
                    b.Window(x + bayWidth * .21f, y, .67f, bayWidth * .36f, 1.65f, Paint.Trim);
                    if (!glassCorner) b.Fence(x, .31f, bayWidth - .45f, .56f, Paint.Iron, y - .91f);
                }
            }
            if (glassCorner)
                for (int bay = 0; bay < 8; bay++)
                    b.Box(-width * .5f - .02f, 6.05f, 1.4f + bay * 1.02f, .10f, 3.85f, .90f, Paint.Blue);
        }

        static void DrawLuceroBakery(FacadeBatch b)
        {
            b.Box(0, 2.34f, 3.82f, 8.55f, 4.68f, 6.22f, Paint.Peach);
            b.Box(0, 4.69f, 3.82f, 8.84f, .18f, 6.65f, Paint.Rust, -5);
            b.Box(0, 2.75f, .48f, 8.44f, .48f, .55f, Paint.Gold);
            b.Box(0, 2.76f, .198f, 6.7f, .20f, .021f, Paint.Ivory);
            b.Box(0, 2.41f, .58f, 8.61f, .14f, 1.4f, Paint.Gold, -8);
            b.Window(-2.0f, 1.2f, .68f, 3.3f, 2.1f, Paint.Ivory);
            b.Window(2.07f, 1.2f, .68f, 3.62f, 2.1f, Paint.Timber);
            b.Window(0, 3.74f, .68f, 3.80f, .79f, Paint.Trim);
            for (int i = 0; i < 3; i++) ProduceBox(b, 1.36f + i * 1.13f, .46f, i == 1 ? Paint.Olive : Paint.Gold);
        }

        static void DrawLuceroCanopy(FacadeBatch b)
        {
            b.Box(0, .03f, 2.61f, 5.54f, .06f, 5.22f, Paint.Stone);
            foreach (int i in new[] { -1, 1 })
            {
                float x = i * 2.55f;
                b.Box(x, 1.40f, .26f, .13f, 2.80f, .135f, Paint.Iron);
                b.Box(x, 1.40f, 4.78f, .13f, 2.8f, .135f, Paint.Iron);
            }
            b.Box(0, 3.0f, 1.32f, 5.65f, .14f, 2.69f, Paint.Blue, -12);
            b.Box(0, 3.0f, 3.96f, 5.65f, .14f, 2.69f, Paint.Blue, 12);
            b.Box(0, 2.75f, .02f, 5.68f, .20f, .10f, Paint.Steel);
            b.Box(1.12f, 1.17f, 4.83f, 2.80f, 2.20f, .17f, Paint.Trim);
            ProduceBox(b, 1.30f, 1.34f, Paint.Red);
            ProduceBox(b, 1.30f, 2.45f, Paint.Olive);
            ParkedTricycle(b, -1.15f, 2.10f, Paint.Gold);
        }

        static void ProduceBox(FacadeBatch b, float x, float z, Paint produce)
        {
            b.Box(x, .24f, z, .93f, .45f, .65f, Paint.Timber);
            b.Box(x, .44f, z, .80f, .19f, .52f, produce);
            b.Box(x, .31f, z - .33f, .96f, .048f, .03f, Paint.Rust);
            b.Box(x, .14f, z - .33f, .96f, .048f, .03f, Paint.Rust);
        }
    }
}
#endif
