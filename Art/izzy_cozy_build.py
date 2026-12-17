# Izzy estilo 3D cozy (pedido: "mais no estilo do jogo, 3D cozy"; GDD §4.2.2 e §14).
# Reaproveita o ESQUELETO da Universal Animation Library (Quaternius, CC0) com proporcoes chibi
# (cabeca grande, corpo e membros curtos): Humanoid na Unity re-mapeia todas as acoes (andar, correr...).
# Malha propria, macia e arredondada, pesada por osso. Cabelo vermelho escuro com ossos Hair_* (HairSpring).
# blender --background --factory-startup --python Art/izzy_cozy_build.py -- <ual_fbx> <saida_fbx> <saida_blend> <pasta_previews>
import bpy, bmesh, sys, math
from mathutils import Vector

UAL_FBX, OUT_FBX, OUT_BLEND, PREVIEW_DIR = sys.argv[sys.argv.index("--") + 1:]
HEIGHT = 1.70   # a Izzy tem 1,70 m (com cabelo)

bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
bpy.ops.import_scene.fbx(filepath=UAL_FBX)
rig = next(o for o in bpy.data.objects if o.type == "ARMATURE")
for o in [o for o in bpy.data.objects if o.type == "MESH"]:
    bpy.data.objects.remove(o)
rig.data.pose_position = "REST"
for a in list(bpy.data.actions):
    bpy.data.actions.remove(a)

# ---------------- esqueleto com proporcoes chibi ----------------
# Mapeia cada ponto do esqueleto original (1.83 m) pra proporcao nova. Funcao continua => hierarquia coerente.
Z_OLD = [0.0, 0.104, 0.532, 0.93, 1.488, 1.569, 1.83]
Z_NEW = [0.0, 0.075, 0.30, 0.55, 0.98, 1.05, 1.50]
def remap_z(z):
    for i in range(len(Z_OLD) - 1):
        if z <= Z_OLD[i + 1] or i == len(Z_OLD) - 2:
            t = (z - Z_OLD[i]) / (Z_OLD[i + 1] - Z_OLD[i])
            return Z_NEW[i] + t * (Z_NEW[i + 1] - Z_NEW[i])
SHOULDER_OLD, SHOULDER_NEW, ARM_K = 0.19, 0.135, 0.62
def remap(p, arm):
    x, y, z = p
    if arm:
        ax = abs(x)
        nx = ax * SHOULDER_NEW / SHOULDER_OLD if ax < SHOULDER_OLD else SHOULDER_NEW + (ax - SHOULDER_OLD) * ARM_K
        return Vector((math.copysign(nx, x), y * 0.75, remap_z(1.441) + (z - 1.441) * ARM_K))
    return Vector((x * 0.82, y * 0.8, remap_z(z)))

Mw = rig.matrix_world
Mi = Mw.inverted()
bpy.context.view_layer.objects.active = rig
bpy.ops.object.mode_set(mode="EDIT")
eb = rig.data.edit_bones
ARM_KEYS = ("shoulder", "upper_arm", "forearm", "hand", "f_", "thumb")
new_pos = {}
for b in eb:
    arm = any(k in b.name for k in ARM_KEYS)
    new_pos[b.name] = (remap(Mw @ b.head, arm), remap(Mw @ b.tail, arm))
for b in eb:
    h, t = new_pos[b.name]
    b.head, b.tail = Mi @ h, Mi @ t
J = {b.name: (Mw @ b.head, Mw @ b.tail) for b in eb}       # juntas novas (mundo)
bpy.ops.object.mode_set(mode="OBJECT")

# ---------------- materiais (paleta cozy: quente, suave) ----------------
PALETTE = {
    "Pele": "#F7D9C6", "Casaco": "#D9A066", "CasacoEscuro": "#B9814D", "Calca": "#5B4637", "Bota": "#4A3226",
    "Cinto": "#5A3A2A", "Cachecol": "#C9463D", "Mochila": "#8A5A3C", "Cabelo": "#7E2530",
    "Olho": "#2B1E1E", "Brilho": "#FFFFFF", "Bochecha": "#F2A7A0", "Boca": "#B5585A", "Metal": "#E2BE74",
}
def lin(h):
    h = h.lstrip("#")
    c = [int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)]
    return [x / 12.92 if x <= 0.04045 else ((x + 0.055) / 1.055) ** 2.4 for x in c]
MATS = {}
for n, hx in PALETTE.items():
    m = bpy.data.materials.new(n)
    m.diffuse_color = (*lin(hx), 1)
    bsdf = m.node_tree.nodes.get("Principled BSDF")
    bsdf.inputs["Base Color"].default_value = (*lin(hx), 1)
    bsdf.inputs["Roughness"].default_value = 0.35 if n in ("Olho", "Brilho", "Metal") else 0.8
    MATS[n] = m

