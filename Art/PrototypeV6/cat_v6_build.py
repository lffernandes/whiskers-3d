# Whiskers V6: gatos esculpidos numa superficie so (campo de distancia com unioes suaves), a partir de
# docs/referencias/gatos-referencia.png e coleira-e-marca.png. Pernas com cotovelo, punho, joelho e calcanhar.
# Uso: blender --background --factory-startup --python cat_v6_build.py -- <saida_unity> <gatos...>
# Frente = -Y no Blender; esquerda do gato = +X. Mesmos nomes de ossos da V5 (+ jaw, mouth, eye.L, eye.R).
import bpy, math, os, sys
import numpy as np
import openvdb
from mathutils import Vector
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
from cat_v6_anim import make_actions, export_fbx

# ---------------- fichas (cores fechadas em docs/estilo-gatos.md) ----------------
# cheek/body/tail = mecha em mm; cada gato: 1 assimetria + 1 marca unica + 1 detalhe vivido (docs/identidade-visual.md)
CATS = {
    "Mel": dict(base="#E9A55A", stripe="#C46F2C", stripes=0.85, white="#FBF3E6", white_parts={"peito", "barriga", "pata_FL"},
                cheek=18, fluff=1.0, build=1.0, tail_tip="#FBF3E6", missing_whisker=True, eye="#536B4B"),
    "Fumaça": dict(base="#868A96", stripe="#6A6E79", stripes=0.75, white="#A9ADB8", white_parts={"peito"},
                   cheek=32, chest=26, fluff=1.3, build=1.05, tail_tip="#5A5D68", tail_plume=1.0, cheek_big="L",
                   ear_v="R", ear_fold="L", eye="#B57B3D"),
    "Theo": dict(base="#D88A4A", stripe="#A9622A", stripes=0.8, white="#F6E6CF", white_parts={"peito", "queixo"},
                 cheek=22, fluff=1.1, build=1.25, ear_droop="L", collar=True, eye="#6B5136", eye_h=0.72),
    "Gael": dict(base="#2F2B30", stripe="#2F2B30", stripes=0.0, white="#F4EFE6", white_parts={"peito", "patas", "barriga", "mascara"},
                 cheek=12, fluff=1.0, build=1.0, tail_plume=0.35, collar=True, eye="#6B5640"),
    "Heitor": dict(base="#55585F", stripe="#45474E", stripes=0.6, white="#8E9198", white_parts=set(),
                   spots=[((0.062, -0.27, 0.392), 0.02), ((0.03, -0.19, 0.17), 0.03)],
                   cheek=24, chest=18, fluff=1.15, build=1.08, tail_plume=0.5, ears_back=True, collar=True, eye="#D09B55"),
    "Graveto": dict(base="#24212A", stripe="#24212A", stripes=0.0, white="#EDE7DD", white_parts=set(),
                    spots=[((0, -0.19, 0.165), 0.02)], cheek=10, fluff=0.82, build=0.84, ear_v="L", collar=True, eye="#B99563"),
    "Rei": dict(base="#B87333", stripe="#9A5E28", stripes=0.5, white="#C98A4A", white_parts={"peito"},
                cheek=46, chest=48, flank=30, mane=48, fluff=1.45, build=1.5, tail_plume=1.3, eye="#9C783A"),
}
COLLAR, PENDANT = "#E9A52C", "#C9463D"

def lin(h):
    c = np.array([int(h.lstrip("#")[i:i + 2], 16) / 255 for i in (0, 2, 4)])
    return np.where(c <= 0.04045, c / 12.92, ((c + 0.055) / 1.055) ** 2.4)
def ss(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)
V = lambda *a: np.array(a, dtype=np.float32)
def unit(v): return np.asarray(v, float) / np.linalg.norm(v)

# ---------------- esqueleto ----------------
BONES = [("root", (0, 0, 0), (0, 0, 0.08), None), ("hips", (0, 0.125, 0.205), (0, 0.035, 0.21), "root"),
         ("spine", (0, 0.035, 0.21), (0, -0.05, 0.21), "hips"), ("chest", (0, -0.05, 0.21), (0, -0.125, 0.225), "spine"),
         ("neck", (0, -0.125, 0.225), (0, -0.15, 0.28), "chest"), ("head", (0, -0.15, 0.28), (0, -0.15, 0.40), "neck"),
         ("jaw", (0, -0.2, 0.29), (0, -0.265, 0.26), "head"), ("mouth", (0, -0.272, 0.2845), (0, -0.272, 0.3145), "head")]
SHOULDER, ELBOW, WRIST, TOE = (0.058, -0.105, 0.18), (0.062, -0.086, 0.11), (0.06, -0.1, 0.05), (0.06, -0.14, 0.022)
HIP, KNEE, HOCK, TOEB = (0.062, 0.09, 0.185), (0.07, 0.045, 0.118), (0.066, 0.135, 0.068), (0.066, 0.085, 0.022)
EYE = (0.06, 0.352)
for s, m in (("L", 1), ("R", -1)):
    X = lambda p: (p[0] * m, p[1], p[2])
    BONES += [(f"front_upper.{s}", X(SHOULDER), X(ELBOW), "chest"), (f"front_lower.{s}", X(ELBOW), X(WRIST), f"front_upper.{s}"),
              (f"front_paw.{s}", X(WRIST), X(TOE), f"front_lower.{s}"),
              (f"back_upper.{s}", X(HIP), X(KNEE), "hips"), (f"back_lower.{s}", X(KNEE), X(HOCK), f"back_upper.{s}"),
              (f"back_paw.{s}", X(HOCK), X(TOEB), f"back_lower.{s}"),
              (f"ear.{s}", X((0.092, -0.155, 0.43)), X((0.135, -0.155, 0.53)), "head"),
              (f"Fur_cheek.{s}_1", X((0.125, -0.185, 0.312)), X((0.15, -0.175, 0.308)), "head"),
              (f"Fur_cheek.{s}_2", X((0.15, -0.175, 0.308)), X((0.175, -0.16, 0.306)), f"Fur_cheek.{s}_1"),
              (f"Fur_flank.{s}_1", X((0.08, 0.06, 0.255)), X((0.095, 0.085, 0.255)), "spine"),
              (f"Fur_flank.{s}_2", X((0.095, 0.085, 0.255)), X((0.105, 0.11, 0.255)), f"Fur_flank.{s}_1")]
