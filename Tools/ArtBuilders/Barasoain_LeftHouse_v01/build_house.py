import bpy,math,os,random
from mathutils import Vector
ROOT=os.path.abspath(os.path.join(os.path.dirname(__file__),'../../..'))
OUT=ROOT+'/Assets/MalolosRush/Art/Buildings/Rebranded/Barasoain_LeftHouse_v01'
os.makedirs(OUT+'/Models',exist_ok=True);os.makedirs(OUT+'/Textures',exist_ok=True)
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
colors=['BEB8A6','D3CFC1','817E6C','454B4A','344955','8D8875','AAB0A4','7B6B54','CEC8AD','567347','E9E6D9','9AADB6','B69486','667875','759146','515D4D']
mats=[]
for i,h in enumerate(colors):
    m=bpy.data.materials.new('C_%d'%i);m.diffuse_color=tuple([int(h[j:j+2],16)/255 for j in (0,2,4)]+[1]);mats.append(m)
def finish(o,n,c):o.name=n;o.data.materials.append(mats[c]);return o
def box(n,p,s,c,bevel=.02):
    bpy.ops.mesh.primitive_cube_add(size=1,location=p);o=bpy.context.object;o.dimensions=s;bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    if bevel:
        b=o.modifiers.new('Soft edge','BEVEL');b.width=bevel;b.segments=2;bpy.ops.object.modifier_apply(modifier=b.name)
    return finish(o,n,c)
def tube(n,a,b,r,c):
    a,b=Vector(a),Vector(b);v=b-a;bpy.ops.mesh.primitive_cylinder_add(vertices=8,radius=r,depth=v.length,location=(a+b)/2);o=bpy.context.object;o.rotation_euler=v.to_track_quat('Z','Y').to_euler();return finish(o,n,c)
def ball(n,p,s,c):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=12,ring_count=6,location=p);o=bpy.context.object;o.scale=s;bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    for f in o.data.polygons:f.use_smooth=True
    return finish(o,n,c)
def diamond(x,y,z,w,h):
    box('Window_Frame',(x,y+.03,z),(w+.15,.11,h+.15),8)
    box('Dark_Window',(x,y-.035,z),(w,.035,h),4,0)
    for sign in [-1,1]:
        for i in range(-12,13):
            intercept=i*.3
            pts=[]
            for xx in [-w/2,w/2]:
                zz=sign*xx+intercept
                if -h/2<=zz<=h/2:pts.append((x+xx,y-.075,z+zz))
            for zz in [-h/2,h/2]:
                xx=(zz-intercept)/sign
                if -w/2<xx<w/2:pts.append((x+xx,y-.075,z+zz))
            if len(pts)>=2:tube('Diamond_Security_Grille',pts[0],pts[1],.012,8)
box('House_Lot',(0,-1.25,.015),(13.8,15.3,.1),0)
box('Ground_Plaster_Shell',(0,.65,1.9),(10.8,9.7,3.8),0,.04)
box('Upper_Weatherboard_Shell',(0,.65,5.55),(10.8,9.7,3.5),1,.035)
box('Floor_Band',(0,.65,3.83),(10.95,9.8,.18),7)
for x in [-5.25,-4.9,-4.55,-4.2,-3.85,-3.5,-3.15,-2.8,-2.45,-2.1,-1.75,-1.4,-1.05,-.7,-.35,0,.35,.7,1.05,1.4,1.75,2.1,2.45,2.8,3.15,3.5,3.85,4.2,4.55,4.9,5.25]:box('Upper_Vertical_Cladding_Seam',(x,-4.215,5.55),(.012,.012,3.4),5,0)
# Broad shallow gabled roof and cream eaves.
verts=[(-6.1,-4.85,7.4),(6.1,-4.85,7.4),(0,-4.85,8.1),(-6.1,6.15,7.4),(6.1,6.15,7.4),(0,6.15,8.1)]
mesh=bpy.data.meshes.new('Roof');mesh.from_pydata(verts,[],[(0,3,5,2),(2,5,4,1),(0,2,1),(3,4,5)]);mesh.update();o=bpy.data.objects.new('Shallow_Pitched_Roof',mesh);bpy.context.collection.objects.link(o);finish(o,o.name,2)
for a,b in [(verts[0],verts[2]),(verts[2],verts[1]),(verts[0],verts[3]),(verts[1],verts[4])]:tube('Cream_Roof_Fascia',a,b,.08,8)
diamond(1.22,-4.27,5.69,1.75,1.9);diamond(3.72,-4.27,5.69,1.75,1.9)
diamond(1.2,-4.27,2.02,1.8,1.55);diamond(3.55,-4.27,1.75,1.23,2.45)
box('Small_Service_Door',(5.1,-4.24,1.45),(1.05,.11,2.7),7)
# Upper-left balcony, with curved iron bars and modest laundry behind them.
box('Balcony_Dark_Opening',(-2.8,-4.25,5.75),(4.65,.05,2.3),4)
box('Balcony_Deck',(-2.8,-4.77,4.05),(5.05,1.2,.17),0)
for x in [-5.25,-.3]:tube('Balcony_End_Post',(x,-5.05,4.12),(x,-5.05,6.95),.035,3)
for i in range(18):
    x=-5.22+i*4.9/17
    pts=[(x,-4.92,4.12),(x,-5.08,4.33),(x,-5.28,4.65),(x,-5.34,4.95),(x,-5.23,5.25),(x,-4.98,5.5)]
    for j in range(len(pts)-1):tube('Curved_Balcony_Iron',pts[j],pts[j+1],.018,6)
    tube('Upper_Security_Bar',(x,-4.98,5.5),(x,-4.98,6.97),.015,6)
