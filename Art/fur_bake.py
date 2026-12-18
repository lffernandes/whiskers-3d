# Pelo assado (gatos v2): fios curtos de verdade (malha fina) crescem do corpo no sentido do pelo, pegam a
# cor da textura ja assada na raiz, escurecem na raiz e clareiam na ponta. Depois o Cycles assa (selected
# to active) o que se ve de fora pra dentro na textura do gato. No jogo e so uma imagem: custo zero.
import bpy, math
import numpy as np
from mathutils import Vector


def grow(cat, base_img, flow_fn, length, count=26000, seed=1, radius=0.0011):
    """Cria o objeto de fios. flow_fn(p, n) -> direcao do pelo (Vector) no ponto p com normal n.
    Atributo de ponto "FurOK" (0/1) no gato tira olho, nariz, coleira etc."""
    me = cat.data
    me.calc_loop_triangles()
    uvl = me.uv_layers.active.data
    okv = None
    if me.attributes.get("FurOK"):
        okv = np.empty(len(me.vertices), np.float32)
        me.attributes["FurOK"].data.foreach_get("value", okv)
    W, H = base_img.size
    px = np.empty(W * H * 4, np.float32)
    base_img.pixels.foreach_get(px)
    px = px.reshape(H, W, 4)
    tris = [t for t in me.loop_triangles if okv is None or okv[list(t.vertices)].min() > 0.5]
    areas = np.array([t.area for t in tris])
    cdf = np.cumsum(areas); cdf /= cdf[-1]
    rng = np.random.default_rng(seed)
    picks = np.searchsorted(cdf, rng.random(count))
    verts, faces, cols = [], [], []
    for idx in picks:
        t = tris[idx]
        a, b = rng.random(2)
        if a + b > 1:
            a, b = 1 - a, 1 - b
        v0, v1, v2 = (me.vertices[i].co for i in t.vertices)
        p = v0 + (v1 - v0) * a + (v2 - v0) * b
        l0, l1, l2 = (uvl[li].uv for li in t.loops)
        q = l0 + (l1 - l0) * a + (l2 - l0) * b
        c = px[min(max(int(q.y * H), 0), H - 1), min(max(int(q.x * W), 0), W - 1), :3]
        n = Vector(t.normal)
        f = flow_fn(p, n)
        f = f - n * f.dot(n)
        if f.length < 1e-4:
            f = n.orthogonal()
        d = (n * 0.4 + f.normalized()).normalized()
        L = length * (0.6 + 0.8 * rng.random())
        side = d.cross(n)
        if side.length < 1e-4:
            side = d.orthogonal()
        side.normalize()
        up = side.cross(d).normalized()
        bi = len(verts)
        for k in range(3):
            tk = k / 3
            ck = p + d * L * tk - n * (0.0005 if k == 0 else 0.0)   # raiz um pouco pra dentro: sem fresta
            r = radius * (1 - tk * 0.7)
            for j in range(3):
                ang = 2 * math.pi * j / 3
                verts.append(ck + side * math.cos(ang) * r + up * math.sin(ang) * r)
                cols.append(c * (0.62 + 0.45 * tk))
        verts.append(p + d * L)
        cols.append(np.minimum(c * 1.12, 1.0))
        for k in range(2):
            for j in range(3):
                a0, a1 = bi + k * 3 + j, bi + k * 3 + (j + 1) % 3
                faces.append((a0, a1, a1 + 3, a0 + 3))
        for j in range(3):
            faces.append((bi + 6 + j, bi + 6 + (j + 1) % 3, bi + 9))
    mw = cat.matrix_world
    fm = bpy.data.meshes.new("Pelo_fios")
    fm.from_pydata([mw @ v for v in verts], [], faces)
    arr = np.asarray(cols, np.float32)
    ca = fm.color_attributes.new("FurCol", "FLOAT_COLOR", "POINT")
    ca.data.foreach_set("color", np.hstack([arr, np.ones((len(arr), 1), np.float32)]).ravel())
    fo = bpy.data.objects.new("Pelo_fios", fm)
    bpy.context.scene.collection.objects.link(fo)
    m = bpy.data.materials.new("FurCol")
    b = m.node_tree.nodes.get("Principled BSDF")
    vc = m.node_tree.nodes.new("ShaderNodeVertexColor"); vc.layer_name = "FurCol"
    m.node_tree.links.new(vc.outputs["Color"], b.inputs["Base Color"])
    fm.materials.append(m)
    return fo


def bake(cat, fur, base_img, out_path, res, extrusion=0.022):
    """Assa a cor vista de fora (fios + corpo por baixo) na textura do gato e salva em out_path."""
    scene = bpy.context.scene
    scene.render.engine = "CYCLES"
    scene.cycles.device = "CPU"
    scene.cycles.samples = 8
    body = cat.copy(); body.data = cat.data.copy()
    scene.collection.objects.link(body)
    mb = bpy.data.materials.new("Base_sob_o_pelo")
    b = mb.node_tree.nodes.get("Principled BSDF")
    ti = mb.node_tree.nodes.new("ShaderNodeTexImage"); ti.image = base_img
    mb.node_tree.links.new(ti.outputs["Color"], b.inputs["Base Color"])
    body.data.materials.clear(); body.data.materials.append(mb)
    big = res * 2   # supersample: fio fino sem serrilhado
    img = bpy.data.images.new("fur_bake", big, big)
    added = []
    for m in cat.data.materials:
        node = m.node_tree.nodes.new("ShaderNodeTexImage"); node.image = img
        m.node_tree.nodes.active = node
        added.append((m, node))
    bpy.ops.object.select_all(action="DESELECT")
    fur.select_set(True); body.select_set(True); cat.select_set(True)
    bpy.context.view_layer.objects.active = cat
    bk = scene.render.bake
    bk.margin = big // 64
    bk.margin_type = "EXTEND"
    bpy.ops.object.bake(type="DIFFUSE", pass_filter={"COLOR"}, use_selected_to_active=True,
                        cage_extrusion=extrusion, max_ray_distance=extrusion * 2.5)
    img.scale(res, res)
    img.filepath_raw = out_path
    img.file_format = "PNG"
    img.save()
    for m, node in added:
        m.node_tree.nodes.remove(node)
    bpy.data.objects.remove(body)
    return img
