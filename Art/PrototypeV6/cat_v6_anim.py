# Animacoes dos gatos V6. A pata apoiada fica presa no chao (cinematica inversa) e a perna DOBRA como a de gato:
# cotovelo pra tras, joelho pra frente, calcanhar e punho rolando antes de sair do chao.
# Sozinho, refaz so os clipes dos .blend prontos: blender --background --factory-startup --python cat_v6_anim.py -- <saida_unity> <gatos...>
import bpy, math, os, sys
import numpy as np
from mathutils import Matrix, Vector, Euler, Quaternion

FPS = 30
FUR = ["Fur_cheek.L", "Fur_cheek.R", "Fur_chest", "Fur_flank.L", "Fur_flank.R"]
BALL = 0.022                                 # altura da ponta do osso da pata com a sola no chao
FOOT = {"front": -0.140, "back": 0.085}      # y da ponta da pata em pe (frente do gato = -y)
FLAT = {"front": -30.0, "back": -36.0}       # giro que deita a pata inteira no chao (antebraco/calcanhar apoiado)
LR = ("L", "R")

def ss(a, b, x):
    t = min(max((x - a) / (b - a), 0.0), 1.0)
    return t * t * (3 - 2 * t)
def mix(a, b, t): return a + (b - a) * t
def pulse(t, a, b, c, d): return ss(a, b, t) * (1 - ss(c, d, t))      # sobe, segura, desce

def body_shape(rig, cat):
    names = {g.index: g.name for g in cat.vertex_groups}
    belly, tail, paws, body = {}, 0.0, {}, {}
    inv = {b.name: b.matrix_local.inverted() for b in rig.data.bones}
    for v in cat.data.vertices:
        if not v.groups: continue
        n = names[max(v.groups, key=lambda g: g.weight).group]
        if not n.startswith("Tail"):                                  # corpo todo com os pesos de verdade, pra quando ele vira de costas
            total = sum(g.weight for g in v.groups if names[g.group] in inv)
            for g in v.groups:
                b = names[g.group]
                if b in inv: body.setdefault(b, []).append((v.index, g.weight / total, *(inv[b] @ v.co), 1.0))
        if n in ("hips", "spine", "chest", "front_lower.L", "front_lower.R"): belly.setdefault(n, []).append(inv[n] @ v.co)
        elif n == "Tail_3":
            q = inv[n] @ v.co; tail = max(tail, math.hypot(q.x, q.z))
        if any("_paw." in names[g.group] and g.weight > 0.3 for g in v.groups):
            k = next(names[g.group] for g in v.groups if "_paw." in names[g.group]); paws.setdefault(k, []).append(v.co - rig.data.bones[k].tail_local)
    return belly, tail, paws, {b: np.array(q) for b, q in body.items()}