parts = []
def finish(obj, mat, weights=None):
    """weights: dict osso->peso aplicado a todos os vertices; ou None se ja tem grupos."""
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    obj.data.materials.clear()
    obj.data.materials.append(MATS[mat])
    for p in obj.data.polygons:
        p.use_smooth = True
    if weights:
        for bone, w in weights.items():
            obj.vertex_groups.new(name=bone).add(range(len(obj.data.vertices)), w, "REPLACE")
    parts.append(obj)
    return obj

def sphere(loc, r, rot=(0, 0, 0), seg=32, rings=18):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=seg, ring_count=rings, radius=1, location=loc,
                                         rotation=[math.radians(x) for x in rot])
    o = bpy.context.object
    o.scale = r if isinstance(r, (tuple, list, Vector)) else (r, r, r)
    return o

def group(obj, name):
    return obj.vertex_groups.get(name) or obj.vertex_groups.new(name=name)

def tube(points, radii, bones, mat, ring=20, steps=6, ell=1.0, blend=0.04, caps=True):
    """Tubo macio por uma polilinha de juntas; cada trecho pesa no seu osso, com mistura nas juntas.
    ell achata a secao (profundidade/largura)."""
    verts, faces, wts = [], [], []
    seg_len = [(points[i + 1] - points[i]).length for i in range(len(points) - 1)]
    s_joint = [0.0]
    for L in seg_len:
        s_joint.append(s_joint[-1] + L)
    samples = []
    for i in range(len(points) - 1):
        for k in range(steps + (1 if i == len(points) - 2 else 0)):
            t = k / steps
            samples.append((i, t))
    for i, t in samples:
        a, b = points[i], points[i + 1]
        c = a.lerp(b, t)
        r = radii[i] + (radii[i + 1] - radii[i]) * t
        d = (b - a).normalized()
        ref = Vector((0, 0, 1)) if abs(d.z) < 0.9 else Vector((0, 1, 0))
        u = d.cross(ref).normalized()
        v = d.cross(u).normalized()
        s = s_joint[i] + seg_len[i] * t
        # pesos: osso do trecho, misturando perto das juntas
        w = {bones[i]: 1.0}
        if i > 0 and s - s_joint[i] < blend:
            f = 0.5 + 0.5 * (s - s_joint[i]) / blend
            w = {bones[i]: f, bones[i - 1]: 1 - f}
        elif i < len(bones) - 1 and s_joint[i + 1] - s < blend:
            f = 0.5 + 0.5 * (s_joint[i + 1] - s) / blend
            w = {bones[i]: f, bones[i + 1]: 1 - f}
        for k in range(ring):
            ang = 2 * math.pi * k / ring
            verts.append(c + u * math.cos(ang) * r + v * math.sin(ang) * r * ell)
            wts.append(w)
    rows = len(samples)
    for j in range(rows - 1):
        for k in range(ring):
            a0 = j * ring + k
            faces.append((a0, j * ring + (k + 1) % ring, (j + 1) * ring + (k + 1) % ring, (j + 1) * ring + k))
    me = bpy.data.meshes.new("tube")
    me.from_pydata(verts, [], faces)
    o = bpy.data.objects.new("tube", me)
    scene.collection.objects.link(o)
    for vi, w in enumerate(wts):
        for bone, val in w.items():
            group(o, bone).add([vi], val, "REPLACE")
    finish(o, mat)
    if caps:   # pontas arredondadas
        sphere(points[0], (radii[0], radii[0], radii[0])); finish(bpy.context.object, mat, {bones[0]: 1.0})
        sphere(points[-1], (radii[-1], radii[-1], radii[-1])); finish(bpy.context.object, mat, {bones[-1]: 1.0})
    return o

def lathe(z_r, x0=0.0, y0=0.0, ell=0.8, ring=40, weight_fn=None, mat="Casaco"):
    """Superficie de revolucao vertical (perfil z->raio) com secao eliptica; pesos por vertice."""
    verts, faces = [], []
    for z, r in z_r:
        for k in range(ring):
            a = 2 * math.pi * k / ring
            verts.append(Vector((x0 + math.cos(a) * r, y0 + math.sin(a) * r * ell, z)))
    for j in range(len(z_r) - 1):
        for k in range(ring):
            a0 = j * ring + k
            faces.append((a0, j * ring + (k + 1) % ring, (j + 1) * ring + (k + 1) % ring, (j + 1) * ring + k))
    me = bpy.data.meshes.new("lathe"); me.from_pydata(verts, [], faces)
    o = bpy.data.objects.new("lathe", me); scene.collection.objects.link(o)
    for vi, v in enumerate(verts):
        for bone, val in weight_fn(v).items():
            if val > 0:
                group(o, bone).add([vi], val, "REPLACE")
    finish(o, mat)
    return o

def smoothstep(a, b, x):
    t = min(max((x - a) / (b - a), 0.0), 1.0)
    return t * t * (3 - 2 * t)

hip_z = J["DEF-hips"][0].z
neck_z = J["DEF-neck"][0].z
spine = ["DEF-hips", "DEF-spine.001", "DEF-spine.002", "DEF-spine.003"]
spine_z = [J[b][0].z for b in spine] + [J["DEF-spine.003"][1].z]

