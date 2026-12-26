# Objetos que dao vida ao Ninho do Farol: bicicleta, canoa virada, guarda-sol, horta, varal, piquenique, fogueira, placa, barril, balanco, carrinho e cadeira.
#   blender --background --factory-startup --python Art/ilha_build.py -- <pasta_fbx> <previa.png> [nomes]
# Frente = -Y no Blender (+Z na Unity). O nome do material diz a cor: quem pinta e o GreyboxBuilder.Ilha.cs. Ferramentas (Peca, previa): mar_build.py.
import os, sys
from random import Random
_src = open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "mar_build.py"), encoding="utf8").read()
_a, _b = _src.index("def hull("), _src.index("FEITOS = {")
exec(_src[:_a])
COLORS.update({"IlhaMadeira": "#B98A5E", "IlhaEscura": "#7A5640", "IlhaClara": "#E9D9BC", "IlhaFerro": "#4A4550", "IlhaVermelho": "#C9574A", "IlhaAzul": "#5F8FB4", "IlhaVerde": "#6F9C74", "IlhaCreme": "#F6EEDF",
               "IlhaMostarda": "#E3A92F", "IlhaTerra": "#7B5A45", "IlhaFolha": "#7FB069", "IlhaFolhaEscura": "#5B8C57", "IlhaTomate": "#D9523F", "IlhaAbobora": "#E58A3A", "IlhaCorda": "#D8C39A", "IlhaPalha": "#E2C27A", "IlhaRosa": "#E59AAE",
               "IlhaPedra": "#A9A29A", "IlhaCinza": "#5E5660", "IlhaBorracha": "#3B3740"})
V = Vector
def anel(p, c, R, r, m, eixo="x", n=28, k=8):
    """Aro (pneu, alca, corda enrolada). eixo: normal do aro."""
    c = V(c); u, w = {"x": (V((0, 1, 0)), V((0, 0, 1))), "y": (V((1, 0, 0)), V((0, 0, 1))), "z": (V((1, 0, 0)), V((0, 1, 0)))}[eixo]; q = u.cross(w)
    p.loft([[c + (u * math.cos(a) + w * math.sin(a)) * (R + r * math.cos(b)) + q * r * math.sin(b) for b in [j * math.tau / k for j in range(k)]] for a in [i * math.tau / n for i in range(n + 1)]], m, caps=False)
def cano(p, pts, r, m, n=8):
    pts = [V(q) for q in pts]
    for a, b in zip(pts, pts[1:]): p.cyl(a, b, r, m, n=n)
    if n > 6: [p.ball(q, r * 1.02, m, 8, 6) for q in pts[1:-1]]
def folha(p, c, d, L, W, m, cai=0.35):
    """Folha curva: nervura funda, ponta fina, caindo."""
    c = V(c); d = V(d).normalized(); lado = d.cross(V((0, 0, 1))).normalized(); vs = []; fs = []; N = 5
    for i in range(N + 1):
        t = i / N; w = W * math.sin(math.pi * min(0.97, t * 0.85 + 0.12)) ** 0.8 / 2; o = c + d * L * t + V((0, 0, L * (0.55 * t - cai * 2 * t * t)))
        vs += [o - lado * w + V((0, 0, w * 0.35)), o, o + lado * w + V((0, 0, w * 0.35))]
    for i in range(N):
        a = i * 3; fs += [(a, a + 1, a + 4, a + 3), (a + 1, a + 2, a + 5, a + 4)]
    p.add(vs, fs, m)

