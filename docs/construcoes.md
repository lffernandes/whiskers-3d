# Construções: padrão visual e técnico

Complementa `identidade-visual.md`, que continua mandando. Código em `Assets/Editor/GreyboxBuilder.Fachada.cs`.

## O que faz cada prédio ser reconhecido

| Prédio | Parede | Cobertura | Marca |
|---|---|---|---|
| Casa da Izzy | reboco amarelo (a mais amarela da ilha) | duas águas, telha terracota, água-furtada | fio vermelho, placa redonda |
| Casa da Dona Cida (na cidade) | reboco lilás | duas águas, telha verde-azulada | venezianas verdes, cantos brancos |
| Casa vizinha | tijolo pintado de verde | duas águas, telha marrom | venezianas e chaminé terracota |
| Mercado | reboco creme | platibanda reta | toldo verde |
| Pet Shop | reboco azul-claro | platibanda reta | toldo azul |
| Veterinário (na cidade) | reboco branco | platibanda com degrau | toldo azul-claro, cerâmica por dentro |
| Padaria | tijolo claro | empena virada para a rua | chaminé do forno, toldo salmão |
| Farol | faixas vermelhas e brancas | cúpula escura | visto só de longe: poucos detalhes |

## Regras

- Tudo fosco, sem metálico. Relevo só sugerido: tijolo 0,45, reboco 0,6, madeira 0,7.
- Toda parede tem embasamento escuro (0,3 m) embaixo e beiral ou cornija em cima. Nada termina seco no chão ou no céu.
- Toda abertura tem moldura branca (`Caixilho`), a mesma em todos os prédios.
- Sombra de parede é lilás clara (`#CDBCCB`). A sombra padrão, mais forte, deixava o creme roxo.
- Desgaste: manchas largas e fracas no reboco. Sem descascado repetido, que virava bolha oval.
- Por dentro: meia parede revestida até 1,12 m. Cerâmica no mercado e no veterinário, madeira no pet shop e na casa da Dona Cida.
- Luz de loja `#FFF1DC`, intensidade 1,9. Acima disso a parede branca estoura.

## Textura

- `Part` troca o cubo por uma caixa com quina gasta (até 3,5 cm) e a medida da textura em metros no canal `TEXCOORD3`. O `WhiskersToon` usa essa medida, então telha e tijolo acompanham a peça girada ou inclinada.
- Malha sem esse canal continua na projeção pelo mundo, como antes.
- Telhado inclinado precisa de `Soften(peça, tamanho, Tile...)` para a fiada acompanhar a água.
- As pinturas são geradas por `Art/painted_textures.py`. Nenhuma textura externa entrou nesta etapa.
- Importação: compressão HQ, mipmaps Kaiser, trilinear, anisotropia 4 (`ArtTextureImport.cs`).

## Custo

`Merge` junta as peças de mesmo material e mesmo lado do prédio. Peça nova na parede ou no telhado entra na lista de `Finish`, senão não some quando a Izzy entra.

## Dá para entrar ou não

| Sinal | Aberta (tem `Interior`) | Fechada |
|---|---|---|
| Porta | aberta, com capacho | fechada, sem capacho |
| Janelas | vidro quente o dia todo, acesas à noite | vidro escuro; veneziana ou persiana fechada |
| Luz | lampião e luz na soleira à noite | apagada |
| Loja | cavalete ABERTO | placa FECHADO |

A casa da Izzy segue a mesma regra, com a arandela dela no lugar do lampião. Prédio novo passa `enterable` para `Building` e recebe os sinais sozinho.

## Lotes e cantos da ilha

- Cada casa tem um lote fechado por cerca (`Lot` e `Fence` em `GreyboxBuilder.Ilha.cs`), com uma abertura no caminho da porta. A casa da Izzy tem murinho amarelo com portão na frente e cerca branca no resto. Loja tem adro de pedra no lugar do lote.
- Rua de 3,1 m com calçada de 1,1 m de cada lado. Poste fica na grama, junto da calçada.
- Cantos: mirante, laguinho, pomar, horta, fogueira, canoa, guarda-sol, piquenique. Poucos objetos por canto, com chão próprio e lugar livre para andar. Peças em `Art/ilha_build.py`.

## O que sai da frente da Izzy

- Dá para entrar: de fora a casa é sólida. Se ela tapa a Izzy, abre igual a quando ela entra e mostra os móveis do térreo; só a parede do fundo fica translúcida (`HouseShell` + `TopDownCamera` + `Interior.Peek`).
- Telhado e paredes do lado da câmera clareiam até sumir, em pouco mais de meio segundo, sem borda nem granulado. Sombra do telhado, luz de dentro, placa e parede do fundo vão no mesmo compasso (`Interior`, `SeeThrough`).
- Não dá para entrar: a construção inteira fica translúcida (70%), igual a árvore, moita e poste, e deixa ver o chão. `WhiskersVeil` desenha antes só a profundidade: ela vira uma camada única, sem o miolo aparecer. Material usado em construção precisa de um shader com `_See` (Toon, Glow ou Sign).

## Interiores

Móveis e produtos: `Art/interior_build.py` gera `Assets/Art/Interiores`, e `GreyboxBuilder.Interiores.cs` (lojas) e `GreyboxBuilder.Casa.cs` (casa) põem no lugar. A cor vem do nome do material. Antes e depois: `docs/direcao/provas/interiores-antes-depois.jpg`.

- Um ponto de destaque por lugar: bancada de frutas no mercado, estante de brinquedos e torre de gato no pet shop, armário de vidro e mesa de exame no veterinário, sala e canto dos gatos na casa, cama no quarto.
- O produto fica na parede que olha para a câmera. No pet shop é a do norte: encostada no fundo, a estante aparecia de lado.
- Nada alto entre a câmera e o chão onde a Izzy anda. Luz de sala é abajur de mesa.
- O pet shop mostra o que vende. No mercado, só a ração é compra: frutas, pães e latas são decoração.
- O balcão guarda o ponto de compra. Mudar a posição dele muda o mapa e a distância de uso.
- Móvel barra na altura da cintura (`Movel`), senão a Izzy sobe nele como degrau.
- Sofá, colcha e tapetes têm material próprio (`SofaCasa`, `ColchaIzzy`, `TapeteSala`, `TapeteQuarto`), trocado pela personalização. O resto do móvel não muda.
- Pano usa a textura `Tecido`; madeira usa `Madeira`; móvel pintado usa `Reboco` leve.
