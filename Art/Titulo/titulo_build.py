# Arte da tela inicial de Whiskers.
#   blender -b --factory-startup -P titulo_build.py -- <saida> [largura] [amostras] [camadas: tudo,longe,perto] [salvar]
# Quadro inteiro 21:9 de largura x 4:3 de altura; o miolo 16:9 (76% x 75%) tem tudo o que nao pode ser cortado.
import bpy, sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import cenario; from cenario import *; from elenco import *
a = sys.argv[sys.argv.index("--") + 1:]; OUT = a[0]; WID = int(a[1]) if len(a) > 1 else 1024; SPP = int(a[2]) if len(a) > 2 else 48; LAYERS = a[3].split(",") if len(a) > 3 else ["tudo"]
bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene; 
def base():      # so o degrau e o chao, pra conferir poses depressa
    for c in ("perto", "longe"): k = bpy.data.collections.new(c); sc.collection.children.link(k)
    m = pm("x", ["#d8c2a4", "#e5d2b8"], 4, 0); box("d", (0, -.33, .155), (1.8, .72, .31), m); box("c", (0, 0, -.05), (9, 9, .1), m); box("w", (0, .3, 1), (9, .1, 2), m); return dict(red=m)
K = base() if "pose" in a else build(); H = HOUSE; YAW = -14
def at(x, y, z=0): return H @ V((x, y, z))
# Theo recebe carinho; Graveto (o mais apegado) se esfrega na perna; Gael e o novelo; Heitor, timido, observa da janela
theo = cat("Theo", "Pet", 30, at(-.46, -.80), YAW + 40); tm = theo[0].matrix_world; h = tm @ theo[2].b("head").tail
def topo(c, p):      # alto do corpo do gato na vertical de p
    e = c[1].evaluated_get(bpy.context.evaluated_depsgraph_get()); i = e.matrix_world.inverted(); hit, q, _, _ = e.ray_cast(i @ V((p.x, p.y, 3)), i.to_3x3() @ V((0, 0, -1))); assert hit; return e.matrix_world @ q
seat = at(.05, -.52); away = V((seat.x - h.x, seat.y - h.y, 0)).normalized(); t = topo(theo, h + away * .03); print("TOPO", h, t)
izzy = izzy_sentada(seat, YAW, .31, hand_goal=t + away * .085 + V((0, 0, .040)), look=(-14, 2))
graveto = cat("Graveto", "Pet", 30, at(.52, -.76), YAW - 58); gael = cat("Gael", "BatToy", 20, at(1.22, -1.42), YAW - 62); heitor = cat("Heitor", "Sit", 20, at(1.30, -.16, .991), YAW - 30)
if "pose" in a:
    for o in bpy.data.objects:
        for md in o.modifiers:
            if md.type == "SUBSURF": md.show_render = False
for o in list(sc.collection.objects): sc.collection.objects.unlink(o); bpy.data.collections["perto"].objects.link(o)
nv = at(.80, -1.62, .10); ball_yarn("Novelo", .10, K["red"], Matrix.Translation(nv))
tube("Fio_chao", [at(*p) for p in ((.76, -1.70, .02), (.55, -1.84, .008), (.25, -1.86, .008), (.10, -1.68, .008), (.28, -1.56, .008), (.38, -1.74, .008), (.10, -2.0, .008), (-.35, -1.96, .008), (-.75, -1.62, .008), (-1.15, -1.55, .008), (-1.55, -1.85, .008), (-2.1, -1.75, .008), (-2.9, -1.45, .008))], .0075, K["red"], None)
if "pose" in a:      # conferencia rapida do elenco, sem luz de cena
    sc.render.engine = "BLENDER_WORKBENCH"; sh = sc.display.shading; sh.light = "STUDIO"; sh.color_type = "TEXTURE"; sh.show_shadows = True; sc.view_settings.view_transform = "Standard"; sc.render.resolution_x = sc.render.resolution_y = 900
    cam = bpy.data.objects.new("c", bpy.data.cameras.new("c")); sc.collection.objects.link(cam); sc.camera = cam; cam.data.lens = 75; cam.rotation_mode = "QUATERNION"
    for i, (c, d, k) in enumerate((((-.18, -.8, .55), (-.05, -1, .12), 3.0), ((-.35, -.8, .5), (.8, -.75, .5), 2.2), ((-.1, -.8, .5), (-.35, -.8, 1.3), 2.6), ((-.42, -.8, .45), (-.5, -1, .25), 1.4))): d = V(d).normalized(); cam.location = V(c) + d * k; cam.rotation_quaternion = (-d).to_track_quat("-Z", "Y"); sc.render.filepath = f"{OUT}{i}.png"; bpy.ops.render.render(write_still=True)
    sys.exit()