def bicicleta():
    p = Peca(); R = 0.33; T = (0, 0.52, R); F = (0, -0.52, R)
    for c in (T, F):
        anel(p, c, R - 0.02, 0.024, "IlhaBorracha", n=32); anel(p, c, R - 0.05, 0.012, "IlhaClara", n=32); p.cyl(V(c) - V((0.045, 0, 0)), V(c) + V((0.045, 0, 0)), 0.025, "IlhaFerro")
        for k in range(12): a = k * math.tau / 12; p.cyl(c, V(c) + V((0, math.cos(a), math.sin(a))) * (R - 0.05), 0.0035, "IlhaClara", n=4)
    mov = V((0, 0.08, 0.3)); sel = V((0, 0.2, 0.74)); dir_ = V((0, -0.36, 0.78)); baixo = V((0, -0.4, 0.62)); q = "IlhaVermelho"
    cano(p, [mov, sel], 0.017, q); cano(p, [mov, (0, -0.2, 0.36), baixo], 0.02, q); cano(p, [(0, 0.17, 0.62), (0, -0.12, 0.6), dir_], 0.016, q); p.cyl(baixo - V((0, 0.02, -0.0)) , dir_ + V((0, 0.02, 0.05)), 0.022, q)
    for s in (-1, 1):
        cano(p, [mov + V((s * 0.03, 0, 0)), (s * 0.045, 0.52, R)], 0.01, q); cano(p, [(s * 0.02, 0.18, 0.66), (s * 0.045, 0.52, R)], 0.009, q); cano(p, [baixo + V((s * 0.03, 0, 0)), (s * 0.045, -0.47, 0.48), (s * 0.045, -0.52, R)], 0.012, q)
        cano(p, [dir_ + V((0, 0.03, 0.1)), (s * 0.12, -0.34, 0.93), (s * 0.25, -0.27, 0.95), (s * 0.27, -0.14, 0.93)], 0.011, "IlhaClara"); p.cyl((s * 0.27, -0.2, 0.94), (s * 0.27, -0.08, 0.925), 0.018, "IlhaEscura")
        p.cyl(mov, mov + V((s * 0.08, 0, 0)), 0.012, "IlhaFerro"); p.cyl(mov + V((s * 0.08, 0, 0)), mov + V((s * 0.08, -s * 0.12, -s * 0.09)), 0.01, "IlhaClara"); p.box(mov + V((s * 0.13, -s * 0.12, -s * 0.09)), (0.09, 0.07, 0.022), "IlhaBorracha", bevel=0.008)
    anel(p, mov + V((0.05, 0, 0)), 0.075, 0.008, "IlhaFerro", n=18, k=6); p.cyl(dir_, dir_ + V((0, 0.03, 0.1)), 0.013, "IlhaClara")
    p.ball(sel + V((0, 0.03, 0.05)), (0.075, 0.13, 0.03), "IlhaEscura"); p.ball(sel + V((0, -0.09, 0.05)), (0.03, 0.07, 0.022), "IlhaEscura")
    # paralamas, cesto de vime com flores e bagageiro
    for c, a0, a1 in ((T, 20, 175), (F, 15, 150)):
        L = [V(c) + V((0, math.cos(math.radians(a)), math.sin(math.radians(a)))) * (R + 0.03) for a in range(a0, a1 + 1, 12)]
        p.loft([[o + V((-0.035, 0, 0)), o + V((0, 0, 0.012)), o + V((0.035, 0, 0)), o + V((0, 0, -0.004))] for o in L], q)
    b = V((0, -0.58, 0.8))
    for h, r in ((-0.09, 0.8), (-0.045, 0.87), (0, 0.94), (0.045, 1.0), (0.09, 1.06)): cano(p, [b + V((x * r, y * r, h)) for x, y in ((-0.15, -0.1), (0.15, -0.1), (0.15, 0.1), (-0.15, 0.1), (-0.15, -0.1))], 0.0135, "IlhaPalha", 6)
    for k in range(14):
        t = k / 14 * 4; e = int(t); f = t - e; A = [(-0.15, -0.1), (0.15, -0.1), (0.15, 0.1), (-0.15, 0.1), (-0.15, -0.1)]; x = A[e][0] * (1 - f) + A[e + 1][0] * f; y = A[e][1] * (1 - f) + A[e + 1][1] * f; p.cyl(b + V((x * 0.8, y * 0.8, -0.09)), b + V((x * 1.06, y * 1.06, 0.09)), 0.007, "IlhaMadeira", n=5)
    p.box(b + V((0, 0, -0.085)), (0.24, 0.16, 0.015), "IlhaPalha", bevel=0); rn = Random(4)
    for k in range(9):
        o = b + V((rn.uniform(-0.11, 0.11), rn.uniform(-0.07, 0.07), 0.07)); t = o + V((rn.uniform(-0.04, 0.04), rn.uniform(-0.04, 0.04), rn.uniform(0.06, 0.13))); p.cyl(o, t, 0.005, "IlhaFolhaEscura", n=5); cor = ("IlhaCreme", "IlhaRosa", "IlhaMostarda")[k % 3]
        for j in range(6): a = j * math.tau / 6; p.ball(t + V((math.cos(a) * 0.022, math.sin(a) * 0.022, 0.004)), (0.015, 0.015, 0.007), cor, 6, 4)
        p.ball(t + V((0, 0, 0.008)), 0.011, "IlhaMostarda" if k % 3 != 2 else "IlhaEscura", 6, 4)
    for x in (-0.05, 0, 0.05): p.cyl((x, 0.3, 0.71), (x, 0.66, 0.71), 0.008, "IlhaFerro", n=6)
    for s in (-1, 1): p.cyl((s * 0.05, 0.6, 0.71), (s * 0.045, 0.52, R), 0.007, "IlhaFerro", n=6)
    p.cyl((0.04, 0.12, 0.28), (0.2, 0.16, 0.01), 0.011, "IlhaFerro")
    p.done("Bicicleta")

