# Pincelada do gatinho do carregamento e veu atras do menu. A arte do titulo e montada por filme.py.
#   blender -b --factory-startup -P pintura.py -- <pasta dos renders do gatinho> <Assets/UI/Resources/Titulo>
import bpy, sys, os, numpy as np
K, OUT = sys.argv[sys.argv.index("--") + 1:][:2]; os.makedirs(OUT, exist_ok=True)
def load(p):       # valores do arquivo, sem conversao de cor; alfa ja multiplicado
    im = bpy.data.images.load(p); im.colorspace_settings.name = "Non-Color"; im.alpha_mode = "CHANNEL_PACKED"; w, h = im.size; a = np.empty(w * h * 4, np.float32); im.pixels.foreach_get(a); bpy.data.images.remove(im); a = a.reshape(h, w, 4)[::-1].copy(); a[..., :3] *= a[..., 3:]; return a
def save(a, n):
    k = np.maximum(a[..., 3:], 1e-4); o = np.concatenate([a[..., :3] / k, a[..., 3:]], 2).clip(0, 1).astype(np.float32); h, w = o.shape[:2]; im = bpy.data.images.new(n, w, h, alpha=True); im.colorspace_settings.name = "Non-Color"; im.alpha_mode = "CHANNEL_PACKED"
    im.pixels.foreach_set(np.ascontiguousarray(o[::-1]).ravel()); im.filepath_raw = os.path.join(OUT, n + ".png"); im.file_format = "PNG"; im.save(); bpy.data.images.remove(im)
def box(a, r):     # media em janela, por soma acumulada
    for ax in (0, 1):
        p = np.pad(a, [(r + 1, r) if i == ax else (0, 0) for i in range(a.ndim)], mode="edge").astype(np.float64); c = p.cumsum(ax); n = a.shape[ax]
        a = ((np.take(c, np.arange(2 * r + 1, n + 2 * r + 1), ax) - np.take(c, np.arange(0, n), ax)) / (2 * r + 1)).astype(np.float32)
    return a
def paint(a, r=4, mix=.7):
    """Kuwahara: cada ponto pega a media do quadrante mais uniforme. Vira pincelada chapada sem borrar contorno."""
    h = r // 2; m = box(a, h); lum = a[..., :3].sum(2, keepdims=True); ml = box(lum, h); v = box(lum * lum, h) - ml * ml; P = lambda x: np.pad(x, ((h, h), (h, h), (0, 0)), mode="edge"); M, S = P(m), P(v); best = None
    for y in (0, 2 * h):
        for x in (0, 2 * h):
            q = M[y:y + a.shape[0], x:x + a.shape[1]]; s = S[y:y + a.shape[0], x:x + a.shape[1]]
            if best is None: best, bv = q.copy(), s.copy()
            else: k = s < bv; best = np.where(k, q, best); bv = np.where(k, s, bv)
    return a * (1 - mix) + best * mix
# veu atras do titulo
v = np.zeros((4, 256, 4), np.float32); t = np.linspace(0, 1, 256); al = .74 * (1 - t ** 1.6) ** 1.3; v[..., 3] = al; v[..., :3] = np.array([.18, .10, .09])[None, None] * al[None, :, None]; save(v, "veu")
# gatinho
def sombra(a):     # sombra do chao em lilas quente, como na capa
    k = (a[..., 3] < .995) & (a[..., :3].max(2) < .10 * a[..., 3] + .004); al = a[..., 3] * .55 * np.clip((a.shape[1] - 1 - np.arange(a.shape[1])) / 70, 0, 1)[None] * np.clip(np.arange(a.shape[1]) / 30, 0, 1)[None]; o = a.copy(); o[k] = np.concatenate([np.array([.42, .24, .30]) * al[k][:, None], al[k][:, None]], 1)
    y = np.arange(a.shape[0])[:, None] > .62 * a.shape[0]; o[y & (a[..., 3] >= .995) & (a[..., :3].max(2) < .05)] = (.23, .13, .16, .55); return o
if os.path.exists(f"{K}/pata_31.png"):
    for nome, dst in (("gato", "gatinho"), ("pata", "gatinho_pata")):
        q = [paint(sombra(load(f"{K}/{nome}_{f:02d}.png")), 2, .6) for f in range(32)]; save(np.concatenate([np.concatenate(q[i:i + 8], 1) for i in range(0, 32, 8)]), dst)
    a = load(f"{K}/novelo.png"); ys, xs = np.where(a[..., 3] > .1); cx, cy = (xs.min() + xs.max()) / 2, (ys.min() + ys.max()) / 2; s = 100; print("novelo", cx / a.shape[1], cy / a.shape[0], (xs.max() - xs.min()) / a.shape[1]); save(a[int(cy) - s:int(cy) + s, int(cx) - s:int(cx) + s], "novelo")
