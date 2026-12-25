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
          "MarGaivota": "#F7F4EC", "MarAsa": "#A9B4BE", "MarPreto": "#2E2C33", "MarBico": "#EBA33C", "MarGolfinho": "#6E8CA3", "MarBarriga": "#DCE6EA", "MarPeixe": "#8FB7C4", "MarGolfinhoDorso": "#53697D"}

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
            out.append(tuple(max(0.002, v) if q == 1 and len(b) == 3 else v for q, v in enumerate(0.5 * (2 * b[n] + (c[n] - a[n]) * t + (2 * a[n] - 5 * b[n] + 4 * c[n] - d[n]) * t * t + (3 * b[n] - a[n] - 3 * c[n] + d[n]) * t ** 3) for n in range(len(b)))))
    return out + [perfil[-1]]

def armar(ossos, partes, nome="Corpo"):
    """Junta as partes numa malha so com esqueleto. ossos: nome -> (cabeca, pai); partes: (objeto, f(v) -> {osso: peso})."""
    for ob, f in partes:
        for v in ob.data.vertices:
            for o, w in f(v.co).items():
                if w > 0.001: (ob.vertex_groups.get(o) or ob.vertex_groups.new(name=o)).add([v.index], w, "REPLACE")
    bpy.ops.object.select_all(action="DESELECT"); [ob.select_set(True) for ob, _ in partes]; bpy.context.view_layer.objects.active = partes[0][0]; bpy.ops.object.join()
    corpo = bpy.context.view_layer.objects.active; corpo.name = nome
    ad = bpy.data.armatures.new("Esqueleto"); arm = bpy.data.objects.new("Esqueleto", ad); bpy.context.collection.objects.link(arm)
    bpy.ops.object.select_all(action="DESELECT"); arm.select_set(True); bpy.context.view_layer.objects.active = arm; bpy.ops.object.mode_set(mode="EDIT")
    for n, (h, pai) in ossos.items():
        e = ad.edit_bones.new(n); e.head = h; e.tail = Vector(h) + Vector((0, 0.08, 0)); e.parent = ad.edit_bones[pai] if pai else None
    bpy.ops.object.mode_set(mode="OBJECT"); corpo.parent = arm; corpo.modifiers.new("e", "ARMATURE").object = arm

def cadeia(pontos):
    """Peso macio ao longo do corpo: pontos = [(y do osso, osso)], do nariz pro rabo; no meio do caminho os dois dividem."""
    def f(v):
        y = v.y
        if y <= pontos[0][0]: return {pontos[0][1]: 1}
        for (a, oa), (b, ob) in zip(pontos, pontos[1:]):
            if y <= b: u = (y - a) / (b - a); u = u * u * (3 - 2 * u); return {oa: 1 - u, ob: u}
        return {pontos[-1][1]: 1}
    return f

def corpo_em_aneis(p, perfil, limites, cores, partes=(4, 6, 4)):
    """perfil: (y, meia largura, topo, barriga) em metros. limites(y) -> angulos (0 = dorso, 180 = barriga) onde a cor troca:
    a malha passa em cima da divisa, entao ela sai lisa. cores = (dorso, lado, barriga)."""
    vs = []; mats = []
    for y, w, t, b in perfil:
        A, B = limites(y); meio = [A * k / partes[0] for k in range(partes[0])] + [A + (B - A) * k / partes[1] for k in range(partes[1])] + [B + (180 - B) * k / partes[2] for k in range(partes[2])]
        ang = meio + [180] + [360 - a for a in reversed(meio[1:])]
        vs.append([p.bm.verts.new((w * math.sin(math.radians(a)), y, (t + b) / 2 + (t - b) / 2 * math.cos(math.radians(a)))) for a in ang])
    lado = [cores[0]] * partes[0] + [cores[1]] * partes[1] + [cores[2]] * partes[2]; mats = lado + lado[::-1]; n = len(mats)
    for i in range(len(vs) - 1):
        for j in range(n):
            f = p.bm.faces.new([vs[i][j], vs[i][(j + 1) % n], vs[i + 1][(j + 1) % n], vs[i + 1][j]]); f.smooth = True; f.material_index = p.slot(mats[j])
    for r in (vs[0], vs[-1]): f = p.bm.faces.new(r); f.material_index = p.slot(cores[1]); f.smooth = True

