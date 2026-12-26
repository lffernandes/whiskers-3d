# Personagens v3 (pacote de identidade v2, 2026-12-18): facetado, fosco, cor chapada, olho de ponto.
# Um script para todo humano do jogo: mesmo esqueleto (UAL da Quaternius, CC0, remapeado chibi), mesmas
# proporcoes de cabeca e mesmos ossos de mola (Hair_*), entao andar/correr/idle servem para todos.
# CHAR=cida (padrao, em uso) | izzy (antiga: a Izzy atual e a izzy_v4_build.py). O que muda por personagem: paleta, cabelo, roupa, rosto e altura.
# blender --background --factory-startup --python Art/izzy_v3_build.py -- <ual_fbx> <saida_fbx> <saida_blend> <pasta_previews>
import bpy, bmesh, sys, math, os
from mathutils import Vector

UAL_FBX, OUT_FBX, OUT_BLEND, PREVIEW_DIR = sys.argv[sys.argv.index("--") + 1:]
CHAR = os.environ.get("CHAR", "cida")
IZZY = CHAR == "izzy"
NAME = {"izzy": "Izzy", "cida": "Cida"}[CHAR]
HEIGHT = 1.70 if IZZY else 1.52   # Izzy 1,70 m com cabelo; Dona Cida, idosa, mais baixinha

bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
bpy.ops.import_scene.fbx(filepath=UAL_FBX)
rig = next(o for o in bpy.data.objects if o.type == "ARMATURE")
for o in [o for o in bpy.data.objects if o.type == "MESH"]:
    bpy.data.objects.remove(o)
rig.data.pose_position = "REST"
WALK = next((a for a in bpy.data.actions if a.name.endswith("|Walk_Loop")), None)   # so pro preview andando (roupa nao pode furar)
for a in list(bpy.data.actions):
    if a != WALK: bpy.data.actions.remove(a)
if rig.animation_data: rig.animation_data.action = None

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
# Saia do casaco: SKIRT_N gomos que abrem a partir do quadril. No jogo o Skirt.cs empurra cada gomo pra fora das pernas.
SKIRT_N = 12
SKIRT_PIVOT = (J["DEF-thigh.L"][0] + J["DEF-thigh.R"][0]) / 2
SKIRT_HEM = (J["DEF-hips"][0].z - 0.30, 0.258, 0.258 * 0.78)   # altura e raios (x, y) da barra
for i in range(SKIRT_N):
    a = 2 * math.pi * i / SKIRT_N
    tip = Vector((math.cos(a) * SKIRT_HEM[1], math.sin(a) * SKIRT_HEM[2], SKIRT_HEM[0]))
    b = eb.new(f"Skirt_{i}"); b.head, b.tail = Mi @ SKIRT_PIVOT, Mi @ tip; b.parent = eb["DEF-hips"]
    e = eb.new(f"Skirt_{i}_tip"); e.head, e.tail = Mi @ tip, Mi @ (tip + Vector((0, 0, -0.03))); e.parent = b
bpy.ops.object.mode_set(mode="OBJECT")

# ---------------- materiais (paleta cozy: quente, suave) ----------------
# v3 (docs/estilo-izzy.md, pacote v2 de 2026-12-18): cor chapada fosca, faceta visivel, textura quase zero
PALETTE = {
    "Pele": "#F7D9C6", "Casaco": "#EEA324", "CasacoEscuro": "#D08A14", "Calca": "#5B4637", "Bota": "#4A3226",
    "Cinto": "#5A3A2A", "Cachecol": "#C9463D", "Mochila": "#8A5A3C", "Cabelo": "#7E2530",
    "Olho": "#2B1E1E", "Bochecha": "#F2A7A0", "Boca": "#B5585A", "Metal": "#E2BE74",
    "Escuro": "#3A2A2A", "Sarda": "#D9957A", "Botao": "#7A5236", "BotaoTrocado": "#3E2A20",
    "Remendo": "#F4BC4A", "Linha": "#B8322C", "Flor": "#F2C230", "Novelo": "#E9B23A", "Ruga": "#D9A890",
}
if CHAR == "cida":   # Dona Cida: vestido azul (a cor dela no jogo), xale lilas, cabelo branco em coque, oculos dourados
    PALETTE.update({"Pele": "#F1D0BE", "Casaco": "#7FA6C9", "CasacoEscuro": "#5E86AA", "Calca": "#E3CBBB", "Bota": "#6B4A3A",
                    "Cinto": "#6B4A3A", "Cachecol": "#B48FB5", "Cabelo": "#DAD5D8", "Bochecha": "#EBA19C", "Metal": "#C9AE6A",
                    "Botao": "#F4EEE2"})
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
    bsdf.inputs["Roughness"].default_value = 0.9   # sempre fosco
    MATS[n] = m

parts = []
def finish(obj, mat, weights=None):
    """weights: dict osso->peso aplicado a todos os vertices; ou None se ja tem grupos."""
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    n = len(obj.data.polygons)
    if n > 80 and max(obj.dimensions) > 0.06:   # faceta irregular (low poly feito a mao), miudeza fica redonda
        dc = obj.modifiers.new("dc", "DECIMATE"); dc.ratio = max(0.06, min(1.0, 6.0 * math.sqrt(n) / n))
        bpy.ops.object.modifier_apply(modifier="dc")
    obj.data.materials.clear()
    obj.data.materials.append(MATS[mat])
    for p in obj.data.polygons:
        p.use_smooth = False   # faceta visivel (identidade: low poly fosco)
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
    t = smoothstep(SKIRT_PIVOT.z + 0.05, SKIRT_PIVOT.z - 0.03, z)
    if t > 0:   # saia: do quadril pros dois gomos vizinhos deste angulo
        g = (math.atan2(v.y / 0.78, v.x) / (2 * math.pi) * SKIRT_N) % SKIRT_N
        k = int(g) % SKIRT_N
        return {"DEF-hips": 1 - t, f"Skirt_{k}": t * (1 - g % 1), f"Skirt_{(k + 1) % SKIRT_N}": t * (g % 1)}
    for i in range(len(spine)):
        if z <= spine_z[i + 1] or i == len(spine) - 1:
            t = min(max((z - spine_z[i]) / max(spine_z[i + 1] - spine_z[i], 1e-3), 0.0), 1.0)
            nxt = spine[i + 1] if i + 1 < len(spine) else "DEF-neck"
            return {spine[i]: 1 - 0.5 * t, nxt: 0.5 * t}