BONES += [("Fur_chest_1", (0, -0.165, 0.2), (0, -0.182, 0.178), "chest"), ("Fur_chest_2", (0, -0.182, 0.178), (0, -0.19, 0.155), "Fur_chest_1")]
TAIL = [(0, 0.165, 0.245), (0, 0.232, 0.285), (0, 0.262, 0.365), (0, 0.255, 0.45), (0, 0.29, 0.53)]   # S da folha
for i in range(4): BONES.append((f"Tail_{i + 1}", TAIL[i], TAIL[i + 1], "hips" if i == 0 else f"Tail_{i}"))
CONNECT = {"spine", "chest", "neck", "head"} | {f"{k}_{p}.{s}" for k in ("front", "back") for p in ("lower", "paw") for s in "LR"} | {f"Tail_{i}" for i in (2, 3, 4)}

# ---------------- campo de distancia ----------------
def ell(c, r):
    c, r = V(*c), V(*r)
    def f(P):
        q = P - c
        a = np.sqrt(((q / r) ** 2).sum(-1)); b = np.sqrt(((q / (r * r)) ** 2).sum(-1)) + 1e-6
        return a * (a - 1) / b
    return f
def cone(a, b, ra, rb, flat=None, k=1.0):
    a, b = V(*a), V(*b); ab = b - a; L2 = float(ab @ ab) + 1e-12
    n = None if flat is None else V(*unit(flat))
    def f(P):
        q = P - a
        t = np.clip(q @ ab / L2, 0, 1)
        e = q - t[..., None] * ab
        if n is not None: e = e + n * ((e @ n) * (k - 1))[..., None]   # achatada no sentido n
        return np.sqrt((e * e).sum(-1)) - (ra + (rb - ra) * t)
    return f
def tri(a, b, c, r):
    """Triangulo (orelha) com grossura r, arredondado."""
    a, b, c = V(*a), V(*b), V(*c); n = np.cross(b - a, c - a); n = n / np.linalg.norm(n)
    def seg(P, p, q):
        e = q - p; w = P - p; t = np.clip(w @ e / float(e @ e), 0, 1); w = w - t[..., None] * e
        return np.sqrt((w * w).sum(-1))
    def f(P):
        inside = np.ones(P.shape[:-1], bool)
        for p, q in ((a, b), (b, c), (c, a)): inside &= ((P - p) @ np.cross(n, q - p)) >= 0
        d = np.minimum(np.minimum(seg(P, a, b), seg(P, b, c)), seg(P, c, a))
        return np.where(inside, np.abs((P - a) @ n), d) - r
    return f
def smin(a, b, k):
    h = np.maximum(k - np.abs(a - b), 0) / k
    return np.minimum(a, b) - h * h * k * 0.25
def smax(a, b, k): return -smin(-a, -b, k)
def spline(pts, n):
    P = [np.array(p, float) for p in pts]; P = [2 * P[0] - P[1]] + P + [2 * P[-1] - P[-2]]
    out = []
    for i in range(1, len(P) - 2):
        for j in range(n):
            t = j / n
            out.append(0.5 * (2 * P[i] + (P[i + 1] - P[i - 1]) * t + (2 * P[i - 1] - 5 * P[i] + 4 * P[i + 1] - P[i + 2]) * t * t + (3 * P[i] - P[i - 1] - 3 * P[i + 1] + P[i + 2]) * t ** 3))
    return out + [P[-2]]

def spine_w(P):
    h, c = ss(-0.01, 0.085, P[..., 1]), ss(-0.015, -0.1, P[..., 1])
    return {"hips": h, "chest": c, "spine": 1 - h - c}