def canoa():
    """Canoa de madeira virada na areia sobre dois cavaletes baixos, com remo encostado."""
    p = Peca(); L = 3.4; N = 22; ro = []; ri = []
    for i in range(N + 1):
        t = i / N * 2 - 1; w = 0.55 * (1 - abs(t) ** 2.6) + 0.012; h = 0.5 * (1 - abs(t) ** 4 * 0.45); z0 = 0.2 + 0.16 * abs(t) ** 3
        ring = lambda e: [V((w * e * math.cos(a), t * L / 2 * (0.985 if e < 1 else 1), z0 + h * e * math.sin(a) ** 0.9)) for a in [k * math.pi / 12 for k in range(13)]]
        ro.append(ring(1.0)); ri.append(ring(0.93))
    def casca(R, inv, cores):
        vs = [[p.bm.verts.new(q) for q in r] for r in R]
        for i in range(N):
            for j in range(12):
                q = [vs[i][j], vs[i][j + 1], vs[i + 1][j + 1], vs[i + 1][j]]; f = p.bm.faces.new(q[::-1] if inv else q); f.material_index = p.slot(cores[j]); f.smooth = True
        return vs
    az = "IlhaAzul"; casca(ro, True, ["IlhaCreme", "IlhaCreme"] + [az] * 8 + ["IlhaCreme"] * 2); casca(ri, False, ["IlhaMadeira"] * 12)
    for s in (0, 12): cano(p, [ro[i][s] for i in range(0, N + 1)], 0.026, "IlhaEscura", 6)
    cano(p, [ro[i][6] + V((0, 0, 0.01)) for i in range(N + 1)], 0.022, "IlhaEscura", 6)
    for k in (2, 4, 8, 10): cano(p, [ro[i][k] for i in range(1, N)], 0.007, "IlhaEscura", 5)   # emendas das tabuas
    for y in (-0.9, 0.9):
        p.cyl((-0.62, y, 0.1), (0.62, y, 0.1), 0.085, "IlhaEscura", n=12)
        for s in (-1, 1): p.box((s * 0.5, y, 0.05), (0.12, 0.34, 0.1), "IlhaMadeira")
    a, b = V((0.98, -1.15, 0.03)), V((0.42, 0.75, 0.62)); p.cyl(a.lerp(b, 0.24), b, 0.021, "IlhaClara"); d = (b - a).normalized(); s = d.cross(V((0, 0, 1))).normalized()
    p.loft([[a.lerp(b, t) + s * w * math.cos(k * math.tau / 10) + d.cross(s) * 0.013 * math.sin(k * math.tau / 10) for k in range(10)] for t, w in ((0, 0.03), (0.03, 0.075), (0.14, 0.085), (0.22, 0.05), (0.27, 0.022))], "IlhaVermelho")
    p.done("Canoa", normals=False)

def guardasol():
    """Guarda-sol listrado, espreguicadeira de lona, toalha e balde."""
    p = Peca(); topo = V((0.12, 0.05, 2.25)); pe = V((-0.12, 0.1, 0)); p.cyl(pe, topo, 0.026, "IlhaClara", n=12); eixo = (topo - pe).normalized(); G = 8; q0 = eixo.to_track_quat("Z", "Y").to_matrix()
    def P(a, r, z): return topo + q0 @ V((math.cos(a) * r, math.sin(a) * r, z))
    for g in range(G):
        a0, a1 = g * math.tau / G, (g + 1) * math.tau / G; m = "IlhaVermelho" if g % 2 else "IlhaCreme"; vs = []; fs = []; NR, NA = 7, 5
        for i in range(NR + 1):
            t = i / NR; r = 1.25 * math.sin(t * 1.25) / math.sin(1.25); z = 0.02 - 0.5 * (1 - math.cos(t * 1.25)) / (1 - math.cos(1.25))
            for j in range(NA + 1):
                f = j / NA; cava = 0.05 * t * t * math.sin(f * math.pi); vs.append(P(a0 + (a1 - a0) * f, r * (1 - cava), z + cava * 0.6))
        for i in range(NR):
            for j in range(NA): a = i * (NA + 1) + j; fs.append((a, a + NA + 1, a + NA + 2, a + 1))
        p.add(vs, fs, m)
        va = [P(a0 + (a1 - a0) * j / 6, 1.25 * (1 - 0.05 * math.sin(j / 6 * math.pi)), -0.48 + 0.03 * math.sin(j / 6 * math.pi)) for j in range(7)]; vb = [q - eixo * (0.12 + 0.035 * math.sin(j / 6 * math.pi)) for j, q in enumerate(va)]
        p.add(va + vb, [(j, j + 7, j + 8, j + 1) for j in range(6)], m); p.cyl(topo - eixo * 0.55, P(a0, 1.2, -0.46), 0.008, "IlhaFerro", n=5)
    p.ball(topo + eixo * 0.05, 0.04, "IlhaMostarda"); p.ball(pe, (0.24, 0.24, 0.07), "IlhaPalha")
    c = V((0.95, 0.15, 0)); md = "IlhaMadeira"
    for s in (-1, 1):
        x = s * 0.31; cano(p, [c + V((x, -0.55, 0.03)), c + V((x, 0.5, 0.88))], 0.022, md); cano(p, [c + V((x * 0.92, 0.5, 0.03)), c + V((x * 0.92, -0.45, 0.4))], 0.022, md); cano(p, [c + V((x * 1.08, 0.12, 0.56)), c + V((x * 1.08, -0.38, 0.5))], 0.018, md); p.cyl(c + V((x * 1.08, -0.3, 0.505)), c + V((x * 0.95, -0.3, 0.34)), 0.014, md)
    for y, z in ((0.5, 0.88), (-0.45, 0.4), (0.5, 0.05), (-0.5, 0.06)): p.cyl(c + V((-0.33, y, z)), c + V((0.33, y, z)), 0.018, md)
    L = [];
    for i in range(13): t = i / 12; L.append(c + V((0, 0.5 - 0.95 * t, 0.88 - 0.48 * t - 0.3 * math.sin(math.pi * t) ** 1.2)))
    for k in range(5):
        x0, x1 = -0.27 + k * 0.108, -0.27 + (k + 1) * 0.108; p.add([q + V((x, 0, 0)) for q in L for x in (x0, x1)], [(2 * i, 2 * i + 1, 2 * i + 3, 2 * i + 2) for i in range(12)], ("IlhaAzul", "IlhaCreme")[k % 2])
    t0 = V((-0.95, -0.15, 0.012))
    for k in range(7): p.box(t0 + V((0, -0.8 + k * 0.25, 0)), (0.8, 0.25, 0.022), ("IlhaMostarda", "IlhaCreme")[k % 2], bevel=0)
    p.cyl(t0 + V((-0.3, 0.72, 0.09)), t0 + V((0.3, 0.72, 0.09)), 0.075, "IlhaVerde", n=14)
    b = V((-0.25, -0.95, 0)); p.cyl(b, b + V((0, 0, 0.2)), 0.085, "IlhaAzul", 0.115, 16); anel(p, b + V((0, 0, 0.2)), 0.115, 0.01, "IlhaCreme", "z", 18, 6); p.cyl(b + V((0, 0, 0.17)), b + V((0, 0, 0.215)), 0.1, "IlhaPalha", n=16)
    p.cyl(b + V((0.05, 0, 0.2)), b + V((0.13, 0.03, 0.4)), 0.012, "IlhaMostarda"); p.box(b + V((0.145, 0.036, 0.44)), (0.07, 0.018, 0.1), "IlhaMostarda", (0, 0.4, 0), 0.008)
    p.done("GuardaSol", normals=False)

