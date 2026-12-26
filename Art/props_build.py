# Objetos das interacoes da Izzy com os gatos: caixa de transporte aberta, brinquedos, pote de comida e estojo de cuidado.
# blender --background --factory-startup --python Art/props_build.py -- <pasta de saida> [previa.png]
# Frente = -y (vira +z na Unity). A cor vem do NOME do material: GreyboxBuilder.Props.cs troca pelo toon de mesmo nome.
import bpy, math, sys, os
from mathutils import Vector

out, *rest = sys.argv[sys.argv.index("--") + 1:]
COLORS = {"Caixa": "#8FB4D6", "CaixaCreme": "#F1E2C9", "CaixaForro": "#E9A0BA", "Couro": "#7A4A32", "Metal": "#F2C14E", "Novelo": "#C9402F", "NoveloFio": "#E2664F", "NoveloChave": "#E8B53A",
          "Feltro": "#A9A3B8", "FeltroRosa": "#E9A0BA", "Olho": "#2E1C1A", "Bambu": "#C99A5E", "Pena": "#6FB3A8", "PenaClara": "#F6D25C", "Pote": "#C9674A", "Racao": "#8A5633",
          "Pate": "#D98F7A", "Branco": "#FBF3E6", "Cruz": "#C9674A", "Gaze": "#FFFFFF"}
bpy.ops.wm.read_factory_settings(use_empty=True)

def mat(name):
    m = bpy.data.materials.get(name)
    if m is None:
        m = bpy.data.materials.new(name); m.use_nodes = True
        c = [int(COLORS[name][i:i + 2], 16) / 255 for i in (1, 3, 5)]
        m.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (*[x ** 2.2 for x in c], 1); m.node_tree.nodes["Principled BSDF"].inputs["Roughness"].default_value = .8
    return m
def done(m, bevel=0.0, smooth=True):
    o = bpy.context.object; o.data.materials.append(mat(m))
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    if bevel: b = o.modifiers.new("b", "BEVEL"); b.width = bevel; b.segments = 3; bpy.ops.object.modifier_apply(modifier="b")
    if smooth: bpy.ops.object.shade_smooth_by_angle(angle=math.radians(50))
    return o
def box(loc, size, m, bevel=.012, rot=(0, 0, 0)):
    bpy.ops.mesh.primitive_cube_add(size=1, location=loc, rotation=rot); bpy.context.object.scale = size; return done(m, min(bevel, min(size) * .45))
def ball(loc, r, m, rot=(0, 0, 0), seg=20):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=seg, ring_count=seg // 2, location=loc, rotation=rot); bpy.context.object.scale = r if isinstance(r, tuple) else (r,) * 3; return done(m)
def tube(pts, r, m, closed=False, tip=None, straight=False):
    c = bpy.data.curves.new("t", "CURVE"); c.dimensions = "3D"; c.bevel_depth = r; c.bevel_resolution = 3; c.use_fill_caps = True
    s = c.splines.new("BEZIER"); s.bezier_points.add(len(pts) - 1); s.use_cyclic_u = closed
    for i, (p, q) in enumerate(zip(s.bezier_points, pts)):
        p.co = q; p.handle_left_type = p.handle_right_type = "VECTOR" if straight else "AUTO"
        if tip is not None: p.radius = 1 + (tip - 1) * i / (len(pts) - 1)
    c.resolution_u = 5; o = bpy.data.objects.new("t", c); bpy.context.collection.objects.link(o)
    bpy.ops.object.select_all(action="DESELECT"); o.select_set(True); bpy.context.view_layer.objects.active = o; bpy.ops.object.convert(target="MESH"); return done(m)
def ring(loc, R, r, m, rot=(0, 0, 0)):
    bpy.ops.mesh.primitive_torus_add(major_radius=R, minor_radius=r, major_segments=28, minor_segments=8, location=loc, rotation=rot); return done(m)
def join(name, parts, origin=(0, 0, 0)):
    bpy.ops.object.select_all(action="DESELECT")
    for p in parts: p.select_set(True)
    bpy.context.view_layer.objects.active = parts[0]
    if len(parts) > 1: bpy.ops.object.join()
    o = bpy.context.object; o.name = name
    bpy.context.scene.cursor.location = origin; bpy.ops.object.origin_set(type="ORIGIN_CURSOR"); return o

