# Whiskers 3D — folha de estilo: gatos

A folha `referencias/gatos-referencia.png` é a referência visual principal
(Mel e Fumaça: frente, lado, costas, poses e expressões). A linguagem combina
formas redondas, corpo baixo, cabeça grande, patas curtas e leitura imediata.
A referência vem antes das medidas do construtor antigo: os números atuais
em `Art/PrototypeV6/cat_v6_build.py` (gatos em uso) descrevem a implementação existente e podem mudar
quando impedirem a silhueta da folha. `Little Kitty, Big City` é referência
de linguagem, sem copiar assets.

## O estilo (Little Kitty adaptado ao Whiskers)

Do Little Kitty, copiar:
- Cabeça grande, orelhas triangulares grandes, olho oval simples e colorido
  (sem brilho de vidro), narizinho rosa, boca pequena.
- Corpo em feijão arredondado, pernas curtas e grossinhas, patas simples.
- Rabo longo pra cima com curva suave — é o termômetro de humor do gato.
- Silhueta limpa, reconhecível de longe e de costas; detalhe mínimo.

Adaptar (não copiar):
- **Superfície fosca, com acabamento pintado**: as cores e marcas têm textura
  artesanal visível de perto e leitura limpa no jogo. Listras e manchas são
  pintadas em UV e ajustadas por ficha; pelos em mechas curtas são agrupados
  e estilizados, sem centenas de fios realistas.
  O detalhe deve seguir a folha, sem ruído procedural que esconda a forma.
- Sombra lilás do toon e luz quente/dourada por cima de tudo.
- Cenário é bairro brasileiro cozy, não a cidade japonesa do Little Kitty.

## Proporções e estrutura

- Manter a escala geral para o gato chegar aproximadamente à canela da Izzy
  (1,70 m), mas priorizar a leitura da folha: cabeça ampla, peito cheio,
  tronco compacto e baixo, patas curtas e grossinhas, orelhas triangulares
  visíveis e rabo alto com curva.
- A altura antiga de 0,48 m é uma estimativa de escala, não uma trava para
  cabeça, tronco ou membros. A proporção exata deve ser validada no render
  junto da referência e da Izzy.
- Rig compartilhado entre gatos: quatro patas, cabeça, orelhas (`ear.L/R`)
  e quatro ossos de cauda (`Tail_*`). Preservar nomes e clipes até validar
  uma substituição compatível.
- Rabo com física (HairSpring em modo followAnimation): a pose animada é o
  repouso, a mola dá o atraso — mesmo princípio do cabelo da Izzy.

## Pelagem e movimento

A pelagem tem três escalas: pelo fino sugerido por textura UV e relevo sutil;
mechas maiores modeladas em grupos para definir a borda; e tufos longos em
bochecha, peito e cauda. Cada tufo visível recebe osso `Fur_*` em cadeia de
dois segmentos. `HairSpring` dá atraso suave aos tufos e ao rabo; não animar
cada fibra isolada. A pose animada do rabo continua sendo a base do balanço.

| Gato | Pelo curto no corpo | Tufos de contorno |
|---|---:|---:|
| Mel | 5–9 mm | 15–20 mm nas bochechas; 10–15 mm no rabo |
| Fumaça | 12–20 mm | 25–35 mm nas bochechas; 20–30 mm no rabo |
| Theo | 8–12 mm | 20–25 mm nas bochechas; 10–15 mm no rabo |
| Gael | 5–8 mm | 10–15 mm nas bochechas; 8–12 mm no rabo |
| Heitor | 6–10 mm | 15–20 mm nas bochechas; 10–15 mm no rabo |
| Graveto | 4–7 mm | 8–12 mm nas bochechas; 5–8 mm no rabo |
| Rei | 25–35 mm | 40–55 mm na juba; 30–45 mm no rabo |

As medidas são o comprimento visual da fibra ou do tufo, em escala de jogo.
Fibras curtas aparecem no mapa de pelagem, sem centenas de fios rígidos na
silhueta. Tufo comprido acompanha idle, andar, trote, corrida e alerta;
sentar e deitar assentam a pelagem com pouca oscilação.

