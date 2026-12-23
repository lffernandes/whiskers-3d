# Coreografia da tela inicial: 30 s em ciclo fechado, um ritmo por personagem. Usado por titulo_build.py.
# Cada gato tem a propria lista de momentos (antecipacao, acao, pausa, acomodacao); nada e copiado de um pro outro.
import bpy, math
import numpy as np
from mathutils import Vector, Matrix, Quaternion
from elenco import Poser, curl, palm, upd
V = Vector; T = 30.0; FPS = 24; N = int(T * FPS); TAU = 2 * math.pi; BALL = .022

def ss(a, b, x): t = min(max((x - a) / (b - a), 0), 1); return t * t * (3 - 2 * t)
def mix(a, b, k): return a + (b - a) * k
def wave(t, n, ph=0): return math.sin(TAU * n * t / T + ph)      # n voltas inteiras no ciclo: sempre fecha
def bump(t, a, up, hold, down):                                  # sobe, segura, desce; atravessa a emenda do ciclo
    t = (t - a) % T; return ss(0, up, t) * (1 - ss(up + hold, up + hold + down, t))
def blink(t, *whens): return max(bump(t, a, .09, .05, .16) for a in whens)
def track(t, keys):
    """keys = (inicio, duracao, valores...): em cada inicio vai pros valores novos e fica ate o proximo."""
    t %= T; prev = keys[-1]; out = list(prev[2:])
    for k in keys:
        e = ss(k[0], k[0] + k[1], t); out = [mix(a, b, e) for a, b in zip(out, k[2:])]
    return out

class Bicho(Poser):
    """Gato no espaco da armadura (frente -Y). Todo quadro parte da pose de repouso."""
    def __init__(s, rig, mesh, name):
        super().__init__(rig); s.mesh, s.name = mesh, name; s.keys = {}; s.L = {b.name: b.bone.length for b in rig.pose.bones}
        s.rest = {b.name: (b.bone.tail_local - b.bone.head_local).normalized() for b in rig.pose.bones}; s.off = 0
    def reset(s):
        for b in s.rig.pose.bones: b.matrix_basis = Matrix()
        s.keys = {}; upd()
    def foot(s, kind, side, tip, pitch=0, R=None):
        U, Lw, P = (f"{kind}_{k}.{side}" for k in ("upper", "lower", "paw")); R = R or Matrix.Identity(3)
        q = R @ (Matrix.Rotation(math.radians(pitch), 3, "X") @ s.rest[P]); g = V(tip) - q * s.L[P]
        reach = (g - s.b(U).head).length - (s.L[U] + s.L[Lw]) * .999; s.off = max(s.off, reach)
        s.limb(U, Lw, g, R @ V((0, 1 if kind == "front" else -1, .15 if kind == "back" else 0))); s.aim(P, q)
    def eyes(s, k):
        for d in "LR": s.b(f"eye.{d}").scale = (1, max(.07, k), 1)
    def gaze(s, yaw, pitch):      # o olho chega antes da cabeca
        for d in "LR": s.b(f"eye.{d}").location = (max(-.006, min(.006, yaw * .0007)), max(-.004, min(.004, -pitch * .0006)), 0)
    def ears(s, l=(0, 0), r=(0, 0)):
        for d, (tilt, out), m in (("L", l, 1), ("R", r, -1)): s.rot(f"ear.{d}", (1, 0, 0), tilt); s.rot(f"ear.{d}", (0, 1, 0), out * m); 
    def head_to(s, yaw, pitch, roll=0, axis=None):      # pescoco leva 40%, cabeca o resto
        z = V(axis or (0, 0, 1))
        for n, k in (("neck", .4), ("head", .6)):
            s.rot(n, z, yaw * k); f = Quaternion(z, math.radians(yaw)) @ V((1, 0, 0)); s.rot(n, f, pitch * k)
        s.rot("head", Quaternion(z, math.radians(yaw)) @ V((0, 1, 0)), roll)
    def fur(s, yaw_rate, breath):      # tufos: raiz firme, ponta atrasada
        for n, k in (("Fur_cheek.L", 1), ("Fur_cheek.R", 1), ("Fur_flank.L", .5), ("Fur_flank.R", .5), ("Fur_chest", .7)):
            s.rot(n + "_1", (0, 0, 1), -yaw_rate * .10 * k); s.rot(n + "_2", (0, 0, 1), -yaw_rate * .22 * k); s.rot(n + "_2", (1, 0, 0), breath * 2.5 * k)
    def tail_floor(s, pts, r=.034, lift=0):
        for i, (x, y) in enumerate(pts):
            n = f"Tail_{i + 1}"; dz = max(-.9, min(.3, (r + (lift if i == 3 else 0) - s.b(n).head.z) / s.L[n])); h = math.sqrt(1 - dz * dz) / math.hypot(x, y); s.aim(n, (x * h, y * h, dz))

