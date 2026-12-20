# Whiskers 3D — folha de estilo: gatos

Referência oficial de estilo do jogo e dos gatos: **Little Kitty, Big City**
— formas simples e redondas, leitura imediata, charme pela silhueta e pela
animação, não pelo detalhe. Imagem: `referencias/gatos-referencia.png`
(Mel e Fumaça: frente, lado, costas, pose, expressões, escala).
Números do projeto atual (`Art/cat_v3_build.py`, versão facetada de 2026-12-20) — se imagem e número
divergirem, vale o número.

## O estilo (Little Kitty adaptado ao Whiskers)

Do Little Kitty, copiar:
- Cabeça grande, orelhas triangulares grandes, olho oval preto simples
  (sem brilho de vidro), narizinho rosa, boca pequena.
- Corpo em feijão arredondado, pernas curtas e grossinhas, patas simples.
- Rabo longo pra cima com curva suave — é o termômetro de humor do gato.
- Silhueta limpa, reconhecível de longe e de costas; detalhe mínimo.

Adaptar (não copiar):
- **Cor chapada fosca, faceta visível**: listra é faixa chapada pintada,
  zero pelo fofo/fio individual e textura quase zero (identidade aprovada).
  O bake do `cat_build.py` só carrega as faixas/manchas, sem detalhe fino.
- Sombra lilás do toon e luz quente/dourada por cima de tudo.
- Cenário é bairro brasileiro cozy, não a cidade japonesa do Little Kitty.

## Proporções (não mudar — esqueleto e animações dependem delas)

- Altura até a ponta da orelha ≈ **0,48 m**; cabeça grande (centro ≈0,34 m,
  topo do crânio ≈0,40 m); corpo ≈0,37 m de comprimento, dorso ≈0,30 m.
- Escala na Izzy (1,70 m): gato bate na canela dela.
- Esqueleto próprio de 4 patas + rabo (4 ossos `Tail_*`) + orelhas
  (`ear.L/R`), animações feitas no projeto. Não trocar o rig sem avisar.
- Rabo com física (HairSpring em modo followAnimation): a pose animada é o
  repouso, a mola dá o atraso — mesmo princípio do cabelo da Izzy.

## Fichas fechadas (hex do projeto)

**Mel** — gata de rua calma, laranja rajada:
base #E9A55A, listras #C46F2C (intensidade 0,65), branco #FBF3E6 em peito,
focinho, patas e barriga; olho verde; fluff 1,0, build 1,0.

**Fumaça** — gato de rua curioso/noturno, cinza esfumaçado:
base #868A96, listras #6A6E79 (intensidade 0,18, quase lisas), claro
#C8CBD4 em peito e focinho; olho âmbar; fluff 1,35 (mais peludo, bochecha
e rabo cheios), build 1,05.

**Os 4 gatos da Izzy** (coleira amarela #E9A52C com pingente de novelo vermelho #C9463D), fichas fechadas em 2026-12-20:
- **Theo**: laranja rajado #D88A4A, listras #A9622A (0,6); assimetria: orelha esquerda mais caída;
  marca: queixo branco; vivido: papada e barriga de quem dorme no sol (build 1,3).
- **Gael**: frajola, preto #2F2B30 e branco #F4EFE6; assimetria: máscara branca torta (só do lado
  direito do focinho); marca: luvas brancas nas 4 patas; vivido: ponta do rabo arrepiada.
- **Heitor**: cinza escuro #55585F; assimetria: mancha clara sobre o olho esquerdo; marca: gota clara
  no peito fora do centro; vivido: orelhas um pouco pra trás (sempre desconfiado).
- **Graveto**: preto #24212A, magrinho (build 0,82); assimetria: rasgadinho em V na orelha esquerda
  (briga de rua); marca: medalha branca pequena no peito; vivido: corpo e rabo finos.

Mel e Fumaça (sem coleira) seguem os traços abaixo; na v3 o bigode que falta na Mel é o de baixo, do lado esquerdo.

## Regra de variação (gatos novos)

O que muda entre gatos — sempre por ficha no `cat_build.py`, nunca modelo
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

## Expressão e movimento

- Pálpebra manda: piscar devagar = confiança; olho oval aberto =
  curiosidade/susto; pálpebra caída = sono/descaso. Sobrancelha quase não existe.
- Orelha gira/abaixa com humor (ossos próprios); rabo acompanha com atraso
  de mola, nunca rígido nem gelatina.
- Andar com balanço leve do corpo, sentar com rabo enrolando, espreguiçar
  com arco das costas — animação simples e legível, estilo Little Kitty:
  pouco movimento, bem cronometrado, com ease.

## O que NÃO fazer

- Não realismo, não pelo de fios, não pelo fofo de render, não brilho.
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
