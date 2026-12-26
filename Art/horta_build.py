# Canteiro dos gatos: canteiro de tres vagas, regador, graminhas (milho, trigo, aveia) e catnip em cada etapa, e a porcao que vai no pote.
#   blender --background --factory-startup --python Art/horta_build.py -- <pasta_fbx> <previa.png> [nomes]
# Frente = -Y no Blender (+Z na Unity). Cores e prefabs: GreyboxBuilder.Horta.cs. Ferramentas: ilha_build.py e mar_build.py.
import os, sys
from random import Random
_dir = os.path.dirname(os.path.abspath(__file__)); _ilha = open(os.path.join(_dir, "ilha_build.py"), encoding="utf8").read()
exec(_ilha[:_ilha.rindex("FEITOS = {")])
COLORS.update({"HortaMilho": "#6FA548", "HortaMilhoClara": "#9CC765", "HortaTrigo": "#7DB551", "HortaTrigoClara": "#B4D873", "HortaAveia": "#9CC583", "HortaAveiaClara": "#CBE0A6",
               "HortaCatnip": "#6F9A7C", "HortaCatnipClara": "#97BC98", "HortaLilas": "#B596D8", "HortaSemente": "#E2C27A", "HortaTerra": "#8A6750"})
VAGAS = (0.68, 0.18, -0.32); RASO = 0.215   # centros das vagas (x do Blender e o espelho do da Unity) e altura da terra

def canteirinho():
    p = Peca(); W, D, H = 1.92, 0.64, 0.27
    for s in (-1, 1): p.box((0, s * D / 2, 0.13), (W, 0.045, 0.2), "IlhaMadeira", bevel=0.012); p.box((s * W / 2, 0, 0.13), (0.045, D, 0.2), "IlhaMadeira", bevel=0.012)
    for x in (-1, 1):
        for y in (-1, 1): p.box((x * (W / 2 - 0.01), y * (D / 2 - 0.01), H / 2), (0.08, 0.08, H + 0.03), "IlhaEscura", bevel=0.014)
    p.box((0, 0, 0.09), (W - 0.03, D - 0.03, 0.15), "IlhaTerra", bevel=0)
    for x in (0.43, -0.07, -0.57): p.box((x, 0, 0.175), (0.03, D - 0.03, 0.09), "IlhaMadeira", bevel=0.008)
    p.box((-0.77, 0, 0.215), (0.37, D - 0.05, 0.03), "IlhaClara", bevel=0.008)           # tampo onde o regador mora
    for s in (-1, 1):                                                                       # patinha entalhada nos dois lados
        y = s * (D / 2 + 0.022); p.ball((0.18, y, 0.115), (0.042, 0.012, 0.034), "IlhaCreme", 12, 8)
        for k in range(4): a = math.radians(28 + k * 41); p.ball((0.18 + math.cos(a) * 0.062, y, 0.118 + math.sin(a) * 0.058), (0.0155, 0.01, 0.019), "IlhaCreme", 10, 6)
    p.done("Canteirinho")
    for i, cx in enumerate(VAGAS):                                                          # terra de cada vaga: separada, porque molha sozinha
        t = Peca(); rn = Random(i + 3); vs = []; fs = []; NX, NY = 9, 10
        for j in range(NY + 1):
            for k in range(NX + 1):
                x, y = k / NX * 2 - 1, j / NY * 2 - 1; morro = max(0, 1 - (x * x + y * y) / 0.75) ** 0.8
                vs.append((cx + 0.232 * x, 0.3 * y, RASO - 0.03 + 0.035 * morro + (rn.uniform(-0.006, 0.006) if abs(x) < 1 and abs(y) < 1 else 0)))
        for j in range(NY):
            for k in range(NX): a = j * (NX + 1) + k; fs.append((a, a + 1, a + NX + 2, a + NX + 1))
        t.add(vs, fs, "HortaTerra")
        for _ in range(7): t.ball((cx + rn.uniform(-0.19, 0.19), rn.uniform(-0.25, 0.25), RASO - 0.012), rn.uniform(0.009, 0.017), "HortaTerra", 6, 4)
        t.done(f"Terra{i}", pivot=(cx, 0, RASO))
    a = Peca(); a.box((-0.77, 0, 0.232), (0.1, 0.1, 0.004), "IlhaClara", bevel=0); a.done("Apoio", pivot=(-0.77, 0, 0.232))

