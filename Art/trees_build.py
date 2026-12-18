# Arvores cozy do Whiskers: copa de metaballs fundidas (macia), relevo de ruido, poucos poligonos.
#   blender --background --factory-startup --python trees_build.py -- <pasta_fbx> <pasta_preview>
# Cada estilo vira um FBX com 2 materiais na ordem: 0 = Trunk, 1 = Leaf (arbusto so tem Leaf).
# A cor e a textura (casca, folhas) vem da Unity: Whiskers/Toon com detalhe pelo mundo.
import math
import os
import random
import sys

import bpy
from mathutils import Vector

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


def puffs(balls, seed, per=5, size=0.42):
    """Tufos menores na superficie de cada bola, mais no topo e nos lados: a silhueta fica recortada
    (folhagem em cachos, estilo cozy) em vez de uma almofada lisa."""
    rnd = random.Random(seed * 31 + 7)
    out = []
    for b in balls:
        x, y, z, r = b[:4]
        flat = b[4] if len(b) > 4 else 1.0
        for _ in range(per):
            a = rnd.uniform(0, 2 * math.pi)
            el = rnd.uniform(-0.25, 1.0)                 # elevacao: quase nada por baixo
            c = math.cos(el * 1.2)
            d = r * rnd.uniform(0.85, 1.0)
            out.append((x + math.cos(a) * c * d, y + math.sin(a) * c * d, z + math.sin(el * 1.2) * d * flat,
                        r * size * rnd.uniform(0.8, 1.2)))
    return balls + out


def paint_canopy(ob, balls, seed, base=1.0):
    """Cor por vertice (0.5 = neutro no shader): escuro embaixo e nas dobras entre tufos, claro no topo,
    cada tufo num tom um pouco diferente."""
    me = ob.data
    zs = [v.co.z for v in me.vertices]
    z0, z1 = min(zs), max(zs)
    rnd = random.Random(seed * 13 + 1)
    tint = [(rnd.uniform(-0.035, 0.035), rnd.uniform(-0.03, 0.04), rnd.uniform(-0.04, 0.02)) for _ in balls]
    vc = []
    for v in me.vertices:
        best, idx = 9e9, 0
        for k, b in enumerate(balls):
            d = math.dist(v.co, b[:3]) / b[3]
            if d < best:
                best, idx = d, k
        h = (v.co.z - z0) / max(1e-4, z1 - z0)
        crease = min(1.0, max(0.0, (best - 0.9) / 0.25))   # fora de toda bola = dobra entre tufos
        g = (0.33 + 0.22 * h + 0.08 * v.normal.z - 0.13 * crease) * base
        t = tint[idx]
        vc.append((g + t[0] + 0.02 * h, g + t[1] + 0.015 * h, g + t[2] - 0.01 * h))
    write_colors(me, vc)


def write_colors(me, per_vertex, alpha=1.0):
    """alpha: 1 = folha (treme no vento), 0 = tronco (so balanca junto)."""
    attr = me.color_attributes.get("Col") or me.color_attributes.new("Col", "FLOAT_COLOR", "POINT")
    for i, c in enumerate(per_vertex):
        attr.data[i].color = (*[min(1.0, max(0.0, x)) for x in c], alpha)


