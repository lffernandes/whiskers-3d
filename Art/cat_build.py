# Gatos estilo 3D cozy (mesmo estilo da Izzy; GDD §19.1 gatos da Izzy e gatos de rua).
# Esqueleto proprio de 4 patas + rabo + orelhas, animacoes feitas aqui (nenhuma base CC0 tinha o que o jogo precisa),
# pelagem por ficha (cor, areas brancas, listras) com textura de pelo assada em imagem.
# blender --background --factory-startup --python Art/cat_build.py -- <pasta_saida_unity> <pasta_previews> <Nome> [<Nome>...]
# Frente = -Y (Blender) => +Z na Unity. Unidades em metros.
import bpy, bmesh, sys, os, math
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from bake_finish import bake_textures
import painted_look as PL
from mathutils import Vector

OUT_DIR, PREVIEW_DIR, *NAMES = sys.argv[sys.argv.index("--") + 1:]
FPS = 30

# ---------------- fichas ----------------
CATS = {
    # Gata de rua calma do prototipo: laranja rajada, peito/focinho/patas brancos.
    "Mel": dict(base="#E9A55A", stripe="#C46F2C", stripes=0.65, white="#FBF3E6",
                white_parts={"peito", "focinho", "patas", "barriga"}, fluff=1.0, build=1.0),
    # Gato de rua curioso, noturno: cinza esfumacado, mais peludo, peito cinza claro.
    "Fumaça": dict(base="#868A96", stripe="#6A6E79", stripes=0.18, white="#C8CBD4",
                   white_parts={"peito", "focinho"}, fluff=1.35, build=1.05),
    # Gatos da Izzy (GDD 13.2), cores da paleta do projeto 2D. Moram no quintal da casa dela.
    # Theo: laranja gordinho, focinho e peito claros.
    "Theo": dict(base="#D88A4A", stripe="#B06A30", stripes=0.4, white="#F6E6CF",
                 white_parts={"peito", "focinho"}, fluff=1.15, build=1.3),
    # Gael: ruivo claro, patas e peito brancos.
    "Gael": dict(base="#E8A87C", stripe="#C9844F", stripes=0.5, white="#FBF3E6",
                 white_parts={"peito", "patas"}, fluff=1.0, build=1.0),
    # Heitor: cinza liso, ranzinza, peito cinza claro.
    "Heitor": dict(base="#9CA0A8", stripe="#7E828C", stripes=0.25, white="#D6D8DD",
                   white_parts={"peito"}, fluff=1.2, build=1.1),
    # Rei: estatua da Praca dos Gatos (vira cobre na Unity). Bem gordo e peludao; cor so serve de base.
    "Rei": dict(base="#B87333", stripe="#9A5E28", stripes=0.3, white="#C98A4A",
                white_parts={"peito", "bochecha"}, fluff=1.7, build=1.75, coon=True),   # maine coon
    # Graveto: bicolor laranja e branco, magro e energetico.
    "Graveto": dict(base="#C97A3D", stripe="#A35E2B", stripes=0.55, white="#FBF3E6",
                    white_parts={"peito", "focinho", "patas", "barriga"}, fluff=0.9, build=0.85),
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
    ("ear.L", (0.065, -0.19, 0.41), (0.08, -0.19, 0.48), "head", False),
    ("ear.R", (-0.065, -0.19, 0.41), (-0.08, -0.19, 0.48), "head", False),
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
        for p in o.data.polygons:
            p.use_smooth = True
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
    prof = [(0.195, 0.0), (0.18, 0.06), (0.14, 0.095), (0.07, 0.105), (-0.01, 0.1), (-0.08, 0.1), (-0.13, 0.088), (-0.165, 0.055), (-0.178, 0.0)]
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
    # ancas (coxa traseira) e ombro arredondados
    for s, x in (("L", 1), ("R", -1)):
        sphere((x * 0.065, 0.115, 0.175), (0.05 * build, 0.075, 0.07), "corpo", {"hips": 0.6, f"back_upper.{s}": 0.4})
    # peito fofo (pelo) na frente
    sphere((0, -0.15, 0.2), (0.075 * fluff, 0.05 * fluff, 0.07), "peito", {"chest": 0.7, "neck": 0.3})

    # ---- patas ----
    for s in ("L", "R"):
        fu, fl, fp = J[f"front_upper.{s}"], J[f"front_lower.{s}"], J[f"front_paw.{s}"]
        tube([fu[0], fl[0], fl[1]], [0.036, 0.03, 0.028], [f"front_upper.{s}", f"front_lower.{s}"], "perna")
        sphere(fp[0].lerp(fp[1], 0.5) + Vector((0, 0, 0.004)), (0.033, 0.042, 0.024), "patas", {f"front_paw.{s}": 1.0})
        bu, bl, bp = J[f"back_upper.{s}"], J[f"back_lower.{s}"], J[f"back_paw.{s}"]
        tube([bu[0], bl[0], bl[1]], [0.04, 0.03, 0.028], [f"back_upper.{s}", f"back_lower.{s}"], "perna")
        sphere(bp[0].lerp(bp[1], 0.5) + Vector((0, 0, 0.004)), (0.034, 0.044, 0.024), "patas", {f"back_paw.{s}": 1.0})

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
    tube(TAIL, [0.03 * fluff * tr, 0.03 * fluff * tr, 0.03 * fluff * tr, 0.028 * fluff * tr, 0.022 * fluff * tr], ["Tail_1", "Tail_2", "Tail_3", "Tail_4"], "rabo", steps=6)

    # ---- cabeca grande e rosto ----
    HC = Vector((0, -0.205, 0.35))
    HR = Vector((0.12, 0.105, 0.1))
    H = {"head": 1.0}
    sphere(HC, HR, "cabeca", H, seg=40, rings=22)
    for x in (1, -1):
        sphere((x * 0.075, -0.255, 0.312), (0.058 * fluff, 0.042, 0.042), "bochecha", H)        # bochechas fofas
    sphere((0, -0.297, 0.322), (0.048, 0.026, 0.03), "focinho", H)
    sphere((0, -0.318, 0.338), (0.014, 0.008, 0.009), "nariz", H)
    def front_y(x, z):
        q = 1 - (x / HR.x) ** 2 - ((z - HC.z) / HR.z) ** 2
        return HC.y - HR.y * math.sqrt(max(q, 0.0))
    for x in (1, -1):
        ex, ez = x * 0.05, 0.36
        ey = front_y(ex, ez)
        sphere((ex, ey + 0.006, ez), (0.021, 0.011, 0.027), "olho", H)
        sphere((ex + x * 0.006, ey - 0.003, ez + 0.01), (0.007, 0.003, 0.008), "brilho", H, seg=12, rings=8)
    # bigodes: tres fios finos de cada lado
    for x in (1, -1):
        for k, dz in enumerate((0.008, -0.002, -0.012)):
            bpy.ops.mesh.primitive_cylinder_add(vertices=6, radius=0.0018, depth=0.09,
                                                location=(x * 0.085, -0.3, 0.322 + dz),
                                                rotation=(0, math.radians(90 + x * (8 - k * 8)), math.radians(x * -12)))
            finish(bpy.context.object, "bigode", H)
    # orelhas: triangulos arredondados com interior rosa
    for s, x in (("L", 1), ("R", -1)):
        e0, e1 = J[f"ear.{s}"]
        mid = e0.lerp(e1, 0.45)
        bpy.ops.mesh.primitive_cone_add(vertices=20, radius1=0.055, radius2=0.008, depth=0.085, location=mid, rotation=(0, math.radians(x * -14), 0))
        o = bpy.context.object; o.scale = (1, 0.5, 1); finish(o, "orelha", {f"ear.{s}": 1.0})
        bpy.ops.mesh.primitive_cone_add(vertices=20, radius1=0.036, radius2=0.006, depth=0.062, location=mid + Vector((0, -0.016, -0.008)), rotation=(0, math.radians(x * -14), 0))
        o = bpy.context.object; o.scale = (1, 0.32, 1); finish(o, "orelha_dentro", {f"ear.{s}": 1.0})
        if cfg.get("coon"):
            # tufo de lince na ponta da orelha
            tip = e0.lerp(e1, 0.95)
            bpy.ops.mesh.primitive_cone_add(vertices=8, radius1=0.012, radius2=0.0, depth=0.05, location=tip + Vector((0, 0, 0.02)), rotation=(0, math.radians(x * -10), 0))
            finish(bpy.context.object, "orelha", {f"ear.{s}": 1.0})

    # ---- junta + cor por vertice (pelagem) ----
    WHITE = cfg["white_parts"]
    def is_white(part, p):
        if part in ("focinho",) and "focinho" in WHITE:
            return 1.0
        if part == "bochecha" and "focinho" in WHITE:
            return smoothstep(0.33, 0.30, p.z)
        if part == "peito" and "peito" in WHITE:
            return 1.0
        if part == "patas" and "patas" in WHITE:
            return 1.0
        if part == "corpo" and "barriga" in WHITE:
            return smoothstep(0.15, 0.12, p.z)
        if part == "corpo" and "peito" in WHITE:
            return smoothstep(-0.12, -0.16, p.y) * smoothstep(0.24, 0.2, p.z)
        if part == "rabo" and cfg.get("tail_tip"):
            return smoothstep(0.46, 0.5, p.z)
        return 0.0
    base, white = lin(cfg["base"]), lin(cfg["white"])
    FIXED = {"nariz": "#E59AA0", "olho": "#2B1E1E", "brilho": "#FFFFFF", "orelha_dentro": "#F2B3B6", "bigode": "#F4EEE6"}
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
                stripe_ok = 0.0 if part in ("focinho", "patas", "peito") else (1 - w)
            ca.data[v.index].color = (*c, stripe_ok)
    bpy.ops.object.select_all(action="DESELECT")
    for o in parts:
        o.select_set(True)
    bpy.context.view_layer.objects.active = parts[0]
    bpy.ops.object.join()
    cat = bpy.context.object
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
    stripes.inputs["Scale"].default_value = 9.0; stripes.inputs["Distortion"].default_value = 3.0
    stripes.inputs["Detail"].default_value = 1.0
    L.new(mapped((1, 1, 1)), stripes.inputs["Vector"])
    sharp = N.new("ShaderNodeMapRange")
    sharp.inputs["From Min"].default_value = 0.5; sharp.inputs["From Max"].default_value = 0.66
    L.new(stripes.outputs["Fac"], sharp.inputs["Value"])
    amount = N.new("ShaderNodeMath"); amount.operation = "MULTIPLY"
    L.new(sharp.outputs["Result"], amount.inputs[0]); L.new(attr.outputs["Alpha"], amount.inputs[1])
    amount2 = N.new("ShaderNodeMath"); amount2.operation = "MULTIPLY"; amount2.inputs[1].default_value = cfg["stripes"]
    L.new(amount.outputs[0], amount2.inputs[0])
    mix = N.new("ShaderNodeMix"); mix.data_type = "RGBA"
    L.new(amount2.outputs[0], mix.inputs["Factor"]); L.new(attr.outputs["Color"], mix.inputs[6])
    mix.inputs[7].default_value = (*lin(cfg["stripe"]), 1)
    # fios de pelo: ruido alongado, clareia/escurece pouco
    fur = N.new("ShaderNodeTexNoise"); fur.inputs["Scale"].default_value = 1.0; fur.inputs["Detail"].default_value = 3.0
    L.new(mapped((70, 70, 30)), fur.inputs["Vector"])   # tufos de pelo visiveis na escala do jogo
    fr = N.new("ShaderNodeValToRGB")
    fr.color_ramp.elements[0].position = 0.3; fr.color_ramp.elements[0].color = (0.93, 0.93, 0.93, 1)
    fr.color_ramp.elements[1].position = 0.7; fr.color_ramp.elements[1].color = (1.04, 1.04, 1.04, 1)
    L.new(fur.outputs["Fac"], fr.inputs["Fac"])
    mul = N.new("ShaderNodeMix"); mul.data_type = "RGBA"; mul.blend_type = "MULTIPLY"; mul.inputs["Factor"].default_value = 1.0
    L.new(mix.outputs[2], mul.inputs[6]); L.new(fr.outputs["Color"], mul.inputs[7])
    sep = N.new("ShaderNodeSeparateXYZ"); L.new(tc.outputs["Object"], sep.inputs["Vector"])
    mr = N.new("ShaderNodeMapRange"); L.new(sep.outputs["Z"], mr.inputs["Value"])
    mr.inputs["From Min"].default_value = 0.05; mr.inputs["From Max"].default_value = 0.42
    grad = N.new("ShaderNodeValToRGB"); L.new(mr.outputs["Result"], grad.inputs["Fac"])
    grad.color_ramp.elements[0].color = (0.92, 0.9, 0.95, 1); grad.color_ramp.elements[1].color = (1.05, 1.04, 1.0, 1)
    shaded = N.new("ShaderNodeMix"); shaded.data_type = "RGBA"; shaded.blend_type = "MULTIPLY"; shaded.inputs["Factor"].default_value = 1.0
    L.new(mul.outputs[2], shaded.inputs[6]); L.new(grad.outputs["Color"], shaded.inputs[7])
    # acabamento pintado (Art/painted_look.py): fios de pelo ao longo do corpo (Y) com traco escuro
    # entre as mechas, pincelada em 3 tons e luz pintada (costas claras, barriga e queixo mais escuros)
    # mechas grossas e contrastadas: precisam ler com o gato a ~20 px na camera do jogo
    col = PL.strands(N, L, tc, shaded.outputs[2], (26, 5, 22), dark=0.62, width=0.09, spread=2.5)
    col = PL.strokes(N, L, tc, col, (30, 7, 26), 0.1, 5.0)
    col = PL.light(N, L, col, 1.7)
    L.new(col, bsdf.inputs["Base Color"])
    bump = N.new("ShaderNodeBump"); bump.inputs["Strength"].default_value = 0.3; bump.inputs["Distance"].default_value = 0.003
    L.new(fur.outputs["Fac"], bump.inputs["Height"]); L.new(bump.outputs["Normal"], bsdf.inputs["Normal"])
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
    albedo, normal = bake_textures(cat, set_target, 2048, os.path.join(tex_dir, f"{name}_Albedo.png"),
                                   os.path.join(tex_dir, f"{name}_Normal.png"), ao_dist=0.06, ao_strength=0.25)   # patas ficam sob o corpo: AO forte deixava o branco cinza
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
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(os.path.dirname(os.path.abspath(__file__)), f"Cat_{name}.blend"))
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

    def idle(t):
        p = 2 * math.pi * t
        R("chest", 1.5 * math.sin(p)); R("neck", 0, 0, 6 * math.sin(p))
        R("head", 2 * math.sin(2 * p))
        tail(14, 0, p)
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
    clip("Alert", 40, alert)