# ---------------- corpo ----------------
# Tronco + casaco em "A" (uma peca so): cintura marcada, busto suave, abre ate o joelho.
TORSO = [
    (hip_z - 0.30, 0.258), (hip_z - 0.24, 0.24),   # barra mais aberta: a perna no passo nao fura
    (hip_z - 0.12, 0.192), (hip_z - 0.02, 0.170),
    (hip_z + 0.08, 0.152), (hip_z + 0.15, 0.142), (hip_z + 0.24, 0.148), (hip_z + 0.31, 0.152),
    (hip_z + 0.37, 0.145), (neck_z - 0.02, 0.118), (neck_z + 0.01, 0.07), (neck_z + 0.02, 0.0),
]
lathe(TORSO, ell=0.78, weight_fn=torso_weights, mat="Casaco")
# forro: parede de dentro da saia (aberta embaixo; o tampo antigo era atravessado pelas pernas)
lathe([(hip_z - 0.02, 0.138), (hip_z - 0.12, 0.158), (hip_z - 0.24, 0.206), (hip_z - 0.302, 0.234)], ell=0.78, weight_fn=torso_weights, mat="CasacoEscuro")
def torso_y(x, z):   # frente da capa (y) no ponto x, z: pra pregar botao e bolso na superficie
    for (z0, r0), (z1, r1) in zip(TORSO, TORSO[1:]):
        if z0 <= z <= z1:
            r = r0 + (r1 - r0) * (z - z0) / max(z1 - z0, 1e-4)
            return 0.78 * r * math.sqrt(max(1 - (x / r) ** 2, 0.0))
    return 0.1
# barra da capa (bainha mais escura)
lathe([(hip_z - 0.27, 0.216), (hip_z - 0.31, 0.230), (hip_z - 0.31, 0.261), (hip_z - 0.27, 0.252)], ell=0.8,
      weight_fn=torso_weights, mat="CasacoEscuro")
# botoes de pino (toggle) de madeira, descendo pelo centro
for i, z in enumerate((hip_z + 0.27, hip_z + 0.2, hip_z - 0.02, hip_z - 0.12)):
    y = torso_y(0.0, z) + 0.004
    sphere((0.0, y, z), (0.017, 0.007, 0.017), rot=(90, 0, 0))
    finish(bpy.context.object, "BotaoTrocado" if i == 2 and IZZY else "Botao", torso_weights(Vector((0, y, z))) if z < hip_z + 0.1 else {"DEF-spine.002": 1.0})   # um botao trocado, mais escuro
if IZZY:
    zb = hip_z + 0.1   # cinto marrom com fivela dourada
    rb = next(r0 + (r1 - r0) * (zb - z0) / (z1 - z0) for (z0, r0), (z1, r1) in zip(TORSO, TORSO[1:]) if z0 <= zb <= z1)
    lathe([(zb - 0.024, 0.0), (zb - 0.024, rb + 0.014), (zb + 0.024, rb + 0.014), (zb + 0.024, 0.0)], ell=0.78, weight_fn=torso_weights, mat="Cinto")
    bpy.ops.mesh.primitive_cube_add(size=1, location=(0.0, torso_y(0.0, zb) + 0.018, zb)); fv = bpy.context.object; fv.scale = (0.05, 0.012, 0.044)
    finish(fv, "Metal", torso_weights(Vector((0, 0, zb))))
# bolsos com aba
for sx in (-1, 1):
    bpy.ops.mesh.primitive_cube_add(size=1, location=(sx * 0.13, torso_y(0.13, hip_z - 0.13) + 0.012, hip_z - 0.13), rotation=(math.radians(-12), 0, math.radians(sx * -28)))
    pk = bpy.context.object; pk.scale = (0.085, 0.02, 0.075)
    bv = pk.modifiers.new("bv", "BEVEL"); bv.width = 0.012; bv.segments = 3
    bpy.context.view_layer.objects.active = pk; bpy.ops.object.modifier_apply(modifier="bv")
    finish(pk, "CasacoEscuro", torso_weights(Vector((sx * 0.13, torso_y(0.13, hip_z - 0.13), hip_z - 0.13))))
# capuz abaixado: rolo atras do pescoco
sphere((0, -0.085, neck_z - 0.035), (0.13, 0.075, 0.06)); finish(bpy.context.object, "Casaco", {"DEF-spine.003": 1.0})

# pescoco
tube([J["DEF-neck"][0], J["DEF-neck"][1]], [0.045, 0.042], ["DEF-neck", "DEF-neck"], "Pele", caps=False)

# bracos (mangas do casaco) + punho + maozinha redonda
for side in ("L", "R"):
    sh, ua, fa, hd = (J[f"DEF-shoulder.{side}"], J[f"DEF-upper_arm.{side}"], J[f"DEF-forearm.{side}"], J[f"DEF-hand.{side}"])
    tube([ua[0], fa[0], fa[1]], [0.058, 0.05, 0.047], [f"DEF-upper_arm.{side}", f"DEF-forearm.{side}"], "Casaco", ell=0.95)
    tube([fa[1] - (fa[1] - fa[0]).normalized() * 0.03, fa[1]], [0.053, 0.053], [f"DEF-forearm.{side}"] * 2, "CasacoEscuro", caps=False)
    if IZZY and ua[0].x < 0:   # lado da presilha: remendo de casaco com ponto vermelho aparente
        el = fa[0] + Vector((-0.045, -0.005, 0.0))
        sphere(el, (0.012, 0.042, 0.038)); finish(bpy.context.object, "Remendo", {f"DEF-forearm.{side}": 0.5, f"DEF-upper_arm.{side}": 0.5})
        for k in range(4):
            bpy.ops.mesh.primitive_cube_add(size=1, location=el + Vector((-0.012, -0.03 + k * 0.02, 0.0)), rotation=(math.radians(35 if k % 2 else -35), 0, 0))
            st = bpy.context.object; st.scale = (0.004, 0.005, 0.03)
            finish(st, "Linha", {f"DEF-forearm.{side}": 0.5, f"DEF-upper_arm.{side}": 0.5})
    hand_c = hd[0].lerp(hd[1], 0.6)
    sphere(hand_c, (0.05, 0.035, 0.04)); finish(bpy.context.object, "Pele", {f"DEF-hand.{side}": 1.0})

# pernas (calca) + botinhas
for side in ("L", "R"):
    th, sn, ft, to = J[f"DEF-thigh.{side}"], J[f"DEF-shin.{side}"], J[f"DEF-foot.{side}"], J[f"DEF-toe.{side}"]
    tube([th[0] + Vector((0, 0, -0.05)), sn[0], sn[1]], [0.07, 0.058, 0.052], [f"DEF-thigh.{side}", f"DEF-shin.{side}"], "Calca")
    boot_top = sn[0].lerp(sn[1], 0.62)   # botinha de cano curto
    tube([boot_top, sn[1]], [0.078, 0.068], [f"DEF-shin.{side}"] * 2, "Bota", caps=False)
    lathe([(boot_top.z - 0.002, 0.0), (boot_top.z - 0.002, 0.082), (boot_top.z + 0.022, 0.084), (boot_top.z + 0.022, 0.0)],
          x0=boot_top.x, y0=boot_top.y, ell=1.0, ring=24, weight_fn=lambda v, s=side: {f"DEF-shin.{s}": 1.0}, mat="Bota")
    foot_c = ft[0].lerp(to[1], 0.45); foot_c.z = 0.05
    sphere(foot_c, (0.07, 0.115, 0.058)); finish(bpy.context.object, "Bota", {f"DEF-foot.{side}": 0.6, f"DEF-toe.{side}": 0.4})
    sole = foot_c.copy(); sole.z = 0.014
    sphere(sole, (0.072, 0.118, 0.016)); finish(bpy.context.object, "Escuro", {f"DEF-foot.{side}": 0.6, f"DEF-toe.{side}": 0.4})

