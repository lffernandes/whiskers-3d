# Lanterna

Código: `Lantern.cs` (estado, mira, bateria, HUD), `LanternPickup.cs` (coleta), `IzzyHands.Carry` (mão esquerda), `GreyboxBuilder.Props.cs` `Beam` (facho). Modelo: `Art/props_build.py`. Testes: `LanternTest`.

## Regras

- Jogo novo começa sem ela: está na mesa de centro da sala. Quem já tinha no save continua com a dela e a da mesa não aparece. O único registro é a mochila (`Inventory.Has`).
- Item-chave: não vai para o baú, não se vende, não há segunda cópia. A mochila não tem limite, então nunca falta espaço.
- Fica na mão esquerda. Ação que usa as mãos, barco e cama mandam a lanterna para a mochila; ela volta no mesmo estado.
- Bateria gasta só com o facho aceso e a Izzy livre. Pausa, mochila, celular, conversa, viagem e carregamento não gastam.
- Abaixo de 20% avisa uma vez, pisca (não com movimento reduzido) e o HUD diz "Fraca". Em zero o facho morre em cerca de um segundo e o jogo explica como recarregar.
- Recarrega para 100% quando o dia vira, dormindo à noite. Descansar de manhã e dormir à tarde não recarregam.
- O save guarda carga e se estava na mão. Volta sempre apagada.
- Não é exigida por nenhuma área. O GDD fala dela para as áreas escuras da cidade e como exemplo de item da floresta; o nível 2 da floresta não tem regra escrita.

## Controles

| Ação | Teclado e mouse | Controle |
| --- | --- | --- |
| Tirar da mochila e acender; depois acender e apagar | L | Direcional para cima |
| Guardar | segurar L | segurar direcional para cima |
| Apontar | mover o mouse | analógico direito |

Também dá para levar na mão ou guardar pela mochila. Sem apontar, o facho vai na frente dela e entra na curva antes do corpo. Até 55 graus só o braço, a cabeça e o ombro acompanham; além disso, parada, o corpo vira junto.

## Luz

- Um spot de 54 graus e 13 m, com sombra: parede, porta, cerca e tronco seguram a luz. É a única luz extra com sombra do jogo.
- Perto de uma superfície a força cai, para não virar mancha branca.
- Qualidade Mobile (Switch 1) não tem sombra de luz extra: o alcance encurta até o que o facho encontra. Objeto estreito fora do centro do facho ainda deixa passar luz ali.

## A decidir

- `batterySeconds` = 90 s é o valor antigo, sem origem no GDD. Proposta: 240 s, para uma caminhada noturna inteira pela ilha com folga e sem deixar de importar.
- O GDD diz que a lanterna vem do pet shop no Ato 1. Aqui ela está na sala, como objeto do mundo. Se for para comprar, falta o preço.