def make_actions(rig, cat):
    belly, tail_r, paws, skin = body_shape(rig, cat)
    soles = {}
    def sole(paw, pitch):      # altura da ponta do osso com a sola de verdade encostada no chao, nesse giro
        k = (paw, round(pitch))
        if k not in soles:
            m = Matrix.Rotation(math.radians(pitch), 3, "X"); soles[k] = 0.001 - min((m @ q).z for q in paws[paw])
        return soles[k]
    lift = 0.0
    rig.animation_data_create()
    pb = rig.pose.bones
    for b in pb: b.rotation_mode = "XYZ"
    rest = {b.name: b.bone.matrix_local.copy() for b in pb}
    rel = {b.name: (rest[b.parent.name].inverted() @ rest[b.name]) if b.parent else rest[b.name] for b in pb}
    length = {b.name: b.bone.length for b in pb}
    last = {}

    def base(name):
        p = pb[name].parent
        return (world(p.name) if p else Matrix()) @ rel[name]
    def world(name):
        b = pb[name]
        return base(name) @ Matrix.LocRotScale(b.location, b.rotation_euler, None)
    def R(bone, x=0.0, y=0.0, z=0.0): pb[bone].rotation_euler = tuple(math.radians(a) for a in (x, y, z))
    def aim(bone, d):
        inv = base(bone).to_3x3().inverted(); near = last.get(bone, Euler((0, 0, 0)))
        if "_" in bone and bone.split("_")[0] in ("front", "back"):      # perna: gira pra frente e pra tras e so depois abre; o caminho mais curto torcia a pata ao passar de meia volta
            r3 = rest[bone].to_3x3(); q = r3 @ Vector((0, 1, 0)); d = Vector(d).normalized()
            swing = Matrix.Rotation(math.atan2(d.z, d.y) - math.atan2(q.z, q.y), 3, "X"); v = swing @ q
            pb[bone].rotation_euler = (inv @ v.rotation_difference(d).to_matrix() @ swing @ r3).to_euler("XYZ", near); return
        pb[bone].rotation_euler = Vector((0, 1, 0)).rotation_difference(inv @ Vector(d)).to_euler("XYZ", near)
    def lowest(): return min((world(n) @ q).z for n, qs in belly.items() for q in qs)
    def up(z, y=0.0): pb["root"].location = (0, z + lift, -y)       # root e vertical: Y local = altura, Z local = -y do mundo
    def hip(kind, s): return base(f"{kind}_upper.{s}").translation

    def foot(kind, s, y, z=BALL, pitch=0.0, dx=0.0):
        """Ponta da pata em (y, z) do mundo; pitch > 0 levanta o calcanhar/punho, FLAT[kind] deita a pata toda."""
        U, Lw, P = (f"{kind}_{k}.{s}" for k in ("upper", "lower", "paw"))
        q = rest[P].to_3x3() @ Vector((0, 1, 0))
        pd = Matrix.Rotation(math.radians(pitch), 3, "X") @ q
        H = hip(kind, s); x0 = rest[P].translation.x + (dx if s == "L" else -dx)
        d = Vector((x0, y, z - BALL + sole(P, pitch))) - pd * length[P] - H
        l1, l2 = length[U], length[Lw]
        r = min(max(d.length, abs(l1 - l2) + 0.012), (l1 + l2) * 0.995); d = d.normalized()
        a = math.acos(max(-1, min(1, (l1 * l1 + r * r - l2 * l2) / (2 * l1 * r))))
        side = Vector((1 if kind == "front" else -1, 0, 0)).cross(d)     # cotovelo pra tras, joelho pra frente: dobradica, nunca vira de lado
        knee = d * math.cos(a) * l1 + side.normalized() * math.sin(a) * l1
        aim(U, knee); aim(Lw, d * r - knee); aim(P, pd)
    def stand(kinds=("front", "back"), dy=0.0):
        for k in kinds:
            for s in LR: foot(k, s, FOOT[k] + dy)

    def tail(sway, lift_, phase=0.0, curl=0.0, wave=0.0):
        for i in range(4): R(f"Tail_{i + 1}", lift_ * (1 if i == 0 else 0.3) + wave * math.sin(phase - i * 0.9), 0, sway * (0.5 + 0.25 * i) * math.sin(phase - i * 0.7) + curl * i)
    def tail_floor(phase, sway=0.10):                                # cai atras e da a volta no corpo, no chao
        z0 = base("Tail_1").translation.z; r = max(tail_r, 0.026) + 0.006
        w = sway * math.sin(phase)
        for i, (x, y) in enumerate(((0.35, 0.95), (0.95, 0.45), (1.0, -0.45 + w * 0.5), (0.45, -1.0 + w))):
            n = f"Tail_{i + 1}"; dz = max(-0.93, min(0.3, (r - base(n).translation.z) / length[n])); h = math.sqrt(1 - dz * dz) / math.hypot(x, y)
            aim(n, (x * h, y * h, dz))
    def fur(amount, phase):
        for i, n in enumerate(FUR):
            R(n + "_1", 0.4 * amount * math.sin(phase - i * 0.65), 0, amount * 0.6 * math.cos(phase - i * 0.7))
            R(n + "_2", 0.8 * amount * math.sin(phase - 0.6 - i * 0.65), 0, amount * math.cos(phase - 0.6 - i * 0.7))
    def eyes(open_):
        for s in LR: pb[f"eye.{s}"].scale = (1, max(0.1, open_), 1)
    def mouth(k):                                                     # 0 fechada, 1 miado
        pb["mouth"].scale = (1 + 7.5 * k, 1 + 9 * k, 1 + 2 * k); pb["mouth"].location = (0, -0.006 * k, -0.021 * k)      # o Z desconta a escala: a boca fica no focinho
        R("jaw", 13 * k)
    def ears(l=0.0, r=0.0, zl=0.0, zr=0.0): R("ear.L", l, 0, zl); R("ear.R", r, 0, -zr)

    def clip(name, frames, fn, loop=True):
        nonlocal lift
        act = bpy.data.actions.new(name); rig.animation_data.action = act; last.clear()
        for f in range(frames + 1):
            for b in pb: b.location = (0, 0, 0); b.rotation_euler = (0, 0, 0); b.scale = (1, 1, 1)
            t = (f % frames) / frames if loop else f / frames
            lift = 0.0; fn(t); low = lowest()
            for _ in range(3):                                        # barriga e antebraco encostam, nao entram
                if low >= 0.001: break
                lift += 0.002 - low; fn(t); low = lowest()
            for b in pb:
                last[b.name] = b.rotation_euler.copy()
                b.keyframe_insert("rotation_euler", frame=f + 1)
                if b.name in ("root", "mouth"): b.keyframe_insert("location", frame=f + 1)
                if b.name.startswith(("eye", "mouth")): b.keyframe_insert("scale", frame=f + 1)
        act.use_fake_user = True
        if "--chao" in sys.argv:      # confere a malha inteira contra o chao, quadro a quadro
            low = []
            for f in range(1, frames + 2, 2):
                bpy.context.scene.frame_set(f); ev = cat.evaluated_get(bpy.context.evaluated_depsgraph_get()); m = ev.to_mesh()
                v = min(m.vertices, key=lambda v: v.co.z); g = max(cat.data.vertices[v.index].groups, key=lambda g: g.weight); low.append((round(v.co.z * 1000, 1), f, cat.vertex_groups[g.group].name)); ev.to_mesh_clear()
            print("[chao]", name, "mais fundo", min(low), "mais alto", max(low))

    TAU = 2 * math.pi
    def idle(t):         # respira, olha em volta de leve, pisca, uma orelha escuta
        p = TAU * t
        up(-0.003 + 0.0016 * math.sin(2 * p))
        R("chest", 1.6 * math.sin(2 * p)); R("neck", 1.2 * math.sin(2 * p - 0.6), 0, 5 * math.sin(p)); R("head", 1.5 * math.sin(p + 1), 4 * math.sin(p - 0.5), 3 * math.sin(p))
        k = pulse(t, 0.52, 0.55, 0.60, 0.68); ears(0, -10 * k, 0, 14 * k)
        eyes(1 - pulse(t, 0.30, 0.325, 0.335, 0.37) - pulse(t, 0.78, 0.80, 0.81, 0.84))
        tail(9, 3, p, wave=3); fur(2.0, p); stand()
    clip("Idle", 120, idle)

    def step(kind, s, q, reach, high, duty, roll=26, tuck=58, y0=0.0):
        """0..duty: pata parada no chao (o corpo passa por cima) e o calcanhar sobe no fim; depois recolhe dobrada e estica."""
        q %= 1.0; y = FOOT[kind] + y0
        if q < duty:
            u = q / duty; foot(kind, s, y + mix(-reach, reach, u), BALL, roll * ss(0.55, 1, u) - 8 * (1 - ss(0, 0.18, u))); return
        u = (q - duty) / (1 - duty); e = ss(0, 1, u)
        foot(kind, s, y + mix(reach, -reach, e), BALL + high * math.sin(math.pi * u ** 0.85), mix(roll, -8, ss(0.35, 1, u)) + tuck * math.sin(math.pi * u) * (1 - 0.55 * u))
    def walk(t):         # diagonal: pata de tras e a da frente oposta quase juntas, tres patas no chao na troca
        p = TAU * t
        up(-0.010 + 0.0035 * math.sin(2 * p + 0.6))
        R("hips", 0, 2.6 * math.sin(p), 2.5 * math.sin(p + 0.5)); R("spine", 0, 0, -2.2 * math.sin(p + 0.5)); R("chest", 1.2 * math.sin(2 * p), -2.6 * math.sin(p), -2.0 * math.sin(p + 0.5))
        R("neck", 2.4 * math.sin(2 * p + 2.4), 0, 1.6 * math.sin(p + 0.5)); R("head", -1.6 * math.sin(2 * p + 2.0))
        tail(8, 4, p, wave=4); fur(4, 2 * p)
        for kind, s, off in (("back", "L", 0), ("front", "R", 0.10), ("back", "R", 0.5), ("front", "L", 0.60)): step(kind, s, t - off, 0.068, 0.036, 0.60)     # passada e apoio: CatSetup.BuildController usa os mesmos numeros
    clip("Walk", 30, walk)
    def trot(t):
        p = TAU * t
        up(-0.010 + 0.0085 * math.sin(2 * p + 0.4))
        R("hips", 1.5 * math.sin(2 * p), 3 * math.sin(p), 2 * math.sin(p)); R("chest", -1.5 * math.sin(2 * p), -3 * math.sin(p), -2 * math.sin(p))
        R("neck", -3 + 3 * math.sin(2 * p + 2.2)); R("head", 2 - 2 * math.sin(2 * p + 1.8)); ears(-4, -4)
        tail(8, -14, p, wave=6); fur(6, 2 * p)
        for kind, s, off in (("back", "L", 0), ("front", "R", 0.02), ("back", "R", 0.5), ("front", "L", 0.52)): step(kind, s, t - off, 0.078, 0.052, 0.42, 34, 72)
    clip("Trot", 20, trot)
    def run(t):          # galope: junta tudo embaixo, empurra, voa esticado, aterrissa na frente
        p = TAU * t; g = math.sin(p)                                  # g > 0 encolhido, < 0 esticado
        up(-0.012 + 0.017 * math.sin(2 * p - 0.5))
        R("hips", -9 * g + 2); R("spine", 9 * g); R("chest", 8 * g); R("neck", -9 * g - 4); R("head", 3 * g + 2); ears(-16, -16, -6, -6)
        tail(5, -48, p, wave=11); fur(8, p)
        for kind, s, off, y0 in (("back", "L", 0.10, -0.012), ("back", "R", 0.18, -0.012), ("front", "L", 0.56, -0.006), ("front", "R", 0.66, -0.006)): step(kind, s, t - off, 0.09, 0.064, 0.28, 42, 84, y0)
    clip("Run", 16, run)

    def sit_body(pitch=1.0):          # senta de verdade: garupa no chao, coluna em pe, coxa dobrada ao lado, pe inteiro apoiado
        up(-0.16, 0.02)
        R("hips", -40 * pitch); R("spine", -5 * pitch); R("chest", 9 * pitch)
    def sit_legs(front=LR):
        for s in LR: foot("back", s, hip("back", s).y - 0.062, 0.021, FLAT["back"], 0.022)
        for s in front: foot("front", s, hip("front", s).y - 0.052)
    def sit(t):
        p = TAU * t; b = math.sin(2 * p)
        sit_body(); R("chest", 9 + 1.2 * b); R("neck", 24 - 0.8 * b, 0, 4 * math.sin(p)); R("head", 10, 3 * math.sin(p + 0.7), 3 * math.sin(p))
        k = pulse(t, 0.6, 0.62, 0.66, 0.72); ears(0, -8 * k, 0, 14 * k); eyes(1 - pulse(t, 0.2, 0.225, 0.24, 0.29) - pulse(t, 0.8, 0.82, 0.83, 0.86))
        fur(1.2, p); sit_legs(); tail_floor(p)
    clip("Sit", 120, sit)
    def lie(t):          # paozinho: patas recolhidas embaixo do peito, uma aparecendo na frente; olho pesado
        p = TAU * t; b = math.sin(p)
        up(-0.13); R("hips", 2); R("chest", 1.6 * b); R("neck", 6 + 1.2 * b); R("head", 3, 0, 7)
        for s in LR: foot("back", s, hip("back", s).y - 0.045, 0.021, FLAT["back"], 0.03)
        foot("front", "L", hip("front", "L").y - 0.088, 0.021, FLAT["front"]); foot("front", "R", hip("front", "R").y - 0.058, 0.021, FLAT["front"], 0.004)
        tail_floor(p, 0.07); ears(-6, -6, -5, -5); fur(0.8, p); eyes(0.45 - 0.35 * pulse(t, 0.3, 0.42, 0.62, 0.74))
    clip("Lie", 120, lie)
    def alert(t):        # baixo e atento: peso atras, orelhas varrendo, so a ponta do rabo mexe
        p = TAU * t
        up(-0.056, 0.008); R("hips", 4); R("spine", 2); R("chest", 3); R("neck", 4, 0, 3 * math.sin(p)); R("head", -8 + 1.0 * math.sin(2 * p), 0, 4 * math.sin(p))
        ears(-14, -14, 16 * math.sin(p), -16 * math.sin(p + 1.2)); eyes(1.12)
        for i in range(4): R(f"Tail_{i + 1}", (-58, -6, 8, 14)[i], 0, (2, 3, 10, 24)[i] * math.sin(2 * p - i * 0.6))
        fur(5.0, 2 * p); stand(("front",), 0.004); [foot("back", s, FOOT["back"] - 0.012, BALL, 4) for s in LR]
    clip("Alert", 48, alert)
    def stalk(t):        # espreita: barriga baixa, cabeca parada na altura das costas, escapulas alternando, pata por pata
        p = TAU * t
        up(-0.066 + 0.0015 * math.sin(2 * p), 0.004); R("hips", 3, 2 * math.sin(p), 3 * math.sin(p + 0.5)); R("spine", 2, 0, -3 * math.sin(p + 0.5)); R("chest", 3, -5 * math.sin(p), -2 * math.sin(p + 0.5))
        R("neck", 20, 3 * math.sin(p), 2 * math.sin(p + 0.5)); R("head", -17, 2 * math.sin(p)); ears(7, 7); eyes(1.12)
        for i in range(4): R(f"Tail_{i + 1}", (-52, -4, 8, 12)[i], 0, (2, 3, 8, 18)[i] * math.sin(p - i * 0.6))
        fur(3, p)
        for kind, s, off in (("back", "L", 0), ("front", "L", 0.22), ("back", "R", 0.5), ("front", "R", 0.72)): step(kind, s, t - off, 0.07, 0.022, 0.68, 18, 10)     # mesmos numeros no CatSetup
    clip("Stalk", 26, stalk)
    def stretch(t):      # cotovelo no chao, garupa la em cima, costas em arco
        p = TAU * t; b = math.sin(p)
        up(-0.022); R("hips", 27 + b); R("spine", 8); R("chest", -8); R("neck", -26 + b); R("head", -12)
        for s in LR: foot("front", s, hip("front", s).y - 0.128 - 0.004 * b, 0.022, FLAT["front"]); foot("back", s, FOOT["back"] + 0.02)
        eyes(0.12); ears(-14, -14, -6, -6); tail(5, 16, p); fur(2, p)
    clip("Stretch", 48, stretch)
    def coil(t):         # encolhe pro pulo: joelho e cotovelo fechados, garupa rebolando, olho no alvo
        p = TAU * t
        up(-0.062, 0.016); R("hips", -5, 0, 4 * math.sin(2 * p)); R("spine", 5, 0, -2 * math.sin(2 * p)); R("chest", 4, 0, -2 * math.sin(2 * p)); R("neck", -8); R("head", -10); eyes(1.12)
        for s in LR: foot("front", s, FOOT["front"] + 0.03); foot("back", s, FOOT["back"] - 0.018, BALL, -12)
        tail(12, -34, 2 * p); fur(3, p); ears(6, 6)
    clip("Coil", 24, coil)

    def groom(t):        # recolhe a pata, leva ao focinho, lambidas curtas com pausa, passa atras da bochecha
        k = pulse(t, 0.0, 0.14, 0.86, 1.0); lick = math.sin(TAU * 9 * t) * k * (1 - pulse(t, 0.40, 0.44, 0.52, 0.56)); wash = pulse(t, 0.56, 0.62, 0.78, 0.84)
        sit_body(); R("chest", 9 + 3 * k, 0, -3 * k); R("neck", 24 + 12 * k + 2.0 * lick, 0, 3 * k); R("head", 10 + 14 * k + 3.0 * lick - 6 * wash, 9 * wash, 6 * k + 6 * wash)
        sit_legs(("R",)); H = hip("front", "L")
        foot("front", "L", mix(H.y - 0.052, H.y - 0.098 + 0.012 * wash, k), mix(BALL, H.z + 0.018 + 0.006 * lick + 0.03 * wash, k), mix(0, -50 + 20 * wash, k), -0.026 * k)
        eyes(1 - 0.75 * k); mouth(0.18 * max(0, lick)); ears(-4 * k, 0); fur(1.5, TAU * t); tail_floor(TAU * t)
    clip("Groom", 120, groom)
    def bat(t):          # sentado, olho no brinquedo, um golpe de cada pata: arma, bate, volta
        side = 0; paw = {}; sit_body(); F = {s: hip("front", s).y - 0.052 for s in LR}
        for s, t0, m in (("L", 0.08, 1), ("R", 0.54, -1)):
            u = (t - t0) / 0.38
            if 0 < u < 1:
                arm, hit = pulse(u, 0, 0.35, 0.45, 0.62), pulse(u, 0.42, 0.58, 0.64, 0.95); k = max(arm, hit); side += m * k
                paw[s] = (F[s] - 0.024 * arm - 0.070 * hit, BALL + 0.095 * arm + 0.045 * hit, 48 * arm - 22 * hit, -0.012 * hit)
        R("chest", 9, 3.0 * side, 0); sit_legs(()); [foot("front", s, *paw.get(s, (F[s],))) for s in LR]; R("neck", 27, 0, -4 * side); R("head", 14, 5 * side, -7 * side); eyes(1.1)
        p = TAU * t; tail_floor(p, 0.2); fur(4, 2 * p); ears(5, 5)
    clip("BatToy", 60, bat)
    def meow(t):         # sentado: sobe a cabeca, abre a boca duas vezes
        k = pulse(t, 0, 0.18, 0.80, 1.0); m = pulse(t, 0.16, 0.24, 0.34, 0.44) + 0.75 * pulse(t, 0.52, 0.58, 0.64, 0.74)
        sit_body(); R("chest", 9 - 2 * k); R("neck", 24 - 9 * k - 3 * m); R("head", 10 - 6 * k - 4 * m, 4 * k); mouth(m); eyes(1 - 0.5 * m); ears(-7 * m, -7 * m, -5 * m, -5 * m)
        p = TAU * t; fur(2, p); sit_legs(); tail_floor(p)
    clip("Meow", 48, meow)
    side_, lying = {}, {}; on_skin = np.unique(np.concatenate([q[:, 0] for q in skin.values()]).astype(int))
    def roll(t):         # deitado, cai de lado ate ficar de costas, bochecha no chao, patas moles amassando o ar, e volta
        nonlocal lift
        k = pulse(t, 0.05, 0.25, 0.72, 0.94); w = pulse(t, 0.03, 0.22, 0.74, 0.93); air = pulse(t, 0.22, 0.30, 0.66, 0.74); p = TAU * t
        phi = 158 * k + 9 * math.sin(3 * p) * air; take = lambda: {b.name: b.rotation_euler.to_quaternion() for b in pb}
        if not lying:                                                   # a pose de partida e uma so: refeita a cada quadro, a altura mudava e a pata pulava
            lift = 0.0; lie(0); low = lowest()
            for _ in range(3):
                if low >= 0.001: break
                lift += 0.002 - low; lie(0); low = lowest()
            lying.update(take())
        A = lying
        for b in pb: b.rotation_euler = (0, 0, 0)
        up(0); R("hips", 4); R("spine", -5 + 3 * math.sin(3 * p) * air); R("chest", -6, 0, 5 * math.sin(3 * p) * air); fur(4, 3 * p)
        for s, m, q in (("L", 1, 0.0), ("R", -1, math.pi)):                                 # patas no referencial do corpo: dobradas, a mao caida
            b = math.sin(4 * p + q) * air
            aim(f"front_upper.{s}", (0.30 * m, -0.35 - 0.12 * b, -0.80)); aim(f"front_lower.{s}", (0.05 * m, -0.80, -0.45 + 0.25 * b)); aim(f"front_paw.{s}", (0, -0.75, 0.45 - 0.35 * b))
            aim(f"back_upper.{s}", (0.42 * m, -0.60, -0.55 + 0.08 * b)); aim(f"back_lower.{s}", (0.14 * m, 0.55, -0.75)); aim(f"back_paw.{s}", (0.05 * m, -0.75, -0.40 + 0.12 * b))
        ears(-6 * w, -6 * w, -10 * w, -10 * w); eyes(1 - 0.72 * w + 0.45 * pulse(t, 0.44, 0.47, 0.52, 0.56)); B = take()
        for b in pb:                                                    # sempre pelo mesmo lado: com as poses a quase meia volta uma da outra, o slerp trocava de caminho no meio
            a, c = A[b.name], B[b.name]; c = a.conjugated() @ (c * side_.setdefault(b.name, 1 if a.dot(c) >= 0 else -1)); ax = Vector((c.x, c.y, c.z))
            q = a @ Quaternion(ax if ax.length > 1e-6 else (1, 0, 0), 2 * math.atan2(ax.length, c.w) * w)
            b.rotation_euler = q.to_euler("XYZ", last.get(b.name, Euler((0, 0, 0))))
        R("root", 0, 0, phi); spin = lambda a: Matrix.Rotation(math.radians(-a), 3, "Y")   # em volta do eixo do corpo
        s0 = 1 if ((rel["root"] @ Matrix.Rotation(1.0, 4, "Z")).to_3x3() @ rel["root"].to_3x3().inverted() - spin(math.degrees(1.0))).median_scale < 1e-3 else -1
        head = min(phi, 96) if phi > 0 else phi                                            # a cabeca para de lado: a orelha fica fora do chao
        for n_, a, x in (("neck", mix(phi, head, 0.55), 5 * w), ("head", head + 5 * math.sin(3 * p + 0.6) * air, 6 * w)):
            q = base(n_).to_3x3().inverted() @ (spin(s0 * (a - phi)) @ base(n_).to_3x3()); e = q.to_quaternion() @ pb[n_].rotation_euler.to_quaternion() @ Euler((math.radians(x), 0, 0)).to_quaternion()
            pb[n_].rotation_euler = e.to_euler("XYZ", last.get(n_, Euler((0, 0, 0))))
        pb["root"].location = (0, 0, 0)
        for _ in range(2):
            z = np.zeros(len(cat.data.vertices))
            for b_, q_ in skin.items(): np.add.at(z, q_[:, 0].astype(int), q_[:, 1] * (q_[:, 2:] @ np.array(world(b_)[2])))
            low = z[on_skin].min(); pb["root"].location.y += 0.001 - low
        r = max(tail_r, 0.026) + 0.006
        for i, (d0, d1) in enumerate(zip(((0.35, 0.95), (0.95, 0.45), (1.0, -0.45), (0.45, -1.0)), ((0.25, 1.0), (0.5, 0.85), (0.75, 0.6), (0.9, 0.35)))):    # rabo solto no chao, varrendo
            sw = 0.35 * math.sin(3 * p - i * 0.7) * air; x, y = mix(d0[0], d1[0] + sw, w), mix(d0[1], d1[1], w); n_ = f"Tail_{i + 1}"
            dz = max(-0.93, min(0.3, (r - base(n_).translation.z) / length[n_])); h = math.sqrt(1 - dz * dz) / math.hypot(x, y); aim(n_, (x * h, y * h, dz))
    clip("Roll", 114, roll, loop=False)
    def pounce(t):       # sai do agachado, estica no ar (a curva do salto e do HouseCat) e amortece dobrando as juntas
        crouch = 1 - ss(0, 0.13, t); air = pulse(t, 0.03, 0.2, 0.52, 0.68); land = math.sin(math.pi * ss(0.6, 1.0, t))
        up(-0.055 * crouch - 0.003 - 0.05 * land); R("hips", -6 * crouch + 5 * air); R("spine", -6 * air + 5 * land); R("chest", 6 * crouch - 5 * air + 3 * land); R("neck", -5 * air + 3 * land); R("head", 3 * air - 4 * land)
        for s, d in (("L", 0.0), ("R", 0.012)):
            f, b = hip("front", s), hip("back", s)
            foot("front", s, mix(FOOT["front"] + 0.02 * crouch, f.y - 0.115 + d, air), mix(BALL, f.z - 0.085 + d, air), 12 * air)
            foot("back", s, mix(FOOT["back"] - 0.012 * land, b.y + 0.105 - d, air), mix(BALL, b.z - 0.115, air), 76 * air)
        tail(5, -30 * air - 24 * land, t * 6, wave=6); fur(7 * air, t * 9); ears(-12 * air, -12 * air); eyes(1.1)
    clip("Pounce", 18, pounce, loop=False)

    # ---- com a Izzy (CatPartner): os eventos destes clipes estao em CatSetup.Events
    def pet(t):          # empurra a cabeca na mao: olho quase fechado, orelha relaxada pro lado, rabo em pe tremendo
        p = TAU * t; b = math.sin(p)
        up(0.002 + 0.003 * b, 0.004 * b); R("hips", 0, 0, -3 * b); R("spine", -2, 0, 2 * b); R("chest", -3 - b, 4 * b, 0)
        R("neck", -7 - 3 * math.sin(2 * p), 6 * b, 5 * b); R("head", 4 + 3 * math.sin(2 * p), 12 * b, 5 * b)
        ears(-6, -6, -16 - 4 * b, -16 + 4 * b); eyes(0.16 + 0.5 * pulse(t, 0.44, 0.49, 0.54, 0.60)); tail(7, 24, p, curl=5, wave=5); fur(3, 2 * p); stand()
    clip("Pet", 72, pet)
    def sniff(t):        # estica o pescoco e fareja em golpes curtos
        p = TAU * t; q = math.sin(6 * p) * (0.4 + 0.6 * math.sin(math.pi * t))
        up(-0.014, -0.012 - 0.006 * math.sin(p)); R("chest", 7); R("neck", 17 + 3 * math.sin(p) + 1.2 * q, 0, 3 * math.sin(p)); R("head", -2 + 2.2 * q, 4 * math.sin(p)); mouth(0.05 * max(0, q))
        ears(8, 8, 4 * math.sin(p), -4 * math.sin(p)); eyes(1.05); tail(6, -8, p, wave=3); fur(2, p); stand()
    clip("Sniff", 45, sniff)
    def eat(t):          # frente baixa, focinho no pote, mastiga e levanta um tiquinho entre bocados
        p = TAU * t; bite = math.sin(4 * p); rise = pulse(t, 0.70, 0.78, 0.86, 0.96)
        up(-0.042, -0.002); R("hips", 12); R("spine", 6); R("chest", 6 - 2 * rise); R("neck", 24 - 12 * rise + 1.5 * bite); R("head", 14 - 10 * rise + 3 * bite, 3 * math.sin(p)); mouth(0.22 * max(0, bite))
        ears(-6, -6, -5, -5); eyes(0.55 + 0.4 * rise); tail(9, -22, p, wave=3); fur(2, 2 * p); stand()
    clip("Eat", 60, eat)
    def paw(t):          # brinquedo no chao entre as patas: duas patadas baixas de cada lado, cabeca torta, rabo ligado
        p = TAU * t; up(-0.034, 0.006); hits = {}; side = 0
        for s, t0, m in (("L", 0.04, 1), ("R", 0.54, -1)):
            u = (t - t0) / 0.42
            if 0 < u < 1:
                arm = pulse(u, 0, 0.22, 0.30, 0.42) + pulse(u, 0.50, 0.62, 0.68, 0.80); hit = pulse(u, 0.32, 0.42, 0.46, 0.56) + pulse(u, 0.70, 0.80, 0.84, 1.0); k = max(arm, hit); side += m * max(k, 0.6 * math.sin(math.pi * u))
                hits[s] = (FOOT["front"] - 0.020 * arm - 0.062 * hit, BALL + 0.050 * arm + 0.012 * hit, 34 * arm - 10 * hit, -0.016 * hit)
        R("hips", 4, 0, 6 * math.sin(2 * p)); R("chest", 6, 3 * side, 0); R("neck", 14, 0, -3 * side); R("head", 8, 11 * side, -5 * side); eyes(1.12); ears(6, 6, 6 * side, -6 * side)
        tail(18, -4, 2 * p, wave=5); fur(5, 2 * p); stand(("back",)); [foot("front", s, *hits.get(s, (FOOT["front"],))) for s in LR]
    clip("Paw", 60, paw)
    def boxed(t):        # sentada dentro da caixa: rabo sai de lado (atras e o painel) e enrola rente, olha em volta, pisca, orelha escuta
        p = TAU * t; b = math.sin(3 * p); look = math.sin(p) * 0.7 + math.sin(2 * p + 0.8) * 0.3
        sit_body(); R("chest", 9 + 1.2 * b, 0, 0); R("neck", 24 - 0.8 * b, 0, 8 * look); R("head", 9, 9 * look, 6 * look)
        k = pulse(t, 0.36, 0.38, 0.42, 0.47); q = pulse(t, 0.70, 0.72, 0.77, 0.82); ears(-8 * q, -10 * k, -10 * q, 14 * k)
        eyes(1 - sum(pulse(t, a, a + 0.012, a + 0.018, a + 0.04) for a in (0.12, 0.33, 0.58, 0.86)))
        fur(1.5, 2 * p); sit_legs()
        z0 = max(tail_r, 0.026) + 0.006
        for i, (x, y) in enumerate(((1.0, -0.12), (0.45, -0.9), (-0.1, -1.0), (-0.8, -0.6 + 0.12 * math.sin(2 * p)))):
            n = f"Tail_{i + 1}"; dz = max(-0.93, min(0.3, (z0 - base(n).translation.z) / length[n])); h = math.sqrt(1 - dz * dz) / math.hypot(x, y); aim(n, (x * h, y * h, dz))
    clip("Boxed", 180, boxed)

