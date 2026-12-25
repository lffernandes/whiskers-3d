# Mapa, missão acompanhada e pegadas

## Regras

- Só uma missão acompanhada por vez. Acompanhar, trocar ou parar nunca muda o andamento do pedido.
- O mapa só orienta. Viajar é no barco. O notebook só melhora a casa.
- A busca mostra a região da última pista. A posição do gato não chega ao mapa, ao texto nem à trilha.
- Missão impedida (noite, gato de casa na caixa) não tem trilha: o mapa e o cartão dizem por quê.

## Peças

| Arquivo | O que faz |
|---|---|
| `Quest.cs` | Regra pura: do pedido e da situação sai o passo atual (objetivo, destino, falta, período, impedimento) |
| `Tracker.cs` | Missão acompanhada e lugares conhecidos; grava em `tracked`, `trackOff` e `places` |
| `PawTrail.cs` | Caminho a pé e pegadas. Refaz só se o destino muda ou se a Izzy sai 2,4 m do caminho |
| `MapScreen.cs` | Tela do mapa (M, direcional direito ou app do celular) |
| `Atlas.cs` | Dados de cada lugar: vista de cima, pontos e chão andável |
| `GreyboxBuilder.Mapa.cs` | Grava o `Atlas` junto com a cena |

## Para acrescentar

- **Lugar no mapa:** uma linha `Mark(...)` no atlas da cena. O gerador avisa se não houver caminho a pé até ele.
- **Pedido novo:** preencha `lastSeen`, `lastSeenIn`, `home` e `homeIn` no `Whiskbook.Request`. A área de busca não deve ter o gato no centro.
- **Cena nova:** chame `MakeAtlas` antes de gravar e ponha um ponto com id `pier`.

## Limites

- O chão andável é gravado com a cena. Um móvel que apareça durante o jogo não desvia a trilha.
- Gatos e pessoas também não desviam a trilha.