def canteiro(nome, kind):
    """Canteiro elevado de tabuas com terra fofa e tres fileiras. kind 0 alface e tomate, 1 abobora e cenoura."""
    p = Peca(); rn = Random(7 + kind); W, D, H = 2.0, 1.0, 0.36
    for z in (0.09, 0.265):
        for s in (-1, 1): p.box((0, s * D / 2, z), (W + 0.08, 0.05, 0.165), "IlhaMadeira", bevel=0.012); p.box((s * W / 2, 0, z), (0.05, D, 0.165), "IlhaMadeira", bevel=0.012)
    for x in (-1, 1):
        for y in (-1, 1): p.box((x * (W / 2 - 0.02), y * (D / 2 - 0.02), H / 2 + 0.02), (0.09, 0.09, H + 0.05), "IlhaEscura", bevel=0.014)
    vs = []; fs = []; NX, NY = 20, 9
    for j in range(NY + 1):
        for i in range(NX + 1): x, y = i / NX * 2 - 1, j / NY * 2 - 1; vs.append(((W / 2 - 0.03) * x, (D / 2 - 0.03) * y, H - 0.06 + 0.045 * abs(math.sin((j / NY * 3) * math.pi)) + rn.uniform(-0.008, 0.008)))
    for j in range(NY):
        for i in range(NX): a = j * (NX + 1) + i; fs.append((a, a + 1, a + NX + 2, a + NX + 1))
    p.add(vs, fs, "IlhaTerra"); z = H - 0.03
    if kind == 0:
        for i in range(5):
            c = V((-0.78 + i * 0.39, -0.3, z))
            for c1 in range(3):
                for k in range(7 - c1 * 2): a = k * math.tau / (7 - c1 * 2) + c1 * 0.5 + i; folha(p, c, (math.cos(a), math.sin(a), 0), 0.19 - c1 * 0.045, 0.15 - c1 * 0.03, ("IlhaFolhaEscura", "IlhaFolha", "IlhaFolha")[c1], 0.3 - c1 * 0.22)
        for i in range(4):
            c = V((-0.72 + i * 0.48, 0.24, z)); p.cyl(c, c + V((0, 0, 0.75)), 0.014, "IlhaClara", n=6); p.cyl(c + V((0.02, 0, 0)), c + V((0.012, 0, 0.62)), 0.011, "IlhaFolhaEscura", n=6)
            for k in range(13): a = k * 2.4 + i; h = 0.1 + k * 0.045; folha(p, c + V((0, 0, h)), (math.cos(a), math.sin(a), 0), 0.2 - k * 0.007, 0.11, ("IlhaFolha", "IlhaFolhaEscura")[k % 2], 0.6)
            for k in range(5): a = k * 1.9 + i * 0.7; p.ball(c + V((math.cos(a) * 0.09, math.sin(a) * 0.09, 0.2 + k * 0.085)), (0.042, 0.042, 0.037), "IlhaTomate", 10, 7)
    else:
        for i in range(3):
            c = V((-0.62 + i * 0.62, 0.2, z + 0.085)); r = 0.145 + 0.02 * (i % 2)
            p.loft([[c + V((math.cos(a) * s * r * (1 + 0.09 * abs(math.cos(a * 4))), math.sin(a) * s * r * (1 + 0.09 * abs(math.cos(a * 4))), h * r)) for a in [k * math.tau / 32 for k in range(32)]] for s, h in ((0.12, -0.6), (0.7, -0.55), (1, -0.12), (0.95, 0.25), (0.6, 0.55), (0.1, 0.5))], "IlhaAbobora")
            cano(p, [c + V((0, 0, 0.07)), c + V((0.02, 0.01, 0.13)), c + V((0.06, 0.02, 0.15))], 0.014, "IlhaFolhaEscura", 6)
            for k in range(6): a = k * 1.05 + i; folha(p, c + V((math.cos(a) * 0.13, math.sin(a) * 0.13, -0.05)), (math.cos(a), math.sin(a), 0), 0.24, 0.2, ("IlhaFolha", "IlhaFolhaEscura")[k % 2], 0.25)
        for i in range(8):
            c = V((-0.84 + i * 0.24, -0.28, z)); p.cyl(c, c + V((0, 0, 0.035)), 0.028, "IlhaAbobora", 0.022, 8)
            for k in range(7): a = k * 0.9 + i; folha(p, c + V((0, 0, 0.03)), (math.cos(a), math.sin(a), 0.9), 0.17, 0.035, "IlhaFolha", 0.05)
    p.box((W / 2 - 0.14, -D / 2 - 0.0, H + 0.12), (0.02, 0.02, 0.3), "IlhaClara", bevel=0); p.box((W / 2 - 0.14, -D / 2 - 0.012, H + 0.25), (0.2, 0.02, 0.13), "IlhaCreme", bevel=0.008); p.ball((W / 2 - 0.14, -D / 2 - 0.026, H + 0.25), (0.035, 0.008, 0.035), ("IlhaTomate", "IlhaAbobora")[kind], 10, 6)
    p.done(nome, normals=False)

