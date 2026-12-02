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
        const string EstrellaRoot = "Estrella_Street_Connector";
        const float StreetX = -891.6f;
        const float BarrierWidth = 7.4f;

        [MenuItem("Tools/Malolos Rush/Map/Install Estrella Street Connector")]
        public static void InstallEstrella()
        {
            var scene = SceneManager.GetSceneByPath(ScenePath);
            if (!scene.isLoaded || EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Open GamePlay in Edit Mode.");
            var all = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Transform>(true)).ToArray();
            if (all.Any(t => t.name == EstrellaRoot)) throw new InvalidOperationException("Estrella Street is already installed.");
            var environment = all.Single(t => t.name == "_Environment");
            var homes = all.Single(t => t.name == "Cathedral_Roadside_Homes_v01");

            Directory.CreateDirectory("_Backups/EstrellaConnector_20261130");
            File.Copy(ScenePath, "_Backups/EstrellaConnector_20261130/GamePlay_before_" + DateTime.UtcNow.Ticks + ".unity");
            var root = new GameObject(EstrellaRoot);
            Undo.RegisterCreatedObjectUndo(root, "Install Estrella connector");
            root.transform.SetParent(environment, false);
            using (var batch = new FacadeBatch(GetMaterial()))
            {
                batch.Place(root.transform, "Estrella_Street_Surface", new Vector3(StreetX, 0, 510), 0, StreetSurface);
                batch.Place(root.transform, "Estrella_01_Junction_Arcade", new Vector3(-901.6f, 0, 528.3f), -90,
                    b => ShopRow(b, 10.8f, 8.4f, Paint.Brick, Paint.Cream, Paint.Rust, true));
                batch.Place(root.transform, "Estrella_02_Bakery_And_Optical", new Vector3(-901.6f, 0, 517.1f), -90,
                    b => ShopRow(b, 10.8f, 9.6f, Paint.Cream, Paint.Green, Paint.Brick, false));
                batch.Place(root.transform, "Estrella_03_Bookshop", new Vector3(-901.6f, 0, 506.1f), -90,
                    b => ShopRow(b, 10.6f, 9.0f, Paint.Peach, Paint.Gold, Paint.Rust, false));
                batch.Place(root.transform, "Estrella_04_Counter_Shops", new Vector3(-901.6f, 0, 496.0f), -90,
                    b => ShopRow(b, 9.1f, 8.3f, Paint.Cement, Paint.Iron, Paint.Timber, false));
                batch.Place(root.transform, "Estrella_05_Glass_Corner", new Vector3(-902.8f, 0, 487.2f), -90, GlassCorner);
                PlaceBarrier(batch, root.transform, "Estrella_Jacinto_YellowBarrier", 531.6f);
                PlaceBarrier(batch, root.transform, "Estrella_South_Street_YellowBarrier", 488.4f);
            }

            foreach (Transform home in homes)
            {
                var point = home.position;
                if (point.x > -910f && point.x < -896f && point.z > 488f && point.z < 532f)
                    Hide(home.gameObject);
            }
            var palm = all.Single(t => t.name == "Backdrop_TreeClump_Palm" &&
                Vector3.Distance(t.position, new Vector3(-901.68f, 0, 502.22f)) < .75f);
            Hide(palm.gameObject);
            AssetDatabase.SaveAssets();

            const string snapshot = "_Backups/EstrellaConnector_20261130/GamePlay_with_connector.unity";
            if (!EditorSceneManager.SaveScene(scene, snapshot, true))
                throw new InvalidOperationException("Unable to serialize the Estrella connector.");
            Debug.Log("Built Estrella Street, five facades and two permanent yellow crossings.");
        }

        static void StreetSurface(FacadeBatch b)
        {
            b.Box(0, -.005f, 0, BarrierWidth, .05f, 47.5f, Paint.Iron);
            b.Box(-4.31f, .055f, 0, 1.22f, .19f, 47.55f, Paint.Cement);
            b.Box(4.28f, .055f, 0, 1.16f, .19f, 47.55f, Paint.Trim);
            foreach (float end in new[] { -21.85f, 21.85f })
                for (int i = 0; i < 7; i++)
                    b.Box((i-3)*.84f, .023f, end, .42f, .006f, 1.50f, Paint.Trim);
            for (int i = 0; i < 17; i++)
                b.Box(-3.98f, .55f, -18.4f + i * 2.30f, .065f, .84f, .065f, Paint.Gold);
            b.Box(-3.98f, .97f, 0, .085f, .085f, 36.9f, Paint.Gold);
        }

        static void PlaceBarrier(FacadeBatch batch, Transform parent, string name, float z)
        {
            batch.Place(parent, name, new Vector3(StreetX, 0, z), 0, b =>
            {
                b.Box(0, .90f, 0, BarrierWidth, .23f, .19f, Paint.Gold);
                b.Box(0, .48f, 0, BarrierWidth, .11f, .11f, Paint.Gold);
                for (int i = -1; i <= 1; i++)
                {
                    b.Box(i * 3.54f, .49f, 0, .16f, .98f, .17f, Paint.Gold);
                    b.Box(i * 3.54f, .077f, 0, .26f, .15f, .83f, Paint.Iron);
                }
                for (int i = -2; i <= 2; i++)
                    b.Box(i * 1.31f, .9f, .101f, .24f, .18f, .03f, Paint.Iron);
            });
            var barrier = parent.GetChild(parent.childCount - 1).gameObject;
            var stop = barrier.AddComponent<BoxCollider>();
            stop.center = new Vector3(0, 2.0f, 0);
            stop.size = new Vector3(BarrierWidth + .3f, 4f, .24f);
        }

        static void ShopRow(FacadeBatch b, float width, float height, Paint plaster, Paint signA, Paint signB, bool arches)
        {
            const float front = -4.96f;
            b.Box(0, height * .5f, 0, width, height, 9.7f, plaster);
            b.Box(0, height, -.16f, width + .18f, .35f, 10.0f, Paint.Trim);
            b.Box(0, 3.25f, -5.23f, width, .22f, 1.15f, Paint.Ivory);
            for (int i = -1; i <= 1; i++)
            {
                float span = width / 3f;
                float x = i * span;
                b.Window(x, 1.31f, front, span - .47f, 2.51f, Paint.Timber);
                b.Box(x, 2.88f, front - .28f, span - .17f, .57f, .34f, i == 0 ? signA : signB);
                b.Box(x, 2.9f, front - .46f, span * .48f, .10f, .02f, Paint.Ivory);
                b.Window(x, 4.66f, front, span - .74f, 1.93f, Paint.Trim);
                b.Window(x, 6.99f, front, span - .84f, 1.57f, Paint.Trim);
                if (arches) b.Disc(x, 5.42f, front - .14f, span - .76f, 1.38f, .12f, Paint.Glass);
                b.Box(x - span * .49f, height * .46f, front, .16f, height * .86f, .30f, signB);
            }
            b.Fence(0, -5.79f, width - .34f, .61f, Paint.Iron, 3.34f);
            b.Box(0, 5.87f, front, width, .18f, .43f, Paint.Trim);
        }

        static void GlassCorner(FacadeBatch b)
        {
            b.Box(0, 5.05f, .4f, 8.0f, 10.1f, 12f, Paint.Ivory);
            b.Box(0, 3.06f, -5.71f, 8.05f, .82f, .37f, Paint.Iron);
            b.Box(0, 1.48f, -5.66f, 7.03f, 2.59f, .19f, Paint.Glass);
            for (int floor = 0; floor < 2; floor++)
            {
                float y = 5.04f + 2.76f * floor;
                for (int bay = 0; bay < 7; bay++) b.Window((bay - 3) * 1.02f, y, -5.65f, .91f, 2.07f);
                for (int bay = 0; bay < 9; bay++)
                {
                    float z = -4.60f + bay * 1.10f;
                    b.Box(-4.02f, y, z, .16f, 2.28f, 1.09f, Paint.Ivory);
                    b.Box(-4.12f, y, z, .10f, 2.04f, 1.0f, Paint.Blue);
                }
            }
            b.Box(0, 9.96f, .23f, 8.38f, .24f, 12.34f, Paint.Ivory);
        }
    }
}
#endif