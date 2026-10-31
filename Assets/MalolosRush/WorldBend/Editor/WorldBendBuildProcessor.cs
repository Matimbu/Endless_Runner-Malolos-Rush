using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MalolosRush.EditorTools
{
    /// <summary>Converts only the build's copy of the current gameplay scene. Source scene and colliders stay intact.</summary>
    public sealed class WorldBendBuildProcessor : IProcessSceneWithReport
    {
        // Unity's static-batching scene processing runs at order 0. Convert each original
        // visual first, so combined world-space meshes are never subdivided using a
        // child object's scale (which would apply that scale a second time).
        public int callbackOrder => -10000;
        public void OnProcessScene(Scene scene, BuildReport report)
        {
            if(report==null || scene.name!="GamePlay") return;
            Prepare(scene);
        }
        public static string Prepare(Scene scene)
        {
            var shader=AssetDatabase.LoadAssetAtPath<Shader>("Assets/MalolosRush/WorldBend/BentLit.shader");
            if(shader==null) throw new BuildFailedException("The mobile World Bend shader is missing.");
            var roots=scene.GetRootGameObjects();
            WorldBendController controller=null;
            foreach(var root in roots) { controller=root.GetComponentInChildren<WorldBendController>(true); if(controller!=null) break; }
            if(controller==null)
            {
                var go=new GameObject("World Bend (Runtime)"); SceneManager.MoveGameObjectToScene(go,scene);
                controller=go.AddComponent<WorldBendController>();
            }
            var adapter=controller.GetComponent<WorldBendRuntimeMaterials>();
            if(adapter==null) adapter=controller.gameObject.AddComponent<WorldBendRuntimeMaterials>();
            adapter.bendShader=shader;
            var materials=new Dictionary<Material,Material>();
            var rigidMaterials=new Dictionary<Material,Material>();
            var glowMaterials=new Dictionary<(Material,bool),Material>();
            var glowShader=AssetDatabase.LoadAssetAtPath<Shader>("Assets/MalolosRush/WorldBend/BentUnlit.shader");
            adapter.glowShader=glowShader;
            var meshes=new Dictionary<string,Mesh>();
            int renderers=0, subdivided=0;
            foreach(var root in roots) foreach(var r in root.GetComponentsInChildren<Renderer>(true))
            {
                if(!(r is MeshRenderer || r is SkinnedMeshRenderer || r is ParticleSystemRenderer) || r.GetComponentInParent<Canvas>()!=null) continue;
                var mats=r.sharedMaterials; bool converted=false;
                bool rigid=WorldBendRigid.IsRigid(r);   // vehicles/hazards bend as one piece (pivot drop)
                var pool=rigid?rigidMaterials:materials;
                for(int i=0;i<mats.Length;i++)
                {
                    var original=mats[i];
                    if(original==null || original.shader==null) continue;
                    if(!(r is ParticleSystemRenderer) && WorldBendRigid.IsGlow(original))
                    {   // lamps/halos/steam: bent Unlit twin so glows stay attached to their (bent) mesh
                        if(glowShader==null) continue;
                        mats[i]=WorldBendRigid.GlowCopy(glowMaterials,original,glowShader,rigid && !(r is ParticleSystemRenderer)); converted=true; continue;
                    }
                    if(original.shader.name!=WorldBendRigid.LitName) continue;
                    if(!pool.TryGetValue(original,out var copy))
                    {
                        copy=new Material(original){shader=shader,name=original.name+(rigid?" (build bend rigid)":" (build bend)")};
                        copy.SetFloat("_Cull",(float)UnityEngine.Rendering.CullMode.Off);
                        WorldBendRigid.Mark(copy,rigid);
                        pool.Add(original,copy);
                    }
                    mats[i]=copy; converted=true;
                }
                if(!converted) continue;
                r.sharedMaterials=mats; renderers++;
                var filter=r.GetComponent<MeshFilter>();
                if(filter==null || filter.sharedMesh==null) continue;
                var mesh=filter.sharedMesh; var scale=r.transform.lossyScale;
                string key=mesh.GetInstanceID()+":"+scale.ToString("R");
                if(!meshes.TryGetValue(key,out var divided))
                {
                    divided=mesh;
                    if(BentMeshTools.HasLongEdge(mesh,scale,12))
                    {
                        divided=BentMeshTools.Subdivide(mesh,scale,12,400000);
                        if(divided==null) throw new BuildFailedException("World Bend subdivision limit exceeded for "+r.name
                            +" mesh="+mesh.name+" vertices="+mesh.vertexCount+" scale="+scale+" staticBatch="+r.isPartOfStaticBatch);
                    }
                    meshes.Add(key,divided);
                }
                if(divided!=mesh) { filter.sharedMesh=divided; subdivided++; }
            }
            string summary="World Bend build: "+renderers+" renderers, "+(materials.Count+rigidMaterials.Count)+" materials, "+subdivided+" subdivided visuals.";
            Debug.Log(summary); return summary;
        }
    }
}
