# Texturas de detalhe do ambiente (Whiskers). Roda no Blender (usa o numpy dele):
#   blender --background --factory-startup --python env_textures.py -- <pasta_saida>
# Cada textura emenda sem costura (repete no mundo pelo shader Whiskers/Toon, projecao em espaco de mundo).
# Saida: <nome>_Detail.png (variacao de cor, media 0.5 = cor do material sem mudar) e <nome>_Normal.png.
import os
import sys

import bpy
import numpy as np

N = 1024
OUT = sys.argv[sys.argv.index("--") + 1]
os.makedirs(OUT, exist_ok=True)
X, Y = np.meshgrid((np.arange(N) + 0.5) / N, (np.arange(N) + 0.5) / N)  # X = u (colunas), Y = v (linhas)


def smooth(a, b, x):
    t = np.clip((x - a) / (b - a), 0.0, 1.0)
    return t * t * (3 - 2 * t)


def vnoise(gx, gy, seed):
    """Ruido de valor periodico (gx x gy celulas), interpolacao suave."""
    r = np.random.default_rng(seed).random((gy, gx))
    fx = X * gx
    fy = Y * gy
    ix = np.floor(fx).astype(int)
    iy = np.floor(fy).astype(int)
    tx = smooth(0, 1, fx - ix)
    ty = smooth(0, 1, fy - iy)
    a = r[iy % gy, ix % gx]
    b = r[iy % gy, (ix + 1) % gx]
    c = r[(iy + 1) % gy, ix % gx]
    d = r[(iy + 1) % gy, (ix + 1) % gx]
    return (a * (1 - tx) + b * tx) * (1 - ty) + (c * (1 - tx) + d * tx) * ty


def fbm(g, octaves, seed, gy=None, gain=0.5):
    s, amp, tot = 0.0, 1.0, 0.0
    for o in range(octaves):
        s = s + vnoise(g * 2 ** o, (gy or g) * 2 ** o, seed + o) * amp
        tot += amp
        amp *= gain
    return s / tot


def worley(g, seed, jitter=0.85, px=None, py=None):
    """Celulas de Voronoi periodicas (grade com ponto sorteado por celula). Devolve F1, F2 e o id da celula."""
    pts = np.random.default_rng(seed).random((g, g, 2)) * jitter + (1 - jitter) / 2
    fx = (X if px is None else px) * g
    fy = (Y if py is None else py) * g
    cx = np.floor(fx).astype(int)
    cy = np.floor(fy).astype(int)
    f1 = np.full((N, N), 9.0)
    f2 = np.full((N, N), 9.0)
    cid = np.zeros((N, N), int)
    for dy in (-1, 0, 1):
        for dx in (-1, 0, 1):
            nx, ny = cx + dx, cy + dy
            p = pts[ny % g, nx % g]
            d = np.hypot(fx - (nx + p[..., 0]), fy - (ny + p[..., 1]))
            idv = (ny % g) * g + (nx % g)
            m = d < f1
            f2 = np.where(m, f1, np.minimum(f2, d))
            cid = np.where(m, idv, cid)
            f1 = np.where(m, d, f1)
    return f1, f2, cid


def cell_rand(cid, seed, count):
    return np.random.default_rng(seed).random(count)[cid]


def save(name, detail_rgb, height, strength):
    """detail_rgb: NxNx3 (0.5 = neutro). height: NxN 0..1 -> normal map (verde pra cima, padrao Unity)."""
    def write(path, rgb):
        img = bpy.data.images.new(os.path.basename(path), N, N, alpha=False)
        img.colorspace_settings.name = "Non-Color"
        px = np.ones((N, N, 4), np.float32)
        px[..., :3] = np.clip(rgb, 0, 1)
        img.pixels.foreach_set(px.ravel())
        img.filepath_raw = path
        img.file_format = "PNG"
        img.save()

    # Cor sutil: so metade do desvio de matiz (a cor de verdade vem da paleta do material).
    lum = detail_rgb.mean(axis=2, keepdims=True)
    detail_rgb = lum + (detail_rgb - lum) * 0.45
    write(os.path.join(OUT, f"{name}_Detail.png"), detail_rgb)
    k = strength * N / 256.0
    dx = (np.roll(height, -1, 1) - np.roll(height, 1, 1)) * 0.5 * k
    dy = (np.roll(height, -1, 0) - np.roll(height, 1, 0)) * 0.5 * k
    n = np.dstack([-dx, -dy, np.ones_like(height)])
    n /= np.linalg.norm(n, axis=2, keepdims=True)
    write(os.path.join(OUT, f"{name}_Normal.png"), n * 0.5 + 0.5)
    print(f"[env] {name}: media {detail_rgb.mean():.3f}")