def canopy(balls, seed, res=0.16, disp=0.14, faces=1400, ellipsoid=False, base=1.0):
    """balls: (x, y, z, raio[, achatamento z]). Blender: Z pra cima.
    Esferas de verdade unidas por remesh de voxel: o vinco entre os cachos fica (folhagem em tufos),
    o que o metaball apagava. res = tamanho do voxel."""
    parts = []
    for b in balls:
        bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=3, radius=b[3], location=b[:3])
        o = bpy.context.view_layer.objects.active
        if len(b) > 4:
            o.scale = (1, 1, b[4])
        parts.append(o)
    bpy.ops.object.select_all(action="DESELECT")
    for o in parts:
        o.select_set(True)
    bpy.context.view_layer.objects.active = parts[0]
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    bpy.ops.object.join()
    ob = parts[0]
    ob.name = "copa"
    rm = ob.modifiers.new("uniao", "REMESH")
    rm.mode = "VOXEL"
    rm.voxel_size = res * 0.55
    apply_all(ob)
    tex = bpy.data.textures.new(f"ruido{seed}", "CLOUDS")
    tex.noise_scale = 0.35
    tex.noise_depth = 1
    d = ob.modifiers.new("relevo", "DISPLACE")
    d.texture = tex
    d.strength = disp * 0.6
    d.mid_level = 0.5
    d.texture_coords = "GLOBAL"
    sm = ob.modifiers.new("macio", "SMOOTH")
    sm.factor = 0.5
    sm.iterations = 2
    apply_all(ob)
    ratio = min(1.0, faces / max(1, len(ob.data.polygons)))
    dec = ob.modifiers.new("leve", "DECIMATE")
    dec.ratio = ratio
    apply_all(ob)
    paint_canopy(ob, balls, seed, base)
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
    rnd = random.Random(seed + 50)
    for k in range(4):                                   # raizes: a arvore assenta no chao
        ang = k * 90 + rnd.uniform(-25, 25)
        bpy.ops.mesh.primitive_cone_add(vertices=8, radius1=r0 * 0.75, radius2=r0 * 0.3, depth=r0 * 2.4, location=(0, 0, 0))
        root = bpy.context.view_layer.objects.active
        root.rotation_euler = (math.radians(62), 0, math.radians(ang))
        a_ = math.radians(ang)
        root.location = (math.sin(a_) * r0 * 0.9, -math.cos(a_) * r0 * 0.9, r0 * 0.45)
        parts.append(root)
    for p in parts:
        activate(p)
        bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    bpy.ops.object.select_all(action="DESELECT")
    for p in parts:
        p.select_set(True)
    bpy.context.view_layer.objects.active = parts[0]
    bpy.ops.object.join()
    t = parts[0]
    # casca escurece perto do chao (umidade) e clareia em cima
    write_colors(t.data, [(0.36 + 0.14 * min(1.0, v.co.z / h),) * 3 for v in t.data.vertices], alpha=0.0)
    return t


def finish(name, trunk_ob, leaf_ob, cards_ob=None):
    leaf_m = mat("Leaf", (0.45, 0.65, 0.35))
    trunk_m = mat("Trunk", (0.45, 0.32, 0.22))
    card_m = mat("LeafCard", (0.45, 0.65, 0.35))
    pairs = [(o, m) for o, m in ((trunk_ob, trunk_m), (leaf_ob, leaf_m), (cards_ob, card_m)) if o is not None]
    mats = [m for _, m in pairs]
    objs = [o for o, _ in pairs]
    for o, m in pairs:
        if "cn" not in o.data.attributes:
            stash_normals(o)
        o.data.materials.clear()
        for mm in mats:
            o.data.materials.append(mm)
        for p in o.data.polygons:
            p.material_index = mats.index(m)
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
    apply_custom_normals(ob)
    bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, f"{name}.fbx"), use_selection=True, object_types={"MESH"},
                             mesh_smooth_type="OFF", apply_scale_options="FBX_SCALE_ALL",
                             axis_forward="-Z", axis_up="Y", bake_anim=False, colors_type="LINEAR")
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
    sc.display.shading.color_type = "VERTEX"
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


