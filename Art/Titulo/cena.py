# Monta a Izzy e os quatro gatos na porta de casa e grava a coreografia. Usado por titulo_build.py.
import bpy, math, os
import numpy as np
from mathutils import Vector, Matrix
import vida, vivos
from elenco import load, place, material, izzy_sentada, ART, TEX, upd
from cenario import HOUSE, box, pm
V = Vector
def at(x, y, z=0): return HOUSE @ V((x, y, z))
YAW = -14.0; DEG = .31; SILL = 1.005
# posicao (fachada: x direita, y rua = negativo), altura, giro no proprio eixo, tamanho
LUGAR = {"Theo": ((.93, -1.30, .004), -56, 1.20), "Heitor": ((-.49, -.47, DEG), 8, 1.0), "Gael": ((.395, -.595, DEG), -62, 1.0), "Graveto": ((1.44, -.20, SILL), 0, (.95, .95, 1.10))}
# yaw do gato: 0 = de frente pra rua; negativo vira a cabeca pra esquerda da tela

def plano(n, c, r):
    o = bpy.data.objects.new(n, bpy.data.meshes.new(n)); o.data.from_pydata([(c[0] - r, c[1] - r, 0), (c[0] + r, c[1] - r, 0), (c[0] + r, c[1] + r, 0), (c[0] - r, c[1] + r, 0)], [], [(0, 1, 2, 3)]); o.location.z = c[2]; bpy.context.scene.collection.objects.link(o); o.hide_render = True; return o

def capsula(n, a, b, ra, rb):
    ax = (b - a); L = ax.length; q = ax.to_track_quat("Z", "Y").to_matrix(); S = 24; v, f = [a - ax.normalized() * ra], []
    rings = [(-math.cos(t) * ra, math.sin(t) * ra) for t in np.linspace(.3, math.pi / 2, 5)] + [(L + math.sin(t) * rb, math.cos(t) * rb) for t in np.linspace(0, math.pi / 2 - .3, 5)]
    for z, r in rings: v += [a + q @ V((math.cos(j / S * vida.TAU) * r, math.sin(j / S * vida.TAU) * r, z)) for j in range(S)]
    v.append(b + ax.normalized() * rb); f += [(0, 1 + (j + 1) % S, 1 + j) for j in range(S)]
    for i in range(len(rings) - 1): f += [(1 + i * S + j, 1 + i * S + (j + 1) % S, 1 + (i + 1) * S + (j + 1) % S, 1 + (i + 1) * S + j) for j in range(S)]
    e = 1 + (len(rings) - 1) * S; f += [(e + j, e + (j + 1) % S, len(v) - 1) for j in range(S)]
    o = bpy.data.objects.new(n, bpy.data.meshes.new(n)); o.data.from_pydata(v, [], f); bpy.context.scene.collection.objects.link(o); o.hide_render = True; return o

def gato(name, apoios):
    p, yaw, k = LUGAR[name]; rig, mesh, _ = load(os.path.join(ART, "PrototypeV6", f"Cat_V6_{name}.blend"), [f"{name}_Malha"]); rig.name = f"{name}_Esqueleto"; rig.animation_data_clear(); place(rig, at(*p), YAW + yaw, k)
    body = vivos.shapes(mesh, name)
    for alvo, modo in apoios: vivos.contact(mesh, alvo, modo)
    material(mesh, os.path.join(TEX, "Cats", "Textures"), name, "gato"); c = vida.Bicho(rig, mesh, name); c.pele = body; return c

def elenco():
    izzy = izzy_sentada(at(.02, -.52), YAW, DEG, look=(0, 0)); r = izzy[0]; w = lambda n, t=False: r.matrix_world @ (r.pose.bones[n].tail if t else r.pose.bones[n].head)
    chao, deg = plano("Apoio_chao", at(0, -1.2, .004), 3), plano("Apoio_degrau", at(0, -.35, DEG), .86)
    coxa = capsula("Apoio_coxa", w("DEF-thigh.L"), w("DEF-thigh.L", True), .082, .066)
    c = dict(Theo=gato("Theo", [(chao, "chao")]), Heitor=gato("Heitor", [(deg, "chao")]), Gael=gato("Gael", [(deg, "chao"), (coxa, "coxa")]), Graveto=gato("Graveto", [])); c["Izzy"] = vida.Moca(izzy, c["Gael"], c["Heitor"]); return c

ORDEM = ("Theo", "Heitor", "Gael", "Graveto", "Izzy")      # a Izzy por ultimo: as maos seguem os gatos do mesmo quadro
def atores(c): return [(c["Theo"], vida.theo), (c["Heitor"], vida.heitor), (c["Gael"], vida.gael), (c["Graveto"], vida.graveto), (c["Izzy"], None)]
def pose(c, t):
    for a, fn in atores(c):
        a.pose(t) if fn is None else fn(a, t)
        for k, v in a.keys.items(): a.mesh.data.shape_keys.key_blocks[k].value = v
    upd()

def pelagem(c, frac=1.0):
    for n in ("Theo", "Heitor", "Gael", "Graveto"): img = bpy.data.images.load(os.path.join(TEX, "Cats", "Textures", f"{n}_Albedo.png"), check_existing=True); vivos.fur(c[n].mesh, n, img, c[n].pele, int(vivos.FIOS[n] * frac))
    img = bpy.data.images.load(os.path.join(TEX, "V4", "Izzy", "Textures", "Izzy_Albedo.png"), check_existing=True); vivos.cabelo(c["Izzy"].mesh, img, int(80000 * frac)); vivos.pele(c["Izzy"].mesh, img)
