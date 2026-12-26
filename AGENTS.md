# Regras para agentes e colaboradores — Whiskers 3D

## Projeto

Whiskers é um jogo 3D em Unity URP. Modelos-fonte Blender e builders Python ficam em Art/; FBX, materiais e texturas de runtime ficam em Assets/Art/. Código fica em Assets/Scripts/; ferramentas de editor em Assets/Editor/.

## Hierarquia visual

1. docs/identidade-visual.md é o documento mestre aprovado.
2. docs/estilo-izzy.md, docs/estilo-gatos.md e docs/cabelo-izzy-estrutura-movimento.md definem os detalhes específicos.
3. Builders e modelos vigentes implementam essas regras.
4. Prompts são instruções derivadas; não podem sobrepor os documentos de estilo.

## Regras do jogo

As regras de design (mundo, períodos, missões, casa, praça, plantio), as decisões e as pendências ficam nas notas do autor, fora deste repositório. O caminho delas fica em CLAUDE.local.md, que não é versionado. Sem acesso a elas, siga docs/ e o código, e pergunte antes de criar regra nova. Aqui fica só documentação técnica.

- Quem procura ou recebe um gato é tutor ou tutora. Nunca use "dono" nem "proprietário", em texto, documento ou nome no código.
- Proposta não é requisito: não implemente ideia sem confirmação.
- Para auditar, limpar ou fechar uma entrega, use a skill .claude/skills/whiskers-project-audit.

Se dois arquivos divergirem, aponte o conflito e siga a hierarquia. Não altere proporções, paleta, silhueta, traços de identidade, nomes de ossos ou animações aprovadas sem autorização explícita.

## Modelos e exports

- Altere a fonte Blender ou o builder em Art/, não apenas o FBX importado.
- As cenas são geradas por Assets/Editor/GreyboxBuilder*.cs. Não edite cena à mão: a próxima geração apaga a mudança.
- Personagens em uso no jogo: Izzy V4 (Art/izzy_v4_build.py, Art/Izzy_V4.blend; cabelo aprovado em 25/12/2026, corpo ainda sem aprovação registrada), morador (mesmo gerador, CHAR=morador), gatos V6 (Art/PrototypeV6/cat_v6_build.py, cat_v6_anim.py, Cat_V6_*.blend) e Cida V3 (Art/izzy_v3_build.py, Art/Cida_V3.blend, Assets/Art/V3/Cida). As versões anteriores foram apagadas em 25/12/2026 e estão só no git, até o commit 9cfb2ba. Apesar do nome, izzy_v3_build.py, painted_look.py, bake_finish.py e env_textures.py continuam em uso.
- Versões anteriores e arquivos .blend1 são histórico ou backups; não os trate como produção vigente sem pedido específico.
- Preserve a hierarquia e os nomes dos bones consumidos pelos controllers da Unity.
- Preserve as fichas individuais dos gatos. Reutilize o padrão-base para novos gatos.
- Após exportar, confira escala, orientação, materiais, rig, animações e leitura em gameplay.

## Fluxo de trabalho

1. Leia a documentação visual relevante e inspecione o asset e o código atuais.
2. Faça uma alteração localizada; preserve comportamentos fora do pedido.
3. Gere previews consistentes e valide no contexto da cena.
4. Compare com as referências aprovadas. Relate diferenças; não aprove arte em nome do usuário.
5. Compile ou rode a cena afetada quando possível e reporte erros observados.
6. Atualize a documentação somente quando uma regra aprovada mudar.

Use a versão da Unity em ProjectSettings/ProjectVersion.txt. Leia os comandos no cabeçalho de cada builder antes de executá-lo. Não sobrescreva modelos, exports ou texturas sem revisar o destino. Não adicione dependências pagas nem troque o render pipeline sem aprovação.

Comece por README.md e docs/README.md.