## Fichas fechadas (hex do projeto)

**Mel** — gata de rua calma, laranja rajada:
base #E9A55A, listras #C46F2C (intensidade 0,65), branco #FBF3E6 em peito,
focinho, patas e barriga; olho verde; fluff 1,0, build 1,0.

**Fumaça** — gato de rua curioso/noturno, cinza esfumaçado:
base #868A96, listras #6A6E79 (intensidade 0,18, quase lisas), claro
#C8CBD4 em peito e focinho; olho âmbar; fluff 1,35 (mais peludo, bochecha
e rabo cheios), build 1,05.

## Regra de variação (gatos novos)

O que muda entre gatos — sempre por ficha no `cat_v6_build.py`, nunca modelo
novo do zero:
- Cor base, cor/intensidade das listras, áreas brancas (peito, focinho,
  patas, barriga), cor do olho.
- `fluff` (volume de pelo/bochecha/rabo) e `build` (porte) dentro de uma
  faixa estreita — gato continua gato do mesmo jogo.
- Personalidade na animação e na expressão, não na proporção.

O que nunca muda:
- Proporção base, tamanho de cabeça/orelha/olho, comprimento de perna e
  rabo, leitura da silhueta.
- Cor chapada fosca com faixa pintada, sombra lilás, luz quente.
- Estados do jogo legíveis no corpo: sujo, machucado, com confiança,
  capturado — sem quebrar o estilo fofo.

## Expressão, ações e movimento

- Pálpebra manda: piscar devagar = confiança; olho oval aberto =
  curiosidade/susto; pálpebra caída = sono/descaso. Sobrancelha quase não existe.
- Orelha gira/abaixa com humor (ossos próprios); rabo acompanha com atraso
  de mola, nunca rígido nem gelatina.
- Andar com balanço leve do corpo, sentar com rabo enrolando, espreguiçar
  com arco das costas — animação simples e legível, estilo Little Kitty:
  pouco movimento, bem cronometrado, com ease.
- Clipes comuns: `Idle`, `Walk`, `Trot`, `Run`, `Sit`, `Lie`, `Alert`,
  `Groom`, `BatToy`, `Meow` e `Pounce`.
- Gatos domésticos podem se limpar, bater com a pata num brinquedo e miar
  enquanto descansam. A caça usa `Pounce` no salto; essas ações não devem
  disputar a pose de alerta do gato de rua.
- As mechas `Fur_*` seguem a pose com atraso curto; raiz firme, ponta solta.
  A cauda também tem mola e continua sendo o sinal principal de humor.

## O que NÃO fazer

- Não realismo, não centenas de fios individuais nem pelo volumoso de render;
  manter mechas curtas, curvas e com movimento contido.
- Não olho de vidro/enorme, não focinho longo, não perna fina.
- Não mudar proporção/rig por conta própria.
- Não copiar o gato preto nem o cenário do Little Kitty — a referência
  é o estilo, não o asset. Gato de rua sem coleira; coleira amarela com
  pingente só nos 4 gatos da Izzy (Theo, Gael, Heitor, Graveto).

## Traços de identidade (anti-IA, fechados 2026-12-18)

Ver `identidade-visual.md`. Mel: meia branca só numa pata
dianteira, listras não espelhadas, um bigode faltando, ponta do rabo branca.
Fumaça: uma orelha com a ponta dobrada, a outra com cortezinho em V (marca
de castração de gato de rua), tufo de bochecha maior de um lado, ponta do
rabo mais escura. Todo gato novo nasce com 1 assimetria + 1 marca única +
1 detalhe vivido, registrados na ficha. Novelo de lã vermelha é o objeto de
vínculo dos gatos com o fio vermelho da identidade.

## Folhas vigentes

`referencias/gatos-referencia.png` (Mel e Fumaça, gatos de rua, sem
coleira) e `referencias/coleira-e-marca.png` (Theo, Gael, Heitor e
Graveto, os 4 da Izzy, de coleira amarela com pingente).
