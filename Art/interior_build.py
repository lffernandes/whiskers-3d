# Moveis e objetos dos interiores: casa da Izzy, mercado, pet shop e veterinario.
#   blender --background --factory-startup --python Art/interior_build.py -- <pasta_fbx> <previa.png> [nomes]
# Frente = -Y no Blender (+Z na Unity); o +X daqui sai como -X la. Origem no chao, no meio da peca. O nome do material diz a cor: quem pinta e o
# GreyboxBuilder.Interiores.cs. SofaCasa, ColchaIzzy, TapeteSala e TapeteQuarto sao os que a jogadora troca (Decor). Ferramentas (Peca, previa): mar_build.py.
import os, sys
from random import Random
_src = open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "mar_build.py"), encoding="utf8").read()
exec(_src[:_src.index("def hull(")])
V = Vector
COLORS.update({"IntCarvalho": "#A9714B", "IntMel": "#C99B6D", "IntNogal": "#6B4A3A", "IntCreme": "#F4EEE2", "IntFerro": "#4A4550", "IntLatao": "#D8A94A", "IntMetal": "#B9BDC2", "IntLouca": "#EFE6D6", "IntVidro": "#BFDCE0",
               "IntVermelho": "#C9463D", "IntMostarda": "#EEA324", "IntAzul": "#6A9FD4", "IntVerde": "#7FAE72", "IntLilas": "#B48FB5", "IntRosa": "#E3B5C4", "IntTerracota": "#C9746A", "IntAgua": "#8FD0E8", "IntFolha": "#8DBF7A",
               "IntFolhaEscura": "#5B8C57", "IntLaranja": "#E58A3A", "IntPao": "#D29A5C", "IntSisal": "#C8A27A", "IntVime": "#C79A62", "IntTinta": "#4A3530", "IntSalvia": "#8FB3A6", "IntCiano": "#A9CBD6", "IntPreto": "#2F2B33",
               "IntPanoMostarda": "#EEA324", "IntPanoVinho": "#C9463D", "IntPanoCreme": "#EDE3D2", "IntPanoLilas": "#B9A3D6", "IntPanoMenta": "#A8D1C8", "IntPanoRosa": "#C9746A", "IntPoltrona": "#EEC27A", "IntCupula": "#FFE2A8",
               "SofaCasa": "#7FA6C9", "ColchaIzzy": "#C9788A", "TapeteSala": "#C05A43", "TapeteQuarto": "#B48FB5"})
LIVROS = ("IntVermelho", "IntAzul", "IntMostarda", "IntVerde", "IntLilas", "IntCreme", "IntTerracota")
VIVAS = ("IntVermelho", "IntMostarda", "IntVerde", "IntAzul", "IntTerracota")

# ---------- ferramentas ----------
def fofo(p, c, d, m, e=0.45, rot=(0, 0, 0), u=16, v=8):
    """Almofada: caixa inchada (superelipsoide). e baixo = mais quadrada."""
    s = lambda a, k: math.copysign(abs(a) ** k, a); mx = Matrix.Translation(c) @ Matrix.Rotation(rot[2], 4, "Z") @ Matrix.Rotation(rot[1], 4, "Y") @ Matrix.Rotation(rot[0], 4, "X"); rs = []
    for i in range(v + 1):
        f = -math.pi / 2 + math.pi * i / v
        rs.append([mx @ V((d[0] / 2 * s(math.cos(f), 0.6) * s(math.cos(t), e), d[1] / 2 * s(math.cos(f), 0.6) * s(math.sin(t), e), d[2] / 2 * s(math.sin(f), 0.8))) if 0 < i < v else mx @ V((0, 0, d[2] / 2 * (-1 if i == 0 else 1))) for t in [j * math.tau / u for j in range(u)]])
    p.loft(rs, m, caps=False)
def torno(p, c, perfil, m, n=16):
    """Peca de torno: perfil (raio, altura)."""
    p.loft([[V(c) + V((math.cos(a) * r, math.sin(a) * r, z)) for a in [k * math.tau / n for k in range(n)]] for r, z in perfil], m, caps=False)
def rosca(p, c, R, r, m, n=24, k=8, achata=1.0):
    p.loft([[V(c) + V((math.cos(a) * (R + r * math.cos(b)), math.sin(a) * (R + r * math.cos(b)), r * achata * math.sin(b))) for b in [j * math.tau / k for j in range(k)]] for a in [i * math.tau / n for i in range(n + 1)]], m, caps=False)
def cano(p, pts, r, m, n=8):
    pts = [V(q) for q in pts]
    for a, b in zip(pts, pts[1:]): p.cyl(a, b, r, m, n=n)
    for q in pts[1:-1]: p.ball(q, r * 1.02, m, 8, 6)
def pata(p, c, r, m, deitada=False):
    """Pegada de gato em relevo, virada pra frente (ou pra cima)."""
    for x, y, a, b in ((0, -0.25, 0.5, 0.4), (-0.52, 0.2, 0.19, 0.24), (-0.2, 0.5, 0.2, 0.26), (0.2, 0.5, 0.2, 0.26), (0.52, 0.2, 0.19, 0.24)):
        p.ball(V(c) + (V((x * r, y * r, 0)) if deitada else V((x * r, 0, y * r))), (a * r, b * r, 0.006) if deitada else (a * r, 0.006, b * r), m, 10, 6)
def livros(p, x0, x1, y, z, alto, rn, fundo=0.16):
    x = x0
    while x < x1 - 0.03:
        w = min(rn.uniform(0.03, 0.055), x1 - x); h = alto * rn.uniform(0.72, 1); t = rn.uniform(-0.1, 0.1) if rn.random() < 0.2 else 0; m = LIVROS[rn.randrange(7)]
        p.box((x + w / 2, y, z + h / 2), (w * 0.92, fundo, h), m, rot=(0, t, 0), bevel=0); p.box((x + w / 2, y - fundo / 2 - 0.001, z + h * 0.76), (w * 0.94, 0.004, h * 0.08), "IntLatao" if m != "IntMostarda" else "IntCreme", bevel=0); x += w + (0.02 if t else 0.002)
def planta(p, c, k, rn, vaso="IntTerracota", folhas=9, cai=0.0):
    c = V(c); torno(p, c, [(0.075 * k, 0), (0.1 * k, 0.13 * k), (0.115 * k, 0.13 * k), (0.115 * k, 0.165 * k), (0.09 * k, 0.165 * k), (0.085 * k, 0.14 * k), (0, 0.14 * k)], vaso, 14)
    for i in range(folhas):
        a = i * 2.4 + rn.random(); d = V((math.cos(a), math.sin(a), 0)); L = 0.23 * k * rn.uniform(0.75, 1.15); sobe = rn.uniform(0.5, 1.3); lado = V((-d.y, d.x, 0)); vs = []; N = 4
        for j in range(N + 1):
            t = j / N; w = 0.045 * k * math.sin(math.pi * min(0.96, t * 0.8 + 0.14)); o = c + V((0, 0, 0.14 * k)) + d * L * t + V((0, 0, L * (sobe * t - (sobe * 0.6 + cai) * t * t))); vs += [o - lado * w + V((0, 0, w * 0.4)), o, o + lado * w + V((0, 0, w * 0.4))]
        p.add(vs, [f for j in range(N) for f in ((j * 3, j * 3 + 1, j * 3 + 4, j * 3 + 3), (j * 3 + 1, j * 3 + 2, j * 3 + 5, j * 3 + 4))], ("IntFolha", "IntFolhaEscura")[i % 2])
def cesto(p, c, R, h, m="IntVime", n=16, topo=1.12):
    """Vime: aneis que alternam pra fora e pra dentro."""
    k = 7; torno(p, c, [(R * 0.9, 0)] + [(R * (0.92 + (topo - 0.92) * i / k) + (0.008 if i % 2 else -0.002), h * i / k) for i in range(k + 1)] + [(R * topo - 0.02, h), (R * topo - 0.03, h * 0.3), (0, h * 0.3)], m, n); rosca(p, V(c) + V((0, 0, h)), R * topo - 0.005, 0.014, m, n, 6)
def puxador(p, c, w=0.12, m="IntLatao", em_pe=False):
    c = V(c); u = V((0, 0, w / 2)) if em_pe else V((w / 2, 0, 0)); f = V((0, -0.03, 0)); p.cyl(c - u + f, c + u + f, 0.009, m, n=8); [p.cyl(c + u * s * 0.8, c + u * s * 0.8 + f, 0.007, m, n=6) for s in (-1, 1)]
def porta(p, c, w, h, m, dentro=None, pux=None):
    """Porta ou gaveta com almofada rebaixada."""
    x, y, z = c; b = min(0.05, w * 0.18, h * 0.22); p.box((x, y, z), (w, 0.02, h), dentro or m, bevel=0)
    for s in (-1, 1): p.box((x + s * (w - b) / 2, y - 0.012, z), (b, 0.016, h), m, bevel=0); p.box((x, y - 0.012, z + s * (h - b) / 2), (w - 2 * b, 0.016, b), m, bevel=0)
    if pux == "bola": p.ball((x, y - 0.04, z), 0.018, "IntLatao", 8, 6)
    elif pux: puxador(p, (x + pux[0], y - 0.02, z + pux[1]), 0.12, "IntLatao", len(pux) > 2)
def franja(p, R, z, m, n=64):
    for k in range(n): a = k * math.tau / n; p.box((math.cos(a) * (R + 0.025), math.sin(a) * (R + 0.025), z), (0.055, 0.014, 0.006), m, rot=(0, 0, a), bevel=0)
def estante(p, w, h, d, n, m="IntCarvalho", costas="IntNogal", pe=0.08):
    """Estante aberta: laterais, fundo, n prateleiras, rodape e cornija. Devolve a altura de cada prateleira."""
    for s in (-1, 1): p.box((s * (w / 2 - 0.02), 0, h / 2), (0.04, d, h), m, bevel=0.009)
    p.box((0, d / 2 - 0.01, h / 2), (w - 0.06, 0.02, h - 0.03), costas, bevel=0); p.box((0, -d / 2 + 0.03, pe / 2), (w - 0.08, 0.02, pe), costas, bevel=0)
    zs = [pe + (h - pe - 0.03) * i / n for i in range(n)]
    for z in zs: p.box((0, 0, z + 0.013), (w - 0.07, d - 0.02, 0.026), m, bevel=0); p.box((0, -d / 2 + 0.008, z + 0.013), (w - 0.07, 0.016, 0.04), m, bevel=0)
    p.box((0, -0.005, h), (w + 0.05, d + 0.03, 0.04), m, bevel=0.012); return [z + 0.026 for z in zs] + [h + 0.02]
def lata(p, c, r, h, m, faixa="IntCreme"):
    c = V(c); p.cyl(c, c + V((0, 0, h)), r, "IntMetal", n=12); p.cyl(c + V((0, 0, h * 0.1)), c + V((0, 0, h * 0.9)), r * 1.03, m, n=12); p.cyl(c + V((0, 0, h * 0.35)), c + V((0, 0, h * 0.62)), r * 1.05, faixa, n=12)
def pote(p, c, r, h, m, tampa="IntCarvalho"):
    c = V(c); torno(p, c, [(0, 0), (r * 0.9, 0), (r, h * 0.12), (r, h * 0.78), (r * 0.8, h * 0.9)], m, 12); p.cyl(c + V((0, 0, h * 0.86)), c + V((0, 0, h)), r * 0.86, tampa, n=12)
def garrafa(p, c, r, h, m, rolha="IntCreme"):
    c = V(c); torno(p, c, [(0, 0), (r, 0), (r, h * 0.55), (r * 0.4, h * 0.74), (r * 0.36, h * 0.93), (0, h * 0.93)], m, 12); p.cyl(c + V((0, 0, h * 0.92)), c + V((0, 0, h)), r * 0.42, rolha, n=8); p.cyl(c + V((0, 0, h * 0.14)), c + V((0, 0, h * 0.44)), r * 1.03, "IntCreme", n=12)
def caixinha(p, c, d, m, tinta="IntCreme", rz=0):
    x, y, z = c; p.box((x, y, z + d[2] / 2), d, m, rot=(0, 0, rz), bevel=0); p.box((x, y, z + d[2] * 0.55), (d[0] * 0.8, d[1] + 0.006, d[2] * 0.34), tinta, rot=(0, 0, rz), bevel=0)