class Cat:
    def __init__(self, cfg):
        self.prims = []      # (grupo, f, k, pesos)
        b, fl = cfg["build"], cfg["fluff"]
        zb = 1 + (b - 1) * 0.35; puff = (fl - 1) * 0.02
        self.b = b; self.long = cfg["cheek"] > 20 and cfg.get("chest", 0) > 17     # pelo curto: mecha funde no peito
        A = lambda g, f, k, w: self.prims.append((g, f, k, w))
        # tronco: peito cheio, cintura de leve, garupa redonda, dorso numa curva so
        A("body", ell((0, 0.005, 0.203), (0.094 * b + puff, 0.16, 0.098 * zb + puff)), 0.06, spine_w)
        A("body", ell((0, -0.085, 0.205), (0.094 * b + puff, 0.098, 0.1 * zb + puff)), 0.06, spine_w)
        A("body", ell((0, 0.092, 0.206), (0.104 * b + puff, 0.095, 0.102 * zb + puff)), 0.06, spine_w)
        A("body", ell((0, -0.13, 0.19), (0.07 * b + puff, 0.055 + puff, 0.07)), 0.04, {"chest": 1})
        A("body", cone((0, -0.1, 0.225), (0, -0.145, 0.29), 0.082 + puff, 0.085 + puff), 0.03, {"neck": 0.8, "chest": 0.2})
        for s, m in (("L", 1), ("R", -1)):
            X = lambda p: (p[0] * m, p[1], p[2])
            out = 1 + (b - 1) * 0.45
            A("body", ell((0.06 * m * out, -0.095, 0.172), (0.044, 0.054, 0.07)), 0.03, {"chest": 0.55, f"front_upper.{s}": 0.45})
            A("body", ell((0.066 * m * out, 0.083, 0.165), (0.05, 0.074, 0.074)), 0.03, {"hips": 0.45, f"back_upper.{s}": 0.55})
            A("leg" + s, cone(X(SHOULDER), X(ELBOW), 0.042, 0.038), 0.02, {f"front_upper.{s}": 1})
            A("leg" + s, cone(X(ELBOW), X(WRIST), 0.037, 0.033), 0.02, {f"front_lower.{s}": 1})
            A("leg" + s, ell(X((0.06, -0.118, 0.03)), (0.038, 0.044, 0.03)), 0.014, {f"front_paw.{s}": 1})
            A("hind" + s, cone(X(HIP), X(KNEE), 0.052, 0.045), 0.02, {f"back_upper.{s}": 1})
            A("hind" + s, cone(X(KNEE), X(HOCK), 0.043, 0.03), 0.02, {f"back_lower.{s}": 1})
            A("hind" + s, cone(X(HOCK), X((0.066, 0.1, 0.035)), 0.03, 0.032), 0.016, {f"back_paw.{s}": 1})
            A("hind" + s, ell(X((0.066, 0.092, 0.029)), (0.038, 0.048, 0.03)), 0.014, {f"back_paw.{s}": 1})
            for kind, g, tx, ty in (("front", "leg", 0.06, -0.147), ("back", "hind", 0.066, 0.056)):   # dedos
                for j in (-1, 0, 1):
                    A(g + s, ell(X((tx + j * 0.0205, ty + 0.007 * abs(j), 0.02)), (0.0125, 0.016, 0.017)), 0.007, {f"{kind}_paw.{s}": 1})
        # cabeca: testa ampla, bochecha baixa e larga, focinho curto, queixo discreto
        H = {"head": 1}
        A("head", ell((0, -0.15, 0.365), (0.134, 0.118, 0.113)), 0.05, H)
        A("head", ell((0, -0.175, 0.385), (0.1, 0.095, 0.075)), 0.04, H)
        for s, m in (("L", 1), ("R", -1)):
            big = 1.08 if cfg.get("cheek_big") == s else 1.0
            A("head", ell((0.064 * m, -0.17, 0.308), (0.088 * big, 0.09, 0.066)), 0.045, H)
            A("head", ell((0.019 * m, -0.258, 0.302), (0.03, 0.026, 0.022)), 0.022, H)
        A("head", ell((0, -0.24, 0.315), (0.05, 0.04, 0.034)), 0.035, H)
        A("head", ell((0, -0.235, 0.276), (0.036, 0.03, 0.02)), 0.022, {"jaw": 1})
        # orelhas: triangulo grande, base larga, virado um pouco pra fora (le de frente, de lado e de costas)
        self.ears = {}
        for s, m in (("L", 1), ("R", -1)):
            ib, ob, tip = np.array([0.04, -0.192, 0.45]), np.array([0.132, -0.112, 0.388]), np.array([0.14, -0.155, 0.54])
            base = (ib + ob) / 2; t = tip - base
            if cfg.get("ear_droop") == s: t = np.array([0.085, -0.02, 0.085])
            if cfg.get("ears_back"): t = np.array([0.088, 0.035, 0.092])
            tip = base + t
            fold = cfg.get("ear_fold") == s
            top = base + t * 0.66 if fold else tip
            S = np.array([m, 1, 1])
            pts = [p * S for p in (ib, ob, tip)]
            n = np.cross(pts[1] - pts[0], pts[2] - pts[0]); n = unit(n) * (1 if n[1] < 0 else -1)   # pra frente
            w = {f"ear.{s}": 1}
            f = tri(pts[0], pts[1], pts[2], 0.0125)
            cen = (pts[0] + pts[1] + pts[2]) / 3; cen = cen * 0.75 + (pts[0] + pts[1]) / 2 * 0.25
            inn = [cen + (p - cen) * 0.62 + n * 0.0205 for p in pts]
            hollow = tri(inn[0], inn[1], inn[2], 0.0105)
            cut = None
            if fold:
                q = top * S; d = unit(t * S)
                cut = lambda P, q=V(*q), d=V(*d): (P - q) @ d
            if cfg.get("ear_v") == s:      # corte em V de gato de rua, na borda de fora perto da ponta
                v0 = pts[1] + (pts[2] - pts[1]) * 0.74; inward = unit((pts[0] + pts[1]) / 2 - v0 + (pts[2] - pts[1]) * 0.3)
                cut = lambda P, c=cone(v0 - inward * 0.02, v0 + inward * 0.026, 0.021, 0.001): -c(P)
            def ear(P, f=f, h=hollow, cut=cut):
                d = smax(f(P), -h(P), 0.006)
                return d if cut is None else smax(d, cut(P), 0.004)
            A("ear" + s, ear, 0.02, w)
            if fold:                      # ponta dobrada: aba que cai pra frente
                qa, qb = pts[0] + (pts[2] - pts[0]) * 0.62, pts[1] + (pts[2] - pts[1]) * 0.62
                A("ear" + s, tri(qa, qb, (qa + qb) / 2 + n * 0.042 - np.array([0, 0, 0.03]), 0.0095), 0.008, w)
            self.ears[s] = (pts, n, inn)
        # rabo longo em S, afina aos poucos; pluma nos peludos
        plume = cfg.get("tail_plume", 0.0); pts = spline(TAIL, 7); N = len(pts) - 1
        rad = lambda u: (0.036 - 0.013 * u) * (0.9 + 0.1 * fl) + plume * 0.021 * math.sin(math.pi * min(1, max(0, (u - 0.1) / 0.98)) ** 1.25)
        for i in range(N):
            u = (i + 0.5) / N * 4; j = min(3, int(u)); 
            A("tail", cone(pts[i], pts[i + 1], rad(i / N), rad((i + 1) / N)), 0.012, {f"Tail_{j + 1}": 1})
        self.tailpts = np.array(pts, dtype=np.float32)
        if plume > 0.3:
            for dx, dy, L in ((0, 0.3, 1), (0.35, 0.5, 0.7), (-0.35, 0.45, 0.75), (0, 0.8, 0.6)):
                e = np.array(TAIL[4]); A("tail", cone(e - np.array([0, 0.01, 0.02]), e + unit((dx, dy, 1)) * (0.02 + 0.036 * plume * L), 0.021 * min(1.3, 0.75 + plume * 0.45), 0.003), 0.01, {"Tail_4": 1})
        # mechas: gomos curvos que nascem da superficie, raiz firme e ponta solta
        def lock(p, d, n, L, w, chain, k=0.012):
            p, d, n = np.array(p, float), unit(d), unit(n)
            a, bb, c = p - d * 0.014, p + d * L * 0.5, p + d * L + n * L * 0.16
            A("fur", cone(a, bb, w * 1.15, w * 0.52, n, 1.9), k, {chain + "_1": 1})
            A("fur", cone(bb, c, w * 0.52, 0.0, n, 1.9), 0.01, {chain + "_1": 0.25, chain + "_2": 0.75})
        ck = cfg["cheek"] / 1000
        for s, m in (("L", 1), ("R", -1)):
            g = 1.25 if cfg.get("cheek_big") == s else 1.0
            for z, up, L in ((0.336, 0.22, 0.75), (0.306, -0.1, 1.15), (0.278, -0.5, 0.75)) if ck > 0.026 else ():
                lock(self.march((0.4 * m, -0.19, z), (-m, 0, 0), only=("head",)), (m, 0.6, up), (0, -0.6, 0.5), ck * L * g + 0.01, 0.0125 + ck * 0.4, f"Fur_cheek.{s}", 0.012)
            if ck <= 0.026:               # pelo curto: a bochecha termina numa quina so, sem gomo solto
                p = self.march((0.4 * m, -0.15, 0.302), (-m, 0, 0), only=("head",)); d = unit((m, 0.75, -0.2)); mid = p + d * ck * 0.35
                A("head", cone(p - d * 0.03, mid, 0.036, 0.019, (0, -0.8, 0.3), 1.3), 0.04, {"head": 0.5, f"Fur_cheek.{s}_1": 0.5})
                A("head", cone(mid, p + d * (ck + 0.006), 0.019, 0.002, (0, -0.8, 0.3), 1.3), 0.02, {f"Fur_cheek.{s}_1": 0.4, f"Fur_cheek.{s}_2": 0.6})
            if cfg.get("flank"):
                fk = cfg["flank"] / 1000
                for y, z in ((0.0, 0.25), (0.07, 0.262), (0.05, 0.215)):
                    lock(self.march((0.4 * m, y, z), (-m, 0, 0), only=("body",)), (0.4 * m, 1, -0.25), (m, 0, 0.5), fk + 0.004, 0.02, f"Fur_flank.{s}")
        ch = cfg.get("chest", cfg["cheek"] * 0.75) / 1000
        low = 0.022 if cfg.get("collar") else 0.0        # mecha nasce embaixo da coleira
        for x, z, L in ((0.004, 0.19, 1),) if ch < 0.0175 else ((0, 0.185, 1), (0.03, 0.2, 0.85), (-0.032, 0.196, 0.8)) + (((0.016, 0.225, 0.8), (-0.015, 0.228, 0.8)) if ch > 0.017 and not low else ()):
            lock(self.march((x, -0.5, z - low), (0, 1, 0), only=("body",)), (x * 6, -0.42, -1), (0, -1, 0.2), ch * L + 0.004, 0.014 + ch * 0.25, "Fur_chest", 0.012 if ch > 0.0175 else 0.03)
        if cfg.get("mane"):               # Rei: juba em gola
            mn = cfg["mane"] / 1000
            for a in np.radians((-125, -95, -65, -38, 38, 65, 95, 125)):
                r = np.array([math.sin(a), -math.cos(a) * 0.6, 0])
                lock(np.array([0, -0.115, 0.235]) + r * np.array([0.13, 0.11, 0]), r + np.array([0, 0.15, -0.55]), r + np.array([0, 0, 0.4]), mn + 0.012, 0.028,
                     "Fur_chest" if abs(a) < 1 else "Fur_flank." + ("L" if a > 0 else "R"))

    def groups(self, P, only=None):
        out = {}
        for g, f, k, w in self.prims:
            if only and g not in only: continue
            d = f(P)
            out[g] = d if g not in out else smin(out[g], d, k)
        return out
    def field(self, P):
        G = self.groups(P)
        for s in "LR":
            G["body"] = smin(G["body"], G["leg" + s], 0.02)
            G["body"] = smin(G["body"], G["hind" + s], 0.026)
            G["head"] = smin(G["head"], G["ear" + s], 0.016)
        d = smin(G["body"], G["tail"], 0.022)
        d = smin(d, G["head"], 0.012)     # vinco no pescoco: cabeca le separada do peito
        d = smin(d, G["fur"], 0.009 if self.long else 0.028)
        return smax(d, 0.0015 - P[..., 2], 0.006)   # sola plana
    def march(self, o, d, only=None, far=0.6):
        """Anda ate a superficie de fora pra dentro."""
        o, d = V(*o), V(*unit(d)); t = 0.0
        for _ in range(200):
            p = (o + d * t)[None]
            v = float(self.field(p)[0]) if only is None else float(self.groups(p, only)[only[0]][0])
            if v < 0.0004 or t > far: break
            t += max(v * 0.6, 0.0004)
        return o + d * t
    def weights(self, P):
        ds, ws = [], []
        for g, f, k, w in self.prims:
            ds.append(f(P)); ws.append(w(P) if callable(w) else w)
        D = np.stack(ds); D = np.exp(-(D - D.min(0)) / 0.0075)
        out = {}
        for e, w in zip(D, ws):
            for b, v in w.items(): out[b] = out.get(b, 0) + e * v
        return out