# luz: sol baixo da esquerda, ceu lilas nas sombras
w = bpy.data.worlds.new("Mundo"); sc.world = w; w.use_nodes = True; bg = w.node_tree.nodes["Background"]; bg.inputs[0].default_value = rgb("#c3b2da"); bg.inputs[1].default_value = .62
def light(n, t, e, c, **k): d = bpy.data.lights.new(n, t); d.energy = e; d.color = rgb(c)[:3]; o = bpy.data.objects.new(n, d); sc.collection.objects.link(o); [setattr(d, q, v) for q, v in k.items()]; return o
s = light("Sol", "SUN", 5.0, "#ffc27a", angle=math.radians(1.6)); s.rotation_mode = "QUATERNION"; s.rotation_quaternion = V((.80, .62, -.44)).to_track_quat("-Z", "Y")
f = light("Rebate", "AREA", 95, "#ffdcb8", size=4); f.location = (1.2, -6.5, 2.2); f.rotation_mode = "QUATERNION"; f.rotation_quaternion = (V((.3, -.6, .8)) - f.location).to_track_quat("-Z", "Y")
p = light("Luz_janela", "AREA", 14, "#ffb765", size=.8); p.matrix_world = H @ Matrix.Translation((1.45, .35, 1.5)) @ Matrix.Rotation(math.pi / 2, 4, "X")
# camera
cd = bpy.data.cameras.new("Camera"); cam = bpy.data.objects.new("Camera", cd); sc.collection.objects.link(cam); sc.camera = cam; cam.location = (-.60, -8.6, 1.55); tgt = V((-.42, -.7, 1.0)); cam.rotation_mode = "QUATERNION"; cam.rotation_quaternion = (tgt - cam.location).to_track_quat("-Z", "Y")
cd.sensor_width = 36; cd.lens = 36 * (tgt - cam.location).length / 4.95; cd.dof.use_dof = True; cd.dof.focus_distance = (at(0, -.8, .8) - cam.location).length; cd.dof.aperture_fstop = 1.1
r = sc.render; r.engine = "CYCLES"; cy = sc.cycles; pr = bpy.context.preferences.addons["cycles"].preferences; pr.compute_device_type = "OPTIX"; pr.get_devices(); [setattr(d, "use", d.type == "OPTIX") for d in pr.devices]; cy.device = "GPU"
cy.samples = SPP; cy.use_denoising = True; cy.denoiser = "OPENIMAGEDENOISE"; cy.max_bounces = 6; cy.sample_clamp_indirect = 4; r.resolution_x = WID; r.resolution_y = round(WID * 4 / 7); r.use_persistent_data = True
vs = sc.view_settings; vs.view_transform = "Khronos PBR Neutral"; vs.exposure = -.3
if "salvar" in a:
    bpy.ops.file.pack_all(); bpy.ops.wm.save_as_mainfile(filepath=os.path.join(os.path.dirname(os.path.abspath(__file__)), "Titulo.blend"))
# Detalhes vivos: recortes do mesmo quadro, em ciclo fechado. So o carinho e os dois rabos se mexem.
VIVO = {"carinho": (.415, .565, .125, .385), "gael": (.800, .870, .115, .325), "heitor": (.770, .895, .495, .720)}; NF = 12
if "vivo" in a:
    P0 = [(b, b.matrix_basis.copy()) for c in (theo, izzy, gael, heitor) for b in c[0].pose.bones]; r.film_transparent = True; r.image_settings.color_mode = "RGBA"; r.use_border = r.use_crop_to_border = True
    for o in bpy.data.collections["longe"].objects: o.visible_camera = False
    i3 = izzy[0].matrix_world.to_3x3().inverted(); wrist = izzy[2].b("DEF-forearm.R").tail.copy()
    for f in range(NF):
        for b, m in P0: b.matrix_basis = m
        upd(); t = 2 * math.pi * f / NF; s_ = math.sin(t)
        for c, amp in ((gael, 5), (heitor, 6)):
            for j in range(1, 5): c[2].rot(f"Tail_{j}", (0, 0, 1) if c is heitor else (1, 0, 0), amp * (.5 + .25 * j) * math.sin(t - .5 * j))
        theo[2].rot("head", (0, 1, 0), 3.0 * s_); theo[2].rot("head", (1, 0, 0), 1.6 * math.cos(t) - 1.6)
        # a mao acompanha a cabeca: vai e volta pelo pelo
        hand = izzy[2].b("DEF-hand.R").matrix.to_3x3(); izzy[2].limb("DEF-upper_arm.R", "DEF-forearm.R", wrist + i3 @ (away * (.014 * s_) + V((0, 0, .004 * math.cos(t) - .004))), (-.7, .5, -.6)); pb = izzy[2].b("DEF-hand.R"); m = hand.to_4x4(); m.translation = pb.head; pb.matrix = m; upd()
        for n, (x0, x1, y0, y1) in VIVO.items(): r.border_min_x, r.border_max_x, r.border_min_y, r.border_max_y = x0, x1, y0, y1; r.filepath = f"{OUT}_{n}_{f:02d}.png"; bpy.ops.render.render(write_still=True)
    sys.exit()
crop = next((x for x in a if x.startswith("recorte=")), None)
if crop: r.use_border = r.use_crop_to_border = True; r.border_min_x, r.border_max_x, r.border_min_y, r.border_max_y = map(float, crop[8:].split(","))
for ly in LAYERS:
    r.film_transparent = ly == "perto"; r.image_settings.file_format = "PNG"; r.image_settings.color_mode = "RGBA" if ly == "perto" else "RGB"
    for c in ("perto", "longe"): bpy.context.view_layer.layer_collection.children[c].exclude = False
    if ly == "longe": bpy.context.view_layer.layer_collection.children["perto"].exclude = True
    for o in bpy.data.collections["longe"].objects: o.visible_camera = ly != "perto"
    r.filepath = f"{OUT}_{ly}.png"; bpy.ops.render.render(write_still=True)
    if "vistas" in a:
        for vt, lk, ex in (("Standard", "None", -.55), ("Khronos PBR Neutral", "None", -.35), ("AgX", "AgX - Punchy", .1)): vs.view_transform = vt; vs.look = lk; vs.exposure = ex; bpy.data.images["Render Result"].save_render(f"{OUT}_{vt.split()[0]}.png", scene=sc)
