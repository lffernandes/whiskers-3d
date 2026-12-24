# Vida do mar do Ninho do Farol: veleiro, traineira, balsa, gaivota, golfinho e a cabine do barco do pier.
#   blender --background --factory-startup --python mar_build.py -- <pasta_fbx> <previa.png> [nomes]
# Proa/cabeca = -Y no Blender (+Z na Unity). O nome do material diz a cor: quem pinta e o GreyboxBuilder.Mar.cs.
import bpy, bmesh, math, os, sys
from mathutils import Vector, Matrix

OUT, PREVIEW, *SO = sys.argv[sys.argv.index("--") + 1:]   # SO: nomes, pra refazer so alguns
os.makedirs(OUT, exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
HEX = {}   # so pra previa; a cor de verdade esta na Unity
def mat(name):
    m = bpy.data.materials.get(name)
    if m is None:
        m = bpy.data.materials.new(name)
        h = COLORS[name]; m.diffuse_color = (*[(int(h[i:i + 2], 16) / 255) ** 2.2 for i in (1, 3, 5)], 1)
    return m
COLORS = {"MarAzul": "#3F6FA3", "MarVinho": "#A8483F", "MarCreme": "#F1E8D6", "MarVerde": "#5E9C8C", "MarOcre": "#D9A441", "MarMostarda": "#E3A92F", "MarMadeira": "#A97B50",
          "MarEscura": "#6E4E38", "MarVela": "#FBF6EC", "MarVidro": "#35566B", "MarRede": "#7FA08C", "MarBoia": "#E8734F", "MarFerro": "#4A4550",
          "MarGaivota": "#F7F4EC", "MarAsa": "#A9B4BE", "MarPreto": "#2E2C33", "MarBico": "#EBA33C", "MarGolfinho": "#6E8CA3", "MarBarriga": "#DCE6EA", "MarPeixe": "#8FB7C4"}

class Peca:
    """Junta pecas simples num objeto so, um material por peca."""
    def __init__(s): s.bm = bmesh.new(); s.mats = []
    def slot(s, m):
        if m not in s.mats: s.mats.append(m)
        return s.mats.index(m)
    def add(s, verts, faces, m, both=False):
        k = s.slot(m); vs = [s.bm.verts.new(v) for v in verts]
        for f in faces:
            fc = s.bm.faces.new([vs[i] for i in f]); fc.material_index = k; fc.smooth = True
        if both: s.add([Vector(v) + Vector((0.012, 0, 0)) for v in verts], [tuple(reversed(f)) for f in faces], m)
    def _prim(s, geo, m, mx):
        k = s.slot(m)
        for v in geo["verts"]: v.co = mx @ v.co
        fs = {f for v in geo["verts"] for f in v.link_faces}
        for f in fs: f.material_index = k; f.smooth = True
    def box(s, c, d, m, rot=(0, 0, 0), bevel=None):
        """Caixa de canto macio: aresta viva denuncia primitiva."""
        mx = Matrix.Translation(c) @ Matrix.Rotation(rot[2], 4, "Z") @ Matrix.Rotation(rot[1], 4, "Y") @ Matrix.Rotation(rot[0], 4, "X") @ Matrix.Diagonal((*d, 1))
        geo = bmesh.ops.create_cube(s.bm, size=1); s._prim(geo, m, mx)
        off = min(0.07, min(d) * 0.3) if bevel is None else bevel
        if off > 0.008:
            es = list({e for v in geo["verts"] for e in v.link_edges})
            for f in bmesh.ops.bevel(s.bm, geom=es, offset=off, segments=2, profile=0.5, affect="EDGES")["faces"]: f.material_index = s.slot(m); f.smooth = True
    def janela(s, c, w, h, lado, moldura="MarMadeira", vidro="MarVidro"):
        """Vidro com moldura. lado: normal da parede (eixo x ou y)."""
        c = Vector(c); n = Vector(lado); u = Vector((abs(n.y), abs(n.x), 0)); dim = lambda a, b, e: tuple(abs(u[i]) * a + abs(n[i]) * e + (b if i == 2 else 0) for i in range(3))
        s.box(c, dim(w, h, 0.03), vidro, bevel=0)
        for k in (-1, 1):
            s.box(c + u * k * (w / 2) + n * 0.012, dim(0.055, h + 0.11, 0.05), moldura, bevel=0.012); s.box(c + Vector((0, 0, k * h / 2)) + n * 0.012, dim(w + 0.11, 0.055, 0.05), moldura, bevel=0.012)
    def lamina(s, est, m, nrm, n=10):
        """Asa ou nadadeira: secoes (centro, corda em y, grossura) em lente, da raiz a ponta."""
        nrm = Vector(nrm); fio = lambda a: math.copysign(abs(math.sin(a)) ** 0.8, math.sin(a))
        s.loft([[Vector(c) + Vector((0, 1, 0)) * (co / 2 * math.cos(a)) + nrm * (g / 2 * fio(a) * (0.75 - 0.25 * math.cos(a))) for a in [k * math.tau / n for k in range(n)]] for c, co, g in est], m, caps=False)
    def cyl(s, a, b, r, m, r2=None, n=10):
        a, b = Vector(a), Vector(b); d = b - a
        mx = Matrix.Translation((a + b) / 2) @ d.to_track_quat("Z", "Y").to_matrix().to_4x4()
        s._prim(bmesh.ops.create_cone(s.bm, cap_ends=True, segments=n, radius1=r, radius2=r if r2 is None else r2, depth=d.length), m, mx)
    def ball(s, c, r, m, u=12, v=8):
        r = (r, r, r) if isinstance(r, (int, float)) else r
        s._prim(bmesh.ops.create_uvsphere(s.bm, u_segments=u, v_segments=v, radius=1), m, Matrix.Translation(c) @ Matrix.Diagonal((*r, 1)))
    def loft(s, rings, m, caps=True, mats=None):
        """rings: lista de aneis fechados com o mesmo numero de pontos; mats: material por gomo do anel."""
        n = len(rings[0]); vs = [[s.bm.verts.new(p) for p in r] for r in rings]
        for i in range(len(rings) - 1):
            for j in range(n):
                q = [vs[i][j], vs[i][(j + 1) % n], vs[i + 1][(j + 1) % n], vs[i + 1][j]]
                q = [v for k, v in enumerate(q) if all((v.co - w.co).length > 1e-5 for w in q[:k])]
                if len(q) > 2:
                    f = s.bm.faces.new(q); f.material_index = s.slot(mats[j] if mats else m); f.smooth = True
        if caps:
            for r in (vs[0], vs[-1]):
                if (r[0].co - r[n // 2].co).length > 1e-4: f = s.bm.faces.new(r); f.material_index = s.slot(m)
    def done(s, name, sharp=38, pivot=None, normals=True):
        if normals: bmesh.ops.recalc_face_normals(s.bm, faces=[f for f in s.bm.faces if not f.tag])
        me = bpy.data.meshes.new(name); s.bm.to_mesh(me); s.bm.free()
        for m in s.mats: me.materials.append(mat(m))
        me.set_sharp_from_angle(angle=math.radians(sharp))
        ob = bpy.data.objects.new(name, me); bpy.context.collection.objects.link(ob)
        ob.modifiers.new("n", "WEIGHTED_NORMAL").keep_sharp = True   # face plana fica plana, so o canto arredonda
        if pivot is not None: me.transform(Matrix.Translation(-Vector(pivot))); ob.location = pivot
        return ob

def hull(p, L, B, fundo, borda, proa, low, mid, top, popa=0.72, deck="MarMadeira", rise=0.25):
    """Casco: fundo (y neg), borda na meia-nau e na proa; faixas de cor; conves afundado com borda grossa."""
    S = 18
    def half(u, h):          # u 0 popa .. 1 proa; h 0 quilha .. 1 borda
        w = popa + (1 - popa) * min(1, u / 0.4) if u < 0.4 else max(0.0, math.cos((u - 0.4) / 0.6 * math.pi / 2)) ** 0.7
        return B / 2 * w * (0.35 + 0.65 * min(1, h * 1.5) ** 0.6)
    hs = [0, 0.22, 0.45, 0.45, 0.8, 0.8, 1.0]
    band = [low, low, mid, mid, top, top]
    def z(u, h):
        keel = -fundo * (1 - max(0, (u - 0.7) / 0.3) ** 2 * 0.85)
        sheer = borda + (proa - borda) * u ** 2.4 + rise * 0.4 * max(0, 0.3 - u)
        return keel + (sheer - keel) * h
    y = lambda u: L / 2 - L * u
    rings, inner = [], []
    for i in range(S + 1):
        u = i / S; r = []
        for h in hs: r.append((-half(u, h), y(u) - (0.05 * L * h if u > 0.97 else 0), z(u, h)))
        for h in reversed(hs): r.append((half(u, h), y(u) - (0.05 * L * h if u > 0.97 else 0), z(u, h)))
        rings.append(r)
    n = len(hs)
    vs = [[p.bm.verts.new(q) for q in r] for r in rings]
    for i in range(S):
        for j in range(2 * n - 1):
            if j == n - 1: continue                       # por cima fica aberto
            m = band[j] if j < n - 1 else band[2 * n - 2 - j]
            q = [vs[i][j], vs[i][j + 1], vs[i + 1][j + 1], vs[i + 1][j]]
            if len({tuple(round(c, 5) for c in v.co) for v in q}) < 4 or (vs[i][j].co - vs[i][j + 1].co).length < 1e-5: 
                if (vs[i][j].co - vs[i][j + 1].co).length < 1e-5: continue
            f = p.bm.faces.new(q[::-1]); f.material_index = p.slot(m); f.smooth = True
        f = p.bm.faces.new([vs[i + 1][2 * n - 1], vs[i + 1][0], vs[i][0], vs[i][2 * n - 1]]); f.material_index = p.slot(low)
    f = p.bm.faces.new(vs[0][::-1]); f.material_index = p.slot(mid)
    # borda grossa e conves
    for sg in (-1, 1):
        for i in range(S):
            u0, u1 = i / S, (i + 1) / S
            a, b = Vector((sg * half(u0, 1), y(u0), z(u0, 1))), Vector((sg * half(u1, 1), y(u1), z(u1, 1)))
            if (b - a).length > 0.02: p.cyl(a, b, 0.035 * B / 1.6, "MarEscura", n=6)
    dv, df = [], []
    for i in range(S + 1):
        u = i / S; w = half(u, 0.72) * 0.98; dv += [(-w, y(u), z(u, 0.74)), (w, y(u), z(u, 0.74))]
    for i in range(S): df.append((2 * i + 2, 2 * i + 3, 2 * i + 1, 2 * i))
    p.add(dv, df, deck)
    return lambda u: z(u, 0.74), y, half

def vela(p, a, b, c, bojo, faixas, cores):
    """Vela triangular a (pe do mastro), b (topo), c (ponta da retranca), estufada em x; faixas de pano com costura."""
    a, b, c = Vector(a), Vector(b), Vector(c); N = 9
    grid = []
    for i in range(N + 1):
        t = i / N; l, r = a.lerp(b, t), c.lerp(b, t); row = []
        for j in range(7):
            s = j / 6; q = l.lerp(r, s); q.x += bojo * math.sin(math.pi * min(1, s * 0.92 + 0.04)) * math.sin(math.pi * (0.12 + 0.8 * t)) * (1 - t * 0.5); row.append(q)
        grid.append(row)
    # pontos divididos entre os panos: sombra lisa de uma costura a outra
    if True:   # um pano so: o material mostra os dois lados
        vs = [[p.bm.verts.new(q) for q in row] for row in grid[:-1]]; tip = p.bm.verts.new(b)
        for i in range(N):
            for j in range(6):
                q = [vs[i][j], vs[i][j + 1], tip] if i == N - 1 else [vs[i][j], vs[i][j + 1], vs[i + 1][j + 1], vs[i + 1][j]]
                f = p.bm.faces.new(q); f.material_index = p.slot(cores[faixas[i]]); f.smooth = True

def veleiro():
    p = Peca(); dk, y, half = hull(p, 7.0, 2.1, 0.55, 0.62, 0.95, "MarAzul", "MarCreme", "MarVinho")
    p.box((0, 0.55, dk(0.4) + 0.24), (1.15, 1.9, 0.5), "MarCreme"); p.box((0, 0.55, dk(0.4) + 0.52), (1.3, 2.05, 0.08), "MarMadeira")
    for sx in (-1, 1):
        for yy in (0.05, 0.55, 1.05): p.janela((sx * 0.58, yy, dk(0.4) + 0.27), 0.26, 0.17, (sx, 0, 0))
    p.cyl((0, -0.6, 0.3), (0, -0.55, 7.6), 0.075, "MarEscura", 0.045); p.box((0, 2.6, dk(0.1) + 0.2), (1.1, 0.4, 0.35), "MarMadeira")
    p.cyl((0, 2.9, dk(0.1) + 0.55), (0.0, 2.3, dk(0.1) + 0.75), 0.03, "MarEscura")
    p.ball((0, -0.55, 7.65), 0.09, "MarOcre"); p.add([(0.0, -0.5, 7.5), (0.0, -0.5, 7.2), (0.05, 0.3, 7.32)], [(0, 1, 2)], "MarVinho", True)
    for sx in (-1, 1): p.cyl((sx * 0.98, -0.3, 0.62), (0, -0.55, 6.9), 0.012, "MarFerro", n=4)
    corpo = p.done("Casco", normals=False)
    # retranca + vela grande giram no mastro; buja fixa na proa
    v = Peca(); v.cyl((0, -0.5, 1.75), (0, 2.75, 1.85), 0.05, "MarEscura"); vela(v, (0.02, -0.5, 1.9), (0.02, -0.5, 7.1), (0.02, 2.65, 1.95), 0.42, [0, 0, 1, 0, 0, 0, 1, 0, 0], ["MarVela", "MarVerde"])
    v.done("Vela", normals=False, pivot=(0, -0.55, 0))
    b = Peca(); vela(b, (0, -3.35, 1.15), (0, -0.75, 6.3), (0, -0.95, 1.55), 0.35, [0] * 9, ["MarVela"]); b.done("Buja", normals=False, pivot=(0, -3.35, 0))

def traineira():
    p = Peca(); dk, y, half = hull(p, 9.0, 3.1, 0.8, 0.95, 1.95, "MarVinho", "MarVerde", "MarCreme", popa=0.85, rise=0.5)
    c = dk(0.35)
    p.box((0, 1.0, c + 0.85), (1.75, 2.3, 1.7), "MarCreme"); p.box((0, 0.95, c + 1.76), (2.1, 2.8, 0.12), "MarVinho")
    p.janela((0, -0.16, c + 1.2), 1.35, 0.5, (0, -1, 0))
    for sx in (-1, 1):
        for yy in (0.4, 1.2): p.janela((sx * 0.88, yy, c + 1.2), 0.5, 0.45, (sx, 0, 0))
    p.cyl((0, -0.75, c), (0, -0.75, c + 4.6), 0.08, "MarEscura", 0.05); p.cyl((0, -0.75, c + 1.9), (0, 3.9, c + 3.3), 0.055, "MarEscura")
    p.cyl((0, -0.75, c + 4.4), (0, 3.8, c + 3.27), 0.012, "MarFerro", n=4); p.cyl((0, -0.75, c + 4.4), (0, -4.3, 1.95), 0.012, "MarFerro", n=4)
    p.cyl((0.35, 1.4, c + 1.8), (0.35, 1.45, c + 2.6), 0.13, "MarFerro", 0.11)
    for i, (x, yy, r) in enumerate(((-0.35, 3.2, 0.62), (0.3, 3.05, 0.5))): p.ball((x, yy, dk(0.12) + 0.14), (r, r * 0.8, 0.26), "MarRede", 16, 10)
    for x, yy in ((-0.05, 3.3), (0.45, 2.95)): p.ball((x, yy, dk(0.1) + 0.42), 0.13, "MarBoia", 14, 10)
    for sx in (-1, 1):
        for u in (0.34, 0.6):
            w = half(u, 0.9) + 0.06; yy = y(u); m = Matrix.Translation((sx * w, yy, 0.55))
            p.cyl((sx * w, yy, 0.32), (sx * (w + 0.13), yy, 0.32), 0.2, "MarPreto", n=18); p.cyl((sx * w, yy, 0.5), (sx * w, yy, 1.0), 0.015, "MarFerro", n=4)
    p.done("Casco", normals=False)

def balsa():
    p = Peca(); dk, y, half = hull(p, 24.0, 6.2, 1.1, 1.5, 2.6, "MarAzul", "MarCreme", "MarAzul", popa=0.9, deck="MarCreme", rise=0.2)
    c = dk(0.4)
    p.box((0, 1.6, c + 1.1), (4.7, 14.5, 2.2), "MarCreme"); p.box((0, 1.6, c + 2.28), (5.2, 15.2, 0.16), "MarAzul")
    p.box((0, 0.4, c + 3.2), (3.9, 9.5, 1.8), "MarCreme"); p.box((0, 0.4, c + 4.16), (4.4, 10.2, 0.14), "MarAzul")
    p.box((0, -3.2, c + 4.9), (2.8, 2.4, 1.4), "MarCreme"); p.box((0, -3.2, c + 5.66), (3.2, 2.9, 0.12), "MarVinho"); p.box((0, -4.42, c + 5.05), (2.4, 0.05, 0.65), "MarVidro")
    for sx in (-1, 1):
        for i in range(9): p.box((sx * 2.36, -4.2 + i * 1.45, c + 1.35), (0.05, 0.95, 0.75), "MarVidro")
        for i in range(6): p.box((sx * 1.96, -3.2 + i * 1.45, c + 3.35), (0.05, 0.95, 0.7), "MarVidro")
        for i in range(3): p.cyl((sx * 2.45, 1.0 + i * 2.6, c + 2.4), (sx * 2.45, 1.7 + i * 2.6, c + 2.4), 0.3, "MarBoia", n=12)
    p.cyl((0, 3.0, c + 4.2), (0, 3.3, c + 6.4), 0.62, "MarVinho", 0.55, 14); p.cyl((0, 3.22, c + 5.7), (0, 3.28, c + 6.1), 0.6, "MarCreme", 0.58, 14)
    p.cyl((0, -3.0, c + 5.7), (0, -3.0, c + 7.6), 0.06, "MarFerro"); p.done("Casco", normals=False)

def lisa(perfil, k=4):
    """Mais aneis entre os pontos do perfil (Catmull-Rom): corpo sem quina."""
    P = [perfil[0]] + list(perfil) + [perfil[-1]]; out = []
    for i in range(1, len(P) - 2):
        for j in range(k):
            t = j / k; a, b, c, d = P[i - 1:i + 3]
            out.append(tuple(max(0.002, v) if q == 1 else v for q, v in enumerate(0.5 * (2 * b[n] + (c[n] - a[n]) * t + (2 * a[n] - 5 * b[n] + 4 * c[n] - d[n]) * t * t + (3 * b[n] - a[n] - 3 * c[n] + d[n]) * t ** 3) for n in range(3))))
    return out + [perfil[-1]]

def gaivota():
    p = Peca(); O = lisa([(0.40, 0.004, 0.03), (0.3, 0.06, 0.03), (0.12, 0.118, 0.0), (-0.05, 0.135, 0.0), (-0.19, 0.115, 0.03), (-0.29, 0.082, 0.078), (-0.375, 0.088, 0.108), (-0.45, 0.07, 0.104), (-0.505, 0.012, 0.09)], 3)
    p.loft([[(rr * math.cos(a), yy, zz + rr * 0.94 * math.sin(a)) for a in [k * math.tau / 18 for k in range(18)]] for yy, rr, zz in O], "MarGaivota", caps=False)
    bico = lisa([(-0.48, 0.03, 0.092), (-0.55, 0.021, 0.088), (-0.6, 0.017, 0.082), (-0.635, 0.003, 0.066)], 3)
    p.loft([[(rr * 0.8 * math.cos(a), yy, zz + rr * math.sin(a)) for a in [k * math.tau / 10 for k in range(10)]] for yy, rr, zz in bico], "MarBico", caps=False)
    for sx in (-1, 1): p.ball((sx * 0.073, -0.412, 0.128), 0.0145, "MarPreto", 12, 8)
    # leque do rabo: secoes que abrem pra tras
    p.loft([[(w * math.cos(a), yy, 0.04 + g * math.sin(a)) for a in [k * math.tau / 14 for k in range(14)]] for yy, w, g in ((0.24, 0.05, 0.03), (0.34, 0.07, 0.016), (0.46, 0.105, 0.009), (0.52, 0.1, 0.006), (0.535, 0.06, 0.002))], "MarGaivota")
    p.done("Corpo", 70)
    pt = Peca()
    for sx in (-1, 1):
        pt.cyl((sx * 0.045, 0.02, -0.1), (sx * 0.045, 0.0, -0.27), 0.01, "MarBico", n=8)
        for d in (-0.035, 0, 0.035): pt.cyl((sx * 0.045, 0.0, -0.27), (sx * 0.045 + d, -0.075, -0.273), 0.009, "MarBico", 0.006, 6)
    pt.done("Patas")
    for sx, nome in ((1, "Asa.L"), (-1, "Asa.R")):   # braco e mao, cada um com seu pivo; planta curva e ponta arredondada
        q = Peca(); q.lamina([((sx * x, y, 0.07 + 0.02 * math.sin(math.pi * (x - 0.03) / 0.5)), c, g) for x, y, c, g in ((0.03, -0.03, 0.27, 0.05), (0.14, -0.045, 0.265, 0.042), (0.26, -0.075, 0.25, 0.034), (0.38, -0.105, 0.23, 0.028), (0.485, -0.12, 0.215, 0.024))], "MarAsa", (0, 0, 1), 14)
        a = q.done(nome, 70, (sx * 0.08, -0.04, 0.07))
        q = Peca(); q.lamina([((sx * x, y, z), c, g) for x, y, z, c, g in ((0.465, -0.12, 0.071, 0.216, 0.025), (0.56, -0.105, 0.07, 0.195, 0.021), (0.68, -0.07, 0.066, 0.16, 0.017), (0.80, -0.02, 0.06, 0.122, 0.013))], "MarAsa", (0, 0, 1), 14)
        q.lamina([((sx * x, y, z), c, g) for x, y, z, c, g in ((0.80, -0.02, 0.06, 0.122, 0.013), (0.90, 0.032, 0.054, 0.085, 0.01), (0.97, 0.072, 0.05, 0.05, 0.007), (1.01, 0.095, 0.048, 0.008, 0.002))], "MarPreto", (0, 0, 1), 14)
        b = q.done(nome.replace("Asa", "Mao"), 70, (sx * 0.47, -0.11, 0.07))
        b.parent = a; b.matrix_parent_inverse = Matrix.Translation(-a.location)

def golfinho():
    L = 2.4; n = 22; p = Peca(); angs = [k * math.tau / n + math.pi / n for k in range(n)]
    pf = lisa([(0.0, 0.012, -0.03), (0.03, 0.045, -0.028), (0.075, 0.058, -0.02), (0.105, 0.115, 0.025), (0.17, 0.2, 0.045), (0.3, 0.275, 0.05), (0.45, 0.28, 0.05), (0.62, 0.215, 0.06), (0.78, 0.125, 0.07), (0.9, 0.062, 0.07), (0.98, 0.03, 0.07)], 3)
    p.loft([[(rr * math.cos(a) * 0.86, (u - 0.5) * L, zz + rr * math.sin(a)) for a in angs] for u, rr, zz in pf], "MarGolfinho", caps=False,
           mats=["MarBarriga" if math.sin(a + math.pi / n) < -0.35 else "MarGolfinho" for a in angs])
    # dorsal curvada pra tras, nadadeiras do peito e cauda em meia-lua
    p.lamina([((0, 0.05, 0.27), 0.46, 0.07), ((0, 0.12, 0.38), 0.33, 0.052), ((0, 0.21, 0.48), 0.2, 0.034), ((0, 0.3, 0.55), 0.09, 0.02), ((0, 0.35, 0.575), 0.012, 0.004)], "MarGolfinho", (1, 0, 0), 12)
    for sx in (-1, 1): p.lamina([((sx * 0.14, -0.4, -0.08), 0.24, 0.06), ((sx * 0.27, -0.33, -0.16), 0.2, 0.045), ((sx * 0.38, -0.22, -0.23), 0.13, 0.03), ((sx * 0.46, -0.1, -0.28), 0.015, 0.006)], "MarGolfinho", (0.5 * sx, 0, 0.86), 12)
    for sx in (-1, 1): p.ball((sx * 0.158, -0.8, 0.075), 0.022, "MarPreto", 12, 8)
    p.done("Corpo", 70)
    q = Peca()
    for sx in (-1, 1): q.lamina([((0, 1.13, 0.07), 0.19, 0.055), ((sx * 0.12, 1.18, 0.07), 0.2, 0.045), ((sx * 0.25, 1.27, 0.07), 0.15, 0.03), ((sx * 0.37, 1.38, 0.07), 0.07, 0.016), ((sx * 0.42, 1.44, 0.07), 0.01, 0.004)], "MarGolfinho", (0, 0, 1), 12)
    q.done("Rabo", 70, (0, 1.08, 0.07))

def cabine():
    """Cabine do barco do pier. Origem no conves, frente = proa. Medidas iguais as luzes do GreyboxBuilder.Barco."""
    p = Peca()
    p.box((0, 0, 0.6), (1.4, 1.6, 1.2), "MarCreme", bevel=0.09); p.box((0, 0, 0.09), (1.46, 1.66, 0.14), "MarAzul", bevel=0.03)
    p.box((0, 0.03, 1.24), (1.72, 2.0, 0.1), "MarCreme", bevel=0.045); p.box((0, 0.03, 1.32), (1.6, 1.86, 0.12), "MarAzul", bevel=0.055)   # teto em dois degraus
    p.janela((0, -0.81, 0.8), 1.02, 0.42, (0, -1, 0)); p.box((0, -0.82, 0.8), (0.05, 0.05, 0.42), "MarMadeira", bevel=0.01)
    for sx in (-1, 1):
        for yy in (-0.33, 0.33): p.janela((sx * 0.71, yy, 0.78), 0.42, 0.38, (sx, 0, 0))
        p.cyl((sx * 0.6, -0.72, 1.38), (sx * 0.6, 0.78, 1.38), 0.022, "MarMadeira", n=8)
    p.box((0.18, 0.81, 0.58), (0.56, 0.05, 1.0), "MarMadeira", bevel=0.02); p.box((0.18, 0.835, 0.34), (0.38, 0.03, 0.34), "MarEscura", bevel=0.012)
    p.cyl((0.18, 0.825, 0.82), (0.18, 0.85, 0.82), 0.15, "MarOcre", n=20); p.cyl((0.18, 0.83, 0.82), (0.18, 0.858, 0.82), 0.115, "MarVidro", n=20); p.ball((0.39, 0.86, 0.55), 0.028, "MarOcre", 10, 8)
    # boia salva-vidas de verdade (toro) ao lado da porta
    R = 20; aro = [[Vector((-0.38, 0.85, 0.72)) + Vector((math.cos(u), 0, math.sin(u))) * (0.17 + 0.05 * math.cos(v)) + Vector((0, 0.045 * math.sin(v), 0)) for v in [k * math.tau / 10 for k in range(10)]] for u in [k * math.tau / R for k in range(R + 1)]]
    for i in range(R): p.loft(aro[i:i + 2], "MarVela" if i % 5 == 0 else "MarBoia", caps=False)
    p.done("Cabine", 50, normals=False)

def covo():
    """Armadilha de caranguejo: armacao de madeira redonda, rede por dentro e um rolo de corda em cima."""
    p = Peca()
    for x in (-0.27, 0.27):
        for y in (-0.19, 0.19): p.box((x, y, 0.17), (0.045, 0.045, 0.34), "MarMadeira", bevel=0.01)
    for z in (0.03, 0.32):
        for y in (-0.19, -0.065, 0.065, 0.19): p.box((0, y, z), (0.6, 0.055, 0.03), "MarMadeira", (0, 0, 0.01 * (y * 50 % 3 - 1)), 0.008)
    for y in (-0.19, 0.19): p.box((0, y, 0.17), (0.54, 0.02, 0.035), "MarMadeira", bevel=0.006)
    p.box((0, 0, 0.17), (0.5, 0.34, 0.27), "MarRede", bevel=0.03)
    for k in range(3):
        R = 22; z = 0.36 + k * 0.035; rr = 0.13 - k * 0.008
        aro = [[Vector((0.05 + math.cos(u) * (rr + 0.02 * math.cos(v)), math.sin(u) * (rr + 0.02 * math.cos(v)), z + 0.02 * math.sin(v))) for v in [q * math.tau / 7 for q in range(7)]] for u in [q * math.tau / R for q in range(R + 1)]]
        p.loft(aro, "MarVela", caps=False)
    p.done("Covo", 50, normals=False)

def pesca():
    """Vara apoiada na corda do pier e balde de madeira ao pe dela. +x daqui vira -x na Unity: e o lado do mar."""
    p = Peca(); pts = [Vector((-0.12, 0, 0.02)), Vector((0.5, 0, 0.9))]; pm, pf = Vector((1.06, 0, 1.69)), Vector((1.6, 0, 2.02))
    eixo = [pts[0].lerp(pts[1], k / 4) for k in range(4)] + [pts[1] * (1 - u) ** 2 + pm * 2 * u * (1 - u) + pf * u * u for u in [k / 14 for k in range(15)]]
    aneis = []   # reta ate passar da corda, depois curva: a FishingRod flexiona essa parte
    for k, c in enumerate(eixo):
        d = (eixo[min(k + 1, len(eixo) - 1)] - eixo[max(k - 1, 0)]).normalized(); n = Vector((-d.z, 0, d.x)); r = 0.022 - 0.0175 * k / (len(eixo) - 1)
        aneis.append([c + n * r * math.cos(a) + Vector((0, 1, 0)) * r * math.sin(a) for a in [q * math.tau / 10 for q in range(10)]])
    p.loft(aneis, "MarMadeira")
    p.cyl(pts[0], pts[0].lerp(pts[1], 0.3), 0.03, "MarEscura", 0.028, 12); c = pts[0].lerp(pts[1], 0.42) + Vector((0.03, 0, -0.045)); p.cyl(c - Vector((0, 0.04, 0)), c + Vector((0, 0.04, 0)), 0.045, "MarFerro", n=16)
    p.done("Vara", 50, pts[0], normals=False); p = Peca()
    n = 20; an = lambda r, z: [(0.02 + r * math.cos(a), 0.42 + r * math.sin(a), z) for a in [k * math.tau / n for k in range(n)]]
    p.loft([an(0.13, 0), an(0.165, 0.28), an(0.145, 0.28), an(0.138, 0.2)], "MarMadeira", caps=True)
    for z, r in ((0.07, 0.141), (0.215, 0.16)): p.loft([an(r, z - 0.018), an(r + 0.008, z - 0.018), an(r + 0.01, z + 0.018), an(r, z + 0.018)], "MarFerro", caps=False)
    p.loft([an(0.139, 0.205), an(0.001, 0.206)], "MarVidro", caps=False)
    al = [Vector((0.02 + 0.165 * math.cos(a), 0.42 - 0.05 * math.sin(a), 0.27 + 0.13 * math.sin(a))) for a in [k * math.pi / 8 for k in range(9)]]
    for a, b in zip(al, al[1:]): p.cyl(a, b, 0.008, "MarFerro", n=6)
    p.done("Balde", 50, normals=False)

def barco():
    """Barco da viagem. Medidas em (x, y, z) da Unity: +z proa, -x terra, origem na linha do Ferry; a agua fica em y = +0,05.
    Meia boca e borda iguais as do GreyboxBuilder.Barco (HullHalfWidth, Sheer): a espuma e os testes usam as de la."""
    p = Peca(); P = lambda x, y, z: Vector((-x, -z, y)); Z0, Z1 = -2.6, 2.9; S = 26
    zz = lambda s: Z0 + (Z1 - Z0) * s; ss = lambda z: (z - Z0) / (Z1 - Z0)
    def half(s, y):
        w = 0.82 + 0.18 * s / 0.45 if s < 0.45 else max(0.0, math.cos((s - 0.45) / 0.55 * math.pi / 2)) ** 0.75
        k = min(1, max(0, (y + 0.45) / 0.6)); return w * (0.55 + 0.45 * k * k * (3 - 2 * k))
    keel = lambda s: -0.45 + 0.40 * (max(0, s - 0.6) / 0.4) ** 1.5
    sheer = lambda s: 0.62 + 0.38 * s ** 2.2
    st = [i / S for i in range(S + 1)]
    def quad(a, b, c, d, m, lado):   # lado: pra onde a face olha, em (x, y, z) da Unity
        q = [a, b, c, d]; n = (c - a).cross(d - b)
        p.add(q if n.dot(P(*lado)) >= 0 else q[::-1], [(0, 1, 2, 3)], m)
    def tubo(pts, r, m, n=8):
        ring = []
        for i, c in enumerate(pts):
            d = (pts[min(i + 1, len(pts) - 1)] - pts[max(i - 1, 0)]).normalized(); u = d.cross(Vector((0, 0, 1)) if abs(d.z) < 0.9 else Vector((1, 0, 0))).normalized(); v = d.cross(u)
            ring.append([c + (u * math.cos(a) + v * math.sin(a)) * r for a in [k * math.tau / n for k in range(n)]])
        p.loft(ring, m)
    # costado em tabuas sobrepostas: cada fiada nasce 2 cm pra fora da de cima
    hs = [0, 0.26, 0.5, 0.66, 0.82, 1.0]; cor = ["MarAzul", "MarAzul", "MarCreme", "MarCreme", "MarVinho"]
    H = lambda s, h: keel(s) + (sheer(s) - keel(s)) * h
    for sg in (-1, 1):
        for k in range(5):
            a = []
            for s in st:
                y0, y1 = H(s, hs[k]), H(s, hs[k + 1]); lap = 0.02 if k else 0.0
                x0 = 0.0 if k == 0 else half(s, y0) + lap
                a.append([P(sg * x0, y0, zz(s)), P(sg * (x0 + half(s, (y0 + y1) / 2) + 0.012) / 2 if k == 0 else sg * (half(s, (y0 + y1) / 2) + lap * 0.6), (y0 + y1) / 2 - (0.05 if k == 0 else 0), zz(s)), P(sg * half(s, y1), y1, zz(s))])
                if k: a[-1].insert(0, P(sg * half(s, y0), y0 + 0.002, zz(s)))
            vs = [v for r in a for v in r]; n = len(a[0]); fs = []
            for i in range(S):
                for j in range(n - 1):
                    q = (i * n + j, i * n + j + 1, (i + 1) * n + j + 1, (i + 1) * n + j); fs.append(q if sg < 0 else q[::-1])
            p.add(vs, fs, cor[k])
            # espelho de popa, na mesma cor das fiadas
            r = a[0]
            for j in range(n - 1): quad(r[j], P(0, r[j].z, Z0), P(0, r[j + 1].z, Z0), r[j + 1], cor[k], (0, 0, -1))
        # parede de dentro (o costado tem 5,5 cm) e cavernas
        inn = [(max(half(s, 0.31) - 0.055, 0), max(half(s, sheer(s)) - 0.055, 0), s) for s in st if half(s, 0.31) > 0.07]
        for (a0, a1, s0), (b0, b1, s1) in zip(inn, inn[1:]):
            quad(P(sg * a0, 0.31, zz(s0)), P(sg * b0, 0.31, zz(s1)), P(sg * b1, sheer(s1), zz(s1)), P(sg * a1, sheer(s0), zz(s0)), "MarCreme", (-sg, 0, 0))
        for z in (-2.25, -0.05, 0.3, 1.28):
            s = ss(z); p.cyl(P(sg * (half(s, 0.34) - 0.06), 0.33, z), P(sg * (half(s, sheer(s)) - 0.06), sheer(s) - 0.02, z), 0.03, "MarMadeira", n=8)
        # borda grossa por cima e friso de encosto por fora
        ring = [[P(sg * (half(s, sheer(s)) + 0.05), sheer(s) - 0.012, zz(s)), P(sg * (half(s, sheer(s)) + 0.05), sheer(s) + 0.022, zz(s)), P(sg * (half(s, sheer(s)) + 0.03), sheer(s) + 0.034, zz(s)),
                 P(sg * max(half(s, sheer(s)) - 0.07, 0), sheer(s) + 0.034, zz(s)), P(sg * max(half(s, sheer(s)) - 0.09, 0), sheer(s) + 0.02, zz(s)), P(sg * max(half(s, sheer(s)) - 0.09, 0), sheer(s) - 0.012, zz(s))] for s in st]
        p.loft(ring if sg < 0 else [r[::-1] for r in ring], "MarMadeira")
        tubo([P(sg * (half(s, H(s, 0.82)) + 0.018), H(s, 0.82), zz(s)) for s in st], 0.03, "MarEscura")
    # popa: parede de dentro, borda e fundo da passagem
    w = half(0, 0.6); p.box(P(0, 0.47, Z0 + 0.045), (2 * w - 0.04, 0.06, 0.32), "MarCreme", bevel=0); p.box(P(0, sheer(0) + 0.011, Z0 + 0.02), (2 * w + 0.1, 0.13, 0.046), "MarMadeira", bevel=0.012)
    # quilha, roda de proa e leme
    tubo([P(0, keel(s) - 0.03, zz(s)) for s in st] + [P(0, 0.15, Z1 + 0.01), P(0, 0.55, Z1 + 0.015), P(0, sheer(1) + 0.09, Z1 + 0.03)], 0.05, "MarEscura")
    p.ball(P(0, sheer(1) + 0.1, Z1 + 0.03), 0.06, "MarEscura", 12, 8)
    p.box(P(0, -0.02, Z0 - 0.17), (0.05, 0.3, 0.72), "MarEscura", bevel=0.015); p.box(P(0, 0.42, Z0 - 0.09), (0.07, 0.1, 0.34), "MarEscura", bevel=0.015)
    for y in (0.12, 0.42): p.box(P(0, y, Z0 - 0.06), (0.1, 0.14, 0.035), "MarFerro", bevel=0.008)
    # assoalho estanque: fecha o casco inteiro, de costado a costado e da popa a proa; as reguas vao por cima da calafetagem escura
    def piso(s0, s1, y, folga, m, passo, n=20):
        us = [s0 + (s1 - s0) * i / n for i in range(n + 1)]
        base = [(half(u, y(u)) - 0.005) for u in us]
        for i in range(n): quad(P(-base[i], y(us[i]) - 0.02, zz(us[i])), P(-base[i + 1], y(us[i + 1]) - 0.02, zz(us[i + 1])), P(base[i + 1], y(us[i + 1]) - 0.02, zz(us[i + 1])), P(base[i], y(us[i]) - 0.02, zz(us[i])), "MarEscura", (0, 1, 0))
        k = 0
        for k in range(-6, 7):
            x0, x1 = k * passo - passo / 2 + 0.006, k * passo + passo / 2 - 0.006; lim = [max(b - folga, 0) for b in base]
            for i in range(n):
                q = [max(-l, min(l, x)) for l, x in ((lim[i], x0), (lim[i + 1], x0), (lim[i + 1], x1), (lim[i], x1))]
                if q[3] - q[0] < 0.004 and q[2] - q[1] < 0.004: continue
                quad(P(q[0], y(us[i]), zz(us[i])), P(q[1], y(us[i + 1]), zz(us[i + 1])), P(q[2], y(us[i + 1]), zz(us[i + 1])), P(q[3], y(us[i]), zz(us[i])), m, (0, 1, 0))
    piso(0.0, 1.0, lambda s: 0.345, 0.05, "MarMadeira", 0.2)
    f0 = ss(1.55); topo = lambda s: sheer(s) - 0.03
    piso(f0, 0.995, topo, 0.07, "MarMadeira", 0.16, 12)
    a, b = half(f0, 0.34) - 0.05, half(f0, topo(f0)) - 0.05   # antepara: fecha o porao da proa
    quad(P(-a, 0.33, 1.55), P(-b, topo(f0), 1.55), P(b, topo(f0), 1.55), P(a, 0.33, 1.55), "MarCreme", (0, 0, -1)); p.box(P(0, topo(f0) + 0.01, 1.55), (2 * b + 0.04, 0.07, 0.05), "MarMadeira", bevel=0.012)
    p.box(P(0, 0.52, 1.535), (0.42, 0.03, 0.26), "MarMadeira", bevel=0.01); p.ball(P(0.15, 0.52, 1.505), 0.02, "MarOcre", 8, 6)
    p.box(P(0, topo(ss(1.95)) + 0.03, 1.95), (0.5, 0.42, 0.06), "MarCreme", bevel=0.02); p.box(P(0, topo(ss(1.95)) + 0.065, 1.95), (0.3, 0.05, 0.025), "MarMadeira", bevel=0.008)   # escotilha
    # cunhos de amarrar: proa e popa dos dois lados
    def cunho(x, y, z, ao_longo=True):
        for d in (-0.05, 0.05): p.cyl(P(x, y, z + d) if ao_longo else P(x + d, y, z), P(x, y + 0.06, z + d) if ao_longo else P(x + d, y + 0.06, z), 0.018, "MarFerro", n=8)
        tubo([P(x, y + 0.075, z - 0.14), P(x, y + 0.065, z - 0.06), P(x, y + 0.065, z + 0.06), P(x, y + 0.075, z + 0.14)] if ao_longo else [P(x - 0.14, y + 0.075, z), P(x, y + 0.065, z), P(x + 0.14, y + 0.075, z)], 0.02, "MarFerro")
    for z in (-2.3, 2.2):
        for sg in (-1, 1): cunho(sg * (half(ss(z), sheer(ss(z))) - 0.02), sheer(ss(z)) + 0.03, z)
    # entrada: degrau dos dois lados e o balaustre em que ela se segura
    for sg in (-1, 1):
        p.box(P(sg * 0.66, 0.45, 0.78), (0.36, 0.44, 0.22), "MarCreme", bevel=0.015); p.box(P(sg * 0.65, 0.555, 0.78), (0.4, 0.48, 0.03), "MarMadeira", bevel=0.01)
        s = ss(1.16); x = sg * (half(s, sheer(s)) - 0.02); y = sheer(s) + 0.03
        p.cyl(P(x, y - 0.02, 1.16), P(x, y + 0.03, 1.16), 0.045, "MarFerro", n=12); p.cyl(P(x, y, 1.16), P(x, 1.52, 1.16), 0.019, "MarFerro", n=10); p.ball(P(x, 1.54, 1.16), 0.034, "MarOcre", 12, 8)
    # posto de quem conduz: banco com almofada, painel, timao, manete e bussola
    for x in (-0.48, 0.48): p.box(P(x, 0.465, 0.5), (0.06, 0.3, 0.24), "MarEscura", bevel=0.012)
    p.box(P(0, 0.47, 0.5), (0.96, 0.05, 0.08), "MarEscura", bevel=0.01); p.box(P(0, 0.6, 0.5), (1.2, 0.36, 0.045), "MarMadeira", bevel=0.014); p.box(P(0, 0.63, 0.5), (0.98, 0.31, 0.03), "MarMostarda", bevel=0.013)
    p.box(P(0, 0.62, 1.29), (0.3, 0.2, 0.56), "MarCreme", bevel=0.03); p.box(P(0, 0.93, 1.27), (0.5, 0.26, 0.07), "MarMadeira", (0.35, 0, 0), 0.02)
    hx, hy, hz = 0, 1.0, 1.12; R = 28
    p.loft([[P(hx + math.cos(u) * (0.15 + 0.017 * math.cos(v)), hy + math.sin(u) * (0.15 + 0.017 * math.cos(v)), hz + 0.017 * math.sin(v)) for v in [k * math.tau / 8 for k in range(8)]] for u in [k * math.tau / R for k in range(R + 1)]], "MarMadeira", caps=False)
    for a in (0, 60, 120):
        d = Vector((math.cos(math.radians(a)), math.sin(math.radians(a)))); p.cyl(P(-d.x * 0.19, hy - d.y * 0.19, hz), P(d.x * 0.19, hy + d.y * 0.19, hz), 0.011, "MarMadeira", n=8)
        for q in (-1, 1): p.ball(P(q * d.x * 0.19, hy + q * d.y * 0.19, hz), 0.017, "MarMadeira", 8, 6)
    p.cyl(P(0, hy, hz - 0.03), P(0, hy, hz + 0.02), 0.04, "MarOcre", n=14); p.cyl(P(0, hy, hz), P(0, 0.94, 1.26), 0.022, "MarFerro", n=10)
    p.cyl(P(0.17, 0.94, 1.24), P(0.17, 1.07, 1.19), 0.011, "MarFerro", n=8); p.ball(P(0.17, 1.08, 1.185), 0.026, "MarVinho", 10, 8); p.ball(P(-0.17, 0.975, 1.26), 0.045, "MarVidro", 12, 8); p.cyl(P(-0.17, 0.95, 1.26), P(-0.17, 0.975, 1.26), 0.055, "MarOcre", n=14)
    # mastro na popa, com pe reforcado, e a descarga do motor
    p.box(P(0, 0.4, -2.2), (0.24, 0.24, 0.1), "MarEscura", bevel=0.02); p.cyl(P(0, 0.35, -2.2), P(0, 3.2, -2.2), 0.045, "MarMadeira", 0.03, 12); p.ball(P(0, 3.22, -2.2), 0.05, "MarOcre", 10, 8)
    p.cyl(P(0.42, 0.24, Z0 + 0.02), P(0.42, 0.24, Z0 - 0.07), 0.045, "MarFerro", n=14)
    p.done("Casco", 34, normals=False)

FEITOS = {"Veleiro": veleiro, "Traineira": traineira, "Balsa": balsa, "Gaivota": gaivota, "Golfinho": golfinho, "Cabine": cabine, "Covo": covo, "Pesca": pesca, "Barco": barco}
show = []
for nome, f in FEITOS.items():
    if SO and nome not in SO: continue
    before = set(bpy.data.objects); f(); obs = [o for o in bpy.data.objects if o not in before]
    bpy.ops.object.select_all(action="DESELECT"); [o.select_set(True) for o in obs]; bpy.context.view_layer.objects.active = obs[0]
    tris = sum(len(p.vertices) - 2 for o in obs for p in o.data.polygons); print(f"[mar] {nome}: {len(obs)} objetos, {tris} tris")
    bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, nome + ".fbx"), use_selection=True, axis_forward="-Z", axis_up="Y", bake_space_transform=True, apply_scale_options="FBX_SCALE_ALL", mesh_smooth_type="FACE", add_leaf_bones=False, bake_anim=False)
    for o in obs: o.name = nome + "_" + o.name   # libera Casco, Vela, Rabo... pro proximo modelo
    show.append(obs)
# previa: cada um numa vaga, escala parecida
xs = 0
for obs in show:
    pts = [o.matrix_world @ Vector(c) for o in obs for c in o.bound_box]; size = max(max(q[i] for q in pts) - min(q[i] for q in pts) for i in range(3)); k = 5 / size
    mx = Matrix.Translation(((show.index(obs) % 4) * 6.2, -(show.index(obs) // 4) * 8.5, 0)) @ Matrix.Rotation(math.radians(55), 4, "Z") @ Matrix.Scale(k, 4)
    for o in obs:
        if o.parent is None: o.matrix_world = mx @ o.matrix_world
sc = bpy.context.scene; cam = bpy.data.objects.new("c", bpy.data.cameras.new("c")); sc.collection.objects.link(cam); sc.camera = cam
cam.data.type = "ORTHO"; cam.data.ortho_scale = 27; d = Vector((0, -1, 0.75)).normalized(); cam.location = Vector((9.3, -3.2, 1.6)) + d * 40; cam.rotation_euler = (-d).to_track_quat("-Z", "Y").to_euler()
w = bpy.data.worlds.new("w"); w.color = (0.35, 0.55, 0.62); sc.world = w; sc.view_settings.view_transform = "Standard"; sc.render.engine = "BLENDER_WORKBENCH"; sc.display.shading.light = "STUDIO"; sc.display.shading.color_type = "MATERIAL"; sc.display.shading.show_cavity = True; sc.display.shading.show_backface_culling = True
sc.render.resolution_x, sc.render.resolution_y = 1700, 1000; sc.render.filepath = PREVIEW; bpy.ops.render.render(write_still=True)
