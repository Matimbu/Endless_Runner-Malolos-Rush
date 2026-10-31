#include "WorldBend.hlsl"
#ifndef UNIVERSAL_SHADOW_CASTER_PASS_INCLUDED
#define UNIVERSAL_SHADOW_CASTER_PASS_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
#if defined(LOD_FADE_CROSSFADE)
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/LODCrossFade.hlsl"
#endif

// Shadow Casting Light geometric parameters. These variables are used when applying the shadow Normal Bias and are set by UnityEngine.Rendering.Universal.ShadowUtils.SetupShadowCasterConstantBuffer in com.unity.render-pipelines.universal/Runtime/ShadowUtils.cs
// For Directional lights, _LightDirection is used when applying shadow Normal Bias.
// For Spot lights and Point lights, _LightPosition is used to compute the actual light direction because it is different at each shadow caster geometry vertex.
float3 _LightDirection;
float3 _LightPosition;

struct Attributes
{
    float4 positionOS   : POSITION;
    float3 normalOS     : NORMAL;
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
};

float4 GetShadowPositionHClip(Attributes input)
{
    float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
    float3 normalWS = TransformObjectToWorldNormal(input.normalOS);

#if _CASTING_PUNCTUAL_LIGHT_SHADOW
    float3 lightDirectionWS = normalize(_LightPosition - positionWS);
#else
    float3 lightDirectionWS = _LightDirection;
#endif

    float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, lightDirectionWS));
    positionCS = ApplyShadowClamping(positionCS);
    return positionCS;
}

Varyings ShadowPassVertex(Attributes input)
{
    Varyings output;
    UNITY_SETUP_INSTANCE_ID(input);
    input.positionOS.xyz = MRWorldBendOS(input.positionOS.xyz);
    UNITY_TRANSFER_INSTANCE_ID(input, output);

    #if defined(_ALPHATEST_ON)
    output.uv = TRANSFORM_TEX(input.texcoord, _BaseMap);
    #endif

    output.positionCS = GetShadowPositionHClip(input);
    return output;
}

half4 ShadowPassFragment(Varyings input) : SV_TARGET
{
    UNITY_SETUP_INSTANCE_ID(input);

    #if defined(_ALPHATEST_ON)
        Alpha(SampleAlbedoAlpha(input.uv, TEXTURE2D_ARGS(_BaseMap, sampler_BaseMap)).a, _BaseColor, _Cutoff);
    #endif

    #if defined(LOD_FADE_CROSSFADE)
        LODFadeCrossFade(input.positionCS);
    #endif

    return 0;
}

#endif

struct MRControlPoint {
    float4 positionOS   : INTERNALTESSPOS;
    float3 normalOS     : NORMAL;
    float2 texcoord     : TEXCOORD0;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

struct MRTessFactors { float edge[3] : SV_TessFactor; float inside : SV_InsideTessFactor; };
MRControlPoint MRControlVertex(Attributes input)
{
    MRControlPoint o = (MRControlPoint)0;
    o.positionOS = input.positionOS;
    o.normalOS = input.normalOS;
    o.texcoord = input.texcoord;
    UNITY_TRANSFER_INSTANCE_ID(input, o);
    return o;
}
MRTessFactors MRPatch(InputPatch<MRControlPoint, 3> patch)
{
    UNITY_SETUP_INSTANCE_ID(patch[0]);
    float3 a = TransformObjectToWorld(patch[0].positionOS.xyz);
    float3 b = TransformObjectToWorld(patch[1].positionOS.xyz);
    float3 c = TransformObjectToWorld(patch[2].positionOS.xyz);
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
    input.positionOS = patch[0].positionOS * bary.x + patch[1].positionOS * bary.y + patch[2].positionOS * bary.z;
    input.normalOS = patch[0].normalOS * bary.x + patch[1].normalOS * bary.y + patch[2].normalOS * bary.z;
    input.texcoord = patch[0].texcoord * bary.x + patch[1].texcoord * bary.y + patch[2].texcoord * bary.z;
    UNITY_TRANSFER_INSTANCE_ID(patch[0], input);
    return ShadowPassVertex(input);
}
