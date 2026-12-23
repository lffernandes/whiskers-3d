# Izzy e gatos do jogo (Izzy_V4 e Cat_V6) posados pra ilustracao da tela inicial. Usado por titulo_build.py e novelo_build.py.
import bpy, math, os
from mathutils import Vector, Matrix, Quaternion
ART = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
TEX = os.path.join(os.path.dirname(ART), "Assets", "Art")
V = Vector

def upd(): bpy.context.view_layer.update()

def load(blend, keep, actions=()):
    with bpy.data.libraries.load(blend) as (src, dst):
        dst.objects = [o for o in src.objects if o == "Rig" or o in keep]
        dst.actions = [a for a in src.actions if a in actions]
    rig = next(o for o in dst.objects if o.type == "ARMATURE"); mesh = next(o for o in dst.objects if o.type == "MESH")
    for o in dst.objects: bpy.context.scene.collection.objects.link(o)
    rig.hide_render = True
    return rig, mesh, {a.name.split(".")[0]: a for a in dst.actions}

def place(rig, loc, yaw=0, scale=1.0):
    rig.matrix_world = Matrix.Translation(loc) @ Matrix.Rotation(math.radians(yaw), 4, "Z") @ Matrix.Diagonal((*(scale if isinstance(scale, tuple) else (scale,) * 3), 1)); upd()

class Poser:
    """Posa por direcao (no espaco da armadura, frente = -Y): cada osso aponta pra onde se manda, com a menor torcao."""
    def __init__(s, rig):
        s.rig = rig
        for b in rig.pose.bones: b.rotation_mode = "QUATERNION"
    def b(s, n): return s.rig.pose.bones[n]
    def head(s, n): return s.b(n).head.copy()
    def turn(s, n, q):
        pb = s.b(n); m = pb.matrix.copy(); h = m.translation.copy()
        pb.matrix = Matrix.Translation(h) @ q.to_matrix().to_4x4() @ Matrix.Translation(-h) @ m; upd()
    def aim(s, n, d): pb = s.b(n); s.turn(n, (pb.tail - pb.head).normalized().rotation_difference(V(d).normalized()))
    def rot(s, n, axis, deg): s.turn(n, Quaternion(V(axis), math.radians(deg)))
    def move(s, n, d): pb = s.b(n); m = pb.matrix.copy(); m.translation += V(d); pb.matrix = m; upd()
    def limb(s, a, b, goal, pole):
        """Dois ossos ate goal (ponta de b), cotovelo ou joelho virado pro pole."""
        pa, pb = s.b(a), s.b(b); h = pa.head.copy(); la, lb = pa.length, pb.length; g = V(goal) - h; d = min(g.length, (la + lb) * .999); g.normalize()
        x = (la * la - lb * lb + d * d) / (2 * d); y = math.sqrt(max(0, la * la - x * x)); p = V(pole); p = (p - g * p.dot(g)).normalized()
        knee = h + g * x + p * y; s.aim(a, knee - h); s.aim(b, h + g * d - pb.head)

def cabelo_liso(img):
    """As manchas pintadas do cabelo, feitas pra camera de longe, viram rachadura de perto: aqui ficam quase sumidas."""
    import numpy as np
    a = np.empty(len(img.pixels), np.float32); img.pixels.foreach_get(a); a = a.reshape(-1, 4); c = a[:, :3]; v = c.max(1); d = v - c.min(1); hue = (c[:, 1] - c[:, 2]) / np.maximum(d, 1e-5)
    k = (c.argmax(1) == 0) & (np.abs(hue) < .16) & (v < .66) & (d / np.maximum(v, 1e-5) > .55); a[k, :3] *= (1 + .8 * (np.percentile(v[k], 70) / np.maximum(v[k], .05) - 1))[:, None]; img.pixels.foreach_set(a.ravel()); img.pack()

