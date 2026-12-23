# Mede os contatos no ciclo inteiro: blender -b Titulo.blend -P contatos.py   (alturas e penetracao em mm; falha com codigo 1 se passar do limite)
import bpy, sys, os, math; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import numpy as np, vida, cena, vivos; from mathutils import Vector as V; from mathutils.bvhtree import BVHTree
sc = bpy.context.scene; O = bpy.data.objects; [setattr(o, "hide_viewport", True) for o in O if o.type == "CURVES"]; inv = np.array(cena.HOUSE.inverted())
def mesh(n):
    o = O[n]; e = o.evaluated_get(dg); m = e.to_mesh(); c = np.empty(len(m.vertices) * 3, np.float32); m.vertices.foreach_get("co", c); w = np.array(o.matrix_world); c = c.reshape(-1, 3) @ w[:3, :3].T + w[:3, 3]; f = [tuple(p.vertices) for p in m.polygons]; e.to_mesh_clear(); return c, f
def casa(c): return c @ inv[:3, :3].T + inv[:3, 3]
def grupo(n, pre):
    o = O[n]; g = {x.index for x in o.vertex_groups if x.name.startswith(pre)}; return np.array([sum(q.weight for q in v.groups if q.group in g) > .6 for v in o.data.vertices])
RAIOS = [V(d).normalized() for d in ((1, .13, .21), (-1, .17, -.11), (.12, 1, .19), (.09, -1, .23), (.15, .11, 1), (-.2, .1, -1), (.7, .6, .4))]
def corpo(n):      # so o corpo fechado do gato: bigode e coleira enganam a conta
    me = O[n].data; isl = vivos.islands(me); k = np.bincount(isl).argmax(); return [tuple(p.vertices) for p in me.polygons if isl[p.vertices[0]] == k]
def dentro(c, bvh, r=.08):
    """profundidade (mm) do ponto que mais entra na malha fechada; dentro = numero impar de paredes em quase toda direcao"""
    pior = 0.0
    for p in map(V, c.tolist()):
        h = bvh.find_nearest(p, r)
        if not h[0] or h[3] * 1000 <= max(pior, 1): continue
        votos = 0
        for d in RAIOS:
            q, k = p, 0
            while k < 12 and (x := bvh.ray_cast(q, d))[0] is not None: k += 1; q = x[0] + d * 1e-5
            votos += k % 2
        if votos >= 6: pior = h[3] * 1000
    return pior
nomes = [x for x in ("Theo", "Heitor", "Gael", "Graveto")]; M = {n: f"{n}_Malha" for n in nomes}; apoio = dict(Theo=.004, Heitor=cena.DEG, Gael=cena.DEG, Graveto=cena.SILL); CORPO = {n: corpo(M[n]) for n in nomes}; botas = grupo("Izzy_LOD0", ("DEF-shin", "DEF-foot", "DEF-toe")); res = {}; add = lambda k, v: res.setdefault(k, []).append(v)
mao = {s: grupo("Izzy_LOD0", (f"DEF-hand.{s}", *[f"DEF-f_{d}.0{j}.{s}" for d in ("index", "middle", "ring", "pinky") for j in (1, 2, 3)])) for s in "LR"}; rig = O["Graveto_Esqueleto"]; ant = {}
for f in range(1, vida.N + 1):      # patas do Graveto: todo quadro
    if f % 2: continue
    sc.frame_set(f); ph = float(np.interp((f - 1) / vida.FPS, vida.PT, vida.PH))
    for (k, s), off in vida.FEET.items():
        q = ph - off; u = q - math.floor(q); p = rig.matrix_world @ rig.pose.bones[f"{k}_paw.{s}"].tail; key = (k, s); step = math.floor(q)
        if u < vida.DUTY * .6 and key in ant and ant[key][0] == step: add("pata escorrega", (p - ant[key][1]).length * 1000)
        ant[key] = (step, p.copy()) if u < vida.DUTY * .6 else (None, p.copy())
for f in range(1, vida.N + 1, 24):
    sc.frame_set(f); dg = bpy.context.evaluated_depsgraph_get(); I, _ = mesh("Izzy_LOD0"); C = {}
    for n in nomes: c, fa = mesh(M[n]); C[n] = (c, BVHTree.FromPolygons(c.tolist(), CORPO[n])); add(f"{n} mais baixo que o apoio", float((casa(c)[:, 2].min() - apoio[n]) * 1000))
    for n, s in (("Gael", "L"), ("Heitor", "R")): c = I[:len(mao[s])][mao[s]]; b = C[n][1]; add(f"mao no {n}: distancia", min(b.find_nearest(V(p), 1)[3] for p in c.tolist()) * 1000); add(f"mao no {n}: entra", dentro(c, b))
    add("bota da Izzy no Theo", dentro(I[:len(botas)][botas][::2], C["Theo"][1])); add("Heitor no Gael", dentro(C["Heitor"][0][:4438:2], C["Gael"][1])); add("Theo no Gael", dentro(C["Theo"][0][:4438:2], C["Gael"][1]))
    h = casa(C["Theo"][0]); add("Theo ate o degrau (y)", float((-.70 - h[:, 1].max()) * 1000)); g = casa(C["Graveto"][0]); add("Graveto: pata na borda da rua", float((g[g[:, 2] < cena.SILL + .03][:, 1].min() + .41) * 1000))
    add("Graveto ate a vidraca", float(-g[:, 1].max() * 1000))
for k, v in res.items(): print(f"MED {k:34s} min {min(v):7.1f}  media {np.mean(v):7.1f}  max {max(v):7.1f}")
lim = {"pata escorrega": 1, "mao no Gael: distancia": 14, "mao no Heitor: distancia": 14, "mao no Gael: entra": 22, "mao no Heitor: entra": 22, "bota da Izzy no Theo": 1, "Heitor no Gael": 1, "Theo no Gael": 1}
ruim = [k for k, v in lim.items() if max(res[k]) > v] + [k for k, v in res.items() if "mais baixo" in k and (min(v) < -6 or max(v) > 6)]; print("MED", "RUIM: " + ", ".join(ruim) if ruim else "tudo no limite"); sys.exit(bool(ruim))
