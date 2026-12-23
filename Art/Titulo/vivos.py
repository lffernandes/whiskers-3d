# Gatos da tela inicial: malha do jogo + porte, respiracao, peso no contato e pelo penteado preso na pele.
import bpy, math
import numpy as np
from mathutils import Vector, Matrix
V = Vector

# comprimento do pelo (m): corpo, bochecha/peito, rabo. Faixas de docs/estilo-gatos.md
PELO = {"Theo": (.014, .024, .017), "Gael": (.013, .022, .018), "Heitor": (.023, .036, .034), "Graveto": (.0075, .010, .009)}
FIOS = {"Theo": 95000, "Gael": 80000, "Heitor": 90000, "Graveto": 80000}
PORTE = {"Theo": .020, "Graveto": -.017}

def arrays(ob):
    me = ob.data; n = len(me.vertices); co = np.empty(n * 3, np.float32); me.vertices.foreach_get("co", co); no = np.empty(n * 3, np.float32); me.vertices.foreach_get("normal", no)
    w = {g.name: np.zeros(n, np.float32) for g in ob.vertex_groups}; nm = {g.index: g.name for g in ob.vertex_groups}
    for v in me.vertices:
        for g in v.groups: w[nm[g.group]][v.index] = g.weight
    return co.reshape(-1, 3), no.reshape(-1, 3), w

def islands(me):
    p = np.arange(len(me.vertices)); e = np.empty(len(me.edges) * 2, np.int32); me.edges.foreach_get("vertices", e); e = e.reshape(-1, 2)
    while True:
        m = np.minimum(p[e[:, 0]], p[e[:, 1]]); q = p.copy(); np.minimum.at(q, e[:, 0], m); np.minimum.at(q, e[:, 1], m); q = q[q]
        if (q == p).all(): return p
        p = q

def shapes(ob, name):
    """Chaves de forma: Respira (flanco e peito) e o porte do gato (Theo gordo, Graveto magro)."""
    co, no, w = arrays(ob); isl = islands(ob.data); body = isl == np.bincount(isl).argmax(); z = np.zeros(len(co), np.float32); G = lambda *n: sum((w.get(k, z) for k in n), z)
    torso = G("hips", "spine", "chest", "Fur_flank.L_1", "Fur_flank.R_1", "Fur_flank.L_2", "Fur_flank.R_2") * body; legs = G(*[f"{a}_{b}.{s}" for a in ("front", "back") for b in ("upper", "lower") for s in "LR"]) * body
    ob.shape_key_add(name="Basis"); mid = np.exp(-((co[:, 1] - .01) / .12) ** 2)
    def key(n, d, v): k = ob.shape_key_add(name=n); k.data.foreach_set("co", (co + d).astype(np.float32).ravel()); k.value = v
    key("Respira", no * (torso * mid * .0075 * np.array([1, .3, .75])[:, None]).T, 0)
    if name in PORTE: a = PORTE[name]; key("Porte", no * ((torso * (.45 + .55 * mid) + legs * .30) * a)[:, None] * np.array([1.0, .5, .8]), 1)
    if name == "Theo":      # a nuca gorda cobre a coleira por tras: a fita entra no pelo em vez de furar
        gola = ~body & (w["neck"] + w["chest"] > .6) & (co[:, 2] > .16); c = co[gola].mean(0); d = np.zeros_like(co); tras = gola & (co[:, 1] > c[1] - .01); d[tras] = (c - co[tras]) * [.45, .75, .60]; key("Gola", d, 1)
    return body

def contact(ob, target, mode="chao"):
    """Peso: o que passaria do apoio achata em cima dele."""
    m = ob.modifiers.new("Apoio", "SHRINKWRAP"); m.target = target; m.offset = .001
    if mode == "chao": m.wrap_method = "PROJECT"; m.use_project_z = True; m.use_positive_direction = True; m.use_negative_direction = False; m.project_limit = .09
    else: m.wrap_method = "NEAREST_SURFACEPOINT"; m.wrap_mode = "OUTSIDE"

