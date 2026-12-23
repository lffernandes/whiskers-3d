# Arte animada da tela inicial de Whiskers: Izzy, Theo, Gael, Heitor e Graveto na porta de casa.
#   blender -b --factory-startup -P titulo_build.py -- montar                      grava Titulo.blend com tudo animado (720 quadros, 24 por segundo)
#   blender -b Titulo.blend -P titulo_build.py -- render <saida> [largura=2560] [amostras=48] [quadros=1,2,5-9] [recorte=x0,x1,y0,y1]
# Quadro 7:4; o miolo tem tudo o que nao pode ser cortado (TitleArt.Fit). Cycles, placa RTX.
import bpy, sys, os, math; HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE)
a = sys.argv[sys.argv.index("--") + 1:]; opt = dict(x.split("=") for x in a if "=" in x); MOVEL = (.420, .985, .035, .765)      # x0, x1, y0, y1 (de baixo): tudo o que se mexe

def montar():
    import numpy as np
    import cenario, cena, vida; from cenario import build, tube, ball_yarn, rgb; from mathutils import Vector as V, Matrix
    bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene; C = cena.elenco(); tab = vida.record(cena.atores(C)); print("gravado", {k: round(C[k].off, 3) for k in C}); H, at = cenario.HOUSE, cena.at
    cena.pelagem(C, float(opt.get("pelo", 1))); vida.write(tab); K = build(); per = bpy.data.collections["perto"]
    for o in list(sc.collection.objects): sc.collection.objects.unlink(o); per.objects.link(o)
    ball_yarn("Novelo", .085, K["red"], Matrix.Translation(at(-.52, -1.40, .085)))
    tube("Fio_chao", [at(*p) for p in ((-.56, -1.47, .02), (-.70, -1.62, .008), (-.95, -1.60, .008), (-1.05, -1.42, .008), (-.88, -1.34, .008), (-.80, -1.52, .008), (-1.1, -1.75, .008), (-1.5, -1.62, .008), (-2.0, -1.78, .008), (-2.9, -1.45, .008))], .0068, K["red"], None)
    w = bpy.data.worlds.new("Mundo"); sc.world = w; w.use_nodes = True; bg = w.node_tree.nodes["Background"]; bg.inputs[0].default_value = rgb("#c3b2da"); bg.inputs[1].default_value = .72
    def light(n, t, e, c, loc, to, **k):
        d = bpy.data.lights.new(n, t); d.energy = e; d.color = rgb(c)[:3]; [setattr(d, q, v) for q, v in k.items()]; o = bpy.data.objects.new(n, d); sc.collection.objects.link(o); o.location = loc; o.rotation_mode = "QUATERNION"; o.rotation_quaternion = (V(to) - V(loc)).to_track_quat("-Z", "Y"); return o
    light("Sol", "SUN", 4.0, "#ffd3a0", (0, 0, 0), (.80, .62, -.50), angle=math.radians(2.2)); light("Rebate", "AREA", 120, "#ffe2c4", (1.0, -6.5, 2.4), (.3, -.6, .7), size=4)
    light("Contorno", "AREA", 26, "#cfd8ff", at(2.7, -1.0, 2.35), at(.7, -.7, .55), size=.9)      # separa o pelo escuro do fundo
    p = light("Luz_janela", "AREA", 14, "#ffb765", (0, 0, 0), (0, 0, -1), size=.8); p.rotation_mode = "XYZ"; p.matrix_world = H @ Matrix.Translation((1.45, .35, 1.5)) @ Matrix.Rotation(math.pi / 2, 4, "X")
    cd = bpy.data.cameras.new("Camera"); cam = bpy.data.objects.new("Camera", cd); sc.collection.objects.link(cam); sc.camera = cam; cam.location = (-.60, -8.6, 1.55); tgt = V((-.42, -.7, 1.0)); cam.rotation_mode = "QUATERNION"; cam.rotation_quaternion = (tgt - cam.location).to_track_quat("-Z", "Y")
    cd.sensor_width = 36; cd.lens = 36 * (tgt - cam.location).length / 4.95; cd.dof.use_dof = True; cd.dof.focus_distance = (at(0, -.75, .8) - cam.location).length; cd.dof.aperture_fstop = 3.2
    sc.frame_start, sc.frame_end = 1, vida.N; sc.render.fps = vida.FPS; cena.vivos.soltos(320); sc.frame_set(1); bpy.ops.file.pack_all(); bpy.context.preferences.filepaths.save_version = 0; bpy.ops.wm.save_as_mainfile(filepath=os.path.join(HERE, opt.get("arquivo", "Titulo.blend")), compress=True)

def ajustes(wid, spp):
    sc = bpy.context.scene; r = sc.render; r.engine = "CYCLES"; cy = sc.cycles; pr = bpy.context.preferences.addons["cycles"].preferences; pr.compute_device_type = "OPTIX"; pr.get_devices(); [setattr(d, "use", d.type == "OPTIX") for d in pr.devices]; cy.device = "GPU"
    cy.samples = spp; cy.use_adaptive_sampling = True; cy.adaptive_threshold = .02; cy.use_denoising = True; cy.denoiser = "OPENIMAGEDENOISE"; cy.denoising_use_gpu = True; cy.max_bounces = 6; cy.diffuse_bounces = 3; cy.transmission_bounces = 6; cy.sample_clamp_indirect = 4; cy.seed = 0; r.resolution_x = wid; r.resolution_y = round(wid * 4 / 7) // 2 * 2; r.resolution_percentage = 100; r.use_persistent_data = True; r.hair_type = "STRIP"
    vs = sc.view_settings; vs.view_transform = "Khronos PBR Neutral"; vs.exposure = -.3; r.image_settings.file_format = "PNG"; r.image_settings.color_mode = "RGB"
    for o in bpy.data.objects:      # a prova desligava o que so serve pra vista rapida
        if o.name.startswith("Apoio_"): o.hide_render = True

def quadros(s): return [f for p in s.split(",") for f in (range(int(p.split("-")[0]), int(p.split("-")[1]) + 1) if "-" in p else [int(p)])]
if a[0] == "montar": montar()
else:
    import time; ajustes(int(opt.get("largura", 2560)), int(opt.get("amostras", 48))); r = bpy.context.scene.render
    if "recorte" in opt: r.use_border = r.use_crop_to_border = True; r.border_min_x, r.border_max_x, r.border_min_y, r.border_max_y = MOVEL if opt["recorte"] == "movel" else map(float, opt["recorte"].split(","))
    for f in quadros(opt.get("quadros", "1")):
        out = f"{os.path.abspath(a[1])}_{f:04d}.png"
        if os.path.exists(out): continue      # parou no meio? continua de onde estava
        t0 = time.time(); bpy.context.scene.frame_set(f); r.filepath = out[:-4] + ".parcial.png"; bpy.ops.render.render(write_still=True); os.replace(r.filepath, out); print(f"QUADRO {f} {time.time() - t0:.1f}s", flush=True)
