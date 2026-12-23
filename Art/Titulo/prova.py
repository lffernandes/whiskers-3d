# Conferencia rapida de poses: blender -b --factory-startup -P prova.py -- <saida> <tempos em s, com virgula> [vista,vista]
import bpy, sys, os, math; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from mathutils import Vector as V
a = sys.argv[sys.argv.index("--") + 1:]; bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene
import cena; from cenario import *
for c in ("perto", "longe"): k = bpy.data.collections.new(c); sc.collection.children.link(k)
m = pm("x", ["#d8c2a4", "#e5d2b8"], 4, 0); box("d", (0, -.33, .155), (1.8, .72, .31), m); box("c", (0, 0, -.05), (9, 9, .1), m); box("w1", (-1, .1, 1), (4, .1, 2), m) ; box("p", (1.47, -.10, .97), (1.16, .62, .07), m)
C = cena.elenco()
for o in bpy.data.objects:
    for md in o.modifiers:
        if md.type == "SUBSURF": md.show_viewport = md.show_render = False
sc.render.engine = "BLENDER_WORKBENCH"; sh = sc.display.shading; sh.light = "STUDIO"; sh.color_type = "TEXTURE"; sh.show_shadows = True; sh.show_cavity = True; sc.view_settings.view_transform = "Standard"; sc.render.resolution_x = 640; sc.render.resolution_y = 560
cam = bpy.data.objects.new("c", bpy.data.cameras.new("c")); sc.collection.objects.link(cam); sc.camera = cam; cam.data.lens = 70; cam.rotation_mode = "QUATERNION"; at = cena.at
VI = dict(geral=((.35, -.7, .72), (-.12, -1, .12), 4.4), izzy=((.12, -.7, .75), (-.12, -1, .12), 2.6), izzyL=((.15, -.7, .6), (1, -.6, .3), 2.4), izzyT=((.12, -.7, .5), (.05, -.5, 1.3), 2.4), theo=((.75, -1.2, .15), (-.12, -1, .25), 2.0), theoL=((.75, -1.2, .12), (1, -.25, .15), 2.0), heitor=((-.56, -.5, .5), (-.05, -1, .15), 1.5), heitorL=((-.56, -.5, .5), (-1, -.2, .2), 1.6), gael=((.25, -.65, .55), (-.12, -1, .15), 1.5), gaelB=((.2, -.7, .5), (.75, -1, .75), 1.5), gaelL=((.25, -.65, .5), (1, -.35, .3), 1.6), grav=((1.45, -.2, 1.2), (-.2, -1, .1), 2.4), gravT=((1.45, -.2, 1.1), (.1, -.5, 1.2), 2.2))
for ts in a[1].split(","):
    t = float(ts); [setattr(C[k], "off", 0) for k in C]; cena.pose(C, t); print("T", t, {k: round(C[k].off, 3) for k in C})
    for v in a[2].split(","):
        c, d, k = VI[v]; d = V(d).normalized(); cam.location = at(*c) + d * k; cam.rotation_quaternion = (-d).to_track_quat("-Z", "Y"); sc.render.filepath = f"{a[0]}/{v}_{ts}.png"; bpy.ops.render.render(write_still=True)