def pixels(img):
    a = np.empty(len(img.pixels), np.float32); img.pixels.foreach_get(a); return a.reshape(img.size[1], img.size[0], 4)[:, :, :3]

def hair_mat(name, rough=.42, sheen=.0):
    m = bpy.data.materials.new(name); m.use_nodes = True; n, l = m.node_tree.nodes, m.node_tree.links; n.clear(); h = n.new("ShaderNodeBsdfHairPrincipled"); h.parametrization = "COLOR"; h.model = "CHIANG"
    at = n.new("ShaderNodeAttribute"); at.attribute_name = "cor"; l.new(at.outputs["Color"], h.inputs["Color"]); h.inputs["Roughness"].default_value = rough; h.inputs["Radial Roughness"].default_value = .55; h.inputs["Coat"].default_value = sheen
    o = n.new("ShaderNodeOutputMaterial"); l.new(h.outputs[0], o.inputs[0]); return m

def strands(ob, roots, uvs, pts, rad, cor, mat, name):
    """Curvas presas a pele: seguem a malha deformada pela UV (pts: fio x ponto x 3, no repouso)."""
    n, k, _ = pts.shape; cv = bpy.data.hair_curves.new(name); cv.add_curves([k] * n); cv.points.foreach_set("position", pts.astype(np.float32).ravel()); cv.points.foreach_set("radius", rad.astype(np.float32).ravel())
    a = cv.attributes.new("surface_uv_coordinate", "FLOAT2", "CURVE"); a.data.foreach_set("vector", uvs.astype(np.float32).ravel())
    a = cv.attributes.new("cor", "FLOAT_COLOR", "CURVE"); a.data.foreach_set("color", np.c_[cor, np.ones(n)].astype(np.float32).ravel())
    cv.materials.append(mat); o = bpy.data.objects.new(name, cv); ob.users_collection[0].objects.link(o); cv.surface = ob; cv.surface_uv_map = ob.data.uv_layers.active.name; ob.add_rest_position_attribute = True
    g = bpy.data.node_groups.get("Presa na pele")
    if not g:
        g = bpy.data.node_groups.new("Presa na pele", "GeometryNodeTree"); g.interface.new_socket("G", in_out="INPUT", socket_type="NodeSocketGeometry"); g.interface.new_socket("G", in_out="OUTPUT", socket_type="NodeSocketGeometry")
        i, d, u = g.nodes.new("NodeGroupInput"), g.nodes.new("GeometryNodeDeformCurvesOnSurface"), g.nodes.new("NodeGroupOutput"); g.links.new(i.outputs[0], d.inputs[0]); g.links.new(d.outputs[0], u.inputs[0])
    o.modifiers.new("Pele", "NODES").node_group = g; o.parent = ob.parent if False else None; o.matrix_world = ob.matrix_world; return o

def sample(ob, tris_ok, n, rng):
    """n pontos sorteados por area: posicao, normal, uv, vertice mais pesado."""
    me = ob.data; me.calc_loop_triangles(); t = np.empty(len(me.loop_triangles) * 3, np.int32); me.loop_triangles.foreach_get("vertices", t); t = t.reshape(-1, 3); lo = np.empty(len(t) * 3, np.int32); me.loop_triangles.foreach_get("loops", lo); lo = lo.reshape(-1, 3)
    uv = np.empty(len(me.loops) * 2, np.float32); me.uv_layers.active.data.foreach_get("uv", uv); uv = uv.reshape(-1, 2); k = tris_ok[t].all(1); t, lo = t[k], lo[k]
    co, no, w = arrays(ob); a = np.linalg.norm(np.cross(co[t[:, 1]] - co[t[:, 0]], co[t[:, 2]] - co[t[:, 0]]), axis=1); i = rng.choice(len(t), n, p=a / a.sum()); r = np.sqrt(rng.random(n)); s = rng.random(n); b = np.c_[1 - r, r * (1 - s), r * s]
    mixv = lambda q: (q[t[i]] * b[..., None]).sum(1); nn = mixv(no); nn /= np.linalg.norm(nn, axis=1, keepdims=True) + 1e-9
    return mixv(co), nn, (uv[lo[i]] * b[..., None]).sum(1), {g: (v[t[i]] * b).sum(1) for g, v in w.items() if v.any()}

