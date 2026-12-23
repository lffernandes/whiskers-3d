# Porta da casa amarela na hora dourada (docs/referencias/casa-da-izzy.png), construida por codigo.
import bpy, math, random
import numpy as np
from mathutils import Vector, Matrix
V = Vector; R = random.Random(7); RN = np.random.default_rng(7)
HOUSE = Matrix.Rotation(math.radians(-14), 4, "Z")      # fachada foge pra esquerda, na direcao da rua
def rgb(h): h = h.lstrip("#"); return tuple((int(h[i:i + 2], 16) / 255) ** 2.2 for i in (0, 2, 4)) + (1,)

def pm(name, cols, scale=3.0, bump=.3, rough=.88, stretch=(1, 1, 1), per_object=.0, emit=0, dist=.01, attr=False):
    """Material pintado: manchas largas entre tons vizinhos, relevo fino, sempre fosco."""
    m = bpy.data.materials.new(name); m.use_nodes = True; n, l = m.node_tree.nodes, m.node_tree.links; bs = n["Principled BSDF"]; bs.inputs["Roughness"].default_value = rough; bs.inputs["Specular IOR Level"].default_value = .2
    co = n.new("ShaderNodeTexCoord"); mp = n.new("ShaderNodeMapping"); mp.inputs["Scale"].default_value = [scale * s for s in stretch]; l.new(co.outputs["Object"], mp.inputs[0])
    ns = n.new("ShaderNodeTexNoise"); ns.inputs["Scale"].default_value = 1; ns.inputs["Detail"].default_value = 6; ns.inputs["Roughness"].default_value = .62; l.new(mp.outputs[0], ns.inputs[0])
    rp = n.new("ShaderNodeValToRGB"); e = rp.color_ramp.elements
    while len(e) < len(cols): e.new(.5)
    for i, c in enumerate(cols): e[i].position = .33 + .34 * i / max(1, len(cols) - 1); e[i].color = rgb(c)
    l.new(ns.outputs[0], rp.inputs[0]); out = rp.outputs[0]
    if attr:       # cor propria de cada folha/pedra, gravada na malha
        at = n.new("ShaderNodeAttribute"); at.attribute_name = "cor"; mx = n.new("ShaderNodeMix"); mx.data_type = "RGBA"; mx.blend_type = "MULTIPLY"; mx.inputs[0].default_value = 1; l.new(out, mx.inputs[6]); l.new(at.outputs[0], mx.inputs[7]); out = mx.outputs[2]
    l.new(out, bs.inputs["Base Color"])
    if bump:
        n2 = n.new("ShaderNodeTexNoise"); n2.inputs["Scale"].default_value = 5; n2.inputs["Detail"].default_value = 4; l.new(mp.outputs[0], n2.inputs[0]); bp = n.new("ShaderNodeBump"); bp.inputs["Strength"].default_value = bump; bp.inputs["Distance"].default_value = dist; l.new(n2.outputs[0], bp.inputs["Height"]); l.new(bp.outputs[0], bs.inputs["Normal"])
    if emit: l.new(out, bs.inputs["Emission Color"]); bs.inputs["Emission Strength"].default_value = emit
    return m

def leafy(m, t=.45):   # folha deixa passar luz: e o que da a hora dourada
    n, l = m.node_tree.nodes, m.node_tree.links; bs = n["Principled BSDF"]; tr = n.new("ShaderNodeBsdfTranslucent"); mx = n.new("ShaderNodeMixShader"); mx.inputs[0].default_value = t
    l.new(bs.inputs["Base Color"].links[0].from_socket, tr.inputs[0]); l.new(bs.outputs[0], mx.inputs[1]); l.new(tr.outputs[0], mx.inputs[2]); l.new(mx.outputs[0], n["Material Output"].inputs[0]); return m

def obj(name, me, m, M=None, col="perto"):
    o = bpy.data.objects.new(name, me); bpy.data.collections[col].objects.link(o)
    if m: me.materials.append(m)
    if M is not None: o.matrix_world = M
    return o

def mesh(name, v, f, m, M=None, col="perto", smooth=False, colors=None):
    me = bpy.data.meshes.new(name); me.from_pydata([tuple(x) for x in v], [], [tuple(int(i) for i in x) for x in f]); me.update()
    if smooth: me.polygons.foreach_set("use_smooth", [True] * len(me.polygons))
    if colors is not None: a = me.color_attributes.new("cor", "FLOAT_COLOR", "POINT"); a.data.foreach_set("color", np.c_[colors, np.ones(len(colors))].astype(np.float32).ravel())
    return obj(name, me, m, M, col)

def bevel(o, w=.012, seg=2): b = o.modifiers.new("b", "BEVEL"); b.width = w; b.segments = seg; b.limit_method = "ANGLE"; o.data.polygons.foreach_set("use_smooth", [True] * len(o.data.polygons)); w = o.modifiers.new("n", "WEIGHTED_NORMAL"); return o

