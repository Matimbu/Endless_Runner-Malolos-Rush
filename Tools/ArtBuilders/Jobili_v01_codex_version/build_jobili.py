"""Jobili flyover corner: original restaurant based on DON's supplied photos.
Source stays inside this workspace. Run with Blender 5.1 --background --python.
Front is Blender -Y, exporting to Unity +Z. One opaque palette material per LOD.
"""
import bpy, math, os, json
from mathutils import Vector

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '../../..'))
OUT = os.path.join(ROOT, 'Assets/MalolosRush/Art/Buildings/Rebranded/Jobili_Flyover_v01')
os.makedirs(OUT + '/Models', exist_ok=True)
os.makedirs(OUT + '/Textures', exist_ok=True)
bpy.ops.object.select_all(action='SELECT'); bpy.ops.object.delete(use_global=False)
COLORS = ['9A8270','75695E','E7DFCD','E63237','A8202A','263C44','4F7480','7FA1AA','282C30','FFF0D5','F4BB3E','638837','365D32','ABA79A','414549','E3AE76']
mats=[]
for i,h in enumerate(COLORS):
    m=bpy.data.materials.new('Swatch_%02d'%i)
    rgb=[int(h[j:j+2],16)/255 for j in (0,2,4)]
    m.diffuse_color=(*rgb,1); mats.append(m)