def gray(v):
    return np.dstack([v, v, v])


def tint(v, rgb):
    """Variacao de matiz em volta do neutro: rgb = desvio por canal multiplicado por v (-1..1)."""
    return np.dstack([v * rgb[0], v * rgb[1], v * rgb[2]])


# ---------------------------------------------------------------- paralelepipedo (rua) 2 m
def paralelepipedo():
    rows = 16                                           # fiadas de ~12,5 cm
    warp = (fbm(5, 3, 11) - 0.5) * 0.022                # fiadas tortas, assentadas a mao
    wy = (Y + (fbm(5, 3, 12) - 0.5) * 0.016) % 1.0
    row = np.floor(wy * rows).astype(int)
    ly = wy * rows - row
    rng = np.random.default_rng(13)
    h = np.zeros((N, N))
    joint = np.zeros((N, N))
    stone_v = np.zeros((N, N))
    stone_t = np.zeros((N, N))
    for r in range(rows):
        widths = rng.uniform(0.055, 0.13, 40)           # 11 a 26 cm
        edges = np.cumsum(widths)
        edges = edges[: np.searchsorted(edges, 1.0) + 1]
        edges = edges / edges[-1]                       # fecha exatamente em 1: emenda sem costura
        n_st = len(edges)
        inset = rng.uniform(0.04, 0.16, n_st)           # junta mais aberta ou mais fechada em cada pedra
        tilt = rng.uniform(-0.10, 0.10, n_st)           # pedra levemente torta
        start = rng.random()
        m = row == r
        wx = (X[m] + warp[m] + start) % 1.0
        k = np.searchsorted(edges, wx)
        left = np.where(k == 0, 0.0, edges[np.maximum(k - 1, 0)])
        w = edges[k] - left
        lx = (wx - left) / w
        lyy = ly[m] + tilt[k] * (lx - 0.5)
        # retangulo de cantos redondos: cantos circulares no espaco real (largura w*rows vs altura 1)
        asp = 1.0 / (w * rows)
        px = np.abs(lx - 0.5) * 2
        py = np.abs(lyy - 0.5) * 2
        rr = 0.55
        qx = np.maximum(px - (1 - rr * asp), 0) / (rr * asp)
        qy = np.maximum(py - (1 - rr), 0) / rr
        d = np.hypot(qx, qy) + inset[k] * 2
        top = smooth(1.05, 0.55, d)
        dome = (1 - 0.35 * px ** 2) * (1 - 0.35 * py ** 2)
        h[m] = top * dome
        joint[m] = 1 - smooth(1.15, 0.95, d)
        sid = r * 64 + k
        stone_v[m] = np.random.default_rng(14).random(64 * rows)[sid]
        stone_t[m] = np.random.default_rng(15).random(64 * rows)[sid]
    grain = vnoise(380, 380, 16) - 0.5
    speck = (vnoise(700, 700, 18) > 0.86) * 0.06        # graos de mica do granito
    moss = smooth(0.55, 0.78, fbm(5, 3, 17)) * joint
    v = 0.5 + (stone_v - 0.5) * 0.26 + grain * 0.10 + speck + (h - 0.6) * 0.20
    v = v * (0.42 + 0.58 * smooth(0.0, 0.35, h))        # junta funda e escura
    rgb = gray(v) + tint((stone_t - 0.5) * 2, (0.05, 0.0, -0.05))
    rgb += np.dstack([-moss * 0.12, moss * 0.08, -moss * 0.12])
    save("Paralelepipedo", rgb, h + grain * 0.06, 2.6)


# ---------------------------------------------------------------- calcada (pedras quadradas) 2 m
def calcada():
    g = 5
    fx, fy = X * g, Y * g
    lx, ly = fx % 1, fy % 1
    cid = (np.floor(fy).astype(int) % g) * g + (np.floor(fx).astype(int) % g)
    e = np.minimum(np.minimum(lx, 1 - lx), np.minimum(ly, 1 - ly))
    h = smooth(0.012, 0.06, e)
    sv = cell_rand(cid, 21, g * g)
    grain = vnoise(300, 300, 22) - 0.5
    stain = fbm(4, 4, 23) - 0.5
    v = 0.5 + (sv - 0.5) * 0.10 + grain * 0.07 + stain * 0.10
    v = v * (0.7 + 0.3 * h)
    save("Calcada", gray(v), h + grain * 0.03, 1.4)