def varal():
    """Varal de dois postes; os panos sao pecas soltas (Bandeir...) presas pela borda de cima."""
    p = Peca(); L = 3.6; topo = 1.85
    for s in (-1, 1):
        x = s * L / 2; p.cyl((x, 0, 0), (x, 0, topo + 0.1), 0.05, "IlhaMadeira", 0.042, 12); p.box((x, 0, topo), (0.07, 0.9, 0.07), "IlhaMadeira"); p.cyl((x, 0, topo - 0.35), (x, 0.32, topo - 0.02), 0.02, "IlhaMadeira"); p.cyl((x, 0, topo - 0.35), (x, -0.32, topo - 0.02), 0.02, "IlhaMadeira")
        for k in range(5): a = k * 1.256; p.ball((x + math.cos(a) * 0.08, math.sin(a) * 0.08, 0.01), (0.07, 0.06, 0.05), "IlhaPedra", 8, 6)
    fio = lambda x: topo + 0.045 - 0.1 * (1 - (2 * x / L) ** 2)
    for y in (-0.36, 0.36): cano(p, [(x * L / 20, y, fio(x * L / 20)) for x in range(-10, 11)], 0.0065, "IlhaCorda", 5)
    p.done("Varal")
    def pano(nome, x, y, forma, m, m2=None):
        q = Peca(); z = fio(x) + 0.005; vs, fs = forma; W = lambda v: V((x + v[0], y + 0.022 * math.sin(v[0] * 16 + x) * min(1, -v[1] * 4), z + v[1])); n = len(vs)
        q.add([W(v) for v in vs], fs, m)
        for px in (min(v[0] for v in vs) * 0.72, max(v[0] for v in vs) * 0.72): q.box((x + px, y, z + 0.005), (0.018, 0.026, 0.08), "IlhaMadeira", bevel=0)
        if m2: q.add([W((v[0], v[1])) + V((0, -0.006, 0)) for v in m2[0]], m2[1], m2[2])
        q.done(nome, pivot=(x, y, z), normals=False)
    def grade(w, h, nx=10, ny=6, corta=None):
        vs = [(-w / 2 + w * i / nx, -h * j / ny) for j in range(ny + 1) for i in range(nx + 1)]; fs = [(j * (nx + 1) + i, j * (nx + 1) + i + 1, (j + 1) * (nx + 1) + i + 1, (j + 1) * (nx + 1) + i) for j in range(ny) for i in range(nx) if not (corta and corta((i + 0.5) / nx, (j + 0.5) / ny))]; return vs, fs
    camisa = grade(0.72, 0.62, 12, 8, lambda u, v: (u < 0.2 or u > 0.8) and v > 0.4)
    faixa = lambda w, a, b: ([(-w / 2 + w * i / 10, -k) for k in (a, b) for i in range(11)], [(i, i + 1, i + 12, i + 11) for i in range(10)])
    pano("Bandeira 1", -1.15, -0.36, grade(0.95, 0.85), "IlhaCreme", (*faixa(0.95, 0.68, 0.76), "IlhaVermelho")); pano("Bandeira 2", 0.0, -0.36, camisa, "IlhaMostarda"); pano("Bandeira 3", 1.05, -0.36, grade(0.6, 0.78, 10, 8, lambda u, v: 0.42 < u < 0.58 and v > 0.3), "IlhaAzul")
    pano("Bandeira 4", -0.7, 0.36, grade(0.5, 0.42), "IlhaRosa"); pano("Bandeira 5", 0.1, 0.36, grade(0.42, 0.42), "IlhaVerde"); pano("Bandeira 6", 0.95, 0.36, grade(0.9, 0.7), "IlhaCreme", (*faixa(0.9, 0.52, 0.6), "IlhaAzul"))
    c = Peca(); o = V((1.25, -0.95, 0))
    for h, r in ((0.03, 0.19), (0.08, 0.205), (0.13, 0.22), (0.18, 0.23), (0.23, 0.24)): anel(c, o + V((0, 0, h)), r, 0.026, "IlhaPalha", "z", 22, 6)
    c.cyl(o, o + V((0, 0, 0.03)), 0.19, "IlhaPalha", n=18); c.ball(o + V((-0.03, 0, 0.2)), (0.17, 0.15, 0.1), "IlhaCreme"); c.ball(o + V((0.07, 0.05, 0.23)), (0.11, 0.12, 0.08), "IlhaAzul"); c.done("Cesto")