def leaf_cards(balls, seed, size=0.75, density=1.0, radial=False):
    """Cartoes de raminho espalhados na casca de cada cacho (de 55% ate a borda), virados pra fora com giro
    aleatorio. Normais = pra fora do centro do cacho: a luz toon trata o cacho como volume, nao como cartoes."""
    rnd = random.Random(seed * 7 + 3)
    verts, faces, normals, cols = [], [], [], []
    zs = [b[2] for b in balls]
    z0, z1 = min(zs) - max(b[3] for b in balls), max(zs) + max(b[3] for b in balls)
    tint = [(rnd.uniform(-0.035, 0.035), rnd.uniform(-0.03, 0.04), rnd.uniform(-0.04, 0.02)) for _ in balls]
    for bi, b in enumerate(balls):
        c = Vector(b[:3]); r = b[3]; flat = b[4] if len(b) > 4 else 1.0
        n = int((14 + 34 * r * r) * density)
        for _ in range(n):
            while True:
                d = Vector((rnd.gauss(0, 1), rnd.gauss(0, 1), rnd.gauss(0, 1) + 0.35))
                if d.length > 1e-3:
                    break
            d.normalize()
            depth = rnd.uniform(0.55, 1.0)
            pos = c + Vector((d.x, d.y, d.z * flat)) * r * depth
            nrm = (d + Vector((rnd.uniform(-0.6, 0.6), rnd.uniform(-0.6, 0.6), rnd.uniform(-0.6, 0.6)))).normalized()
            if radial:
                # conifera: ramo quase deitado, a ponta pra fora do tronco
                nrm = (nrm * 0.45 + Vector((0, 0, 1)) * 0.85).normalized()
                out = Vector((pos.x, pos.y, 0))
                if out.length < 0.05:
                    out = Vector((rnd.uniform(-1, 1), rnd.uniform(-1, 1), 0))
                bb = (out - nrm * out.dot(nrm)).normalized()
                a = nrm.cross(bb)
            else:
                a = nrm.cross(Vector((rnd.uniform(-1, 1), rnd.uniform(-1, 1), rnd.uniform(-1, 1)))).normalized()
                bb = nrm.cross(a)
            s = size * rnd.uniform(0.75, 1.2) * (0.7 + 0.3 * r)
            i0 = len(verts)
            for (x, y) in ((-0.5, 0.0), (0.5, 0.0), (0.5, 1.0), (-0.5, 1.0)):   # pe do raminho no meio da borda de baixo
                p = pos + a * (x * s) + bb * ((y - 0.35) * s)
                verts.append(p)
                out = (p - c)
                out = Vector((out.x, out.y, out.z / max(flat, 0.3))).normalized()
                normals.append((out + Vector((0, 0, 0.35))).normalized())
                h = (p.z - z0) / max(1e-3, z1 - z0)
                g = 0.29 + 0.13 * h + 0.09 * (depth - 0.55) / 0.45   # topo nao estoura pro branco
                t = tint[bi]
                cols.append((g + t[0], g + t[1], g + t[2]))
            faces.append((i0, i0 + 1, i0 + 2, i0 + 3))
    me = bpy.data.meshes.new("raminhos")
    me.from_pydata([tuple(v) for v in verts], [], faces)
    uv = me.uv_layers.new(name="UVMap")
    for poly in me.polygons:
        for k, li in enumerate(poly.loop_indices):
            uv.data[li].uv = ((0, 0), (1, 0), (1, 1), (0, 1))[k]
    ob = bpy.data.objects.new("raminhos", me)
    bpy.context.scene.collection.objects.link(ob)
    write_colors(me, cols, alpha=1.0)
    me["custom_n"] = [c for v in normals for c in v]
    return ob


def apply_custom_normals(ob):
    """Normais guardadas por vertice (raminhos) aplicadas depois do join; o resto fica com a normal suave."""
    me = ob.data
    vn = [v.normal.copy() for v in me.vertices]
    attr = me.attributes.get("cn")
    if attr is not None:
        for i, d in enumerate(attr.data):
            if Vector(d.vector).length > 0.5:
                vn[i] = Vector(d.vector)
    me.normals_split_custom_set_from_vertices([tuple(v) for v in vn])


def stash_normals(ob):
    me = ob.data
    flat = me.get("custom_n")
    a = me.attributes.new("cn", "FLOAT_VECTOR", "POINT")
    for i in range(len(me.vertices)):
        a.data[i].vector = flat[i * 3:i * 3 + 3] if flat else (0, 0, 0)


