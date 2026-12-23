# Regras para agentes e colaboradores — Whiskers 3D

## Projeto

Whiskers é um jogo 3D em Unity URP. Modelos-fonte Blender e builders Python ficam em Art/; FBX, materiais e texturas de runtime ficam em Assets/Art/. Código fica em Assets/Scripts/; ferramentas de editor em Assets/Editor/.

## Hierarquia visual

1. docs/identidade-visual.md é o documento mestre aprovado.
2. docs/estilo-izzy.md, docs/estilo-gatos.md e docs/cabelo-izzy-estrutura-movimento.md definem os detalhes específicos.
3. Builders e modelos vigentes implementam essas regras.
4. Prompts são instruções derivadas; não podem sobrepor os documentos de estilo.

Se dois arquivos divergirem, aponte o conflito e siga a hierarquia. Não altere proporções, paleta, silhueta, traços de identidade, nomes de ossos ou animações aprovadas sem autorização explícita.

## Modelos e exports

- Altere a fonte Blender ou o builder em Art/, não apenas o FBX importado.
- Personagens em uso no jogo: Izzy V4 (Art/izzy_v4_build.py, Art/Izzy_V4.blend; arte aguardando aprovação), gatos V6 (Art/PrototypeV6/cat_v6_build.py, cat_v6_anim.py, Cat_V6_*.blend) e Cida V3 (Art/Cida_V3.blend).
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