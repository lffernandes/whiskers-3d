# Praca dos Gatos: casinha de abrigo (o gato entra e deita), fonte do Sr. Theodoro I com agua corrente, bacia rasa onde os gatos bebem,
# comedouro, cama redonda, quadro de avisos e a mesa da feira de adocao.
#   blender --background --factory-startup --python Art/praca_build.py -- <pasta_fbx> <previa.png> [nomes]
# Frente = -Y no Blender (+Z na Unity). Cores e montagem: GreyboxBuilder.Praca.cs. Ferramentas: ilha_build.py e mar_build.py.
import os, sys
from random import Random
_dir = os.path.dirname(os.path.abspath(__file__)); _ilha = open(os.path.join(_dir, "ilha_build.py"), encoding="utf8").read()
exec(_ilha[:_ilha.rindex("FEITOS = {")])
COLORS.update({"PracaParede": "#F1DFC0", "PracaTelha": "#C9674A", "PracaTelhaClara": "#D98163", "PracaAlmofada": "#D98A8A", "PedraFonte": "#B8B2AA", "PracaPedraClara": "#D3CCC0", "PracaCobre": "#B9774A",
               "AguaFonte": "#8FD0E8", "PracaFio": "#C23A33", "PracaPalha": "#D9B27A", "PracaPano": "#C9574A", "Brilho": "#FFD58A"})

def torno(p, perfil, m, n=48, a=1.0, b=1.0, c=(0, 0, 0)):
    """Peca torneada: (raio, altura) de fora pra dentro; a e b esticam em x e y."""
    p.loft([[V((c[0] + math.cos(t) * r * a, c[1] + math.sin(t) * r * b, c[2] + z)) for t in [k * math.tau / n for k in range(n)]] for r, z in perfil], m, caps=False)

def patinha(p, c, k, m, virada=(0, -1, 0)):
    """Marca de pata chapada numa face que olha pra -Y."""
    x, y, z = c; p.ball((x, y, z), (0.042 * k, 0.012, 0.034 * k), m, 12, 8)
    for i in range(4): a = math.radians(28 + i * 41); p.ball((x + math.cos(a) * 0.062 * k, y, z + (0.003 + math.sin(a) * 0.058) * k), (0.0155 * k, 0.01, 0.019 * k), m, 10, 6)