for z,y in [(4.13,-4.92),(5.5,-4.98),(6.97,-4.98)]:tube('Balcony_Horizontal_Rail',(-5.25,y,z),(-.28,y,z),.025,6)
for x,c in [(-4.6,10),(-3.9,11),(-3.2,10),(-2.5,12),(-1.8,10),(-1.1,13)]:box('Quiet_Laundry_Fabric',(x,-4.55,6.14),(.44,.025,.76),c,0)
# Corrugated canopy over the front porch at the left.
canopy=box('Porch_Corrugated_Canopy',(-2.8,-5.75,3.45),(6.4,4.05,.11),6);canopy.rotation_euler.x=math.radians(4)
for i in range(34):
    x=-5.9+i*6.2/33;tube('Corrugation_Rib',(x,-7.72,3.31),(x,-3.79,3.59),.022,5)
for x in [-5.75,-2.75,.25]:
    box('Porch_Slim_Post',(x,-7.57,1.58),(.12,.12,3.16),1)
    box('Porch_Post_Base',(x,-7.57,.16),(.25,.25,.3),0)
box('Porch_Door',(-2.4,-4.24,1.5),(1.2,.08,2.7),7)
box('Porch_Step',(-2.4,-4.9,.14),(2.1,1.05,.2),5)
box('Side_Garden',(3.5,-6.18,.11),(3.7,3.5,.16),9)
for x,y,s in [(4.7,-5.1,.65),(1.4,-6.7,.4),(-5.3,-6.5,.43)]:ball('Garden_Plant',(x,y,.6),(s,s,.5),9)
# Low plaster wall, gate and decorative wrought iron along the front.
for x in [-6.7,-2.65,.45,6.7]:
    box('Front_Stone_Pillar',(x,-8.55,.69),(.42,.45,1.38),0)
    box('Pillar_Cap',(x,-8.55,1.43),(.6,.6,.13),5)
for a,b in [(-6.5,-2.85),(.65,6.5)]:
    box('Low_Plaster_Fence',((a+b)/2,-8.55,.38),(b-a,.23,.76),0)
    box('Wall_Coping',((a+b)/2,-8.55,.78),(b-a+.05,.32,.085),8)
    box('Wall_Base_Band',((a+b)/2,-8.58,.11),(b-a,.26,.16),5)
    for k in range(1,int((b-a)/1.25)+1):
        x=a+k*1.25
        box('Plaster_Panel_Joint',(x,-8.672,.43),(.009,.004,.55),5,0)
    tube('Fence_Top_Rail',(a,-8.55,1.44),(b,-8.55,1.44),.023,7)
    tube('Fence_Lower_Rail',(a,-8.55,.91),(b,-8.55,.91),.017,7)
    for i in range(int((b-a)/.29)+1):
        x=a+i*.29;tube('Fence_Iron_Bar',(x,-8.55,.76),(x,-8.55,1.45),.012,7)
        bpy.ops.mesh.primitive_cone_add(vertices=4,radius1=.027,radius2=0,depth=.09,location=(x,-8.55,1.49));finish(bpy.context.object,'Iron_Finial',7)
    for k in range(int((b-a)/.7)):
        x=a+.35+k*.7
        for j in range(12):
            aa=2*math.pi*j/12;bb=2*math.pi*(j+1)/12
            tube('Fence_Iron_Scroll',(x+.13*math.cos(aa),-8.57,1.16+.15*math.sin(aa)),(x+.13*math.cos(bb),-8.57,1.16+.15*math.sin(bb)),.009,7)
box('Rust_Brown_Gate',(-1.1,-8.55,.36),(3,.09,.68),7)
for z in [.73,1.4]:tube('Gate_Rail',(-2.6,-8.55,z),(.4,-8.55,z),.025,7)
for i in range(11):
    x=-2.56+i*.29;tube('Gate_Bar',(x,-8.55,.7),(x,-8.55,1.42),.014,7)
