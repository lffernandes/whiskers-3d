# Izzy v4 (2026-12-22): malha nova sobre o MESMO esqueleto da v3 (UAL remapeado, Hair_*, Skirt_*), com maos de cinco
# dedos, rosto com expressoes (shape keys + ossos dos olhos) e roupa em pecas. Folha: docs/referencias/izzy-referencia.png.
# blender --background --factory-startup --python Art/izzy_v4_build.py -- <ual_fbx> <saida_fbx> <saida_blend> <pasta_previews>
# CHAR=morador: o rapaz do computador, mesma estrutura (esqueleto, corpo, maos, rosto), com moletom, cachos e bone.
# RAPIDO=1: so a forma, cor chapada, sem assar textura nem exportar.
import bpy, bmesh, sys, math, os
from mathutils import Vector, Matrix
from mathutils.bvhtree import BVHTree

UAL_FBX, OUT_FBX, OUT_BLEND, PREVIEW_DIR = map(os.path.abspath, sys.argv[sys.argv.index("--") + 1:])
FAST = os.environ.get("RAPIDO") == "1"
HIM = os.environ.get("CHAR") == "morador"
WHO = "Morador" if HIM else "Izzy"

bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
bpy.ops.import_scene.fbx(filepath=UAL_FBX)
rig = next(o for o in bpy.data.objects if o.type == "ARMATURE")
for o in [o for o in bpy.data.objects if o.type == "MESH"]: bpy.data.objects.remove(o)
rig.data.pose_position = "REST"
for a in list(bpy.data.actions): bpy.data.actions.remove(a)
bpy.ops.object.select_all(action="DESELECT"); rig.select_set(True); bpy.context.view_layer.objects.active = rig
bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)

# ================= esqueleto: mesmas juntas da v3, ja em metros finais (1,70 m) =================
Z_OLD = [0.0, 0.104, 0.532, 0.93, 1.488, 1.569, 1.83]
Z_NEW = [0.0, 0.075, 0.30, 0.55, 0.98, 1.05, 1.50]
def remap_z(z):
    for i in range(len(Z_OLD) - 1):
        if z <= Z_OLD[i + 1] or i == len(Z_OLD) - 2:
            return Z_NEW[i] + (z - Z_OLD[i]) / (Z_OLD[i + 1] - Z_OLD[i]) * (Z_NEW[i + 1] - Z_NEW[i])
SHOULDER_OLD, SHOULDER_NEW, ARM_K = 0.19, 0.135, 0.62
def remap(p, arm):
    x, y, z = p
    if arm:
        ax = abs(x)
        nx = ax * SHOULDER_NEW / SHOULDER_OLD if ax < SHOULDER_OLD else SHOULDER_NEW + (ax - SHOULDER_OLD) * ARM_K
        return Vector((math.copysign(nx, x), y * 0.75, remap_z(1.441) + (z - 1.441) * ARM_K))
    return Vector((x * 0.82, y * 0.8, remap_z(z)))
Mw = rig.matrix_world.copy(); Mi = Mw.inverted()
bpy.ops.object.mode_set(mode="EDIT")
eb = rig.data.edit_bones
ARM_KEYS = ("shoulder", "upper_arm", "forearm", "hand", "f_", "thumb")
pos = {b.name: [remap(Mw @ p, any(k in b.name for k in ARM_KEYS)) for p in (b.head, b.tail)] for b in eb}
K = 1.70 / (pos["DEF-head"][0].z + 0.215 + 0.215 * 1.05)   # mesma escala final da v3
J = {n: (h * K, t * K) for n, (h, t) in pos.items()}
for b in eb: b.head, b.tail = Mi @ J[b.name][0], Mi @ J[b.name][1]

def bone(name, head, tail, parent, connect=False):
    b = eb.new(name); b.head, b.tail = Mi @ Vector(head), Mi @ Vector(tail); b.parent = eb[parent]; b.use_connect = connect
SKIRT_N = 12
HIP = J["DEF-hips"][0].z
SKIRT_PIVOT = (J["DEF-thigh.L"][0] + J["DEF-thigh.R"][0]) / 2
HEM_Z, HEM_X, ELL = 0.515 if HIM else HIP - 0.295, 0.268, 0.80
for i in range(0 if HIM else SKIRT_N):
    a = 2 * math.pi * i / SKIRT_N
    tip = Vector((math.cos(a) * HEM_X, math.sin(a) * HEM_X * ELL, HEM_Z))
    bone(f"Skirt_{i}", SKIRT_PIVOT, tip, "DEF-hips"); bone(f"Skirt_{i}_tip", tip, tip + Vector((0, 0, -0.03)), f"Skirt_{i}")
if not HIM: bone("Mochila", (0, -0.142, 0.71), (0, -0.142, 0.96), "DEF-spine.002")
# pontos de encaixe: centro da pega nas duas maos (a caixa das costas usa o peito, GreyboxBuilder.Props)
for s, sx in (("L", -1), ("R", 1)):
    h = J[f"DEF-f_middle.01.{s}"][0]
    bone(f"Encaixe_Mao.{s}", h + Vector((-sx * 0.02, 0, -0.03)), h + Vector((-sx * 0.02, 0, -0.06)), f"DEF-hand.{s}")
bpy.ops.object.mode_set(mode="OBJECT")

# ================= materiais (paleta travada em docs/estilo-izzy.md) =================
PALETTE = {"Pele": "#F7D9C6", "PeleSombra": "#EDC3AC", "Casaco": "#EEA324", "CasacoEscuro": "#D08A14", "Calca": "#5B4637", "CalcaBarra": "#6A5241",
           "Bota": "#4A3226", "Sola": "#3A2A2A", "Cinto": "#5A3A2A", "Cachecol": "#C9463D", "CachecolB": "#B83D35", "Mochila": "#8A5A3C",
           "Cabelo": "#7E2530", "CabeloB": "#72202B", "CabeloC": "#8A2A35", "Iris": "#5A3A2A", "Olho": "#2B1E1E", "Bochecha": "#F6C0B2",
           "Boca": "#B5585A", "BocaDentro": "#6B2A30", "Lingua": "#D9827C", "Metal": "#E2BE74", "Sarda": "#D9957A", "Botao": "#7A5236",
           "BotaoTrocado": "#3E2A20", "Linha": "#B8322C", "Flor": "#F2C230", "Novelo": "#E9B23A"}
if HIM: PALETTE.update({"Pele": "#B97F58", "PeleSombra": "#A06A47", "Casaco": "#4F9A84", "CasacoEscuro": "#3C7E6C", "Calca": "#4C5570", "CalcaBarra": "#5D6784", "Bota": "#E6DDCF", "Sola": "#4A4550", "Cinto": "#8B8494",
           "Cabelo": "#3B2620", "CabeloB": "#301E1A", "CabeloC": "#482F26", "Iris": "#3E2820", "Bochecha": "#C4705A", "Boca": "#8E4640", "Bone": "#3F6FA8", "BoneEscuro": "#335B8C", "Bordado": "#F3EBDD", "Oculos": "#2B2730", "Lapis": "#EEA324", "Cordao": "#F3EBDD"})
FACE_MATS = {"Iris", "Olho", "Bochecha", "Boca", "BocaDentro", "Lingua", "Sarda", "PalpebraPele"}   # sem contorno: traco miudo virava rabisco
PALETTE["PalpebraPele"] = PALETTE["Pele"]
def lin(h):
    c = [int(h[i:i + 2], 16) / 255 for i in (1, 3, 5)]
    return [x / 12.92 if x <= 0.04045 else ((x + 0.055) / 1.055) ** 2.4 for x in c]
MATS = {}
for n, hx in PALETTE.items():
    m = bpy.data.materials.new(n); m.diffuse_color = (*lin(hx), 1); m.use_nodes = True
    bsdf = m.node_tree.nodes.get("Principled BSDF"); bsdf.inputs["Base Color"].default_value = (*lin(hx), 1); bsdf.inputs["Roughness"].default_value = 0.9
    MATS[n] = m

def paint(name, root, tip, light):
    """Cabelo pintado: raiz funda, ponta quente e pinceladas largas ao longo da mecha (atributo Tom). Fosco, sem fio nem brilho (docs/identidade-visual.md)."""
    m = MATS[name]; T = m.node_tree; L = T.links.new; new = T.nodes.new; base = (*lin(PALETTE[name]), 1)
    at = new("ShaderNodeVertexColor"); at.layer_name = "Tom"; sep = new("ShaderNodeSeparateColor"); L(at.outputs["Color"], sep.inputs[0]); f, u, sd = sep.outputs
    def math_(op, a, b):
        n = new("ShaderNodeMath"); n.operation = op
        for i, v in enumerate((a, b)):
            if isinstance(v, (int, float)): n.inputs[i].default_value = v
            else: L(v, n.inputs[i])
        return n.outputs[0]
    def ramp(v, stops):
        n = new("ShaderNodeValToRGB"); L(v, n.inputs[0]); e = n.color_ramp.elements
        while len(e) < len(stops): e.new(0.5)
        for q, (p, c) in zip(e, stops): q.position = p; q.color = c
        return n.outputs[0]
    def mix(a, b, k):
        n = new("ShaderNodeMix"); n.data_type = "RGBA"; q = [i for i in n.inputs if i.type == "RGBA"]; L(k, n.inputs[0])
        for i, v in zip(q, (a, b)):
            if isinstance(v, tuple): i.default_value = v
            else: L(v, i)
        return next(o for o in n.outputs if o.type == "RGBA")
    def strokes(fu, ff, lo, hi):   # ruido esticado no fio, cortado quase seco: borda de pincel
        c = new("ShaderNodeCombineXYZ"); L(math_("MULTIPLY", u, fu), c.inputs[0]); L(math_("MULTIPLY", f, ff), c.inputs[1]); L(math_("MULTIPLY", sd, 37.0), c.inputs[2])
        n = new("ShaderNodeTexNoise"); L(c.outputs[0], n.inputs["Vector"]); n.inputs["Scale"].default_value = 1.0; n.inputs["Detail"].default_value = 1.0
        return ramp(n.outputs[0], [(lo, (0, 0, 0, 1)), (hi, (1, 1, 1, 1))])
    c = ramp(f, [(0.0, (*lin(root), 1)), (0.30, base), (0.62, base), (1.0, (*lin(tip), 1))])
    c = mix(c, (*lin(light), 1), math_("MULTIPLY", strokes(3.2, 1.5, 0.53, 0.57), 0.60))
    c = mix(c, (*lin(root), 1), math_("MULTIPLY", strokes(4.6, 1.8, 0.57, 0.61), 0.60))
    L(c, T.nodes["Principled BSDF"].inputs["Base Color"])
if not HIM:
    paint("Cabelo", "#611A25", "#8C302B", "#8A2D2E"); paint("CabeloC", "#6A1E28", "#95362D", "#943531"); paint("CabeloB", "#521620", "#78272A", "#76242B")

# ================= ferramentas =================
parts = []
# LOD0 = close (historia, foto, conversa) | LOD1 = exploracao | LOD2 = longe. Nada de decimar: a mesma funcao de forma com menos segmentos,
# entao rosto, proporcao, pesos e expressoes sao os mesmos nos tres.
LODS = (0, 1, 2) if not FAST else (int(os.environ.get("LOD", "0")),)
LOD = LODS[0]
def N(hi, mid, lo): return (hi, mid, lo)[LOD]
def lerp(a, b, t): return a + (b - a) * t
def smooth(a, b, x):
    t = min(max((x - a) / (b - a), 0.0), 1.0); return t * t * (3 - 2 * t)
def cubic(keys, i, x):
    """Hermite por uma tabela [(x, y1, y2...)]: perfil liso em qualquer densidade."""
    k = min(max(sum(1 for q in keys if q[0] <= x) - 1, 0), len(keys) - 2); a, b = keys[k], keys[k + 1]; h = b[0] - a[0]; t = min(max((x - a[0]) / h, 0), 1)
    def m(j):
        if j in (0, len(keys) - 1): return None
        d0, d1 = ((keys[j + e][i] - keys[j + e - 1][i]) / (keys[j + e][0] - keys[j + e - 1][0]) for e in (0, 1)); return 0.0 if d0 * d1 <= 0 else 2 * d0 * d1 / (d0 + d1)
    sl = (b[i] - a[i]) / h; m0, m1 = m(k), m(k + 1); m0 = 1.5 * sl - 0.5 * m1 if m0 is None else m0; m1 = 1.5 * sl - 0.5 * m0 if m1 is None else m1
    return (2 * t ** 3 - 3 * t * t + 1) * a[i] + (t ** 3 - 2 * t * t + t) * h * m0 + (3 * t * t - 2 * t ** 3) * b[i] + (t ** 3 - t * t) * h * m1
