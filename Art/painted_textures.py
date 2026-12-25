# Texturas PINTADAS do ambiente (Whiskers, biblia visual cozy). Roda no Blender (usa o numpy dele):
#   blender --background --factory-startup --python painted_textures.py -- <pasta_saida>
# Diferente de env_textures.py (relevo + grao de ruido), aqui cada peca e desenhada como pintura:
# tom chapado por peca, chanfro pintado (luz em cima/esquerda, sombra embaixo/direita), junta
# escura tracada e pinceladas de verdade carimbadas dentro de cada peca. Sem grao fino.
# Saida: <nome>_Detail.png (multiplica a cor da paleta, 0.5 = neutro) e <nome>_Normal.png (relevo fraco).
# Tudo emenda sem costura (repete pelo mundo no shader Whiskers/Toon).
import os
import sys

import bpy
import numpy as np

N = 1024
OUT = sys.argv[sys.argv.index("--") + 1]
os.makedirs(OUT, exist_ok=True)
X, Y = np.meshgrid((np.arange(N) + 0.5) / N, (np.arange(N) + 0.5) / N)  # Y cresce pra "cima" da imagem


# ---------------------------------------------------------------- ruido base (so pra formas grandes)
def smooth(a, b, x):
    t = np.clip((x - a) / (b - a), 0.0, 1.0)
    return t * t * (3 - 2 * t)


def vnoise(gx, gy, seed):
    r = np.random.default_rng(seed).random((gy, gx))
    fx, fy = X * gx, Y * gy
    ix, iy = np.floor(fx).astype(int), np.floor(fy).astype(int)
    tx, ty = smooth(0, 1, fx - ix), smooth(0, 1, fy - iy)
    a, b = r[iy % gy, ix % gx], r[iy % gy, (ix + 1) % gx]
    c, d = r[(iy + 1) % gy, ix % gx], r[(iy + 1) % gy, (ix + 1) % gx]
    return (a * (1 - tx) + b * tx) * (1 - ty) + (c * (1 - tx) + d * tx) * ty


def fbm(g, octaves, seed):
    s, amp, tot = 0.0, 1.0, 0.0
    for o in range(octaves):
        s = s + vnoise(g * 2 ** o, g * 2 ** o, seed + o) * amp
        tot += amp
        amp *= 0.5
    return s / tot


def worley(g, seed, jitter=0.9, px=None, py=None):
    pts = np.random.default_rng(seed).random((g, g, 2)) * jitter + (1 - jitter) / 2
    fx, fy = (X if px is None else px) * g, (Y if py is None else py) * g
    cx, cy = np.floor(fx).astype(int), np.floor(fy).astype(int)
    f1, f2 = np.full((N, N), 9.0), np.full((N, N), 9.0)
    cid = np.zeros((N, N), int)
    for dy in (-1, 0, 1):
        for dx in (-1, 0, 1):
            nx, ny = cx + dx, cy + dy
            p = pts[ny % g, nx % g]
            d = np.hypot(fx - (nx + p[..., 0]), fy - (ny + p[..., 1]))
            m = d < f1
            f2 = np.where(m, f1, np.minimum(f2, d))
            cid = np.where(m, (ny % g) * g + (nx % g), cid)
            f1 = np.where(m, d, f1)
    return f1, f2, cid


def posterize(v, levels, soft=0.25):
    """Degraus suaves: tom de pintura em camadas, nao gradiente continuo."""
    s = v * levels
    f = np.floor(s)
    return (f + smooth(0.5 - soft, 0.5 + soft, s - f)) / levels


# ---------------------------------------------------------------- pincel
def brush(canvas, n, length, width, angle, jitter, tone, seed, region=None, opacity=0.55):
    """Carimba n pinceladas (elipse afinada nas pontas, borda limpa). Emenda nas bordas da imagem.
    tone(cx, cy, rng) -> cor rgb da pincelada. region: mapa de pecas; a pincelada nao vaza da peca."""
    rng = np.random.default_rng(seed)
    r = int(length / 2 + width) + 2
    off = np.arange(-r, r + 1)
    dx, dy = np.meshgrid(off, off)
    for _ in range(n):
        cx, cy = rng.integers(0, N), rng.integers(0, N)
        a = angle + rng.uniform(-jitter, jitter)
        L = length * rng.uniform(0.6, 1.3)
        W = width * rng.uniform(0.7, 1.3)
        u = dx * np.cos(a) + dy * np.sin(a)
        v = -dx * np.sin(a) + dy * np.cos(a)
        along = np.clip(1 - (2 * u / L) ** 2, 0, 1)
        half = W / 2 * np.sqrt(along)                       # afina nas pontas
        shape = np.clip(half - np.abs(v) + 0.5, 0, 1) * (along > 0)
        ys, xs = (cy + off) % N, (cx + off) % N
        win = np.ix_(ys, xs)
        if region is not None:
            shape = shape * (region[win] == region[cy, cx])
        al = (shape * opacity * rng.uniform(0.6, 1.0))[..., None]
        canvas[win] = canvas[win] * (1 - al) + np.asarray(tone(cx, cy, rng)) * al


