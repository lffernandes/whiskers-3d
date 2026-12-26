# Praça dos Gatos

Onde mora gato resgatado sem tutor, até a feira de adoção. Pontos e reservas em `Plaza.cs`; o dia do gato em `HouseCat.Plaza.cs`; as ações da Izzy em `Interactions.cs` (`TakeInFlow`, `FillFlow`, `WaitForFair`, `AdoptFlow`). A cena sai de `GreyboxBuilder.Praca.cs`, os modelos de `Art/praca_build.py`.

## Abrigos

- Quatro casinhas ao norte da fonte, um gato em cada. Para mudar a capacidade, editar `ShelterPlaces` e reconstruir a cena: o resto do jogo lê a lista.
- Casinha ocupada tem o fio vermelho com um coração na porta. O quadro na entrada da praça mostra a conta e quem espera tutor.
- Todos cheios: o gato é acolhido do mesmo jeito e dorme nas duas camas de todos.
- Gato com tutor procurando não entra em abrigo: o jogo diz quem procura.

## Estados

`StreetCat.State.Sheltered` (mora na praça) e `Adopted` (não aparece mais). O save guarda o número do estado: um novo entra sempre no fim da lista. `resident` continua valendo com o gato dentro da caixa; longe da praça a Izzy não pode soltá-lo.

O acolhimento vale quando a caixa abre, e a adoção quando se confirma. Os dois gravam na hora; a cena que segue só mostra.

## Comida e água

- Pote: um item da mochila dá duas porções. A porção sai quando o gato começa a comer.
- Canteiro: planta pronta tem três porções (`Crop.bites`). A cada uma ela baixa; no fim sobra o toco e a vaga aceita outra semente. A Izzy colhe inteira enquanto houver porção e nenhum gato estiver comendo.
- Fonte do Sr. Theodoro I: dois lugares na bacia rasa, separada do tanque.
- Cada ponto é de um gato por vez. Ficar sem comer não muda nada no gato.

## Feira

- Todo sábado à noite (`Fair.cs`, dia 1 é segunda). A mesa e as luzes só aparecem nessa hora.
- Sentar num banco da praça no sábado, antes da noite, pergunta se quer esperar a feira. Dormir com a feira aberta avisa.
- `Adopter` liga um tutor a um único gato, pelo `id`. Não há sorteio. Exige feira aberta, gato acolhido, solto e saudável.
- Ainda não há nenhum `Adopter` na cena: as pessoas da feira dependem da história, a escrever com o autor.