def export_fbx(rig, cat, path):
    bpy.ops.object.select_all(action="DESELECT")
    rig.select_set(True); cat.select_set(True)
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, object_types={"ARMATURE", "MESH"},
                             add_leaf_bones=False, bake_anim=True, bake_anim_use_all_actions=True,
                             bake_anim_use_nla_strips=False, bake_anim_force_startend_keying=True,
                             bake_anim_simplify_factor=0.0, mesh_smooth_type="FACE",
                             apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y")

if __name__ == "__main__":
    out, *names = [a for a in sys.argv[sys.argv.index("--") + 1:] if a != "--chao"]
    here = os.path.dirname(os.path.abspath(__file__))
    for n in names:
        blend = os.path.join(here, f"Cat_V6_{n}.blend")
        bpy.ops.wm.open_mainfile(filepath=blend)
        rig = next(o for o in bpy.data.objects if o.type == "ARMATURE")
        cat = next(o for o in bpy.data.objects if o.type == "MESH" and o.find_armature() == rig)
        rig.animation_data_clear()
        for a in list(bpy.data.actions): bpy.data.actions.remove(a)
        make_actions(rig, cat)
        export_fbx(rig, cat, os.path.join(out, f"{n}.fbx"))
        bpy.context.preferences.filepaths.save_version = 0
        bpy.ops.wm.save_as_mainfile(filepath=blend)
        print(f"[anim] {n}: {len(bpy.data.actions)} acoes")
