# Gatos V6

Esculpidos numa superfície só a partir de `docs/referencias/gatos-referencia.png` e `coleira-e-marca.png`.

- `cat_v6_build.py -- <Assets/Art/Cats> <gatos>`: forma, pintura e clipes (fichas no topo do arquivo).
- `cat_v6_anim.py -- <Assets/Art/Cats> <gatos> [--chao]`: só os clipes; `--chao` mede a malha contra o chão quadro a quadro.
- `cat_v6_sheet.py -- <saida.png> <gato> <vista:clipe:quadro ...> [flat]`: folha de conferência.

Depois, na Unity: `Whiskers > Setup Gatos` e `Whiskers > Build Greybox Rua`.
Mudou a passada (`step`) no Python? Mudar também `gaits` em `CatSetup.cs`, senão a pata patina.
Mesmos ossos da V5, mais `jaw`, `mouth`, `eye.L` e `eye.R`.
