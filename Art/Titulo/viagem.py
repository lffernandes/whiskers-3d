# Ilustracoes das telas de viagem, com os modelos, o pelo e a luz da tela inicial. Uma cena por destino.
#   blender -b --factory-startup -P viagem.py -- <floresta|cidade|ilha> <saida.png> [largura=2560] [amostras=256] [pelo=1]
# Vermelho = vinculo, amarelo = Izzy (docs/identidade-visual.md). O lado do cartao de dica fica calmo: ver loading--* no USS.
import bpy, sys, os, math; HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE)
import numpy as np
from mathutils import Vector as V, Matrix, noise
a = sys.argv[sys.argv.index("--") + 1:]; opt = dict(x.split("=") for x in a if "=" in x); QUAL, SAIDA = a[0], os.path.abspath(a[1])
bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene
import cenario as K, vivos, elenco
from cenario import pm, leafy, mesh, box, many, tube, lathe, leaves, blob, rgb, ball_yarn, fio_mat, RN, R
from elenco import upd, palm
for c in ("perto", "longe"): sc.collection.children.link(bpy.data.collections.new(c))
G = ["#4f7a36", "#6a9440", "#86a94a", "#3f6a3a"]; TAU = 2 * math.pi
PELO = float(opt.get("pelo", 1)); vivos.PELO.update(Mel=(.013, .022, .018)); vivos.PELO["Fumaça"] = (.015, .026, .021)
T3 = lambda x, y, z=0, g=0: Matrix.Translation((x, y, z)) @ Matrix.Rotation(math.radians(g), 4, "Z")
def n2(x, y, s=1.0, o=0): return noise.noise(V((x * s + o, y * s - o, o * .7)))

# ---------- elenco ----------
def gato(nome, clip, quadro, loc, giro, escala=1.0, olha=None):
    rig, m, p = elenco.cat(nome, clip, quadro, V(loc), giro, escala)
    corpo = vivos.shapes(m, nome)
    if olha:   # yaw, pitch
        for n, k in (("neck", .4), ("head", .6)): p.rot(n, (0, 0, 1), olha[0] * k); p.rot(n, (1, 0, 0), olha[1] * k)
    img = bpy.data.images.load(os.path.join(elenco.TEX, "Cats", "Textures", f"{nome}_Albedo.png"), check_existing=True); vivos.fur(m, nome, img, corpo, int(90000 * PELO)); return rig, m, p
def cabeleira(m):
    img = bpy.data.images.load(os.path.join(elenco.TEX, "V4", "Izzy", "Textures", "Izzy_Albedo.png"), check_existing=True); vivos.cabelo(m, img, int(80000 * PELO)); vivos.pele(m, img)
def izzy_em_pe(loc, giro, olha=(0, 0)):
    """De pe, no meio de um passo, bracos soltos."""
    rig, m, _ = elenco.load(os.path.join(elenco.ART, "Izzy_V4.blend"), ["Izzy_LOD0"]); elenco.material(m, os.path.join(elenco.TEX, "V4", "Izzy", "Textures"), "Izzy", "gente"); elenco.place(rig, V(loc), giro); p = elenco.Poser(rig)
    for s, k, f in (("L", 1, -.16), ("R", -1, .20)):
        p.aim(f"DEF-thigh.{s}", (.05 * k, f, -1)); p.aim(f"DEF-shin.{s}", (.03 * k, f + (.10 if s == "R" else .06), -1))
        p.aim(f"DEF-upper_arm.{s}", (.30 * k, .10 if s == "R" else -.05, -1)); p.aim(f"DEF-forearm.{s}", (.14 * k, -.22 if s == "R" else -.30, -1)); p.aim(f"DEF-hand.{s}", (.02 * k, -.16, -1)); palm(p, s, (-k, 0, 0))
        for d, g in (("index", 16), ("middle", 20), ("ring", 24), ("pinky", 28)):
            for j in (1, 2, 3): elenco.curl(p, f"DEF-f_{d}.0{j}.{s}", s, g)
    p.rot("DEF-neck", (0, 0, 1), olha[0] * .4); p.rot("DEF-head", (0, 0, 1), olha[0] * .6); p.rot("DEF-head", (1, 0, 0), olha[1])
    baixo = min((rig.matrix_world @ p.b(f"DEF-foot.{s}").tail).z for s in "LR"); rig.location.z += loc[2] + .035 - baixo; upd(); elenco.face(m, BocaSorriso=1.0, SobrCima=.35); return rig, m, p

def cida(loc, giro):
    """Dona Cida esperando, uma mao no peito e a outra acenando."""
    rig, m, _ = elenco.load(os.path.join(elenco.ART, "Cida_V3.blend"), ["Izzy_Malha"]); elenco.material(m, os.path.join(elenco.TEX, "V3", "Cida", "Textures"), "Cida", "gente"); elenco.place(rig, V(loc), giro); p = elenco.Poser(rig)
    p.aim("DEF-upper_arm.L", (.75, -.25, -.10)); p.aim("DEF-forearm.L", (.25, -.35, 1)); p.aim("DEF-hand.L", (.12, -.2, 1)); p.aim("DEF-upper_arm.R", (-.35, .02, -1)); p.aim("DEF-forearm.R", (.55, -.75, .30)); p.aim("DEF-hand.R", (1, -.25, .1)); upd(); return rig, m, p

# ---------- luz, ceu e camera ----------
def luz(n, t, e, c, loc, to, **k):
    d = bpy.data.lights.new(n, t); d.energy = e; d.color = rgb(c)[:3]; [setattr(d, q, v) for q, v in k.items()]; o = bpy.data.objects.new(n, d); sc.collection.objects.link(o); o.location = loc; o.rotation_mode = "QUATERNION"; o.rotation_quaternion = (V(to) - V(loc)).to_track_quat("-Z", "Y"); return o
def ceu(cores, forca, luzdele, nuvem="#fff0d2", quanto=.5):
    """O fundo que se ve e em degrade com nuvens; o que ilumina a cena e uma cor so, mais calma."""
    w = bpy.data.worlds.new("Ceu"); sc.world = w; w.use_nodes = True; n, l = w.node_tree.nodes, w.node_tree.links; n.clear(); co = n.new("ShaderNodeTexCoord"); sp = n.new("ShaderNodeSeparateXYZ"); l.new(co.outputs["Generated"], sp.inputs[0]); rp = n.new("ShaderNodeValToRGB"); e = rp.color_ramp.elements
    for i, (p, c) in enumerate(cores):
        if i > 1: e.new(p)
        e[i].position = p; e[i].color = rgb(c)
    l.new(sp.outputs[2], rp.inputs[0]); mp = n.new("ShaderNodeMapping"); mp.inputs["Scale"].default_value = (2.2, 2.2, 9); l.new(co.outputs["Generated"], mp.inputs[0]); ns = n.new("ShaderNodeTexNoise"); ns.inputs["Scale"].default_value = 1.5; ns.inputs["Detail"].default_value = 7; l.new(mp.outputs[0], ns.inputs[0])
    cr = n.new("ShaderNodeMapRange"); cr.inputs[1].default_value = .50; cr.inputs[2].default_value = .74; cr.inputs[4].default_value = quanto; cr.interpolation_type = "SMOOTHSTEP"; l.new(ns.outputs[0], cr.inputs[0]); mx = n.new("ShaderNodeMix"); mx.data_type = "RGBA"; mx.inputs[7].default_value = rgb(nuvem); l.new(cr.outputs[0], mx.inputs[0]); l.new(rp.outputs[0], mx.inputs[6])
    b1, b2 = n.new("ShaderNodeBackground"), n.new("ShaderNodeBackground"); l.new(mx.outputs[2], b1.inputs[0]); b1.inputs[1].default_value = forca; b2.inputs[0].default_value = rgb(luzdele[0]); b2.inputs[1].default_value = luzdele[1]; lp = n.new("ShaderNodeLightPath"); mm = n.new("ShaderNodeMixShader"); mxm = n.new("ShaderNodeMath"); mxm.operation = "MAXIMUM"; l.new(lp.outputs["Is Camera Ray"], mxm.inputs[0]); l.new(lp.outputs["Is Glossy Ray"], mxm.inputs[1]); l.new(mxm.outputs[0], mm.inputs[0]); l.new(b2.outputs[0], mm.inputs[1]); l.new(b1.outputs[0], mm.inputs[2]); o = n.new("ShaderNodeOutputWorld"); l.new(mm.outputs[0], o.inputs[0])
