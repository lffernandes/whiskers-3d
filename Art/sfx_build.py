# Sons curtos das interacoes, sintetizados (sem amostra de terceiros): python Art/sfx_build.py Assets/Audio/Resources/Sfx
# Precisa de numpy: use o python que vem no Blender.
import sys, os, wave
import numpy as np
SR = 44100; out = sys.argv[1]; os.makedirs(out, exist_ok=True); rng = np.random.default_rng(7)
def t(s): return np.arange(int(SR * s)) / SR
def low(x, hz, n=2):
    k = np.exp(-2 * np.pi * hz / SR)
    for _ in range(n):
        y = np.empty_like(x); a = 0.0
        for i, v in enumerate(x): a = v * (1 - k) + a * k; y[i] = a
        x = y
    return x
def noise(s): return rng.uniform(-1, 1, int(SR * s))
def save(name, x, peak=0.6):
    f = min(300, len(x) // 8); x = x / (np.abs(x).max() + 1e-9) * peak; x[:f] *= np.linspace(0, 1, f); x[-f:] *= np.linspace(1, 0, f)
    with wave.open(os.path.join(out, name + ".wav"), "wb") as w: w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes((x * 32767).astype("<i2").tobytes())
T = t(3.2)                                                           # ronrom: ar grave pulsando a 24 Hz, inspira e expira
purr = low(noise(3.2), 260) * (np.clip(np.sin(2 * np.pi * 24 * T), 0, 1) ** 2) * (0.7 + 0.3 * np.sin(2 * np.pi * 0.7 * T)) + 0.02 * np.sin(2 * np.pi * 48 * T) * np.clip(np.sin(2 * np.pi * 24 * T), 0, 1)
save("ronrom", purr * np.minimum(1, np.minimum(T / 0.4, (3.2 - T) / 0.7)), 0.5)
c = np.zeros(int(SR * 3.0))                                          # mastiga: estalinhos de racao em grupos
for i in range(9):
    for j in range(3):
        g = noise(0.028) * np.exp(-t(0.028) * 160); a = int(SR * (0.05 + i * 0.32 + j * 0.045 + rng.uniform(0, 0.015))); c[a:a + len(g)] += g * rng.uniform(0.4, 1)
save("mastiga", low(c, 3200, 1), 0.4)
save("patinha", low(noise(0.09), 700) * np.exp(-t(0.09) * 55), 0.6)  # toque macio
T = t(0.28); save("vento", (low(noise(0.28), 1500, 1) - low(np.zeros(len(T)) + noise(0.28), 300, 1)) * np.sin(np.pi * T / 0.28) ** 2, 0.4)
T = t(0.55); save("pano", low(noise(0.55), 2400, 1) * (0.35 + 0.65 * np.abs(np.sin(2 * np.pi * 2.7 * T))) * np.sin(np.pi * T / 0.55), 0.3)
T = t(0.12); save("trinco", (np.sin(2 * np.pi * 1900 * T) * np.exp(-T * 90) + 0.6 * np.roll(np.sin(2 * np.pi * 1300 * T) * np.exp(-T * 70), int(SR * .035))) + noise(0.12) * np.exp(-T * 200) * .5, 0.35)
print("[sfx]", os.listdir(out))
