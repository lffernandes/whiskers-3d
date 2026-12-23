# Izzy v4: o que é e quanto custa

Aguardando aprovação de arte. A v3 continua inteira em `Assets/Art/V3/Izzy/`; para voltar, troque
`ModelPath` em `Assets/Editor/IzzyAnimSetup.cs` e rode os três menus abaixo.

- Fonte editável: `Art/Izzy_V4.blend` (coleções `Izzy_Rig`, `Izzy_LOD0..2`), gerada por `Art/izzy_v4_build.py`.
- Depois de exportar, no Unity: `Whiskers/Setup Izzy v4`, `Whiskers/Setup Animacoes Izzy`, `Whiskers/Build Greybox Rua`.
- Rosto: `IzzyFace` (9 expressões, piscada, fala, olhar). Mãos: `HandPoses` (9 poses) e `IzzyHands` (alcance, pega, gestos).
- Pés, freada e virada: `IzzyBody`. Passadas assadas na velocidade do jogo: `Assets/Editor/IzzyGaits.cs`
  (mudou `walkSpeed`/`runSpeed`/`crouchSpeed` em `Izzy.cs`? mude lá também; `IzzyModelTest` confere 1,4 / 3 / 5,5 m/s).

## LODs (plataformas: PC, Switch 1 e Switch 2)

| | LOD0 (close) | LOD1 (jogo) | LOD2 (longe) |
|---|---|---|---|
| Triângulos | 25.704 | 16.378 | 7.914 |
| Troca, altura na tela (PC / perfil Mobile) | acima de 27% / 55% | acima de 7% / 15% | abaixo |

Nos três: 114 ossos, 17 shape keys, até 4 influências por vértice (média 1,45), 2 materiais, 1 textura 2048 compartilhada.

## Custo medido por personagem (Editor, notebook RTX 4050, 30 cópias, ms)

| | v3 | LOD0 | LOD1 | LOD2 |
|---|---|---|---|---|
| Triângulos desenhados (todos os passes) | 276 mil | 128 mil | 82 mil | 40 mil |
| Perfil PC: CPU / render / GPU | 0,15 / 0,22 / 0,19 | 0,10 / 0,12 / 0,07 | 0,10 / 0,11 / 0,08 | 0,08 / 0,07 / 0,05 |
| Perfil Mobile: CPU / render / GPU | 0,08 / 0,13 / 0,12 | 0,10 / 0,12 / 0,06 | 0,08 / 0,10 / 0,05 | 0,09 / 0,08 / 0,04 |

Scripts por quadro (só a Izzy): cabelo 0,069 ms, saia 0,062 ms, mãos 0,006 ms, pés 0,002 ms, rosto 0,001 ms, sem lixo de memória.

Não medido: nenhum Switch. O perfil Mobile é só a aproximação mais próxima que existe no projeto.
