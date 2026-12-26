---
name: whiskers-project-audit
description: Audita e limpa o projeto Whiskers 3D com evidência. Use ao pedir auditoria, limpeza de código ou de assets, revisão de qualidade, checagem de regras do jogo ou validação antes de fechar uma entrega no Whiskers.
---

# Auditoria do Whiskers

## Antes de mexer

1. Rode `git status`. Mudança que já estava lá é do autor: não apague nem sobrescreva.
2. Leia `AGENTS.md`. Ele diz quais versões de personagem estão em uso.
3. Abra as regras do jogo no Second Brain. O caminho está em `CLAUDE.local.md`, que não é versionado. Comece por `whiskers.md`; as regras ficam em `whiskers-regras.md` e o padrão de acabamento em `whiskers-qualidade.md`.
4. Leia em `docs/` só o que trata do sistema em questão (índice em `docs/README.md`).

Sem acesso ao Second Brain, diga isso e trate toda regra que não estiver no código ou em `docs/` como não confirmada.

## Regras

- Separe sempre: confirmado pelo autor, implementado, proposta, pendente. Proposta não vira requisito.
- Quando duas fontes discordam, vale a decisão mais recente do autor. Se não der para saber, registre a contradição e pergunte.
- Quem procura ou recebe um gato é tutor ou tutora. Nunca "dono" nem "proprietário".
- Só o autor aprova arte e som. Teste verde não é aprovação.
- Regra nova ou mudada vai para o Second Brain, com data e motivo. Detalhe técnico vai para `docs/`. Não copie a mesma regra nos dois.

## Checklist

### Auditoria

- [ ] Cada regra afetada bate com o código e com a cena gerada.
- [ ] Um só dono para cada estado: período, missão, inventário, save, identidade de gato.
- [ ] Concluir, entregar ou carregar duas vezes não repete recompensa nem gato.
- [ ] Textos, comentários e documentos descrevem o que existe hoje.

### Qualidade

- [ ] Comparado com o que já foi aprovado, na distância real da câmera e em movimento.
- [ ] Sem deslizar, atravessar, piscar ou trocar de pose sem passagem.
- [ ] Teclado, mouse e controle funcionam; nada é informado só por cor.
- [ ] Todo som ou modelo de fora está em `LICENSES.md`.

### Limpeza

- [ ] Liste o que vai sair, e por quê, antes de remover.
- [ ] Procure o GUID do `.meta` em cenas, prefabs, materiais e assets.
- [ ] Procure o nome no código e nos geradores: `Resources.Load`, `Mat("Nome")`, `Setup*.cs`, scripts de `Art/`.
- [ ] Remova sempre o asset junto com o `.meta`.
- [ ] Gere as cenas de novo. O que voltar sozinho era usado: restaure o original com o git.
- [ ] Na dúvida, mantenha e registre o motivo.

Nunca remova sem pedido claro: fonte `.blend`, original de áudio, versão aprovada, licença, prova útil, save, versão anterior de personagem.

### Validação

- [ ] Rode os testes EditMode. Uma Unity por vez.
- [ ] Gerador alterado: gere as cenas e confira referências sem dono.
- [ ] Desfaça as mudanças que a Unity faz sozinha em `ProjectSettings/`.
- [ ] Revise o diff inteiro.
- [ ] Copie o save do jogador antes de abrir o jogo ou usar o Play: os dois gravam nele.

## Armadilhas

- As cenas são geradas por `Assets/Editor/GreyboxBuilder*.cs`. Edição à mão se perde.
- Gerar de novo muda milhares de linhas da cena, porque os identificadores são sorteados. Compare nomes e referências, não linhas.
- Material sem nenhuma referência ainda pode ser a base que o gerador copia (`Flores` vira `Flores VC`).

## Relatório

Diga o que mudou, o que saiu e com qual evidência, o que ficou por dúvida, e o resultado real de cada teste. Use a palavra exata: criado, integrado, testado no editor ou validado no aparelho. Liste o que não foi testado e as decisões que faltam. Não faça commit nem push sem pedido.
