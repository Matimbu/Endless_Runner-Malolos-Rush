import bpy,math
from mathutils import Vector
bpy.ops.wm.open_mainfile(filepath=r'C:/Users/DON/Endless_Runner/Tools/ArtBuilders/Inipit_ThreeStack_v01/SourceInspection.blend')
m=bpy.data.materials.new('Clay');m.diffuse_color=(.65,.55,.38,1)
for o in bpy.context.scene.objects:
 if o.type=='MESH':o.data.materials.append(m)
s=bpy.context.scene;s.render.engine='CYCLES';s.cycles.samples=24
s.world.color=(.3,.3,.3)
bpy.ops.object.camera_add(location=(.8,-1.4,1.1));cam=bpy.context.object;cam.rotation_euler=(Vector((0,0,-.03))-cam.location).to_track_quat('-Z','Y').to_euler();cam.data.type='ORTHO';cam.data.ortho_scale=1.25;s.camera=cam
bpy.ops.object.light_add(type='AREA',location=(0,-1,2));bpy.context.object.data.energy=120;bpy.context.object.data.shape='DISK';bpy.context.object.data.size=2
s.render.resolution_x=1200;s.render.resolution_y=650;s.render.resolution_percentage=100;s.render.filepath=r'C:/Users/DON/Endless_Runner/Tools/ArtBuilders/Inipit_ThreeStack_v01/Source.png';bpy.ops.render.render(write_still=True)
