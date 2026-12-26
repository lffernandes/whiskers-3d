# Whiskers 3D — identidade visual (documento mestre)

> Aprovado pelo Luiz em 2026-12-18. Este documento manda em tudo que é
> visual: personagem, gato, cenário, interface. Se outro doc ou prompt
> divergir dele, vale este. Imagens em `referencias/`.

## A frase

**Menina de cabelo vermelho e casaco amarelo, casa amarela, gatos de
coleira amarela com pingente de novelo vermelho.**

É o teste de qualquer print: de longe, sem logo, tem que ser Whiskers.

## As duas cores com papel

- **Amarelo mostarda = a Izzy.** Cor favorita dela. Casaco, casa, coleira
  dos gatos dela, presilha de flor, chaveiro de novelo na mochila. Onde tem
  amarelo, tem o cuidado dela.
- **Vermelho = o vínculo.** Cabelo, cachecol, fio de lã, pingente, coração,
  caminho até a casa do tutor, costura da foto no Whiskbook. Onde tem
  vermelho, tem ligação entre alguém e um gato.
- O resto é quente e desbotado: luz quente em cada período (manhã, tarde e
  noite, sem passar sozinhos), sombra lilás,
  parede caiada, terracota. Amarelo e vermelho não brigam porque cada um
  tem um papel — e nenhum dos dois aparece à toa.

## O fio vermelho

Tudo que importa é ligado por um fio vermelho: cabelo e cachecol da Izzy,
novelo do gato, linha costurando a foto polaroid no Whiskbook, caminho no
mapa até a casa do tutor, fio pintado na parede da casa dela terminando numa
patinha ao lado da porta.

Significado verificado (2026-12-18): positivo em toda cultura onde aparece
— destino/encontro (China/Japão), proteção (Índia, Cabala), sorte/saúde
(América Latina/Europa). Nenhum significado negativo encontrado. Uso no
jogo: metáfora de artesanato que costura e conecta, nunca ritual sagrado de
cultura nenhuma.

## A marca da Izzy

**Novelo vermelho com o fio enrolando numa patinha.** É o pingente da
coleira dos 4 gatos dela, o carimbo das fotos do Whiskbook, o ícone do app
e a assinatura dela no mundo (parede da casa, caixa de transporte, mapa).
Referência: `referencias/coleira-e-marca.png`.

## Os 4 gatos da Izzy

São dela, moram na casa amarela, usam **coleira amarela com o pingente da
marca**. Gato de rua resgatado NÃO usa coleira — coleira é sinal de "tem
casa", e é assim que o jogador lê o estado do gato sem texto.
Do GDD §19.1 (Bíblia de Personagens):
- **Theo** — laranja rajado, o mais velho e primeiro resgatado; calmo,
  carinhoso, dorminhoco de colo e de sol; âncora emocional da casa.
- **Gael** — frajola; brincalhão e curioso, segue a Izzy, sobe nos móveis
  e derruba coisas; alívio cômico das cenas em casa.
- **Heitor** — cinza escuro; o mais reservado/tímido, se esconde de
  estranhos e só chega perto com a casa quieta; flashback mais emocional.
- **Graveto** — preto e magrinho; resgatado por último, ainda com jeito de
  rua (come rápido, guarda/rouba comida); o mais apegado à Izzy.

## Estilo: artista indie real, não render de IA

Referências de execução: Little Kitty, Big City (forma dos gatos), Mika
and the Witch's Mountain, Alba: A Wildlife Adventure, A Short Hike.
Regras duras, valem pra tudo:

1. **Olho simples.** Nas pessoas, ponto/oval preto. Nos gatos, oval escuro com
   uma cor própria por gato (decisão de 25/12/2026). Nada de olho gigante de vidro com
   reflexo de estúdio. Expressão vem de sobrancelha, pálpebra e boca de
   linha.
2. **Cabelo e pelo são blocos grandes esculpidos**, cor chapada, faceta
   visível. Zero fio individual, zero pelo fofo de render.
3. **Forma simples, textura quase zero.** Listra de gato é faixa chapada
   pintada. Detalhe fino realista é proibido.
4. **Fosco sempre.** Nada de brilho plástico tipo Pixar, nada de
   subsurface, nada de acabamento perfeito.
5. **Imperfeição específica:** nada espelhado, nada perfeito, tudo com um
   detalhe só dele (ver traços abaixo). É isso que separa desenho de
   geração.
6. **Vivo é redondo e macio; cidade é angulosa de canto gasto.** O
   contraste conta a história sem texto.
7. **Charme vem de silhueta e animação**, não de acabamento. Se um modelo
   só funciona com detalhe, o modelo está errado.

## Traços fechados

**Izzy** (adulta ~30, baseada na Ana Izabel, proporções do repo):
cabelo vermelho escuro em blocos com franja de lado, presilha de flor
amarela de um lado só, sardas chapadas, sobrancelha um tiquinho mais alta,
sorriso torto, **casaco amarelo mostarda** com remendo no cotovelo costurado
com linha vermelha e um botão trocado, cachecol vermelho com nó sempre do
mesmo lado, ponta mais curta e fiozinho solto, calça/bota/mochila marrons,
chaveiro de novelo amarelo na mochila.

**Mel** (laranja rajada): meia branca só numa pata dianteira, listras não
espelhadas, ponta do rabo branca.
**Fumaça** (cinza esfumaçado): uma orelha com ponta dobrada, outra com
cortezinho em V (marca de castração de gato de rua), ponta do rabo mais
escura.
**Morador da casa** (sem nome, sem fala; arte aguardando aprovação): fica no
computador do térreo. Mesmo corpo, mãos e rosto da Izzy; pele mais escura,
cabelo cacheado, boné azul, óculos quadrados, moletom verde.
Assimetria: um cordão do capuz mais curto. Marca única: patinha bordada no
boné. Detalhe vivido: lápis na orelha e remendo no cotovelo. Fonte
`Art/izzy_v4_build.py` (CHAR=morador), que recusa exportar se algum triângulo
do cabelo cruzar o boné. Comportamento em `Dweller.cs`.

**Todo personagem/gato novo:** nasce com 1 assimetria + 1 marca única +
1 detalhe vivido, registrados na ficha. Sem isso, não entra.

## A casa da Izzy

Casa pequena de bairro brasileiro, **parede amarela** desbotada pelo sol,
telha de barro, caixilho branco, jardim na frente, portinhola de gato na
porta, varal de luzinhas, fio vermelho pintado na parede até a patinha ao
lado da porta. É o ponto mais amarelo do mapa — o jogador reconhece "casa"
de longe. Referência: `referencias/casa-da-izzy.png`.

## Interface

Linha vermelha desenhada à mão costurando as telas; foto polaroid costurada
na página do Whiskbook com carimbo da marca; caminho no mapa como fio sobre
papel; amarelo nos elementos da Izzy (botão dela, coleira, casa no mapa),
vermelho nos de vínculo (confiança, entrega, coração).

## Proibido

Render brilhante/perfeito, olho de vidro, fio de cabelo/pelo individual,
simetria total, cor chapada sem papel (amarelo/vermelho à toa), gato de rua
de coleira, copiar asset/cenário do Little Kitty (a referência é o estilo).
