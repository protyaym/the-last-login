"""The cab's model (Chapter 1's opening): Downloads/peugeot_504.glb -> an FBX Unity imports.

"Peugeot 504" by 3d_engineer (Sketchfab, CC-BY-4.0 -- credit in Assets/LastLogin/Models/Peugeot504/
CREDITS.txt). Run with Blender (5.x):

    Blender -b --factory-startup -P Tools/car_convert.py -- [path/to/peugeot_504.glb]

-> Assets/LastLogin/Models/Peugeot504/peugeot_504.fbx: real size (4.49 m long, the 504's), nose toward
Blender +Y, wheels on z = 0; one "Body" mesh plus "Wheels_front" / "Wheels_rear" (each pair round
its axle, so the cab's wheels can turn as it drives off) plus "Door_rear_right" round its hinge
(the door she gets out of). peugeot_504_parked.fbx: the same at a tenth of the triangles. Its materials are named for Unity
(Chapter1.BuildCab gives each its own material and texture from Tools/car_taxi.py):
cab_body, cab_door_front, cab_door_back, cab_ext, cab_dash, cab_seat_front, cab_seat_back,
cab_tyre; the window faces (semi-transparent in the source's textures, sampled at each face's
UV centre) -> glass_window_cab (the house's rain glass), the headlight lenses -> cab_headlight,
the red tail lamp lenses -> cab_taillight (both lit in the scene);
fully cut-out faces are dropped.
"""
import os, sys
import bpy, bmesh
import numpy as np
from mathutils import Matrix, Vector

argv = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
GLB = argv[0] if argv else os.path.expanduser('~/Downloads/peugeot_504.glb')
HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.normpath(os.path.join(HERE, '..', 'Assets', 'LastLogin', 'Models', 'Peugeot504', 'peugeot_504.fbx'))
LENGTH = 4.49
NAMES = {'66_body': 'cab_body', '66_fdoor': 'cab_door_front', '66_bdoor': 'cab_door_back', '66_ext': 'cab_ext',
         '66_dash': 'cab_dash', '66_fseat': 'cab_seat_front', '66_bseat': 'cab_seat_back', 'tire_DefaultMaterial': 'cab_tyre'}

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=GLB)
bpy.context.view_layer.update()


def mat(name):
    return bpy.data.materials.get(name) or bpy.data.materials.new(name)


def image_of(m):
    """The material's base colour image, RGBA, rows bottom-up (as UV v)."""
    for n in m.node_tree.nodes:
        if n.type == 'TEX_IMAGE' and any(l.to_socket.name in ('Base Color', 'Alpha') for l in n.outputs['Color'].links + n.outputs['Alpha'].links):
            im = n.image; w, h = im.size
            px = np.empty(w * h * 4, np.float32); im.pixels.foreach_get(px)
            return px.reshape(h, w, 4)
    return None


meshes = [o for o in bpy.context.scene.objects if o.type == 'MESH']
for o in meshes:
    o.data = o.data.copy()                       # seats share a mesh
    o.data.transform(o.matrix_world)
for o in list(bpy.context.scene.objects):
    if o.type != 'MESH': bpy.data.objects.remove(o)
for o in meshes:
    o.parent = None; o.matrix_world = Matrix.Identity(4)

for o in meshes:
    src = o.material_slots[0].material
    img = image_of(src); a = img[..., 3] if img is not None else None
    ext = src.name == '66_ext'
    o.data.materials.clear()
    o.data.materials.append(mat(NAMES[src.name]))
    if a is None or (a.min() > 0.93 and not ext): continue
    o.data.materials.append(mat('cab_headlight' if ext else 'glass_window_cab'))
    if ext: o.data.materials.append(mat('cab_taillight'))
    bm = bmesh.new(); bm.from_mesh(o.data)
    uv = bm.loops.layers.uv.active
    h, w = a.shape; cut = []
    for f in bm.faces:
        u = sum(l[uv].uv.x for l in f.loops) / len(f.loops); v = sum(l[uv].uv.y for l in f.loops) / len(f.loops)
        px = lambda u, v: img[int(np.clip(v % 1.0, 0, 0.9999) * h), int(np.clip(u % 1.0, 0, 0.9999) * w)]
        r, g, b, al = px(u, v)
        if al < 0.3: cut.append(f)
        elif al < 0.93: f.material_index = 1
        elif ext and 0.43 < u < 0.66 and 0.1 < v < 0.29:
            # the tail lamps' corner of the texture: red lenses (averaged over the face: the
            # lens texture has dark ribs), not the white reversing lamp beside them
            c = sum((px(l[uv].uv.x, l[uv].uv.y) for l in f.loops), px(u, v)) / (len(f.loops) + 1)
            if c[0] > 0.25 and c[0] > 1.6 * max(c[1], c[2]): f.material_index = 2
    bmesh.ops.delete(bm, geom=cut, context='FACES')
    bm.to_mesh(o.data); bm.free()
    print(o.name, 'cut', len(cut))

