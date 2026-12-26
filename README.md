# Whiskers 3D

Whiskers é um cozy game 3D sobre resgate e cuidado de gatos. O projeto usa Unity com URP, Blender para modelos-fonte e builders Python em Art/ para gerar personagens e ambientes.

## Começar

1. Abra esta pasta no Unity Hub.
2. Use a versão indicada em ProjectSettings/ProjectVersion.txt.
3. Abra Assets/Scenes/Greybox_Rua.unity (a ilha). As cenas são geradas pelo menu Whiskers > Build Greybox Rua.
4. Leia docs/README.md antes de alterar modelos, rigs, animações ou sistemas de cena.

## Fontes de verdade

- Identidade visual: docs/identidade-visual.md.
- Izzy: docs/estilo-izzy.md.
- Gatos: docs/estilo-gatos.md.
- Cabelo e movimento: docs/cabelo-izzy-estrutura-movimento.md.
- Modelos Blender e builders: Art/.
- Exports, materiais e texturas usados pelo jogo: Assets/Art/.

As versões de personagem em uso estão em AGENTS.md. As anteriores estão só no histórico do git.

## Estrutura principal

| Pasta | Conteúdo |
|---|---|
| Art/ | Arquivos Blender, builders Python, texturas e previews |
| Assets/Art/ | Modelos FBX, materiais e texturas importados na Unity |
| Assets/Scripts/ | Sistemas de gameplay e animação |
| Assets/Scenes/ | Cenas do jogo |
| Assets/Editor/ | Ferramentas de editor e setup |
| docs/ | Identidade, padrões visuais e fluxos de trabalho |

## Regra de consistência

Antes de alterar arte, leia a identidade visual e a folha de estilo correspondente. Edite o Blender-fonte/builder, exporte para Unity e valide o resultado em preview e na cena. Não altere rig, proporções ou traços aprovados sem registrar a divergência e pedir decisão.