using System.Collections.Generic;
using UnityEngine;

/// <summary>Maintains bent materials and bounds on runtime pooled visuals. Physics stays flat.</summary>
[DefaultExecutionOrder(9999)]
public sealed class WorldBendRuntimeMaterials : MonoBehaviour
{
    public Shader bendShader, glowShader;
    readonly Dictionary<Material, Material> copies = new Dictionary<Material, Material>();
    readonly Dictionary<Material, Material> rigidCopies = new Dictionary<Material, Material>();
    readonly Dictionary<(Material, bool), Material> glowCopies = new Dictionary<(Material, bool), Material>();
    readonly HashSet<Renderer> prepared = new HashSet<Renderer>();
    // 9 Dec 2026 (DON on the phone: "the Bonanza coins don't connect with the world bend, check all world bend bugs"). A Play audit of every
    // DEMO feature found 102 visible objects 30-240 m ahead drawn flat (floating above the curving road):
    //  - event roots get their pool tag while still EMPTY, so the parts built right after were never converted -> every activated object
    //    is checked again one frame later and once more a second later (also catches vehicle hazard lights / parts added after activation);
    //  - things made without a pool tag (Bonanza coins, cheering crowd, fireworks) -> call Prepare(go) when they are made;
    //  - 3D text (TextMeshPro, TextMesh) has no bent shader -> its transform is lowered by the same drop on the CPU every frame.
    public static WorldBendRuntimeMaterials Instance { get; private set; }
    /// <summary>Converts a runtime-made object's renderers to the bend now (safe to call often: already-bent ones are skipped).</summary>
    // 10 Dec 2026 (DON: traffic cars "slowly floating go down"): an explicit Prepare also rechecks next frame and after 1 s, so children
    // built after the call (event props, models parented later) are bent too
    public static void Prepare(GameObject go) { if (Instance != null && go != null) { Instance.PrepareObject(go, true); Instance.rechecks.Add((go, Time.unscaledTime, 0)); } }
    readonly List<(GameObject go, float at, int pass)> rechecks = new List<(GameObject, float, int)>();
    readonly List<(Transform t, Vector3 offset)> texts = new List<(Transform, Vector3)>();
    readonly HashSet<Transform> textSet = new HashSet<Transform>();
    static readonly int OriginId = Shader.PropertyToID("_MRBendOrigin"), SettingsId = Shader.PropertyToID("_MRBendSettings");
    void OnActivated(GameObject go)
    {
        PrepareObject(go, false);
        rechecks.Add((go, Time.unscaledTime, 0));
    }
    void LateUpdate()
    {
        for (int i = rechecks.Count - 1; i >= 0; i--)
        {
            var (go, at, pass) = rechecks[i];
            if (go == null) { rechecks.RemoveAt(i); continue; }
            float wait = pass == 0 ? 0f : 1f;
            if (Time.unscaledTime - at < wait) continue;
            if (go.activeInHierarchy) PrepareObject(go, true);
            if (pass == 0) rechecks[i] = (go, Time.unscaledTime, 1); else rechecks.RemoveAt(i);
        }
        // text follows the bend: drop = (distance from the origin beyond the flat radius)^2 x curvature x strength, straight down
        Vector4 o = Shader.GetGlobalVector(OriginId), st = Shader.GetGlobalVector(SettingsId);
        for (int i = texts.Count - 1; i >= 0; i--)
        {
            var (t, off) = texts[i];
            if (t == null) { texts.RemoveAt(i); continue; }
            Vector3 p = t.position - off;
            float d = Mathf.Max(0f, new Vector2(p.x - o.x, p.z - o.z).magnitude - st.y);
            var now = Vector3.down * (d * d * st.z * st.x);
            if ((now - off).sqrMagnitude > 1e-6f) { t.position = p + now; texts[i] = (t, now); }
        }
    }
    static bool IsText(Material m) { if (m == null || m.shader == null) return false; var n = m.shader.name; return n.StartsWith("TextMeshPro") || n == "GUI/Text Shader"; }
    void OnEnable()
    {
        Instance = this;
        PooledObject.VisualActivated += OnActivated;
        foreach(var c in FindObjectsByType<Camera>(FindObjectsInactive.Include,FindObjectsSortMode.None)) if(c.gameObject.scene==gameObject.scene && c.GetComponent<CameraFollow>()!=null) WorldBendRigid.LimitFarClip(c);
        foreach(var root in gameObject.scene.GetRootGameObjects()) PrepareObject(root);
    }
    void OnDisable()
    {
        PooledObject.VisualActivated -= OnActivated;
        if (Instance == this) Instance = null;
        foreach (var (t, off) in texts) if (t != null) t.position -= off;   // put text back where it was authored
        texts.Clear(); textSet.Clear();
    }
    void OnDestroy() { foreach(var m in copies.Values) if(m!=null) Destroy(m); foreach(var m in rigidCopies.Values) if(m!=null) Destroy(m); foreach(var m in glowCopies.Values) if(m!=null) Destroy(m); }
    void PrepareObject(GameObject go) => PrepareObject(go, false);
    void PrepareObject(GameObject go, bool recheck)
    {
        // 10 Dec: an explicit Prepare / recheck skips the scene test - runtime-made coins and fireworks land in whichever scene is active
        if(bendShader==null || go==null || (!recheck && go.scene!=gameObject.scene)) return;
        foreach(var r in go.GetComponentsInChildren<Renderer>(true))
        {
            if(r==null || !(r is MeshRenderer || r is SkinnedMeshRenderer || r is ParticleSystemRenderer)
                || r.GetComponentInParent<Canvas>()!=null) continue;
            bool first=prepared.Add(r);
            if(r is MeshRenderer && IsText(r.sharedMaterial)) { if(textSet.Add(r.transform)) texts.Add((r.transform, Vector3.zero)); continue; }
            if(!first && !recheck) continue;
            var mats=r.sharedMaterials; bool changed=false, bent=false;
            bool rigid=WorldBendRigid.IsRigid(r);
            for(int i=0;i<mats.Length;i++)
            {
                var original=mats[i]; if(original==null || original.shader==null) continue;
                if(original.shader==bendShader || original.shader==glowShader) { bent=true; continue; }
                if(glowShader!=null && !(r is ParticleSystemRenderer) && WorldBendRigid.IsGlow(original))
                {
                    mats[i]=WorldBendRigid.GlowCopy(glowCopies,original,glowShader,rigid && !(r is ParticleSystemRenderer)); changed=true; bent=true; continue;
                }
                if(original.shader.name!="Universal Render Pipeline/Lit") continue;
                var pool=rigid?rigidCopies:copies;
                if(!pool.TryGetValue(original,out var copy))
                {
                    copy=new Material(original){shader=bendShader,name=original.name+(rigid?" (runtime bend rigid)":" (runtime bend)")};
                    copy.SetFloat("_Cull",(float)UnityEngine.Rendering.CullMode.Off);
                    WorldBendRigid.Mark(copy,rigid);
                    pool.Add(original,copy);
                }
                mats[i]=copy; changed=true; bent=true;
            }
            if(changed) r.sharedMaterials=mats;
            if(bent && !(r is ParticleSystemRenderer))
            {
                r.localBounds=WorldBendRigid.BendBounds(r,r.localBounds);
            }
        }
    }
}
