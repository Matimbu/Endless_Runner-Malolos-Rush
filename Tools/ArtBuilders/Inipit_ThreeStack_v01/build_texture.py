import bpy,bmesh,math,os,json
from mathutils import Vector
ROOT=r'C:/Users/DON/Endless_Runner'
OUT=ROOT+'/Assets/MalolosRush/Art/Food/Inipit_ThreeStack_v01'
SRC=ROOT+'/Tools/ArtBuilders/Inipit_ThreeStack_v01'
os.makedirs(OUT+'/Models',exist_ok=True);os.makedirs(OUT+'/Textures',exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=SRC+'/SourceInspection.blend')
o=next(o for o in bpy.context.scene.objects if o.type=='MESH')
bpy.context.view_layer.objects.active=o;o.select_set(True)
bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
bm=bmesh.new();bm.from_mesh(o.data);bmesh.ops.delete(bm,geom=[v for v in bm.verts if v.co.x<0],context='VERTS');bm.to_mesh(o.data);bm.free()
o.name='Inipit_ThreeCake_Stack';o.data.name='Inipit_ThreeCake_Stack_Mesh'
# components retained from the supplied geometry
adj=[[] for v in o.data.vertices]
for e in o.data.edges:
 a,b=e.vertices;adj[a].append(b);adj[b].append(a)
seen=set();components=[];lookup={}
for i in range(len(adj)):
 if i in seen:continue
 todo=[i];seen.add(i);ids=[]
 while todo:
  j=todo.pop();ids.append(j)
  for k in adj[j]:
   if k not in seen:seen.add(k);todo.append(k)
 co=[o.data.vertices[j].co for j in ids];lo=Vector([min(v[k] for v in co) for k in range(3)]);hi=Vector([max(v[k] for v in co) for k in range(3)])
 c={'ids':ids,'lo':lo,'hi':hi,'center':(lo+hi)*.5};idx=len(components);components.append(c)
 for j in ids:lookup[j]=idx
# Texture materials used only for baking; final model shares one atlas material.
def mat(name,col,kind):
 m=bpy.data.materials.new(name);m.use_nodes=True;n=m.node_tree.nodes;n.clear();l=m.node_tree.links
 out=n.new('ShaderNodeOutputMaterial');em=n.new('ShaderNodeEmission');l.new(em.outputs[0],out.inputs[0]);tc=n.new('ShaderNodeTexCoord')
 noise=n.new('ShaderNodeTexNoise');noise.inputs['Scale'].default_value=140 if kind=='sponge' else 65;noise.inputs['Detail'].default_value=2;l.new(tc.outputs['Generated'],noise.inputs['Vector'])
 ramp=n.new('ShaderNodeValToRGB');r=ramp.color_ramp
 if kind=='sponge':
  r.elements[0].position=.23;r.elements[0].color=(*[v*.78 for v in col],1);r.elements[1].position=.61;r.elements[1].color=(*col,1)
  e=r.elements.new(.67);e.color=(.46,.19,.025,1)
 elif kind=='cream':
  r.elements[0].color=(.87,.64,.26,1);r.elements[1].color=(*col,1)
 else:
  r.elements[0].color=(*[v*.65 for v in col],1);r.elements[1].color=(*col,1)
 l.new(noise.outputs['Fac'],ramp.inputs[0]);color=ramp.outputs[0]
 if kind=='leaf':
  wave=n.new('ShaderNodeTexWave');wave.wave_type='BANDS';wave.bands_direction='X';wave.inputs['Scale'].default_value=12;wave.inputs['Distortion'].default_value=1.3;l.new(tc.outputs['Generated'],wave.inputs['Vector'])
  veins=n.new('ShaderNodeValToRGB');veins.color_ramp.elements[0].position=.90;veins.color_ramp.elements[0].color=(.025,.12,.002,1);veins.color_ramp.elements[1].position=.98;veins.color_ramp.elements[1].color=(.13,.31,.008,1);l.new(wave.outputs[0],veins.inputs[0])
  mix=n.new('ShaderNodeMixRGB');mix.blend_type='MIX';mix.inputs[0].default_value=.40;l.new(color,mix.inputs[1]);l.new(veins.outputs[0],mix.inputs[2]);color=mix.outputs[0]
 l.new(color,em.inputs[0]);return m