def pena(p, a, b, w, m, cima=(0, 0, 1), g=0.006, ponta=None, corte=0.62):
    """Pena: lamina fina de a ate b, ponta redonda. ponta = material do fim da pena (a partir de corte)."""
    a, b = Vector(a), Vector(b); d = b - a; lado = d.cross(Vector(cima)).normalized(); up = lado.cross(d).normalized()
    def sec(u):
        k = (0.55 + 0.45 * min(1, u / 0.3)) * (1 if u < 0.72 else math.sqrt(max(0.004, 1 - ((u - 0.72) / 0.28) ** 2)))
        c = a + d * u + up * (0.02 * math.sin(math.pi * u)) * d.length
        return [c + lado * (w / 2 * k * math.cos(t)) + up * (g / 2 * math.sin(t)) for t in [q * math.tau / 6 for q in range(6)]]
    us = [0, 0.3, corte, 0.72, 0.88, 0.97, 1.0] if ponta else [0, 0.35, 0.72, 0.9, 1.0]
    if ponta:
        i = us.index(corte); p.loft([sec(u) for u in us[:i + 1]], m, caps=False); p.loft([sec(u) for u in us[i:]], ponta)
    else: p.loft([sec(u) for u in us], m)

def gaivota():
    """Gaivota com esqueleto: pescoco, bico que abre, rabo em leque, asas de braco/mao/ponta com penas soltas, pernas e pes de membrana."""
    partes = []
    p = Peca()
    # peito cheio, dorso cinza que termina no meio do lado, pescoco curto e cabeca redonda numa superficie so
    per = lisa([(0.40, 0.018, 0.058, 0.03), (0.3, 0.062, 0.088, -0.022), (0.14, 0.116, 0.118, -0.095), (-0.04, 0.14, 0.136, -0.142), (-0.18, 0.126, 0.146, -0.13), (-0.275, 0.092, 0.158, -0.068), (-0.33, 0.076, 0.178, -0.002), (-0.39, 0.081, 0.196, 0.026), (-0.45, 0.074, 0.19, 0.03), (-0.495, 0.049, 0.158, 0.046), (-0.515, 0.022, 0.128, 0.068)], 3)
    corpo_em_aneis(p, per, lambda y: (max(3, 56 * (1 - ((y - 0.05) / 0.27) ** 2)), 120), ("MarAsa", "MarGaivota", "MarGaivota"), (3, 4, 4))
    partes.append((p.done("tronco", 60), cadeia([(-0.42, "Cabeca"), (-0.33, "Pescoco"), (-0.2, "Corpo"), (0.24, "Corpo"), (0.36, "Rabo")])))
    q = Peca()
    for sx in (-1, 1):
        q.ball((sx * 0.066, -0.447, 0.128), (0.012, 0.017, 0.017), "MarOcre", 12, 8); q.ball((sx * 0.0735, -0.449, 0.128), (0.0085, 0.0125, 0.0125), "MarPreto", 12, 8); q.ball((sx * 0.081, -0.4545, 0.1335), 0.0036, "MarVela", 8, 6)
    # bico de cima com gancho e narina
    q.loft([[(w * math.cos(a), y, z + h * math.sin(a)) for a in [k * math.tau / 12 for k in range(12)]] for y, w, h, z in lisa([(-0.495, 0.026, 0.021, 0.104), (-0.55, 0.019, 0.017, 0.1), (-0.605, 0.014, 0.014, 0.096), (-0.64, 0.0095, 0.012, 0.087), (-0.652, 0.004, 0.006, 0.076)], 3)], "MarBico")
    for sx in (-1, 1): q.ball((sx * 0.0165, -0.555, 0.108), (0.003, 0.009, 0.003), "MarEscura", 6, 4)
    partes.append((q.done("rosto", 60), lambda v: {"Cabeca": 1}))
    q = Peca(); q.loft([[(w * math.cos(a), y, z + h * math.sin(a)) for a in [k * math.tau / 10 for k in range(10)]] for y, w, h, z in ((-0.49, 0.022, 0.011, 0.083), (-0.55, 0.0165, 0.01, 0.08), (-0.6, 0.012, 0.0095, 0.077), (-0.628, 0.0055, 0.005, 0.078))], "MarBico")
    q.ball((0, -0.607, 0.071), (0.0105, 0.012, 0.007), "MarVinho", 10, 6)   # pinta vermelha
    partes.append((q.done("bico", 60), lambda v: {"Bico": 1}))
    # rabo: sete penas em leque
    q = Peca()
    for k in (3, -3, 2, -2, 1, -1, 0): a = math.radians(k * 8.5); q_a = Vector((k * 0.011, 0.27, 0.045 - abs(k) * 0.004)); pena(q, q_a, q_a + Vector((math.sin(a), math.cos(a), -0.1)) * 0.27, 0.085, "MarGaivota", g=0.008)
    partes.append((q.done("rabo", 60), lambda v: {"Rabo": 1}))
    # pernas: calcao de penas, canela, tres dedos com membrana e o de tras
    for sx, lado in ((1, "L"), (-1, "R")):
        q = Peca(); x = sx * 0.055
        q.loft([[(x + r * math.cos(a), y + r * math.sin(a), z) for a in [k * math.tau / 10 for k in range(10)]] for z, r, y in ((-0.05, 0.04, 0.03), (-0.115, 0.04, 0.03), (-0.155, 0.024, 0.026), (-0.17, 0.011, 0.024))], "MarGaivota")
        partes.append((q.done("coxa" + lado, 60), lambda v, l=lado: {"Perna." + l: 1}))
        q = Peca(); q.cyl((x, 0.024, -0.15), (x, 0.0, -0.262), 0.0095, "MarBico", 0.0085, 8); q.ball((x, 0.0, -0.262), 0.0125, "MarBico", 8, 6)
        partes.append((q.done("canela" + lado, 60), lambda v, l=lado: {"Perna." + l: 1}))
        q = Peca(); dedos = [Vector((x + sx * d, -yy, -0.27)) for d, yy in ((-0.052, 0.082), (0.0, 0.105), (0.056, 0.078))]; c = Vector((x, 0.002, -0.266))
        for d in dedos: q.cyl(c, d, 0.0085, "MarBico", 0.005, 6); q.ball(d, 0.0058, "MarEscura", 6, 4)
        for d0, d1 in zip(dedos, dedos[1:]):
            m = (d0 + d1) / 2 * 0.88 + c * 0.12; q.add([c, d0, m, d1], [(0, 1, 2), (0, 2, 3)], "MarBico"); q.add([v + Vector((0, 0, 0.003)) for v in (c, d0, m, d1)], [(2, 1, 0), (3, 2, 0)], "MarBico")
        q.cyl(c, (x, 0.03, -0.268), 0.006, "MarBico", 0.003, 6)
        partes.append((q.done("pe" + lado, 60, normals=False), lambda v, l=lado: {"Pe." + l: 1}))
        # asa: cobertura curva (ombro, cotovelo, punho) por cima; secundarias no fio de tras; primarias saindo da mao
        q = Peca()
        q.lamina([((sx * xx, y, z), c, g) for xx, y, z, c, g in lisa([(0.03, -0.03, 0.082, 0.22, 0.05), (0.16, -0.06, 0.098, 0.2, 0.042), (0.3, -0.1, 0.104, 0.175, 0.034), (0.42, -0.135, 0.098, 0.155, 0.028), (0.52, -0.135, 0.09, 0.13, 0.024), (0.64, -0.105, 0.082, 0.095, 0.018), (0.74, -0.07, 0.076, 0.055, 0.011), (0.79, -0.05, 0.073, 0.012, 0.004)], 2)], "MarAsa", (0, 0, 1), 12)
        for k in range(8):   # secundarias: ponta branca, formam a faixa clara de tras
            u = k / 7; xx = 0.07 + 0.37 * u; y0 = 0.02 - 0.09 * u
            pena(q, (sx * xx, y0 - 0.07, 0.088 + 0.012 * math.sin(u * 3)), (sx * (xx + 0.012 + 0.03 * u), y0 + 0.21 - 0.02 * u, 0.066), 0.092, "MarAsa", ponta="MarGaivota", corte=0.72)
        for k in range(8):   # primarias: abrem em leque, as de fora mais compridas, ponta preta com pinta branca
            u = k / 7; ang = math.radians(86 - 74 * u); base = Vector((sx * (0.47 + 0.29 * u), -0.125 + 0.05 * u, 0.082 - 0.006 * u)); L = 0.25 + 0.03 * u + 0.04 * math.sin(u * math.pi)
            fim = base + Vector((sx * math.cos(ang), math.sin(ang), -0.05)) * L
            pena(q, base, fim, 0.074 - 0.018 * u, "MarAsa", ponta="MarPreto", corte=0.66 - 0.24 * u, g=0.005)
            if k > 4: q.ball(base.lerp(fim, 0.93) + Vector((0, 0, 0.0035)), (0.011, 0.011, 0.003), "MarGaivota", 8, 4)
        def peso(v, l=lado):
            x = abs(v.x); s = lambda a, b: (lambda t: t * t * (3 - 2 * t))(max(0, min(1, (x - a) / (b - a))))
            c, m, t = 1 - s(0.03, 0.11), s(0.4, 0.52), s(0.66, 0.8)
            return {"Corpo": c, "Asa." + l: (1 - c) * (1 - m), "Mao." + l: m * (1 - t), "Ponta." + l: m * t}
        partes.append((q.done("asa" + lado, 60), peso))
    o = {"Corpo": ((0, 0, 0.02), None), "Pescoco": ((0, -0.26, 0.06), "Corpo"), "Cabeca": ((0, -0.38, 0.1), "Pescoco"), "Bico": ((0, -0.5, 0.088), "Cabeca"), "Boca": ((0, -0.615, 0.084), "Cabeca"), "Rabo": ((0, 0.29, 0.045), "Corpo")}
    for sx, l in ((1, "L"), (-1, "R")):
        o["Asa." + l] = ((sx * 0.07, -0.05, 0.085), "Corpo"); o["Mao." + l] = ((sx * 0.46, -0.11, 0.092), "Asa." + l); o["Ponta." + l] = ((sx * 0.72, -0.06, 0.077), "Mao." + l)
        o["Perna." + l] = ((sx * 0.055, 0.03, -0.09), "Corpo"); o["Pe." + l] = ((sx * 0.055, 0.0, -0.262), "Perna." + l)
    armar(o, partes)

