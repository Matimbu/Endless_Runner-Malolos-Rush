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
        const string StoreName = "Pariancillo_Convenience_Store";

        [MenuItem("Tools/Malolos Rush/Map/Install the Pariancillo convenience store")]
        public static void InstallPariancilloStore()
        {
            var scene = SceneManager.GetSceneByPath(ScenePath);
            if (!scene.isLoaded || EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Open GamePlay in Edit Mode.");
            var frontage = GameObject.Find(RootName).transform;
            var casa = frontage.Find("06_Casa_Blanca_de_Malolos").GetComponent<MeshRenderer>().bounds;
            var hall = frontage.Find(HallName).GetComponent<MeshRenderer>().bounds;
            if (frontage.Find(StoreName) != null) throw new InvalidOperationException("The store already exists.");
            const float storeWidth = 6.02f, buildingMargin = .10f;
            if (hall.min.x - casa.max.x < storeWidth + 2f * buildingMargin)
                throw new InvalidOperationException("The lot beside the hall is too narrow for the store.");

            const string backup = "_Backups/PariancilloStore_20261130";
            Directory.CreateDirectory(backup);
            File.Copy(ScenePath, backup + "/GamePlay_before_" + DateTime.UtcNow.Ticks + ".unity");

            var position = new Vector3((casa.max.x + hall.min.x) * .5f, 0, 555.0f);
            using (var batch = new FacadeBatch(GetMaterial()))
                batch.Place(frontage, StoreName, position, 0f, DrawPariancilloStore);
            var store = frontage.GetChild(frontage.childCount - 1).gameObject;
            Undo.RegisterCreatedObjectUndo(store, "Place the convenience store beside the hall");
            var renderer = store.GetComponent<MeshRenderer>();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            var mesh = store.GetComponent<MeshFilter>().sharedMesh;
            if (renderer.bounds.min.x <= casa.max.x || renderer.bounds.max.x >= hall.min.x ||
                renderer.bounds.min.z < 548.3f || renderer.bounds.max.z > 562f || mesh.subMeshCount != 1 ||
                mesh.GetIndexCount(0) > 15000)
                throw new InvalidOperationException("The store does not fit the lot or geometry budget.");

            AssetDatabase.SaveAssets();
            if (!EditorSceneManager.SaveScene(scene, backup + "/GamePlay_with_pariancillo_store.unity", true))
                throw new InvalidOperationException("Could not serialize the convenience store.");
            Debug.Log("Placed the one-mesh convenience store, covered forecourt and two parked tricycles beside the hall.");
        }

        [MenuItem("Tools/Malolos Rush/Map/Rebuild the Pariancillo store mesh")]
        public static void RebuildPariancilloStore()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || GameObject.Find(StoreName) == null)
                throw new InvalidOperationException("Open the scene with the installed store in Edit Mode.");
            var temporary = new GameObject("Temporary Pariancillo mesh staging");
            try
            {
                using (var batch = new FacadeBatch(GetMaterial()))
                    batch.Place(temporary.transform, StoreName, Vector3.zero, 0f, DrawPariancilloStore);
                AssetDatabase.SaveAssets();
            }
            finally { UnityEngine.Object.DestroyImmediate(temporary); }
        }

        static void DrawPariancilloStore(FacadeBatch b)
        {
            // Fit the striped corner shop and covered parking into their shared narrow frontage.
            b.Box(0, .012f, -.16f, 6.02f, .079f, 11.80f, Paint.Brick);
            b.Box(0f, .026f, -6.324f, 6.02f, .05f, .542f, Paint.Brick);
            b.Box(0f, .053f, -6.033f, 6.02f, .008f, .022f, Paint.Rust);
            b.Box(1.75f, .054f, .86f, 2.42f, .009f, 8.82f, Paint.Rust);
            for (int row = 0; row < 10; row++)
                b.Box(0, .053f, -5.62f + row * 1.12f, 5.99f, .006f, .018f, Paint.Rust);
            foreach (float seam in new[] { -2.05f, -1.05f, -.05f })
                b.Box(seam, .056f, -.14f, .018f, .006f, 11.75f, Paint.Rust);

            // Two low wings, a shop inside and an open-sided covered tricycle forecourt.
            b.Box(-1.22f, 1.57f, 1.12f, 3.55f, 3.05f, 8.27f, Paint.Peach);
            b.Box(-1.22f, 3.52f, .49f, 3.58f, .17f, 9.35f, Paint.Cement);
            b.Box(-1.21f, 3.18f, -3.30f, 3.57f, .68f, .68f, Paint.Ivory);
            b.Box(.53f, 3.18f, .31f, .135f, .68f, 7.26f, Paint.Ivory);
            for (int stripe = 0; stripe < 3; stripe++)
            {
                Paint paint = stripe == 2 ? Paint.Gold : stripe == 1 ? Paint.Green : Paint.Red;
                float y = 2.97f + stripe * .177f;
                b.Box(-1.21f, y, -3.654f, 3.58f, .083f, .033f, paint);
                b.Box(.606f, y, -.20f, .033f, .083f, 6.89f, paint);
            }

            // Glass storefront, central door, and flat silhouettes for the interior shelves.
            for (int bay = 0; bay < 3; bay++)
            {
                float x = -2.39f + bay * 1.17f;
                b.Box(x, 1.54f, -3.05f, 1.12f, 2.58f, .17f, Paint.Timber);
                b.Box(x, 1.55f, -3.148f, .91f, 2.28f, .05f, bay == 1 ? Paint.Steel : Paint.Glass);
                b.Box(x, 2.41f, -3.173f, .89f, .035f, .022f, Paint.Trim);
                if (bay == 1)
                {
                    b.Box(x, 1.53f, -3.177f, .028f, 2.22f, .028f, Paint.Trim);
                    b.Box(x + .084f, 1.31f, -3.20f, .026f, .27f, .041f, Paint.Ivory);
                    b.Box(x - .084f, 1.31f, -3.20f, .026f, .27f, .041f, Paint.Ivory);
                }
                else
                {
                    for (int shelf = 0; shelf < 3; shelf++)
                    {
                        float y = .78f + shelf * .32f;
                        b.Box(x, y, -3.181f, .82f, .037f, .023f, Paint.Cement);
                        for (int parcel = 0; parcel < 4; parcel++)
                            b.Box(x - .31f + parcel * .21f, y + .082f, -3.183f, .13f, .12f, .019f,
                                (parcel + shelf) % 3 == 0 ? Paint.Brick : Paint.Blue);
                    }
                }
            }
            for (int post = 0; post < 4; post++)
                b.Box(-2.96f + post * 1.176f, 1.48f, -3.22f, .072f, 2.71f, .16f, Paint.Brick);
            b.Box(-1.22f, .135f, -3.33f, 3.42f, .15f, .61f, Paint.Trim);
            b.Box(-1.22f, .075f, -3.59f, 3.51f, .15f, .31f, Paint.Cement);
            b.Box(-2.41f, .49f, -3.83f, .93f, .10f, .35f, Paint.Rust);
            b.Box(-2.73f, .26f, -3.83f, .06f, .43f, .055f, Paint.Iron);
            b.Box(-2.10f, .26f, -3.83f, .06f, .43f, .055f, Paint.Iron);
            b.Box(-.11f, .34f, -3.86f, .30f, .59f, .30f, Paint.Olive);
            StoreSign(b);

            b.Box(1.78f, 3.06f, .20f, 2.37f, .115f, 9.60f, Paint.Trim, -2f);
            b.Box(1.78f, 2.95f, -4.54f, 2.37f, .285f, .15f, Paint.Timber);
            for (int p = 0; p < 4; p++)
            {
                float z = -4.48f + p * 3.11f;
                b.Box(2.91f, 1.43f, z, .084f, 2.82f, .084f, Paint.Iron);
                b.Box(2.9f, .10f, z, .19f, .15f, .19f, Paint.Cement);
                b.Box(1.79f, 2.92f, z, 2.29f, .073f, .072f, Paint.Timber);
            }
            b.Box(2.90f, 2.89f, .25f, .08f, .10f, 9.54f, Paint.Timber, -2f);
            b.Box(1.80f, .89f, 4.86f, 2.28f, 1.75f, .22f, Paint.Cement);
            b.Box(2.86f, .058f, .20f, .068f, .008f, 8.23f, Paint.Gold);
            for (int row = 0; row < 2; row++)
                b.Box(1.83f, .059f, -3.13f + row * 3.06f, 1.88f, .010f, .065f, Paint.Gold);

            ParkedTricycle(b, 1.79f, -1.64f, Paint.Gold);
            ParkedTricycle(b, 1.78f, 1.43f, Paint.Green);
        }

        static void StoreSign(FacadeBatch b)
        {
            // The fictional name is drawn into the shared mesh, including its fascia badge.
            b.Box(-1.22f, 3.179f, -3.678f, 1.29f, .42f, .05f, Paint.Ivory);
            b.Box(-1.22f, 3.171f, -3.709f, 1.19f, .315f, .024f, Paint.Green);
            string[] glyphs = { "111/001/001/101/111", "010/101/111/101/101", "111/100/100/100/111",
                "111/010/010/010/111", "101/111/111/111/101", "111/010/010/010/010", "111/101/101/101/111" };
            const float unit = .038f;
            for (int letter = 0; letter < glyphs.Length; letter++)
            {
                var rows = glyphs[letter].Split('/');
                for (int row = 0; row < rows.Length; row++)
                {
                    for (int start = 0; start < rows[row].Length;)
                    {
                        if (rows[row][start] == '0') { start++; continue; }
                        int end = start + 1;
                        while (end < rows[row].Length && rows[row][end] == '1') end++;
                        float x = -1.22f + (-13f + letter * 4f + (start + end - 1) * .5f) * unit;
                        b.Box(x, 3.171f + (2f - row) * unit, -3.727f, (end - start) * unit, unit, .01f, Paint.Ivory);
                        start = end;
                    }
                }
            }
        }

        static void ParkedTricycle(FacadeBatch b, float x, float z, Paint panel)
        {
            // Three wheels, a motorcycle nose, and a roofed passenger sidecar.
            float bike = x + .34f, cab = x - .28f;
            const float wheelY = .269f;
            b.Wheel(bike, wheelY, z - .90f, .44f, .105f, Paint.Iron);
            b.Wheel(bike, wheelY, z + .65f, .44f, .115f, Paint.Iron);
            b.Wheel(cab - .39f, wheelY, z + .33f, .45f, .113f, Paint.Iron);
            b.Wheel(bike + .06f, wheelY, z - .90f, .27f, .024f, Paint.Trim);
            b.Wheel(bike + .06f, wheelY, z + .65f, .27f, .024f, Paint.Trim);
            b.Wheel(cab - .454f, wheelY, z + .33f, .27f, .024f, Paint.Trim);
            b.Beam(new Vector3(bike, .31f, z - .88f), new Vector3(bike, .96f, z - .59f), .082f, .055f, Paint.Steel);
            b.Box(bike, .77f, z - .26f, .29f, .31f, .65f, panel, -7f);
            b.Box(bike, .60f, z + .18f, .27f, .27f, .67f, Paint.Steel);
            b.Box(bike, .89f, z + .26f, .31f, .13f, .52f, Paint.Iron);
            b.Box(bike, .99f, z - .67f, .39f, .064f, .073f, Paint.Iron);
            b.Box(bike, .91f, z - .76f, .177f, .16f, .08f, Paint.Ivory);
            b.Box(bike, .61f, z + .76f, .192f, .105f, .075f, Paint.Red);
            b.Box((bike + cab) * .5f, .30f, z + .29f, .78f, .07f, .19f, Paint.Steel);

            b.Box(cab, .53f, z + .07f, .74f, .36f, 1.43f, panel);
            b.Box(cab, .72f, z - .62f, .69f, .36f, .19f, panel, -14f);
            b.Box(cab, .84f, z + .38f, .61f, .16f, .44f, Paint.Iron);
            b.Box(cab, 1.00f, z + .59f, .68f, .48f, .095f, panel);
            b.Box(cab, 1.07f, z - .66f, .66f, .37f, .052f, Paint.Steel, -13f);
            b.Box(cab, 1.065f, z - .692f, .53f, .275f, .031f, Paint.Glass, -13f);
            for (int side = -1; side <= 1; side += 2)
            {
                float px = cab + side * .325f;
                b.Box(px, 1.14f, z + .54f, .043f, .70f, .048f, Paint.Iron);
                b.Beam(new Vector3(px, .87f, z - .63f), new Vector3(px, 1.45f, z - .45f), .044f, .042f, Paint.Steel);
            }
            b.Box(cab, 1.46f, z + .04f, .88f, .095f, 1.39f, Paint.Iron, -3f);
            b.Box(cab, 1.504f, z + .04f, .68f, .053f, 1.23f, Paint.Steel, -3f);
            b.Box(cab - .36f, .67f, z + .32f, .19f, .105f, .65f, panel);
        }
    }
}
#endif