def lit_from(height, k):
    """Luz pintada vinda de cima/esquerda, em 3 degraus (chanfro desenhado)."""
    gx = (np.roll(height, -1, 1) - np.roll(height, 1, 1)) * 0.5 * N / 256
    gy = (np.roll(height, -1, 0) - np.roll(height, 1, 0)) * 0.5 * N / 256
    lit = np.clip((0.55 * gx - 0.65 * gy) * k, -1, 1)   # >0 de frente pra luz (esquerda/cima), <0 de costas
    return posterize(lit * 0.5 + 0.5, 3, 0.18) * 2 - 1


def gray(v):
    return np.dstack([v, v, v])


def warm(v, amt):
    """Desvio de matiz em volta do neutro: amt>0 puxa pro quente, <0 pro frio."""
    return np.dstack([v + amt * 0.05, v, v - amt * 0.05])


# contraste extra por textura: a camera fica a ~20 m, detalhe fraco some na tela
CONTRAST = {"Patina": 1.0, "Folhagem": 1.5, "Areia": 1.6, "Grama": 1.9, "Calcada": 1.6, "Reboco": 1.5, "Asfalto": 2.2}


def save(name, rgb, height, strength, keep_hue=False):
    def write(path, data, alpha=None):
        img = bpy.data.images.new(os.path.basename(path), N, N, alpha=alpha is not None)
        img.colorspace_settings.name = "Non-Color"
        px = np.ones((N, N, 4), np.float32)
        px[..., :3] = np.clip(data, 0, 1)
        if alpha is not None:
            px[..., 3] = alpha
        img.pixels.foreach_set(px.ravel())
        img.filepath_raw = path
        img.file_format = "PNG"
        img.save()

    lum = rgb.mean(axis=2, keepdims=True)
    if not keep_hue:
        rgb = lum + (rgb - lum) * 0.5      # matiz contido: a cor de verdade vem da paleta do material
    rgb = rgb * (0.5 / rgb.mean())         # media no neutro: a paleta nao clareia nem escurece
    rgb = 0.5 + (rgb - 0.5) * CONTRAST.get(name, 1.3)
    hn = (height - height.min()) / max(height.max() - height.min(), 1e-6)
    write(os.path.join(OUT, f"{name}_Detail.png"), rgb, hn)   # alfa = altura (nivel/parallax no shader)
    k = strength * N / 256.0
    dx = (np.roll(height, -1, 1) - np.roll(height, 1, 1)) * 0.5 * k
    dy = (np.roll(height, -1, 0) - np.roll(height, 1, 0)) * 0.5 * k
    nrm = np.dstack([-dx, -dy, np.ones_like(height)])
    nrm /= np.linalg.norm(nrm, axis=2, keepdims=True)
    write(os.path.join(OUT, f"{name}_Normal.png"), nrm * 0.5 + 0.5)
    print(f"[pint] {name}: media {rgb.mean():.3f}")


