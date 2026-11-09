import bpy, math, os
ROOT=r'C:/Users/DON/Endless_Runner';OUT=ROOT+'/Assets/MalolosRush/Art/Buildings/RegularHomes_v01';SRC=ROOT+'/Tools/ArtBuilders/RegularHomes_v01'
os.makedirs(OUT+'/Models',exist_ok=True);os.makedirs(OUT+'/Textures',exist_ok=True)
colors=['e9dfc9','b3c5af','b8ccda','e4bca2','535d63','9d4840','426980','273e4b','eff0dc','807264','626867','343e40','b7a585','689249','879d75','c5c9c8']
image=bpy.data.images.new('RegularHomes_Palette',width=64,height=64);pix=[]
for y in range(64):
 for x in range(64):
  c=colors[(y//16)*4+x//16];pix.extend([int(c[i:i+2],16)/255 for i in (0,2,4)]+[1])
image.pixels=pix;image.filepath_raw=OUT+'/Textures/RegularHomes_Palette.png';image.file_format='PNG';image.save()
mat=bpy.data.materials.new('RegularHomes_Palette');mat.use_nodes=True;bs=mat.node_tree.nodes.get('Principled BSDF');bs.inputs['Roughness'].default_value=.8;tex=mat.node_tree.nodes.new('ShaderNodeTexImage');tex.image=image;tex.interpolation='Closest';mat.node_tree.links.new(tex.outputs['Color'],bs.inputs['Base Color'])
parts=[]
def finish(o,c):
 o.data.materials.append(mat)
 uv=o.data.uv_layers.new(name='Palette') if not o.data.uv_layers else o.data.uv_layers[0]
 uv.name='Palette'
 for p in uv.data:p.uv=((c%4+.5)/4,(c//4+.5)/4)
 parts.append(o);return o
def box(n,p,s,c,bevel=0):
 bpy.ops.mesh.primitive_cube_add(size=1,location=p);o=bpy.context.object;o.name=n;o.dimensions=s;bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
 if bevel:
  mod=o.modifiers.new('SoftEdges','BEVEL');mod.width=bevel;mod.segments=1;bpy.context.view_layer.objects.active=o;bpy.ops.object.modifier_apply(modifier=mod.name)
 return finish(o,c)
def roof(n,w,d,z,c):
 vs=[(-w/2,-d/2,z),(w/2,-d/2,z),(w/2,d/2,z),(-w/2,d/2,z),(-w*.29,0,z+1.35),(w*.29,0,z+1.35)]
 faces=[(0,1,5,4),(1,2,5),(2,3,4,5),(3,0,4),(3,2,1,0)]
 me=bpy.data.meshes.new(n);me.from_pydata(vs,[],faces);me.update();o=bpy.data.objects.new(n,me);bpy.context.collection.objects.link(o);return finish(o,c)
def window(x,y,z,w=1.35,h=1.2):
 box('WindowFrame',(x,y,z),(w+.14,.13,h+.14),8,.035);box('BlueGlass',(x,y-.08,z),(w,.035,h),7)
 box('WindowMullion',(x,y-.11,z),(.055,.05,h),15)
 box('Sill',(x,y-.12,z-h/2-.08),(w+.28,.26,.12),15,.02)
def fence(w):
 y=-5.7
 for x in [-w/2,w/2]:box('GatePost',(x,y,.8),(.32,.35,1.6),15,.04)
 # open driveway on right; modest wall and steel fence on left
 box('LowBoundary',(-w*.22,y,.3),(w*.50,.22,.6),15,.03)
 for i in range(17):box('FenceBar',(-w/2+.3+i*w*.029,y,1.0),(.04,.06,.85),11)
 box('FenceTop',(-w*.22,y,1.4),(w*.51,.08,.07),11)
 box('Path',(.9,-4.6,.035),(1.5,2,.07),15)
def build(idx):
 global parts;parts=[];bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
 w=[8.4,8.2,8.6,9.4][idx];d=[6.8,6.5,6.4,6.4][idx];height=[3.4,6.1,6.2,3.5][idx]
 wall=[0,2,1,3][idx]
 box('Foundation',(0,0,.16),(w+.2,d+.2,.32),15,.05)
 box('ConcreteWalls',(0,0,height/2+.2),(w,d,height),wall,.065)
 box('FootingBand',(0,-d/2-.03,.42),(w+.1,.12,.4),9)
 if idx in [0,1,3]:roof('MetalHipRoof',w+.7,d+.8,height+.28,[5,6,4,4][idx]);box('Fascia',(0,-d/2-.35,height+.25),(w+.7,.15,.22),8)
 else:
  box('FlatRoofSlab',(0,0,height+.32),(w+.5,d+.5,.25),8,.04)
  for x in [-w/2,w/2]:box('Parapet',(x,0,height+.63),(.17,d,.55),wall)
  box('ParapetFront',(0,-d/2,height+.63),(w,.17,.55),wall)
 y=-d/2-.1
 for x in [-w*.31,w*.27]:window(x,y,2.03,1.6,1.25)
 box('DoorFrame',(.5,y,1.37),(1.25,.15,2.45),8,.03);box('Door',(.5,y-.09,1.36),(1.05,.045,2.22),9)
 box('DoorInset',(.5,y-.12,1.72),(.68,.025,.85),7)
 box('DoorHandle',(.89,y-.15,1.3),(.035,.05,.25),15)
 box('EntranceStep',(.5,y-.5,.16),(1.65,.85,.25),15,.04)
 if idx in [1,2]:
  for x in [-w*.31,w*.27]:window(x,y,4.85,1.65,1.35)
  box('StoreyBand',(0,y,3.4),(w+.1,.16,.22),8)
 if idx==1:
  box('BalconySlab',(0,y-.7,3.35),(w*.8,1.65,.22),15,.04)
  for x in [-w*.39,w*.39]:box('BalconyColumn',(x,y-1.35,1.8),(.21,.21,3.4),8)
  for i in range(23):box('BalconyRail',(-w*.39+i*w*.78/22,y-1.45,3.95),(.045,.06,1.05),11)
  box('RailTop',(0,y-1.45,4.49),(w*.8,.09,.07),11)
 elif idx==2:
  box('AccentVertical',(-1.6,y-.05,4.7),(.65,.15,2.9),9)
  box('EntryCanopy',(.5,y-.65,2.9),(3,1.7,.18),4,.03)
 elif idx==3:
  # Side carport held within the house's overall footprint
  box('CarportRoof',(2,-4.1,2.95),(4.1,2.2,.15),6,.03)
  for x in [.1,3.9]:box('CarportPost',(x,-5.05,1.5),(.12,.12,2.85),11)
 else:
  box('PorchCanopy',(.6,y-.68,2.95),(3.5,1.7,.15),5,.03)
  for x in [-1,2.2]:box('PorchPost',(x,y-1.4,1.55),(.15,.15,2.8),8)
 # service windows on both side walls, simple aircon and downpipe
 for side in [-1,1]:
  for yy in [-.6,1.75]:
   box('SideWindow',(side*(w/2+.04),yy,2),(.08,1.2,1.15),7)
   box('SideHeader',(side*(w/2+.07),yy,2.64),(.16,1.35,.12),8)
 box('AirConditioner',(w/2+.22,1,1.25),(.5,.9,.65),15,.04)
 fence(w+.4)
 bpy.ops.object.select_all(action='DESELECT')
 for o in parts:o.select_set(True)
 bpy.context.view_layer.objects.active=parts[0];bpy.ops.object.join();o=bpy.context.object;key=['Regular_Bungalow','Regular_Balcony','Regular_FlatRoof','Regular_Carport'][idx];o.name=key
 bpy.context.scene.cursor.location=(0,0,0);bpy.ops.object.origin_set(type='ORIGIN_CURSOR')
 for lod,ratio in enumerate([1,.55,.25]):
  c=o.copy();c.data=o.data.copy();bpy.context.collection.objects.link(c);o.hide_set(True);bpy.ops.object.select_all(action='DESELECT');c.select_set(True);bpy.context.view_layer.objects.active=c
  if ratio<1:
   dec=c.modifiers.new('LOD','DECIMATE');dec.ratio=ratio;bpy.ops.object.modifier_apply(modifier=dec.name)
  bpy.ops.export_scene.fbx(filepath=OUT+'/Models/'+key+'_LOD'+str(lod)+'.fbx',use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',bake_anim=False)
  print(key,lod,sum(len(p.vertices)-2 for p in c.data.polygons));bpy.data.objects.remove(c,do_unlink=True)
 o.hide_set(False);bpy.ops.wm.save_as_mainfile(filepath=SRC+'/'+key+'.blend')
for idx in range(4):build(idx)