def casinha():
    W, D, H, TOPO, PISO = 1.10, 1.10, 0.62, 1.14, 0.07; p = Peca()
    p.box((0, -0.03, PISO / 2), (W + 0.08, D + 0.14, PISO), "IlhaEscura", bevel=0.015)
    for k in range(6): p.box((-W / 2 + (k + 0.5) * W / 6, -0.03, PISO + 0.004), (W / 6 - 0.012, D + 0.12, 0.018), "IlhaMadeira", bevel=0.005)
    for s in (-1, 1):                                                                       # laterais de tabua deitada
        for k in range(4): h = (H - PISO) / 4; p.box((s * (W / 2 - 0.02), 0.01, PISO + (k + 0.5) * h), (0.04, D - 0.04, h - 0.008), "PracaParede", bevel=0.008)
        for y in (-1, 1): p.box((s * (W / 2 - 0.02), y * (D / 2 - 0.03), PISO + (H - PISO) / 2), (0.075, 0.075, H - PISO + 0.02), "IlhaMadeira", bevel=0.012)
    y0 = D / 2 - 0.05; fundo = [(-W / 2, PISO), (W / 2, PISO), (W / 2, H), (0, TOPO), (-W / 2, H)]
    p.add([V((x, y0, z)) for x, z in fundo] + [V((x, y0 + 0.04, z)) for x, z in fundo], [(0, 1, 2, 3, 4), (9, 8, 7, 6, 5)], "PracaParede")
    # frente: porta em arco larga, pra ver quem dorme la dentro
    R, cz, N = 0.37, 0.36, 18; arco = [(-R, PISO)] + [(-R * math.cos(k * math.pi / N), cz + R * math.sin(k * math.pi / N)) for k in range(N + 1)] + [(R, PISO)]
    def fora(x, z):
        if z <= cz: return (math.copysign(W / 2, x), z)
        d = V((x, 0, z - cz)).normalized(); s = W / 2 / abs(d.x) if abs(d.x) > 1e-4 else 9.0; q = (TOPO - H) / (W / 2); s2 = (TOPO - cz) / (d.z + q * abs(d.x)); s = min(s, s2); return (d.x * s, cz + d.z * s)
    yf = -D / 2 + 0.03; vs = []
    for y in (yf, yf + 0.045):
        for x, z in arco: ox, oz = fora(x, z); vs += [V((x, y, z)), V((ox, y, oz))]
    M = len(arco); f = []
    for k in range(M - 1):
        a, b = k * 2, k * 2 + 2; c, d = a + 2 * M, b + 2 * M; f += [(a, a + 1, b + 1, b), (c, d, d + 1, c + 1), (a, b, d, c)]
    p.add(vs, f, "PracaParede")
    for q0, q1 in zip(arco, arco[1:]): p.cyl((q0[0], yf - 0.012, q0[1]), (q1[0], yf - 0.012, q1[1]), 0.022, "IlhaMadeira", n=8)
    p.cyl((0, yf - 0.02, 0.885), (0, yf + 0.005, 0.885), 0.088, "IlhaCreme", n=24); patinha(p, (0, yf - 0.024, 0.872), 0.72, "IlhaMadeira")
    # telhado de telhas arredondadas, quatro fiadas de cada lado
    q = math.atan2(TOPO - H, W / 2); L = math.hypot(W / 2, TOPO - H) + 0.13; rn = Random(4)
    for s in (-1, 1):
        dx, dz = s * math.cos(q), -math.sin(q); n = V((s * math.sin(q), 0, math.cos(q)))
        meio = V((dx * L / 2, 0, TOPO + 0.012 + dz * L / 2)) + n * 0.012; p.box(meio, (L, D + 0.2, 0.024), "IlhaEscura", rot=(0, s * q, 0), bevel=0.004)
        for k in range(4):
            for j in range(7):
                c = V((dx * (k + 0.55) * L / 4, -(D + 0.22) / 2 + (j + 0.5 + (0.25 if k % 2 else -0.0) - 0.12) * (D + 0.22) / 7, TOPO + 0.012 + dz * (k + 0.55) * L / 4)) + n * (0.036 + 0.004 * (k % 2))
                p.box(c, (L / 4 + 0.035, (D + 0.22) / 7 - 0.008, 0.024), "PracaTelha" if rn.random() < 0.68 else "PracaTelhaClara", rot=(0, s * (q - 0.09), 0), bevel=0.011)
    p.cyl((0, -D / 2 - 0.12, TOPO + 0.055), (0, D / 2 + 0.12, TOPO + 0.055), 0.036, "IlhaCreme", n=12)
    torno(p, [(0.40, 0.0), (0.42, 0.03), (0.40, 0.065), (0.35, 0.07), (0.31, 0.05), (0.0, 0.055)], "PracaAlmofada", 32, 1.0, 1.0, (0, 0.03, PISO + 0.012))
    p.done("Casinha")
    # quem mora aqui: o fio vermelho amarrado na porta, com um coracao
    o = Peca(); x0 = R + 0.075; cano(o, [V((x0, yf - 0.03, 0.66)), V((x0 + 0.004, yf - 0.045, 0.58)), V((x0 - 0.004, yf - 0.045, 0.50))], 0.008, "PracaFio", 8); o.ball((x0, yf - 0.03, 0.665), 0.02, "PracaFio", 10, 8)
    for s in (-1, 1): o.ball((x0 + s * 0.027, yf - 0.05, 0.468), (0.036, 0.018, 0.036), "PracaFio", 14, 10)
    o.add([V((x0 - 0.061, yf - 0.05 + e, 0.458)) for e in (-0.014, 0.014)] + [V((x0 + 0.061, yf - 0.05 + e, 0.458)) for e in (-0.014, 0.014)] + [V((x0, yf - 0.05 + e, 0.392)) for e in (-0.008, 0.008)], [(0, 2, 4), (1, 5, 3), (0, 4, 5, 1), (2, 3, 5, 4)], "PracaFio")
    o.done("Ocupado")
    l = Peca(); l.ball((0, yf - 0.115, 0.985), 0.036, "Brilho", 14, 10); l.done("Lampada")
    g = Peca(); g.cyl((0, yf - 0.02, 1.06), (0, yf - 0.115, 1.045), 0.009, "IlhaFerro", n=8); g.cyl((0, yf - 0.115, 1.05), (0, yf - 0.115, 1.0), 0.03, "IlhaFerro", 0.016, 12); g.done("Gancho")

