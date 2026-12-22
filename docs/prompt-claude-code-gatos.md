# Prompt pro Claude Code — gatos no estilo Little Kitty (Whiskers 3D)

Cole abaixo da linha no Claude Code, na raiz do repo `whiskers-3d`, com
`docs/identidade-visual.md`, `docs/estilo-gatos.md` e as imagens
`docs/referencias/gatos-referencia.png` + `coleira-e-marca.png` já no repo
(anexe as duas imagens na mensagem — você precisa ver as folhas).

---

Antes de tudo, leia `docs/identidade-visual.md` — é o documento mestre aprovado e manda neste prompt. Resumo: Izzy de casaco amarelo e cabelo vermelho em blocos facetados, olho de ponto preto, fosco, sem acabamento de render de IA; gatos simples de listra chapada; os 4 gatos dela de coleira amarela com pingente de novelo vermelho; casa amarela.

Você está no projeto Whiskers 3D (Unity 6, URP, shader toon, fosco,
sombra lilás). A referência oficial de estilo do jogo e dos gatos é
**Little Kitty, Big City** na forma, com execução indie real: olho oval
preto simples, cor chapada, faceta visível, charme pela animação. As
folhas aprovadas estão anexadas (`gatos-referencia.png`: Mel e Fumaça,
gatos de rua sem coleira; `coleira-e-marca.png`: Theo, Gael, Heitor e
Graveto, os 4 da Izzy, de coleira amarela com pingente de novelo
vermelho) e as regras
em `docs/estilo-gatos.md`, com números do próprio projeto
(`Art/cat_v3_build.py`). Seu trabalho é fazer os gatos em jogo baterem com essa
referência — sem redesenhar os gatos.

## Regras que não se negociam

- Proporções do projeto: ≈0,48 m até a ponta da orelha, cabeça grande,
  pernas curtas, rabo longo pra cima; escala na canela da Izzy (1,70 m).
  Não mude proporção nem rig (4 patas + `Tail_*` + orelhas); animações
  dependem deles.
- Estilo Little Kitty **adaptado**: cor chapada fosca, listra como faixa
  chapada, zero pelo fofo/fio, sombra lilás, luz quente. Não copie o gato
  preto nem o cenário do jogo de referência. Coleira amarela com pingente
  SÓ nos 4 gatos da Izzy; gato de rua nunca usa coleira.
- Fichas fechadas: Mel laranja rajada (#E9A55A/#C46F2C, branco #FBF3E6,
  ) e Fumaça cinza esfumaçado (#868A96/#6A6E79, claro #C8CBD4,
  fluff 1,35) — olho oval preto nos dois, sem cor de íris. Gato novo só por ficha (cor, listras, áreas
  brancas, olho, fluff/build em faixa estreita), nunca modelo do zero.
- Se a imagem e um número da folha divergirem, vale o número; me aponte a
  divergência em vez de escolher sozinho.

## Etapa 0 — Entendimento (sem código)

Leia `docs/estilo-gatos.md`, olhe a imagem anexada e o estado atual
(`Art/cat_v3_build.py`, Mel e Fumaça em cena, animações e rabo com HairSpring).
Me devolva em texto curto, item por item (proporção, cabeça/orelha/olho,
corpo/pernas, rabo, pelagem/textura, expressão, leitura de longe), o que já
bate com a referência e o que não bate. Pergunte o que estiver ambíguo.
Eu aprovo antes de você mexer.

## Etapa 1 — Ajuste com prova visual

1. Aplique só os desvios aprovados, no pipeline atual (Blender
   `Art/cat_v3_build.py` + bake de albedo/normal), mantendo rig e animações.
2. Renderize Mel e Fumaça frente/lado/costas no enquadramento aproximado da
   folha, mais print em gameplay na rua ao lado da Izzy (escala na canela),
   luz do dia e noite com lanterna.
3. Liste item por item da folha de estilo o que bate e o que ainda não bate.
   Não declare pronto: entregue o comparativo pra eu aprovar.
4. Legibilidade: gato reconhecível a 10–15 m, estados (sujo, machucado,
   confiança) legíveis sem quebrar o estilo.

## Etapa 2 — Movimento e expressão (vídeo curto)

- Rabo com atraso de mola (followAnimation), orelha girando/abaixando com
  humor, piscar devagar na confiança, pálpebra aberta na curiosidade.
- Andar com balanço leve, sentar com rabo enrolando, espreguiçar com arco —
  pouco movimento, bem cronometrado, ease em tudo, nada de velocidade
  constante nem gelatina.
- Vídeo de 5–10 s por gato com andar, sentar, espreguiçar e idle. Sem
  vídeo, movimento não está aprovado.

## Critérios de pronto

- Comparativo referência × render aprovado por mim antes de fechar.
- Gameplay, captura, foto e ciclo dia/noite intactos, sem erro no console.
- Branch + PR, sem merge.

Comece pela Etapa 0 e pare no entendimento.
