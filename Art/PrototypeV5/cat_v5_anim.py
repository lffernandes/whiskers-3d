# Animacoes dos gatos V5: patas presas ao chao por cinematica inversa (o corpo se mexe, a pata apoiada nao).
# Usado pelo cat_v5_build.py. Sozinho, refaz so as animacoes dos .blend prontos, sem refazer malha nem textura:
# blender --background --factory-startup --python cat_v5_anim.py -- <saida_unity> <gatos...>
import bpy, math, os, sys
from mathutils import Matrix, Vector, Euler

FPS = 30
FUR = ["Fur_cheek.L", "Fur_cheek.R", "Fur_chest", "Fur_flank.L", "Fur_flank.R"]
SOLE = 0.034                                 # altura do tornozelo com a sola encostada no chao
FOOT = {"front": -0.112, "back": 0.125}      # y do tornozelo em pe (frente do gato = -y)

def smoothstep(a, b, x):
    t = min(max((x - a) / (b - a), 0.0), 1.0)
    return t * t * (3 - 2 * t)

def mix(a, b, t): return a + (b - a) * t

def body_shape(rig, cat):
    """Pontos de baixo do tronco (por osso, no espaco do osso) e grossura do rabo: cada gato tem a barriga que tem."""
    names = {g.index: g.name for g in cat.vertex_groups}
    belly, tail = {}, 0.0
    to_rig = rig.matrix_world.inverted() @ cat.matrix_world
    inv = {b.name: b.matrix_local.inverted() for b in rig.data.bones}
    for v in cat.data.vertices:
        if not v.groups: continue
        n = names[max(v.groups, key=lambda g: g.weight).group]
        q = inv[n] @ (to_rig @ v.co) if n in inv else None
        if n in ("hips", "spine", "chest"): belly.setdefault(n, []).append(q)
        elif n == "Tail_3": tail = max(tail, math.hypot(q.x, q.z))
    return belly, tail