# ---------------------------------------------------------------- pintor de pecas (pedra, tijolo, telha...)
def paint_pieces(name, cid, inside, joint_w, rng_seed, base_spread=0.16, stroke_angle=0.0, stroke_jitter=0.6,
                 stroke_len=34, stroke_w=7, strokes=2600, bevel=1.0, joint_tone=0.22, warm_spread=1.0,
                 extra=None, normal=0.8, height_override=None, relief=None):
    """cid: id da peca por pixel. inside: 0 na junta -> 1 no miolo da peca (distancia a borda)."""
    rng = np.random.default_rng(rng_seed)
    ids = cid.max() + 1
    tone = rng.uniform(-1, 1, ids)
    hue = rng.uniform(-1, 1, ids)
    base = 0.56 + posterize(tone * 0.5 + 0.5, 4, 0.2)[cid] * base_spread * 2 - base_spread
    # leve gradiente dentro da peca: mais claro no alto (pintura, nao sombra fisica)
    height = smooth(0.0, joint_w * 2.2, inside)
    if relief:
        # desnivel: cada peca numa altura e levemente inclinada (assentamento torto), miolo abaulado
        lift, tilt, dome = relief
        ang_x, ang_y = 2 * np.pi * X, 2 * np.pi * Y
        cnt = np.bincount(cid.ravel(), minlength=ids)
        def circ_mean(a):   # media circular: peca que cruza a borda da textura nao quebra
            sn = np.bincount(cid.ravel(), np.sin(a).ravel(), ids)
            cs = np.bincount(cid.ravel(), np.cos(a).ravel(), ids)
            return np.arctan2(sn, cs) / (2 * np.pi)
        cx, cy = circ_mean(ang_x), circ_mean(ang_y)
        dx = (X - cx[cid] + 0.5) % 1.0 - 0.5
        dy = (Y - cy[cid] + 0.5) % 1.0 - 0.5
        size = np.sqrt(np.maximum(cnt, 1) / (N * N) / np.pi)[cid]
        sx, sy = rng.normal(0, 1, ids), rng.normal(0, 1, ids)
        lv = rng.uniform(-1, 1, ids)
        shape = smooth(0.0, joint_w * 2.2, inside)
        body = 1 + lv[cid] * lift + (sx[cid] * dx + sy[cid] * dy) / size * tilt + smooth(0.0, 0.3, inside / np.maximum(size * 4, 1e-3)) * dome
        height = shape * body
    lit = lit_from(height, 6.0) * bevel
    v = base + lit * 0.09
    canvas = warm(v, hue[cid] * warm_spread)
    # pinceladas dentro de cada peca, um pouco mais clara/escura que o tom dela
    def stroke_tone(cx, cy, r):
        t = base[cy, cx] + r.choice([-1, 1]) * r.uniform(0.03, 0.07)
        h = hue[cid[cy, cx]] * warm_spread + r.uniform(-0.4, 0.4)
        return (t + h * 0.05, t, t - h * 0.05)
    brush(canvas, strokes, stroke_len, stroke_w, stroke_angle, stroke_jitter, stroke_tone, rng_seed + 1,
          region=cid, opacity=0.5)
    # junta: traco escuro pintado, com borda limpa
    joint = 1 - smooth(joint_w * 0.6, joint_w, inside)
    canvas = canvas * (1 - joint[..., None]) + np.array([joint_tone + 0.02, joint_tone, joint_tone + 0.03]) * joint[..., None]
    if extra:
        canvas = extra(canvas, joint)
    save(name, canvas, height if height_override is None else height_override, normal)


# ---------------------------------------------------------------- paralelepipedo irregular (rua) 2 m
def paralelepipedo():
    rows = 14
    warp = (fbm(4, 2, 11) - 0.5) * 0.02
    wy = (Y + (fbm(4, 2, 12) - 0.5) * 0.014) % 1.0
    row = np.floor(wy * rows).astype(int)
    ly = wy * rows - row
    rng = np.random.default_rng(13)
    cid = np.zeros((N, N), int)
    inside = np.zeros((N, N))
    for r in range(rows):
        widths = rng.uniform(0.06, 0.13, 40)
        edges = np.cumsum(widths)
        edges = edges[: np.searchsorted(edges, 1.0) + 1]
        edges = edges / edges[-1]
        inset = rng.uniform(0.0, 0.03, len(edges))
        start = rng.random()
        m = row == r
        wx = (X[m] + warp[m] + start) % 1.0
        k = np.searchsorted(edges, wx)
        left = np.where(k == 0, 0.0, edges[np.maximum(k - 1, 0)])
        w = edges[k] - left
        lx = (wx - left) / w
        # distancia a borda em unidades da fiada, cantos arredondados
        ex = np.minimum(lx, 1 - lx) * w * rows
        ey = np.minimum(ly[m], 1 - ly[m])
        rr = 0.28
        cx = np.maximum(rr - ex, 0)
        cy = np.maximum(rr - ey, 0)
        inside[m] = np.where((cx > 0) & (cy > 0), rr - np.hypot(cx, cy), np.minimum(ex, ey)) - inset[k]
        cid[m] = r * 64 + k
    _, cid = np.unique(cid, return_inverse=True)
    cid = cid.reshape(N, N)

    def moss(canvas, joint):
        mo = smooth(0.6, 0.75, fbm(5, 3, 17)) * joint
        return canvas + np.dstack([-mo * 0.10, mo * 0.06, -mo * 0.10])
    paint_pieces("Paralelepipedo", cid, inside, 0.06, 21, joint_tone=0.30, base_spread=0.14, stroke_angle=0.0, stroke_jitter=0.5,
                 stroke_len=30, stroke_w=7, strokes=3200, extra=moss, normal=1.1, relief=(0.3, 0.18, 0.45))


