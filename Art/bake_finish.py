# Bake comum da Izzy e dos gatos: assa em 2x a resolucao final (supersample tira o serrilhado
# dos padroes procedurais), escurece as dobras com AO e estica a cor pra fora das ilhas de UV
# (sem isso os mipmaps misturam o fundo preto e sujam as costuras vistas de longe).
import bpy
import numpy as np

def bake_textures(obj, set_target, out_res, albedo_path, normal_path, ao_dist, ao_strength=0.4, device="CPU", flat=()):
    scene = bpy.context.scene
    if scene.world is None:
        scene.world = bpy.data.worlds.new("bake")
    scene.world.light_settings.distance = ao_dist   # alcance do AO em metros: so dobras proximas
    big = out_res * 2
    scene.render.engine = "CYCLES"
    scene.cycles.device = device
    bk = scene.render.bake
    bk.margin = big // 64           # 64 px em 4096: cobre ate o mip 6
    bk.margin_type = "EXTEND"
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj

    def bake(kind, samples, data=False, **kw):
        img = bpy.data.images.new(f"{obj.name}_{kind}", big, big, is_data=data)
        if data:
            img.colorspace_settings.name = "Non-Color"
        set_target(img)
        scene.cycles.samples = samples
        bpy.ops.object.bake(type=kind, **kw)
        return img

    albedo = bake("DIFFUSE", 4, pass_filter={"COLOR"})
    ao = bake("AO", 48, data=True)
    normal = bake("NORMAL", 4, data=True, normal_space="TANGENT") if normal_path else None

    # AO suave: so escurece dobras de verdade, sem sujar superficies abertas
    px = np.array(albedo.pixels[:], dtype=np.float32).reshape(-1, 4)
    occ = np.array(ao.pixels[:], dtype=np.float32).reshape(-1, 4)[:, :1]
    occ = np.clip((occ - 0.35) / 0.55, 0.0, 1.0)
    if flat:   # cor lisa de proposito (tracos do rosto): sem sombra de contato
        for m in obj.data.materials:
            b = m.node_tree.nodes["Principled BSDF"].inputs
            b["Emission Color"].default_value = (1, 1, 1, 1); b["Emission Strength"].default_value = 1.0 if m.name in flat else 0.0
        mask = bake("EMIT", 4, data=True)
        occ = np.maximum(occ, np.array(mask.pixels[:], dtype=np.float32).reshape(-1, 4)[:, :1])
        bpy.data.images.remove(mask)
    px[:, :3] *= 1.0 - ao_strength + ao_strength * occ
    albedo.pixels[:] = px.ravel()

    for img, path in ((albedo, albedo_path), (normal, normal_path)):
        if img is None: continue
        img.scale(out_res, out_res)
        img.filepath_raw = path
        img.file_format = "PNG"
        img.save()
    bpy.data.images.remove(ao)
    return albedo, normal
