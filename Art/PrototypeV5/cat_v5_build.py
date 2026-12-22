# Whiskers V5: familia de gatos com silhueta arredondada, marcas pintadas, mechas curtas e 11 acoes.
# Rig comum: coluna, orelhas, quatro patas, cauda segmentada e cadeias Fur_* para mola secundária.
# Uso: blender --background --factory-startup --python cat_v5_build.py -- <saida_unity> <previews> <gatos...>
# Frente = -Y no Blender; exportação FBX orientada para o +Z do Unity.
import bpy, bmesh, sys, os, math
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from bake_finish import bake_textures
from mathutils import Vector

OUT_DIR, PREVIEW_DIR, *NAMES = sys.argv[sys.argv.index("--") + 1:]
FPS = 30

# ---------------- fichas ----------------
COLLAR, PENDANT = "#E9A52C", "#C9463D"   # amarelo mostarda da Izzy + novelo vermelho (marca)
CATS = {
    # Mel, gata de rua calma (Dona Cida a procura): laranja rajada. Sem coleira.
    # assimetria: meia branca so na pata dianteira esquerda; marca: ponta do rabo branca; vivido: falta um bigode.
    "Mel": dict(base="#E9A55A", stripe="#C46F2C", stripes=0.65, white="#FBF3E6",
                white_parts={"peito", "focinho", "barriga", "pata_FL"}, fluff=1.0, build=1.0,
                tail_tip="#FBF3E6", missing_whisker=True, fur_mm=9, eye="#536B4B"),
    # Fumaca, gato de rua curioso/noturno: cinza esfumacado, quase liso, mais peludo. Sem coleira.
    # assimetria: tufo de bochecha maior de um lado; marca: orelha direita com corte em V (castracao de rua);
    # vivido: ponta da orelha esquerda dobrada. Ponta do rabo mais escura.
    "Fumaça": dict(base="#868A96", stripe="#6A6E79", stripes=0.18, white="#C8CBD4",
                   white_parts={"peito", "focinho"}, fluff=1.35, build=1.05,
                   tail_tip="#5A5D68", cheek_big="L", ear_v="R", ear_fold="L", fur_mm=18, eye="#B57B3D"),
    # Os 4 gatos da Izzy (GDD 19.1), coleira amarela com pingente.
    # Theo: laranja rajado, o mais velho, gordinho e dorminhoco.
    # assimetria: orelha esquerda mais caida; marca: queixo branco; vivido: papada e barriga de quem dorme no sol.
    "Theo": dict(base="#D88A4A", stripe="#A9622A", stripes=0.6, white="#F6E6CF",
                 white_parts={"peito"}, spots=[((0, -0.3, 0.29), 0.035)], fluff=1.15, build=1.3,
                 ear_droop="L", collar=True, fur_mm=12, eye="#6B5136"),
    # Gael: frajola (preto e branco), brincalhao.
    # assimetria: mascara branca torta (so do lado direito do focinho); marca: luvas brancas nas 4 patas;
    # vivido: ponta do rabo preta com tufo arrepiado.
    "Gael": dict(base="#2F2B30", stripe="#2F2B30", stripes=0.0, white="#F4EFE6",
                 white_parts={"peito", "patas", "barriga"}, spots=[((-0.03, -0.31, 0.31), 0.045), ((-0.05, -0.29, 0.35), 0.03)],
                 fluff=1.0, build=1.0, tail_tuft=True, collar=True, fur_mm=7, eye="#53463D"),
    # Heitor: cinza escuro, reservado e timido.
    # assimetria: mancha clara sobre o olho esquerdo; marca: gota clara no peito fora do centro;
    # vivido: orelhas um pouco pra tras (sempre desconfiado).
    "Heitor": dict(base="#55585F", stripe="#45474E", stripes=0.22, white="#8E9198",
                   white_parts=set(), spots=[((0.062, -0.29, 0.40), 0.022), ((0.03, -0.16, 0.17), 0.035)],
                   fluff=1.2, build=1.08, ears_back=True, collar=True, fur_mm=9, eye="#D09B55"),
    # Graveto: preto e magrinho, resgatado por ultimo, ainda com jeito de rua.
    # assimetria: orelha esquerda com rasgadinho em V (briga de rua); marca: medalha branca pequena no peito;
    # vivido: magro, costela e rabo finos.
    "Graveto": dict(base="#24212A", stripe="#24212A", stripes=0.0, white="#EDE7DD",
                    white_parts=set(), spots=[((0, -0.17, 0.16), 0.022)], fluff=0.85, build=0.82,
                    ear_v="L", collar=True, fur_mm=6, eye="#B99563"),
    # Rei: estatua da Praca dos Gatos (vira cobre na Unity). Bem gordo e peludao; cor so serve de base.
    "Rei": dict(base="#B87333", stripe="#9A5E28", stripes=0.3, white="#C98A4A",
                white_parts={"peito", "bochecha"}, fluff=1.7, build=1.75, coon=True, fur_mm=30, eye="#9C783A"),   # maine coon
}

def lin(h):
    h = h.lstrip("#")
    c = [int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)]
    return [x / 12.92 if x <= 0.04045 else ((x + 0.055) / 1.055) ** 2.4 for x in c]

def smoothstep(a, b, x):
    t = min(max((x - a) / (b - a), 0.0), 1.0)
    return t * t * (3 - 2 * t)

# ---------------- esqueleto ----------------
BONES = [  # nome, cabeca, cauda, pai, conectado
    ("root", (0, 0, 0), (0, 0, 0.08), None, False),
    ("hips", (0, 0.14, 0.2), (0, 0.04, 0.205), "root", False),
    ("spine", (0, 0.04, 0.205), (0, -0.06, 0.21), "hips", True),
    ("chest", (0, -0.06, 0.21), (0, -0.14, 0.215), "spine", True),
    ("neck", (0, -0.14, 0.215), (0, -0.18, 0.28), "chest", True),
    ("head", (0, -0.18, 0.28), (0, -0.18, 0.40), "neck", True),
    ("ear.L", (0.13, -0.19, 0.405), (0.19, -0.19, 0.54), "head", False),
    ("ear.R", (-0.13, -0.19, 0.405), (-0.19, -0.19, 0.54), "head", False),
]
for s, x in (("L", 0.06), ("R", -0.06)):
    BONES += [
        (f"front_upper.{s}", (x, -0.11, 0.17), (x, -0.11, 0.095), "chest", False),
        (f"front_lower.{s}", (x, -0.11, 0.095), (x, -0.112, 0.03), f"front_upper.{s}", True),
        (f"front_paw.{s}", (x, -0.112, 0.03), (x, -0.15, 0.022), f"front_lower.{s}", True),
    ]
for s, x in (("L", 0.065), ("R", -0.065)):
    BONES += [
        (f"back_upper.{s}", (x, 0.12, 0.17), (x, 0.145, 0.095), "hips", False),
        (f"back_lower.{s}", (x, 0.145, 0.095), (x, 0.125, 0.03), f"back_upper.{s}", True),
        (f"back_paw.{s}", (x, 0.125, 0.03), (x, 0.085, 0.022), f"back_lower.{s}", True),
    ]
TAIL = [(0, 0.18, 0.22), (0, 0.24, 0.28), (0, 0.27, 0.36), (0, 0.28, 0.44), (0, 0.26, 0.5)]
for i in range(4):
    BONES.append((f"Tail_{i + 1}", TAIL[i], TAIL[i + 1], "hips" if i == 0 else f"Tail_{i}", i > 0))
