# Prompt pro Claude Code — Izzy no estilo fechado (Whiskers 3D)

## Como usar (pra você, Luiz)

1. Copie a pasta do pacote pra dentro do repo, mantendo os caminhos:
   - `docs/identidade-visual.md` e `docs/estilo-izzy.md`
   - `docs/referencias/izzy-referencia.png` e `casa-da-izzy.png`
2. No Claude Code, anexe `izzy-referencia.png` na mesma mensagem e
   cole o prompt abaixo da linha. Anexar importa: ele precisa VER a folha,
   não só ler o caminho.

---

Antes de tudo, leia `docs/identidade-visual.md` — é o documento mestre aprovado e manda neste prompt. Resumo: Izzy de casaco amarelo e cabelo vermelho em blocos facetados, olho de ponto preto, fosco, sem acabamento de render de IA; gatos simples de listra chapada; os 4 gatos dela de coleira amarela com pingente de novelo vermelho; casa amarela.

Você está no projeto Whiskers 3D (Unity 6, URP, shader toon, bíblia visual
cozy, fosco, sombra lilás). A Izzy já tem estilo fechado e
aprovado: a folha de referência anexada (`docs/referencias/izzy-referencia.png`)
e a folha de estilo em `docs/estilo-izzy.md`, com proporções e paleta tiradas
do próprio projeto (`Art/izzy_cozy_build.py`). Seu trabalho é fazer o modelo
em jogo bater com essa referência — sem redesenhar a personagem.

## Regras que não se negociam

- Proporções do projeto: 1,70 m com cabelo, cabeça grande chibi (≈0,40 m de
  diâmetro, ≈4 cabeças), membros curtos, rig UAL remapeado. Não mude
  proporção nem rig; animações dependem deles.
- Ela é adulta (~30 anos) de pele clara e cabelo vermelho escuro #7E2530,
  referência real Ana Izabel em versão estilizada. Rosto de adulta na cabeça
  chibi — nada infantil além da proporção.
- Paleta da folha de estilo. Roupa fechada: casaco **amarelo mostarda**
  (≈#EEA324, amostrado da folha; calibrar no print) em A, cachecol
  vermelho, calça e bota marrons, mochilinha marrom com chaveiro de novelo
  amarelo, presilha de flor amarela de um lado só. Olho de ponto preto,
  cabelo em blocos facetados foscos. Não troque peça nem cor.
- Se a imagem e um número da folha divergirem, vale o número; me aponte a
  divergência em vez de escolher sozinho.

## Etapa 0 — Entendimento (sem código)

Leia `docs/estilo-izzy.md`, olhe a imagem anexada e o estado atual
(`Art/izzy_cozy_build.py` e o modelo em cena). Me devolva em texto curto:
o que no modelo atual já bate com a referência e o que não bate, item por
item (proporção, rosto, cabelo/franja, roupa, paleta, textura, silhueta de
longe). Pergunte o que estiver ambíguo. Eu aprovo antes de você mexer.

## Etapa 1 — Ajuste com prova visual

1. Aplique só os desvios aprovados na Etapa 0, no pipeline atual
   (Blender `Art/*.py` + bake de albedo/normal), mantendo rig, ossos
   `Hair_*` e animações.
2. Renderize frente, lado e costas no mesmo enquadramento aproximado da
   folha de referência, mais um print em gameplay na rua, câmera do jogo,
   luz do dia — e um à noite com lanterna.
3. Liste item por item da folha de estilo o que bate e o que ainda não bate
   nos renders. Não declare pronto: entregue o comparativo pra eu aprovar.
4. Legibilidade: silhueta reconhecível a 10–15 m (cabeça + cabelo vermelho
   + cachecol + casaco amarelo), destacada da vegetação sem outline
   exagerado.

## Etapa 2 — Só depois da aprovação

- Confirmar animações (andar, correr, foto, captura) e HairSpring no modelo
  ajustado; qualquer quebra, me avise antes de "consertar" mudando o rig.
- Personagem protegida: sem ruído procedural de cenário nela
  (`painted: false`), cor chapada fosca, sem textura de cenário nela.
- Performance: triângulos reportados, sem custo novo por frame em CPU.
- Atualizar `docs/estilo-izzy.md` só se algum número mudar com minha
  aprovação; a folha é a fonte da verdade daqui pra frente.

## Critérios de pronto

- Comparativo referência × render aprovado por mim antes de fechar.
- Gameplay, animações e ciclo dia/noite intactos, sem erro no console.
- Branch + PR, sem merge.

Comece pela Etapa 0 e pare no entendimento.
