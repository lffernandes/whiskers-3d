# Canteiros dos gatos

A Izzy planta graminhas e catnip para os gatos. Regras em `Garden.cs` (`Plot`), vaga em `PlantSpot.cs`, ações em `Interactions.cs` (`PlantFlow`, `WaterFlow`, `HarvestFlow`).

## Onde

Quatro canteiros de três vagas, todos com regador próprio: `praca_leste` e `praca_norte` na Praça dos Gatos, `casa_sul` e `casa_norte` no quintal da Izzy. Cada vaga guarda o próprio estado.

## Regra

- Uma semente por vaga. A semente só sai da mochila quando a mão chega na terra.
- Regar atende todas as vagas com sede daquele canteiro. Vale até o dia virar; repetir não acelera.
- Só a virada do dia conta, quando a Izzy dorme à noite (`GameTime.Sleep` chama `Garden.Night`, uma vez por dia). Viagem, descanso e troca de período não contam.
- Sem água a planta espera. Nunca morre nem volta atrás.
- Na praça, os gatos comem a planta pronta: três porções (`bites`), e no fim a vaga aceita outra semente. Quem está comendo ou colhendo reserva a planta. Ver [praca.md](praca.md).
- Colher dá o produto e libera a vaga no mesmo quadro.

## Números

`Assets/Art/Horta/Resources/Cultivo.asset` guarda dias (`nights`), rendimento (`yield`) e os modelos das quatro etapas. O construtor da cena só preenche o que falta, então ajuste lá.

| Planta | Dias com água | Rende |
|---|---|---|
| Trigo | 2 | 1 graminha de trigo |
| Aveia | 2 | 1 graminha de aveia |
| Milho | 3 | 1 graminha de milho |
| Catnip | 4 | 1 catnip |

Depois de comer catnip, o gato rola de barriga para cima e deita ronronando (`CatPartner.Frolic`).

Preços das sementes e confiança que cada produto dá ficam em `Items.cs`.

## Arte

`Art/horta_build.py` gera os modelos e `Art/horta_icones.py` os ícones. Depois, reconstruir a cena.