CUBE = np.array([(x, y, z) for x in (-.5, .5) for y in (-.5, .5) for z in (-.5, .5)]); CF = np.array([(0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)])
def box(name, c, s, m, M=HOUSE, bv=.012, col="perto", rot=None):
    v = CUBE * np.array(s)
    if rot is not None: v = v @ np.array(Matrix.Rotation(rot[1], 3, rot[0])).T
    o = mesh(name, v + np.array(c), CF, m, M, col); return bevel(o, bv) if bv else o

def many(name, C, S, m, M=None, ang=None, jit=.0, bv=.01, col="perto", tint=None):
    """Muitos blocos numa malha so (pedras, tabuas)."""
    n = len(C); v = np.repeat(CUBE[None], n, 0) * np.asarray(S)[:, None, :]; v += RN.normal(0, jit, v.shape) if jit else 0
    if ang is not None: c, s = np.cos(ang)[:, None], np.sin(ang)[:, None]; v = np.stack([v[..., 0] * c - v[..., 1] * s, v[..., 0] * s + v[..., 1] * c, v[..., 2]], -1)
    v += np.asarray(C)[:, None, :]; f = (CF[None] + 8 * np.arange(n)[:, None, None]).reshape(-1, 4); t = np.repeat(tint if tint is not None else RN.uniform(.8, 1.12, (n, 1)) * np.ones(3), 8, 0)
    return bevel(mesh(name, v.reshape(-1, 3), f, m, M, col, colors=t), bv, 2)

def tube(name, pts, r, m, M=HOUSE, col="perto", cyclic=False, res=4, taper=None):
    cu = bpy.data.curves.new(name, "CURVE"); cu.dimensions = "3D"; cu.bevel_depth = r; cu.bevel_resolution = 3; s = cu.splines.new("NURBS" if len(pts) > 3 else "POLY"); s.points.add(len(pts) - 1)
    for i, p in enumerate(pts): s.points[i].co = (*p, 1); s.points[i].radius = taper[i] if taper else 1
    if len(pts) > 3: s.use_endpoint_u = True; s.order_u = 4; s.resolution_u = res
    s.use_cyclic_u = cyclic; return obj(name, cu, m, M, col)

def lathe(name, prof, m, M, seg=40, col="perto"):
    a = np.linspace(0, 2 * np.pi, seg, endpoint=False); v = [(r * math.cos(t), r * math.sin(t), z) for r, z in prof for t in a]
    f = [(i * seg + j, i * seg + (j + 1) % seg, (i + 1) * seg + (j + 1) % seg, (i + 1) * seg + j) for i in range(len(prof) - 1) for j in range(seg)]; return mesh(name, v, f, m, M, col, True)

# ---------- folhas ----------
def leaf_shape(kind):
    if kind == "bract": o = [(0, 0), (.32, .22), (.40, .55), (.22, .88), (0, 1), (-.22, .88), (-.40, .55), (-.32, .22)]; fold = .10
    elif kind == "long": o = [(0, 0), (.10, .25), (.13, .5), (.09, .8), (0, 1), (-.09, .8), (-.13, .5), (-.10, .25)]; fold = .06
    else: o = [(0, 0), (.22, .18), (.30, .45), (.20, .75), (0, 1), (-.20, .75), (-.30, .45), (-.22, .18)]; fold = .07
    v = [(0, .35, 0), (0, .7, -.02)] + [(x, y, abs(x) * fold * 6 - .12 * y * y) for x, y in o]
    f = [(0, 2, 3), (0, 3, 4), (0, 4, 1), (1, 4, 5), (1, 5, 6), (1, 6, 7), (1, 7, 8), (0, 1, 8), (0, 8, 9), (0, 9, 2)]; return np.array(v), np.array(f)

def leaves(name, P, D, size, m, cols, kind="leaf", M=None, col="perto", up=.35, spread=.7):
    """Folhas em P apontando pra D (com desvio): uma malha so, cada folha com seu tom."""
    v0, f0 = leaf_shape(kind); n = len(P); d = np.asarray(D, float) + RN.normal(0, spread, (n, 3)); d[:, 2] += up; d /= np.linalg.norm(d, axis=1, keepdims=True)
    r = np.cross(d, RN.normal(0, 1, (n, 3)) + (0, 0, 2)); r /= np.linalg.norm(r, axis=1, keepdims=True); u = np.cross(r, d); s = (np.asarray(size) * RN.uniform(.65, 1.25, n))[:, None, None]
    v = (v0[None, :, :1] * r[:, None] + v0[None, :, 1:2] * d[:, None] + v0[None, :, 2:] * u[:, None]) * s + np.asarray(P)[:, None]
    f = (f0[None] + len(v0) * np.arange(n)[:, None, None]).reshape(-1, 3); pal = np.array([rgb(c)[:3] for c in cols]); c = pal[RN.integers(0, len(pal), n)] * RN.uniform(.75, 1.2, (n, 1))
    return mesh(name, v.reshape(-1, 3), f, m, M, col, True, np.repeat(c, len(v0), 0))

def blob(c, r, n, flat=1.0): d = RN.normal(0, 1, (n, 3)); d /= np.linalg.norm(d, axis=1, keepdims=True); d[:, 2] *= flat; return np.array(c) + d * np.array(r) * RN.uniform(.72, 1.05, (n, 1)), d

