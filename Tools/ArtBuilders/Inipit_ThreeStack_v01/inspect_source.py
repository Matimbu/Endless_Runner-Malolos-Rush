import bpy,json
from mathutils import Vector
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
bpy.ops.import_scene.fbx(filepath=r'D:/Downloads/Meshy_AI_Inipit_Asset_Sheet_20261106_generate.fbx')
for o in bpy.context.scene.objects:
 if o.type=='MESH':
  print('MESHINFO',o.name,len(o.data.vertices),len(o.data.polygons),list(o.dimensions),[(m.name if m else '') for m in o.data.materials],len(o.data.uv_layers))
  # connected components
  adj=[[] for v in o.data.vertices]
  for e in o.data.edges:
   a,b=e.vertices;adj[a].append(b);adj[b].append(a)
  seen=set();comps=[]
  for v in range(len(adj)):
   if v in seen:continue
   todo=[v];seen.add(v);ids=[]
   while todo:
    i=todo.pop();ids.append(i)
    for j in adj[i]:
     if j not in seen:seen.add(j);todo.append(j)
   co=[o.matrix_world@o.data.vertices[i].co for i in ids]
   comps.append({'n':len(ids),'min':[min(p[k] for p in co) for k in range(3)],'max':[max(p[k] for p in co) for k in range(3)]})
  print('COMPONENTS',json.dumps(comps))
for m in bpy.data.materials:
 print('MAT',m.name)
 if m.use_nodes:
  for n in m.node_tree.nodes:
   if n.type=='TEX_IMAGE':print('IMAGE',n.image.name if n.image else None,n.image.filepath if n.image else None)
bpy.ops.wm.save_as_mainfile(filepath=r'C:/Users/DON/Endless_Runner/Tools/ArtBuilders/Inipit_ThreeStack_v01/SourceInspection.blend')
