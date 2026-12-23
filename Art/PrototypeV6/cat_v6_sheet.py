# Folha de validacao: blender --background --python cat_v6_sheet.py -- <saida.png> <gato> <vista:clipe:quadro ...> [flat = sem textura]
import bpy, sys, os, math, tempfile
import numpy as np
from mathutils import Vector
out, name, *shots = sys.argv[sys.argv.index("--") + 1:]
flat = "flat" in shots; shots = [s for s in shots if s != "flat"]
bpy.ops.wm.open_mainfile(filepath=os.path.join(os.path.dirname(os.path.abspath(__file__)), f"Cat_V6_{name}.blend"))
sc = bpy.context.scene; rig = next(o for o in bpy.data.objects if o.type == "ARMATURE")
sc.render.engine = "BLENDER_WORKBENCH"; sh = sc.display.shading; sh.light = "STUDIO"; sh.color_type = "SINGLE" if flat else "TEXTURE"; sh.show_specular_highlight = False
sh.show_object_outline = True; sh.object_outline_color = (0.2, 0.12, 0.1); sh.show_cavity = flat; sc.view_settings.view_transform = "Standard"
N = 480; sc.render.resolution_x = sc.render.resolution_y = N; sc.render.film_transparent = False
w = bpy.data.worlds.new("w"); sc.world = w; w.color = (0.93, 0.87, 0.78)
bpy.ops.mesh.primitive_plane_add(size=6); 
gm = bpy.data.materials.new("chao"); gm.diffuse_color = (0.8, 0.7, 0.62, 1); bpy.context.object.data.materials.append(gm)
cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam")); sc.collection.objects.link(cam); sc.camera = cam; cam.data.lens = 70
D = {"frente": (0, -1, 0.12), "lado": (1, 0, 0.1), "costas": (0, 1, 0.2), "tresq": (0.75, -0.8, 0.35), "ladoR": (-1, 0, 0.1), "rosto": (0.35, -1, 0.1), "cima": (0.5, -0.5, 1.2)}
tiles = []; tmp = os.path.join(tempfile.gettempdir(), f"sheet_{os.getpid()}.png")
for s in shots:
    v, act, f = s.split(":"); rig.animation_data.action = bpy.data.actions[act]; sc.frame_set(int(f))
    d = Vector(D[v]).normalized(); c = Vector((0, -0.17, 0.35)) if v == "rosto" else Vector((0, 0.02, 0.25)); cam.location = c + d * (1.0 if v == "rosto" else 1.65)
    cam.rotation_mode = "QUATERNION"; cam.rotation_quaternion = (-d).to_track_quat("-Z", "Y")
    sc.render.filepath = tmp; bpy.ops.render.render(write_still=True); im = bpy.data.images.load(tmp); a = np.empty(N * N * 4, np.float32); im.pixels.foreach_get(a); tiles.append(a.reshape(N, N, 4)); bpy.data.images.remove(im)
c = min(4, len(tiles)); r = -(-len(tiles) // c); A = np.ones((r * N, c * N, 4), np.float32)
for i, t in enumerate(tiles): y = (r - 1 - i // c) * N; A[y:y + N, i % c * N:i % c * N + N] = t
im = bpy.data.images.new("s", c * N, r * N); im.pixels.foreach_set(A.ravel()); im.filepath_raw = out; im.file_format = "PNG"; im.save()