def camera(loc, alvo, lente, foco, f=2.8):
    cd = bpy.data.cameras.new("Camera"); cam = bpy.data.objects.new("Camera", cd); sc.collection.objects.link(cam); sc.camera = cam; cam.location = loc; cam.rotation_mode = "QUATERNION"; cam.rotation_quaternion = (V(alvo) - V(loc)).to_track_quat("-Z", "Y"); cd.lens = lente; cd.clip_end = 500; cd.dof.use_dof = True; cd.dof.focus_distance = (V(foco) - V(loc)).length; cd.dof.aperture_fstop = f
def nevoa(c, dens, lo, hi, aniso=.45):
    m = bpy.data.materials.new("Nevoa"); m.use_nodes = True; n, l = m.node_tree.nodes, m.node_tree.links; n.clear(); v = n.new("ShaderNodeVolumePrincipled"); v.inputs["Color"].default_value = rgb(c); v.inputs["Density"].default_value = dens; v.inputs["Anisotropy"].default_value = aniso; o = n.new("ShaderNodeOutputMaterial"); l.new(v.outputs[0], o.inputs["Volume"]); lo, hi = np.array(lo), np.array(hi); box("Nevoa", (lo + hi) / 2, hi - lo, m, None, 0)
def terreno(nome, f, x0, x1, y0, y1, n, m, col="perto"):
    X, Y = np.linspace(x0, x1, n), np.linspace(y0, y1, n); v = [(x, y, f(x, y)) for y in Y for x in X]; return mesh(nome, v, [(j * n + i, j * n + i + 1, j * n + n + 1 + i, j * n + n + i) for j in range(n - 1) for i in range(n - 1)], m, None, col, True)
def agua(cor, rug=.08, onda=.25, escala=1.3, z=0, x=(-120, 120), y=(-40, 200)):
    m = pm("Agua", cor, .15, 0, rug); n, l = m.node_tree.nodes, m.node_tree.links; bs = n["Principled BSDF"]; bs.inputs["Specular IOR Level"].default_value = .55; co = n.new("ShaderNodeTexCoord"); mp = n.new("ShaderNodeMapping"); mp.inputs["Scale"].default_value = (escala, escala * 2.1, 1); l.new(co.outputs["Object"], mp.inputs[0]); ns = n.new("ShaderNodeTexNoise"); ns.inputs["Detail"].default_value = 3; ns.inputs["Scale"].default_value = 1; ns.inputs["Distortion"].default_value = .7; l.new(mp.outputs[0], ns.inputs[0]); bp = n.new("ShaderNodeBump"); bp.inputs["Strength"].default_value = onda; bp.inputs["Distance"].default_value = .22; l.new(ns.outputs[0], bp.inputs["Height"]); l.new(bp.outputs[0], bs.inputs["Normal"]); return mesh("Agua", [(x[0], y[0], z), (x[1], y[0], z), (x[1], y[1], z), (x[0], y[1], z)], [(0, 1, 2, 3)], m, None, "longe")
def pedra(c, r, m, seed, achata=.7):
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=5, radius=1); o = bpy.context.object
    for v in o.data.vertices: q = v.co.copy(); k = 1 + .28 * noise.noise(q * 1.1 + V((seed, 0, 0))) + .07 * noise.noise(q * 3.7 + V((0, seed, 0))); v.co = V((q.x * k * r, q.y * k * r, max(-.4, q.z * k * achata) * r))
    o.data.polygons.foreach_set("use_smooth", [True] * len(o.data.polygons)); o.data.materials.append(m); o.location = c; return o
def grama(pts, cols, green, h, nome="Grama"): pts = np.array(pts); leaves(nome, pts, np.tile((0, 0, 1.6), (len(pts), 1)), h, green, cols, "long", None, spread=.42)
def samambaia(base, L, n, green, cols, seed=0):
    P, D, S = [], [], []; b = V(base)
    for i in range(n):
        an = i / n * TAU + R.uniform(-.25, .25); comp = L * R.uniform(.75, 1.1); up = R.uniform(.55, .95); d = V((math.cos(an), math.sin(an), 0)); pts = []
        for t in np.linspace(0, 1, 26): pts.append(b + d * (comp * t * .95) + V((0, 0, comp * (up * t * 1.5 - 1.15 * up * t * t))))
        tube("Haste", [pts[k] for k in range(0, 26, 5)], .0035 * L / .4, green, None)
        for k in range(2, 26):
            fw = (pts[k] - pts[k - 1]).normalized(); lado = fw.cross(V((0, 0, 1))).normalized()
            for s in (-1, 1): P.append(pts[k]); D.append(lado * s + fw * .55 + V((0, 0, -.12))); S.append(.30 * comp * math.sin(min(1, .18 + (1 - k / 26) * 1.0) * math.pi * .55))
    leaves("Samambaia", np.array(P), np.array([tuple(d) for d in D]), np.array(S), green, cols, "leaf", None, up=0, spread=.07)
def casca(nome, pts, raios, m, seed=0, seg=48, rel=.10, col="perto"):
    """Tronco com sulcos e raiz aberta: tubo por aneis."""
    pts = [V(p) for p in pts]; n = 70; v = []; L = len(pts) - 1
    for i in range(n):
        t = i / (n - 1) * L; k = min(int(t), L - 1); u = t - k; u2 = u * u * (3 - 2 * u); c = pts[k].lerp(pts[k + 1], u); r = raios[k] + (raios[k + 1] - raios[k]) * u2; ax = (pts[k + 1] - pts[k]).normalized(); x = ax.orthogonal().normalized(); y = ax.cross(x)
        for j in range(seg):
            g = j / seg * TAU; sul = abs(noise.noise(V((math.cos(g) * 2.6 + seed, math.sin(g) * 2.6, t * .8)))) * rel + .5 * rel * noise.noise(V((math.cos(g) * 7, math.sin(g) * 7 + seed, t * 2.4))); v.append(c + (x * math.cos(g) + y * math.sin(g)) * r * (1 + sul))
    return mesh(nome, v, [(i * seg + j, i * seg + (j + 1) % seg, (i + 1) * seg + (j + 1) % seg, (i + 1) * seg + j) for i in range(n - 1) for j in range(seg)], m, None, col, True)
