# Preparação para PC e Nintendo Switch 1

O jogo roda hoje no **PC com Windows**. Para o Switch 1 existe **preparação genérica**: nada foi compilado, rodado ou medido num Switch. Isso depende de acesso oficial de desenvolvedor da Nintendo, do módulo da Unity para o console e de um aparelho de desenvolvimento.

## 1. Inventário e riscos

| Item | Estado | Risco no Switch 1 | O que foi feito |
|---|---|---|---|
| Versão | Unity 6000.4.5f1, URP 17.4, Direct3D 11 no Windows | O módulo do console pode pedir outra versão da Unity | Anotado; nenhuma troca |
| Cenas | `Titulo`, `Greybox_Rua`, `Floresta`, `Cidade`, montadas por `GreyboxBuilder` | Baixo | Todas no build |
| Arquivos (save, opções, fotos) | Acesso a disco em três scripts | Alto: o console tem armazenamento próprio | Reunido em `Disk.cs`, o único ponto a trocar |
| Pacote de IA do editor | Os shaders de cálculo do pacote entravam no jogo | Médio: peso e recursos que o console pode não ter | Shaders tirados do build por `StripUnused.cs`. `DirectML.dll` ainda acompanha a versão de Windows |
| Vídeo da tela inicial | MP4 de 22 MB | Médio: formato e decodificação variam | Já existe reserva: se não começar em 4 s, abre com a capa parada |
| Grama | Muitos tufos desenhados por instância | Alto para a placa do Switch | Perfil `Mobile` já usa 60% da densidade |
| Efeitos de tela | Perfil PC usa textura de profundidade, cópia da cena, oclusão e MSAA 4x | Alto | Perfil `Mobile`: sem os três primeiros, MSAA 2x, sombra 1024 até 24 m |
| Tarefas em outra linha de execução | Grama e gravação do PNG | Baixo | Mantido |
| Comandos | Input System, por intenção, em `Controls.cs` | Baixo | Símbolos de Switch já existem; falta conferir com o controle real |
| Caminhos fixos no PC, chamadas de Windows, rede | Nenhum nos scripts do jogo | Nenhum | Conferido por busca |
| Objetos que sobrevivem à troca de cena | `Sound`, `Wind` e `Loading` (que se destrói) | Baixo | Teste conta um de cada depois das trocas |
| Compilação | Mono no Windows | Consoles usam IL2CPP | Não testado: o módulo IL2CPP não está instalado e nada foi instalado |
| Identidade | Empresa `lz.fernandes`, produto `Whiskers`, identificador `com.lzfernandes.whiskers` | Loja e pasta do save | Mudou em 25/12/2026. Na primeira abertura, `Disk.MoveIn` copia save, opções e fotos da pasta antiga para `LocalLow/lz_fernandes/Whiskers`. O título na loja pode ganhar subtítulo sem mexer nisto |

## 2. Mudanças feitas

- **Carregamento:** toda tela de carregamento fica no mínimo 5 s visível, com progresso real.
- **Viagem:** o barco segue até perto do horizonte antes da tela. A rota ficou mais longa nas três cenas.
- **Arquivos:** save, opções e fotos passam por `Disk.cs`. Opções também são gravadas por troca, então uma queda no meio não estraga o arquivo.
- **Controle:** o botão "Mover: 1 por vez", no baú, só era alcançável com mouse. Agora o direcional chega nele.
- **Som:** músicas por lugar, ambientes, passos, interface e vozes, com volume próprio para cada grupo (`docs/audio.md`).
- **Céu:** a fileira de nuvens do horizonte tinha um corte reto, visível no novo percurso do barco. Agora fecha em volta.
- **Build:** shaders do pacote de IA do editor não entram mais no jogo.
- **Licenças:** `LICENSES.md`.

## 3. Controles e interface

- Nenhuma tela depende só do mouse. O teste usa um controle virtual e tenta alcançar cada botão pelo direcional: mochila, pausa, configurações, celular (4 apps e início), cama, baú, embarque, notebook, bancada da praça, roda do gato e câmera.
- Toda tela abre com foco, e B volta. No celular, B volta primeiro para o início dele.
- Símbolos trocam sozinhos entre teclado e controle. Há nomes de Xbox, PlayStation e Switch.
- Menor letra: 18 px em 1080p. Em 720p isso vira 12 px, pequeno para uma tela portátil. A opção "Tamanho da interface" (125% e 150%) resolve e foi conferida em 1280×720, 1280×800 e 3440×1440. Num portátil, o padrão deveria começar em 125%.
- Contraste do texto secundário: 11:1 sobre o papel.

## 4. Como funciona o mínimo de 5 segundos

O único número é `Loading.MinimumSeconds`.