# ---- caixa de transporte: bandeja funda e costas altas; o aro desce pros lados ate a porta. Na frente nada passa da altura
# da porta: a cabeca do gato (mais larga que a caixa) fica pra fora sem cruzar barra nenhuma.
W, H, F, B = .46, .42, -.28, .22       # F = frente (porta), B = costas (encosta na Izzy)
M, L, X = (F + B) / 2, B - F, W / 2 - .02
p = [box((0, M, .035), (W, L, .07), "Caixa", .03), box((0, M, .078), (W - .07, L - .07, .025), "CaixaForro", .012), box((0, B - .02, .20), (W, .035, .34), "Caixa", .016)]
for s in (-1, 1):
    p += [box((s * X, M, .125), (.035, L, .15), "Caixa", .016), tube([(s * X, B - .035, .06), (s * X, B - .035, H)], .013, "CaixaCreme"),
          box((s * (W / 2 + .004), .04, .125), (.012, .034, .165), "Couro", .004), box((s * (W / 2 + .010), .04, .150), (.010, .044, .034), "Metal", .004)]   # cinta com fivela
    x = s * (W / 2 + .001)          # patinha da marca nas laterais
    p += [ball((x, -.03, .115), (.006, .030, .024), "CaixaCreme")] + [ball((x, y - .03, z), (.006, .011, .014), "CaixaCreme") for y, z in ((-.030, .147), (-.010, .158), (.012, .158), (.032, .147))]
side = [(F + .035, .06), (F + .035, .225), (F + .065, .255), (B - .20, .275), (B - .11, .385), (B - .07, H)]
p += [tube([(-X, y, z) for y, z in side] + [(-X + .06, B - .02, H), (X - .06, B - .02, H)] + [(X, y, z) for y, z in reversed(side)], .014, "CaixaCreme", straight=True)]
p += [box((0, B + .008, .20), (.30, .030, .32), "Couro", .014)]   # costas acolchoadas: e uma mochila, encosta na Izzy
p += [box((0, F - .012, .045), (.24, .03, .05), "Couro", .012), ball((W / 2 + .035, -.13, .035), .040, "NoveloChave"), tube([(W / 2 + .004, -.13, .13), (W / 2 + .030, -.13, .07)], .005, "Metal")]
corpo = join("Caixa_Corpo", p)
dw = W - .08; y = F + .02           # porta: grade baixa, na altura do peito do gato
hx = -dw / 2
g = [tube([(-dw / 2, y, .085), (dw / 2, y, .085), (dw / 2, y, .225), (-dw / 2, y, .225)], .012, "CaixaCreme", True, straight=True)]
g += [tube([(x, y, .085), (x, y, .225)], .007, "CaixaCreme") for x in (-.12, -.06, 0, .06, .12)] + [ball((dw / 2 - .012, y - .015, .155), .017, "Metal")]
porta = join("Caixa_Porta", g, (hx, y, .155)); porta.parent = corpo

# ---- brinquedos
R = .055
nov = join("Bolinha", [ball((0, 0, 0), R, "Novelo")] + [ring((0, 0, 0), R * .985, .006, "NoveloFio" if i % 2 else "Novelo", (a, b, 0)) for i, (a, b) in enumerate(((0, 0), (.35, .2), (.7, .1), (1.57, .3), (1.9, .6), (1.3, 1.0), (.2, 1.3), (2.3, 1.2)))]
           + [tube([(.0, -.05, -.02), (.05, -.07, -.045), (.10, -.05, -.05), (.13, -.075, -.05)], .005, "NoveloFio")])
rat = join("Ratinho", [ball((0, 0, 0), (.036, .060, .034), "Feltro"), ball((0, -.055, -.004), (.020, .024, .018), "Feltro"), ball((0, -.080, -.004), .006, "FeltroRosa")]
           + [ball((s * .024, -.034, .030), (.016, .006, .016), "FeltroRosa") for s in (-1, 1)] + [ball((s * .014, -.064, .010), .0045, "Olho", seg=10) for s in (-1, 1)] + [tube([(0, .055, -.01), (.02, .085, -.02), (-.01, .115, -.022), (.015, .15, -.02)], .005, "FeltroRosa", tip=.4)])
var = join("Varinha", [tube([(0, .10, 0), (0, -.15, .003), (0, -.50, .012)], .009, "Bambu", tip=.55), tube([(0, .10, 0), (0, -.02, 0)], .014, "Couro")])
def feather(m, a, l):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=12, ring_count=10, location=(math.sin(a) * l * .5, 0, -math.cos(a) * l * .5), rotation=(0, -a, 0)); o = bpy.context.object; o.scale = (.018, .005, l * .55); return done(m)
pena = join("Pena", [feather("Pena", -.45, .11), feather("PenaClara", 0, .13), feather("Pena", .45, .11), ball((0, 0, 0), .014, "Metal")])

