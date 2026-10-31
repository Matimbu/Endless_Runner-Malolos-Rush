"""MCronald's, Cathedral corner. Source references supplied by DON, 29 Oct 2026.
Blender -Y front -> Unity +Z; installed yaw 0, so frontage faces north.
Geometry positions are reflected in X to put the glazed return on the east street.
"""
import bpy, math, os, json
from mathutils import Vector
ROOT=os.path.abspath(os.path.join(os.path.dirname(__file__),'../../..'))
OUT=ROOT+'/Assets/MalolosRush/Art/Buildings/Rebranded/MCronalds_Cathedral_v01'
os.makedirs(OUT+'/Models',exist_ok=True);os.makedirs(OUT+'/Textures',exist_ok=True)
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
COLORS=['E9E4D9','CBC6B9','F7F0DB','363D3E','1E3039','56717C','8FA5A7','BA3430','F2BF3E','E0B96A','858984','424A4E','49703E','78994A','BD9F83','E9C79C']
mats=[]
for i,h in enumerate(COLORS):
    m=bpy.data.materials.new('Swatch_%02d'%i);m.diffuse_color=tuple([int(h[j:j+2],16)/255 for j in (0,2,4)]+[1]);mats.append(m)
im=bpy.data.images.new('MCronaldsPalette',width=128,height=8)
pixels=[]
for y in range(8):
    for x in range(128):
        h=COLORS[x//8];pixels.extend([int(h[j:j+2],16)/255 for j in (0,2,4)]+[1])
im.pixels=pixels;im.filepath_raw=OUT+'/Textures/MCronaldsPalette.png';im.file_format='PNG';im.save()
pm=bpy.data.materials.new('M_MCronalds_Palette');pm.use_nodes=True
bs=pm.node_tree.nodes.get('Principled BSDF');bs.inputs['Roughness'].default_value=.86
tx=pm.node_tree.nodes.new('ShaderNodeTexImage');tx.image=im;tx.interpolation='Closest';pm.node_tree.links.new(tx.outputs['Color'],bs.inputs['Base Color'])
font=bpy.data.fonts.load(ROOT+'/Assets/MalolosRush/UI/Fonts/BarlowCondensed-ExtraBold.ttf')
counts={};lod=0

def finish(o,name,c,bevel=0):
    o.name=name;o.data.materials.append(mats[c])
    if bevel and lod<2:
        mod=o.modifiers.new('Soft edge','BEVEL');mod.width=bevel;mod.segments=2 if lod==0 else 1
        bpy.context.view_layer.objects.active=o;bpy.ops.object.modifier_apply(modifier=mod.name)
    return o
def box(name,p,s,c,bevel=.025):
    p=(-p[0],p[1],p[2])
    bpy.ops.mesh.primitive_cube_add(size=1,location=p);o=bpy.context.object;o.dimensions=s;bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    return finish(o,name,c,bevel)
def ball(name,p,s,c):
    p=(-p[0],p[1],p[2])
    bpy.ops.mesh.primitive_uv_sphere_add(segments=12 if lod==0 else 8,ring_count=6 if lod==0 else 4,location=p)
    o=bpy.context.object;o.scale=s;bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    for f in o.data.polygons:f.use_smooth=True
    return finish(o,name,c)
def tube(name,a,b,r,c):
    a=(-a[0],a[1],a[2]);b=(-b[0],b[1],b[2])
    a,b=Vector(a),Vector(b);d=b-a
    bpy.ops.mesh.primitive_cylinder_add(vertices=10 if lod==0 else 6,radius=r,depth=d.length,location=(a+b)/2)
    o=bpy.context.object;o.rotation_euler=d.to_track_quat('Z','Y').to_euler();return finish(o,name,c)
def text(body,p,size,c=2,angle=0):
    p=(-p[0],p[1],p[2]);angle=-angle
    cu=bpy.data.curves.new(body,'FONT');cu.body=body;cu.font=font;cu.size=size;cu.align_x='CENTER';cu.align_y='CENTER';cu.resolution_u=2 if lod==0 else 1
    o=bpy.data.objects.new('Lettering_'+body,cu);bpy.context.collection.objects.link(o);o.location=p;o.rotation_euler=(math.pi/2,0,angle)
    bpy.context.view_layer.objects.active=o;o.select_set(True);bpy.ops.object.convert(target='MESH');o.select_set(False);return finish(o,o.name,c)
def front_sign(body,p,size,angle=0):
    # Subtle offset charcoal edge keeps white lettering legible on the white fascia.
    x,y,z=p
    text(body,(x+.025*math.cos(angle),y+.025*math.sin(angle),z-.025),size,3,angle)
    text(body,(x+.045*math.sin(angle),y-.045*math.cos(angle),z),size,2,angle)
def ramp():
    verts=[(-4.6,-8.1,.1),(-2.8,-8.1,.1),(-2.8,-5.5,.1),(-4.6,-5.5,.1),(-4.6,-8.1,.12),(-2.8,-8.1,.12),(-2.8,-5.5,.62),(-4.6,-5.5,.62)]
    verts=[(-x,y,z) for x,y,z in verts]
    faces=[(0,3,2,1),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)]
    mesh=bpy.data.meshes.new('EntryRamp');mesh.from_pydata(verts,[],[tuple(reversed(f)) for f in faces]);mesh.update()
    o=bpy.data.objects.new('Accessible_Entrance_Ramp',mesh);bpy.context.collection.objects.link(o);finish(o,o.name,10)