def barco(M, noite=True):
    """O barco da viagem (GreyboxBuilder.Barco), com o mesmo casco."""
    def meia(s, y): w = .82 + .18 * s / .45 if s < .45 else max(0, math.cos((s - .45) / .55 * math.pi / 2)) ** .75; q = min(1, max(0, (y + .45) / .6)); return w * (.55 + .45 * q * q * (3 - 2 * q))
    prof = [(0, 0), (.3, 0), (.42, 0), (.42, 1), (.78, 1), (.78, 2), (.92, 2), (.92, 1), (1, 1)]; cor = [(.05, .11, .20), (.86, .80, .68), (.62, .10, .07)]; v, c, f = [], [], []; S = 40; n = len(prof)
    for lado in (-1, 1):
        for i in range(S + 1):
            s = i / S; q = -.45 + .40 * (max(0, s - .6) / .4) ** 1.5; b = .55 + .40 * s * s
            for h, k in prof: y = q + (b - q) * h; v.append((0 if h == 0 else meia(s, y) * lado, -(-2.6 + 5.5 * s), y)); c.append(cor[k])
    for l in (0, 1): o = l * (S + 1) * n; f += [(o + i * n + k, o + i * n + k + 1, o + (i + 1) * n + k + 1, o + (i + 1) * n + k) for i in range(S) for k in range(n - 1)]
    o2 = (S + 1) * n; f += [(k, k + 1, o2 + k + 1, o2 + k) for k in range(n - 1)]; casco = mesh("Casco", v, f, pm("PinturaCasco", ["#e6e6e6", "#ffffff"], 3, .15, .6, attr=True), M, smooth=True, colors=np.array(c)); casco.modifiers.new("e", "SOLIDIFY").thickness = .035
    pau, creme, azul, vid = pm("Conves", ["#8a5f3c", "#a9774c"], 5, .4, stretch=(8, 1, 1)), pm("CremeBarco", ["#e9dfcb", "#f6eedd"], 4, .15), pm("AzulBarco", ["#4f7ea6", "#6594ba"], 4, .15), pm("VidroBarco", ["#ffc26a", "#ffd994"], 2, 0, emit=2.2) if noite else pm("VidroBarco", ["#41707f", "#6fa3b3"], 1.2, 0, .12)
    for k in range(9): y = -2.2 + k * .5; s = (y + 2.6) / 5.5; box("Tabua", (0, -y, .32), (max(.2, meia(s, .32) * 2 - .1), .47, .05), pau, M)
    box("Cabine", (0, 1.1, .97), (1.40, 1.60, 1.25), creme, M, .05); box("Teto", (0, 1.05, 1.64), (1.66, 1.95, .10), azul, M, .04)
    for x in (-.36, .36): box("Vidro", (x, .29, 1.12), (.50, .03, .42), vid, M, .02)
    for y in (.75, 1.42):
        for x in (-.705, .705): box("Vidro", (x, y, 1.12), (.03, .44, .42), vid, M, .02)
    tube("Mastro", [(0, 2.2, .3), (0, 2.2, 2.9)], .035, pau, M); box("Bandeira", (0, 2.43, 2.72), (.02, .42, .26), pm("BandeiraV", ["#b8372c", "#cc4a3c"], 5, .1), M, .008)
def lampiao(x, y, z, k, ferro, vidro, haste=2.6, forca=60, col="perto"):
    M = T3(x, y, z) @ Matrix.Scale(k, 4); lathe("Lamp_haste", [(.16, 0), (.15, .10), (.08, .16), (.05, .32), (.045, haste), (.09, haste + .03), (.03, haste + .06)], ferro, M, 20, col); lathe("Lamp_vidro", [(.10, haste + .06), (.17, haste + .42), (.05, haste + .46)], vidro, M, 6, col); lathe("Lamp_tampa", [(.21, haste + .42), (.12, haste + .54), (.03, haste + .62), (0, haste + .70)], ferro, M, 6, col)
    if forca: luz("Lampiao", "POINT", forca, "#ffb866", M @ V((0, 0, haste + .28)), (0, 0, 0), shadow_soft_size=.12)
def gelo(cor, forca, y, x=(-60, 60), z=(-2, 40), alpha=.2):   # bruma: um veu de cor que so a camera ve
    m = bpy.data.materials.new("Bruma"); m.use_nodes = True; n, l = m.node_tree.nodes, m.node_tree.links; n.clear(); e = n.new("ShaderNodeEmission"); e.inputs[0].default_value = rgb(cor); e.inputs[1].default_value = forca; t = n.new("ShaderNodeBsdfTransparent"); co = n.new("ShaderNodeTexCoord"); s = n.new("ShaderNodeSeparateXYZ"); l.new(co.outputs["Object"], s.inputs[0]); mr = n.new("ShaderNodeMapRange"); mr.inputs[1].default_value = 0; mr.inputs[2].default_value = z[1] * .6; mr.inputs[3].default_value = alpha; mr.inputs[4].default_value = 0; mr.interpolation_type = "SMOOTHSTEP"; l.new(s.outputs[2], mr.inputs[0]); mx = n.new("ShaderNodeMixShader"); l.new(mr.outputs[0], mx.inputs[0]); l.new(t.outputs[0], mx.inputs[1]); l.new(e.outputs[0], mx.inputs[2]); o = n.new("ShaderNodeOutputMaterial"); l.new(mx.outputs[0], o.inputs[0])
    h = mesh("Bruma", [(x[0], y, z[0]), (x[1], y, z[0]), (x[1], y, z[1]), (x[0], y, z[1])], [(0, 1, 2, 3)], m, None, "longe"); h.visible_shadow = h.visible_diffuse = h.visible_glossy = h.visible_transmission = False