1. A contagem começa quando a tela termina de aparecer, não quando a leitura começa.
2. A cena é lida em segundo plano e fica pronta, mas desligada: a Unity para em 90%.
3. Ela só liga com a leitura pronta **e** os 5 s cumpridos (`Loading.MayActivate`).
4. Se a leitura passar de 5 s, a tela fica só até terminar, sem espera extra.
5. O fio mostra o menor valor entre o que foi lido e o tempo cumprido. 100% só com a cena pronta.
6. Leitura que termina antes do fade não mostra tela nenhuma: isso só pode acontecer ao voltar para a tela inicial.

Um segundo pedido durante um carregamento é ignorado. Cena que não existe gera aviso com texto claro, registro no log e devolve o jogo.

## 5. Cenas e transições testadas

- Jogo novo, continuar, ilha → floresta → cidade → floresta → menu → ilha, ilha → cidade → ilha, noite sem barco, dormir e continuar.
- Conferido em cada viagem: embarque, barco sem salto, distância antes da troca, dica, chegada no píer, controle devolvido, período que passa uma vez só, dinheiro e gato na caixa.
- 144 de 146 verificações passaram. As 2 restantes entregavam a Mel suja, o que a regra nova recusa de propósito: o teste é que estava velho.
- Um só objeto de som e um só de vento depois das trocas de cena.
- **Não testado:** controle físico, TV, leitura lenta de verdade (só a regra, por teste automático) e falta de espaço em disco.

## 6. Medidas

Medidas de 24/12/2026, antes da ilha nova, dos canteiros, do cabelo novo e dos interiores: **precisam ser refeitas**.

Notebook com i5-13420H e RTX 4050, versão de desenvolvimento do jogo compilado, sem limite de quadros, 3 s por ponto. O monitor estava em pé: 1080×1920 tem os mesmos pixels de Full HD.

| Lugar | PC, 1080×1920: FPS / pior 1% | `Mobile`, 1080×720: FPS / pior 1% |
|---|---|---|
| Casa, manhã | 170 / 9,1 ms | 229 / 6,4 ms |
| Píer, manhã | 168 / 8,6 ms | 220 / 6,7 ms |
| Rua, andando | 215 / 7,3 ms | 283 / 5,2 ms |
| Praça, noite | 180 / 8,2 ms | 228 / 6,2 ms |
| Floresta | 192 / 8,6 ms | 330 / 5,0 ms |
| Cidade | 209 / 8,0 ms | 295 / 5,4 ms |

- Memória do processo: 725 a 797 MB. Memória de vídeo: 315 a 327 MB no perfil PC e 174 a 184 MB no `Mobile`, na ilha.
- Lixo de memória: cerca de 1 KB por quadro, com picos de 13 a 22 KB. No editor eram 9,7 KB por quadro.
- Tirar foto: quadro de 14 a 22 ms no clique. Eram 37 ms, medidos no editor.
- Leitura das cenas: até 0,35 s. Ligar a cena: 0,06 a 0,31 s. A espera de 5 s é toda por escolha.
- Depois de cinco trocas de cena, a memória de vídeo voltou ao mesmo valor. A do processo subiu cerca de 70 MB e merece uma medida mais longa.

**Estes números são de um PC. Não dizem quantos quadros por segundo o jogo faria num Switch.**

## 7. Pronto para PC

Teclado, mouse e controle pelo Input System; tela cheia ou janela; tamanho de letra; save com cópia de segurança; três lugares; carregamento e som.

## 8. Preparado para o Switch 1, sem teste

Perfil `Mobile` já escolhido para o console, símbolos de Switch, um só ponto de acesso a arquivo, botão Sair e opção de tela cheia escondidos em console, e nenhum caminho fixo ou chamada de Windows no jogo.

## 9. Depende de acesso oficial e de aparelho

- Conta de desenvolvedor Nintendo, módulo da Unity para o console e aparelho de desenvolvimento.
- Trocar `Disk.cs` pelo armazenamento do console, com o usuário escolhido no sistema.
- Compilar com IL2CPP e conferir os shaders na placa do console.
- Formato do vídeo da tela inicial.
- Qualidade, resolução e quadros por segundo no portátil e na TV.
- Regras de publicação: suspender, trocar de controle, nomes oficiais dos botões. Só dá para conferir com a documentação fechada.

## 10. Problemas restantes e próximos passos

1. **Processador:** a casa e o píer usam de 280 a 495 trocas de material por quadro. É o primeiro ponto a investigar num console.
2. **Grama:** segundo ponto. A densidade é fácil de baixar, mas só vale com medida no aparelho.
3. **Sincronização vertical:** ligada por padrão no PC desde 25/12/2026, com opção de desligar em Som e tela (`Prefs.Pace`).
4. **Memória do processo:** medir uma sessão longa.
5. **Nome da empresa e do produto:** definir antes da primeira versão pública e migrar o save.
6. **Sons e músicas:** o autor escolheu o tema do menu, o passo na grama e o sino da loja. O resto foi conferido só por programa e falta aprovar de ouvido.
7. **Coruja:** ficou de fora. Três tentativas não soaram como coruja.