# ---------------------------------------------------------------- calcada (placas quadradas) 2 m
def calcada():
    g = 5
    lx, ly = (X * g) % 1, (Y * g) % 1
    cid = (np.floor(Y * g).astype(int) % g) * g + (np.floor(X * g).astype(int) % g)
    inside = np.minimum(np.minimum(lx, 1 - lx), np.minimum(ly, 1 - ly))

    def cracks(canvas, joint):
        # rachaduras finas desenhadas em algumas placas (linha escura com luz do lado)
        f1, f2, _ = worley(7, 33, 1.0)
        line = (1 - smooth(0.0, 0.012, f2 - f1)) * (fbm(3, 2, 34) > 0.62)
        return canvas * (1 - line[..., None] * 0.35)
    paint_pieces("Calcada", cid, inside, 0.028, 31, base_spread=0.07, stroke_angle=0.3, stroke_jitter=3.1,
                 stroke_len=44, stroke_w=10, strokes=2200, bevel=0.7, joint_tone=0.34, warm_spread=0.6,
                 extra=cracks, normal=0.8, relief=(0.18, 0.12, 0.08))


# ---------------------------------------------------------------- caminho de pedras (portas, praca) 2 m
def caminho():
    warp = (fbm(6, 2, 41) - 0.5) * 0.02
    f1, f2, cid = worley(7, 42, 0.9, (X + warp) % 1.0, (Y - warp) % 1.0)
    inside = (f2 - f1) * 0.5
    dome = smooth(0.0, 0.09, inside)                     # pedra abaulada: sobe devagar ate o miolo
    rng = np.random.default_rng(45)
    lift = rng.uniform(0.6, 1.0, cid.max() + 1)[cid]     # cada pedra numa altura

    def life(canvas, joint):
        ao = (1 - smooth(0.0, 0.05, inside))[..., None]   # sombra na base de cada pedra
        canvas = canvas * (1 - ao * 0.28)
        mo = joint * smooth(0.45, 0.6, fbm(6, 3, 43))     # musgo/grama nas juntas
        canvas = canvas * (1 - mo[..., None]) + np.array([0.38, 0.55, 0.28]) * mo[..., None]
        edge = smooth(0.02, 0.06, inside) * (1 - smooth(0.06, 0.1, inside)) * smooth(0.55, 0.7, fbm(9, 2, 46))
        canvas = canvas + np.dstack([-edge * 0.06, edge * 0.05, -edge * 0.06])   # musgo subindo na borda
        pf1, pf2, _ = worley(48, 47, 1.0)
        peb = (pf1 < 0.18) * joint * (1 - mo)             # pedrisco claro no fundo da junta
        return canvas * (1 - peb[..., None] * 0.6) + 0.62 * peb[..., None] * 0.6
    height_cb = dome * lift
    paint_pieces("Caminho", cid, inside, 0.035, 44, base_spread=0.17, stroke_angle=0.0, stroke_jitter=3.1,
                 stroke_len=28, stroke_w=8, strokes=2600, bevel=1.4, joint_tone=0.2, extra=life, normal=1.4,
                 height_override=height_cb)


# ---------------------------------------------------------------- asfalto do estacionamento 4 m
def asfalto():
    big = fbm(3, 3, 201)
    v = 0.52 + (posterize(big, 4, 0.3) - 0.5) * 0.10
    canvas = warm(v, (big - 0.5) * -1.5)
    # agregado: pedrinhas claras e escuras
    f1, _, gid = worley(90, 202, 1.0)
    rng = np.random.default_rng(203)
    gt = rng.uniform(-1, 1, gid.max() + 1)[gid]
    agg = (f1 < 0.33)
    canvas = canvas + (agg * gt * 0.09)[..., None]
    # remendo mais escuro e liso, com borda
    patch = smooth(0.70, 0.72, fbm(2, 2, 204))
    canvas = canvas * (1 - patch[..., None] * 0.16)
    # manchas de oleo bem suaves
    oil = smooth(0.62, 0.8, fbm(4, 2, 205)) * (1 - patch)
    canvas = canvas * (1 - oil[..., None] * 0.12)
    # rachaduras com grama brotando
    c1, c2, _ = worley(4, 206, 1.0)
    crack = (1 - smooth(0.0, 0.01, c2 - c1)) * (fbm(3, 2, 207) > 0.6)
    canvas = canvas * (1 - crack[..., None] * 0.5)
    sprout = crack * (fbm(12, 2, 208) > 0.55)
    canvas = canvas * (1 - sprout[..., None]) + np.array([0.42, 0.56, 0.3]) * sprout[..., None]
    def tone(cx, cy, r):
        t = v[cy, cx] + r.choice([-1, 1]) * r.uniform(0.02, 0.04)
        return (t, t, t + 0.01)
    brush(canvas, 1600, 60, 14, 0.0, 3.1, tone, 209, opacity=0.35)
    height = 0.5 + agg * 0.25 - crack * 0.5 - patch * 0.08
    save("Asfalto", canvas, height, 0.7)


