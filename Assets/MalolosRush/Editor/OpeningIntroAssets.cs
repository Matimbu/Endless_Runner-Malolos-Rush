#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace MalolosRush.EditorTools
{
    /// <summary>
    /// Builds the assets the opening cutscene needs, without touching any existing asset:
    /// - FemaleGuard_v01: the female runner rig dressed as a security guard (recoloured uniform texture, cap, bun, badge),
    /// - Intro_PickUp / Intro_Panic / Intro_RunHold humanoid clips authored on top of the project's Mixamo Idle and Run clips,
    /// - Intro_Humanoid.controller (Idle, Walk, Jog, Run, RunHold, PickUp, Panic, Shout), shared by the student and both guards.
    /// Everything lands under Art/Characters/Guard/FemaleGuard_v01 and Art/Characters/IntroAnimations.
    /// </summary>
    public static class OpeningIntroAssets
    {
        const string GuardDir = "Assets/MalolosRush/Art/Characters/Guard/FemaleGuard_v01";
        const string AnimDir = "Assets/MalolosRush/Art/Characters/IntroAnimations";
        const string FemaleBase = "Assets/MalolosRush/Art/Characters/Skins/Outfits/Female/PencilSkirt_v06/Player_Default_F_PencilSkirt_v06.prefab";
        const string FemaleTex = "Assets/MalolosRush/Art/Characters/Skins/Outfits/Female/Face_v06/T_Default_F_Face_v06.png";
        const string ReelClips = "Assets/MalolosRush/Art/Reels/Resources/ReelClips/";
        const string RunFbx = "Assets/MalolosRush/Art/Characters/Skins/Outfits/Male/Animations/School_Boy_Run.fbx";

        // ------------------------------------------------------------ female guard

        public static string BuildFemaleGuard()
        {
            Directory.CreateDirectory(GuardDir);
            string texPath = GuardDir + "/T_Guard_F_v01.png";
            RecolorTexture(texPath);
            AssetDatabase.ImportAsset(texPath);
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);

            var srcMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/MalolosRush/Art/Characters/Skins/Outfits/Female/Face_v06/M_Default_F_Face_v06.mat");
            if (srcMat == null) foreach (var g in AssetDatabase.FindAssets("M_Default_F_Face_v06 t:Material")) srcMat = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(g));
            string matPath = GuardDir + "/M_Guard_F_v01.mat";
            AssetDatabase.DeleteAsset(matPath);
            var mat = new Material(srcMat);
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
            AssetDatabase.CreateAsset(mat, matPath);

            var basePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(FemaleBase);
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(basePrefab);
            PrefabUtility.UnpackPrefabInstance(inst, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            inst.name = "FemaleGuard_v01"; inst.transform.position = Vector3.zero; inst.transform.rotation = Quaternion.identity;
            // visual only
            foreach (var m in inst.GetComponentsInChildren<MonoBehaviour>(true)) Object.DestroyImmediate(m);
            foreach (var c in inst.GetComponentsInChildren<CharacterController>(true)) Object.DestroyImmediate(c);
            foreach (var c in inst.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            foreach (var r in inst.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++) if (mats[i] != null && mats[i].name.Contains("Face_v06")) mats[i] = mat;
                r.sharedMaterials = mats;
            }
            var anim = inst.GetComponentInChildren<Animator>(true);
            var bounds = new Bounds(); bool first = true;
            foreach (var r in inst.GetComponentsInChildren<SkinnedMeshRenderer>(true)) { if (first) { bounds = r.bounds; first = false; } else bounds.Encapsulate(r.bounds); }
            float top = bounds.max.y;
            var head = anim.GetBoneTransform(HumanBodyBones.Head);
            var chest = anim.GetBoneTransform(HumanBodyBones.UpperChest) ?? anim.GetBoneTransform(HumanBodyBones.Chest);
            Color navy = new(.08f, .12f, .28f), brown = new(.16f, .1f, .07f), gold = new(.95f, .72f, .1f), orange = new(.95f, .5f, .1f);
            Part(PrimitiveType.Sphere, "Cap_Crown", navy, new Vector3(0, top - .045f, -.01f), new Vector3(.3f, .17f, .32f), head);
            Part(PrimitiveType.Cylinder, "Cap_Brim", navy, new Vector3(0, top - .115f, .17f), new Vector3(.26f, .008f, .2f), head);
            Part(PrimitiveType.Sphere, "Cap_Badge", gold, new Vector3(0, top - .07f, .17f), new Vector3(.045f, .045f, .014f), head);
            Part(PrimitiveType.Sphere, "Hair_Bun", brown, new Vector3(0, top - .16f, -.17f), new Vector3(.12f, .12f, .12f), head);
            if (chest != null)
            {
                Part(PrimitiveType.Sphere, "Badge_Chest", gold, new Vector3(.07f, chest.position.y + .02f, .1f), new Vector3(.04f, .045f, .012f), chest);
                Part(PrimitiveType.Sphere, "Patch_Shoulder", orange, new Vector3(.17f, chest.position.y + .07f, .015f), new Vector3(.012f, .06f, .06f), chest);
            }
            string prefabPath = GuardDir + "/FemaleGuard_v01.prefab";
            var saved = PrefabUtility.SaveAsPrefabAsset(inst, prefabPath);
            float height = bounds.size.y;
            Object.DestroyImmediate(inst);
            AssetDatabase.SaveAssets();
            return $"saved {prefabPath} height={height:F2} top={top:F2} tex={texPath}";
        }

        static void Part(PrimitiveType type, string name, Color color, Vector3 worldPos, Vector3 size, Transform parent)
        {
            var g = GameObject.CreatePrimitive(type); g.name = name;
            Object.DestroyImmediate(g.GetComponent<Collider>());
            g.transform.SetParent(parent, true); g.transform.position = worldPos; g.transform.rotation = Quaternion.identity; g.transform.localScale = size;
            // size above is a world size at rest; compensate for the bone's scale
            var ls = parent.lossyScale; g.transform.localScale = new Vector3(size.x / ls.x, size.y / ls.y, size.z / ls.z);
            var mat = new Material(Shader.Find("Universal Render Pipeline/Lit")); mat.SetColor("_BaseColor", color); mat.SetFloat("_Smoothness", .15f);
            string p = GuardDir + "/M_" + name + ".mat"; AssetDatabase.DeleteAsset(p); AssetDatabase.CreateAsset(mat, p);
            g.GetComponent<Renderer>().sharedMaterial = mat;
        }

        /// <summary>Recolours the female student atlas into a navy guard uniform: white shirt and grey vest become navy, skin, hair, shoes, ID and lanyard stay.</summary>
        static void RecolorTexture(string outPath)
        {
            var src = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            src.LoadImage(File.ReadAllBytes(FemaleTex.Replace("Assets/", Application.dataPath + "/")));
            int w = src.width, h = src.height; var px = src.GetPixels32();
            Color navy = new(.07f, .11f, .27f);
            // regions that must keep their colours (eyes, mouth), in source pixels (y from the bottom)
            var keep = new List<RectInt> { new RectInt(780, h - 1850, 700, 600), new RectInt(3150, h - 800, 330, 560) };
            int outW = w / 2, outH = h / 2; var outPx = new Color32[outW * outH];
            for (int y = 0; y < outH; y++)
                for (int x = 0; x < outW; x++)
                {
                    int sx = x * 2, sy = y * 2;
                    var p = px[sy * w + sx];
                    Color c = p; Color.RGBToHSV(c, out float hh, out float ss, out float vv);
                    bool protect = false; foreach (var r in keep) if (r.Contains(new Vector2Int(sx, sy))) { protect = true; break; }
                    if (!protect && ss < .2f && vv > .5f) { float shade = Mathf.Lerp(.55f, 1.15f, vv); c = new Color(navy.r * shade, navy.g * shade, navy.b * shade, 1f); }
                    outPx[y * outW + x] = c;
                }
            var dst = new Texture2D(outW, outH, TextureFormat.RGBA32, false); dst.SetPixels32(outPx); dst.Apply();
            File.WriteAllBytes(outPath.Replace("Assets/", Application.dataPath + "/"), dst.EncodeToPNG());
            Object.DestroyImmediate(src); Object.DestroyImmediate(dst);
        }

        // ------------------------------------------------------------ clips + controller

        static AnimationClip LoadClip(string fbx)
        {
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath(fbx)) if (o is AnimationClip c && !c.name.StartsWith("__preview")) return c;
            return null;
        }

        static AnimationClip Derive(AnimationClip src, string name, float length, bool loop)
        {
            var clip = new AnimationClip { name = name, frameRate = 30, legacy = false };
            foreach (var b in AnimationUtility.GetCurveBindings(src))
            {
                var curve = AnimationUtility.GetEditorCurve(src, b);
                clip.SetCurve(b.path, b.type, b.propertyName, curve);
            }
            var set = AnimationUtility.GetAnimationClipSettings(clip); set.loopTime = loop; AnimationUtility.SetAnimationClipSettings(clip, set);
            return clip;
        }

        static void Key(AnimationClip clip, string muscle, params (float t, float v)[] keys)
        {
            var curve = new AnimationCurve();
            foreach (var k in keys) curve.AddKey(new Keyframe(k.t, k.v));
            for (int i = 0; i < curve.length; i++) AnimationUtility.SetKeyLeftTangentMode(curve, i, AnimationUtility.TangentMode.ClampedAuto);
            clip.SetCurve("", typeof(Animator), muscle, curve);
        }
        static void Hold(AnimationClip clip, string muscle, float v, float len = 1f) => Key(clip, muscle, (0, v), (len, v));

        // Tunable pose values (muscle space -1..1). Iterated against rendered previews.
        public static float CrouchHip = .75f, CrouchKnee = -.8f, CrouchSpine = -.55f, ReachArmDown = -.7f;

        public static string BuildClips()
        {
            Directory.CreateDirectory(AnimDir);
            var idle = LoadClip(ReelClips + "Idle.fbx"); var run = LoadClip(RunFbx);
            var walk = LoadClip(ReelClips + "Walk_A.fbx"); var jog = LoadClip(ReelClips + "Jog.fbx"); var talk = LoadClip(ReelClips + "Talk_A.fbx");
            if (idle == null || run == null || walk == null) return "missing source clips idle=" + (idle != null) + " run=" + (run != null) + " walk=" + (walk != null);

            // PickUp: stand, fold at the hips and knees, right hand reaches the floor, straighten up with the hand raised
            var pick = Derive(idle, "Intro_PickUp", 1.3f, false);
            const float L = 1.3f;
            Key(pick, "Spine Front-Back", (0, -.05f), (.4f, CrouchSpine * .6f), (.7f, CrouchSpine), (1.0f, -.15f), (L, -.05f));
            Key(pick, "Chest Front-Back", (0, -.05f), (.4f, CrouchSpine * .5f), (.7f, CrouchSpine * .6f), (1.0f, -.1f), (L, -.05f));
            foreach (var side in new[] { "Left", "Right" })
            {
                Key(pick, side + " Upper Leg Front-Back", (0, 0f), (.4f, CrouchHip * .6f), (.7f, CrouchHip), (1.0f, .2f), (L, 0f));
                Key(pick, side + " Lower Leg Stretch", (0, 0f), (.4f, CrouchKnee * .6f), (.7f, CrouchKnee), (1.0f, -.2f), (L, 0f));
                Key(pick, side + " Foot Up-Down", (0, 0f), (.7f, .3f), (L, 0f));
            }
            Key(pick, "Right Arm Down-Up", (0, -.2f), (.45f, -.2f), (.7f, ReachArmDown), (1.0f, -.2f), (L, -.2f));
            Key(pick, "Right Arm Front-Back", (0, 0f), (.7f, .55f), (1.0f, .5f), (L, .4f));
            Key(pick, "Right Forearm Stretch", (0, .1f), (.7f, .9f), (1.0f, .3f), (L, .2f));
            Key(pick, "Head Nod Down-Up", (0, 0f), (.5f, -.3f), (.7f, -.4f), (1.0f, .1f), (L, 0f));
            AssetDatabase.CreateAsset(pick, AnimDir + "/Intro_PickUp.anim");

            // Panic: flinch back, both hands up by the face, head turning side to side
            var panic = Derive(idle, "Intro_Panic", 1f, true);
            Key(panic, "Spine Front-Back", (0, .25f), (.25f, .3f), (.5f, .22f), (1f, .25f));
            Key(panic, "Chest Front-Back", (0, .2f), (.5f, .25f), (1f, .2f));
            Key(panic, "Head Nod Down-Up", (0, .3f), (.5f, .35f), (1f, .3f));
            Key(panic, "Head Turn Left-Right", (0, 0f), (.25f, .45f), (.5f, 0f), (.75f, -.45f), (1f, 0f));
            foreach (var side in new[] { "Left", "Right" })
            {
                Hold(panic, side + " Arm Down-Up", .15f); Hold(panic, side + " Arm Front-Back", .6f);
                Hold(panic, side + " Forearm Stretch", .95f); Hold(panic, side + " Shoulder Down-Up", .5f);
                Key(panic, side + " Hand Down-Up", (0, 0f), (.25f, .3f), (.5f, 0f), (.75f, .3f), (1f, 0f));
            }
            Key(panic, "Left Upper Leg Front-Back", (0, .1f), (1, .1f)); Key(panic, "Right Upper Leg Front-Back", (0, -.15f), (1, -.15f));
            AssetDatabase.CreateAsset(panic, AnimDir + "/Intro_Panic.anim");

            // RunHold: the project's run with the right arm held out in front carrying the pass
            var hold = Derive(run, "Intro_RunHold", run.length, true);
            float rl = run.length;
            Hold(hold, "Right Shoulder Down-Up", .2f, rl); Hold(hold, "Right Arm Down-Up", .3f, rl); Hold(hold, "Right Arm Front-Back", .75f, rl);
            Hold(hold, "Right Arm Twist In-Out", 0f, rl); Hold(hold, "Right Forearm Stretch", .55f, rl); Hold(hold, "Right Hand Down-Up", 0f, rl);
            AssetDatabase.CreateAsset(hold, AnimDir + "/Intro_RunHold.anim");

            // Controller
            string ctrlPath = AnimDir + "/Intro_Humanoid.controller";
            AssetDatabase.DeleteAsset(ctrlPath);
            var ctrl = UnityEditor.Animations.AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);
            var sm = ctrl.layers[0].stateMachine;
            void State(string name, AnimationClip clip) { var st = sm.AddState(name); st.motion = clip; }
            State("Idle", idle); State("Walk", walk); State("Jog", jog != null ? jog : run); State("Run", run);
            State("RunHold", hold); State("PickUp", pick); State("Panic", panic); State("Shout", talk != null ? talk : idle);
            sm.defaultState = sm.states[0].state;
            AssetDatabase.SaveAssets();
            return "clips + controller saved; idle=" + idle.length + "s walk=" + walk.length + "s jog=" + (jog != null ? jog.length : 0) + "s run=" + run.length + "s";
        }

        // ------------------------------------------------------------ config hookup

        public static string HookConfig()
        {
            var cfg = AssetDatabase.LoadAssetAtPath<OpeningCutsceneConfig>("Assets/MalolosRush/Resources/OpeningCutsceneConfig.asset");
            cfg.femaleGuardPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(GuardDir + "/FemaleGuard_v01.prefab");
            cfg.introController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(AnimDir + "/Intro_Humanoid.controller");
            EditorUtility.SetDirty(cfg); AssetDatabase.SaveAssets();
            return "config: guard=" + (cfg.femaleGuardPrefab != null) + " controller=" + (cfg.introController != null);
        }

        // ------------------------------------------------------------ preview (no Play Mode): pose a prefab with a clip at given times

        /// <summary>Poses a prefab from the Mixamo Idle with muscle overrides ("Muscle Name=value;Other=value" per spec) and renders each as a side or front view.</summary>
        public static string RenderPoses(string prefabPath, string[] specs, string outPng, bool sideView)
        {
            var idle = LoadClip(ReelClips + "Idle.fbx");
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            var go = (GameObject)Object.Instantiate(prefab); go.transform.position = new Vector3(0, 500, 0);
            var animator = go.GetComponentInChildren<Animator>();
            var camGo = new GameObject("TmpCam"); var cam = camGo.AddComponent<Camera>(); cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(.75f, .85f, .95f);
            var lg = new GameObject("TmpLight").AddComponent<Light>(); lg.type = LightType.Directional; lg.transform.rotation = Quaternion.Euler(35, sideView ? 120 : 160, 0);
            int w = 300, h = 420; var sheet = new Texture2D(w * specs.Length, h, TextureFormat.RGB24, false);
            var rt = new RenderTexture(w, h, 24); cam.targetTexture = rt;
            var names = HumanTrait.MuscleName;
            var handler = new HumanPoseHandler(animator.avatar, animator.transform);
            for (int i = 0; i < specs.Length; i++)
            {
                idle.SampleAnimation(go, 1f);
                var pose = new HumanPose(); handler.GetHumanPose(ref pose);
                foreach (var part in specs[i].Split(';'))
                {
                    var kv = part.Split('=');
                    if (kv.Length != 2) continue;
                    int idx = System.Array.IndexOf(names, kv[0].Trim());
                    if (idx >= 0) pose.muscles[idx] = float.Parse(kv[1], System.Globalization.CultureInfo.InvariantCulture);
                }
                handler.SetHumanPose(ref pose);
                cam.transform.position = sideView ? new Vector3(3.3f, 500.9f, 0) : new Vector3(0, 500.9f, 3.3f);
                cam.transform.rotation = Quaternion.Euler(0, sideView ? -90 : 180, 0); cam.fieldOfView = 38;
                cam.Render(); RenderTexture.active = rt;
                var t = new Texture2D(w, h, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, w, h), 0, 0); t.Apply();
                sheet.SetPixels(i * w, 0, w, h, t.GetPixels()); Object.DestroyImmediate(t);
            }
            cam.targetTexture = null; RenderTexture.active = null; rt.Release();
            File.WriteAllBytes(outPng, sheet.EncodeToPNG());
            Object.DestroyImmediate(go); Object.DestroyImmediate(camGo); Object.DestroyImmediate(lg.gameObject); Object.DestroyImmediate(rt);
            return "poses " + outPng;
        }

        public static string RenderClipSheet(string prefabPath, string clipName, float[] times, string outPng, bool sideView)
        {
            var clip = clipName == "RunHold" ? AssetDatabase.LoadAssetAtPath<AnimationClip>(AnimDir + "/Intro_RunHold.anim")
                     : clipName == "PickUp" ? AssetDatabase.LoadAssetAtPath<AnimationClip>(AnimDir + "/Intro_PickUp.anim")
                     : clipName == "Panic" ? AssetDatabase.LoadAssetAtPath<AnimationClip>(AnimDir + "/Intro_Panic.anim")
                     : clipName == "Walk" ? LoadClip(ReelClips + "Walk_A.fbx") : clipName == "Idle" ? LoadClip(ReelClips + "Idle.fbx") : LoadClip(RunFbx);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            var go = (GameObject)Object.Instantiate(prefab); go.transform.position = new Vector3(0, 500, 0);
            var camGo = new GameObject("TmpCam"); var cam = camGo.AddComponent<Camera>(); cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(.75f, .85f, .95f);
            var lg = new GameObject("TmpLight").AddComponent<Light>(); lg.type = LightType.Directional; lg.transform.rotation = Quaternion.Euler(35, sideView ? 120 : 160, 0);
            int w = 300, h = 420; var sheet = new Texture2D(w * times.Length, h, TextureFormat.RGB24, false);
            var rt = new RenderTexture(w, h, 24); cam.targetTexture = rt;
            for (int i = 0; i < times.Length; i++)
            {
                clip.SampleAnimation(go, times[i]);
                cam.transform.position = sideView ? new Vector3(3.3f, 500.9f, 0) : new Vector3(0, 500.9f, 3.3f);
                cam.transform.rotation = Quaternion.Euler(0, sideView ? -90 : 180, 0); cam.fieldOfView = 38;
                cam.Render(); RenderTexture.active = rt;
                var t = new Texture2D(w, h, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, w, h), 0, 0); t.Apply();
                sheet.SetPixels(i * w, 0, w, h, t.GetPixels()); Object.DestroyImmediate(t);
            }
            cam.targetTexture = null; RenderTexture.active = null; rt.Release();
            File.WriteAllBytes(outPng, sheet.EncodeToPNG());
            Object.DestroyImmediate(go); Object.DestroyImmediate(camGo); Object.DestroyImmediate(lg.gameObject); Object.DestroyImmediate(rt);
            return "sheet " + outPng;
        }
    }
}
#endif
