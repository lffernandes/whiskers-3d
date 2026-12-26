# Auditoria de direção do Whiskers 3D (Etapa 0)

24/12/2026. Nada do jogo foi alterado: nem código, cena, material, prefab, animação ou áudio. Este documento e as imagens em `provas/` são os únicos arquivos novos.

## 1. Resumo executivo

A base de movimento está boa. Izzy, cabelo, saia, gatos e barco já têm aceleração, atraso e assentamento. O que falta é **direção nos momentos que contam a história**.

1. **O jogo é quase mudo.** Não há som de passo, ambiente, música nem interface depois da tela inicial. Existem 6 sons curtos.
2. **A câmera não participa.** No carinho, na caixa e na entrega ela fica a 11 m, igual a quando a Izzy anda. O gato ocupa 3,7% da altura da tela e, com a Izzy ao sul dele, some atrás dela.
3. **A recompensa não fecha.** A entrega, que é o ponto alto do jogo, dura 2,5 s, sem som. A Dona Cida não reage e a Mel mal aparece.
4. **A noite apaga quem importa.** Fora do poste e sem lanterna, a Izzy fica quase preta e a Mel não se lê.
5. **Há dois defeitos claros no modo foto.** A saída mostra um quadro escuro, de dentro da cabeça da Izzy, e a entrada deixa o gato fora do quadro.

Ordem proposta: a do seu prompt, sem trocas. A única sugestão é ouvir os candidatos de som durante a fase 1, porque aprovar som depende de você e não do código.

## 2. Estado do projeto

| Item | Situação |
|---|---|
| Branch | `feat/mar-e-floresta`, 8 commits à frente do remoto, sem push |
| Alterações pendentes | nenhuma antes desta auditoria |
| Unity | 6000.4.5f1, URP 17.4.0, Input System 1.19.0, AI Navigation 2.0.12, Timeline 1.8.12, sem Cinemachine |
| Cenas | `Titulo`, `Greybox_Rua` (ilha, a principal), `Floresta` e `Cidade` (cruas) |
| Personagens em uso | Izzy V4 e morador V4 (arte aguardando aprovação), gatos V6, Dona Cida V3 |
| Pós-processamento | só uma vinheta quente de 0,22 (`GreyboxBuilder.cs`, `WarmVignette`) |

### O que falta ou diverge
- **GDD:** é citado nos docs e no código, mas não está no repositório. Não usei nada dele além dessas citações.
- **`LICENSES.md`:** não existe. Há só `Assets/ThirdParty/Quaternius/UAL/License.txt` (CC0) e `Assets/UI/Fonts/MaterialSymbols_LICENSE.txt`. A origem de `tema.wav` não está escrita em lugar nenhum do repositório.
- **Pelo dos gatos:** `estilo-gatos.md` pede pelo com textura e tufos; `identidade-visual.md` pede "zero fio individual" e "textura quase zero". Vale o mestre.
- **Hora dourada:** o mestre diz "hora dourada permanente", mas o jogo tem manhã, tarde e noite aprovadas. Precisa de uma linha sua no mestre.
- **Versões:** `estilo-izzy.md` cita o gerador V3 e `estilo-gatos.md` cita `cat_v3_build.py`; em uso estão V4 e V6.
- **"Dono":** o prompt mestre usa a palavra. Aqui e no jogo vale sempre tutor ou tutora.

## 3. Como foi medido

Joguei o ciclo inteiro por roteiro numa cópia de teste, com passo fixo de 30 quadros por segundo, e li o código dos cinco pilares.

- **O que não foi medido:** FPS do executável, Switch, controle físico e som ouvido numa caixa de som. Não gravei vídeo; há sequências de fotos.
- **Câmera e lados:** no roteiro a Izzy chega ao gato pelo sul, que é o pior caso. Por isso repeti o carinho pelos quatro lados.
- **Cortina do sono:** fica em outra camada e não sai nas fotos. Conferi essa parte só pelo código.
- **Tempo de desenho (editor, 1080p, casa da Izzy):** 9,8 ms de manhã, 13,2 ms à tarde e 10,6 ms à noite. Serve para comparar antes e depois, não como FPS.

