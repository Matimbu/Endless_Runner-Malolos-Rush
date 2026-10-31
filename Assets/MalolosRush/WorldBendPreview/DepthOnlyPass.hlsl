#include "WorldBend.hlsl"
#ifndef UNIVERSAL_DEPTH_ONLY_PASS_INCLUDED
#define UNIVERSAL_DEPTH_ONLY_PASS_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#if defined(LOD_FADE_CROSSFADE)
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/LODCrossFade.hlsl"
#endif

struct Attributes
{
    float4 position     : POSITION;
    float2 texcoord     : TEXCOORD0;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

struct Varyings
{
    #if defined(_ALPHATEST_ON)
        float2 uv       : TEXCOORD0;
    #endif
    float4 positionCS   : SV_POSITION;
    UNITY_VERTEX_INPUT_INSTANCE_ID
    UNITY_VERTEX_OUTPUT_STEREO
};

Varyings DepthOnlyVertex(Attributes input)
{
    Varyings output = (Varyings)0;
    UNITY_SETUP_INSTANCE_ID(input);
    input.position.xyz = MRWorldBendOS(input.position.xyz);
    UNITY_TRANSFER_INSTANCE_ID(input, output);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

    #if defined(_ALPHATEST_ON)
        output.uv = TRANSFORM_TEX(input.texcoord, _BaseMap);
    #endif
    output.positionCS = TransformObjectToHClip(input.position.xyz);
    return output;
}

half DepthOnlyFragment(Varyings input) : SV_TARGET
{
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

    #if defined(_ALPHATEST_ON)
        Alpha(SampleAlbedoAlpha(input.uv, TEXTURE2D_ARGS(_BaseMap, sampler_BaseMap)).a, _BaseColor, _Cutoff);
    #endif

    #if defined(LOD_FADE_CROSSFADE)
        LODFadeCrossFade(input.positionCS);
    #endif

    return input.positionCS.z;
}
#endif

struct MRControlPoint {
    float4 position     : INTERNALTESSPOS;
    float2 texcoord     : TEXCOORD0;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

struct MRTessFactors { float edge[3] : SV_TessFactor; float inside : SV_InsideTessFactor; };
MRControlPoint MRControlVertex(Attributes input)
{
    MRControlPoint o = (MRControlPoint)0;
    o.position = input.position;
    o.texcoord = input.texcoord;
    UNITY_TRANSFER_INSTANCE_ID(input, o);
    return o;
}
MRTessFactors MRPatch(InputPatch<MRControlPoint, 3> patch)
{
    UNITY_SETUP_INSTANCE_ID(patch[0]);
    float3 a = TransformObjectToWorld(patch[0].position.xyz);
    float3 b = TransformObjectToWorld(patch[1].position.xyz);
    float3 c = TransformObjectToWorld(patch[2].position.xyz);
    float active = step(0.001, _MRBendSettings.x);
    MRTessFactors f;
    f.edge[0] = lerp(1, clamp(length(b.xz-c.xz)/max(_MRTessSettings.x, 1.0), 1, max(_MRTessSettings.y, 1.0)), active);
    f.edge[1] = lerp(1, clamp(length(c.xz-a.xz)/max(_MRTessSettings.x, 1.0), 1, max(_MRTessSettings.y, 1.0)), active);
    f.edge[2] = lerp(1, clamp(length(a.xz-b.xz)/max(_MRTessSettings.x, 1.0), 1, max(_MRTessSettings.y, 1.0)), active);
    f.inside = max(f.edge[0], max(f.edge[1], f.edge[2]));
    return f;
}
[domain("tri")]
[partitioning("fractional_even")]
[outputtopology("triangle_cw")]
[patchconstantfunc("MRPatch")]
[outputcontrolpoints(3)]
MRControlPoint MRHull(InputPatch<MRControlPoint, 3> patch, uint id : SV_OutputControlPointID)
{ return patch[id]; }
[domain("tri")]
Varyings MRDomain(MRTessFactors factors, OutputPatch<MRControlPoint, 3> patch, float3 bary : SV_DomainLocation)
{
    Attributes input = (Attributes)0;
    input.position = patch[0].position * bary.x + patch[1].position * bary.y + patch[2].position * bary.z;
    input.texcoord = patch[0].texcoord * bary.x + patch[1].texcoord * bary.y + patch[2].texcoord * bary.z;
    UNITY_TRANSFER_INSTANCE_ID(patch[0], input);
    return DepthOnlyVertex(input);
}
