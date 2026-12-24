# Vida do mar do Ninho do Farol: veleiro, traineira, jangada, balsa, gaivota, golfinho e peixe.
#   blender --background --factory-startup --python mar_build.py -- <pasta_fbx> <previa.png>
# Proa/cabeca = -Y no Blender (+Z na Unity). O nome do material diz a cor: quem pinta e o GreyboxBuilder.Mar.cs.
import bpy, bmesh, math, os, sys
from mathutils import Vector, Matrix

OUT, PREVIEW = sys.argv[sys.argv.index("--") + 1:][:2]
os.makedirs(OUT, exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
HEX = {}   # so pra previa; a cor de verdade esta na Unity
def mat(name):
    m = bpy.data.materials.get(name)
    if m is None:
        m = bpy.data.materials.new(name)
        h = COLORS[name]; m.diffuse_color = (*[(int(h[i:i + 2], 16) / 255) ** 2.2 for i in (1, 3, 5)], 1)
    return m
COLORS = {"MarAzul": "#3F6FA3", "MarVinho": "#A8483F", "MarCreme": "#F1E8D6", "MarVerde": "#5E9C8C", "MarOcre": "#D9A441", "MarMadeira": "#A97B50",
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
    def box(s, c, d, m, rot=(0, 0, 0), bevel=0.0):
        mx = Matrix.Translation(c) @ Matrix.Rotation(rot[2], 4, "Z") @ Matrix.Rotation(rot[1], 4, "Y") @ Matrix.Rotation(rot[0], 4, "X") @ Matrix.Diagonal((*d, 1))
        s._prim(bmesh.ops.create_cube(s.bm, size=1), m, mx)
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
    for lado in (0, 0.012):
        vs = [[p.bm.verts.new(q + Vector((lado, 0, 0))) for q in row] for row in grid[:-1]]; tip = p.bm.verts.new(b + Vector((lado, 0, 0)))
        for i in range(N):
            for j in range(6):
                q = [vs[i][j], vs[i][j + 1], tip] if i == N - 1 else [vs[i][j], vs[i][j + 1], vs[i + 1][j + 1], vs[i + 1][j]]
                f = p.bm.faces.new(q[::-1] if lado else q); f.material_index = p.slot(cores[faixas[i]]); f.smooth = True

def veleiro():
    p = Peca(); dk, y, half = hull(p, 7.0, 2.1, 0.55, 0.62, 0.95, "MarAzul", "MarCreme", "MarVinho")
    p.box((0, 0.55, dk(0.4) + 0.24), (1.15, 1.9, 0.5), "MarCreme"); p.box((0, 0.55, dk(0.4) + 0.52), (1.3, 2.05, 0.08), "MarMadeira")
    for sx in (-1, 1):
        for yy in (0.0, 0.6, 1.1): p.box((sx * 0.59, yy, dk(0.4) + 0.28), (0.03, 0.3, 0.2), "MarVidro")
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
    p.box((0, -0.16, c + 1.2), (1.45, 0.04, 0.55), "MarVidro")
    for sx in (-1, 1):
        for yy in (0.35, 1.15): p.box((sx * 0.885, yy, c + 1.2), (0.04, 0.55, 0.5), "MarVidro")
        p.box((sx * 0.885, 1.8, c + 0.8), (0.04, 0.5, 1.3), "MarMadeira")
    p.cyl((0, -0.75, c), (0, -0.75, c + 4.6), 0.08, "MarEscura", 0.05); p.cyl((0, -0.75, c + 1.9), (0, 3.9, c + 3.3), 0.055, "MarEscura")
    p.cyl((0, -0.75, c + 4.4), (0, 3.8, c + 3.27), 0.012, "MarFerro", n=4); p.cyl((0, -0.75, c + 4.4), (0, -4.3, 1.95), 0.012, "MarFerro", n=4)
    p.cyl((0.35, 1.4, c + 1.8), (0.35, 1.45, c + 2.6), 0.13, "MarFerro", 0.11)
    for i, (x, yy, r) in enumerate(((-0.55, 3.1, 0.42), (0.2, 3.3, 0.5), (0.65, 2.8, 0.34), (-0.05, 2.85, 0.45))): p.ball((x, yy, dk(0.12) + 0.22), (r, r * 0.9, 0.3), "MarRede", 10, 6)
    for x, yy in ((-0.8, 3.5), (0.95, 3.3), (0.35, 2.55), (-0.3, 3.75)): p.ball((x, yy, dk(0.1) + 0.45), 0.13, "MarBoia", 8, 6)
    for sx in (-1, 1):
        for u in (0.3, 0.5, 0.68):
            w = half(u, 0.9) + 0.06; yy = y(u); m = Matrix.Translation((sx * w, yy, 0.55))
            p.cyl((sx * w, yy, 0.32), (sx * (w + 0.13), yy, 0.32), 0.2, "MarPreto", n=12); p.cyl((sx * w, yy, 0.5), (sx * w, yy, 1.0), 0.015, "MarFerro", n=4)
    p.box((0.4, -2.2, dk(0.75) + 0.2), (0.55, 0.45, 0.4), "MarMadeira", (0, 0, 0.3)); p.box((-0.35, -2.0, dk(0.72) + 0.17), (0.45, 0.4, 0.34), "MarOcre", (0, 0, -0.2))
    p.done("Casco", normals=False)

def jangada():
    p = Peca()
    for i in range(6):
        x = (i - 2.5) * 0.3; l = 2.75 - abs(i - 2.5) * 0.12
        p.cyl((x, l, 0.1), (x, -l + 0.7, 0.1), 0.155, "MarMadeira"); p.cyl((x, -l + 0.7, 0.1), (x * 0.9, -l, 0.24), 0.155, "MarMadeira", 0.09)
    for yy in (-1.7, 0.1, 1.9): p.box((0, yy, 0.28), (1.85, 0.14, 0.08), "MarEscura")
    p.box((0, 1.55, 0.62), (1.0, 0.4, 0.07), "MarOcre")
    for sx in (-0.4, 0.4): p.cyl((sx, 1.55, 0.28), (sx, 1.55, 0.6), 0.04, "MarEscura", n=6)
    p.cyl((0, -0.9, 0.2), (0, -1.05, 5.6), 0.07, "MarEscura", 0.03); p.box((0, -0.9, 0.42), (0.9, 0.22, 0.1), "MarEscura")
    p.cyl((0, 2.9, 0.1), (0.15, 2.0, 0.95), 0.035, "MarEscura"); p.ball((0.45, 0.7, 0.45), (0.24, 0.24, 0.2), "MarRede", 10, 6)
    p.cyl((-0.5, 0.8, 0.28), (-0.5, 0.8, 0.62), 0.2, "MarOcre", 0.23, 12); p.done("Casco", normals=False)
    v = Peca(); v.cyl((0, -0.9, 0.95), (0, 2.35, 1.75), 0.04, "MarEscura"); vela(v, (0.02, -0.92, 0.95), (0.02, -1.05, 5.5), (0.02, 2.3, 1.75), 0.5, [0, 0, 0, 1, 1, 0, 0, 0, 0], ["MarVela", "MarOcre"])
    v.done("Vela", normals=False, pivot=(0, -0.95, 0))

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

def gaivota():
    p = Peca(); O = [(0.0, 0.40, 0.03), (0.075, 0.28, 0.03), (0.13, 0.1, 0.0), (0.145, -0.05, 0.0), (0.12, -0.2, 0.03), (0.085, -0.3, 0.075), (0.098, -0.38, 0.1), (0.075, -0.46, 0.1), (0.02, -0.51, 0.09)]
    rings = [[(r * math.cos(a) , yy, zz + r * 0.92 * math.sin(a)) for a in [k * math.tau / 10 for k in range(10)]] for r, yy, zz in O]
    p.loft(rings, "MarGaivota", caps=False)
    p.loft([[(0.028 * math.cos(a), -0.49, 0.085 + 0.024 * math.sin(a)) for a in [k * math.tau / 6 for k in range(6)]], [(0.012 * math.cos(a), -0.62, 0.065 + 0.012 * math.sin(a)) for a in [k * math.tau / 6 for k in range(6)]]], "MarBico")
    for sx in (-1, 1): p.ball((sx * 0.082, -0.415, 0.125), 0.016, "MarPreto", 8, 6)
    p.add([(-0.05, 0.26, 0.05), (0.05, 0.26, 0.05), (0.13, 0.54, 0.045), (0.0, 0.5, 0.05), (-0.13, 0.54, 0.045)], [(0, 1, 2, 3, 4)], "MarGaivota"); p.add([(-0.05, 0.26, 0.04), (0.05, 0.26, 0.04), (0.13, 0.54, 0.035), (0.0, 0.5, 0.04), (-0.13, 0.54, 0.035)], [(4, 3, 2, 1, 0)], "MarAsa")
    corpo = p.done("Corpo", 60)
    pt = Peca()
    for sx in (-1, 1): pt.cyl((sx * 0.05, 0.02, -0.1), (sx * 0.05, 0.0, -0.27), 0.011, "MarBico", n=6); pt.box((sx * 0.05, -0.035, -0.272), (0.06, 0.09, 0.012), "MarBico")
    pt.done("Patas")
    for sx, nome in ((1, "Asa.L"), (-1, "Asa.R")):   # duas partes: braco e mao, cada uma com seu pivo
        def panel(q, x0, x1, c0, c1, m, y0, y1, nm, piv, tip=None):
            V = lambda x, yy, z: (sx * x, yy, z)
            top = [V(x0, y0 - c0 / 2, 0.075), V(x1, y1 - c1 / 2, 0.075), V(x1, y1 + c1 / 2, 0.066), V(x0, y0 + c0 / 2, 0.062)]; bot = [(a, b, z - 0.022) for a, b, z in top]
            q.add(top + bot, [(0, 1, 2, 3), (7, 6, 5, 4), (0, 4, 5, 1), (1, 5, 6, 2), (2, 6, 7, 3), (3, 7, 4, 0)], m)
            if tip: e = [V(x1, y1 - c1 / 2, 0.076), V(tip, y1 + 0.13, 0.07), V(x1, y1 + c1 / 2, 0.067)]; q.add(e + [(a, b, z - 0.02) for a, b, z in e], [(0, 1, 2), (5, 4, 3), (0, 3, 4, 1), (1, 4, 5, 2)], "MarPreto")
            return q.done(nm, 30, piv)
        a = panel(Peca(), 0.06, 0.48, 0.24, 0.21, "MarAsa", -0.04, -0.11, nome, (sx * 0.08, -0.04, 0.07))
        b = panel(Peca(), 0.47, 0.80, 0.21, 0.12, "MarAsa", -0.11, 0.0, nome.replace("Asa", "Mao"), (sx * 0.47, -0.11, 0.07), 1.02)
        b.parent = a; b.matrix_parent_inverse = a.matrix_world.inverted() if False else Matrix.Translation(-a.location)

def bicho_mar(nome, L, perfil, cima, baixo, dorsal, rabo, nad):
    """Corpo em aneis (posicao, raio, altura); barriga clara; dorsal e nadadeiras em cunha; rabo separado pra bater."""
    p = Peca(); n = 14; angs = [k * math.tau / n + math.pi / n for k in range(n)]
    ms = [baixo if math.sin(a + math.pi / n) < -0.35 else cima for a in angs]
    p.loft([[(r * math.cos(a) * 0.86, (u - 0.5) * L, zz + r * math.sin(a)) for a in angs] for u, r, zz in perfil], cima, caps=False, mats=ms)
    def cunha(q, pts, m, esp):   # pts no plano, engrossa em volta
        c = sum((Vector(a) for a in pts), Vector()) / len(pts); nn = (Vector(pts[1]) - Vector(pts[0])).cross(Vector(pts[-1]) - Vector(pts[0])).normalized() * esp; k = len(pts)
        q.add([Vector(a) + nn * (1 if i < 2 else 0.3) for i, a in enumerate(pts)] + [Vector(a) - nn * (1 if i < 2 else 0.3) for i, a in enumerate(pts)],
              [tuple(range(k)), tuple(range(2 * k - 1, k - 1, -1))] + [(i, i + k, (i + 1) % k + k, (i + 1) % k) for i in range(k)], m)
    cunha(p, dorsal, cima, 0.02 * L)
    for sx in (-1, 1): cunha(p, [(sx * a, b, c) for a, b, c in nad], cima, 0.012 * L)
    ey, ez, er = {"Golfinho": (-0.33, 0.045, 0.012), "Peixe": (-0.36, 0.03, 0.022)}[nome]; rr = min(perfil, key=lambda q: abs(q[0] - 0.5 - ey))
    for sx in (-1, 1): p.ball((sx * rr[1] * 0.84, ey * L, rr[2] + ez * L * 0.4), er * L, "MarPreto", 8, 6)
    p.done("Corpo", 50)
    r = Peca(); [cunha(r, q, cima, 0.012 * L) for q in rabo]; r.done("Rabo", 50, (0, 0.46 * L, perfil[-2][2]))

def golfinho():
    L = 2.4; pf = [(0.0, 0.01, -0.02), (0.02, 0.05, -0.02), (0.07, 0.065, -0.015), (0.09, 0.14, 0.03), (0.16, 0.22, 0.05), (0.3, 0.285, 0.05), (0.45, 0.285, 0.05), (0.62, 0.22, 0.06), (0.78, 0.13, 0.07), (0.9, 0.065, 0.07), (0.97, 0.035, 0.07), (1.0, 0.005, 0.07)]
    bicho_mar("Golfinho", L, pf, "MarGolfinho", "MarBarriga", [(0, -0.12, 0.3), (0, 0.3, 0.26), (0, 0.42, 0.62)],
              [[(0, 1.05, 0.07), (0, 1.22, 0.07), (s * 0.42, 1.42, 0.07), (s * 0.3, 1.22, 0.07)][:: s] for s in (1, -1)], [(0.16, -0.5, -0.08), (0.18, -0.22, -0.1), (0.5, -0.08, -0.3)])
def peixe():
    L = 0.55; pf = [(0.0, 0.008, 0), (0.06, 0.035, 0), (0.2, 0.075, 0), (0.42, 0.092, 0), (0.65, 0.065, 0), (0.85, 0.028, 0), (0.95, 0.018, 0), (1.0, 0.003, 0)]
    bicho_mar("Peixe", L, pf, "MarPeixe", "MarBarriga", [(0, -0.05, 0.08), (0, 0.11, 0.06), (0, 0.08, 0.15)], [[(0, 0.24, 0), (0, 0.36, 0.12), (0, 0.31, 0), (0, 0.36, -0.12)]], [(0.05, -0.1, -0.03), (0.05, -0.03, -0.04), (0.13, 0.0, -0.07)])

FEITOS = {"Veleiro": veleiro, "Traineira": traineira, "Jangada": jangada, "Balsa": balsa, "Gaivota": gaivota, "Golfinho": golfinho, "Peixe": peixe}
show = []
for nome, f in FEITOS.items():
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
sc.render.engine = "BLENDER_WORKBENCH"; sc.display.shading.light = "STUDIO"; sc.display.shading.color_type = "MATERIAL"; sc.display.shading.show_cavity = True; sc.display.shading.show_backface_culling = True
sc.render.resolution_x, sc.render.resolution_y = 1700, 1000; sc.render.filepath = PREVIEW; bpy.ops.render.render(write_still=True)