Provas: [luz](provas/luz-tres-periodos.jpg), [carinho](provas/carinho-quatro-lados.jpg), [caixa](provas/caixa-sequencia.jpg), [foto](provas/camera-foto-entra-e-sai.jpg), [entrega](provas/entrega.jpg), [etiquetas](provas/etiquetas-e-avisos.jpg).

## 4. Achados por momento

Tipo: **D** defeito, **R** refino, **N** ideia nova (só com aprovação). I = impacto, E = esforço, K = risco (A alto, M médio, B baixo). Caminhos em `Assets/Scripts/`.

### Explorar
| # | Pilar | Tipo | O que o jogador percebe | Evidência | I/E/K | Depende | Correção | Prova |
|---|---|---|---|---|---|---|---|---|
| 1 | Som | D | A Izzy anda sem som nenhum | `Footsteps.cs:33` procura `Resources/Passos`, que não existe: 0 clipes nos 3 pisos; `:79` sai em silêncio | A/B/B | aprovar som | 4 a 6 clipes por piso; o código já varia tom e volume | vídeo 10 s nos 3 pisos |
| 2 | Som | D | Ilha sem mar, vento, pássaro nem noite; "Ambiente" e "Música" não mudam nada durante o jogo | nenhuma fonte tocando nos 3 períodos; os dois volumes só são lidos em `Menus.cs:75-76` | A/M/B | aprovar som | camada por lugar e período, com fusão de 2 s | vídeo por período |
| 3 | Luz | R | À noite, fora do poste, a Izzy vira um vulto e o gato some | `GameTime.cs:47`, lua 0,12; prova luz (sem lanterna) | A/M/M | fase 1 | piso de luz só no material dos personagens | antes e depois, 3 lugares |
| 4 | Movimento | R | Grama e árvores balançam sem parecer o mesmo vento | `WhiskersGrass.shader` (onda a 1,12 rad/s, numa direção) e `WhiskersToon.shader` (0,9 rad/s, outra); força constante, sem rajada | M/M/M | 0 | um vento global para grama, copa, cabelo e bandeira | vídeo 10 s |
| 5 | Interface | R | Missão, etiqueta do gato e "[E]" aparecem do nada | `Ui.cs:271` troca `display`; `Hud.cs:99`, `StreetCat.cs:251-260` | M/B/B | 0 | usar o `Ui.Fade` que já existe, 0,15 s | vídeo 5 s |

### Encontrar o gato e ganhar confiança
| # | Pilar | Tipo | O que o jogador percebe | Evidência | I/E/K | Depende | Correção | Prova |
|---|---|---|---|---|---|---|---|---|
| 6 | Câmera | R | O gato é pequeno demais para ler orelha, rabo e olhar | gato com 3,7% da altura da tela, Izzy com 12,9% | A/M/M | fase 1 | aproximar de 11 para 8,5 m perto do gato | antes e depois |
| 7 | Interface | R | Até 5 etiquetas empilhadas em cima do gato | prova etiquetas; `StreetCat.cs`, `LateUpdate` | M/M/B | 6 | com o gato perto, só confiança e tecla; saúde vira ícone | captura |
| 8 | Som e movimento | R | Passar de 70 de confiança só troca o texto e a cor da barra | `StreetCat.cs:265`, sem evento nem gesto | A/M/B | aprovar som | gato pisca devagar e se aproxima meio passo; nota curta | vídeo 5 s |
| 9 | Interface | R | A barra de confiança é cor de mel, fica verde aos 70 e só avermelha quando o gato se assusta | `.bar` em `Whiskers.uss:151-153`; o mestre reserva o vermelho para o vínculo | M/B/B | sua escolha | encher em vermelho; susto com ícone e tremor | captura |

