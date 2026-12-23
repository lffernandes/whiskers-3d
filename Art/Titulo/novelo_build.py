# Gatinho e novelo da tela de carregamento (a Mel do jogo, em proporcao de filhote).
#   blender -b --factory-startup -P novelo_build.py -- <pasta de saida> [prova]
# Sai: gato_NN.png (32 quadros em ciclo fechado), pata_NN.png (so as patas que passam na frente do novelo) e novelo.png.
import bpy, sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from cenario import *; from elenco import *
a = sys.argv[sys.argv.index("--") + 1:]; OUT = a[0]; PROVA = "prova" in a; NF = 32; TS = 1
bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene
for c in ("perto", "longe"): k = bpy.data.collections.new(c); sc.collection.children.link(k)
rig, mesh, P = cat("Mel", "Idle", 10, (0, 0, 0), 0); hm = [b for b in rig.pose.bones]
for b in hm: b.matrix_basis.identity()
upd()
BASE = [(b, b.matrix_basis.copy()) for b in hm]
def pose(t):
    s, c = math.sin(t), math.cos(t); pulse = lambda at, w: max(0, math.cos((t - at))) ** w
    for b, m in BASE: b.matrix_basis = m
    upd()
    bat = pulse(.9, 6); bat2 = pulse(2.1, 8); hug = pulse(4.3, 3)
    # deitado de lado: frente pra direita, barriga pra camera; no abraco ele rola um pouco mais de costas
    el = math.radians(6 + 20 * hug + 5 * s); fw = V((1, -.12 + .05 * c, .06)).normalized(); bl = V((0, -math.cos(el), math.sin(el))); bl = (bl - fw * bl.dot(fw)).normalized(); y, z = -fw, -bl; x = y.cross(z)
    M = Matrix((x, y, z)).transposed().to_4x4(); M.translation = V((-.08, 0, .105)) - M @ V((0, 0, .21)); rig.matrix_world = M; upd(); w2a = M.to_3x3().inverted()
    P.rot("spine", (1, 0, 0), 8 + 8 * hug); P.rot("chest", (1, 0, 0), 8 + 8 * hug)
    # cabeca: rosto pra camera e pro novelo, coroa pra cima e pra direita
    f = V((.26 + .10 * s, -.95, -.02 - .16 * hug + .08 * c)).normalized(); u = V((.30 + .12 * math.sin(t - .5), .1, .90)); u = (u - f * u.dot(f)).normalized(); y, z = -f, u; R = Matrix((y.cross(z), y, z)).transposed()
    pb = P.b("head"); h = pb.head.copy(); m = (w2a @ R @ pb.bone.matrix_local.to_3x3()).to_4x4(); pb.matrix = Matrix.Translation(h) @ m @ Matrix.Scale(1.16, 4); upd()
    go = lambda n, d: P.aim(n, w2a @ V(d))
    # pata de cima: descansa por cima do novelo, levanta e da a patada; a de baixo segura por baixo
    go("front_upper.R", (.80, -.95, -.38 + .80 * bat)); go("front_lower.R", (.74 - .1 * hug, -.72, -.22 + .85 * bat)); go("front_paw.R", (.62, -.5, -.55 + 1.0 * bat))
    go("front_upper.L", (.72, -.62, -.18)); go("front_lower.L", (.86, -.45, -.10 + .35 * bat2)); go("front_paw.L", (.9, -.35, .15 + .5 * bat2))
    for k, side in ((1, "L"), (-1, "R")):
        q = hug * (.6 + .4 * math.sin(4 * t + k)); o = -.10 * k
        go(f"back_upper.{side}", (.55 + .4 * q, -.75, o + .05)); go(f"back_lower.{side}", (-.45 + 1.0 * q, -.75, o - .1)); go(f"back_paw.{side}", (.55 + .3 * q, -.6, o))
    for j in range(1, 5): P.rot(f"Tail_{j}", (1, 0, 0), -14); P.rot(f"Tail_{j}", (0, 0, 1), TS * (22 + 9 * math.sin(t * 2 - j * .6))); 
    e = 1 - .9 * max(0, math.cos(t - 5.4)) ** 60; P.b("eye.L").scale = P.b("eye.R").scale = (1, e, 1)
    upd()