def saco(p, c, d, m, sinal, tinta="IntCreme", inc=0):
    """Saco de racao cheio: corpo estufado, boca costurada e rotulo com pegada."""
    x, y, z = c; w, t, h = d; fofo(p, (x, y, z + h * 0.47), (w, t, h * 0.96), m, 0.42, (inc, 0, 0)); p.box((x, y - math.sin(inc) * h * 0.48, z + h * 0.965), (w * 0.86, 0.03, h * 0.09), m, rot=(inc, 0, 0), bevel=0.008)
    p.box((x, y - t / 2 - 0.002, z + h * 0.5), (w * 0.66, 0.014, h * 0.42), tinta, rot=(inc, 0, 0), bevel=0); pata(p, (x, y - t / 2 - 0.013, z + h * 0.5), w * 0.2, sinal)
def fruta(p, c, r, tipo):
    m = {"maca": "IntVermelho", "laranja": "IntLaranja", "pera": "IntFolha", "limao": "IntMostarda"}[tipo]; c = V(c); p.ball(c, (r, r, r * 0.94), m, 9, 6)
    if tipo == "pera": p.ball(c + V((0, 0, r * 0.8)), r * 0.6, m, 8, 5)
    if tipo in ("maca", "pera"): p.cyl(c + V((0, 0, r * 0.8)), c + V((0.01, 0, r * (1.35 if tipo == "maca" else 1.7))), 0.005, "IntNogal", n=5)
def engradado(p, c, w, d, h, inc=0, m="IntMel"):
    """Caixote de feira inclinado pra frente. Devolve a funcao que leva um ponto de dentro pro lugar."""
    mx = Matrix.Translation(c) @ Matrix.Rotation(inc, 4, "X"); P = lambda x, y, z: mx @ V((x, y, z))
    B = lambda q, s, mm=m: p.box(P(*q), s, mm, rot=(inc, 0, 0), bevel=0)
    B((0, 0, 0.012), (w, d, 0.024))
    for i in range(2):
        z = 0.05 + i * (h - 0.05) / 2 + 0.02
        for s in (-1, 1): B((0, s * d / 2, z), (w, 0.018, (h - 0.05) / 2 - 0.012)); B((s * w / 2, 0, z), (0.018, d, (h - 0.05) / 2 - 0.012))
    for sx in (-1, 1):
        for sy in (-1, 1): B((sx * (w / 2 - 0.02), sy * (d / 2 - 0.018), h / 2), (0.035, 0.03, h), "IntCarvalho")
    return P

# ---------- casa: sala ----------
def sofa():
    """1,70 x 0,72: mesmas medidas do anterior (a Izzy passa rente)."""
    p = Peca(); S = "SofaCasa"
    for x in (-0.74, 0.74):
        for y in (-0.27, 0.27): p.cyl((x, y, 0.09), (x * 1.02, y * 1.05, 0), 0.03, "IntNogal", 0.02, 10)
    p.box((0, 0.02, 0.17), (1.6, 0.66, 0.17), S, bevel=0.03); fofo(p, (0, 0.27, 0.46), (1.62, 0.2, 0.56), S, 0.25, (-0.1, 0, 0), 20)
    for s in (-1, 1):
        fofo(p, (s * 0.79, 0, 0.32), (0.19, 0.74, 0.42), S, 0.35); fofo(p, (s * 0.345, -0.06, 0.33), (0.7, 0.6, 0.18), S, 0.28); fofo(p, (s * 0.35, 0.17, 0.54), (0.66, 0.17, 0.4), S, 0.34, (-0.2, 0, 0)); p.ball((s * 0.35, 0.08, 0.55), 0.018, "IntCreme", 8, 5)
    # manta de trico no braco, almofadas
    for i in range(5): p.box((0.79, -0.18 + i * 0.075, 0.535), (0.2, 0.066, 0.022), ("IntPanoMostarda", "IntPanoCreme")[i % 2], bevel=0); p.box((0.892, -0.18 + i * 0.075, 0.4), (0.018, 0.066, 0.28), ("IntPanoMostarda", "IntPanoCreme")[i % 2], bevel=0)
    for i in range(9): p.box((0.893, -0.205 + i * 0.044, 0.24), (0.01, 0.014, 0.05), "IntPanoCreme", bevel=0)
    fofo(p, (0.52, 0.02, 0.56), (0.38, 0.15, 0.36), "IntPanoMostarda", 0.4, (-0.35, 0.12, -0.2)); fofo(p, (-0.5, 0.02, 0.55), (0.36, 0.14, 0.34), "IntPanoVinho", 0.4, (-0.35, -0.1, 0.24)); p.done("SofaIzzy")
def mesacentro():
    p = Peca(); torno(p, (0, 0, 0.255), [(0, 0), (0.35, 0), (0.375, 0.015), (0.375, 0.035), (0.355, 0.045), (0, 0.045)], "IntMel", 28)
    for k in range(3): a = k * math.tau / 3 + 0.5; p.cyl((math.cos(a) * 0.23, math.sin(a) * 0.23, 0.26), (math.cos(a) * 0.29, math.sin(a) * 0.29, 0), 0.028, "IntCarvalho", 0.018, 10)
    rosca(p, (0, 0, 0.12), 0.245, 0.011, "IntCarvalho", 24, 6)
    p.box((-0.13, 0.08, 0.318), (0.25, 0.18, 0.035), "IntAzul", rot=(0, 0, 0.2), bevel=0); p.box((-0.12, 0.08, 0.35), (0.21, 0.16, 0.03), "IntTerracota", rot=(0, 0, -0.12), bevel=0); caneca(p, (0.17, -0.07, 0.3), "IntVermelho")
    planta(p, (0.02, -0.2, 0.3), 0.55, Random(3), "IntCreme", 8); p.done("MesaCentro")
def caneca(p, c, m, r=0.042, h=0.09):
    c = V(c); torno(p, c, [(0, 0), (r * 0.9, 0), (r, h * 0.2), (r, h), (r * 0.84, h), (r * 0.8, h * 0.8), (0, h * 0.8)], m, 14); p.cyl(c + V((0, 0, h * 0.8)), c + V((0, 0, h * 0.82)), r * 0.8, "IntNogal", n=12); cano(p, [c + V((r, 0, h * 0.78)), c + V((r * 1.7, 0, h * 0.7)), c + V((r * 1.7, 0, h * 0.35)), c + V((r, 0, h * 0.25))], 0.008, m, 6)
def tapete(nome, m, R):
    """Redondo, com barra, linhas trancadas e franja."""
    p = Peca(); p.cyl((0, 0, 0), (0, 0, 0.012), R, "IntPanoCreme", n=48); p.cyl((0, 0, 0.004), (0, 0, 0.017), R * 0.93, m, n=48)
    for r in (0.8, 0.5): rosca(p, (0, 0, 0.015), R * r, 0.012, "IntPanoCreme", 48, 6, 0.6)
    for k in range(16): a = k * math.tau / 16; q = V((math.cos(a) * R * 0.65, math.sin(a) * R * 0.65, 0.017)); p.box(q, (0.075, 0.075, 0.008), "IntPanoCreme", rot=(0, 0, a + math.pi / 4), bevel=0)
    franja(p, R, 0.005, "IntPanoCreme"); p.done(nome)
def passadeira():
    p = Peca(); W, L = 0.86, 2.3; p.box((0, 0, 0.006), (W, L, 0.012), "IntPanoCreme", bevel=0)
    for i in range(9): p.box((0, -L / 2 + 0.16 + i * (L - 0.32) / 8, 0.011), (W - 0.02, 0.13 if i % 2 == 0 else 0.05, 0.01), ("IntPanoVinho", "IntPanoMostarda", "IntPanoMenta")[i % 3], bevel=0)
    for s in (-1, 1):
        for k in range(22): p.box((-W / 2 + 0.02 + k * (W - 0.04) / 21, s * (L / 2 + 0.03), 0.005), (0.014, 0.07, 0.006), "IntPanoCreme", bevel=0)
    p.done("Passadeira")
def mesanote():
    p = Peca(); p.box((0, 0, 0.525), (1.35, 0.66, 0.05), "IntMel", bevel=0.014); p.box((0, 0.02, 0.46), (1.25, 0.56, 0.09), "IntCarvalho", bevel=0.01)
    for x in (-0.6, 0.6):
        for y in (-0.27, 0.27): p.cyl((x, y, 0.45), (x * 1.02, y * 1.03, 0), 0.033, "IntCarvalho", 0.02, 10)
    for x in (-0.32, 0.32): porta(p, (x, -0.268, 0.46), 0.52, 0.075, "IntMel", pux="bola")
    torno(p, (-0.33, 0.16, 0.55), [(0, 0), (0.042, 0), (0.046, 0.1), (0.036, 0.1), (0.034, 0.02), (0, 0.02)], "IntTerracota", 12)
    for i, m in enumerate(("IntMostarda", "IntAzul", "IntVermelho", "IntVerde")): a = i * 1.7; p.cyl((-0.33, 0.16, 0.57), (-0.33 + math.cos(a) * 0.045, 0.16 + math.sin(a) * 0.04, 0.72), 0.006, m, n=6)
    p.box((-0.36, -0.12, 0.558), (0.2, 0.27, 0.016), "IntCreme", rot=(0, 0, 0.18), bevel=0); p.box((-0.36, -0.12, 0.568), (0.16, 0.012, 0.004), "IntAzul", rot=(0, 0, 0.18), bevel=0)
    for i in range(3): p.box((0.33 + i * 0.075, 0.24, 0.6 - i * 0.004), (0.065, 0.006, 0.065), ("IntMostarda", "IntRosa", "IntPanoMenta")[i], rot=(-0.2, 0, 0.1 * i), bevel=0)
    p.done("MesaNotebook")
def banquinho(nome, m, z):
    p = Peca(); fofo(p, (0, 0, z + 0.015), (0.42, 0.42, 0.1), m, 1.0, u=18); p.cyl((0, 0, z - 0.05), (0, 0, z - 0.015), 0.185, "IntCarvalho", n=18); p.ball((0, 0, z + 0.062), 0.016, "IntCreme", 8, 5)
    for k in range(4): a = k * math.pi / 2 + math.pi / 4; p.cyl((math.cos(a) * 0.12, math.sin(a) * 0.12, z - 0.04), (math.cos(a) * 0.17, math.sin(a) * 0.17, 0), 0.022, "IntCarvalho", 0.015, 8)
    rosca(p, (0, 0, z * 0.38), 0.15, 0.009, "IntCarvalho", 16, 6); p.done(nome)
def estantelivros():
    p = Peca(); rn = Random(11); zs = estante(p, 0.52, 1.46, 0.32, 4); y = -0.05
    livros(p, -0.21, 0.21, y, zs[0], 0.27, rn, 0.2); livros(p, -0.21, 0.06, y, zs[1], 0.27, rn, 0.2); caixinha(p, (0.14, y, zs[1]), (0.13, 0.18, 0.14), "IntPanoMenta"); livros(p, -0.06, 0.21, y, zs[2], 0.26, rn, 0.2)
    pote(p, (-0.14, y, zs[2]), 0.05, 0.15, "IntMostarda"); livros(p, -0.21, 0.02, y, zs[3], 0.24, rn, 0.2); p.box((0.12, y, zs[3] + 0.09), (0.13, 0.015, 0.17), "IntMel", rot=(-0.15, 0, 0), bevel=0); p.box((0.12, y - 0.011, zs[3] + 0.09), (0.1, 0.006, 0.13), "IntAzul", rot=(-0.15, 0, 0), bevel=0)
    planta(p, (-0.1, 0, zs[4]), 1.0, rn, "IntMostarda", 12, 0.9); novelo(p, (0.14, -0.02, zs[4] + 0.06), 0.06); p.done("EstanteLivros")