def lin(c): return np.where(c <= .04045, c / 12.92, ((c + .055) / 1.055) ** 2.4)

def fur(ob, name, img, body, n=70000, seed=3):
    """Pelo curto: deita pra tras no corpo, foge do focinho na cara, desce nas pernas e acompanha o rabo."""
    rng = np.random.default_rng(seed); P, Nn, UV, w = sample(ob, body, n, rng); z = np.zeros(n); W = lambda *k: sum((w.get(q, z) for q in k), z); L0, LC, LT = PELO[name]
    a = pixels(img); h, wd = a.shape[:2]; C = a[(UV[:, 1] % 1 * h).astype(int) % h, (UV[:, 0] % 1 * wd).astype(int) % wd]
    pink = (C[:, 0] > .55) & (C[:, 0] - C[:, 1] > .22) & (C[:, 2] > C[:, 1] * .82)                       # dentro da orelha e nariz: pele
    head = W("head", "jaw", "neck"); ear = W("ear.L", "ear.R"); tail = W(*[f"Tail_{i}" for i in (1, 2, 3, 4)]); paw = W(*[f"{k}_paw.{s}" for k in ("front", "back") for s in "LR"]); leg = W(*[f"{k}_{j}.{s}" for k in ("front", "back") for j in ("upper", "lower") for s in "LR"]) + paw; tuft = W(*[g for g in w if g.startswith("Fur_")])
    nose = np.array([0, -.285, .305]); dn = np.linalg.norm(P - nose, axis=1); face = np.clip((dn - .03) / .15, 0, 1)
    eye = np.minimum(np.linalg.norm((P - [.06, -.262, .352]) * [1, .6, .8], axis=1), np.linalg.norm((P - [-.06, -.262, .352]) * [1, .6, .8], axis=1)); nearEye = np.clip((eye - .020) / .03, 0, 1)
    F = np.tile([0, 1.0, -.30], (n, 1)); hd = (P - nose) * [1, 1.1, 1]; F = np.where((head > .5)[:, None], hd, F); F = np.where((leg > .55)[:, None], [0, .25, -1.0], F); F = np.where((paw > .5)[:, None], [0, -.9, -.35], F); F = np.where((ear > .5)[:, None], [0, .1, 1.0], F)
    for i in (1, 2, 3, 4):
        b = ob.find_armature().data.bones[f"Tail_{i}"]; F = np.where((w.get(f"Tail_{i}", z) > .4)[:, None], np.array(b.tail_local - b.head_local) / b.length, F)
    F = F + rng.normal(0, .16, (n, 3)); F -= Nn * (F * Nn).sum(1, keepdims=True); F /= np.linalg.norm(F, axis=1, keepdims=True) + 1e-9
    L = np.full(n, L0); L = np.where(tail > .5, LT, L); L = np.where(head > .5, .0035 + (L0 * (1.1 if name == 'Heitor' else .8) - .0035) * face, L); L = np.maximum(L, tuft * LC); chest = (P[:, 1] < -.12) & (P[:, 2] < .25) & (P[:, 2] > .12); L = np.where(chest & (head < .4), LC * .85, L)
    L = np.where(leg > .55, L0 * .62, L); L = np.where(paw > .5, .0042, L); L = np.where(ear > .5, .0045, L); L *= .35 + .65 * nearEye; L *= rng.uniform(.65, 1.15, n)
    ok = ~pink & (eye > .017) & (P[:, 2] > .006); P, Nn, UV, F, L, C, dn = (q[ok] for q in (P, Nn, UV, F, L, C, dn)); n = len(P)
    # mechas: vizinhos fecham na mesma ponta, de leve
    cell = np.floor(P / .013).astype(np.int64); key = (cell * [73856093, 19349663, 83492791]).sum(1); _, inv = np.unique(key, return_inverse=True); cnt = np.bincount(inv); mean = np.stack([np.bincount(inv, q) / cnt for q in (P + F * L[:, None]).T], 1)[inv]
    s = np.linspace(0, 1, 5)[None, :, None]; Lk = L[:, None, None]; up = .50 * s - .30 * s * s; pts = P[:, None] - Nn[:, None] * .001 + Nn[:, None] * up * Lk + F[:, None] * (.35 * s + .62 * s * s) * Lk; pts += (mean[:, None] - pts[:, -1:]) * s ** 2 * .34; pts += np.cumsum(rng.normal(0, .035, pts.shape), 1) * Lk * s
    rad = np.tile(np.array([.00052, .00050, .00042, .00028, .00008]), (n, 1)) * rng.uniform(.8, 1.2, (n, 1)); cor = np.clip(lin(C) * rng.uniform(.82, 1.18, (n, 1)), .004, .92)
    return strands(ob, P, UV, pts, rad, cor, bpy.data.materials.get("Pelo") or hair_mat("Pelo"), f"{name}_Pelagem")