for x in [-2,-1,.0]:
    for j in range(12):
        a=2*math.pi*j/12;b=2*math.pi*(j+1)/12;tube('Gate_Curl',(x+.18*math.cos(a),-8.58,1.06+.18*math.sin(a)),(x+.18*math.cos(b),-8.58,1.06+.18*math.sin(b)),.012,7)
# Uneven grass at the foot of the wall and within the fence, leaving the gate clear.
random.seed(1031)
def tuft(x,y,height,width):
    verts=[];faces=[]
    for j in range(6):
        angle=random.random()*2*math.pi;dx,dy=math.cos(angle),math.sin(angle)
        h=height*random.uniform(.65,1.2);spread=width*random.uniform(.4,1)
        base=Vector((x+random.uniform(-.07,.07),y+random.uniform(-.07,.07),.085))
        right=Vector((-dy,dx,0))*random.uniform(.012,.025)
        middle=base+Vector((dx*spread*.35,dy*spread*.35,h*.58))
        tip=base+Vector((dx*spread,dy*spread,h))
        n=len(verts);verts.extend([tuple(base-right),tuple(base+right),tuple(middle+right*.55),tuple(middle-right*.55),tuple(tip)])
        for tri in [(n,n+1,n+2),(n,n+2,n+3),(n+3,n+2,n+4)]:faces.extend([tri,tuple(reversed(tri))])
    mesh=bpy.data.meshes.new('Grass_Blades');mesh.from_pydata(verts,[],faces);mesh.update()
    obj=bpy.data.objects.new('Irregular_Wall_Base_Grass',mesh);bpy.context.collection.objects.link(obj);finish(obj,obj.name,random.choice([9,9,14,15]))
for i in range(155):
    x=random.uniform(-6.48,6.48)
    if -2.95<x<.75:continue
    y=random.uniform(-9.08,-8.69)
    tuft(x,y,random.uniform(.13,.3),random.uniform(.09,.22))
for i in range(62):
    x=random.uniform(-6.35,6.35)
    if -2.95<x<.75:continue
    tuft(x,random.uniform(-8.31,-7.95),random.uniform(.23,.48),random.uniform(.12,.3))
for x,y,h in [(3.1,-7.55,.7),(4.7,-7.8,.6),(-4.8,-7.8,.48)]:tuft(x,y,h,.4)
bpy.ops.object.select_all(action='SELECT');bpy.context.view_layer.objects.active=bpy.context.selected_objects[0];bpy.ops.object.convert(target='MESH');bpy.ops.object.join();o=bpy.context.object;o.name='Barasoain_Balcony_House';bpy.context.scene.cursor.location=(0,0,0);bpy.ops.object.origin_set(type='ORIGIN_CURSOR');bpy.ops.object.transform_apply(location=False,rotation=True,scale=True)
image=bpy.data.images.new('House_Palette',width=128,height=8);pixels=[]
for y in range(8):
    for x in range(128):h=colors[x//8];pixels.extend([int(h[j:j+2],16)/255 for j in (0,2,4)]+[1])
image.pixels=pixels;image.filepath_raw=OUT+'/Textures/House_Palette.png';image.file_format='PNG';image.save()
while o.data.uv_layers:o.data.uv_layers.remove(o.data.uv_layers[0])
uv=o.data.uv_layers.new(name='PaletteUV')
for p in o.data.polygons:
    c=int(o.data.materials[p.material_index].name.split('_')[-1])
    for li in p.loop_indices:uv.data[li].uv=((c+.5)/16,.5)
    p.material_index=0
material=bpy.data.materials.new('M_House_Palette');material.use_nodes=True;node=material.node_tree.nodes.new('ShaderNodeTexImage');node.image=image;material.node_tree.links.new(node.outputs['Color'],material.node_tree.nodes.get('Principled BSDF').inputs['Base Color']);o.data.materials.clear();o.data.materials.append(material)
bpy.ops.wm.save_as_mainfile(filepath=os.path.dirname(__file__)+'/Barasoain_Balcony_House_v01.blend')
for lod,ratio in [(0,1),(1,.65),(2,.33)]:
    bpy.ops.object.select_all(action='DESELECT');copy=o.copy();copy.data=o.data.copy();bpy.context.collection.objects.link(copy);copy.select_set(True);bpy.context.view_layer.objects.active=copy
    if lod:
        dec=copy.modifiers.new('Distance detail','DECIMATE');dec.ratio=ratio;bpy.ops.object.modifier_apply(modifier=dec.name)
    copy.name='Barasoain_Balcony_House_LOD'+str(lod);copy.data.calc_loop_triangles();print(copy.name,len(copy.data.loop_triangles))
    bpy.ops.export_scene.fbx(filepath=OUT+'/Models/'+copy.name+'.fbx',use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',add_leaf_bones=False,bake_anim=False)
    bpy.data.objects.remove(copy,do_unlink=True)
