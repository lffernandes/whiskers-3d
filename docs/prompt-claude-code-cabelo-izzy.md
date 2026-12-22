# Prompt pro Claude Code — cabelo da Izzy: estrutura e movimento

Cole abaixo da linha no Claude Code, na raiz do repo `whiskers-3d`, com
`docs/estilo-izzy.md`, `docs/cabelo-izzy-estrutura-movimento.md` e a imagem
`docs/referencias/izzy-referencia.png` já no repo (anexe a imagem na mensagem).

---

Antes de tudo, leia `docs/identidade-visual.md` — é o documento mestre aprovado e manda neste prompt. Resumo: Izzy de casaco amarelo e cabelo vermelho em blocos facetados, olho de ponto preto, fosco, sem acabamento de render de IA; gatos simples de listra chapada; os 4 gatos dela de coleira amarela com pingente de novelo vermelho; casa amarela.

Você está no projeto Whiskers 3D (Unity 6). Foco desta tarefa: **estrutura e
movimento do cabelo da Izzy** — o cabelo vermelho é a identidade dela
(GDD §14). Leia antes: `docs/cabelo-izzy-estrutura-movimento.md` (o
comportamento exigido), `docs/estilo-izzy.md`, `Art/izzy_v3_build.py`
(calota + franja em gomos + folha de cabelo em 7 cadeias `Hair_*` da estrutura V3)
e `Assets/Scripts/HairSpring.cs` (verlet atual: stiffness 0,12, damping
0,18, gravidade 2,5, colisão só com esfera da cabeça).

## Regra de ouro: movimento se aprova em vídeo

Toda etapa termina com vídeo curto (5–10 s): andar reto, virar 180°
correndo, parar, idle com rajada, câmera perto do rosto e de costas.
Sem vídeo conferido, não está pronto. Uma mudança por vez, parâmetros
listados a cada entrega.

## Etapa 0 — Auditoria (sem mudar nada)

Me reporte com vídeo do estado atual: onde o cabelo atravessa (rosto,
cachecol, mochila, ombros), onde treme ou oscila demais, como se comporta
em virada brusca, parada, teleporte/troca de cena e a fps diferentes.
Confirme a estrutura real no modelo em cena (calota, franja, folha, cadeias
e pesos batem com o script de build?).

## Etapa 1 — Fechar o HairSpring (sem asset novo)

Implemente, nesta ordem, provando em vídeo a cada item:

1. **Colisores de corpo**: cápsulas/esferas em ombros, costas e mochila,
   além da cabeça; a folha nunca entra no casaco/cachecol/mochila.
2. **Limite de ângulo por osso** em relação à pose de repouso — sem dobra
   quebrada nem gelatina em virada brusca.
3. **Rigidez em gradiente**: raiz rígida, ponta solta; cadeias laterais
   (perto do rosto) mais rígidas que as de trás; franja sem física ou mínima.
4. **Substeps com timestep fixo** + clamp de velocidade da ponta: mesmo
   comportamento a 30/60/144 fps, sem explosão em frame lento.
5. **Reset em teleporte/troca de cena/dormir**: volta à pose de repouso sem
   chicote.
6. **Vento compartilhado**: mesma direção e envelope de rajada das árvores
   (se o sistema de vento já existir; senão, parâmetro global pronto pra
   ligar depois), força pequena só nas pontas, idle quase imóvel.

Sensação alvo: cabelo pesado e macio — atrasa na virada, varre pro lado
oposto, volta com ease-out e um overshoot pequeno uma vez só, assenta em
~0,5–0,8 s ao parar. Nada de velocidade constante nem tremida.

## Etapa 2 — Estrutura, só se a Etapa 0 mostrar problema de forma

Se a folha/calota/franja divergirem da referência (silhueta, franja de lado,
largura maior que os ombros, pontas onduladas), ajuste no
`Art/izzy_v3_build.py` mantendo proporções, rig, cadeias `Hair_*`, paleta
e textura pintada. Print frente/lado/costas ao lado da referência antes de
fechar. Não redesenhe o penteado.

## Alternativa pronta — só com minha aprovação

Se depois da Etapa 1 o vídeo ainda não convencer, me apresente o plano de
migração pra **Magica Cloth 2** (BoneCloth nas cadeias existentes +
colisores + vento), com custo da licença e o que muda no projeto — e pare.
Não compre nem instale asset pago sem eu aprovar. Cabelo de fios/strands e
hair cards realistas estão descartados: brigam com o estilo cozy.

## Critérios de pronto

- Vídeo mostra atraso, varredura e assentamento; zero atravessamento de
  rosto/cachecol/mochila; idle estável; teleporte sem chicote.
- Parâmetros finais listados e onde ajusto cada um.
- Animações, HairSpring dos gatos (rabo) e gameplay intactos; FPS reportado.
- Branch + PR, sem merge.

Comece pela Etapa 0 e pare no vídeo + relatório.