### Fazer carinho, cuidar e pôr na caixa
| # | Pilar | Tipo | O que o jogador percebe | Evidência | I/E/K | Depende | Correção | Prova |
|---|---|---|---|---|---|---|---|---|
| 10 | Câmera | D | Vindo do sul, 5,5 s de carinho e 7,1 s de caixa acontecem escondidos atrás da Izzy | provas carinho e caixa; `Interactions.cs:610` mantém o lado de chegada | A/M/M | fase 1 | se ela estiver entre a câmera e o gato, chegar pela lateral | 4 lados, gato visível em todos |
| 11 | Câmera | R | O gesto de afeto tem o mesmo quadro de uma caminhada | FOV 45 e 11,6 m durante o carinho; já há enquadramento de dupla em `TopDownCamera.cs:22`, usado só na conversa | A/B/B | 10 | reusar o enquadramento de dupla | vídeo 8 s |
| 12 | Som | R | Pano, toque e trinco iguais em ações diferentes | 6 arquivos para 25 chamadas; `patinha` em 11, `pano` em 8; `Interactions.cs:772` sem variação de tom | M/B/B | aprovar som | 3 variações e tom de ±6% | vídeo |

### Fotografar
| # | Pilar | Tipo | O que o jogador percebe | Evidência | I/E/K | Depende | Correção | Prova |
|---|---|---|---|---|---|---|---|---|
| 13 | Câmera | D | Um quadro escuro ao sair da câmera | prova foto, 5ª imagem; `PhotoMode.cs:124` religa o corpo com a câmera ainda nos olhos | A/B/B | 0 | manter o corpo oculto até 1,1 m, como o `ViewMode` já faz | sequência sem quadro escuro |
| 14 | Câmera | D | Ao abrir a câmera perto do gato, ele fica fora do quadro | prova foto, 2ª e 3ª imagens; inclinação fixa de 20° em `PhotoMode.cs:128` | A/B/B | 0 | abrir já mirando o gato mais próximo à frente | gato no quadro a 1, 2 e 4 m |
| 15 | Som e movimento | R | Clicar não parece tirar foto: sem obturador, e a polaroid surge pronta | nenhum som em `PhotoMode.cs`; `:279` sem transição | A/M/B | aprovar som | ver a ficha 3 | vídeo 5 s |
| 16 | Desempenho | R | Possível tranco no clique | o disparo ocupou 37 ms num quadro (editor), com imagem, PNG e gravação juntos | M/M/B | 15 | gravar o PNG fora do quadro do clique | tempo antes e depois |

### Publicar no Whiskbook
| # | Pilar | Tipo | O que o jogador percebe | Evidência | I/E/K | Depende | Correção | Prova |
|---|---|---|---|---|---|---|---|---|
| 17 | Movimento | R | Publicar só troca "foto boa!" por "publicada" | `Whiskbook.cs:102-107` | A/M/B | 15 | ver a ficha 4 | vídeo 6 s |
| 18 | Interface | R | A resposta da tutora chega como um aviso comum | `Whiskbook.cs:119`, 3 s fixos, mesmo aviso de item | M/B/B | aprovar som | "digitando" e som de mensagem próprio | vídeo |

### Transportar e entregar
| # | Pilar | Tipo | O que o jogador percebe | Evidência | I/E/K | Depende | Correção | Prova |
|---|---|---|---|---|---|---|---|---|
| 19 | Todos | R | O maior momento do jogo passa em 2,5 s, mudo e sem reação da tutora | prova entrega; `Tutor.cs:72` faz tudo num quadro; não há animação da Cida | A/A/M | fases 1, 2, 6 | ver a ficha 5 | vídeo 10 s |
| 20 | Interface | R | "Conversar" já aparece por cima do reencontro | prova entrega, 2ª imagem | M/B/B | 19 | segurar as dicas até a cena acabar | captura |
| 21 | Luz e forma | R | Um poste amarelo sólido marca a casa e some de uma vez | `GreyboxBuilder.cs:102-108`, `Tutor.cs:67`; o mestre pede fio vermelho no caminho | M/M/B | sua escolha | fio vermelho com novelo na porta | antes e depois |

### Dormir e avançar o dia
| # | Pilar | Tipo | O que o jogador percebe | Evidência | I/E/K | Depende | Correção | Prova |
|---|---|---|---|---|---|---|---|---|
| 22 | Som | R | A noite passa muda | 7,7 s sem fonte tocando; nenhum som em `Home.cs` | M/B/B | aprovar som | ambiente baixa, grilo, silêncio, pássaro | vídeo |
| 23 | Interface | R | O dia novo só mostra o nome do dia | `Home.cs`, `NextMorning` | M/M/B | 22 | uma linha com o que aconteceu ontem | captura |
| 24 | Movimento | N | A Izzy senta, mas não deita | `Interactions.cs:494` | M/A/M | animação nova | fora destas fases, salvo pedido seu | |