def material(ob, tex_dir, name, kind):
    """Mesma pintura do jogo, fosca; a trama do tecido, o fio do cabelo e a pelagem entram so como relevo fino."""
    for i, slot in enumerate(ob.material_slots):
        src = slot.material; face = src and "Rosto" in src.name; whisk = src and "Bigode" in src.name
        m = bpy.data.materials.new(f"{name}_{i}"); m.use_nodes = True; n, l = m.node_tree.nodes, m.node_tree.links; bs = n["Principled BSDF"]
        bs.inputs["Roughness"].default_value = .82; bs.inputs["Specular IOR Level"].default_value = .18; slot.material = m
        if whisk: bs.inputs["Base Color"].default_value = (.92, .88, .8, 1); continue
        t = n.new("ShaderNodeTexImage"); t.image = bpy.data.images.load(os.path.join(tex_dir, f"{name}_Albedo.png"), check_existing=True); novo = kind == "gente" and not t.image.packed_file; novo and cabelo_liso(t.image); l.new(t.outputs[0], bs.inputs["Base Color"])
        if face: continue
        # relevo: ondas finas do pano (casaco, cachecol, calca) ou da pelagem; intensidade baixa de proposito
        co = n.new("ShaderNodeTexCoord"); bump = n.new("ShaderNodeBump"); bump.inputs["Distance"].default_value = .004; bump.inputs["Strength"].default_value = .35 if kind == "gente" else .5
        if kind == "gente":
            hsv = n.new("ShaderNodeSeparateColor"); hsv.mode = "HSV"; l.new(t.outputs[0], hsv.inputs[0])
            tr = n.new("ShaderNodeTexWave"); tr.inputs["Scale"].default_value = 95; tr.bands_direction = "DIAGONAL"; tr.inputs["Distortion"].default_value = .6
            tr2 = n.new("ShaderNodeTexWave"); tr2.inputs["Scale"].default_value = 95; tr2.bands_direction = "Z"; tr2.inputs["Distortion"].default_value = .6
            mx = n.new("ShaderNodeMath"); mx.operation = "MULTIPLY"
            for w, k in ((tr, 0), (tr2, 1)): l.new(co.outputs["UV" if False else "Object"], w.inputs[0]); l.new(w.outputs["Fac"], mx.inputs[k])
            hue = n.new("ShaderNodeMath"); hue.operation = "COMPARE"; hue.inputs[1].default_value = .115; hue.inputs[2].default_value = .035; l.new(hsv.outputs[0], hue.inputs[0])
            only = n.new("ShaderNodeMath"); only.operation = "MULTIPLY"; l.new(mx.outputs[0], only.inputs[0]); l.new(hue.outputs[0], only.inputs[1]); l.new(only.outputs[0], bump.inputs["Height"])
        else:
            ns = n.new("ShaderNodeTexNoise"); mp = n.new("ShaderNodeMapping"); mp.inputs["Scale"].default_value = (90, 90, 22); ns.inputs["Detail"].default_value = 3; ns.inputs["Scale"].default_value = 1
            l.new(co.outputs["Object"], mp.inputs[0]); l.new(mp.outputs[0], ns.inputs[0]); l.new(ns.outputs[0], bump.inputs["Height"])
        l.new(bump.outputs[0], bs.inputs["Normal"])
    for p in ob.data.polygons: p.use_smooth = True
    s = ob.modifiers.new("Liso", "SUBSURF"); s.levels = 1; s.render_levels = 1

def cat(name, clip, frame, loc, yaw, scale=1.0):
    rig, mesh, acts = load(os.path.join(ART, "PrototypeV6", f"Cat_V6_{name}.blend"), [f"{name}_Malha"], [clip])
    rig.animation_data_create(); rig.animation_data.action = acts[clip]
    if hasattr(rig.animation_data, "action_slot") and rig.animation_data.action_slot is None and acts[clip].slots: rig.animation_data.action_slot = acts[clip].slots[0]
    material(mesh, os.path.join(TEX, "Cats", "Textures"), name, "gato"); place(rig, loc, yaw, scale)
    bpy.context.scene.frame_set(frame); q = {b.name: (b.location.copy(), (b.rotation_quaternion if b.rotation_mode == "QUATERNION" else b.rotation_euler.to_quaternion()).copy(), b.scale.copy()) for b in rig.pose.bones}
    rig.animation_data.action = None     # a pose do quadro fica gravada e pode ser ajustada osso a osso
    for b in rig.pose.bones: b.rotation_mode = "QUATERNION"; b.location, b.rotation_quaternion, b.scale = q[b.name]
    upd(); return rig, mesh, Poser(rig)

def face(mesh, **keys):
    for k, v in keys.items(): mesh.data.shape_keys.key_blocks[k].value = v