def torso_weights(v):
    z = v.z
    if z < hip_z:   # saia do casaco: quadril -> coxas (anda com as pernas)
        t = smoothstep(hip_z, hip_z - 0.22, z)
        side = max(-1.0, min(1.0, v.x / 0.12))
        wl, wr = t * 0.85 * max(0.0, -side), t * 0.85 * max(0.0, side)
        return {"DEF-hips": 1 - wl - wr, "DEF-thigh.L": wl, "DEF-thigh.R": wr}
    for i in range(len(spine)):
        if z <= spine_z[i + 1] or i == len(spine) - 1:
            t = min(max((z - spine_z[i]) / max(spine_z[i + 1] - spine_z[i], 1e-3), 0.0), 1.0)
            nxt = spine[i + 1] if i + 1 < len(spine) else "DEF-neck"
            return {spine[i]: 1 - 0.5 * t, nxt: 0.5 * t}

# ---------------- corpo ----------------
# Tronco + casaco em "A" (uma peca so): cintura marcada, busto suave, abre ate o joelho.
TORSO = [
    (hip_z - 0.30, 0.205), (hip_z - 0.24, 0.198), (hip_z - 0.12, 0.178), (hip_z - 0.02, 0.160),
    (hip_z + 0.08, 0.140), (hip_z + 0.15, 0.128), (hip_z + 0.24, 0.142), (hip_z + 0.31, 0.150),
    (hip_z + 0.37, 0.145), (neck_z - 0.02, 0.118), (neck_z + 0.01, 0.07), (neck_z + 0.02, 0.0),
]
lathe([(z, r) for z, r in TORSO[:1]] and [(TORSO[0][0] - 0.0001, 0.0)] + TORSO, ell=0.78, weight_fn=torso_weights, mat="Casaco")
# cinto + fivela
lathe([(hip_z + 0.065, 0.0), (hip_z + 0.065, 0.143), (hip_z + 0.105, 0.141), (hip_z + 0.105, 0.0)], ell=0.8,
      weight_fn=lambda v: {"DEF-spine.001": 1.0}, mat="Cinto")
sphere((0, 0.118, hip_z + 0.085), (0.026, 0.012, 0.022)); finish(bpy.context.object, "Metal", {"DEF-spine.001": 1.0})
# barra do casaco (dobra mais escura)
lathe([(hip_z - 0.31, 0.0), (hip_z - 0.31, 0.208), (hip_z - 0.27, 0.206), (hip_z - 0.27, 0.0)], ell=0.8,
      weight_fn=torso_weights, mat="CasacoEscuro")
for z in (hip_z + 0.17, hip_z + 0.25):   # botoes
    for sx in (-1, 1):
        sphere((sx * 0.05, 0.112 if z < hip_z + 0.2 else 0.118, z), 0.014); finish(bpy.context.object, "CasacoEscuro", {"DEF-spine.002": 1.0})

# pescoco
tube([J["DEF-neck"][0], J["DEF-neck"][1]], [0.045, 0.042], ["DEF-neck", "DEF-neck"], "Pele", caps=False)

# bracos (mangas do casaco) + punho + maozinha redonda
for side in ("L", "R"):
    sh, ua, fa, hd = (J[f"DEF-shoulder.{side}"], J[f"DEF-upper_arm.{side}"], J[f"DEF-forearm.{side}"], J[f"DEF-hand.{side}"])
    tube([ua[0], fa[0], fa[1]], [0.058, 0.05, 0.047], [f"DEF-upper_arm.{side}", f"DEF-forearm.{side}"], "Casaco", ell=0.95)
    tube([fa[1] - (fa[1] - fa[0]).normalized() * 0.03, fa[1]], [0.053, 0.053], [f"DEF-forearm.{side}"] * 2, "CasacoEscuro", caps=False)
    hand_c = hd[0].lerp(hd[1], 0.6)
    sphere(hand_c, (0.05, 0.035, 0.04)); finish(bpy.context.object, "Pele", {f"DEF-hand.{side}": 1.0})

# pernas (calca) + botinhas
for side in ("L", "R"):
    th, sn, ft, to = J[f"DEF-thigh.{side}"], J[f"DEF-shin.{side}"], J[f"DEF-foot.{side}"], J[f"DEF-toe.{side}"]
    tube([th[0] + Vector((0, 0, -0.05)), sn[0], sn[1]], [0.07, 0.058, 0.052], [f"DEF-thigh.{side}", f"DEF-shin.{side}"], "Calca")
    boot_top = sn[0].lerp(sn[1], 0.55)
    tube([boot_top, sn[1]], [0.062, 0.062], [f"DEF-shin.{side}"] * 2, "Bota", caps=False)
    foot_c = ft[0].lerp(to[1], 0.45); foot_c.z = 0.045
    sphere(foot_c, (0.06, 0.1, 0.05)); finish(bpy.context.object, "Bota", {f"DEF-foot.{side}": 0.6, f"DEF-toe.{side}": 0.4})