# real size, wheels on the ground, centred
lo = Vector((1e9,) * 3); hi = -lo
for o in meshes:
    for v in o.data.vertices:
        lo = Vector(map(min, lo, v.co)); hi = Vector(map(max, hi, v.co))
s = LENGTH / (hi.y - lo.y)
T = Matrix.Diagonal((s, s, s, 1)) @ Matrix.Translation(Vector((-(lo.x + hi.x) / 2, -(lo.y + hi.y) / 2, -lo.z)))
for o in meshes: o.data.transform(T)

# the wheels: front (toward +y) and rear, each round its axle; the kerb-side rear door round its
# hinge (nose +y: the car's right is +x; its front edge, the outer side) so the taxi's door can
# close; the rest joined into the body
wheels = sorted([o for o in meshes if o.name.startswith('wheel')], key=lambda o: -sum(v.co.y for v in o.data.vertices) / len(o.data.vertices))
for o, name in zip(wheels, ('Wheels_front', 'Wheels_rear')):
    vs = [v.co for v in o.data.vertices]
    c = Vector(((min(p.x for p in vs) + max(p.x for p in vs)) / 2, (min(p.y for p in vs) + max(p.y for p in vs)) / 2, (min(p.z for p in vs) + max(p.z for p in vs)) / 2))
    o.data.transform(Matrix.Translation(-c)); o.location = c; o.name = name; o.data.name = name
door = next(o for o in meshes if o.name.startswith('back_door') and sum(v.co.x for v in o.data.vertices) > 0)
vs = [v.co for v in door.data.vertices]
hinge = Vector((max(p.x for p in vs), max(p.y for p in vs), (min(p.z for p in vs) + max(p.z for p in vs)) / 2))
door.data.transform(Matrix.Translation(-hinge)); door.location = hinge; door.name = 'Door_rear_right'; door.data.name = 'Door_rear_right'
rest = [o for o in meshes if o not in wheels and o is not door]
with bpy.context.temp_override(active_object=rest[0], selected_editable_objects=rest, selected_objects=rest):
    bpy.ops.object.join()
rest[0].name = 'Body'; rest[0].data.name = 'Body'


def export(path):
    bpy.ops.export_scene.fbx(filepath=path, object_types={'MESH'}, apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y',
                             bake_space_transform=True, mesh_smooth_type='OFF', add_leaf_bones=False, path_mode='STRIP', embed_textures=False,
                             use_custom_props=False, bake_anim=False)


os.makedirs(os.path.dirname(OUT), exist_ok=True)
export(OUT)
print('wrote', OUT, 'scale', s, 'size', (hi - lo) * s)

# the same car at a tenth of the triangles for the ones parked along the street (Chapter1.ParkedCars)
for o in bpy.context.scene.objects:
    if o.type != 'MESH': continue
    with bpy.context.temp_override(object=o, active_object=o, selected_objects=[o], selected_editable_objects=[o]):
        try: bpy.ops.mesh.customdata_custom_splitnormals_clear()
        except Exception as e: print('normals', e)
        mod = o.modifiers.new('less', 'DECIMATE'); mod.ratio = 0.1
        bpy.ops.object.modifier_apply(modifier=mod.name)
        try: bpy.ops.object.shade_smooth_by_angle(angle=0.7)
        except Exception as e: print('smooth', e)
PARKED = OUT.replace('peugeot_504.fbx', 'peugeot_504_parked.fbx')
export(PARKED)
print('wrote', PARKED, 'tris', sum(len(o.data.polygons) for o in bpy.context.scene.objects if o.type == 'MESH'))