def branch_to(start, end, r0, r1):
    d = Vector(end) - Vector(start)
    bpy.ops.mesh.primitive_cone_add(vertices=7, radius1=r0, radius2=r1, depth=d.length, location=(0, 0, 0))
    b = bpy.context.view_layer.objects.active
    b.rotation_mode = "QUATERNION"
    b.rotation_quaternion = d.normalized().to_track_quat("Z", "Y")
    b.location = Vector(start) + d / 2
    activate(b)
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    return b


def leafy(name, t, balls, seed, top, r1, size=0.75, density=1.0, core_faces=350, radial=False):
    """Copa de verdade: galhos ate cada cacho, miolo escuro pequeno (nao deixa ver o ceu atraves) e raminhos."""
    if t is not None:
        parts = [t]
        for b in balls:
            if radial:   # conifera: galho horizontal saindo do tronco na altura de cada cacho do andar
                if math.hypot(b[0], b[1]) < 0.2:
                    continue
                parts.append(branch_to((0, 0, b[2] + 0.1), (b[0] * 1.1, b[1] * 1.1, b[2] - 0.05), 0.05, 0.02))
                continue
            if b[3] < 0.6:
                continue
            end = Vector(b[:3]) * 0.85 + Vector((0, 0, top)) * 0.15
            parts.append(branch_to((0, 0, top * 0.82), end, r1 * 0.8, r1 * 0.3))
        bpy.ops.object.select_all(action="DESELECT")
        for o in parts:
            o.select_set(True)
        bpy.context.view_layer.objects.active = t
        bpy.ops.object.join()
        write_colors(t.data, [(0.36 + 0.14 * min(1.0, v.co.z / top),) * 3 for v in t.data.vertices], alpha=0.0)
    core = canopy([(b[0], b[1], b[2], b[3] * 0.68) + tuple(b[4:]) for b in balls], seed, res=0.16, disp=0.06,
                  faces=core_faces, base=0.72)
    cards = leaf_cards(balls, seed, size, density, radial)
    stash_normals(cards)
    finish(name, t, core, cards)


# ---------- raminho (textura dos cartoes de folha) ----------
def raminho_png(path, n=512, seed=21):
    """Galhinho com ~14 folhas em fundo transparente. Cinza claro (a cor vem do material e do vertice);
    cada folha com nervura, lado claro/escuro e borda mais escura. Sem emenda: e um cartao, nao repete."""
    import numpy as np
    rng = np.random.default_rng(seed)
    Y, X = np.mgrid[0:n, 0:n].astype(np.float32)
    rgb = np.zeros((n, n), np.float32)
    alpha = np.zeros((n, n), np.float32)
    # galho: do pe (embaixo, centro) subindo com leve curva
    def stem(t):
        return n * 0.5 + np.sin(t * 2.2) * n * 0.06, n * (0.97 - 0.8 * t)
    for t in np.linspace(0, 1, 140):
        sx, sy = stem(t)
        w = n * (0.012 * (1 - t) + 0.004)
        m = np.clip(w - np.hypot(X - sx, Y - sy) + 0.5, 0, 1)
        rgb = np.where(m > alpha, 0.32, rgb)
        alpha = np.maximum(alpha, m)
    leaves = []
    for k in range(15):
        t = 0.12 + 0.86 * k / 14 + rng.uniform(-0.02, 0.02)
        side = 1 if k % 2 else -1
        if k == 14:
            side = 0
        sx, sy = stem(min(t, 1.0))
        ang = -np.pi / 2 + side * rng.uniform(0.7, 1.15)          # aponta pra fora e pra cima
        L = n * rng.uniform(0.2, 0.27) * (1.0 - 0.3 * t)
        leaves.append((sx, sy, ang, L, rng.uniform(-0.07, 0.07)))
    for (sx, sy, ang, L, tone) in leaves:
        W = L * 0.48
        u = (X - sx) * np.cos(ang) + (Y - sy) * np.sin(ang)
        v = -(X - sx) * np.sin(ang) + (Y - sy) * np.cos(ang)
        tt = np.clip(u / L, 0, 1)
        prof = np.sin(np.pi * tt) ** 0.75 * (u > 0) * (u < L)
        half = W / 2 * prof
        m = np.clip(half - np.abs(v) + 0.5, 0, 1) * (prof > 0.02)   # sem a faixa de meio pixel fora da folha
        across = np.abs(v) / np.maximum(half, 1e-3)
        val = 0.86 + tone + 0.06 * np.sign(v) - 0.16 * np.clip(across, 0, 1) ** 3
        val = val - 0.12 * (np.abs(v) < n * 0.0035) * (tt > 0.05)    # nervura
        rgb = rgb * (1 - m) + val * m
        alpha = np.maximum(alpha, m)
    img = bpy.data.images.new("raminho", n, n, alpha=True)
    px = np.ones((n, n, 4), np.float32)
    px[..., 0] = px[..., 1] = px[..., 2] = np.clip(rgb, 0, 1)
    px[..., 3] = alpha
    img.pixels.foreach_set(px[::-1].ravel())                    # Blender: linha 0 embaixo
    img.filepath_raw = path
    img.file_format = "PNG"
    img.save()
    print("[tree] raminho salvo")