# ---------------------------------------------------------------- tabuas do pier (gastas, pregos, sal) 2 m
def deck():
    boards = 6
    fx = X * boards
    b = np.floor(fx).astype(int) % boards
    lx = fx - np.floor(fx)
    rng = np.random.default_rng(301)
    seam = rng.random(boards)
    sy = np.abs(((Y - seam[b]) % 1.0) - 0.5)
    seg = (((Y - seam[b]) % 1.0) < 0.5).astype(int)
    cid = b * 2 + seg
    inside = np.minimum(np.minimum(lx, 1 - lx), (0.5 - sy) * boards) / boards * 6
    tone = rng.uniform(-1, 1, boards * 2)
    base = 0.56 + posterize(tone * 0.5 + 0.5, 4, 0.2)[cid] * 0.26 - 0.13
    wav = (X * boards * 6 + (fbm(3, 3, 302) - 0.5) * 2.5 + cid * 0.41) % 1.0
    grain = (1 - smooth(0.0, 0.12, np.abs(wav - 0.5))) * 0.08
    worn = smooth(0.5, 0.75, fbm(4, 3, 303))          # madeira lavada pelo sal: mais clara e fria
    v = base - grain + worn * 0.07
    height = smooth(0.0, 0.06, inside) - grain * 0.6
    v = v + lit_from(height, 6.0) * 0.08
    canvas = warm(v, 0.5 - worn * 1.2)
    def stroke_tone(cx, cy, r):
        t = v[cy, cx] + r.choice([-1, 1]) * r.uniform(0.02, 0.05)
        return (t + 0.02, t, t - 0.02)
    brush(canvas, 1800, 80, 5, np.pi / 2, 0.05, stroke_tone, 304, region=cid, opacity=0.45)
    # pregos: dois por ponta de tabua, escuros com brilho
    nails = np.zeros((N, N))
    for k in range(boards):
        for dy in (-0.035, 0.035):
            for nx in (0.22, 0.78):
                cx, cy = (k + nx) / boards, (seam[k] + dy) % 1.0
                d = np.hypot(((X - cx + 0.5) % 1 - 0.5) * N, ((Y - cy + 0.5) % 1 - 0.5) * N)
                nails = np.maximum(nails, d < 5)
    canvas = canvas * (1 - nails[..., None] * 0.55)
    joint = 1 - smooth(0.02, 0.05, inside)
    canvas = canvas * (1 - joint[..., None]) + 0.18 * joint[..., None]
    save("Deck", canvas, height - joint * 0.4, 0.8)


# ---------------------------------------------------------------- tijolo 2 m
def tijolo():
    rows, cols = 18, 7
    fy = Y * rows
    r = np.floor(fy).astype(int)
    ly = fy - r
    fx = X * cols + (r % 2) * 0.5
    c = np.floor(fx).astype(int) % cols
    lx = fx - np.floor(fx)
    inside = np.minimum(np.minimum(lx, 1 - lx) * cols / rows * 2.6, np.minimum(ly, 1 - ly)) * 0.5
    paint_pieces("Tijolo", (r % rows) * cols + c, inside, 0.05, 51, base_spread=0.14, stroke_angle=0.0,
                 stroke_jitter=0.25, stroke_len=36, stroke_w=6, strokes=2400, joint_tone=0.66, warm_spread=1.2)


# ---------------------------------------------------------------- telha colonial 2 m
def telha():
    rows, cols = 8, 7
    fy = Y * rows
    row = np.floor(fy).astype(int)
    ly = fy - row
    fx = X * cols + (row % 2) * 0.5
    col = np.floor(fx).astype(int) % cols
    lx = fx - np.floor(fx)
    barrel = np.sqrt(np.clip(1 - (2 * lx - 1) ** 2, 0, 1))
    cid = (row % rows) * cols + col
    rng = np.random.default_rng(61)
    tone = rng.uniform(-1, 1, rows * cols)
    hue = rng.uniform(-1, 1, rows * cols)
    base = 0.55 + posterize(tone * 0.5 + 0.5, 4, 0.2)[cid] * 0.26 - 0.13
    # volume pintado do canal: faixa clara num lado, escura no outro (3 degraus)
    shade = posterize(np.clip(1 - lx * 1.15, 0, 1), 3, 0.15) - 0.5
    v = base + shade * 0.16 * barrel + (barrel - 0.7) * 0.10
    # borda de baixo arredondada + sombra que a fiada de cima joga
    curve = ly - 0.18 * (1 - barrel)
    under = smooth(0.0, 0.07, curve)
    v = v * (0.55 + 0.45 * under)
    canvas = warm(v, hue[cid])
    def stroke_tone(cx, cy, r):
        t = v[cy, cx] + r.choice([-1, 1]) * r.uniform(0.03, 0.06)
        return (t + hue[cid[cy, cx]] * 0.05, t, t - hue[cid[cy, cx]] * 0.05)
    brush(canvas, 2600, 30, 6, np.pi / 2, 0.25, stroke_tone, 62, region=cid, opacity=0.45)
    # contorno escuro da borda de baixo (traco de desenho)
    edge = (1 - smooth(0.0, 0.025, np.abs(curve))) * 0.55
    canvas = canvas * (1 - edge[..., None]) + 0.2 * edge[..., None]
    save("Telha", canvas, barrel * 0.6 * under + (1 - ly) * 0.3, 0.9)


