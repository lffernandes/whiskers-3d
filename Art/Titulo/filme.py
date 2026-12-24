# Junta o fundo parado e os 720 recortes no ciclo de 30 s que o jogo toca, mais a capa (primeiro quadro).
#   python filme.py <pasta dos renders> <Assets/UI/Resources/Titulo>      pasta: fundo_0001.png e q_0001.png ... q_0720.png
import subprocess, sys, os
R, OUT = sys.argv[1:3]; N, FPS = 720, 24; X, Y = 1075, 344      # canto do recorte MOVEL (titulo_build.py) em 2560 x 1462
falta = [f for f in range(1, N + 1) if not os.path.exists(f"{R}/q_{f:04d}.png")]
if falta: sys.exit(f"faltam {len(falta)} quadros, o primeiro e {falta[0]}")
def ff(*a): subprocess.run(["ffmpeg", "-y", "-v", "error", *a], check=True)
# hqdn3d: tira o chiado do pelo entre um quadro e outro
# borda esfumada de 24 pontos: a emenda com o fundo nao aparece
cola = f"[1:v]format=gbrap,geq=r='r(X,Y)':g='g(X,Y)':b='b(X,Y)':a='255*clip(min(min(X,W-1-X),min(Y,H-1-Y))/24,0,1)'[q];[0:v][q]overlay={X}:{Y}:format=gbrp:shortest=1"
ff("-i", f"{R}/fundo_0001.png", "-i", f"{R}/q_0001.png", "-filter_complex", cola + ",scale=2560:1464:flags=lanczos,format=rgb24", "-frames:v", "1", f"{OUT}/capa.png")  # altura multipla de 4: sem isso a Unity nao comprime
ff("-loop", "1", "-framerate", str(FPS), "-i", f"{R}/fundo_0001.png", "-framerate", str(FPS), "-i", f"{R}/q_%04d.png", "-filter_complex", cola + ",hqdn3d=0:0:3:3,scale=out_color_matrix=bt709:out_range=tv,format=yuv420p", "-frames:v", str(N),
   "-c:v", "libx264", "-preset", "slow", "-crf", "17", "-g", "48", "-bf", "0", "-profile:v", "high", "-colorspace", "bt709", "-color_primaries", "bt709", "-color_trc", "bt709", "-color_range", "tv", "-movflags", "+faststart", f"{OUT}/ciclo.mp4")