# ---------------------------------------------------------------- pedras irregulares (caminho, praca) 2 m
def caminho():
    warp = (fbm(8, 2, 31) - 0.5) * 0.02
    f1, f2, cid = worley(9, 32, 0.9, (X + warp) % 1.0, (Y - warp) % 1.0)
    edge = f2 - f1
    h = smooth(0.03, 0.16, edge) * (0.7 + 0.3 * (1 - np.clip(f1 * 1.2, 0, 1)))
    sv = cell_rand(cid, 33, 81)
    st = cell_rand(cid, 34, 81)
    grain = vnoise(320, 320, 35) - 0.5
    v = 0.5 + (sv - 0.5) * 0.22 + grain * 0.08
    v = v * (0.5 + 0.5 * smooth(0.0, 0.08, edge))
    grass = (edge < 0.035).astype(float)
    rgb = gray(v) + tint((st - 0.5) * 2, (0.05, 0.01, -0.05))
    rgb += np.dstack([-grass * 0.10, grass * 0.08, -grass * 0.12])  # grama entre as pedras
    save("Caminho", rgb, h + grain * 0.05, 2.0)


# ---------------------------------------------------------------- grama 4 m
def grama():
    patch = fbm(5, 4, 41) - 0.5
    clumps = fbm(40, 2, 42) - 0.5
    blades = vnoise(420, 140, 43) - 0.5                     # fios levemente esticados
    clover = smooth(0.06, 0.0, worley(48, 44)[0] / 1.0) * (fbm(7, 2, 45) > 0.55)
    v = 0.5 + patch * 0.16 + clumps * 0.16 + blades * 0.14 + clover * 0.06
    rgb = gray(v) + tint(patch * 2, (0.06, 0.03, -0.06))   # manchas mais secas (amareladas)
    save("Grama", rgb, clumps * 0.7 + blades * 0.5, 1.6)


# ---------------------------------------------------------------- telha (casas) 2 m
def telha():
    rows, cols = 8, 7
    fy = Y * rows
    row = np.floor(fy).astype(int)
    ly = fy - row
    fx = X * cols + (row % 2) * 0.5
    col = np.floor(fx).astype(int) % cols
    lx = fx - np.floor(fx)
    barrel = np.sqrt(np.clip(1 - (2 * lx - 1) ** 2, 0, 1))
    curve = ly - 0.16 * (1 - barrel)                       # borda de baixo arredondada (telha colonial)
    lip = smooth(0.0, 0.10, curve)                         # a fiada de cima faz sombra na de baixo
    h = barrel * 0.75 + (1 - ly) * 0.35
    h = h * lip
    cid = row * cols + col
    tv = cell_rand(cid, 51, rows * cols)
    worn = (cell_rand(cid, 52, rows * cols) > 0.88) * 0.12
    grime = fbm(6, 3, 53) - 0.5
    v = 0.5 + (tv - 0.5) * 0.16 - worn + grime * 0.10 + (barrel - 0.6) * 0.34
    v = v * (0.45 + 0.55 * lip)
    rgb = gray(v) + tint((tv - 0.5) * 2, (0.04, 0.0, -0.03))
    save("Telha", rgb, h, 2.0)


# ---------------------------------------------------------------- telhado de zinco (lojas) 2 m
def zinco():
    ribs = 5
    lx = (X * ribs) % 1
    h = np.exp(-((lx - 0.5) ** 2) / 0.002)
    streak = vnoise(20, 2, 61) - 0.5
    grime = fbm(5, 3, 62) - 0.5
    v = 0.5 + streak * 0.08 + grime * 0.08 + h * 0.10
    save("Zinco", gray(v), h, 1.4)


# ---------------------------------------------------------------- tabuas de madeira (parede de casa) 2 m
def tabuas():
    boards = 10
    fy = Y * boards
    b = np.floor(fy).astype(int)
    ly = fy - b
    h = ly * 0.6 + smooth(0.0, 0.08, ly) * 0.4             # tabua sobreposta: borda de baixo em sombra
    rng = np.random.default_rng(71)
    joint = np.zeros((N, N))
    for k in range(boards):
        for j in rng.random(2):
            m = b == k
            joint[m] = np.maximum(joint[m], smooth(0.004, 0.0, np.abs(((X[m] - j + 0.5) % 1.0) - 0.5)))
    grain = vnoise(6, 220, 72) - 0.5
    grain2 = vnoise(3, 90, 73) - 0.5
    bv = cell_rand(b % boards, 74, boards)
    v = 0.5 + grain * 0.10 + grain2 * 0.08 + (bv - 0.5) * 0.10
    v = v * (0.6 + 0.4 * smooth(0.0, 0.08, ly)) * (1 - joint * 0.35)
    save("Tabuas", gray(v), h - joint * 0.3 + grain * 0.05, 1.8)