# ---------------- cabeca grande e rosto ----------------
hb = J["DEF-head"][0]
HC = hb + Vector((0, 0.01, 0.2))
HR = Vector((0.2, 0.19, 0.205))
sphere(HC, HR, seg=48, rings=28); finish(bpy.context.object, "Pele", {"DEF-head": 1.0})
def face_y(x, z):
    q = 1 - ((x - HC.x) / HR.x) ** 2 - ((z - HC.z) / HR.z) ** 2
    return HC.y + HR.y * math.sqrt(max(q, 0.0))
HEAD = {"DEF-head": 1.0}
EYE_Z = HC.z - 0.03
for sx in (-1, 1):
    ex = sx * 0.075
    ey = face_y(ex, EYE_Z)
    sphere((ex, ey - 0.006, EYE_Z), (0.028, 0.014, 0.038)); finish(bpy.context.object, "Olho", HEAD)                     # olho grande
    sphere((ex + sx * 0.008, ey + 0.004, EYE_Z + 0.014), (0.009, 0.004, 0.011), seg=12, rings=8); finish(bpy.context.object, "Brilho", HEAD)
    sphere((ex - sx * 0.008, ey + 0.004, EYE_Z - 0.014), (0.004, 0.002, 0.004), seg=10, rings=6); finish(bpy.context.object, "Brilho", HEAD)
    by = face_y(ex, EYE_Z + 0.06)
    sphere((ex + sx * 0.004, by + 0.001, EYE_Z + 0.062), (0.026, 0.006, 0.006), rot=(0, sx * -12, 0)); finish(bpy.context.object, "Cabelo", HEAD)   # sobrancelha
    cx, cz = sx * 0.12, EYE_Z - 0.05
    sphere((cx, face_y(cx, cz) - 0.004, cz), (0.03, 0.008, 0.018)); finish(bpy.context.object, "Bochecha", HEAD)
# sorrisinho: arco fino
mz = EYE_Z - 0.085
bpy.ops.mesh.primitive_torus_add(major_radius=0.022, minor_radius=0.0045, location=(0, face_y(0, mz) - 0.003, mz + 0.012),
                                 rotation=(math.radians(90), 0, 0), major_segments=24, minor_segments=8)
smile = bpy.context.object
bm = bmesh.new(); bm.from_mesh(smile.data)
bmesh.ops.delete(bm, geom=[v for v in bm.verts if v.co.y > -0.004], context="VERTS")   # so a metade de baixo do anel
bm.to_mesh(smile.data); bm.free()
finish(smile, "Boca", HEAD)

# ---------------- cabelo vermelho escuro, volumes macios ----------------
cap = sphere(HC + Vector((0, -0.012, 0.02)), (HR.x * 1.1, HR.y * 1.12, HR.z * 1.08), seg=48, rings=28)
bpy.context.view_layer.objects.active = cap
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
bm = bmesh.new(); bm.from_mesh(cap.data)
hairline = lambda co: co.y > HC.y + 0.02 and co.z < HC.z + 0.075 + 0.5 * max(0.0, abs(co.x) - 0.06) ** 1.2
bmesh.ops.delete(bm, geom=[v for v in bm.verts if hairline(v.co)], context="VERTS")
bm.to_mesh(cap.data); bm.free()
sol = cap.modifiers.new("sol", "SOLIDIFY"); sol.thickness = 0.02; sol.offset = -1
bpy.ops.object.modifier_apply(modifier="sol")
finish(cap, "Cabelo", HEAD)
# franja de lado em gomos gordinhos
for x, dz, sx_, sz, ry, rx in [(-0.10, 0.045, 0.06, 0.05, -35, 15), (-0.045, 0.075, 0.07, 0.045, -20, 20),
                               (0.025, 0.085, 0.07, 0.04, -10, 22), (0.095, 0.06, 0.055, 0.045, 25, 15)]:
    z = HC.z + dz
    sphere((x, face_y(x, z) + 0.006, z), (sx_, 0.035, sz), rot=(rx, ry, 0)); finish(bpy.context.object, "Cabelo", HEAD)
# coque/volume no topo (charme) + presilha dourada (vaidosa)
sphere(HC + Vector((0.11, -0.06, 0.17)), (0.03, 0.012, 0.018), rot=(0, 30, 0)); finish(bpy.context.object, "Metal", HEAD)