# ---- comida
bpy.ops.mesh.primitive_cone_add(vertices=28, radius1=.095, radius2=.080, depth=.045, location=(0, 0, .0225)); cup = done("Pote", .008)
pote = join("Pote", [cup, ring((0, 0, .045), .076, .009, "Pote")])
rac = join("Comida_racao", [ball((0, 0, .040), (.066, .066, .020), "Racao")] + [ball((.045 * math.cos(i * 2.4) * (i % 3 + 1) / 3, .045 * math.sin(i * 2.4) * (i % 3 + 1) / 3, .057 - .004 * (i % 3)), (.011, .011, .007), "Racao", seg=10) for i in range(12)])
pat = join("Comida_sache", [ball((0, 0, .040), (.066, .066, .022), "Pate"), ball((.015, .01, .058), (.030, .024, .012), "Pate"), ball((-.025, -.01, .055), (.022, .024, .011), "Pate")])

# ---- cuidado
kit = join("Estojo", [box((0, 0, .055), (.17, .10, .11), "Branco", .022), box((0, -.052, .055), (.055, .008, .018), "Cruz", .003), box((0, -.052, .055), (.018, .008, .055), "Cruz", .003), tube([(-.04, 0, .108), (-.032, 0, .135), (.032, 0, .135), (.04, 0, .108)], .007, "Cruz")])
gaze = join("Gaze", [box((0, 0, 0), (.055, .045, .018), "Gaze", .008)])
fx = join("Faixa", [ring((0, 0, 0), .030, .010, "Gaze"), ring((0, 0, .013), .030, .009, "Gaze"), box((0, -.041, .006), (.016, .004, .016), "Cruz", .002)])

# ---- lanterna de mao: a palma fecha na origem, o vidro olha pra frente
lan = join("Lanterna", [tube([(0, .085, 0), (0, -.055, 0)], .0185, "NoveloChave", straight=True), ball((0, .084, 0), (.0185, .010, .0185), "Couro"), ring((0, .066, 0), .0185, .003, "Couro", (math.pi / 2, 0, 0)), ring((0, -.050, 0), .020, .004, "CaixaCreme", (math.pi / 2, 0, 0)),
    tube([(0, -.052, 0), (0, -.085, 0), (0, -.116, 0)], .021, "Cruz", tip=1.62), ring((0, -.116, 0), .033, .0045, "CaixaCreme", (math.pi / 2, 0, 0)), box((0, -.036, .0185), (.012, .022, .008), "Cruz", .003), ring((0, .100, -.004), .012, .0028, "Couro", (0, math.pi / 2, 0))])
bpy.ops.mesh.primitive_cylinder_add(vertices=28, radius=.031, depth=.004, location=(0, -.1185, 0), rotation=(math.pi / 2, 0, 0)); vid = done("Gaze"); vid.name = "Lanterna_Vidro"

SETS = {"Caixa": [corpo, porta], "Bolinha": [nov], "Ratinho": [rat], "Varinha": [var], "Pena": [pena], "Pote": [pote], "Comida_racao": [rac], "Comida_sache": [pat], "Estojo": [kit], "Gaze": [gaze], "Faixa": [fx], "Lanterna": [lan, vid]}
os.makedirs(out, exist_ok=True)
for name, objs in SETS.items():
    bpy.ops.object.select_all(action="DESELECT")
    for o in objs: o.select_set(True)
    bpy.ops.export_scene.fbx(filepath=os.path.join(out, name + ".fbx"), use_selection=True, object_types={"MESH"}, bake_anim=False, mesh_smooth_type="FACE", apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y", bake_space_transform=True)
print("[props]", {n: sum(len(o.data.polygons) for o in v) for n, v in SETS.items()})

if rest:
    x = 0
    for i, (n, objs) in enumerate(SETS.items()):
        if n != "Caixa": objs[0].location += Vector((-.75 + (i - 1) * .2, -.55, .06 if n in ("Bolinha", "Ratinho", "Varinha", "Gaze", "Faixa", "Lanterna") else (.14 if n == "Pena" else 0)))
    bpy.ops.mesh.primitive_plane_add(size=6); s = bpy.context.scene; s.world = bpy.data.worlds.new("w"); s.world.color = (.8, .8, .8)
    bpy.ops.object.light_add(type="SUN", rotation=(.7, .3, 0)); bpy.context.object.data.energy = 3
    bpy.ops.object.camera_add(location=(1.1, -2.2, 1.5)); c = bpy.context.object; c.rotation_euler = (Vector((0.05, -.3, .1)) - c.location).to_track_quat("-Z", "Y").to_euler(); c.data.lens = 48; s.camera = c
    s.render.engine = "BLENDER_EEVEE" if "BLENDER_EEVEE" in {i.identifier for i in bpy.types.RenderSettings.bl_rna.properties["engine"].enum_items} else "BLENDER_EEVEE_NEXT"
    s.render.resolution_x, s.render.resolution_y = 1100, 700; s.view_settings.view_transform = "Standard"; s.render.filepath = rest[0]; bpy.ops.render.render(write_still=True)
