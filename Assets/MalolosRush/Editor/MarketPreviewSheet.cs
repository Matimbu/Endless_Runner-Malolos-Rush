#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

namespace MalolosRush.EditorTools
{
    /// <summary>Renders every Public Market prefab (runner-side three-quarter view, with its collider as a green box) into one contact sheet:
    /// Logs/market_sheet.png. Uses a preview scene, so the open scene is untouched.</summary>
    public static class MarketPreviewSheet
    {
        [MenuItem("Tools/Malolos Rush/Public Market: Preview Sheet")]
        public static void Menu() => Debug.Log(Run(false));

        public static string Run(bool boxes, int cell = 320, int cols = 5)
        {
            var guids = AssetDatabase.FindAssets("Obs_PM_ t:Prefab", new[] { "Assets/MalolosRush/Prefabs/Obstacles/Static" });
            System.Array.Sort(guids, (a, b) => string.CompareOrdinal(AssetDatabase.GUIDToAssetPath(a), AssetDatabase.GUIDToAssetPath(b)));
            int rows = (guids.Length + cols - 1) / cols;
            var sheet = new Texture2D(cols * cell, rows * cell, TextureFormat.RGB24, false);
            var pru = new PreviewRenderUtility();
            try
            {
                pru.camera.backgroundColor = new Color(.62f, .74f, .86f); pru.camera.clearFlags = CameraClearFlags.SolidColor;
                pru.camera.fieldOfView = 30f; pru.camera.nearClipPlane = .1f; pru.camera.farClipPlane = 100f;
                pru.lights[0].intensity = 1.2f; pru.lights[0].transform.rotation = Quaternion.Euler(50, -30, 0); pru.lights[1].intensity = .6f;
                RenderSettings.ambientLight = Color.white * .6f;
                for (int i = 0; i < guids.Length; i++)
                {
                    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guids[i]));
                    var inst = Object.Instantiate(prefab);
                    foreach (var fx in inst.GetComponentsInChildren<HeritageFx>(true)) fx.gameObject.SetActive(true);
                    pru.AddSingleGO(inst);
                    var ground = GameObject.CreatePrimitive(PrimitiveType.Plane); ground.transform.localScale = new Vector3(1.2f, 1, 1.2f);
                    ground.GetComponent<Renderer>().sharedMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = new Color(.35f, .36f, .38f) };
                    pru.AddSingleGO(ground);
                    var rs = inst.GetComponentsInChildren<Renderer>(); var b = rs[0].bounds; foreach (var r in rs) if (!(r is MeshRenderer m && m.sharedMaterial != null && m.sharedMaterial.name.StartsWith("FX_"))) b.Encapsulate(r.bounds);
                    float dist = Mathf.Max(b.size.magnitude * 1.35f, 4f);
                    pru.BeginStaticPreview(new Rect(0, 0, cell, cell));
                    pru.camera.transform.position = b.center + Quaternion.Euler(18, 205f, 0) * Vector3.forward * -dist * 0 + new Vector3(Mathf.Sin(Mathf.Deg2Rad * -28f), .45f, -Mathf.Cos(Mathf.Deg2Rad * 28f)) * dist;
                    pru.camera.transform.LookAt(b.center);
                    pru.Render(true);
                    var tex = pru.EndStaticPreview();
                    sheet.SetPixels((i % cols) * cell, (rows - 1 - i / cols) * cell, cell, cell, tex.GetPixels());
                    Object.DestroyImmediate(tex);
                    Object.DestroyImmediate(inst); Object.DestroyImmediate(ground);
                }
            }
            finally { pru.Cleanup(); }
            sheet.Apply();
            Directory.CreateDirectory("Logs");
            string path = Path.GetFullPath("Logs/market_sheet.png");
            File.WriteAllBytes(path, sheet.EncodeToPNG());
            Object.DestroyImmediate(sheet);
            return "wrote " + path + " (" + guids.Length + " prefabs)";
        }
    }
}
#endif