# ---------------- cabeca e rosto (boneco: olho baixo, rosto largo) ----------------
hb = J["DEF-head"][0]
HC = hb + Vector((0, 0.012, 0.215))
HR = Vector((0.24, 0.215, 0.215))   # mais larga que alta, ~3 cabecas de altura
HEAD = {"DEF-head": 1.0}
sphere(HC, HR, seg=48, rings=28); finish(bpy.context.object, "Pele", HEAD)
def face_y(x, z):
    q = 1 - ((x - HC.x) / HR.x) ** 2 - ((z - HC.z) / HR.z) ** 2
    return HC.y + HR.y * math.sqrt(max(q, 0.0))
EYE_Z = HC.z - 0.06   # olhos na metade de baixo do rosto: proporcao de boneco
for sx in (-1, 1):
    ex = sx * 0.082
    ey = face_y(ex, EYE_Z)
    sphere((ex, ey - 0.004, EYE_Z), (0.016, 0.008, 0.021), seg=30, rings=18); finish(bpy.context.object, "Olho", HEAD)   # olho de ponto, sem brilho
    bz = EYE_Z + 0.062 + (0.008 if sx < 0 and IZZY else 0.0)   # sobrancelha esquerda um tiquinho mais alta
    sphere((ex + sx * 0.003, face_y(ex, bz) - 0.001, bz), (0.02, 0.004, 0.006), rot=(0, sx * -8, 0)); finish(bpy.context.object, "Cabelo", HEAD)   # sobrancelha
    cx, cz = sx * 0.138, EYE_Z - 0.04
    sphere((cx, face_y(cx, cz) - 0.006, cz), (0.036, 0.008, 0.022)); finish(bpy.context.object, "Bochecha", HEAD)
    for k, (dx, dz) in enumerate(((-0.02, 0.012), (0.0, 0.0), (0.02, 0.014), (0.008, -0.016)) if IZZY else ()):   # sardas chapadas
        fx, fz = sx * (0.1 + dx), EYE_Z - 0.03 + dz
        sphere((fx, face_y(fx, fz) - 0.001, fz), (0.0042, 0.0012, 0.0042), seg=24, rings=15); finish(bpy.context.object, "Sarda", HEAD)
nz = EYE_Z - 0.03
sphere((0, face_y(0, nz) - 0.001, nz), (0.009, 0.006, 0.007)); finish(bpy.context.object, "Bochecha", HEAD)   # narizinho
for dx in ((-0.022, 0.022) if IZZY else ()):   # sardas no nariz
    sphere((dx, face_y(dx, nz + 0.006) - 0.001, nz + 0.006), (0.004, 0.0012, 0.004), seg=24, rings=15); finish(bpy.context.object, "Sarda", HEAD)
mz = EYE_Z - 0.066
smx, smr = (0.008, 12) if IZZY else (0.0, 0)   # Izzy: sorriso torto (identidade)
bpy.ops.mesh.primitive_torus_add(major_radius=0.016, minor_radius=0.0035, location=(smx, face_y(smx, mz) - 0.003, mz + 0.012),
                                 rotation=(math.radians(90), math.radians(smr), 0), major_segments=24, minor_segments=6)
smile = bpy.context.object
bm = bmesh.new(); bm.from_mesh(smile.data)
bmesh.ops.delete(bm, geom=[v for v in bm.verts if v.co.y > -0.004], context="VERTS")   # so a metade de baixo do anel
bm.to_mesh(smile.data); bm.free()
finish(smile, "Boca", HEAD)
if not IZZY:   # idosa: pes de galinha no canto dos olhos e vinco do sorriso, chapados
    for sx in (-1, 1):
        for k, (dz, ang) in enumerate(((0.012, 20), (-0.002, 0), (-0.016, -20))):
            rx, rz = sx * 0.122, EYE_Z + dz
            sphere((rx, face_y(rx, rz) - 0.001, rz), (0.013, 0.002, 0.0028), rot=(0, sx * ang, 0)); finish(bpy.context.object, "Ruga", HEAD)
        lx, lz = sx * 0.05, mz + 0.012
        sphere((lx, face_y(lx, lz) - 0.001, lz), (0.004, 0.002, 0.018), rot=(0, sx * 25, 0)); finish(bpy.context.object, "Ruga", HEAD)

# ---------------- cabelo em mechas grossas (brinquedo esculpido), nao casca lisa ----------------
# Calota rente + franja de lado + mechas que emolduram o rosto + atras puxado pro rabo de cavalo.
# Cada mecha tem o atributo "Tom": centro claro, bordas escuras = mecha pintada que le de longe.
def on_head(a, e, k=1.05):   # a: azimute em graus (0 = frente, + = lado +x); e: elevacao
    ar, er = math.radians(a), math.radians(e)
    return HC + Vector((math.sin(ar) * math.cos(er) * HR.x * k, math.cos(ar) * math.cos(er) * HR.y * k, math.sin(er) * HR.z * k))

SPRINGS = []   # (nome, pontos): mechas com osso de mola proprio (balanca andando e no vento)
def lock(path, widths, thick=0.45, weights=lambda i: HEAD, ring=14, mat="Cabelo", spring=None, dark=1.0, tip=0.2):
    """Mecha: secao eliptica achatada contra a cabeca (largura de lado, espessura pra fora).
    Ponta afinada (pincelada), dark < 1 = camada de baixo; spring = nome da cadeia de ossos da mecha."""
    verts, faces, tone, wts = [], [], [], []
    n = len(path)
    widths = [w * (1.0 if i / (n - 1) < 0.62 else 1.0 - (1.0 - tip) * ((i / (n - 1) - 0.62) / 0.38) ** 1.4) for i, w in enumerate(widths)]   # tip: largura da ponta (1 = rombuda)
    if spring:
        spring = spring.replace("-", "m")   # nome de osso/grupo sem sinal
        i1, i2 = int((n - 1) * 0.35), int((n - 1) * 0.68)
        if spring not in [s_ for s_, _ in SPRINGS]:   # camada de baixo reaproveita a cadeia da de cima: as duas mexem juntas
            SPRINGS.append((spring, [path[i1], path[i2], path[-1]]))
        def weights(i, i1=i1, i2=i2, sp=spring):
            if i <= i1: return HEAD
            if i <= i2:
                t = (i - i1) / max(i2 - i1, 1); return {"DEF-head": 1 - t, f"Hair_{sp}_1": t}
            t = (i - i2) / max(n - 1 - i2, 1); return {f"Hair_{sp}_1": 1 - t, f"Hair_{sp}_2": t}
    for i, c in enumerate(path):
        d = (path[min(i + 1, n - 1)] - path[max(i - 1, 0)]).normalized()
        out = c - HC; out = (out - d * out.dot(d)).normalized()
        side = d.cross(out).normalized()
        w = widths[i]
        for k in range(ring):
            ang = 2 * math.pi * k / ring
            verts.append(c + side * math.cos(ang) * w + out * math.sin(ang) * w * thick)
            tone.append(dark * (0.66 + 0.48 * max(0.0, math.sin(ang)) ** 1.5))   # borda escura separa as mechas
            wts.append(weights(i))
    for j in range(n - 1):
        for k in range(ring):
            a0 = j * ring + k
            faces.append((a0, j * ring + (k + 1) % ring, (j + 1) * ring + (k + 1) % ring, (j + 1) * ring + k))
    for end, j in ((0, 0), (1, n - 1)):   # tampa as pontas
        verts.append(path[j]); tone.append(0.9 * dark); wts.append(weights(j))
        ci = len(verts) - 1
        for k in range(ring):
            a, b = j * ring + k, j * ring + (k + 1) % ring
            faces.append((ci, b, a) if end == 0 else (ci, a, b))
    me = bpy.data.meshes.new("lock"); me.from_pydata(verts, [], faces)
    me.validate()
    o = bpy.data.objects.new("lock", me); scene.collection.objects.link(o)
    at = me.color_attributes.new("Tom", "FLOAT_COLOR", "POINT")
    for vi, t in enumerate(tone): at.data[vi].color = (t, t, t, 1.0)
    # UV "Mecha": v = raiz (0) a ponta (1), u = volta da secao espelhada (sem costura). Textura segue a mecha.
    vuv = []
    for i in range(n):
        for k in range(ring):
            vuv.append((0.5 - 0.5 * math.cos(2 * math.pi * k / ring), i / (n - 1)))
    vuv += [(0.5, 0.0), (0.5, 1.0)]
    ml = me.uv_layers.new(name="Mecha")
    for lp in me.loops:
        ml.data[lp.index].uv = vuv[lp.vertex_index]
    for vi, w in enumerate(wts):
        for bone, val in w.items(): group(o, bone).add([vi], val, "REPLACE")
    finish(o, mat)
    o["hair"] = True
    bpy.context.view_layer.objects.active = o
    bpy.ops.object.mode_set(mode="EDIT"); bpy.ops.mesh.select_all(action="SELECT"); bpy.ops.mesh.normals_make_consistent(inside=False)
    bpy.ops.object.mode_set(mode="OBJECT")
    return o