BORDA, AGUA = 0.54, 0.43
def fonte():
    p = Peca(); torno(p, [(1.62, 0.0), (1.64, 0.05), (1.60, 0.09), (1.53, 0.12), (1.51, 0.37), (1.58, 0.42), (1.63, 0.46), (1.63, 0.51), (1.60, BORDA), (1.42, BORDA), (1.38, 0.51), (1.36, 0.15), (0.0, 0.15)], "PedraFonte", 56)
    for k in range(16):                                                                     # pilastras e patas entalhadas em volta
        a = (k + 0.5) * math.tau / 16; c, s = math.cos(a), math.sin(a); p.box((c * 1.525, s * 1.525, 0.245), (0.07, 0.15, 0.25), "PracaPedraClara", rot=(0, 0, a), bevel=0.016)
    p.done("Pedra")
    c = Peca()
    for k in range(4):
        a = math.radians(45 + k * 90); d = V((math.cos(a), math.sin(a), 0)); c.cyl(d * 0.72 + V((0, 0, 0.88)), d * 0.93 + V((0, 0, 0.86)), 0.036, "PracaCobre", n=14); c.cyl(d * 0.92 + V((0, 0, 0.861)), d * 0.96 + V((0, 0, 0.857)), 0.047, "PracaCobre", n=14); anel(c, d * 0.755 + V((0, 0, 0.877)), 0.05, 0.014, "PracaCobre", "x" if False else "z", 14, 6)
    c.done("Bicas")
    j = Peca()
    for k in range(4):
        a = math.radians(45 + k * 90); d = V((math.cos(a), math.sin(a), 0)); lado = V((-d.y, d.x, 0)); rings = []
        for i in range(22):
            t = i / 21; c0 = d * (0.95 + 0.23 * t) + V((0, 0, 0.857 - (0.857 - AGUA + 0.01) * t * t)); tan = (d * 0.23 + V((0, 0, -2 * (0.857 - AGUA) * t - 1e-3))).normalized(); cima = lado.cross(tan); r = 0.030 - 0.009 * t ** 0.6   # acelera e afina
            rings.append([c0 + (lado * math.cos(b) + cima * math.sin(b)) * r for b in [q * math.tau / 10 for q in range(14)]])
        j.loft(rings, "AguaFonte", caps=False)
    j.done("Jatos", normals=False)
    w = Peca(); torno(w, [(1.385, AGUA), (0.95, AGUA), (0.6, AGUA)], "AguaFonte", 56); w.done("Agua", normals=False)

def bacia():
    """Origem no centro da bacia; a fonte fica atras (+Y)."""
    A, B = 0.66, 0.46; p = Peca(); torno(p, [(1.0, 0.0), (1.01, 0.03), (1.0, 0.06), (0.96, 0.078), (0.89, 0.078), (0.85, 0.06), (0.74, 0.028), (0.0, 0.022)], "PedraFonte", 44, A, B)
    p.box((0, 0.27, 0.27), (0.30, 0.12, 0.5), "PracaPedraClara", bevel=0.03); patinha(p, (0, 0.206, 0.22), 1.25, "PedraFonte")
    p.cyl((0, 0.30, 0.44), (0, 0.10, 0.405), 0.033, "PracaCobre", n=14); p.cyl((0, 0.115, 0.4075), (0, 0.085, 0.402), 0.043, "PracaCobre", n=14); p.done("Pedra")
    j = Peca(); rings = []
    for i in range(18): t = i / 17; rings.append([V((math.cos(b) * (0.027 - 0.008 * t ** 0.6), 0.085 - 0.07 * t + math.sin(b) * (0.027 - 0.008 * t ** 0.6), 0.402 - 0.345 * t * t)) for b in [q * math.tau / 14 for q in range(14)]])
    j.loft(rings, "AguaFonte", caps=False); j.done("Jatos", normals=False)
    w = Peca(); torno(w, [(0.862, 0.057), (0.5, 0.057), (0.0, 0.057)], "AguaFonte", 44, A, B); w.done("Agua", normals=False)

