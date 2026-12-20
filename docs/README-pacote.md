# Whiskers 3D — pacote de referência pro Claude Code

Identidade aprovada em 2026-12-18: **menina de cabelo vermelho e casaco
amarelo, casa amarela, gatos de coleira amarela com pingente de novelo
vermelho** — em estilo de artista indie real (olho de ponto, blocos
facetados, fosco), não render de IA.

## Conteúdo

- `identidade-visual.md` — **documento mestre**, manda em tudo
- `referencias/izzy-referencia.png` — folha da Izzy (casaco amarelo)
- `referencias/gatos-referencia.png` — folha da Mel e do Fumaça
- `referencias/coleira-e-marca.png` — os 4 gatos dela, coleira e pingente
- `referencias/casa-da-izzy.png` — casa amarela, cena de identidade
- `estilo-izzy.md`, `estilo-gatos.md` — folhas com números e traços
- `cabelo-izzy-estrutura-movimento.md` — estrutura/movimento do cabelo
- `prompt-claude-code-izzy.md`, `prompt-claude-code-cabelo-izzy.md`,
  `prompt-claude-code-gatos.md` — prompts com Etapa 0 de entendimento

## Como usar

1. Copie pra dentro do repo: docs em `docs/`, imagens em
   `docs/referencias/` (mesmos nomes).
2. No Claude Code, **anexe as imagens** do prompt que for rodar na mesma
   mensagem e cole o prompt. Ele precisa ver as folhas, não só o caminho.
3. Um prompt por vez, na ordem da fila unificada (câmera/FOV primeiro;
   Etapa 0 da Izzy pode rodar já). Só avance com prova visual aprovada.

Regra geral: se imagem e número divergirem, vale o número; se qualquer doc
divergir da `identidade-visual.md`, vale ela.
