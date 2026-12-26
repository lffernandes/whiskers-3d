# Áudio

Tudo passa por `Sound.cs`. Nenhum outro script cria fonte de som, menos `CatVoice.cs` (voz e ronrom, presos ao gato) e `Footsteps.cs`.

## Pastas

| Pasta em `Assets/Audio/Resources` | Conteúdo |
|---|---|
| `Musica` | Uma faixa em ciclo por momento: `tema`, `ilha`, `praca`, `casa`, `noite`, `floresta`, `cidade`; `entrega` toca uma vez |
| `Sfx` | Efeitos. `nome_1`, `nome_2`... são variações do mesmo som; `amb_*` são ambientes em ciclo |
| `Passos/Pedra`, `Grama`, `Madeira`, `Areia` | Pelo menos 4 passos por piso. Só piso de madeira (assoalho, píer, convés) usa `Madeira`; `Pedra` não tem grave abaixo de 300 Hz, que soava como tábua. Cada arquivo de `Grama` é uma pisada só, com o auge a 50 ms do começo |
| `Sfx/amb_fogo` | Fogueira da praia, ciclo de 16 s, preso ao lugar (`Campfire`) |
| `Sfx/sino_loja_1`, `_2` | Sino da porta: um toque curto (0,4 s) ao entrar e ao sair de loja ou veterinário (`Interior`) |
| `Mixer.mixer` | Grupos Música, Efeitos, Ambiente, Interface e Vozes. Criado por `Whiskers/Audio/Criar mixer` |

## Regras

- Que música e que ambiente tocam: `Sound.Place(cena, dentro, noite, praça)`. É uma função pura, coberta por `SoundTest`.
- Som novo: arquivo em `Sfx` e `Sound.Play("nome")`. `SoundTest` falha se o código citar um nome sem arquivo.
- As folhas e o vento seguem a rajada de `Wind.cs`, a mesma que move grama e árvores.
- Durante um carregamento a música atual continua; a do lugar novo entra depois.
- Volumes do jogador ficam em `Prefs` e chegam ao mixer em decibéis.
- Música: viola, piano ou ukulele, no máximo dois instrumentos.

## Como os sons são feitos

Gerados neste PC, sem serviço pago. Ferramentas e tomadas ficam fora do repositório; o caminho está em `CLAUDE.local.md`.

- Efeitos: pedir uma gravação de 12 s com o som repetido várias vezes e recortar cada repetição (`recorta.py`). Pedir um som curto isolado gera silêncio ou chiado.
- Passos e patas na grama vêm de gravação real CC0, Fantozzi's Footsteps (OpenGameArt): só o roçar, sem o toque do pé, opção C de `grama_real.py`, escolhida pelo usuário. As seis pisadas têm o mesmo timbre: sorteadas, timbres diferentes soavam como pisos diferentes.
- Passos na areia: cinco pisadas de uma única tomada (`areia_real.py`), escolhidas por ataque limpo e sem estalo. O auge fica a 55 ms do começo: antes, duas chegavam 0,25 s depois do pé e três eram estalos cortados.
- Cada recorte é comparado com o pedido e com rótulos errados por um modelo de reconhecimento de som. Isso elimina lixo, mas não substitui ouvido: **a aprovação é de quem dirige o jogo.**
- Músicas: `musica.py lugares.json`, escolha por afinação e compasso, emenda por `ciclo.py`.