def izzy_sentada(loc, yaw, seat, hand_goal=None, look=(0, 0)):
    """Sentada num degrau de altura seat: mao direita no gato (hand_goal, mundo), esquerda no joelho."""
    rig, mesh, _ = load(os.path.join(ART, "Izzy_V4.blend"), ["Izzy_LOD0"]); material(mesh, os.path.join(TEX, "V4", "Izzy", "Textures"), "Izzy", "gente"); place(rig, loc, yaw)
    p = Poser(rig); inv = rig.matrix_world.inverted()
    p.move("root", (0, 0, seat + .048 - .629))
    p.rot("DEF-hips", (1, 0, 0), 6)
    for s, k in (("L", 1), ("R", -1)):
        p.aim(f"DEF-thigh.{s}", (.12 * k, -1, -.12 if s == "L" else -.06)); p.aim(f"DEF-shin.{s}", (.04 * k, .06 if s == "L" else -.10, -1)); p.aim(f"DEF-foot.{s}", (.18 * k, -.136, -.072))
    # saia do casaco: a frente deita nas coxas, os lados caem, atras apoia no degrau
    # (os 12 gomos saem do meio do quadril: gomo 3 = frente, 9 = costas)
    for i in range(12):
        t = math.radians(-180 + 30 * i); x, y = math.cos(t), math.sin(t)
        if i in (2, 3, 4): g = (x * .34, -.30, .045)
        elif i in (1, 5): g = (x * .24, -.20, -.01)
        else: g = (x * .25, y * .20 + .02, -.045)
        k = V(g).length / (p.b(f"Skirt_{i}").length + .03); p.aim(f"Skirt_{i}", g); p.b(f"Skirt_{i}").scale = (1, k, 1); upd(); p.aim(f"Skirt_{i}_tip", V(g) + V((0, 0, -.12)))
    # tronco inclinado pro gato, cabeca olhando pra ele
    p.rot("DEF-spine.001", (1, 0, 0), 7); p.rot("DEF-spine.002", (1, 0, 0), 8); p.rot("DEF-spine.002", (0, 1, 0), -5); p.rot("DEF-spine.003", (0, 0, 1), -10)
    p.rot("DEF-neck", (0, 0, 1), look[0] * .4); p.rot("DEF-head", (0, 0, 1), look[0] * .6); p.rot("DEF-head", (1, 0, 0), look[1])
    kn = p.b("DEF-shin.L").head.copy()
    p.limb("DEF-upper_arm.L", "DEF-forearm.L", kn + V((-.03, .06, .115)), (1, .5, -.4)); p.aim("DEF-hand.L", (-.35, -1, -.25)); palm(p, "L", (0, 0, -1))
    if hand_goal is not None:
        g = inv @ V(hand_goal); p.limb("DEF-upper_arm.R", "DEF-forearm.R", g, (-.7, .5, -.6)); d = (g - p.head("DEF-forearm.R")).normalized(); p.aim("DEF-hand.R", V((d.x, d.y, 0)).normalized() + V((0, 0, -.45))); palm(p, "R", (0, 0, -1))
    for s in "LR":
        for f, k in (("index", 14), ("middle", 18), ("ring", 22), ("pinky", 26)):
            for j in (1, 2, 3): curl(p, f"DEF-f_{f}.0{j}.{s}", s, k)
    face(mesh, OlhosFelizes=.0, Semicerrar=.25, BocaSorriso=1.0, BochechaCima=.6, SobrCima=.35)
    return rig, mesh, p

def palm(p, s, want):
    """Gira a mao no proprio eixo ate a palma olhar pra want (em repouso, dedos pra fora, palma = +Z do osso do indicador)."""
    h = p.b(f"DEF-hand.{s}"); ax = (h.tail - h.head).normalized(); cur = p.b(f"DEF-f_index.01.{s}").matrix.to_3x3().col[2]; w = V(want)
    a = (cur - ax * cur.dot(ax)).normalized(); b = (w - ax * w.dot(ax)).normalized(); p.turn(f"DEF-hand.{s}", a.rotation_difference(b))

def curl(p, n, s, deg):
    pb = p.b(n); d = (pb.tail - pb.head).normalized(); pl = pb.matrix.to_3x3().col[2]; ax = d.cross(pl).normalized(); p.turn(n, Quaternion(ax, math.radians(deg)))