def head_rate(keys, t): return (track(t, keys)[0] - track(t - .16, keys)[0]) / .16 * .25

# ------------------------------------------------ THEO: velho, gordo, com sono. Respira devagar e quase nao sai do lugar.
TH = [(1, 2.2, 34, 4, 4), (11.6, 1.3, 27, -6, 0), (15.2, 2.6, 22, 5, -5), (24.0, 2.0, 29, 6, 0)]      # yaw, pitch, inclinacao
def theo(c, t):
    b = wave(t, 7); c.reset(); c.move("root", (0, 0, -.108 + .0012 * b))
    c.rot("hips", (1, 0, 0), -2); c.rot("chest", (1, 0, 0), 5 - .8 * b); c.rot("neck", (1, 0, 0), 19); c.rot("head", (1, 0, 0), -11)
    y, p, r = track(t, TH); c.head_to(y, p + .8 * wave(t - .5, 7), r)
    for s, m in (("L", 1), ("R", -1)):
        kn = bump(t, 16.4, .5, .5, .9) * .010 if s == "L" else 0      # amassa o chao uma vez ao se ajeitar
        c.foot("front", s, (.066 * m + (.02 if s == "R" else 0) * m, -.292 + (.045 if s == "R" else 0) - kn, BALL - .002), -34)
        c.aim(f"back_upper.{s}", (.62 * m, .55 if s == "L" else .75, -.30)); c.aim(f"back_lower.{s}", (.18 * m, 1, -.16)); c.aim(f"back_paw.{s}", (.30 * m, 1, -.10 if s == "L" else -.16))
    tip = bump(t, 7.8, .35, .1, .7) - .8 * bump(t, 8.7, .4, .1, .9) + bump(t, 20.6, .4, .15, 1.0)      # so a ponta do rabo
    c.tail_floor(((.10, 1), (.55, 1), (1, .55 + .12 * tip), (1, -.15 + .95 * tip)), .032, .035 * abs(tip))
    f = bump(t, 13.0, .1, .06, .22) + .6 * bump(t, 13.5, .1, .05, .25); c.ears((-6 * f, 10 * f), (0, 0))
    long = bump(t, 3.2, 1.1, 1.3, 1.5) + bump(t, 18.6, 1.4, 2.2, 1.6) + bump(t, 26.6, .7, .5, 1.0)
    c.eyes(.56 + .22 * bump(t, 11.4, .5, 2.2, 1.4) - .55 * min(1, long)); c.fur(head_rate(TH, t), b); c.keys["Respira"] = .5 + .5 * b

