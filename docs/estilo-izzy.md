# Whiskers 3D — folha de estilo: Izzy

Fonte da verdade visual da Izzy. Imagem: `referencias/izzy-referencia.png`
(folha com frente, lado, costas, 3/4, três expressões e escala com gato).
Os números abaixo vêm do projeto atual (`Art/izzy_v4_build.py`, a V4 em uso; cabelo aprovado em 25/12/2026, corpo ainda sem aprovação registrada) — a imagem
segue o projeto, não o contrário. Se imagem e número divergirem, vale o número.

## Quem ela é

Mulher adulta, ~30 anos, pele clara. Referência real: Ana Izabel — traços
reconhecíveis em versão estilizada (cabelo vermelho escuro, franja de lado,
olho claro, sorriso suave), sem virar retrato realista. Protagonista que
percorre cidade e floresta resgatando gatinhos, fotografa, posta no Whiskbook
e entrega aos tutores (GDD).

## Proporções (não mudar — esqueleto e animações dependem delas)

- Altura total: **1,70 m com cabelo** (`HEIGHT = 1.70`).
- Proporção **chibi cozy**: cabeça grande redonda, diâmetro ≈ **0,40 m**
  (raios 0,20 × 0,19 × 0,205), total ≈ 4 cabeças de altura.
- Tronco e membros curtos; mãos pequenas e redondas; formas macias e
  arredondadas em tudo, sem ângulo duro.
- Esqueleto: Universal Animation Library (Quaternius, CC0) remapeado pras
  proporções chibi; Humanoid na Unity. Não trocar o rig sem avisar.
- Rosto de adulta na cabeça chibi: sobrancelha definida, olho de ponto/oval
  preto simples (sem brilho de estúdio), nariz pequeno, sorriso torto,
  sardas chapadas, bochecha rosada.
  Nada de traço infantil além da proporção.

## Cabelo

- Vermelho escuro **#7E2530**, longo até ombros/costas (≈0,40 m atrás,
  ≈0,27 m nas laterais), pontas onduladas virando pra fora.
- Franja de lado em gomos gordinhos (4 tufos), volumes macios — nunca fios
  individuais modelados; fio só na textura pintada.
- Cabelo em blocos grandes facetados, cor chapada, fosco — sem faixa de
  brilho anime e sem fio individual.
- Presilha de flor amarela de um lado só. Mechas com ossos `Hair_*`
  (HairSpring) — movimento de cabelo faz parte do personagem.

## Paleta travada (hex do projeto)

| Parte | Cor |
|---|---|
| Pele | #F7D9C6 |
| Cabelo | #7E2530 |
| Casaco amarelo mostarda | ≈#EEA324 (amostrado da folha aprovada; calibrar no print) |
| Casaco escuro (barra, punho) | tom fechado do mesmo amarelo, sem virar marrom/caramelo |
| Cachecol | #C9463D |
| Calça | #5B4637 |
| Bota | #4A3226 |
| Cinto / aba da mochila | #5A3A2A |
| Mochila | #8A5A3C |
| Bochecha | #F2A7A0 |
| Boca | #B5585A |
| Metal (fivela, presilha) | #E2BE74 |
| Olho | #2B1E1E, ponto/oval simples, sem brilho |

Sombra lilás do shader toon por cima de tudo; luz quente/dourada.
Cor nova fora dessa paleta não entra sem aprovação.

## Roupa e acessórios (silhueta)

- Casaco **amarelo mostarda** em "A" de uma peça só: cintura marcada, busto suave, abre
  até perto do joelho, barra mais escura, dois botões, cinto com fivela
  dourada.
- Cachecol vermelho de tricô fofinho com uma ponta pendurada.
- Calça marrom, botinha marrom de cano curto.
- Mochilinha arredondada de couro marrom nas costas, aba mais escura e fecho
  dourado.
- Leitura de longe: cabeça grande + massa de cabelo vermelho + cachecol
  vermelho + casaco amarelo mostarda (cor favorita dela). Se um desses sumir, a silhueta quebrou.

## Textura

Execução indie real: cor chapada fosca, faceta visível, textura quase
zero. Nada de sarja/tricô/couro/fio de cabelo detalhados nem degradê de
render; no máximo pincelada irregular sutil.
Personagem protegida: sem ruído procedural de cenário, sem textura de
ambiente nela (`painted: false`).

## O que NÃO fazer

- Não deixar ela criança/adolescente no rosto (proporção chibi ≠ idade).
- Não escurecer a pele nem mudar a cor do cabelo.
- Não trocar a roupa por outra (jardineira, tênis colorido etc. foram
  descartados) sem aprovação.
- Não realismo, não brilho plástico, não olho de vidro, não outline exagerado.
- Não casaco caramelo/marrom: amarelo mostarda é a cor dela (identidade).
- Não mudar proporção/rig por conta própria — animações dependem disso.

## Traços de identidade (anti-IA, fechados 2026-12-18)

Ver `identidade-visual.md`. Na Izzy, obrigatórios e sempre do
mesmo lado: sardas no nariz/bochechas, sobrancelha esquerda um tiquinho mais
alta, sorriso torto, um gomo da franja caindo diferente, presilha de flor amarela só
de um lado, remendo no cotovelo costurado com linha vermelha visível, um
botão trocado mais escuro, nó do cachecol sempre do mesmo lado com a ponta
mais curta e um fiozinho vermelho solto. Textura fosca com pincelada
irregular; proibido brilho plástico e simetria perfeita.

## Folha vigente

`referencias/izzy-referencia.png` (casaco amarelo, olho de ponto). As
versões anteriores de olho grande/casaco caramelo estão aposentadas e não
devem ser usadas como referência.