def novelo(p, c, r, m="IntPanoVinho"):
    c = V(c); p.ball(c, r, m, 12, 8)
    for i in range(6):
        ax = V((math.sin(i * 1.3), math.cos(i * 1.9), math.sin(i * 2.7 + 1))).normalized(); u = ax.orthogonal().normalized(); w = ax.cross(u); pts = [c + (u * math.cos(t) + w * math.sin(t)) * r * 1.02 for t in [k * math.tau / 12 for k in range(13)]]
        for a, b in zip(pts, pts[1:]): p.cyl(a, b, r * 0.07, m, n=4)

# ---------- casa: canto dos gatos ----------
def bacia():
    """Tina de ripas com aros. Agua, espuma e esponja entram na Unity (a espuma anima)."""
    p = Peca(); n = 18
    for k in range(n):
        a0, a1 = k * math.tau / n + 0.012, (k + 1) * math.tau / n - 0.012; q = lambda a, R, z: V((math.cos(a) * R, math.sin(a) * R, z))
        p.loft([[q(a0, R, z), q(a1, R, z), q(a1, R - 0.035, z), q(a0, R - 0.035, z)] for R, z in ((0.35, 0), (0.37, 0.15), (0.39, 0.3 + 0.012 * (k % 2)))], "IntMel")
    for z, R in ((0.06, 0.362), (0.23, 0.385)): p.loft([[V((math.cos(a) * (R + e), math.sin(a) * (R + e), z + h)) for e, h in ((0, -0.017), (0.01, -0.017), (0.01, 0.017), (0, 0.017))] for a in [k * math.tau / 32 for k in range(33)]], "IntLatao", caps=False)
    p.cyl((0, 0, 0.02), (0, 0, 0.05), 0.34, "IntCarvalho", n=24)
    for s in (-1, 1): p.box((s * 0.4, 0, 0.31), (0.03, 0.17, 0.09), "IntCarvalho", bevel=0.01)
    p.done("Bacia")
def armariogatos():
    """Curativos: porta com cruz, toalhas e frascos em cima. 0,60 x 0,38 x 0,80."""
    p = Peca(); p.box((0, 0, 0.42), (0.6, 0.38, 0.7), "IntCreme", bevel=0.015); p.box((0, 0, 0.785), (0.65, 0.42, 0.035), "IntMel", bevel=0.01)
    for x in (-0.25, 0.25):
        for y in (-0.14, 0.14): p.cyl((x, y, 0.08), (x, y, 0), 0.022, "IntCarvalho", 0.016, 8)
    for s in (-1, 1): porta(p, (s * 0.142, -0.195, 0.42), 0.27, 0.6, "IntCreme", "IntLouca"); p.ball((s * 0.035, -0.23, 0.42), 0.016, "IntLatao", 8, 6)
    for d in ((0.045, 0.012, 0.15), (0.15, 0.012, 0.045)): p.box((0, -0.226, 0.6), d, "IntVermelho", bevel=0)
    for i, m in enumerate(("IntPanoRosa", "IntPanoMenta", "IntPanoCreme")): fofo(p, (-0.14, 0, 0.835 + i * 0.062), (0.27 - i * 0.015, 0.28, 0.07), m, 0.3)
    garrafa(p, (0.12, 0.06, 0.8), 0.035, 0.17, "IntVerde"); garrafa(p, (0.21, 0.02, 0.8), 0.03, 0.14, "IntAzul"); pote(p, (0.14, -0.09, 0.8), 0.038, 0.09, "IntCreme", "IntRosa"); p.done("ArmarioGatos")
def caminha(nome="CaminhaGato", R=0.33, m="IntPanoRosa"):
    p = Peca(); rosca(p, (0, 0, 0.085), R - 0.085, 0.085, m, 28, 10); p.cyl((0, 0, 0.01), (0, 0, 0.05), R - 0.08, m, n=24); fofo(p, (0, 0, 0.075), ((R - 0.09) * 2, (R - 0.09) * 2, 0.09), "IntPanoCreme", 1.0, u=22); pata(p, (0, 0, 0.118), 0.09, m, True); p.done(nome)
def potes():
    """Jogo americano com racao e agua."""
    p = Peca(); p.box((0, 0, 0.005), (0.62, 0.32, 0.01), "IntPanoMenta", bevel=0)
    for x, m in ((-0.145, "IntNogal"), (0.145, "IntAgua")): torno(p, (x, 0, 0.01), [(0.12, 0), (0.105, 0.07), (0.09, 0.07), (0.075, 0.03), (0, 0.03)], "IntMostarda" if m == "IntNogal" else "IntAzul", 18); p.cyl((x, 0, 0.045), (x, 0, 0.058), 0.085, m, n=16)
    rn = Random(4)
    for i in range(14): a = rn.random() * 6.28; r = rn.random() * 0.07; p.ball((-0.145 + math.cos(a) * r, math.sin(a) * r, 0.064), 0.014, "IntCarvalho", 6, 4)
    p.done("PotesGato")
def arranhador():
    """Poste baixo de sisal pra casa."""
    p = Peca(); p.box((0, 0, 0.03), (0.42, 0.42, 0.06), "IntPanoMostarda", bevel=0.018); sisal(p, (0, 0, 0.06), 0.5, 0.06); fofo(p, (0, 0, 0.59), (0.26, 0.26, 0.09), "IntPanoMostarda", 0.6)
    cano(p, [(0.1, -0.05, 0.57), (0.16, -0.09, 0.5), (0.165, -0.095, 0.38)], 0.006, "IntVermelho", 5); novelo(p, (0.165, -0.095, 0.34), 0.045); p.done("ArranhadorCasa")
def sisal(p, c, h, r):
    c = V(c); p.cyl(c, c + V((0, 0, h)), r * 0.93, "IntSisal", n=14); k = int(h / 0.032)
    for i in range(k): rosca(p, c + V((0, 0, 0.016 + i * 0.032)), r * 0.93, 0.013, "IntSisal", 12, 4)

# ---------- casa: cozinha ----------
def cozinha():
    """Bancada 2,60 x 0,56: pia a esquerda, fogao a direita (no jogo, -x e +x)."""
    p = Peca(); p.box((0, 0.02, 0.36), (2.6, 0.5, 0.6), "IntSalvia", bevel=0.01); p.box((0, 0.04, 0.035), (2.5, 0.44, 0.07), "IntNogal", bevel=0)
    for x, w in ((-1.0, 0.36), (-0.62, 0.36), (0.0, 0.4), (1.14, 0.28)): porta(p, (x, -0.24, 0.34), w, 0.5, "IntSalvia", pux=(w / 2 - 0.05, 0.14, 1))
    for i in range(3): porta(p, (-0.31, -0.24, 0.17 + i * 0.17), 0.2, 0.155, "IntSalvia", pux="bola")
    p.box((0, 0, 0.675), (2.66, 0.62, 0.045), "IntCreme", bevel=0.014)
    # azulejo do fundo
    for i in range(16):
        for j in range(2): p.box((-1.23 + i * 0.164, 0.285, 0.78 + j * 0.13), (0.155, 0.02, 0.121), ("IntLouca", "IntCreme", "IntLouca", "IntCiano")[(i * 3 + j * 5) % 4], bevel=0)
    # pia de louca, torneira curva, escorredor
    cx = -0.65; p.box((cx, -0.02, 0.7), (0.56, 0.42, 0.02), "IntLouca", bevel=0.008); p.box((cx, -0.02, 0.707), (0.46, 0.32, 0.012), "IntMetal", bevel=0); p.cyl((cx, -0.02, 0.713), (cx, -0.02, 0.717), 0.03, "IntFerro", n=12)
    cano(p, [(cx, 0.22, 0.7), (cx, 0.22, 0.88), (cx, 0.18, 0.95), (cx, 0.09, 0.95), (cx, 0.06, 0.9)], 0.016, "IntLatao"); [p.cyl((cx + s * 0.1, 0.22, 0.7), (cx + s * 0.1, 0.22, 0.75), 0.022, "IntLatao", 0.028, 8) for s in (-1, 1)]
    p.box((-1.13, -0.02, 0.712), (0.32, 0.4, 0.02), "IntMel", bevel=0)
    for i in range(4): p.cyl((-1.23 + i * 0.05, 0.02, 0.82), (-1.215 + i * 0.05, 0.02, 0.82), 0.1, ("IntCreme", "IntCiano")[i % 2], n=18)
    caneca(p, (-1.02, -0.1, 0.72), "IntMostarda"); garrafa(p, (-0.3, 0.2, 0.698), 0.03, 0.17, "IntVerde")
    # fogao: forno com visor, botoes, bocas de ferro
    fx = 0.7; p.box((fx, -0.01, 0.35), (0.6, 0.5, 0.66), "IntCreme", bevel=0.014); p.box((fx, -0.268, 0.3), (0.5, 0.02, 0.36), "IntPreto", bevel=0.006); p.box((fx, -0.281, 0.3), (0.36, 0.01, 0.2), "IntLaranja", bevel=0); puxador(p, (fx, -0.278, 0.5), 0.42, "IntMetal")
    for i in range(4): p.cyl((fx - 0.2 + i * 0.133, -0.262, 0.6), (fx - 0.2 + i * 0.133, -0.29, 0.6), 0.024, "IntFerro", n=10)
    p.box((fx, -0.01, 0.705), (0.6, 0.52, 0.02), "IntFerro", bevel=0.006)
    for sx in (-1, 1):
        for sy in (-1, 1):
            b = V((fx + sx * 0.15, -0.01 + sy * 0.12, 0.716)); p.cyl(b, b + V((0, 0, 0.012)), 0.05, "IntPreto", n=12); rosca(p, b + V((0, 0, 0.022)), 0.085, 0.007, "IntPreto", 16, 5)
            for a in (0, 1): p.box(b + V((0, 0, 0.024)), (0.17, 0.012, 0.01) if a else (0.012, 0.17, 0.01), "IntPreto", bevel=0)
    # chaleira e panela
    k = V((fx - 0.15, 0.11, 0.745)); torno(p, k, [(0, 0), (0.1, 0), (0.112, 0.04), (0.09, 0.12), (0.04, 0.155), (0, 0.16)], "IntVermelho", 18); p.ball(k + V((0, 0, 0.175)), 0.02, "IntNogal", 8, 6); cano(p, [k + V((-0.08, 0, 0.13)), k + V((-0.07, 0, 0.23)), k + V((0.07, 0, 0.23)), k + V((0.08, 0, 0.13))], 0.01, "IntNogal", 6); p.cyl(k + V((0.08, 0, 0.06)), k + V((0.17, 0, 0.13)), 0.024, "IntVermelho", 0.013, 8)
    q = V((fx + 0.15, -0.13, 0.745)); torno(p, q, [(0, 0), (0.095, 0), (0.1, 0.1), (0.092, 0.1), (0.09, 0.03), (0, 0.03)], "IntAzul", 18); p.cyl(q + V((0, 0, 0.075)), q + V((0, 0, 0.08)), 0.09, "IntLaranja", n=16); [p.box(q + V((s * 0.12, 0, 0.085)), (0.05, 0.04, 0.014), "IntFerro", bevel=0) for s in (-1, 1)]
    # tabua com pao, colheres
    p.box((0.13, -0.06, 0.708), (0.38, 0.24, 0.022), "IntCarvalho", bevel=0.006); fofo(p, (0.08, -0.05, 0.765), (0.24, 0.13, 0.11), "IntPao", 0.7)
    for i in range(3): p.box((0.02 + i * 0.05, -0.05, 0.818), (0.01, 0.09, 0.008), "IntCreme", rot=(0, 0, 0.4), bevel=0)
    torno(p, (0.29, 0.17, 0.698), [(0, 0), (0.05, 0), (0.055, 0.13), (0.045, 0.13), (0.04, 0.03), (0, 0.03)], "IntTerracota", 12)
    for i in range(4): a = i * 1.6; t = V((0.29 + math.cos(a) * 0.05, 0.17 + math.sin(a) * 0.03, 0.95)); p.cyl((0.29, 0.17, 0.75), t, 0.007, "IntMel", n=6); p.ball(t, (0.022, 0.01, 0.034), "IntMel", 8, 6)
    planta(p, (1.18, 0.12, 0.698), 0.75, Random(9), "IntMostarda", 10); p.done("Cozinha")