# ------------------------------------------------ HEITOR: paozinho, olha pra quem joga, desvia pra Izzy ou pro Gael, volta.
HE = [(.4, .9, 0, 0, 0), (7.4, .7, 30, 3, 3), (11.2, .9, 0, 1, 0), (17.6, .8, 17, -10, -3), (20.4, .7, 25, 4, 0), (23.8, 1.1, 0, 0, 0)]
def heitor(c, t):
    b = wave(t, 9, 1.3); c.reset(); c.move("root", (0, 0, -.128 + .001 * b)); c.rot("hips", (1, 0, 0), 2); c.rot("chest", (1, 0, 0), 1.5 + 1.0 * b); c.rot("neck", (1, 0, 0), 6)
    y, p, r = track(t, HE); c.head_to(y, p - .8 * wave(t - .4, 9, 1.3), r); y2, p2, _ = track(t + .14, HE); c.gaze(y2 - y, p2 - p)
    for s, m in (("L", 1), ("R", -1)):
        h = c.b(f"back_upper.{s}").head; c.foot("back", s, (.094 * m, h.y - .045, .021), -36)
        h = c.b(f"front_upper.{s}").head; c.foot("front", s, (.050 * m, h.y - (.098 if s == "L" else .084), .021), -30)
    k = bump(t, 14.2, .7, .15, 1.2); c.tail_floor(((-.35, .95), (-.95, .45), (-1, -.45 - .10 * k), (-.45, -1 + .55 * k)), .036, .012 * k)
    e, q = bump(t, 5.0, .18, .7, .4), bump(t, 16.9, .16, 1.0, .5); c.ears((-20 + 4 * q, 16 - 12 * q), (-20 - 3 * e, 16 + 15 * e))      # orelha recolhida: desconfiado, nao bravo
    c.eyes(.86 - .82 * max(blink(t, 2.6, 7.45, 17.65, 27.4), bump(t, 12.6, .35, .25, .5))); c.fur(head_rate(HE, t), b); c.keys["Respira"] = .5 + .5 * b

# ------------------------------------------------ GAEL: esparramado no colo, derrete com o carinho.
GA = [(1.2, .9, 46, 2, 4), (6.0, 1.0, 36, 8, 12), (10.4, .9, 50, -4, 0), (14.6, 1.1, 42, 7, 9), (20.2, .8, 54, 0, -4), (25.8, 1.2, 42, 5, 7)]
STROKES = [(3.6, 2.2), (6.4, 2.4), (9.4, 2.2), (15.2, 2.5), (18.3, 2.3), (25.2, 2.6)]      # inicio e duracao de cada carinho
LAP = dict(pitch=-44, giro=0, braco=-.38, pata=-.40)
def gael(c, t):
    b = wave(t, 10, 2.1); c.reset(); nest = bump(t, 12.4, .7, .4, 1.1)      # se ajeita uma vez
    c.move("root", (0, 0, -.118 + .001 * b)); c.rot("hips", (1, 0, 0), LAP["pitch"] * .75 + 1.5 * nest); c.rot("hips", (0, 1, 0), 3 * nest); c.rot("spine", (1, 0, 0), LAP["pitch"] * .25); c.rot("spine", (0, 0, 1), 9); c.rot("chest", (1, 0, 0), 36 - 1.0 * b); c.rot("chest", (0, 0, 1), 12)
    push = max(bump(t, a + .1, d * .4, 0, d * .6) for a, d in STROKES)
    y, p, r = track(t, GA); c.rot("neck", (1, 0, 0), 4); c.head_to(y + LAP["giro"], p - 5 * push, r + 3 * push)
    for s, m in (("L", 1), ("R", -1)):
        h = c.b(f"back_upper.{s}").head; c.foot("back", s, (.100 * m, h.y - .050, .021), -36)
        kn = bump(t, 6.8, .5, .4, .8) + bump(t, 16.4, .5, .3, .7) if s == "R" else bump(t, 21.6, .5, .4, .9)      # aperta e solta a patinha na perna
        h = c.b(f"front_upper.{s}").head; c.aim(f"front_upper.{s}", (.12 * m, -.86, LAP["braco"])); c.aim(f"front_lower.{s}", (-.10 * m, -.95, -.34)); c.aim(f"front_paw.{s}", (-.05 * m, -.86, LAP["pata"] - .28 * kn))
    c.tail_floor(((.30, 1), (.85, .75), (1, .10 + .22 * wave(t - .5, 4)), (.75, -.75 + .45 * wave(t - 1.0, 4))), .030)
    f = bump(t, 11.6, .1, .06, .2); c.ears((-5 * push - 6 * f, 9 * push), (-5 * push, 9 * push + 14 * f))
    c.eyes(.92 - .86 * max(blink(t, 1.3, 10.5, 13.6, 22.9), bump(t, 6.8, .5, 1.4, .6), bump(t, 15.9, .5, 1.2, .5), bump(t, 25.9, .5, 1.3, .6))); c.fur(head_rate(GA, t), b); c.keys["Respira"] = .5 + .5 * b