def piquenique():
    p = Peca(); md = "IlhaMadeira"
    for k in range(5): p.box((0, -0.32 + k * 0.16, 0.74), (1.8, 0.145, 0.045), md, bevel=0.012)
    for s in (-1, 1):
        for k in (0, 1): p.box((0, s * (0.66 + k * 0.15), 0.44), (1.8, 0.135, 0.04), md, bevel=0.012)
        x = s * 0.62; p.box((x, 0, 0.695), (0.07, 0.76, 0.06), "IlhaEscura"); p.box((x, 0, 0.4), (0.07, 1.62, 0.06), "IlhaEscura")
        for q in (-1, 1): p.cyl((x, q * 0.62, 0), (x, q * 0.22, 0.7), 0.042, "IlhaEscura", n=8)
    # toalha xadrez com caimento, cesta, pao, frutas e caneca
    n = 8
    for i in range(n):
        for j in range(6):
            a, b = -0.4 + i * 0.1, -0.42 + j * 0.14; z = lambda y: 0.768 if abs(y) <= 0.39 else 0.74 - 0.0
            m = ("IlhaCreme", "IlhaVermelho")[(i + j) % 2]; p.add([(a, b, 0.77), (a + 0.1, b, 0.77), (a + 0.1, b + 0.14, 0.77), (a, b + 0.14, 0.77)], [(0, 1, 2, 3)], m)
        for s in (-1, 1): a = -0.4 + i * 0.1; y = s * 0.42; q = [(a, y, 0.77), (a + 0.1, y, 0.77), (a + 0.1, y + s * 0.02, 0.62), (a, y + s * 0.02, 0.62)]; p.add(q, [(3, 2, 1, 0) if s > 0 else (0, 1, 2, 3)][:1], ("IlhaCreme", "IlhaVermelho")[(i + (s > 0)) % 2])
    c = V((-0.12, 0.08, 0.77))
    for h in (0.02, 0.06, 0.1, 0.14): anel(p, c + V((0, 0, h)), 0.14 + h * 0.15, 0.021, "IlhaPalha", "z", 20, 6)
    p.cyl(c, c + V((0, 0, 0.02)), 0.14, "IlhaPalha", n=18); p.loft([[c + V((math.cos(a) * 0.17, 0, 0.13 + math.sin(a) * 0.17)) + V((0, y, 0)) for y in (-0.015, 0.015)] + [c + V((math.cos(a) * 0.19, 0, 0.13 + math.sin(a) * 0.19)) + V((0, y, 0)) for y in (0.015, -0.015)] for a in [k * math.pi / 12 for k in range(13)]], "IlhaMadeira")
    p.ball(c + V((0.04, 0, 0.17)), (0.055, 0.15, 0.05), "IlhaPalha"); p.ball(c + V((-0.05, 0.02, 0.16)), 0.055, "IlhaTomate"); p.ball(c + V((-0.02, -0.07, 0.16)), 0.05, "IlhaAbobora")
    d = V((0.24, -0.14, 0.77)); p.cyl(d, d + V((0, 0, 0.012)), 0.12, "IlhaAzul", 0.135, 20); p.ball(d + V((0.0, 0, 0.045)), (0.05, 0.075, 0.035), "IlhaPalha"); e = V((0.3, 0.17, 0.77)); p.cyl(e, e + V((0, 0, 0.1)), 0.04, "IlhaCreme", 0.045, 14); anel(p, e + V((0.055, 0, 0.05)), 0.028, 0.008, "IlhaCreme", "y", 14, 6)
    p.done("Piquenique", normals=False)

