# Arvores cozy do Whiskers: copa de metaballs fundidas (macia), relevo de ruido, poucos poligonos.
#   blender --background --factory-startup --python trees_build.py -- <pasta_fbx> <pasta_preview>
# Cada estilo vira um FBX com 2 materiais na ordem: 0 = Trunk, 1 = Leaf (arbusto so tem Leaf).
# A cor e a textura (casca, folhas) vem da Unity: Whiskers/Toon com detalhe pelo mundo.
import math
import os
import random
import sys

import bpy

args = sys.argv[sys.argv.index("--") + 1:]
OUT, PREVIEW = args[0], args[1]
os.makedirs(OUT, exist_ok=True)
os.makedirs(PREVIEW, exist_ok=True)


def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def activate(ob):
    bpy.ops.object.select_all(action="DESELECT")
    ob.select_set(True)
    bpy.context.view_layer.objects.active = ob


def apply_all(ob):
    activate(ob)
    for m in list(ob.modifiers):
        bpy.ops.object.modifier_apply(modifier=m.name)


def mat(name, rgb):
    m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    m.diffuse_color = (*rgb, 1)
    return m


def canopy(balls, seed, res=0.16, disp=0.14, faces=1400, ellipsoid=False):
    """balls: (x, y, z, raio[, achatamento z]). Blender: Z pra cima."""
    mb = bpy.data.metaballs.new("copa")
    mb.resolution = res
    mb.render_resolution = res
    mb.threshold = 0.6
    ob = bpy.data.objects.new("copa", mb)
    bpy.context.scene.collection.objects.link(ob)
    for b in balls:
        e = mb.elements.new(type="ELLIPSOID" if len(b) > 4 else "BALL")
        e.co = b[:3]
        e.radius = b[3] * 1.7          # raio de influencia: a superficie visivel fica bem menor (threshold)
        if len(b) > 4:
            e.size_x = e.size_y = 1.0
            e.size_z = b[4]
    activate(ob)
    bpy.ops.object.convert(target="MESH")
    ob = bpy.context.view_layer.objects.active
    tex = bpy.data.textures.new(f"ruido{seed}", "CLOUDS")
    tex.noise_scale = 0.55
    tex.noise_depth = 1
    d = ob.modifiers.new("relevo", "DISPLACE")
    d.texture = tex
    d.strength = disp
    d.mid_level = 0.5
    d.texture_coords = "GLOBAL"
    s = ob.modifiers.new("macio", "SMOOTH")
    s.factor = 0.6
    s.iterations = 3
    apply_all(ob)
    ratio = min(1.0, faces / max(1, len(ob.data.polygons)))
    dec = ob.modifiers.new("leve", "DECIMATE")
    dec.ratio = ratio
    apply_all(ob)
    return ob


def trunk(h, r0, r1, branches=(), lean=0.0, seed=0):
    parts = []
    bpy.ops.mesh.primitive_cone_add(vertices=10, radius1=r0, radius2=r1, depth=h, location=(0, 0, h / 2))
    t = bpy.context.view_layer.objects.active
    t.rotation_euler = (lean, 0, 0)
    parts.append(t)
    for (ang, tilt, length, z) in branches:
        bpy.ops.mesh.primitive_cone_add(vertices=8, radius1=r1 * 0.9, radius2=r1 * 0.45, depth=length,
                                        location=(0, 0, z))
        b = bpy.context.view_layer.objects.active
        b.rotation_euler = (math.radians(tilt), 0, math.radians(ang))
        # eixo do cone (Z local) depois de girar X=tilt e Z=ang; a base do galho fica no tronco, na altura z
        t_, a_ = math.radians(tilt), math.radians(ang)
        d = (math.sin(a_) * math.sin(t_), -math.cos(a_) * math.sin(t_), math.cos(t_))
        b.location = (d[0] * length / 2, d[1] * length / 2, z + d[2] * length / 2)
        parts.append(b)
    for p in parts:
        activate(p)
        bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    bpy.ops.object.select_all(action="DESELECT")
    for p in parts:
        p.select_set(True)
    bpy.context.view_layer.objects.active = parts[0]
    bpy.ops.object.join()
    return parts[0]