# ------------------------------------------------ GRAVETO: anda no peitoril, para, investiga, vira e volta. Pata no chao nao se mexe.
# espaco da armadura = peitoril (x pra direita da fachada, frente da rua = -y); yaw 0 = de frente pra rua, 90 = andando pra direita
XA, XB, YS = .13, -.24, 0.0
#   inicio, fim, x0, x1, yaw0, yaw1
MOVES = [(0.6, 4.6, XA, XB, -90, -90), (12.4, 15.0, XB, XB + .05, -90, 10), (16.6, 18.6, XB + .05, XB, 10, 90), (19.2, 23.2, XB, XA, 90, 90), (27.0, 29.8, XA, XA, 90, 270)]
STRIDE, TURN = .150, 62.0      # metros e graus por ciclo de passos
def ease(u): return ss(0, 1, u) * .6 + u * .4 if 0 < u < 1 else min(max(u, 0), 1)
def body(t):
    t %= T; x, yw = XA, -90
    for a, b, x0, x1, y0, y1 in MOVES:
        if t >= a: u = ease((t - a) / (b - a)); x, yw = mix(x0, x1, u), mix(y0, y1, u)
    return x, yw
def _phases():
    ts = np.linspace(0, T, 6001); ph = [0.0]; p = body(0)
    for t in ts[1:]:
        q = body(min(t, T - 1e-6)); d = abs(((q[1] - p[1]) + 180) % 360 - 180); ph.append(ph[-1] + math.hypot((q[0] - p[0]) / STRIDE, d / TURN)); p = q
    ph = np.array(ph); n = round(ph[-1]); return ts, ph * n / ph[-1], n      # ciclo fecha com as patas no lugar de onde sairam
PT, PH, PN = _phases(); FEET = {("back", "L"): 0, ("front", "L"): .22, ("back", "R"): .5, ("front", "R"): .72}; DUTY = .68
def when(ph): k = math.floor(ph / PN); f = ph - k * PN; i = min(int(np.searchsorted(PH, f, "left")), len(PT) - 1); return float(PT[i])
def plant(kind, s, k, off):      # onde essa pata pisa no passo k: embaixo do corpo no meio do apoio
    x, yw = body(when(k + off + DUTY / 2)); R = Matrix.Rotation(math.radians(yw), 3, "Z"); m = 1 if s == "L" else -1
    p = R @ V((.050 * m, -.140 if kind == "front" else .085, 0)); return V((x + p.x, YS + max(-.175, min(.20, p.y)), BALL)), yw