def sweep(a0, e0, a1, e1, steps=10, k0=1.05, puff=0.03, drop=0.0, curl=Vector()):
    """Caminho na superficie da cabeca de (a0,e0) a (a1,e1); drop: continua caindo reto (m) com curl na ponta."""
    pts = []
    for i in range(steps + 1):
        t = i / steps
        u = t * t * (3 - 2 * t)
        pts.append(on_head(a0 + (a1 - a0) * u, e0 + (e1 - e0) * t, k0 + puff * math.sin(math.pi * t)))
    if drop > 0:
        last = pts[-1]
        for i in range(1, 5):
            t = i / 4
            pts.append(last + Vector((0, 0, -drop * t)) + curl * t * t)
    return pts

# calota rente (o liso de baixo, puxado pra tras)
cap = sphere(HC + Vector((0, -0.01, 0.018)), (HR.x * 1.075, HR.y * 1.08, HR.z * 1.075), seg=48, rings=28)   # calota cobre a raiz das mechas: topo liso, sem espinho
bpy.context.view_layer.objects.active = cap
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
bm = bmesh.new(); bm.from_mesh(cap.data)
hairline = lambda co: co.y > HC.y + 0.03 and co.z < HC.z + 0.07 + 0.6 * max(0.0, abs(co.x) - 0.05) ** 1.2
bmesh.ops.delete(bm, geom=[v for v in bm.verts if hairline(v.co)], context="VERTS")
bm.to_mesh(cap.data); bm.free()
sol = cap.modifiers.new("sol", "SOLIDIFY"); sol.thickness = 0.015; sol.offset = -1
bpy.ops.object.modifier_apply(modifier="sol")
at = cap.data.color_attributes.new("Tom", "FLOAT_COLOR", "POINT")
for v in cap.data.vertices: at.data[v.index].color = (0.88, 0.88, 0.88, 1.0)
finish(cap, "Cabelo", HEAD)
cap["hair"] = True
# penteado: IZZY_HAIR = rabo (padrao) | chanel | coques
HAIR = os.environ.get("IZZY_HAIR", "longo" if IZZY else "coque_alto")
def drop_lock(a, e0, length, w0, w1, curl=0.03, steps=12, spring=None, wave=0.018, tip=0.6):
    """Bloco de cabelo que cai do cocuruto: onda larga (nao fio), ponta rombuda virando pra fora (docs/cabelo-izzy)."""
    pts = sweep(a * 0.5, e0, a, -5, steps=8, k0=1.06, puff=0.03)
    last = pts[-1]; out = (last - HC); out.z = 0; out = out.normalized()
    side = Vector((0, 0, 1)).cross(out).normalized()
    ph = a * 0.07
    for i in range(1, 6):
        t = i / 5
        pts.append(last + Vector((0, 0, -length * t)) - out * curl * t * t + side * wave * math.sin(t * math.pi * 1.6 + ph) * t)
    n = len(pts)
    lock(pts, [w0 + (w1 - w0) * math.sin(math.pi * min(i / (n - 1) * 1.1, 1.0)) for i in range(n)], thick=0.85, spring=spring, tip=tip)   # bloco grosso
    # camada de baixo: mais escura e por dentro, aparece entre os blocos; mesma cadeia de ossos (nao abre buraco)
    lock([HC + (p - HC) * 0.96 for p in pts], [0.85 * (w0 + (w1 - w0) * math.sin(math.pi * min(i / (n - 1) * 1.1, 1.0))) for i in range(n)],
         thick=0.55, dark=0.72, spring=spring, tip=tip)
if HAIR == "chanel":
    # chanel: casca redonda ate o queixo (mechas largas lado a lado) + franja reta grossa
    for a in range(60, 301, 20):
        drop_lock(a, 80, 0.12 if 120 <= a <= 240 else 0.14, 0.05, 0.075, spring=f"ch{a}")
    for j in range(6):   # franja reta: corte na altura da sobrancelha
        x = -50 + j * 20
        pts = sweep(x * 0.4, 78, x, 30, steps=10, k0=1.06, puff=0.04)
        lock(pts, [0.04 + 0.02 * math.sin(math.pi * i / 10) for i in range(11)], thick=0.6)
elif HAIR == "longo":
    for k, a in enumerate(range(108, 253, 24)):   # costas: 7 blocos largos (7 cadeias, doc do cabelo), comprimentos desiguais
        drop_lock(a, 80, (0.34, 0.38, 0.35, 0.39, 0.36, 0.38, 0.33)[k], 0.1, 0.145, curl=-0.07, steps=12, spring=f"lg{a}")   # massa mais larga que os ombros
    for sx in (-1, 1):              # lados: na frente do ombro ate o peito, ponta virando pra fora
        for a, ln in ((84, 0.26), (100, 0.3)):   # ao lado da bochecha, nunca na frente do rosto
            drop_lock(sx * a, 78, ln + (0.02 if sx > 0 else 0.0), 0.07, 0.105, curl=-0.05, spring=f"lf{sx}{a}", wave=0.01)