mats=[mat('Pale_Golden_Sponge',(.95,.59,.10),'sponge'),mat('Toasted_Golden_Sponge',(.76,.28,.018),'sponge'),mat('Vanilla_Cream', (1,.80,.42),'cream'),mat('Banana_Leaf',(.055,.25,.004),'leaf'),mat('Warm_Orange_Tray',(.67,.19,.012),'tray')]
o.data.materials.clear()
for m in mats:o.data.materials.append(m)
cakes=[]
for idx,c in enumerate(components):
 lo,hi,mid=c['lo'],c['hi'],c['center']
 if hi.z<-.066: c['mat']=4
 elif len(c['ids'])>25:c['mat']=3 if hi.z>-.05 else 4
 else:
  c['mat']=0;cakes.append(idx)
# Three staggered cake stacks: preserve every supplied slab and assign alternating sponge/cream.
groups=[[],[],[]]
for idx in cakes:
 c=components[idx];x,y,z=c['center'];g=min(range(3),key=lambda j:(x-[(.25,.005),(.287,.065),(.365,.01)][j][0])**2+(y-[(.25,.005),(.287,.065),(.365,.01)][j][1])**2);groups[g].append(idx)
for group in groups:
 group.sort(key=lambda idx:components[idx]['center'].z)
 for rank,idx in enumerate(group):
  # thick cake slabs alternate with pale filling, top remains light sponge
  components[idx]['mat']=([0,2,1,2,0,2,0][rank] if rank<7 else 0)
print('ASSIGN',[(len(g),[round(components[i]['center'].z,4) for i in g]) for g in groups])
for p in o.data.polygons:p.material_index=components[lookup[p.vertices[0]]]['mat'];p.use_smooth=False
# Normalize to a 0.34 m serving tray; bottom-centered pivot.
lo=Vector([min(v.co[k] for v in o.data.vertices) for k in range(3)]);hi=Vector([max(v.co[k] for v in o.data.vertices) for k in range(3)]);center=(lo+hi)*.5;center.z=lo.z
factor=.34/max(hi.x-lo.x,hi.y-lo.y)
for v in o.data.vertices:v.co=(v.co-center)*factor
bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.uv.smart_project(angle_limit=math.radians(66),island_margin=.015);bpy.ops.object.mode_set(mode='OBJECT')
image=bpy.data.images.new('Inipit_ThreeStack_BaseColor',width=1024,height=1024,alpha=False)
for m in mats:
 node=m.node_tree.nodes.new('ShaderNodeTexImage');node.image=image;m.node_tree.nodes.active=node
s=bpy.context.scene;s.render.engine='CYCLES';s.cycles.samples=1;s.render.bake.margin=8
bpy.ops.object.bake(type='EMIT');image.filepath_raw=OUT+'/Textures/Inipit_ThreeStack_BaseColor.png';image.file_format='PNG';image.save()
final=bpy.data.materials.new('Inipit_ThreeStack_Atlas');final.use_nodes=True;bs=final.node_tree.nodes.get('Principled BSDF');bs.inputs['Roughness'].default_value=.82;tex=final.node_tree.nodes.new('ShaderNodeTexImage');tex.image=image;final.node_tree.links.new(tex.outputs['Color'],bs.inputs['Base Color'])
o.data.materials.clear();o.data.materials.append(final)
for p in o.data.polygons:p.material_index=0
bpy.ops.object.select_all(action='DESELECT');o.select_set(True);bpy.context.view_layer.objects.active=o
bpy.ops.export_scene.fbx(filepath=OUT+'/Models/Inipit_ThreeStack_v01.fbx',use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',apply_unit_scale=True,bake_anim=False,path_mode='COPY',embed_textures=True)
bpy.ops.wm.save_as_mainfile(filepath=SRC+'/Inipit_ThreeStack_v01.blend')
# neutral studio preview
s.world.color=(.18,.21,.29)
bpy.ops.object.camera_add(location=(.44,-.65,.43));cam=bpy.context.object;cam.rotation_euler=(Vector((0,0,.065))-cam.location).to_track_quat('-Z','Y').to_euler();cam.data.type='ORTHO';cam.data.ortho_scale=.49;s.camera=cam
for loc,power,size in [((-.35,-.4,.8),35,.6),((.4,.3,.5),18,.5)]:
 bpy.ops.object.light_add(type='AREA',location=loc);bpy.context.object.data.energy=power;bpy.context.object.data.size=size
s.cycles.samples=48;s.view_settings.view_transform='AgX';s.view_settings.exposure=-.65;s.render.resolution_x=1000;s.render.resolution_y=900;s.render.resolution_percentage=100;s.render.image_settings.file_format='PNG';s.render.filepath=SRC+'/Inipit_ThreeStack_Preview.png';bpy.ops.render.render(write_still=True)
print('FINAL',len(o.data.vertices),sum(len(p.vertices)-2 for p in o.data.polygons),list(o.dimensions))