def scooter(x,y,c):
    for wheel_y in [-.62,.62]:
        tube('Scooter_Tire',(x-.12,y+wheel_y,.34),(x+.12,y+wheel_y,.34),.27,3)
        tube('Scooter_Hub',(x-.127,y+wheel_y,.34),(x-.132,y+wheel_y,.34),.105,10)
    box('Scooter_Body',(x,y-.1,.64),(.42,1.04,.44),c,.12)
    box('Scooter_Seat',(x,y+.18,.97),(.45,.69,.12),3,.06)
    box('Scooter_FrontShield',(x,y-.65,.95),(.45,.18,.75),c,.08)
    tube('Scooter_Steering',(x,y-.64,1.1),(x,y-.57,1.43),.035,10)
    tube('Scooter_Handlebars',(x-.3,y-.57,1.43),(x+.3,y-.57,1.43),.025,3)
    ball('Scooter_Headlamp',(x,y-.77,1.1),(.14,.03,.1),2)

def build(level):
    global lod;lod=level
    bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
    # Compact gap between Cathedral corner and existing houses: 14 x 19 m lot.
    box('Forecourt_Paving',(0,-.5,.035),(14,19,.14),1,.025)
    box('Raised_Restaurant_Base',(0,.25,.32),(12.8,12.3,.56),10,.035)
    box('Three_Storey_White_Shell',(0,.35,6.8),(12.4,11.6,12.25),0,.04)
    # Ground-floor charcoal frontage and canopy, wrapping around the east corner.
    box('Front_Charcoal_Frieze',(0,-5.51,3.94),(12.45,.18,1.05),3,.01)
    box('Corner_Charcoal_Frieze',(6.27,.35,3.94),(.18,11.7,1.05),3,.01)
    box('Front_Recessed_Glass',(0,-5.52,2.18),(11.65,.085,2.84),4,.01)
    box('Side_Recessed_Glass',(6.24,.35,2.18),(.085,10.85,2.84),4,.01)
    for x in [-5.65,-3.8,-1.95,1.95,3.8,5.65]:box('Ground_Frame',(x,-5.61,2.18),(.09,.13,2.93),10,.012)
    for y in [-4.7,-2.7,-.7,1.3,3.3,5.3]:box('Side_Ground_Frame',(6.32,y,2.18),(.13,.09,2.93),10,.012)
    box('Double_Door_Frame',(0,-5.66,2.12),(2,.15,3.05),10,.02)
    for x in [-.48,.48]:
        box('Entrance_Door',(x,-5.76,2.12),(.86,.04,2.82),5,.005)
        box('Door_Handle',(x*.35,-5.83,2.1),(.035,.055,.64),2,.01)
    if lod<2:
        for z in [3.65,3.83,4.01,4.19]:
            box('Front_Horizontal_Shade_Slat',(0,-5.75,z),(12.5,.18,.065),11,0)
            box('Side_Horizontal_Shade_Slat',(6.45,.35,z),(.18,11.7,.065),11,0)
    box('Entry_Canopy',(0,-6.02,3.46),(10.6,1.05,.18),10,.035)
    # Signature broad white band and readable name on both street elevations.
    box('First_Floor_White_Fascia',(0,.35,4.86),(12.95,12.15,.82),0,.04)
    front_sign("MCronald's",(-1,-5.79,4.88),1.19)
    front_sign("MCronald's",(6.55,1.2,4.88),1.06,math.pi/2)
    # Two broad upper storeys with dense but economical white window grids.
    for center_z,height in [(6.94,3.28),(10.8,3.3)]:
        box('Front_Upper_Glass',(0,-5.51,center_z),(11.8,.075,height),5,.008)
        box('Side_Upper_Glass',(6.24,.35,center_z),(.075,10.9,height),5,.008)
        for x in [-5.9,-4.43,-2.96,-1.49,0,1.49,2.96,4.43,5.9]:box('Front_White_Mullion',(x,-5.6,center_z),(.085,.11,height+.06),0,0)
        for y in [-5.1,-3.55,-2,-.45,1.1,2.65,4.2,5.8]:box('Side_White_Mullion',(6.32,y,center_z),(.11,.085,height+.06),0,0)
        for z in [center_z-height/2,center_z-.48,center_z+.55,center_z+height/2]:
            box('Front_White_Transom',(0,-5.6,z),(11.9,.11,.075),0,0)
            box('Side_White_Transom',(6.32,.35,z),(.11,10.98,.075),0,0)
        if lod<2:
            for x in [-5.35,-2.39,.57,3.53]:box('Front_Glass_Reflection',(x,-5.562,center_z+.25),(.14,.012,height-.2),6,0)
            for y in [-4.4,-1.3,1.8,4.9]:box('Side_Glass_Reflection',(6.29,y,center_z+.25),(.012,.14,height-.2),6,0)
    box('Upper_EventHall_Band',(0,.35,8.93),(12.9,12.06,.59),0,.03)
    text('MALOLOS EVENT HALL',(0,-5.715,8.96),.49,9)
    text('EVENT HALL',(6.48,.4,8.96),.49,9,math.pi/2)
    # Upper-storey metal security railing visible in both supplied references.
    for z in [10.34,11.34]:
        box('Front_Balcony_Rail',(0,-5.73,z),(11.8,.05,.045),1,0)
        box('Side_Balcony_Rail',(6.45,.35,z),(.05,10.9,.045),1,0)
    if lod<2:
        for i in range(35 if lod==0 else 18):
            x=-5.8+i*11.6/(34 if lod==0 else 17);box('Front_Railing_Baluster',(x,-5.73,10.84),(.025,.035,1),1,0)
        for i in range(32 if lod==0 else 16):
            y=-5+i*10.7/(31 if lod==0 else 15);box('Side_Railing_Baluster',(6.45,y,10.84),(.035,.025,1),1,0)
    box('Flat_Roof_Coping',(0,.35,12.98),(13,12.2,.3),0,.04)
    box('Recessed_Roof',(0,.35,13.16),(12.3,11.5,.09),10,0)
    for x in [-6.38,6.38]:box('Roof_Side_Parapet',(x,.35,13.43),(.16,12.05,.42),0,.02)
    box('Roof_Front_Parapet',(0,-5.65,13.43),(12.9,.16,.42),0,.02)
    if lod<2:
        for x in [-5.7,-2.85,0,2.85,5.7]:box('Roof_Metal_Post',(x,-5.58,14.07),(.035,.045,.85),10,0)
        for z in [13.73,14.45]:box('Roof_Metal_Rail',(0,-5.58,z),(11.5,.035,.035),10,0)
    # Entrance steps and ramp with simple metal handrails.
    for i in range(3):box('Entrance_Step',(0,-7.38+i*.52,.16+i*.16),(5.1,1.75-i*.49,.2+i*.32),10,.02)
    ramp()
    for x in [-2.45,2.45]:
        tube('Stair_Handrail',(x,-8.1,.96),(x,-6.1,1.52),.032,10)
        for y,z in [(-8,.98),(-6.25,1.48)]:tube('Stair_Rail_Post',(x,y,.18),(x,y,z),.026,10)
    tube('Ramp_Handrail',(-4.55,-8.1,.95),(-4.55,-5.6,1.52),.03,10)
    for y,z in [(-8.05,.96),(-5.65,1.51)]:tube('Ramp_Post',(-4.55,y,.15),(-4.55,y,z),.025,10)
    # Corner pylon: original gold MC monogram rather than copied arches artwork.
    for x in [4.6,6.35]:box('Red_Pylon_Post',(x,-8.45,5.1),(.12,.15,10.2),7,.025)
    for z in [.22,3.25,5.6,8.2,10.2]:box('Red_Pylon_Crossbar',(5.475,-8.45,z),(1.85,.15,.13),7,.01)
    box('Pylon_MC_Panel',(5.475,-8.45,8.99),(1.68,.23,2.05),3,.06)
    box('Pylon_24_Panel',(5.475,-8.45,7.53),(1.68,.22,.72),7,.03)
    for angle,y in [(0,-8.59),(math.pi,-8.31)]:
        text('MC',(5.475,y,9.02),1.22,8,angle)
        text('24',(5.475,y,7.54),.61,2,angle)
    # Discreet gold/red entry badge, colorful posters, tidy forecourt planting.
    box('Entry_MC_Plaque',(-4.7,-5.66,2.15),(1.15,.06,1.5),7,.025)
    text('MC',(-4.7,-5.705,2.33),.66,8)
    if lod<2:
        text('WELCOME',(-4.7,-5.71,1.72),.16,2)
        for x in [-2.7,3.75]:
            box('Food_Poster',(x,-5.67,2.12),(.75,.03,1.3),7,.02)
            ball('Burger_Bun',(x,-5.715,2.32),(.27,.02,.13),9)
            box('Burger_Filling',(x,-5.73,2.2),(.48,.02,.07),12,.02)
            box('Burger_Base',(x,-5.73,2.1),(.47,.02,.11),9,.035)
            box('Poster_White_Line',(x,-5.72,1.76),(.47,.01,.055),2,0)
    for x,y in [(-5.6,-6.9),(3.45,-6.9),(6.65,3.5)]:
        box('Concrete_Planter',(x,y,.45),(.72,.78,.7),0,.06)
        ball('Round_Shrub',(x,y,.96),(.42,.45,.4),12)
        if lod==0:ball('Shrub_Lobe',(x+.18,y+.12,1.12),(.26,.26,.27),13)
    for x in [-5.7,-4.3,3.5,4.9]:box('Parking_Line',(x,-8.75,.115),(.05,1.95,.015),8,0)
    if lod<2:
        scooter(-5,-8.75,7);scooter(4,-8.65,12)
    # DON's side-view correction: finish the opposite return too, keeping the
    # current 90-degree hand placement and all original frontage geometry.
    for original in list(bpy.context.scene.objects):
        if original.name.startswith(('Side_', 'Corner_Charcoal')):
            duplicate=original.copy();duplicate.data=original.data.copy()
            bpy.context.collection.objects.link(duplicate)
            duplicate.name='Opposite_'+original.name
            duplicate.location.x=-original.location.x
    front_sign("MCronald's",(-6.55,1.2,4.88),1.06,-math.pi/2)
    text('EVENT HALL',(-6.48,.4,8.96),.49,9,-math.pi/2)
    # One shared material and submesh per LOD.
    bpy.ops.object.select_all(action='SELECT');bpy.context.view_layer.objects.active=bpy.context.selected_objects[0]
    bpy.ops.object.convert(target='MESH');bpy.ops.object.join();o=bpy.context.object;o.name='MCronalds_LOD%d'%lod
    bpy.context.scene.cursor.location=(0,0,0);bpy.ops.object.origin_set(type='ORIGIN_CURSOR');bpy.ops.object.transform_apply(location=False,rotation=True,scale=True)
    while o.data.uv_layers:o.data.uv_layers.remove(o.data.uv_layers[0])
    uv=o.data.uv_layers.new(name='PaletteUV')
    for p in o.data.polygons:
        c=int(o.data.materials[p.material_index].name.split('_')[-1]);u=(c+.5)/16
        for li in p.loop_indices:uv.data[li].uv=(u,.5)
        p.material_index=0
    o.data.materials.clear();o.data.materials.append(pm);o.data.calc_loop_triangles();counts[o.name]={'triangles':len(o.data.loop_triangles),'vertices':len(o.data.vertices)}
    bpy.ops.export_scene.fbx(filepath=OUT+'/Models/'+o.name+'.fbx',use_selection=True,object_types={'MESH'},add_leaf_bones=False,axis_forward='-Z',axis_up='Y',apply_unit_scale=True,bake_anim=False,use_mesh_modifiers=True)
    if lod==0:bpy.ops.wm.save_as_mainfile(filepath=os.path.dirname(__file__)+'/MCronalds_Cathedral_v01.blend')
for level in range(3):build(level)
with open(os.path.dirname(__file__)+'/geometry_counts.json','w')as f:json.dump(counts,f,indent=2)
print('MCRONALDS_COMPLETE',json.dumps(counts))