# ================= FLORESTA: a Izzy num tronco caido, a Fumaca criando coragem =================
def floresta():
    trilha = lambda y: .55 * math.sin(y * .55 + .3) - .25 + .05 * y; alt = lambda x, y: .10 * n2(x, y, .5, 3) + .035 * n2(x, y, 1.7, 9) + .11 * min(1, max(0, abs(x - trilha(y)) - .45)) + max(0, y - 3) * .05
    chao = pm("Terra", ["#3f4a25", "#5a5f2f", "#6f6a38"], 1.6, .7, dist=.03); terreno("Chao", alt, -13, 13, -4, 26, 260, chao); green = leafy(pm("Folha", ["#d0d0d0", "#ffffff"], 6, 0, .75, attr=True)); casc = pm("Casca", ["#3d2a20", "#5b402e", "#76573e"], 4, .9, stretch=(3, 3, .7), dist=.03); musgo = pm("Musgo", ["#4d6b2a", "#6c8a37", "#86a046"], 9, 1.0, dist=.03); rocha = pm("Rocha", ["#6f6a62", "#8b857a", "#7d8a58"], 1.4, .6, dist=.03)
    v, n = [], 90   # trilha de terra batida
    for i in range(n): y = -4 + i * .28; c = trilha(y); w = .42 + .10 * n2(0, y, .9, 5); v += [(c + (j / 8 - .5) * 2 * w, y, alt(c + (j / 8 - .5) * 2 * w, y) + .012 * (1 - (j / 4 - 1) ** 4)) for j in range(9)]
    mesh("Trilha", v, [(i * 9 + j, i * 9 + j + 1, i * 9 + 10 + j, i * 9 + 9 + j) for i in range(n - 1) for j in range(8)], pm("Trilha", ["#8a6842", "#a98455", "#bd9966"], 2.4, .6, dist=.02), None, "perto", True)
    # troncos: perto grandes e escuros, longe finos e claros
    for i, (x, y, r) in enumerate(((-2.9, 1.5, .42), (3.3, 2.9, .50), (-1.9, 5.6, .30), (1.7, 6.8, .27), (-4.6, 4.5, .36), (5.2, 6.0, .33), (-3.3, 9, .28), (.2, 11, .24), (3.4, 10.5, .27), (-6.2, 9, .33), (6.8, 11, .30), (-1.4, 14, .22), (2.2, 16, .24), (-4.5, 15, .26), (5, 17, .26), (-7.6, 15, .3), (.7, 20, .22), (-2.8, 21, .24))):
        z = alt(x, y); ln = R.uniform(-.25, .25); casca("Tronco", [(x, y, z - .15), (x + ln * .1, y, z + .35), (x + ln * .5, y, z + 1.6), (x + ln, y, z + 4), (x + ln * 1.8, y, z + 9)], [r * 1.9, r * 1.15, r, r * .85, r * .6], casc, i * 3.1, rel=.22)
        for k in range(5): g = k / 5 * TAU + R.uniform(-.4, .4); q = V((math.cos(g), math.sin(g), 0)); b = V((x, y, z)); tube("Raiz", [b + q * r * .8 + V((0, 0, .28)), b + q * r * 1.6 + V((0, 0, .10)), b + q * r * 2.5 + V((0, 0, .02)), b + q * r * 3.4 - V((0, 0, .08))], r * .26, casc, None, taper=[1.3, 1, .7, .3])
        if y < 7: P, D = blob((x, y, z + .25), (r * 1.7, r * 1.7, .30), 900); leaves("MusgoF", P, D, .045, green, ["#5d7d30", "#7b9a3c", "#93ab4c"], up=.5)
    # copas, com vaos por onde o sol entra
    L, D = [], []
    for k in range(120):
        x, y, z = R.uniform(-10, 10), R.uniform(2, 24), R.uniform(3.1, 6.4)
        if abs(x - trilha(y)) < 1.0 + y * .03 and z < 5.2: continue
        P, d = blob((x, y, z), (R.uniform(.7, 1.3),) * 2 + (.5,), 330); L.append(P); D.append(d)
    leaves("Copas", np.concatenate(L), np.concatenate(D), .17, green, G + ["#a8b650", "#c0c25a"])
    P, d = blob((-2.6, .1, 2.75), (1.5, .7, .42), 1100); leaves("Galho", P, d, .15, green, G, spread=.5); P, d = blob((3.2, .6, 2.9), (1.2, .7, .4), 900); leaves("Galho", P, d, .15, green, G, spread=.5)
    # chao vivo
    pts = []
    while len(pts) < 42000:
        x, y = R.uniform(-9, 9), -3.2 + 20 * R.random() ** 1.6; w = abs(x - trilha(y))
        if w > .48 and n2(x, y, .8, 21) + .25 > R.random() * .7: pts.append((x, y, alt(x, y)))
    grama(pts, ["#5b7a30", "#7a9740", "#98ab50", "#4a6a30"], green, .115)
    q = np.array([(x, y, alt(x, y) + .012) for x, y in ((R.uniform(-6, 6), -3 + 14 * R.random() ** 1.5) for _ in range(1500))]); leaves("FolhasSecas", q, np.tile((1, 0, 0), (1500, 1)), .06, green, ["#b9853f", "#a5622f", "#c9a04c", "#8d7a3c"], None or "leaf", None, up=0, spread=.9)
    for x, y, l, k in ((-2.1, -.35, .62, 11), (-1.55, 1.9, .5, 10), (2.75, .75, .62, 12), (2.3, -.9, .42, 9), (-3.3, .3, .7, 11), (1.5, 4.3, .5, 9), (-1.5, 4.2, .45, 9), (3.9, 1.7, .6, 10), (-4.2, 2.8, .6, 10), (2.9, 5, .5, 9)): samambaia((x, y, alt(x, y)), l, k, green, ["#4d7a34", "#6c9640", "#86a84a"])
    for x, y, r, s in ((2.35, 1.35, .30, 1), (-1.95, .75, .26, 5), (3.0, -.2, .22, 8), (-2.75, -.85, .30, 12), (1.35, 3.0, .18, 15)): pedra((x, y, alt(x, y) + r * .12), r, rocha, s); P, d = blob((x, y, alt(x, y) + r * .35), (r * .85, r * .85, r * .42), 260); leaves("MusgoP", P, d, .035, green, ["#5d7d30", "#7b9a3c"], up=.6)
    chap, pe, ponto = pm("Chapeu", ["#a8402f", "#c25340", "#cf6a50"], 6, .1), pm("Pe", ["#e8dcc2", "#f6eeda"], 9, .2), pm("Ponto", ["#f6eeda", "#fff8ea"], 5, 0)
    for x, y, k in ((1.62, .52, 1.25), (1.78, .40, .8), (1.50, .38, .6), (-1.62, .30, 1.0), (-1.48, .20, .7), (2.0, -1.15, .7)):
        M = T3(x, y, alt(x, y) - .01, R.uniform(0, 90)) @ Matrix.Rotation(R.uniform(-.18, .18), 4, "X") @ Matrix.Scale(k, 4); lathe("Pe", [(.022, 0), (.016, .05), (.014, .10), (0, .11)], pe, M, 16); lathe("Chapeu", [(0, .165), (.03, .16), (.062, .135), (.078, .10), (.07, .088), (.02, .096)], chap, M, 28)
        for g in range(7): t = g / 7 * TAU; rr = .034 if g % 2 else .058; bpy.ops.mesh.primitive_uv_sphere_add(segments=10, ring_count=6, radius=.0075); o = bpy.context.object; o.data.materials.append(ponto); o.matrix_world = M @ Matrix.Translation((math.cos(t) * rr, math.sin(t) * rr, .158 if g % 2 else .137))
    # tronco caido: e o banco dela
    lx, ly = -.72, .62; lz = alt(lx, ly); A = V((lx - 1.25, ly + .30, lz + .16)); B = V((lx + 1.05, ly - .10, lz + .16)); casca("Caido", [A, A.lerp(B, .33), A.lerp(B, .66), B], [.175, .165, .168, .16], casc, 40, rel=.14); an = pm("Aneis", ["#b98d5c", "#cfa671", "#a87b4d"], 14, .4); d = (B - A).normalized()
    for pt, s in ((B, 1), (A, -1)): lathe("Corte", [(0, .004), (.10, .003), (.162, 0)], an, Matrix.Translation(pt + d * s * .001) @ (d * s).to_track_quat("Z", "Y").to_matrix().to_4x4())
    P = np.array([tuple(A.lerp(B, t) + V((R.uniform(-.05, .05), R.uniform(.02, .12), .13 + R.uniform(0, .03)))) for t in (R.choice((R.uniform(0, .30), R.uniform(.78, 1))) for _ in range(420))]); leaves("MusgoT", P, np.tile((0, 0, 1), (420, 1)), .04, green, ["#5d7d30", "#7b9a3c", "#93ab4c"], up=.4)
    cx, cy = .84, -.30; cz = alt(cx, cy); pos = A.lerp(B, .56); topo = pos.z + .155 - alt(pos.x, pos.y - .3)
    izzy = elenco.izzy_sentada(V((pos.x, pos.y - .06, alt(pos.x, pos.y - .3) + .015)), 26, topo, hand_goal=None, look=(30, 14)); p = izzy[2]
    inv = izzy[0].matrix_world.inverted(); alvo = V((cx - .47, cy + .04, cz + .30)); g = inv @ alvo; p.limb("DEF-upper_arm.L", "DEF-forearm.L", g, (.6, .5, -.7)); dd = (g - p.head("DEF-forearm.L")).normalized(); p.aim("DEF-hand.L", dd + V((0, 0, .12))); palm(p, "L", (0, -.2, 1))      # mao aberta, palma pra cima: chama sem pegar
    for f in ("index", "middle", "ring", "pinky"):
        for j in (1, 2, 3): elenco.curl(p, f"DEF-f_{f}.0{j}.L", "L", -9)
    kn = p.b("DEF-shin.R").head.copy(); p.limb("DEF-upper_arm.R", "DEF-forearm.R", kn + V((.03, .06, .115)), (-1, .5, -.4)); p.aim("DEF-hand.R", (.35, -1, -.25)); palm(p, "R", (0, 0, -1)); elenco.face(izzy[1], OlhosFelizes=.0, Semicerrar=.1, BocaSorriso=1.0, BochechaCima=.7, SobrCima=.6); cabeleira(izzy[1])
    gato("Fumaça", "Sit", 20, (cx, cy, cz + .004), -40, 1.08, (-16, -8)); red = fio_mat()
    ball_yarn("Novelo", .062, red, T3(.30, -.62, alt(.30, -.62) + .062)); f = [(.26, -.66), (.05, -.80), (-.25, -.72), (-.50, -.92), (-1.0, -.86), (-1.5, -1.25), (-2.2, -1.2), (-3.2, -1.7)]; tube("Fio", [(x, y, alt(x, y) + .012) for x, y in f], .0058, red, None)
    ceu(((0, "#f6edc0"), (.35, "#e6e6b0"), (1, "#b9d3a4")), 1.7, ("#c9d8b0", .80), quanto=.2); luz("Sol", "SUN", 13, "#ffd894", (0, 0, 0), (.62, -.78, -.80), angle=math.radians(1.0)); luz("Rebate", "AREA", 120, "#ffe9c4", (-.4, -4.4, 2.2), (0, 0, .6), size=3); luz("Contorno", "AREA", 45, "#fff0c0", (.3, 3.1, 2.4), (.1, 0, .6), size=1.2); nevoa("#f3e6b4", .034, (-13, .9, -.5), (13, 26, 8), .62)
    for y in (7, 11, 15, 19): gelo("#eef0bb", .95, y, alpha=.15, z=(-1, 12))
    camera((.20, -4.15, .98), (.02, 1.0, .82), 38, (.1, .1, .7), 2.4)