# mechas com ossos, em arco atras e dos lados (0 = nuca)
LOCK_ANGLES = [-110, -75, -40, 0, 40, 75, 110]
bpy.context.view_layer.objects.active = rig
bpy.ops.object.mode_set(mode="EDIT")
eb = rig.data.edit_bones
hair_chains = []
for i, a in enumerate(LOCK_ANGLES):
    ar = math.radians(a)
    side = abs(a) > 60
    L = 0.30 if side else 0.38
    p0 = Vector((math.sin(ar) * HR.x * 1.02, HC.y - math.cos(ar) * HR.y * 1.02, HC.z - 0.02))
    out = Vector((math.sin(ar), -math.cos(ar), 0)) * 0.045
    pts = [p0 + out * math.sin(min(k / 3 * 1.8, 1) * math.pi / 2) + Vector((0, 0, -L * k / 3)) for k in range(4)]
    parent = eb["DEF-head"]
    names = []
    for k in range(3):
        b = eb.new(f"Hair_{i}_{k + 1}")
        b.head, b.tail = Mi @ pts[k], Mi @ pts[k + 1]
        b.parent = parent
        b.use_connect = k > 0
        parent = b
        names.append(b.name)
    hair_chains.append((a, names, pts))
bpy.ops.object.mode_set(mode="OBJECT")

# folha de cabelo grossa (ate os ombros/costas), bordas em ondas grandes
COLS, ROWS = 48, 16
A0, A1 = -108, 108
verts, faces = [], []
for i in range(COLS + 1):
    a = A0 + (A1 - A0) * i / COLS
    ar = math.radians(a)
    side = min(1.0, abs(a) / 115)
    length = 0.40 - 0.13 * side ** 2 + 0.035 * math.cos(math.radians(a) * 6)
    for j in range(ROWS + 1):
        t = j / ROWS
        flow = (0.01 + 0.035 * math.sin(min(t * 1.8, 1) * math.pi / 2)) * (1 - 0.7 * side)   # lados caem rente
        curl = 0.02 * smoothstep(0.75, 1.0, t)                 # pontas viram pra fora (fofo)
        lump = 0.008 * math.cos(ar * 10)                         # gomos grossos
        rx = HR.x * 1.04 + flow + curl + lump
        ry = HR.y * 1.06 + flow + curl + lump
        verts.append(Vector((math.sin(ar) * rx, HC.y - 0.012 - math.cos(ar) * ry, HC.z + 0.06 - length * t)))
for i in range(COLS):
    for j in range(ROWS):
        a0 = i * (ROWS + 1) + j
        faces.append((a0, a0 + 1, a0 + ROWS + 2, a0 + ROWS + 1))
me = bpy.data.meshes.new("hair"); me.from_pydata(verts, [], faces)
sheet = bpy.data.objects.new("hair", me); scene.collection.objects.link(sheet)
for i in range(COLS + 1):
    a = A0 + (A1 - A0) * i / COLS
    near = sorted(hair_chains, key=lambda c: abs(c[0] - a))[:2]
    d = [abs(c[0] - a) + 1e-3 for c in near]
    wl = [d[1] / (d[0] + d[1]), d[0] / (d[0] + d[1])]
    for j in range(ROWS + 1):
        vi = i * (ROWS + 1) + j
        f = j / ROWS * 3
        if f < 0.45:
            group(sheet, "DEF-head").add([vi], 1 - f / 0.45, "REPLACE")
        k = min(int(f), 2)
        frac = f - k
        for (a_, names, _), w in zip(near, wl):
            group(sheet, names[k]).add([vi], w * (1 - 0.5 * frac if k < 2 else 1.0), "ADD")
            if k < 2:
                group(sheet, names[k + 1]).add([vi], w * 0.5 * frac, "ADD")
sol = sheet.modifiers.new("sol", "SOLIDIFY"); sol.thickness = 0.035; sol.offset = 0
bpy.context.view_layer.objects.active = sheet; bpy.ops.object.modifier_apply(modifier="sol")
finish(sheet, "Cabelo")

# ---------------- acessorios ----------------
# cachecol vermelho fofinho + ponta
lathe([(neck_z - 0.035, 0.0), (neck_z - 0.035, 0.105), (neck_z - 0.01, 0.118), (neck_z + 0.03, 0.105), (neck_z + 0.045, 0.072), (neck_z + 0.045, 0.0)],
      ell=0.92, weight_fn=lambda v: {"DEF-spine.003": 0.6, "DEF-neck": 0.4}, mat="Cachecol")
sphere((0.055, 0.095, neck_z - 0.09), (0.034, 0.02, 0.075), rot=(-12, 10, 0)); finish(bpy.context.object, "Cachecol", {"DEF-spine.003": 1.0})
# mochilinha arredondada
bpy.ops.mesh.primitive_cube_add(size=1, location=(0, -0.16, hip_z + 0.22))
bag = bpy.context.object; bag.scale = (0.2, 0.1, 0.22)
bv = bag.modifiers.new("bv", "BEVEL"); bv.width = 0.045; bv.segments = 5
bpy.context.view_layer.objects.active = bag; bpy.ops.object.modifier_apply(modifier="bv")
finish(bag, "Mochila", {"DEF-spine.002": 1.0})
bpy.ops.mesh.primitive_cube_add(size=1, location=(0, -0.165, hip_z + 0.29))
flap = bpy.context.object; flap.scale = (0.205, 0.105, 0.09)
bv = flap.modifiers.new("bv", "BEVEL"); bv.width = 0.04; bv.segments = 4
bpy.context.view_layer.objects.active = flap; bpy.ops.object.modifier_apply(modifier="bv")
finish(flap, "Cinto", {"DEF-spine.002": 1.0})
sphere((0, -0.218, hip_z + 0.255), (0.018, 0.008, 0.016)); finish(bpy.context.object, "Metal", {"DEF-spine.002": 1.0})

