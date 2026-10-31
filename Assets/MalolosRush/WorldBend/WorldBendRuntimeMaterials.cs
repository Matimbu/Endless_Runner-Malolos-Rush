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
    void OnEnable()
    {
        PooledObject.VisualActivated += PrepareObject;
        foreach(var c in FindObjectsByType<Camera>(FindObjectsInactive.Include,FindObjectsSortMode.None)) if(c.gameObject.scene==gameObject.scene && c.GetComponent<CameraFollow>()!=null) WorldBendRigid.LimitFarClip(c);
        foreach(var root in gameObject.scene.GetRootGameObjects()) PrepareObject(root);
    }
    void OnDisable() { PooledObject.VisualActivated -= PrepareObject; }
    void OnDestroy() { foreach(var m in copies.Values) if(m!=null) Destroy(m); foreach(var m in rigidCopies.Values) if(m!=null) Destroy(m); foreach(var m in glowCopies.Values) if(m!=null) Destroy(m); }
    void PrepareObject(GameObject go)
    {
        if(bendShader==null || go.scene!=gameObject.scene) return;
        foreach(var r in go.GetComponentsInChildren<Renderer>(true))
        {
            if(r==null || !(r is MeshRenderer || r is SkinnedMeshRenderer || r is ParticleSystemRenderer)
                || r.GetComponentInParent<Canvas>()!=null || !prepared.Add(r)) continue;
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
                var b=r.localBounds; var scale=r.transform.lossyScale;
                float minScale=Mathf.Max(.001f,Mathf.Min(Mathf.Abs(scale.x),Mathf.Abs(scale.y),Mathf.Abs(scale.z)));
                b.Expand(WorldBendRigid.BoundsPad/minScale); r.localBounds=b;
            }
        }
    }
}