def peixinho():
    """Peixe pequeno que a gaivota pega. Origem no meio do corpo; o rabo tem pivo."""
    p = Peca(); corpo_em_aneis(p, lisa([(-0.1, 0.004, 0.004, -0.004), (-0.085, 0.011, 0.014, -0.013), (-0.045, 0.019, 0.029, -0.028), (0.0, 0.019, 0.031, -0.031), (0.05, 0.011, 0.017, -0.017), (0.085, 0.004, 0.007, -0.007)], 2), lambda y: (50, 95), ("MarPeixe", "MarPeixe", "MarBarriga"), (2, 2, 3))
    for sx in (-1, 1): p.ball((sx * 0.013, -0.072, 0.006), 0.0055, "MarPreto", 8, 6)
    p.lamina([((0, 0.0, 0.026), 0.06, 0.004), ((0, 0.015, 0.045), 0.03, 0.003), ((0, 0.022, 0.052), 0.006, 0.002)], "MarPeixe", (1, 0, 0), 8); p.done("Corpo", 60)
    q = Peca()
    for sg in (-1, 1): q.lamina([((0, 0.082, 0.0), 0.02, 0.005), ((0, 0.1, sg * 0.02), 0.028, 0.004), ((0, 0.122, sg * 0.042), 0.01, 0.002)], "MarPeixe", (1, 0, 0), 8)
    q.done("Rabo", 60, (0, 0.08, 0))

