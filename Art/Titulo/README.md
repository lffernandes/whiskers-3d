# Tela inicial e carregamento

A Izzy com os quatro gatos que são dela, na porta de casa: Theo no chão, Gael no colo, Heitor no degrau e Graveto no peitoril. Mel e Fumaça ficam de fora de propósito.
Usa os modelos do jogo (Izzy V4 e gatos V6). Cores, marcas e coleiras seguem `docs/referencias/coleira-e-marca.png`.

Só nesta tela, a pedido do dono do projeto, há pelo e cabelo fio a fio e luz de cinema. O jogo continua com a regra de `docs/identidade-visual.md`; olhos e proporções não mudam nem aqui.

| Arquivo | Papel |
|---|---|
| `vida.py` | Coreografia: 30 s em ciclo fechado, 720 quadros, um ritmo por personagem |
| `cena.py` | Onde cada um fica e no que se apoia |
| `vivos.py` | Porte, respiração, pelo, cabelo e pele |
| `elenco.py`, `cenario.py` | Pose sentada da Izzy; casa, jardim e rua |
| `titulo_build.py` | Monta `Titulo.blend` (luz, câmera) e renderiza |
| `contatos.py` | Mede patas, mãos e apoios no ciclo inteiro; termina com erro se algo passar do limite |
| `prova.py` | Vistas rápidas das poses, sem render |
| `filme.py` | Junta fundo e recortes em `ciclo.mp4` e `capa.png` |
| `novelo_build.py`, `pintura.py` | Gatinho do carregamento (`Novelo.blend`) e véu atrás do menu |
| `tela_anterior/` | Código e estilo da tela anterior, guardados até a nova ser aprovada |

Refazer tudo (Blender 5.3, a partir desta pasta). Só o miolo onde há movimento é renderizado a cada quadro; o fundo é um só.

```
blender -b --factory-startup -P titulo_build.py -- montar
blender -b Titulo.blend -P contatos.py
blender -b Titulo.blend -P titulo_build.py -- render ../../Builds/titulo/fundo largura=2560 amostras=64 quadros=1
blender -b Titulo.blend -P titulo_build.py -- render ../../Builds/titulo/q largura=2560 amostras=32 quadros=1-720 recorte=movel
python filme.py ../../Builds/titulo ../../Assets/UI/Resources/Titulo
```

O render leva cerca de 1 h numa RTX 4050 com dois processos (ímpares num, pares no outro). Parou no meio? Rode de novo: quadro pronto é pulado.
Gatinho: `blender -b --factory-startup -P novelo_build.py -- <gatinho>` e `blender -b --factory-startup -P pintura.py -- <gatinho> ../../Assets/UI/Resources/Titulo`.
Depois, na Unity: `Whiskers > Build Tela Inicial`.

Mudou a composição? Atualize `MOVEL` (`titulo_build.py`), o canto em `filme.py`, `TitleArt.Fit` e o `LoadingTest`.