# ---------------------------------------------------------------- madeira (tabuas de parede e piso) 2 m
def madeira():
    boards = 10
    fy = Y * boards
    b = np.floor(fy).astype(int) % boards
    ly = fy - np.floor(fy)
    rng = np.random.default_rng(71)
    # emenda das tabuas: 2 por fileira em posicoes sorteadas
    seams = rng.random((boards, 2))
    sx = np.ones((N, N))
    seg = np.zeros((N, N), int)
    for k in range(boards):
        m = b == k
        d0 = ((X[m] - seams[k, 0]) % 1.0)
        d1 = ((X[m] - seams[k, 1]) % 1.0)
        sx[m] = np.minimum(np.minimum(d0, 1 - d0), np.minimum(d1, 1 - d1)) * boards
        seg[m] = (d0 < d1).astype(int)
    cid = b * 2 + seg
    inside = np.minimum(np.minimum(ly, 1 - ly), sx) * 0.5
    tone = rng.uniform(-1, 1, boards * 2)
    base = 0.56 + posterize(tone * 0.5 + 0.5, 4, 0.2)[cid] * 0.22 - 0.11
    # veio desenhado: linhas onduladas ao longo da tabua, em 2 tons
    wav = (Y * boards * 7 + (fbm(3, 3, 72) - 0.5) * 3.0 + cid * 0.37) % 1.0
    grain = (1 - smooth(0.0, 0.10, np.abs(wav - 0.5))) * 0.07
    # nos: elipses com aneis
    knots = np.zeros((N, N))
    for _ in range(9):
        kx, ky = rng.random(), (rng.integers(0, boards) + 0.5) / boards
        ddx = ((X - kx + 0.5) % 1.0 - 0.5) * 3.0
        ddy = ((Y - ky + 0.5) % 1.0 - 0.5) * boards * 1.1
        rr = np.hypot(ddx, ddy)
        knots = np.maximum(knots, (rr < 0.6) * (0.5 + 0.5 * np.cos(rr * 22)) * (1 - rr / 0.6))
    v = base - grain - knots * 0.10
    height = smooth(0.0, 0.08, inside)
    v = v + lit_from(height, 6.0) * 0.08
    canvas = warm(v, 0.4 * np.ones_like(v))
    def stroke_tone(cx, cy, r):
        t = v[cy, cx] + r.choice([-1, 1]) * r.uniform(0.02, 0.05)
        return (t + 0.02, t, t - 0.02)
    brush(canvas, 2200, 70, 5, 0.0, 0.05, stroke_tone, 73, region=cid, opacity=0.45)
    joint = 1 - smooth(0.02, 0.035, inside)
    canvas = canvas * (1 - joint[..., None]) + 0.24 * joint[..., None]
    save("Madeira", canvas, height, 0.6)


# ---------------------------------------------------------------- reboco com manchas e pinceladas 2 m
def reboco():
    big = posterize(fbm(3, 3, 81), 4, 0.3)
    v = 0.56 + (big - 0.5) * 0.10
    canvas = warm(v, (fbm(2, 2, 82) - 0.5) * 2)
    def stroke_tone(cx, cy, r):
        t = v[cy, cx] + r.choice([-1, 1]) * r.uniform(0.02, 0.05)
        return (t + 0.01, t, t - 0.01)
    # massa espalhada: pinceladas largas cruzadas
    brush(canvas, 1500, 90, 22, 0.25, 0.5, stroke_tone, 83, opacity=0.35)
    brush(canvas, 900, 60, 14, -0.4, 0.5, stroke_tone, 84, opacity=0.35)
    # manchas de umidade/desgaste: borda desenhada mais escura
    stain_f = fbm(4, 3, 85)
    stain = smooth(0.66, 0.70, stain_f)
    rim = smooth(0.64, 0.67, stain_f) - stain
    canvas = canvas * (1 - stain[..., None] * 0.07) * (1 - rim[..., None] * 0.10)
    height = big * 0.2
    save("Reboco", canvas, height, 0.6)


