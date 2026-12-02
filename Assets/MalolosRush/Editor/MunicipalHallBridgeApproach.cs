#if UNITY_EDITOR
using System;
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
        const string BridgeContextName = "Municipal_Hall_Bridge_Approach";

        [MenuItem("Tools/Malolos Rush/Map/Finish the hall and bridge approach")]
        public static void FinishMunicipalHallBridge()
        {
            var scene = SceneManager.GetSceneByPath(ScenePath);
            if (!scene.isLoaded || scene.isDirty || EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Open the saved GamePlay scene in Edit Mode.");
            var all = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).ToArray();
            if (all.Any(t => t.name == BridgeContextName))
                throw new InvalidOperationException("The bridge approach already exists.");

            var hall = all.Single(t => t.name == HallName);
            var bridge = all.Single(t => t.name == "RoadTile_RiverBridge" && t.parent.name == "Leg_BankOfCommerce");
            var deck = bridge.GetComponentInChildren<MeshCollider>();
            var env = all.Single(t => t.name == "_Environment");

            const string backup = "_Backups/MunicipalHallBridge_20261130";
            Directory.CreateDirectory(backup);
            File.Copy(ScenePath, backup + "/GamePlay_before_" + DateTime.UtcNow.Ticks + ".unity");
            var stage = new GameObject("Temporary municipal hall rebuild");
            var context = new GameObject(BridgeContextName);
            context.transform.SetParent(env, false);
            Undo.RegisterCreatedObjectUndo(context, "Place the hall-side bridge approach");
            try
            {
                using (var batch = new FacadeBatch(GetMaterial()))
                {
                    batch.Place(stage.transform, "MunicipalHall_Architecture", Vector3.zero, 0f, DrawMunicipalHall);
                    var filter = hall.GetComponent<MeshFilter>();
                    Undo.RecordObject(filter, "Apply the refined municipal hall architecture");
                    filter.sharedMesh = stage.transform.GetChild(0).GetComponent<MeshFilter>().sharedMesh;

                    batch.Place(context.transform, "Hall_Side_Bridge_Parapet", new Vector3(-837.60f, 0f, 552.15f), 0f,
                        b => BridgeParapet(b, deck));
                    batch.Place(context.transform, "Hall_Bridge_Planting", new Vector3(-842.28f, 0f, 560.35f), 0f, DrawBridgePlanting);
                }
                foreach (Transform child in context.transform)
                {
                    var bounds = child.GetComponent<MeshRenderer>().bounds;
                    if (bounds.max.x > -834.15f || bounds.min.z < 550f)
                        throw new InvalidOperationException(child.name + " extends into the approach lane.");
                }
                Object.DestroyImmediate(stage);
                AssetDatabase.SaveAssets();
                if (!EditorSceneManager.SaveScene(scene, backup + "/GamePlay_hall_bridge.unity", true))
                    throw new InvalidOperationException("Unable to serialize the hall and bridge.");
            }
            finally { if (stage != null) Object.DestroyImmediate(stage); }
        }

        static void BridgeParapet(FacadeBatch b, MeshCollider bridge)
        {
            // Sample the sidewalk away from the existing balusters.
            float Deck(float along)
            {
                var ray = new Ray(new Vector3(-836.74f, 5f, 552.15f + along), Vector3.down);
                return bridge.Raycast(ray, out var hit, 6f) ? Mathf.Max(0f, hit.point.y) : 0f;
            }

            float Height(float z) => Mathf.Lerp(.58f, 1.05f, Mathf.InverseLerp(0f, 9.4f, z));
            const int count = 28;
            for (int i = 0; i < count; i++)
            {
                float middle = i + .5f;
                float bottom = (Deck(i) + Deck(i + 1f)) * .5f;
                float topA = Deck(i) + Height(i), topB = Deck(i + 1f) + Height(i + 1f);
                float top = (topA + topB) * .5f;
                float pitch = -Mathf.Atan2(topB - topA, 1f) * Mathf.Rad2Deg;
                float height = top - bottom + .09f;
                b.Box(0, top - height * .5f, middle, .83f, height, 1.012f, Paint.Cream, pitch * .53f);
                b.Box(0, top, middle, .95f, .124f, 1.015f, Paint.Ivory, pitch);
                b.Box(.43f, bottom + .14f, middle, .05f, .16f, 1.006f, Paint.Trim);
                if (i % 4 == 2)
                    b.Box(.421f, bottom + (top - bottom) * .46f, middle, .022f, (top - bottom) * .49f,
                        .62f, Paint.Trim);
            }

            foreach (float z in new[] { .12f, 8.34f, 14.77f, 20.85f, 27.88f })
            {
                float deck = Deck(z), height = Height(z) + .20f;
                b.Box(0, deck + height * .5f, z, .96f, height, .49f, Paint.Cream);
                b.Box(0, deck + height, z, 1.05f, .16f, .56f, Paint.Ivory);
            }
            b.Box(.04f, .265f, -.25f, .50f, .53f, .42f, Paint.Gold);
            for (int stripe = 0; stripe < 3; stripe++)
                b.Box(.04f, .10f + stripe * .15f, -.469f, .49f, .056f, .018f, Paint.Iron);
        }

        static void DrawBridgePlanting(FacadeBatch b)
        {
            b.Box(-.75f, .07f, .23f, 3.55f, .22f, 2.83f, Paint.Stone);
            b.Box(-.75f, .20f, .23f, 3.38f, .11f, 2.62f, Paint.Olive);
            b.Beam(new Vector3(-.80f, .10f, .79f), new Vector3(-.87f, 3.7f, .66f), .25f, .23f, Paint.Timber);
            b.Beam(new Vector3(-.86f, 2.51f, .69f), new Vector3(.03f, 3.92f, .76f), .13f, .13f, Paint.Timber);
            for (int i = 0; i < 6; i++)
            {
                float angle = i * Mathf.PI / 3f;
                b.Greenery(new Vector3(-.86f + .91f * Mathf.Cos(angle), 3.65f + .16f * (i % 3), .73f + .69f * Mathf.Sin(angle)),
                    new Vector3(1.52f, 1.19f, 1.32f), i % 2 == 0 ? Paint.Leaf : Paint.Olive);
            }
            b.Greenery(new Vector3(-.71f, 4.28f, .62f), new Vector3(1.67f, 1.01f, 1.47f), Paint.Leaf);
            for (int i = 0; i < 5; i++)
                b.Greenery(new Vector3(-2.11f + i * .65f, .48f, -.65f + .17f * (i % 2)),
                    new Vector3(.90f, .54f, .79f), i % 2 == 0 ? Paint.Olive : Paint.Leaf);
        }
    }
}
#endif