# Whiskers — gatos V5 para validação

Esta versão parte do rig e das fichas dos sete gatos do projeto e revisa a superfície, as marcações, as curvas da silhueta e os tufos curtos. Os modelos mantêm a mesma estrutura para poderem compartilhar animações.

## Incluído

- Mel, Fumaça, Theo, Gael, Heitor, Graveto e Rei.
- Rig comum para coluna, cabeça, orelhas, quatro pernas, cauda segmentada e mechas `Fur_*`.
- Pelagem curta em curvas com comprimentos configurados por gato; as pontas acompanham os ciclos e recebem atraso leve pelo `HairSpring`.
- Ações: `Idle`, `Walk`, `Trot`, `Run`, `Sit`, `Lie`, `Alert`, `Groom`, `BatToy`, `Meow` e `Pounce`.
- Em jogo, os gatos domésticos sorteiam higiene, brincadeira de pata e miado durante o descanso. A caça chama o clipe de bote.

## Arquivos

- `out/<Nome>.fbx`: modelo, rig e ações.
- `out/Textures/<Nome>_Albedo.png` e `<Nome>_Normal.png`: mapas exportados.
- `previews/catv5_<Nome>_<Pose>.png`: amostras de silhueta e locomoção.
- `previews/Mel_<Ação>.png`: close das quatro ações novas.
- `cat_v5_build.py`: gerador da família e das ações.

## Integração no Unity

Os sete FBX e mapas já foram copiados para `Assets/Art/Cats`; `Whiskers > Setup Gatos` os reimportou e reconstruiu `Cat.controller`. Os pontos de integração de ações e mola estão em `CatAnimator.cs`, `HouseCat.cs` e `GreyboxBuilder.cs`.

## Estado da validação

Exportação feita com Blender 5.3.1; reimportação do Unity 6 concluída sem erro de C#. As imagens de revisão mostram os sete gatos e quatro ações novas. Falta conferir em Play Mode o atraso dinâmico da pelagem e o salto em cena.