ALCA = 0.262   # da base a pegada
def regador():
    """Origem na pegada da alca; bico pra frente. Base a ALCA m abaixo."""
    p = Peca(); z0 = -ALCA; R = lambda r, z, n=22: [V((math.cos(a) * r, math.sin(a) * r, z0 + z)) for a in [k * math.tau / n for k in range(n)]]
    p.loft([R(0.0, 0.0), R(0.088, 0.0), R(0.096, 0.008), R(0.092, 0.03), R(0.088, 0.1), R(0.08, 0.15), R(0.074, 0.156), R(0.068, 0.15), R(0.064, 0.13), R(0.0, 0.13)], "IlhaAzul", caps=False)
    for z, r in ((0.035, 0.094), (0.118, 0.088)): anel(p, (0, 0, z0 + z), r, 0.0055, "IlhaCreme", "z", 24, 6)
    arco = [V((0, 0.07 * math.cos(t) , z0 + 0.15 + 0.112 * math.sin(t))) for t in [k * math.pi / 10 for k in range(11)]]; cano(p, arco, 0.0105, "IlhaMadeira", 8)
    cano(p, [V((0, 0.084, z0 + 0.13)), V((0, 0.15, z0 + 0.115)), V((0, 0.155, z0 + 0.06)), V((0, 0.09, z0 + 0.035))], 0.009, "IlhaAzul", 8)
    p.cyl((0, -0.075, z0 + 0.045), (0, -0.265, z0 + 0.175), 0.021, "IlhaAzul", 0.013, 12)
    d = V((0, -0.19, 0.13)).normalized(); b = V((0, -0.265, z0 + 0.175)); p.cyl(b, b + d * 0.028, 0.013, "IlhaCreme", 0.034, 16); p.done("Regador")
    q = Peca(); q.cyl(b + d * 0.028, b + d * 0.034, 0.032, "IlhaMostarda", 0.032, 16); q.done("Bico", pivot=b + d * 0.034)

def fio(p, c, ang, alt, larg, cai, m, ponta, n=5):
    """Folha de graminha: fita que sobe, afina e tomba pra fora."""
    c = V(c); d = V((math.cos(ang), math.sin(ang), 0)); lado = V((-d.y, d.x, 0)); vs = []; q = lambda t: c + d * (cai * alt * t ** 2.1) + V((0, 0, alt * (t - 0.34 * cai * t ** 3)))
    for i in range(n + 1):
        t = i / n; w = larg / 2 * (1 - t ** 2.4) ** 0.8 * min(1, 0.55 + t * 2) + 0.0006; vs += [q(t) - lado * w + d * w * 0.35, q(t), q(t) + lado * w + d * w * 0.35]
    f = lambda i: [(i * 3, i * 3 + 1, i * 3 + 4, i * 3 + 3), (i * 3 + 1, i * 3 + 2, i * 3 + 5, i * 3 + 4)]
    k = n - 2; p.add(vs, sum([f(i) for i in range(k)], []), m); p.add(vs, sum([f(i) for i in range(k, n)], []), ponta)

def touceira(nome, m, claro, n, raio, alt, larg, cai, seed):
    p = Peca(); rn = Random(seed)
    for k in range(n):
        r = raio * math.sqrt((k + 0.5) / n); a = k * 2.39996 + rn.uniform(-0.2, 0.2); h = alt * rn.uniform(0.78, 1.0) * (1 - 0.16 * r / raio)
        fio(p, (math.cos(a) * r, math.sin(a) * r * 1.1, -0.008), a + rn.uniform(-0.6, 0.6), h, larg * rn.uniform(0.85, 1.1), cai * rn.uniform(0.5, 1.1) * (0.35 + r / raio), m, claro if k % 3 else m)
    p.done(nome, normals=False)

def milho(nome, brotos, alt, folhas, larg, seed):
    p = Peca(); rn = Random(seed)
    for k in range(brotos):
        r = 0.135 * math.sqrt((k + 0.4) / brotos); a = k * 2.39996; c = V((math.cos(a) * r, math.sin(a) * r * 1.15, -0.01)); h = alt * rn.uniform(0.82, 1.0)
        p.cyl(c, c + V((0, 0, h * 0.45)), 0.0085, "HortaMilhoClara", 0.006, 8)
        for j in range(folhas): fio(p, c + V((0, 0, h * (0.1 + 0.13 * j))), a + j * math.pi * 0.93 + rn.uniform(-0.3, 0.3), h * (0.62 + 0.12 * j) , larg * (1 - 0.08 * j), 0.62 - 0.14 * j, "HortaMilho", "HortaMilhoClara" if j % 2 else "HortaMilho", 6)
    p.done(nome, normals=False)

def redonda(p, c, d, L, m):
    """Folha de catnip: coracao gordo de borda ondulada, nervura funda."""
    c = V(c); d = V(d).normalized(); lado = d.cross(V((0, 0, 1))).normalized(); vs = []; N = 6
    for i in range(N + 1):
        t = i / N; w = L * 0.46 * math.sin(math.pi * min(0.985, 0.14 + t * 0.84)) ** 0.62 * (1 + 0.07 * (i % 2)) * (1 - 0.25 * t); o = c + d * L * t + V((0, 0, L * (0.26 * t - 0.5 * t * t)))
        vs += [o - lado * w + V((0, 0, w * 0.22)), o, o + lado * w + V((0, 0, w * 0.22))]
    p.add(vs, sum([[(i * 3, i * 3 + 1, i * 3 + 4, i * 3 + 3), (i * 3 + 1, i * 3 + 2, i * 3 + 5, i * 3 + 4)] for i in range(N)], []), m)

