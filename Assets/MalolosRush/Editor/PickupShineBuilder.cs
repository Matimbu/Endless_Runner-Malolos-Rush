// 8 Nov 2026 (Claude Code, DON: "visualize the effect on every pickup ... gold shine"): builds the sunburst and core textures and their
// additive materials for PickupShine, in Resources/PickupFx so the runtime can load them. Safe to run again (overwrites the two textures).
using System.IO;
using UnityEditor;
using UnityEngine;

namespace MalolosRush.EditorTools
{
    public static class PickupShineBuilder
    {
        const string Dir = "Assets/MalolosRush/Resources/PickupFx/";

        [MenuItem("Tools/Malolos Rush/Pickups: Build Shine FX (8 Nov)")]
        public static void BuildMenu() => Debug.Log(Build());

        public static string Build()
        {
            Directory.CreateDirectory(Dir);
            var rays = Tex("T_ShineRays", 256, (r, a) =>
            {
                if (r >= 1f) return 0f;
                // 10 wide rays with soft edges, alternating long and short, bright near the centre, fading out
                const int n = 10;
                float s = Mathf.Abs(Mathf.Sin(a * n * .5f));
                float ray = Edge(.2f, .7f, s);
                float len = (Mathf.FloorToInt((a / (2f * Mathf.PI)) * n + .5f) % 2 == 0) ? 1f : .72f;
                float fall = Mathf.Pow(Mathf.Clamp01(1f - r / len), 1.6f);
                float hole = Edge(.04f, .14f, r);   // the core quad fills the middle
                return ray * fall * hole;
            });
            var core = Tex("T_ShineCore", 128, (r, a) => r >= 1f ? 0f : Mathf.Pow(1f - r, 2.6f) + .35f * Mathf.Exp(-r * r * 40f));
            Mat("M_ShineRays", rays);
            Mat("M_ShineCore", core);
            AssetDatabase.SaveAssets();
            return "Pickup shine FX built in " + Dir;
        }

        /// <summary>Shader-style smoothstep: 0 below a, 1 above b (Mathf.SmoothStep interpolates values instead).</summary>
        static float Edge(float a, float b, float x) { float t = Mathf.Clamp01((x - a) / (b - a)); return t * t * (3f - 2f * t); }

        static Texture2D Tex(string name, int n, System.Func<float, float, float> alpha)
        {
            string path = Dir + name + ".png";
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    var v = new Vector2(x - n / 2f + .5f, y - n / 2f + .5f);
                    float r = v.magnitude / (n / 2f), a = Mathf.Atan2(v.y, v.x) + Mathf.PI;
                    tex.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(alpha(r, a))));
                }
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path);
            var ti = (TextureImporter)AssetImporter.GetAtPath(path);
            ti.alphaIsTransparency = true; ti.wrapMode = TextureWrapMode.Clamp; ti.mipmapEnabled = true;
            ti.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static void Mat(string name, Texture2D tex)
        {
            string path = Dir + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")); AssetDatabase.CreateAsset(m, path); }
            m.SetTexture("_BaseMap", tex);
            m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_Surface", 1f);   // transparent
            m.SetFloat("_Blend", 2f);     // additive
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
            m.SetFloat("_SrcBlendAlpha", (float)UnityEngine.Rendering.BlendMode.One);
            m.SetFloat("_DstBlendAlpha", (float)UnityEngine.Rendering.BlendMode.One);
            m.SetFloat("_ZWrite", 0f);
            m.SetFloat("_Cull", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = 3000;
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
        }
    }
}
