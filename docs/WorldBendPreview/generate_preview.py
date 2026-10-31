from pathlib import Path
import hashlib, json, shutil, re
root = Path(__file__).resolve().parents[2]
out = root / 'Assets/MalolosRush/WorldBendPreview'
out.mkdir(parents=True, exist_ok=True)
backup = Path(__file__).parent / 'before'
backup.mkdir(exist_ok=True)
paths = ['Assets/Scenes/GamePlay.unity', 'Assets/Scenes/MainMenu.unity', 'Assets/MalolosRush/Scripts/CameraFollow.cs', 'Assets/MalolosRush/Scripts/PlayerController.cs', 'Assets/MalolosRush/Scripts/RoadSpawner.cs']
manifest = {}
for name in paths:
    file = root / name
    dest = backup / file.name
    if not dest.exists(): shutil.copy2(file, dest)
    manifest[name] = hashlib.sha256(file.read_bytes()).hexdigest()
manifest_path = backup / 'sha256.json'
if not manifest_path.exists(): manifest_path.write_text(json.dumps(manifest, indent=2))
urp = next((root / 'Library/PackageCache').glob('com.unity.render-pipelines.universal@*'))
shader = (urp / 'Shaders/Lit.shader').read_text()
shader = shader.replace('Shader "Universal Render Pipeline/Lit"', 'Shader "MalolosRush/Preview/WorldBendLit"')
for name in ['LitForwardPass', 'ShadowCasterPass', 'LitGBufferPass', 'DepthOnlyPass', 'LitDepthNormalsPass']:
    source = (urp / f'Shaders/{name}.hlsl').read_text()
    source = '#include "WorldBend.hlsl"\n' + source
    marker = 'UNITY_SETUP_INSTANCE_ID(input);'
    assert marker in source, name
    position = 'position' if name == 'DepthOnlyPass' else 'positionOS'
    source = source.replace(marker, marker + f'\n    input.{position}.xyz = MRWorldBendOS(input.{position}.xyz);', 1)
    # Subdivide long sparse triangles BEFORE bending. Otherwise a road can be a
    # straight chord far below independently bent props on the same surface.
    attr = re.search(r'struct Attributes\s*\{(.*?)\};', source, re.S).group(1)
    fields = re.findall(r'\b(?:float|half)[234]?\s+(\w+)\s*:', attr)
    control = 'struct MRControlPoint {' + attr.replace(': POSITION', ': INTERNALTESSPOS') + '};\n'
    vertex_copy = '\n'.join(f'    o.{f} = input.{f};' for f in fields)
    domain_copy = '\n'.join(f'    input.{f} = patch[0].{f} * bary.x + patch[1].{f} * bary.y + patch[2].{f} * bary.z;' for f in fields)
    entry = {'LitForwardPass':'LitPassVertex', 'ShadowCasterPass':'ShadowPassVertex', 'LitGBufferPass':'LitGBufferPassVertex', 'DepthOnlyPass':'DepthOnlyVertex', 'LitDepthNormalsPass':'DepthNormalsVertex'}[name]
    source += '\n' + control + f'''
struct MRTessFactors {{ float edge[3] : SV_TessFactor; float inside : SV_InsideTessFactor; }};
MRControlPoint MRControlVertex(Attributes input)
{{
    MRControlPoint o = (MRControlPoint)0;
{vertex_copy}
    UNITY_TRANSFER_INSTANCE_ID(input, o);
    return o;
}}
MRTessFactors MRPatch(InputPatch<MRControlPoint, 3> patch)
{{
    UNITY_SETUP_INSTANCE_ID(patch[0]);
    float3 a = TransformObjectToWorld(patch[0].{position}.xyz);
    float3 b = TransformObjectToWorld(patch[1].{position}.xyz);
    float3 c = TransformObjectToWorld(patch[2].{position}.xyz);
    float active = step(0.001, _MRBendSettings.x);
    MRTessFactors f;
    f.edge[0] = lerp(1, clamp(length(b.xz-c.xz)/6, 1, 64), active);
    f.edge[1] = lerp(1, clamp(length(c.xz-a.xz)/6, 1, 64), active);
    f.edge[2] = lerp(1, clamp(length(a.xz-b.xz)/6, 1, 64), active);
    f.inside = max(f.edge[0], max(f.edge[1], f.edge[2]));
    return f;
}}
[domain("tri")]
[partitioning("fractional_even")]
[outputtopology("triangle_cw")]
[patchconstantfunc("MRPatch")]
[outputcontrolpoints(3)]
MRControlPoint MRHull(InputPatch<MRControlPoint, 3> patch, uint id : SV_OutputControlPointID)
{{ return patch[id]; }}
[domain("tri")]
Varyings MRDomain(MRTessFactors factors, OutputPatch<MRControlPoint, 3> patch, float3 bary : SV_DomainLocation)
{{
    Attributes input = (Attributes)0;
{domain_copy}
    UNITY_TRANSFER_INSTANCE_ID(patch[0], input);
    return {entry}(input);
}}
'''
    shader = shader.replace(f'#pragma vertex {entry}', '#pragma vertex MRControlVertex\n            #pragma hull MRHull\n            #pragma domain MRDomain\n            #pragma target 4.6')
    (out / f'{name}.hlsl').write_text(source)
    shader = shader.replace(f'Packages/com.unity.render-pipelines.universal/Shaders/{name}.hlsl', f'{name}.hlsl')
(out / 'WorldBendLit.shader').write_text(shader)
print('Created isolated URP preview shader; originals backed up, no original files edited.')
