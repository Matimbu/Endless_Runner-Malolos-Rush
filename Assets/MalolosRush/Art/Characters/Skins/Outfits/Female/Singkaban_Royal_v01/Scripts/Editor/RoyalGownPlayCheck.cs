using System.IO;
using System.Linq;
using System.Text;
using MalolosRush.Riding.SkinSwap;
using UnityEditor;
using UnityEngine;

/// <summary>Explicit Play check for the gown: applies a transient owned copy, never buys or equips. Saves are restored by the caller.</summary>
[InitializeOnLoad]
public static class RoyalGownPlayCheck
{
    const string Key = "RoyalGownPlayCheck.Run", OutKey = "RoyalGownPlayCheck.Out";
    static int phase;
    static double since;
    static StringBuilder log = new StringBuilder();
    static PlayerSkinController skins;
    static PlayerController player;
    static float minLocalZ = 9, maxLocalZ = -9, minHem = 9;
    static int samples;

    static RoyalGownPlayCheck()
    {
        EditorApplication.update += Tick;
        Application.logMessageReceived += (m, s, t) => { if (SessionState.GetBool(Key, false) && (t == LogType.Error || t == LogType.Exception)) log.AppendLine("UNITY ERROR: " + m); };
    }

    const string SkinKey = "RoyalGownPlayCheck.Skin";

    public static void Start(string outFile, string skinId)
    {
        SessionState.SetString(SkinKey, skinId);
        Start(outFile);
    }

    public static void Start(string outFile)
    {
        SessionState.SetBool(Key, true);
        SessionState.SetString(OutKey, outFile);
        EditorApplication.EnterPlaymode();
    }

    static void Next(int p) { phase = p; since = EditorApplication.timeSinceStartup; }

    static float Lowest(RiderSkinBinding b)
    {
        float min = 9;
        foreach (var r in b.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            var m = new UnityEngine.Mesh(); r.BakeMesh(m, true);
            foreach (var v in m.vertices) min = Mathf.Min(min, r.transform.TransformPoint(v).y);
            Object.DestroyImmediate(m);
        }
        return min - b.transform.parent.position.y;
    }

    static bool shot;
    static int jumps;