elif HAIR == "coques":
    # dois coques baixos atras das orelhas, risca no meio, mechinhas soltas no rosto
    for sx in (-1, 1):
        for j in range(3):
            pts = sweep(sx * 2, 80, sx * (40 + j * 14), 24 - j * 6, steps=10, k0=1.05, puff=0.035)
            lock(pts, [0.035 + 0.03 * math.sin(math.pi * min(i / 10 * 1.2, 1.0)) for i in range(11)], thick=0.5)
        for a in range(100, 181, 20):   # laterais e nuca puxadas pro coque
            pts = sweep(sx * a, 60 if a < 150 else -20, sx * 125, -8, steps=8, k0=1.045, puff=0.015)
            lock(pts, [0.045 - 0.02 * (i / 8) for i in range(9)], thick=0.4)
        bun = on_head(sx * 125, -12, 1.18)
        sphere(bun, (0.085, 0.085, 0.08)); finish(bpy.context.object, "Cabelo", HEAD); bpy.context.object["hair"] = True
        bpy.ops.mesh.primitive_torus_add(major_radius=0.07, minor_radius=0.02, location=bun + (bun - HC).normalized() * 0.03,
                                         rotation=(0, math.radians(sx * 90), 0), major_segments=20, minor_segments=8)
        finish(bpy.context.object, "Cabelo", HEAD); bpy.context.object["hair"] = True   # volta do coque
        bpy.ops.mesh.primitive_torus_add(major_radius=0.05, minor_radius=0.014, location=on_head(sx * 108, -8, 1.08),
                                         rotation=(0, math.radians(sx * 90), 0), major_segments=20, minor_segments=8)
        finish(bpy.context.object, "Cachecol", HEAD)   # elastico
        pts = sweep(sx * 62, 40, sx * 74, -20, steps=8, k0=1.05, puff=0.01, drop=0.07, curl=Vector((-sx * 0.012, 0.02, 0)))
        lock(pts, [0.016 + 0.01 * math.sin(math.pi * i / (len(pts) - 1)) for i in range(len(pts))], thick=0.5, spring=f"solta{sx}")   # mechinha solta
# franja de lado: 4 mechas saindo da risca (esquerda) e varrendo a testa
for j in (range(4) if HAIR in ("rabo", "longo") else ()):
    pts = sweep(-38 + j * 5, 74, -50 + j * 34, (22 - 5 * (j % 2)) if j != 2 else 8, steps=12, k0=1.05, puff=0.035)   # gomo 2 cai mais (assimetria)
    lock(pts, [0.036 + 0.04 * math.sin(math.pi * min(i / 12 * 1.15, 1.0)) + 0.006 for i in range(13)], thick=0.6, spring=f"franja{j}", tip=0.45)
# mechas que emolduram o rosto, ate o queixo, ponta virando pra dentro
for sx in ((-1, 1) if HAIR == "rabo" else ()):
    for a, drop in ((70, 0.09), (92, 0.06)):
        pts = sweep(sx * (a - 15), 70, sx * a, -12, steps=10, k0=1.05, puff=0.02, drop=drop, curl=Vector((-sx * 0.01, 0.025, 0)))
        n = len(pts)
        lock(pts, [0.03 + 0.03 * math.sin(math.pi * min(i / (n - 1) * 1.3, 1.0)) + 0.004 for i in range(n)], thick=0.5, spring=f"rosto{sx}{a}")
# atras: mechas da nuca subindo pro rabo de cavalo (cabelo puxado)
for a in ((130, 155, 180, 205, 230) if HAIR == "rabo" else ()):
    pts = sweep(a, -28, 180 + (a - 180) * 0.25, 52, steps=10, k0=1.045, puff=0.015)
    lock(pts, [0.05 - 0.025 * (i / 10) for i in range(11)], thick=0.4)
def over(a0, e0, a1, e1, steps=12, k=1.065, puff=0.02):
    """Caminho por cima da cabeca (arco maximo), nao em volta como o sweep: mecha que cruza o cocuruto."""
    d = lambda a, e: Vector((math.sin(math.radians(a)) * math.cos(math.radians(e)), math.cos(math.radians(a)) * math.cos(math.radians(e)), math.sin(math.radians(e))))
    u0, u1 = d(a0, e0), d(a1, e1)
    w = u0.angle(u1)
    pts = []
    for i in range(steps + 1):
        t = i / steps
        u = (u0 * math.sin((1 - t) * w) + u1 * math.sin(t * w)) / math.sin(w)
        kk = k + puff * math.sin(math.pi * t)
        pts.append(HC + Vector((u.x * HR.x * kk, u.y * HR.y * kk, u.z * HR.z * kk)))
    return pts
# topo do rabo: mechas largas da testa e dos lados puxadas pra base do rabo (cabelo penteado, nao calota lisa)
for j, a in enumerate((-75, -50, -25, 0, 25, 50, 75, -105, 105) if HAIR == "rabo" else ()):
    pts = over(a, 48 if abs(a) <= 75 else 28, 180 + a * 0.12, 40)
    lock(pts, [0.045 - 0.022 * (i / 12) ** 1.3 for i in range(13)], thick=0.35, dark=0.9 if j % 2 else 1.0)
for j, a in enumerate((-80, -55, -30, -8, 14, 36, 58, 82, -110, 110, -140, 140) if HAIR == "coque_alto" else ()):
    pts = over(a, 30 if abs(a) <= 82 else (0 if abs(a) < 130 else -15), 180, 58, k=1.075)   # tudo puxado pro coque, rente a calota
    lock(pts, [0.05 - 0.02 * (i / 12) ** 1.3 for i in range(13)], thick=0.45, dark=0.92 if j % 2 else 1.0)
if HAIR == "coque_alto":
    bun = on_head(180, 58, 1.22)
    sphere(bun, (0.09, 0.085, 0.08)); finish(bpy.context.object, "Cabelo", HEAD); bpy.context.object["hair"] = True
    bpy.ops.mesh.primitive_torus_add(major_radius=0.07, minor_radius=0.022, location=bun + (bun - HC).normalized() * 0.025,
                                     rotation=(math.radians(40), 0, 0), major_segments=18, minor_segments=8)
    finish(bpy.context.object, "Cabelo", HEAD); bpy.context.object["hair"] = True
for k, (a, e, ta) in enumerate(()):   # v3: sem fio solto (nada de fio individual)
    p0 = on_head(a, e, 1.06)   # fio solto quase deitado, pra tras: em pe virava chifre visto de frente
    pts = [p0 + (p0 - HC).normalized() * 0.03 * (i / 6) + Vector((math.sin(math.radians(ta)) * 0.05, -0.06, 0)) * (i / 6) ** 2 for i in range(7)]
    lock(pts, [0.012 - 0.004 * (i / 6) for i in range(7)], thick=0.6, spring=f"fio{k}")
# presilha de flor amarela, so do lado -x (sempre o mesmo lado)
if IZZY:
    fc = on_head(-62, 52, 1.1) if HAIR != "coques" else on_head(-48, 50, 1.11)
    fo = (fc - HC).normalized(); fu = fo.cross(Vector((0, 0, 1))).normalized(); fv_ = fo.cross(fu)
    for k in range(5):
        ang = 2 * math.pi * k / 5
        sphere(fc + (fu * math.cos(ang) + fv_ * math.sin(ang)) * 0.019, (0.013, 0.013, 0.013)); finish(bpy.context.object, "Flor", HEAD)
    sphere(fc + fo * 0.006, (0.009, 0.009, 0.009)); finish(bpy.context.object, "Metal", HEAD)