def rosto(ob):
    m = np.zeros(len(ob.data.vertices), bool)
    for p in ob.data.polygons:
        if p.material_index == 1: m[list(p.vertices)] = True
    return m

def pele(ob, img):
    """A textura do jogo traz sombra pintada na pele; com luz de verdade ela vira mancha. Aqui a pele e uma cor so, com um pouco de luz passando por dentro."""
    me = ob.data; a = pixels(img); h, wd = a.shape[:2]; uv = me.uv_layers.active.data
    def mat(n, c): m = bpy.data.materials.new(n); m.use_nodes = True; b = m.node_tree.nodes["Principled BSDF"]; b.inputs["Base Color"].default_value = (*lin(np.array(c)), 1); b.inputs["Roughness"].default_value = .62; b.inputs["Specular IOR Level"].default_value = .25; b.inputs["Subsurface Weight"].default_value = .25; b.inputs["Subsurface Radius"].default_value = (1, .35, .2); b.inputs["Subsurface Scale"].default_value = .018; me.materials.append(m); return len(me.materials) - 1
    lisa, nariz = mat("Pele", (.95, .80, .71)), mat("Pele_nariz", (.95, .73, .63)); n = 0
    for p in me.polygons:
        u = np.mean([uv[l].uv[:] for l in p.loop_indices], 0); c = a[int(u[1] * h) % h, int(u[0] * wd) % wd]
        if c[0] > .55 and abs(c[1] / c[0] - .875) < .05 and abs(c[2] / c[0] - .80) < .06:
            x, y, z = p.center; p.material_index = nariz if p.material_index == 1 and abs(x) < .022 and y > .18 and 1.24 < z < 1.31 else lisa; n += 1
    print("pele", n)