# ---------- palmeiras ----------
def palma_png(path, n=512, seed=31, count=46, lmax=0.47, width=0.024, ang=(0.85, 1.05), name="palma"):
    """Palma (folha de coqueiro) num cartao: nervura no meio (de baixo pra cima) e folioloes finos
    inclinados pra ponta, maiores no meio da folha."""
    import numpy as np
    rng = np.random.default_rng(seed)
    Y, X = np.mgrid[0:n, 0:n].astype(np.float32)
    rgb = np.zeros((n, n), np.float32)
    alpha = np.zeros((n, n), np.float32)
    cx = n * 0.5
    rach = np.clip(n * 0.009 - np.abs(X - cx) + 0.5, 0, 1) * (Y > n * 0.02)
    rgb = np.where(rach > 0, 0.55, rgb); alpha = np.maximum(alpha, rach)
    for k in range(count):
        t = 0.04 + 0.94 * k / (count - 1)
        y0 = n * (0.98 - 0.95 * t)
        for side in (-1, 1):
            L = n * lmax * np.sin(np.pi * (0.12 + 0.85 * t)) ** 0.8 * rng.uniform(0.85, 1.05)
            W = n * width
            a_ = -np.pi / 2 + side * rng.uniform(*ang)            # pra fora e pra ponta
            u = (X - cx) * np.cos(a_) + (Y - y0) * np.sin(a_)
            v = -(X - cx) * np.sin(a_) + (Y - y0) * np.cos(a_)
            tt = np.clip(u / L, 0, 1)
            prof = np.sin(np.pi * np.clip(tt * 0.9 + 0.1, 0, 1)) ** 0.5 * (u > 0) * (u < L)
            half = W / 2 * prof
            m = np.clip(half - np.abs(v) + 0.5, 0, 1) * (prof > 0.02)
            val = 0.84 + rng.uniform(-0.06, 0.06) + 0.05 * np.sign(v) - 0.12 * tt
            rgb = rgb * (1 - m) + val * m
            alpha = np.maximum(alpha, m)
    img = bpy.data.images.new(name, n, n, alpha=True)
    px = np.ones((n, n, 4), np.float32)
    px[..., 0] = px[..., 1] = px[..., 2] = np.clip(rgb, 0, 1)
    px[..., 3] = alpha
    img.pixels.foreach_set(px[::-1].ravel())
    img.filepath_raw = path
    img.file_format = "PNG"
    img.save()
    print(f"[tree] {name} salva")


