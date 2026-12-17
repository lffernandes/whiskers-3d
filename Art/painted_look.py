# Acabamento pintado dos personagens (Izzy e gatos): entra no material ANTES do bake, entao fica
# gravado no albedo. Tudo em escala que le na camera alta do jogo (personagem ~40 px de altura):
# luz pintada (topo claro, baixo escuro), pinceladas em 3 tons, fios/mechas com traco escuro
# entre eles e dobras de tecido. O toon da Unity faz a luz real por cima.


def _ramp(N, L, fac, stops, interp="EASE"):
    r = N.new("ShaderNodeValToRGB")
    r.color_ramp.interpolation = interp
    el = r.color_ramp.elements
    for i, (pos, v) in enumerate(stops):
        e = el[i] if i < 2 else el.new(pos)
        e.position = pos
        e.color = (v, v, v, 1)
    L.new(fac, r.inputs["Fac"])
    return r.outputs["Color"]


def _mul(N, L, a, b):
    m = N.new("ShaderNodeMix")
    m.data_type = "RGBA"
    m.blend_type = "MULTIPLY"
    m.inputs["Factor"].default_value = 1.0
    L.new(a, m.inputs[6])
    L.new(b, m.inputs[7])
    return m.outputs[2]


def _mapped(N, L, tc, scale, offset=0.0):
    m = N.new("ShaderNodeMapping")
    m.inputs["Scale"].default_value = scale
    m.inputs["Location"].default_value = (offset, offset * 0.7, offset * 1.3)
    L.new(tc.outputs["Object"], m.inputs["Vector"])
    return m.outputs["Vector"]


def light(N, L, color, k=1.0):
    """Luz pintada pela normal: o que olha pro ceu clareia, o que olha pro chao escurece."""
    geo = N.new("ShaderNodeNewGeometry")
    sep = N.new("ShaderNodeSeparateXYZ")
    L.new(geo.outputs["Normal"], sep.inputs["Vector"])
    mr = N.new("ShaderNodeMapRange")
    mr.inputs["From Min"].default_value = -1.0
    L.new(sep.outputs["Z"], mr.inputs["Value"])
    lit = _ramp(N, L, mr.outputs["Result"], [(0.0, 1 - 0.22 * k), (0.42, 1 - 0.07 * k), (0.72, 1 + 0.02 * k), (1.0, 1 + 0.09 * k)])
    return _mul(N, L, color, lit)


def strokes(N, L, tc, color, scale, amount=0.06, offset=0.0):
    """Pinceladas: ruido esticado na direcao do pincel, em 3 tons chapados (degrau, nao gradiente)."""
    n = N.new("ShaderNodeTexNoise")
    n.inputs["Scale"].default_value = 1.0
    n.inputs["Detail"].default_value = 1.5
    L.new(_mapped(N, L, tc, scale, offset), n.inputs["Vector"])
    r = _ramp(N, L, n.outputs["Fac"], [(0.0, 1 - amount), (0.43, 1.0), (0.6, 1 + amount)], "CONSTANT")
    return _mul(N, L, color, r)


def strands(N, L, tc, color, scale, dark=0.8, offset=0.0, width=0.06, spread=1.0):
    """Fios/mechas: ruido bem esticado na direcao do pelo; as linhas de mesmo valor viram traco
    escuro fino (separacao entre mechas) e os lados ganham um tom claro/escuro de pincel."""
    n = N.new("ShaderNodeTexNoise")
    n.inputs["Scale"].default_value = 1.0
    n.inputs["Detail"].default_value = 1.0
    L.new(_mapped(N, L, tc, scale, offset), n.inputs["Vector"])
    lo, hi = 1 - 0.05 * spread, 1 + 0.03 * spread
    r = _ramp(N, L, n.outputs["Fac"], [(0.0, lo), (0.5 - width, hi), (0.5, dark), (0.5 + width, hi), (1.0, 2 - hi)])
    return _mul(N, L, color, r)


def folds(N, L, tc, color, scale=7.0, crease=0.84):
    """Dobras de tecido caindo na vertical: vinco escuro estreito, lado de cima levemente claro."""
    w = N.new("ShaderNodeTexWave")
    w.bands_direction = "X"
    w.inputs["Scale"].default_value = scale
    w.inputs["Distortion"].default_value = 3.0
    w.inputs["Detail"].default_value = 1.5
    L.new(_mapped(N, L, tc, (1, 1, 0.35)), w.inputs["Vector"])
    r = _ramp(N, L, w.outputs["Fac"], [(0.0, crease), (0.12, 0.97), (0.55, 1.0), (0.9, 1.04)])
    return _mul(N, L, color, r)
