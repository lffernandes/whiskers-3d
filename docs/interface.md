# Interface, controles e menus

Capturas: `Art/Interface_previas/`. UI Toolkit montado por código (`Ui.cs` + `Assets/UI/Whiskers.uss`), como já era no projeto.

## Onde fica cada coisa

| Arquivo | Papel |
|---|---|
| `Controls.cs` | Comandos por intenção, símbolo da tecla em uso, troca e restauração |
| `Prefs.cs` | Preferências de quem joga (`settings.json`, separado do save) |
| `Ui.cs` | Peças prontas, pilha de telas, foco, avisos |
| `Disk.cs` | Único lugar que lê e grava arquivo: jogo salvo, opções e fotos |
| `Sound.cs` | Músicas, ambientes, efeitos e o mixer; ver `docs/audio.md` |
| `Menus.cs` | Menu principal, primeira abertura, pausa, configurações, créditos |
| `TitleArt.cs` | Arte animada da tela inicial: vídeo em ciclo e capa parada (fonte em `Art/Titulo`) |
| `Loading.cs` | Abertura do jogo, única troca de cena e a tela do gatinho com o novelo |
| `Hud.cs` | HUD da exploração |
| `BagScreen.cs` | Tela da mochila (as regras seguem em `Inventory.cs`) |
| `Dialogue.cs` | Conversa |
| `Journal.cs` | Gatos conhecidos e falas ouvidas (vão no save); aparecem no app Diário do celular |

## Regras

- Nenhum script lê tecla direto: use `Controls`. Texto com tecla: `Controls.Fill("Aperte {Inventory}")`.
- Tela nova: `Ui.NewScreen(icone, titulo, voltar)` e `Show(true/false)`. Voltar, foco e rodapé já vêm prontos.
- O aperto que abre uma tela nunca escolhe algo nela (`Ui.Gate`).
- Fio vermelho separa o título em toda tela. Estado nunca é só cor: tem palavra, ícone ou contorno junto.
- Letra mínima 18 px em 1080p; margem do HUD 40 px.

## Casa da Izzy (interações e cores)

- Todo ponto de uso herda de `Spot` (alcance, andar, aviso da tecla): `Home` (cama), `Ferry` (barco), `Chest`, `CatCorner`, `DecorStation` (notebook da sala e bancada da praça), `Shelter`, `FoodBowl`, `PlazaBoard` e `Adopter` (praça).
- Períodos (`GameTime`): nada passa sozinho. Duas ações mudam a hora: encerrar uma saída (manhã → tarde → noite) e dormir (também um período por vez; só dormir à noite vira o dia). Exceção: no sábado, esperar a feira no banco da praça leva à noite do mesmo dia.
- Viagem: só de barco (`Ferry`), pelo píer da ilha, pelo píer da floresta ou pelo cais da cidade. Só de manhã ou à tarde e sem gato da casa na caixa (`Worlds.Blocked`).
- Três lugares: ilha, floresta e cidade. Floresta e cidade se ligam sem passar o tempo; só escolher a ilha encerra.
- Cena da viagem: segura no balaústre, embarca pelo patamar fixo do píer, senta, conduz, a câmera acompanha; o barco segue até perto do horizonte e a tela de viagem só entra depois de 62 m de rota (`Ferry.FadeAt`). Do outro lado ela chega sentada no barco, encosta nas defensas e desce pelo patamar. Píer, patamar, defensas e nó das cordas nunca se mexem; só o barco, a água e a ponta solta da corda. Dá para pular depois de 0,6 s. Rotas, pontos do píer e câmera de cada lugar: `Ferry.Dock`, montado em `GreyboxBuilder.Barco.cs` e `GreyboxBuilder.Floresta.cs`.
- Entrar no jogo é sempre dentro de casa, na ilha. Quem saiu do jogo fora da ilha (`SaveData.outing`) volta para casa no mesmo período, com aviso: só chegar de barco gasta o período.
- Tela de viagem: ilustração e dica do lugar (`Worlds.art`, `Worlds.tips`), composição em `.loading--<lugar>`. Artes em `Resources/Viagem`, geradas por `Art/Titulo/viagem.py`. Dica só de regra que existe.
- Tempo de tela: quem aparece fica no mínimo 5 s visível. O único número é `Loading.MinimumSeconds`. A cena só liga com tudo lido e esse tempo cumprido (`Loading.MayActivate`); se a leitura passar de 5 s, não há espera extra.
- Voltar: a tela avisa o próximo período, `SaveGame.Leave` grava "voltou" e o período novo no mesmo arquivo (`SaveGame.Stamp`) e só então troca de cena. Cena de fora não tem casa nem gatos da ilha: o save copia os que carregou.
- Gato resgatado viaja na caixa: cada lugar tem uma cópia dele (`StreetCat.visitor`) que só aparece se chegar com a Izzy. Gato da casa não sai da ilha.
- Entrega: na cidade, falar com o tutor (`Tutor`) levando o gato certo (`StreetCat.id` = `Request.catId`), de manhã ou à tarde. Foto não é exigida.
- Cama: passa um período, com confirmação, e grava o save. De manhã a ação se chama `Descansar`; à tarde e à noite, `Dormir`. Só na virada do dia aparecem o resumo de ontem e as notícias dos canteiros.
- Destinos em `Worlds.All`. `Floresta` e `Cidade` estão abertas e cruas (`GreyboxBuilder.Floresta.cs`). Mundo bloqueado fica sem nome no código; a tela mostra `???`.
- Notebook: só as melhorias da casa (térreo e quarto).
- Baú: regras em `Inventory.Store/Retrieve`, sem limite. Lanterna e item em uso não entram.
- Canto dos gatos: `CatCorner.For` decide. Só sujeira leve e ferimento leve (gasta um curativo). Mel nasce com sujeira pesada, Fumaça com leve.
- Cores: opções em `GreyboxBuilder.Decor.cs`, a primeira é a do começo, `level` = gatos devolvidos. Cada superfície tem material próprio.
- Dois andares: `Interior` esconde o andar de cima quando ela está embaixo e só abre o que está entre ela e a câmera.
- Regras cobertas por `HouseRulesTest`.