def fogueira():
    p = Peca(); rn = Random(3)
    for k in range(11): a = k * math.tau / 11; p.ball((math.cos(a) * 0.52, math.sin(a) * 0.52, 0.05), (rn.uniform(0.12, 0.16), rn.uniform(0.1, 0.13), rn.uniform(0.08, 0.12)), "IlhaPedra", 9, 6)
    p.cyl((0, 0, 0), (0, 0, 0.03), 0.44, "IlhaCinza", 0.4, 20)
    for k in range(6): a = k * math.tau / 6 + 0.2; b = V((math.cos(a) * 0.34, math.sin(a) * 0.34, 0.05)); t = V((-math.cos(a) * 0.05, -math.sin(a) * 0.05, 0.42)); p.cyl(b, t, 0.05, "IlhaEscura", 0.04, 9); p.cyl(t, t + (t - b).normalized() * 0.006, 0.036, "IlhaClara", n=9)
    def tora(c, ang, L):
        d = V((math.cos(ang), math.sin(ang), 0)); c = V(c); p.cyl(c - d * L / 2, c + d * L / 2, 0.17, "IlhaEscura", n=16)
        for s in (-1, 1):
            o = c + d * s * L / 2; p.cyl(o, o + d * s * 0.008, 0.15, "IlhaClara", n=16); p.cyl(o + d * s * 0.008, o + d * s * 0.013, 0.085, "IlhaMadeira", n=14); p.cyl(o + d * s * 0.013, o + d * s * 0.017, 0.045, "IlhaClara", n=12)
        w = V((-d.y, d.x, 0))
        for s in (-1, 1): p.ball(c + d * s * L * 0.3 + w * 0.16 + V((0, 0, -0.13)), (0.09, 0.08, 0.07), "IlhaPedra", 8, 6); p.ball(c + d * s * L * 0.3 - w * 0.16 + V((0, 0, -0.13)), (0.09, 0.08, 0.07), "IlhaPedra", 8, 6)
    tora((0, 1.35, 0.17), 0.0, 1.5); tora((1.3, -0.35, 0.17), 1.9, 1.3); tora((-1.3, -0.3, 0.17), 1.2, 1.3)
    p.done("Fogueira")

def placa():
    """Poste de rumos: so o poste. As tabuas (RumoAzul...) entram na Unity, giradas pro lugar que indicam."""
    p = Peca(); p.cyl((0, 0, 0), (0, 0, 2.99), 0.08, "IlhaMadeira", 0.066, 14); p.cyl((0, 0, 2.97), (0, 0, 3.02), 0.1, "IlhaEscura", 0.1, 14); p.cyl((0, 0, 3.02), (0, 0, 3.12), 0.095, "IlhaEscura", 0.02, 14)
    p.cyl((0, 0, 0.0), (0, 0, 0.22), 0.11, "IlhaEscura", 0.1, 14)
    rn = Random(5)
    for k in range(8): a = k * math.tau / 8; p.ball((math.cos(a) * 0.17, math.sin(a) * 0.17, 0.02), (rn.uniform(0.08, 0.12), rn.uniform(0.07, 0.1), rn.uniform(0.06, 0.1)), "IlhaPedra", 8, 6)
    p.done("Rumos", normals=False)

def rumo(nome, cor):
    """Tabua em seta: miolo de madeira e uma face pintada de cada lado. Origem no eixo do poste, ponta em -X (+X na Unity)."""
    p = Peca()
    def seta(x0, x1, ponta, h, y0, y1, m, c):
        o = [(x0 + c, -h), (x1, -h), (ponta, 0), (x1, h), (x0 + c, h), (x0, h - c), (x0, c - h)]; k = len(o)
        p.add([V((-x, y, z)) for y in (y0, y1) for x, z in o], [tuple(range(k)), tuple(range(2 * k - 1, k - 1, -1))] + [((i + 1) % k, i, i + k, (i + 1) % k + k) for i in range(k)], m)
    seta(-0.26, 1.34, 1.62, 0.18, -0.032, 0.032, "IlhaEscura", 0.03)
    for s in (-1, 1): seta(-0.235, 1.328, 1.578, 0.152, s * 0.032, s * 0.044, cor, 0.025)
    for s in (-1, 1):
        for x, z in ((-0.17, 0.09), (-0.17, -0.09)): p.cyl((-x, s * 0.04, z), (-x, s * 0.056, z), 0.016, "IlhaFerro", n=8)
    p.done(nome)

def barril():
    """Barril de aduelas cortado, virado floreira. As flores entram na Unity."""
    p = Peca(); n = 14; H = 0.46; r = lambda t: 0.27 + 0.045 * math.sin(math.pi * (0.15 + t * 0.75))
    for k in range(n):
        a0, a1 = k * math.tau / n + 0.02, (k + 1) * math.tau / n - 0.02; P = lambda a, R, z: V((math.cos(a) * R, math.sin(a) * R, z))
        p.loft([[P(a0, r(t), t * H), P((a0 + a1) / 2, r(t) + 0.006, t * H), P(a1, r(t), t * H), P(a1, r(t) - 0.035, t * H), P(a0, r(t) - 0.035, t * H)] for t in (0, 0.25, 0.5, 0.75, 1)], "IlhaMadeira")
    for t in (0.18, 0.78): p.loft([[V((math.cos(a) * (r(t) + e), math.sin(a) * (r(t) + e), t * H + z)) for e, z in ((0.004, -0.025), (0.016, -0.025), (0.016, 0.025), (0.004, 0.025))] for a in [k * math.tau / 28 for k in range(29)]], "IlhaFerro", caps=False)
    p.cyl((0, 0, H - 0.09), (0, 0, H - 0.05), r(0.9) - 0.03, "IlhaTerra", n=20); p.done("Barril")