### Transversais
| # | Pilar | Tipo | O que se percebe | Evidência | I/E/K | Depende | Correção | Prova |
|---|---|---|---|---|---|---|---|---|
| 25 | Acessibilidade | D | "Reduzir animações" não alcança câmera, foto nem balanço das plantas | só 6 arquivos leem a opção, entre eles `Ferry`, `Lantern` e `Ui` | M/B/B | cada fase | a mesma opção passa a valer para todo efeito novo | 2 vídeos |
| 26 | Código | R | Nada visível; atrapalha calibrar | a mesma curva escrita em 11 arquivos ou mais; `MoveTowards` linear em porta, mãos e luzes | B/B/B | fase 1 | um só lugar para curva e duração, trocado ao mexer em cada parte | testes |
| 27 | Desempenho | R | Nada comprovado no jogo pronto | 9,7 KB de lixo por quadro no editor; quase tudo vem de `Viewable.cs:18` e `CatPartner.cs:20`, busca de componente ausente, custo que, pelo que conheço da Unity, só existe no editor | B/B/B | 0 | medir no executável antes de mexer | medição |
| 28 | Som | R | Interface muda | nenhum som em `Ui`, `Hud`, `Shop`, `Dialogue` | M/B/B | aprovar som | 4 sons: focar, confirmar, voltar, abrir | vídeo |

## 5. Não mexer

- Arranque, freada, giro e apoio dos pés da Izzy (`Izzy.cs`, `IzzyBody.cs`).
- Cabelo e saia: já têm atraso, limite, colisão e passo fixo.
- Direção da câmera: `Interior.cs` escolhe as paredes que somem supondo que ela olha para o norte. Podemos aproximar, não girar.
- Casas que abrem, árvores translúcidas, barco, mar, píer e carregamento.
- Regras de confiança, preços, controles, esqueletos, proporções e estilo dos personagens.

## 6. Fichas de direção

Valores são ponto de partida, para calibrar vendo. "Sai-entra" é lento nas duas pontas; "sai" chega macio.

### Ficha 1. Explorar a ilha
- **Intenção:** passeio calmo num lugar vivo.
- **Ponto focal:** a Izzy; depois, a próxima coisa interessante.
- **Movimento:** o andar fica como está. Rajada de vento a cada 8 a 14 s: sobe em 1,2 s, segura 0,8 s, assenta em 2,5 s. A grama vai primeiro, a copa 0,3 s depois, o cabelo junto com a copa.
- **Luz:** manhã e tarde ficam. À noite a Izzy nunca abaixo de 35% do brilho que tem de dia.
- **Câmera:** 11 m, sem mudança.
- **Som:** passo por piso; mar perto da praia; vento que cresce com a rajada; pássaro de dia, grilo à noite.
- **Interface:** dicas entram e saem em 0,15 s.
- **Prova:** vídeo de 10 s por período, com som.
- **Limites:** nada de item novo no cenário.

### Ficha 2. Encontrar, ganhar confiança, carinho e caixa
- **Intenção:** delicadeza; o gato decide.
- **Ponto focal:** o rosto do gato, depois a mão da Izzy.
- **Movimento:** no marco de 70, o gato para 0,3 s, pisca em 0,5 s e dá meio passo em 0,6 s; o rabo sobe 0,2 s depois do corpo. Na caixa, a porta abre em 0,45 s, passa 6° do ponto e volta em 0,2 s.
- **Luz:** a do período, com o piso de luz da ficha 1.
- **Câmera:** de 11 para 8,5 m a menos de 3 m do gato, em 1,2 s sai-entra. No gesto, 7 m com os dois no quadro, em 0,9 s. Volta em 1,4 s.
- **Som:** ronrom que cresce com o toque; uma nota no marco; trinco seguido de pano na caixa.
- **Interface:** só confiança e tecla. Barra vermelha enchendo em 0,25 s, se aprovada.
- **Prova:** quatro lados com o gato visível, mais vídeo de 8 s.
- **Limites:** não mudar ganho de confiança nem girar a câmera.