def render_previews(name, rig):
    scene = bpy.context.scene
    scene.render.engine = "BLENDER_WORKBENCH"
    scene.display.shading.light = "STUDIO"
    scene.display.shading.color_type = "TEXTURE"
    scene.display.shading.show_object_outline = True
    scene.render.resolution_x, scene.render.resolution_y = 420, 340
    w = bpy.data.worlds.new("w"); scene.world = w; w.color = (0.85, 0.88, 0.86)
    cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam")); scene.collection.objects.link(cam); scene.camera = cam
    cam.data.lens = 50
    shots = [("Idle", 1, (1.1, -1.2, 0.6)), ("Walk", 8, (1.4, 0.0, 0.35)), ("Run", 5, (1.4, 0.0, 0.35)),
             ("Sit", 1, (1.1, -1.2, 0.5)), ("Lie", 1, (1.3, 0.3, 0.6)), ("Alert", 1, (1.4, -0.4, 0.4))]
    for act_name, frame, pos in shots:
        rig.animation_data.action = bpy.data.actions[act_name]
        scene.frame_set(frame)
        cam.location = pos
        cam.rotation_mode = "QUATERNION"
        cam.rotation_quaternion = (Vector((0, -0.02, 0.2)) - Vector(pos)).to_track_quat("-Z", "Y")
        scene.render.filepath = os.path.join(PREVIEW_DIR, f"cat_{name}_{act_name}.png")
        bpy.ops.render.render(write_still=True)

for n in NAMES:
    build_cat(n, CATS[n])