else:   # oculos redondos dourados (aro fino), ponte e hastes ate a orelha
    for sx in (-1, 1):
        ex = sx * 0.082
        bpy.ops.mesh.primitive_torus_add(major_radius=0.034, minor_radius=0.0035, location=(ex, face_y(ex, EYE_Z) + 0.012, EYE_Z),
                                         rotation=(math.radians(90), 0, 0), major_segments=16, minor_segments=4)
        finish(bpy.context.object, "Metal", HEAD)
        tube([Vector((sx * 0.116, face_y(sx * 0.116, EYE_Z) + 0.008, EYE_Z)), Vector((sx * HR.x * 1.0, HC.y - 0.02, EYE_Z + 0.005))],
             [0.003, 0.003], ["DEF-head"] * 2, "Metal", ring=6, steps=2, caps=False)
    tube([Vector((-0.048, face_y(0, EYE_Z) + 0.014, EYE_Z + 0.006)), Vector((0.048, face_y(0, EYE_Z) + 0.014, EYE_Z + 0.006))],
         [0.003, 0.003], ["DEF-head"] * 2, "Metal", ring=6, steps=2, caps=False)

bpy.context.view_layer.objects.active = rig
bpy.ops.object.mode_set(mode="EDIT")
eb = rig.data.edit_bones
def chain(name, pts, parent_name):
    parent = eb[parent_name]
    for k in range(len(pts) - 1):
        b = eb.new(f"Hair_{name}_{k + 1}")
        b.head, b.tail = Mi @ pts[k], Mi @ pts[k + 1]
        b.parent = parent; b.use_connect = k > 0
        parent = b
# rabo de cavalo alto: sai do topo de tras e cai nas costas
PT = [HC + Vector((0, -HR.y * 0.95, HR.z * 0.72)), HC + Vector((0, -HR.y * 1.6, HR.z * 0.74)),
      HC + Vector((0, -HR.y * 1.9, HR.z * 0.22)), HC + Vector((0, -HR.y * 1.85, -HR.z * 0.35))]   # sai bem pra tras: le da camera de tras
if HAIR == "rabo": chain("rabo", PT, "DEF-head")
for nm, pts in SPRINGS:
    chain(nm, pts, "DEF-head")
# ponta do cachecol: cai na frente, do lado esquerdo
SC = [Vector((0.07, 0.12, neck_z - 0.04)), Vector((0.08, 0.15, neck_z - 0.14)), Vector((0.085, 0.165, neck_z - 0.25))]
chain("cachecol", SC, "DEF-spine.003")
# lanterna pendurada na alca da mochila, lado direito do peito
LT = [Vector((0.125, -0.2, hip_z + 0.13)), Vector((0.135, -0.205, hip_z + 0.04))]   # v3: chaveiro de novelo do lado da mochila
chain("lanterna", LT, "DEF-spine.002")
bpy.ops.object.mode_set(mode="OBJECT")

# rabo de cavalo grosso + elastico
PTS = [PT[i].lerp(PT[i + 1], t / 4) for i in range(3) for t in range(4)] + [PT[3]]
for off, wk in (((Vector(), 1.25), (Vector((0.035, 0.01, -0.01)), 0.9), (Vector((-0.035, 0.01, -0.015)), 0.9)) if HAIR == "rabo" else ()):   # 3 mechas torcidas = rabo cheio
    lock([p + off * math.sin(math.pi * i / 12) for i, p in enumerate(PTS)],
         [wk * (0.05 + 0.035 * math.sin(math.pi * min(i / 12 * 1.4, 1.0)) - 0.02 * (i / 12) ** 2) for i in range(13)], thick=0.75,
         weights=lambda i: {f"Hair_rabo_{min(i // 4, 2) + 1}": 1.0})
if HAIR == "rabo":
    bpy.ops.mesh.primitive_torus_add(major_radius=0.05, minor_radius=0.016, location=PT[0].lerp(PT[1], 0.25), major_segments=20, minor_segments=8,
                                     rotation=(math.radians(60), 0, 0))
    finish(bpy.context.object, "Cachecol", HEAD)

# ---------------- acessorios ----------------
# cachecol vermelho (fio vermelho da identidade) + ponta com mola
lathe([(neck_z - 0.055, 0.0), (neck_z - 0.055, 0.13), (neck_z - 0.01, 0.15), (neck_z + 0.04, 0.138), (neck_z + 0.075, 0.09), (neck_z + 0.085, 0.0)],   # cachecol gordo de trico (folha)
      ell=0.92, weight_fn=lambda v: {"DEF-spine.003": 0.6, "DEF-neck": 0.4}, mat="Cachecol")
if IZZY: tube(SC, [0.048, 0.045, 0.04], ["Hair_cachecol_1", "Hair_cachecol_2"], "Cachecol", ell=0.4)
for k in (range(5) if IZZY else ()):   # franjinha na ponta (Dona Cida: so a gola do xale)
    x = SC[-1].x - 0.024 + k * 0.012
    tube([Vector((x, SC[-1].y, SC[-1].z)), Vector((x, SC[-1].y + 0.004, SC[-1].z - 0.035))], [0.006, 0.005], ["Hair_cachecol_2"] * 2, "Cachecol", ring=8, steps=2)

def box(loc, size, mat, w, bevel=0.03, rot=(0, 0, 0)):
    bpy.ops.mesh.primitive_cube_add(size=1, location=loc, rotation=[math.radians(a) for a in rot])
    o = bpy.context.object; o.scale = size
    bv = o.modifiers.new("bv", "BEVEL"); bv.width = bevel; bv.segments = 1   # chanfro de uma faceta: canto gasto, nao arredondado
    bpy.context.view_layer.objects.active = o; bpy.ops.object.modifier_apply(modifier="bv")
    return finish(o, mat, w)

if IZZY:
    # fiozinho vermelho solto na ponta do cachecol (identidade: o fio vermelho)
    tube([SC[-1] + Vector((0.012, 0.0, -0.03)), SC[-1] + Vector((0.02, 0.01, -0.07)), SC[-1] + Vector((0.008, 0.016, -0.1))],
         [0.003, 0.003, 0.0025], ["Hair_cachecol_2"] * 2, "Linha", ring=6, steps=2)