def lerpang(a, b, u): return a + (((b - a) + 180) % 360 - 180) * u
GR = [(.2, .7, 0, 2, 0), (4.9, .5, -38, -4, -6), (7.6, .45, -52, 4, 8), (9.2, .9, 34, 20, 4), (12.2, .5, 12, 6, 0), (14.6, .8, -34, 14, -8), (16.4, .5, 10, 2, 0), (19.0, .6, 0, 2, 0), (23.5, .5, 46, -3, 6), (25.3, .4, 30, -9, -8), (26.7, .4, 14, 2, 0), (28.6, .8, 0, 2, 0)]
def graveto(c, t):
    ph = float(np.interp(t % T, PT, PH)); x, yw = body(t); x2, yw2 = body((t + .12) % T); x1, yw1 = body((t - .30) % T); R = Matrix.Rotation(math.radians(yw), 3, "Z"); R4 = R.to_4x4()
    d_ = float(np.interp((t + .15) % T, PT, PH)) - float(np.interp((t - .15) % T, PT, PH)); go = min(1, abs(d_ - PN * round(d_ / PN)) * 4); b = wave(t, 13, .6); c.reset()
    dyaw = ((yw - yw1) + 180) % 360 - 180; crouch = .004 + .007 * go + .010 * bump(t, 4.7, .4, 2.0, .6)
    c.b("root").matrix = Matrix.Translation((x, YS, -crouch + .0025 * go * math.sin(2 * TAU * ph + .6) + .0008 * b)) @ R4 @ c.b("root").bone.matrix_local; upd()
    fx, fy = R @ V((1, 0, 0)), R @ V((0, 1, 0)); z = V((0, 0, 1))
    c.rot("hips", fy, 2.2 * go * math.sin(TAU * ph)); c.rot("spine", z, -.10 * dyaw); c.rot("chest", z, .22 * dyaw * .5); c.rot("chest", fy, -2.4 * go * math.sin(TAU * ph)); c.rot("chest", fx, .7 * b)
    look = track(t, GR); y, p, r = look; e = track(t + .12, GR)
    for n, k in (("neck", .4), ("head", .6)): c.rot(n, z, (y + .25 * dyaw) * k); c.rot(n, Quaternion(z, math.radians(y)) @ fx, (p + 1.2 * go * math.sin(2 * TAU * ph + 2)) * k)
    c.rot("head", Quaternion(z, math.radians(y)) @ fy, r); c.gaze(e[0] - y, e[1] - p)
    for (kind, s), off in FEET.items():
        q = ph - off; k = math.floor(q); u = q - k; a, ya = plant(kind, s, k, off)
        if u < DUTY: tip, yy, pit = a, ya, 20 * ss(.6, 1, u / DUTY) * go
        else:
            d, yb = plant(kind, s, k + 1, off); w = (u - DUTY) / (1 - DUTY); e_ = ss(0, 1, w); tip = a.lerp(d, e_); tip.z += .030 * math.sin(math.pi * w ** .85); yy = lerpang(ya, yb, e_); pit = mix(20, -4, ss(.3, 1, w)) + 34 * math.sin(math.pi * w)
        c.foot(kind, s, tip, pit, Matrix.Rotation(math.radians(yy), 3, "Z"))
    # rabo: contrapeso. Vai pro lado contrario do corpo, com atraso da raiz pra ponta
    for i in range(4):
        d = .10 * i; ph_ = float(np.interp((t - d) % T, PT, PH)); _, ya = body((t - d) % T); _, yb = body((t - d - .25) % T); turn = ((ya - yb) + 180) % 360 - 180
        c.rot(f"Tail_{i + 1}", fy, (4 + 3.5 * i) * (go * math.sin(TAU * ph_ + .8) + .5 * wave(t - d, 5)) - (.35 + .12 * i) * turn); c.rot(f"Tail_{i + 1}", fx, (-16, -5, 5, 10)[i] + 3 * wave(t - d, 7, 1) + (0, 2, 6, 14)[i] * bump(t - d, 5.4, .4, 1.6, .6))
    f, g = bump(t, 5.6, .1, .12, .2) + bump(t, 8.2, .1, .1, .2), bump(t, 6.5, .1, .1, .2) + bump(t, 24.4, .12, .4, .2); al = bump(t, 4.8, .3, 3.4, .5) + bump(t, 23.4, .3, 2.8, .5)
    for d, m, q in (("L", 1, f), ("R", -1, g)): c.rot(f"ear.{d}", fx, 6 * al - 8 * q); c.rot(f"ear.{d}", z, 20 * q * m)
    c.eyes(1.04 - .97 * blink(t, 3.0, 7.55, 10.6, 10.95, 16.0, 21.4, 25.25, 28.8)); c.fur(head_rate(GR, t), b); c.keys["Respira"] = .5 + .5 * b