### Ficha 3. Fotografar
- **Intenção:** "peguei!".
- **Ponto focal:** o gato no visor.
- **Movimento:** clique, obturador fecha em 0,06 s e abre em 0,12 s. A polaroid sobe em 0,35 s, passa 3% do tamanho e assenta em 0,15 s; a imagem se revela em 0,8 s.
- **Luz:** sem clarão branco; o obturador é escuro.
- **Câmera:** entrada de 0,45 s já mirando o gato. Na saída, o corpo só volta a 1,1 m.
- **Som:** obturador no clique; papel quando a polaroid assenta; nota a mais se passar de 60.
- **Interface:** o visor entra em 0,2 s, junto com a câmera.
- **Prova:** sequência quadro a quadro da entrada e da saída, e vídeo de 5 s.
- **Limites:** a nota da foto não muda.

### Ficha 4. Publicar no Whiskbook
- **Intenção:** esperança; o pedido saiu para o mundo.
- **Ponto focal:** a foto, depois a resposta da tutora.
- **Movimento:** a foto sai do álbum e pousa no feed em 0,4 s; a linha vermelha costura as bordas em 0,7 s sai-entra; o carimbo da patinha cai em 0,12 s e assenta em 0,18 s. "Digitando" ocupa os 3 s que já existem.
- **Luz:** o mundo atrás escurece 15%, em 0,3 s.
- **Câmera:** parada.
- **Som:** linha no papel, carimbo e, depois, mensagem.
- **Interface:** o foco vai para o post publicado.
- **Prova:** vídeo de 6 s, com mouse e com controle.
- **Limites:** textos e regras de resposta ficam iguais.

### Ficha 5. Entregar
- **Intenção:** reencontro; o motivo do jogo existir.
- **Ponto focal:** Mel, tutora, Izzy, nessa ordem.
- **Movimento:** cerca de 7 s, e pode ser pulado. A caixa desce (1 s) e a porta abre. A Mel para 0,4 s, reconhece e corre. A Cida leva as mãos ao peito 0,2 s antes de a Mel chegar e se abaixa (0,8 s). A Izzy sorri e acena por último. Só então entra o dinheiro.
- **Luz:** a janela da casa esquenta 20% em 1,5 s.
- **Câmera:** de 11 para 6,5 m em 1,2 s, com a Izzy para o lado; respira 1 s no abraço e volta em 1,6 s.
- **Som:** silêncio curto, miado, ronrom, tema em 2 instrumentos por 6 s; moeda só no fim.
- **Interface:** tudo some em 0,2 s e volta depois do abraço, com o valor contando em 0,6 s.
- **Prova:** vídeo de 10 s com som e save conferido antes e depois.
- **Limites:** R$ 50 e a regra ficam. O jogo grava no início, como hoje: fechar no meio não perde nem repete a entrega.

### Ficha 6. Dormir
- **Intenção:** fechar o dia com calma.
- **Ponto focal:** o abajur e a Izzy.
- **Movimento:** o ritmo atual (7,7 s) fica.
- **Luz:** o abajur apaga em 0,5 s, antes da cortina.
- **Câmera:** aproxima de 11 para 9 m em 2 s.
- **Som:** ambiente baixa em 1,5 s, 0,8 s de silêncio, pássaro ao clarear.
- **Interface:** uma linha com o resumo de ontem, por 1,5 s.
- **Prova:** vídeo de 9 s.
- **Limites:** continua indo sempre para a manhã seguinte, com um só save.

Em todas: com "Reduzir animações" ligado, a câmera não se aproxima, o obturador vira só som, a rajada para e nada passa do ponto.

## 7. Ordem de execução

Uma fase por vez, em branch próprio, com PR sem merge e parada para a sua aprovação.

