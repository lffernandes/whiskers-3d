# Telas do computador da casa da Izzy: codigo inventado e o modelo da Mel girando num editor 3D.
# blender --background Art/PrototypeV6/Cat_V6_Mel.blend --python Art/telas_build.py -- <pasta_temp>   renderiza os 8 angulos
# python Art/telas_build.py <pasta_temp>                                                 monta Assets/Art/Casa/Tela*.png
import sys, os, math
ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
if "--" in sys.argv:
    import bpy
    from mathutils import Vector
    out = sys.argv[sys.argv.index("--") + 1]; sc = bpy.context.scene
    ms = [o for o in bpy.data.objects if o.type == "MESH" and not o.hide_render]
    pts = [o.matrix_world @ Vector(c) for o in ms for c in o.bound_box]
    lo = Vector([min(p[i] for p in pts) for i in range(3)]); hi = Vector([max(p[i] for p in pts) for i in range(3)])
    mid = (lo + hi) / 2; size = (hi - lo).length
    cam = bpy.data.objects.new("telacam", bpy.data.cameras.new("telacam")); sc.collection.objects.link(cam); sc.camera = cam; cam.data.lens = 50
    sc.render.engine = "BLENDER_WORKBENCH"; sc.display.shading.light = "STUDIO"; sc.display.shading.color_type = "TEXTURE"; sc.display.shading.show_object_outline = True
    sc.render.film_transparent = True; sc.render.image_settings.file_format = "PNG"; sc.render.image_settings.color_mode = "RGBA"
    sc.render.resolution_x, sc.render.resolution_y, sc.render.resolution_percentage = 240, 240, 100
    for i in range(8):
        a = i * math.pi / 4
        cam.location = mid + Vector((math.cos(a), math.sin(a), 0.45)).normalized() * size * 1.9
        cam.rotation_mode = "QUATERNION"; cam.rotation_quaternion = (mid - cam.location).to_track_quat("-Z", "Y")
        sc.render.filepath = os.path.join(out, f"mel{i}.png"); bpy.ops.render.render(write_still=True)
else:
    import random
    from PIL import Image, ImageDraw
    tmp = sys.argv[1]; dst = os.path.join(ROOT, "Assets/Art/Casa"); random.seed(7)
    # codigo: barras coloridas, sem texto legivel; emenda no topo e na base pra rolar sem costura
    W, H, N = 256, 320, 32; im = Image.new("RGB", (W, H), "#2A2838"); d = ImageDraw.Draw(im); ind = 0
    cores = ["#E9A0BA", "#8FD0E8", "#F2D28A", "#A9D69B", "#D9D4E8", "#D9D4E8"]
    for i in range(N):
        y = i * H // N + 3; ind = max(0, min(4, ind + random.choice([-1, 0, 0, 1])))
        d.rectangle([6, y + 1, 11, y + 4], fill="#5E5A75")
        if random.random() < 0.12: continue
        x = 24 + ind * 14
        for _ in range(random.randint(1, 4)):
            w = random.randint(12, 46)
            if x + w > W - 14: break
            d.rounded_rectangle([x, y, x + w, y + 5], 2, fill=random.choice(cores)); x += w + 6
    im.save(os.path.join(dst, "TelaCodigo.png"))
    # editor: grade no chao, painel de lado, a gata no meio
    fw, fh = 256, 160; at = Image.new("RGB", (fw * 4, fh * 2))
    for i in range(8):
        f = Image.new("RGB", (fw, fh), "#4A5068"); d = ImageDraw.Draw(f)
        for k in range(-8, 9): d.line([100 + k * 9, 84, 100 + k * 34, fh], fill="#626A86")
        for y in (88, 95, 105, 120, 140): d.line([0, y, 206, y], fill="#626A86")
        cat = Image.open(os.path.join(tmp, f"mel{i}.png")).convert("RGBA").resize((150, 150), Image.LANCZOS); f.paste(cat, (26, 0), cat)
        d.rectangle([206, 0, fw, fh], fill="#2F3040"); d.rectangle([0, 0, fw, 9], fill="#2F3040")
        for k, c in enumerate(("#EEA324", "#E9A0BA", "#8FD0E8", "#A9D69B")):
            d.rounded_rectangle([212, 18 + k * 32, 250, 24 + k * 32], 2, fill="#8C88A6"); d.rounded_rectangle([212, 29 + k * 32, 226 + (k * 11 + 5) % 24, 35 + k * 32], 2, fill=c)
        for k in range(4): d.rounded_rectangle([6 + k * 24, 3, 22 + k * 24, 6], 1, fill="#8C88A6")
        at.paste(f, (i % 4 * fw, i // 4 * fh))
    at.save(os.path.join(dst, "TelaCena.png"))