def monstera(name, base, m, M, n=7, L=.42, cols=("#3f6b35", "#527f3c", "#2f5a38")):
    vs, fs, cs = [], [], []; pal = [rgb(c)[:3] for c in cols]
    for i in range(n):
        a = i / n * 6.283 + R.uniform(-.3, .3); el = R.uniform(.5, 1.15); st = R.uniform(.7, 1.1) * L * 1.1; h = V((math.cos(a) * math.cos(el), math.sin(a) * math.cos(el), math.sin(el))) * st
        tube(name + "_h", [V(base), V(base) + h * .5 + V((0, 0, .05)), V(base) + h * .8 + V((0, 0, .05)), V(base) + h], .007, m, M)
        fw = V((math.cos(a), math.sin(a), -.25 + R.uniform(-.2, .3))).normalized(); rt = fw.cross(V((0, 0, 1))).normalized(); up = rt.cross(fw); s = L * R.uniform(.7, 1.1); k = len(vs); N = 36; pts = []
        for j in range(N + 1):
            t = j / N; w = math.sin(min(1, t * 1.08) * math.pi) ** .62 * .46 * (1 - .25 * t); notch = 1 if (j % 6) not in (3, 4) or t < .2 or t > .9 else .42; pts.append((t, w, notch))
        for t, w, nt in pts:
            c = V(base) + h + fw * (t * s)
            for q in (-w * nt, 0, w * nt): vs.append(c + rt * (q * s) + up * (abs(q) * s * .35 - t * t * s * .28)); cs.append(np.array(pal[i % len(pal)]) * (1.0 if q else .8))
        fs += [(k + 3 * j + a_, k + 3 * j + a_ + 1, k + 3 * j + a_ + 4, k + 3 * j + a_ + 3) for j in range(N) for a_ in (0, 1)]
    return mesh(name, vs, fs, m, M, "perto", True, np.array(cs))

def ball_yarn(name, r, m, M, turns=70, th=.0085, seed=3, col="perto"):
    rr = random.Random(seed); cu = bpy.data.curves.new(name, "CURVE"); cu.dimensions = "3D"; cu.bevel_depth = th; cu.bevel_resolution = 2; ax = V((0, 0, 1))
    for i in range(turns):
        if i % 9 == 0: ax = V((rr.gauss(0, 1), rr.gauss(0, 1), rr.gauss(0, 1))).normalized()          # lacadas em feixes, como novelo de verdade
        a = (ax + V((rr.gauss(0, .13), rr.gauss(0, .13), rr.gauss(0, .13)))).normalized(); u = a.orthogonal().normalized(); w = a.cross(u); off = rr.uniform(-.35, .35) * r; q = math.sqrt(r * r - off * off) - th * .4 + rr.uniform(-.5, .5) * th
        s = cu.splines.new("POLY"); s.points.add(47); s.use_cyclic_u = True
        for j in range(48): t = j / 48 * 6.2832; s.points[j].co = (*(a * off + (u * math.cos(t) + w * math.sin(t)) * q), 1)
    o = obj(name, cu, m, M, col); bpy.ops.mesh.primitive_uv_sphere_add(radius=r * .94); c = bpy.context.object; c.data.materials.append(m); c.matrix_world = M; [k.objects.unlink(c) for k in list(c.users_collection)]; bpy.data.collections[col].objects.link(c); return o, c

def fio_mat():
    m = pm("La", ["#a8201c", "#c4312a", "#d8463a"], 14, 0); n, l = m.node_tree.nodes, m.node_tree.links; co = n.new("ShaderNodeTexCoord"); w = n.new("ShaderNodeTexWave"); w.inputs["Scale"].default_value = 60; w.bands_direction = "DIAGONAL"; b = n.new("ShaderNodeBump"); b.inputs["Strength"].default_value = .6; b.inputs["Distance"].default_value = .003
    l.new(co.outputs["Object"], w.inputs[0]); l.new(w.outputs["Fac"], b.inputs["Height"]); l.new(b.outputs[0], n["Principled BSDF"].inputs["Normal"]); return m

