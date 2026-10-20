#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace MalolosRush.EditorTools
{
    /// <summary>
    /// Double yellow centre line along the flyover deck, as on the real MacArthur flyover (DON's photo, 19 Oct).
    /// Traces the deck surface every metre (temporary MeshCollider on the flyover mesh) and lays two 14 cm yellow
    /// strips 2.5 cm above it, so the line follows both ramps. One mesh, one material, ~700 tris.
    /// Lives under Landmarks/Route_FlyoverLines and is kept on Build Route (force from the menu).
    /// Menu: Tools/Malolos Rush/Flyover Yellow Lines.
    /// </summary>
    public static class FlyoverLines
    {
        const string Holder = "Route_FlyoverLines";
        const string Dir = "Assets/MalolosRush/Art/RoadKit/FlyoverLines/";
        const float CentreX = 0f, Z0 = 567f, Z1 = 734f;

        [MenuItem("Tools/Malolos Rush/Flyover Yellow Lines")]
        static void Menu()
        {
            var lm = GameObject.Find("Landmarks");
            Debug.Log(Build(lm.transform, true));
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(lm.scene);
        }

        public static string Build(Transform landmarks, bool force = false)
        {
            var old = landmarks.Find(Holder);
            if (old != null && !force) return "flyover lines: kept\n";
            var fly = GameObject.Find("Flyover_MalolosCrossing");
            if (fly == null) return "flyover lines: no flyover\n";
            var mf = fly.transform.Find("Visual/LOD0").GetComponent<MeshFilter>();
            var tmp = new GameObject("tmpFlyoverRay");
            tmp.transform.SetPositionAndRotation(mf.transform.position, mf.transform.rotation);
            tmp.transform.localScale = mf.transform.lossyScale;
            var mc = tmp.AddComponent<MeshCollider>();
            mc.sharedMesh = mf.sharedMesh;
            Physics.SyncTransforms();

            var verts = new List<Vector3>();
            var tris = new List<int>();
            var gap = new List<int>();                  // asphalt strip between the yellows hides the deck's white line
            foreach (var (a, b) in new[] { (-.24f, -.08f), (.08f, .24f), (-.08f, .08f) })
            {
                var into = a < -.1f || a > 0f ? tris : gap;
                int start = verts.Count, rows = 0;
                for (float z = Z0; z <= Z1 + .01f; z += 1f)
                {
                    float y = 0f;
                    if (mc.Raycast(new Ray(new Vector3(CentreX, 30f, z), Vector3.down), out var h, 40f)) y = h.point.y;
                    verts.Add(new Vector3(CentreX + a, y + .025f, z));
                    verts.Add(new Vector3(CentreX + b, y + .025f, z));
                    if (rows > 0)
                    {
                        int i = start + rows * 2;
                        into.AddRange(new[] { i - 2, i, i - 1, i - 1, i, i + 1 });
                    }
                    rows++;
                }
            }
            Object.DestroyImmediate(tmp);

            Directory.CreateDirectory(Dir);
            var mesh = new Mesh { name = "FlyoverCentreLines" };
            mesh.SetVertices(verts);
            mesh.subMeshCount = 2;
            mesh.SetTriangles(tris, 0);
            mesh.SetTriangles(gap, 1);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            string meshPath = Dir + "FlyoverCentreLines.asset";
            AssetDatabase.DeleteAsset(meshPath);
            AssetDatabase.CreateAsset(mesh, meshPath);
            string matPath = Dir + "M_RoadYellowLine.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                mat.SetColor("_BaseColor", new Color(.95f, .76f, .19f));
                mat.SetFloat("_Smoothness", .2f);
                AssetDatabase.CreateAsset(mat, matPath);
            }

            string asphaltPath = Dir + "M_DeckAsphaltPatch.mat";
            var asphalt = AssetDatabase.LoadAssetAtPath<Material>(asphaltPath);
            if (asphalt == null)
            {
                asphalt = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                asphalt.SetColor("_BaseColor", new Color(.33f, .34f, .36f));
                asphalt.SetFloat("_Smoothness", .15f);
                AssetDatabase.CreateAsset(asphalt, asphaltPath);
            }
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var go = new GameObject(Holder);
            go.transform.SetParent(landmarks, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterials = new[] { mat, asphalt };
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            go.isStatic = true;
            return $"flyover lines: {tris.Count / 3} tris\n";
        }
    }
}
#endif