# ================= CIDADE: chegar ao cais no fim da tarde, com as janelas acendendo =================
def cidade():
    pedraM = pm("PedraCais", ["#8f8794", "#a99fa6", "#bdb1b0"], 3, .5, .42, attr=True, dist=.01); ferro = pm("Ferro", ["#26232b", "#37333d"], 8, .2, .55); vidro = pm("VidroLamp", ["#ffc36a", "#ffe0a0"], 2, 0, emit=9); green = leafy(pm("Folha", ["#dcdcdc", "#ffffff"], 6, 0, .7, attr=True)); C, S = [], []; y = -5.2
    while y < 9:
        h = R.uniform(.36, .52); x = -9 - R.uniform(0, .4)
        while x < 9: w = R.uniform(.45, .95); C.append((x + w / 2, y + h / 2, -.05 + R.uniform(-.005, .005))); S.append((w - .02, h - .02, .10)); x += w
        y += h
    many("Cais", C, S, pedraM, None, None, .004, .014); box("Base", (0, 6, -.14), (40, 30, .1), pm("Rejunte", ["#4b4550", "#5d5560"], 4, .4), None, 0)
    # ruas e predios: angulosos, de canto gasto, com janelas de verdade (buraco, caixilho, cortina)
    creme = pm("CaixilhoC", ["#d8cbbb", "#ece0cf"], 6, .2); jan = [pm(f"Jan{i}", c, 1.6, 0, emit=e) for i, (c, e) in enumerate(((["#ffb050", "#ffd48a"], 3.2), (["#ffc878", "#ffe6b4"], 2.2), (["#3d4a66", "#53648a"], .10), (["#ff9f58", "#ffc98a"], 2.6)))]; woodd = pm("PortaC", ["#4b3028", "#6a4436"], 6, .4, stretch=(6, 6, .6)); telha = pm("TelhaC", ["#7d4238", "#97533f"], 5, .5); cores = [["#b2645a", "#c67a69"], ["#7f8fa8", "#96a5ba"], ["#c79a5e", "#d8b077"], ["#8a6c94", "#a183aa"], ["#6f9188", "#88a89d"], ["#c4826f", "#d59a84"]]; tolda = [pm(f"Toldo{i}", c, 5, .15) for i, c in enumerate((["#a8433a", "#bd564a"], ["#3f6a78", "#55808d"], ["#c98f3e", "#d9a555"]))]
    def predio(x, y, w, h, fundo, vira, k, loja, col):
        """Fachada em y = 0 local olhando -Y; vira gira em torno do canto."""
        M = T3(x, y, 0, vira); par = pm(f"Par{k}", cores[k % 6], 1.1, .35, dist=.015); nx = max(2, int(w / 1.05)); g = w / nx; ny = int((h - (2.3 if loja else .5)) / 1.45)
        box("Predio", (w / 2, fundo / 2 + .10, h / 2), (w - .04, fundo, h), par, M, .035, col); box("Cornija", (w / 2, .06, h - .02), (w + .16, .40, .16), creme, M, .02, col); box("Faixa", (w / 2, .06, 2.22 if loja else .2), (w + .02, .16, .10), creme, M, .015, col)
        for j in range(ny):
            for i in range(nx):
                cx, cz = g * (i + .5), (3.05 if loja else 1.2) + j * 1.45
                if cz + .6 > h: continue
                q = R.random(); jm = jan[0] if q < .30 else jan[1] if q < .46 else jan[3] if q < .54 else jan[2]; box("Vao", (cx, .06, cz), (.56, .10, .86), jm, M, 0, col)
                for sx in (-.31, .31): box("Caix", (cx + sx, .03, cz), (.07, .16, .98), creme, M, .008, col)
                box("Caix", (cx, .03, cz + .47), (.76, .18, .08), creme, M, .008, col); box("Peit", (cx, -.02, cz - .47), (.80, .28, .07), creme, M, .01, col); box("Mont", (cx, .02, cz), (.035, .05, .86), creme, M, .004, col); box("Trav", (cx, .02, cz + .10), (.56, .05, .035), creme, M, .004, col)
                if R.random() < .34: P, d = blob((cx, -.12, cz - .33), (.30, .10, .11), 110); leaves("Floreira", P, d, .075, green, G, M=M, col=col); P, d = blob((cx, -.14, cz - .28), (.28, .10, .10), 34); leaves("FloreiraF", P, d, .05, green, R.choice((["#d6407a", "#e8628f"], ["#ff8a4c", "#ffb04d"], ["#f4e6ff", "#d8b8ec"])), "bract", M, col)
        if loja:
            for i in range(nx):
                cx = g * (i + .5)
                if i == nx // 2: box("Porta", (cx, .05, .98), (.78, .12, 1.92), woodd, M, .015, col); box("Bandeirola", (cx, .03, 1.72), (.5, .06, .26), jan[0], M, 0, col)
                else: box("Vitrine", (cx, .05, 1.10), (g * .80, .10, 1.25), jan[1], M, 0, col); [box("CaixV", (cx + s * g * .41, .02, 1.10), (.06, .16, 1.36), creme, M, .008, col) for s in (-1, 1)]; box("CaixV", (cx, .02, .44), (g * .9, .22, .09), creme, M, .01, col)
            t = tolda[k % 3]; n = int(w / .24); o = many("Toldo", [((i + .5) * w / n, -.36, 2.06) for i in range(n)], [(w / n, .86, .03)] * n, pm(f"ToldoL{k}{x:.0f}", ["#dcdcdc", "#ffffff"], 5, .1, attr=True), M @ Matrix.Translation((0, 0, -.13)) @ Matrix.Rotation(.38, 4, "X") @ Matrix.Translation((0, 0, .13)), None, 0, .004, col, np.array([rgb(("#b04a3f", "#4d7d8b", "#cf9845")[k % 3])[:3] if i % 2 else rgb("#efe2cd")[:3] for i in range(n)]))
        if k % 2: box("Chamine", (w * .75, fundo * .4, h + .35), (.5, .5, .8), par, M, .03, col)
    # esquerda e direita correm pra um largo iluminado no fundo
    xs = 0.0
    for i, (w, h) in enumerate(((3.4, 7.2), (3.0, 5.9), (3.6, 7.8), (3.0, 6.4), (3.4, 8.4))): predio(-4.55 + .06 * (1.2 + xs), 1.2 + xs, w, h, 4, 90 - 3.4, i, i < 3, "longe") if False else predio(-4.5 + .055 * xs, 1.4 + xs, w, h, 4, 90, i, i < 3, "longe"); xs += w
    for i, (w, h, y0) in enumerate(((3.2, 6.2, 4.4), (3.4, 7.6, 7.8), (3.0, 5.8, 11.0), (3.4, 7.0, 14.2), (3.4, 8.2, 17.6))): predio(4.6 - .055 * y0, y0, w, h, 4, -90, i + 3, i < 3, "longe")
    predio(-3.9, 21, 3.6, 7.2, 3, 0, 2, True, "longe"); predio(-.3, 21.4, 3.0, 9.0, 3, 0, 5, True, "longe"); predio(2.7, 21, 3.4, 6.6, 3, 0, 1, True, "longe")
    for x, w, h, k in ((-9, 4, 15, 1), (-4, 3.4, 18, 3), (.6, 4, 14, 4), (5, 3.4, 20, 0), (9.5, 4, 16, 5)): predio(x, 34, w, h, 4, 0, k, False, "longe")
    for x, y, k in ((-2.75, 1.7, 1.05), (2.9, 3.4, 1.05), (-2.45, 7.2, 1.0), (2.55, 9.6, 1.0), (-2.1, 13.5, 1.0), (2.2, 16, 1.0)): lampiao(x, y, 0, k, ferro, vidro, forca=70 if y < 10 else 45)
    bulb = pm("Lampada", ["#ffc665", "#ffe0a0"], 3, 0, emit=14)
    for y, z in ((3.6, 4.1), (7.0, 4.3), (10.8, 4.4), (15, 4.5)):
        P = [V((-4.3 + 8.4 * t, y + .5 * t, z - .75 * (1 - (2 * t - 1) ** 2))) for t in np.linspace(0, 1, 23)]; tube("Varal", P, .007, ferro, None)
        for i in range(1, 22, 2): bpy.ops.mesh.primitive_uv_sphere_add(segments=14, ring_count=8, radius=.040); o = bpy.context.object; o.data.materials.append(bulb); o.location = P[i] - V((0, 0, .06)); o.scale.z = 1.25
    # beira do cais: cabeco de amarrar, corda, caixotes, vaso
    for x in (-2.55, 2.35): lathe("Cabeco", [(.17, 0), (.16, .05), (.10, .10), (.09, .26), (.16, .31), (.17, .36), (.12, .40), (0, .41)], ferro, T3(x, -1.05), 28)
    corda = pm("Corda", ["#b39a6e", "#cdb585"], 30, .8, stretch=(1, 1, 4)); [tube("Volta", [(2.35 + math.cos(t) * .125, -1.05 + math.sin(t) * .125, .15 + .055 * t / TAU) for t in np.linspace(0, TAU * 2.6, 40)], .022, corda, None)]; tube("Corda", [(2.47, -1.05, .28), (2.8, -1.5, .06), (3.1, -2.1, .02), (3.6, -3.0, .02)], .022, corda, None)
    pau = pm("Caixote", ["#7c5636", "#99714a"], 5, .5, stretch=(7, 1, 1), dist=.012)
    for x, y, z, s, g in ((-2.95, -.15, 0, .52, 12), (-3.0, -.12, .52, .40, -14), (-3.55, -.45, 0, .46, 30)):
        M = T3(x, y, z, g); [box("Ripa", (0, sy * s / 2, s * (j + .5) / 3), (s, .025, s / 3 - .012), pau, M, .005) for j in range(3) for sy in (-1, 1)]; [box("Ripa", (sx * s / 2, 0, s * (j + .5) / 3), (.025, s, s / 3 - .012), pau, M, .005) for j in range(3) for sx in (-1, 1)]; box("Tampa", (0, 0, s - .01), (s, s, .025), pau, M, .005)
    clay = pm("Barro", ["#8f4632", "#a9593f"], 5, .3)
    for x, y in ((3.25, .55), (-3.35, 1.05)): lathe("Vaso", [(0, 0), (.18, 0), (.25, .36), (.29, .36), (.29, .44), (.24, .44), (.22, .38), (0, .38)], clay, T3(x, y), 32); P, d = blob((x, y, .72), (.34, .34, .34), 700); leaves("Arbusto", P, d, .10, green, G); P, d = blob((x, y, .80), (.34, .34, .30), 110); leaves("ArbustoF", P, d, .06, green, ["#e8628f", "#f08aa8"], "bract")
    izzy = izzy_em_pe((.62, -.35, 0), 242, (30, -4)); cabeleira(izzy[1]); gato("Mel", "Sit", 20, (1.42, -.30, .003), 196, 1.12, (-26, -14)); red = fio_mat()
    cida((-.62, 4.3, 0), 200); f = [(1.10, -.62), (.75, -.86), (.2, -.62), (-.15, .1), (.25, 1.0), (.05, 2.2), (-.45, 3.2), (-.60, 4.25)]; tube("Fio", [(x, y, .012) for x, y in f], .0065, red, None); ball_yarn("Novelo", .066, red, T3(1.13, -.66, .066))
    ceu(((0, "#ffb27a"), (.12, "#f59a86"), (.32, "#b57fa6"), (.62, "#6d6aa6"), (1, "#43508a")), 1.0, ("#8f86c4", .55), "#ffb59a", .55); luz("Sol", "SUN", 1.1, "#ff9f6a", (0, 0, 0), (-.30, -.80, -.28), angle=math.radians(3)); luz("Largo", "AREA", 420, "#ffb466", (0, 18, 5), (0, 4, 1), size=5); luz("Rebate", "AREA", 70, "#cfc3ff", (-.8, -4.8, 2.6), (0, 0, .7), size=3); luz("ContornoE", "AREA", 55, "#ffb468", (-2.0, 1.4, 2.2), (0, -.5, .7), size=.8); luz("ContornoD", "AREA", 40, "#ffc07a", (2.2, 1.2, 1.9), (.2, -.5, .6), size=.8)
    for y, k in ((9.5, .10), (15, .16), (20, .20), (30, .5)): gelo("#ffab7c", .95, y, alpha=k, z=(-1, 24))
    camera((.02, -5.0, 1.12), (-.08, 1.0, 1.16), 33, (.7, -.4, .7), 3.2)

