using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Reproducible captures of the real gameplay models and UI. Never saves scenes.</summary>
[InitializeOnLoad]
public static class HowToPlayCapture
{
    static HowToPlayCapture() { EditorApplication.playModeStateChanged += OnPlay; }
    public const string Folder = "Assets/MalolosRush/UI/Resources/HowToPlay_v01/";
    static PlayerController player;
    static int shot;
    static double next;
    static readonly string[] Names = { "Move", "Jump", "Slide", "Ensaymada", "Inipit", "Kalesa", "Salakot", "Singkaban", "HeritageKey" };
    static readonly PowerUpType[] Types = { PowerUpType.CoinMagnet, PowerUpType.CobraEnergyDrink, PowerUpType.Motorcycle, PowerUpType.CrowdEvasion, PowerUpType.Ambulance };
    static GameObject pickup;
    static Vector3 groundPosition;

    public static void CaptureInipitRoad()
    {
        player = UnityEngine.Object.FindFirstObjectByType<PlayerController>();
        if (player == null) throw new InvalidOperationException("GamePlay must be running");
        var gm = UnityEngine.Object.FindFirstObjectByType<GameManager>();
        gm.LeaveRetainedRun(); gm.enabled = false;
        player.ResetForNewRun(player.transform.position, player.transform.rotation);
        player.SetShowcaseSafe(true); player.enabled = false;
        groundPosition = player.transform.position;
        Time.timeScale = 0;
        foreach (var c in UnityEngine.Object.FindObjectsByType<Collider>(FindObjectsSortMode.None)) c.enabled = false;
        var root = UnityEngine.Object.Instantiate(Resources.Load<GameObject>("ReelModels/inipit_three_stack/Reel_Inipit_ThreeStack"));
        try
        {
            var renderers = root.GetComponentsInChildren<Renderer>();
            Bounds b = renderers[0].bounds; foreach (var r in renderers) b.Encapsulate(r.bounds);
            float k = 1.5f / Mathf.Max(b.size.x, b.size.z);
            root.transform.localScale *= k;
            root.transform.position = groundPosition + player.RightDirection * 1.3f + Vector3.up * 1.2f - b.center * k;
            player.CharacterAnimator.Update(.1f);
            SaveWorld("InipitCurrent");
        }
        finally { UnityEngine.Object.DestroyImmediate(root); }
        AssetDatabase.ImportAsset(Folder + "InipitCurrent.png", ImportAssetOptions.ForceUpdate);
        Debug.Log("Captured current Inipit on the gameplay road");
    }