| Fase | Resolve | Arquivos principais | Risco | Prova |
|---|---|---|---|---|
| 1. Base e câmera | 5, 6, 10, 11, 13, 14, 26; início do 25; referência de FPS no executável (27) | `TopDownCamera`, `PhotoMode`, `Interactions`, `Ui`, `Hud` | câmera brigar com casa aberta | 4 lados, sequência da foto, FPS |
| 2. Izzy e gatos | parte do 8; provar o que já está pronto | `StreetCat`, `CatAnimator`, `Art/PrototypeV6` | atravessar pelo ou chão | vídeos 5 a 10 s, testes de contato |
| 3. Cenário e textura | nenhum achado grave: só provar os 3 períodos | nenhum previsto | desfazer o aprovado | fotos |
| 4. Vegetação e vento | 4 | `WhiskersGrass`, `WhiskersToon`, `HairSpring`, `GrassField` | custo no Switch | vídeo, tempo de desenho |
| 5. Luz e atmosfera | 3 | `GameTime`, `ToonInput.hlsl` | cenário mudar junto | antes e depois |
| 6. Som | 1, 2, 12, 22, 28 | `Footsteps`, `Interactions`, `GameTime`, `Assets/Audio`, `LICENSES.md` | licença, repetição | vídeo com som |
| 7. Recompensas | 8, 15, 16, 17, 18, 19, 20, 23 | `Tutor`, `PhotoMode`, `Whiskbook`, `Home`, animação da Cida em `Art/` | save no meio da cena | vídeo, teste de save |
| 8. Interface e transições | 7, 9, 21 | `Whiskers.uss`, `StreetCat`, `Tutor` | legibilidade | capturas a 100% e 150% |
| 9. Desempenho e fechamento | fechar 25 e 27 | só o que a medição apontar | mexer sem prova | FPS antes e depois |

Na fase 6, eu apresento opções com autor e licença, de preferência CC0, e só baixo o que você aprovar. Som gerado por script, como os 6 atuais, é a alternativa sem licença.

## 8. O que não fazer agora

- Floresta e cidade de verdade, missões, feira, poltrona, violão.
- Itens novos na ilha.
- Redesenhar Izzy, gatos ou casas.
- Pelo com textura.
- Cinemachine: a câmera atual resolve as fichas.
- Bloom, desfoque e correção de cor: nenhum achado precisa deles.
- Otimizar o lixo de memória antes de medir no executável.

## 9. Decisões suas

1. **Barra de confiança em vermelho**, como pede o mestre? Sugestão: sim.
2. **Fio vermelho no lugar do poste amarelo** na casa do tutor? Sugestão: sim.
3. **Mel suja ou doente:** hoje a entrega aceita. Isso muda a cena da ficha 5. Sugestão: só entregar limpa e tratada.
4. **"Hora dourada permanente"** no mestre: trocar por "luz quente em cada período"? Sugestão: sim.

## 10. Situação dos achados (24/12/2026)

| Achados | Situação | Onde |
|---|---|---|
| 1, 2, 8, 12, 15 (som), 18 (som), 19 (som), 22, 28 | Feitos; som gerado neste PC e **ainda não ouvido por quem aprova** | `Sound.cs`, `CatVoice.cs`, `docs/audio.md` |
| 3 | Feito: brilho da Izzy à noite de 18% para 45% do valor do dia no caso mais escuro medido | shader dos personagens |
| 4 | Feito: grama, árvores e bandeirinhas leem o mesmo vento | `Wind.cs` |
| 5, 7, 9, 20, 23 | Feitos | `Hud`, `StreetCat`, `Home` |
| 6, 10, 11, 13, 14 | Feitos | `TopDownCamera`, `PhotoMode` |
| 16, 27 | Medidos no jogo compilado: clique de 14 a 22 ms, cerca de 1 KB de lixo por quadro | `docs/plataformas.md`, seção 6 |
| 17, 19, 21, 24 | Feitos, com a animação de deitar | `Whiskbook`, `Tutor`, `YarnTrail`, `Interactions` |
| 25 | Feito: câmera, foto, vento e viagem respeitam "Reduzir animações" | busca por `reduceMotion` |
| 26 | Feito onde houve mudança: curva única em `Ease.cs` | `Ease.cs` |

Decisões aplicadas: barra de confiança vermelha, fio vermelho até o tutor, Mel só é entregue limpa e tratada, "luz quente em cada período" no documento de identidade.
