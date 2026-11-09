"""Jobili flyover corner: original restaurant based on DON's supplied photos.
Source stays inside this workspace. Run with Blender 5.1 --background --python.
Front is Blender -Y, exporting to Unity +Z. One opaque palette material per LOD.
"""
import bpy, math, os, json
from mathutils import Vector

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '../../..'))
OUT = os.path.join(ROOT, 'Assets/MalolosRush/Art/Buildings/Rebranded/Mabini_FoodRow_v01')
os.makedirs(OUT + '/Models', exist_ok=True)
os.makedirs(OUT + '/Textures', exist_ok=True)
bpy.ops.object.select_all(action='SELECT'); bpy.ops.object.delete(use_global=False)
COLORS = ['9A8270','75695E','E7DFCD','E63237','A8202A','263C44','4F7480','7FA1AA','282C30','FFF0D5','F4BB3E','638837','365D32','ABA79A','414549','E3AE76']
mats=[]
for i,h in enumerate(COLORS):
    m=bpy.data.materials.new('Swatch_%02d'%i)
    rgb=[int(h[j:j+2],16)/255 for j in (0,2,4)]
    m.diffuse_color=(*rgb,1); mats.append(m)
pal=bpy.data.images.new('FoodRowPalette',width=128,height=8)
pixels=[]
for y in range(8):
    for x in range(128):
        h=COLORS[x//8];pixels.extend([int(h[j:j+2],16)/255 for j in (0,2,4)]+[1])
pal.pixels=pixels;pal.filepath_raw=OUT+'/Textures/FoodRowPalette.png';pal.file_format='PNG';pal.save()
pm=bpy.data.materials.new('M_Jobili_Palette');pm.use_nodes=True
bs=pm.node_tree.nodes.get('Principled BSDF');bs.inputs['Roughness'].default_value=.86
tx=pm.node_tree.nodes.new('ShaderNodeTexImage');tx.image=pal;tx.interpolation='Closest'
pm.node_tree.links.new(tx.outputs['Color'],bs.inputs['Base Color'])
font=bpy.data.fonts.load(ROOT+'/Assets/MalolosRush/UI/Fonts/BarlowCondensed-ExtraBold.ttf')
counts={};lod=0

def finish(o,name,c,bevel=0):
    o.name=name;o.data.materials.append(mats[c])
    if bevel and lod<2:
        mod=o.modifiers.new('Soft architectural edge','BEVEL');mod.width=bevel;mod.segments=2 if lod==0 else 1
        bpy.context.view_layer.objects.active=o;bpy.ops.object.modifier_apply(modifier=mod.name)
    return o
def box(name,p,s,c,bevel=.025):
    bpy.ops.mesh.primitive_cube_add(size=1,location=p);o=bpy.context.object;o.dimensions=s
    bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    return finish(o,name,c,bevel)
def ball(name,p,s,c):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=12 if lod==0 else 8,ring_count=6 if lod==0 else 4,location=p)
    o=bpy.context.object;o.scale=s;bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    for f in o.data.polygons:f.use_smooth=True
    return finish(o,name,c)
def cyl(name,p,r,d,c):
    bpy.ops.mesh.primitive_cylinder_add(vertices=12 if lod==0 else 8,radius=r,depth=d,location=p)
    return finish(bpy.context.object,name,c,.015)
def text(body,p,size,c=9,angle=0):
    cu=bpy.data.curves.new(body,'FONT');cu.body=body;cu.font=font;cu.size=size;cu.align_x='CENTER';cu.align_y='CENTER'
    cu.extrude=0;cu.resolution_u=2 if lod==0 else 1
    o=bpy.data.objects.new('Lettering_'+body,cu);bpy.context.collection.objects.link(o);o.location=p;o.rotation_euler=(math.pi/2,0,angle)
    bpy.context.view_layer.objects.active=o;o.select_set(True);bpy.ops.object.convert(target='MESH');o.select_set(False)
    return finish(o,o.name,c)