def palm_trunk(h, lean, r0=0.2, r1=0.13, rings=16):
    """Tronco curvo (inclina em +X, o construtor vira pro mar), em aneis: cada anel incha e afina."""
    verts, faces, cols = [], [], []
    seg = 8
    steps = rings * 2
    for i in range(steps + 1):
        t = i / steps
        cxp, czp = lean * h * t * t, h * t
        r = (r0 + (r1 - r0) * t) * (1.08 if i % 2 == 0 else 0.94) * (1.5 - 0.5 * min(1.0, t * 6))   # pe mais largo
        g = 0.40 if i % 2 == 0 else 0.31
        for k in range(seg):
            a = 2 * math.pi * k / seg
            verts.append((cxp + math.cos(a) * r, math.sin(a) * r, czp))
            cols.append((g + 0.02, g, g - 0.02))
    for i in range(steps):
        for k in range(seg):
            a0 = i * seg + k; a1 = i * seg + (k + 1) % seg
            faces.append((a0, a1, a1 + seg, a0 + seg))
    me = bpy.data.meshes.new("tronco")
    me.from_pydata(verts, [], faces)
    ob = bpy.data.objects.new("tronco", me)
    bpy.context.scene.collection.objects.link(ob)
    write_colors(me, cols, alpha=0.0)
    return ob, (lean * h, 0.0, h)


def fronds(top, n, L, seed, droop=0.55, width=0.9):
    """Palmas saindo do topo em leque: sobem, arqueiam e caem nas pontas; dobradas em V na nervura."""
    rnd = random.Random(seed)
    verts, faces, normals, cols, uvs = [], [], [], [], []
    top = Vector(top)
    segs = 9
    for f in range(n):
        a = 2 * math.pi * f / n + rnd.uniform(-0.25, 0.25)
        el = rnd.uniform(0.25, 0.75)
        ln = L * rnd.uniform(0.85, 1.1)
        dh = Vector((math.cos(a), math.sin(a), 0))
        side = Vector((-math.sin(a), math.cos(a), 0))
        dr = droop * rnd.uniform(0.8, 1.25)
        base = len(verts)
        for i in range(segs + 1):
            s = i / segs
            c = top + dh * (ln * s) + Vector((0, 0, 1)) * (math.sin(el) * ln * s - dr * ln * s * s)
            w = width * ln * 0.5 * (0.35 + 0.65 * math.sin(math.pi * min(1.0, s * 0.95 + 0.05)))
            fold = Vector((0, 0, -0.25 * w))                     # V: as metades caem um pouco
            for (x, k) in ((-1, 0.0), (0, 0.5), (1, 1.0)):
                p = c + side * (x * w) + (fold if x != 0 else Vector((0, 0, 0)))
                verts.append(p)
                uvs.append((k, s))
                nrm = (Vector((0, 0, 1)) * 0.75 + dh * 0.35).normalized()
                normals.append(nrm)
                g = 0.30 + 0.12 * s + rnd.uniform(-0.02, 0.02)
                cols.append((g, g + 0.01, g - 0.02))
        for i in range(segs):
            r0 = base + i * 3; r1 = r0 + 3
            faces.append((r0, r0 + 1, r1 + 1, r1)); faces.append((r0 + 1, r0 + 2, r1 + 2, r1 + 1))
    me = bpy.data.meshes.new("palmas")
    me.from_pydata([tuple(v) for v in verts], [], faces)
    uv = me.uv_layers.new(name="UVMap")
    for poly in me.polygons:
        for li in poly.loop_indices:
            uv.data[li].uv = uvs[me.loops[li].vertex_index]
    ob = bpy.data.objects.new("palmas", me)
    bpy.context.scene.collection.objects.link(ob)
    write_colors(me, cols, alpha=1.0)
    me["custom_n"] = [c for v in normals for c in v]
    stash_normals(ob)
    return ob


