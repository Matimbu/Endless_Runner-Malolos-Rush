#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace MalolosRush.EditorTools
{
    /// <summary>
    /// Lighting / VFX pass for the heritage obstacles (DON, 26 Oct 2026): emissive lanterns, camera-facing halos, a warm point light on
    /// the arch and the bakeshop, sparkle / petal / steam particles, and pulsing floor chevrons that show where to jump, slide or go.
    /// Adds a child "FX" to each prefab (rebuilt on every run, so it is safe to re-run). Models and colliders are untouched.
    /// Tools > Malolos Rush > Heritage Obstacles: Build FX.
    /// </summary>
    public static class HeritageFxBuilder
    {
        const string Dir = "Assets/MalolosRush/Art/Obstacles/Heritage_v01/";
        const string FxDir = Dir + "FX/";

        static Material Additive(string name, string tex, Color tint)
        {
            string path = FxDir + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")); AssetDatabase.CreateAsset(m, path); }
            m.shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(FxDir + tex));
            m.SetColor("_BaseColor", tint);
            m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 2f);            // transparent, additive
            m.SetFloat("_SrcBlend", 1f); m.SetFloat("_DstBlend", 1f); m.SetFloat("_ZWrite", 0f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = 3000;
            EditorUtility.SetDirty(m);
            return m;
        }

        static Renderer Quad(Transform parent, string name, Vector3 pos, Quaternion rot, Vector2 size, Material mat)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.DestroyImmediate(g.GetComponent<Collider>());
            g.name = name; g.transform.SetParent(parent, false);
            g.transform.localPosition = pos; g.transform.localRotation = rot; g.transform.localScale = new Vector3(size.x, size.y, 1f);
            var r = g.GetComponent<MeshRenderer>();
            r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            return r;
        }

        static ParticleSystem Particles(Transform parent, string name, Vector3 pos, Vector3 box, float rate, float life, Vector2 speed, Vector2 size,
                                        Color c0, Color c1, float gravity, Material mat, int max = 30, bool grow = false)
        {
            var go = new GameObject(name); go.transform.SetParent(parent, false); go.transform.localPosition = pos;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true; main.playOnAwake = true; main.maxParticles = max; main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.startLifetime = life; main.startSpeed = new ParticleSystem.MinMaxCurve(speed.x, speed.y);
            main.startSize = new ParticleSystem.MinMaxCurve(size.x, size.y);
            main.startColor = new ParticleSystem.MinMaxGradient(c0, c1);
            main.gravityModifier = gravity;
            var em = ps.emission; em.rateOverTime = rate;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = box;
            var col = ps.colorOverLifetime; col.enabled = true;
            var gr = new Gradient();
            gr.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                       new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, .25f), new GradientAlphaKey(.8f, .7f), new GradientAlphaKey(0, 1) });
            col.color = gr;
            if (grow) { var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, .5f, 1, 1.6f)); }
            var rot = ps.rotationOverLifetime; rot.enabled = true; rot.z = new ParticleSystem.MinMaxCurve(-1.2f, 1.2f);
            var rr = go.GetComponent<ParticleSystemRenderer>();
            rr.sharedMaterial = mat; rr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; rr.receiveShadows = false;
            ps.Play();
            return ps;
        }

        static void Light(Transform parent, Vector3 pos, float range, float intensity)
        {
            var go = new GameObject("WarmLight"); go.transform.SetParent(parent, false); go.transform.localPosition = pos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point; l.color = new Color(1f, .74f, .4f); l.range = range; l.intensity = intensity; l.shadows = LightShadows.None;
        }

        static void SetupFx(string prefabName, System.Action<Transform, Material, Material, Material, Material> build)
        {
            string path = HeritageObstacleBuilder.PrefabPath(prefabName);
            var root = PrefabUtility.LoadPrefabContents(path);
            var old = root.transform.Find("FX"); if (old != null) Object.DestroyImmediate(old.gameObject);
            var fx = new GameObject("FX").transform; fx.SetParent(root.transform, false);
            var glow = Additive("FX_Glow_Warm", "FX_Glow.png", new Color(.75f, .5f, .22f));
            var sparkle = Additive("FX_Sparkle_Gold", "FX_Sparkle.png", Color.white);
            var chevY = Additive("FX_Chevron_Yellow", "FX_Chevron.png", new Color(1f, .85f, .2f));
            var chevB = Additive("FX_Chevron_Blue", "FX_Chevron.png", new Color(.35f, .75f, 1f));
            build(fx, glow, sparkle, chevY, chevB);
            PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);
        }

        static void Wire(Transform fx, Renderer[] halos, Renderer[] chevrons, Color chevronColor, float haloSpeed = 2.2f)
        {
            var f = fx.gameObject.AddComponent<HeritageFx>();
            var so = new SerializedObject(f);
            var h = so.FindProperty("halos"); h.arraySize = halos.Length; for (int i = 0; i < halos.Length; i++) h.GetArrayElementAtIndex(i).objectReferenceValue = halos[i];
            var c = so.FindProperty("chevrons"); c.arraySize = chevrons.Length; for (int i = 0; i < chevrons.Length; i++) c.GetArrayElementAtIndex(i).objectReferenceValue = chevrons[i];
            so.FindProperty("chevronColor").colorValue = chevronColor;
            so.FindProperty("haloPulseSpeed").floatValue = haloSpeed;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static Renderer[] Chevrons(Transform fx, Material mat, float x, float z0, int n, float gap, float yaw = 0f)
        {
            var list = new Renderer[n];
            for (int i = 0; i < n; i++)   // i = 0 is the nearest to the obstacle: the wave starts at the far end
                list[i] = Quad(fx, "Chevron" + i, new Vector3(x, .06f, z0 - (n - 1 - i) * gap), Quaternion.Euler(90, yaw, 0), new Vector2(1.5f, .75f), mat);
            return list;
        }


        /// <summary>Glow on the road-work obstacles' amber lamps (not Old Malolos): emissive lamps, pulsing halos, a flashing roller beacon,
        /// and the same floor cues (jump = yellow, slide = blue). Re-running Road Work Obstacles: Build removes it, so run this after.</summary>
        static string BuildRoadWork()
        {
            const string rw = "Assets/MalolosRush/Art/Obstacles/RoadWork_v01/";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(rw + "M_RoadWork.mat");
            var em = AssetDatabase.LoadAssetAtPath<Texture2D>(rw + "RoadWork_Emission.png");
            if (mat != null && em != null)
            {
                if (AssetImporter.GetAtPath(rw + "RoadWork_Emission.png") is TextureImporter ti) { ti.sRGBTexture = true; ti.mipmapEnabled = false; ti.filterMode = FilterMode.Bilinear; ti.SaveAndReimport(); }
                mat.EnableKeyword("_EMISSION"); mat.SetTexture("_EmissionMap", em); mat.SetColor("_EmissionColor", new Color(1.5f, 1.5f, 1.5f));
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None; EditorUtility.SetDirty(mat);
            }
            Renderer[] Halos(Transform fx, Material glow, Vector3[] pos, float size)
            {
                var h = new Renderer[pos.Length];
                for (int i = 0; i < pos.Length; i++) h[i] = Quad(fx, "Halo" + i, pos[i], Quaternion.identity, new Vector2(size, size), glow);
                return h;
            }
            // prefab-local lamp positions = (model x, model z, model y)
            SetupFx("OB_AsphaltRoller", (fx, glow, sp, cy, cb) =>
            {
                var h = Halos(fx, glow, new[] { new Vector3(0, 2.45f, -.05f) }, .9f);
                Wire(fx, h, new Renderer[0], Color.white, 5.5f);
            });
            SetupFx("OB_RoadWorkBarrier", (fx, glow, sp, cy, cb) =>
            {
                var h = Halos(fx, glow, new[] { new Vector3(.81f, .82f, 0), new Vector3(-.21f, .82f, 0) }, .55f);
                Wire(fx, h, Chevrons(fx, cy, 0f, -1.1f, 3, 1.0f), new Color(1f, .85f, .2f), 3.2f);
            });
            SetupFx("OB_RoadExcavation", (fx, glow, sp, cy, cb) =>
            {
                var h = Halos(fx, glow, new[] { new Vector3(.76f, .90f, .88f), new Vector3(-.76f, .90f, .88f), new Vector3(.76f, .90f, -.88f), new Vector3(-.76f, .90f, -.88f) }, .5f);
                Wire(fx, h, Chevrons(fx, cy, 0f, -1.7f, 3, 1.0f), new Color(1f, .85f, .2f), 3.2f);
            });
            SetupFx("OB_UtilityScaffolding", (fx, glow, sp, cy, cb) =>
            {
                var h = Halos(fx, glow, new[] { new Vector3(1.0f, 2.53f, 0), new Vector3(-1.0f, 2.53f, 0) }, .6f);
                Wire(fx, h, Chevrons(fx, cb, 0f, -1.2f, 3, 1.0f), new Color(.35f, .75f, 1f), 3.2f);
            });
            SetupFx("OB_DPWH_Signage", (fx, glow, sp, cy, cb) =>
            {
                var h = Halos(fx, glow, new[] { new Vector3(.46f, 1.75f, 0), new Vector3(-.46f, 1.75f, 0), new Vector3(.88f, 1.23f, -.05f) }, .5f);
                Wire(fx, h, new Renderer[0], Color.white, 3.2f);
            });
            AssetDatabase.SaveAssets();
            return "road-work FX built";
        }

        [MenuItem("Tools/Malolos Rush/Heritage Obstacles: Build FX")]
        public static void BuildMenu() => Debug.Log(Build());

        public static string Build()
        {
            // emissive lantern colours on the shared heritage material (the lantern bodies glow in their own colour)
            var mat = AssetDatabase.LoadAssetAtPath<Material>(Dir + "M_Heritage.mat");
            var em = AssetDatabase.LoadAssetAtPath<Texture2D>(Dir + "Heritage_Emission.png");
            if (AssetImporter.GetAtPath(Dir + "Heritage_Emission.png") is TextureImporter ti) { ti.sRGBTexture = true; ti.mipmapEnabled = false; ti.filterMode = FilterMode.Bilinear; ti.SaveAndReimport(); }
            mat.EnableKeyword("_EMISSION"); mat.SetTexture("_EmissionMap", em); mat.SetColor("_EmissionColor", new Color(1.6f, 1.6f, 1.6f));
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            EditorUtility.SetDirty(mat);

            var warm = new Color(1f, .72f, .32f);
            var gold0 = new Color(1f, .85f, .35f); var gold1 = new Color(1f, .62f, .2f);

            // Pabalat stand: JUMP. Yellow chevrons ahead, drifting paper-flower petals.
            foreach (var pabName in new[] { "OB_PabalatStand", "OB_PabalatStand_V2" })
            SetupFx(pabName, (fx, glow, sp, cy, cb) =>
            {
                var ch = Chevrons(fx, cy, 0f, -1.3f, 3, 1.0f);
                Particles(fx, "Petals", new Vector3(0, .85f, 0), new Vector3(1.6f, .5f, .5f), 6, 3.2f, new Vector2(.05f, .15f), new Vector2(.07f, .12f),
                          new Color(1f, .45f, .65f), new Color(1f, .85f, .3f), .05f, glow, 24);
                Particles(fx, "Sparkles", new Vector3(0, .8f, 0), new Vector3(1.7f, .4f, .4f), 5, 1.2f, new Vector2(0, .08f), new Vector2(.06f, .11f), gold0, gold1, 0f, sp, 16);
                Wire(fx, new Renderer[0], ch, new Color(1f, .85f, .2f));
            });
            // Singkaban arch: SLIDE. Blue chevrons, glowing parols with halos + a warm light, gold sparkle.
            SetupFx("OB_SingkabanArch", (fx, glow, sp, cy, cb) =>
            {
                var ch = Chevrons(fx, cb, 0f, -1.1f, 3, 1.0f);
                var halos = new Renderer[3]; float[] hx = { -.58f, 0f, .58f }; float[] hz = { 1.70f, 1.67f, 1.70f };
                for (int i = 0; i < 3; i++) halos[i] = Quad(fx, "Halo" + i, new Vector3(hx[i], hz[i], -.12f), Quaternion.identity, new Vector2(.75f, .75f), glow);
                Light(fx, new Vector3(0, 1.7f, -.5f), 4.5f, 1.5f);
                Particles(fx, "Sparkles", new Vector3(0, 1.6f, -.05f), new Vector3(2.0f, .7f, .3f), 9, 1.5f, new Vector2(0, .12f), new Vector2(.06f, .12f), gold0, gold1, -.05f, sp, 24);
                Wire(fx, halos, ch, new Color(.35f, .75f, 1f));
            });
            // Bakeshop: DODGE. Warm lantern halos + light, steam, crumb sparkle.
            SetupFx("OB_BakeshopStall", (fx, glow, sp, cy, cb) =>
            {
                var ch = Chevrons(fx, cy, 0f, -1.4f, 3, 1.0f);
                var halos = new Renderer[2]; float[] hx = { -.86f, .86f };
                for (int i = 0; i < 2; i++) halos[i] = Quad(fx, "Halo" + i, new Vector3(hx[i], 1.2f, -.4f), Quaternion.identity, new Vector2(.65f, .65f), glow);
                Light(fx, new Vector3(0, 1.1f, -.7f), 3.5f, 1.2f);
                Particles(fx, "Steam", new Vector3(-.5f, .95f, -.05f), new Vector3(.3f, .05f, .2f), 4, 2.0f, new Vector2(.18f, .3f), new Vector2(.2f, .3f),
                          new Color(1f, .93f, .8f, .5f), new Color(1f, .85f, .65f, .5f), -.02f, glow, 14, true);
                Particles(fx, "Sparkles", new Vector3(0, 1.0f, -.1f), new Vector3(1.6f, .5f, .6f), 4, 1.1f, new Vector2(0, .06f), new Vector2(.05f, .09f), gold0, gold1, 0f, sp, 12);
                Wire(fx, halos, ch, new Color(1f, .85f, .2f));
            });
            // Marching band (both versions): gold sparkles on the brass, chevrons in the OPEN lane.
            foreach (var (name, openX) in new[] { ("OB_MarchingBand_Left", 2.7f), ("OB_MarchingBand_Right", -2.7f), ("OB_MarchingBandSun_Left", 2.7f), ("OB_MarchingBandSun_Right", -2.7f) })
            {
                float side = name.EndsWith("_Left") ? 1.35f : -1.35f;
                SetupFx(name, (fx, glow, sp, cy, cb) =>
                {
                    var ch = Chevrons(fx, cb, openX, -1.4f, 3, 1.1f);
                    Particles(fx, "Sparkles", new Vector3(side, 1.3f, 0f), new Vector3(2.4f, 1.2f, .9f), 10, 1.2f, new Vector2(0, .1f), new Vector2(.06f, .11f), gold0, gold1, 0f, sp, 28);
                    Wire(fx, new Renderer[0], ch, new Color(.35f, .85f, 1f));
                });
            }
            AssetDatabase.SaveAssets();
            return "heritage FX built; " + BuildRoadWork();
        }
    }
}
#endif
