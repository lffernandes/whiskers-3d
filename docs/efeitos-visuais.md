# Efeitos visuais

Os ajustes ficam no componente **Look** do objeto `Luz Quente`, em cada cena. A sombra lilás e a aquarela ficam no `GameTime`. Em todos, 0 desliga. `docs/identidade-visual.md` continua mandando.

As cenas são geradas: para mudar um valor de vez, altere o padrão em `Assets/Scripts/Look.cs` (ou o construtor) e regenere. Mexer no Inspector durante o Play serve para experimentar.

| Efeito | Onde regular | Padrão | O que faz |
| --- | --- | --- | --- |
| Sombra lilás | `GameTime.lilacShadow` | 0,75 | Sombra do cenário com sol quente sai lilás, não marrom. Personagens ficam de fora. |
| Relevo macio | `Look.relief` | 1 | Multiplica o relevo de pedra, telha, tijolo, madeira e reboco. Sem parallax. |
| Variação por peça | `Look.pieces`, `Look.pieceSeed` | 1, 3 | Tom um pouco diferente em cada telha, pedra, tábua, vaso e copa. |
| Brilho fosco | `Look.sheen` | 1 | Mancha macia de luz em metal, louça e azulejo. O resto é fosco. |
| Miudezas do chão | `Look.cover` | 1 | Trevo, florzinha e pedrinha encostados nas beiradas. |
| Fundo do mar | `Look.seabed` | 1 | Areia riscada e seixos no raso, entortados pela onda. |
| Ar | `Look.air` | 1 | Fumaça das chaminés, pólen de dia, bruma no mar e na floresta. |
| Neblina do lugar | `Look.haze`, `hazeFrom`, `hazeTo`, `hazeTint` | 0 (floresta: 1), 14 m, 110 m, azul-lilás | Neblina própria. Com 0 vale a comum, só no horizonte. |
| Halo das luzes | `Look.bloom` e o valor de cada período | 1 | Halo em janelas e lampiões, só à noite. |
| Cor por período | `Look.grade` e `morning`, `afternoon`, `night` | 1 | Sombras para o lilás, luzes para o dourado. |
| Foco suave | `Look.focus`, `focusEase` | 1, 0,6 s | Fundo desfocado em foto de gato, gesto, conversa e entrega. |

O jogador desliga o halo e o foco em Configurações, Conforto: `Brilho das luzes` e `Foco suave`. Com `Reduzir animações`, o foco troca na hora.

## Detalhes por efeito

### Variação por peça

- `Art/pecas.py` gera `Assets/Art/Textures/Painted/*_Pecas.png`: dois sorteios por peça, em vetores. De longe os mipmaps levam tudo ao neutro e a variação some sem cintilar.
- A cada repetição da textura o sorteio gira, então o desenho não se repete. Tábua só sorteia atravessado, para não mudar de cor no meio.
- Copa, moita e vaso não têm mapa: usam manchas largas pela posição.
- A força de cada material está em `PieceFor`, no `GreyboxBuilder.cs`: telha 0,17; caminho 0,13; paralelepípedo 0,12; deck 0,11; calçada e tijolo 0,10; madeira 0,09; assoalho 0,08; copa 0,16; vaso 0,20.

### Brilho fosco

Lista em `SheenFor`, no `GreyboxBuilder.cs`: postes e ferros 0,10; metal, latão e bronze 0,22; cobre 0,14; louça, azulejo e pote 0,12. Parede, madeira, pano, planta, personagem e gato ficam em 0.

### Miudezas do chão

- `GreyboxBuilder.Miudezas.cs` sorteia os lugares com semente fixa: cheio junto de muro, calçada, trilha e tronco, ralo no gramado aberto. Rua, caminho e 1,2 m em volta de cada gato ficam limpos.
- `GroundCover.cs` desenha tudo por instancing, sem GameObject por peça. Entre 20 e 30 m da câmera cada uma encolhe até sumir. Na qualidade Mobile entra metade.

### Luzes práticas

- Uma luz de verdade a mais na ilha: `Luz da porta`, na arandela da casa da Izzy, desligada quando a casa abre por dentro.
- Em personagem, a soma das luzes práticas para em 0,85 da cor dele. Assim a lanterna não estoura rosto nem casaco.
- Lanterna: spot com sombra na mão da Izzy ([lanterna.md](lanterna.md)).
- O alcance curto dos postes continua: poça redonda embaixo de cada um.

### Ar

`GreyboxBuilder.Ar.cs` cria as partículas e `Air.cs` muda a opacidade por período. A bruma usa folhas deitadas em várias alturas, fora da trilha, para não cortar reto no chão nem nos bichos.

### Volume final (`Assets/Greybox/LuzQuente.asset`)

| Ajuste | Valor |
| --- | --- |
| Vinheta | 0,22, suavidade 0,5, `#5C3829` |
| Halo | corte 0,97, espalhamento 0,6, teto 3, tom `#FFE3B8`, meia resolução |
| Foco | gaussiano, raio até 1,1, começa 1,2 m atrás do assunto |
| Tonemapping | Neutral, vem do perfil do projeto |

| Período | Halo | Saturação | Contraste | Sombra lilás | Luz dourada |
| --- | --- | --- | --- | --- | --- |
| Manhã | 0 | +5 | +4 | 0,25 | 0,30 |
| Tarde | 0 | +4 | +4 | 0,45 | 0,30 |
| Noite | 0,9 | +3 | 0 | 0,30 | 0,30 |

Na qualidade Mobile o foco suave fica desligado: custaria ler a profundidade da tela.

## Como fotografar

Renderize numa textura HDR e copie depois para uma comum. Direto numa textura comum a Unity corta a luz em 1 e o halo some da foto, mesmo aparecendo no jogo.

## Fogueira e estrelas

- **Fogueira da praia** (`Campfire`, `WhiskersFire.shader`): apagada de dia, pega fogo em 2,5 s quando as luzes da rua acendem. Chama em três tons chapados, brasa, fagulhas, fio de fumaça e uma luz curta (4,2 de força, 6,5 m) que oscila junto. Com "Reduzir movimento" a chama fica lenta e a luz não oscila.
- **Estrelas** (`Stars` em `WhiskersSky.shader`): três levas com lugar, tamanho, brilho e tom sorteados na direção do céu, regiões cheias e vazias e uma faixa mais povoada. Cintilam devagar e não passam na frente da lua.