if IZZY:
    # mochilinha de couro marrom nas costas (a caixa de transporte so aparece na mao, com gato dentro)
    BACK = {"DEF-spine.002": 1.0}
    by0 = -0.18
    box((0, by0, hip_z + 0.22), (0.24, 0.12, 0.26), "Mochila", BACK, bevel=0.03)
    box((0, by0 - 0.062, hip_z + 0.29), (0.25, 0.02, 0.13), "Cinto", BACK, bevel=0.008)        # aba mais escura
    box((0, by0 - 0.075, hip_z + 0.235), (0.04, 0.01, 0.035), "Metal", BACK, bevel=0.004)      # fecho dourado
    box((0, by0 - 0.064, hip_z + 0.15), (0.16, 0.02, 0.08), "Mochila", BACK, bevel=0.01)       # bolso da frente
    for sx in (-1, 1):   # alcas pelos ombros
        tube([Vector((sx * 0.085, -0.12, hip_z + 0.33)), Vector((sx * 0.095, -0.02, neck_z - 0.005)), Vector((sx * 0.1, 0.1, hip_z + 0.33)),
              Vector((sx * 0.105, 0.135, hip_z + 0.16))], [0.016, 0.016, 0.016, 0.016],
             ["DEF-spine.002", "DEF-spine.003", "DEF-spine.002"], "Cinto", ell=0.45, caps=False)
    # chaveiro de novelo amarelo (balanca com mola)
    KW = {"Hair_lanterna_1": 1.0}
    tube([LT[0], LT[1] + Vector((0, 0, 0.04))], [0.004, 0.004], ["Hair_lanterna_1"] * 2, "Metal", ring=6, steps=2)
    sphere(LT[1], (0.042, 0.042, 0.042)); finish(bpy.context.object, "Novelo", KW)
    for k in range(3):   # voltas de fio por cima do novelo
        bpy.ops.mesh.primitive_torus_add(major_radius=0.041, minor_radius=0.004, location=LT[1], major_segments=10, minor_segments=4,
                                         rotation=(math.radians(30 + 50 * k), math.radians(60 * k), 0))
        finish(bpy.context.object, "Remendo", KW)
    tube([LT[1] + Vector((0.03, 0, -0.03)), LT[1] + Vector((0.05, 0.0, -0.07))], [0.004, 0.003], ["Hair_lanterna_1"] * 2, "Novelo", ring=6, steps=2)

# ---------------- cabelo numa massa so (brinquedo esculpido) ----------------
# Calota + mechas + rabo de cavalo se fundem (remesh) e suavizam: as mechas viram sulcos e volumes de uma
# peca so, sem peca boiando. Pesos (cabeca/rabo de cavalo), tom das mechas e UV "Mecha" voltam por proximidade.
def fuse_hair(objs):
    bpy.ops.object.select_all(action="DESELECT")
    for o in objs: o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.object.join()
    src = bpy.context.object
    hair = src.copy(); hair.data = src.data.copy(); scene.collection.objects.link(hair)
    for g in list(hair.vertex_groups): hair.vertex_groups.remove(g)
    bpy.ops.object.select_all(action="DESELECT"); hair.select_set(True); bpy.context.view_layer.objects.active = hair
    rm = hair.modifiers.new("rm", "REMESH"); rm.mode = "VOXEL"; rm.voxel_size = 0.004
    bpy.ops.object.modifier_apply(modifier="rm")
    sm = hair.modifiers.new("sm", "SMOOTH"); sm.factor = 0.5; sm.iterations = 5
    bpy.ops.object.modifier_apply(modifier="sm")
    dc = hair.modifiers.new("dc", "DECIMATE"); dc.ratio = min(1.0, 9000 / max(len(hair.data.polygons), 1))
    bpy.ops.object.modifier_apply(modifier="dc")
    hair.data.uv_layers.new(name="Mecha")
    dt = hair.modifiers.new("dt", "DATA_TRANSFER"); dt.object = src
    dt.use_vert_data = True; dt.data_types_verts = {"VGROUP_WEIGHTS", "COLOR_VERTEX"}; dt.vert_mapping = "POLYINTERP_NEAREST"
    dt.use_loop_data = True; dt.data_types_loops = {"UV"}; dt.loop_mapping = "POLYINTERP_NEAREST"
    dt.layers_uv_select_src = "Mecha"; dt.layers_uv_select_dst = "Mecha"
    bpy.ops.object.datalayout_transfer(modifier="dt")
    bpy.ops.object.modifier_apply(modifier="dt")
    hair.data.materials.clear(); hair.data.materials.append(MATS["Cabelo"])
    for p_ in hair.data.polygons: p_.use_smooth = True; p_.material_index = 0
    bpy.data.objects.remove(src)
    return hair
# shortcut: fuse_hair fica sem uso (fundir virava capacete); apagar quando o penteado fechar

# ---------------- junta, liga ao esqueleto, escala 1,70 m ----------------
bpy.ops.object.select_all(action="DESELECT")
for o in parts:
    o.select_set(True)
bpy.context.view_layer.objects.active = parts[0]
bpy.ops.object.join()
izzy = bpy.context.object
izzy.name = izzy.data.name = "Izzy_Malha"
hm = izzy.data.color_attributes.new("HairMask", "BYTE_COLOR", "POINT")
hair_slots = {i for i, m in enumerate(izzy.data.materials) if m and m.name.startswith("Cabelo")}
hv = {v for p_ in izzy.data.polygons if p_.material_index in hair_slots for v in p_.vertices}
for v in izzy.data.vertices: hm.data[v.index].color = (1, 1, 1, 1) if v.index in hv else (0, 0, 0, 1)   # mesmo nome da v1: troca direta   # nao colide com o GameObject "Izzy" da cena
izzy.parent = rig
izzy.matrix_parent_inverse = rig.matrix_world.inverted()
mod = izzy.modifiers.new("Armature", "ARMATURE"); mod.object = rig