def geladeira():
    p = Peca(); G = "IntCiano"; p.box((0, 0.02, 0.78), (0.66, 0.54, 1.42), G, bevel=0.075)
    for z, h in ((0.56, 0.9), (1.26, 0.4)): p.box((0, -0.262, z), (0.62, 0.05, h), G, bevel=0.022); cano(p, [(-0.24, -0.285, z + h * 0.32), (-0.24, -0.33, z + h * 0.28), (-0.24, -0.33, z + h * 0.02), (-0.24, -0.285, z - h * 0.02)], 0.013, "IntLatao", 8)
    p.box((0, -0.29, 1.4), (0.16, 0.01, 0.035), "IntLatao", bevel=0)
    for x in (-0.25, 0.25):
        for y in (-0.17, 0.2): p.cyl((x, y, 0.08), (x, y, 0), 0.025, "IntFerro", 0.018, 8)
    for x, z, m, t in ((0.1, 0.85, "IntCreme", 0.08), (0.22, 0.72, "IntMostarda", -0.1), (0.04, 0.66, "IntRosa", 0.05)): p.box((x, -0.291, z), (0.11, 0.004, 0.13), m, rot=(0, t, 0), bevel=0); p.ball((x, -0.296, z + 0.05), 0.012, "IntVermelho", 8, 5)
    pata(p, (0.19, -0.292, 0.93), 0.045, "IntVermelho"); cesto(p, (0.1, 0.03, 1.49), 0.14, 0.13); [p.ball((0.1 + math.cos(i * 1.6) * 0.06, 0.03 + math.sin(i * 1.6) * 0.06, 1.6), 0.048, ("IntVermelho", "IntLaranja")[i % 2], 9, 6) for i in range(4)]; p.done("GeladeiraIzzy")
def prateleiracozinha():
    """Prateleira de parede: potes, livro de receitas, plantinha e canecas penduradas."""
    p = Peca(); rn = Random(6); p.box((0, 0, 0), (1.9, 0.24, 0.035), "IntCarvalho", bevel=0.01)
    for x in (-0.75, 0.75): p.box((x, 0.03, -0.075), (0.03, 0.16, 0.03), "IntFerro", rot=(0.7, 0, 0), bevel=0); p.box((x, 0.105, -0.08), (0.03, 0.015, 0.17), "IntFerro", bevel=0)
    for i, m in enumerate(("IntPao", "IntCreme", "IntNogal", "IntMostarda")): pote(p, (-0.82 + i * 0.17, 0, 0.018), 0.065, 0.2 - i % 2 * 0.04, m)
    livros(p, -0.12, 0.2, 0.02, 0.018, 0.22, rn, 0.15); planta(p, (0.36, 0, 0.018), 0.75, rn, "IntCreme", 11, 0.8); [torno(p, (0.63, 0, 0.018 + i * 0.03), [(0, 0), (0.05, 0), (0.095, 0.05), (0.085, 0.05), (0.045, 0.01), (0, 0.01)], ("IntAzul", "IntCreme", "IntMostarda")[i], 16) for i in range(3)]; lata(p, (0.84, 0, 0.018), 0.05, 0.13, "IntVermelho")
    for i, m in enumerate(("IntVermelho", "IntCreme", "IntVerde", "IntMostarda")): x = -0.45 + i * 0.3; p.cyl((x, -0.04, -0.018), (x, -0.04, -0.05), 0.005, "IntLatao", n=6); caneca(p, (x - 0.06, -0.04, -0.14), m)
    p.done("PrateleiraCozinha")
def mesacozinha():
    p = Peca(); torno(p, (0, 0, 0.505), [(0, 0), (0.4, 0), (0.425, 0.012), (0.425, 0.035), (0.41, 0.045), (0, 0.045)], "IntMel", 30); torno(p, (0, 0, 0), [(0, 0.51), (0.09, 0.5), (0.05, 0.42), (0.07, 0.3), (0.045, 0.2), (0.065, 0.12), (0.06, 0.05), (0, 0.05)], "IntCarvalho", 14)
    for k in range(4): a = k * math.pi / 2 + 0.78; cano(p, [(math.cos(a) * 0.05, math.sin(a) * 0.05, 0.1), (math.cos(a) * 0.17, math.sin(a) * 0.17, 0.07), (math.cos(a) * 0.27, math.sin(a) * 0.27, 0.02)], 0.026, "IntCarvalho", 8)
    p.cyl((0, 0, 0.55), (0, 0, 0.554), 0.2, "IntPanoCreme", n=24); rosca(p, (0, 0, 0.553), 0.2, 0.008, "IntPanoVinho", 28, 5)
    for s in (-1, 1): torno(p, (s * 0.27, -0.03, 0.55), [(0, 0), (0.06, 0), (0.1, 0.016), (0.09, 0.016), (0.055, 0.006), (0, 0.006)], "IntCiano" if s > 0 else "IntLouca", 18)
    caneca(p, (0.16, -0.25, 0.55), "IntMostarda"); [p.ball((-0.28 + i * 0.045, -0.03 + i % 2 * 0.03, 0.575), 0.024, "IntPao", 8, 5) for i in range(3)]; p.done("MesaCozinha")

# ---------- casa: bau, estacao ----------
def baucaixa():
    p = Peca(); p.box((0, 0, 0.21), (0.9, 0.55, 0.38), "IntCarvalho", bevel=0.012)
    for i in range(1, 4): [p.box((0, s * 0.276, 0.02 + i * 0.095), (0.86, 0.006, 0.008), "IntNogal", bevel=0) for s in (-1, 1)]
    for x in (-0.32, 0.32): p.box((x, 0, 0.21), (0.075, 0.572, 0.385), "IntFerro", bevel=0); [p.ball((x, -0.29, z), 0.013, "IntLatao", 8, 5) for z in (0.08, 0.2, 0.32)]
    for sx in (-1, 1):
        for sy in (-1, 1): p.box((sx * 0.43, sy * 0.255, 0.03), (0.07, 0.07, 0.07), "IntFerro", bevel=0.01)
        rosca_v(p, (sx * 0.468, 0, 0.24), 0.055, 0.01, "IntLatao")
    pata(p, (0, -0.28, 0.17), 0.075, "IntLatao"); p.done("BauCaixa")
def rosca_v(p, c, R, r, m): cano(p, [V(c) + V((0, math.cos(a) * R, -abs(math.sin(a)) * R)) for a in [k * math.pi / 8 for k in range(9)]], r, m, 6)
def bautampa():
    """Tampa abaulada. Origem na dobradica: meio da peca 0,27 a frente dela."""
    p = Peca(); y0 = -0.27; arco = lambda R, x: [V((x, y0 + math.cos(a) * R, math.sin(a) * R * 0.62)) for a in [math.pi * k / 10 for k in range(11)]]
    p.loft([arco(0.29, x) for x in (-0.46, 0.46)], "IntMel")
    for x in (-0.32, 0.32): p.loft([arco(0.3, x + s * 0.038) for s in (-1, 1)], "IntFerro")
    for x in (-0.45, 0.45): p.loft([arco(0.298, x + s * 0.02) for s in (-1, 1)], "IntCarvalho")
    p.box((0, y0 - 0.295, 0.005), (0.13, 0.03, 0.14), "IntLatao", bevel=0.008); p.cyl((0, y0 - 0.309, 0), (0, y0 - 0.316, 0), 0.018, "IntNogal", n=10); p.done("BauTampa")