## Tela inicial e carregamento

- Quatro cenas: `Titulo` (câmera, painel e `Menus`, sem 3D), `Greybox_Rua` (ilha), `Floresta` e `Cidade`. Trocar de cena é só por `Loading.Go`.
- Play na Unity abre sempre no título, qualquer que seja a cena aberta. Para cair direto na cidade: `Whiskers > Play abre na tela inicial` (desmarcar).
- Ordem: `Menus.Start` chama `Loading.Boot`, que cobre a tela e espera `Menus.Prepare` (imagens, som e vídeo andando); a escolha vai por `SaveGame.Enter(novo?)`; a cidade monta embaixo do papel; `Loading.Busy` só cai depois do fade, e aí a Izzy anda.
- Continuar só funciona quando `SaveGame.Peek()` consegue ler o save. Save que não abre: botão apagado com o motivo.
- Novo jogo com save pergunta antes. O save antigo só sai depois que a cidade abriu e o novo foi gravado. Save ilegível vira `save.json.ilegivel-data`, nunca é apagado.
- Falha ao abrir (cena, save ou montagem): `Loading.Trouble` leva o aviso ao menu, com tentar de novo ou ficar. Nada é gravado nesse caminho.
- Na primeira abertura as configurações vêm antes do menu (`Prefs.welcomed`), uma vez só.
- O fio mostra o menor valor entre o progresso da Unity e o tempo mínimo (`Loading.Shown`): nunca passa do que foi lido. Até 90% enquanto lê, e 100% só com a cidade pronta (grama inclusive). Na abertura, cada recurso pronto é um passo e o vídeo andando é o último. Carregamento mais rápido que o fade não mostra o gatinho. A suavização pode atrasar, nunca adiantar.
- `Brilho das luzes` e `Foco suave` (Conforto) desligam o halo da noite e o fundo desfocado. Detalhes em efeitos-visuais.md.
- `Reduzir animações` ou `Balanço da câmera` desligado trocam o vídeo do título pela capa parada. Ele roda mesmo sem foco, a 30 fps. Se não começar em 4 s, abre com a capa. `skipOnDrop` do vídeo fica desligado: ligado, o vídeo às vezes nunca anda.
- Volumes: geral, música, efeitos, ambiente, interface e vozes dos gatos.

## Controles padrão

| Ação | Teclado | Controle (Xbox) |
|---|---|---|
| Andar | W A S D | Analógico esquerdo |
| Interagir | E | A |
| Correr / Agachar | Shift / Ctrl | RT / LT |
| Item rápido: usar, anterior, próximo | R, 1, 2 | B, LB, RB |
| Mochila / Celular / Diário | Tab / Q / J | View / Y / direcional esquerdo |
| Câmera / Ver de perto / Lanterna | F / V / L | X / direcional baixo / direcional cima |
| Lanterna: guardar, apontar | segurar L, mouse | segurar direcional cima, analógico direito |
| Pausa | Esc | Menu |
| Câmera: fotografar, publicar, aproximar, afastar | E, P, =, - | A, Y, RB, LB |
| Menus: escolher, voltar, trocar aba | Enter ou E, Esc, PgUp/PgDn | A, B, LB/RB |

Tudo acima da linha "Menus" pode ser trocado, menos os analógicos e o mouse. Tecla já usada: as duas ações trocam entre si.