pal=bpy.data.images.new('JobiliPalette',width=128,height=8)
pixels=[]
for y in range(8):
    for x in range(128):
        h=COLORS[x//8];pixels.extend([int(h[j:j+2],16)/255 for j in (0,2,4)]+[1])
pal.pixels=pixels;pal.filepath_raw=OUT+'/Textures/JobiliPalette.png';pal.file_format='PNG';pal.save()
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
def badge(x,y,z,scale=1,angle=0):
    # Original smiling chick chef, independent of the reference mascot artwork.
    before=set(bpy.context.scene.objects)
    ball('Chef_RedRoundel',(0,0,0),(.66,.095,.69),4)
    ball('Chef_CreamFace',(0,-.105,-.04),(.47,.07,.43),9)
    for a in [-.16,.16]:
        ball('Chef_Eye',(a,-.19,.065),(.044,.025,.075),8)
    ball('Chef_Beak',(0,-.24,-.07),(.13,.06,.075),10)
    box('Chef_HatBand',(0,-.085,.39),(.63,.14,.16),9,.04)
    for a,b in [(-.23,.56),(0,.63),(.23,.56)]:ball('Chef_HatPuff',(a,-.055,b),(.23,.12,.22),9)
    if lod<2:
        line('Chef_Smile',[(-.2,-.185,-.14),(-.12,-.203,-.22),(0,-.21,-.25),(.12,-.203,-.22),(.2,-.185,-.14)],.022,8)
    for o in set(bpy.context.scene.objects)-before:
        o.location=Vector((x,y,z))+Vector((o.location.x*math.cos(angle)-o.location.y*math.sin(angle),o.location.x*math.sin(angle)+o.location.y*math.cos(angle),o.location.z))*scale
        o.scale*=scale;o.rotation_euler.z+=angle

def build(level):
    global lod;lod=level
    bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
    # Lot width 12.6 m, depth 20.5 m. Main front at y=-2; service street at x=-6.3.
    box('Lot_Concrete',(0,2.5,.015),(12.6,20.5,.12),13,.03)
    box('Raised_Dining_Platform',(.35,3.1,.28),(11.5,12.6,.43),1,.045)
    box('Restaurant_TaupeShell',(.35,3.5,4.32),(11,11.6,7.7),0,.06)
    box('Lower_DarkPlinth',(.35,3.5,.66),(11.1,11.68,.36),1)
    box('Upper_TaupeFascia',(.35,3.5,7.85),(11.05,11.65,.65),1)
    # Wide flat white roof with an emphatic overhang as in the photographs.
    box('Flat_White_Roof',(.35,3.5,8.37),(12,12.65,.38),2,.06)
    box('Roof_Dark_Recess',(.35,3.5,8.59),(10.7,11.3,.07),13,0)
    box('Roof_Front_Lip',(.35,-2.8,8.56),(12,.15,.32),2)
    box('Roof_Side_Lip',(-5.58,3.5,8.56),(.15,12.65,.32),2)
    # Wraparound upper windows with clear black mullions and glass shading.
    for x in [-3.6,-1.95,-.3,1.35,3,4.65]:
        box('Upper_Front_Window',(x,-2.325,6.13),(1.47,.075,2.7),5,.012)
        if lod<2:
            box('Upper_Front_Reflection',(x-.49,-2.372,6.36),(.11,.018,2.23),7,0)
            box('Upper_Front_Mullion',(x,-2.39,6.13),(.048,.035,2.72),8,0)
    for y in [-.95,.7,2.35,4,5.65,7.3]:
        box('Upper_Side_Window',(5.885,y,6.13),(.075,1.47,2.7),5,.012)
        if lod<2:
            box('Upper_Side_Reflection',(5.93,y-.45,6.3),(.02,.11,2.25),7,0)
            box('Upper_Side_Mullion',(5.95,y,6.13),(.03,.05,2.72),8,0)
    # Red vertical sign fin on each street-facing elevation.
    box('Front_Red_Brand_Fin',(-3.88,-2.46,6.29),(1.32,.24,3.56),3,.035)
    badge(-3.88,-2.64,6.74,.75)
    box('Side_Red_Brand_Fin',(5.99,5.35,6.25),(.24,1.32,3.56),3,.035)
    badge(6.18,5.35,6.7,.75,math.pi/2)
    box('Front_FloorBand',(.35,-2.6,4.3),(11.7,.65,.35),13)
    box('Side_FloorBand',(5.95,3.5,4.3),(.65,12.2,.35),13)
    text('Jobili',(1.1,-2.98,4.86),1.65)
    text('Jobili',(6.32,1.45,4.87),1.65,9,math.pi/2)
    # Ground glazing and recessed double entrance.
    for x in [-3.6,-1.8,2.3,4.3]:
        box('Ground_Window',(x,-2.35,2.3),(1.5,.08,2.65),5,.015)
        if lod<2:box('Ground_Reflection',(x-.44,-2.4,2.48),(.12,.02,2.13),6,0)
    box('Entry_Charcoal_Frame',(.25,-2.4,2.2),(2.08,.19,3.03),8,.025)
    box('Entry_Left_Glass',(-.24,-2.52,2.2),(.87,.045,2.75),6,.005)
    box('Entry_Right_Glass',(.73,-2.52,2.2),(.87,.045,2.75),6,.005)
    for x in [.05,.45]:box('Door_Handle',(x,-2.58,2.12),(.045,.06,.64),2,.014)
    for y in [-.9,.9,2.7,4.5,6.3,8]:box('Ground_Side_Window',(5.89,y,2.26),(.08,1.43,2.55),5,.01)
    box('Entrance_Canopy',(.35,-3.04,3.85),(4.6,1.55,.18),2,.04)
    box('Canopy_RedEdge',(.35,-3.8,3.8),(4.6,.1,.18),3)
    for i in range(3):box('Entrance_Step_%d'%i,(.35,-3.9+i*.38,.12+i*.11),(4.8,1.22-i*.36,.22+i*.22),13,.025)
    if lod==0:
        for x in [-4,-2,0,2,4]:box('Soffit_Downlight',(x,-2.48,8.15),(.14,.16,.025),8,0)
    # Forecourt: accessible ramp, compact motorcycle spaces, low planters.
    box('Entry_Ramp',(3.8,-3.25,.31),(2,2.1,.17),13,.02)
    for x in [-4.3,4.9]:
        box('Planter',(x,-3.2,.6),(1.1,.75,.65),2,.08)
        ball('Shrub',(x,-3.2,1.11),(.58,.44,.45),11)
        if lod==0:ball('Shrub_Lobe',(x+.25,-3.15,1.32),(.35,.32,.3),12)
    for x in [-4.5,-3.15,-1.8,2.9,4.25]:box('Parking_Line',(x,-5.83,.087),(.065,2.4,.016),10,0)
    # Yellow/black bollards at the boundary, leaving the entrance walkway clear.
    for x in [-5.65,-4.5,4.6,5.7]:
        cyl('Bollard',(x,-7.05,.49),.065,.86,10)
        if lod<2:cyl('Bollard_BlackBand',(x,-7.05,.54),.069,.21,8)
    # Front roadside pylon, double-sided and legible from the runner's approach.
    box('Pylon_Post',(5.55,-5.6,4.1),(.22,.24,8.2),8,.035)
    box('Pylon_Crossarm',(4.28,-5.6,7.6),(2.7,.24,.2),8)
    box('Pylon_Red_Header',(4.22,-5.6,8.05),(2.6,.28,.94),3,.08)
    for a in [0,math.pi]:
        y=-5.77 if a==0 else -5.43
        text('Jobili',(4.22,y,8.08),.83,9,a)
        badge(4.22,y,9.13,.8,a)
        if lod<2:text('DRIVE-THRU',(4.22,y,7.17),.25,9,a)
        text('24',(4.22,y,6.35),.9,10,a)
        if lod<2:text('OPEN  /  HOURS',(4.22,y,5.82),.17,9,a)
    box('Pylon_DriveThru_Panel',(4.22,-5.6,7.17),(2.15,.25,.42),3,.03)
    box('Pylon_24H_Panel',(4.22,-5.6,6.28),(1.85,.25,1.45),5,.04)
    # Side service lane and drive-through exit canopy, kept within the lot.
    box('ServiceLane',(.35,10.63,.1),(11.6,2.2,.08),14,0)
    box('Exit_Canopy',(-4.4,9.6,3.05),(2.7,1.3,.2),4,.03)
    text('EXIT',(-4.4,8.92,3.07),.37)
    if lod<2:
        for x in [-2.2,1.3,4.8]:
            o=box('DriveThrough_Arrow',(x,10.6,.16),(.9,.08,.025),10,0)
            for sign in [-1,1]:
                o=box('Arrow_Tip',(x-.35,10.6+sign*.17,.16),(.45,.065,.025),10,0);o.rotation_euler.z=sign*math.pi/4
        # Simple poster boards with food symbols, no invented prices or small paragraphs.
        for x in [-3.6,4.3]:
            box('Menu_Poster',(x,-2.41,2.23),(.69,.025,1.12),3,.02)
            ball('Poster_Plate',(x,-2.44,2.35),(.25,.02,.23),9)
            ball('Poster_Chicken',(x,-2.47,2.38),(.15,.02,.13),10)
            box('Poster_BottomStripe',(x,-2.45,1.86),(.45,.02,.06),9,0)
    # Merge geometry and assign palette-cell UVs: one draw per LOD.
    bpy.ops.object.select_all(action='SELECT');bpy.context.view_layer.objects.active=bpy.context.selected_objects[0]
    bpy.ops.object.convert(target='MESH');bpy.ops.object.join();o=bpy.context.object
    o.name='Jobili_LOD%d'%lod;bpy.context.scene.cursor.location=(0,0,0);bpy.ops.object.origin_set(type='ORIGIN_CURSOR')
    bpy.ops.object.transform_apply(location=False,rotation=True,scale=True)
    while o.data.uv_layers:o.data.uv_layers.remove(o.data.uv_layers[0])
    uv=o.data.uv_layers.new(name='PaletteUV')
    for p in o.data.polygons:
        c=int(o.data.materials[p.material_index].name.split('_')[-1]);u=(c+.5)/16
        for li in p.loop_indices:uv.data[li].uv=(u,.5)
        p.material_index=0
    o.data.materials.clear();o.data.materials.append(pm);o.data.calc_loop_triangles()
    counts[o.name]={'triangles':len(o.data.loop_triangles),'vertices':len(o.data.vertices)}
    bpy.ops.export_scene.fbx(filepath=OUT+'/Models/'+o.name+'.fbx',use_selection=True,object_types={'MESH'},add_leaf_bones=False,axis_forward='-Z',axis_up='Y',apply_unit_scale=True,bake_anim=False,use_mesh_modifiers=True)
    if lod==0:bpy.ops.wm.save_as_mainfile(filepath=os.path.dirname(__file__)+'/Jobili_Flyover_v01.blend')

for level in range(3):build(level)
with open(os.path.dirname(__file__)+'/geometry_counts.json','w') as f:json.dump(counts,f,indent=2)
print('JOBILI_COMPLETE',json.dumps(counts))