def make_actions(rig, cat):
    belly, tail_r = body_shape(rig, cat)
    lift = 0.0
    rig.animation_data_create()
    pb = rig.pose.bones
    for b in pb: b.rotation_mode = "XYZ"
    rest = {b.name: b.bone.matrix_local.copy() for b in pb}
    rel = {b.name: (rest[b.parent.name].inverted() @ rest[b.name]) if b.parent else rest[b.name] for b in pb}
    length = {b.name: b.bone.length for b in pb}
    last = {}

    def base(name):      # matriz do osso antes da rotacao dele
        p = pb[name].parent
        return (world(p.name) if p else Matrix()) @ rel[name]
    def world(name):
        b = pb[name]
        return base(name) @ Matrix.LocRotScale(b.location, b.rotation_euler, None)

    def R(bone, x=0.0, y=0.0, z=0.0):
        pb[bone].rotation_euler = (math.radians(x), math.radians(y), math.radians(z))
    def aim(bone, d):    # aponta o osso numa direcao do mundo
        local = base(bone).to_3x3().inverted() @ Vector(d)
        q = Vector((0, 1, 0)).rotation_difference(local)
        pb[bone].rotation_euler = q.to_euler("XYZ", last.get(bone, Euler((0, 0, 0))))
    def lowest():        # ponto mais baixo do tronco na pose atual
        return min((world(n) @ q).z for n, qs in belly.items() for q in qs)
    def up(z):           # sobe/desce o corpo: o osso root e vertical, a altura e o Y local dele (era gravada no Z = pra frente)
        pb["root"].location = (0, z + lift, 0)
    def hip(kind, s): return base(f"{kind}_upper.{s}").translation

    def foot(kind, s, y, z=SOLE, toe=0.0, bend=1):
        """Tornozelo em (y, z); joelho dobra pra tras (bend=-1: pra cima, deitado); pata paralela ao chao (toe > 0 = ponta pra baixo)."""
        U, Lw, P = (f"{kind}_{k}.{s}" for k in ("upper", "lower", "paw"))
        H = hip(kind, s)
        d = Vector((0, y - H.y, z - H.z))
        l1, l2 = length[U], length[Lw]
        r = min(max(d.length, abs(l1 - l2) + 0.004), (l1 + l2) * 0.998)
        d = d.normalized()
        a = math.acos(max(-1, min(1, (l1 * l1 + r * r - l2 * l2) / (2 * l1 * r))))
        back = Vector((0, -d.z, d.y))        # perpendicular do lado +y (tras) quando a perna aponta pra baixo
        knee = d * math.cos(a) * l1 + back * math.sin(a) * l1 * bend
        aim(U, knee)
        aim(Lw, d * r - knee)
        q = rest[P].to_3x3() @ Vector((0, 1, 0))
        aim(P, Matrix.Rotation(math.radians(toe), 3, "X") @ q)
    def stand(kinds=("front", "back")):
        for k in kinds:
            for s in ("L", "R"): foot(k, s, FOOT[k])

    def tail(sway, lift, phase=0.0, curl=0.0):
        for i in range(4):
            R(f"Tail_{i + 1}", lift * (1 if i == 0 else 0.3), 0, sway * math.sin(phase - i * 0.7) + curl * i)
    def tail_floor(phase, sway=0.12):        # rabo cai atras e da a volta pelo lado, no chao
        z0 = base("Tail_1").translation.z
        drop = -min(1.2, max(0.0, z0 - max(tail_r, 0.03)) / 0.085)
        w = sway * math.sin(phase)
        for i, d in enumerate([(0.15, 1.0, drop), (0.75, 0.8, -0.05), (1.0, -0.25 + w, 0.0), (0.7, -0.9 + w, 0.0)]):
            aim(f"Tail_{i + 1}", d)
    def fur(amount, phase):
        for i, n in enumerate(FUR):
            R(n + "_1", 0, amount * math.sin(phase - i * 0.65), amount * 0.25 * math.cos(phase - i * 0.7))
            R(n + "_2", 0, amount * 0.35 * math.sin(phase - i * 0.65), 0)

    def clip(name, frames, fn, loop=True):
        nonlocal lift
        act = bpy.data.actions.new(name)
        rig.animation_data.action = act
        last.clear()
        for f in range(frames + 1):
            for b in pb:
                b.location = (0, 0, 0); b.rotation_euler = (0, 0, 0); b.scale = (1, 1, 1)
            t = (f % frames) / frames if loop else f / frames
            lift = 0.0
            fn(t)
            low = lowest()
            if low < 0.002: lift = 0.002 - low; fn(t)   # barriga encosta no chao, nao entra (patas se ajeitam sozinhas)
            for b in pb:
                last[b.name] = b.rotation_euler.copy()
                b.keyframe_insert("rotation_euler", frame=f + 1)
                if b.name == "root": b.keyframe_insert("location", frame=f + 1)
        act.use_fake_user = True

    def idle(t):
        p = 2 * math.pi * t
        up(-0.004 + 0.0015 * math.sin(p))
        R("chest", 1.5 * math.sin(p)); R("neck", 0, 0, 6 * math.sin(p)); R("head", 2 * math.sin(2 * p))
        tail(14, 0, p); fur(2.0, p)
        R("ear.L", -25 * smoothstep(0.30, 0.33, t) * smoothstep(0.40, 0.37, t))
        stand()
    clip("Idle", 60, idle)

    def step(kind, s, q, reach, lift, duty):
        """q 0..duty: pata no chao indo pra tras na velocidade do corpo; depois volta pela frente no ar."""
        q %= 1.0
        if q < duty: foot(kind, s, FOOT[kind] + mix(-reach, reach, q / duty)); return
        u = (q - duty) / (1 - duty)
        foot(kind, s, FOOT[kind] + mix(reach, -reach, smoothstep(0, 1, u)), SOLE + lift * math.sin(math.pi * u), 40 * math.sin(math.pi * u) * (1 - u))

    def walk(t):         # quatro tempos: tras, frente do mesmo lado, outro lado
        p = 2 * math.pi * t
        up(-0.012 + 0.003 * math.sin(2 * p))
        R("neck", -3 * math.sin(2 * p)); R("spine", 0, 0, 2 * math.sin(p)); tail(10, 0, p); fur(4, p)
        for kind, s, off in (("back", "L", 0), ("front", "L", 0.25), ("back", "R", 0.5), ("front", "R", 0.75)):
            step(kind, s, t - off, 0.052, 0.03, 0.62)
    clip("Walk", 30, walk)

    def trot(t):         # diagonais juntas
        p = 2 * math.pi * t
        up(-0.014 + 0.006 * math.sin(2 * p))
        R("neck", -3 * math.sin(2 * p)); R("spine", 0, 0, 2 * math.sin(p)); tail(10, -25, p); fur(4, p)
        for kind, s, off in (("back", "L", 0), ("front", "R", 0), ("back", "R", 0.5), ("front", "L", 0.5)):
            step(kind, s, t - off, 0.06, 0.042, 0.5)
    clip("Trot", 20, trot)

    def run(t):          # galope: tras junta, frente junta, coluna dobra
        p = 2 * math.pi * t
        up(-0.022 + 0.016 * math.sin(2 * p))
        R("hips", 7 * math.sin(p)); R("chest", -7 * math.sin(p)); R("neck", 6 * math.sin(p))
        tail(6, -55, p); fur(7, p); R("ear.L", -20); R("ear.R", -20)
        for kind, s, off in (("back", "L", 0), ("back", "R", 0.08), ("front", "L", 0.5), ("front", "R", 0.6)):
            step(kind, s, t - off, 0.078, 0.05, 0.4)
    clip("Run", 16, run)

    def sit_body(p):
        up(-0.078)
        R("hips", -17); R("spine", -4); R("chest", -2)
        for s in ("L", "R"): foot("back", s, hip("back", s).y - 0.035)
        tail_floor(p)
    def sit(t):
        p = 2 * math.pi * t
        sit_body(p)
        R("neck", 17 + 1.5 * math.sin(p)); R("head", 6)
        for s in ("L", "R"): foot("front", s, hip("front", s).y - 0.004)
        R("ear.R", -18 * smoothstep(0.6, 0.63, t) * smoothstep(0.7, 0.67, t))
    clip("Sit", 60, sit)

    def lie(t):          # barriga no chao, patas da frente esticadas, respiracao lenta
        p = 2 * math.pi * t
        up(-0.09)
        R("chest", 1.0 * math.sin(p)); R("neck", 8 + math.sin(p)); R("head", -4, 0, 10)
        for s in ("L", "R"):
            foot("front", s, hip("front", s).y - 0.134)
            foot("back", s, hip("back", s).y - 0.075, bend=-1)
        tail_floor(p, 0.08)
        R("ear.L", -10); R("ear.R", -10)
    clip("Lie", 90, lie)

    def alert(t):        # agachada, orelhas pra tras, ponta do rabo mexendo
        p = 2 * math.pi * t
        up(-0.05)
        R("neck", 18); R("head", -14); R("ear.L", -50, 0, 15); R("ear.R", -50, 0, -15)
        tail(18, -60, p * 2); fur(12.0, p * 2)
        stand()
    clip("Alert", 40, alert)

    def stretch(t):      # peito baixo, quadril alto, patas da frente la na frente
        p = 2 * math.pi * t
        up(-0.026)
        R("hips", 16 + math.sin(p)); R("spine", 3); R("chest", 2); R("neck", -28); R("head", -6)
        for s in ("L", "R"):
            foot("front", s, hip("front", s).y - 0.13)
            foot("back", s, FOOT["back"] + 0.02)
        tail(5, 5, p)
    clip("Stretch", 40, stretch)

    def coil(t):         # encolhido pro pulo: quadril baixo e pra tras, cotovelos dobrados, cabeca no alvo
        p = 2 * math.pi * t
        up(-0.062)
        R("hips", -7 + 1.5 * math.sin(2 * p)); R("spine", 5); R("chest", 4); R("neck", -8); R("head", -4)
        for s in ("L", "R"):
            foot("front", s, FOOT["front"] + 0.02)
            foot("back", s, FOOT["back"] - 0.03)
        tail(16, -12, 2 * p); fur(2, p)
    clip("Coil", 24, coil)

    def groom(t):        # sentado, lambe a pata
        p = 2 * math.pi * t
        sit_body(p * 0.0)
        R("neck", 36 + 3 * math.sin(3 * p)); R("head", 24 + 5 * math.sin(3 * p))
        foot("front", "R", hip("front", "R").y - 0.004)
        H = hip("front", "L")
        foot("front", "L", H.y - 0.10, H.z + 0.02 + 0.008 * math.sin(3 * p), 50)
    clip("Groom", 72, groom)

    def bat(t):          # golpes alternados de pata no novelo
        p = 2 * math.pi * t
        up(-0.014)
        R("head", 3 * math.sin(p), 0, 8 * math.sin(p)); R("neck", 4 * math.sin(p)); R("spine", -2)
        stand(("back",))
        for s, ph in (("L", 0), ("R", math.pi)):
            k = max(0.0, math.sin(p + ph))
            foot("front", s, FOOT["front"] - 0.075 * k, SOLE + 0.075 * k, -25 * k)
        tail(14, 30, p); fur(6, p)
    clip("BatToy", 48, bat)

    def meow(t):         # respira, ergue a cabeca
        p = 2 * math.pi * t
        up(-0.004)
        R("neck", 5 + 3 * math.sin(p)); R("head", -5 + 2 * math.sin(p))
        R("ear.L", -5 + 4 * math.sin(p)); R("ear.R", -5 - 4 * math.sin(p))
        tail(10, 25, p); fur(2, p)
        stand()
    clip("Meow", 42, meow)

    def pounce(t):       # sai agachado, estica no ar (o arco do salto e do HouseCat, 0,38 s) e amortece
        air = smoothstep(0.02, 0.2, t) * (1 - smoothstep(0.5, 0.66, t))
        land = math.sin(math.pi * smoothstep(0.6, 1.0, t))
        up(-0.05 * (1 - smoothstep(0, 0.12, t)) - 0.004 - 0.045 * land)
        R("spine", -8 * air); R("chest", 6 * air); R("neck", 12 * (1 - air) * (1 - t))
        for s in ("L", "R"):
            f, b = hip("front", s), hip("back", s)
            foot("front", s, mix(FOOT["front"], f.y - 0.10, air), mix(SOLE, f.z - 0.05, air), 15 * air)
            foot("back", s, mix(FOOT["back"], b.y + 0.10, air), mix(SOLE, b.z - 0.07, air), 60 * air)
        tail(8, -40, t * 6); fur(8 * air, t * 9)
    clip("Pounce", 18, pounce, loop=False)

def export_fbx(rig, cat, path):
    bpy.ops.object.select_all(action="DESELECT")
    rig.select_set(True); cat.select_set(True)
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, object_types={"ARMATURE", "MESH"},
                             add_leaf_bones=False, bake_anim=True, bake_anim_use_all_actions=True,
                             bake_anim_use_nla_strips=False, bake_anim_force_startend_keying=True,
                             bake_anim_simplify_factor=0.0, mesh_smooth_type="FACE",
                             apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y")

if __name__ == "__main__":
    out, *names = sys.argv[sys.argv.index("--") + 1:]
    here = os.path.dirname(os.path.abspath(__file__))
    for n in names:
        blend = os.path.join(here, f"Cat_V5_{n}.blend")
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