def curve(keys, x):
    """Interpola suave uma lista [(x, y)...] (Catmull-Rom monotono o bastante pra perfil de roupa)."""
    if x <= keys[0][0]: return keys[0][1]
    for i in range(len(keys) - 1):
        if x <= keys[i + 1][0]:
            t = (x - keys[i][0]) / (keys[i + 1][0] - keys[i][0]); return lerp(keys[i][1], keys[i + 1][1], t)
    return keys[-1][1]
def spline(pts, n):
    pts = [Vector(p) for p in pts]; P = [2 * pts[0] - pts[1]] + pts + [2 * pts[-1] - pts[-2]]; out = []
    for k in range(n):
        u = k / (n - 1) * (len(pts) - 1); i = min(int(u), len(pts) - 2); t = u - i
        a, b, c, d = P[i], P[i + 1], P[i + 2], P[i + 3]
        out.append(0.5 * ((2 * b) + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3))
    return out

def mesh(verts, faces, mat, weights, smooth_=False, keys=None, fix=True):
    """weights: dict fixo ou funcao(indice, ponto) -> dict osso: peso. keys: {nome: [pontos]} = shape keys."""
    me = bpy.data.meshes.new("p"); me.from_pydata([tuple(v) for v in verts], [], faces); me.validate()
    if fix:
        bm = bmesh.new(); bm.from_mesh(me); bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        # adesivo aberto no rosto: o Blender escolhe um lado qualquer, e virado pra dentro a luz o pinta de sombra
        if mat in FACE_MATS and any(e.is_boundary for e in bm.edges) and sum((f.calc_center_median() - HC).dot(f.normal) * f.calc_area() for f in bm.faces) < 0: bmesh.ops.reverse_faces(bm, faces=bm.faces)
        bm.to_mesh(me); bm.free()
    o = bpy.data.objects.new("p", me); scene.collection.objects.link(o)
    me.materials.append(MATS[mat])
    for p in me.polygons: p.use_smooth = smooth_
    for i, v in enumerate(verts):
        w = weights(i, Vector(v)) if callable(weights) else weights
        s = sum(w.values())
        for b, x in w.items():
            if x > 1e-4: (o.vertex_groups.get(b) or o.vertex_groups.new(name=b)).add([i], x / s, "REPLACE")
    if keys:
        o.shape_key_add(name="Basis")
        for name, pts in keys.items():
            k = o.shape_key_add(name=name)
            for i, p in enumerate(pts): k.data[i].co = p
    parts.append(o); return o

def loft(rings, mat, weights, caps=(True, True), smooth_=False, keys=None):
    n = len(rings[0]); verts = [v for r in rings for v in r]; faces = []
    for j in range(len(rings) - 1):
        for k in range(n): faces.append((j * n + k, j * n + (k + 1) % n, (j + 1) * n + (k + 1) % n, (j + 1) * n + k))
    if caps[0]: faces.append(tuple(range(n))[::-1])
    if caps[1]: faces.append(tuple(range((len(rings) - 1) * n, len(rings) * n)))
    return mesh(verts, faces, mat, weights, smooth_, keys)

def se(a, p=2.0):   # superelipse: p > 2 = retangulo de canto macio
    c, s = math.cos(a), math.sin(a)
    return math.copysign(abs(c) ** (2 / p), c), math.copysign(abs(s) ** (2 / p), s)

def tube(pts, radii, mat, weights, n=8, flat=1.0, smooth_=False, tip=True, up=Vector((0, 0, 1))):
    """Tubo por pontos; flat achata a secao; tip fecha com ponta arredondada."""
    pts = [Vector(p) for p in pts]; rings = []; n = max(3, round(n * N(1.25, 1, 0.55)))
    for i, c in enumerate(pts):
        d = (pts[min(i + 1, len(pts) - 1)] - pts[max(i - 1, 0)]).normalized()
        r_ = up if abs(d.dot(up)) < 0.95 else Vector((0, 1, 0))
        u = d.cross(r_).normalized(); v = u.cross(d).normalized()
        rings.append([c + u * math.cos(2 * math.pi * k / n) * radii[i] + v * math.sin(2 * math.pi * k / n) * radii[i] * flat for k in range(n)])
    return loft(rings, mat, weights, smooth_=smooth_)

def box(c, size, mat, w, bevel=0.01, rot=(0, 0, 0), seg=1):
    bpy.ops.mesh.primitive_cube_add(size=1, location=c, rotation=[math.radians(a) for a in rot]); o = bpy.context.object; o.scale = size
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    if LOD < 2: b = o.modifiers.new("b", "BEVEL"); b.width = bevel; b.segments = seg; bpy.ops.object.modifier_apply(modifier="b")
    vs, fs = [v.co.copy() for v in o.data.vertices], [tuple(p.vertices) for p in o.data.polygons]; bpy.data.objects.remove(o)
    return mesh(vs, fs, mat, w)

def ball(c, r, mat, w, seg=10, rings=7, smooth_=False, rot=None):
    r = Vector((r, r, r)) if isinstance(r, (int, float)) else Vector(r); c = Vector(c); R = rot or Matrix.Identity(3); seg = max(5, round(seg * N(1.3, 1, 0.6))); rings = max(4, round(rings * N(1.3, 1, 0.6)))
    return loft([[c + R @ Vector((math.cos(2 * math.pi * k / seg) * math.sin(t) * r.x, math.sin(2 * math.pi * k / seg) * math.sin(t) * r.y, -math.cos(t) * r.z)) for k in range(seg)]
                 for t in [math.pi * (0.06 + 0.88 * i / (rings - 1)) for i in range(rings)]], mat, w, smooth_=smooth_)

