#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MalolosRush.EditorTools
{
    public static partial class JacintoFrontageBuilder
    {
        const string HallName = "08_Old_Municipal_Hall_1940";
        const float HallDepthScale = .81f, HallSetback = 1.03f;
        static readonly Vector3 HallInscriptionPosition = new Vector3(0f, 7.06f, -5.9f * HallDepthScale + HallSetback);

        [MenuItem("Tools/Malolos Rush/Map/Refine and relocate the municipal hall")]
        public static void RefineMunicipalHall()
        {
            var scene = SceneManager.GetSceneByPath(ScenePath);
            if (!scene.isLoaded || scene.isDirty || EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Open the saved GamePlay scene in Edit Mode.");

            var all = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).ToArray();
            var hall = all.Single(t => t.name == HallName);
            var coveredCorner = hall.parent.Find("07_Pariancillo_Covered_Forecourt");
            var oldBackdrop = all.Single(t => t.name == "Backdrop_Block_A" &&
                Vector3.Distance(t.position, new Vector3(-841.48f, 0, 599.99f)) < 1f);
            if (hall.Find("Municipal_Inscript") != null) throw new InvalidOperationException("The refined hall is already installed.");

            const string backup = "_Backups/JacintoMunicipalHall_20261130";
            Directory.CreateDirectory(backup);
            File.Copy(ScenePath, backup + "/GamePlay_before_" + DateTime.UtcNow.Ticks + ".unity");

            var staging = new GameObject("Temporary municipal hall mesh staging");
            try
            {
                using (var batch = new FacadeBatch(GetMaterial()))
                    batch.Place(staging.transform, HallName, Vector3.zero, 0f, DrawMunicipalHall);
            }
            finally { UnityEngine.Object.DestroyImmediate(staging); }

            Undo.RecordObject(hall, "Relocate the municipal hall");
            hall.SetPositionAndRotation(new Vector3(-855.3f, 0, 558.1f), Quaternion.identity);
            Hide(coveredCorner.gameObject);
            Undo.RecordObject(oldBackdrop.gameObject, "Restore backdrop at former hall lot");
            oldBackdrop.gameObject.SetActive(true);
            PrefabUtility.RecordPrefabInstancePropertyModifications(oldBackdrop.gameObject);

            var text = new GameObject("Municipal_Inscript");
            Undo.RegisterCreatedObjectUndo(text, "Add the hall inscription");
            text.transform.SetParent(hall, false);
            text.transform.localPosition = HallInscriptionPosition;
            var inscription = text.AddComponent<TextMesh>();
            inscription.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            inscription.anchor = TextAnchor.MiddleCenter;
            inscription.alignment = TextAlignment.Center;
            inscription.fontSize = 64;
            inscription.fontStyle = FontStyle.Bold;
            inscription.characterSize = .074f;
            inscription.color = new Color32(122, 47, 39, 255);
            inscription.text = "PAMAHALAANG BAYAN\nMALOLOS, BULAKAN\n1940";
            text.GetComponent<MeshRenderer>().sharedMaterial = inscription.font.material;

            var bounds = hall.GetComponent<MeshRenderer>().bounds;
            if (bounds.min.z < 548f || bounds.max.x > -838f ||
                bounds.min.x < hall.parent.Find("06_Casa_Blanca_de_Malolos").GetComponent<MeshRenderer>().bounds.max.x)
                throw new InvalidOperationException("Municipal hall does not fit the marked lot.");

            AssetDatabase.SaveAssets();
            if (!EditorSceneManager.SaveScene(scene, backup + "/GamePlay_refined_hall.unity", true))
                throw new InvalidOperationException("Unable to serialize the refined hall.");
        }

        [MenuItem("Tools/Malolos Rush/Map/Rebuild municipal hall architecture")]
        public static void RebuildMunicipalHallArchitecture()
        {
            var hall = GameObject.Find(HallName);
            if (hall == null) throw new InvalidOperationException("The municipal hall is not in the current scene.");
            var path = AssetDatabase.GetAssetPath(hall.GetComponent<MeshFilter>().sharedMesh);
            const string backup = "_Backups/JacintoMunicipalHall_20261130";
            Directory.CreateDirectory(backup);
            File.Copy(path, backup + "/MunicipalHall_before_" + DateTime.UtcNow.Ticks + ".asset");
            var staging = new GameObject("Temporary municipal hall mesh staging");
            try
            {
                using (var batch = new FacadeBatch(GetMaterial()))
                    batch.Place(staging.transform, Path.GetFileNameWithoutExtension(path), Vector3.zero, 0f, DrawMunicipalHall);
                var mesh = staging.transform.GetChild(0).GetComponent<MeshFilter>().sharedMesh;
                if (mesh.bounds.min.z < -10.10f || mesh.bounds.max.x > 17.3f)
                    throw new InvalidOperationException("The revised architecture extends beyond the hall lot.");
                EditorUtility.SetDirty(mesh);
                AssetDatabase.SaveAssets();
            }
            finally { UnityEngine.Object.DestroyImmediate(staging); }
        }

        [MenuItem("Tools/Malolos Rush/Map/Apply municipal hall forecourt")]
        public static void ApplyMunicipalForecourt()
        {
            var scene = SceneManager.GetSceneByPath(ScenePath);
            if (!scene.isLoaded || EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Open GamePlay in Edit Mode.");
            var hall = GameObject.Find(HallName);
            if (hall == null || hall.transform.Find("Municipal_Inscript") == null)
                throw new InvalidOperationException("Install the municipal hall first.");

            const string backup = "_Backups/MunicipalHallForecourt_20261130";
            Directory.CreateDirectory(backup);
            File.Copy(ScenePath, backup + "/GamePlay_before_" + DateTime.UtcNow.Ticks + ".unity");
            RebuildMunicipalHallArchitecture();

            var inscription = hall.transform.Find("Municipal_Inscript");
            Undo.RecordObject(inscription, "Align the inscription with the set-back facade");
            inscription.localPosition = HallInscriptionPosition;
            if (!EditorSceneManager.SaveScene(scene, backup + "/GamePlay_forecourt.unity", true))
                throw new InvalidOperationException("Unable to serialize the municipal forecourt.");
        }

        static void DrawMunicipalHall(FacadeBatch b)
        {
            // Recess the arcade between the two full-height side wings.
            const float wingWidth = 7.45f;
            const float wingX = 10.34f;
            const float wingFront = -4.20f;
            b.Box(0, 4.2f, 1.33f, 27.74f, 8.4f, 8.75f, Paint.Ivory);
            b.Box(0, 4.97f, -1.31f, 13.02f, 9.94f, 5.31f, Paint.Ivory);
            b.Box(0, 3.37f, -4.03f, 12.80f, 5.63f, .24f, Paint.Cream);

            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * wingX;
                b.Box(x, 4.38f, .44f, wingWidth, 8.76f, 9.28f, Paint.Ivory);
                b.Box(x, 8.74f, .40f, wingWidth + .14f, .27f, 9.44f, Paint.Cream);
                b.Box(x, 8.96f, .40f, wingWidth + .31f, .20f, 9.55f, Paint.Ivory);
                b.Box(x, 5.81f, wingFront, wingWidth, .15f, .38f, Paint.Cream);
                b.Box(x, 5.62f, wingFront, wingWidth, .07f, .25f, Paint.Trim);
                float edge = wingX + wingWidth * .5f;
                b.Box(side * edge, 5.81f, .42f, .33f, .15f, 9.34f, Paint.Cream);
                b.Box(side * (edge + .024f), 5.62f, .42f, .27f, .07f, 9.28f, Paint.Trim);
                for (int bay = 0; bay < 2; bay++)
                {
                    float z = -2.05f + bay * 3.40f;
                    HallSideWindow(b, side, edge, z, 6.96f, 1.53f, 1.44f);
                    HallSideWindow(b, side, edge, z, 3.18f, 1.53f, 2.21f);
                    b.Box(side * (edge + .34f), 7.97f, z, .75f, .20f, 1.92f, Paint.Ivory);
                    for (int bracket = -1; bracket <= 1; bracket += 2)
                        b.Box(side * (edge + .14f), 7.76f, z + bracket * .78f, .34f, .33f, .14f, Paint.Cream);
                }
                for (int bay = -1; bay <= 1; bay += 2)
                {
                    float bx = x + bay * 1.73f;
                    HallWindow(b, bx, 7.02f, wingFront, 1.52f, 1.44f);
                    b.Awning(bx, 8.03f, wingFront - .42f, 2.03f, Paint.Ivory);
                    HallWindow(b, bx, 3.19f, wingFront, 1.55f, 2.35f);
                }
                for (int end = -1; end <= 1; end += 2)
                    b.Box(x + end * 3.57f, 4.38f, wingFront - .025f, .23f, 8.76f, .20f, Paint.Cream);
            }

            // Broad fascia fixed above the recessed portico, aligned to the scene inscription.
            b.Box(0, 7.06f, -5.53f, 13.0f, 1.66f, .68f, Paint.Ivory);
            b.Box(0, 8.00f, -5.55f, 13.38f, .24f, .79f, Paint.Cream);
            b.Box(0, 8.16f, -5.51f, 13.46f, .10f, .77f, Paint.Ivory);
            b.Box(0, 6.19f, -5.55f, 13.52f, .24f, .90f, Paint.Cream);
            b.Box(0, 6.03f, -5.48f, 13.19f, .09f, .77f, Paint.Trim);
            b.Box(0, 5.94f, -4.83f, 13.02f, .19f, 2.26f, Paint.Cream);

            // The central crown is a continuous arc, with three groups of upper glazing.
            b.Box(0, 9.00f, -4.72f, 12.64f, 1.73f, 1.48f, Paint.Ivory);
            b.CurvedCrown(12.64f, 9.78f, 10.02f, .64f, -5.52f, -3.95f, Paint.Ivory);
            b.CurvedCrown(12.80f, 10.00f, 10.09f, .64f, -5.56f, -5.40f, Paint.Cream);
            for (int bay = -1; bay <= 1; bay++)
            {
                float x = bay * 3.71f;
                HallWindow(b, x, 8.98f + (bay == 0 ? .11f : 0), -5.49f, 3.14f, 1.43f);
            }
            for (int pier = -1; pier <= 1; pier += 2)
                b.Box(pier * 1.86f, 9.08f, -5.57f, .32f, 1.82f, .27f, Paint.Ivory);
            b.Box(0, 8.26f, -5.52f, 12.66f, .12f, .33f, Paint.Trim);

            for (int bay = -1; bay <= 1; bay++)
            {
                float x = bay * 3.82f;
                HallWindow(b, x, 4.82f, -4.19f, 2.65f, 1.50f);
                b.Box(x, 1.99f, -4.17f, 2.72f, 2.93f, .12f, Paint.Stone);
                b.Box(x, 2.0f, -4.25f, 2.48f, 2.70f, .08f, bay == 0 ? Paint.Timber : Paint.Glass);
                b.Box(x, 2.0f, -4.30f, .074f, 2.68f, .11f, Paint.Cream);
            }

            for (int i = 0; i < 4; i++)
            {
                float x = (i - 1.5f) * 3.82f;
                b.Box(x, 3.27f, -5.72f, .65f, 5.16f, .69f, Paint.Ivory);
                b.Box(x + .28f, 3.27f, -5.73f, .10f, 5.16f, .73f, Paint.Cream);
                b.Box(x, 5.80f, -5.74f, .96f, .19f, 1.02f, Paint.Cream);
                b.Box(x, 5.64f, -5.74f, .82f, .12f, .90f, Paint.Ivory);
                b.Box(x, .65f, -5.75f, .93f, .23f, .99f, Paint.Cream);
                b.Box(x, .49f, -5.75f, 1.05f, .16f, 1.09f, Paint.Ivory);
            }

            b.SetBackFrontage(HallDepthScale, HallSetback);
            DrawHallForecourt(b);
        }

        static void DrawHallForecourt(FacadeBatch b)
        {
            const float frontage = -5.99f;
            b.Box(0, -.008f, -4.43f, 27.36f, .08f, 3.12f, Paint.Trim);
            b.Box(0, .024f, frontage + .08f, 27.35f, .05f, .16f, Paint.Cream);
            for (int slab = -5; slab <= 5; slab++)
                b.Box(slab * 2.36f, .034f, -4.46f, .026f, .012f, 2.82f, Paint.Cement);

            // The shallow lower risers reach the sidewalk; the landing joins the three entrances.
            const int risers = 4;
            const float rise = .145f, tread = .31f;
            for (int step = 0; step < risers; step++)
            {
                float height = (step + 1) * rise;
                float depth = 2.72f - step * tread;
                b.Box(0f, height * .5f, -5.69f + step * tread + depth * .5f, 12.30f, height, depth,
                    step % 2 == 0 ? Paint.Cream : Paint.Trim);
                b.Box(0f, height - .021f, -5.69f + step * tread, 12.36f, .042f, .087f, Paint.Ivory);
            }
            b.Box(0f, .555f, -3.40f, 12.25f, .051f, 1.06f, Paint.Trim);
            foreach (int side in new[] { -1, 1 })
            {
                float x = side * 6.37f;
                b.Box(x, .20f, -4.96f, .32f, .39f, 1.66f, Paint.Cream, -12f);
                b.Box(x, .57f, -4.09f, .32f, .27f, .57f, Paint.Cream);
                b.Beam(new Vector3(x, .74f, -5.66f), new Vector3(x, 1.15f, -4.43f), .052f, .064f, Paint.Steel);
                b.Beam(new Vector3(x, 1.15f, -4.43f), new Vector3(x, 1.15f, -3.60f), .052f, .064f, Paint.Steel);
                for (int post = 0; post < 3; post++)
                {
                    float z = -5.58f + post * .77f;
                    b.Box(x, .44f + post * .172f, z, .046f, .61f, .046f, Paint.Steel);
                }
                HallPlantingBed(b, side * 9.95f, -4.83f);
                HallGlobeLamp(b, x + side * .94f, -4.20f);
            }

            // The real bust sits in a planted bed to the left of the entry.
            b.Box(-10.88f, .14f, -5.02f, 1.40f, .26f, 1.22f, Paint.Trim);
            b.Box(-10.88f, .99f, -5.02f, .80f, 1.59f, .74f, Paint.Brick);
            b.Box(-10.88f, 1.22f, -5.407f, .45f, .75f, .046f, Paint.Ivory);
            b.Box(-10.88f, 1.84f, -5.02f, 1.12f, .16f, .95f, Paint.Brick);
            b.Greenery(new Vector3(-10.88f, 2.15f, -5.06f), new Vector3(.62f, .45f, .37f), Paint.Green);
            b.Greenery(new Vector3(-10.89f, 2.47f, -5.09f), new Vector3(.34f, .42f, .35f), Paint.Green);

            Palm(b, -12.58f, -4.40f, 4.46f, .12f);
            Palm(b, 8.32f, -4.92f, 5.43f, .42f);
            HallCornerTree(b, 12.2f, -4.70f);
            b.Box(-7.04f, 5.55f, -4.98f, .073f, 11.10f, .071f, Paint.Steel);
            b.Box(-6.36f, 10.91f, -4.98f, 1.34f, .34f, .056f, Paint.Blue);
            b.Box(-6.36f, 10.58f, -4.98f, 1.34f, .34f, .056f, Paint.Red);
            b.Disc(-6.83f, 10.74f, -5.02f, .25f, .39f, .05f, Paint.Ivory);
        }

        static void HallPlantingBed(FacadeBatch b, float x, float z)
        {
            b.Box(x, .095f, z, 6.43f, .18f, 1.91f, Paint.Cream);
            b.Box(x, .187f, z, 6.16f, .064f, 1.62f, Paint.Olive);
            for (int i = 0; i < 8; i++)
            {
                float px = x - 2.76f + i * .78f;
                float pz = z + ((i % 3) - 1) * .18f;
                b.Greenery(new Vector3(px, .38f + .04f * (i % 3), pz),
                    new Vector3(1.13f, .50f + .10f * (i % 2), .94f), i % 2 == 0 ? Paint.Olive : Paint.Leaf);
                if (i % 2 == 0)
                    b.Greenery(new Vector3(px + .16f, .62f, pz + .06f),
                        new Vector3(.72f, .62f, .65f), Paint.Leaf);
            }
        }

        static void HallCornerTree(FacadeBatch b, float x, float z)
        {
            var fork = new Vector3(x + .14f, 2.88f, z + .04f);
            b.Beam(new Vector3(x, .20f, z), fork, .20f, .20f, Paint.Timber);
            b.Beam(fork - Vector3.up * .54f, fork + new Vector3(-.63f, .48f, .05f), .10f, .10f, Paint.Timber);
            b.Beam(fork - Vector3.up * .41f, fork + new Vector3(.62f, .43f, -.10f), .11f, .11f, Paint.Timber);
            for (int lobe = 0; lobe < 8; lobe++)
            {
                float angle = (lobe + .37f) * Mathf.PI / 4f;
                var center = new Vector3(x + .81f * Mathf.Cos(angle), 3.42f + (lobe % 3) * .19f,
                    z + .47f * Mathf.Sin(angle));
                b.Greenery(center, new Vector3(1.26f, .96f, 1.01f),
                    lobe % 3 == 0 ? Paint.Green : lobe % 2 == 0 ? Paint.Olive : Paint.Leaf);
            }
            b.Greenery(new Vector3(x + .11f, 4.04f, z), new Vector3(1.55f, .93f, 1.32f), Paint.Leaf);
        }

        static void HallGlobeLamp(FacadeBatch b, float x, float z)
        {
            b.Box(x, .10f, z, .36f, .20f, .34f, Paint.Cement);
            b.Box(x, 1.39f, z, .065f, 2.68f, .065f, Paint.Steel);
            for (int side = -1; side <= 1; side += 2)
            {
                b.Beam(new Vector3(x, 2.42f, z), new Vector3(x + side * .27f, 2.62f, z), .054f, .055f, Paint.Steel);
                b.Greenery(new Vector3(x + side * .27f, 2.78f, z), new Vector3(.31f, .34f, .31f), Paint.Ivory);
            }
        }

        static void HallWindow(FacadeBatch b, float x, float y, float z, float width, float height)
        {
            b.Box(x, y, z, width + .22f, height + .24f, .25f, Paint.Cream);
            b.Box(x, y, z - .135f, width, height, .08f, Paint.Glass);
            for (int bar = -2; bar <= 2; bar++)
                b.Box(x + bar * width / 6f, y, z - .185f, .042f, height, .055f, Paint.Trim);
            b.Box(x, y + height * .17f, z - .185f, width, .047f, .055f, Paint.Trim);
            b.Box(x, y - height * .18f, z - .185f, width, .047f, .055f, Paint.Trim);
            b.Box(x, y - height * .55f, z - .15f, width + .28f, .12f, .36f, Paint.Ivory);
        }

        static void HallSideWindow(FacadeBatch b, int side, float edge, float z, float y, float width, float height)
        {
            b.Box(side * edge, y, z, .23f, height + .23f, width + .22f, Paint.Cream);
            b.Box(side * (edge + .133f), y, z, .07f, height, width, Paint.Glass);
            for (int i = -1; i <= 1; i++)
                b.Box(side * (edge + .178f), y, z + i * width / 4f, .056f, height, .046f, Paint.Trim);
            b.Box(side * (edge + .177f), y + height * .16f, z, .055f, .045f, width, Paint.Trim);
            b.Box(side * (edge + .16f), y - height * .55f, z, .34f, .12f, width + .24f, Paint.Ivory);
        }

        static void Palm(FacadeBatch b, float x, float z, float height, float lean)
        {
            var start = new Vector3(x, .19f, z);
            var middle = start + new Vector3(lean * .26f, height * .50f, 0f);
            var crown = start + new Vector3(lean, height, .08f);
            b.Beam(start, middle, .21f, .22f, Paint.Timber);
            b.Beam(middle, crown, .15f, .17f, Paint.Timber);
            b.Greenery(crown - Vector3.up * .13f, new Vector3(.37f, .46f, .35f), Paint.Olive);
            for (int i = 0; i < 12; i++)
            {
                float angle = (i + .15f) * Mathf.PI / 6f;
                var direction = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                b.PalmFrond(crown, direction, 1.15f + (i % 4) * .205f, .135f + (i % 2) * .035f,
                    i % 3 == 0 ? Paint.Olive : Paint.Leaf);
            }
        }
    }
}
#endif