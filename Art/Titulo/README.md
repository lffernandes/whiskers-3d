# Tela inicial e carregamento

Ilustração montada com os modelos do jogo (Izzy V4 e gatos V6), sem redesenhar ninguém. O detalhe fica na luz, nas plantas, no reboco, na madeira e na lã; olhos, cabelo e pelo seguem `docs/identidade-visual.md`.

| Arquivo | Papel |
|---|---|
| `elenco.py` | Pose da Izzy e dos gatos |
| `cenario.py` | Porta da casa amarela, jardim e rua |
| `titulo_build.py` | Luz, câmera, camadas e recortes vivos (`Titulo.blend`) |
| `novelo_build.py` | Gatinho do carregamento, 32 quadros em ciclo (`Novelo.blend`) |
| `pintura.py` | Pincelada, papel e montagem das folhas que o jogo lê |
| `fontes/` | Renders sem tratamento, em camadas |
| `capa_completa.png` | A ilustração inteira, 3584 x 2048 |
| `tela_anterior/` | Código e estilo da tela anterior, guardados até a nova ser aprovada |

Refazer tudo (Blender 5.3, a partir desta pasta):

```
blender -b --factory-startup -P titulo_build.py -- <renders>/t 3584 64 perto,longe salvar
blender -b --factory-startup -P titulo_build.py -- <renders>/t 3584 64 vivo vivo
blender -b --factory-startup -P novelo_build.py -- <gatinho>
blender -b --factory-startup -P pintura.py -- <renders> <gatinho> ../../Assets/UI/Resources/Titulo .
```

Conferir só poses, sem cenário: `-P titulo_build.py -- <saida> 900 1 tudo pose`. Do gatinho: acrescente `prova`.
Depois, na Unity: `Whiskers > Build Tela Inicial` (importação das imagens, cena e lista de cenas).

A Izzy e os gatos ocupam de 42% a 90% da largura e de 33% a 93% da altura. Mudou a composição? Atualize `TitleArt.Fit`, os recortes em `TitleArt.Alive` e o `LoadingTest`.