PARTS = {}
for LOD in LODS:
    parts = PARTS.setdefault(LOD, [])
    # ================= tronco e casaco =================
    SPINE = ["DEF-hips", "DEF-spine.001", "DEF-spine.002", "DEF-spine.003"]
    SPINE_Z = [J[b][0].z for b in SPINE] + [J["DEF-neck"][0].z]
    SH = {s: J[f"DEF-upper_arm.{s}"][0] for s in "LR"}
    def torso_w(v):
        t = smooth(SKIRT_PIVOT.z + 0.05, SKIRT_PIVOT.z - 0.04, v.z)
        if t > 0 and HIM:   # barra do moletom: cede um pouco com as coxas quando ele senta
            k = smooth(-0.05, 0.05, v.x); return {"DEF-hips": 1 - 0.55 * t, "DEF-thigh.R": 0.55 * t * k, "DEF-thigh.L": 0.55 * t * (1 - k)}
        if t > 0:
            g = (math.atan2(v.y / ELL, v.x) / (2 * math.pi) * SKIRT_N) % SKIRT_N; k = int(g) % SKIRT_N
            return {"DEF-hips": 1 - t, f"Skirt_{k}": t * (1 - g % 1), f"Skirt_{(k + 1) % SKIRT_N}": t * (g % 1)}
        w = {}
        for i in range(4):   # chapeu suave em volta de cada vertebra: dobra a cintura sem quina
            c = (SPINE_Z[i] + SPINE_Z[i + 1]) / 2; w[SPINE[i]] = max(0.0, 1 - abs(v.z - c) / 0.13) ** 1.5 + (1e-3 if i in (0, 3) else 0)
        s = smooth(0.10, 0.17, abs(v.x)) * smooth(0.95, 1.05, v.z)   # ombro do casaco acompanha a clavicula
        if s > 0:
            k = sum(w.values()); w = {b: x / k * (1 - 0.7 * s) for b, x in w.items()}; w[f"DEF-shoulder.{'L' if v.x < 0 else 'R'}"] = 0.7 * s
        return w
    TW = lambda i, v: torso_w(v)
    COAT = [(HEM_Z, 0.268), (0.36, 0.262), (0.44, 0.240), (0.53, 0.214), (0.61, 0.191), (0.66, 0.176), (0.705, 0.160), (0.735, 0.158),
            (0.78, 0.165), (0.85, 0.173), (0.92, 0.176), (0.99, 0.172), (1.04, 0.160), (1.08, 0.136), (1.115, 0.098), (1.14, 0.055)]
    if HIM: COAT = [(HEM_Z, 0.172), (0.53, 0.180), (0.56, 0.187), (0.61, 0.187), (0.66, 0.183), (0.705, 0.178), (0.78, 0.174)] + [q for q in COAT if q[0] > 0.8]
    def coat_p(a, z, grow=0.0):
        r = curve(COAT, z) + grow
        skirt = 0 if HIM else smooth(0.68, 0.40, z)
        r *= 1 + 0.030 * skirt * math.cos(6 * a + 0.6) + 0.010 * smooth(0.10, 0, abs(z - 0.72)) * math.cos(9 * a)   # pregas largas da saia, franzido do cinto
        cx, sy = se(a, 2.35); bust = 0.014 * smooth(0.10, 0.0, abs(z - 0.93)) * max(sy, 0)
        return Vector((cx * r, sy * r * ELL + bust - 0.008 * smooth(0.7, 1.0, z), z))
    def coat(zs, grow=0.0, n=N(28, 24, 14)): return [[coat_p(2 * math.pi * k / n + math.pi / n, z, grow) for k in range(n)] for z in zs]
    loft(coat([z for z, _ in COAT]), "Casaco", TW, caps=(False, True))
    if not HIM:
        loft(coat((0.60, 0.53, 0.44, 0.36, HEM_Z + 0.002), -0.014), "CasacoEscuro", TW, caps=(False, False))       # forro
        loft([*coat((HEM_Z + 0.024,), -0.004), *coat((HEM_Z + 0.022, HEM_Z - 0.006), 0.006), *coat((HEM_Z - 0.006,), -0.016), *coat((HEM_Z + 0.01,), -0.016)], "CasacoEscuro", TW, caps=(False, False))   # bainha dobrada
    def front(x, z, grow=0.0):   # ponto na frente do casaco
        a = math.pi / 2
        for _ in range(12):
            p = coat_p(a, z, grow); a += max(-0.3, min(0.3, (p.x - x) / max(curve(COAT, z), 0.05)))
        return coat_p(a, z, grow)
    if not HIM:
        # carcela: a frente direita passa por cima da esquerda (borda visivel do pescoco a barra)
        zs = [1.06, 0.99, 0.92, 0.85, 0.78, 0.735, 0.66, 0.61, 0.53, 0.44, 0.36, HEM_Z - 0.004]
        flap = [[front(x, z, g) for x, g in ((0.055, 0.001), (0.052, 0.009), (0.0, 0.010), (-0.034, 0.010), (-0.040, 0.001))] for z in zs]
        mesh([v for r in flap for v in r], [(j * 5 + k, j * 5 + k + 1, (j + 1) * 5 + k + 1, (j + 1) * 5 + k) for j in range(len(zs) - 1) for k in range(4)], "Casaco", TW)
    def disc(c, nrm, r, h, mat, w, n=N(14, 8, 5)):
        nrm = Vector(nrm).normalized(); u = nrm.cross(Vector((0, 0, 1))).normalized(); v = nrm.cross(u)
        ring = lambda rr, hh: [Vector(c) + (u * math.cos(2 * math.pi * k / n) + v * math.sin(2 * math.pi * k / n)) * rr + nrm * hh for k in range(n)]
        return loft([ring(r, -0.002), ring(r, h * 0.6), ring(r * 0.72, h)], mat, w)
    if not HIM:
        for i, z in enumerate((0.965, 0.845, 0.555, 0.435)):
            p = front(0.008, z, 0.010); disc(p, (0, 1, 0.12 if z < 0.6 else 0), 0.0165, 0.009, "BotaoTrocado" if i == 2 else "Botao", torso_w(Vector((0, p.y, z))))
        # gola aberta (por baixo do cachecol) e pala das costas
        for sx in (-1, 1):
            g = [front(sx * 0.018, 1.075, 0.012), front(sx * 0.115, 1.075, 0.016), front(sx * 0.125, 1.015, 0.018), front(sx * 0.075, 0.965, 0.016), front(sx * 0.030, 1.01, 0.014)]
            mesh(g + [p - Vector((0, 0.012, 0)) for p in g], [(0, 1, 2, 3, 4), (9, 8, 7, 6, 5)] + [(k, (k + 1) % 5, (k + 1) % 5 + 5, k + 5) for k in range(5)], "Casaco", TW)
            # bolso embutido: aba costurada, inclinada, com pesponto
            c = front(sx * 0.145, 0.545, 0.006); n_ = Vector((c.x * 0.9, c.y * 1.25, 0)).normalized(); t_ = Vector((-n_.y, n_.x, 0)) * sx
            q = [c + t_ * a * 0.042 + Vector((0, 0, b)) + n_ * o for o in (0.007, -0.012) for a, b in ((-1, 0.022), (1, 0.034), (1, 0.004), (-1, -0.010))]
            mesh(q, [(0, 1, 2, 3), (7, 6, 5, 4), (0, 4, 5, 1), (1, 5, 6, 2), (2, 6, 7, 3), (3, 7, 4, 0)], "CasacoEscuro", TW)
        # cinto com fivela e passadores
        BZ = 0.722
        loft([*coat((BZ - 0.024,), 0.002), *coat((BZ - 0.022, BZ + 0.022), 0.012), *coat((BZ + 0.024,), 0.002)], "Cinto", TW, caps=(False, False))
        bk = front(0.0, BZ, 0.018); SW = torso_w(Vector((0, 0, BZ)))
        for dx, dz, sx, sz in ((0, 0.024, 0.066, 0.010), (0, -0.024, 0.066, 0.010), (-0.029, 0, 0.010, 0.056), (0.029, 0, 0.010, 0.056), (0.008, 0, 0.040, 0.007)):
            box(bk + Vector((dx, 0.002, dz)), (sx, 0.010, sz), "Metal", SW, bevel=0.002)
        for x in (-0.088, 0.088): box(front(x, BZ, 0.012), (0.013, 0.012, 0.060), "Casaco", SW, bevel=0.003, rot=(0, 0, -34 if x > 0 else 34))

    if HIM:   # moletom: barra canelada, bolso canguru, gola com capuz caido e cordoes de tamanhos diferentes (assimetria dele)
        loft([*coat((HEM_Z + 0.050,), -0.002), *coat((HEM_Z + 0.046, HEM_Z + 0.004), 0.007), *coat((HEM_Z - 0.004,), -0.004), *coat((HEM_Z,), -0.030)], "CasacoEscuro", TW, caps=(False, False))
        loft([[Vector((se(2 * math.pi * k / 16, 2.4)[0] * x, se(2 * math.pi * k / 16, 2.4)[1] * y - 0.004, z)) for k in range(16)] for z, x, y in ((0.60, 0.150, 0.110), (0.53, 0.148, 0.108), (0.485, 0.120, 0.090), (0.470, 0.060, 0.060))], "Calca", TW)
        px = [(-0.112, 0.60), (-0.112, 0.655), (-0.066, 0.715), (0.066, 0.715), (0.112, 0.655), (0.112, 0.60)]
        g = [front(x, z, o) for o in (0.013, -0.006) for x, z in px]; mid = [front(0, z, 0.013) for z in (0.60, 0.715)]
        mesh(g + mid, [(0, 1, 2, 13, 12), (12, 13, 3, 4, 5), *[(k, (k + 1) % 6, (k + 1) % 6 + 6, k + 6) for k in range(6)]], "CasacoEscuro", TW)
        NW = lambda i, v: {"DEF-spine.003": 0.75, "DEF-neck": 0.25}
        loft([[Vector((math.cos(2 * math.pi * k / 18) * rr, math.sin(2 * math.pi * k / 18) * rr * 0.92 - 0.006, z + 0.012 * -math.sin(2 * math.pi * k / 18))) for k in range(18)] for z, rr in ((1.055, 0.142), (1.090, 0.146), (1.128, 0.128), (1.134, 0.106), (1.095, 0.088))], "Casaco", NW, caps=(False, False))
        ball((0, -0.142, 1.060), (0.128, 0.062, 0.078), "Casaco", NW, 14, 9); ball((0, -0.118, 1.098), (0.088, 0.052, 0.040), "CasacoEscuro", NW, 12, 7)
        for x, z1 in ((-0.034, 0.925), (0.036, 0.975)):
            pts = [front(x, lerp(1.075, z1, k / 5), 0.010) for k in range(6)]; tube(pts, [0.0052] * 6, "Cordao", TW, n=6); ball(pts[-1], (0.0085, 0.0085, 0.013), "Cordao", TW, 6, 5)

    # ================= mangas, punhos, remendo =================
    def limb_w(bones, joints, blend=0.055):
        """Peso ao longo de juntas em fila (projecao no eixo), com mistura larga: a dobra nao estrangula."""
        def f(i, v):
            w = {}
            for k, b in enumerate(bones):
                a, c = joints[k], joints[k + 1]; d = (c - a); L = d.length; s = (v - a).dot(d) / L
                lo = smooth(-blend, blend, s) if k > 0 else 1.0
                nxt = 1.0
                if k + 1 < len(bones): d2 = joints[k + 2] - c; nxt = 1 - smooth(-blend, blend, (v - c).dot(d2.normalized()))
                w[b] = max(lo * nxt, 0.0)
            return w
        return f
    HAND_BONES = ("index", "middle", "ring", "pinky")
    for s, sx in (("L", -1), ("R", 1)):
        ua, el, wr = J[f"DEF-upper_arm.{s}"][0], J[f"DEF-forearm.{s}"][0], J[f"DEF-forearm.{s}"][1]
        aw = limb_w([f"DEF-upper_arm.{s}", f"DEF-forearm.{s}"], [ua, el, wr])
        def arm_w(i, v, aw=aw, s=s, ua=ua):
            w = aw(i, v); t = 0.55 * (1 - smooth(-0.045, 0.045, abs(v.x) - abs(ua.x)))   # raiz da manga segue a clavicula: ombro nao descola
            w = {b: x * (1 - t) for b, x in w.items()}; w[f"DEF-shoulder.{s}"] = t; return w
        L = abs(wr.x - ua.x)
        #  distancia do ombro, raio, quanto a dobra pende pro lado de dentro do cotovelo
        prof = [(-0.055, 0.050), (-0.025, 0.064), (0.012, 0.068), (0.06, 0.066), (0.115, 0.061), (0.150, 0.063), (0.172, 0.055), (0.194, 0.062), (0.214, 0.054), (0.236, 0.061), (0.29, 0.060), (0.335, 0.064), (0.362, 0.066)]
        def ring(d, r, n=N(16, 12, 7), ax=ua, sx=sx):
            c = ua.lerp(wr, d / L)
            out = []
            for k in range(n):
                a = 2 * math.pi * k / n; cy, cz = se(a, 2.2)
                fold = 1 + 0.05 * math.sin(d * 145) * max(cy, 0) * smooth(0.10, 0.0, abs(d - 0.194))   # rugas largas do lado de dentro do cotovelo
                out.append(c + Vector((0, cy * r * fold, cz * r)))
            return out
        loft([ring(d, r) for d, r in (prof if LOD < 2 else prof[::2])], "Casaco", arm_w)
        cz = 0.330   # punho virado, com espessura
        loft([ring(cz, 0.066), ring(cz + 0.002, 0.074), ring(cz + 0.045, 0.077), ring(cz + 0.046, 0.066), ring(cz + 0.030, 0.055)], "Casaco", arm_w, caps=(False, False))
        if LOD < 2: loft([ring(cz + 0.0385, 0.0772), ring(cz + 0.040, 0.0785), ring(cz + 0.0435, 0.0785), ring(cz + 0.045, 0.0772)], "CasacoEscuro", arm_w, caps=(False, False))   # pesponto
        if LOD < 2: loft([ring(-0.004, 0.0665), ring(-0.002, 0.0715), ring(0.006, 0.0715), ring(0.008, 0.0670)], "CasacoEscuro", arm_w, caps=(False, False))                 # costura do ombro
        if s == "L" and HIM: disc(el + Vector((0, -0.060, 0)), (0, -1, 0), 0.034, 0.008, "CasacoEscuro", arm_w)   # remendo do cotovelo (detalhe vivido)
        if s == "L" and not HIM:   # remendo do cotovelo esquerdo dela: pontos de linha vermelha (identidade)
            path = [el + Vector((lerp(0.035, -0.045, t), -0.061 + 0.006 * math.cos(t * 6), lerp(0.030, -0.022, t))) for t in [k / 6 for k in range(7)]]
            tube(path, [0.0032] * 7, "Linha", arm_w, n=5)
            for k in range(1, 7, 1):
                p = path[k]; tube([p + Vector((0.006, 0.002, 0.019)), p + Vector((0, -0.0035, 0)), p + Vector((-0.006, 0.002, -0.019))], [0.003, 0.0034, 0.003], "Linha", arm_w, n=5)
        # ---------- mao: palma + quatro dedos + polegar opositor ----------
        H = f"DEF-hand.{s}"; F = {f: [J[f"DEF-f_{f}.0{i}.{s}"] for i in (1, 2, 3)] for f in HAND_BONES}
        X = Vector((sx, 0, 0)); kn = F["middle"][0][0]
        def palm(x, hw, ht, dy=0.0, dz=0.0, n=N(18, 12, 6), y0=wr.y): return [Vector((sx * x, y0 + dy + se(2 * math.pi * k / n, 2.6)[0] * hw, kn.z + dz + se(2 * math.pi * k / n, 2.6)[1] * ht)) for k in range(n)]
        w0 = abs(wr.x)
        def palm_w(i, v, w0=w0, s=s):
            t = smooth(w0 + 0.03, w0 - 0.03, abs(v.x)); w = {H: 1 - t, f"DEF-forearm.{s}": t}
            f = smooth(w0 + 0.070, w0 + 0.095, abs(v.x)) * 0.35
            near = min(HAND_BONES, key=lambda q: abs(F[q][0][0].y - v.y)); w[H] -= f * w[H]; w[f"DEF-f_{near}.01.{s}"] = f; return w
        loft([palm(w0 - 0.045, 0.026, 0.024), palm(w0 - 0.005, 0.027, 0.0225), palm(w0 + 0.022, 0.034, 0.0215, 0.002, -0.001), palm(w0 + 0.050, 0.042, 0.0205, 0.001, -0.002), palm(w0 + 0.076, 0.0425, 0.0165, -0.003), palm(w0 + 0.090, 0.039, 0.0125, -0.005), palm(w0 + 0.099, 0.030, 0.007, -0.006)], "Pele", palm_w, smooth_=True)
        size = {"index": 0.0118, "middle": 0.0124, "ring": 0.0118, "pinky": 0.0104}
        for f in HAND_BONES:
            (a, b), (_, c), (_, d) = F[f]; r = size[f]; ext = {"index": 0.004, "middle": 0.008, "ring": 0.004, "pinky": -0.001}[f]
            d = d + (d - c).normalized() * ext; fw = limb_w([f"DEF-f_{f}.0{i}.{s}" for i in (1, 2, 3)], [a, b, c, d], blend=0.009)
            pts = [a - X * 0.020, a, a.lerp(b, 0.55), b, b.lerp(c, 0.55), c, c.lerp(d, 0.5), c.lerp(d, 0.82), d]
            rr = [r * 0.95, r * 1.02, r * 0.98, r * 1.03, r * 0.97, r * 1.0, r * 0.95, r * 0.78, r * 0.36]
            def finger_w(i, v, fw=fw, a=a, f=f): 
                t = smooth(0.004, -0.014, (v - a).dot(X)); w = {q: x * (1 - t) for q, x in fw(i, v).items()}; w[H] = t; return w
            cut = lambda q: q if LOD < 2 else [q[i] for i in (0, 3, 5, 8)]; tube(cut(pts), cut(rr), "Pele", finger_w, n=N(10, 7, 8), smooth_=True)
        T = [J[f"DEF-thumb.0{i}.{s}"] for i in (1, 2, 3)]; a, b, c, d = T[0][0], T[0][1], T[1][1], T[2][1]
        tw = limb_w([f"DEF-thumb.0{i}.{s}" for i in (1, 2, 3)], [a, b, c, d], blend=0.011)
        def thumb_w(i, v, tw=tw, a=a, b=b):
            t = smooth(0.018, -0.012, (v - a).dot((b - a).normalized())); w = {q: x * (1 - t) for q, x in tw(i, v).items()}; w[H] = t; return w
        root = a.lerp(Vector((sx * (w0 + 0.018), wr.y + 0.004, kn.z - 0.004)), 0.8)
        tube([root, a, a.lerp(b, 0.6), b, b.lerp(c, 0.5), c, c.lerp(d, 0.45), c.lerp(d, 0.75), c.lerp(d, 0.92)], [0.0185, 0.0185, 0.0165, 0.0142, 0.0132, 0.0134, 0.0126, 0.0098, 0.0045], "Pele", thumb_w, n=N(10, 7, 8), smooth_=True)

    # ================= pernas e botinhas =================
    for s, sx in (("L", -1), ("R", 1)):
        th, kn_, an, ft, toe = J[f"DEF-thigh.{s}"][0], J[f"DEF-shin.{s}"][0], J[f"DEF-shin.{s}"][1], J[f"DEF-foot.{s}"][1], J[f"DEF-toe.{s}"][1]
        lw = limb_w([f"DEF-thigh.{s}", f"DEF-shin.{s}"], [th, kn_, an], blend=0.06)
        def leg(z, r, ry=1.0, dy=0.0, n=N(16, 12, 7), th=th, kn_=kn_, an=an):
            c = th.lerp(kn_, (th.z - z) / (th.z - kn_.z)) if z > kn_.z else kn_.lerp(an, (kn_.z - z) / (kn_.z - an.z))
            return [c + Vector((se(2 * math.pi * k / n, 2.3)[0] * r, se(2 * math.pi * k / n, 2.3)[1] * r * ry + dy, 0)) for k in range(n)]
        loft([leg(z, r, ry, dy) for z, r, ry, dy in ((0.60, 0.074, 1, 0), (0.52, 0.076, 1, 0), (0.44, 0.071, 1, 0), (0.392, 0.068, 1.03, 0.002), (0.366, 0.063, 1, 0.004), (0.342, 0.067, 1.06, 0.004), (0.318, 0.061, 1, 0.002), (0.27, 0.061, 1.02, -0.002), (0.21, 0.064, 1.02, 0))], "Calca", lw)
        SHN = {f"DEF-shin.{s}": 1.0}
        loft([leg(0.236, 0.064), leg(0.234, 0.072), leg(0.198, 0.074), leg(0.194, 0.062)], "CalcaBarra", SHN, caps=(False, False))   # barra dobrada
        FT, TO = f"DEF-foot.{s}", f"DEF-toe.{s}"
        def boot_w(i, v, ft=ft, s=s):
            t = smooth(0.11, 0.075, v.z) if v.y < 0.05 else 1.0; o = smooth(ft.y - 0.035, ft.y + 0.035, v.y) * (v.z < 0.13)
            return {f"DEF-shin.{s}": 1 - t, FT: t * (1 - o), TO: t * o}
        x0 = th.x + sx * 0.004
        # cano: do peito do pe pra cima
        loft([[Vector((x0 + se(2 * math.pi * k / 12, 2.3)[0] * r, y + se(2 * math.pi * k / 12, 2.3)[1] * ry, z)) for k in range(12)]
              for z, r, ry, y in ((0.045, 0.056, 0.068, -0.024), (0.085, 0.057, 0.066, -0.024), (0.115, 0.058, 0.062, -0.028), (0.150, 0.063, 0.065, -0.026), (0.205, 0.067, 0.068, -0.020), (0.212, 0.060, 0.061, -0.020))], "Bota", boot_w)
        # pe: secoes do calcanhar ao bico, fundo reto
        def foot(y, hw, h, z0=0.020, n=N(14, 10, 7)):
            out = []
            for k in range(n):
                a = 2 * math.pi * k / n; c, q = se(a, 2.5); out.append(Vector((x0 + c * hw, y, z0 + max(0.0, (q + 1) / 2) * h)))
            return out
        loft([foot(-0.095, 0.034, 0.070), foot(-0.085, 0.050, 0.085), foot(-0.03, 0.055, 0.098), foot(0.03, 0.057, 0.090), foot(0.075, 0.062, 0.076), foot(0.12, 0.063, 0.068), foot(0.155, 0.055, 0.056), foot(0.176, 0.036, 0.038)], "Bota", boot_w)
        sole = lambda z, g: [Vector((x0 + x * (1 + g), y * (1 + g), z)) for x, y in ((-0.036, -0.100), (0.036, -0.100), (0.055, -0.08), (0.056, 0.0), (0.066, 0.08), (0.066, 0.12), (0.052, 0.165), (0.026, 0.186), (-0.026, 0.186), (-0.052, 0.165), (-0.066, 0.12), (-0.066, 0.08), (-0.056, 0.0), (-0.055, -0.08))]
        loft([sole(0.0, -0.02), sole(0.004, 0.03), sole(0.022, 0.03), sole(0.026, -0.05)], "Sola", boot_w)
        for z, y in ((0.118, 0.040), (0.138, 0.043)) if LOD < 2 else (): box((x0, y, z), (0.050, 0.010, 0.008), "Cinto", lambda i, v: boot_w(0, Vector((0, -0.02, v.z))), bevel=0.002, rot=(-20, 0, 0))   # cadarco

    # ================= cabeca =================
    HEAD = {"DEF-head": 1.0}
    CHIN, TOPH = 1.148, 0.507
    HC = Vector((0, -0.004, 1.402)); HR = Vector((0.225, 0.212, 0.2535))
    HP = [(0.0, 0.040, 0.095, 0.0), (0.03, 0.085, 0.130, 0.025), (0.09, 0.130, 0.160, 0.065), (0.17, 0.168, 0.182, 0.105), (0.27, 0.196, 0.197, 0.145), (0.38, 0.214, 0.205, 0.180), (0.50, 0.222, 0.207, 0.203),
          (0.62, 0.220, 0.202, 0.208), (0.74, 0.204, 0.185, 0.198), (0.85, 0.166, 0.148, 0.165), (0.94, 0.108, 0.096, 0.110), (1.0, 0.035, 0.030, 0.035)]
    def head_p(a, t):
        w, f, b = (cubic(HP, i, t) for i in (1, 2, 3)); c, s = se(a, 2.25)
        return Vector((c * w, s * (f if s > 0 else b) - 0.004, CHIN + t * TOPH))
    NS = N(60, 36, 20)
    ts = [0, 0.015, 0.03, 0.06, 0.09, 0.13, 0.17, 0.22, 0.27, 0.325, 0.38, 0.44, 0.50, 0.56, 0.62, 0.68, 0.74, 0.80, 0.85, 0.90, 0.94, 0.975, 1.0]
    if LOD == 0: ts = sorted(ts + [(a + b) / 2 for a, b in zip(ts, ts[1:])])
    if LOD == 2: ts = ts[::2]
    hrings = [[head_p(2 * math.pi * k / NS, t) for k in range(NS)] for t in ts]
    skull = loft(hrings, "Pele", HEAD, smooth_=True)
    bvh = BVHTree.FromPolygons([v.co.copy() for v in skull.data.vertices], [tuple(p.vertices) for p in skull.data.polygons])
    def face(x, z, off=0.0):
        p, n, _, _ = bvh.ray_cast(Vector((x, 1.0, z)), Vector((0, -1, 0)))
        n = Vector((p.x / 0.222 ** 2, (p.y + 0.004) / 0.207 ** 2, (p.z - 1.40) / 0.30 ** 2)).normalized()   # normal lisa: relevo nao treme com a faceta
        return p + n * off
    loft([[Vector((math.cos(2 * math.pi * k / 10) * r, -0.004 + math.sin(2 * math.pi * k / 10) * r, z)) for k in range(10)] for z, r in ((1.08, 0.062), (1.20, 0.058))], "Pele", lambda i, v: {"DEF-neck": 1.0} if v.z < 1.12 else {"DEF-neck": 0.4, "DEF-head": 0.6}, smooth_=True)
    # orelhas: concha com a borda e o fundo mais escuro
    for sx in (-1, 1):
        o = Vector((sx * 0.213, -0.005, 1.318))
        def ear(k_, x, n=N(18, 10, 6)): return [o + Vector((sx * (x + 0.010 * math.sin(2 * math.pi * k / n)), math.cos(2 * math.pi * k / n) * 0.034 * k_ - 0.012 * k_, math.sin(2 * math.pi * k / n) * 0.047 * k_ - (0.006 if math.sin(2 * math.pi * k / n) < 0 else 0) * k_)) for k in range(n)]
        loft([ear(0.75, -0.015), ear(1.0, 0.012), ear(0.98, 0.028), ear(0.70, 0.030), ear(0.55, 0.027 if HIM else 0.018)], "Pele", HEAD, smooth_=True)
        if not HIM: loft([ear(0.62, 0.019), ear(0.30, 0.0205)], "PeleSombra", HEAD)

    # ================= rosto: tudo que mexe nasce com shape key =================
    EYE_X, EYE_Z, ERX, ERZ = 0.090, 1.318, 0.0200, 0.0330
    EYES = {}
    def patch(nu, nv): return [(j * nu + i, j * nu + i + 1, (j + 1) * nu + i + 1, (j + 1) * nu + i) for j in range(nv - 1) for i in range(nu - 1)]
    def blink_line(u): return -0.42 + 0.22 * u * u       # olho fechado: arco pra baixo
    def happy_line(u): return 0.22 - 0.62 * u * u         # sorrindo: arco pra cima
    for s, sx in (("L", -1), ("R", 1)):
        E = {f"Face_Olho.{s}": 1.0}; c = face(sx * EYE_X, EYE_Z); EYES[s] = c
        P = lambda u, v, off, sx=sx: face(sx * EYE_X + u * ERX, EYE_Z + v * ERZ, off)     # u = lado +x
        k_blink, k_happy, k_half, k_sad, k_wide = f"Piscar_{s}", "OlhosFelizes", "Semicerrar", "OlhosTristes", "OlhosAbertos"
        def disk(scale, h, mat, n=N(32, 18, 10), dv=0.0):
            def pts(fn): return [fn(r * scale * math.cos(2 * math.pi * k / n), r * scale * math.sin(2 * math.pi * k / n) + dv, r) for r in (1.0, 0.86, 0.45, 0.02) for k in range(n)]
            dome = lambda r: h * (1 - (r * 0.98) ** 2) ** 0.5 + 0.0006
            shut = lambda line: (lambda u, v, r: P(u * 0.9, line(u) + (v - line(u)) * 0.10, -0.004))
            keys = {k_blink: pts(shut(blink_line)), k_happy: pts(shut(happy_line)), k_half: pts(lambda u, v, r: P(u, max(v, -0.80 + 0.1 * u * u) if v < 0 else v, dome(r))),
                    k_wide: pts(lambda u, v, r: P(u * 1.14, v * 1.16 + 0.05, dome(r)))}
            base = pts(lambda u, v, r: P(u, v, dome(r)))
            rings = [base[i * n:(i + 1) * n] for i in range(4)]
            loft(rings, mat, E, caps=(False, True), smooth_=True, keys=keys)
        disk(1.0, 0.0020, "Iris"); disk(0.70, 0.0030, "Olho", dv=-0.02)
        # palpebra de cima (pele) e linha dos cilios na borda dela
        NU, NV = N(19, 11, 7), N(9, 6, 4); us = [lerp(-1.18, 1.18, i / (NU - 1)) for i in range(NU)]
        top = lambda u: 1.02 * math.sqrt(max(0.0, 1 - (u / 1.2) ** 2)) + 0.03
        cover = lambda u: 0.0040 * max(0.0, 1 - (u / 1.19) ** 2) + 0.0008
        def lid(line): return [P(u, lerp(top(u) + 0.10, max(min(line(u), top(u)), -1.0), j / (NV - 1)), lerp(0.0002, cover(u), min(1, j / 2)) if j else -0.0006) for j in range(NV) for u in us]
        rest = [P(u, top(u) + 0.06, -0.003) for j in range(NV) for u in us]
        half = lambda u: 0.36 + 0.02 * u; sad = lambda u, sx=sx: 0.52 - 0.34 * u * sx
        mesh(rest, patch(NU, NV), "PalpebraPele", E, True, {k_blink: lid(blink_line), k_happy: lid(happy_line), k_half: lid(half), k_sad: lid(sad)})
        NL = N(19, 11, 7)
        def lash(line, r=0.0036, off=None):
            out = []
            for u in [lerp(-1.12, 1.12, i / (NL - 1)) for i in range(NL)]:
                w_ = r * (0.45 + 0.55 * (1 - abs(u / 1.12) ** 3)); q = P(u, line(u), (cover(u) if off is None else off) + 0.0006)
                out += [q + Vector((0, 0, w_)), q + Vector((0, w_ * 0.8, 0)), q - Vector((0, 0, w_))]
            return out
        lb = lash(lambda u: 0.98 * math.sqrt(max(0.0, 1 - (u / 1.13) ** 2)), 0.0026, 0.0012)
        mesh(lb, patch(3, NL), "Olho", E, True, {k_blink: lash(blink_line, 0.0046), k_happy: lash(happy_line, 0.0050), k_half: lash(half), k_sad: lash(sad),
             k_wide: lash(lambda u: 0.98 * 1.16 * math.sqrt(max(0.0, 1 - (u / 1.2) ** 2)) + 0.05, 0.0026, 0.0012)})
        # sobrancelha: barra em relevo, da ponta de dentro (0) pra fora (1)
        up = 0.007 if s == "L" else 0.0       # a esquerda dela um tiquinho mais alta (identidade)
        def brow(inner=0.0, outer=0.0, arch=0.012, close=0.0, lift=0.0):
            out = []
            for i in range(7):
                t = i / 6; x = sx * (lerp(0.062 - close, 0.124 - close * 0.3, t)); z = EYE_Z + 0.062 + up + lift + lerp(inner, outer, t) + arch * math.sin(math.pi * (0.15 + 0.75 * t))
                w_ = 0.0066 * (0.75 + 0.35 * math.sin(math.pi * min(t * 1.3, 1))) * (1 - 0.55 * t ** 3); q = face(x, z, 0.0008); n = (q - HC).normalized()
                out += [q + Vector((0, 0, w_)), q + n * 0.0045 + Vector((0, 0, w_ * 0.4)), q + n * 0.0045 - Vector((0, 0, w_ * 0.5)), q - Vector((0, 0, w_))]
            return out
        b0 = brow(); fcs = patch(4, 7) + [(0, 1, 2, 3), (27, 26, 25, 24)]
        keys = {"SobrCima": brow(lift=0.017, arch=0.017), "SobrTriste": brow(inner=0.015, outer=-0.010, arch=0.004, close=0.004), "SobrFranzir": brow(inner=-0.013, outer=0.004, arch=0.007, close=0.008)}
        keys["SobrUma"] = brow(lift=0.019, arch=0.018) if s == "L" else brow(inner=-0.004, lift=-0.003)
        mesh(b0, fcs, "Cabelo", HEAD, False, keys)
        # bochecha e sardas: manchas coladas na pele
        def dab(x, z, rx, rz, mat, off, n=8, lift=0.0):
            n = max(4, round(n * N(1.5, 1, 0.6)))
            ring = lambda dz: [face(x + math.cos(2 * math.pi * k / n) * rx, z + dz + math.sin(2 * math.pi * k / n) * rz, off * 0.7) for k in range(n)] + [face(x, z + dz, off)]
            return mesh(ring(0), [(k, (k + 1) % n, n) for k in range(n)], mat, HEAD, True, {"BochechaCima": ring(0.007)})
        dab(sx * 0.128, 1.262, 0.030, 0.019, "Bochecha", 0.0022, 14)
        for dx, dz, r in () if HIM else ((0.072, 1.283, 0.0034), (0.090, 1.275, 0.0042), (0.107, 1.285, 0.0036), (0.122, 1.274, 0.0040), (0.098, 1.262, 0.0034), (0.138, 1.286, 0.0032)):
            jit = 0.004 if s == "L" else 0.0; dab(sx * (dx + jit), dz - jit * 0.7, r, r, "Sarda", 0.0040, 6)
    # nariz: cunha pequena, de ponta virada pra cima, como na folha
    nz = [face(0, 1.316, 0.0005), face(0.020, 1.258, 0.0005), face(-0.020, 1.258, 0.0005), face(0, 1.262, 0.031), face(0.008, 1.284, 0.011), face(-0.008, 1.284, 0.011), face(0, 1.247, 0.004)]
    mesh(nz, [(0, 5, 4), (4, 5, 3), (0, 4, 1), (0, 2, 5), (4, 3, 1), (5, 2, 3), (1, 3, 6), (2, 6, 3)], "PalpebraPele", HEAD)
    for x, z in ((0.0145, 1.285), (-0.016, 1.281)): mesh([face(x + math.cos(a) * 0.003, z + math.sin(a) * 0.003, 0.0045) for a in [k * math.pi / 3 for k in range(6)]], [(0, 1, 2, 3, 4, 5)], "PeleSombra" if HIM else "Sarda", HEAD)
    # boca: contorno em relevo + interior + lingua. Fechada, os tres se achatam na mesma linha.
    MZ, MU = 1.205, N(25, 13, 9)
    def mouth(width=0.033, smile=0.010, up=0.0, down=0.0, skew=0.0035, dz=0.0):
        U, D = [], []
        for i in range(MU):
            u = lerp(-1, 1, i / (MU - 1)); x = u * width + 0.004; z = MZ + dz + smile * u * u - skew * u; e = math.sqrt(max(0, 1 - u * u)) ** 0.8
            U.append((x, z + up * e)); D.append((x, z - down * e))
        return U, D
    def lips(**k):
        U, D = mouth(**k); loop = U + D[::-1]; out = []; m = len(loop); c = (sum(p[0] for p in loop) / m, sum(p[1] for p in loop) / m); r = 0.0038
        for i, (x, z) in enumerate(loop):
            side = 1 if i < MU else -1; t = abs(lerp(-1, 1, (i if i < MU else m - 1 - i) / (MU - 1))); w_ = r * (1 - 0.45 * t ** 4)
            out += [face(x, z + side * w_, 0.0006), face(x, z + side * w_ * 0.2, 0.0034), face(x, z - side * w_ * 0.6, 0.0010)]
        return out
    def inside(**k): U, D = mouth(**k); return [face(x, z, 0.0012) for x, z in U + D]
    def tongue(on, **k):
        U, D = mouth(**k); out = []
        for i in range(MU):
            u = lerp(-0.62, 0.62, i / (MU - 1)); j = lerp(0, MU - 1, (u + 1) / 2); a = D[int(j)]; h = max(U[int(j)][1] - a[1], 0) * 0.42 * math.sqrt(1 - (u / 0.64) ** 2)
            out += [face(a[0], a[1], 0.0016 if on else -0.002), face(a[0], a[1] + h, 0.0016 if on else -0.002)]
        return out
    SHAPES = {"BocaSorriso": dict(width=0.043, smile=0.019), "BocaRiso": dict(width=0.044, smile=0.017, down=0.024, up=0.001, dz=0.002), "BocaTriste": dict(width=0.027, smile=-0.011, dz=0.002, skew=0.001),
              "BocaAberta": dict(width=0.017, smile=0.0, up=0.013, down=0.017, skew=0.0), "BocaFala": dict(width=0.025, smile=0.004, up=0.003, down=0.012, skew=0.001), "BocaApertada": dict(width=0.021, smile=0.001, skew=0.004)}
    m2 = 2 * MU
    mesh(lips(), [(i * 3 + q, ((i + 1) % m2) * 3 + q, ((i + 1) % m2) * 3 + q + 1, i * 3 + q + 1) for i in range(m2) for q in range(2)], "Boca", HEAD, True, {k: lips(**v) for k, v in SHAPES.items()})
    mesh(inside(), [(i, i + 1, MU + i + 1, MU + i) for i in range(MU - 1)], "BocaDentro", HEAD, True, {k: inside(**v) for k, v in SHAPES.items()})
    mesh(tongue(False), [(2 * i, 2 * i + 2, 2 * i + 3, 2 * i + 1) for i in range(MU - 1)], "Lingua", HEAD, True, {k: tongue("down" in v, **v) for k, v in SHAPES.items()})

    if HIM:
        # ================= bone, cachos e oculos: tudo preso na cabeca, sem mola, entao o que nao cruza aqui nao cruza em pose nenhuma =================
        SPRINGS = {}; m0_ = len(parts)
        def edge(p): return p.z - (HC.z + 0.058) - 0.13 * (p.y - HC.y)      # altura sobre a borda do bone (sobe na testa, desce na nuca)
        def skin(d): return bvh.ray_cast(HC, d)[0]
        def dirv(a, e): a, e = math.radians(a), math.radians(e); return Vector((math.sin(a) * math.cos(e), math.cos(a) * math.cos(e), math.sin(e)))
        def at(a, h, k=1.0):    # ponto do cranio (x k) no azimute a, na altura h da borda
            lo, hi = -75.0, 85.0
            for _ in range(24):
                e = (lo + hi) / 2; q = HC + (skin(dirv(a, e)) - HC) * k; lo, hi = (e, hi) if edge(q) < h else (lo, e)
            return q, lo
        def cap_p(a, s, k):
            e = lerp(at(a, 0, k)[1], 90, s); return HC + (skin(dirv(a, e)) - HC) * k + Vector((0, 0, 0.020 * smooth(0, 1, s)))
        CIN, COUT, CS = 1.080, 1.135, N(36, 28, 20)
        ring = lambda s, k: [cap_p(360 * q / CS, s, k) for q in range(CS)]
        loft([ring(0.30, CIN), ring(0.0, CIN), ring(0.0, COUT)] + [ring(s, COUT) for s in ((0.10, 0.24, 0.40, 0.56, 0.72, 0.86, 0.96) if LOD < 2 else (0.25, 0.55, 0.85))], "Bone", HEAD, caps=(False, True))
        loft([ring(0.0, COUT + 0.001), ring(0.005, COUT + 0.016), ring(0.075, COUT + 0.014), ring(0.085, COUT)], "BoneEscuro", HEAD, caps=(False, False))
        ball(cap_p(0, 1.0, COUT), (0.016, 0.016, 0.009), "BoneEscuro", HEAD, 8, 5)
        # aba: sai da borda da frente, curva pros lados
        BU, BV = N(17, 11, 7), 5; top_, bot = [], []
        for v in range(BV):
            for u in range(BU):
                q = lerp(-1, 1, u / (BU - 1)); f = v / (BV - 1); b = cap_p(q * 56, 0.03, 1.10)
                g_ = math.sqrt(max(0.0, 1 - q * q)); b += Vector((0, 0.150 * f * g_, (-0.030 * f - 0.050 * q * q) * f * g_)); top_.append(b); bot.append(b - Vector((0, 0, 0.010)))
        nb = len(top_); per = [*range(BU), *[BU * k + BU - 1 for k in range(1, BV)], *[BU * (BV - 1) + k for k in range(BU - 2, -1, -1)], *[BU * k for k in range(BV - 2, 0, -1)]]
        mesh(top_ + bot, patch(BU, BV) + [tuple(i + nb for i in q[::-1]) for q in patch(BU, BV)] + [(per[k], per[(k + 1) % len(per)], per[(k + 1) % len(per)] + nb, per[k] + nb) for k in range(len(per))], "BoneEscuro", HEAD)
        # patinha bordada (marca unica)
        pc = cap_p(0, 0.27, COUT); po = (cap_p(0, 0.27, COUT + 0.1) - pc).normalized(); pu = Vector((1, 0, 0)); pv = po.cross(pu).normalized(); PR = Matrix((pu, pv, po)).transposed()
        pv = pv if pv.z > 0 else -pv
        ball(pc - pv * 0.010, (0.026, 0.021, 0.007), "Bordado", HEAD, 10, 5, rot=PR)
        for x, y in ((-0.031, 0.013), (-0.012, 0.027), (0.012, 0.027), (0.031, 0.013)):
            c = pc + pu * x + pv * y; d = (c - HC).normalized(); s_ = bvh.ray_cast(HC, d)[0]; ball(HC + (s_ - HC) * COUT + Vector((0, 0, 0.020 * smooth(0, 1, 0.27 + y * 3))), (0.0095, 0.012, 0.007), "Bordado", HEAD, 8, 5, rot=PR)
        CAPO = parts[m0_:]; m1_ = len(parts)
        # couro do cabelo por baixo dos cachos
        CN = N(48, 40, 24); ct = [0.20, 0.27, 0.34, 0.40, 0.46, 0.52, 0.58, 0.64, 0.70, 0.76]
        cv = [HC + (head_p(2 * math.pi * k / CN, t) - HC) * N(1.035, 1.035, 1.010) for t in ct for k in range(CN)]; cf = []
        for j in range(len(ct) - 1):
            for k in range(CN):
                q = (j * CN + k, j * CN + (k + 1) % CN, (j + 1) * CN + (k + 1) % CN, (j + 1) * CN + k); m_ = sum((cv[i] for i in q), Vector()) / 4
                if m_.y < -0.03 or edge(m_) > -0.075 and m_.y < 0.055 or edge(m_) > -0.012: cf.append(q)
        mesh(cv, cf, "CabeloB", HEAD)
        def tame(v):   # perto da borda o cacho achata e entra por baixo do bone; so ganha volume abaixo dela
            q = v - HC; k = lerp(N(1.050, 1.035, 1.015), 1.6, smooth(N(-0.010, -0.034, -0.050), N(-0.075, -0.095, -0.120), edge(v))); return HC + q * min(1.0, k * (skin(q.normalized()) - HC).length / q.length)
        def ringlet(a, h0, ln, R, r_, mat, ph, turns=1.6):
            n = N(22, 13, 6); pts = []
            for i in range(n):
                f = i / (n - 1); c, _ = at(a, h0 - ln * f); o = Vector((c.x, c.y - HC.y, 0)).normalized(); s_ = Vector((-o.y, o.x, 0)); w = ph + f * turns * 2 * math.pi
                pts.append(c + o * (R * 1.25 + 0.010 * math.sin(math.pi * f) + R * math.sin(w)) + s_ * R * math.cos(w))
            o_ = tube(pts, [r_ * (0.75 + 0.35 * math.sin(math.pi * min(1, 0.15 + 0.8 * i / (n - 1)))) for i in range(n)], mat, HEAD, n=N(7, 6, 7), smooth_=True)
            for v in o_.data.vertices: v.co = tame(v.co)
        TN = ("Cabelo", "CabeloC", "CabeloB", "Cabelo", "CabeloC")
        for k in range(15):     # camada de cima, da costeleta de um lado a do outro
            a = 74 + k * 212 / 14; side = min(a, 360 - a); ringlet(a, 0.004, 0.088 if side < 104 else 0.125 + 0.016 * (k * 7 % 3), 0.0225 + 0.003 * (k % 3), 0.0150, TN[k % 5], k * 2.1)
        for k in range(12):     # camada de baixo, atras das orelhas ate a nuca
            a = 112 + k * 136 / 11; ringlet(a, -0.085, 0.115 + 0.014 * (k * 5 % 3), 0.0230, 0.0145, TN[(k + 2) % 5], k * 1.7 + 1)
        for k, (a, ln) in enumerate(((-38, 0.046), (-23, 0.055), (17, 0.040), (33, 0.052))): ringlet(a, 0.002, ln, 0.0105, 0.0095, TN[k], k * 2.6, 1.3)     # cachinhos escapando na testa
        HAIRO = parts[m1_:]
        # oculos quadrados: acompanham a curva do rosto, sem encostar nele
        def gp(x, z, o=0.016): return Vector((x, max(face(x, q).y for q in (1.278, 1.318, 1.358)) + o, z))
        for sx in (-1, 1):
            c = [(0.041, 1.360), (0.090, 1.363), (0.139, 1.360), (0.142, 1.318), (0.137, 1.280), (0.090, 1.275), (0.045, 1.280), (0.039, 1.318)]; pts = [gp(sx * x, z) for x, z in c]
            for k in range(8): tube([pts[k], pts[(k + 1) % 8]], [0.0058] * 2, "Oculos", HEAD, n=6)
            for q in pts[::2]: ball(q, 0.0064, "Oculos", HEAD, 6, 4)
            tem = [pts[2] - Vector((0, 0, 0.012))]
            for a in (52, 70, 88): e = math.degrees(math.asin(-0.055 / 0.22)); q = skin(dirv(a, e)); tem.append(HC + (q - HC) * 1.055)
            for q in tem[1:]: q.x *= sx
            tube(spline(tem, 7), [0.0048] * 7, "Oculos", HEAD, n=5)
        tube([gp(-0.041, 1.334), gp(0, 1.340, 0.018), gp(0.041, 1.334)], [0.0055] * 3, "Oculos", HEAD, n=6)
        GLA = parts[-1:]
        # lapis na orelha direita dele
        LP = [Vector((0.243, 0.085, 1.392)), Vector((0.262, -0.075, 1.372))]; tube(LP, [0.0062] * 2, "Lapis", HEAD, n=6); d = (LP[0] - LP[1]).normalized(); tube([LP[0], LP[0] + d * 0.012, LP[0] + d * 0.020], [0.0062, 0.0034, 0.0008], "Bordado", HEAD, n=6)
        # prova: nenhum triangulo do cabelo cruza o bone
        def tree(os_):
            V, F = [], []
            for o in os_: b = len(V); V += [v.co.copy() for v in o.data.vertices]; F += [tuple(i + b for i in p.vertices) for p in o.data.polygons]
            return BVHTree.FromPolygons(V, F)
        hit = tree(CAPO).overlap(tree(HAIRO)); out_ = max(((v.co - HC).length / (skin((v.co - HC).normalized()) - HC).length for o in HAIRO for v in o.data.vertices if edge(v.co) > 0.0), default=0)
        if hit: print("[morador] onde:", sorted({(i, len(tree(CAPO).overlap(tree([h])))) for i, h in enumerate(HAIRO)} - {(i, 0) for i in range(99)}), [len(tree([c]).overlap(tree(HAIRO))) for c in CAPO[:4]])
        print(f"[morador] LOD{LOD}: cabelo x bone, triangulos cruzando = {len(hit)}; cabelo sob o bone chega a {out_:.3f} do cranio (bone por dentro {CIN})")
        if hit: raise SystemExit("cabelo atravessa o bone")
    else:
        # ================= cabelo: blocos grandes facetados sobre uma calota =================
        def on(a, e, k=1.13):
            a, e = math.radians(a), math.radians(e); return HC + Vector((math.sin(a) * math.cos(e) * HR.x * k, math.cos(a) * math.cos(e) * HR.y * k, math.sin(e) * HR.z * k))
        def fall(a, r, z):   # azimute (0 = frente, + = direita dela), raio, altura
            a = math.radians(a); return Vector((math.sin(a) * r, HC.y + math.cos(a) * r * 0.90, z))
        SPRINGS = {}; SEED = [0]
        # secao da mecha: dorso com um vinco e duas quinas (planos longos entalhados), barriga chata
        OUT = N([(-1, 0), (-0.80, 0.52), (-0.50, 0.86), (-0.16, 0.90), (0.02, 0.76), (0.30, 1.0), (0.62, 0.80), (0.86, 0.44), (1, 0)], [(-1, 0), (-0.70, 0.66), (-0.20, 0.90), (0.04, 0.76), (0.34, 1.0), (0.76, 0.62), (1, 0)], [(-1, 0), (-0.50, 0.86), (0.25, 1.0), (1, 0)])
        SECTION = OUT + N([(0.45, -0.42), (-0.45, -0.42)], [(0, -0.45)], [(0, -0.45)]); CREASE = N((0, 2, 4, 5, 8), (0, 3, 4, 6), (0, 3))
        def spring_w(name, z0=None):
            """Peso pela altura nas juntas da mecha: tudo que balanca junto (dorso, pontas, camada de baixo) dobra na mesma linha. "a+b" segue meio a meio duas mechas."""
            if "+" in name:
                wa, wb = map(spring_w, name.split("+"))
                def both(i, v): A, B = wa(i, v), wb(i, v); return {k: (A.get(k, 0) + B.get(k, 0)) / 2 for k in {**A, **B}}
                return both
            def w(i, v):
                js = SPRINGS[name]; names = ["DEF-head"] + [f"Hair_{name}_{k + 1}" for k in range(len(js) - 1)]
                if v.z >= js[0].z: return HEAD
                for k in range(len(js) - 1):
                    if v.z >= js[k + 1].z: t = smooth(js[k].z, js[k + 1].z, v.z); return {names[k]: 1 - t, names[k + 1]: t}
                return {names[-1]: 1.0}
            return w
        def lock(pts, widths, thick, mat, spring=None, n=10, skew=0.0, joints=(0.36, 0.60, 0.82), roll=0.0, forks=(), f0=0.0):
            """forks: pontas que se soltam do dorso, (lado, largura, onde nasce, quanto passa da ponta, quanto vira pra fora)."""
            n = max(6, round(n * N(1.6, 1.05, 0.58))); P = spline(pts, n); W = [curve([(i / (len(widths) - 1), w) for i, w in enumerate(widths)], j / (n - 1)) for j in range(n)]; rings, FR = [], []
            SEED[0] += 1; rnd = (SEED[0] * 0.61803) % 1; cr = math.radians(roll)
            for j, c in enumerate(P):
                d = (P[min(j + 1, n - 1)] - P[max(j - 1, 0)]).normalized(); axis = Vector((0, HC.y, min(c.z, HC.z)))
                o = c - axis; o = (o - d * o.dot(d)).normalized(); sd = d.cross(o).normalized(); o, sd = o * math.cos(cr) + sd * math.sin(cr), sd * math.cos(cr) - o * math.sin(cr); FR.append((d, o, sd))
                rings.append([c + sd * (x + skew * y * 0.4 + (rnd - 0.5) * 0.16 * (1 - x * x)) * W[j] + o * y * W[j] * thick for x, y in SECTION])
            if spring and "+" not in spring and spring not in SPRINGS: SPRINGS[spring] = [P[int((n - 1) * q)] for q in joints] + [P[-1]]
            ob = loft(rings, mat, spring_w(spring) if spring else HEAD, smooth_=True); me = ob.data; m_ = len(SECTION)
            tone = me.color_attributes.new("Tom", "FLOAT_COLOR", "POINT")   # onde a pincelada le: ao longo da mecha, atraves dela, qual mecha
            for i in range(len(me.vertices)): j, k = divmod(i, m_); tone.data[i].color = (f0 + (1 - f0) * j / (n - 1), (SECTION[k][0] + 1) / 2 if k < len(OUT) else 0.0, rnd, 1.0)
            sharp = me.attributes.get("sharp_edge") or me.attributes.new("sharp_edge", "BOOLEAN", "EDGE")
            for e in me.edges:
                (j0, k0), (j1, k1) = divmod(e.vertices[0], m_), divmod(e.vertices[1], m_)
                sharp.data[e.index].value = k0 == k1 and k0 in CREASE or j0 == j1 and j0 in (0, n - 1)
            for off, w_, t0, ext, out_ in forks if LOD < 2 else ():
                at_ = lambda t: (lambda i: (P[i], W[i], FR[i]))(min(n - 1, round(t * (n - 1)))); q = []; ww = [W[round(t0 * (n - 1))] * x * w_ for x in (0.08, 0.74, 1.08, 1.05, 0.78, 0.13)]
                for k, (h, g) in enumerate(((-0.30, 0.55), (0.28, 0.75), (0.55, 0.95), (0.58, 1.05), (0.50, 1.0))):
                    c, w, (d, o, sd) = at_(lerp(t0, 0.93, k / 4)); q.append(c + sd * off * g * w + o * h * w * thick)
                d, o, sd = FR[-1]; q.append(P[-1] + d * ext + o * out_ + sd * off * (0.030 + abs(out_)))
                lock(q, ww, min(0.62, thick * 1.15), mat, spring, n=max(7, round((1 - t0) * n / N(1.6, 1.05, 0.58) * 1.05)), skew=skew, f0=f0 + (1 - f0) * t0)
            return ob
        def fr(x, z, k=1.12):   # ponto na frente do cranio, por x e altura
            q = 1 - (x / (HR.x * k)) ** 2 - ((z - HC.z) / (HR.z * k)) ** 2; return Vector((x, HC.y + HR.y * k * math.sqrt(max(q, 0.0)), z))
        # calota: nunca aparece couro cabeludo; recortada na linha da testa (V aberto a partir da risca)
        PX = -0.034
        def hairline(x): return 1.590 - (1.05 if x < PX else 0.75) * abs(x - PX)
        CN = N(48, 40, 24); ct = [0.10, 0.18, 0.27, 0.34, 0.40, 0.46, 0.52, 0.58, 0.64, 0.70, 0.76, 0.82, 0.88, 0.94, 1.0]
        cap = [[HC + (head_p(2 * math.pi * k / CN, t) - HC) * 1.045 for k in range(CN)] for t in ct]
        cv = [v for r in cap for v in r]; cf = []
        for j in range(len(ct) - 1):
            for k in range(CN):
                q = (j * CN + k, j * CN + (k + 1) % CN, (j + 1) * CN + (k + 1) % CN, (j + 1) * CN + k); m_ = sum((cv[i] for i in q), Vector()) / 4
                if not (m_.y > -0.02 and m_.z < hairline(m_.x)): cf.append(q)
        cf.append(tuple(range((len(ct) - 1) * CN, len(ct) * CN))); mesh(cv, cf, "CabeloB", HEAD)
        TONE = ("Cabelo", "CabeloC", "CabeloB")
        def part(e, k=1.10): e = math.radians(e); return HC + Vector((PX * (1 - 0.5 * smooth(1.2, 2.0, e)), math.cos(e) * HR.y * k, math.sin(e) * HR.z * k))   # a risca, da testa (40) ao redemoinho (115)
        # costas: 7 mechas largas que saem do redemoinho e descem inteiras, em onda; comprimento desigual, pontas soltas
        low = []
        for k in (3, 1, 5, 0, 6, 2, 4):
            a = 108 + 24 * k; ln = (0.985, 0.935, 0.965, 0.915, 0.955, 0.925, 0.975)[k]; tw = (7, -6, 8, -7, 6, -8, -6)[k]; up = 0.034 * (k % 2)
            lock([part(100 + 4 * (3 - abs(k - 3)), 1.04 + up), on(lerp(180, a, 0.85), 64, 1.165 + up), on(a - tw * 0.6, 30, 1.255 + up), fall(a + tw * 0.5, 0.300 + up, 1.355), fall(a - tw, 0.322 + up, 1.235), fall(a + tw * 0.5, 0.276 + up, 1.105), fall(a + tw * 1.3, 0.300 + up * 0.5, ln)],
                 [0.026, 0.088, 0.126, 0.126, 0.126, 0.100, 0.022], 0.40 if k % 2 else 0.30, TONE[k % 3], f"lg{a}", n=15, skew=0.3 if k % 2 else -0.3, joints=(0.42, 0.62, 0.82),
                 forks=((0.62, 0.46, 0.50, 0.012, 0.016), (-0.58, 0.42, 0.58, -0.030, 0.022)))
            SEED[0] += 1; low.append((a, SEED[0]))
        # camada de baixo fecha as frestas: funda, e puxada pelas duas mechas que cobre (presa a uma so, furava a outra na virada)
        seed = SEED[0]
        for a, s in low: SEED[0] = s - 1; lock([on(a + 12, 40, 1.06), fall(a + 12, 0.236, 1.32), fall(a + 12, 0.226, 1.17), fall(a + 12, 0.208, 1.02)], [0.10, 0.115, 0.110, 0.040], 0.30, "CabeloB", f"lg{a}+lg{a + 24}" if a < 252 else f"lg{a}", n=9)
        SEED[0] = seed
        # lados: massa ondulada por cima do ombro
        for sx in (-1, 1):
            m = "m" if sx < 0 else ""
            lock([part(84, 1.06), on(sx * 88, 58, 1.195), on(sx * 98, 24, 1.29), fall(sx * 104, 0.324, 1.32), fall(sx * 96, 0.340, 1.21), fall(sx * 102, 0.312, 1.09), fall(sx * 93, 0.328, 0.985 if sx > 0 else 1.005)],
                 [0.050, 0.104, 0.116, 0.110, 0.110, 0.090, 0.028], 0.46, "CabeloC" if sx > 0 else "Cabelo", f"lf{m}1100", n=15, skew=sx * 0.3, joints=(0.42, 0.62, 0.82), forks=((sx * 0.60, 0.46, 0.50, 0.010, 0.020), (sx * -0.55, 0.40, 0.60, -0.028, 0.014)))
        lock([part(68, 1.06), on(60, 54, 1.19), on(73, 20, 1.23), fall(75, 0.276, 1.31), fall(70, 0.290, 1.20), fall(77, 0.268, 1.09), fall(67, 0.290, 1.020)],
             [0.044, 0.084, 0.086, 0.074, 0.074, 0.060, 0.022], 0.50, "Cabelo", "lf184", n=14, skew=0.3, joints=(0.44, 0.64, 0.83), forks=((-0.40, 0.44, 0.60, -0.022, 0.012),))           # lado da franja: na frente da orelha
        lock([part(66, 1.06), on(-74, 54, 1.20), on(-99, 25, 1.235), fall(-112, 0.276, 1.33), fall(-108, 0.292, 1.23), fall(-101, 0.270, 1.12), fall(-106, 0.296, 1.040)],
             [0.046, 0.098, 0.102, 0.088, 0.082, 0.066, 0.022], 0.46, "CabeloC", "lfm184", n=14, skew=-0.3, joints=(0.44, 0.64, 0.83), forks=((0.50, 0.46, 0.60, -0.020, 0.012),))        # lado da presilha: desce atras da orelha
        lock([on(-50, 62, 1.06), on(-66, 36, 1.12), on(-80, 14, 1.12), on(-92, -4, 1.08)], [0.050, 0.074, 0.062, 0.020], 0.34, "CabeloB", None, n=9)   # fecha a tempora entre a franja e a orelha
        # franja: abre em V na risca. Lado direito dela varre a testa e escapa pra fora; o gomo 2 cai diferente (identidade)
        FJ = (0.45, 0.68)
        lock([part(62, 1.05), fr(0.045, 1.622, 1.17), fr(0.125, 1.555, 1.20), fr(0.200, 1.470, 1.22), Vector((0.296, 0.105, 1.380))], [0.030, 0.076, 0.086, 0.064, 0.008], 0.44, "CabeloC", "franja0", n=13, skew=0.35, joints=FJ, forks=((-0.50, 0.42, 0.42, -0.030, 0.006),))
        lock([part(56, 1.04), fr(0.020, 1.580, 1.14), fr(0.078, 1.515, 1.17), fr(0.132, 1.445, 1.18), fr(0.186, 1.388, 1.22)], [0.024, 0.054, 0.062, 0.046, 0.007], 0.42, "Cabelo", "franja1", n=12, skew=0.35, joints=FJ)
        lock([fr(PX, 1.605, 1.05), fr(-0.004, 1.562, 1.11), fr(0.030, 1.508, 1.125), fr(0.052, 1.458, 1.13)], [0.014, 0.032, 0.034, 0.005], 0.42, "CabeloB", "franja2", skew=0.4, joints=FJ)
        lock([part(60, 1.045), fr(-0.090, 1.608, 1.15), fr(-0.150, 1.535, 1.165), fr(-0.196, 1.445, 1.165), fr(-0.228, 1.372, 1.16)], [0.026, 0.058, 0.064, 0.052, 0.010], 0.42, "Cabelo", "franja3", n=12, skew=-0.35, joints=FJ, forks=((0.50, 0.42, 0.42, -0.026, 0.004),))
        lock([fr(PX - 0.002, 1.612, 1.05), fr(-0.074, 1.565, 1.095), fr(-0.128, 1.492, 1.10), fr(-0.170, 1.412, 1.10), fr(-0.196, 1.356, 1.10)], [0.014, 0.032, 0.035, 0.028, 0.006], 0.42, "CabeloB", None, skew=-0.4)
        # presilha de flor amarela, so do lado esquerdo dela
        fc = on(-64, 17, 1.31); fo = (fc - HC).normalized(); fu = fo.cross(Vector((0, 0, 1))).normalized(); fv = fu.cross(fo)
        R = Matrix((fu, fv, fo)).transposed()
        for k in range(5):
            a = 2 * math.pi * k / 5 + 0.3; ball(fc + (fu * math.cos(a) + fv * math.sin(a)) * 0.0235, (0.0165, 0.0165, 0.0085), "Flor", HEAD, 7, 5, rot=R)
        ball(fc + fo * 0.006, 0.0105, "Metal", HEAD, 7, 5)

        # ================= cachecol: duas voltas, no e ponta curta do lado esquerdo dela =================
        NECK_W = lambda i, v: {"DEF-spine.003": 0.55, "DEF-neck": 0.45} if v.z < 1.14 else {"DEF-spine.003": 0.25, "DEF-neck": 0.6, "DEF-head": 0.15}
        def wrap(z0, rx, ry, r, tilt, ph, mat, n=N(30, 22, 12), m=N(10, 8, 5)):
            rings = []
            for k in range(n):
                a = 2 * math.pi * k / n; c = Vector((math.cos(a) * rx, math.sin(a) * ry - 0.002, z0 + tilt * math.sin(a + ph))); o = Vector((math.cos(a), math.sin(a), 0)); rr = r * (1 + 0.10 * math.sin(3 * a + ph * 2))
                rings.append([c + o * math.cos(2 * math.pi * q / m) * rr * 0.80 + Vector((0, 0, 1)) * math.sin(2 * math.pi * q / m) * rr * 1.02 for q in range(m)])
            verts = [v for r_ in rings for v in r_]
            mesh(verts, [(k * m + q, ((k + 1) % n) * m + q, ((k + 1) % n) * m + (q + 1) % m, k * m + (q + 1) % m) for k in range(n) for q in range(m)], mat, NECK_W)
        wrap(1.078, 0.128, 0.116, 0.045, -0.018, 0.4, "CachecolB"); wrap(1.124, 0.116, 0.106, 0.041, 0.014, 1.1, "Cachecol")
        ball((-0.052, 0.148, 1.072), (0.044, 0.028, 0.040), "Cachecol", NECK_W, 8, 6)
        SC = [Vector((-0.056, 0.160, 1.062)), Vector((-0.064, 0.176, 0.955)), Vector((-0.060, 0.180, 0.845))]
        def strip(P, hw, ht, mat, w):
            rings = []
            for p, a, b in zip(P, hw, ht): rings.append([p + Vector((x * a, y * b, 0)) for x, y in ((-1, -0.6), (-0.9, 0.7), (-0.35, 1.0), (0.3, 0.75), (0.95, 0.7), (1, -0.6))])
            return loft(rings, mat, w)
        def sc_w(i, v): t = smooth(1.05, 1.02, v.z); u = smooth(0.985, 0.925, v.z); return {"DEF-spine.003": 1 - t, "Hair_cachecol_1": t * (1 - u), "Hair_cachecol_2": t * u}
        strip(spline(SC, 6), [0.034, 0.040, 0.043, 0.044, 0.045, 0.046], [0.016] * 6, "Cachecol", sc_w)
        for k in range(5):
            x = -0.036 + k * 0.018; q = SC[-1] + Vector((x, 0.003, 0.004)); tube([q, q + Vector((x * 0.08, 0.003, -0.022)), q + Vector((x * 0.15, 0.0, -0.040 - 0.006 * (k % 2)))], [0.0085, 0.0085, 0.005], "CachecolB" if k % 2 else "Cachecol", {"Hair_cachecol_2": 1.0}, n=5)
        tube(spline([SC[-1] + Vector((-0.040, 0.004, 0.01)), SC[-1] + Vector((-0.062, 0.012, -0.025)), SC[-1] + Vector((-0.052, 0.018, -0.065)), SC[-1] + Vector((-0.078, 0.020, -0.090))], 7), [0.0032] * 7, "Linha", {"Hair_cachecol_2": 1.0}, n=5)   # fiozinho solto

        # ================= mochila de couro e chaveiro de novelo =================
        BK = {"Mochila": 1.0}; by = -0.205   # osso so dela: some (escala 0) quando a caixa de transporte vai nas costas
        box((0, by, 0.835), (0.235, 0.125, 0.250), "Mochila", BK, bevel=0.022)
        fl = [[Vector((x * w_, y, z)) for x in (-1, -0.8, 0.8, 1)] for y, z, w_ in ((-0.145, 0.968, 0.112), (-0.215, 0.972, 0.124), (-0.273, 0.950, 0.126), (-0.284, 0.900, 0.124), (-0.284, 0.852, 0.100))]
        n_ = len(fl); fv_ = [v for r_ in fl for v in r_]; inn = [v + Vector((0, 0.010 if i >= 8 else 0, -0.010 if i < 12 else 0)) for i, v in enumerate(fv_)]
        fq = patch(4, n_); off = len(fv_); edge = [0, 1, 2, 3, 7, 11, 15, 19, 18, 17, 16, 12, 8, 4]
        mesh(fv_ + inn, fq + [tuple(i + off for i in q[::-1]) for q in fq] + [(edge[i], edge[(i + 1) % 14], edge[(i + 1) % 14] + off, edge[i] + off) for i in range(14)], "Cinto", BK)
        box((0, -0.290, 0.872), (0.042, 0.010, 0.046), "Metal", BK, bevel=0.004); box((0, -0.296, 0.868), (0.020, 0.008, 0.018), "Cinto", BK, bevel=0.002)
        box((0, -0.272, 0.770), (0.165, 0.026, 0.080), "Mochila", BK, bevel=0.010); box((0, -0.284, 0.802), (0.170, 0.012, 0.022), "Cinto", BK, bevel=0.004)
        for sx in (-1, 1):
            box((sx * 0.126, by - 0.004, 0.790), (0.026, 0.080, 0.105), "Mochila", BK, bevel=0.008)
            P = [Vector((sx * 0.070, -0.150, 0.965)), Vector((sx * 0.092, -0.090, 1.082)), Vector((sx * 0.102, 0.010, 1.128)), Vector((sx * 0.108, 0.100, 1.062))]
            P += [front(sx * 0.118, z, 0.007) for z in (0.97, 0.88, 0.80)] + [Vector((sx * 0.166, 0.02, 0.768)), Vector((sx * 0.120, -0.150, 0.760))]
            tube(spline(P, 18), [0.0155] * 18, "Cinto", TW, n=6, flat=0.5, up=Vector((1, 0, 0)))
        tube(spline([Vector((-0.036, -0.170, 0.968)), Vector((-0.024, -0.172, 1.000)), Vector((0.024, -0.172, 1.000)), Vector((0.036, -0.170, 0.968))], 7), [0.0075] * 7, "Cinto", BK, n=6)
        LT = [Vector((0.150, -0.235, 0.838)), Vector((0.156, -0.240, 0.715))]; KW = {"Hair_lanterna_1": 1.0}
        tube([LT[0], LT[1] + Vector((0, 0, 0.045))], [0.0045] * 2, "Metal", KW, n=5); ball(LT[1], 0.046, "Novelo", KW, 10, 7)
        for k in range(3) if LOD < 2 else ():
            R = Matrix.Rotation(math.radians(35 + 55 * k), 3, "X") @ Matrix.Rotation(math.radians(60 * k), 3, "Y"); ring_ = [LT[1] + R @ Vector((math.cos(2 * math.pi * q / 14) * 0.0465, math.sin(2 * math.pi * q / 14) * 0.0465, 0)) for q in range(15)]
            tube(ring_, [0.0042] * 15, "Flor", KW, n=4)