# ------------------------------------------------ IZZY: carinho no Gael, mao no Heitor, olhar que passeia entre eles.
IZ = [(.8, 1.4, 27, 13, 7), (11.4, 1.5, -24, 10, -2), (15.0, 1.4, 25, 15, 8), (20.8, 1.3, 36, 18, 3), (24.6, 1.5, 27, 13, 8)]
class Moca:
    """base = pose sentada pronta (elenco.izzy_sentada); por cima dela entram respiracao, olhar e maos."""
    def __init__(s, trio, gael, heitor):
        s.rig, s.mesh, s.p = trio; s.base = [(b, b.matrix_basis.copy()) for b in s.rig.pose.bones]; s.gael, s.heitor = gael, heitor; s.keys = {}; s.off = 0; s.falta = {}
    def hand(s, side, world, along, normal, pole):
        """Pulso posto pra palma encostar em world: dedos no sentido along, palma contra normal."""
        inv = s.rig.matrix_world.inverted(); g = inv @ V(world); a = (inv.to_3x3() @ V(along)).normalized(); n = (inv.to_3x3() @ V(normal)).normalized(); a = (a - n * a.dot(n)).normalized(); p = s.p
        w = g - a * .055 + n * .020; h = p.b(f"DEF-upper_arm.{side}").head; s.falta[side] = max(0, (w - h).length - (p.b(f"DEF-upper_arm.{side}").length + p.b(f"DEF-forearm.{side}").length) * .999)
        s.off = max(s.off, s.falta[side]); p.limb(f"DEF-upper_arm.{side}", f"DEF-forearm.{side}", w, pole); p.aim(f"DEF-hand.{side}", a - n * .10); palm(p, side, -n)
        lat = n.cross(a) * -1
        for j, (e, h_) in enumerate(((.75, .25), (.45, .10), (.30, -.10))): p.aim(f"DEF-thumb.0{j + 1}.{side}", a + lat * e + n * h_)      # polegar deitado no pelo
    def pose(s, t):
        for b, m in s.base: b.matrix_basis = m
        upd(); p = s.p; b = wave(t, 8, .4); y, pi, r = track(t, IZ); yl, pl, _ = track(t - .22, IZ)
        p.rot("DEF-spine.001", (0, 1, 0), HAND["inclina"]); p.rot("DEF-spine.002", (1, 0, 0), .9 * b); p.rot("DEF-shoulder.L", (0, 1, 0), HAND["ombro"]); p.rot("DEF-spine.003", (0, 0, 1), y * .12); p.rot("DEF-spine.003", (1, 0, 0), -.5 * b)
        p.rot("DEF-neck", (0, 0, 1), y * .35); p.rot("DEF-neck", (1, 0, 0), pi * .4); p.rot("DEF-head", (0, 0, 1), y * .53); p.rot("DEF-head", (1, 0, 0), pi * .6 + .5 * wave(t - .3, 8, .4)); p.rot("DEF-head", (0, 1, 0), r)
        for h in p.rig.pose.bones:      # cabelo e cachecol chegam depois da cabeca; ponta mais que raiz
            if h.name.startswith("Hair_"): tipk = 1.0 if h.name.endswith("_2") else .4; p_ = hash_(h.name); p.rot(h.name, (0, 0, 1), (yl - y) * .22 * tipk); p.rot(h.name, (0, 1, 0), tipk * 1.1 * wave(t, 6, p_)); 
        G = s.gael; M = G.rig.matrix_world; back = lambda u: M @ (G.b("chest").tail.lerp(G.b("hips").head, u))      # linha da coluna do Gael
        up = V((0, 0, 1)); side = ((M @ G.b("hips").head) - (M @ G.b("chest").tail)).normalized(); nrm = (up - side * up.dot(side)).normalized(); out = side.cross(nrm)
        u, lift = .62, 0.0
        for a, d in STROKES:
            q = ((t - a) % T) / d
            if q < 1: u = mix(.62, .40, ss(0, .22, q)); u = mix(u, .84, ss(.24, .74, q)); u = mix(u, .62, ss(.80, 1, q)); lift = .016 * math.sin(math.pi * ss(0, .24, q)) + .014 * math.sin(math.pi * ss(.76, 1, q))
        s.hand("L", back(u) + nrm * (HAND["gael"] + lift + .0015 * wave(t, 10, 2.1)), side * .75 - out * .66, nrm, HAND["cotovelo"])
        Hh = s.heitor; M = Hh.rig.matrix_world; c0 = M @ Hh.b("chest").head; c1 = M @ Hh.b("spine").head; k = .5 + .5 * wave(t, 3, 1.0) * (1 - bump(t, 11, 1, 3.5, 1)) 
        s.hand("R", c0.lerp(c1, HAND["nuca"] + .45 * k) + V((.022, -.006, HAND["heitor"] + .001 * wave(t, 9, 1.3))), HAND["dir"], V((.18, -.06, 1)), (-.8, .5, -.5))
        for d in "LR":
            for f_, (f, k_) in enumerate((("index", 9), ("middle", 11), ("ring", 14), ("pinky", 17))):
                for j in (1, 2, 3): curl(p, f"DEF-f_{f}.0{j}.{d}", d, k_ - HAND["dedo"] + 3 * wave(t - .12 * f_, 12 if d == "L" else 7, f_))
        bl = blink(t, 2.2, 5.9, 11.5, 14.9, 19.7, 20.9, 27.9); joy = bump(t, 7.0, .5, 1.6, .7) + bump(t, 16.6, .5, 1.5, .7)
        s.keys = dict(Piscar_L=bl, Piscar_R=bl, OlhosFelizes=min(1, joy) * (1 - bl), Semicerrar=.18 * (1 - joy) * (1 - bl), BocaSorriso=min(1, .8 + .2 * joy), BocaRiso=.0, BochechaCima=0, SobrCima=.30 + .25 * joy)