# ---------------- junta, liga ao esqueleto, escala 1,70 m ----------------
bpy.ops.object.select_all(action="DESELECT")
for o in parts:
    o.select_set(True)
bpy.context.view_layer.objects.active = parts[0]
bpy.ops.object.join()
izzy = bpy.context.object
izzy.name = izzy.data.name = "Izzy_Malha"   # nao colide com o GameObject "Izzy" da cena
izzy.parent = rig
izzy.matrix_parent_inverse = rig.matrix_world.inverted()
mod = izzy.modifiers.new("Armature", "ARMATURE"); mod.object = rig

bpy.context.view_layer.update()
top = max((izzy.matrix_world @ v.co).z for v in izzy.data.vertices)
k = HEIGHT / top
rig.scale = [c * k for c in rig.scale]
bpy.context.view_layer.update()
bpy.ops.object.select_all(action="DESELECT")
rig.select_set(True); izzy.select_set(True)
bpy.context.view_layer.objects.active = rig
bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
bpy.context.view_layer.update()
print(f"[izzy] cozy: verts={len(izzy.data.vertices)} ossos={len(rig.data.bones)} altura={max((izzy.matrix_world @ v.co).z for v in izzy.data.vertices):.3f} m (escala {k:.3f})")

# ---------------- texturas: tecido, trico, couro, fios de cabelo -> assadas em imagem ----------------
# Sutis, "pintadas" (ref. rewind02: cores limpas, sombreado toon); o detalhe aparece de perto e no modo foto.
import os
TEX_DIR = os.path.join(os.path.dirname(OUT_FBX), "Textures")
os.makedirs(TEX_DIR, exist_ok=True)
TEX_RES = 2048

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import painted_look as PL

