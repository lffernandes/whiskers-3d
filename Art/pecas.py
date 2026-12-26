# Mapa de pecas das texturas pintadas: a que telha, pedra ou tabua cada ponto pertence. Roda no Blender:
#   blender --background --factory-startup --python Art/pecas.py -- Assets/Art/Textures/Painted [previa.png]
# Saida <nome>_Pecas.png: dois vetores sorteados por peca (RG = claro/escuro, BA = quente/frio), 0,5 = neutro nas juntas.
# Vetor, e nao numero: de longe o mipmap faz a media de muitas pecas e a variacao some sozinha, sem piscar nem virar xadrez.
# O shader (Whiskers/Toon) gira os vetores a cada repeticao da textura, entao a mesma telha nunca tem o mesmo tom duas vezes seguidas.
import os
import sys

import bpy
import numpy as np

ARGS = sys.argv[sys.argv.index("--") + 1:]
DIR = ARGS[0]
M = 512
V, U = np.mgrid[0:M, 0:M] / M + 0.5 / M   # V cresce pra cima, como a UV


def lum(name):
    img = bpy.data.images.load(os.path.abspath(os.path.join(DIR, f"{name}_Detail.png")))
    img.colorspace_settings.name = "Non-Color"
    n = img.size[0]
    px = np.empty(n * n * 4, np.float32)
    img.pixels.foreach_get(px)
    a = px.reshape(n, n, 4)[..., :3].mean(axis=2)
    k = n // M
    return a.reshape(M, k, M, k).mean(axis=(1, 3))


def blur(a, r):
    for _ in range(3):
        a = sum(np.roll(a, s, 0) for s in range(-r, r + 1)) / (2 * r + 1)
        a = sum(np.roll(a, s, 1) for s in range(-r, r + 1)) / (2 * r + 1)
    return a


def grid(rows, cols, stagger):
    r = np.floor(V * rows).astype(int)
    c = np.floor(U * cols + (r % 2) * 0.5 * stagger).astype(int) % cols
    return r * cols + c + 1


def stones(name, r, cut, soft):
    """Pedras da foto: junta e o que esta mais escuro que a vizinhanca. Cada ponto sobe ate o miolo mais fundo
    por perto (longe das juntas): quem chega no mesmo miolo e a mesma pedra, mesmo com falha na junta."""
    a = lum(name)
    inner = blur(a, 1) - blur(a, r) > cut
    deep = np.zeros((M, M))
    while inner.any():
        deep += inner
        inner = inner & np.roll(inner, 1, 0) & np.roll(inner, -1, 0) & np.roll(inner, 1, 1) & np.roll(inner, -1, 1)
    deep = blur(deep, soft) + a * 1e-3
    idx = np.arange(M * M).reshape(M, M)
    best, to = deep, idx
    for dy in (-1, 0, 1):
        for dx in (-1, 0, 1):
            n = np.roll(deep, (dy, dx), (0, 1))
            to = np.where(n > best, np.roll(idx, (dy, dx), (0, 1)), to)
            best = np.maximum(best, n)
    to = to.ravel()
    for _ in range(12):   # segue a subida ate o topo, dobrando o passo
        to = to[to]
    return np.unique(to, return_inverse=True)[1].reshape(M, M) + 1


def boards(name, axis, count):
    """Tabuas da foto: as linhas mais escuras ao longo da textura sao as frestas; duas emendas por tabua."""
    a = lum(name).mean(axis=1 - axis)
    d = a - np.array([np.take(a, range(i - 12, i + 13), mode="wrap").mean() for i in range(M)])
    cuts = []
    for i in np.argsort(d):
        if all(min(abs(i - c), M - abs(i - c)) > M / count * 0.55 for c in cuts):
            cuts.append(int(i))
        if len(cuts) == count:
            break
    cuts.sort()
    print(f"[pecas] {name}: frestas {[round(c / M, 2) for c in cuts]}")
    along = (V if axis == 0 else U) * M
    return (np.searchsorted(cuts, along) % len(cuts)) + 1


def save(path, px):
    n = px.shape[0]
    img = bpy.data.images.new(os.path.basename(path), px.shape[1], n, alpha=True)
    img.alpha_mode = "CHANNEL_PACKED"
    img.colorspace_settings.name = "Non-Color"
    img.pixels.foreach_set(px.astype(np.float32).ravel())
    img.filepath_raw = os.path.abspath(path)
    img.file_format = "PNG"
    img.save()


PIECES = {
    "Telha": lambda: grid(8, 7, 1), "Tijolo": lambda: grid(18, 7, 1), "Calcada": lambda: grid(5, 5, 0),
    "Paralelepipedo": lambda: stones("Paralelepipedo", 14, -0.005, 8), "Caminho": lambda: stones("Caminho", 26, -0.03, 4),
    "Madeira": lambda: boards("Madeira", 0, 7), "Assoalho": lambda: boards("Assoalho", 0, 8), "Deck": lambda: boards("Deck", 1, 7),
}
strip = []
for seed, (name, make) in enumerate(PIECES.items()):
    cid = make()
    rng = np.random.default_rng(700 + seed)
    ang = rng.uniform(0, 2 * np.pi, (cid.max() + 1, 2))
    out = np.empty((M, M, 4))
    for k in range(2):
        out[..., 2 * k], out[..., 2 * k + 1] = np.cos(ang[cid, k]), np.sin(ang[cid, k])
    out = np.where((cid == 0)[..., None], 0.0, out) * 0.5 + 0.5
    save(os.path.join(DIR, f"{name}_Pecas.png"), out)
    print(f"[pecas] {name}: {len(np.unique(cid[cid > 0]))} pecas, junta {(cid == 0).mean():.0%}")
    strip.append(np.dstack([out[..., :3], np.ones((M, M))]))
if len(ARGS) > 1:
    save(ARGS[1], np.vstack([np.hstack(strip[:4]), np.hstack(strip[4:])]))
