# 10 peças grátis pro Claude montar jogo 3D — o que serve pro Whiskers

Fonte: reel do @andre_costa.ia, parte 2 de 2 (compartilhado pelo Luiz em
21/12/2026). A lista completa das duas partes, com a leitura de cada peça
para o Whiskers 3D (Unity 6, URP, shader toon, identidade aprovada em
18/12: cor chapada fosca, nada de realismo, nada de render perfeito de IA).

## Parte 2 (o reel compartilhado)

### 5º — FastNoise
Gera terreno procedural novo toda vez, mundo sem fim.
- *Pro Whiskers: não entra.* O mapa é bairro + floresta desenhados à mão,
  com leitura de caminho pensada (caminho de terra, clareiras, marcos).
  Mundo infinito procedural quebraria essa leitura.
- Uso pontual possível: variar distribuição de árvores/pedras na floresta —
  mas o ruído que já existe no Unity resolve, sem dependência nova.

### 4º — Meshoptimizer
Deixa modelos 3D mais leves, jogo roda mais rápido (otimização de malha,
compressão, LOD simplificado).
- *Pro Whiskers: entra, é a única da lista que vale.* Lugar certo: passo 5
  da fila (vegetação + LOD/impostor), como ferramenta do pipeline
  Blender → Unity, se algum modelo pesar. Medir FPS antes/depois; se o
  ganho for pequeno, não adicionar a dependência.

### 3º — Ozz Animation
Animação de personagem: andar, correr, pular (runtime de animação
esquelética leve, fora da engine).
- *Pro Whiskers: não entra.* Já existe UAL + Animator do Unity +
  HairSpring funcionando. Trocar o runtime de animação agora é refazer o
  que está pronto, sem ganho visual.

### 2º — Material Maker
Cria texturas de pedra, tijolo e metal por grafo de nós (caminho PBR).
- *Pro Whiskers: não entra.* É o caminho realista que foi descartado:
  textura PBR briga com o shader toon e com a identidade fosca. Para
  textura pintada, o plano continua sendo Grab3D CC0 (base color, tingido
  na paleta), no passo 4 da fila.

### 1º — Wicked Engine
Engine própria com luz de cinema e reflexo realista.
- *Pro Whiskers: não entra.* Trocar de engine com o loop fechado no
  Unity 6 não faz sentido, e realismo cinematográfico é o oposto da
  identidade aprovada (Little Kitty adaptado, blocos facetados, olho de
  ponto).

## Parte 1 (contexto, já analisada em 17/12)

### Recast
Pathfinding/navmesh. O Unity já tem NavMesh embutido; nada a ganhar.

### Voxel Tools
Terreno/mundo em voxels. Whiskers não é jogo de voxel; fora da identidade.

### Effekseer
Editor de efeitos de partículas. O Unity tem Particle System + VFX Graph;
o efeito de captura satisfatória (passo 10 da fila) se faz com o que já
existe.

### Terrain3D
Terreno para Godot. Whiskers é Unity; não se aplica.

### Jolt Physics
Motor de física. Já vem embutido no Godot e o Unity tem o dele; o Whiskers
não tem física pesada que justifique troca.

## Resumo

| Peça | Entra no Whiskers? | Onde / por quê |
|---|---|---|
| FastNoise | Não | Mapa desenhado à mão; ruído do Unity basta |
| Meshoptimizer | *Sim, testar* | Passo 5 da fila (vegetação + LOD), pipeline Blender → Unity |
| Ozz Animation | Não | UAL + Animator + HairSpring já funcionam |
| Material Maker | Não | PBR realista briga com toon; Grab3D CC0 no passo 4 |
| Wicked Engine | Não | Outra engine, realismo fora da identidade |
| Recast | Não | NavMesh do Unity já cobre |
| Voxel Tools | Não | Whiskers não é voxel |
| Effekseer | Não | Particle System do Unity cobre a captura |
| Terrain3D | Não | É de Godot |
| Jolt Physics | Não | Física atual basta |

Regra que fica: lista de reel é vitrine, não fila. Peça nova só entra se
resolver um problema medido do Whiskers (FPS, peso de modelo, tempo de
produção) sem brigar com a identidade — e com prova em print/vídeo, como
todo o resto.