# ---------------- pintura ----------------
def hash3(i): 
    n = (i[..., 0] * 73856093) ^ (i[..., 1] * 19349663) ^ (i[..., 2] * 83492791)
    n = (n ^ (n >> 13)) * 1274126177 & 0x7FFFFFFF
    return ((n ^ (n >> 16)) & 0xFFFF) / 65535.0
def noise(P):
    i = np.floor(P).astype(np.int64); f = P - i; f = f * f * (3 - 2 * f); r = 0
    for c in range(8):
        o = np.array([c & 1, c >> 1 & 1, c >> 2 & 1]); w = np.prod(np.where(o, f, 1 - f), -1); r = r + w * hash3(i + o)
    return r
def wedge(u, v, u0, v0, v1, w, bend=0.0):
    """Listra em cunha: nasce larga em v0 e termina em ponta em v1. 1 dentro."""
    t = (v - v0) / (v1 - v0)
    half = w * np.sqrt(np.clip(1 - t, 0, 1)) * ss(-0.08, 0.1, t)
    return ss(0.0012, -0.0012, np.abs(u - u0 - bend * t * t) - half) * (t > -0.1) * (t < 1)

def coat(cat, cfg, P, N, seed):
    """Cor da pelagem (linear) por ponto da superficie em repouso."""
    G = cat.groups(P); head = np.minimum(G["head"], np.minimum(G["earL"], G["earR"])); body = G["body"]
    legs = np.minimum(np.minimum(G["legL"], G["legR"]), np.minimum(G["hindL"], G["hindR"]))
    isTail = (G["tail"] < np.minimum(body, head) - 0.002)
    isHead = (head < body) & ~isTail
    isBody = ~isTail & ~isHead
    wob = (noise(P * 34 + seed) - 0.5)
    x, y, z = P[..., 0], P[..., 1] + wob * 0.012, P[..., 2] + (noise(P * 30 + 9 + seed) - 0.5) * 0.012
    base, white, stripe = lin(cfg["base"]), lin(cfg["white"]), lin(cfg["stripe"])
    st = np.zeros(x.shape)
    if cfg["stripes"] > 0:
        rng = np.random.default_rng(seed)
        for sgn in (1, -1):               # dorso: cunhas que descem da espinha e acabam antes da barriga; lados diferentes
            on = isBody * (x * sgn > -0.004)
            for y0 in (-0.075, -0.035, 0.005, 0.047, 0.09, 0.13):
                j = rng.uniform(-1, 1, 3)
                st = np.maximum(st, on * wedge(y, z, y0 + 0.004 * j[0], 0.315 + 0.02 * (cat.b - 1), 0.185 + 0.018 * j[1], 0.0095 + 0.0015 * j[2], 0.018))
            for zz, yc in ((0.15, -0.09), (0.118, -0.088), (0.155, 0.1), (0.125, 0.1)):   # pernas: riscos curtos por fora
                st = np.maximum(st, isBody * (N[..., 0] * sgn > 0.2) * wedge(z + (y - yc) * 0.25, y, zz, yc + 0.045, yc - 0.035, 0.0065))
            ck = isHead * (x * sgn > 0.05)
            for zz, L in ((0.345, 0.075), (0.318, 0.095), (0.292, 0.07)):   # bochecha: riscos apontando pro olho
                st = np.maximum(st, ck * wedge(z + (y + 0.15) * 0.22, y, zz, -0.105, -0.105 - L - 0.01 * rng.uniform(), 0.0068))
        top = isHead * (y < -0.1)
        for x0, w, z1, bend in ((0, 0.0085, 0.402, 0), (0.028, 0.0075, 0.412, 0.006), (-0.027, 0.008, 0.407, -0.006), (0.054, 0.005, 0.432, 0.006), (-0.054, 0.005, 0.436, -0.006)):   # testa
            st = np.maximum(st, top * wedge(x + wob * 0.006, z, x0, 0.475, z1, w, bend))
    # rabo: posicao ao longo da curva
    tp = cat.tailpts; dd = ((P[..., None, :] - tp) ** 2).sum(-1) if P.shape[0] < 60000 else None
    if dd is None: u = np.concatenate([((q[:, None, :] - tp) ** 2).sum(-1).argmin(-1) for q in np.array_split(P, 40)]).astype(float)
    else: u = dd.argmin(-1).astype(float)
    i = np.clip(u.astype(int), 0, len(tp) - 2); e = tp[i + 1] - tp[i]
    u = (u + np.clip(((P - tp[i]) * e).sum(-1) / (e * e).sum(-1), -0.6, 1)) / (len(tp) - 1) + wob * 0.03
    if cfg["stripes"] > 0 and not cfg.get("tail_plume"):
        st = np.maximum(st, isTail * ss(0.27, 0.31, np.abs(((u * 6.2) % 1) - 0.5)) * (u > 0.1) * (u < 0.8))
    col = base + (stripe - base) * (st * cfg["stripes"])[..., None]
    # areas claras
    WP, wh = cfg["white_parts"], np.zeros(x.shape)
    if "peito" in WP:                      # babador em V
        half = 0.074 * ss(0.112, 0.215, z)
        wh = np.maximum(wh, isBody * (N[..., 1] < -0.1) * (y < -0.1) * ss(0.0015, -0.0015, np.abs(x) - half))
    if "barriga" in WP: wh = np.maximum(wh, isBody * (body < legs - 0.004) * ss(0.128, 0.125, z) * (N[..., 2] < -0.35) * (np.abs(x) < 0.07) * (np.abs(y + 0.005) < 0.075))
    for kind, s, m, c in (("F", "L", 1, -0.12), ("F", "R", -1, -0.12), ("B", "L", 1, 0.1), ("B", "R", -1, 0.1)):
        if "patas" in WP or f"pata_{kind}{s}" in WP:
            wh = np.maximum(wh, isBody * (x * m > 0) * (np.abs(P[..., 1] - c) < 0.075) * ss(0.0605, 0.0585, z + wob * 0.012))
    if "queixo" in WP: wh = np.maximum(wh, isHead * (y < -0.15) * ss(0.291, 0.288, z) * ss(0.062, 0.06, np.abs(x)))
    if "mascara" in WP:                    # Gael: V invertido torto, focinho e bochecha baixa
        half = 0.007 + 0.085 * ss(0.405, 0.285, z) ** 1.5
        wh = np.maximum(wh, isHead * (y < -0.12) * (z < 0.425) * ss(0.0015, -0.0015, np.abs(x + 0.010 + 0.05 * (z - 0.3)) - half))
    for c, r in cfg.get("spots", ()): wh = np.maximum(wh, ss(r + 0.0012, r - 0.0012, np.linalg.norm((P - V(*c)) * V(1, 0.6, 1), axis=-1) + wob * 0.01) * (N[..., 1] < 0))
    col = col + (white - col) * wh[..., None]
    if cfg.get("tail_tip"):
        k = isTail * ss(0.8, 0.815, u + 0.03 * np.abs(((np.arctan2(P[..., 0], P[..., 1] - 0.27) * 1.3) % 1) - 0.5))
        col = col + (lin(cfg["tail_tip"]) - col) * k[..., None]
    # dentro da orelha
    for s, (pts, n, inn) in cat.ears.items():
        d = tri(*[p - n * 0.008 for p in inn], 0.0)(P)
        k = ss(0.0115, 0.0100, d) * ((N @ V(*n)) > 0.12) * (G["ear" + s] < 0.006)
        if cfg.get("ear_fold") == s: k = k * (P[..., 2] < pts[0][2] + 0.034)
        col = col + (lin("#E59AA0") - col) * k[..., None]
    # boca em traco: risquinho do nariz e dois arcos
    front = isHead * (P[..., 1] < -0.22) * (N[..., 1] < -0.1); px, pz = P[..., 0], P[..., 2]
    ink = np.abs(px) * 1.0 + 9 * (pz > 0.3085) + 9 * (pz < 0.2945)
    for m in (1, -1):
        ink = np.minimum(ink, np.where(pz < 0.2965, np.abs(np.hypot(px - m * 0.0125, pz - 0.2965) - 0.0125), 9))
    # dedos
    for m in (1, -1):
        for tx, ty in ((0.06, -0.131), (0.066, 0.072)):
            for j in (-1, 1): ink = np.where(isBody & (P[..., 1] < ty) & (P[..., 1] > ty - 0.05) & (pz < 0.036), np.minimum(ink, np.abs(px - m * (tx + j * 0.0102))), ink)
    k = ss(0.0021, 0.0011, ink) * np.where(isBody, 0.65, front * 0.9)
    dark = np.where(col.max(-1, keepdims=True) < 0.06, col + 0.09, col * 0.28 + lin("#4A2A22") * 0.3)     # traco claro no pelo preto
    col = col + (dark - col) * k[..., None]
    return col, wob