# ---------------------------------------------------------------- grama e terra com pincelada 4 m
def grama():
    patch = posterize(fbm(3, 3, 91), 4, 0.3)
    v = 0.52 + (patch - 0.5) * 0.24
    canvas = warm(v, (patch - 0.5) * 3)              # manchas mais secas puxam pro amarelo
    rng_light = [-0.12, -0.07, 0.06, 0.11]
    def blade(cx, cy, r):
        t = v[cy, cx] + r.choice(rng_light)
        h = r.uniform(-0.5, 1.0)
        return (t + h * 0.04, t + 0.01, t - h * 0.05)
    # tufos grandes o bastante pra ler da camera alta (textura cobre 4 m): pincelada larga + fios por cima
    brush(canvas, 2200, 90, 22, np.pi / 2, 0.8, blade, 96, opacity=0.5)
    brush(canvas, 3000, 50, 9, np.pi / 2, 0.7, blade, 92, opacity=0.6)
    brush(canvas, 2000, 30, 5, np.pi / 2 + 0.3, 0.9, blade, 93, opacity=0.7)
    # terra aparecendo em poucas clareiras, com borda de grama por cima
    dirt_f = fbm(3, 3, 94)
    dirt = smooth(0.74, 0.77, dirt_f)
    canvas = canvas * (1 - dirt[..., None]) + np.array([0.60, 0.53, 0.44]) * dirt[..., None]
    brush(canvas, 900, 40, 7, np.pi / 2, 0.8, blade, 95, opacity=0.65)
    save("Grama", canvas, patch * 0.3 + (1 - dirt) * 0.2, 0.4)


# ---------------------------------------------------------------- cobre com patina (estatua) 1 m
def patina():
    # cobre escovado com manchas; verdete (patina verde) nos cantos e escorrendo pra baixo. Cor propria (keep_hue).
    big = fbm(3, 4, 401)
    copper = np.array([0.62, 0.40, 0.27])
    dark = np.array([0.36, 0.22, 0.15])
    verd = np.array([0.45, 0.62, 0.55])
    t = posterize(big, 4, 0.25)
    canvas = dark[None, None, :] * (1 - t[..., None]) + copper[None, None, :] * t[..., None]
    # verdete: manchas grandes + alguns escorridos curtos, irregular
    blot = smooth(0.58, 0.68, fbm(4, 4, 402))
    streak = smooth(0.8, 0.9, np.sin(X * 23 + fbm(2, 3, 403) * 9) * 0.5 + 0.5) * smooth(0.45, 0.6, fbm(3, 2, 405))
    v = np.clip(blot + streak * 0.7, 0, 1) * 0.85
    canvas = canvas * (1 - v[..., None]) + verd[None, None, :] * v[..., None]
    def tone(cx, cy, r):
        c = canvas[cy, cx] * r.uniform(0.9, 1.12)
        return tuple(c)
    brush(canvas, 1800, 40, 8, np.pi / 2, 0.4, tone, 404, opacity=0.4)
    save("Patina", canvas, big * 0.4 + v * 0.2, 0.5, keep_hue=True)


# ---------------------------------------------------------------- areia da praia e da trilha 2 m
def areia():
    # grao fino em dois tons, ondinhas do vento, manchas umidas/secas, conchinhas e pedrinhas
    big = fbm(3, 3, 501)
    v = 0.52 + (posterize(big, 4, 0.3) - 0.5) * 0.10
    canvas = warm(v, (big - 0.5) * 2.0)
    ripple = np.sin((Y * 1.0 + (fbm(2, 3, 502) - 0.5) * 0.25) * 2 * np.pi * 18)   # ondulacao do vento
    rip = smooth(0.55, 0.95, ripple) * 0.05 - smooth(0.55, 0.95, -ripple) * 0.03
    canvas = canvas + (rip * smooth(0.35, 0.6, fbm(3, 2, 503)))[..., None]
    f1, _, gid = worley(160, 504, 1.0)                                       # graos
    rng = np.random.default_rng(505)
    gt = rng.uniform(-1, 1, gid.max() + 1)[gid]
    canvas = canvas + ((f1 < 0.4) * gt * 0.05)[..., None]
    # conchinhas (claras, com sombrinha) e pedrinhas escuras, raras
    s1, _, sid = worley(22, 506, 1.0)
    pick = rng.random(sid.max() + 1)[sid]
    shell = (s1 < 0.17) * (pick < 0.15)
    pebble = (s1 < 0.13) * (pick > 0.92)
    canvas = canvas * (1 - shell[..., None]) + np.array([0.80, 0.74, 0.70]) * shell[..., None]
    canvas = canvas * (1 - pebble[..., None] * 0.45)
    def tone(cx, cy, r):
        t = v[cy, cx] + r.choice([-1, 1]) * r.uniform(0.02, 0.04)
        return (t + 0.02, t, t - 0.02)
    brush(canvas, 1500, 50, 10, 0.0, 3.1, tone, 507, opacity=0.35)
    save("Areia", canvas, 0.5 + rip * 2 + shell * 0.3 + pebble * 0.3, 0.6)