def carrinho():
    """Carrinho de mao com terra e mudas."""
    p = Peca(); anel(p, (0, -0.72, 0.19), 0.165, 0.03, "IlhaBorracha", n=22); p.cyl((-0.06, -0.72, 0.19), (0.06, -0.72, 0.19), 0.03, "IlhaFerro")
    for k in range(5): a = k * math.tau / 5; p.cyl((0, -0.72, 0.19), (0, -0.72 + math.cos(a) * 0.15, 0.19 + math.sin(a) * 0.15), 0.012, "IlhaClara", n=5)
    b = [(-0.2, -0.45, 0.3), (0.2, -0.45, 0.3), (0.2, 0.18, 0.3), (-0.2, 0.18, 0.3)]; t = [(-0.34, -0.68, 0.6), (0.34, -0.68, 0.6), (0.3, 0.32, 0.56), (-0.3, 0.32, 0.56)]
    p.add(b + t, [(3, 2, 1, 0), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)], "IlhaVerde"); ti = [V(q) * 0.94 + V((0, -0.01, 0.035)) for q in t]; bi = [V(q) * 0.94 + V((0, -0.01, 0.035)) for q in b]; p.add(bi + ti, [(0, 1, 2, 3), (4, 5, 1, 0), (5, 6, 2, 1), (6, 7, 3, 2), (7, 4, 0, 3)], "IlhaVerde")
    cano(p, t + [t[0]], 0.016, "IlhaVerde", 6); p.ball((0, -0.18, 0.5), (0.25, 0.4, 0.13), "IlhaTerra", 14, 8)
    for s in (-1, 1): cano(p, [(s * 0.05, -0.72, 0.19), (s * 0.19, -0.3, 0.27), (s * 0.27, 0.3, 0.38), (s * 0.29, 0.85, 0.56)], 0.02, "IlhaMadeira"); p.cyl((s * 0.29, 0.72, 0.52), (s * 0.29, 0.92, 0.585), 0.026, "IlhaVermelho"); cano(p, [(s * 0.22, 0.05, 0.32), (s * 0.24, 0.25, 0.0)], 0.018, "IlhaFerro")
    for i, (x, y) in enumerate(((-0.1, -0.35), (0.09, -0.2), (-0.06, 0.0))):
        for k in range(7): a = k * 0.9 + i; folha(p, (x, y, 0.59), (math.cos(a), math.sin(a), 0), 0.17, 0.1, ("IlhaFolha", "IlhaFolhaEscura")[k % 2], 0.2)
    p.done("Carrinho", normals=False)

def mirante():
    """Luneta de mirante: pe de ferro, forquilha e tubo de latao apontado pro mar (-Y)."""
    p = Peca(); p.cyl((0, 0, 0), (0, 0, 0.06), 0.22, "IlhaFerro", 0.19, 18); p.cyl((0, 0, 0.06), (0, 0, 1.12), 0.05, "IlhaFerro", 0.04, 12); p.ball((0, 0, 1.13), 0.065, "IlhaFerro")
    for s in (-1, 1): cano(p, [(0, 0, 1.13), (s * 0.12, 0, 1.2), (s * 0.12, 0, 1.36)], 0.016, "IlhaFerro"); p.cyl((s * 0.09, 0, 1.36), (s * 0.145, 0, 1.36), 0.035, "IlhaMostarda", n=12)
    d = V((0, -1, 0.06)).normalized(); o = V((0, 0, 1.36))
    for a, b, r0, r1, m in ((-0.34, -0.06, 0.05, 0.055, "IlhaMostarda"), (-0.06, 0.3, 0.07, 0.075, "IlhaVermelho"), (0.3, 0.36, 0.09, 0.095, "IlhaMostarda"), (-0.4, -0.34, 0.045, 0.06, "IlhaBorracha"), (-0.08, -0.05, 0.08, 0.08, "IlhaMostarda")): p.cyl(o + d * a, o + d * b, r0, m, r1, 18)
    p.cyl(o + d * 0.36, o + d * 0.363, 0.078, "IlhaAzul", n=18); p.box((0, 0.42, 0.09), (0.55, 0.4, 0.18), "IlhaMadeira"); p.done("Luneta")

FEITOS = {"Bicicleta": bicicleta, "Canoa": canoa, "GuardaSol": guardasol, "Horta0": lambda: canteiro("Horta0", 0), "Horta1": lambda: canteiro("Horta1", 1), "Varal": varal, "Piquenique": piquenique, "Fogueira": fogueira, "Rumos": placa, **{"Rumo" + c: (lambda c=c: rumo("Rumo" + c, "Ilha" + c)) for c in ("Azul", "Mostarda", "Vermelho")}, "Barril": barril, "Carrinho": carrinho, "Luneta": mirante}
exec(_src[_src.index("show = []"):].replace("[mar]", "[ilha]").replace("show_backface_culling = True", "show_backface_culling = False"))