def comedouro():
    p = Peca(); p.box((0, 0, 0.018), (0.52, 0.42, 0.036), "IlhaMadeira", bevel=0.012)
    for s in (-1, 1): p.box((s * 0.235, 0, 0.042), (0.03, 0.40, 0.022), "IlhaEscura", bevel=0.007)
    torno(p, [(0.115, 0.034), (0.152, 0.040), (0.166, 0.078), (0.160, 0.086), (0.148, 0.084), (0.128, 0.056), (0.0, 0.050)], "IlhaCreme", 36); torno(p, [(0.1595, 0.052), (0.1665, 0.054), (0.1705, 0.070), (0.1635, 0.071)], "PracaFio", 36)
    p.done("Comedouro")

def cama():
    p = Peca(); rn = Random(2)
    for k in range(4): r = 0.47 + 0.012 * math.sin(k * 1.7); p.loft([[V((math.cos(a) * (r + 0.026 * math.cos(b)) * 1.18, math.sin(a) * (r + 0.026 * math.cos(b)) * 0.92, 0.026 + k * 0.032 + 0.021 * math.sin(b))) for b in [j * math.tau / 7 for j in range(7)]] for a in [i * math.tau / 40 for i in range(41)]], "PracaPalha" if k % 2 else "IlhaPalha", caps=False)
    torno(p, [(0.455, 0.03), (0.45, 0.085), (0.40, 0.105), (0.3, 0.088), (0.0, 0.082)], "PracaAlmofada", 36, 1.18, 0.92); p.done("Cama")

def quadro():
    p = Peca()
    for s in (-1, 1): p.box((s * 0.60, 0, 0.92), (0.09, 0.09, 1.84), "IlhaMadeira", bevel=0.014); p.box((s * 0.60, 0, 0.05), (0.17, 0.17, 0.10), "PracaPedraClara", bevel=0.02)
    p.box((0, 0, 1.28), (1.12, 0.045, 0.76), "PracaPalha", bevel=0.01)
    for z in (0.88, 1.68): p.box((0, -0.005, z), (1.16, 0.075, 0.06), "IlhaEscura", bevel=0.012)
    for s in (-1, 1): p.box((s * 0.36, 0, 1.94), (0.82, 0.36, 0.035), "PracaTelha", rot=(0, s * 0.42, 0), bevel=0.012)
    p.cyl((0, -0.19, 2.105), (0, 0.19, 2.105), 0.03, "IlhaCreme", n=10)
    for x, z, w, h, g, m in ((-0.33, 1.38, 0.27, 0.33, 0.05, "IlhaCreme"), (0.02, 1.33, 0.30, 0.38, -0.03, "IlhaClara"), (0.36, 1.39, 0.26, 0.31, 0.04, "IlhaCreme")):
        p.box((x, -0.030, z), (w, 0.008, h), m, rot=(0, g, 0), bevel=0.003); patinha(p, (x, -0.036, z + 0.03), 1.0, "IlhaEscura" if m == "IlhaCreme" else "PracaFio"); p.ball((x, -0.042, z + h / 2 - 0.03), 0.016, "PracaFio", 10, 8)
        for k in range(2): p.box((x, -0.036, z - 0.075 - k * 0.035), (w * (0.62 - 0.16 * k), 0.004, 0.012), "IlhaCinza", rot=(0, g, 0), bevel=0)
    cano(p, [V((-0.33, -0.05, 1.505)), V((-0.15, -0.055, 1.455)), V((0.02, -0.05, 1.485)), V((0.2, -0.055, 1.45)), V((0.36, -0.05, 1.505))], 0.006, "PracaFio", 6); p.done("Quadro")