# ================= ossos do rosto e das molas =================
bpy.ops.object.select_all(action="DESELECT"); rig.select_set(True); bpy.context.view_layer.objects.active = rig
bpy.ops.object.mode_set(mode="EDIT"); eb = rig.data.edit_bones
for s, c in EYES.items():
    n = Vector((c.x / 0.222 ** 2, (c.y + 0.004) / 0.207 ** 2, (c.z - 1.40) / 0.30 ** 2)).normalized(); bone(f"Face_Olho.{s}", c - n * 0.20, c, "DEF-head")   # girar em volta do centro da cabeca faz o olho deslizar na pele
for nm, pts in ({} if HIM else {**SPRINGS, "cachecol": SC, "lanterna": LT}).items():
    par = {"cachecol": "DEF-spine.003", "lanterna": "Mochila"}.get(nm, "DEF-head")
    for k in range(len(pts) - 1): bone(f"Hair_{nm}_{k + 1}", pts[k], pts[k + 1], par, k > 0); par = f"Hair_{nm}_{k + 1}"
bpy.ops.object.mode_set(mode="OBJECT")

# ================= uma malha por LOD =================
def only(objs, active=None):
    bpy.ops.object.select_all(action="DESELECT")
    for o in objs: o.select_set(True)
    bpy.context.view_layer.objects.active = active or objs[0]