    // Forces the variant on the transient skin, then makes the real controller jump.
    static void Jump(int variant)
    {
        var binding = skins.CurrentBinding;
        // -1 leaves her own alternation in charge; log which jump state actually played
        if (variant >= 0 && binding.GetComponent<RoyalJumpVariant>()) { binding.GetComponent<RoyalJumpVariant>().force = variant; binding.animator.SetInteger("JumpVariant", variant); }
        log.AppendLine("jump " + (++jumps) + " variant param before=" + binding.animator.GetInteger("JumpVariant"));
        typeof(PlayerController).GetMethod("Jump", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(player, null);
        minHem = 9; shot = false; samples = 0;
        Next(jumps == 1 ? 10 : 11);
    }

    // Close render with its own camera: nearby coins hide her from the game camera.
    static void Snap(Vector3 from, Vector3 at, string suffix)
    {
        var go = new GameObject("RoyalCheckCam");
        var cam = go.AddComponent<Camera>();
        cam.fieldOfView = 35; cam.nearClipPlane = .2f;
        go.transform.position = from; go.transform.LookAt(at);
        var rt = new RenderTexture(700, 700, 24);
        cam.targetTexture = rt; cam.Render();
        var tex = new Texture2D(700, 700, TextureFormat.RGB24, false);
        RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, 700, 700), 0, 0); tex.Apply(); RenderTexture.active = null;
        File.WriteAllBytes(Path.ChangeExtension(SessionState.GetString(OutKey, "RoyalGownPlayCheck.txt"), suffix), tex.EncodeToPNG());
        cam.targetTexture = null; rt.Release(); Object.DestroyImmediate(go); Object.DestroyImmediate(tex);
    }

    static void Extent(RiderSkinBinding b, out float low, out float high)
    {
        low = 9; high = -9;
        foreach (var r in b.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            var m = new UnityEngine.Mesh(); r.BakeMesh(m, true);
            foreach (var v in m.vertices) { float y = r.transform.TransformPoint(v).y; low = Mathf.Min(low, y); high = Mathf.Max(high, y); }
            Object.DestroyImmediate(m);
        }
        float o = b.transform.parent.position.y; low -= o; high -= o;
    }

    static void Finish(string line)
    {
        log.AppendLine(line);
        File.WriteAllText(SessionState.GetString(OutKey, "RoyalGownPlayCheck.txt"), log.ToString());
        SessionState.SetBool(Key, false);
        EditorApplication.ExitPlaymode();
    }

    static void Tick()
    {
        if (!SessionState.GetBool(Key, false) || !EditorApplication.isPlaying) return;
        double dt = EditorApplication.timeSinceStartup - since;
        try
        {
            if (phase == 0) { Next(1); return; }
            if (phase == 1)
            {
                skins = Object.FindFirstObjectByType<PlayerSkinController>();
                if (skins == null || skins.CurrentBinding == null || dt < 2) { if (dt > 30) Finish("FAIL no player"); return; }
                player = skins.GetComponent<PlayerController>();
                player.SetInvincible(true);
                var def = Object.Instantiate(skins.CatalogSkins.First(s => s.skinId == SessionState.GetString(SkinKey, "Skin_Singkaban_F_Test")));
                def.ownedByDefault = true;
                log.AppendLine("apply=" + skins.TryApplySkin(def) + " " + skins.LastError);
                var a = skins.CurrentBinding.animator;
                log.AppendLine("controller=" + a.runtimeAnimatorController.name + " avatarHuman=" + a.isHuman + " skirtPlayer=" + (skins.CurrentBinding.GetComponent<RoyalSkirtPlayer>() != null));
                a.Play("Base Layer.Run", 0, 0); Next(2); return;
            }
            var binding = skins.CurrentBinding;
            var animator = binding.animator;
            if (phase == 2)
            {
                float z = binding.transform.InverseTransformPoint(binding.hips.position).z;
                minLocalZ = Mathf.Min(minLocalZ, z); maxLocalZ = Mathf.Max(maxLocalZ, z);
                if (samples++ % 10 == 0) minHem = Mathf.Min(minHem, Lowest(binding));
                if (dt < 3) return;
                ScreenCapture.CaptureScreenshot(Path.ChangeExtension(SessionState.GetString(OutKey, "RoyalGownPlayCheck.txt"), ".run.png"));
                log.AppendLine("Run state=" + animator.GetCurrentAnimatorStateInfo(0).IsName("Run") + " hips local z " + minLocalZ.ToString("F3") + ".." + maxLocalZ.ToString("F3") + " lowest above player=" + minHem.ToString("F3"));
                typeof(PlayerController).GetMethod("Slide", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic).Invoke(player, null);
                minHem = 9; shot = false; Next(3); return;
            }
            if (phase == 3)
            {
                var info = animator.GetCurrentAnimatorStateInfo(0);
                if (samples++ % 3 == 0)
                {
                    float low, high; Extent(binding, out low, out high);
                    minHem = Mathf.Min(minHem, low);
                    log.AppendLine("t=" + dt.ToString("F2") + " sliding=" + player.IsSliding + " slideState=" + info.IsName("Slide") + " nt=" + info.normalizedTime.ToString("F2") + " top=" + high.ToString("F3") + " low=" + low.ToString("F3") + " hipsZ=" + binding.transform.InverseTransformPoint(binding.hips.position).z.ToString("F3"));
                }
                if (!shot && dt > .55)
                {
                    shot = true; ScreenCapture.CaptureScreenshot(Path.ChangeExtension(SessionState.GetString(OutKey, "RoyalGownPlayCheck.txt"), ".duck.png"));
                    var cam = Camera.main;
                    Vector3 c0 = binding.transform.parent.position + Vector3.up * .55f, f = binding.transform.parent.forward, s0 = binding.transform.parent.right;
                    Snap(c0 + s0 * 2.6f, c0, ".side.png");
                    Snap(c0 - f * 2.8f + Vector3.up * 1.0f, c0, ".behind.png");
                    Snap(c0 + f * 2.8f + Vector3.up * .4f, c0, ".front.png");
                    log.AppendLine("cam=" + (cam ? cam.transform.position.ToString("F2") : "none") + " player=" + player.transform.position.ToString("F2") + " viewport=" + (cam ? cam.WorldToViewportPoint(binding.hips.position).ToString("F2") : "-") + " skinActive=" + binding.gameObject.activeInHierarchy);
                    foreach (var r in binding.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                        log.AppendLine(r.name + " enabled=" + r.enabled + " visible=" + r.isVisible + " boundsMin=" + r.bounds.min.ToString("F2") + " boundsMax=" + r.bounds.max.ToString("F2") + " hasMesh=" + (r.sharedMesh != null));
                }
                if (dt < 1.8) return;
                log.AppendLine("Slide done, lowest=" + minHem.ToString("F3"));
                jumps = 0; Jump(-1); return;
            }
            if (phase == 10 || phase == 11)
            {
                var info = animator.GetCurrentAnimatorStateInfo(0);
                float low, high; Extent(binding, out low, out high);
                float yaw = Vector3.SignedAngle(binding.transform.parent.forward, Vector3.ProjectOnPlane(binding.hips.forward, Vector3.up), Vector3.up);
                minHem = Mathf.Min(minHem, low);
                var hl = player.transform.InverseTransformPoint(binding.hips.position);
                log.AppendLine("F t=" + dt.ToString("F3") + " st=" + (info.IsName("JumpSpin") ? "Spin" : info.IsName("Jump") ? "Jump" : info.IsName("Run") ? "Run" : "?") + (animator.IsInTransition(0) ? "*" : "") + " nt=" + info.normalizedTime.ToString("F2") + " pY=" + player.transform.position.y.ToString("F3") + " hips=" + hl.ToString("F3") + " model=" + binding.transform.localPosition.ToString("F3") + " scaleY=" + binding.transform.localScale.y.ToString("F3") + " grounded=" + typeof(PlayerController).GetField("isGrounded", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(player));
                if (samples++ % 2 == 0)
                    log.AppendLine((phase == 10 ? "spin" : "normal") + " t=" + dt.ToString("F2") + " state=" + (info.IsName("JumpSpin") ? "JumpSpin" : info.IsName("Jump") ? "Jump" : info.IsName("Run") ? "Run" : "other") + " nt=" + info.normalizedTime.ToString("F2") + " hipsYaw=" + yaw.ToString("F0") + " low=" + low.ToString("F3") + " top=" + high.ToString("F3") + " playerY=" + player.transform.position.y.ToString("F2"));
                if (phase == 10 && !shot && info.IsName("JumpSpin") && info.normalizedTime > .35f)
                {
                    shot = true;
                    Vector3 c0 = binding.transform.parent.position + Vector3.up * .8f, f = binding.transform.parent.forward;
                    Snap(c0 - f * 3.2f + Vector3.up * 1.2f, c0, ".spin_behind.png");
                    Snap(c0 + binding.transform.parent.right * 3f, c0, ".spin_side.png");
                    ScreenCapture.CaptureScreenshot(Path.ChangeExtension(SessionState.GetString(OutKey, "RoyalGownPlayCheck.txt"), ".spin_game.png"));
                }
                if (dt < 1.6) return;
                log.AppendLine((phase == 10 ? "spin" : "normal") + " jump lowest=" + minHem.ToString("F3") + " variant now=" + animator.GetInteger("JumpVariant"));
                if (jumps < 4) { Jump(-1); return; }
                Finish("COMPLETE");
                return;
            }
            if (phase == 4 && dt > 1.5)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/MalolosRush/Prefabs/PowerUps/PowerUp_Motorcycle.prefab");
                Object.Instantiate(prefab, player.transform.position + Vector3.up * .5f, Quaternion.identity);
                Physics.SyncTransforms(); Next(5); return;
            }
            if (phase == 5)
            {
                var ride = player.GetComponent<MotorcycleRideController>();
                if (!ride.IsRiding) { if (dt > 3) Finish("FAIL bike pickup did not activate; " + ride.LastError); return; }
                log.AppendLine("Riding, first contact error=" + ride.bikeRig.MaxContactError.ToString("F3"));
                Next(6); return;
            }
            if (phase == 6 && dt > 1)
            {
                var ride = player.GetComponent<MotorcycleRideController>();
                log.AppendLine("Riding after 1s, contact error=" + ride.bikeRig.MaxContactError.ToString("F3"));
                ScreenCapture.CaptureScreenshot(Path.ChangeExtension(SessionState.GetString(OutKey, "RoyalGownPlayCheck.txt"), ".bike.png"));
                var b = skins.CurrentBinding;
                float low, high; Extent(b, out low, out high);
                var rig = ride.bikeRig.transform;
                log.AppendLine("ride: gown low=" + low.ToString("F3") + " top=" + high.ToString("F3") + " seat=" + (ride.bikeRig.seat.position.y - b.transform.parent.position.y).ToString("F3") + " hips=" + (b.hips.position.y - b.transform.parent.position.y).ToString("F3") + " mountParent=" + b.transform.parent.name + " animatorOn=" + b.animator.enabled);
                foreach (var r in rig.GetComponentsInChildren<MeshRenderer>()) log.AppendLine(" kalesa part " + r.name + " minY=" + (r.bounds.min.y - b.transform.parent.position.y).ToString("F2") + " maxY=" + (r.bounds.max.y - b.transform.parent.position.y).ToString("F2"));
                Vector3 c0 = ride.bikeRig.seat.position, f = rig.forward, s0 = rig.right;
                var cart = rig.GetComponentsInChildren<Renderer>().Where(r => !r.transform.IsChildOf(b.transform)).ToArray();
                foreach (var r in cart) r.enabled = false;
                Snap(c0 + s0 * 2.4f + Vector3.up * .2f, c0 + Vector3.down * .4f, ".ride_side_nocart.png");
                Snap(c0 + f * 2.4f + Vector3.up * .3f, c0 + Vector3.down * .4f, ".ride_front_nocart.png");
                foreach (var r in cart) r.enabled = true;
                var footrest = ride.bikeRig.leftPeg;
                log.AppendLine("footrest=" + (footrest.position.y - b.transform.parent.position.y).ToString("F3"));
                var sp = b.GetComponent<RoyalSkirtPlayer>();
                var fu = RoyalGownSetup.FindDeep(b.transform, "Skirt_Front_Upper");
                log.AppendLine("skirtPlayer enabled=" + sp.enabled + " frontUpper scale=" + fu.localScale.ToString("F2") + " pos=" + fu.localPosition.ToString("F3"));
                foreach (var r in b.GetComponentsInChildren<SkinnedMeshRenderer>())
                {
                    var m = new UnityEngine.Mesh(); r.BakeMesh(m, true); float lo = 9;
                    foreach (var v in m.vertices) lo = Mathf.Min(lo, r.transform.TransformPoint(v).y);
                    Object.DestroyImmediate(m);
                    log.AppendLine(" " + r.name + " lowest=" + (lo - b.transform.parent.position.y).ToString("F3") + " rootBone=" + (r.rootBone ? r.rootBone.name : "-"));
                }
                Snap(c0 + s0 * 3.2f + Vector3.up * .3f, c0 + Vector3.down * .4f, ".ride_side.png");
                Snap(c0 - f * 3.4f + Vector3.up * .8f, c0 + Vector3.down * .3f, ".ride_behind.png");
                Next(7); return;
            }
            if (phase == 7 && dt > .5) Finish("COMPLETE");
        }
        catch (System.Exception e) { Finish("FAIL phase=" + phase + " " + e); }
    }
}