def catnip(nome, hastes, alt, pares, L, flor, seed):
    p = Peca(); rn = Random(seed)
    for k in range(hastes):
        r = 0.095 * math.sqrt(k / max(1, hastes - 1)) if hastes > 1 else 0; a = k * 2.39996; c = V((math.cos(a) * r, math.sin(a) * r, -0.01)); h = alt * rn.uniform(0.82, 1) * (1 if k else 1.08); topo = c + V((math.cos(a) * r * 0.35, math.sin(a) * r * 0.35, h))
        p.cyl(c, topo, 0.006, "HortaCatnip", 0.004, 6)
        for j in range(pares):
            t = (j + 0.6) / (pares + 0.1); o = c.lerp(topo, t); g = a + j * math.pi / 2 + 0.4; l = L * (1.05 - 0.45 * t)
            for s in (0, math.pi): redonda(p, o, (math.cos(g + s), math.sin(g + s), 0.25), l, "HortaCatnipClara" if j >= pares - 1 or (j + k) % 3 == 0 else "HortaCatnip")
        if flor:
            for j in range(4):
                for q in range(4): b = q * math.pi / 2 + j * 0.6; p.ball(topo + V((math.cos(b) * 0.0135 * (1 - j * 0.14), math.sin(b) * 0.0135 * (1 - j * 0.14), 0.004 + j * 0.017)), (0.0095, 0.0095, 0.0105), "HortaLilas", 5, 3)
    p.done(nome, normals=False)

def semeado():
    p = Peca(); rn = Random(5)
    for k in range(9): a = k * 2.4; r = 0.035 + 0.012 * k; p.ball((math.cos(a) * r, math.sin(a) * r, 0.006), (0.012, 0.0085, 0.0075), "HortaSemente", 8, 6)
    for k in range(10): a = k * math.tau / 10; p.ball((math.cos(a) * 0.165, math.sin(a) * 0.18, 0.0), (0.024, 0.02, 0.012), "HortaTerra", 7, 5)
    p.done("Semeado")

def porcao(nome, erva):
    """Punhado picado, no fundo do pote."""
    p = Peca(); rn = Random(11)
    for k in range(34 if not erva else 15):
        a = k * 2.4; r = 0.052 * math.sqrt(rn.random()); c = V((math.cos(a) * r, math.sin(a) * r, 0.024 + rn.uniform(0, 0.012)))
        if erva: redonda(p, c, (math.cos(a), math.sin(a), 0.3), 0.042, ("HortaCatnip", "HortaCatnipClara")[k % 2])
        else: fio(p, c, a, 0.05, 0.007, 1.3, "HortaTrigo", "HortaTrigoClara", 4)
    p.done(nome, normals=False)

T = touceira
FEITOS = {"Canteirinho": canteirinho, "Regador": regador, "Semeado": semeado,
          "Trigo_1": lambda: T("Trigo_1", "HortaTrigoClara", "HortaTrigoClara", 20, 0.13, 0.08, 0.014, 0.25, 1), "Trigo_2": lambda: T("Trigo_2", "HortaTrigo", "HortaTrigoClara", 38, 0.15, 0.17, 0.0115, 0.3, 2), "Trigo_3": lambda: T("Trigo_3", "HortaTrigo", "HortaTrigoClara", 64, 0.165, 0.29, 0.013, 0.32, 3),
          "Aveia_1": lambda: T("Aveia_1", "HortaAveiaClara", "HortaAveiaClara", 24, 0.13, 0.07, 0.009, 0.6, 4), "Aveia_2": lambda: T("Aveia_2", "HortaAveia", "HortaAveiaClara", 46, 0.14, 0.16, 0.007, 0.75, 5), "Aveia_3": lambda: T("Aveia_3", "HortaAveia", "HortaAveiaClara", 84, 0.125, 0.27, 0.008, 0.8, 6),
          "Milho_1": lambda: milho("Milho_1", 6, 0.1, 2, 0.022, 7), "Milho_2": lambda: milho("Milho_2", 8, 0.21, 3, 0.031, 8), "Milho_3": lambda: milho("Milho_3", 9, 0.34, 4, 0.038, 9),
          "Catnip_1": lambda: catnip("Catnip_1", 4, 0.055, 1, 0.045, False, 10), "Catnip_2": lambda: catnip("Catnip_2", 6, 0.14, 3, 0.075, False, 11), "Catnip_3": lambda: catnip("Catnip_3", 8, 0.23, 4, 0.095, True, 12),
          "Comida_graminha": lambda: porcao("Comida_graminha", False), "Comida_catnip": lambda: porcao("Comida_catnip", True)}
exec(_src[_src.index("show = []"):].replace("[mar]", "[horta]").replace("show_backface_culling = True", "show_backface_culling = False"))