bpy.context.view_layer.update()
top = (HC + Vector((0, 0, HR.z * 1.05))).z   # topo da cabeca/cabelo; fio solto nao conta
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
    elif kind == "fios":       # cabelo: fios correm ao longo de cada mecha (UV "Mecha"), raiz escura, ponta clara
        uvm = N.new("ShaderNodeUVMap"); uvm.uv_map = "Mecha"
        su = N.new("ShaderNodeSeparateXYZ"); L.new(uvm.outputs["UV"], su.inputs["Vector"])
        cu = N.new("ShaderNodeCombineXYZ")
        mu = N.new("ShaderNodeMath"); mu.operation = "MULTIPLY"; mu.inputs[1].default_value = 22.0
        mv = N.new("ShaderNodeMath"); mv.operation = "MULTIPLY"; mv.inputs[1].default_value = 0.8
        L.new(su.outputs["X"], mu.inputs[0]); L.new(su.outputs["Y"], mv.inputs[0])
        L.new(mu.outputs[0], cu.inputs["X"]); L.new(mv.outputs[0], cu.inputs["Y"])
        fib = N.new("ShaderNodeTexNoise"); fib.inputs["Scale"].default_value = 1.0; fib.inputs["Detail"].default_value = 2.0
        L.new(cu.outputs["Vector"], fib.inputs["Vector"])
        col = ramp(fib.outputs["Fac"], [(0.3, shade(0.8)), (0.5, base[:3]), (0.7, shade(1.18))])
        root = ramp(su.outputs["Y"], [(0.0, (0.72, 0.72, 0.75)), (0.35, (1.0, 1.0, 1.0)), (1.0, (1.1, 1.08, 1.05))])
        col = mix(col, root, 1.0)
        # faixa de brilho (anel) em volta da cabeca, em zigue-zague pelos fios
        # shortcut: brilho assado (fixo); se quiser que siga a luz, vira um passe no Whiskers/Toon com mascara de cabelo
        sep = N.new("ShaderNodeSeparateXYZ"); L.new(tc.outputs["Object"], sep.inputs["Vector"])
        zz = N.new("ShaderNodeMath"); zz.operation = "MULTIPLY_ADD"; zz.inputs[1].default_value = 0.03
        L.new(fib.outputs["Fac"], zz.inputs[0]); L.new(sep.outputs["Z"], zz.inputs[2])
        z0 = (HC.z + 0.12) * k
        band = N.new("ShaderNodeMapRange"); L.new(zz.outputs[0], band.inputs["Value"])
        band.inputs["From Min"].default_value = z0 - 0.035; band.inputs["From Max"].default_value = z0 + 0.035
        sheen = ramp(band.outputs["Result"], [(0.0, (1, 1, 1)), (0.35, (1, 1, 1)), (0.5, (1.45, 1.32, 1.25)), (0.65, (1, 1, 1)), (1.0, (1, 1, 1))])
        col = mix(col, sheen, 1.0)
        L.new(col, bsdf.inputs["Base Color"]); bump(fib.outputs["Fac"], 0.8, 0.003)
    elif kind == "lona":       # capa de chuva: lona encerada, trama fina + manchas de cera mais claras
        w = tex("ShaderNodeTexWave", mapped((1, 1, 1)), Scale=120.0, Distortion=0.6, _bands_direction="DIAGONAL")
        n = tex("ShaderNodeTexNoise", mapped((1, 1, 1)), Scale=5.0, Detail=2.0)
        col = ramp(n.outputs["Fac"], [(0.35, shade(0.94)), (0.7, shade(1.07))])
        L.new(col, bsdf.inputs["Base Color"]); bump(w.outputs["Fac"], 0.15)
    elif kind == "plastico":   # caixa de transporte: liso, riscos leves de uso
        n = tex("ShaderNodeTexNoise", mapped((1, 1, 6)), Scale=14.0, Detail=1.0)
        col = ramp(n.outputs["Fac"], [(0.4, shade(0.96)), (0.65, shade(1.03))])
        L.new(col, bsdf.inputs["Base Color"])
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
        if kind == "lona":
            col = PL.folds(N, L, tc, col, scale=3.5, crease=0.92)
            col = PL.strokes(N, L, tc, col, (7, 7, 3.0), 0.05)
        elif kind == "plastico":
            col = PL.strokes(N, L, tc, col, (10, 10, 10), 0.04)
        elif kind == "sarja":
            if mat.name.startswith("Casaco"):
                col = PL.folds(N, L, tc, col, scale=7.0)
            col = PL.strokes(N, L, tc, col, (9, 9, 2.2), 0.05)
        elif kind == "fios":   # mechas largas pintadas, nao fio a fio (fio fino virava veio de madeira)
            tom = N.new("ShaderNodeAttribute"); tom.attribute_name = "Tom"   # cor cinza: Fac = tom
            none = N.new("ShaderNodeMath"); none.operation = "LESS_THAN"; none.inputs[1].default_value = 0.01
            L.new(tom.outputs["Fac"], none.inputs[0])
            fix = N.new("ShaderNodeMath"); fix.operation = "ADD"   # malha sem o atributo (0) fica neutra (1)
            L.new(tom.outputs["Fac"], fix.inputs[0]); L.new(none.outputs[0], fix.inputs[1])
            mt = N.new("ShaderNodeMix"); mt.data_type = "RGBA"; mt.blend_type = "MULTIPLY"; mt.inputs["Factor"].default_value = 1.0
            L.new(col, mt.inputs[6]); L.new(fix.outputs[0], mt.inputs[7]); col = mt.outputs[2]
        elif kind in ("couro", "trico", "jeans"):
            col = PL.strokes(N, L, tc, col, (12, 12, 5), 0.04)
        col = PL.light(N, L, col, 0.6 if kind == "pele" else 1.0)
        L.new(col, bsdf.inputs["Base Color"])

KIND = {}   # v3: cor chapada fosca, sem tecido/fio procedural (textura quase zero)
for m in izzy.data.materials:
    if m.name in KIND:
        build_surface(m, KIND[m.name])

# UV automatico e bake de cor + relevo (normal map) em uma imagem so
bpy.ops.object.select_all(action="DESELECT")
izzy.select_set(True); bpy.context.view_layer.objects.active = izzy
uvs = izzy.data.uv_layers
bake_uv = uvs.get("UVMap") or uvs.new(name="UVMap")
uvs.active = bake_uv; bake_uv.active_render = True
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
albedo, normal = bake_textures(izzy, target, TEX_RES, os.path.join(TEX_DIR, f"{NAME}_Albedo.png"),
                               os.path.join(TEX_DIR, f"{NAME}_Normal.png"), ao_dist=0.08, ao_strength=0.15)   # so contato leve, sem degrade de render
print(f"[izzy] texturas assadas em {TEX_DIR}")

# Material unico com as texturas (o FBX leva so ele; na Unity vira URP Lit com cor + normal).
final = bpy.data.materials.new(f"{NAME}_Cozy")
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
if izzy.data.color_attributes.get("Tom"):   # so serviu pro bake; no FBX a cor por vertice e a HairMask
    izzy.data.color_attributes.remove(izzy.data.color_attributes["Tom"])
izzy.data.color_attributes.active_color = izzy.data.color_attributes["HairMask"]
izzy.data.color_attributes.render_color_index = izzy.data.color_attributes.active_color_index
if izzy.data.uv_layers.get("Mecha"):   # so serviu pro bake; no FBX o UV0 tem que ser o do bake
    izzy.data.uv_layers.remove(izzy.data.uv_layers["Mecha"])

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
    scene.render.filepath = f"{PREVIEW_DIR}/{CHAR}_{name}.png"
    bpy.ops.render.render(write_still=True)
shot("frente", (1.3, 4.0, 1.4))
shot("costas", (-1.2, -4.0, 1.4))
shot("rosto", (0.3, 1.5, 1.4), target=(0, 0, 1.3), lens=60)
shot("jogo", (0, -11 * math.cos(math.radians(42)), 11 * math.sin(math.radians(42)) + 0.9), target=(0, 0, 0.8), lens=60)
shot("lado", (4.0, 0.3, 1.3))
shot("tresq", (-2.6, -2.6, 1.9), target=(0, 0, 1.2), lens=60)

# andando (Walk_Loop da UAL, so rotacoes): conferir se a roupa fura no passo
if WALK:
    rig.animation_data_create(); rig.animation_data.action = WALK
    if hasattr(rig.animation_data, "action_slot") and WALK.slots: rig.animation_data.action_slot = WALK.slots[0]
    f0, f1 = WALK.frame_range
    for k, t in enumerate((0.25, 0.5)):
        scene.frame_set(int(f0 + (f1 - f0) * t))
        rot = {pb.name: pb.rotation_quaternion.copy() for pb in rig.pose.bones}
        rig.animation_data.action = None
        for pb in rig.pose.bones:
            pb.rotation_mode = "QUATERNION"; pb.rotation_quaternion = rot[pb.name]; pb.location = (0, 0, 0)
        bpy.context.view_layer.update()
        shot(f"andar{k}", (4.0, 0.6, 1.1))
        shot(f"andar{k}_frente", (1.2, 4.0, 1.1))
        rig.animation_data.action = WALK
        if hasattr(rig.animation_data, "action_slot") and WALK.slots: rig.animation_data.action_slot = WALK.slots[0]