HAND = dict(gael=.133, heitor=.138, dir=(-.62, -.05, 0), dedo=10, nuca=.30, inclina=6, ombro=8, cotovelo=(1, .45, -.35))
def hash_(n): return (sum(ord(c) * (i + 3) for i, c in enumerate(n)) % 628) / 100

# ------------------------------------------------ gravacao
def record(actors, frames=range(N)):
    """actors: (objeto com .rig .mesh .keys, funcao de pose). Devolve as tabelas por quadro."""
    out = [dict(rig=a.rig, mesh=a.mesh, n=[b.name for b in a.rig.pose.bones], M=[], K=[]) for a, _ in actors]
    for f in frames:
        for (a, fn), o in zip(actors, out):
            fn(a, f / FPS) if not isinstance(a, Moca) else a.pose(f / FPS); o["M"].append([list(b.location) + list(b.rotation_quaternion) + list(b.scale) for b in a.rig.pose.bones]); o["K"].append(dict(a.keys))
    return out

def curves(idb, name, chans, n):
    """Grava curvas prontas numa acao nova (chans: caminho, indice, valores)."""
    act = bpy.data.actions.new(name); slot = act.slots.new(idb.id_type, idb.name); bag = act.layers.new("Base").strips.new(type="KEYFRAME").channelbag(slot, ensure=True)
    x = np.arange(1, n + 1, dtype=np.float32)
    for path, i, v in chans:
        fc = bag.fcurves.new(path, index=i); fc.keyframe_points.add(n); fc.keyframe_points.foreach_set("co", np.c_[x, v].astype(np.float32).ravel()); fc.keyframe_points.foreach_set("interpolation", [1] * n); fc.update()
    idb.animation_data_create(); idb.animation_data.action = act; idb.animation_data.action_slot = slot

def write(out):
    for o in out:
        M = np.array(o["M"]); n = len(M); q = M[:, :, 3:7]
        for f in range(1, n): s = np.sign((q[f] * q[f - 1]).sum(1)); s[s == 0] = 1; q[f] *= s[:, None]
        ch = []
        for i, b in enumerate(o["n"]):
            for path, k, w, z in (("location", 0, 3, 0), ("rotation_quaternion", 3, 4, None), ("scale", 7, 3, 1)):
                if z is not None and np.abs(M[:, i, k:k + w] - z).max() < 1e-6: continue
                ch += [(f'pose.bones["{b}"].{path}', j, M[:, i, k + j]) for j in range(w)]
        curves(o["rig"], o["rig"].name + "_vida", ch, n)
        sk = o["mesh"].data.shape_keys; names = o["K"][0].keys(); curves(sk, o["mesh"].name + "_forma", [(f'key_blocks["{k}"].value', 0, np.array([d[k] for d in o["K"]])) for k in names], n)
