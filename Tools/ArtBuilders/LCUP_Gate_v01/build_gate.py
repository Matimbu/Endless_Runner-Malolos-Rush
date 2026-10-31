import bpy, math, os, json
from mathutils import Vector
ROOT=os.path.abspath(os.path.join(os.path.dirname(__file__),'../../..'))
OUT=ROOT+'/Assets/MalolosRush/Art/Buildings/Landmarks/Barasoain_LCUP_v01'
os.makedirs(OUT+'/Models',exist_ok=True);os.makedirs(OUT+'/Textures',exist_ok=True)
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
colors=['2C72A3','F0E7D5','C1B18F','D7AD42','335343','AAA99A','315379','EEEBD8','873F35','213C50','B8C5C5','4A5862','F0D396','333A40','A0907A','426F35']
mats=[]
for i,h in enumerate(colors):
    m=bpy.data.materials.new('C_%d'%i);m.diffuse_color=tuple([int(h[j:j+2],16)/255 for j in (0,2,4)]+[1]);mats.append(m)
def mat(o,c):o.data.materials.append(mats[c]);return o
def box(n,p,s,c):
    bpy.ops.mesh.primitive_cube_add(size=1,location=p);o=bpy.context.object;o.name=n;o.dimensions=s;bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    b=o.modifiers.new('Soft edges','BEVEL');b.width=.025;b.segments=2;bpy.ops.object.modifier_apply(modifier=b.name);return mat(o,c)
def tube(n,a,b,r,c):
    a,b=Vector(a),Vector(b);v=b-a;bpy.ops.mesh.primitive_cylinder_add(vertices=10,radius=r,depth=v.length,location=(a+b)/2);o=bpy.context.object;o.name=n;o.rotation_euler=v.to_track_quat('Z','Y').to_euler();return mat(o,c)
def text(body,p,size,c):
    cu=bpy.data.curves.new(body,'FONT');cu.body=body;cu.font=bpy.data.fonts.load(ROOT+'/Assets/MalolosRush/UI/Fonts/BarlowCondensed-ExtraBold.ttf');cu.size=size;cu.align_x='CENTER';cu.align_y='CENTER';cu.resolution_u=2
    o=bpy.data.objects.new(body,cu);bpy.context.collection.objects.link(o);o.location=p;o.rotation_euler=(math.pi/2,0,0);bpy.context.view_layer.objects.active=o;o.select_set(True);bpy.ops.object.convert(target='MESH');o.select_set(False);return mat(o,c)
box('Entrance_Apron',(0,-.35,.035),(6.9,2.7,.12),5)
for x in [-2.03,2.03]:
    box('Stone_Pier',(x,0,1.35),(.38,.46,2.7),2);box('Pier_Cap',(x,0,2.76),(.52,.59,.15),1)
for x in [-2.85,2.85]:box('Boundary_Wall',(x,.02,1.04),(1.28,.29,2.08),2)
box('White_Gate_Panel',(0,-.035,1.19),(3.64,.13,1.91),1)
for x in [-1.88,0,1.88]:tube('Blue_Vertical_Frame',(x,-.14,.16),(x,-.14,2.46),.045,0)
for z in [.17,2.2]:tube('Blue_Horizontal_Frame',(-1.88,-.14,z),(1.88,-.14,z),.045,0)
for i in range(25):
    x=-1.86+3.72*i/24;top=2.46+.65*math.sqrt(max(0,1-(x/1.88)**2))
    tube('Upper_Grille',(x,-.11,2.2),(x,-.11,top),.018,0)
for i in range(24):
    a=math.pi*i/24;b=math.pi*(i+1)/24
    tube('Arched_Blue_Crown',(1.88*math.cos(a),-.14,2.46+.65*math.sin(a)),(1.88*math.cos(b),-.14,2.46+.65*math.sin(b)),.048,0)