def golfinho():
    """Golfinho nariz-de-garrafa com esqueleto: a cauda bate de cima pra baixo e o corpo inteiro acompanha."""
    partes = []; p = Peca()
    # y, meia largura, dorso, barriga: bico curto, testa redonda, peito cheio, pedunculo fino de lado e alto
    per = lisa([(-1.2, 0.014, -0.028, -0.058), (-1.175, 0.034, -0.006, -0.08), (-1.1, 0.048, 0.008, -0.095), (-1.03, 0.062, 0.026, -0.112), (-0.985, 0.1, 0.122, -0.132), (-0.9, 0.15, 0.206, -0.162), (-0.74, 0.2, 0.258, -0.2), (-0.5, 0.236, 0.29, -0.236), (-0.2, 0.248, 0.306, -0.25), (0.1, 0.226, 0.296, -0.212), (0.4, 0.172, 0.262, -0.138), (0.7, 0.104, 0.208, -0.052), (0.92, 0.054, 0.158, 0.0), (1.08, 0.032, 0.118, 0.034), (1.16, 0.022, 0.094, 0.052)], 3)
    # manto escuro que desce atras da dorsal; barriga clara que sobe no peito e some no rabo
    lim = lambda y: (50 + 24 * math.exp(-((y - 0.15) / 0.3) ** 2) - 22 * max(0, min(1, (-y - 0.7) / 0.35)), min(177, 118 + 52 * max(0, y - 0.1) / 0.7 - 10 * math.exp(-((y + 0.65) / 0.35) ** 2)))
    corpo_em_aneis(p, per, lim, ("MarGolfinhoDorso", "MarGolfinho", "MarBarriga"), (4, 5, 4))
    esp = cadeia([(-0.95, "Cabeca"), (-0.6, "Corpo"), (0.0, "Corpo"), (0.38, "Meio"), (0.72, "Tras"), (1.0, "Pedunculo"), (1.12, "Rabo")])
    partes.append((p.done("tronco", 70), esp))
    q = Peca()
    for sx in (-1, 1):
        # olho pequeno, com palpebra escura, brilho; boca que sorri ate embaixo dele
        q.ball((sx * 0.139, -0.862, -0.022), (0.013, 0.03, 0.022), "MarGolfinhoDorso", 12, 8); q.ball((sx * 0.147, -0.864, -0.02), (0.0125, 0.017, 0.0155), "MarPreto", 12, 8); q.ball((sx * 0.1575, -0.8705, -0.0135), 0.0042, "MarVela", 8, 6)
        boca = lisa([(-1.192, sx * 0.02, -0.045, 0), (-1.13, sx * 0.0455, -0.052, 0), (-1.04, sx * 0.0635, -0.058, 0), (-0.985, sx * 0.0965, -0.064, 0), (-0.93, sx * 0.131, -0.052, 0)], 3)
        for a, b in zip(boca, boca[1:]): q.cyl((a[1], a[0], a[2]), (b[1], b[0], b[2]), 0.0045, "MarGolfinhoDorso", n=6)
    q.ball((0, -0.86, 0.218), (0.02, 0.012, 0.004), "MarPreto", 10, 6)   # respiradouro
    partes.append((q.done("rosto", 60), lambda v: {"Cabeca": 1}))
    # dorsal em foice, macia na raiz
    q = Peca(); q.lamina([((0, y, z), c, g) for y, z, c, g in lisa([(0.02, 0.255, 0.5, 0.085), (0.075, 0.34, 0.37, 0.058), (0.145, 0.43, 0.255, 0.04), (0.225, 0.505, 0.15, 0.026), (0.295, 0.55, 0.066, 0.014), (0.335, 0.566, 0.01, 0.004)], 3)], "MarGolfinhoDorso", (1, 0, 0), 16)
    partes.append((q.done("dorsal", 70), esp))
    for sx, l in ((1, "L"), (-1, "R")):
        q = Peca(); q.lamina([((sx * x, y, z), c, g) for x, y, z, c, g in lisa([(0.15, -0.5, -0.12, 0.22, 0.07), (0.25, -0.455, -0.185, 0.215, 0.052), (0.35, -0.375, -0.24, 0.165, 0.036), (0.435, -0.27, -0.282, 0.09, 0.02), (0.475, -0.2, -0.3, 0.012, 0.005)], 3)], "MarGolfinhoDorso", (0.5 * sx, 0, 0.86), 14)
        partes.append((q.done("peito" + l, 70), lambda v, l=l: (lambda t: {"Corpo": 1 - t, "Peito." + l: t})(max(0, min(1, (abs(v.x) - 0.16) / 0.08)))))
        # lobo da cauda: deitado, fio de tras concavo, corte no meio
        q = Peca(); q.lamina([((sx * x, y, z), c, g) for x, y, z, c, g in lisa([(0.0, 1.13, 0.075, 0.2, 0.06), (0.07, 1.155, 0.075, 0.23, 0.05), (0.17, 1.2, 0.075, 0.2, 0.036), (0.28, 1.27, 0.075, 0.135, 0.022), (0.365, 1.345, 0.075, 0.066, 0.012), (0.41, 1.4, 0.075, 0.01, 0.004)], 3)], "MarGolfinhoDorso", (0, 0, 1), 14)
        partes.append((q.done("cauda" + l, 70), lambda v: {"Rabo": 1}))
    armar({"Corpo": ((0, -0.3, 0.03), None), "Cabeca": ((0, -0.78, 0.03), "Corpo"), "Meio": ((0, 0.2, 0.05), "Corpo"), "Tras": ((0, 0.56, 0.07), "Meio"), "Pedunculo": ((0, 0.86, 0.08), "Tras"), "Rabo": ((0, 1.09, 0.076), "Pedunculo"),
           "Peito.L": ((0.17, -0.48, -0.13), "Corpo"), "Peito.R": ((-0.17, -0.48, -0.13), "Corpo")}, partes)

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

