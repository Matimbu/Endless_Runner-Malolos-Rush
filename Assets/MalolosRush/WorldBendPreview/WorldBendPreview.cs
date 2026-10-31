#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// Editor-only trial. No scene, material asset, physics or player-save changes.
[InitializeOnLoad]
public static class WorldBendPreviewMenu
{
    public static WorldBendPreview Active { get; private set; }
    const string Key = "MalolosRush.WorldBendPreview";
    public static bool Requested => SessionState.GetBool(Key, true);
    // Editor-only quality. Lite = bigger triangles and a lower tessellation cap (much lighter in the Editor); Full = original 6 m / 64x.
    const string LiteKey = "MalolosRush.WorldBendPreview.Lite", LiteItem = "Malolos Rush/World Bend Preview/Lite Quality (faster Editor)";
    public static bool Lite => EditorPrefs.GetBool(LiteKey, true);
    [MenuItem(LiteItem)] static void ToggleLite() => EditorPrefs.SetBool(LiteKey, !Lite);
    [MenuItem(LiteItem, true)] static bool ToggleLiteCheck() { Menu.SetChecked(LiteItem, Lite); return true; }
    static WorldBendPreviewMenu()
    {
        EditorApplication.playModeStateChanged += state => {
            if (state == PlayModeStateChange.EnteredPlayMode && Requested) Enable();
            if (state == PlayModeStateChange.ExitingPlayMode) Shader.SetGlobalVector("_MRBendSettings", Vector4.zero);
        };
        UnityEngine.SceneManagement.SceneManager.sceneLoaded += (scene, mode) => EnsureForScene(scene);
        UnityEngine.SceneManagement.SceneManager.activeSceneChanged += (previous, scene) => EnsureForScene(scene);
        EditorApplication.delayCall += () => { if (EditorApplication.isPlaying && Requested) Enable(); };
    }
    [MenuItem("Malolos Rush/World Bend Preview/ON (Play Mode)")]
    public static void Enable()
    {
        SessionState.SetBool(Key, true);
        if (!EditorApplication.isPlaying) { Debug.Log("World Bend preview ready. Press Play in GamePlay to see it."); return; }
        EnsureForScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
    }
    static void EnsureForScene(UnityEngine.SceneManagement.Scene scene)
    {
        if (!Requested || !EditorApplication.isPlaying || !scene.IsValid() || !scene.isLoaded ||
            !string.Equals(scene.name, "GamePlay", System.StringComparison.OrdinalIgnoreCase)) return;
        // Additive preload fires sceneLoaded while MainMenu may still be active.
        // Retained gameplay can also be hidden, so include inactive instances.
        foreach (var existing in Object.FindObjectsByType<WorldBendPreview>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (existing.gameObject.scene == scene) { Active = existing; return; }
        var go = new GameObject("World Bend Preview — temporary");
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, scene);
        Active = go.AddComponent<WorldBendPreview>();
        if (Active == null) { Object.DestroyImmediate(go); Debug.LogError("Could not attach World Bend preview."); return; }
        Debug.Log("World Bend preview enabled: " + Active.RendererCount + " renderers.");
    }
    [MenuItem("Malolos Rush/World Bend Preview/OFF — Original Flat View")]
    public static void Disable()
    {
        SessionState.SetBool(Key, false);
        if (Active != null) Object.DestroyImmediate(Active.gameObject);
        Active = null;
        foreach (var preview in Object.FindObjectsByType<WorldBendPreview>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            Object.DestroyImmediate(preview.gameObject);
        Shader.SetGlobalVector("_MRBendSettings", Vector4.zero);
    }
}
[DefaultExecutionOrder(10000)]
public sealed class WorldBendPreview : MonoBehaviour
{
    [Range(0, 1)] public float strength = 1f;
    [Min(15)] public float flatDistance = 30f;
    [Range(.0001f, .004f)] public float curvature = .00085f;
    [Min(30)] public float fogStartDistance = 110f;
    [Min(60)] public float fogEndDistance = 240f;
    public int RendererCount => originals.Count;
    public int MaterialCount => copies.Count;
    public float AppliedStrength { get; private set; }
    struct Original { public Material[] materials; public Bounds bounds; }
    readonly Dictionary<Renderer, Original> originals = new Dictionary<Renderer, Original>();
    readonly Dictionary<Material, Material> copies = new Dictionary<Material, Material>();
    readonly Dictionary<Material, Material> rigidCopies = new Dictionary<Material, Material>();
    readonly Dictionary<(Material, bool), Material> glowCopies = new Dictionary<(Material, bool), Material>();
    Shader bentUnlit;
    struct OriginalLOD { public LOD[] levels; public LODFadeMode fadeMode; public bool animate; }
    readonly Dictionary<LODGroup, OriginalLOD> originalLODs = new Dictionary<LODGroup, OriginalLOD>();
    PlayerController player;
    Camera cameraTarget;
    Shader shader;
    float nextScan;
    GameObject groundSupport;
    Mesh supportMesh;
    bool fogApplied, originalFog;
    FogMode originalFogMode;
    float originalFogStart, originalFogEnd;
    Color originalFogColor;
    static readonly int Settings = Shader.PropertyToID("_MRBendSettings");
    void OnEnable()
    {
        shader = Shader.Find("MalolosRush/Preview/WorldBendLit");
        if (shader == null || !shader.isSupported || !SystemInfo.supportsTessellationShaders) { Debug.LogError("This desktop World Bend preview requires tessellation support; original view retained."); enabled = false; return; }
        RenderPipelineManager.beginCameraRendering += BeginCamera;
        RenderPipelineManager.endCameraRendering += EndCamera;
        AssemblyReloadEvents.beforeAssemblyReload += Restore;
        PooledObject.EditorVisualActivated += PrepareSpawnedObject;
        foreach (var c in Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (c.gameObject.scene == gameObject.scene && c.GetComponent<CameraFollow>() != null) WorldBendRigid.LimitFarClip(c);
        Scan();
        CreateGroundSupport();
    }
    void Scan()
    {
        foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            PrepareRenderer(r);
        foreach (var lod in Object.FindObjectsByType<LODGroup>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            TuneLOD(lod);
    }
    void PrepareSpawnedObject(GameObject instance)
    {
        foreach (var r in instance.GetComponentsInChildren<Renderer>(true)) PrepareRenderer(r);
        foreach (var lod in instance.GetComponentsInChildren<LODGroup>(true)) TuneLOD(lod);
    }
    void TuneLOD(LODGroup group)
    {
        if (group.gameObject.scene != gameObject.scene || originalLODs.ContainsKey(group) || group.GetComponentInParent<Canvas>() != null) return;
        var levels = group.GetLODs();
        if (levels.Length == 0) return;
        originalLODs.Add(group, new OriginalLOD { levels = (LOD[])levels.Clone(), fadeMode = group.fadeMode, animate = group.animateCrossFading });
        var scale = group.transform.lossyScale;
        float size = group.size * Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.y), Mathf.Abs(scale.z));
        // Keep the cheap last model to about 200 m at 60 degrees vertical FOV.
        // A 0.603 m cone's old 0.012 cutoff culled it at only about 44 m (LOD bias 1).
        float farCutoff = Mathf.Max(.00001f, size * Mathf.Max(.01f, QualitySettings.lodBias) / (1.1547005f * 200f));
        float previous = 1f;
        for (int i = 0; i < levels.Length; i++)
        {
            float cutoff = i == levels.Length - 1
                ? Mathf.Min(levels[i].screenRelativeTransitionHeight * .35f, farCutoff)
                : levels[i].screenRelativeTransitionHeight * .6f;
            levels[i].screenRelativeTransitionHeight = Mathf.Min(cutoff, previous * .9f);
            levels[i].fadeTransitionWidth = .18f;
            previous = levels[i].screenRelativeTransitionHeight;
        }
        group.fadeMode = LODFadeMode.CrossFade;
        group.animateCrossFading = true;
        group.SetLODs(levels);
    }
    void PrepareRenderer(Renderer r)
        {
            if (r == null || originals.ContainsKey(r) || r.gameObject.scene != gameObject.scene || r.GetComponentInParent<Canvas>() != null) return;
            var mats = r.sharedMaterials;
            Material[] replacement = null;
            bool rigid = WorldBendRigid.IsRigid(r);
            for (int i = 0; i < mats.Length; i++)
            {
                var m = mats[i];
                if (m == null) continue;
                if (!(r is ParticleSystemRenderer) && WorldBendRigid.IsGlow(m))
                {
                    if (bentUnlit == null) bentUnlit = Shader.Find("MalolosRush/BentUnlit");
                    if (bentUnlit == null) continue;
                    if (replacement == null) replacement = (Material[])mats.Clone();
                    var gc = WorldBendRigid.GlowCopy(glowCopies, m, bentUnlit, rigid && !(r is ParticleSystemRenderer));
                    gc.hideFlags = HideFlags.HideAndDontSave; replacement[i] = gc; continue;
                }
                if (m.shader.name != WorldBendRigid.LitName) continue;
                if (replacement == null) replacement = (Material[])mats.Clone();
                var pool = rigid ? rigidCopies : copies;
                if (!pool.TryGetValue(m, out var copy))
                {
                    copy = new Material(m) { shader = shader, name = m.name + (rigid ? " (bend preview rigid)" : " (bend preview)"), hideFlags = HideFlags.HideAndDontSave };
                    WorldBendRigid.Mark(copy, rigid);
                    // Curving the view can reveal the backs of single-sided facade panels.
                    // Only temporary copies change; the authored materials retain their culling.
                    copy.SetFloat("_Cull", (float)CullMode.Off);
                    pool.Add(m, copy);
                }
                replacement[i] = copy;
            }
            if (replacement == null) return;
            originals.Add(r, new Original { materials = mats, bounds = r.localBounds });
            r.sharedMaterials = replacement;
            // Bounds only; meshes, transforms and collider shapes remain untouched.
            if (r is ParticleSystemRenderer) return;
            var b = r.localBounds;
            float scale = Mathf.Max(.001f, Mathf.Min(Mathf.Abs(r.transform.lossyScale.x), Mathf.Abs(r.transform.lossyScale.y), Mathf.Abs(r.transform.lossyScale.z)));
            b.Expand(WorldBendRigid.BoundsPad / scale);
            r.localBounds = b;
    }
    void CreateGroundSupport()
    {
        Material groundMaterial = null;
        foreach (var pair in originals)
            if (pair.Key != null && pair.Key.name.StartsWith("Ground_") && pair.Key.sharedMaterial != null)
            { groundMaterial = pair.Key.sharedMaterial; break; }
        if (groundMaterial == null) return;
        // Dense temporary visual floor seals gaps under enormous, sparsely tessellated ground boxes.
        // No collider and no changes to the authored city.
        const int cells = 120;
        const float step = 10f;
        var vertices = new Vector3[(cells + 1) * (cells + 1)];
        var normals = new Vector3[vertices.Length];
        var uv = new Vector2[vertices.Length];
        var indices = new int[cells * cells * 6];
        for (int z = 0; z <= cells; z++) for (int x = 0; x <= cells; x++)
        {
            int i = z * (cells + 1) + x;
            vertices[i] = new Vector3((x - cells / 2) * step, -1.5f, (z - cells / 2) * step);
            normals[i] = Vector3.up;
            uv[i] = new Vector2(x, z);
        }
        int t = 0;
        for (int z = 0; z < cells; z++) for (int x = 0; x < cells; x++)
        {
            int i = z * (cells + 1) + x;
            indices[t++] = i; indices[t++] = i + cells + 1; indices[t++] = i + 1;
            indices[t++] = i + 1; indices[t++] = i + cells + 1; indices[t++] = i + cells + 2;
        }
        supportMesh = new Mesh { name = "Temporary curved ground support", hideFlags = HideFlags.HideAndDontSave };
        supportMesh.vertices = vertices; supportMesh.normals = normals; supportMesh.uv = uv;
        supportMesh.triangles = indices;
        supportMesh.bounds = new Bounds(new Vector3(0, -300, 0), new Vector3(1200, 1200, 1200));
        groundSupport = new GameObject("Temporary ground under curved city");
        groundSupport.transform.SetParent(transform, false);
        groundSupport.AddComponent<MeshFilter>().sharedMesh = supportMesh;
        var renderer = groundSupport.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = groundMaterial;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
    }
    void LateUpdate()
    {
        if (player == null)
            foreach (var candidate in Object.FindObjectsByType<PlayerController>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (candidate.gameObject.scene == gameObject.scene) { player = candidate; break; }
        if (cameraTarget == null)
            foreach (var candidate in Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (candidate.gameObject.scene == gameObject.scene && candidate.GetComponent<CameraFollow>() != null)
                { cameraTarget = candidate; break; }
        if (player == null || cameraTarget == null || player.gameObject.scene.name != "GamePlay") { AppliedStrength = 0; return; }
        if (Time.unscaledTime >= nextScan) { nextScan = Time.unscaledTime + 1f; Scan(); }
        AppliedStrength = strength;
        WorldBendRigid.LimitFarClip(cameraTarget, fogEndDistance);
        Shader.SetGlobalVector("_MRBendOrigin", player.transform.position);
        if (groundSupport != null)
            groundSupport.transform.position = new Vector3(Mathf.Round(player.transform.position.x / 10) * 10, 0,
                Mathf.Round(player.transform.position.z / 10) * 10);
    }
    void BeginCamera(ScriptableRenderContext context, Camera cam)
    {
        bool apply = cam == cameraTarget && !OpeningCutscene.Active;
        Shader.SetGlobalVector(Settings, apply ? new Vector4(AppliedStrength, flatDistance, curvature, 0) : Vector4.zero);
        Shader.SetGlobalVector("_MRTessSettings", WorldBendPreviewMenu.Lite ? new Vector4(12f, 16f, 0, 0) : new Vector4(6f, 64f, 0, 0));
        if (apply && AppliedStrength > 0)
        {
            originalFog = RenderSettings.fog; originalFogMode = RenderSettings.fogMode;
            originalFogStart = RenderSettings.fogStartDistance; originalFogEnd = RenderSettings.fogEndDistance;
            originalFogColor = RenderSettings.fogColor;
            fogApplied = true;
            // Far structures behind the crest should merge into the horizon instead of
            // leaving isolated lamp heads / roof tips silhouetted above hidden bases.
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear;
            float view = GraphicsQuality.ViewScale;
            RenderSettings.fogStartDistance = fogStartDistance * view;
            RenderSettings.fogEndDistance = Mathf.Max(fogStartDistance * view + 20, fogEndDistance * view);
            RenderSettings.fogColor = Color.Lerp(originalFogColor, new Color(.64f, .76f, .88f), .6f);
        }
    }
    void RestoreFog()
    {
        if (!fogApplied) return;
        RenderSettings.fog = originalFog; RenderSettings.fogMode = originalFogMode;
        RenderSettings.fogStartDistance = originalFogStart; RenderSettings.fogEndDistance = originalFogEnd;
        RenderSettings.fogColor = originalFogColor;
        fogApplied = false;
    }
    void EndCamera(ScriptableRenderContext context, Camera cam)
    {
        Shader.SetGlobalVector(Settings, Vector4.zero);
        RestoreFog();
    }
    void OnDisable() => Restore();
    void Restore()
    {
        RenderPipelineManager.beginCameraRendering -= BeginCamera;
        RenderPipelineManager.endCameraRendering -= EndCamera;
        AssemblyReloadEvents.beforeAssemblyReload -= Restore;
        PooledObject.EditorVisualActivated -= PrepareSpawnedObject;
        Shader.SetGlobalVector(Settings, Vector4.zero);
        RestoreFog();
        if (groundSupport != null) DestroyImmediate(groundSupport);
        if (supportMesh != null) DestroyImmediate(supportMesh);
        foreach (var pair in originalLODs)
            if (pair.Key != null)
            {
                pair.Key.SetLODs(pair.Value.levels);
                pair.Key.fadeMode = pair.Value.fadeMode;
                pair.Key.animateCrossFading = pair.Value.animate;
            }
        originalLODs.Clear();
        foreach (var pair in originals)
            if (pair.Key != null) { pair.Key.sharedMaterials = pair.Value.materials; pair.Key.localBounds = pair.Value.bounds; }
        originals.Clear();
        foreach (var m in copies.Values) if (m != null) DestroyImmediate(m);
        copies.Clear();
        foreach (var m in rigidCopies.Values) if (m != null) DestroyImmediate(m);
        rigidCopies.Clear();
        foreach (var m in glowCopies.Values) if (m != null) DestroyImmediate(m);
        glowCopies.Clear();
    }
}
#endif
