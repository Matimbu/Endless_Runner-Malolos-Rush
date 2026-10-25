using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>Adjust a runtime copy, never the authored mobile render-pipeline asset.</summary>
public sealed class LearningShadowRuntime : MonoBehaviour
{
    UnityEngine.Rendering.RenderPipelineAsset previous;
    UniversalRenderPipelineAsset runtime;
    float originalDistance;
    void Awake()
    {
        previous=QualitySettings.renderPipeline;
        var source=(previous!=null?previous:UnityEngine.Rendering.GraphicsSettings.defaultRenderPipeline) as UniversalRenderPipelineAsset;
        if(source!=null)
        {
            runtime=Instantiate(source);runtime.name="Malolos_Shadow_Runtime";originalDistance=runtime.shadowDistance;
            QualitySettings.renderPipeline=runtime;
        }
        LearningSettings.Changed+=Apply;Apply();
    }
    void Apply() { if(runtime!=null)runtime.shadowDistance=LearningSettings.Shadows?originalDistance:0; }
    void OnDestroy()
    {
        LearningSettings.Changed-=Apply;
        if(runtime!=null) { if(QualitySettings.renderPipeline==runtime)QualitySettings.renderPipeline=previous;Destroy(runtime); }
    }
}