def build_surface(mat, kind):
    nt = mat.node_tree
    N, L = nt.nodes, nt.links
    bsdf = N.get("Principled BSDF")
    base = list(bsdf.inputs["Base Color"].default_value)
    tc = N.new("ShaderNodeTexCoord")
    def mapped(scale):
        m = N.new("ShaderNodeMapping")
        m.inputs["Scale"].default_value = scale
        L.new(tc.outputs["Object"], m.inputs["Vector"])
        return m.outputs["Vector"]
    def tex(node_type, vec, **inputs):
        t = N.new(node_type)
        for k, v in inputs.items():
            if k.startswith("_"):
                setattr(t, k[1:], v)
            else:
                t.inputs[k].default_value = v
        L.new(vec, t.inputs["Vector"])
        return t
    def ramp(fac, stops):
        r = N.new("ShaderNodeValToRGB")
        el = r.color_ramp.elements
        for i, (pos, col) in enumerate(stops):
            e = el[i] if i < 2 else el.new(pos)
            e.position = pos
            e.color = (*col, 1)
        L.new(fac, r.inputs["Fac"])
        return r.outputs["Color"]
    def shade(k):
        return [min(c * k, 1.0) for c in base[:3]]
    def mix(a, b, fac, mode="MULTIPLY"):
        m = N.new("ShaderNodeMix"); m.data_type = "RGBA"; m.blend_type = mode
        m.inputs["Factor"].default_value = fac
        L.new(a, m.inputs[6]); L.new(b, m.inputs[7])
        return m.outputs[2]
    def bump(height, strength, dist=0.002):
        b = N.new("ShaderNodeBump")
        b.inputs["Strength"].default_value = strength
        b.inputs["Distance"].default_value = dist
        L.new(height, b.inputs["Height"])
        L.new(b.outputs["Normal"], bsdf.inputs["Normal"])

    if kind == "sarja":        # trench coat: sarja diagonal + manchinhas de tecido
        w = tex("ShaderNodeTexWave", mapped((1, 1, 1)), Scale=85.0, Distortion=1.2, Detail=1.0, _bands_direction="DIAGONAL")
        n = tex("ShaderNodeTexNoise", mapped((1, 1, 1)), Scale=6.0, Detail=2.0)
        col = ramp(w.outputs["Fac"], [(0.0, shade(0.95)), (1.0, shade(1.04))])
        col = mix(col, ramp(n.outputs["Fac"], [(0.3, (0.95, 0.95, 0.95)), (0.7, (1.0, 1.0, 1.0))]), 1.0)
        L.new(col, bsdf.inputs["Base Color"]); bump(w.outputs["Fac"], 0.2)
    elif kind == "trico":      # cachecol: canelado de trico (colunas em V)
        rib = tex("ShaderNodeTexWave", mapped((1, 1, 1)), Scale=45.0, Distortion=0.0, _bands_direction="X", _wave_profile="SIN")
        v = tex("ShaderNodeTexWave", mapped((1, 1, 1)), Scale=70.0, Distortion=0.4, _bands_direction="DIAGONAL")
        h = mix(rib.outputs["Fac"], v.outputs["Color"], 0.45, "MIX")
        col = ramp(rib.outputs["Fac"], [(0.0, shade(0.84)), (1.0, shade(1.06))])
        L.new(col, bsdf.inputs["Base Color"]); bump(h, 0.7, 0.004)
    elif kind == "jeans":      # calca: trama fina
        w = tex("ShaderNodeTexWave", mapped((1, 1, 1)), Scale=110.0, Distortion=1.0, _bands_direction="DIAGONAL")
        n = tex("ShaderNodeTexNoise", mapped((1, 1, 1)), Scale=40.0, Detail=1.0)
        col = ramp(n.outputs["Fac"], [(0.35, shade(0.93)), (0.65, shade(1.06))])
        L.new(col, bsdf.inputs["Base Color"]); bump(w.outputs["Fac"], 0.25)
    elif kind == "couro":      # botas, cinto, mochila: granulado + marcas de uso
        vo = tex("ShaderNodeTexVoronoi", mapped((1, 1, 1)), Scale=40.0, _feature="DISTANCE_TO_EDGE")
        n = tex("ShaderNodeTexNoise", mapped((1, 1, 1)), Scale=8.0, Detail=2.0, Roughness=0.5)
        col = ramp(n.outputs["Fac"], [(0.3, shade(0.9)), (0.75, shade(1.1))])
        L.new(col, bsdf.inputs["Base Color"]); bump(vo.outputs["Distance"], 0.25)
    elif kind == "fios":       # cabelo: fios alongados ao longo da queda + mechas claras
        streak = tex("ShaderNodeTexNoise", mapped((22, 22, 1.4)), Scale=1.0, Detail=1.0, Roughness=0.3)
        locks = tex("ShaderNodeTexNoise", mapped((7, 7, 0.8)), Scale=1.0, Detail=1.0)
        col = ramp(streak.outputs["Fac"], [(0.35, [c * 0.85 for c in base[:3]]), (0.55, base[:3]), (0.75, [min(c * 1.25, 1) for c in base[:3]])])
        col = mix(col, ramp(locks.outputs["Fac"], [(0.35, (0.9, 0.9, 0.9)), (0.7, (1.0, 1.0, 1.0))]), 1.0)
        # faixa de brilho estilo anime em volta do alto da cabeca, quebrada pelas mechas
        sep = N.new("ShaderNodeSeparateXYZ"); L.new(tc.outputs["Object"], sep.inputs["Vector"])
        z0 = HC.z + 0.04
        band = N.new("ShaderNodeMapRange"); L.new(sep.outputs["Z"], band.inputs["Value"])
        band.inputs["From Min"].default_value = z0 - 0.05; band.inputs["From Max"].default_value = z0 + 0.05
        sheen = ramp(band.outputs["Result"], [(0.0, (1, 1, 1)), (0.5, (1.35, 1.25, 1.2)), (1.0, (1, 1, 1))])
        sheen = mix(sheen, ramp(streak.outputs["Fac"], [(0.3, (0.75, 0.75, 0.75)), (0.7, (1, 1, 1))]), 1.0)
        col = mix(col, sheen, 1.0)
        L.new(col, bsdf.inputs["Base Color"]); bump(streak.outputs["Fac"], 0.3, 0.003)
    elif kind == "pele":       # pele: variacao sutil
        n = tex("ShaderNodeTexNoise", mapped((1, 1, 1)), Scale=12.0, Detail=1.0)
        col = ramp(n.outputs["Fac"], [(0.3, shade(0.97)), (0.7, shade(1.02))])
        L.new(col, bsdf.inputs["Base Color"])
    # degrade vertical pintado: pes um pouco mais escuros, cabeca mais clara (luz de cima do video)
    link = next((l for l in nt.links if l.to_socket == bsdf.inputs["Base Color"]), None)
    if link:
        src = link.from_socket
        sep = N.new("ShaderNodeSeparateXYZ"); L.new(tc.outputs["Object"], sep.inputs["Vector"])
        mr = N.new("ShaderNodeMapRange"); L.new(sep.outputs["Z"], mr.inputs["Value"])
        mr.inputs["From Min"].default_value = 0.0; mr.inputs["From Max"].default_value = HC.z + 0.2
        L.new(mix(src, ramp(mr.outputs["Result"], [(0.0, (0.84, 0.82, 0.88)), (1.0, (1.04, 1.03, 1.0))]), 1.0), bsdf.inputs["Base Color"])
    # acabamento pintado (Art/painted_look.py), em escala que le na camera do jogo
    link = next((l for l in nt.links if l.to_socket == bsdf.inputs["Base Color"]), None)
    if link:
        col = link.from_socket
        if kind == "sarja":
            if mat.name.startswith("Casaco"):
                col = PL.folds(N, L, tc, col, scale=7.0)
            col = PL.strokes(N, L, tc, col, (9, 9, 2.2), 0.05)
        elif kind == "fios":
            col = PL.strands(N, L, tc, col, (26, 26, 2.2), dark=0.7)
            col = PL.strokes(N, L, tc, col, (24, 24, 3.5), 0.06, 3.0)
        elif kind in ("couro", "trico", "jeans"):
            col = PL.strokes(N, L, tc, col, (12, 12, 5), 0.04)
        col = PL.light(N, L, col, 0.6 if kind == "pele" else 1.0)
        L.new(col, bsdf.inputs["Base Color"])