# ================= ILHA: a ponta do pier numa manha clara, a casa amarela esperando =================
def ilha():
    pau = pm("Tabua", ["#8c6240", "#a87a50", "#bf9365"], 5, .6, stretch=(1, 7, 5), attr=True, dist=.012); escuro = pm("Mourao", ["#5a402e", "#75563f"], 5, .6, stretch=(5, 5, .8), dist=.012); corda = pm("Corda", ["#b9a176", "#d6c092"], 34, .8, stretch=(1, 1, 4)); green = leafy(pm("Folha", ["#dcdcdc", "#ffffff"], 6, 0, .7, attr=True)); pink = leafy(pm("Flor", ["#e8e8e8", "#ffffff"], 6, 0, .8, attr=True), .5); ferro = pm("Ferro", ["#2b2830", "#3b3742"], 8, .2, .55); vidro = pm("VidroLamp", ["#ffd48c", "#ffeec4"], 2, 0, emit=3); red = fio_mat(); H = .315
    # o pier vem de tras pra perto da camera; ela senta na ponta, pes acima da agua
    n = 40; many("Tabuas", [(R.uniform(-.02, .02), .06 + i * .235, H - .03 + R.uniform(-.006, .006)) for i in range(n)], [(2.3 + R.uniform(-.05, .05), .222, .055) for _ in range(n)], pau, None, RN.normal(0, .006, n), .002, .010); [box("Viga", (x, 4.6, H - .13), (.12, 9.4, .13), escuro, None, .01) for x in (-.85, .85)]
    for y in (.32, 2.7, 5.1, 7.5):
        for x in (-1.27, 1.27):
            M = T3(x, y, -.9, R.uniform(0, 90)); lathe("Mourao", [(.105, 0), (.10, 1.2), (.095, 1.92), (.085, 1.97), (.05, 1.995), (0, 2.0)], escuro, M, 26); tube("Volta", [(x + math.cos(t) * .108, y + math.sin(t) * .108, .80 + .045 * t / TAU) for t in np.linspace(0, TAU * 3.2, 48)], .019, corda, None)
    for x in (-1.27, 1.27):
        for a_, b_ in ((.32, 2.7), (2.7, 5.1), (5.1, 7.5)): tube("Corda", [(x, a_ + (b_ - a_) * t, .86 - .17 * (1 - (2 * t - 1) ** 2)) for t in np.linspace(0, 1, 11)], .019, corda, None)
    agua(["#2f8d9c", "#48a9ae", "#6cc3bd"], .10, .34, 1.5, -.16); areia = pm("Areia", ["#e2c58f", "#edd6a6", "#f5e4bd"], 1.5, .4, dist=.02)
    praia = lambda x, y: -.75 + 1.45 / (1 + math.exp(-(y - 9.6 - .010 * x * x * (1 if x < 0 else .7) + .5 * n2(x, 0, .3, 2)) * .85)) + max(0, y - 13) * .075 + .06 * n2(x, y, .4, 4); terreno("Praia", praia, -34, 34, 5, 46, 200, areia, "longe"); verde = lambda x, y: praia(x, y) + (.10 if y > 13.2 + .8 * n2(x, 1, .25, 7) + .010 * x * x else -.3); terreno("Gramado", verde, -34, 34, 11, 46, 220, pm("Gramado", ["#6f9640", "#8bae4d", "#a5c060"], 1.0, .6, dist=.03), "longe")
    pts = [(x, y, verde(x, y)) for x, y in ((R.uniform(-13, 13), R.uniform(12.8, 24)) for _ in range(16000)) if verde(x, y) > praia(x, y)]; pts = np.array(pts); leaves("Grama", pts, np.tile((0, 0, 1.6), (len(pts), 1)), .24, green, ["#6f9640", "#8bae4d", "#b0c463"], "long", None, "longe", spread=.4)
    # casa da Izzy, de longe: telhado de barro, janelas acesas, porta e a primavera
    hx, hy = 2.6, 16.5; hz = praia(hx, hy) + .02; M = T3(hx, hy, hz, 8); wall = pm("Reboco", ["#dfa032", "#efb748", "#f6c95f"], 1.4, .35, dist=.02); branco = pm("Caixilho", ["#e8dbc3", "#f8efdf"], 5, .2); telha = pm("Telha", ["#a34a2c", "#c05f38", "#d47a4b"], 3, .4, attr=True); woodd = pm("Porta", ["#6b3a22", "#87492a"], 5, .4, stretch=(6, 6, .5)); jl = pm("JanDia", ["#4d7f96", "#7fb0bf"], 1.2, 0, .12)
    mesh("Casa", [(-2.4, 0, 0), (2.4, 0, 0), (2.4, 0, 2.9), (0, 0, 5.1), (-2.4, 0, 2.9), (-2.4, 4.4, 0), (2.4, 4.4, 0), (2.4, 4.4, 2.9), (0, 4.4, 5.1), (-2.4, 4.4, 2.9)], [(0, 1, 2, 3, 4), (5, 9, 8, 7, 6), (0, 4, 9, 5), (1, 6, 7, 2)], wall, M, "longe")
    ang = math.atan2(2.2, 2.4)
    for s in (-1, 1):
        L = math.hypot(2.4, 2.2) + .45; C, S = [], []; [(C.append((s * (i + .5) * L / 13, j * .21 - .35 + (i % 2) * .05, 0)), S.append((L / 13 + .05, .195, .06))) for i in range(13) for j in range(25)]; many("Telhas", C, S, telha, M @ Matrix.Translation((0, 0, 5.16)) @ Matrix.Rotation(s * ang, 4, "Y"), None, .008, .02, "longe", RN.uniform(.75, 1.15, (len(C), 1)) * np.ones(3))
    box("Porta", (.1, -.02, 1.0), (.92, .10, 1.95), woodd, M, .02, "longe"); box("Verga", (.1, -.05, 2.05), (1.22, .20, .14), branco, M, .02, "longe"); [box("Bat", (.1 + s * .53, -.05, 1.0), (.14, .18, 2.0), branco, M, .02, "longe") for s in (-1, 1)]; box("Degrau", (.1, -.45, .08), (1.6, .8, .2), branco, M, .03, "longe")
    for x, z, w, h in ((-1.45, 1.35, .85, 1.0), (1.55, 1.35, .75, 1.0), (0, 3.45, .8, .9)): box("Vao", (x, -.01, z), (w, .06, h), jl, M, 0, "longe"); [box("Cx", (x + s * w / 2, -.05, z), (.10, .16, h + .16), branco, M, .015, "longe") for s in (-1, 1)]; box("Cx", (x, -.05, z + h / 2), (w + .2, .18, .11), branco, M, .015, "longe"); box("Cx", (x, -.10, z - h / 2), (w + .3, .30, .10), branco, M, .015, "longe"); box("Cx", (x, -.05, z), (.05, .06, h), branco, M, .01, "longe")
    for c, r, k in (((-2.3, -.15, 1.2), .45, 900), ((-2.4, -.15, 2.3), .55, 1200), ((-1.7, -.2, 3.1), .5, 900)): P, d = blob(c, (r, r * .6, r * 1.2), k); q = RN.random(k) < .55; leaves("PrimF", P[q], d[q], .15, pink, ["#d6287a", "#e8478f", "#f06aa4"], "bract", M, "longe", up=0); leaves("PrimV", P[~q], d[~q], .16, green, G, M=M, col="longe")
    tr = pm("TroncoI", ["#5c412e", "#7a5940"], 4, .6, stretch=(3, 3, .7), dist=.02)
    def arvore(x, y, h, r, cs, k=3600, s=.24):
        z = praia(x, y); casca("Tronco", [(x, y, z - .1), (x + .1, y, z + h * .4), (x - .1, y, z + h * .8), (x, y, z + h * 1.2)], [.26, .18, .15, .08], tr, x, 24, .2, "longe"); L, D = [], []
        for i in range(9): P, d = blob((x + R.uniform(-.8, .8) * r, y + R.uniform(-.6, .6) * r, z + h + R.uniform(-.3, .8) * r), (r * .58,) * 3, k // 9); L.append(P); D.append(d)
        leaves("Copa", np.concatenate(L), np.concatenate(D), s, green, cs, col="longe")
    arvore(6.6, 17.6, 2.9, 1.9, G); arvore(-1.8, 19.5, 3.4, 2.1, G + ["#a8b650"]); arvore(10.2, 19.5, 3.1, 2.1, G); arvore(-15.5, 19.5, 3.2, 2.2, G); arvore(14.5, 22, 3.4, 2.4, G)
    for x, y, h, ln in ((-7.4, 13.4, 4.6, -.8), (8.6, 14.6, 4.8, .8), (-13.2, 15.6, 5.0, -.7)):
        z = praia(x, y); casca("Palmeira", [(x, y, z - .1), (x + ln * .2, y, z + h * .4), (x + ln * .6, y, z + h * .75), (x + ln, y, z + h)], [.17, .12, .10, .09], tr, y, 20, .10, "longe"); P, D = [], []
        for g in np.linspace(0, TAU, 13, endpoint=False):
            for t in np.linspace(.06, 1, 30):
                for s in (-1, 1): P.append((x + ln + math.cos(g) * t * 1.75, y + math.sin(g) * t * 1.75, z + h + .75 * t - 1.55 * t * t)); D.append((-math.sin(g) * s + math.cos(g) * .7, math.cos(g) * s + math.sin(g) * .7, -.5))
        leaves("Fronde", np.array(P), np.array(D), .52, green, ["#5c8238", "#789a42", "#93ab50"], "long", None, "longe", 0, .08)
    # farol na pedra, la fora
    F = T3(-13.2, 40, -.3); cal = pm("Cal", ["#ece2d2", "#faf4e8"], 1.5, .2); vm = pm("FarolV", ["#b8433a", "#cf5a4c"], 1.5, .2); rocha = pm("Rocha", ["#6f6a72", "#8b8590"], .8, .7, dist=.08)
    for z0, z1, m in ((0, 2.4, cal), (2.4, 4.6, vm), (4.6, 6.8, cal), (6.8, 8.2, vm)): r = lambda z: 1.35 - z * .075; lathe("Farol", [(r(z0), z0 + .8), (r(z1), z1 + .8)], m, F, 40, "longe")
    lathe("Varanda", [(1.15, 9.0), (1.2, 9.2), (.7, 9.22)], cal, F, 40, "longe"); lathe("Lanterna", [(.6, 9.2), (.6, 10.2)], vidro, F, 12, "longe"); lathe("Cupula", [(.85, 10.2), (.5, 10.7), (.1, 11), (0, 11.3)], vm, F, 24, "longe"); [pedra(F @ V((R.uniform(-2, 2), R.uniform(-1.6, 1.2), .1)), R.uniform(1.2, 2.0), rocha, i + 3) for i in range(6)]
    barco(T3(3.05, 2.7, .02, 7), False); tube("Amarra", [(1.27, .32, .82), (1.55, .30, .66), (1.85, .20, .60), (2.15, .05, .66), (2.42, -.05, .78)], .018, corda, None); tube("Amarra", [(1.27, 5.1, .82), (1.5, 5.1, .62), (1.8, 5.05, .55), (2.1, 4.95, .56), (2.4, 4.9, .62)], .018, corda, None); lampiao(-1.0, 4.6, H, .85, ferro, vidro, 2.0, 0)
    izzy = elenco.izzy_sentada(V((-.12, -.02, .0)), 10, H + .002, look=(-8, -13)); p = izzy[2]; inv = izzy[0].matrix_world.inverted()
    alvo = V((-.60, .10, H + .27)); g = inv @ alvo; p.limb("DEF-upper_arm.R", "DEF-forearm.R", g, (-.7, .6, -.3)); p.aim("DEF-hand.R", (-.55, -.35, -.35)); palm(p, "R", (0, 0, -1)); elenco.face(izzy[1], Semicerrar=.15, BocaSorriso=1.0, BochechaCima=.7, SobrCima=.5); cabeleira(izzy[1])
    gato("Theo", "Lie", 20, (-.66, .16, H + .002), 14, 1.1); gato("Graveto", "Sit", 20, (.62, .22, H + .002), -24, (.95, .95, 1.08), (-10, 4))
    ball_yarn("Novelo", .062, red, T3(.26, .10, H + .062)); f = [(.30, .16), (.42, .42), (.10, .75), (-.35, 1.0), (.2, 1.6), (.5, 2.4), (-.2, 3.6), (.2, 5.4), (.1, 8.6)]; tube("Fio", [(x, y, H + .008) for x, y in f], .0058, red, None)
    ceu(((0, "#fdeccb"), (.10, "#f7dcc0"), (.30, "#bfe0df"), (.65, "#8cc3d6"), (1, "#6aa8cb")), 1.25, ("#ecd9c0", .74), "#fffaf0", 1.0); luz("Sol", "SUN", 4.6, "#ffe2b4", (0, 0, 0), (.62, .70, -.58), angle=math.radians(1.6)); luz("Rebate", "AREA", 46, "#ffdcb8", (.8, -4.6, 1.8), (0, 0, .7), size=3); luz("Contorno", "AREA", 34, "#fff2d0", (1.6, 1.9, 2.2), (0, 0, .7), size=1)
    for y, k in ((9, .05), (24, .22), (34, .30)): gelo("#fbe9d0", 1.0, y, alpha=k, z=(-1, 14))
    camera((-.10, -4.75, .98), (-.42, 1.0, 1.10), 34, (0, 0, .7), 3.2)

{"floresta": floresta, "cidade": cidade, "ilha": ilha}[QUAL]()
vivos.soltos(1)
wid, spp = int(opt.get("largura", 2560)), int(opt.get("amostras", 256)); r = sc.render; r.engine = "CYCLES"; cy = sc.cycles; pr = bpy.context.preferences.addons["cycles"].preferences; pr.compute_device_type = "OPTIX"; pr.get_devices(); [setattr(d, "use", d.type == "OPTIX") for d in pr.devices]; cy.device = "GPU"
cy.samples = spp; cy.use_adaptive_sampling = True; cy.adaptive_threshold = .015; cy.use_denoising = True; cy.denoiser = "OPENIMAGEDENOISE"; cy.denoising_use_gpu = True; cy.max_bounces = 7; cy.diffuse_bounces = 3; cy.transparent_max_bounces = 24; cy.volume_bounces = 0; cy.sample_clamp_indirect = 4; r.resolution_x = wid; r.resolution_y = wid * 9 // 16; r.hair_type = "STRIP"
sc.view_settings.view_transform = "Khronos PBR Neutral"; sc.view_settings.exposure = float(opt.get("exposicao", dict(floresta=.32, cidade=.22, ilha=.04)[QUAL])); r.image_settings.file_format = "PNG"; r.image_settings.color_mode = "RGB"; r.filepath = SAIDA
import time; t0 = time.time(); bpy.ops.render.render(write_still=True); print(f"FOTO {QUAL} {time.time() - t0:.1f}s", flush=True)
