# Izzy v4: o que é e quanto custa

Aguardando aprovação de arte. A v3 continua inteira em `Assets/Art/V3/Izzy/`; para voltar, troque
`ModelPath` em `Assets/Editor/IzzyAnimSetup.cs` e rode os três menus abaixo.

- Fonte editável: `Art/Izzy_V4.blend` (coleções `Izzy_Rig`, `Izzy_LOD0..2`), gerada por `Art/izzy_v4_build.py`.
- Depois de exportar, no Unity: `Whiskers/Setup Izzy v4`, `Whiskers/Setup Animacoes Izzy`, `Whiskers/Build Greybox Rua`.
- Rosto: `IzzyFace` (9 expressões, piscada, fala, olhar). Mãos: `HandPoses` (9 poses) e `IzzyHands` (alcance, pega, gestos).
- Pés, freada e virada: `IzzyBody`. Passadas assadas na velocidade do jogo: `Assets/Editor/IzzyGaits.cs`
  (mudou `walkSpeed`/`runSpeed`/`crouchSpeed` em `Izzy.cs`? mude lá também; `IzzyModelTest` confere 1,4 / 3 / 5,5 m/s).

## Movimento, cabelo e caixa (23/12/2026)

- Raiz no chão: `cc.center.y = height / 2 + skinWidth`. Sem isso ela anda 8 cm acima do chão. O banco (`Sentar`, `Sentada`, `Levantar`) conta com isso.
- Agachada: feita em `IzzyGaits.Low` (não usa mais a biblioteca). Só ela e o banco: menu `Whiskers/Assar Agachada e Banco Izzy`.
- Virada: `Izzy.turnTime` 0,08 s, `turnSpeed` 600 graus/s. Com o destino nas costas ela freia, gira e só então arranca.
- Cabelo (`GreyboxBuilder.TuneHair`): simulado em relação à raiz da mecha, em passos fixos de 60 Hz. stiffness 0,13, tipStiffness 0,6,
  damping 0,36, air 0,08, fullLength 0,3, limites 28/45 graus, maxSpeed 3, thickness 0,02.
- Caixa de transporte = mochila: vestida, vai presa rígida no osso das costas (`PlaceSocket` 0, 0,50, -0,41), no lugar da mochila de couro.
  Esta tem osso próprio (`Mochila`, com o chaveiro) que o `Carrier` encolhe enquanto a caixa está vestida. O cabelo pousa no topo (`Carrier.Volume`).
- Gato na caixa: a cabeça é mais larga que a caixa, então o aro desce das costas até a altura da porta e nada cruza a frente (`CarrierShapeTest`).
  A caixa é 6 cm mais funda pra fora; o clipe `Boxed` enrola o rabo de lado e as molas do pelo param lá dentro (`CatPartner.SetBoxed`).
- Carinho: `IzzyHands.Touch` deita a palma na superfície que `CatBody.Fur` informa (raio 0,128 medido nos 7 modelos). A mão chega por cima, vai da testa à nuca e o punho fica um pouco erguido.
  Medido: mão entra no máximo 0,8 cm no gato confiante (era 6,6); manga roça a orelha do lado dela por até 2 cm.
- S vira a Izzy para a câmera; não existe andar de costas.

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