KIND = {"Casaco": "sarja", "CasacoEscuro": "sarja", "Cachecol": "trico", "Calca": "jeans", "Bota": "couro",
        "Cinto": "couro", "Mochila": "couro", "Cabelo": "fios", "Pele": "pele"}
for m in izzy.data.materials:
    if m.name in KIND:
        build_surface(m, KIND[m.name])

# UV automatico e bake de cor + relevo (normal map) em uma imagem so
bpy.ops.object.select_all(action="DESELECT")
izzy.select_set(True); bpy.context.view_layer.objects.active = izzy
bpy.ops.object.mode_set(mode="EDIT")
bpy.ops.mesh.select_all(action="SELECT")
bpy.ops.uv.smart_project(angle_limit=math.radians(60), island_margin=0.006)
bpy.ops.object.mode_set(mode="OBJECT")

def target(img):
    for m in izzy.data.materials:
        node = m.node_tree.nodes.get("bake_target") or m.node_tree.nodes.new("ShaderNodeTexImage")
        node.name = "bake_target"
        node.image = img
        m.node_tree.nodes.active = node
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from bake_finish import bake_textures
albedo, normal = bake_textures(izzy, target, TEX_RES, os.path.join(TEX_DIR, "Izzy_Albedo.png"),
                               os.path.join(TEX_DIR, "Izzy_Normal.png"), ao_dist=0.12)
print(f"[izzy] texturas assadas em {TEX_DIR}")

# Material unico com as texturas (o FBX leva so ele; na Unity vira URP Lit com cor + normal).
final = bpy.data.materials.new("Izzy_Cozy")
nt = final.node_tree
b = nt.nodes.get("Principled BSDF")
ti = nt.nodes.new("ShaderNodeTexImage"); ti.image = albedo
tn = nt.nodes.new("ShaderNodeTexImage"); tn.image = normal
nm = nt.nodes.new("ShaderNodeNormalMap")
nt.links.new(ti.outputs["Color"], b.inputs["Base Color"])
nt.links.new(tn.outputs["Color"], nm.inputs["Color"])
nt.links.new(nm.outputs["Normal"], b.inputs["Normal"])
b.inputs["Roughness"].default_value = 0.75
izzy.data.materials.clear()
izzy.data.materials.append(final)

rig.data.pose_position = "POSE"
bpy.ops.wm.save_as_mainfile(filepath=OUT_BLEND)
bpy.ops.object.select_all(action="DESELECT")
rig.select_set(True); izzy.select_set(True)
bpy.ops.export_scene.fbx(filepath=OUT_FBX, use_selection=True, object_types={"ARMATURE", "MESH"},
                         add_leaf_bones=False, bake_anim=False, mesh_smooth_type="FACE",
                         apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y")

# ---------------- previews: braços abaixados (pose simples) ----------------
for side, s in (("L", 1), ("R", -1)):
    pb = rig.pose.bones[f"DEF-upper_arm.{side}"]
    pb.rotation_mode = "XYZ"
    pb.rotation_euler = (0, 0, 0)
    pb.rotation_euler[2] = math.radians(-70 * s)
bpy.context.view_layer.update()
scene.render.engine = "BLENDER_WORKBENCH"
scene.display.shading.light = "STUDIO"
scene.display.shading.color_type = "TEXTURE"
scene.display.shading.show_object_outline = True
scene.render.resolution_x, scene.render.resolution_y = 600, 800
w = bpy.data.worlds.new("w"); scene.world = w; w.color = (0.85, 0.88, 0.86)
cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam")); scene.collection.objects.link(cam); scene.camera = cam
def shot(name, pos, target=(0, 0, 0.85), lens=55):
    cam.data.lens = lens
    cam.location = pos
    cam.rotation_mode = "QUATERNION"
    cam.rotation_quaternion = (Vector(target) - Vector(pos)).to_track_quat("-Z", "Y")
    scene.render.filepath = f"{PREVIEW_DIR}/cozy_{name}.png"
    bpy.ops.render.render(write_still=True)
shot("frente", (1.3, 4.0, 1.4))
shot("costas", (-1.2, -4.0, 1.4))
shot("rosto", (0.3, 1.5, 1.4), target=(0, 0, 1.3), lens=60)
shot("jogo", (0, -6 * math.cos(math.radians(65)), 6 * math.sin(math.radians(65)) + 0.9), target=(0, 0, 0.8))
