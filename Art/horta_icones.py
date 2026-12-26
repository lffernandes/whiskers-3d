# Icones do cultivo, brancos com transparencia (a cor vem do guia): pacotinho de semente, macinho colhido, broto. python Art/horta_icones.py <pasta>
import sys, math
from PIL import Image, ImageDraw
S = 1024; W = 255
def nova(): im = Image.new("L", (S, S), 0); return im, ImageDraw.Draw(im)
def folha(d, a, b, larg, cor, cai=0.0, ponta=1.0, n=28):
    """Folha de a ate b; cai curva pro lado; ponta < 1 arredonda."""
    ax, ay = a; bx, by = b; L = math.hypot(bx - ax, by - ay); ux, uy = (bx - ax) / L, (by - ay) / L; nx, ny = -uy, ux; e, r = [], []
    for i in range(n + 1):
        t = i / n; w = larg / 2 * math.sin(math.pi * (0.12 + 0.88 * t) ** (1 / ponta)) ** 0.75 if t < 1 else 0; c = cai * math.sin(t * math.pi / 2) ** 2
        x = ax + ux * L * t + nx * c; y = ay + uy * L * t + ny * c + abs(c) * t * 0.25; e.append((x + nx * w, y + ny * w)); r.append((x - nx * w, y - ny * w))
    d.polygon(e + r[::-1], fill=cor)
def planta(d, k, x, y, h, cor, corte=0):
    if k == "milho":
        for dx, cai, hh, w in ((-0.02, -0.34, .72, .2), (.02, .34, .78, .2), (0, 0.03, 1, .22)): folha(d, (x + dx * h, y), (x + dx * h, y - hh * h), w * h, cor, cai * h)
    elif k == "trigo":
        for dx, cai, hh in ((-.26, -.1, .74), (-.13, -.05, .9), (0, 0, 1), (.13, .05, .9), (.26, .1, .74)): folha(d, (x + dx * h * .6, y), (x + dx * h, y - hh * h), .1 * h, cor, cai * h)
    elif k == "aveia":
        for dx, cai, hh in ((-.1, -.5, .62), (-.06, -.28, .85), (0, .06, 1), (.06, .3, .85), (.1, .52, .62)): folha(d, (x + dx * h * .5, y), (x + dx * h, y - hh * h), .062 * h, cor, cai * h)
        for px, py in ((-.62, .47), (.64, .46), (.07, 1.0)): d.ellipse([x + px * h - .05 * h, y - py * h - .045 * h, x + px * h + .05 * h, y - py * h + .06 * h], fill=cor)
    else:
        d.line([(x, y), (x, y - .82 * h)], fill=cor, width=int(.05 * h))
        for s in (-1, 1):
            folha(d, (x, y - .1 * h), (x + s * .5 * h, y - .3 * h), .3 * h, cor, 0, .8); folha(d, (x, y - .42 * h), (x + s * .38 * h, y - .62 * h), .23 * h, cor, 0, .8)
        for i, r in enumerate((.105, .09, .07)): d.ellipse([x - r * h, y - (.78 + i * .1) * h - r * h, x + r * h, y - (.78 + i * .1) * h + r * h], fill=cor)
def grava(im, n): a = im.resize((128, 128), Image.LANCZOS); o = Image.new("RGBA", (128, 128), (255, 255, 255, 0)); o.putalpha(a); o.save(f"{sys.argv[1]}/{n}.png")
for k in ("milho", "trigo", "aveia", "catnip"):
    im, d = nova(); d.rounded_rectangle([200, 110, 824, 914], 70, fill=W); d.rectangle([200, 262, 824, 292], fill=0)          # envelope com dobra
    for x in range(250, 800, 88): d.ellipse([x - 13, 175, x + 13, 201], fill=0)
    planta(d, k, 512, 850, 370 if k == "aveia" else 480, 0); grava(im, f"semente_{k}")
    im, d = nova(); planta(d, k, 512, 800, 690, W); d.rectangle([0, 800, S, S], fill=0)                                     # maco amarrado
    d.rounded_rectangle([392, 700, 632, 770], 34, fill=0); d.rounded_rectangle([404, 712, 620, 760], 24, fill=W); d.polygon([(430, 780), (594, 780), (650, 930), (374, 930)], fill=W); [d.line([(512 + s * 20, 790), (512 + s * 46, 930)], fill=0, width=16) for s in (-1.6, 0, 1.6)]
    grava(im, "catnip" if k == "catnip" else f"graminha_{k}")
im, d = nova(); folha(d, (512, 560), (190, 300), 250, W, 0, .85); folha(d, (512, 500), (840, 190), 270, W, 0, .85); d.line([(512, 480), (512, 780)], fill=W, width=52); d.pieslice([220, 700, 804, 1100], 180, 360, fill=W); d.rectangle([0, 900, S, S], fill=0); grava(im, "broto")