def banca():
    p = Peca(); W, D, H = 1.8, 0.62, 0.74
    p.box((0, 0, H), (W, D, 0.045), "IlhaMadeira", bevel=0.012)
    for x in (-1, 1):
        for y in (-1, 1): p.box((x * (W / 2 - 0.09), y * (D / 2 - 0.08), H / 2), (0.065, 0.065, H), "IlhaEscura", bevel=0.01)
    p.box((0, 0, H + 0.027), (W * 0.74, D + 0.02, 0.012), "PracaPano", bevel=0.004)
    n = 7; w = W * 0.74 / n                                                                 # barrado do pano em ondas, na frente e atras
    for y in (-1, 1):
        for k in range(n):
            x = -W * 0.37 + (k + 0.5) * w; vs = [V((x + math.cos(a) * w / 2, y * (D / 2 + 0.012), H - 0.17 + math.sin(a) * w / 2 * 0.8)) for a in [math.pi + i * math.pi / 8 for i in range(9)]] + [V((x + w / 2, y * (D / 2 + 0.012), H + 0.03)), V((x - w / 2, y * (D / 2 + 0.012), H + 0.03))]
            p.add(vs, [tuple(range(11)) if y < 0 else tuple(reversed(range(11)))], "PracaPano" if k % 2 else "IlhaCreme")
    for x, g, m in ((-0.46, 0.12, "IlhaAzul"), (0.0, 0.0, "IlhaMostarda"), (0.46, -0.12, "IlhaVerde")):      # porta-retratos com a silhueta de um gato
        z = H + 0.175; q = Matrix.Rotation(g, 4, "Z") @ Matrix.Rotation(-0.2, 4, "X"); P = lambda a, b, c, x=x, z=z, q=q: V((x, 0, z)) + (q @ V((a, b, c)))
        p.box((x, 0, z), (0.25, 0.022, 0.29), m, rot=(-0.2, 0, g), bevel=0.008); p.box(P(0, -0.0125, 0), (0.205, 0.006, 0.245), "IlhaCreme", rot=(-0.2, 0, g), bevel=0.002)
        p.ball(P(0, -0.018, -0.055), (0.052, 0.008, 0.062), "IlhaCinza", 14, 10); p.ball(P(0, -0.020, 0.032), (0.040, 0.008, 0.036), "IlhaCinza", 14, 10)
        for s in (-1, 1): p.cyl(P(s * 0.025, -0.020, 0.052), P(s * 0.032, -0.020, 0.090), 0.016, "IlhaCinza", 0.002, 8)
    p.done("Banca")
    l = Peca(); g = Peca()
    for x in (-0.78, 0.78): g.cyl((x, 0, H + 0.022), (x, 0, H + 0.05), 0.075, "IlhaFerro", n=16); g.cyl((x, 0, H + 0.21), (x, 0, H + 0.27), 0.08, "IlhaFerro", 0.02, 16); anel(g, (x, 0, H + 0.295), 0.032, 0.007, "IlhaFerro", "y", 14, 6); l.cyl((x, 0, H + 0.05), (x, 0, H + 0.21), 0.058, "Brilho", n=16); [g.cyl((x + math.cos(a) * 0.066, math.sin(a) * 0.066, H + 0.045), (x + math.cos(a) * 0.066, math.sin(a) * 0.066, H + 0.215), 0.006, "IlhaFerro", n=6) for a in [k * math.pi / 2 + 0.785 for k in range(4)]]
    g.done("Lanternas"); l.done("Lampada")

FEITOS = {"Casinha": casinha, "Fonte": fonte, "Bacia": bacia, "Comedouro": comedouro, "Cama": cama, "Quadro": quadro, "Banca": banca}
exec(_src[_src.index("show = []"):].replace("[mar]", "[praca]").replace("show_backface_culling = True", "show_backface_culling = False"))