def line(name,points,r,c):
    # Coherent thin tube for smiles, handles, and wheel forks.
    curve=bpy.data.curves.new(name,'CURVE');curve.dimensions='3D';curve.bevel_depth=r;curve.bevel_resolution=1 if lod==0 else 0
    sp=curve.splines.new('POLY');sp.points.add(len(points)-1)
    for a,p in zip(sp.points,points):a.co=(*p,1)
    o=bpy.data.objects.new(name,curve);bpy.context.collection.objects.link(o);bpy.context.view_layer.objects.active=o;o.select_set(True)
    bpy.ops.object.convert(target='MESH');o.select_set(False);return finish(o,name,c)
def roof(name,x,w,y,d,z,c):
    vs=[(x-w/2,y-d/2,z),(x+w/2,y-d/2,z),(x+w/2,y+d/2,z),(x-w/2,y+d/2,z),(x-w/2,y,z+.9),(x+w/2,y,z+.9)]
    me=bpy.data.meshes.new(name);me.from_pydata(vs,[],[(0,1,5,4),(1,2,5),(2,3,4,5),(3,0,4),(0,3,2,1)]);me.update();o=bpy.data.objects.new(name,me);bpy.context.collection.objects.link(o);return finish(o,name,c)
def build(level):
    global lod;lod=level
    bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
    box('LotSlab',(0,4,.08),(30.2,16,.16),13,0)
    # A taller concrete commercial block behind the two small eateries.
    box('RearCommercialBlock',(-6.8,7.1,4.8),(15.6,9.2,9.6),2,.06)
    for z in [3.3,6.4,9.65]:box('RearFloorBand',(-6.8,2.43,z),(15.9,.25,.22),13)
    for z in [5.05,8.08]:
        for x in [-12,-8.5,-5,-1.5]:
            box('OfficeWindowFrame',(x,2.4,z),(2.6,.16,1.7),13)
            box('OfficeGlass',(x,2.29,z),(2.35,.05,1.48),5)
            box('Mullion',(x,2.24,z),(.07,.06,1.5),9,0)
    box('RoofCoping',(-6.8,7.1,9.75),(16,9.6,.24),13)
    # Simple steel rooftop shelter, visible above the sign.
    box('RoofShelter',(-7.1,7.4,11.35),(10,5.8,.16),14)
    for x in [-11.7,-2.5]:
        for y in [4.8,10]:box('ShelterPost',(x,y,10.55),(.1,.1,1.65),14,0)
    for i,(x,w,name,col) in enumerate([(-11.2,7.2,'KANTO PARES',9),(-3.7,7.5,"NANAY'S GOTO",15),(3.8,7.4,'SUKI STORE',10),(11.1,7.1,'TINAPAY CORNER',2)]):
        height=[3.6,3.4,4.2,4.0][i]
        box('ShopShell',(x,2.8,height/2),(w,10.2,height),[0,2,2,0][i])
        # Large open serving/shopfront, columns in front of the dark interior.
        box('RecessedShopFront',(x,-2.34,1.6),(w-.5,.08,2.75),8,0)
        for xx in [x-w/2+.15,x+w/2-.15]:box('ShopPillar',(xx,-2.48,height/2),(.26,.3,height),13)
        if i<2:
            roof('LowMetalRoof',x,w+.2,2.5,10.9,height,[4,14][i])
            box('ServingCounter',(x+.85,-2.65,.9),(w*.46,.75,.8),13,.04)
            box('CounterSteelTop',(x+.85,-2.7,1.32),(w*.49,.85,.1),7)
            if lod<2:
                for xx in [x+.05,x+.8,x+1.55]:cyl('FoodPot',(xx,-2.75,1.52),.26,.32,13)
        else:
            roof('WarehouseRoof',x,w+.2,2.8,10.7,height,[14,4][i-2])
            if i==2:
                box('RollerShutter',(x+1.25,-2.43,1.55),(3.1,.08,2.7),13,0)
                if lod<2:
                    for z in [ .35+j*.2 for j in range(13)]:box('ShutterSlat',(x+1.25,-2.5,z),(3.1,.035,.035),14,0)
            else:
                box('BakeryGlass',(x+.5,-2.47,1.55),(4,.05,2.45),5)
                for xx in [x-1.5,x+.5,x+2.5]:box('GlassFrame',(xx,-2.53,1.55),(.07,.07,2.45),9,0)
        box('ShopSign',(x,-2.69,height-.25),(w-.25,.16,.85),col)
        text(name,(x,-2.79,height-.24),.53 if i<2 else .47,8 if col in [9,10,2] else 9)
        if lod<2 and i==0:text('LUTONG BAHAY',(x,-2.8,height-.56),.19,8)
        # Shallow metal awnings with visible ribs and thin posts.
        canopy=box('MetalAwning',(x,-3.35,2.75),(w+.1,1.7,.11),[14,12,13,14][i]);canopy.rotation_euler.x=math.radians(9)
        for xx in [x-w/2+.2,x+w/2-.2]:box('AwningPost',(xx,-4.02,1.34),(.07,.07,2.68),14,0)
        if lod<2:
            for j in range(int(w/.35)):box('AwningRib',(x-w/2+j*.35,-3.35,2.83),(.028,1.65,.035),13,0)
        if i<2:
            for tx in [x-1.4,x+1.45]:
                box('DiningTable',(tx,-3.35,.8),(1.4,.7,.08),4)
                for xx in [tx-.52,tx+.52]:box('TableLeg',(xx,-3.35,.4),(.06,.06,.8),14,0)
                for yy in [-3.9,-2.85]:box('Bench',(tx,yy,.43),(1.35,.23,.09),0)
    # Large restrained blue-and-white clinic billboard over the rear block.
    for x in [-11,-2.6]:box('BillboardFramePost',(x,2.2,8.6),(.12,.15,5.1),14)
    box('ClinicBillboard',(-6.8,2.12,8.15),(9.6,.19,3.4),9)
    box('ClinicBlueHeader',(-6.8,1.99,9.13),(9.4,.05,.95),5)
    text('BAYAN CLINIC',(-6.8,1.94,9.15),.88,9)
    text('DIAGNOSTIC CENTER',(-6.8,1.98,8.2),.51,5)
    if lod<2:text('CT SCAN  /  MRI',(-6.8,1.97,7.44),.59,5)
    for x in [-14.5,14.5]:
        cyl('PlantPot',(x,-3.4,.35),.35,.7,0)
        ball('Shrub',(x,-3.4,.95),(.52,.45,.55),11)
    bpy.ops.object.select_all(action='SELECT');bpy.context.view_layer.objects.active=bpy.context.selected_objects[0];bpy.ops.object.convert(target='MESH');bpy.ops.object.join();o=bpy.context.object
    o.name='Mabini_FoodRow_LOD%d'%lod;bpy.context.scene.cursor.location=(0,0,0);bpy.ops.object.origin_set(type='ORIGIN_CURSOR');bpy.ops.object.transform_apply(location=False,rotation=True,scale=True)
    while o.data.uv_layers:o.data.uv_layers.remove(o.data.uv_layers[0])
    uv=o.data.uv_layers.new(name='PaletteUV')
    for p in o.data.polygons:
        c=int(o.data.materials[p.material_index].name.split('_')[-1])
        for li in p.loop_indices:uv.data[li].uv=((c+.5)/16,.5)
        p.material_index=0
    o.data.materials.clear();o.data.materials.append(pm);o.data.calc_loop_triangles();counts[o.name]=len(o.data.loop_triangles)
    bpy.ops.export_scene.fbx(filepath=OUT+'/Models/'+o.name+'.fbx',use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',bake_anim=False)
    if lod==0:bpy.ops.wm.save_as_mainfile(filepath=os.path.dirname(__file__)+'/Mabini_FoodRow_v01.blend')
for level in range(3):build(level)
print('FOODROW_COMPLETE',counts)