w = bpy.data.worlds.new("Mundo"); sc.world = w; w.use_nodes = True; bg = w.node_tree.nodes["Background"]; bg.inputs[0].default_value = rgb("#e6d3e2"); bg.inputs[1].default_value = .8
def light(n, t, e, c, **k): d = bpy.data.lights.new(n, t); d.energy = e; d.color = rgb(c)[:3]; o = bpy.data.objects.new(n, d); sc.collection.objects.link(o); [setattr(d, q, v) for q, v in k.items()]; return o
s = light("Sol", "SUN", 3.2, "#ffd9a8", angle=.35); s.rotation_mode = "QUATERNION"; s.rotation_quaternion = V((.55, .55, -.75)).to_track_quat("-Z", "Y")
cd = bpy.data.cameras.new("C"); cam = bpy.data.objects.new("C", cd); sc.collection.objects.link(cam); sc.camera = cam; tgt = V((-.03, 0, .165)); d = V((0, -1, .42)).normalized(); cam.location = tgt + d * 4; cam.rotation_mode = "QUATERNION"; cam.rotation_quaternion = (-d).to_track_quat("-Z", "Y"); cd.lens = 36 * 4 / .90
bpy.ops.mesh.primitive_plane_add(size=6); chao = bpy.context.object; chao.is_shadow_catcher = True
r = sc.render; r.film_transparent = True; r.image_settings.file_format = "PNG"; r.image_settings.color_mode = "RGBA"; r.resolution_x, r.resolution_y = 448, 384
sc.view_settings.view_transform = "Khronos PBR Neutral"
BOLA = V((.190, -.255, .078)); novelo = ball_yarn("Novelo", .078, fio_mat(), Matrix.Translation(BOLA), th=.0075)
if PROVA: 
    r.engine = "BLENDER_WORKBENCH"; sh = sc.display.shading; sh.light = "STUDIO"; sh.color_type = "TEXTURE"; sc.view_settings.view_transform = "Standard"; r.film_transparent = False; chao.hide_render = True; mesh.modifiers["Liso"].show_render = False
    for f in range(0, NF, 4): pose(2 * math.pi * f / NF); r.filepath = f"{OUT}/prova_{f:02d}.png"; bpy.ops.render.render(write_still=True)
    sys.exit()

r.engine = "CYCLES"; cy = sc.cycles; pr = bpy.context.preferences.addons["cycles"].preferences; pr.compute_device_type = "OPTIX"; pr.get_devices(); [setattr(d, "use", d.type == "OPTIX") for d in pr.devices]; cy.device = "GPU"
cy.samples = 64; cy.use_denoising = True; cy.denoiser = "OPENIMAGEDENOISE"; cy.max_bounces = 4; r.use_persistent_data = True; sc.view_settings.exposure = -.12
# a pata de cima vira uma camada propria, que passa na frente do novelo desenhado pelo jogo
g = mesh.vertex_groups.new(name="pata"); ids = {mesh.vertex_groups[n].index for n in ("front_lower.R", "front_paw.R")}
g.add([v.index for v in mesh.data.vertices if sum(q.weight for q in v.groups if q.group in ids) > .5], 1, "REPLACE")
pata = mesh.copy(); bpy.data.collections["perto"].objects.link(pata)
def mask(o, inv): m = o.modifiers.new("so", "MASK"); m.vertex_group = "pata"; m.invert_vertex_group = inv; o.modifiers.move(len(o.modifiers) - 1, 0); return m
mask(pata, False); furo = mask(mesh, True)
for o in novelo: o.visible_camera = False
for nome in ("gato", "pata"):
    p_ = nome == "pata"; pata.hide_render = not p_; furo.show_render = p_; mesh.is_holdout = p_; chao.hide_render = p_
    for f in range(NF): pose(2 * math.pi * f / NF); r.filepath = f"{OUT}/{nome}_{f:02d}.png"; bpy.ops.render.render(write_still=True)
pose(0); mesh.hide_render = pata.hide_render = chao.hide_render = True; r.resolution_percentage = 200
for o in novelo: o.visible_camera = True
r.filepath = f"{OUT}/novelo.png"; bpy.ops.render.render(write_still=True)
bpy.ops.file.pack_all(); bpy.ops.wm.save_as_mainfile(filepath=os.path.join(os.path.dirname(os.path.abspath(__file__)), "Novelo.blend"))