MESHES = []
for lod in LODS:
    ps = PARTS[lod]; only(ps, next(o for o in ps if o.data.shape_keys)); bpy.ops.object.join()
    o = bpy.context.object; o.name = o.data.name = f"{WHO}_LOD{lod}"; MESHES.append(o)
    bpy.ops.object.vertex_group_limit_total(group_select_mode="ALL", limit=4); bpy.ops.object.vertex_group_normalize_all(lock_active=False)
    for k in o.data.shape_keys.key_blocks: k.value = 0
    o.parent = rig; o.matrix_parent_inverse = rig.matrix_world.inverted(); o.modifiers.new("Armature", "ARMATURE").object = rig
    zs = [v.co.z for v in o.data.vertices]; infl = [len([g for g in v.groups if g.weight > 1e-4]) for v in o.data.vertices]
    print(f"[izzy4] LOD{lod}: verts={len(zs)} tris={sum(len(p.vertices) - 2 for p in o.data.polygons)} ossos={len(rig.data.bones)} influencias max={max(infl)} media={sum(infl) / len(infl):.2f} chaves={len(o.data.shape_keys.key_blocks) - 1} altura {min(zs):.3f}..{max(zs):.3f}")
izzy = MESHES[0]; KB = izzy.data.shape_keys.key_blocks