# ---------------------------------------------------------------- folhagem das copas e moitas 2 m
def folhagem():
    # centenas de folhas sobrepostas (as de cima por ultimo), cada uma com nervura, lado claro e escuro,
    # frestas escuras entre elas: a copa le como folhas de verdade, nao massa pintada
    rng = np.random.default_rng(601)
    V = np.full((N, N), 0.22)            # fundo = sombra dentro da copa
    H = np.zeros((N, N))
    hue = np.zeros((N, N))
    big = fbm(3, 3, 602)
    r = 40
    off = np.arange(-r, r + 1)
    dx, dy = np.meshgrid(off, off)
    for i in range(3600):
        cx, cy = rng.integers(0, N), rng.integers(0, N)
        a = rng.uniform(0, 2 * np.pi)
        L = rng.uniform(34, 56)
        W = L * rng.uniform(0.42, 0.55)
        u = dx * np.cos(a) + dy * np.sin(a)
        v = -dx * np.sin(a) + dy * np.cos(a)
        t = np.clip((u + L / 2) / L, 0, 1)                      # 0 no cabo, 1 na ponta
        prof = np.sin(np.pi * t) ** 0.8 * (np.abs(u) < L / 2)   # largura ao longo da folha
        half = W / 2 * prof
        inside = np.abs(v) < half
        if not inside.any():
            continue
        across = np.where(inside, np.abs(v) / np.maximum(half, 1e-3), 1)
        side = np.sign(v) * np.sign(np.sin(a) + 0.3)            # metade virada pra luz (cima/esquerda)
        layer = i / 3600                                        # as de cima ficam mais claras e mais altas
        tone = 0.44 + 0.2 * layer + rng.uniform(-0.06, 0.06)
        val = tone + 0.07 * side - 0.1 * across ** 2            # bordas e metade de costas mais escuras
        val = val - 0.08 * (np.abs(v) < 1.2) * (t > 0.08)       # nervura
        h = 0.35 + 0.65 * layer + 0.25 * (1 - across ** 2)
        ys, xs = (cy + off) % N, (cx + off) % N
        win = np.ix_(ys, xs)
        V[win] = np.where(inside, val, V[win])
        H[win] = np.where(inside, h, H[win])
        hue[win] = np.where(inside, rng.uniform(-1, 1), hue[win])
    V = V + (big - 0.5) * 0.08
    canvas = warm(V, hue * 0.6 + (big - 0.5) * 1.5)
    save("Folhagem", canvas, H, 1.0)


# ---------------------------------------------------------------- pano: fios trancados e lavagem irregular
def tecido():
    n = 48
    fx, fy = X * n, Y * n
    over = (np.floor(fx) + np.floor(fy)) % 2 == 0                      # quem passa por cima neste ponto
    warp = np.sqrt(np.clip(1 - ((fx % 1) * 2 - 1) ** 2, 0, 1))
    weft = np.sqrt(np.clip(1 - ((fy % 1) * 2 - 1) ** 2, 0, 1))
    height = np.where(over, warp, weft)
    rng = np.random.default_rng(141)
    fio = np.where(over, rng.uniform(-1, 1, n)[np.floor(fx).astype(int) % n], rng.uniform(-1, 1, n)[np.floor(fy).astype(int) % n])
    big = posterize(fbm(4, 3, 142), 5, 0.4)
    v = 0.44 + height * 0.12 + fio * 0.03 + (big - 0.5) * 0.12
    save("Tecido", warm(v, (big - 0.5) * 1.2), height, 0.35)


ALL = (tecido, paralelepipedo, calcada, caminho, tijolo, telha, madeira, reboco, grama, asfalto, deck, patina, areia, folhagem)
only = sys.argv[sys.argv.index("--") + 2:]   # opcional: so estas (ex.: caminho asfalto deck)
for fn in ALL:
    if not only or fn.__name__ in only:
        fn()
print("[pint] pronto")