FEITOS = {"Veleiro": veleiro, "Traineira": traineira, "Balsa": balsa, "Gaivota": gaivota, "Golfinho": golfinho, "Peixinho": peixinho, "Cabine": cabine, "Covo": covo, "Pesca": pesca, "Barco": barco}
show = []
for nome, f in FEITOS.items():
    if SO and nome not in SO: continue
    before = set(bpy.data.objects); f(); obs = [o for o in bpy.data.objects if o not in before]
    bpy.ops.object.select_all(action="DESELECT"); [o.select_set(True) for o in obs]; bpy.context.view_layer.objects.active = obs[0]
    tris = sum(len(p.vertices) - 2 for o in obs if o.type == "MESH" for p in o.data.polygons); print(f"[mar] {nome}: {len(obs)} objetos, {tris} tris")
    bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, nome + ".fbx"), use_selection=True, axis_forward="-Z", axis_up="Y", bake_space_transform=not any(o.type == "ARMATURE" for o in obs), apply_scale_options="FBX_SCALE_ALL", mesh_smooth_type="FACE", add_leaf_bones=False, bake_anim=False)
    for o in obs: o.name = nome + "_" + o.name   # libera Casco, Vela, Rabo... pro proximo modelo
    show.append(obs)
# previa: cada um numa vaga, escala parecida
xs = 0
for obs in show:
    pts = [o.matrix_world @ Vector(c) for o in obs if o.type == "MESH" for c in o.bound_box]; size = max(max(q[i] for q in pts) - min(q[i] for q in pts) for i in range(3)); k = 5 / size
    mx = Matrix.Translation(((show.index(obs) % 4) * 6.2, -(show.index(obs) // 4) * 8.5, 0)) @ Matrix.Rotation(math.radians(55), 4, "Z") @ Matrix.Scale(k, 4)
    for o in obs:
        if o.parent is None: o.matrix_world = mx @ o.matrix_world
sc = bpy.context.scene; cam = bpy.data.objects.new("c", bpy.data.cameras.new("c")); sc.collection.objects.link(cam); sc.camera = cam
cam.data.type = "ORTHO"; cam.data.ortho_scale = 27 if len(show) > 4 else 8 + 5 * len(show); d = Vector((0, -1, 0.75)).normalized(); cam.location = Vector((9.3, -3.2, 1.6) if len(show) > 4 else (3.1 * (len(show) - 1), 0, 0.5)) + d * 40; cam.rotation_euler = (-d).to_track_quat("-Z", "Y").to_euler()
w = bpy.data.worlds.new("w"); w.color = (0.35, 0.55, 0.62); sc.world = w; sc.view_settings.view_transform = "Standard"; sc.render.engine = "BLENDER_WORKBENCH"; sc.display.shading.light = "STUDIO"; sc.display.shading.color_type = "MATERIAL"; sc.display.shading.show_cavity = True; sc.display.shading.show_backface_culling = True
sc.render.resolution_x, sc.render.resolution_y = 1700, 1000; sc.render.filepath = PREVIEW; bpy.ops.render.render(write_still=True)