def estacao():
    """Em volta do teclado do morador (que e da Unity): mousepad, fone, notas, planta e quadrinho. Origem no meio do tampo."""
    p = Peca(); p.box((0.05, -0.19, 0.004), (0.86, 0.26, 0.008), "IntPanoMenta", bevel=0)
    planta(p, (-0.76, 0.2, 0), 0.62, Random(8), "IntCreme", 9); c = V((0.76, 0.02, 0)); p.cyl(c, c + V((0, 0, 0.015)), 0.06, "IntFerro", n=14); p.cyl(c, c + V((0, 0, 0.24)), 0.009, "IntFerro", n=8)
    cano(p, [c + V((math.cos(a) * 0.075, 0, 0.18 + math.sin(a) * 0.085)) for a in [k * math.pi / 8 for k in range(9)]], 0.011, "IntVermelho", 6); [fofo(p, c + V((s * 0.075, 0, 0.16)), (0.045, 0.085, 0.09), "IntPreto", 0.7) for s in (-1, 1)]
    for i in range(4): p.box((-0.62 + i % 2 * 0.085, 0.03 - i // 2 * 0.085, 0.004), (0.075, 0.075, 0.006), ("IntMostarda", "IntRosa", "IntPanoMenta", "IntCreme")[i], rot=(0, 0, 0.1 * i - 0.15), bevel=0)
    p.done("EstacaoItens")

# ---------- casa: quarto ----------
def cama():
    p = Peca(); M = "IntCarvalho"
    for s in (-1, 1): p.box((s * 0.79, -0.02, 0.2), (0.06, 2.06, 0.17), M, bevel=0.014); [p.cyl((s * 0.76, y, 0.14), (s * 0.77, y * 1.01, 0), 0.042, M, 0.028, 10) for y in (-0.98, 0.98)]
    p.box((0, -1.03, 0.24), (1.64, 0.07, 0.25), M, bevel=0.018); p.box((0, 0, 0.16), (1.52, 2.0, 0.08), "IntNogal", bevel=0)
    # cabeceira com almofadas e pinhas
    p.box((0, 1.04, 0.52), (1.66, 0.07, 0.86), M, bevel=0.02); p.box((0, 1.03, 0.97), (1.74, 0.11, 0.06), "IntMel", bevel=0.016)
    for i in range(3): p.box((-0.52 + i * 0.52, 0.998, 0.64), (0.44, 0.02, 0.5), "IntMel", bevel=0.007)
    for s in (-1, 1): p.cyl((s * 0.85, 1.04, 0), (s * 0.85, 1.04, 1.03), 0.045, M, n=12); p.ball((s * 0.85, 1.04, 1.07), 0.055, "IntMel", 12, 8)
    fofo(p, (0, 0, 0.33), (1.52, 2.0, 0.26), "IntPanoCreme", 0.12, u=24)
    # colcha: cai dos lados em ondas, com barra
    N = 30; rs = []
    for i in range(N + 1):
        y = -1.0 + 1.42 * i / N; o = 0.012 * math.sin(i * 1.1); k = 0.008 * math.sin(i * 0.7 + 1)
        rs.append([V((x, y, z)) for x, z in ((-0.8 - o, 0.2), (-0.805 - o * 0.6, 0.34), (-0.775, 0.445), (-0.6, 0.482 + k), (-0.25, 0.49 - k), (0.1, 0.484 + k), (0.45, 0.49 - k), (0.65, 0.48), (0.775, 0.445), (0.805 + o * 0.6, 0.34), (0.8 + o, 0.2), (0.7, 0.21), (0, 0.3), (-0.7, 0.21))])
    p.loft(rs, "ColchaIzzy")
    fofo(p, (0, 0.44, 0.472), (1.6, 0.3, 0.085), "IntPanoCreme", 0.2, u=20)
    for i in range(5): p.box((-0.6 + i * 0.3, -0.25, 0.492), (0.012, 1.1, 0.008), "IntPanoCreme", bevel=0)
    for i in range(4): p.box((0, -0.75 + i * 0.33, 0.492), (1.45, 0.012, 0.008), "IntPanoCreme", bevel=0)
    for i in range(5): p.box((0, -0.9 + i * 0.075, 0.503), (1.5, 0.07, 0.022), ("IntPanoMostarda", "IntPanoCreme")[i % 2], bevel=0)
    for s in (-1, 1): fofo(p, (s * 0.37, 0.76, 0.52), (0.66, 0.42, 0.17), "IntPanoCreme", 0.4, (0.25, 0, s * 0.05)); fofo(p, (s * 0.34, 0.62, 0.56), (0.42, 0.16, 0.34), ("IntPanoLilas", "IntPanoMostarda")[s > 0], 0.4, (-0.75, 0, s * -0.12))
    # gato de pano
    g = V((-0.5, 0.28, 0.56)); fofo(p, g, (0.17, 0.13, 0.17), "IntPanoMostarda", 0.9); fofo(p, g + V((0, -0.02, 0.13)), (0.17, 0.13, 0.14), "IntPanoMostarda", 0.9)
    for s in (-1, 1): p.cyl(g + V((s * 0.05, -0.01, 0.18)), g + V((s * 0.065, -0.01, 0.235)), 0.03, "IntPanoMostarda", 0.003, 6); p.ball(g + V((s * 0.035, -0.084, 0.14)), 0.01, "IntTinta", 6, 5)
    p.done("CamaIzzy")
def criado():
    p = Peca(); p.box((0, 0, 0.3), (0.44, 0.4, 0.3), "IntMel", bevel=0.014); p.box((0, 0, 0.465), (0.49, 0.44, 0.03), "IntCarvalho", bevel=0.01); porta(p, (0, -0.205, 0.31), 0.37, 0.21, "IntMel", pux="bola")
    for x in (-0.17, 0.17):
        for y in (-0.15, 0.15): p.cyl((x, y, 0.16), (x * 1.08, y * 1.08, 0), 0.025, "IntCarvalho", 0.016, 8)
    p.box((0.13, -0.1, 0.492), (0.15, 0.2, 0.026), "IntVerde", rot=(0, 0, 0.2), bevel=0); p.box((0.13, -0.1, 0.517), (0.14, 0.18, 0.022), "IntTerracota", rot=(0, 0, -0.05), bevel=0); p.done("CriadoMudo")
def comoda():
    p = Peca(); M = "IntMel"; p.box((0, 0.01, 0.46), (1.4, 0.5, 0.7), M, bevel=0.016); p.box((0, 0, 0.825), (1.46, 0.57, 0.035), "IntCarvalho", bevel=0.012); p.box((0, 0.02, 0.1), (1.34, 0.44, 0.05), "IntCarvalho", bevel=0)
    for x in (-0.62, 0.62):
        for y in (-0.19, 0.2): p.cyl((x, y, 0.1), (x * 1.02, y, 0), 0.03, "IntCarvalho", 0.02, 8)
    for i in range(6): x, z = (-0.34, 0.34)[i % 2], 0.24 + i // 2 * 0.225; porta(p, (x, -0.248, z), 0.63, 0.2, "IntCreme", pux=None); [p.ball((x + s * 0.15, -0.285, z), 0.018, "IntLatao", 8, 6) for s in (-1, 1)]
    # em cima: caixinha, porta-retrato do gato, roupa dobrada, plantinha
    z = 0.843; p.box((-0.5, 0, z + 0.05), (0.22, 0.17, 0.1), "IntPanoVinho", bevel=0.012); p.ball((-0.5, -0.09, z + 0.06), 0.014, "IntLatao", 8, 5)
    p.box((-0.14, 0.08, z + 0.12), (0.2, 0.02, 0.24), "IntCarvalho", rot=(-0.15, 0, 0.1), bevel=0.006); p.box((-0.142, 0.066, z + 0.12), (0.155, 0.01, 0.19), "IntPanoMenta", rot=(-0.15, 0, 0.1), bevel=0); p.ball((-0.145, 0.055, z + 0.1), (0.045, 0.008, 0.045), "IntLaranja", 10, 6); [p.cyl((-0.145 + s * 0.028, 0.057, z + 0.13), (-0.145 + s * 0.035, 0.06, z + 0.165), 0.015, "IntLaranja", 0.002, 5) for s in (-1, 1)]
    for i, m in enumerate(("IntPanoLilas", "IntPanoCreme", "IntPanoMostarda")): fofo(p, (0.2, 0, z + 0.03 + i * 0.052), (0.28, 0.24, 0.06), m, 0.3)
    planta(p, (0.55, 0.02, z), 0.85, Random(21), "IntTerracota", 11); p.done("ComodaIzzy")
def penteadeira():
    p = Peca(); M = "IntCarvalho"; p.box((0, 0, 0.485), (1.2, 0.54, 0.05), "IntMel", bevel=0.014); p.box((0, 0.02, 0.41), (1.1, 0.46, 0.11), M, bevel=0.01)
    for x in (-0.53, 0.53):
        for y in (-0.2, 0.21): p.cyl((x, y, 0.4), (x * 1.03, y * 1.04, 0), 0.032, M, 0.018, 10)
    for x in (-0.36, 0.0, 0.36): porta(p, (x, -0.215, 0.41), 0.33, 0.09, "IntMel", pux="bola")
    # espelho oval baixo: nao tapa quem senta
    e = V((0, 0.17, 0.74)); an = [k * math.tau / 28 for k in range(29)]
    p.loft([[e + V((math.cos(a) * (0.2 + 0.018 * math.cos(b)), 0.018 * math.sin(b), math.sin(a) * (0.235 + 0.018 * math.cos(b)))) for b in [j * math.tau / 6 for j in range(6)]] for a in an], "IntLatao", caps=False); p.add([e] + [e + V((math.cos(a) * 0.19, 0, math.sin(a) * 0.225)) for a in an[:-1]], [(0, i + 1, (i + 1) % 28 + 1) for i in range(28)], "IntCiano"); p.add([e + V((0, 0.012, 0))] + [e + V((math.cos(a) * 0.19, 0.012, math.sin(a) * 0.225)) for a in an[:-1]], [(0, (i + 1) % 28 + 1, i + 1) for i in range(28)], M)
    p.box((0, 0.17, 0.515), (0.22, 0.1, 0.02), M, bevel=0.006)
    for i, (x, m) in enumerate(((-0.45, "IntRosa"), (-0.37, "IntLilas"), (-0.29, "IntMostarda"), (-0.42, "IntCiano"))): garrafa(p, (x, 0.1 - i // 3 * 0.12, 0.51), 0.03, 0.13 - i % 2 * 0.03, m, "IntLatao")
    p.box((0.38, 0.08, 0.545), (0.24, 0.17, 0.07), "IntPanoRosa", bevel=0.012); p.box((0.3, -0.12, 0.52), (0.06, 0.12, 0.02), "IntCarvalho", rot=(0, 0, 0.5), bevel=0.006); p.cyl((0.33, -0.07, 0.52), (0.4, 0.04, 0.52), 0.011, "IntCarvalho", n=8); p.done("PenteadeiraIzzy")
def poltrona():
    p = Peca(); S = "IntPoltrona"
    for x in (-0.3, 0.3):
        for y in (-0.26, 0.26): p.cyl((x, y, 0.1), (x * 1.05, y * 1.08, 0), 0.028, "IntNogal", 0.018, 8)
    p.box((0, 0.02, 0.18), (0.7, 0.64, 0.16), S, bevel=0.03); fofo(p, (0, 0.27, 0.52), (0.72, 0.2, 0.72), S, 0.45, (-0.12, 0, 0)); fofo(p, (0, -0.05, 0.33), (0.52, 0.58, 0.17), S, 0.35)
    for s in (-1, 1): fofo(p, (s * 0.32, -0.01, 0.36), (0.17, 0.68, 0.38), S, 0.4)
    for x, z in ((-0.13, 0.62), (0.13, 0.62), (0, 0.74)): p.ball((x, 0.165, z), 0.014, "IntCarvalho", 8, 5)
    fofo(p, (0.03, 0.1, 0.52), (0.36, 0.14, 0.34), "IntPanoVinho", 0.4, (-0.3, 0.1, 0)); p.done("PoltronaIzzy")
def cestovime():
    """Cesto com mantas enroladas."""
    p = Peca(); cesto(p, (0, 0, 0), 0.2, 0.34); [rolo(p, V((x, y, 0.12)), V((x * 1.5, y * 1.5, 0.52)), 0.085, m) for x, y, m in ((-0.085, 0.05, "IntPanoMenta"), (0.09, 0.045, "IntPanoMostarda"), (0, -0.09, "IntPanoLilas"))]; p.done("CestoMantas")
def rolo(p, a, b, r, m):
    """Manta enrolada: corpo e a espiral na ponta."""
    p.cyl(a, b, r, m, n=16); d = (b - a).normalized(); u = d.orthogonal().normalized(); w = d.cross(u); q = [b + d * 0.003 + (u * math.cos(k * 0.9) + w * math.sin(k * 0.9)) * r * (0.12 + 0.82 * k / 17) for k in range(18)]; [p.cyl(g, h, 0.008, "IntPanoCreme", n=4) for g, h in zip(q, q[1:])]
def cestolas():
    p = Peca(); cesto(p, (0, 0, 0), 0.17, 0.2); [novelo(p, (x, y, z), r, m) for x, y, z, r, m in ((-0.07, 0.04, 0.2, 0.075, "IntPanoVinho"), (0.08, 0.03, 0.19, 0.07, "IntPanoMostarda"), (0, -0.08, 0.2, 0.065, "IntPanoMenta"))]; [p.cyl((0.02, 0, 0.2), (0.02 + s * 0.09, 0.05, 0.42), 0.007, "IntMel", 0.004, 6) for s in (-1, 1)]; p.done("CestoLas")
def pilhalivros():
    p = Peca(); rn = Random(2); z = 0
    for i in range(5): h = rn.uniform(0.03, 0.05); p.box((0, 0, z + h / 2), (rn.uniform(0.22, 0.28), 0.19, h * 0.95), LIVROS[(i * 3) % 7], rot=(0, 0, rn.uniform(-0.25, 0.25)), bevel=0); z += h
    caneca(p, (0, 0, z), "IntCreme"); p.done("PilhaLivros")
def abajur(nome, h, r):
    """Pe torneado e cupula de pano. A luz e da Unity."""
    p = Peca(); torno(p, (0, 0, 0), [(0, 0), (r * 0.62, 0), (r * 0.62, 0.02), (r * 0.2, 0.045), (0.014, 0.07), (0.014, h * 0.45), (0.026, h * 0.5), (0.014, h * 0.55), (0.014, h), (0, h)], "IntNogal", 16); t = [(r, h - 0.03), (r * 0.68, h + r * 1.05)]
    torno(p, (0, 0, 0), t, "IntCupula", 24); rosca(p, (0, 0, t[0][1]), r, 0.007, "IntPanoCreme", 24, 5); rosca(p, (0, 0, t[1][1]), r * 0.68, 0.007, "IntPanoCreme", 24, 5); p.cyl((0, 0, t[1][1] - 0.012), (0, 0, t[1][1] - 0.008), r * 0.67, "IntCupula", n=20); p.done(nome)

# ---------- lojas ----------
def mercadoria(p, w, d, z, rn, tipos, alto):
    x = -w / 2 + 0.1
    while x < w / 2 - 0.09:
        t = tipos[rn.randrange(len(tipos))]; m = VIVAS[rn.randrange(5)]; k = min(1, alto / 0.3); passo = 0.15
        for f in range(rn.randint(2, 3) if t != "cesto" else 1):   # o mesmo produto em grupo, como loja arruma
            if x > w / 2 - 0.09: break
            y = -d * 0.12 + rn.uniform(-0.01, 0.01)
            if t == "lata": lata(p, (x, y, z), 0.052, 0.16 * k, m)
            elif t == "pote": pote(p, (x, y, z), 0.06, 0.2 * k, m)
            elif t == "garrafa": garrafa(p, (x, y, z), 0.048, 0.28 * k, m)
            elif t == "caixa": caixinha(p, (x, y, z), (0.125, 0.18, 0.24 * k), m, rz=rn.uniform(-0.05, 0.05))
            elif t == "cesto": x += 0.05; cesto(p, (x, y, z), 0.115, 0.12, n=14); [p.ball((x + math.cos(i * 1.5) * 0.055, y + math.sin(i * 1.5) * 0.055, z + 0.12), 0.045, "IntPao", 8, 5) for i in range(5)]; passo = 0.21
            x += passo
        x += 0.035
def estantemercado(nome, w, semente):
    p = Peca(); rn = Random(semente); zs = estante(p, w, 1.5, 0.46, 3)
    for i, z in enumerate(zs): mercadoria(p, w - 0.08, 0.46, z, rn, (("caixa", "garrafa"), ("lata", "pote"), ("pote", "caixa", "garrafa"), ("cesto", "lata", "pote"))[i], 0.4 if i < 3 else 0.28)
    p.done(nome)
def bancafrutas():
    """Dois degraus de caixotes inclinados, toldinho listrado baixo na frente. 1,40 x 0,78."""
    p = Peca(); rn = Random(5)
    for x in (-0.66, 0.66): p.box((x, 0.05, 0.3), (0.05, 0.62, 0.05), "IntCarvalho", rot=(0.38, 0, 0), bevel=0.008); p.box((x, -0.3, 0.19), (0.055, 0.055, 0.38), "IntCarvalho", bevel=0.008); p.box((x, 0.33, 0.35), (0.055, 0.055, 0.7), "IntCarvalho", bevel=0.008)
    for i in range(10): p.box((-0.63 + i * 0.14, -0.335, 0.3), (0.138, 0.015, 0.13), ("IntVerde", "IntCreme")[i % 2], bevel=0)
    for j, tipos in enumerate((("maca", "laranja", "pera"), ("limao", "maca", "laranja"))):
        for i, t in enumerate(tipos):
            P = engradado(p, (-0.45 + i * 0.45, -0.15 + j * 0.36, 0.34 + j * 0.2), 0.42, 0.34, 0.13, 0.36)
            for a in range(4):
                for b in range(3): fruta(p, P(-0.14 + a * 0.093 + rn.uniform(-0.008, 0.008), -0.1 + b * 0.1, 0.1 + rn.uniform(0, 0.012)), 0.049, t)
            for a in range(2): fruta(p, P(-0.05 + a * 0.1, 0.02, 0.17), 0.049, t)
            p.box(P(0, -0.185, 0.09), (0.13, 0.012, 0.08), "IntCreme", rot=(0.36, 0, 0), bevel=0); p.box(P(0, -0.193, 0.09), (0.08, 0.006, 0.014), "IntTinta", rot=(0.36, 0, 0), bevel=0)
    p.done("BancaFrutas")
def mesapaes():
    """Mesa baixa vista de cima: paes, verduras e ovos em cestos. 1,50 x 0,56."""
    p = Peca(); rn = Random(12); p.box((0, 0, 0.6), (1.5, 0.56, 0.045), "IntMel", bevel=0.014); p.box((0, 0, 0.2), (1.32, 0.44, 0.03), "IntMel", bevel=0)
    for x in (-0.68, 0.68):
        for y in (-0.22, 0.22): p.box((x, y, 0.29), (0.06, 0.06, 0.58), "IntCarvalho", bevel=0.01)
    p.box((0, 0, 0.627), (0.5, 0.6, 0.01), "IntPanoVinho", bevel=0); [p.box((0, s * 0.302, 0.54), (0.5, 0.01, 0.18), "IntPanoVinho", bevel=0) for s in (-1, 1)]
    cesto(p, (-0.49, 0, 0.625), 0.2, 0.13); [fofo(p, (-0.56 + i * 0.07, (-0.03, 0.04)[i % 2], 0.79 + i % 2 * 0.01), (0.085, 0.3, 0.085), "IntPao", 0.8, (0.1, 0, 0.25 - i * 0.16)) for i in range(3)]
    cesto(p, (0, 0, 0.632), 0.19, 0.11); [p.ball((math.cos(i * 1.05) * 0.1, math.sin(i * 1.05) * 0.1, 0.76), (0.062, 0.062, 0.048), "IntPao", 10, 6) for i in range(6)]; p.ball((0, 0, 0.79), (0.065, 0.065, 0.05), "IntPao", 10, 6)
    P = engradado(p, (0.5, 0, 0.625), 0.42, 0.42, 0.13)
    for i in range(3): c = P(-0.11 + i * 0.11, 0.08, 0.13); p.ball(c, (0.07, 0.07, 0.055), "IntFolha", 9, 6); [p.ball(c + V((math.cos(a) * 0.045, math.sin(a) * 0.045, 0.012)), (0.045, 0.045, 0.05), "IntFolhaEscura", 7, 5) for a in (0.5, 2.1, 3.7, 5.3)]
    for i in range(5): a = P(-0.13 + i * 0.065, -0.17, 0.12); p.cyl(a, a + V((0, 0.17, 0.01)), 0.012, "IntLaranja", 0.027, 8); p.ball(a + V((0, 0.19, 0.02)), (0.02, 0.035, 0.018), "IntFolha", 6, 5)
    for i in range(3): saco_farinha(p, (-0.42 + i * 0.42, 0, 0.215), rn)
    p.done("MesaPaes")
def cantofeira():
    """Caixote de batatas, caixote virado com abobora e saco de farinha. 1,20 x 0,62."""
    p = Peca(); rn = Random(8); P = engradado(p, (-0.32, -0.02, 0), 0.52, 0.46, 0.26); p.box((-0.32, -0.02, 0.1), (0.48, 0.42, 0.16), "IntNogal", bevel=0)
    for a in range(5):
        for b in range(4): c = P(-0.19 + a * 0.095 + rn.uniform(-0.015, 0.015), -0.15 + b * 0.1, 0.215 + rn.uniform(0, 0.03)); p.ball(c, (0.058, 0.047, 0.043), "IntPao", 8, 6)
    saco_farinha(p, (0.13, 0.12, 0), rn); engradado(p, (0.42, -0.03, 0), 0.34, 0.4, 0.2); p.box((0.42, -0.03, 0.21), (0.36, 0.42, 0.025), "IntMel", bevel=0)
    for k in range(9): a = k * math.tau / 9; p.ball((0.42 + math.cos(a) * 0.075, -0.03 + math.sin(a) * 0.075, 0.325), (0.065, 0.065, 0.1), "IntLaranja", 8, 6)
    p.cyl((0.42, -0.03, 0.4), (0.44, -0.04, 0.475), 0.02, "IntFolhaEscura", 0.014, 8); p.done("CantoFeira")
def saco_farinha(p, c, rn): x, y, z = c; fofo(p, (x, y, z + 0.13), (0.3, 0.32, 0.27), "IntPanoCreme", 0.6); rosca(p, (x, y, z + 0.25), 0.075, 0.025, "IntPanoCreme", 14, 6); p.box((x, y - 0.158, z + 0.13), (0.13, 0.012, 0.09), "IntVerde", bevel=0)
def balcao(p, w, d, h, corpo, tampo, filete, n=3):
    p.box((0, 0, h / 2), (w, d, h - 0.04), corpo, bevel=0.012); p.box((0, 0, 0.05), (w + 0.03, d + 0.03, 0.1), filete, bevel=0.01); p.box((0, 0, h - 0.02), (w + 0.1, d + 0.1, 0.055), tampo, bevel=0.018)
    k = (w - 0.1) / n
    for i in range(n): porta(p, (-w / 2 + 0.05 + k * (i + 0.5), -d / 2 - 0.004, h * 0.53), k - 0.04, h * 0.66, corpo, filete)
    for s in (-1, 1): p.box((s * (w / 2 + 0.006), 0, h * 0.53), (0.016, d - 0.16, h * 0.6), filete, bevel=0); p.box((s * (w / 2 + 0.013), 0, h * 0.53), (0.012, d - 0.26, h * 0.48), corpo, bevel=0)
def registradora(p, c, m="IntVermelho"):
    x, y, z = c; p.box((x, y, z + 0.055), (0.4, 0.32, 0.11), m, bevel=0.018); p.box((x, y - 0.163, z + 0.05), (0.3, 0.012, 0.06), "IntLatao", bevel=0); p.box((x, y + 0.05, z + 0.17), (0.36, 0.2, 0.15), m, rot=(-0.35, 0, 0), bevel=0.02)
    for i in range(12): p.cyl((x - 0.12 + i % 4 * 0.08, y - 0.1 + i // 4 * 0.045, z + 0.13 + i // 4 * 0.018), (x - 0.12 + i % 4 * 0.08, y - 0.106 + i // 4 * 0.045, z + 0.15 + i // 4 * 0.018), 0.014, "IntCreme", n=8)
    p.box((x, y + 0.1, z + 0.285), (0.24, 0.06, 0.09), "IntLatao", bevel=0.012); p.box((x, y + 0.066, z + 0.285), (0.19, 0.008, 0.055), "IntCreme", bevel=0)
def balcaomercado():
    p = Peca(); balcao(p, 1.3, 0.7, 1.0, "IntCarvalho", "IntMel", "IntVerde"); registradora(p, (0.32, 0.02, 1.008))
    # balanca de prato, pote de balas, sacos de papel
    b = V((-0.2, 0.06, 1.008)); p.box(b + V((0, 0, 0.05)), (0.22, 0.18, 0.1), "IntVerde", bevel=0.02); p.cyl(b + V((0, -0.09, 0.055)), b + V((0, -0.1, 0.055)), 0.04, "IntCreme", n=14); p.cyl(b + V((0, 0, 0.1)), b + V((0, 0, 0.14)), 0.015, "IntLatao", n=8); torno(p, b + V((0, 0, 0.135)), [(0, 0), (0.09, 0), (0.15, 0.03), (0.14, 0.03), (0.085, 0.01), (0, 0.01)], "IntLatao", 20); [fruta(p, b + V((x, y, 0.19)), 0.045, "maca") for x, y in ((-0.045, 0), (0.045, 0.015))]
    pote(p, (-0.5, -0.17, 1.008), 0.07, 0.17, "IntRosa", "IntLatao")
    for i in range(3): p.box((-0.51, 0.14 + i * 0.035, 1.1 + i * 0.006), (0.16, 0.024, 0.2 - i * 0.02), "IntPao", rot=(0.06, 0, 0.04 * i), bevel=0)
    p.done("BalcaoMercado")
def quadro(nome, desenho, fundo="IntCreme", w=0.8, h=0.6, moldura="IntCarvalho"):
    """Quadro de parede (o nome comeca com Quadro: a Interior esmaece junto com a parede)."""
    p = Peca(); p.box((0, 0, 0), (w, 0.03, h), fundo, bevel=0)
    for s in (-1, 1): p.box((s * w / 2, -0.008, 0), (0.05, 0.05, h + 0.05), moldura, bevel=0.01); p.box((0, -0.008, s * h / 2), (w, 0.05, 0.05), moldura, bevel=0.01)
    desenho(p); p.done(nome)
def d_lousa(p):   # frutas a giz
    for x, m in ((-0.22, "IntVermelho"), (0.02, "IntLaranja"), (0.25, "IntFolha")): p.ball((x, -0.018, 0.02), (0.085, 0.006, 0.085), m, 16, 6); p.box((x, -0.02, 0.12), (0.012, 0.006, 0.05), "IntCreme", rot=(0, 0.3, 0), bevel=0)
    for i in range(3): p.box((-0.2 + i * 0.22, -0.018, -0.16), (0.14, 0.006, 0.014), "IntCreme", bevel=0)
def d_gato(p, m="IntLaranja"):
    p.ball((0, -0.018, -0.03), (0.17, 0.007, 0.14), m, 20, 6)
    for s in (-1, 1): p.add([(s * 0.15, -0.02, 0.03), (s * 0.05, -0.02, 0.09), (s * 0.135, -0.02, 0.18)], [(0, 1, 2)], m); p.ball((s * 0.06, -0.026, -0.01), (0.017, 0.005, 0.024), "IntTinta", 10, 5); [p.box((s * 0.15, -0.027, -0.05 - k * 0.03), (0.1, 0.004, 0.006), "IntTinta", rot=(0, s * (0.12 - k * 0.24), 0), bevel=0) for k in (0, 1)]
    p.ball((0, -0.027, -0.055), (0.016, 0.005, 0.011), "IntRosa", 8, 5)
def d_vet(p):
    d_gato(p, "IntCiano"); [p.box((0.27, -0.02, 0.17), d, "IntVermelho", bevel=0) for d in ((0.03, 0.008, 0.1), (0.1, 0.008, 0.03))]; pata(p, (-0.27, -0.02, 0.17), 0.045, "IntVermelho")
def prateleiraparede():
    """Prateleira de parede do mercado: latas e trancas de alho."""
    p = Peca(); rn = Random(31); p.box((0, 0, 0), (1.3, 0.24, 0.035), "IntCarvalho", bevel=0.01); [p.box((x, 0.04, -0.07), (0.03, 0.16, 0.03), "IntFerro", rot=(0.7, 0, 0), bevel=0) for x in (-0.5, 0.5)]; mercadoria(p, 1.26, 0.24, 0.018, rn, ("lata", "pote"), 0.26); p.done("PrateleiraMercado")

def brinquedos(p, x, y, z, rn):
    cesto(p, (x, y, z), 0.13, 0.11, n=14); [novelo(p, (x + math.cos(i * 1.6) * 0.06, y + math.sin(i * 1.6) * 0.06, z + 0.12), 0.05, ("IntPanoVinho", "IntPanoMostarda", "IntPanoMenta", "IntPanoLilas")[i]) for i in range(4)]
def ratinho(p, c, m, rz=0):
    c = V(c); d = V((math.cos(rz), math.sin(rz), 0)); l = V((-d.y, d.x, 0)); p.ball(c + V((0, 0, 0.032)), (0.05, 0.05, 0.034), m, 10, 6); p.ball(c + d * 0.045 + V((0, 0, 0.03)), 0.022, m, 8, 5); [p.ball(c + d * 0.02 + l * s * 0.03 + V((0, 0, 0.062)), (0.018, 0.018, 0.018), "IntRosa", 7, 5) for s in (-1, 1)]; cano(p, [c - d * 0.045 + V((0, 0, 0.02)), c - d * 0.1 + l * 0.02 + V((0, 0, 0.012))], 0.005, "IntRosa", 5)
def estantepet():
    """So o que o pet shop vende: sache, brinquedos, sementes e curativo. 1,40 x 0,46 x 1,25."""
    p = Peca(); rn = Random(7); zs = estante(p, 1.4, 1.2, 0.46, 3, "IntMel", "IntPanoMenta"); y = -0.06
    for i in range(6): fofo(p, (-0.52 + i * 0.13, y, zs[0] + 0.1), (0.115, 0.05, 0.19), ("IntVermelho", "IntAzul")[i // 3], 0.25, (-0.12, 0, 0)); p.box((-0.52 + i * 0.13, y - 0.032, zs[0] + 0.1), (0.075, 0.006, 0.07), "IntCreme", rot=(-0.12, 0, 0), bevel=0)
    for i in range(2): caixinha(p, (0.33 + i * 0.2, y, zs[0]), (0.17, 0.2, 0.17), "IntCreme", "IntCreme"); [p.box((0.33 + i * 0.2, y - 0.106, zs[0] + 0.09), d, "IntVermelho", bevel=0) for d in ((0.03, 0.006, 0.09), (0.09, 0.006, 0.03))]
    brinquedos(p, -0.45, y, zs[1], rn); [ratinho(p, (-0.16 + i * 0.14, y - 0.03 + i % 2 * 0.06, zs[1]), ("IntFerro", "IntLouca", "IntMetal")[i], 1.9 - i * 0.4) for i in range(3)]
    torno(p, (0.45, y, zs[1]), [(0, 0), (0.07, 0), (0.08, 0.15), (0.07, 0.15), (0.06, 0.03), (0, 0.03)], "IntMostarda", 14)
    for i in range(5): a = i * 1.26; t = V((0.45 + math.cos(a) * 0.09, y + math.sin(a) * 0.05, zs[1] + 0.29)); p.cyl((0.45, y, zs[1] + 0.05), t, 0.006, "IntCarvalho", n=5); p.ball(t, (0.022, 0.012, 0.04), ("IntVermelho", "IntVerde", "IntAzul")[i % 3], 7, 5)
    for i in range(8): x = -0.55 + i * 0.155; m = ("IntMostarda", "IntPao", "IntLaranja", "IntVerde")[i // 2]; p.box((x, y - 0.03, zs[2] + 0.095), (0.12, 0.02, 0.17), m, rot=(-0.14, 0, 0), bevel=0); p.box((x, y - 0.044, zs[2] + 0.1), (0.085, 0.006, 0.09), "IntCreme", rot=(-0.14, 0, 0), bevel=0); p.ball((x, y - 0.05, zs[2] + 0.1), (0.018, 0.006, 0.032), "IntFolhaEscura", 7, 5)
    p.done("EstantePet")
def pilharacao():
    p = Peca(); saco(p, (-0.5, 0.02, 0), (0.44, 0.3, 0.74), "IntVermelho", "IntVermelho"); saco(p, (0, 0.04, 0), (0.44, 0.3, 0.78), "IntMostarda", "IntNogal"); saco(p, (0.5, 0.02, 0), (0.44, 0.3, 0.72), "IntAzul", "IntAzul"); saco(p, (-0.24, -0.27, 0), (0.33, 0.22, 0.46), "IntMostarda", "IntNogal"); saco(p, (0.22, -0.28, 0), (0.33, 0.22, 0.44), "IntVermelho", "IntVermelho"); p.done("PilhaRacao")
def arvoregato():
    """Torre de gato: toca, dois postes de sisal, rede de descanso e pompom."""
    p = Peca(); L = "IntPanoLilas"; p.box((0, 0, 0.04), (0.92, 0.86, 0.08), L, bevel=0.022); sisal(p, (-0.27, 0.2, 0.08), 1.2, 0.055); sisal(p, (0.28, 0.2, 0.08), 0.74, 0.055)
    # toca com porta redonda
    n = 20; o = V((0.2, -0.13, 0.08)); w = 0.42; p.box(o + V((0, 0, 0.36)), (w + 0.03, 0.42, 0.03), L, bevel=0.01); p.box(o + V((0, 0.19, 0.18)), (w, 0.03, 0.36), L, bevel=0); [p.box(o + V((s * (w / 2 - 0.015), 0, 0.18)), (0.03, 0.4, 0.36), L, bevel=0) for s in (-1, 1)]
    vs = []; fs = []
    for k in range(n): a = k * math.tau / n + math.tau / n / 2; q = max(abs(math.cos(a)), abs(math.sin(a))); vs += [o + V((math.cos(a) * 0.13, -0.2, 0.17 + math.sin(a) * 0.13)), o + V((math.cos(a) / q * w / 2, -0.2, 0.18 + math.sin(a) / q * 0.18))]; fs.append((k * 2, k * 2 + 1, (k * 2 + 3) % (2 * n), (k * 2 + 2) % (2 * n)))
    p.add(vs, fs, L); cano(p, [o + V((math.cos(a) * 0.13, -0.205, 0.17 + math.sin(a) * 0.13)) for a in [k * math.tau / 20 for k in range(21)]], 0.014, "IntPanoCreme", 6); fofo(p, o + V((0, 0, 0.04)), (0.36, 0.34, 0.07), "IntPanoCreme", 0.5)
    for x, y, z, R in ((-0.27, 0.12, 1.28, 0.25), (0.28, 0.16, 0.83, 0.21)): p.cyl((x, y, z), (x, y, z + 0.03), R, L, n=24); rosca(p, (x, y, z + 0.055), R - 0.045, 0.045, L, 24, 8); fofo(p, (x, y, z + 0.055), (R * 1.6, R * 1.6, 0.06), "IntPanoCreme", 1.0, u=18)
    p.cyl((-0.27, -0.1, 1.28), (-0.27, -0.1, 1.04), 0.004, "IntVermelho", n=5); novelo(p, (-0.27, -0.1, 1.0), 0.05); pata(p, (-0.25, -0.2, 0.083), 0.13, "IntPanoCreme", True); p.done("ArvoreGato")
def balcaopet():
    p = Peca(); balcao(p, 1.3, 0.76, 1.0, "IntSalvia", "IntMel", "IntCreme"); pata(p, (0, -0.415, 0.55), 0.17, "IntMostarda"); registradora(p, (-0.38, 0.02, 1.008), "IntAzul"); pote(p, (-0.02, -0.24, 1.008), 0.065, 0.16, "IntPao", "IntVermelho"); p.done("BalcaoPet")
def aquario():
    """Decoracao do balcao: agua, areia, plantas e dois peixes. Vidro proprio."""
    p = Peca(); w, d, h = 0.56, 0.32, 0.36; p.box((0, 0, 0.02), (w + 0.03, d + 0.03, 0.04), "IntCarvalho", bevel=0.01); [p.box((0, k * d / 2, h), (w + 0.03, 0.025, 0.025), "IntCarvalho", bevel=0) for k in (-1, 1)]; [p.box((k * w / 2, 0, h), (0.025, d, 0.025), "IntCarvalho", bevel=0) for k in (-1, 1)]; p.box((0, d / 2 - 0.02, 0.19), (w - 0.02, 0.01, 0.28), "IntAgua", bevel=0); p.box((0, 0, 0.065), (w - 0.03, d - 0.03, 0.05), "IntPao", bevel=0)
    for i in range(9): x = -0.22 + i * 0.055; [p.ball((x + math.sin(i + k) * 0.012, 0.06 - i % 3 * 0.03, 0.12 + k * 0.045), (0.014, 0.008, 0.032), ("IntFolha", "IntFolhaEscura")[i % 2], 6, 5) for k in range(2 + i % 3)]
    p.ball((0.13, 0.02, 0.1), (0.06, 0.05, 0.045), "IntMetal", 8, 6)
    for x, y, z, m, s in ((-0.1, -0.07, 0.21, "IntLaranja", 1), (0.12, -0.04, 0.26, "IntVermelho", -1)): p.ball((x, y, z), (0.062, 0.022, 0.038), m, 10, 6); p.add([(x - s * 0.045, y, z), (x - s * 0.105, y, z + 0.04), (x - s * 0.105, y, z - 0.04)], [(0, 1, 2)], m, both=False); p.ball((x + s * 0.026, y - 0.012, z + 0.006), 0.005, "IntPreto", 6, 4)
    p.box((0, 0, 0.19), (w, d, 0.3), "IntVidro", bevel=0); p.done("Aquario")
def banhopet():
    """Tina alta de banho com chuveirinho, toalha e frascos. 1,00 x 0,56."""
    p = Peca(); p.box((0, 0, 0.27), (0.94, 0.5, 0.46), "IntSalvia", bevel=0.012); [porta(p, (s * 0.23, -0.255, 0.27), 0.42, 0.4, "IntSalvia", "IntCreme", (s * -0.15, 0.1, 1)) for s in (-1, 1)]; p.box((0, 0, 0.03), (0.88, 0.44, 0.06), "IntNogal", bevel=0)
    R = lambda a, k, z: V((math.copysign(abs(math.cos(a)) ** 0.5, math.cos(a)) * 0.5 * k, math.copysign(abs(math.sin(a)) ** 0.5, math.sin(a)) * 0.28 * k, z)); an = [i * math.tau / 28 for i in range(28)]
    p.loft([[R(a, k, z) for a in an] for k, z in ((0.88, 0.5), (0.98, 0.6), (1.0, 0.74), (1.03, 0.76), (0.97, 0.765), (0.92, 0.7), (0.86, 0.56))], "IntLouca", caps=False); p.add([R(a, 0.9, 0.68) for a in an], [tuple(range(28))], "IntAgua"); p.add([R(a, 0.87, 0.51) for a in an], [tuple(range(28))], "IntLouca")
    rn = Random(3); [p.ball((rn.uniform(-0.3, 0.12), rn.uniform(-0.13, 0.13), 0.69), rn.uniform(0.035, 0.07), "IntCreme", 9, 6) for _ in range(9)]
    cano(p, [(0.4, 0.2, 0.74), (0.4, 0.23, 0.98), (0.33, 0.2, 1.05), (0.22, 0.12, 1.0)], 0.016, "IntLatao"); p.cyl((0.225, 0.123, 1.003), (0.19, 0.095, 0.97), 0.022, "IntLatao", 0.045, 12)
    for i in range(4): p.box((-0.503, -0.09 + i * 0.06, 0.64), (0.014, 0.058, 0.26), ("IntPanoRosa", "IntPanoCreme")[i % 2], bevel=0)
    garrafa(p, (-0.4, 0.21, 0.76), 0.028, 0.15, "IntVerde"); garrafa(p, (-0.31, 0.235, 0.76), 0.026, 0.13, "IntRosa"); p.done("BanhoPet")
def tapetepata():
    p = Peca()
    for x, y, a, b in ((0, 0.22, 0.62, 0.48), (-0.62, -0.2, 0.22, 0.28), (-0.24, -0.52, 0.23, 0.3), (0.24, -0.52, 0.23, 0.3), (0.62, -0.2, 0.22, 0.28)):
        an = [k * math.tau / 28 for k in range(28)]
        for k, z, m in ((1, 0.006, "IntPanoCreme"), (0.87, 0.012, "IntPanoMenta")): p.loft([[V((x + math.cos(t) * a * k, y + math.sin(t) * b * k, h)) for t in an] for h in (0, z)], m)
    p.done("TapetePata")

def mesaexame():
    p = Peca(); p.box((0, 0, 0.05), (0.9, 0.46, 0.07), "IntMetal", bevel=0.018); p.box((0, 0, 0.42), (0.3, 0.24, 0.7), "IntCreme", bevel=0.03); p.box((0, -0.123, 0.45), (0.18, 0.012, 0.3), "IntCiano", bevel=0); p.box((0, 0, 0.79), (1.36, 0.68, 0.05), "IntMetal", bevel=0.016); fofo(p, (0, 0, 0.85), (1.32, 0.64, 0.1), "IntCiano", 0.16, u=24)
    p.box((0.05, 0, 0.902), (0.72, 0.5, 0.012), "IntPanoCreme", bevel=0); p.cyl((0.62, -0.25, 0.87), (0.62, 0.25, 0.87), 0.05, "IntPanoCreme", n=14); p.done("MesaExame")
def armariovet():
    """Portas de vidro em cima, gavetas embaixo. 2,20 x 0,45 x 1,80."""
    p = Peca(); rn = Random(17); w, d = 2.2, 0.45; p.box((0, 0, 0.4), (w, d, 0.72), "IntCreme", bevel=0.012); p.box((0, 0, 0.03), (w - 0.06, d - 0.05, 0.06), "IntFerro", bevel=0); p.box((0, 0, 0.78), (w + 0.05, d + 0.04, 0.045), "IntMel", bevel=0.012)
    for i in range(4):
        x = -w / 2 + w * (i + 0.5) / 4
        if i in (0, 3): porta(p, (x, -d / 2 - 0.004, 0.41), w / 4 - 0.03, 0.62, "IntCreme", "IntLouca", (0.19 if i == 0 else -0.19, 0.12, 1))
        else: [porta(p, (x, -d / 2 - 0.004, 0.205 + j * 0.205), w / 4 - 0.03, 0.19, "IntCreme", "IntLouca", (0, 0)) for j in range(3)]
    p.box((0, d / 2 - 0.02, 1.3), (w, 0.03, 1.0), "IntCiano", bevel=0); [p.box((s * (w / 2 - 0.02), 0.06, 1.3), (0.04, d - 0.12, 1.0), "IntCreme", bevel=0.008) for s in (-1, 0, 1)]; p.box((0, 0.05, 1.79), (w + 0.05, d - 0.06, 0.05), "IntMel", bevel=0.012)
    for z in (0.81, 1.13, 1.46):
        if z > 0.9: p.box((0, 0.07, z - 0.012), (w - 0.06, d - 0.15, 0.024), "IntCreme", bevel=0)
        x = -w / 2 + 0.13
        while x < w / 2 - 0.1:
            t = rn.randrange(4); m = ("IntVerde", "IntAzul", "IntCreme", "IntRosa", "IntCiano")[rn.randrange(5)]
            if abs(x) < 0.09: x = 0.1; continue
            if t == 0: garrafa(p, (x, 0.05, z), 0.04, 0.22, m)
            elif t == 1: pote(p, (x, 0.05, z), 0.048, 0.15, m, "IntMetal")
            elif t == 2: caixinha(p, (x, 0.05, z), (0.12, 0.14, 0.15), "IntCreme", "IntVermelho")
            else: fofo(p, (x + 0.03, 0.05, z + 0.05), (0.18, 0.2, 0.1), "IntPanoCreme", 0.4); x += 0.06
            x += 0.14
    for s in (-1, 1): p.box((s * 0.545, -0.165, 1.29), (1.04, 0.014, 0.94), "IntVidro", bevel=0); [p.box((s * 0.545 + k * 0.52, -0.17, 1.29), (0.035, 0.03, 0.96), "IntCreme", bevel=0) for k in (-1, 1)]; [p.box((s * 0.545, -0.17, z), (1.07, 0.03, 0.035), "IntCreme", bevel=0) for z in (0.825, 1.755)]; puxador(p, (s * 0.1, -0.18, 1.25), 0.16, "IntLatao", True)
    p.done("ArmarioVet")
def balcaovet():
    p = Peca(); balcao(p, 1.3, 0.7, 1.0, "IntCreme", "IntMel", "IntCiano"); [p.box((0, -0.375, 0.55), d, "IntVermelho", bevel=0) for d in ((0.07, 0.02, 0.24), (0.24, 0.02, 0.07))]
    # monitor de costas pro cliente, prancheta, estetoscopio
    c = V((0.32, 0.1, 1.008)); p.box(c + V((0, 0, 0.008)), (0.2, 0.15, 0.016), "IntFerro", bevel=0); p.cyl(c, c + V((0, 0, 0.16)), 0.016, "IntFerro", n=8); p.box(c + V((0, 0, 0.27)), (0.44, 0.035, 0.28), "IntFerro", rot=(0.1, 0, 0), bevel=0.01); p.box(c + V((0, 0.02, 0.27)), (0.4, 0.006, 0.24), "IntAgua", rot=(0.1, 0, 0), bevel=0)
    p.box((-0.1, -0.08, 1.016), (0.2, 0.28, 0.014), "IntCarvalho", rot=(0, 0, 0.2), bevel=0); p.box((-0.1, -0.085, 1.026), (0.17, 0.23, 0.006), "IntCreme", rot=(0, 0, 0.2), bevel=0); [p.box((-0.105, -0.13 + i * 0.045, 1.031), (0.11, 0.008, 0.003), "IntTinta", rot=(0, 0, 0.2), bevel=0) for i in range(3)]
    q = V((-0.44, 0.02, 1.02)); cano(p, [q + V((math.cos(a) * 0.1, math.sin(a) * 0.09, 0)) for a in [k * 0.55 for k in range(9)]] + [q + V((0.03, -0.17, 0))], 0.009, "IntPreto", 6); p.cyl(q + V((0.03, -0.17, -0.01)), q + V((0.03, -0.17, 0.014)), 0.032, "IntMetal", n=12); planta(p, (-0.52, 0.22, 1.008), 0.7, Random(14), "IntCiano", 9); p.done("BalcaoVet")
def cadeira():
    p = Peca(); fofo(p, (0, -0.01, 0.31), (0.46, 0.46, 0.09), "IntCiano", 0.35); fofo(p, (0, 0.2, 0.6), (0.44, 0.07, 0.34), "IntCiano", 0.35, (-0.1, 0, 0))
    for x in (-0.19, 0.19): p.cyl((x, -0.18, 0.28), (x * 1.08, -0.21, 0), 0.02, "IntCarvalho", 0.014, 8); cano(p, [(x * 1.08, 0.24, 0), (x, 0.18, 0.28), (x, 0.235, 0.72)], 0.018, "IntCarvalho", 8)
    p.done("CadeiraEspera")
def luminaria():
    """De pe, com braco e foco sobre a mesa de exame."""
    p = Peca(); p.cyl((0, 0, 0), (0, 0, 0.035), 0.17, "IntMetal", 0.15, 20); cano(p, [(0, 0, 0.03), (0, 0, 1.55), (0, -0.1, 1.68), (0, -0.42, 1.6)], 0.018, "IntMetal"); p.cyl((0, -0.42, 1.62), (0, -0.46, 1.5), 0.05, "IntCreme", 0.15, 20); p.cyl((0, -0.459, 1.503), (0, -0.462, 1.495), 0.135, "IntCupula", n=20); p.done("LuminariaExame")
def balanca():
    """Balanca de gato: prato e mostrador num carrinho baixo."""
    p = Peca(); p.box((0, 0, 0.5), (0.56, 0.42, 0.03), "IntMetal", bevel=0.01); p.box((0, 0, 0.2), (0.5, 0.36, 0.02), "IntMetal", bevel=0)
    for x in (-0.25, 0.25):
        for y in (-0.18, 0.18): p.cyl((x, y, 0.5), (x, y, 0.05), 0.013, "IntMetal", n=8); p.ball((x, y, 0.03), 0.03, "IntFerro", 8, 6)
    p.box((0, 0.02, 0.56), (0.28, 0.24, 0.09), "IntCiano", bevel=0.02); p.cyl((0, -0.1, 0.56), (0, -0.108, 0.56), 0.035, "IntCreme", n=14); torno(p, (0, 0.02, 0.61), [(0, 0), (0.17, 0), (0.23, 0.045), (0.22, 0.045), (0.16, 0.012), (0, 0.012)], "IntMetal", 22); [fofo(p, (0, 0, 0.24 + i * 0.06), (0.4, 0.28, 0.07), ("IntPanoMenta", "IntPanoCreme")[i], 0.3) for i in range(2)]; p.done("BalancaGato")

FEITOS = {"SofaIzzy": sofa, "MesaCentro": mesacentro, "TapeteSala": lambda: tapete("TapeteSala", "TapeteSala", 1.1), "TapeteQuarto": lambda: tapete("TapeteQuarto", "TapeteQuarto", 1.05), "Passadeira": passadeira, "MesaNotebook": mesanote,
          "BanquinhoSala": lambda: banquinho("BanquinhoSala", "SofaCasa", 0.34), "BanquinhoQuarto": lambda: banquinho("BanquinhoQuarto", "ColchaIzzy", 0.3), "BancoCozinha": lambda: banquinho("BancoCozinha", "IntPanoMostarda", 0.32), "EstanteLivros": estantelivros,
          "Bacia": bacia, "ArmarioGatos": armariogatos, "CaminhaGato": caminha, "PotesGato": potes, "ArranhadorCasa": arranhador, "Cozinha": cozinha, "GeladeiraIzzy": geladeira, "PrateleiraCozinha": prateleiracozinha, "MesaCozinha": mesacozinha,
          "BauCaixa": baucaixa, "BauTampa": bautampa, "EstacaoItens": estacao, "CamaIzzy": cama, "CriadoMudo": criado, "ComodaIzzy": comoda, "PenteadeiraIzzy": penteadeira, "PoltronaIzzy": poltrona, "CestoMantas": cestovime, "CestoLas": cestolas, "PilhaLivros": pilhalivros,
          "AbajurMesa": lambda: abajur("AbajurMesa", 0.27, 0.15), "AbajurChao": lambda: abajur("AbajurChao", 1.25, 0.2),
          "EstanteMercadoG": lambda: estantemercado("EstanteMercadoG", 2.6, 1), "EstanteMercadoP": lambda: estantemercado("EstanteMercadoP", 1.7, 2), "BancaFrutas": bancafrutas, "MesaPaes": mesapaes, "CantoFeira": cantofeira, "BalcaoMercado": balcaomercado, "PrateleiraMercado": prateleiraparede,
          "QuadroLousa": lambda: quadro("QuadroLousa", d_lousa, "IntFolhaEscura"), "QuadroPet": lambda: quadro("QuadroPet", d_gato, "IntPanoMenta", 0.6, 0.56), "QuadroVet": lambda: quadro("QuadroVet", d_vet, "IntCreme", 0.8, 0.56),
          "EstantePet": estantepet, "PilhaRacao": pilharacao, "ArvoreGato": arvoregato, "BalcaoPet": balcaopet, "Aquario": aquario, "BanhoPet": banhopet, "TapetePata": tapetepata,
          "MesaExame": mesaexame, "ArmarioVet": armariovet, "BalcaoVet": balcaovet, "CadeiraEspera": cadeira, "LuminariaExame": luminaria, "BalancaGato": balanca}
_prev = _src[_src.index("show = []"):].replace("[mar]", "[int]").replace("% 4) * 6.2", "% 9) * 6.2").replace("// 4) * 8.5", "// 9) * 7.4").replace("(9.3, -3.2, 1.6)", "(24.8, -19, 1.6)").replace("ortho_scale = 27 if", "ortho_scale = 58 if").replace("1700, 1000", "2200, 1500").replace("math.radians(55)", "math.radians(28)").replace("k = 5 / size", "k = 4.6 / size")
exec(_prev.replace("show_backface_culling = True", "show_backface_culling = False"))