def cabelo(ob, img, n=70000, seed=9):
    """Fios deitados sobre as mechas da Izzy: a silhueta em blocos continua, a superficie ganha cabelo de verdade."""
    rng = np.random.default_rng(seed); co, no, w = arrays(ob); z = np.zeros(len(co)); hb = [g for g in w if g.startswith("Hair_") and "cachecol" not in g and "lanterna" not in g]; hw = sum((w[g] for g in hb), z) + w.get("DEF-head", z)
    P, Nn, UV, W = sample(ob, (hw > .6) & ~rosto(ob), n * 2, rng); a = pixels(img); h, wd = a.shape[:2]; C = a[(UV[:, 1] % 1 * h).astype(int) % h, (UV[:, 0] % 1 * wd).astype(int) % wd]
    red = (C[:, 0] > C[:, 1] * 2.2) & (C[:, 0] > C[:, 2] * 1.9) & (C[:, 0] > .18) & (C[:, 0] < .80) & (P[:, 2] > 1.05); P, Nn, UV, C = (q[red][:n] for q in (P, Nn, UV, C)); W = {k: v[red][:n] for k, v in W.items()}; n = len(P)
    top = np.array([0, co[hw > .6][:, 1].mean() - .03, co[hw > .6][:, 2].max() + .02]); F = P - top; F[:, 2] -= .10; F /= np.linalg.norm(F, axis=1, keepdims=True); bones = ob.find_armature().data.bones
    for g in hb:
        if g in W: b = bones[g]; d = np.array(b.tail_local - b.head_local) / b.length; F += d * (W[g] * 1.6)[:, None]
    F += rng.normal(0, .022, (n, 3)); F -= Nn * (F * Nn).sum(1, keepdims=True); F /= np.linalg.norm(F, axis=1, keepdims=True) + 1e-9
    uvl = ob.data.uv_layers.active.data
    def vermelho(p): u = np.mean([uvl[l].uv[:] for l in p.loop_indices], 0); c = a[int(u[1] * h) % h, int(u[0] * wd) % wd]; return c[0] > c[1] * 2.2
    # cada fio escorre pela superficie da mecha e so descola na ponta
    from mathutils.bvhtree import BVHTree
    me = ob.data; bvh = BVHTree.FromPolygons([V(c) for c in co.tolist()], [tuple(p.vertices) for p in me.polygons if hw[list(p.vertices)].min() > .6 and p.material_index == 0]); K = 8; L = rng.uniform(.07, .15, n); solto = rng.random(n) < .003; pts = np.empty((n, K, 3)); alt = rng.uniform(.0006, .0040, n)
    cara = BVHTree.FromPolygons([V(c) for c in co.tolist()], [tuple(p.vertices) for p in me.polygons if p.material_index == 1 or (co[list(p.vertices)][:, 1].min() > .10 and hw[list(p.vertices)].min() > .6 and not vermelho(p))]); fica = np.ones(n, bool)
    for i in range(n):
        p, d, n0, st, up = V(P[i]), V(F[i]), V(Nn[i]), L[i] / (K - 1), alt[i]; pts[i, 0] = p - n0 * .001
        for k in range(1, K):
            q = p + d * st; hit = bvh.find_nearest(q, .05)
            if hit[0] and hit[1].dot(n0) > .25 and not (solto[i] and k > 3): u = hit[1]; q = hit[0] + u * up * math.sin(math.pi * min(1, k / 4) / 2); d = (d - u * d.dot(u)).normalized(); n0 = u
            else: st *= .45; q = p + d * st; d = (d + V((0, 0, -.10))).normalized()      # acabou a mecha: so a pontinha fica solta
            pts[i, k] = q; p = q
        fica[i] = not any(cara.find_nearest(V(pts[i, k]), .006)[0] for k in (0, 1, 3, 5, 7))      # nada de fio riscando o rosto
    P, UV, C, pts = P[fica], UV[fica], C[fica], pts[fica]; n = len(P); print('fios', n)
    rad = np.tile(np.array([.00030, .00044, .00046, .00046, .00042, .00034, .00022, .00006]), (n, 1)); base = lin(np.array([.50, .115, .085])); cor = np.clip((lin(C) * .45 + base * .55) * rng.uniform(.65, 1.45, (n, 1)), .004, .8)
    return strands(ob, P, UV, pts, rad, cor, hair_mat("Fios_Izzy", .30, .0), "Izzy_Fios")

def soltos(quadro):
    """Fio cuja UV caiu num triangulo invalido nao acompanha a pele e fica parado no ar: some daqui."""
    from mathutils.bvhtree import BVHTree
    bpy.context.scene.frame_set(quadro); dg = bpy.context.evaluated_depsgraph_get()
    for o in [o for o in bpy.data.objects if o.type == "CURVES"]:
        bvh = BVHTree.FromObject(o.data.surface, dg); e = o.evaluated_get(dg).data; p = np.empty(len(e.points) * 3, np.float32); e.points.foreach_get("position", p); n = len(o.data.curves); r = p.reshape(n, -1, 3)[:, 0]
        fora = [i for i in range(n) if bvh.find_nearest(V(r[i]), .008)[0] is None]
        if fora: o.data.remove_curves(indices=fora)
        print("soltos", o.name, len(fora), "de", n)
