# Whiskers 3D — cabelo da Izzy: estrutura e movimento

O cabelo vermelho é a identidade da Izzy (GDD §14). Este documento fecha
**como ele é construído** e **como ele se move**, pra não virar capacete duro
nem gelatina. Complementa `estilo-izzy.md` e a imagem
`referencias/izzy-referencia.png`.

## Estrutura (o que já existe no projeto — manter e refinar)

Três camadas, nenhuma substituindo a outra:

1. **Calota (cap)**: esfera achatada sobre o crânio com a linha do cabelo
   recortada (franja de lado), solidify de 0,02. É a base que garante que
   nunca aparece pele/couro cabeludo entre mechas. Presa no osso da cabeça,
   sem física.
2. **Franja em gomos**: 4 tufos gordinhos sobre a testa, tamanhos e rotações
   variados, presilha de flor amarela de um lado. Sem física ou com física mínima —
   franja balançando demais cobre o olho e quebra a leitura do rosto.
3. **Folha de cabelo (hair sheet)**: superfície grossa (solidify 0,035) que
   desce até ombros/costas (≈0,40 m atrás, ≈0,27 m nas laterais), bordas em
   ondas grandes, pontas virando pra fora. É ela que recebe o movimento,
   pesada em **7 cadeias de ossos `Hair_*`** (ângulos −110° a +110°, 2 ossos
   por cadeia), com mistura de pesos entre cadeias vizinhas pra não rasgar.

Regras de forma:
- Blocos grandes facetados, cor chapada fosca; nunca fio modelado nem
  fio/brilho na textura (identidade indie real).
- Silhueta: massa de cabelo mais larga que os ombros, franja de lado
  reconhecível de frente e de costas.
- A folha nunca atravessa cachecol, mochila ou rosto em repouso; folga
  mínima visível entre cabelo e cachecol.

## Movimento (o comportamento que queremos)

Referência de sensação: cabelo pesado e macio de personagem cozy — atrasa,
segue, assenta. Nunca velocidade constante, nunca tremida.

- **Andando**: balanço lateral suave, pontas atrasadas em relação à cabeça
  (follow-through), amplitude pequena; o corpo manda, o cabelo responde.
- **Correndo / virando rápido**: a massa inteira atrasa e varre pro lado
  oposto da virada, depois volta com ease-out e um overshoot pequeno, uma
  vez só — sem ficar oscilando.
- **Parando**: assenta em ~0,5–0,8 s, sem bounce de gelatina.
- **Parada (idle)**: quase imóvel; no máximo respiração mínima e a rajada de
  vento do cenário (mesma direção/força das árvores) levantando as pontas
  de leve.
- **Foto/captura**: nada de física chamando atenção; cabelo estável no
  enquadramento.
- **Colisão**: nunca atravessa rosto, cachecol, mochila ou ombros. Esfera da
  cabeça sozinha não basta — precisa de volume também pra ombros/costas/
  mochila, senão a folha entra no casaco ao virar.
- **Teleporte/troca de cena/dormir**: física reseta pra pose de repouso, sem
  chicote no primeiro frame.
- **Performance**: custo desprezível (7 cadeias × 2 ossos); desligar ou
  simplificar quando a Izzy estiver longe da câmera, se um dia houver NPCs
  com o mesmo sistema.

## Implementação: o que já tem e o que falta

Hoje: `HairSpring.cs` — molas verlet próprias nos ossos `Hair_*`
(stiffness 0,12, damping 0,18, gravidade 2,5, colisão só com esfera da
cabeça raio 0,11), rodando em LateUpdate depois do Animator. A base está
certa (verlet + retorno à pose + não estica). O que falta pra fechar:

1. **Colisores de corpo**: cápsulas/esferas em ombros, costas e mochila,
   além da cabeça.
2. **Limite de ângulo por osso**: a mecha não dobra além de X° da pose de
   repouso — é o que impede o visual "quebrado/gelatina" em virada brusca.
3. **Rigidez em gradiente**: raiz mais rígida, ponta mais solta; laterais
   (perto do rosto) mais rígidas que as de trás.
4. **Vento compartilhado**: mesma direção/envelope de rajada das árvores,
   força pequena só nas pontas.
5. **Substeps com timestep fixo**: mesmo comportamento a 30/60/144 fps e
   sem explosão em frame lento.
6. **Reset em teleporte** e clamp de velocidade máxima da ponta.

### Estado em 2026-12-20

Feitos no `HairSpring.cs`: colisores de corpo (cabeça, peito, costas/mochila, ombros), limite de
ângulo (35° na raiz, 60° na ponta), rigidez em gradiente (raiz e mecha do rosto mais rígidas), vento
na mesma onda das árvores, passo fixo de 60 Hz (até 4 passos por quadro) e reset em teleporte com
teto de velocidade na ponta. O osso da ponta de cada cadeia, que antes ficava parado, agora também
simula. Estrutura da versão anterior, já apagada (a atual está em `izzy-v4.md`): 7 blocos largos atrás (7 cadeias), 2 de cada lado,
4 gomos de franja, camada de baixo presa na mesma cadeia. Cada cadeia tem 2 ossos, não 3.
Falta: o vídeo de prova.

## Alternativa pronta (se o HairSpring não chegar lá)

**Magica Cloth 2** (Asset Store, pago): BoneCloth/MeshCloth com colisores,
vento, limites e LOD por distância — é a solução pronta que encaixa
perfeitamente nesse cabelo (folha + cadeias de ossos já existem; ela só
assume a simulação). Custo: licença paga e dependência de asset de terceiro
no projeto. Só vale se, depois dos itens 1–6 acima, o movimento ainda não
convencer no vídeo de teste — não comprar antes de testar o que já tem.

Descartados: cabelo de fios/strands (Unity Hair, hair cards realistas) —
brigam com o estilo cozy de volumes pintados e custam performance à toa;
Dynamic Bone — antigo, sem manutenção comparável; cloth da Unity puro —
instável pra cabelo preso em osso.

## Prova exigida

Vídeo curto (5–10 s) com: andar em linha reta, virar 180° correndo, parar,
idle com rajada de vento, câmera perto do rosto e de costas. Critério:
atraso e assentamento visíveis, zero atravessamento de rosto/cachecol/
mochila, zero tremida em idle. Sem vídeo, movimento não está aprovado.
