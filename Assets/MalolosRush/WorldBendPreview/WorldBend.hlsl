#ifndef MR_WORLD_BEND_INCLUDED
#define MR_WORLD_BEND_INCLUDED
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
float4 _MRBendOrigin;
float4 _MRBendSettings; // strength, flat radius, curvature, reserved
float4 _MRTessSettings; // x: target edge length in metres, y: max tessellation factor (Editor preview quality)
float3 MRWorldBendOS(float3 positionOS)
{
    float3 ws = TransformObjectToWorld(positionOS);
    // Circular in world XZ: yawing through a corner cannot change the bend.
#if defined(_MR_RIGID)
    // Vehicles/hazards: the whole object drops by the bend at its pivot, so bumpers, lights and wheels keep the authored layout.
    float2 bendXZ = UNITY_MATRIX_M._m03_m13_m23.xz;
#else
    float2 bendXZ = ws.xz;
#endif
    float distanceAhead = max(0.0, length(bendXZ - _MRBendOrigin.xz) - _MRBendSettings.y);
    ws.y -= distanceAhead * distanceAhead * _MRBendSettings.z * _MRBendSettings.x;
    return TransformWorldToObject(ws);
}
#endif