text('L C U P',(0,-.116,1.94),.39,0)
# Simple original crest: blue and gold roundel, book and torch.
for r,y,c in [(.55,-.125,0),(.49,-.14,3),(.43,-.155,7)]:
    bpy.ops.mesh.primitive_cylinder_add(vertices=40,radius=r,depth=.025,location=(0,y,1.09),rotation=(math.pi/2,0,0));mat(bpy.context.object,c)
box('Book_Left',(-.16,-.194,1.01),(.29,.025,.25),0);box('Book_Right',(.16,-.194,1.01),(.29,.025,.25),4)
tube('Torch_Stem',(0,-.218,.95),(0,-.218,1.31),.028,3)
bpy.ops.mesh.primitive_uv_sphere_add(segments=12,ring_count=6,location=(0,-.22,1.39));bpy.context.object.scale=(.08,.02,.13);mat(bpy.context.object,3)
text('LA CONSOLACION',(0,-.115,.3),.13,6)
bpy.ops.object.select_all(action='SELECT');bpy.context.view_layer.objects.active=bpy.context.selected_objects[0];bpy.ops.object.convert(target='MESH');bpy.ops.object.join();o=bpy.context.object;o.name='LCUP_Blue_Gate';bpy.context.scene.cursor.location=(0,0,0);bpy.ops.object.origin_set(type='ORIGIN_CURSOR');bpy.ops.object.transform_apply(location=False,rotation=True,scale=True)
image=bpy.data.images.new('LCUP_Palette',width=128,height=8);pixels=[]
for y in range(8):
    for x in range(128):h=colors[x//8];pixels.extend([int(h[j:j+2],16)/255 for j in (0,2,4)]+[1])
image.pixels=pixels;image.filepath_raw=OUT+'/Textures/LCUP_Palette.png';image.file_format='PNG';image.save()
while o.data.uv_layers:o.data.uv_layers.remove(o.data.uv_layers[0])
uv=o.data.uv_layers.new(name='PaletteUV')
for p in o.data.polygons:
    index=int(o.data.materials[p.material_index].name.split('_')[-1]);u=(index+.5)/16
    for li in p.loop_indices:uv.data[li].uv=(u,.5)
    p.material_index=0
material=bpy.data.materials.new('M_LCUP_Palette');material.use_nodes=True;node=material.node_tree.nodes.new('ShaderNodeTexImage');node.image=image;material.node_tree.links.new(node.outputs['Color'],material.node_tree.nodes.get('Principled BSDF').inputs['Base Color']);o.data.materials.clear();o.data.materials.append(material)
bpy.ops.wm.save_as_mainfile(filepath=os.path.dirname(__file__)+'/LCUP_Gate_v01.blend')
bpy.ops.export_scene.fbx(filepath=OUT+'/Models/LCUP_Blue_Gate.fbx',use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',add_leaf_bones=False,bake_anim=False)
o.data.calc_loop_triangles();print('Gate triangles',len(o.data.loop_triangles))

def export_lods(obj,name):
    for level,ratio in [(0,1),(1,.64),(2,.32)]:
        bpy.ops.object.select_all(action='DESELECT');copy=obj.copy();copy.data=obj.data.copy();bpy.context.collection.objects.link(copy);copy.select_set(True);bpy.context.view_layer.objects.active=copy
        if level:
            dec=copy.modifiers.new('Distance simplification','DECIMATE');dec.ratio=ratio;bpy.ops.object.modifier_apply(modifier=dec.name)
        copy.name=name+'_LOD'+str(level)
        bpy.ops.export_scene.fbx(filepath=OUT+'/Models/'+copy.name+'.fbx',use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',add_leaf_bones=False,bake_anim=False)
        bpy.data.objects.remove(copy,do_unlink=True)
export_lods(o,'LCUP_Blue_Gate')

def combine(name):
    bpy.ops.object.select_all(action='SELECT');bpy.context.view_layer.objects.active=bpy.context.selected_objects[0];bpy.ops.object.convert(target='MESH');bpy.ops.object.join();obj=bpy.context.object;obj.name=name;bpy.context.scene.cursor.location=(0,0,0);bpy.ops.object.origin_set(type='ORIGIN_CURSOR');bpy.ops.object.transform_apply(location=False,rotation=True,scale=True)
    while obj.data.uv_layers:obj.data.uv_layers.remove(obj.data.uv_layers[0])
    uvs=obj.data.uv_layers.new(name='PaletteUV')
    for face in obj.data.polygons:
        c=int(obj.data.materials[face.material_index].name.split('_')[-1])
        for li in face.loop_indices:uvs.data[li].uv=((c+.5)/16,.5)
        face.material_index=0
    obj.data.materials.clear();obj.data.materials.append(material);return obj

bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
box('Parking_Apron',(0,-6.8,.025),(14.5,4.6,.12),5)
box('Two_Storey_Cream_Bank',(0,0,4.15),(13,9,8.3),1)
box('Red_Brown_Left_Fin',(-4.1,-4.56,4.35),(2.35,.2,8.45),8)
box('Upper_Window_Frame',(1.6,-4.59,6.35),(6.6,.17,3.05),2)
box('Upper_Dark_Window',(1.6,-4.7,6.35),(6.35,.04,2.8),9)
for x in [-1.3,-.35,.6,1.55,2.5,3.45,4.4]:box('Upper_Window_Mullion',(x,-4.74,6.35),(.075,.04,2.8),10)
box('Upper_Window_Transom',(1.6,-4.74,6.45),(6.35,.04,.065),10)
box('Cream_Right_Pier',(6.05,-4.69,4.3),(.55,.45,8.55),1)
box('Broad_Cream_Canopy',(0,-4.78,4.35),(13.4,1.05,.35),1)
box('Blue_Pilfust_Sign',(0,-5.33,4.4),(12.3,.1,.87),6)
text('PILFUST BANK',(.65,-5.4,4.4),.72,7)
text('PB',(-4.62,-5.4,4.4),.73,7)
box('Recessed_Ground_Front',(0,-4.55,2.08),(11.8,.05,3.2),8)
box('Ground_Glass',(.65,-4.61,2.06),(7.5,.045,2.8),9)
for x in [-2.9,-1.7,-.5,.7,1.9,3.1,4.3]:box('Gold_Window_Grille',(x,-4.68,2.06),(.045,.04,2.8),3)
for z in [.8,1.5,2.2,2.9,3.4]:box('Gold_Grille_Transom',(.65,-4.68,z),(7.5,.04,.045),3)
box('Bank_Entrance_Frame',(-4.25,-4.7,1.95),(1.65,.13,3),2)
box('Bank_Entrance_Glass',(-4.25,-4.79,1.95),(1.44,.025,2.77),9)
tube('Door_Handle',(-3.89,-4.84,1.65),(-3.89,-4.84,2.25),.025,3)
box('Low_Entrance_Step',(-4,-5.2,.15),(3.2,1.1,.2),5)
box('Flat_Roof_Coping',(0,0,8.43),(13.4,9.4,.24),1)
box('Recessed_Flat_Roof',(0,0,8.58),(12.8,8.8,.06),11)
for x in [-5.7,-2,1.7,5.4]:box('Parking_Bay_Line',(x,-7,.094),(.06,3.2,.015),7)
bank=combine('Pilfust_Bank');bpy.ops.wm.save_as_mainfile(filepath=os.path.dirname(__file__)+'/Pilfust_Bank_v01.blend');export_lods(bank,'Pilfust_Bank')

bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
box('Stone_Bollard_Base',(0,0,.06),(.61,.61,.12),11)
box('Square_Stone_Bollard',(0,0,.47),(.44,.44,.76),11)
box('Stone_Cap_Lip',(0,0,.87),(.51,.51,.08),5)
bpy.ops.mesh.primitive_cone_add(vertices=4,radius1=.355,radius2=0,depth=.2,location=(0,0,1.01),rotation=(0,0,math.pi/4));mat(bpy.context.object,11)
pillar=combine('LCUP_Stone_Bollard');bpy.ops.export_scene.fbx(filepath=OUT+'/Models/LCUP_Stone_Bollard.fbx',use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',add_leaf_bones=False,bake_anim=False)