    public static void StartSession()
    {
        SessionState.SetBool("HowToPlayCapturePending", true);
        EditorApplication.isPlaying = true;
    }
    static void OnPlay(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool("HowToPlayInipitRoadPending", false))
        {
            SessionState.SetBool("HowToPlayInipitRoadPending", false);
            EditorApplication.delayCall += CaptureInipitRoad;
            return;
        }
        if (state != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool("HowToPlayCapturePending", false)) return;
        SessionState.SetBool("HowToPlayCapturePending", false);
        EditorApplication.playModeStateChanged -= OnPlay;
        EditorApplication.delayCall += Begin;
    }
    public static void Begin()
    {
        if (!Application.isPlaying) throw new InvalidOperationException("Open GamePlay in Play mode first.");
        player = UnityEngine.Object.FindFirstObjectByType<PlayerController>();
        var manager = UnityEngine.Object.FindFirstObjectByType<GameManager>();
        manager.LeaveRetainedRun();
        manager.enabled = false;
        player.ResetForNewRun(player.transform.position, player.transform.rotation);
        player.SetShowcaseSafe(true);
        player.enabled = false;
        groundPosition = player.transform.position;
        // No collisions, pickup awards, road motion or incidental run progress during the staged captures.
        foreach (var c in UnityEngine.Object.FindObjectsByType<Collider>(FindObjectsSortMode.None)) c.enabled = false;
        foreach (var b in UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
            if (b is RoadSpawner || b is VehicleMover || b is GuardController) b.enabled = false;
        Directory.CreateDirectory(Folder);
        shot = -1;
        EditorApplication.update -= Tick;
        EditorApplication.update += Tick;
        next = 0;
    }

    static void Tick()
    {
        if (!Application.isPlaying || player == null) { EditorApplication.update -= Tick; return; }
        if (EditorApplication.timeSinceStartup < next) return;
        if (shot >= 0) SaveWorld(Names[shot]);
        shot++;
        PowerUpManager.Instance.ClearActivePowerUps();
        if (pickup != null) UnityEngine.Object.DestroyImmediate(pickup);
        if (shot == Names.Length)
        {
            Time.timeScale = 0;
            EditorApplication.update -= Tick;
            AssetDatabase.Refresh();
            ImportPictures();
            Debug.Log("How to Play: nine gameplay captures complete.");
            return;
        }
        Time.timeScale = 1;
        player.transform.position = groundPosition + (shot == 1 ? Vector3.up * 1.5f : Vector3.zero);
        var animator = player.CharacterAnimator;
        animator.Rebind(); animator.Update(0);
        if (shot == 1) animator.SetTrigger("Jump");
        if (shot == 2) animator.SetTrigger("Slide");
        if (shot >= 3 && shot <= 7)
        {
            var type = Types[shot - 3];
            // Restore the collection flag immediately; screenshot staging must not unlock a Museum reel.
            string actualKey = "HeritageReel_PowerUpCollected_" + type;
            bool existed = PlayerPrefs.HasKey(actualKey); int value = PlayerPrefs.GetInt(actualKey);
            PowerUpManager.Instance.ActivatePowerUp(type);
            if (existed) PlayerPrefs.SetInt(actualKey, value); else PlayerPrefs.DeleteKey(actualKey);
            PlayerPrefs.Save();
        }
        if (shot == 8)
        {
            pickup = UnityEngine.Object.Instantiate(HeritageRelicArt.Template);
            pickup.transform.position = player.transform.position + player.ForwardDirection * 3f + Vector3.up * 1.1f;
            pickup.SetActive(true);
            foreach (var c in pickup.GetComponentsInChildren<Collider>()) c.enabled = false;
        }
        if (shot == 3 || shot == 4 || shot == 6)
        {
            int id = shot == 3 ? 1 : shot == 4 ? 0 : 3;
            pickup = UnityEngine.Object.Instantiate(Resources.Load<GameObject>("PowerUpThemes_v01/" + id));
            pickup.transform.position = groundPosition + player.RightDirection * 1.3f + Vector3.up * 1.2f;
        }
        next = EditorApplication.timeSinceStartup + (shot == 1 ? .22 : shot == 2 ? .25 : .45);
    }

    public static void SaveWorld(string name)
    {
        var camera = Camera.main;
        var rt = new RenderTexture(1000, 600, 24);
        var old = camera.targetTexture; var active = RenderTexture.active;
        var oldPosition = camera.transform.position; var oldRotation = camera.transform.rotation;
        if (name != "Singkaban")
        {
            bool side = name == "Jump" || name == "Slide";
            camera.transform.position = groundPosition - player.ForwardDirection * (side ? 3f : 4.8f) + player.RightDirection * (side ? 4.8f : 1.8f) + Vector3.up * 2.5f;
            camera.transform.LookAt(groundPosition + Vector3.up * (name == "Jump" ? 1.7f : 1.1f) + player.ForwardDirection * .6f);
        }
        try
        {
            camera.targetTexture = rt; camera.Render(); RenderTexture.active = rt;
            var tex = new Texture2D(1000, 600, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1000, 600), 0, 0); tex.Apply();
            File.WriteAllBytes(Folder + name + ".png", tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
        }
        finally { camera.transform.SetPositionAndRotation(oldPosition, oldRotation); camera.targetTexture = old; RenderTexture.active = active; rt.Release(); UnityEngine.Object.DestroyImmediate(rt); }
    }

    public static void ImportPictures()
    {
        foreach (var path in Directory.GetFiles(Folder, "*.png"))
        {
            var imp = (TextureImporter)AssetImporter.GetAtPath(path.Replace('\\', '/'));
            imp.textureType = TextureImporterType.Sprite; imp.spriteImportMode = SpriteImportMode.Single;
            imp.mipmapEnabled = false; imp.maxTextureSize = 1024; imp.textureCompression = TextureImporterCompression.Compressed;
            imp.SaveAndReimport();
        }
    }

    public static string Preview(int width, int height, float scrollPosition = 1)
    {
        var go = new GameObject("TutorialPreview", typeof(Canvas));
        var camGo = new GameObject("TutorialPreviewCamera");
        var rt = new RenderTexture(width, height, 24);
        try
        {
            var cam = camGo.AddComponent<Camera>(); cam.enabled = false; cam.targetTexture = rt; cam.cullingMask = 1 << 5;
            var canvas = go.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = cam; canvas.planeDistance = 10;
            Canvas.ForceUpdateCanvases();
            MenuScreen.Open<HowToPlayScreen>(canvas);
            foreach (var t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 5;
            foreach (var g in go.GetComponentsInChildren<CanvasGroup>(true)) g.alpha = 1;
            Canvas.ForceUpdateCanvases();
            var scroll = go.GetComponentInChildren<UnityEngine.UI.ScrollRect>();
            if (scroll != null) { scroll.verticalNormalizedPosition = scrollPosition; Canvas.ForceUpdateCanvases(); }
            cam.Render();
            var active = RenderTexture.active; RenderTexture.active = rt;
            var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, width, height), 0, 0); tex.Apply(); RenderTexture.active = active;
            Directory.CreateDirectory("Exports/HowToPlay");
            string path = Path.GetFullPath("Exports/HowToPlay/HowToPlay_" + width + "x" + height + (scrollPosition < 1 ? "_scroll" + scrollPosition.ToString("F1", System.Globalization.CultureInfo.InvariantCulture) : "") + ".png");
            File.WriteAllBytes(path, tex.EncodeToPNG()); UnityEngine.Object.DestroyImmediate(tex); return path;
        }
        finally { UnityEngine.Object.DestroyImmediate(go); UnityEngine.Object.DestroyImmediate(camGo); rt.Release(); UnityEngine.Object.DestroyImmediate(rt); }
    }
}