def build():
    for c in ("perto", "longe"): k = bpy.data.collections.new(c); bpy.context.scene.collection.children.link(k)
    H = HOUSE; T = lambda x, y, z=0: H @ Matrix.Translation((x, y, z))
    wall = pm("Reboco", ["#d99a2e", "#eab045", "#f2c25c"], 1.6, .35, dist=.02); base = pm("Barrado", ["#b9674a", "#c97b58", "#d99271"], 2.2, .4); white = pm("Caixilho", ["#e4d6bd", "#f1e6d2", "#faf2e2"], 5, .25)
    wood = pm("Porta", ["#6b3a22", "#87492a", "#a05c35"], 5, .5, stretch=(6, 6, .5)); woodd = pm("Madeira", ["#573222", "#6d402a", "#855338"], 6, .5, stretch=(1, 6, 6)); stone = pm("Pedra", ["#c5ac90", "#d8c2a4", "#e5d2b8"], 4, .5, attr=True, dist=.012)
    slab = pm("Degrau", ["#c5ac90", "#d8c2a4", "#e5d2b8"], 4, .5, dist=.012); clay = pm("Barro", ["#a94f30", "#c1633c", "#d27b4e"], 5, .35); tile = pm("Telha", ["#a34a2c", "#c05f38", "#d47a4b"], 3, .4, attr=True); green = leafy(pm("Folha", ["#dcdcdc", "#ffffff"], 6, 0, .7, attr=True)); pink = leafy(pm("Flor", ["#e8e8e8", "#ffffff"], 6, 0, .8, attr=True), .5); iron = pm("Ferro", ["#26211f", "#38302c"], 8, .2, .6); red = fio_mat(); brass = pm("Latao", ["#b98a35", "#d8ac52"], 6, .1, .45)
    # paredes em volta da porta e da janela (buracos de verdade: batente e peitoril tem fundura)
    W0, W1, HT = -1.55, 3.6, 2.75; dx, dh, sill = .50, 1.98 + .30, .98; wx0, wx1, wt = .98, 1.92, 2.05
    for n, x0, x1, z0, z1 in (("a", W0, -dx, 0, HT), ("b", -dx, dx, dh, HT), ("c", dx, wx0, 0, HT), ("d", wx0, wx1, 0, sill), ("e", wx0, wx1, wt, HT), ("f", wx1, W1, 0, HT)): box("Parede_" + n, ((x0 + x1) / 2, .14, (z0 + z1) / 2), (x1 - x0, .28, z1 - z0), wall, bv=0)
    box("Lateral", (W0 + .14, 2.2, HT / 2), (.28, 4.2, HT), wall, bv=0)
    for x0, x1 in ((W0 - .02, -dx - .1), (dx + .1, W1)): box("Barra", ((x0 + x1) / 2, -.012, .19), (x1 - x0, .05, .38), base, bv=.01)
    # porta
    for i in range(5): box(f"Tabua{i}", (-.39 + i * .195, .13, .30 + .97), (.188, .05, 1.94), wood, bv=.007)
    for z in (.62, 1.95): box("Travessa", (0, .098, z), (.93, .03, .13), wood, bv=.008)
    for x in (-dx + .035, dx - .035): box("Batente", (x, .03, .30 + 1.0), (.09, .2, 2.06), white, bv=.01)
    box("Verga", (0, .02, dh + .02), (1.12, .22, .11), white, bv=.012); box("Gateira", (.17, .092, .54), (.27, .03, .31), white, bv=.02); box("Gateira_tampa", (.17, .072, .53), (.19, .02, .22), pm("Tampa", ["#4a4038", "#5d5048"], 6, .1), bv=.03)
    lathe("Macaneta", [(0, 0), (.028, .0), (.034, .02), (.026, .045), (0, .052)], brass, T(-.34, .10, 1.22) @ Matrix.Rotation(math.pi / 2, 4, "X"), 24)
    # janela: luz de dentro, cortina, peitoril
    glow = pm("Dentro", ["#ffb45a", "#ffcf86", "#ffe2ac"], 1.5, 0, emit=1.6); box("Interior", ((wx0 + wx1) / 2, .55, (sill + wt) / 2), (1.1, .02, 1.2), glow, bv=0)
    cur = leafy(pm("Cortina", ["#efe0c4", "#fbf1dc"], 8, .2, stretch=(6, 1, .4)), .6)
    for s in (-1, 1):
        xs = np.linspace(0, 1, 40); v = []; cx = (wx0 + wx1) / 2
        for z in np.linspace(0, 1, 14): w = .17 + .17 * (z - .35) ** 2 * 2; v += [(cx + s * (.45 - w * x), .33 + .022 * math.sin(x * 26), sill + .06 + z * 1.0) for x in xs]
        mesh("Cortina", v, [(j * 40 + i, j * 40 + i + 1, j * 40 + 41 + i, j * 40 + 40 + i) for j in range(13) for i in range(39)], cur, H, "perto", True)
    for x in (wx0 + .02, wx1 - .02): box("Caix", (x, .06, (sill + wt) / 2), (.08, .24, wt - sill), white)
    box("Caix_t", ((wx0 + wx1) / 2, .05, wt), (1.06, .26, .09), white); box("Mont", ((wx0 + wx1) / 2, .24, (sill + wt) / 2 + .1), (.04, .04, .85), white, bv=.006); box("Trav", ((wx0 + wx1) / 2, .24, 1.62), (.9, .04, .04), white, bv=.006); box("Peitoril", ((wx0 + wx1) / 2 + .02, -.10, sill - .01), (1.16, .62, .07), white, bv=.018)
    # degrau, tapete
    box("Patamar", (0, -.33, .15), (1.75, .70, .30), slab, bv=.03); box("Patamar_tampa", (0, -.345, .285), (1.82, .75, .05), slab, bv=.02)
    mat = pm("Capacho", ["#8a5a33", "#a8743f", "#bd8b52"], 60, 1.0, .95, dist=.02); box("Capacho", (.0, -.22, .322), (.92, .38, .03), mat, bv=.012)
    # telhado: capa e bica
    M = H @ Matrix.Translation((0, -.52, HT - .06)) @ Matrix.Rotation(math.radians(24), 4, "X"); v, f, c = [], [], []; k = 0
    for ix in range(-12, 27):
        for iy in range(9):
            for con in (1, -1):
                x = ix * .17 + (.085 if con < 0 else 0); y0 = iy * .30 + R.uniform(-.015, .015); g = R.uniform(.72, 1.15); g = (g, g * R.uniform(.92, 1.05), g * R.uniform(.88, 1.05))
                for y, r in ((y0, .092), (y0 + .36, .074)):
                    for j in range(9): t = j / 8 * math.pi; v.append((x + math.cos(t) * r, y, con * math.sin(t) * r * .8 + (.035 if con > 0 else .02) + (.028 if y == y0 else 0))); c.append(g)
                f += [(k + j, k + j + 1, k + 10 + j, k + 9 + j) for j in range(8)]; k += 18
    o = mesh("Telhas", v, f, tile, M, "perto", True, np.array(c)); sd = o.modifiers.new("s", "SOLIDIFY"); sd.thickness = .014
    box("Beiral", (1.0, -.22, HT - .10), (5.4, .62, .05), woodd); [box("Caibro", (-1.6 + i * .42, -.25, HT - .16), (.06, .62, .07), woodd, bv=.006) for i in range(13)]
    # varal de luzinhas
    bulb = pm("Lampada", ["#ffc665", "#ffe0a0"], 3, 0, emit=14); xs = [-2.6, -1.55, -.55, .45, 1.45, 2.45, 3.4]
    for a, b in zip(xs, xs[1:]):
        P = [V((a + (b - a) * t, -.56, 2.50 - .19 * (1 - (2 * t - 1) ** 2))) for t in np.linspace(0, 1, 13)]; tube("Fio_luz", P, .0055, iron)
        for i in (1, 3, 5, 7, 9, 11): bpy.ops.mesh.primitive_uv_sphere_add(segments=16, ring_count=10, radius=.026); o = bpy.context.object; o.scale.z = 1.25; o.data.materials.append(bulb); o.matrix_world = H @ Matrix.Translation(P[i] - V((0, 0, .045))) @ Matrix.Diagonal((1, 1, 1.3, 1)); [q.objects.unlink(o) for q in list(o.users_collection)]; bpy.data.collections["perto"].objects.link(o); lathe("Soquete", [(.0, .03), (.012, .03), (.014, 0), (0, 0)], iron, H @ Matrix.Translation(P[i] - V((0, 0, .02))), 10)
    # lampiao
    lathe("Lamp_vidro", [(.045, 0), (.065, .16), (.02, .19)], pm("Vidro", ["#ffcf80", "#ffe7b8"], 2, 0, emit=5), T(-.80, -.17, 1.74), 6); lathe("Lamp_tampa", [(.09, 0), (.05, .06), (.012, .10), (0, .13)], iron, T(-.80, -.17, 1.925), 6); lathe("Lamp_base", [(0, -.05), (.03, -.03), (.055, 0), (.0, .003)], iron, T(-.80, -.17, 1.74), 6); tube("Lamp_braco", [(-.80, 0, 1.98), (-.80, -.06, 2.10), (-.80, -.15, 2.12), (-.80, -.17, 2.04)], .010, iron)
    # a marca pintada na parede: novelo, fio que desce e a patinha (identidade visual)
    pn = pm("Tinta", ["#a92a22", "#bf3a2e"], 9, .1); cx, cz = -1.12, 1.62
    mesh("Marca", [(cx, -.003, cz)] + [(cx + .075 * math.cos(t), -.003, cz + .075 * math.sin(t)) for t in np.linspace(0, 2 * np.pi, 32, endpoint=False)], [(0, i + 1, (i + 1) % 32 + 1) for i in range(32)], pn, H)
    for k_, (dy, sl) in enumerate(((.02, .3), (-.01, .25), (-.04, .2))): tube("Marca_l", [(cx - .055, -.006, cz + dy - sl * .05), (cx - .02, -.006, cz + dy + .012), (cx + .02, -.006, cz + dy + .02), (cx + .058, -.006, cz + dy + sl * .06)], .003, wall)
    tube("Marca_fio", [(cx, -.003, cz - .07), (cx + .10, -.003, cz - .2), (cx - .10, -.003, cz - .36), (cx + .06, -.003, cz - .5), (cx + .16, -.003, cz - .42), (cx + .08, -.003, cz - .36), (cx + .05, -.003, cz - .55), (cx + .20, -.003, cz - .70), (cx + .30, -.003, cz - .68)], .0075, pn)
    for px, pz, pr in ((.38, -.70, .034), (.335, -.645, .014), (.365, -.622, .015), (.40, -.622, .015), (.43, -.648, .014)): mesh("Pata", [(cx + px, -.004, cz + pz)] + [(cx + px + pr * 1.15 * math.cos(t), -.004, cz + pz + pr * math.sin(t)) for t in np.linspace(0, 2 * np.pi, 18, endpoint=False)], [(0, i + 1, (i + 1) % 18 + 1) for i in range(18)], pn, H)
    # calcada: lajes irregulares
    C, S = [], []; y = -7.5
    while y < .4:
        h = R.uniform(.42, .62); x = -9 + R.uniform(-.4, 0)
        while x < 6: w = R.uniform(.45, .95); C.append((x + w / 2, y + h / 2, -.04 + R.uniform(-.006, .006))); S.append((w - .022, h - .022, .08)); x += w
        y += h
    tn = np.array([rgb(c)[:3] for c in ("#f6e3c8", "#e9d3bf", "#dcc6c9", "#f3dcb6", "#cdbccb")]) * 1.15
    many("Calcada", C, S, stone, H, None, .006, .012, tint=tn[RN.integers(0, 5, len(C))]); box("Terra", (-2, -4.6, -.10), (24, 10, .06), pm("Rejunte", ["#7d6a52", "#93805f"], 4, .5), bv=0)
    # mureta do jardim, da quina da casa pra rua
    box("Mureta", (-2.05, .02, .31), (1.05, .26, .62), wall, bv=.02); C = [(-2.36 + i * .44, .02, .655) for i in range(2)]; many("Mureta_tampa", C, [(.43, .36, .075)] * 2, stone, H, None, .004, .014); box("Pilar", (-2.72, .02, .42), (.30, .34, .84), wall, bv=.02); box("Pilar_t", (-2.72, .02, .87), (.40, .44, .07), slab, bv=.02)
    # vasos
    def pot(x, y, z, r, h): lathe("Vaso", [(0, 0), (r * .68, 0), (r * .95, h * .82), (r * 1.1, h * .82), (r * 1.12, h), (r * .95, h), (r * .9, h * .88), (0, h * .86)], clay, T(x, y, z)); return (x, y, z + h * .86)
    G = ["#4f7a36", "#6a9440", "#86a94a", "#3f6a3a"]; b = pot(-1.22, -.30, 0, .15, .26); monstera("Costela", b, green, H, 9, .36)
    b = pot(-.80, -.22, 0, .10, .17); P, D = blob((b[0], b[1], b[2] + .10), (.12, .12, .13), 150); leaves("Manjericao", P, D, .07, green, G, M=H)
    b = pot(2.35, -.32, 0, .17, .30); P, D = blob((b[0], b[1], b[2] + .02), (.05, .05, .02), 70); leaves("Espada", P, D * .5 + (0, 0, 1.2), .55, green, G, "long", H, spread=.25)
    b = pot(1.05, -.20, 0, .11, .19); P, D = blob((b[0], b[1], b[2] + .1), (.15, .13, .12), 170); leaves("Geranio", P, D, .075, green, G, M=H); P, D = blob((b[0], b[1], b[2] + .17), (.14, .12, .11), 60, .8); leaves("Geranio_f", P, D, .045, pink, ["#ff7a3c", "#f79a3a", "#ffb04d"], "bract", H)
    b = pot(1.72, -.20, sill + .02, .075, .12); P, D = blob((b[0], b[1], b[2] + .06), (.08, .08, .07), 90); leaves("Vasinho", P, D, .055, green, G, M=H)
    # jardim atras da mureta e primavera subindo pela quina
    for c, r, n, sz in (((-2.05, .50, .66), (.50, .35, .40), 1300, .11), ((-2.55, .55, .55), (.35, .3, .30), 600, .10), ((-1.75, .35, .9), (.22, .2, .45), 450, .10)): P, D = blob(c, r, n); leaves("Moita", P, D, sz, green, G, M=H)
    monstera("Costela2", (-2.25, .26, .62), green, H, 8, .40); P, D = blob((-2.5, .28, .74), (.25, .14, .14), 46); leaves("Florzinha", P, D, .07, pink, ["#fff0c8", "#ffe08a", "#fff7e4"], "bract", H)
    path = [(-1.62, .0, .6), (-1.66, -.02, 1.2), (-1.60, -.05, 1.8), (-1.5, -.12, 2.3), (-1.15, -.42, 2.62), (-.7, -.58, 2.78)]; tube("Primavera_tronco", path, .022, woodd, taper=[1.4, 1.2, 1, .9, .7, .4]); LP, LD, FP, FD = [], [], [], []
    for (x, y, z), r, n in (((-1.66, -.03, 1.35), .20, 170), ((-1.66, -.06, 1.75), .27, 330), ((-1.62, -.12, 2.1), .33, 480), ((-1.45, -.28, 2.42), .36, 560), ((-1.1, -.5, 2.66), .30, 420), ((-.72, -.62, 2.76), .22, 220), ((-2.0, -.05, 2.2), .24, 240)):
        P, D = blob((x, y, z), (r, r * .8, r), n); q = RN.random(n) < .58; FP.append(P[q]); FD.append(D[q]); LP.append(P[~q] * 1.0); LD.append(D[~q])
    leaves("Primavera_f", np.concatenate(LP), np.concatenate(LD), .085, green, G, M=H); leaves("Primavera", np.concatenate(FP), np.concatenate(FD), .070, pink, ["#d6287a", "#e8478f", "#c21f77", "#f06aa4"], "bract", H, up=-.05)
    P = np.c_[np.r_[RN.normal(-1.5, .55, 46), RN.normal(-.6, 1.2, 26)], np.r_[RN.normal(-.75, .4, 46), RN.normal(-1.7, .7, 26)], np.full(72, .012)]; leaves("Petalas", P, np.tile((1, 0, 0), (72, 1)), .055, pink, ["#d6287a", "#e8478f", "#f06aa4"], "bract", H, up=0, spread=.9).data.transform(Matrix.Diagonal((1, 1, .25, 1)))
    # ---------- longe: rua, casas, arvores, morro, ceu ----------
    C, S = [], []; rx = lambda y: -3.9 - .10 * y
    for iy in range(120):
        for ix in range(22): C.append((rx(iy * .22) + (ix - 11) * .21 + (iy % 2) * .1 + R.uniform(-.02, .02), .8 + iy * .22 + R.uniform(-.02, .02), -.07 + R.uniform(-.012, .008) - .012 * abs(ix - 11) / 11)); S.append((.195, .205, .09))
    many("Rua", C, S, stone, None, RN.normal(0, .06, len(C)), .008, .02, "longe", RN.uniform(.62, .95, (len(C), 1)) * np.array([1.0, .86, .80]))
    box("Chao_longe", (-5, 20, -.16), (60, 44, .1), pm("Chao2", ["#a88f72", "#bfa684"], .6, .2), None, 0, "longe")
    cols = [["#7fa9b8", "#94bcc6"], ["#e5a08a", "#efb7a0"], ["#e9cf94", "#f1dcab"], ["#b9a3c4", "#cab7d2"], ["#d98b73", "#e6a288"], ["#a9c0a0", "#bdd0b2"]]; winm = pm("Jan_luz", ["#ffc46e", "#ffdd9d"], 2, 0, emit=3.5); shut = pm("Venez", ["#5e7f7a", "#76958c"], 6, .1)
    for side, x0, n in ((-1, -5.7, 7), (1, -.9, 5)):
        y = 3.2 if side < 0 else 7.0
        if side < 0: y = 7.4
        for i in range(n):
            w = R.uniform(2.8, 3.8); h = R.uniform(2.4, 3.1); dp = 3.4; x = x0 - .10 * y + (R.uniform(-.2, .2)); m = pm(f"Casa{side}{i}", cols[(i + (side > 0) * 2) % 6], 1.2, .2, emit=.30); xc = x + side * dp / 2 if side > 0 else x - dp / 2
            box("Casa", (xc, y + w / 2, h / 2), (dp, w - .06, h), m, None, .03, "longe"); f = x if side > 0 else x
            for s2 in (-1, 1): bx = box("Agua", (xc + s2 * dp / 4 * 1.05, y + w / 2, h + .42), (dp / 2 * 1.22, w + .25, .09), tile, None, .02, "longe", ("Y", s2 * .42))
            for yy, zz, ww, hh, mm in ((w * .28, 1.35, .62, .8, winm if i % 2 else shut), (w * .74, .98, .72, 1.9, woodd)): box("Vao", (f - side * .02, y + yy, zz), (.08, ww, hh), mm, None, .01, "longe"); box("Vao_m", (f - side * .01, y + yy, zz), (.06, ww + .16, hh + .16), white, None, .01, "longe")
            y += w
    def tree(x, y, h, r, cs, n=2600, sz=.26):
        tube("Tronco", [(x, y, 0), (x + .1, y, h * .35), (x - .05, y, h * .65), (x, y, h)], .13, woodd, None, "longe"); L, D = [], []
        for k in range(7): c = (x + R.uniform(-.7, .7) * r, y + R.uniform(-.6, .6) * r, h + R.uniform(-.35, .6) * r); P, d = blob(c, (r * .62,) * 3, n // 7); L.append(P); D.append(d)
        leaves("Copa", np.concatenate(L), np.concatenate(D), sz, green, cs, col="longe")
    tree(-1.75, 4.6, 3.3, 1.15, G + ["#a8b650"], 5200, .20); tree(-8.6, 13, 3.2, 1.6, ["#d98f3a", "#e7a94a", "#c9782f", "#b9a040"]); tree(-2.4, 15, 3.6, 1.7, G); tree(-9.6, 24, 3.4, 2.0, ["#5f7f45", "#7a964d", "#98a552"]); tree(-.8, 5.2, 4.2, 1.5, G, 3600, .24)
    for x, y, h, ln in ((-6.9, 17, 5.0, .5), (-4.2, 27, 6.4, -.5)):
        tube("Palmeira", [(x, y, 0), (x + ln * .2, y, h * .4), (x + ln * .6, y, h * .75), (x + ln, y, h)], .11, woodd, None, "longe"); P, D = [], []
        for a in np.linspace(0, 6.283, 15, endpoint=False):
            for t in np.linspace(.08, 1, 26):
                q = V((x + ln + math.cos(a) * t * 1.7, y + math.sin(a) * t * 1.7, h + .55 * t - 1.35 * t * t)); 
                for s in (-1, 1): P.append(q); D.append((-math.sin(a) * s + math.cos(a) * .6, math.cos(a) * s + math.sin(a) * .6, -.55))
        leaves("Fronde", np.array(P), np.array(D), .5, green, ["#4f6b3a", "#66803f", "#7d8f48"], "long", None, "longe", 0, .08)
    for x, y in ((-5.75, 6.5), (-6.6, 15), (-7.5, 24)):
        tube("Poste", [(x, y, 0), (x, y, 2), (x, y, 3.6), (x, y, 5.2)], .075, woodd, None, "longe"); box("Cruzeta", (x, y, 4.85), (1.1, .09, .1), woodd, None, .01, "longe")
    for dx_ in (-.5, 0, .5):
        for (x, y), (x2, y2) in (((-5.0, -3), (-5.75, 6.5)), ((-5.75, 6.5), (-6.6, 15)), ((-6.6, 15), (-7.5, 24))): tube("Fiacao", [(x + (x2 - x) * t + dx_, y + (y2 - y) * t, 4.92 - .35 * (1 - (2 * t - 1) ** 2)) for t in np.linspace(0, 1, 9)], .011, iron, None, "longe")
    for i, (z, y, c) in enumerate(((3.0, 48, ["#d8a9a6", "#e2b7ab"]), (1.7, 40, ["#c99a8c", "#d3a893"]))): xs = np.linspace(-46, 34, 120); mesh(f"Morro{i}", [(x, y, -1) for x in xs] + [(x, y, z * (1 + .55 * math.sin(x * .13 + i * 2) + .22 * math.sin(x * .37 + i) + .05 * math.sin(x * 1.7))) for x in xs], [(j, j + 1, 121 + j, 120 + j) for j in range(119)], pm(f"MorroM{i}", c, .3, 0, emit=.55), None, "longe")
    # ceu: degrade de fim de tarde com nuvens largas
    m = bpy.data.materials.new("Ceu"); m.use_nodes = True; n, l = m.node_tree.nodes, m.node_tree.links; n.clear(); co = n.new("ShaderNodeTexCoord"); sp = n.new("ShaderNodeSeparateXYZ"); l.new(co.outputs["Object"], sp.inputs[0]); mr = n.new("ShaderNodeMapRange"); mr.inputs[1].default_value = 0; mr.inputs[2].default_value = 17; l.new(sp.outputs[2], mr.inputs[0]); rp = n.new("ShaderNodeValToRGB"); e = rp.color_ramp.elements
    for i, (p, c) in enumerate(((0, "#ffd79a"), (.22, "#ffc79c"), (.45, "#f3b3a8"), (.70, "#c9a9c0"), (1, "#9aa5cc"))):
        if i > 1: e.new(p)
        e[i].position = p; e[i].color = rgb(c)
    l.new(mr.outputs[0], rp.inputs[0]); mp = n.new("ShaderNodeMapping"); mp.inputs["Scale"].default_value = (.035, 1, .16); l.new(co.outputs["Object"], mp.inputs[0]); ns = n.new("ShaderNodeTexNoise"); ns.inputs["Scale"].default_value = 1.6; ns.inputs["Detail"].default_value = 7; ns.inputs["Roughness"].default_value = .55; l.new(mp.outputs[0], ns.inputs[0]); cr = n.new("ShaderNodeValToRGB"); cr.color_ramp.elements[0].position = .50; cr.color_ramp.elements[1].position = .68; l.new(ns.outputs[0], cr.inputs[0])
    mx = n.new("ShaderNodeMix"); mx.data_type = "RGBA"; mx.inputs[7].default_value = rgb("#fff0d2"); l.new(cr.outputs[0], mx.inputs[0]); l.new(rp.outputs[0], mx.inputs[6]); em = n.new("ShaderNodeEmission"); em.inputs[1].default_value = 2.1; l.new(mx.outputs[2], em.inputs[0]); o = n.new("ShaderNodeOutputMaterial"); l.new(em.outputs[0], o.inputs[0])
    s = mesh("Ceu", [(-75, 60, -4), (60, 60, -4), (60, 60, 50), (-75, 60, 50)], [(0, 1, 2, 3)], m, None, "longe"); s.visible_shadow = False; s.visible_diffuse = False
    # bruma dourada do fim de tarde: separa a rua da casa e deixa o lado do titulo calmo
    hz = bpy.data.materials.new("Bruma"); hz.use_nodes = True; n, l = hz.node_tree.nodes, hz.node_tree.links; n.clear(); e = n.new("ShaderNodeEmission"); e.inputs[0].default_value = rgb("#ffd3a0"); e.inputs[1].default_value = 1.5; tp = n.new("ShaderNodeBsdfTransparent"); mx = n.new("ShaderNodeMixShader"); mx.inputs[0].default_value = .16; o = n.new("ShaderNodeOutputMaterial"); l.new(tp.outputs[0], mx.inputs[1]); l.new(e.outputs[0], mx.inputs[2]); l.new(mx.outputs[0], o.inputs[0])
    for y in (3.2, 7, 12, 19): h = mesh("Bruma", [(-40, y, -1), (30, y, -1), (30, y, 25), (-40, y, 25)], [(0, 1, 2, 3)], hz, None, "longe"); h.visible_shadow = h.visible_diffuse = h.visible_glossy = h.visible_transmission = False
    return dict(red=red, pink=pink, green=green, T=T)