FUR_CHAINS = [
    ("Fur_cheek.L", (0.145, -0.245, 0.305), (0.165, -0.25, 0.295), (0.18, -0.255, 0.285), "head"),
    ("Fur_cheek.R", (-0.145, -0.245, 0.305), (-0.165, -0.25, 0.295), (-0.18, -0.255, 0.285), "head"),
    ("Fur_chest", (0.0, -0.16, 0.205), (0.0, -0.18, 0.19), (0.0, -0.195, 0.175), "chest"),
    ("Fur_flank.L", (0.095, 0.02, 0.24), (0.11, 0.02, 0.255), (0.125, 0.02, 0.27), "spine"),
    ("Fur_flank.R", (-0.095, 0.02, 0.24), (-0.11, 0.02, 0.255), (-0.125, 0.02, 0.27), "spine"),
]
for n, a, b, c, parent in FUR_CHAINS:
    BONES.extend([(n + "_1", a, b, parent, False), (n + "_2", b, c, n + "_1", True)])
J = {n: (Vector(h), Vector(t)) for n, h, t, p, c in BONES}

def build_cat(name, cfg):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.render.fps = FPS
    fluff, build = cfg["fluff"], cfg["build"]

    arm = bpy.data.armatures.new(f"{name}_Rig")
    rig = bpy.data.objects.new("Rig", arm)
    scene.collection.objects.link(rig)
    bpy.context.view_layer.objects.active = rig
    bpy.ops.object.mode_set(mode="EDIT")
    for n, h, t, p, c in BONES:
        b = arm.edit_bones.new(n)
        b.head, b.tail = Vector(h), Vector(t)
        b.roll = 0
        if p:
            b.parent = arm.edit_bones[p]
            b.use_connect = c
    bpy.ops.object.mode_set(mode="OBJECT")

    parts = []
    def group(o, n):
        return o.vertex_groups.get(n) or o.vertex_groups.new(name=n)
    def finish(o, part, weights=None):
        bpy.context.view_layer.objects.active = o
        bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
        if weights:
            for b, w in weights.items():
                group(o, b).add(range(len(o.data.vertices)), w, "REPLACE")
        o["part"] = part
        parts.append(o)
        return o
    def sphere(loc, r, part, weights, rot=(0, 0, 0), seg=28, rings=16):
        bpy.ops.mesh.primitive_uv_sphere_add(segments=seg, ring_count=rings, radius=1, location=loc,
                                             rotation=[math.radians(a) for a in rot])
        o = bpy.context.object
        o.scale = r
        return finish(o, part, weights)
    def tube(points, radii, bones, part, ring=16, steps=5, blend=0.025):
        pts = [Vector(p) for p in points]
        verts, faces, wts = [], [], []
        seg = [(pts[i + 1] - pts[i]).length for i in range(len(pts) - 1)]
        sj = [0.0]
        for L in seg:
            sj.append(sj[-1] + L)
        samples = [(i, k / steps) for i in range(len(pts) - 1) for k in range(steps + (1 if i == len(pts) - 2 else 0))]
        for i, t in samples:
            a, b = pts[i], pts[i + 1]
            c = a.lerp(b, t)
            r = radii[i] + (radii[i + 1] - radii[i]) * t
            d = (b - a).normalized()
            ref = Vector((1, 0, 0)) if abs(d.x) < 0.9 else Vector((0, 1, 0))
            u = d.cross(ref).normalized()
            v = d.cross(u).normalized()
            s = sj[i] + seg[i] * t
            w = {bones[i]: 1.0}
            if i > 0 and s - sj[i] < blend:
                f = 0.5 + 0.5 * (s - sj[i]) / blend
                w = {bones[i]: f, bones[i - 1]: 1 - f}
            elif i < len(bones) - 1 and sj[i + 1] - s < blend:
                f = 0.5 + 0.5 * (sj[i + 1] - s) / blend
                w = {bones[i]: f, bones[i + 1]: 1 - f}
            for k in range(ring):
                ang = 2 * math.pi * k / ring
                verts.append(c + (u * math.cos(ang) + v * math.sin(ang)) * r)
                wts.append(w)
        rows = len(samples)
        for j in range(rows - 1):
            for k in range(ring):
                a0 = j * ring + k
                faces.append((a0, j * ring + (k + 1) % ring, (j + 1) * ring + (k + 1) % ring, (j + 1) * ring + k))
        me = bpy.data.meshes.new("tube"); me.from_pydata(verts, [], faces)
        o = bpy.data.objects.new("tube", me); scene.collection.objects.link(o)
        for vi, w in enumerate(wts):
            for b, val in w.items():
                group(o, b).add([vi], val, "REPLACE")
        finish(o, part)
        sphere(pts[-1], (radii[-1],) * 3, part, {bones[-1]: 1.0})
        return o

    # ---- corpo: feijao ao longo de Y, pesado em hips/spine/chest ----
    prof = [(0.185, 0.0), (0.17, 0.07), (0.13, 0.112), (0.06, 0.12), (-0.01, 0.118), (-0.08, 0.116), (-0.125, 0.102), (-0.155, 0.065), (-0.17, 0.0)]
    ring = 32
    verts, faces = [], []
    for y, r in prof:
        r *= build
        for k in range(ring):
            a = 2 * math.pi * k / ring
            verts.append(Vector((math.cos(a) * r * 0.88, y, 0.2 + math.sin(a) * r * (1.0 if math.sin(a) > 0 else 0.92))))
    for j in range(len(prof) - 1):
        for k in range(ring):
            a0 = j * ring + k
            faces.append((a0, j * ring + (k + 1) % ring, (j + 1) * ring + (k + 1) % ring, (j + 1) * ring + k))
    me = bpy.data.meshes.new("body"); me.from_pydata(verts, [], faces)
    body = bpy.data.objects.new("body", me); scene.collection.objects.link(body)
    for vi, v in enumerate(verts):
        y = v.y
        if y > 0.06:
            w = {"hips": 1.0}
        elif y > -0.04:
            f = (y + 0.04) / 0.1
            w = {"hips": f * 0.5, "spine": 1 - f * 0.5}
        else:
            f = smoothstep(-0.04, -0.12, y)
            w = {"spine": 1 - f, "chest": f}
        for b, val in w.items():
            group(body, b).add([vi], val, "REPLACE")
    finish(body, "corpo")
    # curva das costas (linha de acao): escapulas marcadas, anca alta e redonda, peito fundo, barriga recolhida
    sphere((0, 0.1, 0.238), (0.072 * build, 0.085, 0.07), "corpo", {"hips": 1.0})                     # garupa
    for x in (1, -1):
        sphere((x * 0.045, -0.095, 0.262), (0.032, 0.045, 0.028), "corpo", {"chest": 1.0})            # escapula
    sphere((0, -0.115, 0.16), (0.07 * build, 0.06, 0.06), "peito", {"chest": 1.0})                  # peito fundo
    # ancas (coxa traseira) e ombro arredondados
    for s, x in (("L", 1), ("R", -1)):
        sphere((x * 0.065, 0.115, 0.175), (0.05 * build, 0.075, 0.07), "corpo", {"hips": 0.6, f"back_upper.{s}": 0.4})
    # peito fofo (pelo) na frente
    sphere((0, -0.15, 0.2), (0.075 * fluff, 0.05 * fluff, 0.07), "peito", {"chest": 0.7, "neck": 0.3})

    # ---- tufos de pelo no contorno: le como bicho peludo de longe e o contorno toon pega a silhueta ----
    def tuft(loc, direction, length, radius, w):
        d = Vector(direction).normalized()
        bpy.ops.mesh.primitive_cone_add(vertices=8, radius1=radius, radius2=0.0, depth=length, location=Vector(loc) + d * length * 0.35)
        o = bpy.context.object
        o.rotation_mode = "QUATERNION"; o.rotation_quaternion = d.to_track_quat("Z", "Y")
        o.scale = (1, 0.55, 1)
        return finish(o, "corpo", w)
    def body_w(y):
        return {"hips": 1.0} if y > 0.06 else {"spine": 1.0} if y > -0.06 else {"chest": 1.0}
    def blades(loc, d, nrm, size, w, part="corpo", count=3, spread=24, wide=0.34):
        """Tufo achatado: leque de laminas deitadas no corpo, ponta levantada (cone virava espinho)."""
        d = Vector(d).normalized(); nrm = Vector(nrm).normalized()
        s_ = d.cross(nrm).normalized()
        verts, faces = [], []
        P = Vector(loc)
        for j in range(count):
            ang = math.radians((j - (count - 1) / 2) * spread)
            dj = (d * math.cos(ang) + s_ * math.sin(ang)).normalized()
            sj = dj.cross(nrm).normalized()
            Lb = size * (1.0 if j == (count - 1) // 2 else 0.78)
            wd = size * wide
            b0 = len(verts)
            verts += [P + sj * wd * 0.5, P - sj * wd * 0.5,
                      P + dj * Lb * 0.5 + nrm * Lb * 0.12 + sj * wd * 0.42, P + dj * Lb * 0.5 + nrm * Lb * 0.12 - sj * wd * 0.42,
                      P + dj * Lb + nrm * Lb * 0.32]
            faces += [(b0, b0 + 1, b0 + 3, b0 + 2), (b0 + 2, b0 + 3, b0 + 4)]
        me_ = bpy.data.meshes.new("tufo"); me_.from_pydata(verts, [], faces)
        o = bpy.data.objects.new("tufo", me_); scene.collection.objects.link(o)
        sol = o.modifiers.new("s", "SOLIDIFY"); sol.thickness = size * 0.09; sol.offset = 0
        bpy.context.view_layer.objects.active = o; bpy.ops.object.modifier_apply(modifier="s")
        o["nofuse"] = True
        return finish(o, part, w)

    # ---- pelagem em tufos (pedido 22/12: pelo e quase cabelo, precisa ler e mexer) ----
    # Os fios de 2-4 mm sumiam no jogo; agora cada cadeia Fur_* carrega leques de laminas de 4-7 cm,
    # com peso da raiz (Fur_X_1) para a ponta (Fur_X_2): a mola do HairSpring move a ponta do tufo.
    fur_len = cfg.get("fur_mm", 9) / 1000.0
    tsize = min(0.04 + fur_len * 2.6, 0.085)
    def clump(loc, d, nrm, size, chain, count=3, spread=26, part="corpo"):
        """Tufo em gotas: 2-3 lobos achatados que afinam na ponta (pelo de desenho, nao papel recortado)."""
        D0, Nn = Vector(d).normalized(), Vector(nrm).normalized()
        S0 = D0.cross(Nn).normalized(); Nn = S0.cross(D0).normalized()
        P = Vector(loc)
        objs = []
        for j in range(count):
            ang = math.radians((j - (count - 1) / 2) * spread)
            D = (D0 * math.cos(ang) + S0 * math.sin(ang)).normalized(); S = D.cross(Nn).normalized()
            Lb = size * (1.0 if j == (count - 1) // 2 else 0.8)
            bpy.ops.mesh.primitive_uv_sphere_add(segments=10, ring_count=6, radius=1)
            o = bpy.context.object
            for v in o.data.vertices:
                x, y, z = v.co
                t = (x + 1) * 0.5                                   # 0 raiz, 1 ponta
                taper = (1 - t) ** 0.45 * (0.6 + 0.4 * min(1.0, t * 3))   # ponta redonda, nao espinho
                lift = Nn * (Lb * 0.08 * t * t)                     # ponta levanta do corpo
                v.co = P + D * ((t - 0.25) * Lb) + S * (y * Lb * 0.46 * taper) + Nn * (z * Lb * 0.2 * taper) + lift   # raiz enterrada no corpo
            o["nofuse"] = True
            finish(o, part, None)
            g1, g2 = group(o, chain + "_1"), group(o, chain + "_2")
            for v in o.data.vertices:
                t_ = max(0.0, min(1.0, (v.co - P).dot(D) / Lb))
                w2 = smoothstep(0.1, 0.8, t_)
                g1.add([v.index], 1.0 - w2, "REPLACE"); g2.add([v.index], w2, "REPLACE")
            objs.append(o)
        return objs
    for side, sign in (("L", 1), ("R", -1)):
        big = 1.3 if cfg.get("cheek_big") == side else 1.0
        clump((sign * 0.132, -0.252, 0.302), (sign, 0.25, -0.2), (0, -1, 0.1), tsize * big, f"Fur_cheek.{side}", part="bochecha")
        clump((sign * 0.128, -0.246, 0.282), (sign, 0.3, -0.55), (0, -1, 0), tsize * 0.85 * big, f"Fur_cheek.{side}", count=2, part="bochecha")
        for j, y in enumerate((-0.03, 0.04) if fluff >= 1.2 else ()):   # flanco so nos peludos
            clump((sign * 0.1, y, 0.25 - j * 0.012), (sign * 0.35, 1.0, 0.3), (sign, 0, 0.5), tsize * 0.8, f"Fur_flank.{side}", count=2, spread=30)
    for x in (-0.034, 0.0, 0.034):
        clump((x, -0.175, 0.205 - abs(x) * 0.4), (x * 4, -0.35, -1.0), (0, -1, 0.1), tsize * (1.0 if x == 0 else 0.85), "Fur_chest", part="peito")

    # ---- patas ----
    for s in ("L", "R"):
        fu, fl, fp = J[f"front_upper.{s}"], J[f"front_lower.{s}"], J[f"front_paw.{s}"]
        tube([fu[0], fl[0], fl[1]], [0.043, 0.036, 0.032], [f"front_upper.{s}", f"front_lower.{s}"], "perna")
        sphere(fp[0].lerp(fp[1], 0.5) + Vector((0, 0, 0.004)), (0.047, 0.054, 0.034), "patas", {f"front_paw.{s}": 1.0})
        bu, bl, bp = J[f"back_upper.{s}"], J[f"back_lower.{s}"], J[f"back_paw.{s}"]
        tube([bu[0], bl[0], bl[1]], [0.046, 0.036, 0.032], [f"back_upper.{s}", f"back_lower.{s}"], "perna")
        sphere(bp[0].lerp(bp[1], 0.5) + Vector((0, 0, 0.004)), (0.048, 0.056, 0.034), "patas", {f"back_paw.{s}": 1.0})

    coon = cfg.get("coon", False)
    if coon:
        # juba de maine coon: gola de pelo em volta do pescoco, descendo no peito
        for a in range(-3, 4):
            ang = math.radians(a * 26)
            sphere((math.sin(ang) * 0.09, -0.17 - math.cos(ang) * 0.03, 0.27 - abs(a) * 0.012),
                   (0.05, 0.045, 0.07), "peito", {"neck": 0.6, "chest": 0.4})
        sphere((0, -0.19, 0.16), (0.07, 0.05, 0.06), "peito", {"chest": 1.0})   # babador felpudo

    # ---- rabo ----
    tr = 1.6 if coon else 1.0   # coon: rabo bem armado
    tube(TAIL, [0.034 * fluff * tr, 0.04 * fluff * tr, 0.042 * fluff * tr, 0.04 * fluff * tr, 0.032 * fluff * tr], ["Tail_1", "Tail_2", "Tail_3", "Tail_4"], "rabo", steps=6)   # rabo grosso: le o humor de longe
    sphere(Vector(TAIL[-1]) + Vector((0, -0.005, 0.012)), (0.024 * fluff * tr, 0.024 * fluff * tr, 0.032 * fluff * tr), "rabo", {"Tail_4": 1.0})
    if cfg.get("tail_tuft"):   # Gael: ponta do rabo arrepiada
        blades(Vector(TAIL[-1]) + Vector((0, 0, 0.03)), (0, 0.3, 1.0), (0, -1, 0.2), 0.05, {"Tail_4": 1.0}, part="rabo", count=3, spread=30)

    # ---- cabeca grande e rosto ----
    HC = Vector((0, -0.21, 0.355))
    HR = Vector((0.158, 0.128, 0.118))   # cabeca maior: rosto le de longe
    H = {"head": 1.0}
    sphere(HC, HR, "cabeca", H, seg=40, rings=22)
    for x in (1, -1):
        big = 1.3 if cfg.get("cheek_big") == ("L" if x > 0 else "R") else 1.0
        sphere((x * 0.085, -0.25, 0.31), (0.068 * fluff * big, 0.05 * big, 0.05 * big), "bochecha", H)          # papada: bochecha larga e baixa
        sphere((x * 0.05, -0.27, 0.405), (0.04, 0.03, 0.022), "cabeca", H)                    # sobrancelha (testa sobre o olho)
    for x in (1, -1):   # focinho: duas almofadas de bigode + queixo, fundidas na cabeca
        sphere((x * 0.023, -0.31, 0.318), (0.031, 0.027, 0.027), "focinho", H)
    sphere((0, -0.296, 0.292), (0.026, 0.022, 0.018), "focinho", H)
    sphere((0, -0.333, 0.338), (0.015, 0.008, 0.01), "nariz", H)
    def front_y(x, z):
        q = 1 - (x / HR.x) ** 2 - ((z - HC.z) / HR.z) ** 2
        return HC.y - HR.y * math.sqrt(max(q, 0.0))
    for x in (1, -1):
        ex, ez = x * 0.056, 0.368
        ey = front_y(ex, ez)
        sphere((ex, ey + 0.003, ez), (0.015, 0.008, 0.021), "olho", H, seg=16, rings=10)
        sphere((ex, ey - 0.004, ez - 0.001), (0.0065, 0.004, 0.010), "pupila", H, seg=12, rings=8)
        sphere((ex - x * 0.003, ey - 0.007, ez + 0.006), (0.0024, 0.0016, 0.0032), "brilho_olho", H, seg=10, rings=6)
    # bigodes: tres fios finos de cada lado
    for x in (1, -1):
        for k, dz in enumerate((0.006, -0.008)):
            if cfg.get("missing_whisker") and x > 0 and k == 1: continue   # Mel: falta um bigode
            bpy.ops.mesh.primitive_cylinder_add(vertices=6, radius=0.0011, depth=0.075,
                                                location=(x * 0.09, -0.314, 0.322 + dz),
                                                rotation=(0, math.radians(90 + x * (8 - k * 8)), math.radians(x * -12)))
            finish(bpy.context.object, "bigode", H)
    # orelhas: triangulos arredondados com interior rosa
    for s, x in (("L", 1), ("R", -1)):
        e0, e1 = J[f"ear.{s}"]
        mid = e0.lerp(e1, 0.45)
        tilt = -14 - (22 if cfg.get("ear_droop") == s else 0)          # Theo: orelha caida
        back = -18 if cfg.get("ears_back") else 0                       # Heitor: orelhas pra tras
        fold = cfg.get("ear_fold") == s
        bpy.ops.mesh.primitive_cone_add(vertices=20, radius1=0.072, radius2=0.004, depth=0.112 * (0.78 if fold else 1.0),
                                        location=mid, rotation=(math.radians(back), math.radians(x * tilt), 0))
        o = bpy.context.object; o.scale = (1, 0.5, 1)
        if cfg.get("ear_v") == s:   # corte em V na ponta: cubo girado 45 graus subtraido
            bpy.ops.mesh.primitive_cube_add(size=0.03, location=e0.lerp(e1, 0.95) + Vector((x * 0.012, 0, 0)), rotation=(math.radians(90), math.radians(45), 0))
            cut = bpy.context.object
            bo = o.modifiers.new("v", "BOOLEAN"); bo.object = cut; bo.operation = "DIFFERENCE"
            bpy.context.view_layer.objects.active = o; bpy.ops.object.modifier_apply(modifier="v")
            bpy.data.objects.remove(cut)
        finish(o, "orelha", {f"ear.{s}": 1.0}); o["nofuse"] = True   # fora do remesh: o V e a dobra nao derretem
        if fold:   # ponta dobrada pra frente
            tip = e0.lerp(e1, 0.78)
            bpy.ops.mesh.primitive_cone_add(vertices=12, radius1=0.022, radius2=0.004, depth=0.035,
                                            location=tip + Vector((0, -0.012, -0.004)), rotation=(math.radians(-70), math.radians(x * tilt), 0))
            ob = bpy.context.object; ob.scale = (1, 0.45, 1); finish(ob, "orelha", {f"ear.{s}": 1.0})["nofuse"] = True
        bpy.ops.mesh.primitive_cone_add(vertices=20, radius1=0.048, radius2=0.003, depth=0.082 * (0.75 if fold else 1.0),
                                        location=mid + Vector((0, -0.016, -0.008)), rotation=(math.radians(back), math.radians(x * tilt), 0))
        o = bpy.context.object; o.scale = (1, 0.32, 1); finish(o, "orelha_dentro", {f"ear.{s}": 1.0})
        tuft = e0.lerp(e1, 0.3) + Vector((0, -0.024, 0))
        bpy.ops.mesh.primitive_cone_add(vertices=8, radius1=0.016, radius2=0.0, depth=0.05, location=tuft, rotation=(math.radians(-20), math.radians(x * -10), 0))
        finish(bpy.context.object, "orelha_tufo", {f"ear.{s}": 1.0})

    # pescoco gordinho: liga cabeca e peito (sem ele a coleira ficava solta no ar)
    tube([(0, -0.13, 0.2), (0, -0.175, 0.26), (0, -0.2, 0.31)], [0.062, 0.064, 0.06], ["chest", "neck"], "corpo")
    # coleira amarela com pingente de novelo vermelho: gato que tem casa (so os 4 da Izzy)
    if cfg.get("collar"):
        bpy.ops.mesh.primitive_torus_add(major_radius=0.07, minor_radius=0.014, location=(0, -0.19, 0.27), major_segments=16, minor_segments=6,
                                         rotation=(math.radians(-62), 0, 0))
        o = bpy.context.object; o.scale = (1.05, 1, 1); finish(o, "coleira", {"neck": 1.0})
        bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=2, radius=0.019, location=(0, -0.24, 0.212))
        finish(bpy.context.object, "pingente", {"neck": 1.0})
        bpy.ops.mesh.primitive_torus_add(major_radius=0.016, minor_radius=0.0028, location=(0, -0.245, 0.214), major_segments=12, minor_segments=4,
                                         rotation=(math.radians(20), math.radians(35), 0))   # fio enrolando o novelo
        finish(bpy.context.object, "pingente_fio", {"neck": 1.0})

    # ---- junta + cor por vertice (pelagem) ----
    WHITE = cfg["white_parts"]
    def is_white(part, p):
        if part in ("focinho",) and "focinho" in WHITE:
            return 1.0
        if part == "bochecha" and "focinho" in WHITE:
            return smoothstep(0.33, 0.30, p.z)
        if part == "peito" and "peito" in WHITE:
            return 1.0
        if part == "patas" and ("patas" in WHITE or f"pata_{'F' if p.y < 0 else 'B'}{'L' if p.x > 0 else 'R'}" in WHITE):
            return 1.0
        if part not in ("rabo",):
            for c, r in cfg.get("spots", ()):   # manchas brancas da ficha (mascara torta, queixo, medalha)
                if (p - Vector(c)).length < r: return 1.0
        if part == "corpo" and "barriga" in WHITE:
            return smoothstep(0.15, 0.12, p.z)
        if part == "corpo" and "peito" in WHITE:
            return smoothstep(-0.12, -0.16, p.y) * smoothstep(0.24, 0.2, p.z)
        return 0.0
    base, white = lin(cfg["base"]), lin(cfg["white"])
    FIXED = {"nariz": "#E59AA0", "olho": cfg.get("eye", "#55463B"), "pupila": "#211A18", "brilho_olho": "#FFF7E8", "orelha_dentro": "#F2B3B6", "bigode": "#F4EEE6",
             "orelha_tufo": "#F7F0E4", "coleira": COLLAR, "pingente": PENDANT, "pingente_fio": "#9E2F2A"}
    for o in parts:
        part = o["part"]
        ca = o.data.color_attributes.new("Pelo", "FLOAT_COLOR", "POINT")
        for v in o.data.vertices:
            p = o.matrix_world @ v.co
            if part in FIXED:
                c, stripe_ok = lin(FIXED[part]), 0.0
            else:
                w = is_white(part, p)
                c = [b * (1 - w) + wh * w for b, wh in zip(base, white)]
                stripe_ok = 0.0 if part in ("focinho", "patas", "peito", "fur") else (1 - w)
                if part == "rabo" and cfg.get("tail_tip") and p.z > 0.47:   # ponta do rabo com cor propria (faixa chapada)
                    c, stripe_ok = lin(cfg["tail_tip"]), 0.0
            if part in ("coleira", "pingente", "pingente_fio"):
                stripe_ok = 0.0
            ca.data[v.index].color = (*c, stripe_ok)
        fo_ = o.data.attributes.new("FurOK", "FLOAT", "POINT")
        for v in o.data.vertices: fo_.data[v.index].value = 0.0 if part in FIXED or part == "fur" else 1.0
    # ---- forma numa peca so: volumes de anatomia se fundem (remesh) e a malha suaviza as juncoes;
    # pesos e cor voltam das pecas originais por proximidade. Olho, orelha, bigode, coleira e tufos ficam a parte.
    FUSE = {"corpo", "peito", "perna", "patas", "rabo", "cabeca", "bochecha", "focinho", "orelha"}
    fused = [o for o in parts if o["part"] in FUSE and not o.get("nofuse")]
    rest = [o for o in parts if o not in fused]
    def join(objs):
        bpy.ops.object.select_all(action="DESELECT")
        for o in objs: o.select_set(True)
        bpy.context.view_layer.objects.active = objs[0]
        bpy.ops.object.join()
        return bpy.context.object
    src = join(fused)
    body = src.copy(); body.data = src.data.copy(); scene.collection.objects.link(body)
    for g in list(body.vertex_groups): body.vertex_groups.remove(g)
    bpy.ops.object.select_all(action="DESELECT"); body.select_set(True); bpy.context.view_layer.objects.active = body
    bpy.ops.object.mode_set(mode="EDIT"); bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.mesh.fill_holes(sides=0)   # tubo aberto some no remesh: fecha as bocas antes
    bpy.ops.object.mode_set(mode="OBJECT")
    rm = body.modifiers.new("rm", "REMESH"); rm.mode = "VOXEL"; rm.voxel_size = 0.0035
    bpy.ops.object.modifier_apply(modifier="rm")
    sm = body.modifiers.new("sm", "SMOOTH"); sm.factor = 0.6; sm.iterations = 8   # arredonda as juncoes (fillet)
    bpy.ops.object.modifier_apply(modifier="sm")
    dc = body.modifiers.new("dc", "DECIMATE"); dc.ratio = min(1.0, 2200 / max(len(body.data.polygons), 1))
    bpy.ops.object.modifier_apply(modifier="dc")
    dt = body.modifiers.new("dt", "DATA_TRANSFER"); dt.object = src
    dt.use_vert_data = True; dt.data_types_verts = {"VGROUP_WEIGHTS", "COLOR_VERTEX"}; dt.vert_mapping = "POLYINTERP_NEAREST"
    bpy.ops.object.datalayout_transfer(modifier="dt")
    bpy.ops.object.modifier_apply(modifier="dt")
    fo_ = body.data.attributes.get("FurOK") or body.data.attributes.new("FurOK", "FLOAT", "POINT")
    for v in body.data.vertices: fo_.data[v.index].value = 1.0
    bpy.data.objects.remove(src)
    cat = join([body] + rest)
    for p_ in cat.data.polygons: p_.use_smooth = True
    wn = cat.modifiers.new("Normais de pelagem", "WEIGHTED_NORMAL"); wn.keep_sharp = True; wn.weight = 35
    cat.name = cat.data.name = f"{name}_Malha"
    cat.parent = rig
    mod = cat.modifiers.new("Armature", "ARMATURE"); mod.object = rig

    # ---- material: cor por vertice + listras + fios de pelo -> assado ----
    mat = bpy.data.materials.new("Pelo")
    nt = mat.node_tree; N, L = nt.nodes, nt.links
    bsdf = N.get("Principled BSDF")
    bsdf.inputs["Roughness"].default_value = 0.85
    attr = N.new("ShaderNodeVertexColor"); attr.layer_name = "Pelo"
    tc = N.new("ShaderNodeTexCoord")
    def mapped(scale):
        m = N.new("ShaderNodeMapping"); m.inputs["Scale"].default_value = scale
        L.new(tc.outputs["Object"], m.inputs["Vector"]); return m.outputs["Vector"]
    stripes = N.new("ShaderNodeTexWave"); stripes.bands_direction = "Y"
    stripes.inputs["Scale"].default_value = 6.0; stripes.inputs["Distortion"].default_value = 2.0   # marcas atravessam o dorso e afinam nos lados
    stripes.inputs["Detail"].default_value = 0.0
    L.new(mapped((1, 1, 1)), stripes.inputs["Vector"])
    stripes.inputs["Phase Offset"].default_value = (sum(map(ord, name)) % 7) * 0.9   # cada gato com a sua listra
    sharp = N.new("ShaderNodeMapRange")
    sharp.inputs["From Min"].default_value = 0.6; sharp.inputs["From Max"].default_value = 0.62   # borda seca: faixa chapada
    L.new(stripes.outputs["Fac"], sharp.inputs["Value"])
    amount = N.new("ShaderNodeMath"); amount.operation = "MULTIPLY"
    L.new(sharp.outputs["Result"], amount.inputs[0]); L.new(attr.outputs["Alpha"], amount.inputs[1])
    # listra de tabby: traco que desce da espinha e afina nos lados (folha de referencia), nao anel inteiro
    sz = N.new("ShaderNodeSeparateXYZ"); L.new(tc.outputs["Object"], sz.inputs["Vector"])
    top = N.new("ShaderNodeMapRange"); L.new(sz.outputs["Z"], top.inputs["Value"])
    top.inputs["From Min"].default_value = 0.15; top.inputs["From Max"].default_value = 0.24
    brk = N.new("ShaderNodeTexNoise"); brk.inputs["Scale"].default_value = 5.0; brk.inputs["Detail"].default_value = 0.0
    L.new(tc.outputs["Object"], brk.inputs["Vector"])
    brk_ = N.new("ShaderNodeMapRange"); L.new(brk.outputs["Fac"], brk_.inputs["Value"])
    brk_.inputs["From Min"].default_value = 0.38; brk_.inputs["From Max"].default_value = 0.42   # quebra seca: traco com ponta
    reach = N.new("ShaderNodeMath"); reach.operation = "ADD"; L.new(top.outputs["Result"], reach.inputs[0]); L.new(brk_.outputs["Result"], reach.inputs[1])
    reach_ = N.new("ShaderNodeMath"); reach_.operation = "GREATER_THAN"; reach_.inputs[1].default_value = 1.0
    L.new(reach.outputs[0], reach_.inputs[0])
    amount1 = N.new("ShaderNodeMath"); amount1.operation = "MULTIPLY"
    L.new(amount.outputs[0], amount1.inputs[0]); L.new(reach_.outputs[0], amount1.inputs[1])
    amount2 = N.new("ShaderNodeMath"); amount2.operation = "MULTIPLY"; amount2.inputs[1].default_value = cfg["stripes"]
    L.new(amount1.outputs[0], amount2.inputs[0])
    mix = N.new("ShaderNodeMix"); mix.data_type = "RGBA"
    L.new(amount2.outputs[0], mix.inputs["Factor"]); L.new(attr.outputs["Color"], mix.inputs[6])
    mix.inputs[7].default_value = (*lin(cfg["stripe"]), 1)
    clean_col = mix.outputs[2]   # v3: cor chapada + faixa, textura quase zero
    L.new(clean_col, bsdf.inputs["Base Color"])
    # Mechas pintadas: celulas alongadas no sentido do pelo (cabeca -> rabo), borda escura fina e tom
    # levemente diferente por mecha. Borda seca de pincel, sem fio a fio (pedido 22/12).
    mv = N.new("ShaderNodeMapping"); mv.inputs["Scale"].default_value = (34.0, 7.0, 34.0)
    wob = N.new("ShaderNodeTexNoise"); wob.inputs["Scale"].default_value = 14.0; wob.inputs["Detail"].default_value = 1.0
    L.new(tc.outputs["Object"], wob.inputs["Vector"])
    wobv = N.new("ShaderNodeVectorMath"); wobv.operation = "MULTIPLY_ADD"
    L.new(wob.outputs["Color"], wobv.inputs[0]); wobv.inputs[1].default_value = (0.012, 0.012, 0.012)
    L.new(tc.outputs["Object"], wobv.inputs[2]); L.new(wobv.outputs[0], mv.inputs["Vector"])
    edge = N.new("ShaderNodeTexVoronoi"); edge.feature = "DISTANCE_TO_EDGE"; L.new(mv.outputs["Vector"], edge.inputs["Vector"])
    cell = N.new("ShaderNodeTexVoronoi"); L.new(mv.outputs["Vector"], cell.inputs["Vector"])
    edge_ = N.new("ShaderNodeMapRange"); L.new(edge.outputs["Distance"], edge_.inputs["Value"])
    edge_.inputs["From Min"].default_value = 0.03; edge_.inputs["From Max"].default_value = 0.05
    edge_.inputs["To Min"].default_value = 1.0; edge_.inputs["To Max"].default_value = 0.0   # 1 na divisa entre mechas
    dash = N.new("ShaderNodeTexNoise"); dash.inputs["Scale"].default_value = 24.0; dash.inputs["Detail"].default_value = 0.0
    L.new(tc.outputs["Object"], dash.inputs["Vector"])
    dash_ = N.new("ShaderNodeMapRange"); L.new(dash.outputs["Fac"], dash_.inputs["Value"])
    dash_.inputs["From Min"].default_value = 0.42; dash_.inputs["From Max"].default_value = 0.48   # quebra a linha em tracos
    line = N.new("ShaderNodeMath"); line.operation = "MULTIPLY"; L.new(edge_.outputs["Result"], line.inputs[0]); L.new(dash_.outputs["Result"], line.inputs[1])
    line_ = N.new("ShaderNodeMath"); line_.operation = "MULTIPLY_ADD"; L.new(line.outputs[0], line_.inputs[0])
    line_.inputs[1].default_value = -0.17; line_.inputs[2].default_value = 1.0   # traco 17% mais escuro
    cellbw = N.new("ShaderNodeRGBToBW"); L.new(cell.outputs["Color"], cellbw.inputs["Color"])
    cell_ = N.new("ShaderNodeMapRange"); L.new(cellbw.outputs["Val"], cell_.inputs["Value"])
    cell_.inputs["To Min"].default_value = 0.96; cell_.inputs["To Max"].default_value = 1.04
    tone = N.new("ShaderNodeMath"); tone.operation = "MULTIPLY"
    L.new(line_.outputs[0], tone.inputs[0]); L.new(cell_.outputs["Result"], tone.inputs[1])
    tufts = N.new("ShaderNodeMixRGB"); tufts.blend_type = "MULTIPLY"; tufts.inputs["Fac"].default_value = 1.0
    L.new(clean_col, tufts.inputs["Color1"]); L.new(tone.outputs[0], tufts.inputs["Color2"])
    L.new(tufts.outputs["Color"], bsdf.inputs["Base Color"])
    clean_col = tufts.outputs["Color"]
    # Pintura de pelagem: gr?o artesanal fino e relevo raso antes do bake UV.
    brush_path = os.path.join(os.path.dirname(os.path.abspath(__file__)), "CatCoat_Brush.png")
    if os.path.exists(brush_path):
        brush = bpy.data.images.load(brush_path, check_existing=True)
        tex = N.new("ShaderNodeTexImage"); tex.image = brush
        gray = N.new("ShaderNodeRGBToBW"); L.new(tex.outputs["Color"], gray.inputs["Color"])
        grain = N.new("ShaderNodeMapRange"); grain.clamp = True
        grain.inputs["From Min"].default_value = 0.2; grain.inputs["From Max"].default_value = 0.8
        grain.inputs["To Min"].default_value = 0.94; grain.inputs["To Max"].default_value = 1.06
        L.new(gray.outputs["Val"], grain.inputs["Value"])
        paint = N.new("ShaderNodeMixRGB"); paint.blend_type = "MULTIPLY"; paint.inputs["Fac"].default_value = 1.0
        L.new(clean_col, paint.inputs["Color1"]); L.new(grain.outputs["Result"], paint.inputs["Color2"])
        L.new(paint.outputs["Color"], bsdf.inputs["Base Color"])
        bump = N.new("ShaderNodeBump"); bump.inputs["Strength"].default_value = 0.10; bump.inputs["Distance"].default_value = 0.0015
        L.new(gray.outputs["Val"], bump.inputs["Height"]); L.new(bump.outputs["Normal"], bsdf.inputs["Normal"])
    cat.data.materials.append(mat)

    bpy.ops.object.select_all(action="DESELECT")
    cat.select_set(True); bpy.context.view_layer.objects.active = cat
    bpy.ops.object.mode_set(mode="EDIT"); bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.uv.smart_project(angle_limit=math.radians(60), island_margin=0.006)
    bpy.ops.object.mode_set(mode="OBJECT")
    tex_dir = os.path.join(OUT_DIR, "Textures"); os.makedirs(tex_dir, exist_ok=True)
    target = N.new("ShaderNodeTexImage")
    def set_target(img):
        target.image = img; N.active = target
    rig.data.pose_position = "REST"
    albedo, normal = bake_textures(cat, set_target, 1024, os.path.join(tex_dir, f"{name}_Albedo.png"),
                                   os.path.join(tex_dir, f"{name}_Normal.png"), ao_dist=0.05, ao_strength=0.12)   # contato leve, sem degrade de render
    final = bpy.data.materials.new(f"{name}_Pelo")
    fnt = final.node_tree; fb = fnt.nodes.get("Principled BSDF")
    ti = fnt.nodes.new("ShaderNodeTexImage"); ti.image = albedo
    fnt.links.new(ti.outputs["Color"], fb.inputs["Base Color"])
    cat.data.materials.clear(); cat.data.materials.append(final)
    rig.data.pose_position = "POSE"

    make_actions(rig)

    path_fbx = os.path.join(OUT_DIR, f"{name}.fbx")
    bpy.ops.object.select_all(action="DESELECT")
    rig.select_set(True); cat.select_set(True)
    bpy.ops.export_scene.fbx(filepath=path_fbx, use_selection=True, object_types={"ARMATURE", "MESH"},
                             add_leaf_bones=False, bake_anim=True, bake_anim_use_all_actions=True,
                             bake_anim_use_nla_strips=False, bake_anim_force_startend_keying=True,
                             bake_anim_simplify_factor=0.0, mesh_smooth_type="FACE",
                             apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y")
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(os.path.dirname(os.path.abspath(__file__)), f"Cat_V5_{name}.blend"))
    print(f"[cat] {name}: verts={len(cat.data.vertices)} acoes={[a.name for a in bpy.data.actions]} -> {path_fbx}")
    render_previews(name, rig)

# ---------------- animacoes ----------------
LEGS = [("front", "L", 0.0), ("front", "R", math.pi), ("back", "L", math.pi), ("back", "R", 0.0)]   # andar em diagonal

def make_actions(rig):
    rig.animation_data_create()
    pb = rig.pose.bones
    for b in pb:
        b.rotation_mode = "XYZ"

    def clip(name, frames, fn):
        act = bpy.data.actions.new(name)
        rig.animation_data.action = act
        for f in range(frames + 1):
            t = (f % frames) / frames
            for b in pb:
                b.location = (0, 0, 0); b.rotation_euler = (0, 0, 0); b.scale = (1, 1, 1)
            fn(t)
            for b in pb:
                b.keyframe_insert("rotation_euler", frame=f + 1)
                if b.name == "root":
                    b.keyframe_insert("location", frame=f + 1)
        act.use_fake_user = True

    def R(bone, x=0.0, y=0.0, z=0.0):
        pb[bone].rotation_euler = (math.radians(x), math.radians(y), math.radians(z))
    def tail(sway, lift, phase=0.0, curl=0.0):
        for i in range(4):
            R(f"Tail_{i + 1}", lift * (1 if i == 0 else 0.3), 0, sway * math.sin(phase - i * 0.7) + curl * i)

    def fur_motion(amount, phase):
        for idx, (n, *_rest) in enumerate(FUR_CHAINS):
            R(n + "_1", 0, amount * math.sin(phase - idx * 0.65), amount * 0.25 * math.cos(phase - idx * 0.7))
            R(n + "_2", 0, amount * 0.35 * math.sin(phase - idx * 0.65), 0)

    def idle(t):
        p = 2 * math.pi * t
        R("chest", 1.5 * math.sin(p)); R("neck", 0, 0, 6 * math.sin(p))
        R("head", 2 * math.sin(2 * p))
        tail(14, 0, p)
        fur_motion(2.0, p)
        twitch = 25 * smoothstep(0.30, 0.33, t) * smoothstep(0.40, 0.37, t)
        R("ear.L", -twitch)
    clip("Idle", 60, idle)

    def gait(t, amp, lift, bob, tail_lift):
        p = 2 * math.pi * t
        for kind, s, off in LEGS:
            q = p + off
            if kind == "front":
                R(f"front_upper.{s}", -amp * math.sin(q))
                R(f"front_lower.{s}", lift * max(0.0, math.sin(q + 0.8)))
                R(f"front_paw.{s}", -lift * 0.5 * max(0.0, math.sin(q + 0.8)))
            else:
                R(f"back_upper.{s}", -amp * math.sin(q))
                R(f"back_lower.{s}", -lift * max(0.0, math.sin(q + 0.8)))
                R(f"back_paw.{s}", lift * 0.6 * max(0.0, math.sin(q + 0.8)))
        pb["root"].location = (0, 0, bob * math.sin(2 * p))
        R("neck", -3 * math.sin(2 * p)); R("spine", 0, 0, 2 * math.sin(p))
        tail(10, tail_lift, p)
        fur_motion(4.0 if amp < 30 else 7.0, p)
    clip("Walk", 30, lambda t: gait(t, 24, 35, 0.006, 0))
    clip("Trot", 20, lambda t: gait(t, 32, 45, 0.012, -25))

    def run(t):   # galope: frente junta, tras junta, coluna dobra
        p = 2 * math.pi * t
        for kind, s, _ in LEGS:
            q = p + (0 if kind == "front" else math.pi * 0.85) + (0.25 if s == "R" else 0)
            sign = -1
            R(f"{kind}_upper.{s}", sign * 42 * math.sin(q))
            R(f"{kind}_lower.{s}", (1 if kind == "front" else -1) * 50 * max(0.0, math.sin(q + 0.9)))
        R("hips", 9 * math.sin(p)); R("chest", -9 * math.sin(p))
        pb["root"].location = (0, 0, 0.025 * abs(math.sin(p)))
        R("neck", 8 * math.sin(p))
        tail(6, -55, p)
        R("ear.L", -20); R("ear.R", -20)
    clip("Run", 16, run)

    def sit(t):
        p = 2 * math.pi * t
        # quadril gira 25 graus (frente sobe), corpo desce ate o traseiro tocar o chao,
        # patas da frente voltam pra vertical, patas de tras dobram pra frente no chao.
        pb["root"].location = (0, 0, -0.1)
        R("hips", -25)
        R("spine", -5); R("chest", -3)
        R("neck", 22 + 1.5 * math.sin(p)); R("head", 8)
        for s in ("L", "R"):
            R(f"front_upper.{s}", 33); R(f"front_lower.{s}", 0); R(f"front_paw.{s}", -5)
            R(f"back_upper.{s}", -55); R(f"back_lower.{s}", 120); R(f"back_paw.{s}", -65)
        tail(4, 75, p, curl=-25)
        R("ear.R", -18 * smoothstep(0.6, 0.63, t) * smoothstep(0.7, 0.67, t))
    clip("Sit", 60, sit)

    def lie(t):   # deitada dormindo, respiracao lenta, rabo enrolado
        p = 2 * math.pi * t
        pb["root"].location = (0, 0, -0.105 + 0.004 * math.sin(p))
        R("chest", 2 * math.sin(p)); R("neck", 8); R("head", -4, 0, 10)
        for s in ("L", "R"):
            R(f"front_upper.{s}", -72); R(f"front_lower.{s}", 70); R(f"front_paw.{s}", 20)
            R(f"back_upper.{s}", 70); R(f"back_lower.{s}", -80); R(f"back_paw.{s}", 40)
        tail(3, -35, p * 0.5, curl=24)   # rabo no chao, enrolando pro lado
        R("ear.L", -10); R("ear.R", -10)
    clip("Lie", 90, lie)

    def alert(t):   # agachada, orelhas pra tras, rabo baixo mexendo a ponta
        p = 2 * math.pi * t
        pb["root"].location = (0, 0, -0.05)
        for s in ("L", "R"):
            R(f"front_upper.{s}", -25); R(f"front_lower.{s}", 50); R(f"front_paw.{s}", -25)
            R(f"back_upper.{s}", 30); R(f"back_lower.{s}", -55); R(f"back_paw.{s}", 25)
        R("neck", 18); R("head", -14)
        R("ear.L", -50, 0, 15); R("ear.R", -50, 0, -15)
        tail(18, 45, p * 2)
        fur_motion(12.0, p * 2)
    clip("Alert", 40, alert)

    def groom(t):   # lambe a pata e limpa o focinho
        p = 2 * math.pi * t
        R("hips", -20); R("spine", -4); R("chest", 8); R("neck", 24 + 2 * math.sin(p))
        R("head", -18 + 2 * math.sin(p))
        R("front_upper.L", 72); R("front_lower.L", 105); R("front_paw.L", -90 + 5 * math.sin(p))
        R("front_upper.R", 8); R("front_lower.R", 5); R("front_paw.R", -4)
        R("back_upper.L", -42); R("back_lower.L", 88); R("back_paw.L", -45)
        R("back_upper.R", -42); R("back_lower.R", 88); R("back_paw.R", -45)
        pb["root"].location = (0, 0, -0.045)
        tail(5, 55, p * 0.5, curl=-18); fur_motion(2.5, p)
    clip("Groom", 72, groom)

    def bat(t):   # golpes alternados de pata no novelo
        p = 2 * math.pi * t
        R("head", 3 * math.sin(p), 0, 8 * math.sin(p)); R("neck", 4 * math.sin(p)); R("spine", -2)
        for s, ph in (("L", 0), ("R", math.pi)):
            q = p + ph
            R(f"front_upper.{s}", 18 + 38 * max(0, math.sin(q)))
            R(f"front_lower.{s}", 8 + 25 * max(0, math.sin(q + 0.5)))
            R(f"front_paw.{s}", -18 * max(0, math.sin(q + 0.5)))
            R(f"back_upper.{s}", -20); R(f"back_lower.{s}", 48)
        tail(14, 30, p); fur_motion(6, p)
    clip("BatToy", 48, bat)

    def meow(t):   # respira, ergue a cabeca e mexe o focinho
        p = 2 * math.pi * t
        R("neck", 5 + 3 * math.sin(p)); R("head", -5 + 2 * math.sin(p))
        R("ear.L", -5 + 4 * math.sin(p)); R("ear.R", -5 - 4 * math.sin(p))
        for s in ("L", "R"):
            R(f"front_upper.{s}", 0); R(f"back_upper.{s}", -5)
        tail(10, 25, p * 0.5); fur_motion(2, p)
    clip("Meow", 42, meow)

    def pounce(t):   # prepara, recolhe as patas, salta em arco e amortece a aterrissagem
        p = 2 * math.pi * t
        crouch = smoothstep(0, 0.22, t) * (1 - smoothstep(0.76, 1, t))
        leap = math.sin(math.pi * smoothstep(0.24, 0.72, t)) if 0.24 < t < 0.72 else 0
        pb["root"].location = (0, 0, 0.03 * math.sin(2 * p) + 0.03 * leap)
        R("hips", -22 * crouch + 14 * leap); R("spine", -10 * crouch - 16 * leap)
        R("chest", 8 * crouch + 14 * leap); R("neck", 12 * crouch - 8 * leap); R("head", -8 * crouch)
        for s in ("L", "R"):
            R(f"front_upper.{s}", 42 * crouch - 48 * leap); R(f"front_lower.{s}", -72 * crouch + 38 * leap)
            R(f"front_paw.{s}", 24 * leap); R(f"back_upper.{s}", -50 * crouch + 42 * leap)
            R(f"back_lower.{s}", 95 * crouch - 28 * leap); R(f"back_paw.{s}", -35 * leap)
        tail(16, -30 + 75 * crouch, p); fur_motion(10 * leap + 4, p)
    clip("Pounce", 48, pounce)

def render_previews(name, rig):
    scene = bpy.context.scene
    scene.render.engine = "BLENDER_WORKBENCH"
    scene.display.shading.light = "STUDIO"
    scene.display.shading.color_type = "TEXTURE"
    scene.display.shading.show_object_outline = True
    scene.render.resolution_x, scene.render.resolution_y = 840, 680
    w = bpy.data.worlds.new("w"); scene.world = w; w.color = (0.85, 0.88, 0.86)
    cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam")); scene.collection.objects.link(cam); scene.camera = cam
    cam.data.lens = 50
    shots = [("Idle", 1, (1.1, -1.2, 0.6)), ("Walk", 8, (1.4, 0.0, 0.35)), ("Run", 5, (1.4, 0.0, 0.35)),
             ("Sit", 1, (1.1, -1.2, 0.5)), ("Lie", 1, (1.3, 0.3, 0.6)), ("Alert", 1, (1.4, -0.4, 0.4)), ("Idle", 2, (0.42, -0.55, 0.42))]
    for act_name, frame, pos in shots:
        rig.animation_data.action = bpy.data.actions[act_name]
        scene.frame_set(frame)
        cam.location = pos
        cam.rotation_mode = "QUATERNION"
        cam.rotation_quaternion = (Vector((0, -0.02, 0.2)) - Vector(pos)).to_track_quat("-Z", "Y")
        scene.render.filepath = os.path.join(PREVIEW_DIR, f"catv5_{name}_{act_name if frame != 2 else 'Perto'}.png")
        bpy.ops.render.render(write_still=True)

for n in NAMES:
    build_cat(n, CATS[n])