def finish(name, trunk_ob, leaf_ob):
    leaf_m = mat("Leaf", (0.45, 0.65, 0.35))
    trunk_m = mat("Trunk", (0.45, 0.32, 0.22))
    objs = []
    if trunk_ob is not None:
        trunk_ob.data.materials.clear()
        trunk_ob.data.materials.append(trunk_m)
        trunk_ob.data.materials.append(leaf_m)
        for p in trunk_ob.data.polygons:
            p.material_index = 0
        objs.append(trunk_ob)
    leaf_ob.data.materials.clear()
    if trunk_ob is not None:
        leaf_ob.data.materials.append(trunk_m)
    leaf_ob.data.materials.append(leaf_m)
    for p in leaf_ob.data.polygons:
        p.material_index = len(leaf_ob.data.materials) - 1
    objs.append(leaf_ob)
    bpy.ops.object.select_all(action="DESELECT")
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    if len(objs) > 1:
        bpy.ops.object.join()
    ob = bpy.context.view_layer.objects.active
    ob.name = name
    ob.data.name = name
    bpy.ops.object.shade_smooth()
    bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, f"{name}.fbx"), use_selection=True, object_types={"MESH"},
                             mesh_smooth_type="FACE", apply_scale_options="FBX_SCALE_ALL",
                             axis_forward="-Z", axis_up="Y", bake_anim=False)
    print(f"[tree] {name}: {len(ob.data.polygons)} faces")
    preview(name, ob)


def preview(name, ob):
    sc = bpy.context.scene
    cam_data = bpy.data.cameras.new("cam")
    cam = bpy.data.objects.new("cam", cam_data)
    sc.collection.objects.link(cam)
    cam.location = (7.5, -7.5, 5.5)
    cam.rotation_euler = (math.radians(68), 0, math.radians(45))
    cam_data.lens = 40
    sc.camera = cam
    sun = bpy.data.objects.new("sol", bpy.data.lights.new("sol", "SUN"))
    sc.collection.objects.link(sun)
    sun.rotation_euler = (math.radians(45), 0, math.radians(30))
    sc.render.engine = "BLENDER_WORKBENCH"
    sc.display.shading.light = "STUDIO"
    sc.display.shading.color_type = "MATERIAL"
    sc.render.resolution_x = sc.render.resolution_y = 360
    sc.render.filepath = os.path.join(PREVIEW, f"tree_{name}.png")
    bpy.ops.render.render(write_still=True)


def ring(n, rad, z, r, seed, jitter=0.25, flat=None):
    rnd = random.Random(seed)
    out = []
    for k in range(n):
        a = 2 * math.pi * k / n + rnd.uniform(-0.3, 0.3)
        rr = rad * rnd.uniform(1 - jitter, 1 + jitter)
        b = (math.cos(a) * rr, math.sin(a) * rr, z + rnd.uniform(-0.25, 0.25), r * rnd.uniform(0.85, 1.15))
        out.append(b + ((flat,) if flat else ()))
    return out


# ---------- estilos ----------
def redonda():
    reset()
    t = trunk(2.6, 0.22, 0.13, branches=[(30, 40, 0.9, 1.9), (200, 45, 0.8, 2.1)], seed=1)
    c = canopy([(0, 0, 3.3, 1.25), (0, 0, 4.0, 0.85)] + ring(6, 0.95, 3.1, 0.85, 2), seed=1)
    finish("Arvore_Redonda", t, c)


def alta():
    reset()
    t = trunk(2.4, 0.18, 0.11, seed=3)
    balls = [(0, 0, 2.7, 0.85), (0, 0, 3.5, 0.9), (0, 0, 4.3, 0.75), (0, 0, 5.0, 0.5)]
    balls += ring(4, 0.45, 3.2, 0.6, 4) + ring(4, 0.4, 4.1, 0.5, 5)
    c = canopy(balls, seed=3)
    finish("Arvore_Alta", t, c)


def pinheiro():
    reset()
    t = trunk(1.6, 0.2, 0.12, seed=6)
    tiers = []
    for k, (z, r) in enumerate([(1.5, 1.35), (2.3, 1.1), (3.05, 0.85), (3.7, 0.6), (4.2, 0.35)]):
        tiers.append((0, 0, z, r, 0.7))
        tiers += ring(5, r * 0.6, z - 0.15, r * 0.5, 10 + k, jitter=0.15, flat=0.7)
    c = canopy(tiers, seed=6, res=0.14, disp=0.10)
    finish("Arvore_Pinheiro", t, c)


def florida():
    reset()
    t = trunk(2.2, 0.2, 0.12, branches=[(0, 50, 1.1, 1.6), (120, 50, 1.0, 1.7), (240, 55, 1.0, 1.6)], seed=7)
    c = canopy([(0, 0, 3.0, 1.0, 0.7)] + ring(7, 1.25, 2.9, 0.75, 8, flat=0.75) + ring(4, 0.6, 3.5, 0.6, 9), seed=7, disp=0.16)
    finish("Arvore_Florida", t, c)


def arbusto():
    reset()
    c = canopy([(0, 0, 0.45, 0.65)] + ring(5, 0.5, 0.4, 0.5, 11) + [(0.1, 0.1, 0.8, 0.45)], seed=11, res=0.1, disp=0.08, faces=700)
    finish("Arbusto", None, c)


for fn in (redonda, alta, pinheiro, florida, arbusto):
    fn()
print("[tree] pronto")