# ---------------------------------------------------------------- tijolo 2 m
def tijolo():
    rows, cols = 20, 8
    fy = Y * rows
    r = np.floor(fy).astype(int)
    ly = fy - r
    fx = X * cols + (r % 2) * 0.5
    c = np.floor(fx).astype(int) % cols
    lx = fx - np.floor(fx)
    e = np.minimum(np.minimum(lx, 1 - lx) * 2.5, np.minimum(ly, 1 - ly))
    h = smooth(0.04, 0.16, e)
    cid = r * cols + c
    bv = cell_rand(cid, 81, rows * cols)
    bt = cell_rand(cid, 82, rows * cols)
    grain = vnoise(260, 260, 83) - 0.5
    v = 0.5 + (bv - 0.5) * 0.20 + grain * 0.10
    v = np.where(h < 0.3, 0.62 + grain * 0.05, v)          # argamassa clara
    rgb = gray(v) + tint((bt - 0.5) * 2 * (h > 0.3), (0.05, 0.0, -0.04))
    save("Tijolo", rgb, h + grain * 0.05, 1.8)


# ---------------------------------------------------------------- reboco 2 m
def reboco():
    soft = fbm(4, 5, 91) - 0.5
    grain = vnoise(300, 300, 92) - 0.5
    rain = (vnoise(28, 3, 93) - 0.5) * smooth(0.5, 1.0, 1 - Y)   # escorrido leve perto do topo
    v = 0.5 + soft * 0.10 + grain * 0.06 + rain * 0.05
    save("Reboco", gray(v), soft * 0.4 + grain * 0.5, 1.0)


# ---------------------------------------------------------------- piso de madeira 2 m
def piso_madeira():
    planks = 11
    fy = Y * planks
    p = np.floor(fy).astype(int)
    ly = fy - p
    rng = np.random.default_rng(101)
    offs = rng.random(planks)
    fx = (X + offs[p % planks]) % 1.0
    seg = np.floor(fx * 2).astype(int)
    lx = (fx * 2) % 1
    e = np.minimum(np.minimum(ly, 1 - ly), np.minimum(lx, 1 - lx) * 0.2)
    h = smooth(0.0, 0.05, e)
    pv = cell_rand(p * 2 + seg, 102, planks * 2)
    grain = vnoise(8, 160, 103) - 0.5                     # veio ao longo da tabua
    v = 0.5 + grain * 0.12 + (pv - 0.5) * 0.16
    v = v * (0.7 + 0.3 * h)
    save("PisoMadeira", gray(v), h + grain * 0.05, 1.2)


# ---------------------------------------------------------------- piso de ceramica 1,8 m
def ceramica():
    g = 6
    lx, ly = (X * g) % 1, (Y * g) % 1
    e = np.minimum(np.minimum(lx, 1 - lx), np.minimum(ly, 1 - ly))
    h = smooth(0.01, 0.03, e)
    cid = (np.floor(Y * g).astype(int) % g) * g + (np.floor(X * g).astype(int) % g)
    tv = cell_rand(cid, 111, g * g)
    soft = fbm(5, 3, 112) - 0.5
    v = 0.5 + (tv - 0.5) * 0.05 + soft * 0.05
    v = np.where(h < 0.5, 0.42, v)
    save("Ceramica", gray(v), h, 0.8)


# ---------------------------------------------------------------- casca de arvore 1 m (fissuras verticais)
def casca():
    ridges = np.abs(vnoise(18, 3, 121) - 0.5) * 2
    fine = vnoise(60, 10, 122) - 0.5
    h = smooth(0.05, 0.5, ridges) * 0.8 + fine * 0.2
    v = 0.5 + (h - 0.5) * 0.35 + fine * 0.08
    save("Casca", gray(v), h, 2.4)


# ---------------------------------------------------------------- folhagem 1,5 m (tufos de folha)
def folhas():
    f1, f2, cid = worley(22, 131, 0.95)
    edge = f2 - f1
    tuft = smooth(0.0, 0.25, edge) * (1 - np.clip(f1 * 1.4, 0, 1))
    small = worley(60, 132, 0.95)
    leaf = smooth(0.0, 0.2, small[1] - small[0])
    tv = cell_rand(cid, 133, 22 * 22)
    v = 0.5 + (tuft - 0.5) * 0.30 + (leaf - 0.5) * 0.14 + (tv - 0.5) * 0.10
    rgb = gray(v) + tint((tv - 0.5) * 2, (0.05, 0.03, -0.05)) + np.dstack([tuft * 0.04, tuft * 0.05, -tuft * 0.02])
    save("Folhas", rgb, tuft * 0.8 + leaf * 0.3, 2.0)


for fn in (paralelepipedo, calcada, caminho, grama, telha, zinco, tabuas, tijolo, reboco, piso_madeira, ceramica, casca, folhas):
    fn()
print("[env] pronto")
