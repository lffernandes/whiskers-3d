# Whiskers — protótipo V4 dos gatos

Esta pasta guarda uma primeira revisão visual baseada na folha `docs/referencias/gatos-referencia.png`.

- Sete modelos FBX e seus fontes Blender.
- Rig comum com `root`, `body`, `head`, patas, orelhas e quatro ossos `Tail_*`.
- Sete ações por modelo: Idle, Walk, Trot, Run, Sit, Lie e Alert.
- Pré-visualizações em `Previews/`.
- Construtor reproduzível: `cat_style_v4_prototype.py` (Blender 5.3+).

É um protótipo para revisão. Os FBX usados pelo jogo permanecem em `Assets/Art/Cats` até a validação visual e de importação no Unity.

Exemplo no PowerShell:

```powershell
$env:WHISKERS_CAT = 'Mel'
blender --background --factory-startup --python Art/PrototypeV4/cat_style_v4_prototype.py -- Art/PrototypeV4/Build/Mel
```