EXTRA = {"nariz": "#DE8A8E", "olho": "#241A18", "brilho": "#FFF7E8", "bigode": "#F4EEE6", "coleira": COLLAR, "pingente": PENDANT, "boca": "#7A2F33"}

def build(name, out):
    cfg = CATS[name]; seed = sum(map(ord, name)); cat = Cat(cfg)
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene; scene.render.fps = 30
    # rig
    arm = bpy.data.armatures.new(f"{name}_Rig"); rig = bpy.data.objects.new("Rig", arm); scene.collection.objects.link(rig)
    bpy.context.view_layer.objects.active = rig; bpy.ops.object.mode_set(mode="EDIT")
    eye_y = {}
    bones = list(BONES)
    for s, m in (("L", 1), ("R", -1)):
        p = cat.march((EYE[0] * m, -0.5, EYE[1]), (0, 1, 0)); eye_y[s] = float(p[1])
        bones.append((f"eye.{s}", (EYE[0] * m, p[1], EYE[1]), (EYE[0] * m, p[1], EYE[1] + 0.03), "head"))
    for n, h, t, p in bones:
        b = arm.edit_bones.new(n); b.head, b.tail, b.roll = Vector(h), Vector(t), 0
        if p: b.parent = arm.edit_bones[p]; b.use_connect = n in CONNECT
    bpy.ops.object.mode_set(mode="OBJECT")
    # superficie
    vs = 0.004; lo = np.array([-0.3, -0.36, -0.012]); nx = np.array([150, 200, 170])
    ax = [lo[i] + np.arange(nx[i]) * vs for i in range(3)]; F = np.empty(nx, np.float32)
    K = 10; cen = [a[:n // K * K].reshape(-1, K).mean(1) for a, n in zip(ax, nx)]      # so refina os blocos perto da superficie
    C = cat.field(np.stack(np.meshgrid(*cen, indexing="ij"), -1).astype(np.float32)); F[:] = np.repeat(np.repeat(np.repeat(C, K, 0), K, 1), K, 2)
    B = np.argwhere(np.abs(C) < 0.055); off = np.stack(np.meshgrid(*[np.arange(K)] * 3, indexing="ij"), -1).reshape(-1, 3)
    for q in np.array_split(B, max(1, len(B) // 150)):
        I = (q[:, None] * K + off).reshape(-1, 3); F[I[:, 0], I[:, 1], I[:, 2]] = cat.field((I * vs + lo).astype(np.float32))
    grid = openvdb.FloatGrid(1.0); grid.copyFromArray(F)
    pts, quads = grid.convertToQuads(0.0)
    me = bpy.data.meshes.new("corpo"); me.from_pydata((pts * vs + lo).tolist(), [], quads[:, ::-1].tolist()); me.validate()
    o = bpy.data.objects.new("corpo", me); scene.collection.objects.link(o); bpy.context.view_layer.objects.active = o; o.select_set(True)
    # rosto e patas guardam mais malha
    vg = o.vertex_groups.new(name="_det"); P = np.array([v.co for v in me.vertices])
    det = np.where(P[:, 2] < 0.062, 0.5, 1.0) * np.where((P[:, 1] < -0.2) & (P[:, 2] > 0.25), 0.5, 1.0) * np.where(P[:, 1] > 0.2, 0.6, 1.0) * np.where((P[:, 2] > 0.47) & (P[:, 1] < 0.1), 0.4, 1.0) * np.where(cat.groups(P.astype(np.float32), ("fur",))["fur"] < 0.003, 0.35, 1.0)
    for v in np.unique(det): vg.add(np.nonzero(det == v)[0].tolist(), float(v), "REPLACE")
    dc = o.modifiers.new("dc", "DECIMATE"); dc.ratio = 7000 / (len(me.polygons) * 2); dc.vertex_group = "_det"; dc.vertex_group_factor = 1.0
    bpy.ops.object.modifier_apply(modifier="dc")
    o.vertex_groups.clear()
    bpy.ops.object.mode_set(mode="EDIT"); bpy.ops.mesh.select_all(action="SELECT"); bpy.ops.mesh.normals_make_consistent(inside=False)
    bpy.ops.mesh.delete_loose(); bpy.ops.object.mode_set(mode="OBJECT")
    P = np.array([v.co for v in me.vertices], np.float32); W = cat.weights(P)
    names = sorted(W); M = np.stack([W[n] for n in names], 1)
    E = np.array([e.vertices[:] for e in me.edges]); deg = np.bincount(E.ravel(), minlength=len(P))[:, None]
    for _ in range(3):                    # amacia as juntas
        S = np.zeros_like(M); np.add.at(S, E[:, 0], M[E[:, 1]]); np.add.at(S, E[:, 1], M[E[:, 0]]); M = 0.5 * M + 0.5 * S / np.maximum(deg, 1)
    M[M < np.sort(M, 1)[:, -4:-3]] = 0; M /= M.sum(1, keepdims=True)   # 4 influencias (Unity)
    for j, n in enumerate(names):
        g = o.vertex_groups.new(name=n)
        for i in np.nonzero(M[:, j] > 0.004)[0]: g.add([int(i)], float(M[i, j]), "REPLACE")
    o["part"] = "pelo"; parts = [o]
    def finish(ob, part, w):
        bpy.context.view_layer.objects.active = ob; bpy.ops.object.select_all(action="DESELECT"); ob.select_set(True)
        bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
        if callable(w):
            Q = np.array([v.co for v in ob.data.vertices], np.float32)
            for n, val in w(Q).items():
                g = ob.vertex_groups.new(name=n)
                for i in np.nonzero(val > 0.02)[0]: g.add([int(i)], float(val[i]), "REPLACE")
        else:
            for n, val in w.items(): ob.vertex_groups.new(name=n).add(range(len(ob.data.vertices)), val, "REPLACE")
        ob["part"] = part; parts.append(ob); return ob
    def ball(loc, r, part, w, seg=14, rings=9, rot=(0, 0, 0)):
        bpy.ops.mesh.primitive_uv_sphere_add(segments=seg, ring_count=rings, radius=1, location=loc, rotation=rot); ob = bpy.context.object; ob.scale = r
        return finish(ob, part, w)
    eh = cfg.get("eye_h", 1.0)
    for s, m in (("L", 1), ("R", -1)):
        y = eye_y[s]; yaw = m * 0.42
        ball((EYE[0] * m, y + 0.0015, EYE[1]), (0.0135, 0.0045, 0.0205 * eh), "olho", {f"eye.{s}": 1}, 18, 10, (0.05, 0, yaw))
        ball((EYE[0] * m - 0.0035, y - 0.0028 - 0.0006 * m, EYE[1] + 0.0085 * eh), (0.0034, 0.0014, 0.0052 * eh), "brilho", {f"eye.{s}": 1}, 10, 6, (0.05, 0, yaw))
        for k, (dz, up) in enumerate(((0.004, 0.10), (-0.008, -0.08), (-0.019, -0.24))):
            if cfg.get("missing_whisker") and m > 0 and k == 1: continue
            q = cat.march((0.066 * m, -0.5, 0.305 + dz), (0, 1, 0)); d = unit((m, 0.12, up)); L = 0.05 - 0.005 * k
            bpy.ops.mesh.primitive_cone_add(vertices=5, radius1=0.0015, radius2=0.0005, depth=L, location=Vector(q) + Vector(d) * L * 0.42)
            ob = bpy.context.object; ob.rotation_mode = "QUATERNION"; ob.rotation_quaternion = Vector(d).to_track_quat("Z", "Y"); finish(ob, "bigode", {"head": 1})
    q = cat.march((0, -0.5, 0.3165), (0, 1, 0))
    nb = ball((0, q[1] + 0.001, 0.3165), (0.0115, 0.006, 0.0075), "nariz", {"head": 1}, 12, 8)
    for v in nb.data.vertices: v.co.x *= 1.0 if v.co.z > 0.3165 else max(0.25, 1 - (0.3165 - v.co.z) / 0.009)   # triangulo arredondado
    q = cat.march((0, -0.5, 0.2845), (0, 1, 0))
    ball((0, q[1] + 0.0004, 0.2845), (0.0016, 0.0008, 0.0017), "boca", {"mouth": 1}, 12, 8)     # abre pela escala do osso mouth (x10)
    if cfg.get("collar"):                 # fita que segue a superficie do pescoco
        c = np.array([0, -0.125, 0.252]); ax_ = unit((0, -0.5, 0.87)); e1 = np.array([1.0, 0, 0]); e2 = np.cross(ax_, e1); R = 28; vv, ff = [], []
        for i in range(R):
            a = 2 * math.pi * i / R; d = e1 * math.cos(a) + e2 * math.sin(a)
            for h, off in ((-0.0095, 0.001), (-0.0085, 0.0072), (0.0085, 0.0072), (0.0095, 0.001)):
                p = cat.march(c + ax_ * h + d * 0.3, -d, only=("body",)); vv.append(p + d * off)
            for k in range(3): a0, b0 = i * 4 + k, ((i + 1) % R) * 4 + k; ff.append((a0, a0 + 1, b0 + 1, b0))
        cm = bpy.data.meshes.new("coleira"); cm.from_pydata([tuple(map(float, v)) for v in vv], [], ff); ob = bpy.data.objects.new("coleira", cm); scene.collection.objects.link(ob)
        bpy.context.view_layer.objects.active = ob; bpy.ops.object.mode_set(mode="EDIT"); bpy.ops.mesh.select_all(action="SELECT"); bpy.ops.mesh.normals_make_consistent(inside=False); bpy.ops.object.mode_set(mode="OBJECT")
        finish(ob, "coleira", cat.weights)     # mesma pele do pescoco: nao afunda quando ele dobra
        fr = np.array(vv).reshape(R, 4, 3)[:, 0]; fr = fr[fr[:, 1].argmin()]
        pw = {n: float(v[0]) for n, v in cat.weights(fr[None].astype(np.float32)).items() if v[0] > 0.02}
        ball((0, fr[1] - 0.011, fr[2] - 0.02), (0.0225,) * 3, "pingente", pw, 14, 10)
        bpy.ops.mesh.primitive_torus_add(major_radius=0.006, minor_radius=0.0018, location=(0, fr[1] - 0.006, fr[2] + 0.004), major_segments=8, minor_segments=4, rotation=(0, math.pi / 2, 0))
        finish(bpy.context.object, "pingente", pw)
    # junta e desdobra
    order = [p["part"] for p in parts]
    for k, p in enumerate(parts):
        at = p.data.attributes.new("part", "INT", "FACE"); at.data.foreach_set("value", [k] * len(p.data.polygons))
    bpy.ops.object.select_all(action="DESELECT")
    for p in parts: p.select_set(True)
    bpy.context.view_layer.objects.active = o; bpy.ops.object.join(); o.name = o.data.name = f"{name}_Malha"; me = o.data
    bpy.ops.object.mode_set(mode="EDIT"); bpy.ops.mesh.select_all(action="SELECT"); bpy.ops.mesh.quads_convert_to_tris(); 
    bpy.ops.uv.smart_project(angle_limit=math.radians(72), island_margin=0.004); bpy.ops.object.mode_set(mode="OBJECT")
    for p in me.polygons: p.use_smooth = True
    o.parent = rig; o.modifiers.new("Armature", "ARMATURE").object = rig
    img = paint(cat, cfg, name, seed, me, order, out)
    mat = bpy.data.materials.new(f"{name}_Pelo"); mat.use_nodes = True; nt = mat.node_tree
    ti = nt.nodes.new("ShaderNodeTexImage"); ti.image = img; nt.links.new(ti.outputs["Color"], nt.nodes["Principled BSDF"].inputs["Base Color"]); nt.nodes.active = ti
    fio = bpy.data.materials.new("Bigode"); fio.diffuse_color = (*lin(EXTRA["bigode"]), 1); fio.use_nodes = True     # 2o material: o contorno do toon engrossava o bigode
    fio.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = fio.diffuse_color; fio.node_tree.nodes["Principled BSDF"].inputs["Roughness"].default_value = 1.0
    me.materials.clear(); me.materials.append(mat); me.materials.append(fio); ks = {i for i, q in enumerate(order) if q == "bigode"}
    for f, a in zip(me.polygons, me.attributes["part"].data): f.material_index = 1 if a.value in ks else 0
    make_actions(rig, o)
    export_fbx(rig, o, os.path.join(out, f"{name}.fbx"))
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(HERE, f"Cat_V6_{name}.blend"))
    print(f"[cat] {name}: {len(me.vertices)} verts {len(me.polygons)} tris {len(bpy.data.actions)} acoes")

def paint(cat, cfg, name, seed, me, order, out, S=1024):
    """Preenche o mapa UV ponto a ponto: cor pela posicao em repouso, faceta e pelo fino no relevo."""
    nT = len(me.polygons); uv = np.empty(len(me.loops) * 2, np.float32); me.uv_layers.active.data.foreach_get("uv", uv); uv = uv.reshape(-1, 3, 2) * S
    li = np.empty(len(me.loops), np.int32); me.loops.foreach_get("vertex_index", li); li = li.reshape(-1, 3)
    co = np.empty(len(me.vertices) * 3, np.float32); me.vertices.foreach_get("co", co); co = co.reshape(-1, 3)
    vn = np.empty(len(me.vertices) * 3, np.float32); me.vertices.foreach_get("normal", vn); vn = vn.reshape(-1, 3)
    part = np.empty(nT, np.int32); me.attributes["part"].data.foreach_get("value", part)
    T = -np.ones((S, S), np.int32); B = np.zeros((S, S, 3), np.float32)
    for t in range(nT):
        a, b, c = uv[t]; lo = np.maximum(np.floor(uv[t].min(0) - 1).astype(int), 0); hi = np.minimum(np.ceil(uv[t].max(0) + 1).astype(int), S - 1)
        X, Y = np.meshgrid(np.arange(lo[0], hi[0] + 1) + 0.5, np.arange(lo[1], hi[1] + 1) + 0.5)
        den = (b[1] - c[1]) * (a[0] - c[0]) + (c[0] - b[0]) * (a[1] - c[1])
        if abs(den) < 1e-9: continue
        w0 = ((b[1] - c[1]) * (X - c[0]) + (c[0] - b[0]) * (Y - c[1])) / den; w1 = ((c[1] - a[1]) * (X - c[0]) + (a[0] - c[0]) * (Y - c[1])) / den; w2 = 1 - w0 - w1
        k = np.minimum(np.minimum(w0, w1), w2); yy, xx = (Y - 0.5).astype(int), (X - 0.5).astype(int)
        ok = (k >= 0) | ((k > -0.12) & (T[yy, xx] < 0))
        T[yy[ok], xx[ok]] = t; B[yy[ok], xx[ok]] = np.stack([w0, w1, w2], -1)[ok]
    mask = T >= 0; t = T[mask]; w = B[mask][..., None]
    P = (co[li[t]] * w).sum(1); N = (vn[li[t]] * w).sum(1); N /= np.linalg.norm(N, axis=1, keepdims=True) + 1e-9
    fn = np.cross(co[li[:, 1]] - co[li[:, 0]], co[li[:, 2]] - co[li[:, 0]]); fn /= np.linalg.norm(fn, axis=1, keepdims=True) + 1e-12
    col = np.zeros_like(P); fur = np.zeros(len(P), bool); height = np.zeros(len(P))
    pn = np.array(order)[part[t]]
    for q in np.unique(pn):
        k = pn == q
        if q != "pelo":
            c = np.tile(lin(EXTRA[q]), (k.sum(), 1))
            if q == "olho":               # quase preto, com um fio da cor do olho embaixo (sem vidro)
                r = np.hypot((np.abs(P[k][:, 0]) - EYE[0]) / 0.0125, (P[k][:, 2] - EYE[1]) / (0.0205 * cfg.get("eye_h", 1)))
                rim = ss(0.7, 0.86, r) if lin(cfg["base"]).max() < 0.12 else ss(0.8, 0.95, r) * 0.6      # gato escuro: aro da cor do olho pra nao sumir
                c += (lin(cfg["eye"]) - c) * np.maximum(rim, ss(-0.004, -0.014, P[k][:, 2] - EYE[1]) * 0.6)[:, None]
            if q == "pingente":           # novelo: voltas de linha
                r = P[k]; c *= (0.72 + 0.28 * ss(0.12, 0.3, np.abs(((r @ V(210, 60, 160) + 2.2 * np.sin(r @ V(40, 0, -60))) % 1) - 0.5) * 2))[:, None]
            col[k] = c; continue
        fur[k] = True
        pk, nk = P[k], N[k]; c, _ = coat(cat, cfg, pk, nk, seed)
        # pincel: fio curto no sentido do corpo, mancha larga e tom por faceta
        q1 = np.stack([pk[:, 0] * 230, pk[:, 1] * 38, pk[:, 2] * 230 + pk[:, 1] * 40], 1); fio = noise(q1 + seed) * 0.6 + noise(q1 * 2.1 + 7) * 0.4 - 0.5
        height[k] = fio
        tone = 1 + 0.13 * fio + 0.10 * (noise(pk * 17 + 3) - 0.5) + 0.05 * (hash3(np.stack([t[k]] * 3, 1) + seed) - 0.5)
        ao = np.concatenate([np.clip(cat.field((a + b * 0.03).astype(np.float32)) / 0.03, 0, 1) for a, b in zip(np.array_split(pk, 12), np.array_split(nk, 12))])
        c = c * tone[:, None]; col[k] = c * (1 - (1 - ao)[:, None] * np.array([0.26, 0.34, 0.30]))
    # relevo: meio caminho entre a normal lisa e a da faceta + pelo fino, no espaco tangente
    e1, e2 = co[li[:, 1]] - co[li[:, 0]], co[li[:, 2]] - co[li[:, 0]]; d1, d2 = (uv[:, 1] - uv[:, 0]) / S, (uv[:, 2] - uv[:, 0]) / S
    det = d1[:, 0] * d2[:, 1] - d2[:, 0] * d1[:, 1]; det = np.where(np.abs(det) < 1e-12, 1e-12, det)
    tg = (e1 * d2[:, 1:2] - e2 * d1[:, 1:2]) / det[:, None]; hand = np.sign(det)
    Tn = tg[t] - N * (tg[t] * N).sum(1, keepdims=True); Tn /= np.linalg.norm(Tn, axis=1, keepdims=True) + 1e-9
    Bn = np.cross(N, Tn) * hand[t][:, None]
    f = N + (fn[t] - N) * np.where(fur, 0.65, 0)[:, None]; f /= np.linalg.norm(f, axis=1, keepdims=True) + 1e-9
    nm = np.stack([(f * Tn).sum(1), (f * Bn).sum(1), np.maximum((f * N).sum(1), 0.2)], 1)
    H = np.zeros((S, S)); H[mask] = height; gy, gx = np.gradient(H); nm[:, 0] -= np.clip(gx[mask], -0.3, 0.3) * 0.4; nm[:, 1] -= np.clip(gy[mask], -0.3, 0.3) * 0.4
    nm /= np.linalg.norm(nm, axis=1, keepdims=True)
    tex = os.path.join(out, "Textures"); os.makedirs(tex, exist_ok=True); res = None
    fill = lin(cfg["base"])
    for kind, val, bg in (("Normal", nm * 0.5 + 0.5, (0.5, 0.5, 1)), ("Albedo", np.clip(col, 0, 1), fill)):
        A = np.tile(np.array(bg, np.float32), (S, S, 1)); A[mask] = val; m = mask.copy()
        for _ in range(8):                # sangra a borda das ilhas
            for ax, sh in ((0, 1), (0, -1), (1, 1), (1, -1)):
                r, rm = np.roll(A, sh, ax), np.roll(m, sh, ax); g = rm & ~m; A[g] = r[g]; m |= g
        if kind == "Albedo": A = np.where(A <= 0.0031308, A * 12.92, 1.055 * np.maximum(A, 1e-9) ** (1 / 2.4) - 0.055)
        im = bpy.data.images.new(f"{name}_{kind}", S, S, alpha=False)
        if kind == "Normal": im.colorspace_settings.name = "Non-Color"
        im.pixels.foreach_set(np.concatenate([A, np.ones((S, S, 1))], -1).astype(np.float32).ravel())
        im.filepath_raw = os.path.join(tex, f"{name}_{kind}.png"); im.file_format = "PNG"; im.save(); res = im
    return res

if __name__ == "__main__":
    OUT, *NAMES = sys.argv[sys.argv.index("--") + 1:]
    for n in NAMES: build(n, OUT)