if not FAST:
    TEX = os.path.join(os.path.dirname(OUT_FBX), "Textures"); os.makedirs(TEX, exist_ok=True)
    # um atlas so pros tres LODs: mais espaco pro LOD0, e nele mais ainda pro rosto e pras maos
    for o in MESHES: o.data.uv_layers.active = o.data.uv_layers.get("UVMap") or o.data.uv_layers.new(name="UVMap")
    only(MESHES); bpy.ops.object.mode_set(mode="EDIT"); bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.uv.smart_project(angle_limit=math.radians(60), island_margin=0.001); bpy.ops.object.mode_set(mode="OBJECT")
    for o, f in zip(MESHES, (1.0, 0.62, 0.36)):
        uv = o.data.uv_layers.active.data; names = [m.name for m in o.data.materials]
        for p in o.data.polygons:
            g = f * (1.5 if names[p.material_index] in FACE_MATS or names[p.material_index].startswith("Pele") else 1.0)
            for li in p.loop_indices: uv[li].uv *= g
    only(MESHES); bpy.ops.object.mode_set(mode="EDIT"); bpy.ops.mesh.select_all(action="SELECT"); bpy.ops.uv.select_all(action="SELECT")
    bpy.ops.uv.pack_islands(margin=0.0025, rotate=True, scale=True); bpy.ops.object.mode_set(mode="OBJECT")
    # assa os tres de uma vez, lado a lado no espaco: um nao faz sombra de contato no outro
    tmp = []
    for i, o in enumerate(MESHES):
        c = o.copy(); c.data = o.data.copy(); scene.collection.objects.link(c); c.modifiers.clear(); c.shape_key_clear(); c.parent = None; c.matrix_world = Matrix.Translation((i * 5, 0, 0)); tmp.append(c)
    only(tmp); bpy.ops.object.join(); tmp = bpy.context.object
    for o in MESHES: o.hide_render = True
    def target(img):
        for m in tmp.data.materials:
            nd = m.node_tree.nodes.get("bake_target") or m.node_tree.nodes.new("ShaderNodeTexImage"); nd.name = "bake_target"; nd.image = img; m.node_tree.nodes.active = nd
    sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
    from bake_finish import bake_textures
    cp = bpy.context.preferences.addons["cycles"].preferences; dev = "CPU"
    for t in ("OPTIX", "CUDA"):   # placa de video se houver: minutos viram segundos
        try: cp.compute_device_type = t; cp.get_devices()
        except TypeError: continue
        if any(d.type == t for d in cp.devices):
            for d in cp.devices: d.use = d.type == t
            dev = "GPU"; break
    albedo, _ = bake_textures(tmp, target, 2048, os.path.join(TEX, f"{WHO}_Albedo.png"), None, ao_dist=0.07, ao_strength=0.22, device=dev, flat=FACE_MATS)   # contato leve nas dobras; sem normal map (o tangente guarda o contorno)
    bpy.data.objects.remove(tmp)
    # dois materiais: corpo com contorno, tracos do rosto sem
    out = []
    for nm in (f"{WHO}_V4", f"{WHO}_V4_Rosto"):
        m = bpy.data.materials.new(nm); m.use_nodes = True; t = m.node_tree.nodes.new("ShaderNodeTexImage"); t.image = albedo
        m.node_tree.links.new(t.outputs["Color"], m.node_tree.nodes["Principled BSDF"].inputs["Base Color"]); out.append(m)
    for o in MESHES:
        fm = [m.name in FACE_MATS for m in o.data.materials]; idx = [1 if fm[p.material_index] else 0 for p in o.data.polygons]
        o.hide_render = False; o.data.materials.clear()
        for m in out: o.data.materials.append(m)
        o.data.polygons.foreach_set("material_index", idx)
    rig.data.pose_position = "POSE"
    # arquivo fonte organizado: rig e cada LOD na sua colecao
    for nm, objs in [(f"{WHO}_Rig", [rig])] + [(o.name, [o]) for o in MESHES]:
        col = bpy.data.collections.new(nm); scene.collection.children.link(col)
        for o in objs:
            for c in list(o.users_collection): c.objects.unlink(o)
            col.objects.link(o)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath(OUT_BLEND))
    only([rig] + MESHES, rig)
    bpy.ops.export_scene.fbx(filepath=OUT_FBX, use_selection=True, object_types={"ARMATURE", "MESH"}, add_leaf_bones=False, bake_anim=False, mesh_smooth_type="FACE", use_mesh_modifiers=False,
                             apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y")
    for o in MESHES[1:]: o.hide_render = True
rig.data.pose_position = "POSE"

# ================= previas =================
def rot(bn, axis, deg):   # gira em eixo do mundo, em volta da cabeca do osso
    pb = rig.pose.bones[bn]; h = (rig.matrix_world @ pb.matrix).translation; M = rig.matrix_world @ pb.matrix
    pb.matrix = rig.matrix_world.inverted() @ (Matrix.Translation(h) @ Matrix.Rotation(math.radians(deg), 4, axis) @ Matrix.Translation(-h) @ M); bpy.context.view_layer.update()
def curl(s, amt, thumb=None):
    sg = 1 if s == "R" else -1
    for f in HAND_BONES:
        for i in (1, 2, 3): rot(f"DEF-f_{f}.0{i}.{s}", rig.pose.bones[f"DEF-hand.{s}"].matrix.to_3x3() @ Vector((1, 0, 0)) if False else HAND_AX[s](), amt * (0.8 if i == 1 else 1))
HAND_AX = {s: (lambda s=s: (J_now(f"DEF-f_index.01.{s}") - J_now(f"DEF-f_pinky.01.{s}")).normalized() * (1 if s == "R" else -1)) for s in "LR"}
def J_now(bn): return (rig.matrix_world @ rig.pose.bones[bn].matrix).translation
scene.render.engine = "BLENDER_WORKBENCH"; sh = scene.display.shading
sh.light = "STUDIO"; sh.studio_light = "outdoor.sl"; sh.color_type = "MATERIAL" if FAST else "TEXTURE"; sh.show_object_outline = True; sh.show_cavity = False; sh.show_shadows = False
scene.view_settings.view_transform = "Standard"
w = bpy.data.worlds.new("w"); scene.world = w; w.color = (0.93, 0.88, 0.80); scene.display.render_aa = "8"
cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam")); scene.collection.objects.link(cam); scene.camera = cam
def shot(name, pos_, target_=(0, 0, 0.86), lens=70, res=(500, 760)):
    cam.data.lens = lens; cam.location = pos_; cam.rotation_mode = "QUATERNION"; cam.rotation_quaternion = (Vector(target_) - Vector(pos_)).to_track_quat("-Z", "Y")
    scene.render.resolution_x, scene.render.resolution_y = res; scene.render.filepath = f"{PREVIEW_DIR}/i4_{name}.png"; bpy.ops.render.render(write_still=True)
for s, d in (("L", -1), ("R", 1)):
    rot(f"DEF-upper_arm.{s}", Vector((0, 1, 0)), d * 74); rot(f"DEF-forearm.{s}", Vector((1, 0, 0)), 12); curl(s, 14)
shot("0frente", (0, 5.2, 0.95)); shot("1lado", (-5.2, 0, 0.95)); shot("2costas", (0, -5.2, 0.95)); shot("3tresq", (-2.8, 4.3, 1.25))
EXPR = {"neutra": {}, "feliz": {"OlhosFelizes": 1, "BocaRiso": 1, "SobrCima": .4, "BochechaCima": 1}, "acolhedor": {"BocaSorriso": 1, "Semicerrar": .25, "BochechaCima": .6}, "surpresa": {"OlhosAbertos": 1, "BocaAberta": 1, "SobrCima": 1},
        "preocupada": {"SobrTriste": .8, "BocaApertada": 1}, "triste": {"SobrTriste": 1, "OlhosTristes": 1, "BocaTriste": 1}, "concentrada": {"SobrFranzir": .8, "Semicerrar": .8, "BocaApertada": .8}, "piscando": {"Piscar_L": 1, "Piscar_R": 1}}
for i, (n, e) in enumerate(EXPR.items()):
    for k in KB: k.value = e.get(k.name, 0) if k.name != "Basis" else 0
    shot(f"r{i}", (0, 2.1, 1.36) if i % 2 == 0 else (-0.9, 1.9, 1.36), (0, 0, 1.36), 75, (420, 420))
for k in KB: k.value = 0
hc = J_now("DEF-f_middle.01.R")
shot("m0", hc + Vector((0.55, 0.35, 0.15)), hc, 75, (420, 420)); shot("m1", hc + Vector((-0.1, 0.7, 0.0)), hc, 75, (420, 420))
curl("R", 45); shot("m2", hc + Vector((0.55, 0.35, 0.15)), hc, 75, (420, 420)); shot("m3", (0, 2.1, 0.80), (0, 0, 0.80), 60, (420, 420))