def coconuts(top, seed, n=4):
    rnd = random.Random(seed)
    parts = []
    for k in range(n):
        a = 2 * math.pi * k / n + rnd.uniform(-0.3, 0.3)
        bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=2, radius=rnd.uniform(0.12, 0.15),
                                              location=(top[0] + math.cos(a) * 0.17, top[1] + math.sin(a) * 0.17, top[2] - 0.2))
        parts.append(bpy.context.view_layer.objects.active)
    bpy.ops.object.select_all(action="DESELECT")
    for o in parts:
        o.select_set(True)
    bpy.context.view_layer.objects.active = parts[0]
    bpy.ops.object.join()
    ob = parts[0]
    write_colors(ob.data, [(0.30, 0.25, 0.18)] * len(ob.data.vertices), alpha=0.0)
    return ob


def palm(name, h, lean, n, L, seed, droop, nuts):
    reset()
    t, top = palm_trunk(h, lean)
    parts = [t] + ([coconuts(top, seed)] if nuts else [])
    if len(parts) > 1:
        bpy.ops.object.select_all(action="DESELECT")
        for o in parts:
            o.select_set(True)
        bpy.context.view_layer.objects.active = t
        bpy.ops.object.join()
    f = fronds(top, n, L, seed, droop)
    finish(name, t, None, f)


def coqueiro():
    palm("Coqueiro", 5.4, 0.22, 8, 2.4, 41, 0.55, True)


def palmeira():
    palm("Palmeira", 3.6, 0.1, 11, 1.9, 43, 0.4, False)


# ---------- estilos ----------
def redonda():
    reset()
    t = trunk(2.6, 0.22, 0.13, seed=1)
    leafy("Arvore_Redonda", t, [(0, 0, 3.4, 1.15), (0, 0, 4.1, 0.8)] + ring(6, 1.0, 3.2, 0.8, 2), 1, 2.6, 0.13)


def alta():
    reset()
    t = trunk(2.4, 0.18, 0.11, seed=3)
    balls = [(0, 0, 2.7, 0.85), (0, 0, 3.5, 0.9), (0, 0, 4.3, 0.75), (0, 0, 5.0, 0.5)]
    balls += ring(4, 0.45, 3.2, 0.6, 4) + ring(4, 0.4, 4.1, 0.5, 5)
    leafy("Arvore_Alta", t, balls, 3, 2.4, 0.11, size=0.65)


def pinheiro():
    reset()
    t = trunk(4.3, 0.2, 0.05, seed=6)
    tiers = []
    for k, (z, r) in enumerate([(1.4, 1.35), (2.2, 1.12), (2.95, 0.88), (3.6, 0.62), (4.15, 0.36)]):
        tiers.append((0, 0, z, r, 0.45))
        tiers += ring(5, r * 0.55, z - 0.1, r * 0.5, 10 + k, jitter=0.15, flat=0.5)
    leafy("Arvore_Pinheiro", t, tiers, 6, 4.3, 0.05, size=0.62, density=1.2, core_faces=300, radial=True)


def florida():
    reset()
    t = trunk(2.2, 0.2, 0.12, seed=7)
    leafy("Arvore_Florida", t, [(0, 0, 3.0, 1.0, 0.7)] + ring(7, 1.25, 2.9, 0.75, 8, flat=0.75) + ring(4, 0.6, 3.5, 0.6, 9), 7, 2.2, 0.12,
          size=0.7, density=1.1)


def arbusto():
    reset()
    leafy("Arbusto", None, [(0, 0, 0.5, 0.6)] + ring(5, 0.5, 0.45, 0.45, 11) + [(0.1, 0.1, 0.8, 0.42)], 11, 1.0, 0.1,
          size=0.42, density=1.3, core_faces=200)


if "Assets" in OUT:
    raminho_png(os.path.normpath(os.path.join(OUT, "..", "..", "Textures", "Raminho.png")))
    palma_png(os.path.normpath(os.path.join(OUT, "..", "..", "Textures", "Palma.png")))
    palma_png(os.path.normpath(os.path.join(OUT, "..", "..", "Textures", "Pinho.png")), seed=37, count=72,
              lmax=0.2, width=0.011, ang=(0.5, 0.75), name="pinho")
for fn in (redonda, alta, pinheiro, florida, arbusto, coqueiro, palmeira):
    fn()
print("[tree] pronto")
